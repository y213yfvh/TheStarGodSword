using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 华丽版直线斩击：用现成的 28 帧月牙贴图叠 7 层。
    ///
    /// 参考：
    ///  - tsorcRevamp VanillaSwordArc（暗残影 + 主体 + 白芯三层，形状交给贴图）
    ///  - Cyanilux《Sword Slash Shader Breakdown》（环带 + 沿弧扫纹理的思路）
    /// 华丽感来自"层数"，不是来自更复杂的几何：
    ///  ① 大范围空气辉光  ② 外层暗色月牙（更宽、更淡）
    ///  ③ 红/青错位色散    ④ 金色主体
    ///  ⑤ 角度滞后的暗残影  ⑥ 白芯  ⑦ 刀尖星芒
    /// 外加生成瞬间的粒子 + 轻屏幕闪 + 轻震屏。
    /// </summary>
    [Autoload(false)]   // 测试用，发布时停用；恢复时删掉这一行
    public class RiftLineProjectile : ModProjectile
    {
        private const string CrescentPath =
            "TheStarGodSword/Content/Projectiles/Melee/HiddenEnergyBladeSlash";

        private const int FrameW = 68;
        private const int FrameH = 64;
        private const int FrameCount = 28;

        // ---------------- 可调 ----------------
        private const float StretchLength = 4.6f;
        private const float StretchWidth = 1.35f;
        private const float BaseScale = 1.45f;
        private const float AfterimageLag = 0.42f;
        private const float ChromaOffset = 2.6f;
        private const int Lifetime = 26;
        private const int FadeFrames = 9;

        private static readonly Color CoreColor = new Color(255, 253, 244);
        private static readonly Color BodyColor = new Color(255, 206, 120);
        private static readonly Color WideColor = new Color(255, 120, 40);
        private static readonly Color DarkColor = new Color(150, 60, 10);
        private static readonly Color RedColor = new Color(255, 90, 90);
        private static readonly Color CyanColor = new Color(90, 200, 255);

        private bool _burstDone;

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
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            Projectile.rotation = Projectile.ai[0];
            Projectile.velocity = Vector2.Zero;

            if (_burstDone || Main.dedServ)
                return;
            _burstDone = true;

            Player owner = Main.player[Projectile.owner];
            if (!owner.active)
                return;

            Vector2 dir = Projectile.ai[0].ToRotationVector2();
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            Vector2 center = owner.Center + dir * 70f;

            // 沿弧甩出的粒子：两档速度、两种颜色
            for (int i = 0; i < 16; i++)
            {
                float t = Main.rand.NextFloat(0.15f, 0.85f);
                Vector2 along = center + dir * MathHelper.Lerp(-110f, 110f, t);
                Vector2 vel = perp * Main.rand.NextFloat(-3.5f, 3.5f) + dir * Main.rand.NextFloat(-2f, 2f);
                Dust d = Dust.NewDustPerfect(along, DustID.GoldFlame, vel, 60,
                    i % 4 == 0 ? Color.White : new Color(255, 200, 110),
                    Main.rand.NextFloat(0.8f, 1.5f));
                d.noGravity = true;
            }

            // 只保留很轻的震屏；屏幕闪会"费眼睛"，不加。
            Main.instance.CameraModifiers.Add(new Terraria.Graphics.CameraModifiers.PunchCameraModifier(
                center, dir, 1.1f, 2.5f, 6, 900f, "RiftSlash"));
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = ModContent.Request<Texture2D>(CrescentPath).Value;
            if (tex == null || tex.Height < FrameH)
                return false;

            Player owner = Main.player[Projectile.owner];
            Vector2 center = (owner.active ? owner.Center : Projectile.Center)
                             + Projectile.ai[0].ToRotationVector2() * 70f;

            float progress = 1f - Projectile.timeLeft / (float)Lifetime;
            int frame = Math.Clamp((int)(progress * FrameCount), 0, FrameCount - 1);
            Rectangle source = new Rectangle(0, frame * FrameH, FrameW, FrameH);
            Vector2 origin = new Vector2(FrameW * 0.25f, FrameH * 0.5f);

            float fade = MathHelper.Clamp(Projectile.timeLeft / (float)FadeFrames, 0f, 1f);
            // 先张后收：前 30% 稍微放大一点，之后收窄
            float grow = MathHelper.Lerp(0.85f, 1.15f, MathHelper.Clamp(progress / 0.3f, 0f, 1f));
            // 参考 Calamity 的 NanoblackLightspeedCarveSlashVisual：先"长满并停留"几帧，再收尾。
            // 之前一出现就开始收窄，观感是"一闪就没"，没有"刀停在那里"的重量。
            float narrowT = MathHelper.Clamp((progress - 0.45f) / 0.55f, 0f, 1f);
            float narrow = MathHelper.Lerp(1f, 0.30f, MathF.Pow(narrowT, 2.2f));

            Vector2 pos = center - Main.screenPosition;
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            Vector2 scale = new Vector2(StretchLength, StretchWidth * narrow) * BaseScale * grow;
            float rot = Projectile.rotation;
            float lagRot = rot - AfterimageLag * (1f - progress);

            Texture2D orb = VfxKit.SoftOrb;
            SpriteBatch sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                Main.GameViewMatrix.TransformationMatrix);

            // ① 空气辉光（沿斩击方向拉长的柔光）
            if (orb != null)
            {
                sb.Draw(orb, pos, null, WideColor * (0.30f * fade), rot, orb.Size() / 2f,
                    new Vector2(scale.X * FrameW * 1.15f / orb.Width, scale.Y * FrameH * 5.0f / orb.Height),
                    SpriteEffects.None, 0f);
            }

            // ② 外层宽月牙（暗色，负责轮廓外扩）
            sb.Draw(tex, pos, source, WideColor * (0.30f * fade), rot, origin, scale * 1.22f,
                SpriteEffects.None, 0f);

            // ③ 色散：红 / 青各偏移一点，制造"高能"边缘
            Vector2 chroma = perp * ChromaOffset;
            sb.Draw(tex, pos + chroma, source, RedColor * (0.28f * fade), rot, origin, scale,
                SpriteEffects.None, 0f);
            sb.Draw(tex, pos - chroma, source, CyanColor * (0.26f * fade), rot, origin, scale,
                SpriteEffects.None, 0f);

            // ④ 角度滞后的暗残影
            sb.Draw(tex, pos, source, DarkColor * (0.55f * fade), lagRot, origin, scale * 0.975f,
                SpriteEffects.None, 0f);

            // ⑤ 金色主体
            sb.Draw(tex, pos, source, BodyColor * (0.85f * fade), rot, origin, scale,
                SpriteEffects.None, 0f);

            // ⑥ 白芯
            sb.Draw(tex, pos, source, CoreColor * (0.80f * fade), rot, origin, scale * 0.96f,
                SpriteEffects.None, 0f);

            sb.End();
            // ⚠️ 必须先把批次"重新打开"：VfxBatch.BeginAdditive() 内部会先 End()，
            // 如果这里已经 End 过还没 Begin，就会报 "End was called, but Begin has not yet been called"。
            VfxBatch.RestoreDefault();

            // ⑦ 刀尖星芒（加法单独画，位置随进度沿弧移动）
            float tipRadius = FrameW * 0.5f * scale.X * 0.92f;
            float tipRot = rot + MathHelper.PiOver2 * progress;
            Vector2 tip = center + tipRot.ToRotationVector2() * tipRadius;

            VfxBatch.BeginAdditive();
            VfxKit.Star(tip, tipRot, 34f * (0.6f + 0.4f * fade), CoreColor * (0.85f * fade));
            if (orb != null)
                VfxKit.Glow(tip, orb, WideColor, 110f * fade, 0.35f * fade, 0f, 2, 0.5f);
            VfxBatch.End();

            return false;
        }
    }
}