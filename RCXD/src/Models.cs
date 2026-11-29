using System.Collections.Generic;
using UnityEngine;

namespace Rcxd
{
	/// <summary>
	/// The RC car's 3D parts and the blast, built from code. Solid parts use the first of the render pipeline's own shaders that
	/// the game ships; the eyes, trail and fire use the plain sprite shader, which every build has (the RPG mod uses it too).
	/// </summary>
	internal static class Models
	{
		private static readonly Dictionary<Color32, Material> solids = new Dictionary<Color32, Material>();
		private static Shader solidShader;
		private static bool shaderLogged;
		private static Material glow, puff;
		private static Mesh cube, cylinder;

		private static Shader SolidShader()
		{
			if (solidShader == null)
			{
				foreach (string name in new[] { "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Sprites/Default" })
				{
					solidShader = Shader.Find(name);
					if (solidShader != null)
					{
						break;
					}
				}
				if (!shaderLogged)
				{
					shaderLogged = true;
					Mod.Log.LogInfo("RCXD: RC car parts drawn with shader " + (solidShader != null ? solidShader.name : "NONE"));
				}
			}
			return solidShader;
		}

		private static Material Solid(Color32 colour)
		{
			if (!solids.TryGetValue(colour, out Material m) || m == null)
			{
				m = new Material(SolidShader()) { name = "RCXD solid", hideFlags = HideFlags.HideAndDontSave };
				Color c = colour;
				if (m.HasProperty("_BaseColor"))
				{
					m.SetColor("_BaseColor", c);
				}
				if (m.HasProperty("_Color"))
				{
					m.SetColor("_Color", c);
				}
				if (m.HasProperty("_Smoothness"))
				{
					m.SetFloat("_Smoothness", 0.35f);
				}
				solids[colour] = m;
			}
			return m;
		}

		/// <summary>Unlit, coloured by the mesh's vertex colours: the eyes and the trail.</summary>
		public static Material Glow
		{
			get
			{
				if (glow == null)
				{
					glow = new Material(Shader.Find("Sprites/Default")) { name = "RCXD glow", hideFlags = HideFlags.HideAndDontSave };
				}
				return glow;
			}
		}

		private static Material Puff
		{
			get
			{
				if (puff == null)
				{
					puff = new Material(Shader.Find("Sprites/Default")) { name = "RCXD puff", hideFlags = HideFlags.HideAndDontSave, mainTexture = Art.SoftDisc() };
				}
				return puff;
			}
		}

		private static Mesh Primitive(PrimitiveType type)
		{
			GameObject go = GameObject.CreatePrimitive(type);
			Mesh mesh = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
			mesh.hideFlags = HideFlags.HideAndDontSave;
			Object.Destroy(go);
			return mesh;
		}

		// Vertex colours shaded by facing, so the parts read as solid even under the unlit fallback shader.
		private static Mesh Coloured(Mesh source, Color colour, bool flat)
		{
			Mesh mesh = Object.Instantiate(source);
			mesh.hideFlags = HideFlags.HideAndDontSave;
			Vector3[] normals = mesh.normals;
			var colours = new Color[normals.Length];
			Vector3 light = new Vector3(0.3f, 1f, 0.5f).normalized;
			for (int i = 0; i < normals.Length; i++)
			{
				float shade = flat ? 1f : 0.65f + 0.35f * Mathf.Clamp01(Vector3.Dot(normals[i], light));
				colours[i] = new Color(colour.r * shade, colour.g * shade, colour.b * shade, colour.a);
			}
			mesh.colors = colours;
			return mesh;
		}

		private static Transform Part(Transform parent, string name, Mesh mesh, Material material, Vector3 at, Vector3 scale)
		{
			var go = new GameObject(name);
			go.transform.SetParent(parent, false);
			go.transform.localPosition = at;
			go.transform.localScale = scale;
			go.AddComponent<MeshFilter>().sharedMesh = mesh;
			var mr = go.AddComponent<MeshRenderer>();
			mr.sharedMaterial = material;
			mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
			return go.transform;
		}

		public static Transform Box(Transform parent, Vector3 centre, Vector3 size, Color32 colour, bool glow = false)
		{
			if (cube == null)
			{
				cube = Primitive(PrimitiveType.Cube);
			}
			return Part(parent, "Box", Coloured(cube, colour, glow), glow ? Glow : Solid(colour), centre, size);
		}

		public static Transform Wheel(Transform parent, Vector3 centre, float radius, float width, Color32 colour)
		{
			if (cylinder == null)
			{
				cylinder = Primitive(PrimitiveType.Cylinder);
			}
			if (cube == null)
			{
				cube = Primitive(PrimitiveType.Cube);
			}
			// The wheel turns about its own X; the cylinder inside lies along that axis. A grey hub shows it spinning.
			var axle = new GameObject("Wheel").transform;
			axle.SetParent(parent, false);
			axle.localPosition = centre;
			Transform tyre = Part(axle, "Tyre", Coloured(cylinder, colour, false), Solid(colour), Vector3.zero, new Vector3(radius * 2f, width * 0.5f, radius * 2f));
			tyre.localRotation = Quaternion.Euler(0f, 0f, 90f);
			Transform hub = Part(axle, "Hub", Coloured(cube, Art.Grey, false), Solid(Art.Grey), new Vector3(Mathf.Sign(centre.x) * width * 0.52f, 0f, 0f), new Vector3(0.02f, radius * 1.1f, radius * 0.4f));
			hub.localRotation = Quaternion.identity;
			return axle;
		}

		/// <summary>Fire and smoke. A small one for a car shot dead, a big one for the blast.</summary>
		public static void Blast(Vector3 at, float radius, bool small)
		{
			var go = new GameObject(small ? "RCXD pop" : "RCXD blast");
			go.SetActive(false);
			go.transform.position = at;

			var fire = new Gradient();
			fire.SetKeys(
				new[] { new GradientColorKey(new Color(1f, 0.9f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.25f), new GradientColorKey(new Color(0.5f, 0.05f, 0.02f), 0.6f), new GradientColorKey(new Color(0.1f, 0.08f, 0.08f), 1f) },
				new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f) });
			var smoke = new Gradient();
			smoke.SetKeys(
				new[] { new GradientColorKey(new Color(0.25f, 0.22f, 0.22f), 0f), new GradientColorKey(new Color(0.12f, 0.1f, 0.1f), 1f) },
				new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.15f), new GradientAlphaKey(0f, 1f) });

			float size = small ? radius * 0.5f : radius * 0.6f;
			Emit(go.transform, "Fire", small ? 14 : 45, small ? 0.35f : 0.7f, radius * (small ? 1.5f : 2.2f), size, fire, -0.2f);
			Emit(go.transform, "Smoke", small ? 6 : 25, small ? 1f : 2.2f, radius * 0.6f, size * 1.4f, smoke, -0.4f);
			go.SetActive(true);
			foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>())
			{
				ps.Play();
			}
			Object.Destroy(go, 4f);
		}

		private static void Emit(Transform parent, string name, int count, float life, float speed, float size, Gradient colour, float gravity)
		{
			var go = new GameObject(name);
			go.transform.SetParent(parent, false);
			var ps = go.AddComponent<ParticleSystem>();
			ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			var main = ps.main;
			main.duration = 0.2f;
			main.loop = false;
			main.playOnAwake = false;
			main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
			main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
			main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
			main.gravityModifier = gravity;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = count * 2;
			var emission = ps.emission;
			emission.rateOverTime = 0f;
			emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
			var shape = ps.shape;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = size * 0.3f;
			var col = ps.colorOverLifetime;
			col.enabled = true;
			col.color = colour;
			var sizeOver = ps.sizeOverLifetime;
			sizeOver.enabled = true;
			sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f));
			var limit = ps.limitVelocityOverLifetime;
			limit.enabled = true;
			limit.dampen = 0.15f;
			limit.limit = speed * 0.2f;
			var renderer = go.GetComponent<ParticleSystemRenderer>();
			renderer.sharedMaterial = Puff;
			renderer.renderMode = ParticleSystemRenderMode.Billboard;
		}
	}
}
