using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Buffs;

namespace TheStarGodSword.Players
{
    /// <summary>
    /// 传奇星星护甲重生逻辑，仅 PreKill
    /// </summary>
    public class LegendaryStarPlayer : ModPlayer
    {
        public bool Equipped;

        public override void ResetEffects() => Equipped = false;

        public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genGore, ref Terraria.DataStructures.PlayerDeathReason damageSource)
        {
            if (!Equipped
                || !ModContent.GetInstance<Configs.StarGodSwordConfig>().EnableLegendaryRevive
                || Player.HasBuff(ModContent.BuffType<Content.Buffs.StarInvasionBuff>()))
                return true;

            Player.statLife = Player.statLifeMax2;
            Player.AddBuff(ModContent.BuffType<Content.Buffs.StarInvasionBuff>(), 10800);
            return false;
        }
    }
}