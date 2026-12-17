using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Hostile
{
    /// <summary>
    /// 星辉史莱姆发射的星星射弹 —— 金色小星星，直线飞行并带轻微旋转。
    /// </summary>
    public class StellarSlimeStar : ModProjectile
    {
        public override void SetStaticDefaults()
        {
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.timeLeft = 180; // 3秒寿命
            Projectile.penetrate = 1;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.light = 0.5f;
        }

        public override void AI()
        {
            // 旋转
            Projectile.rotation += 0.15f;

            // 金色光照
            Lighting.AddLight(Projectile.Center, 0.6f, 0.5f, 0.1f);

            // 金焰粒子尾迹
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame,
                    -Projectile.velocity * 0.2f, 40, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override void OnKill(int timeLeft)
        {
            // 命中/消失粒子
            for (int i = 0; i < 8; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(3f, 3f), 40, default, 1.5f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            // 保持金色色调
            lightColor = Color.White;
            return true;
        }
    }
}
