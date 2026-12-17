using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace TheStarGodSword.Content.Tiles
{
    public class StarReconstructorTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileLavaDeath[Type] = false;
            Main.tileNoAttach[Type] = true;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
            TileObjectData.newTile.CoordinatePadding = 0;
            TileObjectData.addTile(Type);

            DustType = DustID.YellowStarDust;
            HitSound = SoundID.Tink;

            AddMapEntry(new Color(255, 255, 0), CreateMapEntryName());
        }
    }
}
