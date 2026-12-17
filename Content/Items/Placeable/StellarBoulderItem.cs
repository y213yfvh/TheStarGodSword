using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Placeable
{
    /// <summary>
    /// 星辉巨石 —— 可放置、可合成的巨石陷阱方块（同原版巨石）。
    /// 放置后一旦下方失去支撑或被挖掘，就会变成滚动的星辉巨石射弹。
    /// </summary>
    public class StellarBoulderItem : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 16;
            Item.height = 16;
            Item.maxStack = 9999;
            Item.useTurn = true;
            Item.autoReuse = true;
            Item.useAnimation = 15;
            Item.useTime = 10;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.consumable = true;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 1);
            Item.createTile = ModContent.TileType<Tiles.StellarBoulderTile>();
        }

        public override void AddRecipes()
        {
            // 星星重构器：1 石 + 1 星辉碎片 + 10 坠落之星
            CreateRecipe()
                .AddIngredient(ItemID.Boulder, 1)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 1)
                .AddIngredient(ItemID.FallenStar, 10)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}
