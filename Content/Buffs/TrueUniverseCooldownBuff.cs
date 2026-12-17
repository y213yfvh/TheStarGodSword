using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Buffs
{
    /// <summary>
    /// 真宇宙星剑右键冷却中 BUFF —— 剩余时间即冷却剩余时间
    /// </summary>
    public class TrueUniverseCooldownBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = false; // 显示剩余时间
            Main.debuff[Type] = true;              // 显示为负面 BUFF（红色），更醒目
        }
    }
}
