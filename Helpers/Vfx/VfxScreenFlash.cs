using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace TheStarGodSword.Helpers.Vfx
{
    /// <summary>
    /// 全屏闪光（"冲击帧"）：在最终画面上加法叠一层纯色，几帧内衰减到 0。
    ///
    /// 这是最便宜的"打击感"：一个 Boss 大招命中前后各闪一下，观感提升远大于再加几十颗粒子。
    /// 不要用它做持续效果 —— 全屏 overdraw，长时间会明显掉帧。
    /// </summary>
    public class VfxScreenFlash : ModSystem
    {
        private static float _alpha;
        private static float _decayPerFrame;
        private static Color _color = Color.White;

        /// <summary>触发一次屏幕闪光（后来的会覆盖前一次的强度和颜色）。</summary>
        /// <param name="alpha">初始不透明度（0.2~0.5 已经很强）</param>
        /// <param name="frames">衰减到 0 所需的帧数</param>
        public static void Start(Color color, float alpha, int frames)
        {
            if (Main.dedServ || alpha <= 0.001f || frames <= 0)
                return;

            _color = color;
            _alpha = MathHelper.Clamp(alpha, 0f, 1f);
            _decayPerFrame = _alpha / frames;
        }

        public override void Load()
        {
            if (!Main.dedServ)
                Main.OnPostDraw += DrawFlash;
        }

        public override void Unload()
        {
            if (!Main.dedServ)
                Main.OnPostDraw -= DrawFlash;
        }

        public override void PostUpdateEverything()
        {
            if (_alpha > 0f)
                _alpha = MathF.Max(0f, _alpha - _decayPerFrame);
        }

        private static void DrawFlash(GameTime gameTime)
        {
            if (_alpha <= 0.002f)
                return;

            SpriteBatch sb = Main.spriteBatch;
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone);

            sb.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), _color * _alpha);

            sb.End();
        }
    }
}
