using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Materials
{
    /// <summary>
    /// 影响 —— 星星人掉落，纯粹意义物品，非材料
    /// </summary>
    public class Influence : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 50);
        }
    }
}
