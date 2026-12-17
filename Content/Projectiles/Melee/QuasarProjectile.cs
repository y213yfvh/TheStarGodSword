using Microsoft.Xna.Framework;
using TheStarGodSword.Helpers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 类星体信标 —— 固定位置，向外喷射高能粒子束，持续伤害范围内敌人
    /// </summary>
    public class QuasarProjectile : ModProjectile
    {
        private Vector2 _fixedPosition = Vector2.Zero;
        private int _spawnTimer = 0;
        private const int SpawnInterval = 15; // 每 15 帧喷射一次

        public override void SetDefaults()
        {
            Projectile.width = 100;
            Projectile.height = 100;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 70;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 40;
            Projectile.aiStyle = -1;
            Projectile.scale = 1f;
            Projectile.velocity = Vector2.Zero;
            Projectile.light = 1.5f;
        }

        public override void AI()
        {
            float sizeMult = Projectile.ai[0];
            if (sizeMult <= 0f) sizeMult = 1f;

            // 生命周期动画：快速膨胀 → 缓慢缩小
            if (Projectile.localAI[0] == 0f)
                Projectile.localAI[0] = Projectile.timeLeft;
            float lifeRatio = Projectile.timeLeft / Projectile.localAI[0];

            float animScale;
            if (lifeRatio > 0.75f)
            {
                // 前 25% 寿命：0.2 → 1.0 加速膨胀
                float t = (1f - lifeRatio) / 0.25f;
                animScale = MathHelper.Lerp(0.2f, 1f, t * t);
            }
            else
            {
                // 后 75% 寿命：1.0 → 0.25 缓慢缩小
                float t = 1f - (lifeRatio / 0.75f);
                animScale = MathHelper.Lerp(1f, 0.25f, t * t);
            }

            Projectile.scale = sizeMult * animScale;

            // 锁定位置
            if (_fixedPosition == Vector2.Zero)
                _fixedPosition = Projectile.Center;
            Projectile.Center = _fixedPosition;
            Projectile.velocity = Vector2.Zero;

            // ---- 向外辐射粒子（极少）----
            int rayCount = (int)(sizeMult * 0.5f);
            for (int i = 0; i < rayCount; i++)
            {
                float angle = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                float radius = Main.rand.NextFloat(30f, 60f) * sizeMult;
                Vector2 spawnPos = Projectile.Center + new Vector2(
                    (float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * radius;
                Vector2 outward = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle));
                Dust d = Dust.NewDustPerfect(spawnPos, DustID.YellowStarDust,
                    outward * Main.rand.NextFloat(4f, 8f) * sizeMult,
                    40, default, 1f + 0.3f * sizeMult);
                d.noGravity = true;
            }

            // ---- 十字喷流（更稀少）----
            for (int axis = 0; axis < 4; axis++)
            {
                if (!Main.rand.NextBool(8)) continue;
                float baseAngle = MathHelper.PiOver2 * axis;
                float angle = baseAngle + Main.rand.NextFloat(-0.1f, 0.1f);
                float radius = Main.rand.NextFloat(40f, 80f) * sizeMult;
                Vector2 spawnPos = Projectile.Center + new Vector2(
                    (float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * radius;
                Vector2 outward = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle));
                Dust d = Dust.NewDustPerfect(spawnPos, DustID.YellowStarDust,
                    outward * Main.rand.NextFloat(5f, 10f) * sizeMult,
                    30, default, 1.4f + 0.3f * sizeMult);
                d.noGravity = true;
            }

            // ---- 喷射射弹 ----
            _spawnTimer++;
            if (_spawnTimer >= SpawnInterval)
            {
                _spawnTimer = 0;
                EmitQuasarRays();
            }
        }

        private void EmitQuasarRays()
        {
            Player player = Main.player[Projectile.owner];
            if (player == null || !player.active) return;

            int rayCount = 4;
            for (int i = 0; i < rayCount; i++)
            {
                float angle = MathHelper.TwoPi * i / rayCount + Main.rand.NextFloat(-0.3f, 0.3f);
                Vector2 dir = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle));
                float speed = Main.rand.NextFloat(12f, 20f);

                Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                    _fixedPosition, dir * speed,
                    ModContent.ProjectileType<QuasarFragment>(),
                    (int)(Projectile.damage * 0.5f), 3f, Projectile.owner);
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(ModContent.BuffType<Buffs.QuasarDebuff>(), 10 * 60);
        }

        public override void OnKill(int timeLeft)
        {
            float sizeMult = Projectile.ai[0];
            if (sizeMult <= 0f) sizeMult = 1f;

            // 震屏
            ScreenShake.Add("Quasar", Projectile.Center, Vector2.UnitY, 1f, 3f, 6);

            // 向外爆射小射弹
            int fragCount = 5 + (int)(2 * sizeMult);
            for (int i = 0; i < fragCount; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(1f, 1f);
                vel.Normalize();
                vel *= Main.rand.NextFloat(8f, 18f) * sizeMult;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                    Projectile.Center, vel,
                    ModContent.ProjectileType<QuasarFragment>(),
                    (int)(Projectile.damage * 0.3f), 2f, Projectile.owner);
            }

            // 粒子
            for (int i = 0; i < 8; i++)
            {
                Vector2 outward = Main.rand.NextVector2Circular(1f, 1f);
                outward.Normalize();
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    outward * Main.rand.NextFloat(2f, 5f) * sizeMult,
                    30, default, 1.6f * sizeMult);
                d.noGravity = true;
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 outward = Main.rand.NextVector2Circular(1f, 1f);
                outward.Normalize();
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.WhiteTorch,
                    outward * Main.rand.NextFloat(1.5f, 3f) * sizeMult,
                    20, default, 1f * sizeMult);
                d.noGravity = true;
            }
        }
    }
}
