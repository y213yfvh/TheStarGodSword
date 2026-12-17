using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Armor;

namespace TheStarGodSword.Players
{
    public class MagicEnergyCrystalPlayer : ModPlayer
    {
        // 由魔能水晶的 UpdateAccessory 设置。
        public bool equipped;
        public bool transformAutoStar;
        public bool transformCoopStar;
        public int starSetTier;

        // 蓝偏紫。
        private const string TransformTextColor = "[c/8A6BFF:";

        public override void ResetEffects()
        {
            equipped = false;
            transformAutoStar = false;
            transformCoopStar = false;
            starSetTier = 0;
        }
        public static float GetCoopManaCostReduction(int tier) => 0.22f + 0.03f * tier;
        public static int GetAutoMagicCrit(int tier) => (int)System.Math.Round(12f + 3f * tier);
        public static int GetCoopMaxMana(int tier) => 80 + 20 * tier;
        public static float GetAutoMagicDamage(int tier) => 0.25f;


        public override void PostUpdateEquips()
        {
            if (!equipped)
                return;

            // 防御惩罚：全身三件护甲防御之和 × 0.3，向下取整。
            int armorDefense = Player.armor[0].defense + Player.armor[1].defense + Player.armor[2].defense;
            int defenseReduction = (int)System.Math.Floor(armorDefense * 0.3f);
            Player.statDefense -= defenseReduction;

            // 魔能转化后，把套装效果文本也替换成转化后的说明。
            if (!transformAutoStar && !transformCoopStar)
                return;

            string originalBonus = Player.setBonus;
            string autoStarText = "";
            string coopStarText = "";

            if (transformAutoStar)
            {
                int magicDamagePercent = (int)System.Math.Round((1f + GetAutoMagicDamage(starSetTier)) * 100f);
                int magicCrit = GetAutoMagicCrit(starSetTier);

                autoStarText = TransformTextColor + Language.GetTextValue(
                    "Mods.TheStarGodSword.ArmorSet.MagicEnergyCrystalAuto",
                    magicDamagePercent,
                    magicCrit) + "]";
            }

            if (transformCoopStar)
            {
                int manaCostReduction = (int)System.Math.Round(GetCoopManaCostReduction(starSetTier) * 100f);
                int maxMana = GetCoopMaxMana(starSetTier);

                coopStarText = TransformTextColor + Language.GetTextValue(
                    "Mods.TheStarGodSword.ArmorSet.MagicEnergyCrystalCoop",
                    manaCostReduction,
                    maxMana) + "]";
            }

            string transformedText;
            if (transformAutoStar && transformCoopStar)
                transformedText = autoStarText + "\n" + coopStarText;
            else if (transformAutoStar)
                transformedText = autoStarText;
            else
                transformedText = coopStarText;

            // 只保留原本的增伤/复活描述，移除已经被转化的召唤效果描述。
            string originalFirstLine = "";
            if (!string.IsNullOrEmpty(originalBonus))
            {
                int newlineIndex = originalBonus.IndexOf('\n');
                originalFirstLine = newlineIndex >= 0
                    ? originalBonus.Substring(0, newlineIndex).TrimEnd('\r')
                    : originalBonus;
            }

            Player.setBonus = string.IsNullOrEmpty(originalFirstLine)
                ? transformedText
                : originalFirstLine + "\n" + transformedText;
        }

        /// <summary>
        /// 当前是否拥有“自动召唤星星”套装效果。
        /// </summary>
        public static bool HasAutoStarSet(Player player)
        {
            return IsArmorSet<StarTravelHelmet, FollowingTheStars, StarTravelLeggings>(player)
                || IsArmorSet<StarHood, FollowingTheStars, StarTravelLeggings>(player)
                || IsArmorSet<StarHood, StarArmor, StarShining>(player)
                || IsArmorSet<StarHood, FollowingTheStars, StarShining>(player)
                || IsArmorSet<TrueStarHood, TrueStarArmor, TrueStarLeggings>(player)
                || IsArmorSet<TrueStarHood, LegendaryStarArmor, TrueStarLeggings>(player);
        }

        /// <summary>
        /// 当前是否拥有“协同星星攻击”套装效果。
        /// </summary>
        public static bool HasCoopStarSet(Player player)
        {
            return IsArmorSet<StarTravelHelmet, StarTravel, StarTravelLeggings>(player)
                || IsArmorSet<StarHood, StarArmor, StarShining>(player)
                || IsArmorSet<StarHood, FollowingTheStars, StarShining>(player)
                || IsArmorSet<TrueStarHood, TrueStarArmor, TrueStarLeggings>(player)
                || IsArmorSet<TrueStarHood, LegendaryStarArmor, TrueStarLeggings>(player);
        }

        /// <summary>
        /// 当前星星套装效果提供的“全伤害增加”数值，没有套装时返回 0。
        /// 数值与各护甲文件的 UpdateArmorSet 一一对应，改动护甲数值时需要同步这里。
        /// </summary>
        public static float GetStarSetGenericDamage(Player player)
        {
            if (IsArmorSet<TrueStarHood, LegendaryStarArmor, TrueStarLeggings>(player))
                return 0.40f;   // 传奇星星套装

            if (IsArmorSet<TrueStarHood, TrueStarArmor, TrueStarLeggings>(player))
                return 0.30f;   // 真·星星套装

            if (IsArmorSet<StarHood, StarArmor, StarShining>(player))
                return 0.23f;   // 星星甲套装（4a）

            if (IsArmorSet<StarHood, FollowingTheStars, StarShining>(player))
                return 0.10f;   // 星辉腿套装（4b）

            if (IsArmorSet<StarHood, FollowingTheStars, StarTravelLeggings>(player))
                return 0.11f;   // 星星兜帽套装（3）

            if (IsArmorSet<StarTravelHelmet, FollowingTheStars, StarTravelLeggings>(player))
                return 0.08f;   // 星之追随套装（2）

            if (IsArmorSet<StarTravelHelmet, StarTravel, StarTravelLeggings>(player))
                return 0.06f;   // 星旅套装（1）

            return 0f;
        }

        /// <summary>
        /// 根据当前装备的星星护甲判断套装等级。
        /// 等级只用于魔能水晶的转化数值，不直接参与套装判定。
        /// </summary>
        public static int GetStarSetTier(Player player)
        {
            if (IsArmorSet<TrueStarHood, LegendaryStarArmor, TrueStarLeggings>(player))
                return 6;

            if (IsArmorSet<TrueStarHood, TrueStarArmor, TrueStarLeggings>(player))
                return 5;

            if (IsArmorSet<StarHood, StarArmor, StarShining>(player)
                || IsArmorSet<StarHood, FollowingTheStars, StarShining>(player))
                return 4;

            if (IsArmorSet<StarHood, FollowingTheStars, StarTravelLeggings>(player))
                return 3;

            if (IsArmorSet<StarTravelHelmet, FollowingTheStars, StarTravelLeggings>(player))
                return 2;

            if (IsArmorSet<StarTravelHelmet, StarTravel, StarTravelLeggings>(player))
                return 1;

            return 0;
        }

        private static bool IsArmorSet<THead, TBody, TLegs>(Player player)
            where THead : ModItem
            where TBody : ModItem
            where TLegs : ModItem
        {
            return player.armor[0].type == ModContent.ItemType<THead>()
                && player.armor[1].type == ModContent.ItemType<TBody>()
                && player.armor[2].type == ModContent.ItemType<TLegs>();
        }
    }
}
