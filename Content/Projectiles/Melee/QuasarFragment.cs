using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 类星体碎片 —— 明亮白金色小射弹，替换暗色星星
    /// </summary>
    public class QuasarFragment : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 3;
            Projectile.timeLeft = 60;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 3;
            Projectile.aiStyle = -1;
            Projectile.light = 0.8f;
        }

        public override void AI()
        {
            // 到达目标点即销毁
            if (Projectile.ai[0] != 0f || Projectile.ai[1] != 0f)
            {
                Vector2 target = new Vector2(Projectile.ai[0], Projectile.ai[1]);
                if (Vector2.Distance(Projectile.Center, target) < 24f)
                {
                    for (int i = 0; i < 4; i++)
                        Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                            DustID.YellowStarDust, 0f, 0f, 0, default, 1f).noGravity = true;
                    Projectile.Kill();
                    return;
                }
            }

            // 稀疏金色尾迹
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.YellowStarDust, 0f, 0f, 40, default, 1f);
                d.noGravity = true;
                d.velocity = -Projectile.velocity * 0.05f;
            }

            // 偶尔白色闪光
            if (Main.rand.NextBool(8))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.WhiteTorch, 0f, 0f, 0, default, 0.8f);
                d.noGravity = true;
                d.velocity = -Projectile.velocity * 0.05f;
            }

            Projectile.rotation = Projectile.velocity.ToRotation();
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            for (int i = 0; i < 5; i++)
            {
                Dust d = Dust.NewDustDirect(target.position, target.width, target.height,
                    DustID.YellowStarDust, 0f, 0f, 0, default, 1.5f);
                d.noGravity = true;
            }
        }
    }
}
