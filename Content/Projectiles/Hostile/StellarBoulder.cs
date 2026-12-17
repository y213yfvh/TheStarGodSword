using System;
using TheStarGodSword.Helpers;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Hostile
{
    /// <summary>
    /// 星辉巨石 —— 星辉柱 / 星辉巨石方块生成的弹性巨石（灵感来自传奇难度月总的月亮巨石与弹性巨石）。
    /// 生成时获得一个朝向玩家的初速度，之后仅受重力影响；触地/撞墙完全反弹。
    /// 可通过 ai[1] 指定一个虚拟反弹平面（Y 像素坐标，0 = 禁用）：向下到达该高度即沿水平平面完全反弹。
    /// </summary>
    public class StellarBoulder : ModProjectile
    {
        public override string Texture => "TheStarGodSword/Content/Projectiles/Hostile/StellarBoulder";

        private const float Gravity = 1.5f;           // 重力加速度（更快下落）
        private const float MaxFallSpeed = 40f;       // 最大下落速度
        private const float AutoAccel = 1.0025f;       // 自动加速：每帧整体速度 ×1.004（越弹越高、越滚越快）
        private const float BounceRestitution = 1.05f; // 反弹保留系数（≈完全反弹，略降避免无限弹跳）
        private const float InitialSpeed = 10f;       // 生成时朝向玩家的初速度
        private const float InitialLift = 4f;        // 初速度附加的向上分量（形成斜抛弧线）
        private const float MaxHorizontalSpeed = 50f; // 水平速度上限

        private bool _landed; // 是否已首次落地

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 32;   // 2×2 巨石（每格 16px，贴图 32×32）
            Projectile.height = 32;
            Projectile.damage = 150;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = true;
            Projectile.timeLeft = 900;   // 15 秒后消失
            Projectile.penetrate = -1;   // 不会被命中销毁，持续碾压
            Projectile.light = 1f;
            Projectile.aiStyle = -1;
        }

        public override void AI()
        {
            // 首次：若生成方未给出初速度（ai[0] != 1），则赋予朝向最近玩家的斜抛初速度
            if (Projectile.ai[0] == 0f)
            {
                Projectile.ai[0] = 1f;
                Player target = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
                if (target != null && target.active && !target.dead)
                {
                    Vector2 dir = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                    Projectile.velocity = dir * InitialSpeed;
                    Projectile.velocity.Y -= InitialLift; // 向上分量，形成抛物线
                }
            }

            // 仅受重力影响（不追踪玩家）
            Projectile.velocity.Y += Gravity;
            if (Projectile.velocity.Y > MaxFallSpeed)
                Projectile.velocity.Y = MaxFallSpeed;

            // 自动加速：每帧水平/竖直速度整体 ×1.0025，弹跳越来越高
            Projectile.velocity *= AutoAccel;

            // 水平速度上限
            if (Math.Abs(Projectile.velocity.X) > MaxHorizontalSpeed)
                Projectile.velocity.X = Math.Sign(Projectile.velocity.X) * MaxHorizontalSpeed;

            // 虚拟平面反弹：ai[1] > 0 时，向下到达该高度即沿水平平面完全反弹（BOSS 专用，放置的巨石 ai[1]=0 不启用）
            float planeY = Projectile.ai[1];
            if (planeY > 0f && Projectile.velocity.Y > 0f && Projectile.Bottom.Y >= planeY)
            {
                Projectile.velocity.Y = -Projectile.velocity.Y * BounceRestitution;
                Projectile.position.Y = planeY - Projectile.height; // 贴回平面

                // 触碰平面：轻量金色火花
                if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(2))
                {
                    Dust.NewDustPerfect(new Vector2(Projectile.Center.X, planeY),
                        DustID.GoldFlame, new Vector2(Main.rand.NextFloat(-1f, 1f), -Main.rand.NextFloat(1f, 2f)),
                        100, default, 1.4f).noGravity = true;
                }
            }

            // 首次落地：冲击效果
            if (!_landed && Collision.SolidCollision(Projectile.BottomLeft + new Vector2(0f, 2f), Projectile.width, 2))
            {
                _landed = true;
                LandImpact();
            }

            // 滚动旋转（随 X 速度，反弹时自然反转）
            Projectile.rotation += Projectile.velocity.X * 0.06f;

            // 星尘尾迹
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    -Projectile.velocity * 0.2f, 100, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            // 弹性巨石：触地/撞墙时各轴完全反弹（保留大部分动能）
            if (Math.Abs(oldVelocity.X - Projectile.velocity.X) > 0.1f)
                Projectile.velocity.X = -oldVelocity.X * BounceRestitution;
            if (Math.Abs(oldVelocity.Y - Projectile.velocity.Y) > 0.1f)
                Projectile.velocity.Y = -oldVelocity.Y * BounceRestitution;
            return false; // 永不销毁，持续弹跳至 timeLeft 归零
        }

        /// <summary>首次落地：音效、金色冲击波、震屏</summary>
        private void LandImpact()
        {
            SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, Projectile.Center);
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 25; i++)
                {
                    Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(24f, 24f),
                        DustID.GoldFlame, Main.rand.NextVector2Circular(5f, 5f), 120, default, 1.8f).noGravity = true;
                }
                ScreenShake.Add("StellarBoulder", Projectile.Center,
                    Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(), 8f, 6f, 12, 600f);
            }
        }

        public override void OnKill(int timeLeft)
        {
            // 消失时星尘爆散
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 20; i++)
                {
                    Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                        Main.rand.NextVector2Circular(4f, 4f), 100, default, 1.5f).noGravity = true;
                }
            }
        }
    }
}
