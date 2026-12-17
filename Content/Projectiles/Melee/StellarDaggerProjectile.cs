using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StellarDaggerProjectile : ModProjectile
    {
        private int _bounceCount;
        private const int MaxBounces = 5;
        private bool _hasHitFirst;
        private const float _gravity = 0.12f;
        private bool _hasScattered;

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 300;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 15;
            Projectile.aiStyle = -1;
            Projectile.light = 0.5f;
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            // ai[0]=1 表示散射出来的子射弹，跳过追踪和散射
            if (Projectile.ai[0] == 1f)
            {
                _hasScattered = true;
                _hasHitFirst = true;
            }
        }

        public override void AI()
        {
            // 抛物线重力
            Projectile.velocity.Y += _gravity;

            // 首次命中前追踪最近敌人
            if (!_hasHitFirst)
            {
                NPC target = FindClosestTarget();
                if (target != null)
                {
                    Vector2 toTarget = target.Center - Projectile.Center;
                    float desiredAngle = toTarget.ToRotation();
                    float currentAngle = Projectile.velocity.ToRotation();
                    float diff = MathHelper.WrapAngle(desiredAngle - currentAngle);
                    float maxTurn = 0.03f;
                    diff = MathHelper.Clamp(diff, -maxTurn, maxTurn);
                    float speed = Projectile.velocity.Length();
                    Projectile.velocity = (currentAngle + diff).ToRotationVector2() * speed;
                }
            }

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;

            // 粒子拖尾
            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 1f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.alpha = 120;
            }
            Lighting.AddLight(Projectile.Center, 0.8f, 0.6f, 0.2f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 首次命中 → 散射子射弹
            if (!_hasScattered)
            {
                _hasScattered = true;
                _hasHitFirst = true;
                SpawnScatterProjectiles(target.Center);
                SpawnHitEffect(target.Center, large: true);
            }
            else
            {
                SpawnHitEffect(target.Center, large: false);
            }

            // 弹射次数上限
            _bounceCount++;
            if (_bounceCount >= MaxBounces)
            {
                Projectile.Kill();
                return;
            }

            // 寻找下一个目标（优先除当前外的敌人）
            NPC nextTarget = FindNextTarget(target) ?? target;

            // 从当前目标位置弹射出发
            Projectile.Center = target.Center;
            Vector2 dir = (nextTarget.Center - Projectile.Center).SafeNormalize(Vector2.UnitY);
            float spread = Main.rand.NextFloat(0.2f, 0.4f) * (Main.rand.NextBool() ? 1 : -1);
            dir = dir.RotatedBy(spread);
            float speed = Main.rand.NextFloat(14f, 18f);
            Projectile.velocity = dir * speed;

            // 弹射特效
            for (int i = 0; i < 12; i++)
            {
                Vector2 pos = target.Center + Main.rand.NextVector2Circular(20f, 20f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Electric, 0f, 0f, 0, default, 1.2f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(2f, 4f);
                dust.alpha = 60;
            }

            Projectile.netUpdate = true;
        }

        // 散射 3~5 个同类子射弹
        private void SpawnScatterProjectiles(Vector2 center)
        {
            int count = Main.rand.Next(3, 6);
            int damage = (int)(Projectile.damage * 0.4f);

            for (int i = 0; i < count; i++)
            {
                float angle = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 vel = angle.ToRotationVector2() * Main.rand.NextFloat(6f, 10f);

                int idx = Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, vel,
                    Type, damage, Projectile.knockBack * 0.5f, Projectile.owner, ai0: 1f);
            }
        }

        private NPC FindClosestTarget()
        {
            NPC closest = null;
            float closestDist = 500f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy()) continue;
                float d = Vector2.Distance(Projectile.Center, npc.Center);
                if (d < closestDist) { closestDist = d; closest = npc; }
            }
            return closest;
        }

        private NPC FindNextTarget(NPC current)
        {
            NPC closest = null;
            float closestDist = 800f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc == current || !npc.CanBeChasedBy()) continue;
                float d = Vector2.Distance(Projectile.Center, npc.Center);
                if (d < closestDist) { closestDist = d; closest = npc; }
            }
            return closest;
        }

        private static void SpawnHitEffect(Vector2 center, bool large)
        {
            int count = large ? 20 : 8;
            float scale = large ? 1.8f : 1.2f;
            float radius = large ? 30f : 15f;
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(radius, radius);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.GoldFlame, 0f, 0f, 0, default, scale);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(2f, 4f);
                dust.alpha = large ? 60 : 100;
            }
        }

        public override void OnKill(int timeLeft) { }
    }
}