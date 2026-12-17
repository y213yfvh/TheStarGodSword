using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class StellarBow : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 160;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 32;
            Item.height = 64;
            Item.useTime = 25;
            Item.useAnimation = 25;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 4;
            Item.crit = 10;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item5;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<StellarArrowProjectile>();
            Item.shootSpeed = 60f;
            Item.useAmmo = AmmoID.Arrow;
            Item.noMelee = true;
        }

        public override bool Shoot(Player player, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 每次射击 5 支箭矢
            int arrowCount = 5;
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDir = (mousePos - player.Center).SafeNormalize(Vector2.Zero);

            // 中间那支是星光箭，其余为弹药类型
            int starArrowType = ModContent.ProjectileType<StellarArrowProjectile>();

            // 实际伤害倍率：面板 50 × 10 = 500
            float damageMult = 1.9f;

            // 平行偏移量（垂直于飞行方向）
            Vector2 perpendicular = new Vector2(-shootDir.Y, shootDir.X);

            for (int i = 0; i < arrowCount; i++)
            {
                float offset = (i - 2) * 8f;
                Vector2 arrowPosition = position + perpendicular * offset;
                Vector2 arrowVelocity = shootDir * Item.shootSpeed;

                int projectileType = (i == 2) ? starArrowType : type;
                int arrowDamage = (int)(damage * damageMult * 0.5);

                // 生成射弹
                int idx = Projectile.NewProjectile(source, arrowPosition, arrowVelocity, projectileType, arrowDamage, knockback, player.whoAmI);
                if (projectileType != starArrowType && idx >= 0 && idx < Main.projectile.Length)
                {
                    Main.projectile[idx].extraUpdates = 2;
                    Common.GlobalProjectiles.StellarBowGlobalProjectile.NoGravityArrows.Add(idx);
                }
            }

            return false;
        }
    }
}