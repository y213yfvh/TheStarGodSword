using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 光弹命中特效：不是全屏闪，而是在命中点聚成一团——
    ///   ① 迅速扩张的柔和光球（56 → 130px，淡出）
    ///   ② 一颗快速收缩的十字星芒（32 → 8px）
    ///   ③ 外圈 8 个星尘点绕环扩散（用 Star 贴图，不用几何圆环）
    /// 寿命 16 帧，无伤害。
    /// </summary>
    public class LightOrbImpact : ModProjectile
    {
        private const int Lifetime = 26;

        private static readonly Color CoreColor = new Color(255, 250, 230);
        private static readonly Color BodyColor = new Color(255, 208, 110);
        private static readonly Color HaloColor = new Color(255, 160, 60);

        public override void SetDefaults()
        {
            Projectile.width = 64;
            Projectile.height = 64;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.penetrate = -1;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            Projectile.velocity = Vector2.Zero;

            // 每次命中随机一个整体转角（只本地生成一次，之后保持不变）
            if (Projectile.localAI[0] == 0f)
                Projectile.localAI[0] = Main.rand.NextFloat(MathHelper.TwoPi);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D orb = VfxKit.SoftOrb;
            if (orb == null)
                return false;

            float t = 1f - Projectile.timeLeft / (float)Lifetime;   // 0 → 1
            float fade = MathF.Pow(1f - t, 1.4f);
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Vector2 origin = orb.Size() / 2f;

            SpriteBatch sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                Main.GameViewMatrix.TransformationMatrix);

            // ① 扩张光球
            // 扩张：前快后慢（ease-out），并且整体比之前大一倍多
            float expand = 1f - (1f - t) * (1f - t);
            float size = MathHelper.Lerp(70f, 230f, expand);
            sb.Draw(orb, pos, null, HaloColor * (0.55f * fade), 0f, origin,
                new Vector2(size / orb.Width, size / orb.Height), SpriteEffects.None, 0f);
            sb.Draw(orb, pos, null, BodyColor * (0.80f * fade), 0f, origin,
                new Vector2(size * 0.62f / orb.Width, size * 0.62f / orb.Height), SpriteEffects.None, 0f);

            // ② 收缩星芒
            float randomRot = Projectile.localAI[0];
            float starSize = MathHelper.Lerp(60f, 12f, t);
            VfxKit.Star(Projectile.Center, 0.35f + randomRot, starSize, CoreColor * (0.95f * fade));

            // ③ 绕环星尘（用 Star 贴图排一圈）
            float ringR = MathHelper.Lerp(12f, 92f, expand);
            for (int i = 0; i < 10; i++)
            {
                float ang = MathHelper.TwoPi * i / 10f + 0.3f + randomRot;
                Vector2 p = Projectile.Center + ang.ToRotationVector2() * ringR;
                VfxKit.Star(p, ang, 16f * fade + 3f, BodyColor * (0.9f * fade));
            }

            sb.End();
            VfxBatch.RestoreDefault();
            return false;
        }
    }
}