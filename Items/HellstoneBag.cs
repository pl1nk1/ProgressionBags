using Terraria.ID;
using Terraria.ModLoader;

namespace ProgressionBags.Items
{
	public class HellstoneBag : StorageBag
	{
		public override int Capacity => 32;
		public override int BagRarity => ItemRarityID.LightRed;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient<SilverBag>()
				.AddIngredient(ItemID.HallowedBar, 18)
				.AddIngredient(ItemID.SoulofLight, 10)
				.AddTile(TileID.MythrilAnvil)
				.AddOnCraftCallback(OnCraftTransfer)
				.Register();
		}
	}
}
