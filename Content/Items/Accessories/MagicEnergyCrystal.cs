using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Accessories
{
    /// <summary>
    /// 魔能水晶：星星套装效果存在时，将套装效果转化为魔法向加成。
    /// 自动星星攻击 → 魔法伤害按增伤区乘算 + 魔法暴击率。
    /// 协同星星攻击 → 降低魔力消耗 + 提高最大魔力。
    /// 作为代价，全伤害降低 50%，但魔法伤害 +50% 抵消，即除魔法外全伤害降低 50%。
    /// </summary>
    public class MagicEnergyCrystal : ModItem, ICrystalAccessory
    {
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
            // 与同为水晶系的饰品互斥：魔能水晶和血肉水晶不能同时装备。
            if (equippedItem.ModItem is ICrystalAccessory && equippedItem.type != Item.type)
                return false;

            return true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // 互斥兜底：同时装上多颗水晶时，只有扫描顺序最靠前的那颗生效。
            if (!CrystalAccessoryHelper.IsActiveCrystal(player, Item.type))
                return;

            MagicEnergyCrystalPlayer crystalPlayer = player.GetModPlayer<MagicEnergyCrystalPlayer>();
            int tier = MagicEnergyCrystalPlayer.GetStarSetTier(player);

            crystalPlayer.equipped = true;
            crystalPlayer.starSetTier = tier;
            crystalPlayer.transformAutoStar = MagicEnergyCrystalPlayer.HasAutoStarSet(player);
            crystalPlayer.transformCoopStar = MagicEnergyCrystalPlayer.HasCoopStarSet(player);

            // 自动召唤星星 → 魔法伤害乘算 + 魔法暴击率。
            if (crystalPlayer.transformAutoStar)
            {
                // 不使用最终伤害区，而是在增伤区手动乘算：
                // 最终魔法伤害倍率 = 原有增伤 × (1 + 转化值)。
                player.GetDamage(DamageClass.Magic) *= 1f + MagicEnergyCrystalPlayer.GetAutoMagicDamage(tier);
                player.GetCritChance(DamageClass.Magic) += MagicEnergyCrystalPlayer.GetAutoMagicCrit(tier);
            }

            // 协同星星攻击 → 减少魔力消耗 + 最大魔力。
            if (crystalPlayer.transformCoopStar)
            {
                float manaCostReduction = MagicEnergyCrystalPlayer.GetCoopManaCostReduction(tier);
                player.manaCost = System.Math.Max(0.1f, player.manaCost - manaCostReduction);
                player.statManaMax2 += MagicEnergyCrystalPlayer.GetCoopMaxMana(tier);
            }

            // 代价：全伤害降低 50%，魔法再补回 50%。
            // 由于 GetDamage(DamageClass.X) 会与 Generic 合并，最终效果为：除魔法外全伤害降低 50%。
            // 使用 Generic 也能覆盖其它模组的自定义伤害类型。
            player.GetDamage(DamageClass.Generic) -= 0.5f;
            player.GetDamage(DamageClass.Magic) += 0.5f;
        }

        public override void AddRecipes()
        {
            // 配方一：魔力水晶路线。
            Recipe recipe1 = CreateRecipe();
            recipe1.AddIngredient(ItemID.ManaCrystal, 10);
            recipe1.AddIngredient(ItemID.SunplateBlock, 20);
            recipe1.AddIngredient(ItemID.MeteoriteBar, 50);
            recipe1.AddIngredient(ItemID.JungleHat, 1);
            recipe1.AddIngredient(ItemID.JungleShirt, 1);
            recipe1.AddIngredient(ItemID.JunglePants, 1);
            recipe1.AddTile(TileID.TinkerersWorkbench);
            recipe1.Register();

            // 配方二：徽章路线。
            Recipe recipe2 = CreateRecipe();
            recipe2.AddIngredient(ItemID.SorcererEmblem, 1);
            recipe2.AddIngredient(ItemID.ManaCrystal, 3);
            recipe2.AddTile(TileID.MythrilAnvil);
            recipe2.Register();
        }
    }

    /// <summary>
    /// 水晶系饰品的共用标记接口：水晶之间互斥，不能同时装备。
    /// 只有一行声明，就不单独占一个文件了。
    /// </summary>
    public interface ICrystalAccessory { }

    /// <summary>水晶互斥判定的共用逻辑。</summary>
    public static class CrystalAccessoryHelper
    {
        // Player.armor 的布局：0-2 护甲，3-9 功能性饰品，10-19 外观（外观槽 = 功能槽 + 10）。
        // 互斥只看功能性饰品槽，外观槽里的水晶是纯装饰，不参与判定。
        private const int AccessorySlotStart = 3;
        private const int AccessorySlotEnd = 9;

        /// <summary>
        /// 玩家功能性饰品槽（含专属水晶槽）里第一颗水晶的物品类型，没有则返回 0。
        /// 扫描顺序固定，结果不依赖各钩子的调用顺序。
        /// </summary>
        public static int GetEquippedCrystalType(Player player)
        {
            for (int i = AccessorySlotStart; i <= AccessorySlotEnd; i++)
            {
                Item item = player.armor[i];
                if (item != null && item.ModItem is ICrystalAccessory)
                    return item.type;
            }

            Item slotItem = ModContent.GetInstance<AccessorySlots.CrystalAccessorySlot>().FunctionalItem;
            if (slotItem != null && slotItem.ModItem is ICrystalAccessory)
                return slotItem.type;

            return 0;
        }

        /// <summary>
        /// 普通功能性饰品槽里是否装备了另一颗（不同于 ignoreType 的）水晶。
        /// 刻意不看专属水晶槽：往专属槽里放水晶时，槽里当前那颗马上就会被换下来，不能算冲突，
        /// 否则槽里的水晶就没法直接换成另一颗了。
        /// </summary>
        public static bool HasCrystalInNormalSlots(Player player, int ignoreType)
        {
            for (int i = AccessorySlotStart; i <= AccessorySlotEnd; i++)
            {
                Item item = player.armor[i];
                if (item != null && item.ModItem is ICrystalAccessory && item.type != ignoreType)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 当前这颗水晶是否是被采纳的那一颗。
        /// 兜底规则：只要在能看到的槽位（功能性饰品槽 + 专属水晶槽）里没发现**别的水晶**，就放它生效；
        /// 发现有另一颗时，只有扫描顺序最靠前的那颗生效。
        /// 「没发现」也放行是为了兼容别的模组添加的额外饰品槽：那种槽的物主不在 Player.armor 里，我扫不到，
        /// 但那里水晶的 UpdateAccessory 照样会被调用，不能因为看不见就把它禁掉。
        /// </summary>
        public static bool IsActiveCrystal(Player player, int crystalType)
        {
            int scanned = GetEquippedCrystalType(player);
            return scanned == 0 || scanned == crystalType;
        }
    }
}
