using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarBurstSecondary : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 5;
            Projectile.height = 5;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 2;
            Projectile.timeLeft = 45;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.3f;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;

            if (Main.rand.NextBool(3))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 0.8f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.03f;
                dust.alpha = 150;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 小爆炸
            for (int i = 0; i < 6; i++)
            {
                Vector2 pos = Projectile.Center + Main.rand.NextVector2Circular(15f, 15f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.GoldFlame, 0f, 0f, 0, default, 1f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(1f, 3f);
                dust.alpha = 120;
            }
        }

        public override void OnKill(int timeLeft)
        {
            // 消失时无特效
        }
    }
}