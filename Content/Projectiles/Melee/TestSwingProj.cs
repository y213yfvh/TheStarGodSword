using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class TestSwingProj : ModProjectile
    {
        private int _timer;
        private int _swingType;
        private int _spawnedStarCount;        // 圆砍已发射射弹数
        private bool _firedSingleStar;        // 前两刀只发一次射弹
        private int _effectiveDuration;        // 受攻速影响的挥砍帧数
        private float _weaponScale = 1f;       // 武器大小倍率
        private bool _trailRelativeToPlayer = true; // 尾迹相对玩家静止
        private const int BaseDuration = 24;
        private const int FadeFrames = 30;

        private TrailRibbon _trailSolid;
        private TrailRibbon _trailGradient;
        private TrailRibbon _trailRainbow;

        private TrailRibbon CurrentTrail => _swingType == 0 ? _trailSolid
                                         : _swingType == 1 ? _trailGradient
                                         : _trailRainbow;

        // 60×60贴图：剑柄(-28,28)，剑尖(28,-28)，原点(30,30)
        private static readonly Vector2 GripOffset = new Vector2(-28, 28);
        private static readonly Vector2 TipOffset  = new Vector2(28, -28);

        private Texture2D _swordTex;
        private int _playerDir;
        private Vector2 _lastTip; // 挥砍结束时的剑尖位置

        public override void SetDefaults()
        {
            Projectile.width = 120;
            Projectile.height = 120;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = BaseDuration + FadeFrames; // 会被 AI 首帧修正
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        public override void AI()
        {
            if (_timer == 0)
            {
                _swingType = (int)Projectile.ai[0] % 3;

                // ── 攻速 & 武器大小 ──
                float atkSpeed = Projectile.ai[1];
                if (atkSpeed < 0.3f) atkSpeed = 1f;
                _effectiveDuration = (int)Math.Max(BaseDuration / atkSpeed, 8);
                Projectile.timeLeft = _effectiveDuration + FadeFrames;
                _weaponScale = Projectile.ai[2];
                if (_weaponScale < 0.3f) _weaponScale = 1f;

                int trailLife = _effectiveDuration + 16;

                _trailSolid = new TrailRibbon(60, 8f * _weaponScale, TrailRibbon.ColorMode.Solid)
                {
                    ColorA = new Color(255, 160, 30),
                    TrailLife = trailLife,
                    Glow = true
                };

                _trailGradient = new TrailRibbon(60, 10f * _weaponScale, TrailRibbon.ColorMode.Gradient)
                {
                    ColorA = new Color(255, 100, 20),
                    ColorB = new Color(255, 255, 60),
                    TrailLife = trailLife,
                    Glow = true
                };

                _trailRainbow = new TrailRibbon(60, 10f * _weaponScale, TrailRibbon.ColorMode.Rainbow)
                {
                    TrailLife = trailLife,
                    Glow = true,
                    RainbowCycles = 1.6f,
                    RainbowShiftSpeed = 0.006f
                };

                // ── 不对称淡出：所有挥砍均为玩家侧淡 ──
                // FadeBias<0 = 内侧（朝玩家）淡，FadeReferencePoint 每帧更新跟随玩家
                Player initPlayer = Main.player[Projectile.owner];
                ApplyFadeToAllTrails(initPlayer.MountedCenter, -0.8f);

                _swordTex = ModContent.Request<Texture2D>(
                    "TheStarGodSword/Content/Items/Weapons/Melee/TestSwingSword").Value;
            }

            Player player = Main.player[Projectile.owner];
            _playerDir = player.direction;
            player.heldProj = Projectile.whoAmI; // 图层高于玩家

            if (_timer < _effectiveDuration)
            {
                float rawRot = _swingType switch
                {
                    0 => SwingHelper.ReverseUpSwing(_timer, _effectiveDuration),
                    1 => SwingHelper.ForwardDownSwing(_timer, _effectiveDuration),
                    _ => SwingHelper.CircularSwing(_timer, _effectiveDuration, -45f)
                };

                float dir = _playerDir;
                float rot = rawRot * dir;
                Vector2 grip = GripOffset * new Vector2(dir, 1f) * _weaponScale;
                Vector2 tip  = TipOffset  * new Vector2(dir, 1f) * _weaponScale;

                Projectile.rotation = rot;

                Vector2 gripWorld = grip.RotatedBy(rot);
                Vector2 armPos = player.MountedCenter + new Vector2(dir * 10f, -6f);
                Projectile.Center = armPos - gripWorld;

                _lastTip = Projectile.Center + tip.RotatedBy(rot);
                // 可选择尾迹相对玩家静止（玩家移动时尾迹跟随，不留在原地）
                CurrentTrail.RecordReference = _trailRelativeToPlayer
                    ? (Vector2?)player.MountedCenter : null;
                // 每帧更新淡出参考点 = 玩家当前位置，保证"玩家侧"始终正确
                CurrentTrail.FadeReferencePoint = player.MountedCenter;
                CurrentTrail.Record(_lastTip);

                // ── 圆砍(type=2)：每转 45° 发射一个彩虹星弹 ──
                if (_swingType == 2 && Projectile.owner == Main.myPlayer)
                {
                    int interval = Math.Max(_effectiveDuration / 8, 1);
                    if (_timer >= interval && _timer <= interval * 7
                        && _timer % interval == 0 && _spawnedStarCount < 8)
                    {
                        float angle = MathHelper.TwoPi * _spawnedStarCount / 8f;
                        SpawnCircularStar(player, angle);
                        _spawnedStarCount++;
                    }
                }

                // ── 下砍/上砍(type=0,1)：挥砍中途向剑尖方向发射一个射弹 ──
                if (_swingType != 2 && !_firedSingleStar
                    && _timer == _effectiveDuration / 2
                    && Projectile.owner == Main.myPlayer)
                {
                    _firedSingleStar = true;
                    Vector2 fireDir = _lastTip - player.MountedCenter;
                    if (fireDir.LengthSquared() > 1f)
                    {
                        fireDir.Normalize();
                        // 上砍(type=0)方向偏上，下调 ~25°
                        if (_swingType == 0)
                            fireDir = fireDir.RotatedBy(-0.45f);
                        SpawnCircularStar(player, fireDir.ToRotation());
                    }
                }
            }
            else
            {
                // ── 渐隐阶段：缎带持续老化，不记录新点 ──
                Projectile.friendly = false;
                CurrentTrail.Age();
            }

            _timer++;
        }

        /// <summary>对三条缎带统一设置不对称淡出参数</summary>
        private void ApplyFadeToAllTrails(Vector2 referencePoint, float bias)
        {
            _trailSolid.FadeBias = bias;
            _trailSolid.FadeReferencePoint = referencePoint;
            _trailGradient.FadeBias = bias;
            _trailGradient.FadeReferencePoint = referencePoint;
            _trailRainbow.FadeBias = bias;
            _trailRainbow.FadeReferencePoint = referencePoint;
        }

        /// <summary>发射一个彩虹星弹（方向、速度、大小受武器加成；圆砍八方向、下/上砍单发）</summary>
        private void SpawnCircularStar(Player player, float angle)
        {
            float speed = 24f * _weaponScale;
            Vector2 vel = Vector2.UnitX.RotatedBy(angle) * speed;
            int starType = ModContent.ProjectileType<CircularStarProj>();
            int dmg = (int)(Projectile.damage * 0.45f);
            Projectile.NewProjectile(
                Projectile.GetSource_FromThis(),
                player.MountedCenter,
                vel,
                starType,
                dmg,
                Projectile.knockBack * 0.5f,
                Projectile.owner,
                ai0: _weaponScale);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            CurrentTrail?.Draw();
            return false;
        }

        public override void PostDraw(Color lightColor)
        {
            if (_swordTex == null) return;
            // 剑身在 PostDraw 绘制，确保图层在玩家上方
            if (_timer <= _effectiveDuration)
            {
                Vector2 drawPos = Projectile.Center - Main.screenPosition;
                SpriteEffects effects = _playerDir == -1
                    ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                Main.EntitySpriteDraw(_swordTex, drawPos, null, Color.White,
                    Projectile.rotation, new Vector2(30, 30), _weaponScale, effects, 0f);
            }
        }
    }
}
