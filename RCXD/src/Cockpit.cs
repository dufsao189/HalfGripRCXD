using HalfGripTools;
using UnityEngine;

namespace Rcxd
{
	/// <summary>
	/// What the item fits into the cockpit. The game puts one of these on a module mount at the start of each race (it is the
	/// item's interior prefab). It builds the crate with the RC car in it, and a side window with a crank at each edge of the
	/// view, all in the mount's own space, the plane the game's cockpit parts move in.
	/// </summary>
	internal class RcBox : MonoBehaviour
	{
		/// <summary>The box in the current race, if the item is fitted. The shot hooks ask it about the windows.</summary>
		public static RcBox Current;

		private const float BoxWidth = 1.8f;
		private const float ToyWidth = 1.3f;
		private const float RespawnSeconds = 2.5f;

		internal Transform Mount;
		internal Camera InteriorCamera;
		private Material spriteMaterial;
		private int sortingLayerId;
		private int interiorLayer;
		internal float FrontZ;

		private SideWindow left, right;
		// With two of these items fitted, the first box builds the windows and the second uses them.
		private bool ownsWindows;
		private RcToy toy;
		private Vector3 toyRest;
		private int carsLeft;
		private float respawnAt = -1f;
		private int laidOutW, laidOutH;
		private bool ready;

		private static TrackManager track;

		private void Start()
		{
			gameObject.hideFlags = HideFlags.None;
			Mount = transform.parent;
			if (Mount == null)
			{
				return;
			}
			if (Net.InRoom)
			{
				Mod.Log.LogInfo("RCXD: in a Multiplayer room, so the RC car stays in its box");
				enabled = false;
				return;
			}
			try
			{
				Build();
				ready = true;
				if (ownsWindows)
				{
					Current = this;
				}
			}
			catch (System.Exception e)
			{
				Mod.Log.LogWarning("RCXD: could not build the box and windows: " + e);
			}
		}

		private void Build()
		{
			Transform root = Mount.root;
			foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
			{
				if (cam.name == "InteriorCamera")
				{
					InteriorCamera = cam;
				}
			}
			// The cockpit's sprites share a material, sorting layer and render layer. Ours copy one of them so they are lit and
			// drawn by the interior camera like the rest.
			SpriteRenderer like = null;
			foreach (SpriteRenderer sr in Mount.parent != null ? Mount.parent.GetComponentsInChildren<SpriteRenderer>(true) : root.GetComponentsInChildren<SpriteRenderer>(true))
			{
				if (sr.sharedMaterial != null && sr.sortingOrder == 0 && sr.gameObject.layer == Mount.gameObject.layer)
				{
					like = sr;
					if (sr.gameObject.activeInHierarchy)
					{
						break;
					}
				}
			}
			if (like != null)
			{
				spriteMaterial = like.sharedMaterial;
				sortingLayerId = like.sortingLayerID;
			}
			interiorLayer = Mount.gameObject.layer;
			if (InteriorCamera == null)
			{
				InteriorCamera = Camera.main;
			}
			// Our parts sit a little in front of the dash, towards the interior camera.
			Vector3 toCamera = InteriorCamera != null ? Mount.InverseTransformDirection(InteriorCamera.transform.position - Mount.position) : Vector3.back;
			FrontZ = toCamera.z < 0f ? -0.15f : 0.15f;

			transform.localPosition = new Vector3(0f, 0.15f, FrontZ * 0.5f);
			transform.localRotation = Quaternion.identity;
			transform.localScale = Vector3.one;
			AddSprite(transform, "Crate", Art.Box(BoxWidth), Vector3.zero);
			toyRest = new Vector3(0f, 0.15f + 0.75f, FrontZ);

			if (Current != null && Current != this && Current.ready && Current.left != null)
			{
				left = Current.left;
				right = Current.right;
			}
			else
			{
				ownsWindows = true;
				left = SideWindow.Create(this, -1);
				right = SideWindow.Create(this, 1);
				Layout();
			}

			carsLeft = Mathf.Max(0, Mod.CarsPerRace.Value);
			if (carsLeft > 0)
			{
				SpawnToy();
			}
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: box on mount '{Mount.name}' at {Mount.localPosition}, interior camera '{(InteriorCamera ? InteriorCamera.name : "none")}', sprite material '{(spriteMaterial ? spriteMaterial.name : "default")}' from '{(like ? like.name : "none")}', front z {FrontZ}, {carsLeft} car(s)");
			}
		}

		/// <summary>A sprite in the cockpit, drawn like the cockpit's own.</summary>
		internal SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Vector3 localPosition)
		{
			var go = new GameObject(name);
			go.layer = interiorLayer;
			go.transform.SetParent(parent, false);
			go.transform.localPosition = localPosition;
			var sr = go.AddComponent<SpriteRenderer>();
			sr.sprite = sprite;
			if (spriteMaterial != null)
			{
				sr.sharedMaterial = spriteMaterial;
			}
			sr.sortingLayerID = sortingLayerId;
			sr.sortingOrder = 0;
			return sr;
		}

		internal GameObject NewPart(Transform parent, string name, Vector3 localPosition)
		{
			var go = new GameObject(name);
			go.layer = interiorLayer;
			go.transform.SetParent(parent, false);
			go.transform.localPosition = localPosition;
			return go;
		}

		/// <summary>Where a point on the screen (0..1 each way) falls on the cockpit's plane, in the mount's space.</summary>
		internal Vector2 PlanePoint(float vx, float vy)
		{
			if (InteriorCamera == null)
			{
				return Vector2.zero;
			}
			Ray ray = InteriorCamera.ViewportPointToRay(new Vector3(vx, vy, 0f));
			var plane = new Plane(Mount.forward, Mount.TransformPoint(new Vector3(0f, 0f, FrontZ)));
			if (!plane.Raycast(ray, out float d))
			{
				return Vector2.zero;
			}
			Vector3 local = Mount.InverseTransformPoint(ray.GetPoint(d));
			return new Vector2(local.x, local.y);
		}

		private void Layout()
		{
			laidOutW = Screen.width;
			laidOutH = Screen.height;
			float w = Mathf.Clamp(Mod.WindowWidth.Value, 0.01f, 0.4f);
			float bottom = Mod.WindowBottom.Value, top = Mod.WindowTop.Value, crank = Mod.CrankHeight.Value;
			left.Place(PlanePoint(0f, bottom), PlanePoint(w, top), PlanePoint(w * 0.55f, crank));
			right.Place(PlanePoint(1f - w, bottom), PlanePoint(1f, top), PlanePoint(1f - w * 0.55f, crank));
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: windows laid out for {laidOutW}x{laidOutH}: left {left.Describe()}, right {right.Describe()}");
			}
		}

		private void SpawnToy()
		{
			GameObject go = NewPart(transform, "RcToy", toyRest);
			AddSprite(go.transform, "Sprite", Art.Toy(ToyWidth), Vector3.zero);
			var hit = go.AddComponent<InteriorSquareCollider>();
			hit.width = ToyWidth;
			hit.height = ToyWidth * 13f / 24f;
			hit.hitBoxExpand = 0.15f;
			hit.sortingLayer = 5;
			toy = go.AddComponent<RcToy>();
			toy.Setup(this, toyRest);
		}

		private void Update()
		{
			if (!ready)
			{
				return;
			}
			if (ownsWindows && (Screen.width != laidOutW || Screen.height != laidOutH))
			{
				Layout();
			}
			if (toy != null)
			{
				toy.canBeGrabbed = RaceLive();
			}
			if (respawnAt >= 0f && Time.time >= respawnAt)
			{
				respawnAt = -1f;
				SpawnToy();
			}
		}

		/// <summary>True while a race is on: the car can be thrown. Also true where there is no race at all, like the playground.</summary>
		internal static bool RaceLive()
		{
			if (Net.InRoom)
			{
				return false;
			}
			if (track == null)
			{
				track = Object.FindFirstObjectByType<TrackManager>();
			}
			return track == null || (track.raceStarted && !RaceTracker.Ended);
		}

		/// <summary>The window whose opening a point of the cockpit (world space) is in, or null.</summary>
		internal SideWindow WindowAt(Vector3 world)
		{
			Vector3 local = Mount.InverseTransformPoint(world);
			if (left != null && left.Contains(local))
			{
				return left;
			}
			if (right != null && right.Contains(local))
			{
				return right;
			}
			return null;
		}

		/// <summary>The toy went out of an open window: it becomes an RC car on the road beside your car.</summary>
		internal void Launch(RcToy thrown, SideWindow window, float flick)
		{
			if (thrown != toy)
			{
				return;
			}
			toy = null;
			Destroy(thrown.gameObject);
			carsLeft--;
			if (carsLeft > 0)
			{
				respawnAt = Time.time + RespawnSeconds;
			}
			Signals.Emit<ItemActivated>(default);
			SoundController.PlaySound2D(Sfx.Thunk, gameObject, 0.4f);
			RcCar.Spawn(window.Side, flick);
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: thrown out of the {(window.Side < 0 ? "left" : "right")} window ({(window.Shattered ? "shot out" : $"{window.Open:0.00} down")}), {carsLeft} left");
			}
		}

		/// <summary>A shot of the player's gun along this ray (aimed through <paramref name="worldCamera"/>): shatters the window pane it goes through.</summary>
		internal void ShotThrough(Camera worldCamera, Vector3 origin, Vector3 direction)
		{
			if (!ready || worldCamera == null || InteriorCamera == null || !Mod.ShootableWindows.Value)
			{
				return;
			}
			Vector3 screen = worldCamera.WorldToScreenPoint(origin + direction.normalized * 50f);
			if (screen.z <= 0f)
			{
				return;
			}
			if (left.GlassOnScreen(screen))
			{
				left.Shatter();
			}
			else if (right.GlassOnScreen(screen))
			{
				right.Shatter();
			}
		}

		/// <summary>Takes everything the box made out of the cockpit (mods switching off).</summary>
		internal void Remove()
		{
			Destroy(gameObject);
		}

		private void OnDestroy()
		{
			if (ownsWindows && left != null)
			{
				Destroy(left.gameObject);
			}
			if (ownsWindows && right != null)
			{
				Destroy(right.gameObject);
			}
			if (Current == this)
			{
				Current = null;
			}
			track = null;
		}
	}

	/// <summary>
	/// One side window: a pane of glass at the edge of the view, the frame round it and a crank below. Winding the crank lowers the
	/// glass; a bullet through it shatters it, and it stays open for the rest of the race.
	/// </summary>
	internal class SideWindow : MonoBehaviour
	{
		public int Side;
		public float Open;
		public bool Shattered;

		private RcBox box;
		private SpriteRenderer glass, shards;
		private SpriteRenderer[] frame;
		private WindowCrank crank;
		private Vector2 min, max;
		private bool announced;

		public bool IsOpen => Shattered || Open >= Mathf.Clamp01(Mod.OpenEnough.Value);

		// The glass is 4 units tall as drawn (32 px at 8 px a unit); it is stretched to the window.
		private const float GlassDrawnHeight = 4f;

		public static SideWindow Create(RcBox box, int side)
		{
			GameObject go = box.NewPart(box.Mount, side < 0 ? "RcxdWindowLeft" : "RcxdWindowRight", Vector3.zero);
			var w = go.AddComponent<SideWindow>();
			w.box = box;
			w.Side = side;
			w.glass = box.AddSprite(go.transform, "Glass", Art.GlassPane(), Vector3.zero);
			w.shards = box.AddSprite(go.transform, "Shards", Art.Shards(), Vector3.zero);
			w.shards.enabled = false;
			w.frame = new SpriteRenderer[3];
			for (int i = 0; i < 3; i++)
			{
				w.frame[i] = box.AddSprite(go.transform, "Frame" + i, Art.White(), Vector3.zero);
				w.frame[i].color = Art.Frame;
			}

			GameObject handle = box.NewPart(go.transform, "Crank", Vector3.zero);
			box.AddSprite(handle.transform, "Sprite", Art.Crank(0.9f), Vector3.zero);
			var hit = handle.AddComponent<InteriorCircleCollider>();
			hit.radius = 0.5f;
			hit.hitBoxExpand = 0.15f;
			hit.sortingLayer = 5;
			w.crank = handle.AddComponent<WindowCrank>();
			w.crank.window = w;
			return w;
		}

		/// <summary>Puts the window between two corners (mount space, either order) and the crank at <paramref name="crankAt"/>.</summary>
		public void Place(Vector2 a, Vector2 b, Vector2 crankAt)
		{
			min = Vector2.Min(a, b);
			max = Vector2.Max(a, b);
			float z = box.FrontZ;
			transform.localPosition = Vector3.zero;
			float width = max.x - min.x, height = max.y - min.y;
			float midX = (min.x + max.x) * 0.5f;
			glass.transform.localPosition = new Vector3(midX, min.y, z);
			shards.transform.localPosition = new Vector3(midX, min.y, z);
			shards.transform.localScale = new Vector3(width, height * 0.35f / GlassDrawnHeight, 1f);

			// The frame: the top, the bottom (the door's sill) and the inner edge. The outer edge is the edge of the screen.
			const float bar = 0.09f;
			float innerX = Side < 0 ? max.x : min.x;
			SetBar(frame[0], new Vector3(midX, max.y, z), new Vector2(width + bar, bar));
			SetBar(frame[1], new Vector3(midX, min.y, z), new Vector2(width + bar, bar * 1.6f));
			SetBar(frame[2], new Vector3(innerX, (min.y + max.y) * 0.5f, z), new Vector2(bar, height + bar));

			crank.ResetRestPose(new Vector3(crankAt.x, crankAt.y, z + 0.02f * Mathf.Sign(z)), Quaternion.identity);
			Refresh();
		}

		private static void SetBar(SpriteRenderer bar, Vector3 at, Vector2 size)
		{
			bar.transform.localPosition = at;
			bar.transform.localScale = new Vector3(size.x, size.y, 1f);
		}

		public string Describe() => $"x {min.x:0.00}..{max.x:0.00} y {min.y:0.00}..{max.y:0.00} crank {(Vector2)crank.transform.localPosition}";

		/// <summary>True if a point (mount space) is in the window's opening or past it, off the edge of the screen.</summary>
		public bool Contains(Vector3 local)
		{
			if (local.y < min.y || local.y > max.y)
			{
				return false;
			}
			return Side < 0 ? local.x <= max.x : local.x >= min.x;
		}

		/// <summary>Winds the window down by this many radians of crank.</summary>
		public void Wind(float radians)
		{
			if (Shattered)
			{
				return;
			}
			float turns = Mathf.Max(0.1f, Mod.CrankTurns.Value);
			Open = Mathf.Clamp01(Open + radians / (2f * Mathf.PI * turns));
			Refresh();
			if (IsOpen && !announced)
			{
				announced = true;
				if (Mod.DumpInfo.Value)
				{
					Mod.Log.LogInfo($"RCXD: {(Side < 0 ? "left" : "right")} window wound down far enough to throw through");
				}
			}
		}

		private void Refresh()
		{
			float height = max.y - min.y;
			float shown = Shattered ? 0f : height * (1f - Open);
			glass.enabled = shown > 0.01f;
			glass.transform.localScale = new Vector3(max.x - min.x, Mathf.Max(0.001f, shown) / GlassDrawnHeight, 1f);
			shards.enabled = Shattered;
		}

		/// <summary>True if this point on the screen is over the glass still standing in the window.</summary>
		public bool GlassOnScreen(Vector3 screen)
		{
			if (Shattered || !glass.enabled)
			{
				return false;
			}
			Camera cam = box.InteriorCamera;
			float top = min.y + (max.y - min.y) * (1f - Open);
			Vector3 a = cam.WorldToScreenPoint(box.Mount.TransformPoint(new Vector3(min.x, min.y, box.FrontZ)));
			Vector3 b = cam.WorldToScreenPoint(box.Mount.TransformPoint(new Vector3(max.x, top, box.FrontZ)));
			// The outer edge is the screen's edge: count a shot right at the edge too.
			float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x);
			if (Side < 0)
			{
				x0 = Mathf.Min(x0, 0f);
			}
			else
			{
				x1 = Mathf.Max(x1, Screen.width);
			}
			return screen.x >= x0 && screen.x <= x1 && screen.y >= Mathf.Min(a.y, b.y) && screen.y <= Mathf.Max(a.y, b.y);
		}

		/// <summary>Shot out: the glass is gone for the rest of the race, and the car takes a little damage.</summary>
		public void Shatter()
		{
			if (Shattered)
			{
				return;
			}
			Shattered = true;
			Refresh();
			SoundController.PlaySound2D(Sfx.Shatter, gameObject, 0.8f);
			CarLink car = Rig.First<CarLink>();
			float damage = Mathf.Max(0f, Mod.ShatterDamage.Value);
			if (car != null && damage > 0f)
			{
				car.TakeCrashDamage(damage, true, DamageKind.Other);
			}
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: {(Side < 0 ? "left" : "right")} window shot out, {damage} damage to the car");
			}
		}
	}

	/// <summary>
	/// A window crank. Grab it and circle the cursor round its boss: it turns with the hand, and every turn winds the window further
	/// down, whichever way it is turned. It never moves from its place.
	/// </summary>
	internal class WindowCrank : Grabbable
	{
		public SideWindow window;

		private float lastHand;
		private bool haveLast;
		private float sinceClick;

		protected override void Awake()
		{
			keepPhysicalCursorClose = false;
			isPhysicsControlled = false;
			base.Awake();
		}

		protected override void OnGrab()
		{
			haveLast = false;
		}

		protected override void StepPhysics(float dt)
		{
			Step();
		}

		protected override void StepDirect(float dt)
		{
			Step();
		}

		private void Step()
		{
			velocity = Vector2.zero;
			angularVelocity = 0f;
			if (!HandActive)
			{
				haveLast = false;
				return;
			}
			Vector2 arm = constrainedPoint - position;
			// Too close to the middle to tell which way the hand is going.
			if (arm.magnitude < 0.08f)
			{
				return;
			}
			float now = Mathf.Atan2(arm.y, arm.x);
			if (haveLast)
			{
				float delta = InteriorMath.DeltaAngleRad(lastHand, now);
				angle += delta;
				if (window != null)
				{
					window.Wind(Mathf.Abs(delta));
				}
				sinceClick += Mathf.Abs(delta);
				if (sinceClick >= Mathf.PI / 2f)
				{
					sinceClick = 0f;
					if (window != null && !window.Shattered && window.Open < 1f)
					{
						SoundController.PlaySound2D(Sfx.Click, gameObject, 0.5f);
					}
				}
			}
			lastHand = now;
			haveLast = true;
		}
	}

	/// <summary>
	/// The RC car in the cockpit. It sits stuck in its crate until it is pulled out, then it is carried like a magazine. Let go over
	/// an open window (or thrown into one) it goes out; against closed glass it bounces back; dropped anywhere else it goes back
	/// into its crate.
	/// </summary>
	internal class RcToy : FallingObject
	{
		private RcBox box;
		private Vector3 rest;
		private float freeSince = -1f;
		private float lastThunk;

		public void Setup(RcBox owner, Vector3 restPosition)
		{
			box = owner;
			rest = restPosition;
			isPhysicsControlled = false;
			keepPhysicalCursorClose = false;
			gravity = new Vector2(0f, -14f);
			softAngleLock = true;
			angleLockSpring = 6f;
			angleLockDampen = 4f;
			dragTiltPerSpeed = 0.04f;
			maxDragTilt = 0.6f;
			releasedDamping = 0.3f;
			directSpeedKeptOnRelease = 1f;
			handSpringForce = 1f;
			stuckSpring = 4f;
			breakOffForce = 0.25f;
			ResetRestPose(rest, Quaternion.identity);
			Stick();
		}

		protected override void Update()
		{
			base.Update();
			if (box == null || stuck)
			{
				freeSince = -1f;
				return;
			}
			if (IsGrabbed)
			{
				freeSince = -1f;
				return;
			}
			if (freeSince < 0f)
			{
				freeSince = Time.unscaledTime;
			}

			SideWindow window = box.WindowAt(transform.position);
			if (window != null)
			{
				if (window.IsOpen && RcBox.RaceLive())
				{
					box.Launch(this, window, velocity.magnitude);
					return;
				}
				// Closed glass: knock back off it.
				velocity.x = -window.Side * Mathf.Max(2f, Mathf.Abs(velocity.x) * 0.4f);
				position.x -= window.Side * 0.15f;
				if (Time.unscaledTime - lastThunk > 0.3f)
				{
					lastThunk = Time.unscaledTime;
					SoundController.PlaySound2D(Sfx.Thunk, gameObject, 0.5f);
				}
			}

			if (Time.unscaledTime - freeSince > 1.5f || position.y < rest.y - 6f)
			{
				BackInTheBox();
			}
		}

		private void BackInTheBox()
		{
			freeSince = -1f;
			velocity = Vector2.zero;
			angularVelocity = 0f;
			ResetRestPose(rest, Quaternion.identity);
			Stick();
		}
	}
}
