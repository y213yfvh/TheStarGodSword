using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Hostile
{
    /// <summary>
    /// 隐藏能量发射的专属射弹，贴图为透明素材，穿墙飞行。
    /// 自带两组金色粒子：从射弹中心出发，沿射弹左右方向做相反方向的简谐运动。
    /// 周期 45 帧，振幅 40 像素。
    /// </summary>
    public class HiddenEnergyShot : ModProjectile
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
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.aiStyle = -1; // 完全自定义 AI，避免原版 AI 覆盖速度方向
            Projectile.tileCollide = false; // 穿墙
            Projectile.timeLeft = 600;
            Projectile.penetrate = -1;
            Projectile.light = 0.7f;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            // 追踪模式：ai[0] == 1 时缓慢转向最近玩家，可被走位甩开
            if (Projectile.ai[0] == 1)
            {
                Player target = null;
                float minDist = float.MaxValue;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p != null && p.active && !p.dead)
                    {
                        float dist = Vector2.Distance(Projectile.Center, p.Center);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            target = p;
                        }
                    }
                }

                if (target != null)
                {
                    Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 6f;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.05f);
                }
            }

            // 两组金色粒子：从射弹中心出发，沿射弹左右方向做相反方向的简谐运动
            _particleTimer++;
            Vector2 facingDir = (Projectile.rotation - MathHelper.PiOver2).ToRotationVector2();
            Vector2 sideDir = new Vector2(-facingDir.Y, facingDir.X); // 射弹左右方向

            float angle = MathHelper.TwoPi * _particleTimer / 45f;
            float offset = 40f * (float)Math.Sin(angle);

            Vector2 posA = Projectile.Center + sideDir * offset;
            Vector2 posB = Projectile.Center - sideDir * offset;

            Dust.NewDustPerfect(posA, DustID.GoldFlame, Vector2.Zero, 100, default, 1.2f).noGravity = true;
            Dust.NewDustPerfect(posB, DustID.GoldFlame, Vector2.Zero, 100, default, 1.2f).noGravity = true;
        }
    }
}
