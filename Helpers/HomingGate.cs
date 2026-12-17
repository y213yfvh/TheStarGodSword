using Microsoft.Xna.Framework;

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 追踪解锁闸门：记录射弹的出膛点，飞出指定距离后才允许开始追踪。
    ///
    /// 用法（当射弹里的字段用；struct 不会每次 AI 都分配堆内存）：
    /// <code>
    /// private const float HomingDistance = 240f;
    /// private HomingGate _homingGate;
    ///
    /// bool unlocked = _homingGate.IsUnlocked(Projectile.Center, HomingDistance);
    /// </code>
    ///
    /// 为什么按"距离"而不是"帧数"：射弹初速被改动、飞行中被打断或加减速时，
    /// 按帧算的延迟会变成忽长忽短的直线段；按距离算则永远是一段固定长度。
    /// </summary>
    public struct HomingGate
    {
        private Vector2 _origin;
        private bool _originSet;

        /// <summary>第一次调用记录出膛点，之后返回"是否已飞出 distance 像素"。</summary>
        public bool IsUnlocked(Vector2 center, float distance)
        {
            if (!_originSet)
            {
                _originSet = true;
                _origin = center;
            }

            return Vector2.Distance(center, _origin) >= distance;
        }
    }
}
