using Terraria.ID;
using Terraria.ModLoader;

namespace ProgressionBags.Items
{
	public class ClothBag : StorageBag
	{
		public override int Capacity => 8;
		public override int BagRarity => ItemRarityID.Blue;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Leather, 8)
				.AddIngredient(ItemID.Gel, 25)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
