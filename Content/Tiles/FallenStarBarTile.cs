using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace TheStarGodSword.Content.Tiles
{
    public class FallenStarBarTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            // 基础属性（参考 ExampleBar）
            Main.tileShine[Type] = 1200;
            Main.tileSolid[Type] = true;
            Main.tileSolidTop[Type] = true;      // 可以站在上面
            Main.tileFrameImportant[Type] = true;

            // 关键：设置放置样式为 1x1 方块
            TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
            TileObjectData.newTile.StyleHorizontal = true;
            TileObjectData.newTile.LavaDeath = false;
            TileObjectData.addTile(Type);

            // 粒子与音效
            DustType = DustID.Electric;
            HitSound = SoundID.Tink;

            // 地图颜色（金色）
            AddMapEntry(new Color(255, 215, 0), CreateMapEntryName());

            // 如果锭被删除，回退到金属锭（可选）
            VanillaFallbackOnModDeletion = TileID.MetalBars;
        }

        // 处理半砖情况，防止锭悬空
        public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak)
        {
            if (!WorldGen.SolidTileAllowBottomSlope(i, j + 1))
            {
                WorldGen.KillTile(i, j);
            }
            return true;
        }
    }
}