using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace TheStarGodSword.Content.Tiles
{
    public class FallenStarOre : ModTile
    {
        public override void SetStaticDefaults()
        {
            // 基础属性
            Main.tileSolid[Type] = true;
            Main.tileMergeDirt[Type] = true;
            Main.tileBlockLight[Type] = true;
            Main.tileShine[Type] = 1000;
            Main.tileShine2[Type] = true;
            Main.tileSpelunker[Type] = true;
            Main.tileOreFinderPriority[Type] = 350;

            // 粒子与音效
            DustType = DustID.Electric;
            HitSound = SoundID.Tink;

            // 地图颜色（金色）
            AddMapEntry(new Color(255, 215, 0), CreateMapEntryName());

            // 挖掘需求：夜明镐（225%镐力）
            MineResist = 6f;
            MinPick = 225;
        }
    }
}