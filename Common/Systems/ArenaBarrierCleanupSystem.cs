using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Content.Tiles;

namespace TheStarGodSword.Common.Systems
{
    /// <summary>
    /// 星星人场地屏障的世界级清理。
    /// 屏障原先由 StellarPillarSystem 负责清理；星辉柱系统被注释后，清理也跟着失效。
    /// 这里只负责清理 ArenaBarrier，不解禁星辉柱系统。
    /// </summary>
    public class ArenaBarrierCleanupSystem : ModSystem
    {
        private bool _needCleanup;

        public override void OnWorldLoad()
        {
            // 和原来的 StellarPillarSystem 一样延迟到 PostUpdateWorld 再扫，
            // 确保世界图格已经完全加载。
            _needCleanup = true;
        }

        public override void ClearWorld()
        {
            _needCleanup = false;
        }

        public override void PostUpdateWorld()
        {
            if (!_needCleanup)
                return;

            _needCleanup = false;
            int removed = CleanOrphanBarriers();
            if (removed > 0)
                Mod.Logger.Info($"ArenaBarrier cleanup: removed {removed} orphan barrier tiles.");
        }

        private static int CleanOrphanBarriers()
        {
            int barrierType = ModContent.TileType<ArenaBarrier>();
            int removed = 0;

            // 只有异常退出（崩溃/直接退世界）才会留下屏障；正常击杀/脱战会走
            // StellarBeing.DestroyArena()。这里做一次全图兜底清理。
            for (int x = 10; x < Main.maxTilesX - 10; x++)
            {
                for (int y = 10; y < Main.maxTilesY - 10; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (tile != null && tile.HasTile && tile.TileType == barrierType)
                    {
                        tile.ClearEverything();
                        WorldGen.SquareTileFrame(x, y);
                        removed++;
                    }
                }
            }

            return removed;
        }
    }
}
