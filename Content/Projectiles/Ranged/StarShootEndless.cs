using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StarShootEndless : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 4;
            Projectile.width = 15;
            Projectile.height = 8;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 4;
            Projectile.timeLeft = 240;
            Projectile.tileCollide = true;
            Projectile.aiStyle = -1;           // 完全自定义，禁用原版AI
            Projectile.light = 0.7f;
            Projectile.scale = 0.6f;
        }

        public override void AI()
        {
            // 只做旋转，不修改速度
            Projectile.rotation = Projectile.velocity.ToRotation()+ MathHelper.PiOver2 * 2;;
            // 可选：添加一点发光粒子
            if (Main.rand.NextBool(40))
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Vortex, 0f, 0f, 0, default, 1f);
        }
        public override bool PreDraw(ref Color lightColor)
        {
            StarShootVisual.Draw(Projectile);
            return false;
        }

    }
}