using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 圆砍八方向射弹：追踪 + 彩虹缎带尾迹（射弹消失后尾迹渐隐残留）。
    /// </summary>
    public class CircularStarProj : ModProjectile
    {
        public override string Texture => "TheStarGodSword/Content/Projectiles/Melee/StarAttack";

        private TrailRibbon _trail;
        private bool _initialized;
        private int _activeTime;     // 射弹活跃帧数，之后仅尾迹渐隐

        private const int MaxTrailLength = 60;
        private const int TrailLifeFrames = 30;
        private const float TrailWidth = 6f;
        private const int ActiveDuration = 45;  // 活跃追踪时间

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.penetrate = 3;
            Projectile.timeLeft = ActiveDuration + TrailLifeFrames; // 活跃 + 尾迹渐隐
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 30;
            Projectile.DamageType = DamageClass.Melee;
        }

        public override void AI()
        {
            if (!_initialized)
            {
                _initialized = true;
                _activeTime = ActiveDuration;

                float scale = Projectile.ai[0];
                if (scale < 0.3f) scale = 1f;
                Projectile.scale = scale;

                // 玩家位置作为 "内侧" 参考（远侧淡出）
                Player owner = Main.player[Projectile.owner];
                Vector2 refPt = owner.MountedCenter;

                _trail = new TrailRibbon(MaxTrailLength, TrailWidth * scale, TrailRibbon.ColorMode.Rainbow)
                {
                    TrailLife = TrailLifeFrames,
                    Glow = true,
                    RainbowCycles = 1.4f,
                    RainbowShiftSpeed = 0.01f,
                    HeadWidthMultiplier = 1.4f,
                    FadeBias = 0.5f,              // 远侧淡
                    FadeReferencePoint = refPt
                };
            }

            bool isActive = _activeTime > 0;

            if (isActive)
            {
                _trail.Record(Projectile.Center);
                HomingAI();
                _activeTime--;
            }
            else
            {
                // ── 渐隐阶段：射弹隐身，仅尾迹残留 ──
                Projectile.friendly = false;
                Projectile.alpha = 255;
                Projectile.velocity *= 0.95f;
                _trail.Age();
            }

            if (Projectile.velocity.LengthSquared() > 0.01f)
                Projectile.rotation = Projectile.velocity.ToRotation();
        }

        /// <summary>追踪：强转向 + 大范围 + 快速度</summary>
        private void HomingAI()
        {
            float homingRange = 700f;
            float homingStrength = 0.16f;
            float minSpeed = 10f;
            float maxSpeed = 28f;

            NPC closest = null;
            float closestDist = homingRange;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(this)) continue;
                float dist = Vector2.Distance(Projectile.Center, npc.Center);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = npc;
                }
            }

            if (closest != null)
            {
                Vector2 toTarget = closest.Center - Projectile.Center;
                toTarget.Normalize();
                float turn = homingStrength * Projectile.scale;
                Vector2 newVel = Vector2.Lerp(Projectile.velocity,
                    toTarget * Math.Max(Projectile.velocity.Length(), minSpeed), turn);
                if (newVel.Length() > maxSpeed * Projectile.scale)
                    newVel = Vector2.Normalize(newVel) * maxSpeed * Projectile.scale;
                Projectile.velocity = newVel;
            }
            else
            {
                Projectile.velocity *= 0.99f;
            }
        }

        /// <summary>撞墙不直接消失，切换为渐隐模式让尾迹残留</summary>
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (_activeTime > 0)
            {
                _activeTime = 0; // 立即进入渐隐
                Projectile.velocity = oldVelocity * 0.2f;
                Projectile.tileCollide = false;
                return false;
            }
            return true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (_trail != null)
                _trail.Draw();

            // 绘制射弹本体
            Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
            if (tex != null)
            {
                Vector2 drawPos = Projectile.Center - Main.screenPosition;
                Color drawColor = Color.White * 0.9f;
                Main.spriteBatch.Draw(tex, drawPos, null, drawColor,
                    Projectile.rotation, tex.Size() * 0.5f, 1f, SpriteEffects.None, 0f);
            }

            return false;
        }

        public override void OnKill(int timeLeft)
        {
            // 提前死亡（撞墙/穿透耗尽）时补录最后位置
            if (_activeTime > 0 && _trail != null)
                _trail.Record(Projectile.Center);
        }
    }
}
