using Terraria;
using TheStarGodSword.Helpers;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using TheStarGodSword.Content.Buffs;
using Terraria.Graphics.CameraModifiers;
using TheStarGodSword.Content.Projectiles.Melee;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class GodCannonShot : ModProjectile
    {
        private int _targetNPC = -1;
        private bool _hasSplit = false;

        // ai[0] = 层级 (0=主弹, 1=次级, 2=三级)
        // ai[1] = 黑洞尺寸倍率

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 50;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 180;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.6f;
            // 层级越大射弹越小
        }

        public override void AI()
        {
            int tier = (int)Projectile.ai[0];

            // 根据层级调整外观
            if (tier == 0)
            {
                Projectile.scale = 2.5f;
                Projectile.light = 1.2f;
            }
            else if (tier == 1)
            {
                Projectile.scale = 1.5f;
                Projectile.light = 0.8f;
            }
            else
            {
                Projectile.scale = 0.8f;
                Projectile.light = 0.4f;
            }

            // 首次初始化：次生弹缩短存在时间 + 智能免疫期
            if (Projectile.localAI[1] == 0f)
            {
                Projectile.localAI[1] = 1f;
                if (tier >= 1)
                {
                    Projectile.timeLeft = 90 / tier; // tier1=90帧, tier2=45帧
                    // 免疫期：让次生弹有足够时间飞出敌人碰撞框再绕回
                    Projectile.localAI[2] = CountNearbyEnemies(400f) <= 1 ? 20f : 25f;
                }
            }

            // 免疫计时器递减
            if (Projectile.localAI[2] > 0f)
                Projectile.localAI[2]--;

            // 自然消失时也产生黑洞 + 分裂（与命中效果一致）
            if (Projectile.timeLeft <= 1 && !_hasSplit)
            {
                _hasSplit = true;
                float bhSize = Projectile.ai[1];
                Vector2 pos = Projectile.Center;

                if (bhSize > 0f)
                {
                    int bh = Projectile.NewProjectile(Projectile.GetSource_FromThis(), pos, Vector2.Zero,
                        ModContent.ProjectileType<BlackHoleProjectile>(),
                        (int)(Projectile.damage * 1.5f), 5f, Projectile.owner, bhSize);
                }
                // 爆炸粒子
                int expireParticles = tier == 0 ? 60 : tier == 1 ? 30 : 15;
                float expireRadius = tier == 0 ? 200f : tier == 1 ? 120f : 60f;
                for (int i = 0; i < expireParticles; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(expireRadius * 0.3f, expireRadius * 0.3f);
                    Dust.NewDustPerfect(pos, tier == 0 ? DustID.GoldFlame : DustID.Shadowflame,
                        vel, 200, default, 3f - tier).noGravity = true;
                }
                // 分裂次一级射弹（倍率与命中一致）
                if (tier < 2)
                {
                    int splitCount = tier == 0 ? 4 : 3;
                    float splitSpeed = tier == 0 ? 8f : 6f;
                    int splitDamage = (int)(Projectile.damage * (tier == 0 ? 0.15f : 0.1f));
                    int nextTier = tier + 1;
                    float nextBhSize = bhSize * 0.5f;
                    for (int i = 0; i < splitCount; i++)
                    {
                        float angle = MathHelper.TwoPi * i / splitCount + Main.rand.NextFloat(-0.3f, 0.3f);
                        Vector2 vel = angle.ToRotationVector2() * splitSpeed;
                        Vector2 spawnPos = pos + vel * 3f;
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), spawnPos, vel,
                            Type, splitDamage, 3f, Projectile.owner, nextTier, nextBhSize);
                    }
                }
            }

            // 追踪（免疫期内暂停，让次生弹先飞出去）
            if (Projectile.localAI[2] <= 0f && Projectile.localAI[0] % 5 == 0)
                _targetNPC = FindTarget();
            Projectile.localAI[0]++;

            if (_targetNPC >= 0 && _targetNPC < Main.npc.Length)
            {
                NPC target = Main.npc[_targetNPC];
                if (target.active && target.CanBeChasedBy())
                {
                    Vector2 targetDir = target.Center - Projectile.Center;
                    targetDir.Normalize();
                    Vector2 currentDir = Projectile.velocity.SafeNormalize(Vector2.Zero);
                    float angleDiff = targetDir.ToRotation() - currentDir.ToRotation();
                    angleDiff = MathHelper.WrapAngle(angleDiff);
                    float maxTurn = 0.06f + tier * 0.02f; // 越次级追踪越强
                    angleDiff = MathHelper.Clamp(angleDiff, -maxTurn, maxTurn);
                    Vector2 newDir = currentDir.RotatedBy(angleDiff);
                    Projectile.velocity = newDir * Projectile.velocity.Length();
                }
                else _targetNPC = -1;
            }

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            // 粒子（颜色随层级变化）
            Color dustColor = tier == 0 ? Color.Gold : tier == 1 ? Color.HotPink : Color.Purple;
            if (Main.rand.NextBool(tier == 2 ? 3 : 2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    tier == 0 ? DustID.GoldFlame : tier == 1 ? DustID.Ichor : DustID.Shadowflame, 0f, 0f, 0, dustColor, 1.2f);
                d.noGravity = true;
                d.velocity = -Projectile.velocity * 0.03f;
                d.alpha = 80;
            }
        }

        private int FindTarget()
        {
            float maxDist = 900f;
            int closest = -1;
            float best = maxDist * maxDist;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.CanBeChasedBy())
                {
                    float d = Vector2.DistanceSquared(Projectile.Center, n.Center);
                    if (d < best) { best = d; closest = i; }
                }
            }
            return closest;
        }

        private int CountNearbyEnemies(float range)
        {
            int count = 0;
            float rangeSq = range * range;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.CanBeChasedBy() && n.lifeMax > 5)
                {
                    if (Vector2.DistanceSquared(Projectile.Center, n.Center) < rangeSq)
                        count++;
                }
            }
            return count;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (_hasSplit || Projectile.localAI[2] > 0f) return;
            _hasSplit = true;

            int tier = (int)Projectile.ai[0];
            float bhSize = Projectile.ai[1];
            Vector2 pos = target.Center;

            // === 黑洞 ===
            if (bhSize > 0f)
            {
                int bh = Projectile.NewProjectile(Projectile.GetSource_FromThis(), pos, Vector2.Zero,
                    ModContent.ProjectileType<BlackHoleProjectile>(),
                    (int)(hit.Damage * 1.5f), 5f, Projectile.owner, bhSize);
                if (bh >= 0 && bh < Main.projectile.Length)
                {
                    Main.projectile[bh].Center = pos;
                    Main.projectile[bh].velocity = Vector2.Zero;
                }
                // 减益（仅主弹和次级）
                if (tier <= 1)
                    target.AddBuff(ModContent.BuffType<BlackHole>(), (tier == 0 ? 10 : 5) * 60);
            }

            // === 爆炸粒子 ===
            int particleCount = tier == 0 ? 60 : tier == 1 ? 30 : 15;
            float radius = tier == 0 ? 200f : tier == 1 ? 120f : 60f;
            for (int i = 0; i < particleCount; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(radius * 0.3f, radius * 0.3f);
                Dust.NewDustPerfect(pos, tier == 0 ? DustID.GoldFlame : DustID.Shadowflame,
                    vel, 200, default, 3f - tier).noGravity = true;
            }

            // === 分裂：生成次一级射弹（主→4发次级，次级→3发三级，三级不再分裂） ===
            if (tier < 2)
            {
                int splitCount = tier == 0 ? 4 : 3;
                float splitSpeed = tier == 0 ? 8f : 6f;
                int splitDamage = (int)(hit.Damage * (tier == 0 ? 0.15f : 0.1f));
                int nextTier = tier + 1;
                float nextBhSize = bhSize * 0.5f;
                for (int i = 0; i < splitCount; i++)
                {
                    float angle = MathHelper.TwoPi * i / splitCount + Main.rand.NextFloat(-0.3f, 0.3f);
                    Vector2 vel = angle.ToRotationVector2() * splitSpeed;
                    // 出生点偏移，避免藏在敌人体内
                    Vector2 spawnPos = pos + vel * 3f;
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), spawnPos, vel,
                        Type, splitDamage, 3f, Projectile.owner, nextTier, nextBhSize);
                }
            }

            // === 屏幕震动 ===
            float strength = tier == 0 ? 15f : tier == 1 ? 8f : 3f;
            int duration = tier == 0 ? 40 : tier == 1 ? 25 : 10;
            ScreenShake.Add("GodCannon", pos, Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(),
                strength, 12f, duration);

            Projectile.Kill();
        }
        public override bool PreDraw(ref Color lightColor)
        {
            // 外观沿用紫色炮射弹那套（椭圆 + 十字 + 拖尾 + 深色描边），整体偏红
            // 大小比例：GodCannon 的 Projectile.scale 原本就是 2.5 / 1.5 / 0.8（相对 StellarCannon 的 1.0）
            // 所以基准 0.70 也要乘上它 → 主弹 1.75、次级 1.05、三级 0.56（之前误除以 2.5，把主弹缩成了 1×）
            float tierFactor = Projectile.scale;
            if (tierFactor <= 0.01f)
                tierFactor = 1f;

            bool isMain = (int)Projectile.ai[0] == 0;

            OrbVisual.DrawStandalone(Projectile, new OrbStyle
            {
                Scale = 0.70f * tierFactor,
                CrossThicknessScale = 1.5f,
                DarkOutline = true,
                SoftMask = ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbWide").Value,
                // 主射弹：椭圆短轴加宽 1.5 倍 → 离心率更低（更圆）
                // 174x90.45 → 半轴 87/45.2 → e ≈ 0.86（原 174x60.3 → e ≈ 0.94）
                WidthMul = isMain ? 1.5f : 1f,
                HaloColor = new Color(95, 45, 175),
                BodyColor = new Color(150, 80, 235),
                CoreColor = new Color(255, 190, 180),
            });
            return false;
        }

    }
}