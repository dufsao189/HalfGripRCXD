using HarmonyLib;
using UnityEngine;

namespace Rcxd
{
	// Every gun the player fires (revolver, SMG, shotguns, and the guns of other mods built on them) sends each bullet through
	// Gun.FireRay. Before the game traces the bullet we check two things of ours it cannot see: the side window glass it passes
	// through on the way out, and an RC car nearer than whatever the bullet would hit. The game's own shot then goes on as normal.
	[HarmonyPatch(typeof(Gun), "FireRay")]
	internal static class PlayerShotPatch
	{
		private static void Prefix(Gun __instance, Vector3 origin, Vector3 direction)
		{
			try
			{
				if (RcBox.Current != null)
				{
					RcBox.Current.ShotThrough(__instance.fpvcamera, origin, direction);
				}
				Shots.HitRcCar(new Ray(origin, direction), __instance.hitLayers);
			}
			catch (System.Exception e)
			{
				Mod.Log.LogWarning("RCXD: shot check failed: " + e.Message);
			}
		}
	}

	// Enemy bullets kill it too: an RC car between a shooter and you takes the bullet.
	[HarmonyPatch(typeof(EnemyGun), "FireRay")]
	internal static class EnemyShotPatch
	{
		private static void Prefix(EnemyGun __instance, Vector3 origin, Vector3 direction)
		{
			try
			{
				Shots.HitRcCar(new Ray(origin, direction), __instance.hitLayers);
			}
			catch (System.Exception e)
			{
				Mod.Log.LogWarning("RCXD: enemy shot check failed: " + e.Message);
			}
		}
	}

	internal static class Shots
	{
		/// <summary>Kills the nearest RC car the bullet passes through before it would hit anything else.</summary>
		public static void HitRcCar(Ray ray, LayerMask layers)
		{
			if (RcCar.Live.Count == 0)
			{
				return;
			}
			float before = Physics.Raycast(ray, out RaycastHit hit, 1000f, layers, QueryTriggerInteraction.Ignore) ? hit.distance : 1000f;
			RcCar nearest = null;
			foreach (RcCar car in RcCar.Live)
			{
				if (car != null && car.HitBy(ray, before))
				{
					nearest = car;
					break;
				}
			}
			if (nearest != null)
			{
				nearest.Shot();
			}
		}
	}
}
