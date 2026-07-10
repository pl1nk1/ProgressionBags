using System.Linq;
using Terraria;
using Terraria.ModLoader;
using ProgressionBags.Items;

namespace ProgressionBags.Common
{
	// Any carried bag with Auto Stack enabled acts as a magnet for item types
	// it already holds: matching drops are pulled in from farther away and
	// deposited straight into the bag, bypassing the inventory entirely -
	// mirroring the "stack onto what's already there" rule BagShiftClickPlayer
	// uses for its inventory-side auto-stacking.
	public class BagMagnetGlobalItem : GlobalItem
	{
		private const int MagnetRange = 250;

		public override void GrabRange(Item item, Player player, ref int grabRange)
		{
			if (grabRange >= MagnetRange || item.ModItem is StorageBag)
				return;
			if (FindMatchingBag(player, item.type) != null)
				grabRange = MagnetRange;
		}

		// Vanilla's own Player.ItemSpace() check gates the entire pickup
		// pipeline (including GrabRange and OnPickup) - with a full
		// inventory and no matching stack, it fails before either of those
		// hooks ever runs. Reporting true here for anything a bag will
		// accept is what actually lets the magnet work when full.
		public override bool ItemSpace(Item item, Player player)
		{
			if (item.ModItem is StorageBag)
				return false;
			return FindMatchingBag(player, item.type) != null;
		}

		public override bool OnPickup(Item item, Player player)
		{
			if (item.ModItem is StorageBag)
				return true; // never auto-eat a bag into a bag

			foreach (Item slot in player.inventory)
			{
				if (item.stack <= 0)
					break;
				if (slot.ModItem is StorageBag { AutoStack: true } bag && BagHasType(bag, item.type))
					bag.Deposit(item);
			}

			return item.stack > 0; // leftover (no match, or bags full) still goes to inventory
		}

		private static StorageBag FindMatchingBag(Player player, int itemType) =>
			player.inventory
				.Select(slot => slot.ModItem as StorageBag)
				.FirstOrDefault(bag => bag is { AutoStack: true } && BagHasType(bag, itemType));

		private static bool BagHasType(StorageBag bag, int itemType) =>
			bag.Contents != null && bag.Contents.Any(content => !content.IsAir && content.type == itemType);
	}
}
