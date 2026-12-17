using Microsoft.Xna.Framework.Graphics;
using Terraria;
using TheStarGodSword.Helpers;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StellarCannonProjectile : ModProjectile
    {
        private int _targetNPC = -1;
        private bool _hasSplit = false;
        private bool _exploded = false;

        // ★ 出膛后先直线飞行 240 像素（≈15 格）再开始追踪
        private const float HomingDistance = 240f;
        private HomingGate _homingGate;

        // ★ 爆裂半径：与 SpawnExplosion 里粒子的扩散半径共用同一个常量，
        //   保证"看到的爆炸有多大"和"实际打到的范围有多大"完全一致。
        private const float ExplosionRadius = 200f;

        // ★ 溅射伤害比例：直接命中的一半（走常规伤害路线，防御/减伤/暴击都会正常结算）
        private const float ExplosionDamageRatio = 0.5f;

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 50;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            // ★ 存活时间：180 帧 = 3 秒（原 120 帧 = 2 秒）。
            //   这发弹体只在"打空"时才靠 timeLeft 消失，延长后远程/绕圈追怪更从容。
            Projectile.timeLeft = 180;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.6f;
        }

        public override void AI()
        {
            // 只有飞够 HomingDistance 才解锁追踪；在此之前纯直线飞行
            bool homingUnlocked = _homingGate.IsUnlocked(Projectile.Center, HomingDistance);

            if (homingUnlocked && Projectile.localAI[0] % 5 == 0)
            {
                _targetNPC = FindTarget();
            }
            Projectile.localAI[0]++;

            if (homingUnlocked && _targetNPC >= 0 && _targetNPC < Main.npc.Length)
            {
                NPC target = Main.npc[_targetNPC];
                if (target.active && target.CanBeChasedBy())
                {
                    Vector2 targetDir = target.Center - Projectile.Center;
                    targetDir.Normalize();
                    Vector2 currentDir = Projectile.velocity.SafeNormalize(Vector2.Zero);

                    float angleDiff = targetDir.ToRotation() - currentDir.ToRotation();
                    angleDiff = MathHelper.WrapAngle(angleDiff);
                    float maxTurn = 0.08f;
                    angleDiff = MathHelper.Clamp(angleDiff, -maxTurn, maxTurn);

                    Vector2 newDir = currentDir.RotatedBy(angleDiff);
                    float speed = Projectile.velocity.Length();
                    Projectile.velocity = newDir * speed;
                }
                else
                {
                    _targetNPC = -1;
                }
            }

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Shadowflame, 0f, 0f, 0, default, 1.2f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.alpha = 80;
            }
            if (Main.rand.NextBool(5))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.PurpleCrystalShard, 0f, 0f, 0, default, 0.8f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.03f;
                dust.alpha = 60;
            }

            Lighting.AddLight(Projectile.Center, 0.3f, 0.1f, 0.5f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // ★ 同一帧里弹体会对每个重叠敌人都回调一次 OnHitNPC。
            //   爆炸只能结算一次：否则 N 只怪会触发 N 次爆裂，敌人互相溅射成 N² 伤害。
            if (_exploded)
                return;

            _exploded = true;

            // 屏幕震动：走统一入口。群怪时弹体会在一帧里对每个重叠敌人各回调一次，
            // ScreenShake 保证"同帧同来源只放一发"，不会再按敌人数量叠加。
            ScreenShake.Add("StellarCannon", target.Center,
                (target.Center - Main.player[Projectile.owner].Center).SafeNormalize(Vector2.Zero),
                3.0f, 12f, 20);

            // ★ 爆裂粒子效果（命中时的华丽大爆炸）
            SpawnExplosion(target.Center);

            // ★ 真实范围伤害：以命中点为圆心、ExplosionRadius 为半径
            Explode(target);

            // 分裂
            Split(Projectile.Center);
            Projectile.Kill();
        }

        /// <summary>
        /// 爆炸溅射伤害。
        ///
        /// 半径与粒子一致（ExplosionRadius），判定用"圆心到敌人碰撞盒"的距离，
        /// 而不是到敌人中心点 —— 否则大体型 Boss（毁灭者、月总）明明被爆炸糊了一脸，
        /// 却因为中心点远在半径之外而吃不到伤害。
        ///
        /// 走 <see cref="Player.ApplyDamageToNPC"/> 而不是直接 StrikeNPC：
        /// 防御、各类减伤、伤害波动、暴击判定、on-hit 钩子、联机同步都会正常生效。
        /// </summary>
        private void Explode(NPC directTarget)
        {
            Player owner = Main.player[Projectile.owner];
            int splashDamage = (int)(Projectile.damage * ExplosionDamageRatio);
            if (splashDamage < 1)
                splashDamage = 1;

            Vector2 center = directTarget.Center;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];

                // 直接命中的那只已经吃过全额伤害了，不重复结算
                if (i == directTarget.whoAmI)
                    continue;
                if (!npc.active || !npc.CanBeChasedBy())
                    continue;

                float reach = ExplosionRadius + MathHelper.Max(npc.width, npc.height) * 0.5f;
                if (Vector2.Distance(npc.Center, center) > reach)
                    continue;

                int hitDirection = npc.Center.X < center.X ? -1 : 1;
                owner.ApplyDamageToNPC(npc, splashDamage, Projectile.knockBack * 0.5f,
                    hitDirection, crit: false, DamageClass.Ranged, damageVariation: true);
            }
        }

        public override void OnKill(int timeLeft)
        {
            if (!_hasSplit)
            {
                Split(Projectile.Center);
            }
        }

        // ★ 爆裂粒子效果
        // ★ 爆裂粒子效果（扩大范围，增加中心密度）
        // ★ 爆裂粒子效果（半径扩大一倍）
        private void SpawnExplosion(Vector2 center)
        {
            // ★ 范围扩大一倍：从 100f 提升到 200f（与 AOE 判定共用 ExplosionRadius）
            float explosionRadius = ExplosionRadius;

            // 大量暗紫色爆裂粒子（数量增加）
            for (int i = 0; i < 60; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(explosionRadius, explosionRadius);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Shadowflame, 0f, 0f, 0, default, 2.8f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(6f, 12f); // 速度提升，适应更大范围
                dust.alpha = 40;
            }

            // 亮紫色闪光粒子
            for (int i = 0; i < 30; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(explosionRadius * 0.7f, explosionRadius * 0.7f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.PurpleCrystalShard, 0f, 0f, 0, default, 2f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(5f, 9f);
                dust.alpha = 20;
            }

            // 中心白色高亮粒子
            for (int i = 0; i < 25; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(25f, 25f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Electric, 0f, 0f, 0, default, 1.5f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(3f, 6f);
                dust.alpha = 10;
            }

            // 环形冲击波（范围扩大）
            for (int i = 0; i < 32; i++)
            {
                float angle = i * MathHelper.TwoPi / 32;
                float radius = 70f; // 从45f提升到70f
                Vector2 pos = center + new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * radius;
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Shadowflame, 0f, 0f, 0, default, 2.2f);
                dust.noGravity = true;
                dust.velocity = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * 12f;
                dust.alpha = 50;
            }
        }

        private void Split(Vector2 center)
        {
            if (_hasSplit) return;
            _hasSplit = true;

            int count = Main.rand.Next(6, 8);
            float speed = Main.rand.NextFloat(7f, 11f);
            int damage = (int)(Projectile.damage * 0.7f);

            for (int i = 0; i < count; i++)
            {
                float angle = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 velocity = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * speed;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, velocity,
                    ModContent.ProjectileType<StellarCannonSecondary>(), damage, Projectile.knockBack * 0.6f, Projectile.owner);
            }

            // 保留少量分裂粒子（但已被爆裂覆盖，可减少）
            for (int i = 0; i < 5; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(20f, 20f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Shadowflame, 0f, 0f, 0, default, 1.5f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(1f, 3f);
                dust.alpha = 80;
            }
        }

        private int FindTarget()
        {
            int closest = -1;
            float closestDist = 500f;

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
        public override bool PreDraw(ref Color lightColor)
        {
            // 不用反色了：和 StarShoot 同一套正常加法光弹，改成更深的紫色（不透明度与 StarShoot 相同）
            OrbVisual.DrawStandalone(Projectile, new OrbStyle
            {
                Scale = 0.70f,
                CrossThicknessScale = 1.5f,
                DarkOutline = true,
                SoftMask = ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbWide").Value,
                HaloColor = new Color(95, 45, 175),
                BodyColor = new Color(150, 80, 235),
                CoreColor = new Color(175, 105, 255),
            });
            return false;
        }

    }
}