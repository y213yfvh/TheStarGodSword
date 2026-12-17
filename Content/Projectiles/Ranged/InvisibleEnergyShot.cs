using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 隐形能量发射器的射弹：星星弹药。
    /// 特征与 BOSS 追踪隐形弹相似，但：
    /// - 不能穿墙
    /// - 可穿透 3 个敌人
    /// - 每次命中后伤害衰减 30%
    /// - 命中后优先追踪其他未命中的敌人
    /// </summary>
    public class InvisibleEnergyShot : ModProjectile
    {
        private float _particleTimer;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.aiStyle = -1; // 完全使用自定义 AI，避免原版 AI 覆盖速度
            Projectile.tileCollide = true; // 不能穿墙
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
            Projectile.timeLeft = 180;
            Projectile.penetrate = 3;
            Projectile.light = 0.7f;
            Projectile.ai[1] = -1f; // 最近命中过的目标，-1 表示尚未命中
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            // 追踪：优先选择未命中过的敌对目标
            // 若命中后 30 帧内没有找到其它目标，则重新锁定上一个命中的目标
            int lastHit = (int)Projectile.ai[1];
            Projectile.ai[2]++;

            NPC target = null;
            NPC fallbackTarget = null; // 上一命中目标（超时后允许重新锁定）
            float minDist = float.MaxValue;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(this))
                    continue;

                if (npc.whoAmI == lastHit)
                {
                    // 30 帧后允许重新锁定旧目标
                    if (Projectile.ai[2] >= 30)
                        fallbackTarget = npc;
                    continue; // 优先找其它目标
                }

                float dist = Vector2.Distance(Projectile.Center, npc.Center);
                if (dist < minDist)
                {
                    minDist = dist;
                    target = npc;
                }
            }

            // 没有其它目标时，超时后回锁旧目标
            if (target == null && fallbackTarget != null)
                target = fallbackTarget;

            if (target != null)
            {
                // 锁定后保持与初速接近的追击速度，并提高转向灵敏度
                Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 16f;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.12f);
            }

            // 两组金色粒子，仿照 BOSS 追踪隐形弹：周期 45 帧，振幅 40
            _particleTimer++;
            Vector2 facingDir = (Projectile.rotation - MathHelper.PiOver2).ToRotationVector2();
            Vector2 sideDir = new Vector2(-facingDir.Y, facingDir.X);

            float angle = MathHelper.TwoPi * _particleTimer / 45f;
            float offset = 40f * (float)Math.Sin(angle);

            Vector2 posA = Projectile.Center + sideDir * offset;
            Vector2 posB = Projectile.Center - sideDir * offset;

            Dust.NewDustPerfect(posA, DustID.GoldFlame, Vector2.Zero, 100, default, 1.2f).noGravity = true;
            Dust.NewDustPerfect(posB, DustID.GoldFlame, Vector2.Zero, 100, default, 1.2f).noGravity = true;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 记录刚命中的目标，并重置重新锁定计时
            Projectile.ai[1] = target.whoAmI;
            Projectile.ai[2] = 0;

            // 每次命中伤害衰减 30%
            Projectile.damage = (int)(Projectile.damage * 0.7f);
            if (Projectile.damage < 1)
                Projectile.damage = 1;
        }
    }
}
