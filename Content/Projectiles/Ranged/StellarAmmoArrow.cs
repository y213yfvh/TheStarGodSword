using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 星辉弹药箭 —— 穿透3敌-20%，命中召唤次级炮击
    /// </summary>
    public class StellarAmmoArrow : ModProjectile
    {
        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 3;
            Projectile.timeLeft = 600;
            Projectile.aiStyle = ProjAIStyleID.Arrow;
            Projectile.extraUpdates = 1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            AIType = ProjectileID.WoodenArrowFriendly;
            Projectile.light = 0.5f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.myPlayer == Projectile.owner)
            {
                int subDamage = (int)(Projectile.damage * 0.9f);
                if (subDamage < 1) subDamage = 1;

                Vector2 spawnPos = target.Center + Main.rand.NextVector2Circular(512f, 512f);
                float dist = Vector2.Distance(spawnPos, target.Center);
                float flightTime = dist / 48f;
                Vector2 predicted = target.Center + target.velocity * flightTime;
                Vector2 subVel = (predicted - spawnPos).SafeNormalize(Vector2.UnitY) * 48f;
                int idx = Projectile.NewProjectile(Projectile.GetSource_OnHit(target), spawnPos, subVel,
                    ProjectileID.SuperStar,
                    subDamage, 1.5f, Projectile.owner);
                if (idx >= 0 && idx < Main.maxProjectiles)
                    Main.projectile[idx].timeLeft = (int)(dist / 48f) * 2 + 1;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;

            // 残影
            for (int i = 0; i < Projectile.oldPos.Length; i++)
            {
                if (Projectile.oldPos[i] == Vector2.Zero) break;
                float alpha = 0.4f * (1f - i / (float)Projectile.oldPos.Length);
                Main.EntitySpriteDraw(tex,
                    Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition,
                    null, lightColor * alpha, Projectile.oldRot[i], origin, 1f, SpriteEffects.None, 0);
            }

            // 主体
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null,
                lightColor, Projectile.rotation, origin, 1f, SpriteEffects.None, 0);
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 5; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(2f, 2f), 80, default, 1f);
                d.noGravity = true;
            }
        }
    }
}
