using HalfGripTools;
using UnityEngine;
using WindshieldFramework.Shim;

namespace Rcxd
{
	/// <summary>
	/// What the item fits into the cockpit. The game puts one of these on a module mount at the start of each race (it is the
	/// item's interior prefab). It builds the crate with the RC car in it. The windows are the Windshield Framework's: the toy is
	/// registered with it as a throwable, and the framework says when it has gone out of the car, where and how fast.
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
			if (!Windshield.Available)
			{
				Mod.Log.LogError("RCXD: the Windshield Framework is not installed (or is another version), so the RC car cannot be thrown");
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
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: box on mount '{Mount.name}', sprite material '{(spriteMaterial ? spriteMaterial.name : "default")}', {carsLeft} car(s), windows {(Windshield.Available ? "from the Windshield Framework" : "MISSING")}");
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
			toy = made;
			// Out of a side window, over the shoulder through the rear window, or dropped through the rear-view mirror.
			Windshield.RegisterThrowable(made, "side,toss,mirror", 0f, (pane, at, velocity) => Launch(made, pane, at, velocity));
		}

		private void Update()
		{
			if (!ready)
			{
				return;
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

		/// <summary>The framework says the toy went out of the car: it becomes an RC car on the road there.</summary>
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
				Mod.Log.LogInfo($"RCXD: thrown out through the {pane}, {carsLeft} left");
			}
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
	/// Windshield Framework watches it for a throw out of an open window; dropped anywhere else, it goes back into its crate.
	/// </summary>
	internal class RcToy : FallingObject
	{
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
