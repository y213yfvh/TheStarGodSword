using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace TheStarGodSword.Helpers.Vfx
{
    /// <summary>
    /// 刀光着色器的持有者（单例）。effect 加载失败时 <see cref="Effect"/> 为 null，
    /// 调用方要自己回退，绝不能让武器变成隐形。
    ///
    /// 这个类只做两件事：设 uniform、画一张全屏 quad。所有形状/颜色都在 Effects/Slash.fx 里。
    /// </summary>
    public class SlashShader : ModSystem
    {
        private const string EffectPath = "TheStarGodSword/Effects/Slash";

        public static Effect Effect { get; private set; }

        public override void PostSetupContent()
        {
            if (Main.dedServ)
                return;

            if (!ModContent.HasAsset(EffectPath))
            {
                Mod.Logger.Warn("[Slash] 未找到 " + EffectPath);
                return;
            }

            // ImmediateLoad：延迟加载时 .Value 会返回 null（和贴图返回 1x1 占位符是同一类坑）
            Effect = ModContent.Request<Effect>(EffectPath, AssetRequestMode.ImmediateLoad).Value;
            Mod.Logger.Info(Effect == null ? "[Slash] effect 为 null" : "[Slash] effect 已加载");
        }

        public override void Unload()
        {
            Effect = null;
        }

        /// <summary>
        /// 画一道弧带（刀尖轨迹上的一条薄带）。
        /// </summary>
        /// <param name="worldPivot">旋转中心（手部，世界坐标）</param>
        /// <param name="aim">扫掠区间的中心角（弧度）</param>
        /// <param name="headA">前缘角，相对 <paramref name="aim"/>；刀正扫到这里</param>
        /// <param name="tailA">尾端角，相对 <paramref name="aim"/>；必须小于 headA</param>
        /// <param name="radius">刀尖轨迹半径（像素）</param>
        /// <param name="thickness">中段半厚（像素，整条带宽 ≈ 2×）</param>
        /// <param name="alpha">整体不透明度</param>
        /// <param name="noise">内缘破碎强度 0..1</param>
        /// <param name="ghost">残影强度 0..1</param>
        /// <param name="dissolve">消散阈值 0..1（收势用）</param>
        /// <param name="star">刀尖星芒强度 0..1</param>
        public static void DrawArc(Vector2 worldPivot, float aim, float headA, float tailA,
            float radius, float thickness, float alpha, float noise = 0.85f,
            float ghost = 1f, float dissolve = 0f, float star = 0.6f)
        {
            if (Effect == null || alpha <= 0.002f || headA - tailA <= 0.004f)
                return;

            Effect.Parameters["uCenter"]?.SetValue(worldPivot - Main.screenPosition);
            Effect.Parameters["uAim"]?.SetValue(aim);
            Effect.Parameters["uHeadA"]?.SetValue(headA);
            Effect.Parameters["uTailA"]?.SetValue(tailA);
            Effect.Parameters["uRadius"]?.SetValue(radius);
            Effect.Parameters["uThickness"]?.SetValue(thickness);
            Effect.Parameters["uAlpha"]?.SetValue(alpha);
            Effect.Parameters["uTime"]?.SetValue((float)Main.GlobalTimeWrappedHourly);
            Effect.Parameters["uNoise"]?.SetValue(noise);
            Effect.Parameters["uGhost"]?.SetValue(ghost);
            Effect.Parameters["uDissolve"]?.SetValue(dissolve);
            Effect.Parameters["uStar"]?.SetValue(star);
            Effect.Parameters["uWorldViewProjection"]?.SetValue(
                Matrix.CreateOrthographicOffCenter(0f, Main.screenWidth, Main.screenHeight, 0f, -1f, 1f));

            SpriteBatch sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, Effect);
            sb.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), Color.White);
            sb.End();

            VfxBatch.RestoreDefault();
        }
    }
}
