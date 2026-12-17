using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using System;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 飞行眼射弹 —— 回旋镖AI，星辉粒子尾迹
    /// </summary>
    public class FlyingEyeProjectile : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 28;
            Projectile.height = 28;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.timeLeft = 600;          // 10 秒超时
            Projectile.extraUpdates = 1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 8;
            Projectile.light = 0.5f;

            // 原版回旋镖 AI
            Projectile.aiStyle = ProjAIStyleID.Boomerang;
            AIType = ProjectileID.Bananarang;
        }

        public override void AI()
        {
            // 额外粒子
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(
                    Projectile.Center + Main.rand.NextVector2Circular(10f, 10f),
                    DustID.YellowStarDust,
                    -Projectile.velocity * 0.15f + Main.rand.NextVector2Circular(1f, 1f),
                    80, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            // 撞墙反弹（回旋镖特性）
            if (Projectile.velocity.X != oldVelocity.X)
                Projectile.velocity.X = -oldVelocity.X;
            if (Projectile.velocity.Y != oldVelocity.Y)
                Projectile.velocity.Y = -oldVelocity.Y;
            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;

            // 光晕
            Color glow = new Color(255, 200, 50, 80);
            for (int i = 0; i < 2; i++)
            {
                float s = 1f + i * 0.25f;
                Main.EntitySpriteDraw(tex,
                    Projectile.Center - Main.screenPosition, null,
                    glow * (0.3f - i * 0.1f), Projectile.rotation, origin,
                    s, SpriteEffects.None, 0);
            }

            // 主体
            Main.EntitySpriteDraw(tex,
                Projectile.Center - Main.screenPosition, null,
                lightColor, Projectile.rotation, origin,
                1f, SpriteEffects.None, 0);

            return false;
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 8; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center,
                    DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(3f, 3f),
                    80, default, 1.2f);
                d.noGravity = true;
            }
        }
    }
}
