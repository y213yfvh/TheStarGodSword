using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 隐藏能量刃的能量斩击 —— Arkhalis（泰拉魔刃）式的旋转斩。
    ///
    /// 贴图要求（垂直排列，tModLoader 只支持竖排精灵图）：
    ///     28 帧，每帧 68 x 64 像素，整图 68 x 1792。
    /// 直接拿原版 Projectile_595.png 换色即可 —— 它正好就是 68x64 x 28。
    /// 帧数不一样时只改 FrameCount：PreDraw 用「贴图高度 / FrameCount」自动算帧高，
    /// 所以换成别的尺寸（比如从 wiki GIF 转出来的 32x840）也不会画错。
    ///
    /// 画面和判定共用同一组常量：
    ///     拉长 StretchLength 倍、拉宽 StretchWidth 倍、身后留 AnchorBehindFraction。
    ///     判定是同样长宽、同样锚点的一个「跟着瞄准方向旋转的长方形」（见 Colliding），
    ///     所以看到的形状就是打到的范围。
    /// </summary>
    public class HiddenEnergyBladeSlash : ModProjectile
    {
        // ---------------- 贴图布局 ----------------
        public const int FrameWidth = 68;
        public const int FrameHeight = 64;
        public const int FrameCount = 28;

        // ---------------- 手感参数 ----------------
        /// <summary>斩击存活帧数（60 帧 = 1 秒）。</summary>
        private const int SlashLifetime = 20;

        /// <summary>动画速度：每帧推进多少张贴图帧。</summary>
        private const float FramesPerTick = 1.5f;

        /// <summary>旋转中心离玩家中心多远（朝光标方向）。身后留的那部分就是从这里往回算的。</summary>
        public const float ForwardOffset = 18f;

        /// <summary>整体缩放。</summary>
        private const float SlashScale = 1f;

        /// <summary>最后几帧开始淡出。</summary>
        private const int FadeOutFrames = 6;

        /// <summary>
        /// 同一个敌人被同一道斩击命中的最小间隔（帧）。
        /// 等于 SlashLifetime 时，每道斩击对同一个敌人只结算 1 次 ——
        /// 这样总 DPS ≈ 攻速 × 面板伤害，和隐匿之刃的挥砍持平。
        /// 想复刻原版 Arkhalis「一秒砍十几次」的手感，把它改成 5 即可。
        /// </summary>
        private const int RepeatHitDelay = SlashLifetime;

        /// <summary>是否跟着玩家移动（false = 斩击留在原地，移动时会拖出一串残影）。</summary>
        private const bool FollowOwner = true;

        /// <summary>斩击颜色。改成 Color.White 就是贴图原色。</summary>
        private static readonly Color SlashColor = new Color(255, 255, 0);

        /// <summary>
        /// 贴图朝向修正（弧度）：把贴图里斩击的「朝向」对齐到瞄准方向。
        /// 0 = 贴图里的斩击朝右（+X）；PiOver2 = 朝上（-Y）；-PiOver2 = 朝下（+Y）。
        /// 初版是 +PiOver2（假设贴图朝上），你反馈方向不对 ——
        /// 屏幕上逆时针 90° = 角度减小 PiOver2，所以现在是 0。
        /// </summary>
        private static readonly float SpriteRotationOffset = 0f;

        // ---------------- 尺寸 / 锚点 / 判定 ----------------
        // 拉伸分轴写成常量，判定长方形就直接由同一组数字算出来，
        // 「画出来的形状」和「打到的范围」不会各改各的。
        // 前提：SpriteRotationOffset = 0 时贴图局部 X 轴 = 瞄准方向；
        // 若改成 ±PiOver2，把 StretchLength / StretchWidth 两个值对调。

        /// <summary>沿瞄准方向拉长几倍（1 → 3 → 现在 6）。</summary>
        private const float StretchLength = 6f;

        /// <summary>垂直方向拉宽几倍（1 → 现在 2.5）。</summary>
        private const float StretchWidth = 2.5f;

        /// <summary>
        /// 有多少比例留在旋转中心「身后」。0.25 = 四分之一在身后、四分之三朝前。
        /// 绘制锚点（origin.X）和判定长方形的中心偏置都由它推出来，两边永远一致。
        /// </summary>
        private const float AnchorBehindFraction = 0.25f;

        private static readonly Vector2 SlashStretch = new Vector2(StretchLength, StretchWidth);

        /// <summary>判定长方形的长（沿瞄准方向）。</summary>
        public const float HitboxLength = FrameWidth * StretchLength;

        /// <summary>判定长方形的宽（垂直瞄准方向）。</summary>
        public const float HitboxWidth = FrameHeight * StretchWidth;

        /// <summary>斩击中心（= 判定长方形中心）相对旋转中心沿瞄准方向偏出多少。</summary>
        public const float SlashCenterOffset = HitboxLength * (1f - 2f * AnchorBehindFraction) * 0.5f;

        /// <summary>每道斩击相对瞄准方向随机偏转多少度。会一起影响判定（所见即所中）。</summary>
        private const float AimJitterDegrees = 8f;

        private float _frameAccumulator;
        private float _aimJitter;

        /// <summary>旋转中心：斩击围绕它摆动。玩家移动时跟着走。</summary>
        private Vector2 _pivot;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = FrameCount;
        }

        public override void OnSpawn(IEntitySource source)
        {
            // 每道斩击随机挑一个起始帧 + 随机偏一点角度，
            // 否则连甩出来的几道斩击会是同一个动作在闪，不像 Arkhalis 那种「一片乱斩」。
            Projectile.frame = Main.rand.Next(FrameCount);

            // 偏转角由 identity（各客户端都一样的标识）推出来，不用本地随机数 ——
            // 判定是用 rotation 算的，各端必须得出同一个角度。
            int seed = (Projectile.identity * 7919) & 0x7FFFFFFF;
            float t = seed % 200 / 100f - 1f;   // -1 .. ~1
            _aimJitter = MathHelper.ToRadians(t * AimJitterDegrees);

            // 武器 Shoot 就是在旋转中心生成的
            _pivot = Projectile.Center;
        }

        public override void SetDefaults()
        {
            Projectile.width = (int)HitboxLength;
            Projectile.height = (int)HitboxWidth;

            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;

            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = SlashLifetime;
            Projectile.aiStyle = -1;

            // 每道斩击对同一个敌人的命中冷却独立计算，
            // 这样连甩几道斩击叠在一起时不会互相抢免疫帧。
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = RepeatHitDelay / 3;
        }

        public override void AI()
        {
            // ai0 = 生成时锁定的瞄准角度（由武器 Shoot 传入）
            Projectile.rotation = Projectile.ai[0] + _aimJitter + SpriteRotationOffset;
            Vector2 u = Projectile.rotation.ToRotationVector2();

            // direction 也跟着攻击方向走。
            // 这个射弹 velocity 恒为 0，原版会把 direction 留在默认值 1（向右），
            // 而击退方向这类东西是会读它的 —— 不设就会出现「不管往哪砍都往右击退」。
            Projectile.direction = u.X >= 0f ? 1 : -1;

            // 播放 28 帧动画
            _frameAccumulator += FramesPerTick;
            while (_frameAccumulator >= 1f)
            {
                _frameAccumulator -= 1f;
                Projectile.frame = (Projectile.frame + 1) % FrameCount;
            }

            // 旋转中心跟着玩家走（用未加偏转的 ai0，这样摆动的只有斩击本身）
            if (FollowOwner)
            {
                Player owner = Main.player[Projectile.owner];
                if (owner.active && !owner.dead)
                {
                    Projectile.velocity = Vector2.Zero;
                    _pivot = owner.Center + Projectile.ai[0].ToRotationVector2() * ForwardOffset;
                }
            }

            // Hitbox 重算成「旋转后判定长方形」的外接矩形：
            // 万一引擎在调 Colliding 之前先用 Hitbox 粗筛一遍，刀尖上的敌人也不会被漏掉。
            // 顺序很重要 —— Center 是由 position + size/2 反推的，必须先定 width/height。
            Projectile.width = (int)(Math.Abs(u.X) * HitboxLength + Math.Abs(u.Y) * HitboxWidth);
            Projectile.height = (int)(Math.Abs(u.Y) * HitboxLength + Math.Abs(u.X) * HitboxWidth);

            // Center 就落在斩击中心上
            Projectile.Center = _pivot + u * SlashCenterOffset;

            // 收尾淡出
            if (Projectile.timeLeft < FadeOutFrames)
                Projectile.alpha = (int)(255f * (1f - Projectile.timeLeft / (float)FadeOutFrames));

            Lighting.AddLight(Projectile.Center, 0.55f, 0.8f, 1f);
        }

        // ---------------- 命中溅射 ----------------
        /// <summary>溅射围绕攻击方向张开的角度（度）。调大 = 炸得越开，调小 = 越像一道直线射流。</summary>
        private const float SplashSpreadDegrees = 45f;

        /// <summary>细碎火花数量。</summary>
        private const int SplashSparkCount = 4;

        /// <summary>柔和光点数量。</summary>
        private const int SplashMoteCount = 1;

        /// <summary>火花初速范围（像素/帧）。</summary>
        private const float SplashSpeedMin = 5f;
        private const float SplashSpeedMax = 48f;

        /// <summary>光点初速范围（像素/帧）。</summary>
        private const float SplashMoteSpeedMin = 1f;
        private const float SplashMoteSpeedMax = 7f;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 攻击方向 = 刀身长边方向，也就是这一刀朝光标甩出去的方向
            Vector2 dir = Projectile.rotation.ToRotationVector2();

            // 从射弹指向目标，用来找目标「朝我们这一面」的表面点
            Vector2 toTarget = target.Center - Projectile.Center;
            if (toTarget.LengthSquared() < 0.01f)
                toTarget = dir;
            toTarget.Normalize();

            // 沿 toTarget 走到目标矩形的边缘就是撞击点。
            // 原来是在 NPC 包围盒里随便取点，粒子从身体正中间冒出来，这才是「怪」的主因。
            float reach = Math.Abs(toTarget.X) * target.width * 0.5f
                        + Math.Abs(toTarget.Y) * target.height * 0.5f;
            Vector2 impact = target.Center - toTarget * reach;

            float spread = MathHelper.ToRadians(SplashSpreadDegrees);
            float baseAngle = dir.ToRotation();

            // 第一层：沿攻击方向锥形溅射的火花
            for (int i = 0; i < SplashSparkCount; i++)
            {
                // 在 -spread .. +spread 之间均匀铺开，再叠一点随机抖动，
                // 免得规律排布看起来像一把扇形刷子
                float t = SplashSparkCount > 1 ? i / (float)(SplashSparkCount - 1) * 2f - 1f : 0f;
                float angle = baseAngle + t * spread + Main.rand.NextFloat(-0.12f, 0.12f);

                // 距离：rand² 让大部分粒子飞得很近、偶尔甩出一颗特别远的，
                // 比均匀随机更有「溅」的层次
                float speedT = Main.rand.NextFloat();
                speedT *= speedT;
                float speed = MathHelper.Lerp(SplashSpeedMin, SplashSpeedMax, speedT);

                // 起点沿攻击方向再往前推一点，看着像是被刀身甩出去的
                Vector2 spawn = impact
                    + dir * Main.rand.NextFloat(0f, 7f)
                    + Main.rand.NextVector2Circular(3f, 3f);

                Dust d = Dust.NewDustPerfect(spawn, DustID.GoldFlame,
                    angle.ToRotationVector2() * speed, 30, SlashColor, Main.rand.NextFloat(0.9f, 1.4f));
                d.noGravity = true;
            }

            // 第二层：慢一点、大一点的柔和光点，给溅射一点厚度
            for (int i = 0; i < SplashMoteCount; i++)
            {
                float angle = baseAngle + Main.rand.NextFloat(-spread, spread) * 0.6f;
                float speedT = Main.rand.NextFloat();
                speedT *= speedT;
                Dust d = Dust.NewDustPerfect(
                    impact + Main.rand.NextVector2Circular(5f, 5f), DustID.GoldFlame,
                    angle.ToRotationVector2() * MathHelper.Lerp(SplashMoteSpeedMin, SplashMoteSpeedMax, speedT),
                    70, SlashColor, Main.rand.NextFloat(1.5f, 2f));
                d.noGravity = true;
            }
        }

        /// <summary>
        /// 击退方向跟着攻击方向走。
        ///
        /// 必须写在 ModifyHitNPC 里：OnHitNPC 拿到的是 HitInfo 的**副本**
        /// （HitInfo 是 struct，而且伤害是先结算、后回调），
        /// 在 OnHitNPC 里写 hit.HitDirection = ... 是完全没有效果的。
        /// </summary>
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = AttackHitDirection(target);
        }

        /// <summary>把攻击方向折算成 Terraria 的左右击退（±1）。</summary>
        private int AttackHitDirection(NPC target)
        {
            float dx = Projectile.rotation.ToRotationVector2().X;

            // 朝正上/正下砍时水平分量几乎是 0，退化成「朝远离玩家的那一侧击退」
            if (Math.Abs(dx) < 0.01f)
                return target.Center.X >= Main.player[Projectile.owner].Center.X ? 1 : -1;

            return dx > 0f ? 1 : -1;
        }

        /// <summary>
        /// 判定跟绘制同步：拿一个「跟着瞄准方向旋转」的长方形去撞目标矩形（分离轴 SAT）。
        /// 长 / 宽 / 锚点全部取自上面那组常量，画出来的形状就是打到的范围。
        /// 用 SAT 而不是引擎默认的轴对齐矩形，是因为斩击拉长 4 倍后斜着挥时，
        /// 外接矩形会比实际形状大一大圈（45° 时约 283 x 283），会明显多打到东西。
        /// </summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 u = Projectile.rotation.ToRotationVector2();   // 长边方向
            Vector2 v = new Vector2(-u.Y, u.X);                    // 短边方向

            // Projectile.Center 就是判定长方形的中心
            Vector2 d = new Vector2(targetHitbox.X + targetHitbox.Width * 0.5f,
                                    targetHitbox.Y + targetHitbox.Height * 0.5f) - Projectile.Center;

            float halfL = HitboxLength * 0.5f;
            float halfW = HitboxWidth * 0.5f;
            float halfTx = targetHitbox.Width * 0.5f;
            float halfTy = targetHitbox.Height * 0.5f;

            // 分离轴 1、2：判定长方形自己的两条边
            if (Math.Abs(Vector2.Dot(d, u)) > halfL + halfTx * Math.Abs(u.X) + halfTy * Math.Abs(u.Y))
                return false;
            if (Math.Abs(Vector2.Dot(d, v)) > halfW + halfTx * Math.Abs(v.X) + halfTy * Math.Abs(v.Y))
                return false;

            // 分离轴 3、4：目标矩形的两条边（世界 X / Y 轴）
            if (Math.Abs(d.X) > halfTx + halfL * Math.Abs(u.X) + halfW * Math.Abs(v.X))
                return false;
            if (Math.Abs(d.Y) > halfTy + halfL * Math.Abs(u.Y) + halfW * Math.Abs(v.Y))
                return false;

            return true;
        }

        // ── 斩击视觉：沿用试验中调好的 7 层方案（由 RiftLineProjectile 转正） ──
        private const float RiftStretchLength = 4.6f;
        private const float RiftStretchWidth = 1.35f;
        private const float RiftBaseScale = 1.45f;
        private const float RiftAfterimageLag = 0.42f;
        private const float RiftChromaOffset = 2.6f;
        private const int RiftFadeFrames = 9;

        private static readonly Color RiftCoreColor = new Color(255, 253, 244);
        private static readonly Color RiftBodyColor = new Color(255, 206, 120);
        private static readonly Color RiftWideColor = new Color(255, 120, 40);
        private static readonly Color RiftDarkColor = new Color(150, 60, 10);
        private static readonly Color RiftRedColor = new Color(255, 90, 90);
        private static readonly Color RiftCyanColor = new Color(90, 200, 255);

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            if (tex == null)
                return false;

            int frameHeight = tex.Height / FrameCount;
            if (frameHeight < 1)
                frameHeight = tex.Height;

            Player owner = Main.player[Projectile.owner];
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            Vector2 center = (owner.active ? owner.Center : Projectile.Center) + dir * 70f;

            float progress = 1f - Projectile.timeLeft / (float)SlashLifetime;
            int frame = Math.Clamp((int)(progress * FrameCount), 0, FrameCount - 1);
            Rectangle source = new Rectangle(0, frame * frameHeight, tex.Width, frameHeight);
            Vector2 origin = new Vector2(tex.Width * 0.25f, frameHeight * 0.5f);

            float fade = MathHelper.Clamp(Projectile.timeLeft / (float)RiftFadeFrames, 0f, 1f);
            float grow = MathHelper.Lerp(0.85f, 1.15f, MathHelper.Clamp(progress / 0.3f, 0f, 1f));
            float narrowT = MathHelper.Clamp((progress - 0.45f) / 0.55f, 0f, 1f);
            float narrow = MathHelper.Lerp(1f, 0.30f, MathF.Pow(narrowT, 2.2f));

            Vector2 pos = center - Main.screenPosition;
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            Vector2 scale = new Vector2(RiftStretchLength, RiftStretchWidth * narrow) * RiftBaseScale * grow;
            float rot = Projectile.rotation;
            float lagRot = rot - RiftAfterimageLag * (1f - progress);

            Texture2D orb = VfxKit.SoftOrb;
            SpriteBatch sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                Main.GameViewMatrix.TransformationMatrix);

            if (orb != null)
            {
                sb.Draw(orb, pos, null, RiftWideColor * (0.30f * fade), rot, orb.Size() / 2f,
                    new Vector2(scale.X * tex.Width * 1.15f / orb.Width,
                                scale.Y * frameHeight * 5.0f / orb.Height),
                    SpriteEffects.None, 0f);
            }

            sb.Draw(tex, pos, source, RiftWideColor * (0.30f * fade), rot, origin, scale * 1.22f,
                SpriteEffects.None, 0f);

            Vector2 chroma = perp * RiftChromaOffset;
            sb.Draw(tex, pos + chroma, source, RiftRedColor * (0.28f * fade), rot, origin, scale,
                SpriteEffects.None, 0f);
            sb.Draw(tex, pos - chroma, source, RiftCyanColor * (0.26f * fade), rot, origin, scale,
                SpriteEffects.None, 0f);

            sb.Draw(tex, pos, source, RiftDarkColor * (0.55f * fade), lagRot, origin, scale * 0.975f,
                SpriteEffects.None, 0f);

            sb.Draw(tex, pos, source, RiftBodyColor * (0.85f * fade), rot, origin, scale,
                SpriteEffects.None, 0f);

            sb.Draw(tex, pos, source, RiftCoreColor * (0.80f * fade), rot, origin, scale * 0.96f,
                SpriteEffects.None, 0f);

            sb.End();
            VfxBatch.RestoreDefault();

            float tipRadius = tex.Width * 0.5f * scale.X * 0.92f;
            float tipRot = rot + MathHelper.PiOver2 * progress;
            Vector2 tip = center + tipRot.ToRotationVector2() * tipRadius;

            VfxBatch.BeginAdditive();
            VfxKit.Star(tip, tipRot, 34f * (0.6f + 0.4f * fade), RiftCoreColor * (0.85f * fade));
            if (orb != null)
                VfxKit.Glow(tip, orb, RiftWideColor, 110f * fade, 0.35f * fade, 0f, 2, 0.5f);
            VfxBatch.End();

            return false;
        }
    }
}