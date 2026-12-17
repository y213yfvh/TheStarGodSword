using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StarShoot : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 5;
            Projectile.width = 10;
            Projectile.height = 5;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 2;
            Projectile.timeLeft = 240;
            Projectile.tileCollide = true;
            Projectile.aiStyle = -1;           // 完全自定义，禁用原版AI
            Projectile.light = 0.5f;
            Projectile.scale = 0.5f;
        }

        public override void AI()
        {
            // 只做旋转，不修改速度
            Projectile.rotation = Projectile.velocity.ToRotation()+ MathHelper.PiOver2 * 2;;
            // 可选：添加一点发光粒子
            if (Main.rand.NextBool(20))
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Terra, 0f, 0f, 0, default, 1f);
        }
        public override bool PreDraw(ref Color lightColor)
        {
            StarShootVisual.Draw(Projectile);
            return false;
        }

    }
}