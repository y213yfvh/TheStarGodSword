using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarLanceThrownProjectile : ModProjectile
    {
        public float movementFactor
        {
            get => Projectile.ai[0];
            set => Projectile.ai[0] = value;
        }

        public override void SetDefaults()
        {
            Projectile.width = 22;
            Projectile.height = 22;
            Projectile.aiStyle = ProjAIStyleID.Spear; // 原版长枪/骑枪AI
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.scale = 1.3f;
            Projectile.hide = true;
            Projectile.ownerHitCheck = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 15;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            Projectile.direction = player.direction;
            player.heldProj = Projectile.whoAmI;
            player.itemTime = player.itemAnimation;
            player.itemAnimation = Math.Max(player.itemAnimation, 1);

            Vector2 direction = Vector2.Normalize(Projectile.velocity);
            if (direction.HasNaNs())
                direction = player.direction == 1 ? Vector2.UnitX : -Vector2.UnitX;

            float tipDist = Projectile.Size.Length();
            if (player.itemAnimation < player.itemAnimationMax / 3)
                movementFactor -= 0.8f;
            else
                movementFactor = Math.Min(movementFactor + 1.6f, 20f);

            if (movementFactor < -5f)
                movementFactor = -5f;

            Projectile.Center = player.RotatedRelativePoint(player.MountedCenter)
                + direction * movementFactor * tipDist;
            Projectile.rotation = direction.ToRotation()
                + (player.direction == -1 ? MathHelper.Pi : 0f);

            // 星星粒子
            if (Main.rand.NextBool(3))
            {
                Vector2 dustPos = Projectile.Center + direction * (movementFactor * tipDist * 0.8f);
                Dust d = Dust.NewDustPerfect(dustPos, DustID.YellowStarDust,
                    direction * 3f + player.velocity, 80, default, 1.3f);
                d.noGravity = true;
            }
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            // 原版骑枪公式：速度(mph) = 像素/帧 × 3.75
            float mph = Main.player[Projectile.owner].velocity.Length() * 3.75f;
            float mult = 1f + mph / 25f;
            modifiers.FinalDamage *= mult;
            modifiers.Knockback *= mult;
        }
    }
}
