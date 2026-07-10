using Terraria.ID;
using Terraria.ModLoader;

namespace ProgressionBags.Items
{
	public class LuminiteBag : StorageBag
	{
		public override int Capacity => 48;
		public override int BagRarity => ItemRarityID.Purple;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient<HallowedBag>()
				.AddIngredient(ItemID.LunarBar, 20)
				.AddTile(TileID.LunarCraftingStation)
				.AddOnCraftCallback(OnCraftTransfer)
				.Register();
		}
	}
}
