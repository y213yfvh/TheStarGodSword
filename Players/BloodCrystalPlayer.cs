using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Players
{
    public class BloodCrystalPlayer : ModPlayer
    {
        /// <summary>装备血肉水晶时，全身三件护甲防御之和转换成的防御加成比例。</summary>
        public const float ArmorDefenseBonusRatio = 0.08f;

        /// <summary>装备血肉水晶时，星星套装每一级提供的生命上限（1 级 +20，之后每升一级再 +20）。</summary>
        public const int LifePerStarSetTier = 20;

        // 红色。
        private const string LifeTextColor = "[c/FF0000:";

        // 由血肉水晶的 UpdateAccessory 设置。
        public bool equipped;

        // 当前由血肉水晶提供的生命上限加成。
        public int lifeBonus;

        public override void ResetEffects()
        {
            equipped = false;
            lifeBonus = 0;
        }

        public override void PostUpdateEquips()
        {
            if (!equipped)
                return;

            // 防御加成：全身三件护甲防御之和 × 8%，向上取整。
            int armorDefense = Player.armor[0].defense + Player.armor[1].defense + Player.armor[2].defense;
            Player.statDefense += (int)System.Math.Ceiling(armorDefense * ArmorDefenseBonusRatio);

            // 生命上限加成：星星套装等级 × 20，等级与魔能水晶转化使用的等级一致。
            lifeBonus = MagicEnergyCrystalPlayer.GetStarSetTier(Player) * LifePerStarSetTier;
            Player.statLifeMax2 += lifeBonus;
        }

        public override void PostUpdate()
        {
            if (!equipped || lifeBonus <= 0)
                return;

            // 把生命上限加成作为一行红字追加到护甲套装效果文本后面。
            // 放在 PostUpdate 而不是 PostUpdateEquips，是为了保证在魔能水晶重写 setBonus 之后再追加，
            // 两件水晶同时装备时不会互相覆盖。
            string lifeLine = LifeTextColor + Language.GetTextValue(
                "Mods.TheStarGodSword.ArmorSet.BloodCrystalLife",
                lifeBonus) + "]";

            // 幂等处理：即使 setBonus 万一没有每帧重置，也不会把这一行重复追加。
            if (!Player.setBonus.Contains(lifeLine))
                Player.setBonus += "\n" + lifeLine;
        }
    }
}
