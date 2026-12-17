using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class StellarBurst : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 300; // ★ 本体伤害提升到 300
            Item.DamageType = DamageClass.Melee;
            Item.width = 80;
            Item.height = 80;
            Item.scale = 0.8f;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 12;
            Item.crit = 15;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.noMelee = false;
            Item.shoot = ModContent.ProjectileType<StarBurstProjectile>();
            Item.shootSpeed = 25f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 刀光射弹（纯视觉）
            float direction = player.direction;
            float maxTime = player.itemAnimationMax;
            float scale = player.GetAdjustedItemScale(Item) * 80f / 120f;
            Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                ModContent.ProjectileType<StarSwordSwingEnergyOfBurst>(),
                0, 0f, player.whoAmI, direction, maxTime, scale);

            // 发射星星碎片，伤害巨幅削弱（仅为本体的 1/10）
            int count = Main.rand.Next(5, 15);
            float spreadAngle = MathHelper.ToRadians(25);
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDir = (mousePos - player.Center).SafeNormalize(Vector2.Zero);

            int starDamage = (int)(damage * 0.1f); // ★ 伤害降低到 10%
            if (starDamage < 1) starDamage = 1;

            for (int i = 0; i < count; i++)
            {
                float angleOffset = Main.rand.NextFloat(-spreadAngle / 2, spreadAngle / 2);
                Vector2 vel = shootDir.RotatedBy(angleOffset) * Item.shootSpeed * Main.rand.NextFloat(0.85f, 1.15f);
                Projectile.NewProjectile(source, position, vel, type, starDamage, knockback, player.whoAmI);
            }

            return false;
        }
    }
}