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
    /// 星辉标枪弹幕 —— 飞行 → 扎入敌人 → 持续灼烧伤害
    /// </summary>
    public class StellarJavelinProjectile : ModProjectile
    {
        private const int MaxStickPerNPC = 12;       // 每只敌人最多扎入数量
        private const int StuckLifetime = 600;        // 扎入后存活时间（10秒）
        private const int DotInterval = 15;           // DoT 间隔帧数
        private const float DotDamageRatio = 0.2f;    // 每跳 DoT = 标枪伤害 × 该系数（原 0.1，已翻倍）
        private const float Gravity = 0.15f;          // 飞行时重力

        // ai[0]: 0=飞行, 1=扎入
        // ai[1]: 扎入时 = 目标NPC索引
        private ref float State => ref Projectile.ai[0];
        private ref float TargetNPC => ref Projectile.ai[1];
        private ref float StuckTimer => ref Projectile.localAI[0];
        private ref float DotTimer => ref Projectile.localAI[1];

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.penetrate = 1;                // 命中1个敌人即扎入
            Projectile.tileCollide = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.timeLeft = 300;               // 飞行最大时间
            Projectile.extraUpdates = 1;             // 更平滑的移动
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

        /// <summary>飞行阶段</summary>
        private void FlyingAI()
        {
            // 重力
            Projectile.velocity.Y += Gravity;

            // 旋转朝向速度方向（再顺时针 90°）
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2 * 3 / 2;

            // 尾部粒子
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center - Projectile.velocity * 0.3f,
                    DustID.YellowStarDust, -Projectile.velocity * 0.1f, 100, default, 1f);
                d.noGravity = true;
            }
        }

        /// <summary>扎入阶段 —— 跟随NPC，持续造成伤害</summary>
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

            // 忽略NPC无敌帧，让DoT能持续生效
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = DotInterval;

            // 跟随NPC位置（保持相对偏移）
            Projectile.Center = npc.Center + Projectile.velocity; // velocity 存储偏移量
            Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2 / 2;

            // DoT计时
            DotTimer++;
            StuckTimer++;

            if (DotTimer >= DotInterval)
            {
                DotTimer = 0f;

                // 汇总该 NPC 身上所有标枪的 DOT，合并为一次伤害数字
                int totalDamage = 0;
                int myType = ModContent.ProjectileType<StellarJavelinProjectile>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p.active && p.type == myType && p.ai[0] == 1f && (int)p.ai[1] == npcIndex)
                    {
                        int dmg = (int)(p.localAI[2] * DotDamageRatio);
                        if (dmg < 1) dmg = 1;
                        totalDamage += dmg;
                        p.localAI[1] = 0f; // 重置所有标枪计时器，避免重复触发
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

            // 粒子：扎入处持续发光
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    Vector2.Zero, 100, default, 0.8f);
                d.noGravity = true;
            }

            // 超时销毁
            if (StuckTimer >= StuckLifetime)
                Projectile.Kill();
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 仅在飞行阶段命中时触发扎入
            if (State != 0f) return;

            int count = CountJavelinsInNPC(target);
            if (count >= MaxStickPerNPC)
            {
                // 已达上限，正常造成伤害后消失
                Projectile.Kill();
                return;
            }

            // 切换到扎入状态
            State = 1f;
            TargetNPC = target.whoAmI;
            StuckTimer = 0f;
            DotTimer = 0f;

            // 存储原始伤害用于 DoT，清零 damage 防止自动接触伤害重复触发
            Projectile.localAI[2] = Projectile.damage;
            Projectile.damage = 0;

            // velocity 保存相对于NPC中心的偏移，用于后续定位
            Projectile.velocity = Projectile.Center - target.Center;

            // 穿透改为-1让弹幕存活，禁用碰撞
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.timeLeft = StuckLifetime + 10;

            // 命中粒子爆发
            for (int i = 0; i < 12; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(4f, 4f), 150, default, 1.5f);
                d.noGravity = true;
            }
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 8; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.2f);
                d.noGravity = true;
            }
        }

        /// <summary>统计目标身上已扎入的标枪数量</summary>
        private int CountJavelinsInNPC(NPC target)
        {
            int count = 0;
            int myType = ModContent.ProjectileType<StellarJavelinProjectile>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.type == myType && p.ai[0] == 1f && (int)p.ai[1] == target.whoAmI)
                    count++;
            }
            return count;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Player owner = Main.player[Projectile.owner];
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;

            // 光效：外围发光
            Color glow = new Color(255, 200, 50, 100);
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
                lightColor, Projectile.rotation, origin,
                Projectile.scale, SpriteEffects.None, 0);

            return false;
        }
    }
}
