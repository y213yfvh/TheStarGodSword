using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.NPCs;

namespace TheStarGodSword.Content.Projectiles.Hostile
{
    /// <summary>
    /// 星辉“毁灭者”体节发射的星星射弹（1 型 / 3 型体节共用）。
    /// 特效参考 StarRodStar：自转 + 残影 + 多层光晕 + 金色星尘尾迹，直飞不追踪。
    ///
    /// 1 型那一发是顺着虫体飞的，会在自己的身体轮廓里穿行很长一段距离，
    /// 所以出膛速度、寿命和缩放由 DestroyerVolley 逐发指定（默认那套对它不够用）。
    /// </summary>
    /// TODO: 正式贴图做好后，删掉下面的 Texture 覆写，文件放到
    ///       Content/Projectiles/Hostile/StellarDestroyerStar.png 即可自动使用。
    /// </summary>
    public class StellarDestroyerStar : ModProjectile
    {
        // 暂时复用星星棒射弹的贴图（22 x 24）
        public override string Texture => "TheStarGodSword/Content/Projectiles/Magic/StarRodStar";

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 10;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.aiStyle = -1;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 420;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.light = 0.7f;
        }

        public override void AI()
        {
            // 星星自转
            Projectile.rotation += 0.12f;

            Lighting.AddLight(Projectile.Center, 1.05f, 0.8f, 0.25f);

            if (Main.netMode == NetmodeID.Server)
                return;

            // 金色星尘尾迹
            if (Main.rand.NextBool(2))
            {
                SafeDust.Spawn(
                    Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
                    DustID.GoldFlame,
                    -Projectile.velocity * 0.06f + Main.rand.NextVector2Circular(0.6f, 0.6f),
                    100,
                    1.05f);
            }

            if (Main.rand.NextBool(4))
            {
                SafeDust.Spawn(
                    Projectile.Center + Main.rand.NextVector2Circular(4f, 4f),
                    DustID.YellowStarDust,
                    Vector2.Zero,
                    120,
                    0.9f);
            }
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.netMode == NetmodeID.Server)
                return;

            // 消散：星尘爆开
            for (int i = 0; i < 12; i++)
            {
                int dustType = i % 2 == 0 ? DustID.GoldFlame : DustID.YellowStarDust;

                SafeDust.Spawn(
                    Projectile.Center + Main.rand.NextVector2Circular(13f, 13f),
                    dustType,
                    Main.rand.NextVector2Circular(3.6f, 3.6f),
                    0,
                    1.15f);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Vector2 origin = texture.Size() / 2f;
            float pulse = 0.9f + 0.1f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 7f);

            // 残影
            for (int i = 0; i < Projectile.oldPos.Length; i++)
            {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;

                float progress = 1f - i / (float)Projectile.oldPos.Length;
                Color trailColor = new Color(255, 220, 110, 0) * (0.30f * progress);

                Main.EntitySpriteDraw(
                    texture,
                    Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition,
                    null,
                    trailColor,
                    Projectile.oldRot[i],
                    origin,
                    Projectile.scale * (0.8f + progress * 0.2f),
                    SpriteEffects.None,
                    0);
            }

            // 多层光晕
            for (int i = 0; i < 3; i++)
            {
                float scale = Projectile.scale * (1.2f + i * 0.22f) * pulse;
                Color glowColor = new Color(255, 200, 70, 0) * (0.20f - i * 0.045f);

                Main.EntitySpriteDraw(
                    texture,
                    Projectile.Center - Main.screenPosition,
                    null,
                    glowColor,
                    Projectile.rotation,
                    origin,
                    scale,
                    SpriteEffects.None,
                    0);
            }

            return true;
        }
    }
}
