using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 火焰特效（纯视觉、无伤害）。非粒子堆砌：
    /// 火焰本体由"预生成火焰单元图片"组合而成（独立工具 FlameUnitGen 预烘焙 6 调色板 × 12 形状），
    /// 运行时每单元仅 1 次贴图绘制（性能高），仅少量烟粒子（默认 3 个）。
    ///
    /// <example>
    /// 用法：
    /// <code>
    /// private FlameEffect _flame;
    ///
    /// // 初始化
    /// _flame = new FlameEffect();
    /// _flame.Position = worldPos;              // 火焰底部中心（世界坐标）
    /// _flame.Height = 60f;                     // 火焰高度（像素）
    /// _flame.BaseWidth = 90f;                  // 火焰宽度（单元按此横向排列）
    /// _flame.Direction = new Vector2(0, -1);   // 大致方向（默认朝上）
    /// _flame.Lifetime = 90;                    // 存在帧数（0 = 无限）
    /// _flame.FlameColor = Color.Orange;        // 运行时染色（白色贴图×颜色）
    ///
    /// // AI 中每帧
    /// _flame.Update();
    /// if (_flame.IsDone) ...                   // 火焰结束
    ///
    /// // PreDraw 中
    /// _flame.Draw();
    /// </code>
    ///
    /// 可调参数：Height 高度 / BaseWidth 宽度 / Direction 方向 / Lifetime 存在时间 /
    /// FlameColor 染色 / UnitSpacing 单元间距 / Wind 风力 / Intensity 强度 /
    /// SmokeCount 烟量 / FlickerSpeed 闪烁速度 / Rotation 排列旋转 / EdgeFade 边缘变暗
    /// </example>
    /// </summary>
    public class FlameEffect
    {
        // ── 公开参数 ──
        /// <summary>火焰底部中心（世界坐标）</summary>
        public Vector2 Position;
        /// <summary>火焰高度（像素）</summary>
        public float Height = 60f;
        /// <summary>火焰大致方向（默认朝上 (0,-1)），火焰主体沿此方向延伸</summary>
        public Vector2 Direction = new Vector2(0f, -1f);
        /// <summary>存在时间（帧），0 = 无限持续</summary>
        public int Lifetime = 60;
        /// <summary>基部宽度（像素）</summary>
        public float BaseWidth = 26f;
        /// <summary>风力（0~1+），越大火焰偏折越厉害</summary>
        public float Wind = 0f;
        /// <summary>整体强度（透明度倍率 0~1）</summary>
        public float Intensity = 1f;
        /// <summary>烟粒子数量上限（少量，建议 2~4）</summary>
        public int SmokeCount = 3;
        /// <summary>闪烁速度倍率（越大抖动越急促）</summary>
        public float FlickerSpeed = 1f;
        /// <summary>重生喷发帧数：火焰生成时窜高并向两侧喷发</summary>
        public int EruptionFrames = 14;
        /// <summary>喷发强度（0~1）</summary>
        public float EruptionStrength = 1f;
        /// <summary>是否绘制烟粒子</summary>
        public bool DrawSmoke = true;
        /// <summary>火焰整体旋转（弧度）：仅旋转单元排列位置，不旋转单元自身方向</summary>
        public float Rotation = 0f;
        /// <summary>边缘变暗侧（默认两侧）</summary>
        public EdgeFadeSide EdgeFade = EdgeFadeSide.Both;
        /// <summary>边缘变暗的单元数（每侧）</summary>
        public int EdgeFadeUnits = 3;
        /// <summary>边缘变暗强度（0~1，越大越暗）</summary>
        public float EdgeFadeStrength = 0.5f;
        /// <summary>外层颜色（最宽最高的外焰 — 深暗血红，高不透明度）</summary>
        public Color OuterColor = new Color(120, 6, 0);
        /// <summary>中层颜色（主色 — 饱满橙红）</summary>
        public Color MidColor = new Color(220, 72, 0);
        /// <summary>亮层颜色（金黄）</summary>
        public Color BrightColor = new Color(255, 172, 28);
        /// <summary>核心颜色（炽白微黄）</summary>
        public Color CoreColor = new Color(255, 242, 195);
        /// <summary>火单元间距（像素）：宽度每该值增加一个单元。调大更省、调小更密</summary>
        public float UnitSpacing = 9f;
        /// <summary>
        /// 曲线路径（世界坐标，从基部到尖端）。非空且≥2点时，火焰沿该曲线弯曲排列。
        /// 为 null 时火焰朝 Direction 方向竖直。
        /// </summary>
        public List<Vector2> CurvePoints;

        /// <summary>边缘变暗侧选项</summary>
        public enum EdgeFadeSide
        {
            /// <summary>两侧边缘都变暗</summary>
            Both,
            /// <summary>仅左侧边缘变暗</summary>
            Left,
            /// <summary>仅右侧边缘变暗</summary>
            Right,
            /// <summary>不变暗</summary>
            None
        }

        // ── 内部 ──
        private int _age;
        private bool _dead;
        private float _smokeTimer;
        private readonly float _randomSeed; // 每实例随机种子：每次生成的火焰闪烁不同
        private readonly List<SmokePuff> _smoke = new List<SmokePuff>();

        // 曲线火焰的样条采样缓冲（实例复用，避免每层每帧分配数组）
        private Vector2[] _splinePos;
        private float[] _splineArc;

        // ── 预生成白色火焰单元图片缓存 [形状] ──
        // 48 张首尾相接的周期动画序列，运行时按相邻形状交叉淡入淡出
        internal const int ShapeCount = 48;
        private const int SplineSegs = 40;
        private static ReLogic.Content.Asset<Texture2D>[] _unitAssets;
        private static Texture2D[] _unitTextures;
        private static bool _texturesReady;

        /// <summary>
        /// 在 Mod.Load() 中调用，预加载所有火焰单元贴图。
        /// 渲染时请求贴图会返回 1×1 占位符（异步未完成），必须在 Load 阶段预载。
        /// </summary>
        public static void PreloadTextures(Mod mod)
        {
            _unitAssets = new ReLogic.Content.Asset<Texture2D>[ShapeCount];
            for (int s = 0; s < ShapeCount; s++)
            {
                _unitAssets[s] = mod.Assets.Request<Texture2D>(
                    $"Content/FlameUnits/Flame_{s}");
            }
        }

        /// <summary>
        /// 供其他特效（如 FireballEffect）复用火焰单元贴图。
        /// 自动确保已加载；未就绪（预载前/主菜单）返回 null。
        /// </summary>
        public static Texture2D GetUnitTexture(int idx)
        {
            EnsureTextures();
            if (!_texturesReady) return null;
            int i = idx % ShapeCount;
            if (i < 0) i += ShapeCount;
            return _unitTextures[i];
        }

        private struct SmokePuff
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Scale;
            public float Alpha;
            public int Age;
            public int MaxAge;
        }

        /// <summary>火焰是否已结束</summary>
        public bool IsDone => _dead;

        public FlameEffect()
        {
            _randomSeed = Main.rand.Next(10000);
        }

        /// <summary>推进火焰状态（AI 中每帧调用）</summary>
        public void Update()
        {
            _age++;
            if (Lifetime > 0 && _age > Lifetime)
                _dead = true;

            // ── 更新烟粒子：上飘、扩散、渐隐 ──
            for (int i = _smoke.Count - 1; i >= 0; i--)
            {
                SmokePuff s = _smoke[i];
                s.Age++;
                s.Position += s.Velocity;
                s.Velocity *= 0.97f;
                s.Scale += 0.02f;
                s.Alpha = MathHelper.Lerp(0.35f, 0f, (float)s.Age / s.MaxAge);
                if (s.Age >= s.MaxAge)
                    _smoke.RemoveAt(i);
                else
                    _smoke[i] = s;
            }

            // ── 火焰存活时少量生成烟 ──
            if (!_dead && DrawSmoke && SmokeCount > 0)
            {
                _smokeTimer += 1f;
                int interval = Math.Max(120 / SmokeCount, 30); // 保证烟量少
                if (_smokeTimer >= interval && _smoke.Count < SmokeCount)
                {
                    _smokeTimer = 0f;
                    SpawnSmoke();
                }
            }
        }

        /// <summary>渲染火焰（PreDraw 中调用）</summary>
        public void Draw()
        {
            if (Intensity <= 0.01f) return;

            float alpha = Intensity;
            if (Lifetime > 0)
            {
                alpha *= MathHelper.Clamp(_age / 8f, 0f, 1f);                  // 淡入
                alpha *= MathHelper.Clamp((Lifetime - _age) / 14f, 0f, 1f);   // 淡出
            }

            // 设置了曲线 → 沿曲线渲染，否则竖直渲染
            if (CurvePoints != null && CurvePoints.Count >= 2)
                DrawCurvedFlame(alpha);
            else
                DrawFlame(alpha);
            if (DrawSmoke)
                DrawSmokeLayer();
        }

        // ─────────── 火焰本体（叠加混合）───────────

        /// <summary>切换 sprite batch 到叠加混合（火焰发光）。无闭包分配。</summary>
        private static void BeginAdditive(Matrix transform)
        {
            var sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                null, transform);
        }

        /// <summary>从叠加混合恢复到普通混合。</summary>
        private static void EndAdditive(Matrix transform)
        {
            var sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer,
                null, transform);
        }

        private void DrawFlame(float alpha)
        {
            EnsureTextures();
            if (!_texturesReady) return;

            Matrix transform = Main.GameViewMatrix.TransformationMatrix;

            // 切换到叠加混合（火焰发光）
            BeginAdditive(transform);

            // ── 重生喷发：前几帧火焰窜高 ──
            float eruption = EruptionStrength;
            if (EruptionFrames > 0)
                eruption *= MathHelper.Clamp((EruptionFrames - _age) / (float)EruptionFrames, 0f, 1f);

            // 全局闪烁：高度/宽度微抖
            float flickH = 0.88f + 0.12f * Flicker(_age, 1.7f);
            float flickW = 0.92f + 0.08f * Flicker(_age, 3.3f);
            float h = Math.Max(Height * flickH * (1f + 0.45f * eruption), 2f);
            float w = Math.Max(BaseWidth * flickW * (1f + 0.15f * eruption), 2f);
            // 布局宽度（稳定，不含闪烁）：单元数恒定 → 单元位置不随宽度抖动而重排
            float wLayout = Math.Max(BaseWidth * (1f + 0.15f * eruption), 2f);
            // 风向偏折量（随高度增大的弯曲）
            float bend = Wind * h;

            Vector2 dir = SafeNormalize(Direction);
            Vector2 perp = new Vector2(-dir.Y, dir.X);

            // ── 实例随机整体倾向：整团火焰横向偏移（打破对称，不倾斜）──
            float flameShift = (Rand01(0.77f) - 0.5f) * w * 0.3f;

            // ── 4 层堆叠：真实火焰层次（底对齐，外层最高最暗 → 核心最矮最亮）──
            // 外层暗红：包住整个火焰，底部略下包、顶部最高
            // 中层橙：主体色，略矮于外层
            // 亮层金黄：火焰下半部，温暖发光区
            // 核心炽白：仅底部燃烧区，最亮
            float breath = flickW;
            // 外层：完全包裹，底部微下沉，alpha 高但颜色深暗（实心不发透）
            float outerLift = -h * 0.04f;  // 底部下沉 4%，包住内层根部
            DrawUnitRow(wLayout,          h * 1.04f, dir, perp, UnitSpacing, flameShift,        breath, OuterColor,  alpha * 0.68f, bend, outerLift);
            // 中层
            DrawUnitRow(wLayout * 0.74f,  h * 0.70f, dir, perp, UnitSpacing, flameShift * 0.8f, breath, MidColor,    alpha * 0.55f, bend, 0f);
            // 亮层：火焰下半部
            DrawUnitRow(wLayout * 0.55f,  h * 0.50f, dir, perp, UnitSpacing, flameShift * 0.7f, breath, BrightColor, alpha * 0.82f, bend, 0f);
            // 核心：仅底部燃烧区，最矮最窄
            DrawUnitRow(wLayout * 0.35f,  h * 0.35f, dir, perp, UnitSpacing, flameShift * 0.5f, breath, CoreColor,   alpha * 0.95f, bend, 0f);

            // ── 喷发：两条放大单元从两侧窜出，快速消退 ──
            if (eruption > 0.02f)
            {
                float e = eruption;
                // 与旧版一致：宽 w*0.18/0.16，高 h*1.12/1.05
                DrawUnit(Position + perp * (w * 0.30f + flameShift), w * 0.18f, h * 1.12f,
                    seed: 6f, BrightColor, alpha * 0.75f * e);
                DrawUnit(Position - perp * (w * 0.30f - flameShift), w * 0.16f, h * 1.05f,
                    seed: 7f, OuterColor, alpha * 0.6f * e);
            }

            // 基部辉光：柔和的径向光，增强真实感；根部收窄后需辉光填补底座缝隙
            DrawBaseGlow(alpha * 0.5f);

            // 恢复普通混合
            EndAdditive(transform);
        }

        // ─────────── 曲线火焰（沿 Catmull-Rom 样条弯曲的细线）───────────

        /// <summary>
        /// 沿 CurvePoints 样条渲染一条弯曲的火焰线。
        /// 4 层（外/中/亮/核心）沿曲线排成线，核心最短、外层最长。
        /// 每个火焰单元保持竖直（rotation=0，不旋转、不变形），只是摆放位置沿曲线。
        /// </summary>
        private void DrawCurvedFlame(float alpha)
        {
            EnsureTextures();
            if (!_texturesReady) return;

            Matrix transform = Main.GameViewMatrix.TransformationMatrix;
            BeginAdditive(transform);

            float flickW = 0.92f + 0.08f * Flicker(_age, 3.3f);
            float breath = flickW;

            // 4 层沿曲线：外层最长最暗 → 核心最短最亮
            DrawCurvedLine(1.04f, OuterColor,  alpha * 0.68f, breath);
            DrawCurvedLine(0.70f, MidColor,    alpha * 0.55f, breath);
            DrawCurvedLine(0.50f, BrightColor, alpha * 0.82f, breath);
            DrawCurvedLine(0.35f, CoreColor,   alpha * 0.95f, breath);

            EndAdditive(transform);
        }

        /// <summary>
        /// 沿曲线放置一层竖直火焰单元（一条细火线）。
        /// 单元沿曲线弧长等距摆放，重叠覆盖形成连续曲线；所有单元保持竖直（不旋转）。
        /// heightFrac：该层沿曲线的长度比例（1 = 整条曲线）。
        /// </summary>
        private void DrawCurvedLine(float heightFrac, Color layerColor, float alpha, float breath)
        {
            if (alpha <= 0.01f) return;

            // 复用实例缓冲，避免每层每帧分配数组
            if (_splinePos == null || _splinePos.Length != SplineSegs)
            {
                _splinePos = new Vector2[SplineSegs];
                _splineArc = new float[SplineSegs];
            }
            Vector2[] pos = _splinePos;
            float[] arc = _splineArc;

            for (int s = 0; s < SplineSegs; s++)
            {
                float t = (float)s / (SplineSegs - 1);
                pos[s] = SplineEval(t);
                if (s > 0)
                    arc[s] = arc[s - 1] + Vector2.Distance(pos[s - 1], pos[s]);
            }
            float totalLen = arc[SplineSegs - 1];
            float layerLen = totalLen * heightFrac;
            if (layerLen < 1f) return;

            // 沿曲线弧长等距放置单元；单元高度覆盖约 2 个间距 → 重叠成连续线
            float unitH = UnitSpacing * 1.8f;
            float unitW = UnitSpacing * 1.6f * breath;
            int unitCount = Math.Max(1, (int)(layerLen / (UnitSpacing * 0.9f)));

            for (int u = 0; u < unitCount; u++)
            {
                float targetArc = (u + 0.5f) * (layerLen / unitCount);

                // 在样条采样中找到 targetArc 对应的位置
                int s = 0;
                for (int k = 1; k < SplineSegs; k++)
                {
                    if (arc[k] >= targetArc) { s = k; break; }
                }
                float frac = s > 0
                    ? (targetArc - arc[s - 1]) / Math.Max(arc[s] - arc[s - 1], 0.0001f)
                    : 0f;
                Vector2 center = Vector2.Lerp(pos[Math.Max(s - 1, 0)], pos[s], frac);

                // 每条火舌独立随机（高矮胖瘦）+ 动画种子
                float randH = 0.75f + 0.50f * Rand01(u * 3.7f);
                float randW = 0.80f + 0.40f * Rand01(u * 5.1f);
                float seed = u * 0.37f + _randomSeed * 0.001f;

                // 竖直单元（rotation=0），位置沿曲线 → 弯曲的火焰线
                DrawUnit(center, unitW * randW, unitH * randH, seed, layerColor, alpha, 0f);
            }
        }

        /// <summary>样条求值：0~1 对应整条曲线（均匀分段）</summary>
        private Vector2 SplineEval(float t)
        {
            int n = CurvePoints.Count;
            float f = t * (n - 1);
            int i = Math.Min((int)f, n - 2);
            float lt = f - i;
            Vector2 p0 = CurvePoints[Math.Max(i - 1, 0)];
            Vector2 p1 = CurvePoints[i];
            Vector2 p2 = CurvePoints[i + 1];
            Vector2 p3 = CurvePoints[Math.Min(i + 2, n - 1)];
            return CatmullRom(p0, p1, p2, p3, lt);
        }

        /// <summary>Catmull-Rom 插值</summary>
        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// 绘制一行火焰单元：宽度每 unitSpacing 像素增加一个单元（加宽 = 加单元，而非拉伸单张）。
        /// 所有层火舌同宽（unitSpacing*1.7）、高度按层控制（外层最高→核心最矮），
        /// 与旧版程序化一致：短胖宽核心 → 纵向暗→亮渐变。
        /// widthBreath 为全局宽度呼吸系数（单元水平缩放实现宽度呼吸，位置不重排、不震动）。
        /// baseOffset 为整行沿 dir 方向的整体偏移（正值 = 抬高，用于中外层偏上）。
        /// 排列方向随 Rotation 旋转（只改单元位置，不转单元自身方向）。
        /// </summary>
        private void DrawUnitRow(float totalW, float height, Vector2 dir, Vector2 perp,
            float unitSpacing, float groupOffset, float widthBreath,
            Color layerColor, float alpha, float bend, float baseOffset)
        {
            if (alpha <= 0.01f) return;

            // 宽度每 unitSpacing 像素 → 一个火单元（+1 保证至少一个）
            int count = Math.Max(1, (int)(totalW / unitSpacing) + 1);
            // 所有层同宽（unitSpacing*2.0 保证相邻单元大量重叠 → 火焰连成一片）
            float unitW = unitSpacing * 2.0f * widthBreath;
            // 排列方向随 Rotation 旋转（仅位置变化）
            Vector2 rowDir = perp.RotatedBy(Rotation);

            for (int i = 0; i < count; i++)
            {
                // 位置随机扰动（小幅，保持相连）+ 居中排列
                float posJitter = (Rand01(i * 13.7f) - 0.5f) * 0.4f;
                float lateral = (i + posJitter - (count - 1) * 0.5f) * unitSpacing;

                // 底部参差：小幅起伏（保持底部基本对齐，避免平直横线）
                float baseYOff = (Rand01(i * 17.3f) - 0.5f) * 4f;

                // 有机湍流：随时间推移，每条火舌有独立的微小横向漂移（模拟火焰"舞蹈"）
                float turbAmp = widthBreath * 0.06f;
                float turbX = Flicker(_age * 0.7f + i * 2.7f, i * 11.3f) * turbAmp;
                float turbY = Flicker(_age * 0.5f + i * 3.1f, i * 17.9f) * turbAmp * 0.6f;

                Vector2 basePos = Position + rowDir * (lateral + groupOffset + turbX)
                    + dir * (baseYOff + baseOffset + turbY);

                // 每条火舌独立随机（高矮胖瘦）
                float randH = 0.70f + 0.60f * Rand01(i * 3.7f);    // 0.70~1.30
                float randW = 0.75f + 0.50f * Rand01(i * 5.1f);    // 0.75~1.25
                float seed = i * 0.37f + _randomSeed * 0.001f;

                // 边缘变暗（可配置侧别/强度）
                float edgeAlpha = GetEdgeAlpha(i, count);
                float a = alpha * edgeAlpha;
                if (a <= 0.01f) continue;

                // 宽高独立缩放：宽 = unitW*randW，高 = 层高*randH（匹配旧版）
                DrawUnit(basePos, unitW * randW, height * randH, seed, layerColor, a);
            }
        }

        /// <summary>绘制一个火焰单元（预生成图片，宽高独立缩放；相邻形状交叉淡入淡出实现连续动画）
        /// rotation 为贴图旋转角（曲线火焰用于对齐切线方向，默认 0 朝上）</summary>
        private void DrawUnit(Vector2 basePos, float unitW, float unitH, float seed, Color unitColor, float alpha, float rotation = 0f)
        {
            if (alpha <= 0.01f || unitW < 1f || unitH < 1f) return;

            // 形状动画：随时间平滑推进索引；相邻两帧形状交叉混合（无跳变）
            float f = _age * 0.4f * FlickerSpeed + seed * 40f;
            int idx = (int)f % ShapeCount;
            if (idx < 0) idx += ShapeCount;
            float frac = f - MathF.Floor(f);                 // 0~1 混合权重
            int next = (idx + 1) % ShapeCount;

            Texture2D tex = _unitTextures[idx];
            Texture2D tex2 = _unitTextures[next];

            // 宽高分开缩放（贴图被拉伸成该层火舌比例：外层细高、核心短胖）
            Vector2 scale = new Vector2(unitW / tex.Width, unitH / tex.Height);
            Vector2 drawPos = basePos - Main.screenPosition;
            // 底部中心原点：火焰从 basePos 向上延伸，所有层底部对齐
            Vector2 origin = new Vector2(tex.Width * 0.5f, tex.Height);

            // 白色贴图 × 该层颜色运行时染色；两帧按权重叠加（叠加混合下视觉等于渐变）
            Main.spriteBatch.Draw(tex,  drawPos, null, unitColor * (alpha * (1f - frac)), rotation,
                origin, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex2, drawPos, null, unitColor * (alpha * frac), rotation,
                origin, scale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// 从预加载的 Asset 中提取 Texture2D。仅在 Mod.Load() 预载过且有贴图资源时成功。
        /// 不再做运行时 Request（会导致返回 1×1 占位符）。
        /// </summary>
        private static void EnsureTextures()
        {
            if (_texturesReady) return;
            if (_unitAssets == null) return; // PreloadTextures 未调用
            if (Main.gameMenu) return;

            _unitTextures = new Texture2D[ShapeCount];
            for (int s = 0; s < ShapeCount; s++)
            {
                _unitTextures[s] = _unitAssets[s].Value;
            }
            _texturesReady = true;
        }

        /// <summary>根据单元位置计算边缘变暗系数（1=正常，越小越暗）。宽度≤3单元时自动跳过。</summary>
        private float GetEdgeAlpha(int i, int count)
        {
            // 太窄的火焰（≤3 单元）：不压暗边缘，否则整团火都暗了
            if (count <= 3) return 1f;
            if (EdgeFade == EdgeFadeSide.None || EdgeFadeUnits <= 0) return 1f;

            float dist = 0f;
            // 左侧边缘（i 小）
            if (i < EdgeFadeUnits && (EdgeFade == EdgeFadeSide.Both || EdgeFade == EdgeFadeSide.Left))
                dist = Math.Max(dist, (float)(EdgeFadeUnits - i) / EdgeFadeUnits);
            // 右侧边缘（i 大）
            if (i >= count - EdgeFadeUnits && (EdgeFade == EdgeFadeSide.Both || EdgeFade == EdgeFadeSide.Right))
                dist = Math.Max(dist, (float)(i - (count - EdgeFadeUnits) + 1) / EdgeFadeUnits);

            return MathHelper.Clamp(1f - EdgeFadeStrength * dist, 0f, 1f);
        }

        /// <summary>基部柔和径向辉光（叠加混合，增强体积感）</summary>
        private void DrawBaseGlow(float alpha)
        {
            Texture2D tex = GetSoftCircle();
            Vector2 drawPos = Position - Main.screenPosition;
            float glowSize = Math.Max(BaseWidth * 2.2f, 24f);
            float scale = glowSize / tex.Width;
            Main.spriteBatch.Draw(tex, drawPos, null, OuterColor * alpha * 0.4f,
                0f, tex.Size() * 0.5f, scale, SpriteEffects.None, 0f);
        }

        // ─────────── 烟粒子（正常混合）───────────

        private void SpawnSmoke()
        {
            Vector2 dir = SafeNormalize(Direction);
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            float flick = Flicker(_age, 99f);
            // 烟从火焰顶端附近冒出
            Vector2 tip = Position + dir * (Height * (0.9f + 0.1f * flick))
                          + perp * (Wind * Height * 0.35f);
            _smoke.Add(new SmokePuff
            {
                Position = tip,
                Velocity = dir * 1.2f
                         + perp * (Wind * 0.7f)
                         + new Vector2(Main.rand.NextFloat(-0.35f, 0.35f), 0f),
                Scale = 10f + Main.rand.NextFloat(5f),
                Alpha = 0.35f,
                Age = 0,
                MaxAge = 60 + Main.rand.Next(30)
            });
        }

        private void DrawSmokeLayer()
        {
            Texture2D tex = GetSoftCircle();
            Vector2 screenPos = Main.screenPosition;
            foreach (SmokePuff s in _smoke)
            {
                if (s.Alpha <= 0.01f) continue;
                Vector2 drawPos = s.Position - screenPos;
                float scale = s.Scale / tex.Width;
                Color color = new Color(110, 110, 118) * s.Alpha;
                Main.spriteBatch.Draw(tex, drawPos, null, color, 0f,
                    tex.Size() * 0.5f, scale, SpriteEffects.None, 0f);
            }
        }

        // ─────────── 工具函数 ───────────

        /// <summary>
        /// 多层非整数频率闪烁噪声：产生自然的不规则闪烁 [-1,1]。
        /// 使用无理数比率避免周期重复 → 火焰永不循环同一模式，始终保持有机不规律。
        /// 频率均低于奈奎斯特上限（π rad/帧）。
        /// </summary>
        private float Flicker(float t, float seed)
        {
            float s = FlickerSpeed;
            // 无理数比率（黄金比例等）确保频率永不锁相 → 真正非周期闪烁
            float n = MathF.Sin(t * 1.00f * s + seed * 12.9898f) * 0.40f
                    + MathF.Sin(t * 1.83f * s + seed * 78.233f) * 0.28f
                    + MathF.Sin(t * 2.75f * s + seed * 37.719f) * 0.18f
                    + MathF.Sin(t * 4.12f * s + seed * 54.611f) * 0.10f
                    + MathF.Sin(t * 5.97f * s + seed * 91.337f) * 0.04f;
            return MathHelper.Clamp(n, -1f, 1f);
        }

        /// <summary>基于实例随机种子的确定性哈希噪声 [0,1]，每条火舌特征不同</summary>
        private float Rand01(float k)
        {
            return Frac(MathF.Sin(k * 127.1f + _randomSeed * 1.311f) * 43758.5453f);
        }

        private static float Frac(float x) => x - MathF.Floor(x);

        private static Vector2 SafeNormalize(Vector2 v)
        {
            return v.LengthSquared() > 0.0001f ? Vector2.Normalize(v) : new Vector2(0f, -1f);
        }

        // ── 软圆渐变纹理（运行时生成，版本无关）──
        private static Texture2D _softCircle;

        /// <summary>
        /// 获取 64×64 平滑径向渐变（白心透明边缘）纹理。
        /// 用于烟粒子和火焰辉光，不依赖原版纹理 ID。
        /// </summary>
        private static Texture2D GetSoftCircle()
        {
            if (_softCircle == null)
            {
                int size = 64;
                _softCircle = new Texture2D(Main.graphics.GraphicsDevice, size, size);
                Color[] data = new Color[size * size];
                float c = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - c) / c;
                        float dy = (y - c) / c;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        // smoothstep 衰减：中心实、边缘平滑过渡到透明
                        float a = MathHelper.Clamp(1f - d, 0f, 1f);
                        a = a * a * (3f - 2f * a);
                        data[y * size + x] = new Color(255, 255, 255, (byte)(a * 255f));
                    }
                }
                _softCircle.SetData(data);
            }
            return _softCircle;
        }
    }
}
