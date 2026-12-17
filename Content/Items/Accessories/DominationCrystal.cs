using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Accessories
{
    /// <summary>
    /// 统御水晶：把星星套装的两颗星星变成两个**不占仆从栏**的召唤物。
    /// 自动星星 → 智能撞击星星（追击离玩家最近的敌人，300 像素内进入撞击模式）。
    /// 协同星星 → 智能射击星星（每 0.2 秒向最近的敌人发射星星射弹）。
    /// 代价：防御力下降护甲防御之和的 45%，且除召唤伤害外全伤害降低 80%。
    /// 额外收益：仆从栏 +套装等级，鞭子范围 +30%，且装备星星套装时再加 2×tier²% 召唤伤害（tier1 +2% … tier6 +72%）。
    /// 与其它水晶互斥，也只能放进专属星星水晶槽。
    /// </summary>
    public class DominationCrystal : ModItem, ICrystalAccessory
    {
        /// <summary>护甲防御之和被削减的比例。</summary>
        public const float ArmorDefenseReductionRatio = 0.45f;

        /// <summary>装备星星套装时的召唤伤害加成百分比：该值 × tier²（tier1 +2% … tier6 +72%）。</summary>
        public const int StarSetSummonDamagePercentPerTierSquare = 2;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.Orange;
            Item.accessory = true;
        }

        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            // 与同为水晶系的饰品互斥。
            if (equippedItem.ModItem is ICrystalAccessory && equippedItem.type != Item.type)
                return false;

            return true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // 互斥兜底：同时装上多颗水晶时，只有扫描顺序最靠前的那颗生效。
            if (!CrystalAccessoryHelper.IsActiveCrystal(player, Item.type))
                return;

            player.GetModPlayer<DominationCrystalPlayer>().equipped = true;

            // 代价：全伤害降低 80%，召唤伤害再补回 80%，即除召唤伤害外全伤害降低 80%。
            // GetDamage(X) 会与 Generic 合并，所以这样写正好只保住召唤伤害。
            player.GetDamage(DamageClass.Generic) -= 0.8f;
            player.GetDamage(DamageClass.Summon) += 0.8f;
        }

        public override void AddRecipes()
        {
            // 配方为初版占位，可随时调整。
            Recipe recipe1 = CreateRecipe();
            recipe1.AddIngredient(ItemID.ManaCrystal, 1);
            recipe1.AddIngredient(ItemID.SunplateBlock, 30);
            recipe1.AddIngredient(ItemID.FallenStar, 100);
            recipe1.AddIngredient(ItemID.ObsidianHelm, 1);
            recipe1.AddIngredient(ItemID.ObsidianShirt, 1);
            recipe1.AddIngredient(ItemID.ObsidianPants, 1);
            recipe1.AddTile(TileID.TinkerersWorkbench);
            recipe1.Register();

            Recipe recipe2 = CreateRecipe();
            recipe2.AddIngredient(ItemID.SummonerEmblem, 1);
            recipe2.AddIngredient(ItemID.ManaCrystal, 1);
            recipe2.AddTile(TileID.MythrilAnvil);
            recipe2.Register();
        }
    }
}
