using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Placeable
{
    public class FallenStarOreItem : ModItem
    {
        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 100;
        }

        public override void SetDefaults()
        {
            Item.width = 16;
            Item.height = 16;
            Item.maxStack = 9999;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = 10;
            Item.useAnimation = 15;
            Item.useTurn = true;
            Item.autoReuse = true;
            Item.consumable = true;
            Item.createTile = ModContent.TileType<Tiles.FallenStarOre>();
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(silver: 18);
            Item.material = true;
        }
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.LunarOre, 1)
                .AddIngredient(ItemID.FallenStar, 10)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}