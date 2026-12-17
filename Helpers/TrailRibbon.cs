using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 缎带拖尾（类彩虹猫之刃风格），通过 MagicPixel 拉伸绘制连续条带。
    /// 在 ModProjectile.AI 中调用 Record()，在 PreDraw 中调用 Draw()。
    ///
    /// <example>
    /// 用法示例：
    /// <code>
    /// // 字段声明
    /// private TrailRibbon _trail;
    ///
    /// // 初始化（通常在 AI 首帧）
    /// _trail = new TrailRibbon(60, 8f, TrailRibbon.ColorMode.Rainbow);
    /// _trail.TrailLife = 35;          // 拖尾存活帧数
    /// _trail.Glow = true;             // 多层辉光
    /// _trail.FadeBias = -0.8f;        // 玩家侧淡（<0 内侧淡，0 对称，>0 外侧淡）
    /// _trail.FadeReferencePoint = playerCenter;  // 淡出参考点（每帧更新）
    ///
    /// // AI 中每帧记录
    /// public override void AI() {
    ///     _trail.RecordReference = playerCenter; // 可选：尾迹相对玩家静止
    ///     _trail.Record(tipPosition);
    /// }
    ///
    /// // 渐隐阶段只推进时间不记录
    /// _trail.Age();
    ///
    /// // PreDraw 中渲染
    /// public override bool PreDraw(ref Color lightColor) {
    ///     _trail.Draw();
    ///     // 再画本体贴图...
    ///     return false;
    /// }
    /// </code>
    ///
    /// 颜色模式：
    /// - Solid：    设置 ColorA，整条缎带单色
    /// - Gradient：  设置 ColorA（尾部旧）和 ColorB（头部新），线性渐变
    /// - Rainbow：   鲜艳 HSV 彩虹循环（类彩虹猫之刃），忽略 ColorA/B
    ///
    /// 不对称淡出（FadeBias + FadeReferencePoint）：
    /// - FadeBias &lt; 0：内侧（朝参考点，通常为玩家）更透明
    /// - FadeBias = 0：内外一致
    /// - FadeBias &gt; 0：外侧更透明
    ///
    /// 相对静止（RecordReference）：
    /// 设置后记录相对偏移、绘制时加回当前基准点，尾迹整体跟随基准点移动。
    /// </example>
    /// </summary>
    public class TrailRibbon
    {
        public enum ColorMode
        {
            /// <summary>单色，仅使用 ColorA</summary>
            Solid,
            /// <summary>渐变，ColorA（尾）→ ColorB（头）线性过渡</summary>
            Gradient,
            /// <summary>鲜艳 HSV 彩虹循环，忽略 ColorA/B</summary>
            Rainbow
        }

        // ── 公开参数 ──
        /// <summary>缎带基础宽度（像素）</summary>
        public float Width = 6f;
        /// <summary>头部宽度倍率：头部比尾部亮且宽</summary>
        public float HeadWidthMultiplier = 1.6f;
        /// <summary>颜色模式</summary>
        public ColorMode Mode = ColorMode.Solid;
        /// <summary>单色 / 渐变尾部颜色</summary>
        public Color ColorA = Color.White;
        /// <summary>渐变头部颜色</summary>
        public Color ColorB = Color.White;
        /// <summary>拖尾存活帧数（超过此帧龄的段不可见）</summary>
        public int TrailLife = 35;
        /// <summary>是否绘制辉光层（让缎带更亮更柔）</summary>
        public bool Glow = true;
        /// <summary>彩虹模式下整条缎带跨越几个完整色相循环（默认 1 = 红→红 一整圈）</summary>
        public float RainbowCycles = 1f;
        /// <summary>彩虹模式下每帧色相偏移量（>0 时彩虹随时间流动，类彩虹猫之刃）</summary>
        public float RainbowShiftSpeed = 0.008f;
        /// <summary>
        /// 不对称淡出：-1=内侧（朝参考点）全透明，0=内外一致，+1=外侧全透明。
        /// 设为非零时需同时设置 FadeReferencePoint。
        /// </summary>
        public float FadeBias = 0f;
        /// <summary>不对称淡出的参考点（世界坐标），通常设为玩家中心</summary>
        public Vector2? FadeReferencePoint = null;
        /// <summary>
        /// 记录基准点（世界坐标）：若设置，记录时存储相对偏移、绘制时加回当前基准点，
        /// 使尾迹整体跟随基准点移动（如跟随玩家，玩家移动时尾迹不留在原地）。
        /// 每帧需在 Record 前更新为基准点当前位置。
        /// </summary>
        public Vector2? RecordReference = null;

        // ── 内部缓冲 ──
        private struct TrailPoint
        {
            public Vector2 Position;
            public int BirthTime;  // 记录时的全局帧计数
            public bool Valid;
        }

        private TrailPoint[] _points;
        private int _head;         // 环形缓冲下一个写入位置
        private int _count;        // 当前有效段数
        private int _currentTime;  // 单调递增的全局帧计数
        private float _rainbowOffset; // 彩虹色相时间偏移（流动动画用）

        /// <summary>
        /// 辉光分层配置（从外到内）：宽度倍率 × 透明度倍率。
        /// 静态只读，避免每帧 Draw 时重复分配数组。
        /// </summary>
        private static readonly (float WidthMul, float AlphaMul)[] GlowLayers =
        {
            (2.5f, 0.04f),  // 最外层 = 旧版辉光宽度，极淡
            (2.0f, 0.08f),
            (1.6f, 0.14f),
            (1.2f, 0.24f),
            (0.85f, 0.38f), // 最内层辉光，接近核心
        };

        /// <summary>当前已记录的段数</summary>
        public int Length => _count;

        /// <summary>
        /// 创建缎带
        /// </summary>
        /// <param name="maxLength">最大记录帧数（环形缓冲区大小）</param>
        /// <param name="width">缎带基础宽度</param>
        /// <param name="mode">颜色模式</param>
        public TrailRibbon(int maxLength, float width = 6f, ColorMode mode = ColorMode.Solid)
        {
            _points = new TrailPoint[maxLength];
            _head = 0;
            _count = 0;
            _currentTime = 0;
            Width = width;
            Mode = mode;
        }

        /// <summary>记录新位置到缎带（每帧调用），同时推进全局时间和彩虹偏移</summary>
        public void Record(Vector2 position)
        {
            // 若设置 RecordReference，存储相对偏移
            Vector2 stored = RecordReference.HasValue
                ? position - RecordReference.Value
                : position;

            _points[_head] = new TrailPoint
            {
                Position = stored,
                BirthTime = _currentTime,
                Valid = true
            };
            _head = (_head + 1) % _points.Length;
            if (_count < _points.Length)
                _count++;
            AdvanceTime();
        }

        /// <summary>
        /// 不记录新点，仅推进全局时间和彩虹偏移（挥砍结束后的渐隐期使用）。
        /// 旧段会随着时间推移自然老化消失。
        /// </summary>
        public void Age()
        {
            AdvanceTime();
        }

        /// <summary>推进全局帧计数与彩虹色相偏移（Record / Age 共用）</summary>
        private void AdvanceTime()
        {
            _currentTime++;
            _rainbowOffset = (_rainbowOffset + RainbowShiftSpeed) % 1f;
        }

        /// <summary>清空所有记录，重置时间</summary>
        public void Clear()
        {
            _count = 0;
            _head = 0;
            _currentTime = 0;
            _rainbowOffset = 0f;
            Array.Clear(_points, 0, _points.Length);
        }

        /// <summary>渲染缎带。应在 PreDraw 中调用。</summary>
        public void Draw()
        {
            if (_count < 2) return;

            var pixel = Terraria.GameContent.TextureAssets.MagicPixel.Value;
            Vector2 screenPos = Main.screenPosition;
            int oldest = (_head - _count + _points.Length) % _points.Length;

            if (Glow)
            {
                // ── 多层辉光：从宽到窄、从淡到浓，实现平滑径向渐变 ──
                DrawGlowLayers(pixel, screenPos, oldest);
            }

            // ── 核心层（最亮最窄）──
            for (int i = 0; i < _count - 1; i++)
            {
                DrawTrapezoidSegment(pixel, screenPos, oldest, i,
                    widthScale: 0.65f, alphaScale: 1f, isGlow: false);
            }
        }

        /// <summary>多层辉光绘制，模拟平滑径向衰减（类高斯辉光）</summary>
        private void DrawGlowLayers(Texture2D pixel, Vector2 screenPos, int oldest)
        {
            foreach (var (widthMul, alphaMul) in GlowLayers)
            {
                for (int i = 0; i < _count - 1; i++)
                {
                    DrawTrapezoidSegment(pixel, screenPos, oldest, i,
                        widthScale: widthMul, alphaScale: alphaMul, isGlow: true);
                }
            }
        }

        /// <summary>
        /// 绘制延长矩形段。当 FadeBias != 0 时拆分为内外两个半段，各自应用不同透明度。
        /// </summary>
        private void DrawTrapezoidSegment(Texture2D pixel, Vector2 screenPos,
            int oldest, int i,
            float widthScale, float alphaScale, bool isGlow)
        {
            int idxA = (oldest + i) % _points.Length;
            int idxB = (oldest + i + 1) % _points.Length;

            ref TrailPoint ptA = ref _points[idxA];
            ref TrailPoint ptB = ref _points[idxB];

            if (!ptA.Valid || !ptB.Valid) return;

            Vector2 start = ptA.Position;
            Vector2 end = ptB.Position;

            // 若设置了 RecordReference，把相对坐标还原为世界坐标
            if (RecordReference.HasValue)
            {
                start += RecordReference.Value;
                end += RecordReference.Value;
            }

            if (start == Vector2.Zero || end == Vector2.Zero) return;

            Vector2 dir = end - start;
            float segLen = dir.Length();
            if (segLen < 0.5f) return;
            float angle = dir.ToRotation();

            // ── 透明度 ──
            int age = _currentTime - ptA.BirthTime;
            float lifeRatio = 1f - (float)age / TrailLife;
            if (lifeRatio <= 0f) return;

            // ── 归一化位置 ──
            float t = (float)i / Math.Max(_count - 2, 1);

            // ── 宽度：尾部窄、头部宽 ──
            float widthT = MathHelper.Lerp(0.4f, HeadWidthMultiplier, t);
            float segWidth = Width * widthT * widthScale;
            if (segWidth < 0.5f) return;

            // ── 颜色 ──
            Color color = GetColor(t);
            if (isGlow)
            {
                color *= lifeRatio * alphaScale;
            }
            else
            {
                float brightness = MathHelper.Lerp(0.7f, 1.2f, t);
                color *= lifeRatio * brightness * alphaScale;
            }

            // ── 延长量 ──
            float extend = segWidth * 0.38f;
            float totalLen = segLen + extend * 2f;
            Vector2 midPoint = (start + end) * 0.5f;

            // ── 不对称淡出：拆分为内外两个半段 ──
            // segLen 前面已确认 >= 0.5f，可直接使用
            bool asymmetric = Math.Abs(FadeBias) > 0.01f && FadeReferencePoint.HasValue;

            if (asymmetric)
            {
                Vector2 toRef = FadeReferencePoint.Value - midPoint;
                // 垂直于段方向的单位向量
                Vector2 perp = new Vector2(-dir.Y / segLen, dir.X / segLen);
                float dot = Vector2.Dot(perp, toRef);
                // innerDir = 指向参考点的那一侧
                Vector2 innerDir = dot >= 0 ? perp : -perp;

                float innerAlpha = MathHelper.Clamp(1f + FadeBias, 0f, 1f);
                float outerAlpha = MathHelper.Clamp(1f - FadeBias, 0f, 1f);

                float halfW = segWidth * 0.5f;
                float extH = halfW * 0.38f;
                float totalLenH = segLen + extH * 2f;

                // 内侧半段（朝参考点偏移 halfW/2）
                DrawRect(pixel, screenPos, midPoint + innerDir * halfW * 0.5f,
                    totalLenH, halfW, angle, color * innerAlpha);
                // 外侧半段（反向偏移）
                DrawRect(pixel, screenPos, midPoint - innerDir * halfW * 0.5f,
                    totalLenH, halfW, angle, color * outerAlpha);
            }

            if (!asymmetric)
            {
                // 对称绘制
                DrawRect(pixel, screenPos, midPoint, totalLen, segWidth, angle, color);
            }
        }

        /// <summary>以 center 为中心绘制一个旋转矩形（MagicPixel 拉伸）</summary>
        private static void DrawRect(Texture2D pixel, Vector2 screenPos,
            Vector2 center, float totalLen, float segWidth, float angle, Color color)
        {
            Rectangle dest = new Rectangle(
                (int)(center.X - screenPos.X - totalLen * 0.5f),
                (int)(center.Y - screenPos.Y - segWidth * 0.5f),
                (int)totalLen,
                (int)segWidth);

            Main.spriteBatch.Draw(pixel, dest, null, color,
                angle, new Vector2(0.5f, 0.5f), SpriteEffects.None, 0f);
        }

        /// <summary>根据段位置 t（0=尾, 1=头）计算颜色</summary>
        private Color GetColor(float t)
        {
            return Mode switch
            {
                ColorMode.Solid => ColorA,
                ColorMode.Gradient => Color.Lerp(ColorA, ColorB, t),
                ColorMode.Rainbow => RainbowHsv(t),
                _ => Color.White
            };
        }

        /// <summary>
        /// 鲜艳 HSV 彩虹（类彩虹猫之刃）。
        /// 支持多层色相循环和随时间流动的彩虹偏移。
        /// </summary>
        private Color RainbowHsv(float t)
        {
            // 多层色相循环：RainbowCycles=1 时红→红一整圈，=2 时走两圈
            // 加上 _rainbowOffset 实现彩虹随时间流动
            float hue = (t * RainbowCycles + _rainbowOffset) % 1f;
            return HsvToRgb(hue, 1f, 1f);
        }

        /// <summary>HSV → RGB 转换（所有分量 ∈ [0,1]）</summary>
        private static Color HsvToRgb(float h, float s, float v)
        {
            float c = v * s;
            float hp = h * 6f;
            float x = c * (1f - Math.Abs(hp % 2f - 1f));
            float m = v - c;

            float r, g, b;
            int sector = (int)hp;
            switch (sector)
            {
                case 0: r = c; g = x; b = 0; break;
                case 1: r = x; g = c; b = 0; break;
                case 2: r = 0; g = c; b = x; break;
                case 3: r = 0; g = x; b = c; break;
                case 4: r = x; g = 0; b = c; break;
                default: r = c; g = 0; b = x; break;
            }

            return new Color(r + m, g + m, b + m);
        }
    }
}
