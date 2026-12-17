using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Tiles
{
    /// <summary>
    /// 星星人场地屏障方块 —— 无法挖掘的实体方块，仅BOSS战期间使用。
    /// </summary>
    public class ArenaBarrier : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = true;
            Main.tileMergeDirt[Type] = false;
            Main.tileLighted[Type] = true;

            MinPick = int.MaxValue; // 无法挖掘
            MineResist = 999f;
            DustType = -1; // 无粒子
            HitSound = Terraria.ID.SoundID.Tink;

            AddMapEntry(new Microsoft.Xna.Framework.Color(60, 50, 20));
        }

        public override bool CanKillTile(int i, int j, ref bool blockDamaged)
        {
            blockDamaged = false;
            return false; // 绝不允许破坏
        }

        public override bool CanExplode(int i, int j)
        {
            return false; // 免疫爆炸
        }
    }
}
