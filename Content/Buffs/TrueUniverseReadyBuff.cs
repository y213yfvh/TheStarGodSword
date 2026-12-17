using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace TheStarGodSword.Content.Buffs
{
    /// <summary>
    /// 真宇宙星剑右键冷却完毕提示 BUFF —— 带金色粒子提示可以再次右键
    /// </summary>
    public class TrueUniverseReadyBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;  // 不显示时间
            Main.debuff[Type] = false;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            // 金色粒子持续提示
            if (Main.rand.NextBool(5))
            {
                Vector2 pos = player.Center + new Vector2(0, -30) + Main.rand.NextVector2Circular(20f, 10f);
                Dust d = Dust.NewDustPerfect(pos, DustID.YellowStarDust,
                    -Vector2.UnitY * Main.rand.NextFloat(1f, 2f), 100, default, 1.5f);
                d.noGravity = true;
            }
        }
    }
}
