using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Buffs
{
    /// <summary>
    /// 格挡冷却 —— 显示在BUFF栏，表示格挡正在冷却中
    /// </summary>
    public class ParryCooldownBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = false;
        }
    }
}
