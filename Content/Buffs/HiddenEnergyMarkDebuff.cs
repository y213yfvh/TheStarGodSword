using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Buffs
{
    /// <summary>
    /// 隐能侵蚀：受到近战/召唤伤害 +20%，且被近战/召唤命中时产生次生碎片。
    /// </summary>
    public class HiddenEnergyMarkDebuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
            BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
        }
    }
}
