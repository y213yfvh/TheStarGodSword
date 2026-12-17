using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class StellarCannon : ModItem
    {
        // ★ 伤害系数：面板伤害乘以该系数为实际伤害
        private const float DamageMultiplier = 2.5f;

        public override void SetDefaults()
        {
            Item.damage = 80; // 面板伤害
            Item.DamageType = DamageClass.Ranged;
            Item.width = 40;
            Item.height = 24;
            Item.useTime = 40;
            Item.useAnimation = 40;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 2;
            Item.crit = 14;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item11;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<StellarCannonProjectile>();
            Item.shootSpeed = 10f;
            Item.noMelee = true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDir = (mousePos - player.Center).SafeNormalize(Vector2.Zero);
            Vector2 shootVelocity = shootDir * Item.shootSpeed;

            // ★ 实际伤害 = 面板伤害 × 伤害系数
            int actualDamage = (int)(damage * DamageMultiplier);
            Projectile.NewProjectile(source, position, shootVelocity, type, actualDamage, knockback, player.whoAmI);

            return false;
        }
    }
}