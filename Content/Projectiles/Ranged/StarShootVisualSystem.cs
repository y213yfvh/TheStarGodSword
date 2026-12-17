using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StarShootVisualSystem : ModSystem
    {
        public override void PostSetupContent()
        {
            if (Main.dedServ)
                return;

            // 主动加载渐变贴图，避免第一次画的时候拿到占位贴图。
            ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbBlueYellow", AssetRequestMode.ImmediateLoad);
            ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbYGB", AssetRequestMode.ImmediateLoad);
            ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbRim", AssetRequestMode.ImmediateLoad);
            ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbWide", AssetRequestMode.ImmediateLoad);
        }

        public override void Unload()
        {
            StarShootVisual.ClearCache();
            OrbVisual.ClearCache();
        }
    }
}