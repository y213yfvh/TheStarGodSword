using Terraria.ModLoader;
using TheStarGodSword.Common.GlobalProjectiles;
using TheStarGodSword.Content.NPCs;

namespace TheStarGodSword.Common.Systems
{
    /// <summary>
    /// 世界切换时清理跨世界静态状态：
    /// 1) StellarBeing 的 _savedTiles 不能拿旧世界坐标去还原新世界图格；
    /// 2) 无重力箭表的射弹索引不能带到新世界。
    /// </summary>
    public class WorldStateResetSystem : ModSystem
    {
        public override void OnWorldLoad()
        {
            StellarBeing.ClearSavedTiles();
            StellarBowGlobalProjectile.Clear();
        }

        public override void ClearWorld()
        {
            StellarBeing.ClearSavedTiles();
            StellarBowGlobalProjectile.Clear();
        }
    }
}
