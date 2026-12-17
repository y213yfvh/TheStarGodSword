using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 火球炮追踪射弹：追踪最近敌人，命中时生成火球静止射弹。
    /// 射弹自身带一个小火球外观（飞行时持续燃烧）。
    /// </summary>
    public class FireballCannonProjectile : ModProjectile
    {
        private int _targetNPC = -1;
        private FireballEffect _flame;   // 射弹自身的火球外观
        private bool _flameInit;

        // ★ 出膛后先直线飞行 240 像素（≈15 格）再开始追踪
        private const float HomingDistance = 240f;
        private HomingGate _homingGate;

        public override void SetDefaults()
        {
            Projectile.width = 22;
            Projectile.height = 22;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;      // 命中第一个敌人即触发
            Projectile.timeLeft = 300;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.8f;
        }

        public override void AI()
        {
            // 只有飞够 HomingDistance 才解锁追踪；在此之前纯直线飞行
            bool homingUnlocked = _homingGate.IsUnlocked(Projectile.Center, HomingDistance);

            // 每 5 帧重新寻找目标
            if (homingUnlocked && Projectile.localAI[0] % 5 == 0)
                _targetNPC = FindTarget();
            Projectile.localAI[0]++;

            if (homingUnlocked && _targetNPC >= 0 && _targetNPC < Main.npc.Length)
            {
                NPC target = Main.npc[_targetNPC];
                if (target.active && target.CanBeChasedBy())
                {
                    Vector2 targetDir = target.Center - Projectile.Center;
                    targetDir.Normalize();
                    Vector2 currentDir = Projectile.velocity.SafeNormalize(Vector2.Zero);

                    // 平滑转向追踪
                    float angleDiff = MathHelper.WrapAngle(targetDir.ToRotation() - currentDir.ToRotation());
                    angleDiff = MathHelper.Clamp(angleDiff, -0.09f, 0.09f);
                    Projectile.velocity = currentDir.RotatedBy(angleDiff) * Projectile.velocity.Length();
                }
                else
                {
                    _targetNPC = -1;
                }
            }

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            // 射弹自身的小火球外观：跟随射弹飞行
            if (!_flameInit)
            {
                _flameInit = true;
                _flame = new FireballEffect
                {
                    Position = Projectile.Center,
                    Radius = 35f,       // 小火球
                    Lifetime = 0,       // 无限，跟随射弹
                    RingCount = 5,
                };
            }
            _flame.Position = Projectile.Center;
            _flame.Update();

            // 火焰尾迹粒子
            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Torch, 0f, 0f, 0, default, 1.4f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.alpha = 100;
            }
            Lighting.AddLight(Projectile.Center, 1f, 0.4f, 0.1f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            SpawnFireball(target.Center);
            Projectile.Kill();
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            SpawnFireball(Projectile.Center);
            Projectile.Kill();
            return false;
        }

        //public override bool PreDraw(ref Color lightColor)
        //{
        //    _flame?.Draw();
        //    return false; // 不绘制本体贴图，只画火球外观
        //}

        /// <summary>命中点生成：火球静止射弹（外观 + 伤害一体），造成部分伤害持续灼烧</summary>
        private void SpawnFireball(Vector2 center)
        {
            int damage = (int)(Projectile.damage * 0.6f);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero,
                ModContent.ProjectileType<FireballDamageProjectile>(), damage, Projectile.knockBack * 0.5f, Projectile.owner);
        }

        /// <summary>寻找最近的敌对 NPC</summary>
        private int FindTarget()
        {
            int closest = -1;
            float closestDist = 600f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.friendly) continue;
                float dist = Vector2.Distance(Projectile.Center, npc.Center);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = npc.whoAmI;
                }
            }
            return closest;
        }
    }
}
