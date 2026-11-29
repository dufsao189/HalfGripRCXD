using HalfGripTools;
using UnityEngine;

namespace Rcxd
{
	/// <summary>
	/// The RC car as an item: a Black Market module cloned from the game's Magnet, so it takes one of the two module mounts
	/// (where Nitro, Magnet, Glue and Slow Motion go) and has a card, a shop slot and a save id for free. What it fits into
	/// the cockpit is <see cref="RcBox"/>, built from code.
	/// </summary>
	internal static class RcItem
	{
		public const string ItemId = "rcxd.car";

		private static GameObject holder;

		public static void Register(ModContext ctx)
		{
			ctx.Items.Add(ItemId, Create);
		}

		private static UpgradeComponent Create(ItemCatalog catalog)
		{
			GenericUpgrade magnet = Mod.Ctx.Items.FirstOf<GenericUpgrade>(catalog, u => u.id == "magnet" && u.mountSlot == MountSlot.Module)
				?? Mod.Ctx.Items.FirstOf<GenericUpgrade>(catalog, u => u.mountSlot == MountSlot.Module);
			if (magnet == null)
			{
				Mod.Log.LogError("No module item (the Magnet) found in the catalog, so there is nothing to base the RC car on.");
				return null;
			}

			GenericUpgrade made = Mod.Ctx.Items.Clone(magnet, ItemId);
			made.description = "Possessed RC Car\n<color=#7e7e7e>It giggles when you aren't looking</color>\n<color=#6fb7b4>Hunts the nearest driver and blows up on contact. It doesn't care whose car it is</color>";
			bool windows = Mod.Launch.Value != LaunchMode.RightClick && WindshieldInstalled();
			made.secondaryDescription = windows
				? "Wind a side window down with its crank, or shoot the glass out (costs 5 HP). One shot kills the car."
				: "Right-click it in its crate and it's out on the road ahead of you. One shot kills the car.";
			made.interaction = windows ? "Grab it from the box and throw it out of an open window" : "Right-click it to send it out in front of your car";
			made.tier = ItemTier.BlackMarket;
			made.cost = Mathf.Max(1, Mod.Cost.Value);
			made.disabled = false;
			made.startsLocked = false;
			made.mountSlot = MountSlot.Module;
			made.exteriorPrefab = null;
			made.exteriorSocket = "";
			made.hideStatLines = true;
			made.statBoosts = new System.Collections.Generic.List<StatBoost>();
			made.customSprites = new System.Collections.Generic.List<CustomSprite>();
			made.interiorPrefab = Template();

			Sprite icon = Art.CardIcon(magnet.image);
			if (icon != null)
			{
				made.image = icon;
			}
			Mod.Log.LogInfo($"Created Possessed RC Car from '{magnet.name}' ({magnet.id}): Black Market, ${made.cost}, module slot");
			return made;
		}

		// Whether the Windshield mod is loaded, looked up afresh: the shim remembers its first answer, and the shop card can be
		// made before every mod has loaded.
		private static bool WindshieldInstalled()
		{
			foreach (System.Reflection.Assembly a in System.AppDomain.CurrentDomain.GetAssemblies())
			{
				if (a.GetType("HalfGripWindshield.Api", false) != null)
				{
					return true;
				}
			}
			return false;
		}

		// The game instantiates the interior prefab under a module mount. The template sits under an inactive holder, so it never
		// wakes itself, while each copy the game makes (under an active mount) does.
		private static GameObject Template()
		{
			if (holder == null)
			{
				holder = new GameObject("RCXD.Prefabs");
				holder.SetActive(false);
				Object.DontDestroyOnLoad(holder);
			}
			GameObject template = new GameObject("PossessedRcBox");
			template.transform.SetParent(holder.transform, false);
			template.AddComponent<RcBox>();
			return template;
		}

		public static void Unload()
		{
			if (holder != null)
			{
				Object.Destroy(holder);
			}
		}
	}
}
