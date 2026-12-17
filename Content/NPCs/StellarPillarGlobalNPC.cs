using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace TheStarGodSword.Content.NPCs
{
    /* TODO: 星辉柱重做，暂时禁用
    public class StellarPillarGlobalNPC : GlobalNPC
    {
        public override void OnKill(NPC npc)
        {
            if (!StellarPillarSystem.PillarAlive || StellarPillarSystem.PillarDefeated)
                return;

            float dist = Vector2.Distance(npc.Center, StellarPillarSystem.PillarZoneCenter);
            if (dist > 3000f)
                return;

            if (npc.type == ModContent.NPCType<StellarPillar>())
                return;
            if (npc.friendly || npc.townNPC || npc.CountsAsACritter)
                return;

            StellarPillarSystem.PillarEnemiesKilled++;

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(Terraria.ID.MessageID.WorldData);
        }

        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            if (!StellarPillarSystem.PillarAlive || StellarPillarSystem.PillarDefeated)
                return;

            Player player = spawnInfo.Player;
            float dist = Vector2.Distance(player.Center, StellarPillarSystem.PillarZoneCenter);
            if (dist > 3000f) return;

            pool.Clear();
            pool.Add(ModContent.NPCType<StellarSlime>(), 1f);
        }

        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            if (!StellarPillarSystem.PillarAlive || StellarPillarSystem.PillarDefeated)
                return;

            float dist = Vector2.Distance(player.Center, StellarPillarSystem.PillarZoneCenter);
            if (dist > 3000f) return;

            spawnRate = 20;
            maxSpawns = 15;
        }
    }
    */
}
