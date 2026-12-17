using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StellarArrowShard : ModProjectile
    {
        private const float _gravity = 0.25f;

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 3;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 15;
            Projectile.timeLeft = 120;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.light = 0.4f;
            Projectile.extraUpdates = 2;
        }

        public override void AI()
        {
            // 抛物线重力（照搬 StellarDagger 写法）
            Projectile.velocity.Y += _gravity;

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 0.7f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
        }
    }
}
