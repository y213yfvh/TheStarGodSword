using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Players
{
    /// <summary>
    /// 精准水晶：把星星套装效果变成远程向加成。
    /// 套装原本的“全伤害增加 X%”变成“远程伤害增加 2X%”，并额外获得 X% 远程暴击率。
    /// 作为代价，防御力降低护甲防御之和的 10%，且除远程外全伤害降低 50%。
    /// </summary>
    public class PrecisionCrystalPlayer : ModPlayer
    {
        /// <summary>装备精准水晶时，全身三件护甲防御之和被削减的比例。</summary>
        public const float ArmorDefenseReductionRatio = 0.10f;

        /// <summary>星星套装的全增伤转换成远程增伤时的倍率。</summary>
        public const float SetDamageToRangedMultiplier = 2f;

        /// <summary>除远程外，其余伤害降低的比例。</summary>
        public const float NonRangedDamageReduction = 0.5f;

        // 青色。
        private const string RangedTextColor = "[c/00FFFF:";

        // 由精准水晶的 UpdateAccessory 设置。
        public bool equipped;

        public override void ResetEffects()
        {
            equipped = false;
        }

        public override void PostUpdateEquips()
        {
            if (!equipped)
                return;

            // 防御惩罚：全身三件护甲防御之和 × 10%，向下取整。
            int armorDefense = Player.armor[0].defense + Player.armor[1].defense + Player.armor[2].defense;
            Player.statDefense -= (int)System.Math.Floor(armorDefense * ArmorDefenseReductionRatio);

            // 套装的全增伤 → 2 倍远程增伤 + 等量远程暴击率。
            // 放在 PostUpdateEquips 是因为要等护甲的 UpdateArmorSet 先加完套装增伤，再把它换掉。
            float setGenericDamage = MagicEnergyCrystalPlayer.GetStarSetGenericDamage(Player);
            if (setGenericDamage > 0f)
            {
                Player.GetDamage(DamageClass.Generic) -= setGenericDamage;
                Player.GetDamage(DamageClass.Ranged) += setGenericDamage * SetDamageToRangedMultiplier;

                int rangedPercent = (int)System.Math.Round(setGenericDamage * SetDamageToRangedMultiplier * 100f);
                int critPercent = (int)System.Math.Round(setGenericDamage * 100f);
                Player.GetCritChance(DamageClass.Ranged) += critPercent;

                RewriteSetBonusText(rangedPercent, critPercent);
            }

            // 代价：全伤害降低 50%，远程再补回 50%，即除远程外全伤害降低 50%。
            Player.GetDamage(DamageClass.Generic) -= NonRangedDamageReduction;
            Player.GetDamage(DamageClass.Ranged) += NonRangedDamageReduction;
        }

        /// <summary>
        /// 改写套装效果文本：
        /// 第一行（增伤行）换成青色“远程伤害增加X%”，并在末尾追加一行青色“远程暴击率增加Y%”。
        /// 原增伤行在逗号后若还有补充说明（例如传奇星星套装的复活说明），保留在青色文本之后。
        /// </summary>
        private void RewriteSetBonusText(int rangedPercent, int critPercent)
        {
            if (string.IsNullOrEmpty(Player.setBonus))
                return;

            string[] lines = Player.setBonus.Replace("\r", "").Split('\n');
            if (lines.Length == 0)
                return;

            string extra = "";
            int commaIndex = lines[0].IndexOf('，');
            if (commaIndex < 0)
                commaIndex = lines[0].IndexOf(',');
            if (commaIndex >= 0)
                extra = lines[0].Substring(commaIndex);

            lines[0] = RangedTextColor + Language.GetTextValue(
                "Mods.TheStarGodSword.ArmorSet.PrecisionCrystalRanged",
                rangedPercent) + "]" + extra;

            string critLine = RangedTextColor + Language.GetTextValue(
                "Mods.TheStarGodSword.ArmorSet.PrecisionCrystalCrit",
                critPercent) + "]";

            string newBonus = string.Join("\n", lines);

            // 幂等处理：即使 setBonus 万一没有每帧重置，也不会把暴击行重复追加。
            if (!newBonus.Contains(critLine))
                newBonus += "\n" + critLine;

            Player.setBonus = newBonus;
        }
    }
}
