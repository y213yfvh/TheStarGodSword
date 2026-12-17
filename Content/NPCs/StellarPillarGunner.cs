using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉炮手 —— 星辉柱召唤的精英护卫（第二种）。
    /// 与玩家保持一定距离，间歇性发射扇形/平行射弹；
    /// 周期触发侧冲连射，并每隔一段时间向四周爆发一圈环形星弹。
    /// </summary>
    public class StellarPillarGunner : ModNPC
    {
        private const float KeepMinDist = 300f;     // 与玩家的最小距离
        private const float KeepMaxDist = 550f;     // 与玩家的最大距离
        private const int FireCooldown = 180;       // 常规射击间隔（帧）
        private const float ProjSpeed = 24f;        // 射弹速度（比之前快约 70%）
        private const int FanCount = 7;             // 扇形弹幕数量
        private const float FanSpreadHalf = 0.45f;  // 扇形半张角（弧度，更散）
        private const int ParallelCount = 5;        // 平行弹幕数量
        private const float ParallelGap = 60f;      // 平行弹幕垂直间距
        private const float CatchUpDistance = 1500f;     // 超过此距离触发高速追赶（约屏幕半宽）
        private const float CatchUpSpeedFactor = 0.03f;  // 追赶速度 = 距离 × 此系数
        private const int FlankInterval = 480;      // 侧冲攻击触发间隔（帧）
        private const float FlankDistance = 1000f;  // 侧冲距离：玩家左侧/右侧
        private const float FlankDashSpeed = 60f;   // 侧冲冲刺速度（极快）
        private const float FlankArriveTolerance = 120f; // 到达侧冲位置判定距离
        private const int FlankDashMaxTime = 150;   // 侧冲最长用时（帧）
        private const int FlankVolleys = 3;         // 侧冲后向玩家连射次数
        private const int FlankVolleyInterval = 22; // 连射间隔（帧）
        private const int RingInterval = 480;       // 环形弹幕触发间隔（帧）
        private const int RingCount = 16;           // 环形弹幕数量
        private const float RingSpeed = 10f;        // 环形弹幕速度

        private int _attackCount;                   // 交替扇形/平行（仅服务器递增）
        private int _fireCooldown;                  // 常规射击冷却（帧）
        private int _ringCooldown;                  // 环形弹幕冷却（仅服务器递增）

        // ai[0] = 父体（星辉柱）索引
        // ai[1] = 状态：0=常规, 1=侧冲冲刺, 2=侧冲连射
        // ai[2] = 状态计时（常规：侧冲倒计时；侧冲：阶段计时）
        // ai[3] = 方向（常规：环绕方向；侧冲：侧冲方向 +1 右 / -1 左）

        public override string Texture => "TheStarGodSword/Content/NPCs/StellarPillarGunner";

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1; // 单帧贴图
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        // 贴图以命中体积中心为原点绘制（同星辉冲刺者）
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;
            Vector2 origin = texture.Size() / 2f;
            spriteBatch.Draw(texture, NPC.Center - screenPos, null, drawColor, NPC.rotation, origin, 1f, SpriteEffects.None, 0f);
            return false;
        }

        public override void SetDefaults()
        {
            NPC.width = 90;
            NPC.height = 90;
            NPC.damage = 80;    // 单发弹 = damage/2 = 40
            NPC.defense = 35;
            NPC.lifeMax = 120000;
            NPC.knockBackResist = 0.3f;
            NPC.value = 0f;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
        }

        // 与其它 BOSS 相同的血量缩放方式，并同步当前生命
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 120000;
            NPC.damage = 80;
            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f; // 传奇
            else if (Main.masterMode)   mult = 1.5f; // 大师
            else if (Main.expertMode)   mult = 1.3f; // 专家
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
            NPC.damage = (int)(NPC.damage * mult); // 接触伤害难度缩放
            NPC.life = NPC.lifeMax; // 同步当前生命
        }

        public override bool CheckActive() => false;

        public override void AI()
        {
            // 父体检查：柱子消失则一同消散
            int parentIdx = (int)NPC.ai[0];
            if (parentIdx < 0 || parentIdx >= Main.maxNPCs || !Main.npc[parentIdx].active ||
                Main.npc[parentIdx].type != ModContent.NPCType<StellarPillar>())
            {
                Despawn();
                return;
            }
            NPC.TargetClosest();
            Player player = Main.player[NPC.target];
            if (player == null || !player.active || player.dead)
            {
                NPC.velocity *= 0.95f;
                NPC.timeLeft = 7200;
                return;
            }

            // 初始化方向（50/50 随机）
            if (NPC.ai[3] == 0f)
                NPC.ai[3] = Main.rand.NextBool() ? 1f : -1f;

            // 状态机
            switch ((int)NPC.ai[1])
            {
                case 0: NormalAI(player); break;
                case 1: FlankDashAI(player); break;
                default: FlankFireAI(player); break; // 状态 2
            }

            NPC.timeLeft = 7200;
        }

        /// <summary>常规状态：保持距离、侧向漂移、间歇射击；过远追赶；不时触发侧冲</summary>
        private void NormalAI(Player player)
        {
            // 过远追赶（同星辉冲刺者）：玩家距离超过阈值时高速冲回
            float distToPlayer = Vector2.Distance(NPC.Center, player.Center);
            if (distToPlayer > CatchUpDistance)
            {
                float catchUpSpeed = distToPlayer * CatchUpSpeedFactor;
                Vector2 desiredVel = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * catchUpSpeed;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.12f);
                NPC.rotation = desiredVel.ToRotation() + MathHelper.PiOver2;
                return;
            }

            // 常规射击计时
            _fireCooldown++;
            if (_fireCooldown >= FireCooldown)
            {
                _fireCooldown = 0;
                Fire(player);
            }

            // 环形弹幕计时（向四周爆发一圈星弹）
            _ringCooldown++;
            if (_ringCooldown >= RingInterval)
            {
                _ringCooldown = 0;
                FireRing();
            }

            // 保持距离 + 侧向漂移
            Vector2 toPlayer = player.Center - NPC.Center;
            float dist = toPlayer.Length();
            Vector2 dirToPlayer = toPlayer.SafeNormalize(Vector2.UnitY);
            Vector2 strafeDir = dirToPlayer.RotatedBy(MathHelper.PiOver2) * NPC.ai[3];

            Vector2 desired;
            if (dist < KeepMinDist)
                desired = -dirToPlayer * 16f + strafeDir * 5f;
            else if (dist > KeepMaxDist)
                desired = dirToPlayer * 16f + strafeDir * 5f;
            else
                desired = strafeDir * 10f;

            NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.2f);
            if (NPC.velocity.Length() > 20f)
                NPC.velocity = Vector2.Normalize(NPC.velocity) * 20f;

            // 面向玩家
            NPC.rotation = dirToPlayer.ToRotation() + MathHelper.PiOver2;

            // 粒子
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(5))
                Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust, Vector2.Zero, 80, default, 0.8f).noGravity = true;

            // 不时触发侧冲：极速冲到玩家左侧或右侧 1800 像素处
            NPC.ai[2]++;
            if (NPC.ai[2] >= FlankInterval)
            {
                NPC.ai[2] = 0;
                NPC.ai[1] = 1;
                NPC.ai[3] = Main.rand.NextBool() ? 1f : -1f; // +1 右侧 / -1 左侧
            }
        }

        /// <summary>侧冲冲刺：极速冲向玩家左侧或右侧 1800 像素的位置</summary>
        private void FlankDashAI(Player player)
        {
            Vector2 flankTarget = player.Center + new Vector2(NPC.ai[3] * FlankDistance, 0f);
            Vector2 toTarget = flankTarget - NPC.Center;
            float dist = toTarget.Length();

            NPC.velocity = toTarget.SafeNormalize(Vector2.UnitY) * FlankDashSpeed;
            NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;

            // 冲刺尾迹
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(2))
                Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, -NPC.velocity * 0.15f, 100, default, 1.3f).noGravity = true;

            NPC.ai[2]++;
            if (dist < FlankArriveTolerance || NPC.ai[2] >= FlankDashMaxTime)
            {
                NPC.ai[2] = 0;
                NPC.ai[1] = 2;
                NPC.velocity = Vector2.Zero;
            }
        }

        /// <summary>侧冲连射：在侧冲位置悬停，向玩家连射三次射弹</summary>
        private void FlankFireAI(Player player)
        {
            NPC.velocity *= 0.8f;

            Vector2 dirToPlayer = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
            NPC.rotation = dirToPlayer.ToRotation() + MathHelper.PiOver2;

            NPC.ai[2]++;
            if (NPC.ai[2] <= FlankVolleys * FlankVolleyInterval)
            {
                if (NPC.ai[2] % FlankVolleyInterval == 0)
                    Fire(player);
            }
            else
            {
                NPC.ai[2] = 0;
                NPC.ai[1] = 0;
                _fireCooldown = 0;
            }
        }

        /// <summary>
        /// 星弹基础伤害（按难度显式设定，不再从 NPC.damage 派生）。
        /// 已核实的机制：敌对射弹命中玩家时由原版 Projectile.Damage() 按难度额外乘一个倍率
        /// （官方 wiki：专家敌人伤害约 ×2；大师/传奇更高，按本模组实测约 ×2.6 / ×3），
        /// 而 NPC 接触伤害不会（接触伤害由模组在 ApplyDifficultyAndPlayerScaling 里自己乘过倍率）。
        /// 因此从已乘过倍率的 NPC.damage 派生射弹伤害会被双重放大。
        /// 以下数值按“每发实际约 9~12、每轮扇形(7发)约 60~85”反推（玩家 168 防御，防御系数 0.5/0.75/1.0）。
        /// </summary>
        private int GetStarDamage()
        {
            // 单发星弹目标实际伤害：普通≈120、专家≈150、大师≈180、传奇≈200（随难度递增）。
            // 敌对射弹会被原版按难度放大（tModLoader CombinedHooks：SourceDamage *= EnemyDamageMultiplier，
            // 再叠加一层固定 ×2。实测总倍率：普通≈×2、专家≈×4、大师/传奇≈×5.4），接触伤害没有该倍率。
            // 基础值按 该倍率 + 玩家 168 防御(系数 0.5/0.75/1.0) 反推：
            // 普通 102×2−84≈120；专家 69×4−126≈150；大师 64×5.4−168≈180；传奇 68×5.4−168≈202。
            // 大师/传奇倍率相同，传奇基础值更高以实现更高的实际伤害（同 StellarCore 的显式按难度取值）。
            if (Main.getGoodWorld)      return 68;  // 传奇 ≈200/发
            else if (Main.masterMode)   return 64;  // 大师 ≈180/发
            else if (Main.expertMode)   return 69;  // 专家 ≈150/发
            else                        return 102; // 普通 ≈120/发
        }

        /// <summary>发射一轮弹幕：奇数轮扇形、偶数轮平行（交替）</summary>
        private void Fire(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return; // 只有服务器/单机生成射弹

            Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
            int damage = GetStarDamage();

            if (_attackCount % 2 == 0)
            {
                // 扇形：以玩家方向为中心向两侧展开
                for (int i = 0; i < FanCount; i++)
                {
                    float t = (i - (FanCount - 1) / 2f) / ((FanCount - 1) / 2f); // -1..1
                    Vector2 vel = dir.RotatedBy(t * FanSpreadHalf) * ProjSpeed + NPC.velocity;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, vel,
                        ModContent.ProjectileType<StarDustHostile>(), damage, 2f);
                }
            }
            else
            {
                // 平行：垂直方向等距错开，方向一致指向玩家
                Vector2 perp = dir.RotatedBy(MathHelper.PiOver2);
                for (int i = 0; i < ParallelCount; i++)
                {
                    float off = (i - (ParallelCount - 1) / 2f) * ParallelGap;
                    Vector2 pos = NPC.Center + perp * off;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, dir * ProjSpeed + NPC.velocity,
                        ModContent.ProjectileType<StarDustHostile>(), damage, 2f);
                }
            }
            _attackCount++;

            SoundEngine.PlaySound(SoundID.Item5, NPC.Center);
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 5; i++)
                    Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, dir * Main.rand.NextFloat(2f, 4f), 100, default, 1.2f).noGravity = true;
            }
        }

        /// <summary>环形弹幕：从自身向四周均匀爆发一圈星弹（服务器/单机执行）</summary>
        private void FireRing()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int damage = GetStarDamage();
            for (int i = 0; i < RingCount; i++)
            {
                float angle = MathHelper.TwoPi * i / RingCount;
                Vector2 vel = angle.ToRotationVector2() * RingSpeed;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, vel,
                    ModContent.ProjectileType<StarDustHostile>(), damage, 2f);
            }

            SoundEngine.PlaySound(SoundID.Item9, NPC.Center);
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 12; i++)
                    Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(4f, 4f), 100, default, 1.4f).noGravity = true;
            }
        }

        /// <summary>守卫者存在时受伤下降 80%</summary>
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (StellarPillarWarden.IsWardenActive())
                modifiers.FinalDamage *= 0.2f;
        }

        private void Despawn()
        {
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 10; i++)
                    Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.5f).noGravity = true;
            }
            NPC.active = false;
        }

        public override void OnKill(){
            for (int i = -10; i < 11; i++)
            {
                float a = MathHelper.TwoPi * i / 80f - MathHelper.PiOver2;
                Vector2 vel = a.ToRotationVector2() * Main.rand.NextFloat(6f, 20f);
                // 用原版坠落之星做效果弹幕
                Projectile.NewProjectile(NPC.GetSource_Death(), NPC.Center, vel,
                    ProjectileID.FallingStar, 1, 0f);
            }
        }
    }
}
