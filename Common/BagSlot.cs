using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;
using Terraria.UI.Gamepad;
using ProgressionBags.Items;

namespace ProgressionBags.Common
{
	// A single storage slot in the open bag UI, backed directly by the bag's
	// Contents array so edits persist on the item instance.
	public class BagSlot : UIElement
	{
		private const int Context = ItemSlot.Context.ChestItem;

		private readonly StorageBag bag;
		private readonly int index;

		public BagSlot(StorageBag bag, int index)
		{
			this.bag = bag;
			this.index = index;
			float size = TextureAssets.InventoryBack9.Value.Width * 0.85f;
			Width.Set(size, 0f);
			Height.Set(size, 0f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			// ItemSlot.Draw registers a gamepad link point at (400 + slot) for
			// the chest context, but vanilla only pre-registers 40 chest points
			// (IDs 400-439). Bags larger than 40 slots would reference a missing
			// point and crash, so ensure it exists first.
			int linkPoint = 400 + index;
			if (!UILinkPointNavigator.Points.ContainsKey(linkPoint))
				UILinkPointNavigator.Points[linkPoint] = new UILinkPoint(linkPoint, enabled: false, -3, -4, -1, -2);

			float oldScale = Main.inventoryScale;
			Main.inventoryScale = 0.85f;

			Rectangle rect = GetDimensions().ToRectangle();
			if (ContainsPoint(Main.MouseScreen) && !PlayerInput.IgnoreMouseInterface)
			{
				Main.LocalPlayer.mouseInterface = true;
				HandleSlot();
			}

			// Tint the slot background to match the panel UI color
			Color oldBack = Main.inventoryBack;
			Main.inventoryBack = BagStorageUI.UIColor;
			ItemSlot.Draw(spriteBatch, bag.Contents, Context, index, rect.TopLeft());
			Main.inventoryBack = oldBack;

			Main.inventoryScale = oldScale;
		}

		// Custom slot handling so that placing/taking items does NOT trigger the
		// vanilla chest-context Recipe.FindRecipes() call, which rebuilds the
		// crafting menu and causes a hitch on every click.
		private void HandleSlot()
		{
			// Tooltips / hover text (this does not refresh recipes)
			ItemSlot.MouseHover(bag.Contents, Context, index);

			Player player = Main.LocalPlayer;
			Item slot = bag.Contents[index];
			Item mouse = Main.mouseItem;

			// Left click
			if (Main.mouseLeft && Main.mouseLeftRelease)
			{
				// Shift-click sends the item to the player's inventory
				if (ItemSlot.ShiftInUse && !slot.IsAir)
				{
					bag.Contents[index] = player.GetItem(Main.myPlayer, slot, GetItemSettings.InventoryEntityToPlayerInventorySettings);
					SoundEngine.PlaySound(SoundID.Grab);
					return;
				}

				// Never deposit a bag into a bag
				if (mouse.ModItem is StorageBag)
					return;

				if (mouse.IsAir && !slot.IsAir)
				{
					Main.mouseItem = slot;
					bag.Contents[index] = new Item();
					SoundEngine.PlaySound(SoundID.Grab);
				}
				else if (!mouse.IsAir && slot.IsAir)
				{
					bag.Contents[index] = mouse;
					Main.mouseItem = new Item();
					SoundEngine.PlaySound(SoundID.Grab);
				}
				else if (!mouse.IsAir && !slot.IsAir)
				{
					if (slot.type == mouse.type && slot.prefix == mouse.prefix && slot.stack < slot.maxStack)
					{
						int transfer = Math.Min(mouse.stack, slot.maxStack - slot.stack);
						slot.stack += transfer;
						mouse.stack -= transfer;
						if (mouse.stack <= 0)
							Main.mouseItem = new Item();
						SoundEngine.PlaySound(SoundID.Grab);
					}
					else
					{
						bag.Contents[index] = mouse;
						Main.mouseItem = slot;
						SoundEngine.PlaySound(SoundID.Grab);
					}
				}
			}
			// Right click takes one from the slot
			else if (Main.mouseRight && Main.mouseRightRelease && !slot.IsAir)
			{
				if (mouse.IsAir)
				{
					Main.mouseItem = slot.Clone();
					Main.mouseItem.stack = 1;
					slot.stack--;
					if (slot.stack <= 0)
						bag.Contents[index] = new Item();
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
				else if (mouse.type == slot.type && mouse.prefix == slot.prefix && mouse.stack < mouse.maxStack)
				{
					mouse.stack++;
					slot.stack--;
					if (slot.stack <= 0)
						bag.Contents[index] = new Item();
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
			}
		}
	}
}
