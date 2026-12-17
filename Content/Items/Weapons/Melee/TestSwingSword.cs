using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 测试剑：循环下砍→上砍→圆砍，圆砍时八方向射出彩虹星弹。
    /// 定位：花后（对标泰拉刃），通过正常流程获取。
    /// </summary>
    public class TestSwingSword : ModItem
    {
        private static int _swingIndex;
        // 挥砍顺序：下砍(1) → 上砍(0) → 圆砍(2)
        private static readonly int[] SwingSequence = { 1, 0, 2 };

        public override void SetDefaults()
        {
            Item.width = 60;
            Item.height = 60;
            Item.damage = 100;
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 5f; // 参照泰拉刃 6.5 / 神圣之剑 4.5
            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.TestSwingProj>();
            Item.shootSpeed = 1f;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.rare = ItemRarityID.Yellow; // 花后，对标泰拉刃
            Item.value = Item.sellPrice(gold: 6);
        }

        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            position = player.MountedCenter;
            velocity = Vector2.Zero;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int swing = SwingSequence[_swingIndex % 3];
            _swingIndex++;
            float atkSpeed = player.GetAttackSpeed(DamageClass.Melee);
            float weaponScale = player.GetAdjustedItemScale(player.HeldItem);
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback,
                player.whoAmI, ai0: swing, ai1: atkSpeed, ai2: weaponScale);
            return false;
        }

        public override void AddRecipes()
        {
            // 花后配方（对标泰拉刃）：
            // 叶绿锭 ×20 + 坠落之星 ×30 + 光明之魂 ×15 + 水晶碎块 ×10
            CreateRecipe()
                .AddIngredient(ItemID.ChlorophyteBar, 20)
                .AddIngredient(ItemID.FallenStar, 30)
                .AddIngredient(ItemID.SoulofLight, 15)
                .AddIngredient(ItemID.CrystalShard, 10)
                .AddTile(TileID.MythrilAnvil) // 秘银/山铜砧
                .Register();
        }
    }
}
