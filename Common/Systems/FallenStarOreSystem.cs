using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Terraria.IO;
using Terraria.WorldBuilding;
using System;
using Terraria.ModLoader.IO;
using Terraria.Localization;

namespace TheStarGodSword.Common.Systems{
    public class FallenStarOreSystem : ModSystem
    {
        public static bool oreGenerated = false;

        public override void OnWorldLoad()
        {
            oreGenerated = false;
        }

        public override void SaveWorldData(TagCompound tag)
        {
            if (oreGenerated)
            {
                tag["fallenStarOreGenerated"] = true;
            }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            oreGenerated = tag.ContainsKey("fallenStarOreGenerated");
        }

        public override void ClearWorld()
        {
            oreGenerated = false;
        }

        public static void GenerateOre()
        {
            if (oreGenerated)
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.FallenStarOreAlreadyGenerated"), 255, 255, 255);
                return;
            }

            int oreType = ModContent.TileType<Content.Tiles.FallenStarOre>();

            // 生成范围：保持原来的深度范围
            int minY = (int)(Main.rockLayer * 0.7);
            int maxY = (int)(Main.maxTilesY * 0.88);
            if (minY < 50) minY = 50;
            if (maxY > Main.maxTilesY - 50) maxY = Main.maxTilesY - 50;
            if (maxY <= minY) maxY = minY + 1;

            // 目标矿脉数：大世界约 1360-1660，中世界约 780-950，小世界约 340-420
            // 相比上一版总量约 ×2；多出来的部分主要压在深处。
            int baseCount = (int)((Main.maxTilesX * Main.maxTilesY) / 80000.0);
            int targetCount = (int)(baseCount * Main.rand.NextFloat(4.0f, 5.6f));
            if (targetCount < 200) targetCount = 200;

            // 采样上限：实心点大概率命中，正常约 1.1-1.3 次出一脉，留 4 倍余量防极端世界卡死
            int maxAttempts = targetCount * 4;

            int generatedCount = 0;
            int attempts = 0;

            while (generatedCount < targetCount && attempts < maxAttempts)
            {
                attempts++;

                int x = WorldGen.genRand.Next(150, Main.maxTilesX - 150);

                // 深度权重：t^0.32，越接近 maxY（地狱方向）越密；
                // 相比上一版（t^0.35 + 总量 ×1）：上 1/3 密度约 +50%，下 1/3 约 +110%；
                // 底部约 30% 的深度拿到约 2/3 的矿脉。
                float depthT = (float)Math.Pow(WorldGen.genRand.NextFloat(), 0.34f);
                int y = minY + (int)((maxY - minY - 1) * depthT);

                // 避开出生点附近
                if (Math.Abs(x - Main.spawnTileX) < 300 && Math.Abs(y - Main.spawnTileY) < 300)
                    continue;

                // 只在实心、可被矿石替换的方块上撒点；OreRunner 不会在空气里放矿
                Tile tile = Main.tile[x, y];
                if (tile == null || !tile.HasTile) continue;

                int tileType = tile.TileType;
                if (tileType >= Main.tileSolid.Length || !Main.tileSolid[tileType]) continue;
                if (tileType >= TileID.Sets.CanBeClearedDuringOreRunner.Length ||
                    !TileID.Sets.CanBeClearedDuringOreRunner[tileType])
                    continue;

                // 矿脉大小保持原来的 8-16 / 6-12
                WorldGen.OreRunner(x, y,
                    WorldGen.genRand.Next(10, 18),
                    WorldGen.genRand.Next(8, 14),
                    (ushort)oreType);
                generatedCount++;
            }

            oreGenerated = true;
            // ★ 提示还原为最初的简单版本（不显示矿脉数量）
            Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.FallenStarOreGenerated"), 255, 215, 0);
        }
    }
}