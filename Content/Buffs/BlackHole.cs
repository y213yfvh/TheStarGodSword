using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Common.GlobalNPCs;

namespace TheStarGodSword.Content.Buffs
{
    public class BlackHole : ModBuff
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
            modNPC.DotDps += 2000; // 每秒 2000 点持续伤害（由 GlobalNPC 合并结算，避免伤害数字刷屏）

            // ----- 视觉效果：产生血雾粒子 -----
            if (Main.rand.NextBool(3))  // 1/3 概率每帧产生一个粒子
            {
                Dust.NewDust(npc.position, npc.width, npc.height, DustID.GoldFlame, 0f, 0f, 0, default, 1.2f);
            }
        }
    }
}