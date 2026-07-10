using Terraria.ID;
using Terraria.ModLoader;

namespace ProgressionBags.Items
{
	public class HallowedBag : StorageBag
	{
		public override int Capacity => 40;
		public override int BagRarity => ItemRarityID.Yellow;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient<HellstoneBag>()
				.AddIngredient(ItemID.Ectoplasm, 20)
				.AddIngredient(ItemID.CrystalShard, 15)
				.AddTile(TileID.MythrilAnvil)
				.AddOnCraftCallback(OnCraftTransfer)
				.Register();
		}
	}
}
