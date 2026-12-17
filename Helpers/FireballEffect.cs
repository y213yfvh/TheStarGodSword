using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 火球特效（纯视觉、无伤害）：用大量竖直火焰单元按同心环排布成球状，
    /// 中心亮、外侧更暗（外侧用更深的外层色，单元略小略矮 → 立体球体）。
    ///
    /// <example>
    /// 用法：
    /// <code>
    /// private FireballEffect _fireball;
    ///
    /// _fireball = new FireballEffect();
    /// _fireball.Position = worldPos;   // 球心（世界坐标）
    /// _fireball.Radius = 80f;          // 球半径（像素）
    /// _fireball.Lifetime = 100;        // 存在帧数（0 = 无限）
    ///
    /// _fireball.Update();              // AI 中每帧
    /// _fireball.Draw();                // PreDraw 中
    /// </code>
    /// </example>
    ///
    /// 可调参数：Position / Radius / Lifetime / Intensity / FlickerSpeed /
    /// RingCount（同心环层数）/ OuterColor / MidColor / BrightColor / CoreColor
    /// </summary>
    public class FireballEffect
    {
        // ── 公开参数 ──
        /// <summary>球心位置（世界坐标）</summary>
        public Vector2 Position;
        /// <summary>火球半径（像素）</summary>
        public float Radius = 40f;
        /// <summary>存在帧数，0 = 无限持续</summary>
        public int Lifetime = 60;
        /// <summary>整体强度（透明度倍率 0~1）</summary>
        public float Intensity = 1f;
        /// <summary>闪烁速度倍率</summary>
        public float FlickerSpeed = 1f;
        /// <summary>同心环层数（越大越密、越圆）</summary>
        public int RingCount = 6;
        /// <summary>外层颜色（球缘最暗）</summary>
        public Color OuterColor = new Color(175, 18, 0);
        /// <summary>中层颜色</summary>
        public Color MidColor = new Color(220, 72, 0);
        /// <summary>亮层颜色</summary>
        public Color BrightColor = new Color(255, 172, 28);
        /// <summary>核心颜色（球心最亮）</summary>
        public Color CoreColor = new Color(255, 242, 195);

        // ── 内部 ──
        private int _age;
        private bool _dead;
        private readonly float _randomSeed;

        /// <summary>火球是否已结束</summary>
        public bool IsDone => _dead;

        public FireballEffect()
        {
            _randomSeed = Main.rand.Next(10000);
        }

        /// <summary>推进火球状态（AI 中每帧调用）</summary>
        public void Update()
        {
            _age++;
            if (Lifetime > 0 && _age > Lifetime)
                _dead = true;
        }

        /// <summary>渲染火球（PreDraw 中调用，叠加混合发光）</summary>
        public void Draw()
        {
            if (Intensity <= 0.01f) return;

            float alpha = Intensity;
            if (Lifetime > 0)
            {
                alpha *= MathHelper.Clamp(_age / 6f, 0f, 1f);                 // 淡入
                alpha *= MathHelper.Clamp((Lifetime - _age) / 10f, 0f, 1f);   // 淡出
            }

            var sb = Main.spriteBatch;
            Matrix transform = Main.GameViewMatrix.TransformationMatrix;

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                null, transform);

            // 脉动半径（自然呼吸）
            float pulse = 0.92f + 0.08f * Flicker(_age, 1.7f);
            float r = Math.Max(Radius * pulse, 4f);

            // ── 同心环排布竖直火焰单元：中心亮 → 外侧暗 ──
            for (int ring = 0; ring <= RingCount; ring++)
            {
                float f = (float)ring / RingCount;          // 0=球心, 1=球缘
                float ringRadius = r * f;
                // 外环更多单元，排列更紧密（中心仅 1 个）
                int unitsOnRing = ring == 0 ? 1 : (int)(2f + ring * 3.8f);

                // 透明度（中心近满、外侧半透明）+ 尺寸（内大外小）
                float ringAlpha = alpha * MathHelper.Lerp(1.00f, 0.50f, f);
                float sizeFrac = MathHelper.Lerp(0.68f, 0.42f, f);

                float unitW = r * sizeFrac;
                float unitH = unitW * 2.0f; // 火焰单元贴图 1:2 高宽比

                for (int i = 0; i < unitsOnRing; i++)
                {
                    // 整体缓慢旋转 + 每环相位不同 → 火球转动而不僵硬
                    float ang = MathHelper.TwoPi * i / unitsOnRing
                              + _age * 0.008f + ring * 0.77f;
                    Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 basePos = Position + dir * ringRadius;

                    // 颜色：4 色渐变（中心白 → 黄 → 橙 → 红）
                    Color color = SampleRamp(f);

                    // 动画种子（交叉淡入淡出）
                    float seed = i * 0.37f + ring * 1.3f + _randomSeed * 0.001f;
                    DrawUnit(basePos, unitW, unitH, seed, color, ringAlpha);
                }
            }

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                null, transform);
        }

        /// <summary>
        /// 绘制一个竖直火焰单元（复用 FlameEffect 预加载的贴图，交叉淡入淡出动画）。
        /// </summary>
        private void DrawUnit(Vector2 basePos, float unitW, float unitH,
            float seed, Color unitColor, float alpha)
        {
            if (alpha <= 0.01f || unitW < 1f || unitH < 1f) return;

            // 形状动画：与 FlameEffect 相同的时间推进 + 相邻形状交叉混合
            int shapeCount = FlameEffect.ShapeCount;
            float f = _age * 0.4f * FlickerSpeed + seed * 40f;
            int idx = (int)f % shapeCount;
            if (idx < 0) idx += shapeCount;
            float frac = f - MathF.Floor(f);
            int next = (idx + 1) % shapeCount;

            Texture2D tex = FlameEffect.GetUnitTexture(idx);
            Texture2D tex2 = FlameEffect.GetUnitTexture(next);
            if (tex == null || tex2 == null) return;

            Vector2 scale = new Vector2(unitW / tex.Width, unitH / tex.Height);
            Vector2 drawPos = basePos - Main.screenPosition;
            Vector2 origin = new Vector2(tex.Width * 0.5f, tex.Height); // 底部中心，竖直

            Main.spriteBatch.Draw(tex,  drawPos, null, unitColor * (alpha * (1f - frac)), 0f,
                origin, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex2, drawPos, null, unitColor * (alpha * frac), 0f,
                origin, scale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// 4 色渐变：f=0 球心（Core 白）→ f~0.22 黄（Bright）→ f~0.55 橙（Mid）→ f=1 球缘（Outer 红）。
        /// 让球体大部分呈现火焰橙红色，仅球心亮白。
        /// </summary>
        private Color SampleRamp(float f)
        {
            if (f < 0.22f)
                return Color.Lerp(CoreColor, BrightColor, f / 0.22f);
            if (f < 0.55f)
                return Color.Lerp(BrightColor, MidColor, (f - 0.22f) / 0.33f);
            return Color.Lerp(MidColor, OuterColor, (f - 0.55f) / 0.45f);
        }

        /// <summary>多层正弦闪烁噪声 [-1,1]（无理数比率，非周期）</summary>
        private float Flicker(float t, float seed)
        {
            float s = FlickerSpeed;
            float n = MathF.Sin(t * 1.00f * s + seed * 12.9898f) * 0.50f
                    + MathF.Sin(t * 1.83f * s + seed * 78.233f) * 0.30f
                    + MathF.Sin(t * 2.75f * s + seed * 37.719f) * 0.20f;
            return MathHelper.Clamp(n, -1f, 1f);
        }
    }
}
