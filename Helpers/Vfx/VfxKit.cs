using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Helpers.Vfx
{
    /// <summary>
    /// 通用视效工具（配套 VfxBatch 的真加法批次使用）。
    ///
    /// 设计原则：所有尺寸都按"像素"给，不按贴图倍率给 —— 倍率会随贴图自身长宽比变形，
    /// 细长的贴图（比如原版十字星芒）一压就成了针，这是本项目已经踩过三次的坑。
    ///
    /// 典型用法：
    /// <code>
    /// VfxBatch.BeginAdditive();
    /// VfxKit.Star(tip, rotation, 18f, Color.White * 0.8f);
    /// VfxKit.Glow(center, someTexture, color, 64f, 0.5f);
    /// VfxKit.Ring(center, radius, 6f, color, 0.6f);
    /// VfxBatch.End();
    /// </code>
    /// </summary>
    public static class VfxKit
    {
        private static Texture2D Pixel => TextureAssets.MagicPixel.Value;
        private static Texture2D Flare => TextureAssets.Extra[98].Value;

        private static Asset<Texture2D> _softOrbAsset;

        /// <summary>
        /// 预载通用特效贴图。必须在 Load 阶段调用一次。
        ///
        /// 为什么要预载：运行时第一次 Request 的贴图会走异步加载，当帧拿到的可能是 1x1 占位符，
        /// 于是"画了但看不见"（FlameEffect.PreloadTextures 的注释里记过同一个坑）。
        /// </summary>
        public static void Preload(Mod mod)
        {
            _softOrbAsset ??= mod.Assets.Request<Texture2D>("Assets/SoftOrb");
        }

        /// <summary>预乘 alpha 的柔和光球；未预载/未加载完返回 null。</summary>
        public static Texture2D SoftOrb
        {
            get
            {
                Asset<Texture2D> a = _softOrbAsset;
                return a != null && a.IsLoaded ? a.Value : null;
            }
        }

        /// <summary>画一个四角星芒（同一贴图旋转 90° 叠两次，保证不会被压成细线）。</summary>
        public static void Star(Vector2 worldPos, float rotation, float sizePx, Color color)
        {
            if (sizePx <= 0.2f)
                return;

            Texture2D tex = Flare;
            Vector2 origin = tex.Size() / 2f;
            Vector2 screen = worldPos - Main.screenPosition;
            Vector2 scale = new Vector2(sizePx / tex.Width, sizePx / tex.Height);

            Main.spriteBatch.Draw(tex, screen, null, color, rotation, origin, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, screen, null, color, rotation + MathHelper.PiOver2, origin, scale, SpriteEffects.None, 0f);
        }

        /// <summary>画一条沿 rotation 方向的光条（宽 / 长都以像素给）。</summary>
        public static void Streak(Vector2 worldPos, float rotation, float widthPx, float lengthPx, Color color)
        {
            Texture2D tex = Flare;
            Vector2 origin = tex.Size() / 2f;
            Main.spriteBatch.Draw(tex, worldPos - Main.screenPosition, null, color, rotation, origin,
                new Vector2(widthPx / tex.Width, lengthPx / tex.Height), SpriteEffects.None, 0f);
        }

        /// <summary>
        /// 多层加法辉光：同一张贴图由大到小叠 <paramref name="layers"/> 层，alpha 逐层衰减。
        /// 这是替代"一次炸 9 颗 dust"最直接的写法 —— 形状不变，但有了亮度层次而不是一堆点。
        /// </summary>
        /// <param name="sizePx">最内层贴图的像素边长</param>
        /// <param name="alpha">最内层不透明度（外层按 falloff 递增变淡）</param>
        /// <param name="spread">每向外一层，尺寸增长的比例（0.6 = 每层大 60%）</param>
        public static void Glow(Vector2 worldPos, Texture2D tex, Color color, float sizePx, float alpha,
            float rotation = 0f, int layers = 3, float spread = 0.6f)
        {
            if (tex == null || sizePx <= 0.2f || alpha <= 0.002f)
                return;

            Vector2 origin = tex.Size() / 2f;
            Vector2 screen = worldPos - Main.screenPosition;
            layers = Math.Max(1, layers);

            for (int i = 0; i < layers; i++)
            {
                float t = layers == 1 ? 0f : i / (float)(layers - 1);   // 0 = 最内
                float size = sizePx * (1f + t * spread * (layers - 1));
                float a = alpha / (1f + t * 2.2f);                       // 外层迅速变淡
                Main.spriteBatch.Draw(tex, screen, null, color * a, rotation, origin,
                    new Vector2(size / tex.Width, size / tex.Height), SpriteEffects.None, 0f);
            }
        }

        /// <summary>
        /// 世界空间冲击环：用 <paramref name="segments"/> 段短光条拼一个圆环（不需要环形贴图）。
        /// 调用方自己按时间推进 radius / alpha。
        /// </summary>
        /// <param name="thicknessPx">环的厚度（像素）</param>
        public static void Ring(Vector2 worldCenter, float radius, float thicknessPx, Color color,
            float alpha, int segments = 48)
        {
            if (radius <= 1f || alpha <= 0.002f || thicknessPx <= 0.05f)
                return;

            segments = Math.Max(12, segments);
            Texture2D px = Pixel;
            Vector2 origin = new Vector2(0.5f, 0.5f);   // 居中：每段以环上一点为中心，拼起来才是连续圆弧
            Vector2 screen = worldCenter - Main.screenPosition;

            // 段长留 25% 重叠，避免在低分段数时出现断点；
            // 再加一道硬上限：段长永远不该超过半径的一半，否则"圆弧"会退化成一根根伸出去的射线。
            float segLen = MathHelper.Clamp(MathHelper.TwoPi * radius / segments * 1.25f, 2f, radius * 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float ang = MathHelper.TwoPi * i / segments;
                Vector2 dir = ang.ToRotationVector2();
                Vector2 pos = screen + dir * radius;

                // ⚠️ 旋转必须取 ang。XNA 里贴图局部 +Y 会映射到 (-sinθ, cosθ)，
                // θ = ang 正好是该点的切线方向；写成 ang + π/2 得到的是半径方向，
                // 圆环会退化成一圈放射状的"亮线"（之前就是这个 bug）。
                Main.spriteBatch.Draw(px, pos, null, color * alpha, ang, origin,
                    new Vector2(thicknessPx, segLen), SpriteEffects.None, 0f);
            }
        }

        /// <summary>
        /// 三档爆发配方。替代"无脑 for 循环炸 12 颗 GoldFlame"：
        /// 关键不是数量，而是「大而慢的暗底 + 中等速度的主体 + 小而快的白芯」这三个尺寸/速度层级。
        /// </summary>
        /// <param name="tier">0 = 小（普攻命中），1 = 中（技能），2 = 大（Boss 技能）</param>
        public static void Burst(Vector2 worldPos, Color color, int tier = 1)
        {
            if (Main.dedServ)
                return;

            int smoke, body, core;
            switch (tier)
            {
                case 0: smoke = 0; body = 3; core = 2; break;
                case 2: smoke = 6; body = 10; core = 6; break;
                default: smoke = 3; body = 5; core = 4; break;
            }

            Color smokeColor = Color.Lerp(color, new Color(40, 30, 25), 0.75f);

            for (int i = 0; i < smoke; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(2.5f, 2.5f);
                Dust d = Dust.NewDustPerfect(worldPos + Main.rand.NextVector2Circular(6f, 6f),
                    DustID.Smoke, vel, 120, smokeColor, Main.rand.NextFloat(1.6f, 2.3f));
                d.noGravity = true;
            }

            for (int i = 0; i < body; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(1f, 1f) * Main.rand.NextFloat(3f, 8f);
                Vector2 spawn = worldPos + Main.rand.NextVector2Circular(4f, 4f);
                Dust d = Dust.NewDustPerfect(spawn, DustID.GoldFlame, vel, 60, color,
                    Main.rand.NextFloat(0.85f, 1.25f));
                d.noGravity = true;
            }

            for (int i = 0; i < core; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(1f, 1f) * Main.rand.NextFloat(8f, 16f);
                Dust d = Dust.NewDustPerfect(worldPos, DustID.GoldFlame, vel, 30, Color.White,
                    Main.rand.NextFloat(0.45f, 0.7f));
                d.noGravity = true;
            }
        }

        /// <summary>屏幕闪光（全屏加法一层纯色），用于打击瞬间的"冲击帧"。</summary>
        public static void Flash(Color color, float alpha, int frames)
        {
            VfxScreenFlash.Start(color, alpha, frames);
        }
    }
}
