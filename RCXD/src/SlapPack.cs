using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rcxd
{
	/// <summary>
	/// The Slap Pack mod's door windows, read by reflection: HalfGripTools compiles each mod against the game only, and Slap Pack
	/// has no public window API. Everything here is looked up by name and checked; if any of it is missing (Slap Pack not
	/// installed, or a version that moved things), <see cref="Installed"/> is false and RCXD falls back to the right-click launch.
	///
	/// What it reads, from Slap Pack 0.8.x: the <c>HalfGripSlapPack.WindowInstaller</c> on its host object, its private
	/// <c>panes</c> list, and on each <c>WindowPane</c> the glass it hangs off (<c>Source</c>), how far it is wound down
	/// (<c>OpenFraction</c>), and the door opening: a convex polygon (<c>opening</c>, of <c>PanePoint</c> X/Y) on the plane
	/// <c>origin</c> + <c>right</c>·X + <c>up</c>·Y, in the glass's own space. The glass slides straight down by the opening's height.
	/// </summary>
	internal static class SlapPack
	{
		internal sealed class Window
		{
			public Transform Glass;
			public Vector3 Origin, Right, Up;
			public Vector2[] Opening;
			public float MinY, MaxY;
			public float Open;

			/// <summary>The top of the glass in the opening's Y: below this the window is still in the way.</summary>
			public float GlassTop => MaxY - Open * (MaxY - MinY);

			public Vector3 Centre
			{
				get
				{
					Vector2 c = Vector2.zero;
					foreach (Vector2 p in Opening)
					{
						c += p;
					}
					c /= Opening.Length;
					return Glass.TransformPoint(Origin + Right * c.x + Up * c.y);
				}
			}

			/// <summary>Where a ray goes through the opening's plane, in its X/Y, if it goes through the opening itself.</summary>
			public bool Hit(Ray worldRay, out Vector2 at, out float distance)
			{
				at = Vector2.zero;
				distance = -1f;
				if (Glass == null)
				{
					return false;
				}
				Vector3 o = Glass.InverseTransformPoint(worldRay.origin);
				Vector3 d = Glass.InverseTransformDirection(worldRay.direction);
				Vector3 n = Vector3.Cross(Right, Up);
				float den = Vector3.Dot(n, d);
				if (Mathf.Abs(den) < 1e-6f)
				{
					return false;
				}
				float t = Vector3.Dot(n, Origin - o) / den;
				if (t < 0f)
				{
					return false;
				}
				Vector3 p = o + d * t - Origin;
				at = new Vector2(Vector3.Dot(p, Right) / Right.sqrMagnitude, Vector3.Dot(p, Up) / Up.sqrMagnitude);
				distance = Glass.TransformVector(d * t).magnitude;
				return Inside(at);
			}

			private bool Inside(Vector2 p)
			{
				// Convex, either winding: on the same side of every edge.
				int sign = 0;
				for (int i = 0; i < Opening.Length; i++)
				{
					Vector2 a = Opening[i], b = Opening[(i + 1) % Opening.Length];
					float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
					int s = cross > 0f ? 1 : cross < 0f ? -1 : 0;
					if (s == 0)
					{
						continue;
					}
					if (sign == 0)
					{
						sign = s;
					}
					else if (s != sign)
					{
						return false;
					}
				}
				return true;
			}

			/// <summary>Out of the car, sideways, in world space.</summary>
			public Vector3 Outward(Transform car)
			{
				Vector3 n = Glass.TransformDirection(Vector3.Cross(Right, Up)).normalized;
				Vector3 away = Centre - car.position;
				return Vector3.Dot(n, away) < 0f ? -n : n;
			}
		}

		private static bool looked;
		private static Type installerType;
		private static FieldInfo panesField, sourceField, openingField, originField, rightField, upField, xField, yField;
		private static PropertyInfo openProperty;
		private static Object installer;
		private static float findAt;
		private static readonly Dictionary<object, Window> known = new Dictionary<object, Window>();
		private static readonly List<Window> current = new List<Window>();

		/// <summary>Slap Pack is loaded, and is a version whose windows RCXD knows how to read.</summary>
		internal static bool Installed
		{
			get
			{
				Bind();
				return installerType != null;
			}
		}

		private static void Bind()
		{
			if (looked)
			{
				return;
			}
			Type paneType = null, pointType = null;
			foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
			{
				Type t = a.GetType("HalfGripSlapPack.WindowInstaller", false);
				if (t != null)
				{
					installerType = t;
					paneType = a.GetType("HalfGripSlapPack.WindowPane", false);
					pointType = a.GetType("HalfGripSlapPack.PanePoint", false);
					break;
				}
			}
			if (installerType == null)
			{
				// Not loaded (yet): look again next time. Mods load before any race, so this settles by the first one.
				return;
			}
			looked = true;
			const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
			if (paneType != null && pointType != null)
			{
				panesField = installerType.GetField("panes", all);
				sourceField = paneType.GetField("Source", all);
				openProperty = paneType.GetProperty("OpenFraction", all);
				openingField = paneType.GetField("opening", all);
				originField = paneType.GetField("origin", all);
				rightField = paneType.GetField("right", all);
				upField = paneType.GetField("up", all);
				xField = pointType.GetField("X", all);
				yField = pointType.GetField("Y", all);
			}
			if (panesField == null || sourceField == null || openProperty == null || openingField == null || originField == null ||
				rightField == null || upField == null || xField == null || yField == null)
			{
				Mod.Log.LogWarning("RCXD: this Slap Pack version keeps its windows differently from the one RCXD knows (0.8.x), so the RC car is sent out by right-click instead");
				installerType = null;
			}
			else
			{
				Mod.Log.LogInfo("RCXD: found Slap Pack: the RC car can be thrown out of its wound-down door windows");
			}
		}

		/// <summary>The door windows Slap Pack has fitted to the player car right now. Empty off a stock chassis (Slap Pack
		/// skips custom bodies like the Dacia), with its windows switched off, or before it has bound the cabin.</summary>
		internal static List<Window> Windows()
		{
			current.Clear();
			if (!Installed)
			{
				return current;
			}
			if (installer == null && Time.unscaledTime >= findAt)
			{
				findAt = Time.unscaledTime + 1f;
				installer = Object.FindFirstObjectByType(installerType);
			}
			if (installer == null)
			{
				return current;
			}
			try
			{
				if (!(panesField.GetValue(installer) is IList panes))
				{
					return current;
				}
				foreach (object pane in panes)
				{
					if (pane == null)
					{
						continue;
					}
					if (!known.TryGetValue(pane, out Window w))
					{
						w = Read(pane);
						if (known.Count > 16)
						{
							known.Clear();
						}
						known[pane] = w;
					}
					if (w == null || w.Glass == null)
					{
						continue;
					}
					w.Open = Mathf.Clamp01((float)openProperty.GetValue(pane));
					current.Add(w);
				}
			}
			catch (Exception e)
			{
				Mod.Log.LogWarning("RCXD: could not read Slap Pack's windows: " + e.Message);
				installerType = null;
				current.Clear();
			}
			return current;
		}

		private static Window Read(object pane)
		{
			var source = sourceField.GetValue(pane) as MeshFilter;
			if (source == null || !(openingField.GetValue(pane) is IList points) || points.Count < 3)
			{
				return null;
			}
			var w = new Window
			{
				Glass = source.transform,
				Origin = (Vector3)originField.GetValue(pane),
				Right = (Vector3)rightField.GetValue(pane),
				Up = (Vector3)upField.GetValue(pane),
				Opening = new Vector2[points.Count],
				MinY = float.MaxValue,
				MaxY = float.MinValue
			};
			for (int i = 0; i < points.Count; i++)
			{
				var p = new Vector2((float)xField.GetValue(points[i]), (float)yField.GetValue(points[i]));
				w.Opening[i] = p;
				w.MinY = Mathf.Min(w.MinY, p.y);
				w.MaxY = Mathf.Max(w.MaxY, p.y);
			}
			if (w.Right.sqrMagnitude < 1e-8f || w.Up.sqrMagnitude < 1e-8f)
			{
				return null;
			}
			return w;
		}

		/// <summary>Names a window by which side of the car it's on.</summary>
		internal static string Name(Window w, Transform car) => car.InverseTransformPoint(w.Centre).x < 0f ? "driver's window" : "passenger window";

		/// <summary>A new race scene: the installer and its panes are found again.</summary>
		internal static void Forget()
		{
			installer = null;
			findAt = 0f;
			known.Clear();
		}
	}

	/// <summary>
	/// Watches the RC toy while it's in the hand or flying from it. Let go of it (or fling it) over a wound-down door window and it
	/// goes out of the car; over the glass still in the way, it knocks back into the cockpit.
	/// </summary>
	internal class WindowThrow : MonoBehaviour
	{
		public RcToy Item;
		public Action<string, Vector3, Vector3> OnThrown;

		private CarControllerNew car;
		private Camera interiorCamera, worldCamera;
		private float lastKnock;

		private void LateUpdate()
		{
			if (Item == null)
			{
				Destroy(this);
				return;
			}
			if (Item.IsGrabbed || Item.stuck || !RcBox.RaceLive())
			{
				return;
			}
			if (car == null)
			{
				car = RcCar.PlayerCar();
				if (car == null)
				{
					return;
				}
				interiorCamera = car.interiorCamera;
				worldCamera = car.fpvCamera;
			}
			if (interiorCamera == null || worldCamera == null)
			{
				return;
			}
			List<SlapPack.Window> windows = SlapPack.Windows();
			if (windows.Count == 0)
			{
				return;
			}
			// The cockpit and world cameras render at different sizes: go through viewport coordinates.
			Vector3 screen = interiorCamera.WorldToViewportPoint(Item.transform.position);
			Ray ray = worldCamera.ViewportPointToRay(screen);
			SlapPack.Window best = null;
			Vector2 bestAt = Vector2.zero;
			float bestD = float.MaxValue;
			foreach (SlapPack.Window w in windows)
			{
				if (w.Hit(ray, out Vector2 at, out float d) && d < bestD)
				{
					best = w;
					bestAt = at;
					bestD = d;
				}
			}
			if (best == null)
			{
				return;
			}
			bool open = best.Open >= Mathf.Clamp01(Mod.OpenEnough.Value) && bestAt.y > best.GlassTop;
			string name = SlapPack.Name(best, car.transform);
			if (open)
			{
				Throw(best, name);
				return;
			}
			// The glass: back off it, towards the middle of the screen.
			float side = car.transform.InverseTransformPoint(best.Centre).x < 0f ? -1f : 1f;
			float screenSide = screen.x < 0.5f ? -1f : 1f;
			Item.position += new Vector2(-screenSide * 0.12f, 0f);
			Item.velocity = new Vector2(-screenSide * Mathf.Max(2f, Mathf.Abs(Item.velocity.x) * 0.4f), Item.velocity.y);
			if (Time.unscaledTime - lastKnock > 0.3f)
			{
				lastKnock = Time.unscaledTime;
				SoundController.PlaySound2D(Sfx.Thunk, gameObject, 0.5f);
				if (Mod.DumpInfo.Value)
				{
					Mod.Log.LogInfo($"RCXD: the RC car hit the {name} (side {side:+0;-0}, {best.Open:0.00} down): wind it further down");
				}
			}
		}

		private void Throw(SlapPack.Window w, string name)
		{
			float speed = Item.velocity.magnitude;
			Vector3 outward = w.Outward(car.transform);
			Vector3 at = w.Centre + outward * 1.2f;
			Vector3 carVelocity = car.rb != null ? car.rb.linearVelocity : Vector3.zero;
			Vector3 velocity = carVelocity + outward * (3f + Mathf.Min(speed, 30f) * 0.4f) + Vector3.up * 2f;
			Action<string, Vector3, Vector3> callback = OnThrown;
			Destroy(this);
			callback?.Invoke(name, at, velocity);
		}
	}
}
