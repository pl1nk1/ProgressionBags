using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using ProgressionBags.Items;

namespace ProgressionBags.Common
{
	// Owns the bag UI: opening/closing, updating, and drawing it into the
	// interface layer stack.
	public class BagUISystem : ModSystem
	{
		private UserInterface ui;
		private BagStorageUI bagUI;
		private GameTime lastGameTime;

		public bool IsOpen => ui?.CurrentState != null;

		public StorageBag OpenBag => IsOpen ? bagUI.OpenBag : null;

		public override void Load()
		{
			if (Main.dedServ)
				return;
			bagUI = new BagStorageUI();
			ui = new UserInterface();
		}

		public void Toggle(StorageBag bag)
		{
			if (IsOpen && bagUI.OpenBag == bag)
			{
				Close();
				return;
			}
			Open(bag);
		}

		public void Open(StorageBag bag)
		{
			bagUI.SetBag(bag);
			ui.SetState(bagUI);
			SoundEngine.PlaySound(SoundID.Grab);
		}

		public void Close()
		{
			if (!IsOpen)
				return;
			ui.SetState(null);
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			lastGameTime = gameTime;
			if (!IsOpen)
				return;

			// Auto-close if the open bag is no longer in the player's inventory
			if (bagUI.OpenBag == null || !PlayerHoldsBag(bagUI.OpenBag))
			{
				Close();
				return;
			}

			ui.Update(gameTime);
		}

		private static bool PlayerHoldsBag(StorageBag bag)
		{
			foreach (Item item in Main.LocalPlayer.inventory)
			{
				if (item.ModItem == bag)
					return true;
			}
			return false;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int index = layers.FindIndex(layer => layer.Name == "Vanilla: Inventory");
			if (index == -1)
				return;

			layers.Insert(index + 1, new LegacyGameInterfaceLayer(
				"ProgressionBags: Bag UI",
				() =>
				{
					if (IsOpen)
						ui.Draw(Main.spriteBatch, lastGameTime ?? new GameTime());
					return true;
				},
				InterfaceScaleType.UI));
		}
	}
}
