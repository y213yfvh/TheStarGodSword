using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class DashImpactShockwave : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 30;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
        }

        public override void AI()
        {
            Projectile.velocity = Vector2.Zero;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float life = 30f;
            float progress = 1f - Projectile.timeLeft / life;
            float alpha = (1f - progress) * (1f - progress); // 二次淡出
            float easeOut = 1f - (float)Math.Pow(1f - progress, 2.5f);

            float scale = Projectile.ai[0] > 0f ? Projectile.ai[0] : 1f;

            var tex = Terraria.GameContent.TextureAssets.MagicPixel.Value;
            Vector2 center = Projectile.Center - Main.screenPosition;
            float maxR = 160f * scale;

            // ── 五角星主体：5条粗臂 ──
            int points = 5;
            float armLen = MathHelper.Lerp(8f, maxR, easeOut);
            float armThick = MathHelper.Lerp(14f, 2f, easeOut);
            for (int i = 0; i < points; i++)
            {
                float angle = MathHelper.TwoPi * i / points - MathHelper.PiOver2 + progress * 0.1f;
                Vector2 dir = angle.ToRotationVector2();
                Vector2 start = center + dir * 5f;
                int len = (int)armLen;
                int thick = (int)Math.Max(armThick, 1f);
                Rectangle rect = new Rectangle((int)start.X, (int)start.Y, len, thick);
                Main.spriteBatch.Draw(tex, rect, null,
                    new Color(255, 220, 60) * alpha * 0.9f,
                    angle, Vector2.Zero, SpriteEffects.None, 0f);
            }

            // ── 星臂外圈细环 ──
            float ringR = MathHelper.Lerp(5f, maxR * 0.9f, easeOut);
            DrawRing(tex, center, ringR, 3f, 60,
                new Color(255, 200, 40) * alpha * 0.5f);

            // ── 内环 ──
            float innerR = MathHelper.Lerp(0f, maxR * 0.65f, easeOut * 0.8f);
            DrawRing(tex, center, innerR, 6f, 50,
                new Color(255, 255, 180) * alpha * 0.45f);

            // ── 中心闪光 ──
            float flashSize = MathHelper.Lerp(40f, 0f, easeOut);
            Rectangle flashRect = new Rectangle(
                (int)(center.X - flashSize / 2f), (int)(center.Y - flashSize / 2f),
                (int)flashSize, (int)flashSize);
            Main.spriteBatch.Draw(tex, flashRect, null,
                new Color(255, 255, 230) * alpha * alpha * 0.85f,
                0f, Vector2.Zero, SpriteEffects.None, 0f);

            return false;
        }

        private void DrawRing(Texture2D tex, Vector2 center, float radius, float thickness, int segments, Color color)
        {
            for (int i = 0; i < segments; i++)
            {
                float angle = MathHelper.TwoPi * i / segments;
                Vector2 pos = center + angle.ToRotationVector2() * radius;
                float segLen = Math.Max(MathHelper.TwoPi * radius / segments * 1.3f, 3f);
                Rectangle rect = new Rectangle((int)pos.X, (int)pos.Y, (int)segLen, (int)Math.Max(thickness, 1f));
                Main.spriteBatch.Draw(tex, rect, null, color, angle + MathHelper.PiOver2,
                    Vector2.Zero, SpriteEffects.None, 0f);
            }
        }

        public override bool? CanDamage() => false;
    }
}
