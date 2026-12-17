using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 类星体爆发射弹 —— 高速追踪，明亮光迹，命中生成类星体信标
    /// </summary>
    public class QuasarBlast : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 120;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.aiStyle = -1;
            Projectile.light = 1.2f;
        }

        public override void AI()
        {
            Projectile.rotation += 0.15f;

            // 追踪最近敌人
            NPC target = null;
            float closestDist = 600f;
            for (int i = 0; i < Main.maxNPCs; i++)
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

                if (Projectile.velocity.Length() < 0.5f)
                {
                    Projectile.velocity = toTarget * 28f;
                }
                else
                {
                    float homingStrength = 0.10f;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                        toTarget * Projectile.velocity.Length(), homingStrength);
                    Projectile.velocity.Normalize();
                    Projectile.velocity *= 28f;
                }
            }

            // 类星体尾迹
            for (int i = 0; i < 1; i++)
            {
                Vector2 dustPos = Projectile.Center - Projectile.velocity * 0.3f
                    + Main.rand.NextVector2Circular(6f, 6f);
                Dust d = Dust.NewDustPerfect(dustPos, DustID.YellowStarDust,
                    -Projectile.velocity * Main.rand.NextFloat(0.1f, 0.3f),
                    30, default, 1.4f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 不在此生成 Quasar，由 OnKill 统一处理避免双倍
        }

        public override void OnKill(int timeLeft)
        {
            SpawnQuasar(Projectile.Center);
        }

        private void SpawnQuasar(Vector2 pos)
        {
            int q = Projectile.NewProjectile(Projectile.GetSource_FromThis(), pos, Vector2.Zero,
                ModContent.ProjectileType<QuasarProjectile>(),
                (int)(Projectile.damage * 0.8f), 5f, Projectile.owner, 2.5f);

            if (q >= 0 && q < Main.projectile.Length)
            {
                Main.projectile[q].Center = pos;
                Main.projectile[q].velocity = Vector2.Zero;
            }

            // 向外爆发粒子
            for (int i = 0; i < 10; i++)
            {
                Vector2 outward = Main.rand.NextVector2Circular(1f, 1f);
                outward.Normalize();
                Dust.NewDustPerfect(pos, DustID.YellowStarDust,
                    outward * Main.rand.NextFloat(2f, 4f), 40, default, 2f).noGravity = true;
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 outward = Main.rand.NextVector2Circular(1f, 1f);
                outward.Normalize();
                Dust.NewDustPerfect(pos, DustID.WhiteTorch,
                    outward * Main.rand.NextFloat(1f, 3f), 30, default, 1.5f).noGravity = true;
            }
        }
    }
}
