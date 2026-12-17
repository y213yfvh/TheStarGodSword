using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace TheStarGodSword.Helpers.Vfx
{
    /// <summary>
    /// 加法混合批次的开关封装。
    ///
    /// ⚠️ 关键：这里用的是"真加法"(One/One)，不是 XNA 自带的 BlendState.Additive。
    /// BlendState.Additive 的内部是 SourceAlpha/One，而 SpriteBatch 的 Color 是预乘语义，
    /// 于是实际贡献是 (rgb * a) * a = rgb * a² —— 半透明层的亮度会被平方，a=0.1 的层只剩 1%，
    /// 表现就是"光晕几乎看不见、只剩中间一条细线"。真加法下贡献就是 rgb * a，所见即所得。
    /// （Terraria 的贴图是预乘 alpha 的，所以透明区域 rgb≈0，用 One/One 不会画出方块。）
    ///
    /// 用法（在 PreDraw / Draw 里）：
    /// <code>
    /// VfxBatch.BeginAdditive();
    /// ... 画发光层 ...
    /// VfxBatch.End();
    /// </code>
    /// Begin/End 必须成对，End 会把批次还原成原版默认状态，
    /// 否则后面的 UI、图格、其它弹幕都会跟着变色。
    /// </summary>
    public static class VfxBatch
    {
        /// <summary>真加法：源直接加上去，不乘 alpha，杜绝 a² 衰减。</summary>
        public static readonly BlendState TrueAdditive = new BlendState
        {
            ColorSourceBlend = Blend.One,
            ColorDestinationBlend = Blend.One,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.One,
            ColorBlendFunction = BlendFunction.Add,
            AlphaBlendFunction = BlendFunction.Add,
        };

        /// <summary>开始一个加法混合批次（世界坐标，自动带视图矩阵）。</summary>
        public static void BeginAdditive(Effect effect = null)
        {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(
                effect == null ? SpriteSortMode.Deferred : SpriteSortMode.Immediate,
                TrueAdditive,
                SamplerState.LinearClamp,
                DepthStencilState.None,
                RasterizerState.CullNone,
                effect,
                Main.GameViewMatrix.TransformationMatrix);
        }

        /// <summary>结束批次并还原成原版默认的 AlphaBlend 状态。</summary>
        public static void End()
        {
            Main.spriteBatch.End();
            RestoreDefault();
        }

        /// <summary>还原成原版绘制实体时的默认批次状态。</summary>
        public static void RestoreDefault()
        {
            Main.spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                Main.DefaultSamplerState,
                DepthStencilState.None,
                RasterizerState.CullNone,
                null,
                Main.GameViewMatrix.TransformationMatrix);
        }
    }
}
