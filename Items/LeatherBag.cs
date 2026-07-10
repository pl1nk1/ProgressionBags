using Terraria.ID;
using Terraria.ModLoader;

namespace ProgressionBags.Items
{
	public class LeatherBag : StorageBag
	{
		public override int Capacity => 16;
		public override int BagRarity => ItemRarityID.Green;

		public override void AddRecipes()
		{
			// Corruption evil
			CreateRecipe()
				.AddIngredient<ClothBag>()
				.AddIngredient(ItemID.DemoniteBar, 12)
				.AddIngredient(ItemID.ShadowScale, 10)
				.AddTile(TileID.Anvils)
				.AddOnCraftCallback(OnCraftTransfer)
				.Register();

			// Crimson evil
			CreateRecipe()
				.AddIngredient<ClothBag>()
				.AddIngredient(ItemID.CrimtaneBar, 12)
				.AddIngredient(ItemID.TissueSample, 10)
				.AddTile(TileID.Anvils)
				.AddOnCraftCallback(OnCraftTransfer)
				.Register();
		}
	}
}
