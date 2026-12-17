using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Materials
{
    /// <summary>
    /// 能量 —— 星辉探查者（原星辉“毁灭者”）的掉落材料。
    /// 写法与「柱」一致：自带贴图、走默认路径 Content/Items/Materials/Energy.png。
    ///
    /// TODO(贴图)：当前文件里的 Energy.png 只是占位（复制自星辉碎片），直接覆盖重画即可。
    ///
    /// TODO(本地化)：条目需要由作者补写（本次未自行添加文本），
    ///   在 Localization/zh-Hans_Mods.TheStarGodSword.hjson 的 Items 段内加：
    ///       Energy: {
    ///           DisplayName: 能量
    ///       }
    ///   en-US 同理。
    /// </summary>
    public class Energy : ModItem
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
