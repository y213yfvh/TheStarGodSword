using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using System;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 火星溅射 —— 喷火时随机迸发的星辉火屑，直线穿透
    /// </summary>
    public class MarsFlameSpark : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 10;                 // 穿透 10 个敌人
            Projectile.tileCollide = true;
            Projectile.timeLeft = 40;
            Projectile.extraUpdates = 1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 15;
            Projectile.light = 0.5f;
        }

        public override void AI()
        {
            // 缓慢减速
            Projectile.velocity *= 0.987f;

            Projectile.rotation = Projectile.velocity.ToRotation();

            // 小粒子尾迹
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(
                    Projectile.Center - Projectile.velocity * 0.5f,
                    DustID.YellowStarDust,
                    -Projectile.velocity * 0.1f,
                    80, default, 1f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 每穿透一个伤害 -5%
            Projectile.damage = (int)(Projectile.damage * 0.95f);
            // 短暂点燃
            target.AddBuff(BuffID.OnFire3, 120);
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.Kill();
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 4; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center,
                    DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(2f, 2f),
                    80, default, 1f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;

            // 光晕
            Color glow = new Color(255, 140, 30, 100);
            Main.EntitySpriteDraw(tex,
                Projectile.Center - Main.screenPosition, null,
                glow * 0.5f, Projectile.rotation, origin,
                1.6f, SpriteEffects.None, 0);

            // 白热核心
            Main.EntitySpriteDraw(tex,
                Projectile.Center - Main.screenPosition, null,
                Color.White, Projectile.rotation, origin,
                0.8f, SpriteEffects.None, 0);

            return false;
        }
    }
}
