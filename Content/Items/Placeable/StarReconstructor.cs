using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Placeable
{
    public class StarReconstructor : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 36;
            Item.height = 36;
            Item.maxStack = 9999;
            Item.useTurn = true;
            Item.autoReuse = true;
            Item.useAnimation = 15;
            Item.useTime = 10;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.consumable = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 10);
            Item.createTile = ModContent.TileType<Tiles.StarReconstructorTile>();
        }

        public override void AddRecipes()
        {
            // 配方1：星辉碎片 + 坠落之星 + 星星锭 + Rebirth
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 50)
                .AddIngredient(ItemID.FallenStar, 396)
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 20)
                .AddIngredient(ModContent.ItemType<Items.Materials.Rebirth>(), 1)
                .AddTile(TileID.LunarCraftingStation)
                .Register();

            // 配方2：10 个 XxX
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Items.Materials.XxX>(), 10)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 50)
                .AddIngredient(ItemID.FallenStar, 396)
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 20)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
