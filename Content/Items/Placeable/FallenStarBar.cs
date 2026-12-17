using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Placeable
{
    public class FallenStarBar : ModItem
    {
        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 25;
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 24;
            Item.maxStack = 9999;
            Item.value = Item.sellPrice(gold: 2);
            Item.rare = ItemRarityID.Red;
            Item.material = true;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.useTurn = true;
            Item.autoReuse = true;
            Item.consumable = true;
            Item.createTile = ModContent.TileType<Tiles.FallenStarBarTile>(); // 后面再做锭的物块
        }

        public override void AddRecipes()
        {
            // 4 个坠星矿 → 1 个坠星锭
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<FallenStarOreItem>(), 20)
                .AddIngredient(ItemID.LunarOre, 3)
                .AddTile(TileID.Furnaces)
                .Register();
        }
    }
}