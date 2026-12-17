using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 弹雨：以子弹为弹药，像代达罗斯风暴弓一样从高空落下弹雨。
    /// 每次攻击生成 5 颗垂直下坠的弹药射弹。
    /// </summary>
    public class BulletRain : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 78;
            Item.height = 36;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.buyPrice(gold: 15);

            Item.damage = 12;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 3f;
            Item.crit = 0;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 4;
            Item.useAnimation = 20;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item11;
            Item.noMelee = true;
            Item.shootSpeed = 18f;
            Item.ArmorPenetration = 40;

            // 消耗子弹，实际射弹由 Shoot 重写为从天而降
            Item.useAmmo = AmmoID.Bullet;
            Item.shoot = ProjectileID.Bullet;
        }

        public override Vector2? HoldoutOffset()
        {
            // 抬向天空方向的偏移
            return new Vector2(-4f, 8f);
        }

        public override bool CanConsumeAmmo(Item ammo, Player player)
        {
            // 80% 概率不消耗弹药（即只有 20% 概率消耗）
            return Main.rand.Next(100) < 20;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 从玩家上方 1000 像素落下
            float spawnY = player.Center.Y - 1000f;
            float fallSpeed = 12f;

            // 叶绿弹太超模：在弹雨里单独削弱弹药伤害
            if (source.AmmoItemIdUsed == ItemID.ChlorophyteBullet)
            {
                damage = (int)(damage * 0.5f);
                if (damage < 1)
                    damage = 1;
            }

            Vector2 mouse = Main.MouseWorld;

            // 1 颗固定在光标瞄准位置上方
            int idx = Projectile.NewProjectile(source, new Vector2(mouse.X, spawnY),
                new Vector2(0f, fallSpeed), type, damage, knockback, player.whoAmI);
            if (idx >= 0 && idx < Main.maxProjectiles)
                Main.projectile[idx].damage = damage; // 防止弹药自带射弹覆盖伤害

            // 其余 4 颗在玩家左右 1500 像素范围内随机生成
            for (int i = 0; i < 4; i++)
            {
                float x = player.Center.X + Main.rand.NextFloat(-1500f, 1500f);
                idx = Projectile.NewProjectile(source, new Vector2(x, spawnY),
                    new Vector2(0f, fallSpeed), type, damage, knockback, player.whoAmI);
                if (idx >= 0 && idx < Main.maxProjectiles)
                    Main.projectile[idx].damage = damage;
            }

            return false;
        }
    }
}
