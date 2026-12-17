using Microsoft.Xna.Framework;
using Terraria;

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 自定义挥砍样式辅助。生成一个锁在玩家手上的投射物，AI 中调用对应方法获取旋转。
    ///
    /// <example>
    /// 投射物中使用（AI + PreDraw）：
    /// <code>
    /// // 字段
    /// private int _timer;
    /// private const int Duration = 24;                               // 24帧=0.4秒
    /// private Vector2 _grip = new Vector2(-28, 36);                  // 剑柄在贴图左下角（可调）
    ///
    /// // SetDefaults
    /// Projectile.friendly = true;
    /// Projectile.width = 120;  Projectile.height = 120;              // 大方框覆盖扇形
    ///
    /// // AI
    /// public override void AI() {
    ///     Player p = Main.player[Projectile.owner];
    ///     p.heldProj = Projectile.whoAmI;                             // 决定手持射弹插在玩家图层的哪一格（不会隐藏手持物品！隐藏要用 Item.noUseGraphic = true）
    ///
    ///     float rawRot = SwingHelper.CircularSwing(_timer, Duration, -45f);
    ///     Projectile.rotation = rawRot * p.direction;                 // 翻转适配朝向
    ///     Projectile.Center = SwingHelper.GetHandPos(p, Projectile.rotation, _grip);
    ///
    ///     _timer++;
    ///     if (_timer >= Duration) Projectile.Kill();
    /// }
    ///
    /// // PreDraw（配合 TrailRibbon 画刀光缎带）
    /// _trail.Draw();
    /// // 画剑贴图
    /// Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null,
    ///     Color.White, Projectile.rotation, tex.Size()/2, 1f, SpriteEffects.None, 0);
    /// </code>
    ///
    /// 三种样式调用：
    ///   CircularSwing(timer, duration, -45f)   // 圆形 360°，起始偏后45°
    ///   ReverseUpSwing(timer, duration)        // 反向：下方→上方
    ///   ForwardDownSwing(timer, duration)      // 正向：上方→下方，比原版利落
    /// </example>
    /// </summary>
    public static class SwingHelper
    {
        // ─────────── 手部位置 ───────────

        /// <summary>
        /// 根据玩家朝向、挥砍角度、剑柄偏移，计算手持剑的中心点。
        /// </summary>
        /// <param name="gripOffset">剑柄在贴图上的偏移（从贴图中心算，正Y=向下）。如剑柄在左下角则X为负、Y为正。</param>
        public static Vector2 GetHandPos(Player player, float swingRotation, Vector2 gripOffset)
        {
            // 剑中心 = 手臂位置 - 旋转后的剑柄偏移（让剑柄贴合手臂）
            return GetArmPos(player) - gripOffset.RotatedBy(swingRotation);
        }

        /// <summary>获取手臂大致位置（用于不画手的情况，如圆形挥砍）</summary>
        public static Vector2 GetArmPos(Player player)
        {
            return player.MountedCenter + new Vector2(player.direction * 10f, -6f);
        }

        // ─────────── 挥砍样式 ───────────

        /// <summary>
        /// 圆形挥砍：从头顶偏后 45° 起，360° 转一圈。
        /// </summary>
        /// <param name="timer">当前帧（0 起始）</param>
        /// <param name="duration">总帧数</param>
        /// <param name="startOffsetDeg">起始角度偏移：-45=头顶偏后</param>
        /// <returns>弧度，可直接设给 Projectile.rotation</returns>
        public static float CircularSwing(int timer, int duration, float startOffsetDeg = -45f)
        {
            float t = (float)timer / duration;
            float startAngle = MathHelper.ToRadians(startOffsetDeg);
            float totalAngle = MathHelper.TwoPi;
            return startAngle + totalAngle * EaseInOut(t);
        }

        /// <summary>
        /// 反向挥砍：前下方 → 后上方，干脆利落。
        /// </summary>
        public static float ReverseUpSwing(int timer, int duration)
            => LinearSwing(timer, duration, 84f, -108f);    // 前下方 → 后上方

        /// <summary>
        /// 正向挥砍：后上方 → 前下方，凌空劈下，比原版利落。
        /// </summary>
        public static float ForwardDownSwing(int timer, int duration)
            => LinearSwing(timer, duration, -108f, 84f);    // 后上方（举过头顶后方）→ 前下方

        /// <summary>直线挥砍：起始角 → 结束角，缓出插值（快起慢停）</summary>
        private static float LinearSwing(int timer, int duration, float startDeg, float endDeg)
        {
            float t = (float)timer / duration;
            return MathHelper.Lerp(MathHelper.ToRadians(startDeg), MathHelper.ToRadians(endDeg), EaseOutQuad(t));
        }

        // ─────────── 缓动函数 ───────────

        /// <summary>缓入缓出（更流畅的挥砍手感）</summary>
        private static float EaseInOut(float t)
        {
            return t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
        }

        /// <summary>缓出（快起慢停，适合向下劈砍）</summary>
        private static float EaseOutQuad(float t)
        {
            return t * (2f - t);
        }

        /// <summary>
        /// 应用玩家朝向：将弧度翻转为玩家面朝方向。
        /// 使用时：rotation = SwingHelper.WithPlayerDir(rawRadians, player);
        /// </summary>
        public static float WithPlayerDir(float radians, Player player)
        {
            return radians * player.direction;
        }
    }
}
