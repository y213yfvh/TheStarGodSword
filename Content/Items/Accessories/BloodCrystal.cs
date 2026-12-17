using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Accessories
{
    /// <summary>
    /// 血肉水晶：以生命换取向星星套装倾斜的加成。
    /// 防御力增加全身三件护甲防御之和的 8%（向上取整）。
    /// 装备星星套装时：自动星星攻击间隔 60 → 40 帧，协同星星攻击伤害 +20%。
    /// 作为代价，全伤害降低 50%，但近战伤害 +50% 抵消，即除近战外全伤害降低 50%。
    /// </summary>
    public class BloodCrystal : ModItem, ICrystalAccessory
    {
        /// <summary>装备血肉水晶时，自动星星的攻击间隔（帧）。</summary>
        public const int AutoStarInterval = 40;

        /// <summary>未装备血肉水晶时，自动星星的攻击间隔（帧）。</summary>
        public const int DefaultAutoStarInterval = 60;

        /// <summary>装备血肉水晶时，协同星星攻击伤害的倍率。</summary>
        public const float CoopStarDamageMultiplier = 1.2f;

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
            // 与同为水晶系的饰品互斥：血肉水晶和魔能水晶不能同时装备。
            if (equippedItem.ModItem is ICrystalAccessory && equippedItem.type != Item.type)
                return false;

            return true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // 互斥兜底：同时装上多颗水晶时，只有扫描顺序最靠前的那颗生效。
            if (!CrystalAccessoryHelper.IsActiveCrystal(player, Item.type))
                return;

            BloodCrystalPlayer bloodCrystalPlayer = player.GetModPlayer<BloodCrystalPlayer>();
            bloodCrystalPlayer.equipped = true;

            // 代价：全伤害降低 50%，近战再补回 50%。
            // 由于 GetDamage(DamageClass.X) 会与 Generic 合并，最终效果为：除近战外全伤害降低 50%。
            // 使用 Generic 也能覆盖其它模组的自定义伤害类型。
            player.GetDamage(DamageClass.Generic) -= 0.5f;
            player.GetDamage(DamageClass.Melee) += 0.5f;
        }

        public override void AddRecipes()
        {
            // 主配方（猩红世界）：猩红锭。
            Recipe recipe1 = CreateRecipe();
            recipe1.AddIngredient(ItemID.ManaCrystal, 1);
            recipe1.AddIngredient(ItemID.CrimtaneBar, 50);
            recipe1.AddIngredient(ItemID.SunplateBlock, 30);
            recipe1.AddIngredient(ItemID.FallenStar, 100);
            recipe1.AddTile(TileID.TinkerersWorkbench);
            recipe1.Register();

            // 主配方（腐化世界）：魔矿锭。
            Recipe recipe2 = CreateRecipe();
            recipe2.AddIngredient(ItemID.ManaCrystal, 1);
            recipe2.AddIngredient(ItemID.DemoniteBar, 50);
            recipe2.AddIngredient(ItemID.SunplateBlock, 30);
            recipe2.AddIngredient(ItemID.FallenStar, 100);
            recipe2.AddTile(TileID.TinkerersWorkbench);
            recipe2.Register();

            // 第二种配方：徽章路线。
            Recipe recipe3 = CreateRecipe();
            recipe3.AddIngredient(ItemID.WarriorEmblem, 1);
            recipe3.AddIngredient(ItemID.ManaCrystal, 1);
            recipe3.AddTile(TileID.MythrilAnvil);
            recipe3.Register();
        }
    }
}
