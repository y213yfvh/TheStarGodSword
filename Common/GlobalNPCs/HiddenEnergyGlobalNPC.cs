using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Common.GlobalNPCs{
    /// <summary>
    /// 本模组任意 BOSS 战斗期间降低普通怪物刷怪率，减少战斗干扰。
    /// </summary>
    public class HiddenEnergyGlobalNPC : GlobalNPC
    {
        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            // 当前世界存在本模组任意 BOSS 时才生效
            if (!AnyModBossActive())
                return;

            // Terraria 中 spawnRate 越大刷怪越不频繁
            spawnRate = 1800;
            maxSpawns = 1;
        }

        private static bool AnyModBossActive()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc == null || !npc.active || !npc.boss)
                    continue;

                if (npc.ModNPC != null && npc.ModNPC.GetType().Namespace == "TheStarGodSword.Content.NPCs")
                    return true;
            }
            return false;
        }
    }
}
