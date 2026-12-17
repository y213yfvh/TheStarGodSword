using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 运行时引用原版射弹贴图。
    ///
    /// 这样 .tmod 里一个原版素材字节都不用打包，画面又和原版完全一致
    /// —— 原版贴图本来就随游戏装着，mod 离开 Terraria 也跑不起来。
    /// </summary>
    public static class VanillaProjectileTextures
    {
        /// <summary>1.4.4 的真近战挥砍弧光。原版那张本身是白色的，各把剑靠代码染色。</summary>
        public const int SlashArcId = 972;

        /// <summary>日耀爆炸。整图 52 x 260 = 5 帧，每帧 52 x 52。</summary>
        public const int SolarExplosionId = 612;

        /// <summary>喷火器的火焰。整图 98 x 686 = 7 帧，每帧 98 x 98。</summary>
        public const int FlamethrowerFlameId = 85;

        public static Texture2D Get(int projectileId)
        {
            // 原版贴图是懒加载的，先确保它已经装进来，否则 Value 可能拿到空引用
            Main.instance.LoadProjectile(projectileId);
            return TextureAssets.Projectile[projectileId].Value;
        }

        /// <summary>挥砍弧光，5 个 SwingEnergy 射弹共用。</summary>
        public static Texture2D SlashArc() => Get(SlashArcId);
    }
}
