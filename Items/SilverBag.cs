using Terraria.ID;
using Terraria.ModLoader;

namespace ProgressionBags.Items
{
	public class SilverBag : StorageBag
	{
		public override int Capacity => 24;
		public override int BagRarity => ItemRarityID.Orange;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient<LeatherBag>()
				.AddIngredient(ItemID.HellstoneBar, 18)
				.AddTile(TileID.Anvils)
				.AddOnCraftCallback(OnCraftTransfer)
				.Register();
		}
	}
}
