using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ProgressionBags.Common;

namespace ProgressionBags.Items
{
	// Base class for all storage bags. Each bag item instance carries its own
	// inventory that persists with the item and travels with it.
	public abstract class StorageBag : ModItem
	{
		// How many item slots this tier holds
		public abstract int Capacity { get; }

		// Slots per row in the open bag UI
		public virtual int Columns => 8;

		public Item[] Contents;

		// Player-assigned name shown on the item and in the panel title
		public string CustomName = "";

		// While on, matching inventory items are pulled in automatically
		// (checked periodically by BagShiftClickPlayer, not just on manual
		// Quick Stack clicks)
		public bool AutoStack;

		public sealed override void SetDefaults()
		{
			EnsureContents();
			Item.width = 34;
			Item.height = 36;
			Item.maxStack = 1; // unique storage per instance
			Item.rare = BagRarity;
			Item.value = Item.sellPrice(silver: 50);
			Item.useStyle = ItemUseStyleID.None;
			SetBagDefaults();
		}

		// Tier-specific defaults hook (rarity is set via BagRarity)
		public virtual void SetBagDefaults() { }

		public abstract int BagRarity { get; }

		private void EnsureContents()
		{
			if (Contents != null && Contents.Length == Capacity)
				return;

			Item[] old = Contents;
			Contents = new Item[Capacity];
			for (int i = 0; i < Capacity; i++)
				Contents[i] = old != null && i < old.Length && old[i] != null ? old[i] : new Item();
		}

		public bool IsEmpty()
		{
			EnsureContents();
			return Contents.All(item => item.IsAir);
		}

		// Merge an item into the bag: fill matching stacks first, then empty
		// slots. Reduces the incoming stack and turns it to air when consumed.
		public bool Deposit(Item incoming)
		{
			if (incoming.IsAir || incoming.ModItem is StorageBag)
				return false;

			EnsureContents();
			bool moved = false;

			if (incoming.maxStack > 1)
			{
				for (int i = 0; i < Contents.Length && incoming.stack > 0; i++)
				{
					Item slot = Contents[i];
					if (slot.IsAir || slot.type != incoming.type || slot.prefix != incoming.prefix || slot.stack >= slot.maxStack)
						continue;

					int transfer = Math.Min(incoming.stack, slot.maxStack - slot.stack);
					slot.stack += transfer;
					incoming.stack -= transfer;
					moved = true;
				}
			}

			for (int i = 0; i < Contents.Length && incoming.stack > 0; i++)
			{
				if (!Contents[i].IsAir)
					continue;

				int place = Math.Min(incoming.stack, incoming.maxStack);
				Contents[i] = incoming.Clone();
				Contents[i].stack = place;
				incoming.stack -= place;
				moved = true;
			}

			if (incoming.stack <= 0)
				incoming.TurnToAir();
			return moved;
		}

		// Combine stacks, compact gaps, and group by item type
		public void Sort()
		{
			EnsureContents();
			List<Item> items = Contents.Where(item => !item.IsAir)
				.OrderBy(item => item.type)
				.ThenByDescending(item => item.stack)
				.ToList();

			for (int i = 0; i < Contents.Length; i++)
				Contents[i] = new Item();

			foreach (Item item in items)
				Deposit(item);
		}

		// Deposit inventory items whose type already exists in the bag
		public void QuickStackFrom(Player player)
		{
			EnsureContents();
			HashSet<int> present = Contents.Where(item => !item.IsAir).Select(item => item.type).ToHashSet();

			for (int i = 0; i < 50; i++)
			{
				Item item = player.inventory[i];
				if (item.IsAir || item.favorited || item.ModItem is StorageBag)
					continue;
				if (present.Contains(item.type))
					Deposit(item);
			}
		}

		public override bool CanRightClick() => true;

		// Right-clicking must never consume the bag
		public override bool ConsumeItem(Player player) => false;

		public override void RightClick(Player player)
		{
			if (Main.dedServ)
				return;

			// Bags only work from the player's own inventory, never from a
			// chest, the world, or any other container
			if (Array.IndexOf(player.inventory, Item) < 0)
				return;

			ModContent.GetInstance<BagUISystem>().Toggle(this);
		}

		// Carry stored items over when this bag is crafted from a lower tier.
		// Two redundant hooks feed the same transfer: OnCreated should cover
		// this on its own, but AddOnCraftCallback (attached per upgrade
		// recipe in each subclass) is the mechanism the wiki documents as the
		// reliable way to act on a recipe's consumed ingredients - losing a
		// player's stored items on upgrade is bad enough that it's worth not
		// depending on just one of them.
		public override void OnCreated(ItemCreationContext context)
		{
			if (context is RecipeItemCreationContext recipeContext)
				TransferFrom(recipeContext.ConsumedItems);
		}

		protected static void OnCraftTransfer(Recipe recipe, Item item, List<Item> consumedItems, Item destinationStack)
		{
			(item.ModItem as StorageBag)?.TransferFrom(consumedItems);
		}

		private void TransferFrom(List<Item> consumedItems)
		{
			foreach (Item consumed in consumedItems)
			{
				if (consumed.ModItem is not StorageBag oldBag)
					continue;

				oldBag.EnsureContents();
				EnsureContents();
				int count = Math.Min(Contents.Length, oldBag.Contents.Length);
				for (int i = 0; i < count; i++)
					Contents[i] = oldBag.Contents[i].Clone();
				break;
			}
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			EnsureContents();

			// Reflect the custom name on the item's hover name
			if (!string.IsNullOrWhiteSpace(CustomName))
			{
				TooltipLine nameLine = tooltips.FirstOrDefault(l => l.Mod == "Terraria" && l.Name == "ItemName");
				if (nameLine != null)
					nameLine.Text = CustomName;
			}

			int used = Contents.Count(item => !item.IsAir);
			tooltips.Add(new TooltipLine(Mod, "BagCapacity", $"Holds {Capacity} items ({used}/{Capacity} slots used)")
			{
				OverrideColor = new Color(180, 200, 255)
			});
			tooltips.Add(new TooltipLine(Mod, "BagOpenHint", "Right-click to open")
			{
				OverrideColor = new Color(150, 150, 150)
			});
		}

		public override ModItem Clone(Item newEntity)
		{
			StorageBag clone = (StorageBag)base.Clone(newEntity);
			EnsureContents();
			clone.Contents = new Item[Contents.Length];
			for (int i = 0; i < Contents.Length; i++)
				clone.Contents[i] = Contents[i].Clone();
			clone.CustomName = CustomName;
			clone.AutoStack = AutoStack;
			return clone;
		}

		public override void SaveData(TagCompound tag)
		{
			EnsureContents();
			tag["contents"] = Contents.ToList();
			if (!string.IsNullOrEmpty(CustomName))
				tag["name"] = CustomName;
			if (AutoStack)
				tag["autoStack"] = true;
		}

		public override void LoadData(TagCompound tag)
		{
			EnsureContents();
			CustomName = tag.GetString("name");
			AutoStack = tag.GetBool("autoStack");

			if (!tag.ContainsKey("contents"))
				return;

			List<Item> saved = tag.GetList<Item>("contents").ToList();
			for (int i = 0; i < Contents.Length; i++)
				Contents[i] = i < saved.Count && saved[i] != null ? saved[i] : new Item();
		}

		// Sync per-instance data over the network so a dropped bag keeps its
		// contents, name, and auto-stack setting when another player picks it up
		public override void NetSend(BinaryWriter writer)
		{
			EnsureContents();
			writer.Write(CustomName ?? "");
			writer.Write(AutoStack);
			for (int i = 0; i < Contents.Length; i++)
				ItemIO.Send(Contents[i], writer, writeStack: true);
		}

		public override void NetReceive(BinaryReader reader)
		{
			EnsureContents();
			CustomName = reader.ReadString();
			AutoStack = reader.ReadBoolean();
			for (int i = 0; i < Contents.Length; i++)
				Contents[i] = ItemIO.Receive(reader, readStack: true);
		}
	}
}
