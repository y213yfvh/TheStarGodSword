using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StellarArrowProjectile : ModProjectile
    {
        private bool _hasExploded = false;

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 3;
            Projectile.timeLeft = 180;
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.8f;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(3))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 1.2f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.alpha = 80;
            }
            if (Main.rand.NextBool(5))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Electric, 0f, 0f, 0, default, 0.8f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.03f;
                dust.alpha = 60;
            }

            Lighting.AddLight(Projectile.Center, 1.0f, 0.8f, 0.3f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Projectile.penetrate > 0 && !_hasExploded)
            {
                _hasExploded = true;
                SpawnStardustExplosion(Projectile.Center, size: "small");
                SpawnShards(target);
            }
        }

        private void SpawnShards(NPC target)
        {
            int shardType = ModContent.ProjectileType<StellarArrowShard>();
            int shardDamage = (int)(Projectile.damage * 0.14f);
            int count = Main.rand.Next(15, 25);

            for (int i = 0; i < count; i++)
            {
                Vector2 vel = new Vector2(
                    Main.rand.NextFloat(-3f, 3f),
                    Main.rand.NextFloat(-8f, 2f)) * Main.rand.NextFloat(2f, 4f);
                Projectile.NewProjectile(Projectile.GetSource_OnHit(target),
                    Projectile.Center, vel, shardType, shardDamage, 1f, Projectile.owner);
            }
        }

        public override void OnKill(int timeLeft)
        {
            SpawnStardustExplosion(Projectile.Center, size: "large");
        }

        private void SpawnStardustExplosion(Vector2 center, string size)
        {
            int count = size == "large" ? 30 : 15;
            float scale = size == "large" ? 2.0f : 1.4f;
            float radius = size == "large" ? 40f : 20f;

            for (int i = 0; i < count; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(radius, radius);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.GoldFlame, 0f, 0f, 0, default, scale);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(2f, 5f);
                dust.alpha = size == "large" ? 50 : 80;
            }
            for (int i = 0; i < count / 2; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(radius * 0.7f, radius * 0.7f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Electric, 0f, 0f, 0, default, scale * 0.6f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(1f, 3f);
                dust.alpha = size == "large" ? 30 : 60;
            }
        }
    }
}
