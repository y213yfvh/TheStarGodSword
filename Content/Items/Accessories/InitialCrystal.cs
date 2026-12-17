using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Accessories
{
    /// <summary>
    /// 初始水晶：为「只穿原版护甲」的玩法准备的水晶。
    /// 只要三件护甲里没有任何模组护甲（本模组星星套装也算模组护甲），就获得：
    /// 全部伤害 ×1.25（增伤区乘算，写法同魔能水晶的转化）、暴击 +8%、攻速 +8%。
    /// 与其它水晶互斥，也只能放进专属星星水晶槽。
    /// </summary>
    public class InitialCrystal : ModItem, ICrystalAccessory
    {
        /// <summary>全部伤害的乘算倍率。</summary>
        public const float DamageMultiplier = 1.25f;

        /// <summary>暴击率加成（百分点）。</summary>
        public const int CritBonus = 8;

        /// <summary>攻速加成。</summary>
        public const float AttackSpeedBonus = 0.08f;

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

            // 只在没有穿任何模组护甲时生效（原版护甲、空槽都可以）。
            if (!WearsOnlyVanillaArmor(player))
                return;

            // 与魔能水晶的转化同样写在增伤区里乘算，而不是加算。
            player.GetDamage(DamageClass.Generic) *= DamageMultiplier;
            player.GetCritChance(DamageClass.Generic) += CritBonus;
            player.GetAttackSpeed(DamageClass.Generic) += AttackSpeedBonus;
        }

        /// <summary>三件护甲槽里是否都没有模组护甲。</summary>
        private static bool WearsOnlyVanillaArmor(Player player)
        {
            for (int i = 0; i < 3; i++)
            {
                Item item = player.armor[i];
                if (item != null && !item.IsAir && item.ModItem != null)
                    return false;
            }

            return true;
        }

        public override void AddRecipes()
        {
            Recipe recipe = CreateRecipe();
            recipe.AddIngredient(ItemID.ManaCrystal, 1);
            recipe.AddIngredient(ItemID.FallenStar, 50);
            recipe.AddIngredient(ItemID.SunplateBlock, 20);
            recipe.AddTile(TileID.TinkerersWorkbench);
            recipe.Register();
        }
    }
}
