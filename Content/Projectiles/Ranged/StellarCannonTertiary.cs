using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StellarCannonTertiary : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 5;
            Projectile.height = 5;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 45;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.3f;
        }

        public override void AI()
        {
            // ★ 无追踪：保持直线飞行，只旋转和粒子
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(4))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Shadowflame, 0f, 0f, 0, default, 0.7f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.alpha = 120;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 pos = Projectile.Center + Main.rand.NextVector2Circular(10f, 10f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Shadowflame, 0f, 0f, 0, default, 0.8f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(0.5f, 1.5f);
                dust.alpha = 120;
            }
        }

        public override void OnKill(int timeLeft) { }
    }
}