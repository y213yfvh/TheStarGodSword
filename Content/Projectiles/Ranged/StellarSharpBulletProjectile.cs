using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 星辉光弹：沿速度方向拉长的椭圆光弹，金色多层发光。
    ///
    /// 层叠（和激光同样的思路：一个高斯外晕 + 金体 + 近白芯）：
    ///   ① 外层大光晕（SoftOrb 拉长）
    ///   ② 金色主体（拉长椭圆）
    ///   ③ 近白热芯（更小）
    ///   ④ 头部星芒
    ///   ⑤ 身后 3 段残影拖尾
    /// 命中：由 LightOrbImpact 播放冲击光效（不放全屏闪，避免费眼）。
    /// </summary>
    [Autoload(false)]   // 测试用，发布时停用；恢复时删掉这一行
    public class StellarSharpBulletProjectile : ModProjectile
    {
        // ---------------- 可调参数 ----------------
        /// <summary>光弹椭圆的长轴（沿速度方向，像素）。</summary>
        private const float OrbLength = 174f;

        /// <summary>光弹椭圆的短轴（垂直速度方向，像素）。</summary>
        private const float OrbWidth = 60.3f;   // 90 × 0.67（短轴 -33%）

        /// <summary>外晕比本体大多少倍。</summary>
        private const float HaloScale = 1.7f;

        /// <summary>拖尾残影层数。</summary>
        private const int TrailCount = 3;

        /// <summary>拖尾每段的间距（像素，沿速度反方向）。</summary>
        private const float TrailSpacing = 39f;

        private static readonly Color CoreColor = new Color(255, 250, 230);
        private static readonly Color BodyColor = new Color(255, 208, 110);
        private static readonly Color HaloColor = new Color(255, 160, 60);

        private bool _impactSpawned;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = 60;
            Projectile.height = 60;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 240;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.light = 0.55f;
        }

        // 按「亮度降到峰值 10%」的阈值实测的可见长宽（不是几何放大量）。
        // 174x90 的椭圆绘制 → 可见 60x31（约 0.345 倍）；130.5x67.5 → 45x23。
        // 判定按「峰值亮度 75%」阈值：174x90 -> 17x7.5，130.5x67.5 -> 12.75x5.625
        private const float HitboxLength = 17f;
        private const float HitboxWidth = 5.025f;

        private const float VisibleLength = 60f;
        private const float VisibleWidth = 20.77f;

        private void UpdateVisibleHitbox()
        {
            Vector2 center = Projectile.Center;
            float c = MathF.Abs(MathF.Cos(Projectile.rotation));
            float s = MathF.Abs(MathF.Sin(Projectile.rotation));
            Projectile.width = (int)(HitboxLength * c + HitboxWidth * s);
            Projectile.height = (int)(HitboxLength * s + HitboxWidth * c);
            Projectile.Center = center;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
            UpdateVisibleHitbox();

            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(8f, 8f),
                    DustID.GoldFlame, -Projectile.velocity * 0.1f, 80,
                    new Color(255, 210, 120), Main.rand.NextFloat(0.7f, 1.1f));
                d.noGravity = true;
            }
        }

        private void SpawnImpact(Vector2 at)
        {
            if (_impactSpawned)
                return;
            _impactSpawned = true;

            if (Main.dedServ)
                return;

            VfxKit.Burst(at, new Color(255, 210, 120), 2);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), at, Vector2.Zero,
                ModContent.ProjectileType<Projectiles.Melee.LightOrbImpact>(), 0, 0f, Projectile.owner,
                Projectile.velocity.ToRotation());
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            SpawnImpact(Projectile.Center);
            if (Main.myPlayer == Projectile.owner)
                target.AddBuff(ModContent.BuffType<Buffs.StarDefenseDebuff>(), 5 * 60);
        }

        public override void OnKill(int timeLeft)
        {
            SpawnImpact(Projectile.Center);
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            SpawnImpact(Projectile.Center);
            return true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D orb = VfxKit.SoftOrb;
            if (orb == null)
                return false;

            float time = (float)Main.GlobalTimeWrappedHourly * 60f;
            float pulse = 1f + 0.05f * MathF.Sin(time * 0.18f);
            float rot = Projectile.rotation;
            Vector2 dir = rot.ToRotationVector2();
            Vector2 center = Projectile.Center;
            Vector2 orbOrigin = orb.Size() / 2f;

            SpriteBatch sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                Main.GameViewMatrix.TransformationMatrix);

            // ⑤ 拖尾：身后 3 段柔和残影（和椭圆光弹一致）
            for (int i = TrailCount; i >= 1; i--)
            {
                float t = i / (float)TrailCount;
                float a = 0.26f * (1f - t) + 0.06f;
                Vector2 tp = center - dir * (TrailSpacing * i) - Main.screenPosition;
                float size = 1f - 0.25f * t;
                sb.Draw(orb, tp, null, BodyColor * a, rot, orbOrigin,
                    new Vector2(OrbLength * size / orb.Width, OrbWidth * size / orb.Height) * pulse,
                    SpriteEffects.None, 0f);
            }

            Vector2 pos = center - Main.screenPosition;

            // ① 外晕 / ② 金体 / ③ 白芯：和椭圆光弹完全相同
            sb.Draw(orb, pos, null, HaloColor * 0.32f, rot, orbOrigin,
                new Vector2(OrbLength * HaloScale / orb.Width, OrbWidth * HaloScale / orb.Height) * pulse,
                SpriteEffects.None, 0f);

            sb.Draw(orb, pos, null, BodyColor * 0.78f, rot, orbOrigin,
                new Vector2(OrbLength / orb.Width, OrbWidth / orb.Height) * pulse, SpriteEffects.None, 0f);

            sb.Draw(orb, pos, null, CoreColor * 0.92f, rot, orbOrigin,
                new Vector2(OrbLength * 0.52f / orb.Width, OrbWidth * 0.46f / orb.Height) * pulse,
                SpriteEffects.None, 0f);

            // ④ 十字星：放在「看起来的椭圆」（不是几何椭圆）速度侧焦点上。
            // 可见半轴按 10% 亮度阈值实测：60x31（几何 174x90 → 约 0.345 倍）。
            float visA = VisibleLength * pulse * 0.5f;
            float visB = VisibleWidth * pulse * 0.5f;
            // 十字再往回（焦点 25.7px → 约 10.3px）
            float focusDist = MathF.Sqrt(MathF.Max(0f, visA * visA - visB * visB)) * 0.40f;
            Vector2 crossPos = center + dir * focusDist - Main.screenPosition;

            float rayThickness = 9f;   // 十字粗细不变（之前由 OrbWidth 推出来，改短轴时不跟着缩）
            // 十字四臂等长
            float crossLen = OrbLength * 1.55f * 0.5f;
            sb.Draw(orb, crossPos, null, CoreColor * 0.90f, rot, orbOrigin,
                new Vector2(crossLen / orb.Width, rayThickness / orb.Height) * pulse,
                SpriteEffects.None, 0f);
            sb.Draw(orb, crossPos, null, CoreColor * 0.80f, rot + MathHelper.PiOver2, orbOrigin,
                new Vector2(crossLen / orb.Width, rayThickness / orb.Height) * pulse,
                SpriteEffects.None, 0f);

            // 散射层：同一条十字放大 2.0 倍、更淡，让光向四周散开
            sb.Draw(orb, crossPos, null, CoreColor * 0.32f, rot, orbOrigin,
                new Vector2(crossLen * 2.0f / orb.Width, rayThickness * 2.8f / orb.Height) * pulse,
                SpriteEffects.None, 0f);
            sb.Draw(orb, crossPos, null, CoreColor * 0.28f, rot + MathHelper.PiOver2, orbOrigin,
                new Vector2(crossLen * 2.0f / orb.Width, rayThickness * 2.8f / orb.Height) * pulse,
                SpriteEffects.None, 0f);

            sb.End();
            VfxBatch.RestoreDefault();
            return false;
        }

        private static float StarRayThickness(float w) => MathF.Max(6f, w * 0.20f);
    }
}