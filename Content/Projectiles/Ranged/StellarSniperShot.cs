using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StellarSniperShot : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 99;
            Projectile.timeLeft = 300;
            Projectile.tileCollide = true;
            Projectile.extraUpdates = 9;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 60;
            Projectile.aiStyle = -1;
            Projectile.light = 0.6f;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            Player owner = Main.player[Projectile.owner];
            float totalCrit = owner.GetTotalCritChance(DamageClass.Ranged);
            float effectiveCrit = Math.Min(totalCrit, 50f);
            float excess = totalCrit - 50f;

            // 暴击率硬上限 50%，自己掷骰
            if (Main.rand.NextFloat(100) < effectiveCrit)
                modifiers.SetCrit();
            else
                modifiers.DisableCrit();

            // 超出 50% 的部分转暴伤（1% → +5%）
            if (excess > 0)
                modifiers.CritDamage += Math.Min(excess * 0.05f, 5.5f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null,
                lightColor, Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
            return false;
        }
    }
}
