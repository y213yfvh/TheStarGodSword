using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 刀光效果的专用试验射弹 —— 只有视觉，不造成任何伤害。
    ///
    /// 时间轴（20 帧 = 1/3 秒，60 tick/s）：
    ///    0..3   起手 4 帧：极淡，刀停在起手位（只为了让"从哪砍出去"有交代）
    ///    4..9   挥砍 6 帧：前缘从 -半张角 扫到 +半张角，最亮
    ///   10..11  命中 2 帧：满弧 + 全屏闪 + 震屏 + 粒子 + 刀尖星芒（只在第 11 帧触发一次）
    ///   12..19  收势 8 帧：尾巴往前收、噪声蚀掉、亮度衰减
    ///
    /// 所有可调参数都在下面的常量区，改完 Build + Reload 就能看效果，
    /// 不影响正式武器（HiddenEnergyBladeSlash 仍是原来的贴图版本）。
    /// </summary>
    // 暂时停用，理由同 TestSlashBlade。
    [Autoload(false)]
    public class TestSlashProjectile : ModProjectile
    {
        // =====================================================================
        //  调参区（常改的就这几个）
        // =====================================================================

        /// <summary>
        /// 刀尖轨迹半径（像素）。玩家身高约 42px，所以 88 ≈ 2.1 个身高。
        /// 调大：弧更长、更像大范围横扫（>110 开始像 AOE，历史上 408px 弧长就毁在这）。
        /// 调小：贴着身体的小刀花，<60 会看不清弧线，只剩一团光。
        /// </summary>
        private const float ArcRadius = 88f;

        /// <summary>
        /// 中段半厚（像素）。整条带宽 ≈ 2×7 = 14px，两端会收到 0。
        /// 调大：刀身更"实"更有重量，但 >10 会糊成一片光斑。
        /// 调小：变成一根细线（v5 白面条的反面）。
        /// 约束：别超过 0.30 × ArcRadius（约 26）。
        /// </summary>
        private const float ArcThickness = 7f;

        /// <summary>
        /// 总扫掠角（弧度）。2.40 ≈ 137°，是一刀能砍完、又不至于绕背的角度。
        /// 调大：更"大回环"，>3.4（195°）会开始像旋风斩/AOE。
        /// 调小：更像刺击，<1.6（92°）弧线不明显。
        /// </summary>
        private const float ArcSweep = 2.40f;

        /// <summary>
        /// 内缘破碎强度 0..1（只啃内缘，外缘永远是干净的 1.2px 抗锯齿）。
        /// 调大：内缘像被烧蚀/撕开，0.9 已经很明显。
        /// 调小：内缘变成光滑曲线，0 就是"两片一样的边"，看起来像塑料。
        /// </summary>
        private const float ArcNoise = 0.90f;

        /// <summary>
        /// 命中层触发点（占 Lifetime 的比例）。0.55 → 第 11 帧，正好落在命中窗口里。
        /// 调大：爆发更晚（更靠收势）；调小：刀还没扫完就先炸了。
        /// </summary>
        private const float HitAtProgress = 0.55f;

        /// <summary>
        /// 全屏闪的初始强度。0.32 是"眼睛能感到一下、但不瞎"的值；
        /// 预算上限 0.50，超过就是闪光弹。衰减固定 2 帧。
        /// </summary>
        private const float FlashAlpha = 0.32f;

        /// <summary>
        /// 震屏强度（PunchCameraModifier 的位移，像素）。0.25 trauma ≈ 4.5px 峰值。
        /// 调大：更"重"，但 >8 会晕；调小：<2 基本感觉不到。
        /// </summary>
        private const float ShakeStrength = 4.5f;

        /// <summary>存活帧数。20 = 1/3 秒，节奏刚好（12 太赶、30 拖沓）。</summary>
        private const int Lifetime = 20;

        // =====================================================================
        //  时间轴（一般不用改）
        // =====================================================================
        private const int WindupFrames = 4;                 // 0..3
        private const int SwingFrames = 6;                  // 4..9
        private const int ImpactFrames = 2;                 // 10..11
        private const int RecoveryFrames = Lifetime - WindupFrames - SwingFrames - ImpactFrames;  // 8

        /// <summary>命中层只在第 11 帧放一次（1.0 × 0.55 取整）。</summary>
        private const int HitFrame = (int)(Lifetime * HitAtProgress);

        private Vector2 _pivot;
        private float _aim;
        private int _elapsed;
        private bool _hitFired;

        /// <summary>某一帧的弧带状态。全部是相对瞄准角的角度（弧度）。</summary>
        private struct ArcState
        {
            public float Head;
            public float Tail;
            public float Alpha;
            public float Noise;
            public float Ghost;
            public float Dissolve;
            public float Star;
        }

        public override void SetDefaults()
        {
            Projectile.width = 32;
            Projectile.height = 32;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.scale = 1f;
        }

        /// <summary>零伤害：连碰撞都免了，保证这个试验射弹永远不会打到东西。</summary>
        public override bool? CanDamage() => false;

        public override void AI()
        {
            _elapsed = Lifetime - Projectile.timeLeft;
            _aim = Projectile.ai[0];
            Projectile.rotation = _aim;

            Player owner = Main.player[Projectile.owner];
            if (owner.active && !owner.dead)
                _pivot = owner.Center + _aim.ToRotationVector2() * 18f;

            // 不参与碰撞
            Projectile.friendly = false;

            // ---- 命中层：只在第 11 帧触发一次 ----
            if (!_hitFired && _elapsed >= HitFrame)
            {
                _hitFired = true;
                FireImpact();
            }

            // 刀光自己发一点暖光，让周围的地面和墙一起亮（打击感的一半来自环境反应）
            ArcState s = Evaluate(_elapsed);
            Lighting.AddLight(_pivot, 0.95f * s.Alpha, 0.78f * s.Alpha, 0.42f * s.Alpha);
        }

        /// <summary>
        /// 命中瞬间：全屏闪 1 次 + 震屏 + 12 颗粒子 + 刀尖十字星芒。
        /// 试验射弹是零伤害的，所以这里只按"进度"触发，不依赖 OnHitNPC。
        /// </summary>
        private void FireImpact()
        {
            ArcState s = Evaluate(_elapsed);
            float tipAngle = _aim + s.Head;
            Vector2 tip = _pivot + tipAngle.ToRotationVector2() * ArcRadius;

            // 1) 全屏闪：2 帧衰减到 0，暖白
            VfxScreenFlash.Start(new Color(255, 240, 205), FlashAlpha, ImpactFrames);

            // 2) 震屏：方向取刀尖甩出去的方向。同 key 同帧只放一发（见 ScreenShake 注释）
            ScreenShake.Add("TestSlash", tip, tipAngle.ToRotationVector2(),
                ShakeStrength, 12f, 10);

            // 3) 粒子：三档配方（大而慢的暗底 / 中速主体 / 小而快的白芯），共 12 颗
            VfxKit.Burst(tip, new Color(255, 214, 120), 1);

            // 4) 刀尖十字星芒由 PreDraw 在命中窗口里额外叠一张，见 DrawImpactStar
        }

        /// <summary>时间轴求值。所有数字都是"相对瞄准角"的角度，所以左右挥完全对称。</summary>
        private static ArcState Evaluate(int e)
        {
            float H = ArcSweep * 0.5f;
            ArcState s = default;

            if (e < WindupFrames)
            {
                // 起手：刀停在起手位，只留一道极淡的预兆
                float u = e / (float)(WindupFrames - 1);
                s.Head = -H * 1.02f + H * 0.10f * u;
                s.Tail = s.Head - (0.34f + 0.26f * u);
                s.Alpha = 0.05f + 0.13f * u;
                s.Noise = 0.55f;
                s.Ghost = 0.35f;
                s.Dissolve = 0f;
                s.Star = 0.22f;
                return s;
            }

            if (e < WindupFrames + SwingFrames)
            {
                // 挥砍：smoothstep 让前缘"慢起 → 中段最快 → 收住"
                float u = (e - WindupFrames + 1) / (float)SwingFrames;
                float p = u * u * (3f - 2f * u);
                s.Head = -H + 2f * H * p;
                float len = 0.35f + (2f * H - 0.35f) * u;     // 拖尾从 0.35rad 长到整条弧
                s.Tail = s.Head - len;
                s.Alpha = 0.62f + 0.38f * u;
                s.Noise = 0.85f;
                s.Ghost = 1f;
                s.Dissolve = 0f;
                s.Star = 0.55f + 0.35f * u;
                return s;
            }

            if (e < WindupFrames + SwingFrames + ImpactFrames)
            {
                // 命中：满弧 + 星芒拉满（真正"炸"的是 FireImpact 那一帧）
                s.Head = H;
                s.Tail = -H;
                s.Alpha = 1f;
                s.Noise = 0.90f;
                s.Ghost = 1f;
                s.Dissolve = 0f;
                s.Star = 1f;
                return s;
            }

            // 收势：尾巴往前收 + 噪声蚀掉 + 亮度衰减（三件事一起做才像"散掉"而不是"关灯"）
            {
                // 夹一下：timeLeft 归零那一帧 e 可能等于 Lifetime，MathF.Pow(负数, 1.25) 会算出 NaN，
                // 而 NaN 进了 uniform 会让整张全屏 quad 变成垃圾像素。
                float u = MathHelper.Clamp(
                    (e - WindupFrames - SwingFrames - ImpactFrames) / (float)Math.Max(RecoveryFrames - 1, 1),
                    0f, 1f);
                s.Head = H * 1.02f;
                s.Tail = Math.Min(-H + 2f * H * 1.06f * u, s.Head - 0.06f);
                s.Alpha = 0.92f * MathF.Pow(1f - u, 1.25f);
                s.Noise = 1f;
                s.Ghost = 1f - u;
                s.Dissolve = 0.95f * MathF.Pow(u, 1.6f);
                s.Star = 0.9f * (1f - u);
                return s;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (SlashShader.Effect == null)
                return false;

            ArcState s = Evaluate(_elapsed);

            SlashShader.DrawArc(
                worldPivot: _pivot,
                aim: _aim,
                headA: s.Head,
                tailA: s.Tail,
                radius: ArcRadius,
                thickness: ArcThickness,
                alpha: s.Alpha,
                noise: s.Noise,
                ghost: s.Ghost,
                dissolve: s.Dissolve,
                star: s.Star);

            DrawImpactStar(s);

            return false;
        }

        /// <summary>
        /// 命中窗口（第 10、11 帧）额外叠一颗大的十字星芒 —— shader 里那颗是"跟着刀尖走"的小星，
        /// 这颗是"炸开"的：尺寸 32 → 44px、亮度 0.90 → 0.30，两帧内收掉。
        /// </summary>
        private void DrawImpactStar(ArcState s)
        {
            int start = WindupFrames + SwingFrames;                  // 命中窗口的第 1 帧
            if (_elapsed < start || _elapsed >= start + ImpactFrames)
                return;

            float t = (_elapsed - start) / (float)Math.Max(ImpactFrames - 1, 1);   // 0 → 1
            float a = MathHelper.Lerp(0.90f, 0.30f, t);
            float size = MathHelper.Lerp(32f, 44f, t);

            Vector2 tip = _pivot + (_aim + s.Head).ToRotationVector2() * ArcRadius;

            VfxBatch.BeginAdditive();
            VfxKit.Star(tip, _aim + s.Head, size, new Color(255, 244, 214) * a);
            VfxBatch.End();
        }
    }
}
