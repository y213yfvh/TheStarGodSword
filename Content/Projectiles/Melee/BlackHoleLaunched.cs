using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class BlackHoleLaunched : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 120;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.aiStyle = -1;
            Projectile.light = 0.5f;
        }

        public override void AI()
        {
            Projectile.rotation += 0.1f;

            // 追踪最近敌人
            NPC target = null;
            float closestDist = 600f;
            for (int i = 0; i < Main.npc.Length; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && !npc.friendly && npc.lifeMax > 5 && npc.CanBeChasedBy())
                {
                    float dist = Vector2.Distance(Projectile.Center, npc.Center);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        target = npc;
                    }
                }
            }

            if (target != null)
            {
                Vector2 toTarget = target.Center - Projectile.Center;
                toTarget.Normalize();

                // 零速启动：直接飞向目标
                if (Projectile.velocity.Length() < 0.5f)
                {
                    Projectile.velocity = toTarget * 24f;
                }
                else
                {
                    float homingStrength = 0.12f;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                        toTarget * Projectile.velocity.Length(), homingStrength);
                    Projectile.velocity.Normalize();
                    Projectile.velocity *= 24f;
                }
            }

            // 浓密暗色尾迹
            for (int i = 0; i < 3; i++)
            {
                Vector2 dustPos = Projectile.Center - Projectile.velocity * 0.5f + Main.rand.NextVector2Circular(8f, 8f);
                Dust d = Dust.NewDustPerfect(dustPos, DustID.Shadowflame,
                    -Projectile.velocity * Main.rand.NextFloat(0.1f, 0.3f) + Main.rand.NextVector2Circular(1f, 1f),
                    100, default, 2f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            SpawnBlackHole(target.Center);
        }

        public override void OnKill(int timeLeft)
        {
            SpawnBlackHole(Projectile.Center);
        }

        private void SpawnBlackHole(Vector2 pos)
        {
            int bh = Projectile.NewProjectile(Projectile.GetSource_FromThis(), pos, Vector2.Zero,
                ModContent.ProjectileType<BlackHoleProjectile>(),
                (int)(Projectile.damage * 0.8f), 5f, Projectile.owner, 1.4f);

            if (bh >= 0 && bh < Main.projectile.Length)
            {
                Main.projectile[bh].Center = pos;
                Main.projectile[bh].velocity = Vector2.Zero;
            }

            // 爆炸粒子
            for (int i = 0; i < 20; i++)
            {
                Dust.NewDustPerfect(pos, DustID.Shadowflame,
                    Main.rand.NextVector2Circular(4f, 4f), 150, default, 2f).noGravity = true;
            }
        }
    }
}
