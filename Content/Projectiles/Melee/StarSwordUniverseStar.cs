using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarSwordUniverseStar : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 5;
            Projectile.timeLeft = 90;
            Projectile.tileCollide = false; // 穿墙
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 3;
            Projectile.aiStyle = -1;
            Projectile.light = 0.4f;
        }

        public override void AI()
        {
            // 如果设置了目标点（通过 ai[0] 和 ai[1] 存储），检查距离，如果足够近则销毁
            if (Projectile.ai[0] != 0f || Projectile.ai[1] != 0f)
            {
                Vector2 target = new Vector2(Projectile.ai[0], Projectile.ai[1]);
                float distance = Vector2.Distance(Projectile.Center, target);
                if (distance < 30f) // 到达黑洞附近
                {
                    // 生成爆炸粒子
                    for (int i = 0; i < 6; i++)
                        Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                            DustID.Shadowflame, 0f, 0f, 0, default, 1.2f);
                    Projectile.Kill();
                    return;
                }
            }

            // 尾迹粒子
            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Shadowflame, 0f, 0f, 0, default, 1.2f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.fadeIn = 0.5f;

                if (Main.rand.NextBool(4))
                {
                    Dust purple = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                        DustID.PurpleCrystalShard, 0f, 0f, 0, default, 0.8f);
                    purple.noGravity = true;
                    purple.velocity = -Projectile.velocity * 0.08f;
                }
            }

            Projectile.rotation = Projectile.velocity.ToRotation();
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            for (int i = 0; i < 8; i++)
                Dust.NewDustDirect(target.position, target.width, target.height,
                    DustID.Shadowflame, 0f, 0f, 0, default, 1.5f).noGravity = true;
        }
    }
}