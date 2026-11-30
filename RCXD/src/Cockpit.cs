using HalfGripTools;
using UnityEngine;

namespace Rcxd
{
	/// <summary>
	/// What the item fits into the cockpit. The game puts one of these on a module mount at the start of each race (it is the
	/// item's interior prefab). It builds the crate with the RC car in it. The windows are Slap Pack's: a
	/// <see cref="WindowThrow"/> on the toy says when it has gone out of one of its wound-down door windows, where and how fast.
	/// </summary>
	internal class RcBox : MonoBehaviour
	{
		private const float BoxWidth = 1.8f;
		private const float ToyWidth = 1.3f;
		private const float RespawnSeconds = 2.5f;

		internal Transform Mount;
		private Material spriteMaterial;
		private int sortingLayerId;
		private int interiorLayer;
		private float frontZ = -0.15f;

		private RcToy toy;
		private Vector3 toyRest;
		private int carsLeft;
		private float respawnAt = -1f;
		private bool ready;
		private bool summoning;

		/// <summary>Thrown out of a window (Slap Pack's), or else sent out ahead of the car with a right-click.</summary>
		internal bool ByWindow;

		/// <summary>Right now there are no windows to throw it from: Slap Pack isn't fitted to this car (a custom body like the
		/// Dacia, or its windows switched off), so a right-click sends it out instead.</summary>
		private bool NoWindowsNow => !ByWindow || SlapPack.Windows().Count == 0;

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
			SlapPack.Forget();
			ByWindow = Mod.Launch.Value != LaunchMode.RightClick && SlapPack.Installed;
			if (Mod.Launch.Value == LaunchMode.Throw && !ByWindow)
			{
				Mod.Log.LogWarning("RCXD: Launch is set to Throw, but Slap Pack is not installed (or is a version RCXD can't read): right-click the RC car instead");
			}
			else if (!ByWindow && Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo("RCXD: " + (SlapPack.Installed ? "Launch is set to RightClick" : "Slap Pack isn't installed") + ": right-click the RC car to send it out in front of your car");
			}
			try
			{
				Build();
				ready = true;
			}
			catch (System.Exception e)
			{
				Mod.Log.LogWarning("RCXD: could not build the box: " + e);
			}
		}

		private void Build()
		{
			// The cockpit's sprites share a material, sorting layer and render layer. Ours copy one of them so they are lit and
			// drawn by the interior camera like the rest.
			SpriteRenderer like = null;
			Transform interior = Mount.parent != null ? Mount.parent : Mount.root;
			foreach (SpriteRenderer sr in interior.GetComponentsInChildren<SpriteRenderer>(true))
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
			// Our parts sit a little in front of the dash, towards the interior camera.
			foreach (Camera cam in Mount.root.GetComponentsInChildren<Camera>(true))
			{
				if (cam.name == "InteriorCamera")
				{
					Vector3 toCamera = Mount.InverseTransformDirection(cam.transform.position - Mount.position);
					frontZ = toCamera.z < 0f ? -0.15f : 0.15f;
				}
			}

			transform.localPosition = new Vector3(0f, 0.15f, frontZ * 0.5f);
			transform.localRotation = Quaternion.identity;
			transform.localScale = Vector3.one;
			AddSprite(transform, "Crate", Art.Box(BoxWidth), Vector3.zero);
			toyRest = new Vector3(0f, 0.9f, frontZ);

			carsLeft = Mathf.Max(0, Mod.CarsPerRace.Value);
			if (carsLeft > 0)
			{
				SpawnToy();
			}
			// The game's refill boxes on the road: an empty crate takes one and summons a new car. The crate counts as an "other"
			// item, so it's offered the boxes that top up everything or a random item, not the ammo or health ones.
			EffectCharge.Listen(this, EffectKind.Other, Refill);
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: box on mount '{Mount.name}', sprite material '{(spriteMaterial ? spriteMaterial.name : "default")}', {carsLeft} car(s), {(ByWindow ? "thrown out of a door window (Slap Pack), or right-clicked on a car Slap Pack skips" : "sent out by right-click")}");
			}
		}

		/// <summary>A sprite in the cockpit, drawn like the cockpit's own.</summary>
		private SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Vector3 localPosition)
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

		// A refill box: a new car if the crate is empty. Returns how much of the refill it took (1, or 0 to leave it for others).
		private float Refill(float fraction)
		{
			if (!ready || !Mod.RefillBoxes.Value || fraction <= 0f || toy != null || summoning || respawnAt >= 0f || !RaceLive())
			{
				return 0f;
			}
			carsLeft++;
			Summon();
			Signals.Emit(new EffectRecharged { kind = EffectKind.Other, amount = 1f });
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: a refill box summoned a new RC car, {carsLeft} left");
			}
			return 1f;
		}

		/// <summary>The car rises out of the crate in a burst of fire, and can be grabbed once it's fully there.</summary>
		private void Summon()
		{
			SpawnToy();
			if (toy == null)
			{
				return;
			}
			summoning = true;
			toy.canBeGrabbed = false;
			SoundController.PlaySound2D(Sfx.Summon, gameObject, 0.8f);
			StartCoroutine(SummonFire(toy));
		}

		private System.Collections.IEnumerator SummonFire(RcToy made)
		{
			const float Seconds = 1.1f;
			Sprite[] frames = Art.Flames(0.5f);
			// Five tongues of fire across the crate, alternately behind and in front of the car.
			var fire = new SpriteRenderer[5];
			for (int i = 0; i < fire.Length; i++)
			{
				float x = Mathf.Lerp(-0.72f, 0.72f, i / (fire.Length - 1f));
				float z = i % 2 == 0 ? frontZ * 1.4f : frontZ * 0.6f;
				fire[i] = AddSprite(transform, "Summon fire", frames[i % frames.Length], new Vector3(x, 0.55f, z));
			}
			Transform look = made != null ? made.transform.Find("Sprite") : null;
			SpriteRenderer lookRenderer = look != null ? look.GetComponent<SpriteRenderer>() : null;
			float t = 0f;
			while (t < Seconds)
			{
				t += Time.deltaTime;
				float k = Mathf.Clamp01(t / Seconds);
				// The fire: up fast, flickering, then dying down.
				float height = Mathf.Sin(Mathf.Clamp01(k * 1.25f) * Mathf.PI);
				int frame = Mathf.FloorToInt(t * 14f);
				for (int i = 0; i < fire.Length; i++)
				{
					if (fire[i] == null)
					{
						continue;
					}
					fire[i].sprite = frames[(frame + i) % frames.Length];
					float flicker = 0.85f + 0.15f * Mathf.Sin(t * 31f + i * 2.1f);
					fire[i].transform.localScale = new Vector3(1f + 0.15f * (i % 2), Mathf.Max(0.01f, height * flicker * (1.4f + 0.3f * (i % 3))), 1f);
				}
				// The car: comes up out of the flames, charred black, glowing, then its own colours, with a little bounce.
				if (look != null)
				{
					float grow = Mathf.Clamp01((k - 0.25f) / 0.45f);
					float s = grow <= 0f ? 0.01f : 1f + 0.18f * Mathf.Sin(grow * Mathf.PI) * (1f - grow);
					look.localScale = Vector3.one * Mathf.Max(0.01f, grow < 1f ? Mathf.SmoothStep(0f, 1f, grow) * s : 1f);
					look.localPosition = new Vector3(0f, -0.35f * (1f - Mathf.SmoothStep(0f, 1f, grow)), 0f);
					if (lookRenderer != null)
					{
						float burn = Mathf.Clamp01(1f - (k - 0.45f) / 0.5f);
						lookRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.25f), burn);
					}
				}
				yield return null;
			}
			foreach (SpriteRenderer f in fire)
			{
				if (f != null)
				{
					Destroy(f.gameObject);
				}
			}
			if (look != null)
			{
				look.localScale = Vector3.one;
				look.localPosition = Vector3.zero;
			}
			if (lookRenderer != null)
			{
				lookRenderer.color = Color.white;
			}
			summoning = false;
		}

		private void SpawnToy()
		{
			var go = new GameObject("RcToy");
			go.layer = interiorLayer;
			go.transform.SetParent(transform, false);
			go.transform.localPosition = toyRest;
			AddSprite(go.transform, "Sprite", Art.Toy(ToyWidth), Vector3.zero);
			var hit = go.AddComponent<InteriorSquareCollider>();
			hit.width = ToyWidth;
			hit.height = ToyWidth * 13f / 24f;
			hit.hitBoxExpand = 0.15f;
			hit.sortingLayer = 5;
			RcToy made = go.AddComponent<RcToy>();
			made.Setup(toyRest);
			made.Box = this;
			toy = made;
			if (ByWindow)
			{
				// Out of a wound-down door window.
				WindowThrow watch = go.AddComponent<WindowThrow>();
				watch.Item = made;
				watch.OnThrown = (window, at, velocity) => Launch(made, window, at, velocity);
			}
		}

		private void Update()
		{
			if (!ready)
			{
				return;
			}
			if (toy != null)
			{
				toy.canBeGrabbed = RaceLive() && !summoning;
			}
			if (respawnAt >= 0f && Time.time >= respawnAt)
			{
				respawnAt = -1f;
				Summon();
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

		/// <summary>The toy went out of the car: it becomes an RC car on the road there.</summary>
		private void Launch(RcToy thrown, string pane, Vector3 at, Vector3 velocity)
		{
			if (thrown == null || thrown != toy)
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
			RcCar.Spawn(at, velocity);
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: out through the {pane}, {carsLeft} left");
			}
		}

		/// <summary>Without windows to throw it from (no Slap Pack, or a body it skips): a right-click on the toy sends it out on the road just ahead
		/// of the car, going a little faster than you.</summary>
		internal void RightClicked(RcToy clicked)
		{
			if (!NoWindowsNow || clicked == null || clicked != toy || summoning || !RaceLive())
			{
				return;
			}
			CarControllerNew car = RcCar.PlayerCar();
			if (car == null)
			{
				return;
			}
			Vector3 forward = car.transform.forward;
			Vector3 carVelocity = car.rb != null ? car.rb.linearVelocity : Vector3.zero;
			Vector3 at = car.transform.position + forward * 7f + Vector3.up * 1f;
			Launch(clicked, "front of the car (right-click)", at, carVelocity + forward * 8f);
		}

		/// <summary>Takes everything the box made out of the cockpit (mods switching off).</summary>
		internal void Remove()
		{
			Destroy(gameObject);
		}

		private void OnDestroy()
		{
			track = null;
		}
	}

	/// <summary>
	/// The RC car in the cockpit. It sits stuck in its crate until it is pulled out, then it is carried like a magazine. The
	/// <see cref="WindowThrow"/> watches it for a throw out of an open door window; dropped anywhere else, it goes back into its crate.
	/// </summary>
	internal class RcToy : FallingObject
	{
		internal RcBox Box;
		private Vector3 rest;
		private float freeSince = -1f;

		public void Setup(Vector3 restPosition)
		{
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

		// The game's hand sends right-clicks to what it holds or hovers over.
		protected override void OnRightClick()
		{
			base.OnRightClick();
			if (Box != null)
			{
				Box.RightClicked(this);
			}
		}

		protected override void Update()
		{
			base.Update();
			if (stuck || IsGrabbed)
			{
				freeSince = -1f;
				return;
			}
			if (freeSince < 0f)
			{
				freeSince = Time.unscaledTime;
			}
			// Long enough to sail off the top of the screen and fall back, or to drop past the dash: back in the crate.
			if (Time.unscaledTime - freeSince > 2f || position.y < rest.y - 8f)
			{
				freeSince = -1f;
				velocity = Vector2.zero;
				angularVelocity = 0f;
				ResetRestPose(rest, Quaternion.identity);
				Stick();
			}
		}
	}
}
