using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StarShootMagic : ModProjectile
    {
        private int TargetNPC
        {
            get => (int)Projectile.ai[0] - 1;
            set => Projectile.ai[0] = value + 1;
        }

        private bool HasHitTarget
        {
            get => Projectile.localAI[1] == 1f;
            set => Projectile.localAI[1] = value ? 1f : 0f;
        }

        // ★ 出膛后先直线飞行 200 像素（≈12.5 格）再开始追踪
        private const float HomingDistance = 200f;
        private HomingGate _homingGate;

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.scale = 0.5f;
            Projectile.alpha = 0;
            Projectile.light = 1f;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 3;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.timeLeft = 300;
            Projectile.tileCollide = true;
            Projectile.aiStyle = -1;
        }

        public override void AI()
        {
            if (!HasHitTarget)
            {
                // 只有飞够 HomingDistance 才解锁追踪；在此之前纯直线飞行
                bool homingUnlocked = _homingGate.IsUnlocked(Projectile.Center, HomingDistance);

                if (homingUnlocked && Projectile.localAI[0] % 10 == 0)
                {
                    NPC target = FindClosestNPC(600f);
                    TargetNPC = target != null ? target.whoAmI : -1;
                }
                Projectile.localAI[0]++;

                if (homingUnlocked && TargetNPC >= 0 && TargetNPC < Main.npc.Length)
                {
                    NPC target = Main.npc[TargetNPC];
                    if (target.active && target.CanBeChasedBy())
                    {
                        float distanceToTarget = Vector2.Distance(Projectile.Center, target.Center);
                        
                        // 1. 距离太远则放弃
                        if (distanceToTarget > 400f)
                        {
                            TargetNPC = -1;
                        }
                        else
                        {
                            Vector2 targetDir = target.Center - Projectile.Center;
                            targetDir.Normalize();
                            Vector2 currentDir = Projectile.velocity.SafeNormalize(Vector2.Zero);
                            float angleDiff = targetDir.ToRotation() - currentDir.ToRotation();
                            angleDiff = MathHelper.WrapAngle(angleDiff);

                            // 2. 根据距离动态调整转弯速度
                            float maxTurn;
                            if (distanceToTarget < 120f) // 近距离时柔和转向，防止绕圈
                                maxTurn = 0.08f;
                            else if (distanceToTarget < 250f) // 中距离适中
                                maxTurn = 0.15f;
                            else // 远距离快速转向
                                maxTurn = 0.25f;

                            // 3. 角度差很小时直接锁定，防止抖动
                            if (System.Math.Abs(angleDiff) < 0.08f)
                            {
                                Projectile.velocity = targetDir * Projectile.velocity.Length();
                            }
                            else
                            {
                                angleDiff = MathHelper.Clamp(angleDiff, -maxTurn, maxTurn);
                                Vector2 newDir = currentDir.RotatedBy(angleDiff);
                                Projectile.velocity = newDir * Projectile.velocity.Length();
                            }

                            // 4. 非常近时直接冲向目标并减速
                            if (distanceToTarget < 60f)
                            {
                                Projectile.velocity = targetDir * MathHelper.Lerp(Projectile.velocity.Length(), 6f, 0.1f);
                            }
                        }
                    }
                    else
                    {
                        TargetNPC = -1;
                    }
                }
            }

            // 贴图旋转：尖头朝左（180度）
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.Pi;

            // 粒子效果（进一步降低密度）
            if (Main.rand.NextBool(40)) // 1/20概率
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Terra, 0f, 0f, 0, default, 1.2f);

            if (Main.rand.NextBool(40))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Smoke, 0f, 0f, 0, default, 0.8f);
                dust.noGravity = true;
            }
        }

        private NPC FindClosestNPC(float maxDistance)
        {
            NPC closest = null;
            float closestDist = maxDistance;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.CanBeChasedBy() && !npc.friendly)
                {
                    float dist = Vector2.Distance(Projectile.Center, npc.Center);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        closest = npc;
                    }
                }
            }
            return closest;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            for (int i = 0; i < 5; i++)
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Terra, 0f, 0f, 0, default, 1.2f);
            return true;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!HasHitTarget)
            {
                HasHitTarget = true;
                TargetNPC = -1;
            }

            for (int i = 0; i < 5; i++)
                Dust.NewDust(target.position, target.width, target.height,
                    DustID.FireworksRGB, 0f, 0f, 0, default, 1.5f);
        }
        public override bool PreDraw(ref Color lightColor)
        {
            StarShootVisual.Draw(Projectile);
            return false;
        }

    }
}