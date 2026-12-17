using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace TheStarGodSword.Helpers.Vfx
{
    /// <summary>
    /// 加法激光束绘制器（不需要任何新贴图）。
    ///
    /// 做法：用 1x1 的 MagicPixel 叠 N 层"嵌套矩形"，每层 alpha 取高斯剖面在该环带上的积分，
    /// 叠出来的横向亮度就是一条平滑高斯曲线，而不是几个硬边矩形。
    /// 分两次剖面绘制：
    ///   ① 宽而暗的外晕（色相偏橙），负责"体积感"；
    ///   ② 窄而亮的核心（色相压到白），负责"激光的锐度"。
    /// 单一高斯做不到既宽又锐，所以必须是两层。内层颜色向白色过渡，天然形成三段色阶。
    ///
    /// 坐标：muzzle 传世界坐标，内部自己减 Main.screenPosition。
    /// 调用前必须已经进入加法批次（VfxBatch.BeginAdditive()）。
    /// </summary>
    public static class LaserBeam
    {
        /// <summary>光束外观参数（建议存成静态字段，不要每帧新建）。</summary>
        public struct Style
        {
            /// <summary>最外层颜色（暗、饱和）</summary>
            public Color Outer;
            /// <summary>中间层颜色（主体色）</summary>
            public Color Body;
            /// <summary>核心颜色（近白）</summary>
            public Color Core;
            /// <summary>外晕半宽 = 核心半宽 * 该倍率（4~6 比较像"能量束"）</summary>
            public float HaloSpread;
            /// <summary>核心半宽 = 核心半宽 * 该倍率（1.0~1.4，越大芯越粗）</summary>
            public float CoreSpread;
            /// <summary>嵌套层数：越多越平滑，18 层肉眼已看不出分层</summary>
            public int LayerCount;
            /// <summary>外晕的高斯衰减系数：越大，边缘越快变暗（1.6~2.2）</summary>
            public float HaloFalloff;
            /// <summary>核心的高斯衰减系数：越大，芯越锐（3.0~4.5）</summary>
            public float CoreFalloff;
            /// <summary>整体不透明度倍率</summary>
            public float Opacity;
            /// <summary>沿光束外侧跑的火花数量（0 = 关闭）</summary>
            public int SparkCount;
            /// <summary>火花流速：每秒走完几倍光束长度（1.0 = 1 秒贯穿整条 3200px 光束）</summary>
            public float SparkSpeed;
            /// <summary>火花亮度</summary>
            public float SparkOpacity;
        }

        /// <summary>星辉激光的默认配色（金 → 白热芯）。</summary>
        public static Style StarLaser => new Style
        {
            Outer = new Color(255, 105, 10),
            Body = new Color(255, 185, 55),
            Core = new Color(255, 255, 245),
            HaloSpread = 3.0f,
            CoreSpread = 1.05f,
            LayerCount = 18,
            HaloFalloff = 1.9f,
            CoreFalloff = 1.45f,
            Opacity = 1f,
            SparkCount = 8,
            SparkSpeed = 0.45f,
            SparkOpacity = 0.45f,
        };

        /// <summary>变异之眼半血后的激光：同源但偏"灼热"的红橙，白芯保留。</summary>
        public static Style MutantEye => new Style
        {
            Outer = new Color(255, 55, 15),
            Body = new Color(255, 130, 45),
            Core = new Color(255, 240, 230),
            HaloSpread = 3.0f,
            CoreSpread = 1.05f,
            LayerCount = 18,
            HaloFalloff = 1.9f,
            CoreFalloff = 1.45f,
            Opacity = 1f,
            SparkCount = 8,
            SparkSpeed = 0.45f,
            SparkOpacity = 0.45f,
        };

        private static Texture2D Pixel => TextureAssets.MagicPixel.Value;
        private static Texture2D Flare => TextureAssets.Extra[98].Value;

        /// <summary>画一条加法光束。</summary>
        /// <param name="muzzle">枪口（世界坐标）</param>
        /// <param name="rotation">光束方向（弧度，世界坐标）</param>
        /// <param name="length">长度（像素）</param>
        /// <param name="coreHalfWidth">核心半宽（像素）</param>
        /// <param name="style">外观参数</param>
        /// <param name="time">时间（帧），用于流动动画</param>
        /// <param name="intensity">整体亮度倍率（开火瞬间可以 >1 做"过冲"）</param>
        public static void DrawBeam(Vector2 muzzle, float rotation, float length, float coreHalfWidth,
            in Style style, float time, float intensity = 1f)
        {
            if (length <= 1f || coreHalfWidth <= 0.05f || intensity <= 0.001f)
                return;

            float opacity = style.Opacity * intensity;

            // ① 外晕：宽、暗、偏橙 —— 让光束有"体"
            DrawProfile(muzzle, rotation, length, coreHalfWidth * style.HaloSpread,
                style, style.Outer, style.Body, 0.10f, style.HaloFalloff, 0.70f * opacity);

            // ② 核心：窄、亮、压到白 —— 这是"激光"的锐度来源
            DrawProfile(muzzle, rotation, length, coreHalfWidth * style.CoreSpread,
                style, style.Body, style.Core, 0.85f, style.CoreFalloff, 1.70f * opacity);

            // ③ 外侧跑动的火花：亮芯已经过曝，只有放在光晕边缘才看得见
            if (style.SparkCount > 0 && style.SparkOpacity > 0f && length > 120f && coreHalfWidth > 1f)
            {
                Vector2 dir = rotation.ToRotationVector2();
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                float sideOffset = coreHalfWidth * style.HaloSpread * 0.62f;
                int count = style.SparkCount;

                for (int k = 0; k < count; k++)
                {
                    // ⚠️ time 的单位是"帧"，SparkSpeed 的单位是"每秒走完几倍光束长度"，
                    // 必须 /60。之前直接乘，等于每帧走 35% 光束（约 1100px/帧），
                    // 位置每帧乱跳 —— 看起来就是"发光细线在疯狂闪动"。
                    float phase = (time / 60f * style.SparkSpeed + k / (float)count) % 1f;
                    float a = MathF.Sin(phase * MathF.PI) * style.SparkOpacity * intensity;
                    if (a <= 0.01f)
                        continue;

                    float side = (k % 2 == 0) ? 1f : -1f;
                    Vector2 pos = muzzle + dir * (phase * length) + perp * (side * sideOffset)
                                  + perp * (side * MathF.Sin(time * 0.02f + k) * sideOffset * 0.2f);

                    // 像素尺寸的光条 + 小星芒；不要再用贴图倍率，否则又被压成细针
                    DrawStreak(pos, rotation, 6f, 26f, style.Body * a);
                    DrawStar(pos, rotation, 10f, style.Core * (a * 0.75f));
                }
            }
        }

        /// <summary>画一层高斯剖面（外晕或核心）。</summary>
        private static void DrawProfile(Vector2 muzzle, float rotation, float length, float halfWidth,
            in Style style, Color cOuter, Color cInner, float coreMix, float falloff, float alphaMul)
        {
            Texture2D px = Pixel;
            Vector2 origin = new Vector2(0.5f, 0f);
            float beamRot = rotation - MathHelper.PiOver2;
            int n = Math.Max(4, style.LayerCount);

            for (int i = 0; i < n; i++)
            {
                float q = (n - i) / (float)n;            // 本层半宽占本剖面半宽的比例（1 → 最外）
                float uMid = (n - i - 0.5f) / n;         // 本环带中心的归一化半径（0 = 轴心，1 = 外缘）

                float fu = falloff * uMid;
                // 外缘 25% 做线性收束：否则最外层 alpha 不为 0，会在剖面边缘留下一条硬边
                float taper = MathHelper.Clamp((1f - uMid) / 0.25f, 0f, 1f);
                float a = (float)Math.Exp(-fu * fu) * taper * (2.4f / n) * alphaMul;
                if (a <= 0.0015f)
                    continue;

                float t = 1f - uMid;
                Color c = Color.Lerp(cOuter, cInner, MathHelper.Clamp(t * 2.2f, 0f, 1f));
                if (coreMix > 0f)
                    c = Color.Lerp(c, style.Core, MathHelper.Clamp((t - 0.45f) / 0.55f, 0f, 1f) * coreMix);

                Main.spriteBatch.Draw(px, muzzle - Main.screenPosition, null, c * a, beamRot, origin,
                    new Vector2(halfWidth * q * 2f, length), SpriteEffects.None, 0f);
            }
        }

        /// <summary>
        /// 按"像素尺寸"画一个四角星：同一张贴图旋转 90° 叠两次。
        ///
        /// 为什么不用贴图自身的缩放倍率：<paramref name="Flare"/> 这张原版贴图本身是细长的十字，
        /// 如果按 (0.1, 0.5) 这种倍率去缩，横向会被压成一条缝 —— 看起来就是"一根细线"而不是星星。
        /// 这里统一按像素给宽高，并强制两次垂直绘制，形状才稳定。
        /// </summary>
        public static void DrawStar(Vector2 worldPos, float rotation, float sizePx, Color color)
        {
            VfxKit.Star(worldPos, rotation, sizePx, color);
        }

        /// <summary>按"像素尺寸"画一条沿 rotation 方向的光条（宽 / 长都以像素给）。</summary>
        public static void DrawStreak(Vector2 worldPos, float rotation, float widthPx, float lengthPx, Color color)
        {
            VfxKit.Streak(worldPos, rotation, widthPx, lengthPx, color);
        }

        /// <summary>枪口：一个大四角星 + 沿枪管方向的光条 + 中心亮点。</summary>
        /// <param name="sizePx">主星芒的像素直径（注意：是像素，不是贴图缩放倍率）</param>
        public static void DrawMuzzleFlare(Vector2 muzzle, float rotation, float sizePx, Color color, float alpha)
        {
            if (alpha <= 0.002f)
                return;

            DrawStar(muzzle, rotation, sizePx, color * (alpha * 0.85f));
            DrawStar(muzzle, rotation + MathHelper.PiOver4, sizePx * 0.62f, color * (alpha * 0.6f));
            DrawStreak(muzzle, rotation, sizePx * 0.55f, sizePx * 2.1f, color * (alpha * 0.5f));
            DrawStar(muzzle, rotation, sizePx * 0.42f, Color.White * (alpha * 0.7f));
        }

        /// <summary>蓄力环：一圈向内旋转的星芒 + 中心逐渐变亮的核。</summary>
        /// <param name="progress">0~1 蓄力进度</param>
        public static void DrawChargeRing(Vector2 muzzle, float rotation, float progress, float time, Color color)
        {
            progress = MathHelper.Clamp(progress, 0f, 1f);

            // 外圈：14 个星芒绕枪口旋转，半径随蓄力收缩（"吸进来"的感觉）
            const int ringCount = 14;
            float radius = MathHelper.Lerp(120f, 52f, progress);
            float spin = time * 0.02f + progress * 3.2f;
            float ringAlpha = (0.10f + progress * 0.40f) * (0.75f + 0.25f * MathF.Sin(time * 0.35f));

            for (int i = 0; i < ringCount; i++)
            {
                float ang = spin + MathHelper.TwoPi * i / ringCount;
                Vector2 pos = muzzle + ang.ToRotationVector2() * radius;

                // 每个点画成四角星（像素尺寸），而不是把贴图横向压扁成 0.1 —— 那会变成一根细线
                float starSize = MathHelper.Lerp(7f, 15f, progress) * (0.9f + 0.1f * MathF.Sin(time * 0.5f + i));
                DrawStar(pos, ang + MathHelper.PiOver2, starSize, color * ringAlpha);
            }

            // 中心核：蓄力越满越大越白
            float coreAlpha = 0.15f + progress * 0.55f;
            float coreSize = MathHelper.Lerp(14f, 34f, progress) * (1f + 0.05f * MathF.Sin(time * 0.9f));
            DrawStar(muzzle, rotation, coreSize, color * coreAlpha);
            DrawStar(muzzle, rotation, coreSize * 0.45f, Color.White * (coreAlpha * 0.8f));
        }
    }
}
