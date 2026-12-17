using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Tiles
{
    /// <summary>
    /// 星辉巨石方块 —— 可放置的 2×2 巨石陷阱（同原版巨石）。
    /// 下方失去支撑或自身被挖掘时，会变成弹性星辉巨石射弹（带朝向玩家的初速度）。
    /// </summary>
    public class StellarBoulderTile : ModTile
    {
        // 放置后生成的巨石射弹基础伤害（原版巨石为 70）
        private const int BoulderDamage = 100;
        // 生成时朝向玩家的斜抛初速度
        private const float LaunchSpeed = 8f;
        private const float LaunchLift = 6f;

        // 防止 KillTile hook 与 TileFrame 支撑检测之间递归
        private static bool _converting;

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = true;
            Main.tileFrameImportant[Type] = true; // 保证邻居变化时触发 TileFrame（支撑检测）
            TileID.Sets.Boulders[Type] = true;    // 让系统把它当作巨石（智能光标、危险方块等）
            TileID.Sets.DoesntPlaceWithTileReplacement[Type] = true; // 不允许被物块替换

            // 2×2 多格方块（贴图 32×32，切成 4 个 16×16 帧）
            TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
            TileObjectData.addTile(Type);

            DustType = DustID.GoldFlame;
            HitSound = SoundID.Tink;
            AddMapEntry(new Color(255, 200, 50), CreateMapEntryName());
        }

        // 巨石被挖/失去支撑时会变成射弹，因此不掉落物品
        public override bool CanDrop(int i, int j) => false;

        /// <summary>支撑检测：2×2 底部两格的正下方都必须是实心方块</summary>
        private static bool IsSupported(int x, int y)
        {
            for (int dx = 0; dx < 2; dx++)
            {
                Tile below = Main.tile[x + dx, y + 2];
                if (below == null || !below.HasTile || below.IsActuated)
                    return false;
                if (!Main.tileSolid[below.TileType])
                    return false;
            }
            return true;
        }

        public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak)
        {
            // 只处理 2×2 的左上角，避免重复触发。
            // Style2x2 每帧步长 18（16 宽 + 2 间距），左上角格的 frameX/frameY 均能被 36 整除。
            Tile tile = Main.tile[i, j];
            if (tile == null || !tile.HasTile || tile.TileFrameX % 36 != 0 || tile.TileFrameY % 36 != 0)
                return true;

            // 邻居方块变化（如下方被挖掉）时会触发本方法
            if (!IsSupported(i, j))
                BecomeBoulder(i, j);
            return true;
        }

        /// <summary>被挖掘：整个 2×2 变成射弹（i、j 为左上角，由 tModLoader 自动计算）</summary>
        public override void KillMultiTile(int i, int j, int frameX, int frameY)
        {
            BecomeBoulder(i, j);
        }

        /// <summary>把该 2×2 巨石（左上角 x,y）变成星辉巨石射弹并清除剩余格子</summary>
        private static void BecomeBoulder(int x, int y)
        {
            if (WorldGen.gen || WorldGen.noTileActions || _converting)
                return;

            _converting = true;
            try
            {
                // 只有服务器/单机生成实体（客户端靠同步）
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // 2×2 中心
                    Vector2 pos = new Vector2((x + 1.5f) * 16f, (y + 1.5f) * 16f);

                    // 初速度：朝向最近玩家的斜抛（射弹 AI 之后只受重力）
                    Player target = Main.player[Player.FindClosest(pos, 32, 32)];
                    Vector2 vel = Vector2.Zero;
                    if (target != null && target.active && !target.dead)
                    {
                        vel = (target.Center - pos).SafeNormalize(Vector2.UnitX) * LaunchSpeed;
                        vel.Y -= LaunchLift;
                    }

                    int idx = Projectile.NewProjectile(WorldGen.GetItemSource_FromTileBreak(x, y), pos, vel,
                        ModContent.ProjectileType<StellarBoulder>(), BoulderDamage, 6f);
                    if (idx >= 0 && idx < Main.projectile.Length)
                        Main.projectile[idx].ai[0] = 1f; // 已由生成方给定初速度
                }

                // 清除整个 2×2（对已挖掉的格子调用是安全的）
                for (int dx = 0; dx < 2; dx++)
                    for (int dy = 0; dy < 2; dy++)
                        WorldGen.KillTile(x + dx, y + dy, fail: false, effectOnly: false, noItem: true);
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendTileSquare(-1, x, y, 2);
            }
            finally
            {
                _converting = false;
            }
        }
    }
}
