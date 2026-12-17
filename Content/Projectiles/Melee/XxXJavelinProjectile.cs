using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using System;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 未知标枪弹幕 —— 飞行 → 扎入敌人 → DOT伤害，满员时引爆结算残留伤害
    /// 粒子风格：宇宙主题
    /// </summary>
    public class XxXJavelinProjectile : ModProjectile
    {
        private const int MaxStickPerNPC = 12;       // 每只敌人最多扎入数量
        private const int StuckLifetime = 600;        // 扎入后存活时间（10秒）
        private const int DotInterval = 15;           // DoT 间隔帧数
        private const float DotDamageRatio = 0.2f;    // 每跳 DoT = 标枪伤害 × 该系数（原 0.1，已翻倍）
        private const float Gravity = 0.15f;          // 飞行时重力
        private const int RestoreDelay = 36;          // 突变后还原延迟（0.3秒，extraUpdates=1 下 36 tick）

        // ai[0]: 0=飞行, 1=扎入
        // ai[1]: 扎入时 = 目标NPC索引
        // ai[2]: 飞行时 = 飘忽计时器
        private ref float State => ref Projectile.ai[0];
        private ref float TargetNPC => ref Projectile.ai[1];
        private ref float ErraticTimer => ref Projectile.ai[2];
        private ref float StuckTimer => ref Projectile.localAI[0];
        private ref float DotTimer => ref Projectile.localAI[1];
        // 飘忽运动相关（类字段，不需网络同步）
        private float _restoreTimer;
        private float _preBurstSpeed;
        private float _preBurstAngle;

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.timeLeft = 300;
            Projectile.extraUpdates = 1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = DotInterval;
        }

        public override void AI()
        {
            if (State == 0f)
                FlyingAI();
            else
                StuckAI();
        }

        /// <summary>飞行阶段 —— 飘忽不定的运动 + 宇宙粒子尾迹</summary>
        private void FlyingAI()
        {
            // 速度还原倒计时
            if (_restoreTimer > 0f)
            {
                _restoreTimer--;
                if (_restoreTimer <= 0f)
                {
                    // 还原突变前的速度和方向
                    Projectile.velocity = new Vector2(_preBurstSpeed, 0f).RotatedBy(_preBurstAngle);
                }
            }

            // 飘忽不定：每 15~45 帧随机突变速度
            ErraticTimer--;
            if (ErraticTimer <= 1f)
            {
                // 保存突变前速度
                _preBurstSpeed = Projectile.velocity.Length();
                _preBurstAngle = Projectile.velocity.ToRotation();

                // 随机加速/减速因子：0.35x ~ 2.3x
                float burst = Main.rand.NextFloat(0.35f, 2.3f);
                Projectile.velocity *= burst;

                // 0.3 秒后还原
                _restoreTimer = RestoreDelay;

                // 下一次突变的间隔（帧）
                ErraticTimer = Main.rand.Next(15, 46);

                // 突变时产生粒子爆发
                for (int i = 0; i < 4; i++)
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Center,
                        DustID.PurpleTorch, -Projectile.velocity * Main.rand.NextFloat(0.1f, 0.3f),
                        100, CosmicColor(), 1.8f);
                    d.noGravity = true;
                }
            }

            // 重力（在突变后施加，保持自然下落）
            Projectile.velocity.Y += Gravity;

            // 旋转朝向速度方向
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2 * 3 / 2;

            // 宇宙粒子尾迹
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center - Projectile.velocity * 0.3f,
                    DustID.PurpleTorch, -Projectile.velocity * 0.1f, 100, CosmicColor(), 1.2f);
                d.noGravity = true;
            }
        }

        /// <summary>扎入阶段 —— 跟随NPC，持续造成宇宙主题伤害</summary>
        private void StuckAI()
        {
            int npcIndex = (int)TargetNPC;
            if (npcIndex < 0 || npcIndex >= Main.npc.Length)
            {
                Projectile.Kill();
                return;
            }

            NPC npc = Main.npc[npcIndex];
            if (!npc.active || npc.life <= 0)
            {
                Projectile.Kill();
                return;
            }

            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = DotInterval;

            Projectile.Center = npc.Center + Projectile.velocity;
            Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2 / 2;

            DotTimer++;
            StuckTimer++;

            if (DotTimer >= DotInterval)
            {
                DotTimer = 0f;

                // 汇总该 NPC 身上所有标枪的 DOT，合并为一次伤害数字
                int totalDamage = 0;
                int myType = ModContent.ProjectileType<XxXJavelinProjectile>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p.active && p.type == myType && p.ai[0] == 1f && (int)p.ai[1] == npcIndex)
                    {
                        int dmg = (int)(p.localAI[2] * DotDamageRatio);
                        if (dmg < 1) dmg = 1;
                        totalDamage += dmg;
                        p.localAI[1] = 0f;
                    }
                }

                if (totalDamage > 0)
                {
                    NPC.HitInfo hit = new NPC.HitInfo()
                    {
                        Damage = totalDamage,
                        Knockback = 0f,
                        HitDirection = Projectile.Center.X < npc.Center.X ? 1 : -1
                    };
                    npc.StrikeNPC(hit);
                    if (Main.netMode != NetmodeID.SinglePlayer)
                        NetMessage.SendStrikeNPC(npc, hit);
                }
            }

            // 宇宙粒子：扎入处持续发光
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch,
                    Vector2.Zero, 100, CosmicColor(), 0.9f);
                d.noGravity = true;
            }

            // 超时销毁
            if (StuckTimer >= StuckLifetime)
                Projectile.Kill();
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (State != 0f) return;

            int count = CountJavelinsInNPC(target);
            if (count >= MaxStickPerNPC)
            {
                // 满员：引爆所有已有标枪，结算剩余伤害
                BurstAllJavelins(target);
                // 继续扎入新标枪
            }

            // 切换到扎入状态
            State = 1f;
            TargetNPC = target.whoAmI;
            StuckTimer = 0f;
            DotTimer = 0f;

            Projectile.localAI[2] = Projectile.damage;
            Projectile.damage = 0;

            Projectile.velocity = Projectile.Center - target.Center;

            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.timeLeft = StuckLifetime + 10;

            // 宇宙粒子爆发
            for (int i = 0; i < 15; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch,
                    Main.rand.NextVector2Circular(5f, 5f), 150, CosmicColor(), 1.8f);
                d.noGravity = true;
            }
            for (int i = 0; i < 8; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.BlueTorch,
                    Main.rand.NextVector2Circular(3f, 3f), 150, new Color(100, 180, 255), 1.4f);
                d.noGravity = true;
            }
        }

        /// <summary>
        /// 引爆目标身上所有未知标枪，一次性结算剩余伤害
        /// 每个标枪的残留伤害 = 剩余DOT次数 × 每次伤害
        /// </summary>
        private void BurstAllJavelins(NPC target)
        {
            int totalBurstDamage = 0;
            int myType = ModContent.ProjectileType<XxXJavelinProjectile>();

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.type == myType && p.ai[0] == 1f && (int)p.ai[1] == target.whoAmI)
                {
                    // 计算剩余 DOT 次数
                    float remainingTime = StuckLifetime - p.localAI[0]; // 剩余帧数
                    int remainingTicks = (int)(remainingTime / DotInterval);
                    if (remainingTicks < 1) remainingTicks = 1;

                    int remainingDamage = (int)(p.localAI[2] * DotDamageRatio) * remainingTicks;
                    if (remainingDamage < 1) remainingDamage = 1;
                    totalBurstDamage += remainingDamage;

                    // 销毁旧标枪
                    p.Kill();
                }
            }

            // 结算额外伤害修正：+100%（原为 ×1.8，因改走常规路线会被防御/减伤吃掉一部分，故上调）
            totalBurstDamage = (int)(totalBurstDamage * 2f);

            // 一次性造成总爆发伤害：走常规伤害路线
            // 防御 / 各类减伤(含 ModifyIncomingHit) / 伤害波动 / 暴击 / on-hit 钩子 / 联机同步 全部生效
            if (totalBurstDamage > 0)
            {
                Player owner = Main.player[Projectile.owner];
                int burstDirection = target.Center.X < owner.Center.X ? 1 : -1;

                // ApplyDamageToNPC 要求传入"未经修改的原始伤害"，正好就是上面汇总出来的数值；
                // 它内部会走完 GetIncomingStrikeModifiers → ToHitInfo → StrikeNPCDirect，
                // 自带联机同步，所以不要再手动调用 NetMessage.SendStrikeNPC。
                owner.ApplyDamageToNPC(target, totalBurstDamage, 4f, burstDirection,
                    crit: false, DamageClass.Melee, damageVariation: true);

                // 施加黑洞 debuff，30 秒
                int buffType = ModContent.BuffType<Buffs.BlackHole>();
                target.AddBuff(buffType, 1800);

                // 爆炸特效：中心闪光 + 扩散环
                for (int i = 0; i < 50; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(12f, 12f);
                    Dust d = Dust.NewDustPerfect(target.Center, DustID.PurpleTorch, vel, 200, CosmicColor(), 3.5f);
                    d.noGravity = true;
                }
                for (int i = 0; i < 35; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(10f, 10f);
                    Dust d = Dust.NewDustPerfect(target.Center, DustID.BlueTorch, vel, 200, new Color(80, 160, 255), 3.0f);
                    d.noGravity = true;
                }
                for (int i = 0; i < 20; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(7f, 7f);
                    Dust d = Dust.NewDustPerfect(target.Center, DustID.WhiteTorch, vel, 180, Color.White, 2.5f);
                    d.noGravity = true;
                }

                // 原爆炸粒子
                for (int i = 0; i < 30; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(8f, 8f);
                    Dust d = Dust.NewDustPerfect(target.Center, DustID.PurpleTorch, vel, 200, CosmicColor(), 2.5f);
                    d.noGravity = true;
                }
                for (int i = 0; i < 20; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(6f, 6f);
                    Dust d = Dust.NewDustPerfect(target.Center, DustID.BlueTorch, vel, 200, new Color(80, 160, 255), 2.0f);
                    d.noGravity = true;
                }
                for (int i = 0; i < 10; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(4f, 4f);
                    Dust d = Dust.NewDustPerfect(target.Center, DustID.WhiteTorch, vel, 150, Color.White, 1.5f);
                    d.noGravity = true;
                }
            }
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 10; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch,
                    Main.rand.NextVector2Circular(3f, 3f), 100, CosmicColor(), 1.4f);
                d.noGravity = true;
            }
        }

        private int CountJavelinsInNPC(NPC target)
        {
            int count = 0;
            int myType = ModContent.ProjectileType<XxXJavelinProjectile>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.type == myType && p.ai[0] == 1f && (int)p.ai[1] == target.whoAmI)
                    count++;
            }
            return count;
        }

        /// <summary>宇宙主题颜色（深紫到蓝紫渐变）</summary>
        private static Color CosmicColor()
        {
            float t = (float)Math.Sin(Main.GlobalTimeWrappedHourly * 3f) * 0.5f + 0.5f;
            return Color.Lerp(new Color(140, 60, 220), new Color(60, 120, 255), t);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;

            // 宇宙光效：紫蓝渐变发光
            Color glow = CosmicColor() * 0.8f;
            glow.A = 100;
            float glowScale = 1.4f;
            if (State == 1f)
                glowScale = 1.0f + 0.2f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 15f);

            Main.EntitySpriteDraw(tex,
                Projectile.Center - Main.screenPosition, null,
                glow * 0.6f, Projectile.rotation, origin,
                glowScale, SpriteEffects.None, 0);

            // 主体
            Main.EntitySpriteDraw(tex,
                Projectile.Center - Main.screenPosition, null,
                CosmicColor(), Projectile.rotation, origin,
                Projectile.scale, SpriteEffects.None, 0);

            return false;
        }
    }
}
