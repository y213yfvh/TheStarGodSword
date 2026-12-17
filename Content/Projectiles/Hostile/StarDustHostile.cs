using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Hostile
{
    /// <summary>
    /// 星屑弹幕 —— 星辉系列 Boss / 小怪共用的基础射弹。
    ///
    /// 拖尾直接复刻原版"坠落之星 / 超级星星枪炮"的写法（反汇编确认）：
    ///   拖尾贴图 = TextureAssets.Extra[91]，整图一帧，原点 (W/2, 10)，
    ///   每帧 3 张环绕星芒 + 2 张三角波脉动的拖尾，位置都在 Center - velocity*0.5 附近。
    /// 原版对 12 号（坠落之星）把拖尾 alpha 置 0，只有 728 号（超级星星枪炮）的 A=50 才可见；
    /// 我们走的是 One/One 真加法，alpha 不参与混合，所以拖尾稳定可见。
    ///
    /// 改这一处，12 个使用它的 Boss / 小怪全部受益。
    /// </summary>
    public class StarDustHostile : ModProjectile
    {
        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 300;
            Projectile.penetrate = 1;
            Projectile.light = 0.5f;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(4))
            {
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 0.8f);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D body = TextureAssets.Projectile[Type].Value;
            Texture2D trail = TextureAssets.Extra[91].Value;
            if (body == null || trail == null)
                return false;

            Vector2 center = Projectile.Center - Main.screenPosition;
            Vector2 originBody = body.Size() / 2f;
            float time = (float)Main.timeForVisualEffects / 60f;
            float rot = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            float pulse = 1f + 0.06f * MathF.Sin(time * 3.1f + Projectile.whoAmI * 1.7f);

            // 拖尾贴图的原点：和原版一致，Y 固定 10（不是高度一半）
            Vector2 trailOrigin = new Vector2(trail.Width / 2f, 10f);

            // ── 拖尾与星芒：加法，画在本体之下 ──
            VfxBatch.BeginAdditive();

            // ① 4 张环绕星芒：相位差 2π/4，大小交替（比原版的 3 张更碎、更有层次）
            Vector2 orbitCenter = Projectile.Center + Projectile.velocity;
            Color sparkleColor = new Color(255, 150, 45) * 0.30f;
            float[] sparkleScale = { 1.10f, 0.78f, 0.95f, 0.62f };
            for (int k = 0; k < 4; k++)
            {
                Vector2 offset = new Vector2(0f, -8f)
                    .RotatedBy(MathHelper.TwoPi * time + k * MathHelper.TwoPi / 4f);
                Main.spriteBatch.Draw(trail, orbitCenter + offset - Main.screenPosition, null,
                    sparkleColor, rot, trailOrigin, sparkleScale[k], SpriteEffects.None, 0f);
            }

            // ② 两层拖尾：不同速度、不同偏移 —— 拉开层次，而不是同一位置做呼吸
            Vector2 trailDir = Projectile.velocity;
            Color trailColor = new Color(255, 205, 95) * 0.45f;
            for (int layer = 0; layer < 2; layer++)
            {
                float speed = layer == 0 ? 1.5f : 2.8f;
                float f = time * speed % 1f;
                float a = f * 2f;
                if (a > 1f) a = 2f - a;                       // 三角波 0→1→0

                float scale = MathHelper.Lerp(0.26f, 0.58f, f) * (layer == 0 ? 1f : 0.72f);
                Vector2 pos = Projectile.Center - trailDir * (0.5f + layer * 0.9f) - Main.screenPosition;

                Main.spriteBatch.Draw(trail, pos, null, trailColor * a, rot, trailOrigin,
                    scale, SpriteEffects.None, 0f);
            }

            VfxBatch.End();

            // ── 本体：保持原贴图轮廓，只做轻微呼吸 ──
            Main.spriteBatch.Draw(body, center, null,
                Color.Lerp(Color.White, new Color(255, 214, 120), 0.30f),
                rot, originBody, pulse, SpriteEffects.None, 0f);

            return false;
        }
    }
}
