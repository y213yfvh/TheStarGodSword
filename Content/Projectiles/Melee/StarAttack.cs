using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarAttack : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 36;
            Projectile.height = 36;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.tileCollide = false;   // 穿墙
            Projectile.penetrate = 3;
            Projectile.timeLeft = 25;          // 1秒后消失
            Projectile.alpha = 255;             // 初始完全透明
            Projectile.light = 0.7f;
            Projectile.usesLocalNPCImmunity = true;  // 启用独立无敌帧
            Projectile.localNPCHitCooldown = 5;     // 每个敌人的冷却时间（帧）
        }

        public override void AI()
        {
            // 坠落效果（初始速度由生成方设定，此处保底）
            if (Projectile.velocity.Y == 0f && Projectile.velocity.X == 0f)
                Projectile.velocity.Y = 60f;

            // 逐渐显示
            if (Projectile.alpha > 0)
                Projectile.alpha -= 51;

            // 产生灰尘特效
            if (Main.rand.NextBool(2))
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Flare, 0f, 0f, 0, default, 1f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 击中时产生爆炸效果（可选）
            for (int i = 0; i < 10; i++)
                Dust.NewDust(target.position, target.width, target.height, DustID.Torch, 0f, 0f, 0, default, 1.5f);
        }
    }
}