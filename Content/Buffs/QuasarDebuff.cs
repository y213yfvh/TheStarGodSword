using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Common.GlobalNPCs;

namespace TheStarGodSword.Content.Buffs
{
    /// <summary>
    /// 类星体辐射 —— 高能粒子灼烧，破甲 + 持续伤害
    /// </summary>
    public class QuasarDebuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.pvpBuff[Type] = true;
            Main.buffNoSave[Type] = false;
            BuffID.Sets.LongerExpertDebuff[Type] = true;
        }

        public override void Update(NPC npc, ref int buffIndex)
        {
            var modNPC = npc.GetGlobalNPC<StarDefenseDebuffGlobalNPC>();
            modNPC.hasDefenseDebuff = true;
            npc.defense = 0;
            modNPC.DotDps += 5000; // 每秒 5000 点持续伤害（由 GlobalNPC 合并结算，避免伤害数字刷屏）

            // 类星体辐射粒子：白金色闪光
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height,
                    DustID.YellowStarDust, 0f, 0f, 0, default, 1.4f);
                d.noGravity = true;
                d.velocity = -Vector2.UnitY * Main.rand.NextFloat(1f, 3f);
            }
            if (Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height,
                    DustID.WhiteTorch, 0f, 0f, 0, default, 1f);
                d.noGravity = true;
                d.velocity = Main.rand.NextVector2Circular(1f, 1f);
            }
        }
    }
}
