using System.Collections.Generic;
using UnityEngine;

namespace Rcxd
{
	/// <summary>
	/// The RC car once it is out of the window. It flies a short arc to the road, then drives itself: at the nearest enemy driver
	/// in range (leading them a little), or down the track until one comes into range. It goes off on contact with any car, yours
	/// included once it has been out for <see cref="Mod.ArmTime"/>, and wrecks everything in the blast. It has 1 HP: one bullet
	/// from any gun stops it.
	///
	/// It is not a physics body. It moves itself along the ground with ray casts, so it cannot be knocked about or get stuck on a
	/// car's collider, and it never touches the game's physics layers. Shots find it through <see cref="HitBy"/>.
	/// </summary>
	internal class RcCar : MonoBehaviour
	{
		public static readonly List<RcCar> Live = new List<RcCar>();

		private const float Gravity = 30f;
		private const float CloseIn = 30f;

		private static readonly RaycastHit[] hits = new RaycastHit[24];
		private static readonly Collider[] overlaps = new Collider[32];

		private float length;
		private Vector3 velocity;
		private Vector3 heading;
		private float speed;
		private Vector3 groundNormal = Vector3.up;
		private bool grounded;
		private float airTime;
		private float age;
		private bool spent;

		private TrackManager track;
		private PathManager path;
		private int pathIndex = -1;
		private EnemyController target;
		private float retargetAt;
		private Transform[] wheels;
		private AudioSource motor;

		/// <summary>Throws a new RC car out of the player's car, on its left (-1) or right (1). <paramref name="flick"/> is how fast the toy was moving.</summary>
		public static void Spawn(int side, float flick)
		{
			CarControllerNew player = PlayerCar();
			if (player == null)
			{
				Mod.Log.LogWarning("RCXD: no player car found to throw the RC car out of");
				return;
			}
			Transform car = player.transform;
			Vector3 carVelocity = player.rb != null ? player.rb.linearVelocity : Vector3.zero;
			float len = Mathf.Max(0.3f, Mod.Size.Value);

			var go = new GameObject("RCXD");
			go.transform.position = car.position + car.right * (side * 3.4f) + car.up * 1.4f;
			go.transform.rotation = Quaternion.LookRotation(car.forward, Vector3.up);
			var rc = go.AddComponent<RcCar>();
			rc.length = len;
			rc.velocity = carVelocity + car.right * (side * (5f + Mathf.Clamp(flick, 0f, 20f) * 0.4f)) + Vector3.up * 3f;
			rc.heading = Flat(car.forward, Vector3.up);
			rc.speed = Vector3.Dot(carVelocity, rc.heading);
			rc.track = Object.FindFirstObjectByType<TrackManager>();
			rc.Build();
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: out on the road at {go.transform.position}, {carVelocity.magnitude:0} u/s, {(rc.track != null ? rc.track.Enemies.Count : 0)} enemies in the race");
			}
		}

		private static CarControllerNew cachedPlayer;

		private static CarControllerNew PlayerCar()
		{
			if (cachedPlayer != null && cachedPlayer.isActiveAndEnabled)
			{
				return cachedPlayer;
			}
			foreach (CarControllerNew cc in Object.FindObjectsByType<CarControllerNew>(FindObjectsSortMode.None))
			{
				if (cc.isPlayer)
				{
					return cachedPlayer = cc;
				}
			}
			return null;
		}

		private static Vector3 Flat(Vector3 v, Vector3 normal)
		{
			Vector3 f = Vector3.ProjectOnPlane(v, normal);
			return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.ProjectOnPlane(Vector3.forward, normal).normalized;
		}

		private void OnEnable() => Live.Add(this);

		private void OnDisable() => Live.Remove(this);

		// --- The model -------------------------------------------------------------------------------------------------------

		private void Build()
		{
			float L = length;
			Transform model = new GameObject("Model").transform;
			model.SetParent(transform, false);

			Color body = Art.Red, trim = Art.RedDark, black = Art.Black;
			Models.Box(model, new Vector3(0f, 0.30f * L, 0f), new Vector3(0.55f * L, 0.22f * L, L), body);
			Models.Box(model, new Vector3(0f, 0.47f * L, -0.08f * L), new Vector3(0.42f * L, 0.14f * L, 0.42f * L), trim);
			// Horns, swept back
			Transform hornL = Models.Box(model, new Vector3(-0.15f * L, 0.58f * L, 0.02f * L), new Vector3(0.05f * L, 0.14f * L, 0.05f * L), Art.Light);
			Transform hornR = Models.Box(model, new Vector3(0.15f * L, 0.58f * L, 0.02f * L), new Vector3(0.05f * L, 0.14f * L, 0.05f * L), Art.Light);
			hornL.localRotation = Quaternion.Euler(-30f, 0f, 20f);
			hornR.localRotation = Quaternion.Euler(-30f, 0f, -20f);
			// Glowing eyes for headlights, drawn without lighting so they glow at night
			Models.Box(model, new Vector3(-0.14f * L, 0.33f * L, 0.501f * L), new Vector3(0.1f * L, 0.06f * L, 0.01f * L), Art.Eye, glow: true);
			Models.Box(model, new Vector3(0.14f * L, 0.33f * L, 0.501f * L), new Vector3(0.1f * L, 0.06f * L, 0.01f * L), Art.Eye, glow: true);
			// Antenna
			Models.Box(model, new Vector3(0.2f * L, 0.6f * L, -0.4f * L), new Vector3(0.02f * L, 0.4f * L, 0.02f * L), Art.Grey);

			float r = 0.17f * L;
			wheels = new Transform[4];
			int i = 0;
			foreach (float x in new[] { -0.3f, 0.3f })
			{
				foreach (float z in new[] { -0.32f, 0.32f })
				{
					wheels[i++] = Models.Wheel(model, new Vector3(x * L, r, z * L), r, 0.14f * L, black);
				}
			}

			var trail = gameObject.AddComponent<TrailRenderer>();
			trail.time = 0.35f;
			trail.startWidth = 0.25f * L;
			trail.endWidth = 0f;
			trail.sharedMaterial = Models.Glow;
			trail.startColor = new Color(0.9f, 0.1f, 0.05f, 0.7f);
			trail.endColor = new Color(0.3f, 0f, 0f, 0f);
			trail.minVertexDistance = 0.3f;

			motor = gameObject.AddComponent<AudioSource>();
			motor.clip = Sfx.Motor;
			motor.loop = true;
			motor.spatialBlend = 1f;
			motor.minDistance = 4f;
			motor.maxDistance = 150f;
			motor.rolloffMode = AudioRolloffMode.Linear;
			motor.volume = 0.45f;
			AudioSource like = AnyEnemyAudio();
			if (like != null)
			{
				motor.outputAudioMixerGroup = like.outputAudioMixerGroup;
			}
			motor.Play();
		}

		private AudioSource AnyEnemyAudio()
		{
			if (track == null)
			{
				return null;
			}
			foreach (EnemyController e in track.Enemies)
			{
				if (e != null && e.audioSource != null)
				{
					return e.audioSource;
				}
			}
			return null;
		}

		// --- Driving ---------------------------------------------------------------------------------------------------------

		private void Update()
		{
			if (spent)
			{
				return;
			}
			float dt = Time.deltaTime;
			if (dt <= 0f)
			{
				return;
			}
			age += dt;
			Vector3 from = transform.position;

			if (grounded)
			{
				Drive(dt);
			}
			else
			{
				Fly(dt);
			}
			if (spent)
			{
				return;
			}

			if (CheckContact(from, transform.position))
			{
				return;
			}
			if (age >= Mod.Lifetime.Value)
			{
				Explode(transform.position, null);
				return;
			}
			if (airTime > 6f || transform.position.y < -2000f)
			{
				Mod.Log.LogInfo("RCXD: fell out of the world");
				Destroy(gameObject);
				return;
			}

			float spin = speed / Mathf.Max(0.01f, 0.17f * length) * Mathf.Rad2Deg * dt;
			foreach (Transform w in wheels)
			{
				w.Rotate(Vector3.right, spin, Space.Self);
			}
			if (motor != null)
			{
				motor.pitch = 0.7f + 1.4f * Mathf.Clamp01(speed / Mathf.Max(1f, Mod.MaxSpeed.Value));
			}
		}

		private void Fly(float dt)
		{
			airTime += dt;
			velocity += Vector3.down * (Gravity * dt);
			Vector3 step = velocity * dt;
			Vector3 pos = transform.position;
			if (Ground(pos + Vector3.up * 0.3f, step + Vector3.down * 0.4f, step.magnitude + 0.7f, out RaycastHit hit) && hit.normal.y > 0.45f)
			{
				// Landed: keep the speed along the ground and drive on.
				grounded = true;
				airTime = 0f;
				groundNormal = hit.normal;
				transform.position = hit.point;
				Vector3 along = Vector3.ProjectOnPlane(velocity, hit.normal);
				if (along.sqrMagnitude > 1f)
				{
					heading = along.normalized;
				}
				speed = Mathf.Max(0f, Vector3.Dot(velocity, heading));
				transform.rotation = Quaternion.LookRotation(heading, groundNormal);
				return;
			}
			transform.position = pos + step;
			if (velocity.sqrMagnitude > 0.1f)
			{
				transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Flat(velocity, Vector3.up), Vector3.up), dt * 4f);
			}
		}

		private void Drive(float dt)
		{
			Vector3 pos = transform.position;
			Vector3 aim = AimPoint(pos, out bool homing);
			Vector3 want = Flat(aim - pos, groundNormal);
			float rate = Mod.TurnRate.Value * (homing && (aim - pos).sqrMagnitude < CloseIn * CloseIn ? 2f : 1f);
			heading = Vector3.RotateTowards(heading, want, rate * Mathf.Deg2Rad * dt, 0f);
			heading = Flat(heading, groundNormal);
			speed = Mathf.MoveTowards(speed, Mod.MaxSpeed.Value, Mod.Acceleration.Value * dt);

			// A wall ahead: slide along it rather than through it.
			float stepLength = speed * dt;
			Vector3 eye = pos + groundNormal * (0.3f * length);
			if (Ground(eye, heading, stepLength + 0.5f * length, out RaycastHit wall) && wall.normal.y < 0.5f)
			{
				heading = Flat(Vector3.ProjectOnPlane(heading, wall.normal), groundNormal);
				speed *= 0.6f;
				stepLength = speed * dt;
			}

			Vector3 next = pos + heading * stepLength;
			if (Ground(next + groundNormal * 2.5f, -groundNormal, 5f, out RaycastHit ground) && ground.normal.y > 0.3f)
			{
				groundNormal = Vector3.Slerp(groundNormal, ground.normal, Mathf.Clamp01(dt * 15f)).normalized;
				transform.position = ground.point;
				transform.rotation = Quaternion.LookRotation(heading, groundNormal);
				velocity = heading * speed;
			}
			else
			{
				// Off a ledge or a jump: fly on.
				grounded = false;
				velocity = heading * speed;
				transform.position = next;
			}
		}

		/// <summary>The point to drive at: the nearest live enemy in range, led by its speed, or else the track ahead.</summary>
		private Vector3 AimPoint(Vector3 pos, out bool homing)
		{
			if (Time.time >= retargetAt || (target != null && !target.alive))
			{
				retargetAt = Time.time + 0.25f;
				EnemyController was = target;
				target = Nearest(pos);
				if (target != was && target != null && Mod.DumpInfo.Value)
				{
					Mod.Log.LogInfo($"RCXD: hunting '{target.name}' {Vector3.Distance(pos, Where(target)):0} away");
				}
			}
			if (target != null)
			{
				homing = true;
				Vector3 at = Where(target);
				Rigidbody rb = target.carController != null ? target.carController.rb : null;
				if (rb != null)
				{
					float lead = Mathf.Clamp(Vector3.Distance(pos, at) / Mathf.Max(10f, speed), 0f, 1.2f);
					at += rb.linearVelocity * lead;
				}
				return at;
			}
			homing = false;
			return TrackAhead(pos);
		}

		private static Vector3 Where(EnemyController e) => e.carController != null ? e.carController.transform.position : e.transform.position;

		private EnemyController Nearest(Vector3 pos)
		{
			if (track == null)
			{
				track = Object.FindFirstObjectByType<TrackManager>();
				if (track == null)
				{
					return null;
				}
			}
			EnemyController best = null;
			float bestDistance = Mod.SeekRange.Value * Mod.SeekRange.Value;
			foreach (EnemyController e in track.Enemies)
			{
				if (e == null || !e.alive || !e.isActiveAndEnabled)
				{
					continue;
				}
				float d = (Where(e) - pos).sqrMagnitude;
				if (d < bestDistance)
				{
					bestDistance = d;
					best = e;
				}
			}
			return best;
		}

		/// <summary>A point some way down the racing line from here, the way the race goes.</summary>
		private Vector3 TrackAhead(Vector3 pos)
		{
			if (path == null)
			{
				if (track != null)
				{
					foreach (EnemyController e in track.Enemies)
					{
						if (e != null && e.pathManager != null)
						{
							path = e.pathManager;
							break;
						}
					}
				}
				if (path == null)
				{
					path = Object.FindFirstObjectByType<PathManager>();
				}
			}
			List<Vector3> points = path != null ? path.sampledPoints : null;
			if (points == null || points.Count < 2)
			{
				return pos + heading * 50f;
			}
			pathIndex = pathIndex < 0 ? path.GetClosestPointIndex(pos) : path.GetClosestPointIndex(pos, pathIndex);
			int n = points.Count;
			int i = Mathf.Clamp(pathIndex, 0, n - 1);
			float ahead = 0f, want = Mathf.Max(20f, speed * 0.4f);
			Vector3 p = points[i];
			for (int k = 0; k < n && ahead < want; k++)
			{
				int j = (i + 1) % n;
				ahead += Vector3.Distance(points[i], points[j]);
				i = j;
				p = points[i];
			}
			return p;
		}

		/// <summary>A ray cast that only sees the world: no cars, no triggers, nothing of ours.</summary>
		private bool Ground(Vector3 from, Vector3 direction, float distance, out RaycastHit best)
		{
			best = default;
			if (direction.sqrMagnitude < 1e-8f)
			{
				return false;
			}
			int count = Physics.RaycastNonAlloc(from, direction.normalized, hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
			bool found = false;
			for (int i = 0; i < count; i++)
			{
				Collider c = hits[i].collider;
				if (c == null || c.GetComponentInParent<CarControllerNew>() != null || c.GetComponentInParent<EnemyController>() != null)
				{
					continue;
				}
				if (!found || hits[i].distance < best.distance)
				{
					best = hits[i];
					found = true;
				}
			}
			return found;
		}

		// --- Hitting things ----------------------------------------------------------------------------------------------------

		private bool CheckContact(Vector3 from, Vector3 to)
		{
			float radius = 0.6f * length;
			Vector3 lift = transform.up * (0.3f * length);
			Vector3 step = to - from;
			int count = step.sqrMagnitude > 1e-6f
				? Physics.SphereCastNonAlloc(from + lift, radius, step.normalized, hits, step.magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore)
				: 0;
			for (int i = 0; i < count; i++)
			{
				if (Touches(hits[i].collider, hits[i].point))
				{
					return true;
				}
			}
			int inside = Physics.OverlapSphereNonAlloc(to + lift, radius, overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < inside; i++)
			{
				if (Touches(overlaps[i], to))
				{
					return true;
				}
			}
			return false;
		}

		private bool Touches(Collider c, Vector3 at)
		{
			if (c == null)
			{
				return false;
			}
			EnemyController enemy = c.GetComponentInParent<EnemyController>();
			if (enemy != null && enemy.alive)
			{
				Explode(at, enemy);
				return true;
			}
			CarControllerNew car = c.GetComponentInParent<CarControllerNew>();
			if (car != null && car.isPlayer && age >= Mod.ArmTime.Value)
			{
				Explode(at, null);
				return true;
			}
			return false;
		}

		/// <summary>The box a bullet has to pass through to hit it: a bit bigger than the car, which is tiny.</summary>
		public bool HitBy(Ray ray, float before)
		{
			if (spent)
			{
				return false;
			}
			var bounds = new Bounds(transform.position + transform.up * (0.3f * length), Vector3.one * (1.2f * length));
			return bounds.IntersectRay(ray, out float d) && d <= before;
		}

		/// <summary>One bullet from any gun: it has 1 HP.</summary>
		public void Shot()
		{
			if (spent)
			{
				return;
			}
			if (Mod.ShotDetonates.Value)
			{
				Explode(transform.position, null);
				return;
			}
			spent = true;
			Vector3 at = transform.position + Vector3.up * (0.3f * length);
			Models.Blast(at, length * 1.5f, small: true);
			SoundController.PlaySoundAtPosition(Sfx.Pop, at, 0.9f, 10f, 300f);
			TextController.EnqueueRandomText(1f, "RC DOWN", "EXORCISED");
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: shot dead at {at}");
			}
			Destroy(gameObject);
		}

		private static readonly List<EnemyController> hurt = new List<EnemyController>();

		private void Explode(Vector3 at, EnemyController struck)
		{
			if (spent)
			{
				return;
			}
			spent = true;
			float radius = Mathf.Max(0.5f, Mod.BlastRadius.Value);
			Models.Blast(at, radius, small: false);
			AudioClip clip = null;
			if (track != null)
			{
				foreach (EnemyController e in track.Enemies)
				{
					if (e != null && e.destroySound != null)
					{
						clip = e.destroySound;
						break;
					}
				}
			}
			SoundController.PlaySoundAtPosition(clip != null ? clip : Sfx.Boom, at, 1f, 40f, 800f);

			hurt.Clear();
			bool playerHurt = false;
			int count = Physics.OverlapSphereNonAlloc(at, radius, overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
			var shoved = new HashSet<Rigidbody>();
			for (int i = 0; i < count; i++)
			{
				Collider c = overlaps[i];
				if (c == null)
				{
					continue;
				}
				Rigidbody body = c.attachedRigidbody;
				if (body != null && !body.isKinematic && shoved.Add(body))
				{
					body.AddExplosionForce(body.mass * 14f, at, radius * 1.5f, 0.8f, ForceMode.Impulse);
				}
				EnemyController enemy = c.GetComponentInParent<EnemyController>();
				if (enemy != null)
				{
					Hurt(enemy, c.ClosestPoint(at), at);
					continue;
				}
				CarControllerNew car = c.GetComponentInParent<CarControllerNew>();
				if (car != null && car.isPlayer && !playerHurt)
				{
					playerHurt = true;
					CarLink link = car.carLink != null ? car.carLink : Rig.First<CarLink>();
					if (link != null)
					{
						link.TakeCrashDamage(Mod.PlayerDamage.Value, true, DamageKind.Other);
					}
				}
			}
			if (struck != null)
			{
				Hurt(struck, at, at);
			}
			if (Mod.DumpInfo.Value)
			{
				Mod.Log.LogInfo($"RCXD: blast at {at} after {age:0.0}s: {hurt.Count} enemies hit{(playerHurt ? ", and your car" : "")}");
			}
			hurt.Clear();

			if (Shaker.instance != null && Camera.main != null)
			{
				float near = Mathf.Clamp01(1f - Vector3.Distance(Camera.main.transform.position, at) / (radius * 12f));
				if (near > 0f)
				{
					Shaker.instance.Shake(1f + 4f * near, 5f, 0.01f, 1.2f, 2);
				}
			}
			Destroy(gameObject);
		}

		private static void Hurt(EnemyController enemy, Vector3 point, Vector3 centre)
		{
			if (!enemy.alive || hurt.Contains(enemy))
			{
				return;
			}
			hurt.Add(enemy);
			Vector3 away = point - centre;
			Vector3 normal = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.up;
			enemy.TakeDamage(Mod.EnemyDamage.Value, point, normal, DamageMarkKind.Impact, -1f, null, true);
		}
	}
}
