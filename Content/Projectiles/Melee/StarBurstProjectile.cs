using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarBurstProjectile : ModProjectile
    {
        private bool _hasHitFirst = false; // 标记是否已首次命中

        public override void SetDefaults()
        {
            Projectile.width = 15;
            Projectile.height = 15;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 3;
            Projectile.timeLeft = 60;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.5f;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;

            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 1f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.alpha = 120;
            }

            Lighting.AddLight(Projectile.Center, 0.8f, 0.6f, 0.2f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!_hasHitFirst)
            {
                // ★ 首次命中：大爆炸 + 次生弹幕
                _hasHitFirst = true;
                SpawnBigExplosion(Projectile.Center);
                SpawnSecondaryProjectiles(Projectile.Center);
            }
            else
            {
                // ★ 后续命中：小爆炸
                SpawnSmallExplosion(Projectile.Center);
            }
        }

        // ★ 首次命中：大爆炸
        private void SpawnBigExplosion(Vector2 center)
        {
            for (int i = 0; i < 25; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(40f, 40f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.GoldFlame, 0f, 0f, 0, default, 1.8f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(3f, 6f);
                dust.alpha = 60;
            }
            for (int i = 0; i < 10; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(30f, 30f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Electric, 0f, 0f, 0, default, 1f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(2f, 4f);
                dust.alpha = 40;
            }
        }

        // ★ 后续命中：小爆炸
        private void SpawnSmallExplosion(Vector2 center)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(20f, 20f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.GoldFlame, 0f, 0f, 0, default, 1.2f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(2f, 4f);
                dust.alpha = 100;
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(15f, 15f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Electric, 0f, 0f, 0, default, 0.6f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(1f, 2f);
                dust.alpha = 80;
            }
        }

        // ★ 首次命中时生成次生弹幕
        // ★ 首次命中时生成次生弹幕（随机散射）
        private void SpawnSecondaryProjectiles(Vector2 center)
        {
            int count = Main.rand.Next(3, 6); // 随机 3-6 枚
            float speed = Main.rand.NextFloat(4f, 8f); // 随机速度 4-8
            for (int i = 0; i < count; i++)
            {
                float angle = Main.rand.NextFloat(MathHelper.TwoPi); // 完全随机方向
                Vector2 velocity = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * speed;
                int damage = (int)(Projectile.damage * 0.4f); // 伤害 40%
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, velocity,
                    ModContent.ProjectileType<StarBurstSecondary>(), damage, Projectile.knockBack * 0.6f, Projectile.owner);
            }
        }

        // ★ 消失时不产生特效（直接为空）
        public override void OnKill(int timeLeft)
        {
            // 留空，不产生任何特效
        }
    }
}