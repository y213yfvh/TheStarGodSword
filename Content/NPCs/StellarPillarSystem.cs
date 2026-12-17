using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Localization;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using TheStarGodSword.Content.Tiles;

namespace TheStarGodSword.Content.NPCs
{
    /* TODO: 星辉柱重做，暂时禁用
    public class StellarPillarSystem : ModSystem
    {
        public static bool PillarAlive { get; private set; }
        public static bool PillarDefeated { get; private set; }
        public static bool PillarDefeatedEver { get; private set; }
        public static int PillarEnemiesKilled;
        public static int PillarNPCIndex = -1;
        public static Vector2 PillarZoneCenter;
        private static bool _needBarrierCleanup;

        public override void OnWorldLoad()
        {
            PillarAlive = false;
            PillarDefeated = false;
            PillarDefeatedEver = false;
            PillarEnemiesKilled = 0;
            PillarNPCIndex = -1;
            PillarZoneCenter = Vector2.Zero;

            // 标记需要清理残留屏障（延迟到 PostUpdateWorld 第一次执行）
            _needBarrierCleanup = true;
        }

        public override void ClearWorld()
        {
            PillarAlive = false;
            PillarDefeated = false;
            PillarDefeatedEver = false;
            PillarEnemiesKilled = 0;
            PillarNPCIndex = -1;
            PillarZoneCenter = Vector2.Zero;
        }

        public override void PostUpdateWorld()
        {
            if (_needBarrierCleanup)
            {
                _needBarrierCleanup = false;
                CleanOrphanBarriers();
            }
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (PillarAlive)
            {
                tag["stellarPillarAlive"] = true;
                tag["stellarPillarCenterX"] = PillarZoneCenter.X;
                tag["stellarPillarCenterY"] = PillarZoneCenter.Y;
                tag["stellarPillarKills"] = PillarEnemiesKilled;
            }
            if (PillarDefeatedEver)
                tag["stellarPillarDefeatedEver"] = true;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            PillarAlive = tag.ContainsKey("stellarPillarAlive");
            if (PillarAlive)
            {
                float x = tag.GetFloat("stellarPillarCenterX");
                float y = tag.GetFloat("stellarPillarCenterY");
                PillarZoneCenter = new Vector2(x, y);
                PillarEnemiesKilled = tag.GetInt("stellarPillarKills");
            }
            PillarDefeatedEver = tag.ContainsKey("stellarPillarDefeatedEver");
        }

        public override void NetSend(BinaryWriter writer)
        {
            writer.Write(PillarAlive);
            writer.Write(PillarDefeatedEver);
            writer.Write(PillarEnemiesKilled);
            writer.Write(PillarZoneCenter.X);
            writer.Write(PillarZoneCenter.Y);
        }

        public override void NetReceive(BinaryReader reader)
        {
            PillarAlive = reader.ReadBoolean();
            PillarDefeatedEver = reader.ReadBoolean();
            PillarEnemiesKilled = reader.ReadInt32();
            float x = reader.ReadSingle();
            float y = reader.ReadSingle();
            PillarZoneCenter = new Vector2(x, y);
        }

        /// <summary>
        /// 尝试生成星辉柱。由 StellarCore.OnKill 调用。
        /// 生成位置：与地牢不同侧的海边沙滩。
        /// 地图内已有星辉柱存活时不重复生成。
        /// </summary>
        public static void TrySpawnPillar()
        {
            return;
            // TODO: 半成品，暂时禁用生成
            if (PillarAlive)
                return;

            // ★ 扫描全图，确保没有已有的星辉柱（防止多只星核同时击杀等边缘情况）
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && Main.npc[i].type == ModContent.NPCType<StellarPillar>())
                {
                    PillarAlive = true;
                    PillarNPCIndex = i;
                    PillarZoneCenter = Main.npc[i].Center;
                    return;
                }
            }

            // 确定地牢所在侧
            int dungeonSide = Main.dungeonX < Main.maxTilesX / 2 ? -1 : 1;
            // 相反侧
            int targetSide = -dungeonSide;

            // 找到目标侧的海边（沙滩位置，向内偏移避免生成在海里）
            int beachX;
            if (targetSide < 0)
                beachX = 400; // 左侧内陆沙滩
            else
                beachX = Main.maxTilesX - 400; // 右侧内陆沙滩

            // 找到沙滩的地面高度
            int groundY = FindBeachGround(beachX);

            // 生成地点
            int spawnX = beachX;
            Vector2 spawnPos = new Vector2(spawnX * 16f, groundY * 16f);

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                int pillarType = ModContent.NPCType<StellarPillar>();
                int npcIndex = NPC.NewNPC(Terraria.Entity.GetSource_NaturalSpawn(), spawnX * 16, (groundY - 10) * 16, pillarType);

                if (npcIndex >= 0 && npcIndex < Main.maxNPCs)
                {
                    NPC pillar = Main.npc[npcIndex];
                    pillar.ai[0] = spawnPos.X;
                    pillar.ai[1] = spawnPos.Y;
                    pillar.Center = spawnPos;
                    PillarNPCIndex = npcIndex;
                    PillarAlive = true;
                    PillarDefeated = false;
                    PillarEnemiesKilled = 0;
                    PillarZoneCenter = spawnPos;

                    if (Main.netMode == NetmodeID.Server)
                        NetMessage.SendData(MessageID.WorldData);

                    if (Main.netMode != NetmodeID.Server)
                        Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarSpawned"), 255, 200, 50);
                }
            }
        }

        /// <summary>寻找海边沙滩地面高度（陆地表面，非海底非地底）</summary>
        private static int FindBeachGround(int startX)
        {
            // 沙滩在地表顶层，从世界顶部向下扫描
            for (int y = 10; y < Main.maxTilesY - 50; y++)
            {
                for (int checkX = startX - 200; checkX <= startX + 200; checkX++)
                {
                    if (checkX < 30 || checkX >= Main.maxTilesX - 30) continue;
                    Tile tile = Main.tile[checkX, y];
                    if (tile == null || !tile.HasTile || !Main.tileSolid[tile.TileType] || tile.IsActuated)
                        continue;

                    // 检查是否是沙子类方块（沙滩特征）
                    bool isSand = tile.TileType == TileID.Sand || tile.TileType == TileID.Ebonsand ||
                                  tile.TileType == TileID.Crimsand || tile.TileType == TileID.Pearlsand ||
                                  tile.TileType == TileID.HardenedSand;

                    // 确保上方有足够空间（12格空），且不在水中
                    bool spaceClear = true;
                    bool isUnderwater = false;
                    for (int above = 1; above <= 15; above++)
                    {
                        if (y - above < 0) { spaceClear = false; break; }
                        Tile aboveTile = Main.tile[checkX, y - above];
                        if (aboveTile != null && aboveTile.LiquidAmount > 100)
                        {
                            isUnderwater = true;
                            break;
                        }
                        if (aboveTile != null && aboveTile.HasTile && Main.tileSolid[aboveTile.TileType])
                        {
                            spaceClear = false;
                            break;
                        }
                    }

                    // 优先沙子地面，其次普通地面，都不在水下
                    if (!isUnderwater && spaceClear)
                    {
                        if (isSand) return y; // 找到沙滩，直接返回
                        // 非沙子但条件满足，继续找更好的
                    }
                }
            }

            // 回退：在世界表层生成
            return (int)(Main.worldSurface * 0.4f);
        }

        public override void PostUpdateNPCs()
        {
            // 检测星辉柱存活状态
            if (PillarAlive)
            {
                if (PillarNPCIndex >= 0 && PillarNPCIndex < Main.maxNPCs)
                {
                    NPC pillar = Main.npc[PillarNPCIndex];
                    if (!pillar.active || pillar.type != ModContent.NPCType<StellarPillar>())
                    {
                        // 柱子已死亡
                        if (!PillarDefeated)
                        {
                            PillarDefeated = true;
                            PillarDefeatedEver = true;
                        }
                        PillarAlive = false;
                        PillarNPCIndex = -1;
                        PillarEnemiesKilled = 0;
                    }
                    else
                    {
                        PillarZoneCenter = pillar.Center;
                    }
                }
                else
                {
                    // 重新扫描寻找柱子
                    PillarNPCIndex = FindPillar();
                    if (PillarNPCIndex < 0)
                    {
                        // ★ 如果柱子状态显示存活但找不到NPC，尝试在保存的位置重新生成
                        if (PillarZoneCenter != Vector2.Zero && !PillarDefeated)
                        {
                            RespawnPillarAt(PillarZoneCenter);
                        }
                        else
                        {
                            PillarAlive = false;
                            PillarEnemiesKilled = 0;
                        }
                    }
                }
            }
            else if (!PillarDefeated)
            {
                int idx = FindPillar();
                if (idx >= 0)
                {
                    PillarAlive = true;
                    PillarNPCIndex = idx;
                    PillarZoneCenter = Main.npc[idx].Center;
                }
            }
        }

        /// <summary>在已保存位置重新生成星辉柱NPC（退出重进后恢复用）</summary>
        private static void RespawnPillarAt(Vector2 pos)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int pillarType = ModContent.NPCType<StellarPillar>();
            int npcIndex = NPC.NewNPC(Terraria.Entity.GetSource_NaturalSpawn(), (int)pos.X, (int)pos.Y, pillarType);

            if (npcIndex >= 0 && npcIndex < Main.maxNPCs)
            {
                NPC pillar = Main.npc[npcIndex];
                pillar.ai[0] = pos.X;
                pillar.ai[1] = pos.Y;
                pillar.Center = pos;
                PillarNPCIndex = npcIndex;
                // 保留原有击杀计数
            }
        }

        private int FindPillar()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && Main.npc[i].type == ModContent.NPCType<StellarPillar>())
                    return i;
            }
            return -1;
        }

        /// <summary>清理世界加载时残留的场地屏障方块</summary>
        private static void CleanOrphanBarriers()
        {
            int barrierType = ModContent.TileType<ArenaBarrier>();
            for (int x = 10; x < Main.maxTilesX - 10; x++)
            {
                for (int y = 10; y < Main.maxTilesY - 10; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (tile != null && tile.HasTile && tile.TileType == barrierType)
                    {
                        tile.ClearEverything();
                        WorldGen.SquareTileFrame(x, y);
                    }
                }
            }
        }
    }
    */
}
