using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Buffs
{
    /// <summary>
    /// 统御召唤：统御水晶把星星套装的两颗星星转化为召唤物时挂在玩家身上的显示用光环。
    /// 不做任何数值，只表示"统御转化正在生效"（两个召唤物本身不占仆从栏，所以也不会顶掉原有仆从光环）。
    /// 贴图暂时用 ExampleMod 的 BuffTemplate.png，可随时替换。
    /// </summary>
    public class DominationSummonBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;        // 退世界不保存
            Main.buffNoTimeDisplay[Type] = true; // 不显示倒计时
        }
    }
}
