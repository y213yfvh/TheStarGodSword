using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>光弹外观的参数（通用绘制的输入）。尺寸都相对"实验杖射弹"（scale = 1）。</summary>
    public sealed class OrbStyle
    {
        public float Scale = 0.70f;

        /// <summary>可选：带颜色的渐变贴图（SoftOrb 的非等比拉伸版本）。设置了就用它代替颜色。</summary>
        public Texture2D Gradient;

        /// <summary>可选：替换 SoftOrb 的柔和度更高的遮罩贴图（更宽的边缘衰减）。为空则用 SoftOrb。</summary>
        public Texture2D SoftMask;

        public Color HaloColor = new Color(255, 160, 60);
        public Color BodyColor = new Color(255, 208, 110);
        public Color CoreColor = new Color(255, 250, 230);

        /// <summary>反色（暗核）：中间全黑、边缘发光。</summary>
        public bool Inverted;

        /// <summary>十字粗细倍数（1 = 和 StarShoot 一样粗）。</summary>
        public float CrossThicknessScale = 1f;

        /// <summary>整体亮度倍数（1 = StarShoot 的亮度）。</summary>
        public float Brightness = 1f;

        /// <summary>短轴（宽度）倍数：>1 让椭圆更圆（离心率更低）。</summary>
        public float WidthMul = 1f;

        /// <summary>深色描边（在加法层之前用 AlphaBlend 画一圈更深色的轮廓，白天也能看清）。</summary>
        public bool DarkOutline = false;
        public float OutlineScale = 0.826f;   // 1.18 × 0.7
        public Color OutlineColor = new Color(28, 10, 55);

        public bool DrawEllipse = true;
        public bool DrawCross = true;
        public bool DrawTrail = true;
    }

    /// <summary>
    /// 通用光弹绘制：椭圆光弹（外晕 / 金体 / 白芯）+ 十字星 + 散射 + 拖尾。
    /// 正常模式是加法光效；Inverted 模式先用 AlphaBlend 画黑色核心再用加法画外晕。
    /// </summary>
    public static class OrbVisual
    {
        private const float BaseLength = 174f;
        private const float BaseWidth = 60.3f;
        private const float HaloScale = 1.7f;
        private const int TrailCount = 3;
        private const float BaseTrailSpacing = 39f;
        private const float BaseVisibleLength = 60f;
        private const float BaseVisibleWidth = 20.77f;
        private const float BaseRayThickness = 9f;
        private const float BaseCrossLength = 135f;

        // 反色（暗核）配色：偏紫
        private static readonly Color InvHaloColor = new Color(120, 70, 235);
        private static readonly Color InvRimColor = new Color(180, 130, 255);
        private static readonly Color InvTipColor = new Color(215, 140, 255);
        // 暗核不再是纯黑，换成很深的紫，稍微亮一点
        private static readonly Color InvCoreColor = new Color(45, 18, 80);

        private static ReLogic.Content.Asset<Texture2D> _rimAsset;

        private static Texture2D RimTexture =>
            (_rimAsset ??= ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbRim")).Value;

        public static void ClearCache()
        {
            _rimAsset = null;
        }

        /// <summary>在已经 Begin 的加法批次里画正常（发光）光弹。</summary>
        public static void DrawAdditive(SpriteBatch sb, Projectile proj, OrbStyle style)
        {
            Texture2D orb = style.SoftMask ?? VfxKit.SoftOrb;
            if (orb == null)
                return;

            bool gradient = style.Gradient != null;
            Texture2D tex = gradient ? style.Gradient : orb;
            Color bodyTint = gradient ? Color.White : style.BodyColor;
            Color haloTint = gradient ? Color.White : style.HaloColor;
            Color coreTint = gradient ? Color.White : style.CoreColor;

            float s = style.Scale;
            float br = style.Brightness;
            float length = BaseLength * s;
            float width = BaseWidth * s * style.WidthMul;

            float time = (float)Main.GlobalTimeWrappedHourly * 60f;
            float pulse = 1f + 0.05f * MathF.Sin(time * 0.18f);
            float rot = proj.velocity.ToRotation();
            Vector2 dir = rot.ToRotationVector2();
            Vector2 center = proj.Center;
            Vector2 texOrigin = tex.Size() / 2f;
            Vector2 orbOrigin = orb.Size() / 2f;

            if (style.DrawTrail)
            {
                for (int i = TrailCount; i >= 1; i--)
                {
                    float t = i / (float)TrailCount;
                    float a = (0.26f * (1f - t) + 0.06f) * br;
                    Vector2 tp = center - dir * (BaseTrailSpacing * s * i) - Main.screenPosition;
                    float size = 1f - 0.25f * t;
                    sb.Draw(tex, tp, null, bodyTint * a, rot, texOrigin,
                        new Vector2(length * size / tex.Width, width * size / tex.Height) * pulse,
                        SpriteEffects.None, 0f);
                }
            }

            Vector2 pos = center - Main.screenPosition;

            if (style.DrawEllipse)
            {
                sb.Draw(tex, pos, null, haloTint * (0.32f * br), rot, texOrigin,
                    new Vector2(length * HaloScale / tex.Width, width * HaloScale / tex.Height) * pulse,
                    SpriteEffects.None, 0f);
                sb.Draw(tex, pos, null, bodyTint * (0.78f * br), rot, texOrigin,
                    new Vector2(length / tex.Width, width / tex.Height) * pulse, SpriteEffects.None, 0f);
                sb.Draw(tex, pos, null, coreTint * (0.92f * br), rot, texOrigin,
                    new Vector2(length * 0.52f / tex.Width, width * 0.46f / tex.Height) * pulse,
                    SpriteEffects.None, 0f);
            }

            if (style.DrawCross)
            {
                float visA = BaseVisibleLength * s * pulse * 0.5f;
                float visB = BaseVisibleWidth * s * style.WidthMul * pulse * 0.5f;
                float focusDist = MathF.Sqrt(MathF.Max(0f, visA * visA - visB * visB)) * 0.40f;
                Vector2 crossPos = center + dir * focusDist - Main.screenPosition;

                float rayThickness = BaseRayThickness * s * style.CrossThicknessScale;
                float crossLen = BaseCrossLength * s;

                sb.Draw(orb, crossPos, null, style.CoreColor * (0.90f * br), rot, orbOrigin,
                    new Vector2(crossLen / orb.Width, rayThickness / orb.Height) * pulse, SpriteEffects.None, 0f);
                sb.Draw(orb, crossPos, null, style.CoreColor * (0.80f * br), rot + MathHelper.PiOver2, orbOrigin,
                    new Vector2(crossLen / orb.Width, rayThickness / orb.Height) * pulse, SpriteEffects.None, 0f);
                sb.Draw(orb, crossPos, null, style.CoreColor * (0.32f * br), rot, orbOrigin,
                    new Vector2(crossLen * 2.0f / orb.Width, rayThickness * 2.8f / orb.Height) * pulse,
                    SpriteEffects.None, 0f);
                sb.Draw(orb, crossPos, null, style.CoreColor * (0.28f * br), rot + MathHelper.PiOver2, orbOrigin,
                    new Vector2(crossLen * 2.0f / orb.Width, rayThickness * 2.8f / orb.Height) * pulse,
                    SpriteEffects.None, 0f);
            }
        }

        private static void DrawOutline(SpriteBatch sb, Projectile proj, OrbStyle style)
        {
            Texture2D orb = style.SoftMask ?? VfxKit.SoftOrb;
            if (orb == null)
                return;

            float s = style.Scale;
            float length = BaseLength * s;
            float width = BaseWidth * s * style.WidthMul;
            float time = (float)Main.GlobalTimeWrappedHourly * 60f;
            float pulse = 1f + 0.05f * MathF.Sin(time * 0.18f);
            float rot = proj.velocity.ToRotation();
            Vector2 dir = rot.ToRotationVector2();
            Vector2 center = proj.Center;
            Vector2 orbOrigin = orb.Size() / 2f;
            Vector2 pos = center - Main.screenPosition;
            float os = style.OutlineScale;
            Color col = style.OutlineColor * 0.90f;

            if (style.DrawEllipse)
                sb.Draw(orb, pos, null, col, rot, orbOrigin,
                    new Vector2(length * os / orb.Width, width * os / orb.Height) * pulse, SpriteEffects.None, 0f);

            if (style.DrawCross)
            {
                float visA = BaseVisibleLength * s * pulse * 0.5f;
                float visB = BaseVisibleWidth * s * style.WidthMul * pulse * 0.5f;
                float focusDist = MathF.Sqrt(MathF.Max(0f, visA * visA - visB * visB)) * 0.40f;
                Vector2 crossPos = center + dir * focusDist - Main.screenPosition;
                float rayThickness = BaseRayThickness * s * style.CrossThicknessScale;
                float crossLen = BaseCrossLength * s;

                sb.Draw(orb, crossPos, null, col, rot, orbOrigin,
                    new Vector2(crossLen * os / orb.Width, rayThickness * os / orb.Height) * pulse, SpriteEffects.None, 0f);
                sb.Draw(orb, crossPos, null, col, rot + MathHelper.PiOver2, orbOrigin,
                    new Vector2(crossLen * os / orb.Width, rayThickness * os / orb.Height) * pulse, SpriteEffects.None, 0f);
            }
        }

        /// <summary>自己负责 Begin/End 的普通（加法）光弹绘制。</summary>
        public static void DrawStandalone(Projectile proj, OrbStyle style)
        {
            if (style.Inverted)
            {
                DrawInverted(proj, style);
                return;
            }

            SpriteBatch sb = Main.spriteBatch;
            sb.End();

            if (style.DarkOutline)
            {
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null,
                    Main.GameViewMatrix.TransformationMatrix);
                DrawOutline(sb, proj, style);
                sb.End();
            }

            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                Main.GameViewMatrix.TransformationMatrix);
            DrawAdditive(sb, proj, style);
            sb.End();
            VfxBatch.RestoreDefault();
        }

        /// <summary>
        /// 反色（暗核）光弹：自己负责 Begin/End。
        /// 先加法画外晕/散射/轮廓环 → 再 AlphaBlend 用黑色 SoftOrb 盖住中心。
        /// </summary>
        public static void DrawInverted(Projectile proj, OrbStyle style)
        {
            Texture2D orb = VfxKit.SoftOrb;
            if (orb == null)
                return;

            float s = style.Scale;
            float length = BaseLength * s;
            float width = BaseWidth * s;

            float time = (float)Main.GlobalTimeWrappedHourly * 60f;
            float pulse = 1f + 0.05f * MathF.Sin(time * 0.18f);
            float rot = proj.velocity.ToRotation();
            Vector2 dir = rot.ToRotationVector2();
            Vector2 center = proj.Center;
            Vector2 orbOrigin = orb.Size() / 2f;
            Vector2 pos = center - Main.screenPosition;

            float visA = BaseVisibleLength * s * pulse * 0.5f;
            float visB = BaseVisibleWidth * s * pulse * 0.5f;
            float focusDist = MathF.Sqrt(MathF.Max(0f, visA * visA - visB * visB)) * 0.40f;
            Vector2 crossPos = center + dir * focusDist - Main.screenPosition;
            float rayThickness = BaseRayThickness * s * style.CrossThicknessScale;
            float crossLen = BaseCrossLength * s;

            SpriteBatch sb = Main.spriteBatch;

            // ── 1) 加法外发光 ──
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                Main.GameViewMatrix.TransformationMatrix);

            if (style.DrawEllipse)
            {
                // 外晕
                sb.Draw(orb, pos, null, InvHaloColor * 0.32f, rot, orbOrigin,
                    new Vector2(length * HaloScale / orb.Width, width * HaloScale / orb.Height) * pulse,
                    SpriteEffects.None, 0f);

                // 轮廓环（反色的亮度：边缘亮、中心暗）
                Texture2D rim = RimTexture;
                if (rim != null)
                {
                    sb.Draw(rim, pos, null, InvRimColor * 0.85f, rot, rim.Size() / 2f,
                        new Vector2(length / rim.Width, width / rim.Height) * pulse,
                        SpriteEffects.None, 0f);
                }
            }

            if (style.DrawCross)
            {
                sb.Draw(orb, crossPos, null, InvHaloColor * 0.32f, rot, orbOrigin,
                    new Vector2(crossLen * 2.0f / orb.Width, rayThickness * 2.8f / orb.Height) * pulse,
                    SpriteEffects.None, 0f);
                sb.Draw(orb, crossPos, null, InvHaloColor * 0.28f, rot + MathHelper.PiOver2, orbOrigin,
                    new Vector2(crossLen * 2.0f / orb.Width, rayThickness * 2.8f / orb.Height) * pulse,
                    SpriteEffects.None, 0f);

                // 向速度方向的尖角发紫：光晕叠在尖角的根部（十字中心），不是最外端的尖上
                sb.Draw(orb, crossPos, null, InvTipColor * 0.85f, rot, orbOrigin,
                    new Vector2(crossLen * 0.5f / orb.Width, rayThickness * 2.6f / orb.Height) * pulse,
                    SpriteEffects.None, 0f);
            }

            // ── 2) AlphaBlend：黑色核心 ──
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                Main.GameViewMatrix.TransformationMatrix);

            if (style.DrawTrail)
            {
                for (int i = TrailCount; i >= 1; i--)
                {
                    float t = i / (float)TrailCount;
                    float a = 0.26f * (1f - t) + 0.06f;
                    Vector2 tp = center - dir * (BaseTrailSpacing * s * i) - Main.screenPosition;
                    float size = 1f - 0.25f * t;
                    sb.Draw(orb, tp, null, InvCoreColor * a, rot, orbOrigin,
                        new Vector2(length * size / orb.Width, width * size / orb.Height) * pulse,
                        SpriteEffects.None, 0f);
                }
            }

            if (style.DrawEllipse)
            {
                sb.Draw(orb, pos, null, InvCoreColor * 0.88f, rot, orbOrigin,
                    new Vector2(length / orb.Width, width / orb.Height) * pulse, SpriteEffects.None, 0f);
                sb.Draw(orb, pos, null, InvCoreColor * 0.88f, rot, orbOrigin,
                    new Vector2(length * 0.52f / orb.Width, width * 0.46f / orb.Height) * pulse,
                    SpriteEffects.None, 0f);
            }

            if (style.DrawCross)
            {
                sb.Draw(orb, crossPos, null, InvCoreColor * 0.92f, rot, orbOrigin,
                    new Vector2(crossLen / orb.Width, rayThickness / orb.Height) * pulse, SpriteEffects.None, 0f);
                sb.Draw(orb, crossPos, null, InvCoreColor * 0.9f, rot + MathHelper.PiOver2, orbOrigin,
                    new Vector2(crossLen / orb.Width, rayThickness / orb.Height) * pulse, SpriteEffects.None, 0f);
            }

            sb.End();
            VfxBatch.RestoreDefault();
        }
    }
}