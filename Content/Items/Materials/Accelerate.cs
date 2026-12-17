using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Materials
{
    /// <summary>
    /// 起始 —— StellarCore首杀掉落，也可用星星和星辉碎片合成
    /// </summary>
    public class Accelerate : ModItem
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
