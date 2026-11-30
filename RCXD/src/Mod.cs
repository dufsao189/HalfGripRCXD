using BepInEx.Configuration;
using BepInEx.Logging;
using HalfGripTools;
using UnityEngine;

namespace Rcxd
{
	internal enum LaunchMode
	{
		/// <summary>By window with Slap Pack installed (right-click on a body it skips), by right-click without it.</summary>
		Auto,
		/// <summary>Out of a wound-down door window only (needs Slap Pack).</summary>
		Throw,
		/// <summary>Right-click the toy: it's sent out on the road in front of your car.</summary>
		RightClick
	}

	public class Mod : HalfGripMod
	{
		internal static ManualLogSource Log;

		internal static ModContext Ctx;

		// The item
		internal static ConfigEntry<int> Cost;
		internal static ConfigEntry<bool> RefillBoxes;
		internal static ConfigEntry<LaunchMode> Launch;
		internal static ConfigEntry<float> OpenEnough;
		internal static ConfigEntry<int> CarsPerRace;

		// The car outside
		internal static ConfigEntry<float> Size;
		internal static ConfigEntry<float> MaxSpeed;
		internal static ConfigEntry<float> Acceleration;
		internal static ConfigEntry<float> TurnRate;
		internal static ConfigEntry<float> SeekRange;
		internal static ConfigEntry<float> Lifetime;
		internal static ConfigEntry<float> BlastRadius;
		internal static ConfigEntry<float> EnemyDamage;
		internal static ConfigEntry<float> PlayerDamage;
		internal static ConfigEntry<float> ArmTime;
		internal static ConfigEntry<bool> ShotDetonates;

		internal static ConfigEntry<bool> DumpInfo;

		public override void Load(ModContext ctx)
		{
			Log = ctx.Log;
			Ctx = ctx;

			Cost = ctx.Config.Bind("Item", "Cost", 50, "Shop price. The Vampire Volver, also Black Market, is 50.");
			CarsPerRace = ctx.Config.Bind("Item", "CarsPerRace", 1, "RC cars in the box at the start of each race. A new one appears a few seconds after a throw until they run out.");
			Launch = ctx.Config.Bind("Item", "Launch", LaunchMode.Auto, "How the RC car leaves your car. Auto: thrown out of a wound-down door window when the Slap Pack mod is installed, otherwise (or on a body Slap Pack skips, like the Dacia) right-click it to send it out in front of your car. Throw: by window only (needs Slap Pack). RightClick: always by right-click.");
			OpenEnough = ctx.Config.Bind("Item", "OpenEnough", 0.6f, new ConfigDescription("How far down (0 to 1) a Slap Pack door window must be wound before the RC car fits through. It must also be let go of above the glass.", new AcceptableValueRange<float>(0f, 1f)));
			RefillBoxes = ctx.Config.Bind("Item", "RefillBoxes", true, "A refill box picked up in a race summons a new RC car into an empty crate.");

			// Game units: 1 unit is 1 metre. A car's wheel is about 1.5 across, a car is about 8 long and tops out near 100 a second.
			Size = ctx.Config.Bind("RC Car", "Size", 1.5f, "Length of the RC car in game units. A car's wheel is about 1.5 across.");
			MaxSpeed = ctx.Config.Bind("RC Car", "MaxSpeed", 130f, "Top speed in game units per second. Cars top out near 100.");
			Acceleration = ctx.Config.Bind("RC Car", "Acceleration", 90f, "Speed gained per second until top speed.");
			TurnRate = ctx.Config.Bind("RC Car", "TurnRate", 200f, "How fast it can turn, in degrees per second.");
			SeekRange = ctx.Config.Bind("RC Car", "SeekRange", 400f, "It goes for the nearest enemy within this distance. With none in range it drives down the track until one is.");
			Lifetime = ctx.Config.Bind("RC Car", "Lifetime", 30f, "Seconds before it blows up on its own.");
			BlastRadius = ctx.Config.Bind("RC Car", "BlastRadius", 6f, "Every car within this distance of the blast takes the damage below.");
			EnemyDamage = ctx.Config.Bind("RC Car", "EnemyDamage", 9999f, "Damage to an enemy caught in the blast. The default wrecks any driver.");
			PlayerDamage = ctx.Config.Bind("RC Car", "PlayerDamage", 9999f, "Damage to your own car if it is caught in the blast. The default wrecks it (an item that saves you from a wreck still can).");
			ArmTime = ctx.Config.Bind("RC Car", "ArmTime", 0.75f, "Seconds after the throw before it can go off against your own car.");
			ShotDetonates = ctx.Config.Bind("RC Car", "ShotDetonates", false, "Off: a shot just kills it (1 HP), with a small pop. On: a shot sets off the full blast.");

			DumpInfo = ctx.Config.Bind("Debug", "DumpInfo", true, "Write the cockpit layout, throws, targets and blasts to the BepInEx log.");

			RcItem.Register(ctx);
			ctx.PatchAll();
		}

		public override void Unload()
		{
			foreach (RcCar car in Object.FindObjectsByType<RcCar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				Object.Destroy(car.gameObject);
			}
			foreach (RcBox box in Object.FindObjectsByType<RcBox>(FindObjectsInactive.Include, FindObjectsSortMode.None))
			{
				box.Remove();
			}
			RcItem.Unload();
		}
	}
}
