using Terraria;
using Terraria.UI;
using Terraria.ModLoader;
using ProgressionBags.Items;

namespace ProgressionBags.Common
{
	public class BagShiftClickPlayer : ModPlayer
	{
		// Auto-stacking doesn't need to be instant, so the inventory scan
		// only runs a couple times a second instead of every tick
		private const int AutoStackInterval = 30;
		private int autoStackTimer;

		// Shift-clicking an inventory item while a bag is open deposits it
		public override bool ShiftClickSlot(Item[] inventory, int context, int slot)
		{
			if (context != ItemSlot.Context.InventoryItem)
				return false;

			StorageBag bag = ModContent.GetInstance<BagUISystem>().OpenBag;
			if (bag == null)
				return false;

			Item item = inventory[slot];
			if (item.IsAir || item.favorited || item.ModItem is StorageBag)
				return false;

			return bag.Deposit(item); // block default only if something moved
		}

		// Any carried bag with Auto Stack enabled pulls in matching items on
		// its own, whether or not its panel is currently open
		public override void PostUpdate()
		{
			if (++autoStackTimer < AutoStackInterval)
				return;
			autoStackTimer = 0;

			foreach (Item item in Player.inventory)
			{
				if (item.ModItem is StorageBag { AutoStack: true } bag)
					bag.QuickStackFrom(Player);
			}
		}
	}
}
