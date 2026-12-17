using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Accessories;
using TheStarGodSword.Content.Projectiles.Minions;

namespace TheStarGodSword.Players
{
    /// <summary>
    /// 统御水晶：把星星套装的两颗星星转化成两个不占仆从栏的召唤物，并负责它们的存在与套装文本。
    /// 自动星星 → 智能撞击星星；协同星星 → 智能射击星星。
    /// </summary>
    public class DominationCrystalPlayer : ModPlayer
    {
        // 由统御水晶的 UpdateAccessory 设置。
        public bool equipped;

        // 当前套装是否分别提供"自动星星 / 协同星星"（决定两个召唤物是否存在）。
        public bool transformAutoStar;
        public bool transformCoopStar;

        // 当前星星套装等级（撞击仆从 tier<3 不能穿墙，射击仆从的射弹 tier<5 不能穿墙）。
        public int starSetTier;

        // 转换后的套装文本颜色：取自统御水晶贴图的主色（#01416B 暗 / #0382C4 中 / #02A9F9 亮），用中间的深蓝。
        private const string TransformTextColor = "[c/0382C4:";

        public override void ResetEffects()
        {
            equipped = false;
            transformAutoStar = false;
            transformCoopStar = false;
            starSetTier = 0;
        }

        public override void PostUpdateEquips()
        {
            if (!equipped)
                return;

            // 防御惩罚：全身三件护甲防御之和 × 45%，向下取整。
            int armorDefense = Player.armor[0].defense + Player.armor[1].defense + Player.armor[2].defense;
            Player.statDefense -= (int)System.Math.Floor(armorDefense * DominationCrystal.ArmorDefenseReductionRatio);

            starSetTier = MagicEnergyCrystalPlayer.GetStarSetTier(Player);
            transformAutoStar = MagicEnergyCrystalPlayer.HasAutoStarSet(Player);
            transformCoopStar = MagicEnergyCrystalPlayer.HasCoopStarSet(Player);

            // 额外收益：仆从栏 +套装等级；鞭子范围 +30%（写法同原版黑曜石套装的套装效果）。
            Player.maxMinions += starSetTier;
            Player.whipRangeMultiplier += 0.3f;

            // 装备星星套装时按等级提高召唤伤害：2 × tier² %（tier1 +2% … tier6 +72%）。
            if (starSetTier > 0)
            {
                float summonDamageBonus = starSetTier * starSetTier
                    * DominationCrystal.StarSetSummonDamagePercentPerTierSquare / 100f;
                Player.GetDamage(DamageClass.Summon) += summonDamageBonus;
            }

            // 套装效果被转化了，文本也要跟着改，否则面板还在写"召唤星辰"。
            if (transformAutoStar || transformCoopStar)
                RewriteSetBonusText();
        }

        /// <summary>
        /// 保留套装文本首行（增伤/复活描述），把被转化的星星描述换成召唤物描述。
        /// 写法与魔能水晶的 PostUpdateEquips 一致。
        /// </summary>
        private void RewriteSetBonusText()
        {
            if (string.IsNullOrEmpty(Player.setBonus))
                return;

            string originalBonus = Player.setBonus;
            string originalFirstLine = "";
            int newlineIndex = originalBonus.IndexOf('\n');
            originalFirstLine = newlineIndex >= 0
                ? originalBonus.Substring(0, newlineIndex).TrimEnd('\r')
                : originalBonus;

            string transformedText = "";
            if (transformAutoStar)
            {
                transformedText = TransformTextColor + Language.GetTextValue(
                    "Mods.TheStarGodSword.ArmorSet.DominationCrystalRam") + "]";
            }

            if (transformCoopStar)
            {
                string shootText = TransformTextColor + Language.GetTextValue(
                    "Mods.TheStarGodSword.ArmorSet.DominationCrystalShoot") + "]";
                transformedText = transformedText.Length == 0 ? shootText : transformedText + "\n" + shootText;
            }

            // 追加具体的仆从栏数量（和套装等级一致）
            if (starSetTier > 0)
            {
                string minionSlotText = TransformTextColor + Language.GetTextValue(
                    "Mods.TheStarGodSword.ArmorSet.DominationCrystalMinionSlots", starSetTier) + "]";
                transformedText = transformedText.Length == 0 ? minionSlotText : transformedText + "\n" + minionSlotText;

                // 召唤伤害加成，写法与位置和上面那行保持一致
                string summonDamageText = TransformTextColor + Language.GetTextValue(
                    "Mods.TheStarGodSword.ArmorSet.DominationCrystalSummonDamage",
                    starSetTier * starSetTier * DominationCrystal.StarSetSummonDamagePercentPerTierSquare) + "]";
                transformedText = transformedText + "\n" + summonDamageText;
            }

            Player.setBonus = string.IsNullOrEmpty(originalFirstLine)
                ? transformedText
                : originalFirstLine + "\n" + transformedText;
        }

        /// <summary>
        /// 维持两个召唤物：各自只需要一只，不存在就补一只。
        /// 弹幕自己负责在"没装水晶 / 套装不对 / 玩家死亡"时销毁，所以这里只做补生成。
        /// </summary>
        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            if (!equipped)
                return;

            // 显示用光环：只要两个转化之一生效就挂着（2 帧时长，每帧刷新）
            if (transformAutoStar || transformCoopStar)
                Player.AddBuff(ModContent.BuffType<Content.Buffs.DominationSummonBuff>(), 2);

            if (transformAutoStar && Player.ownedProjectileCounts[ModContent.ProjectileType<SmartRamStar>()] <= 0)
            {
                Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, Microsoft.Xna.Framework.Vector2.Zero,
                    ModContent.ProjectileType<SmartRamStar>(), 1, 3f, Player.whoAmI);
            }

            if (transformCoopStar && Player.ownedProjectileCounts[ModContent.ProjectileType<SmartShootStar>()] <= 0)
            {
                Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, Microsoft.Xna.Framework.Vector2.Zero,
                    ModContent.ProjectileType<SmartShootStar>(), 1, 3f, Player.whoAmI);
            }
        }
    }
}
