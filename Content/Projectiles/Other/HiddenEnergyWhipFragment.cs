using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.DamageClasses;

namespace TheStarGodSword.Content.Projectiles.Other
{
    /// <summary>
    /// 隐能碎片：次生弹幕，样式类似隐形能量发射器射弹，但更小、振幅更小。
    /// </summary>
    public class HiddenEnergyWhipFragment : ModProjectile
    {
        private float _particleTimer;

        public override void SetDefaults()
        {
            Projectile.width = 29;
            Projectile.height = 29;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<MeleeSummonHybrid>();
            Projectile.tileCollide = false;
            Projectile.penetrate = -1; // 可穿透多个敌人
            Projectile.timeLeft = 240; // 延长持续时间
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 25;
            Projectile.aiStyle = -1;
            Projectile.light = 0.3f;
            Projectile.ai[1] = -1f; // 最近命中目标；-1 表示尚未命中
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            // 与隐形能量发射器相同的锁定机制：
            // 优先追踪未命中过的目标；30 帧内没找到其它目标则回锁旧目标
            int lastHit = (int)Projectile.ai[1];
            Projectile.ai[2]++;

            NPC target = null;
            NPC fallbackTarget = null;
            float minDist = float.MaxValue;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(this))
                    continue;

                if (npc.whoAmI == lastHit)
                {
                    if (Projectile.ai[2] >= 30)
                        fallbackTarget = npc;
                    continue;
                }

                float dist = Vector2.Distance(Projectile.Center, npc.Center);
                if (dist < minDist)
                {
                    minDist = dist;
                    target = npc;
                }
            }

            if (target == null && fallbackTarget != null)
                target = fallbackTarget;

            if (target != null)
            {
                Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 11f;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.1f);
            }

            // 两组金色粒子：从射弹中心出发，沿射弹左右方向做相反简谐运动（更小版）
            _particleTimer++;
            Vector2 facingDir = (Projectile.rotation - MathHelper.PiOver2).ToRotationVector2();
            Vector2 sideDir = new Vector2(-facingDir.Y, facingDir.X);

            float angle = MathHelper.TwoPi * _particleTimer / 45f;
            float offset = 15f * (float)Math.Sin(angle);

            Vector2 posA = Projectile.Center + sideDir * offset;
            Vector2 posB = Projectile.Center - sideDir * offset;

            Dust.NewDustPerfect(posA, DustID.GoldFlame, Vector2.Zero, 70, default, 0.8f).noGravity = true;
            Dust.NewDustPerfect(posB, DustID.GoldFlame, Vector2.Zero, 70, default, 0.8f).noGravity = true;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 记录最近命中的目标，并重置重新锁定计时
            Projectile.ai[1] = target.whoAmI;
            Projectile.ai[2] = 0;

            for (int i = 0; i < 4; i++)
            {
                Dust.NewDustPerfect(target.Center, DustID.GoldFlame,
                    Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.0f).noGravity = true;
            }

            // 每次命中伤害 ×0.7；伤害降到 1 时消失
            Projectile.damage = (int)(Projectile.damage * 0.7f);
            if (Projectile.damage <= 1)
            {
                Projectile.Kill();
                return;
            }
        }
    }
}
