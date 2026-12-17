using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace TheStarGodSword.Content.Buffs
{
    public class TrueUniverseBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = false;
            Main.debuff[Type] = false;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            // 粒子效果
            if (Main.rand.NextBool(3))
            {
                Vector2 pos = player.Center + Main.rand.NextVector2Circular(30f, 50f);
                Dust d = Dust.NewDustPerfect(pos, DustID.Shadowflame,
                    -Vector2.UnitY * Main.rand.NextFloat(1f, 3f) + Main.rand.NextVector2Circular(1f, 1f),
                    100, default, 2f);
                d.noGravity = true;
            }
        }
    }
}
