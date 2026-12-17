using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Common.GlobalProjectiles
{
    /// <summary>
    /// 抵消原版箭矢重力：PreAI 保存 velocity.Y → AI 后恢复
    /// 不依赖任何固定重力值，适配所有箭矢类型
    /// </summary>
    public class StellarBowGlobalProjectile : GlobalProjectile
    {
        public static HashSet<int> NoGravityArrows = new HashSet<int>();
        private static Dictionary<int, float> _savedVelY = new Dictionary<int, float>();

        /// <summary>世界切换时清空，避免上一世界残留的射弹索引误伤新世界的射弹。</summary>
        internal static void Clear()
        {
            NoGravityArrows.Clear();
            _savedVelY.Clear();
        }

        public override void OnKill(Projectile projectile, int timeLeft)
        {
            NoGravityArrows.Remove(projectile.whoAmI);
            _savedVelY.Remove(projectile.whoAmI);
        }

        public override bool PreAI(Projectile projectile)
        {
            if (NoGravityArrows.Contains(projectile.whoAmI))
                _savedVelY[projectile.whoAmI] = projectile.velocity.Y;
            return true;
        }

        public override void AI(Projectile projectile)
        {
            if (!NoGravityArrows.Contains(projectile.whoAmI))
                return;

            // 恢复 AI 前的 Y 速度，彻底取消原版 AI 施加的所有重力
            if (_savedVelY.TryGetValue(projectile.whoAmI, out float saved))
            {
                projectile.velocity.Y = saved;
            }

            if (!projectile.active)
            {
                NoGravityArrows.Remove(projectile.whoAmI);
                _savedVelY.Remove(projectile.whoAmI);
            }
        }
    }
}