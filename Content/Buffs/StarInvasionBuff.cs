using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Buffs
{
    public class StarInvasionBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.GetDamage(DamageClass.Generic) += 0.10f;

            // 原版式扣血（lifeRegen，半心/秒单位）
            player.lifeRegen -= (int)(10f + player.statLife * player.statLife * 0.00075f);
        }
    }
}
