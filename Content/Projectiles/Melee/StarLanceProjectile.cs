using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarLanceProjectile : ModProjectile
    {
        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.DismountsPlayersOnHit[Type] = true;
            ProjectileID.Sets.NoMeleeSpeedVelocityScaling[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.netImportant = true;
            Projectile.width = 25;
            Projectile.height = 25;
            Projectile.aiStyle = -1;
            Projectile.alpha = 255;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.scale = 1.3f;
            Projectile.hide = true;
            Projectile.ownerHitCheck = true;
            Projectile.DamageType = DamageClass.MeleeNoSpeed;
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            Projectile.direction = owner.direction;
            owner.heldProj = Projectile.whoAmI;

            int itemAnimationMax = owner.itemAnimationMax;
            int holdOutFrame = (int)(itemAnimationMax * 0.34f);

            if (owner.channel && owner.itemAnimation < holdOutFrame)
                owner.SetDummyItemTime(holdOutFrame);

            if (owner.ItemAnimationEndingOrEnded)
            {
                Projectile.Kill();
                return;
            }

            int itemAnimation = owner.itemAnimation;
            float extension = 1 - Math.Max(itemAnimation - holdOutFrame, 0) / (float)(itemAnimationMax - holdOutFrame);
            float retraction = 1 - Math.Min(itemAnimation, holdOutFrame) / (float)holdOutFrame;

            float extendDist = 24f;
            float retractDist = extendDist / 2f;
            float tipDist = 120 + extension * extendDist - retraction * retractDist;

            Vector2 center = owner.RotatedRelativePoint(owner.MountedCenter);
            Projectile.Center = center;
            Projectile.position += Projectile.velocity * tipDist;
            Projectile.rotation = (float)Math.Atan2(Projectile.velocity.Y, Projectile.velocity.X) + (float)Math.PI * 3 / 4f;

            Projectile.alpha -= 40;
            if (Projectile.alpha < 0) Projectile.alpha = 0;

            // 星尘粒子（高速时）
            float pv = owner.velocity.Length();
            float moveDir = Vector2.Dot(
                Projectile.velocity.SafeNormalize(Vector2.UnitX * owner.direction),
                owner.velocity.SafeNormalize(Vector2.UnitX * owner.direction));

            if (pv > 6f && moveDir > 0.8f && Main.rand.NextBool(pv > 9f ? 2 : (pv > 8f ? 5 : 8)))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    Projectile.velocity * 0.2f + new Vector2(Projectile.direction * 3, 0), 100, default, 1.2f);
                d.noGravity = true;
                d.velocity *= 0.25f;
            }
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            float speed = Main.player[Projectile.owner].velocity.Length();
            modifiers.Knockback *= speed / 7f;
            modifiers.SourceDamage *= 0.1f + speed / 7f * 0.9f;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float rf = Projectile.rotation + (float)Math.PI / 4f;
            float cp = 0f;
            Rectangle bounds = new Rectangle(0, 0, 300, 300);
            bounds.X = (int)Projectile.position.X - bounds.Width / 2;
            bounds.Y = (int)Projectile.position.Y - bounds.Height / 2;
            Vector2 end = Projectile.Center + rf.ToRotationVector2() * 95f;

            if (bounds.Intersects(targetHitbox)
                && Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, end, 23f * Projectile.scale, ref cp))
                return true;
            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            SpriteEffects fx = SpriteEffects.None;
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Rectangle src = tex.Frame(1, Main.projFrames[Type], frameY: Projectile.frame);
            Vector2 origin = Vector2.Zero;
            float rot = Projectile.rotation;

            if (Projectile.direction > 0)
            {
                rot -= (float)Math.PI / 2f;
                origin.X += src.Width;
                fx = SpriteEffects.FlipHorizontally;
            }

            Vector2 pos = new Vector2(Projectile.Center.X, Projectile.Center.Y - Main.player[Projectile.owner].gfxOffY);
            Main.EntitySpriteDraw(tex,
                pos - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY),
                src, Projectile.GetAlpha(lightColor), rot, origin, Projectile.scale, fx, 0);
            return false;
        }
    }
}
