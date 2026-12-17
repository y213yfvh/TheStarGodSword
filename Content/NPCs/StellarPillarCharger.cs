using System;
using System.IO;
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
    /// 星辉冲锋者 —— 星辉柱召唤的精英护卫（第一种）。
    /// 间歇性环绕玩家，随后高速冲向玩家；冲锋途中沿途抛洒星弹（尾弹）。
    /// </summary>
    public class StellarPillarCharger : ModNPC
    {
        private const int OrbitDurationMin = 140;  // 环绕时长随机范围（帧）
        private const int OrbitDurationMax = 240;
        private const int WindupDurationMin = 40;  // 首次前摇时长随机范围（帧）
        private const int WindupDurationMax = 60;
        private const int Windup2DurationMin = 20; // 第二次前摇（更短）
        private const int Windup2DurationMax = 30;
        private const int RestDurationMin = 30;    // 停顿时长随机范围（帧）
        private const int RestDurationMax = 60;
        private const int ChargeMaxTime = 70;      // 冲锋最长帧数（安全上限，正常会被“冲过玩家”提前结束）
        private const float OrbitRadius = 300f;    // 环绕半径
        private const float OrbitSpeed = 0.08f;    // 环绕角速度（弧度/帧）
        private const float MaxOrbitSpeed = 28f;   // 环绕最大速度
        private const float ChargeSpeed = 34f;     // 冲锋速度
        private const float ChargeLeadTime = 12f;  // 冲锋预判提前量（帧）
        private const float CatchUpDistance = 1500f;     // 超过此距离触发高速追赶（约屏幕半宽）
        private const float CatchUpSpeedFactor = 0.03f;  // 追赶速度 = 距离 × 此系数
        private const int TrailStarInterval = 4;   // 冲锋时沿途抛尾弹间隔（帧）
        private const float TrailStarSpeed = 4f;   // 尾弹初速度（朝冲锋反方向）
        private const int TrailStarDamage = 60;    // 尾弹基础伤害

        // 状态机（通过 SendExtraAI/ReceiveExtraAI 同步）
        // 0=环绕, 1=前摇1, 2=冲锋1, 3=前摇2, 4=冲锋2, 5=停顿
        private int _state;
        private int _stateTimer;
        private int _orbitDuration;   // 随机环绕时长
        private int _windupDuration;  // 随机前摇时长
        private int _restDuration;    // 随机停顿时长
        private float _orbitDirection; // 环绕方向（±1，随机，让两只冲锋者行为不同）

        // ai[0] = 父体（星辉柱）索引

        public override string Texture => "TheStarGodSword/Content/NPCs/StellarPillarCharger";

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1; // 单帧贴图
            NPCID.Sets.TrailCacheLength[Type] = 10; // 冲锋残影
            NPCID.Sets.TrailingMode[Type] = 3;
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        // 贴图以命中体积中心为原点绘制（同星辉冲刺者），高速时带残影
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;
            Vector2 origin = texture.Size() / 2f;
            SpriteEffects effects = SpriteEffects.None;

            float speed = NPC.velocity.Length();
            if (speed > 5f)
            {
                int trailCount = NPCID.Sets.TrailCacheLength[Type];
                for (int i = 0; i < trailCount; i++)
                {
                    float progress = i / (float)trailCount;
                    float alpha = 0.5f * (1f - progress) * (1f - progress);
                    float scale = 1f - progress * 0.15f;
                    Color trailColor = drawColor * alpha;
                    Vector2 trailPos = NPC.oldPos[i] + NPC.Size / 2f - screenPos;
                    spriteBatch.Draw(texture, trailPos, null, trailColor, NPC.oldRot[i], origin, scale, effects, 0f);
                }
            }

            spriteBatch.Draw(texture, NPC.Center - screenPos, null, drawColor, NPC.rotation, origin, 1f, effects, 0f);
            return false;
        }

        public override void SetDefaults()
        {
            NPC.width = 100;
            NPC.height = 100;
            NPC.damage = 180;   // 与星辉冲刺者一致（玩家 170 防御下普通实际约 95 伤）
            NPC.defense = 40;
            NPC.lifeMax = 180000;
            NPC.knockBackResist = 0f;
            NPC.value = 0f;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
        }

        // 与其它 BOSS 相同的血量缩放方式，并同步当前生命
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 180000;
            NPC.damage = 180; // 参考星辉冲刺者的伤害基准
            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f; // 传奇
            else if (Main.masterMode)   mult = 1.5f; // 大师
            else if (Main.expertMode)   mult = 1.3f; // 专家
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
            NPC.damage = (int)(NPC.damage * mult);
            NPC.life = NPC.lifeMax; // 同步当前生命
        }

        public override bool CheckActive() => false; // 与柱子绑定，不自动消失

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_state);
            writer.Write(_stateTimer);
            writer.Write(_orbitDuration);
            writer.Write(_windupDuration);
            writer.Write(_restDuration);
            writer.Write(_orbitDirection);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _state = reader.ReadInt32();
            _stateTimer = reader.ReadInt32();
            _orbitDuration = reader.ReadInt32();
            _windupDuration = reader.ReadInt32();
            _restDuration = reader.ReadInt32();
            _orbitDirection = reader.ReadSingle();
        }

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
            NPC pillar = Main.npc[parentIdx];

            NPC.TargetClosest();
            Player player = Main.player[NPC.target];
            if (player == null || !player.active || player.dead)
            {
                // 玩家死亡/离开：围绕柱子缓慢盘旋
                OrbitPillar(pillar);
                NPC.timeLeft = 7200;
                return;
            }

            // 初始化环绕方向（随机，使两只冲锋者行为不同）
            if (_orbitDirection == 0f)
                _orbitDirection = Main.rand.NextBool() ? 1f : -1f;

            // 过远追赶（同星辉冲刺者）：玩家距离超过阈值时高速冲回
            float distToPlayer = Vector2.Distance(NPC.Center, player.Center);
            if (distToPlayer > CatchUpDistance)
            {
                float catchUpSpeed = distToPlayer * CatchUpSpeedFactor;
                Vector2 desiredVel = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * catchUpSpeed;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.12f);
                NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
                NPC.timeLeft = 7200;
                return;
            }

            // 状态机
            _stateTimer++;
            switch (_state)
            {
                case 0: StateOrbit(player); break;
                case 1: StateWindUp(player); break;
                case 2: StateCharge(player); break;
                case 3: StateWindUp(player); break;
                case 4: StateCharge(player); break;
                default: StateRest(player); break;
            }

            // 通用旋转
            if (NPC.velocity.Length() > 2f)
                NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;

            // 粒子
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(4))
                Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust, Vector2.Zero, 80, default, 1f).noGravity = true;

            NPC.timeLeft = 7200;
        }

        /// <summary>切换状态并触发网络同步</summary>
        private void SetState(int state)
        {
            _state = state;
            _stateTimer = 0;
            NPC.netUpdate = true;
        }

        /// <summary>环绕玩家（切线环绕，玩家始终位于圆心；方向与时长随机）</summary>
        private void StateOrbit(Player player)
        {
            Vector2 toPlayer = player.Center - NPC.Center;
            float dist = Math.Max(toPlayer.Length(), 1f);
            Vector2 dirToPlayer = toPlayer / dist;
            Vector2 tangent = dirToPlayer.RotatedBy(MathHelper.PiOver2 * _orbitDirection);

            // 目标半径（轻微波动）
            float targetRadius = OrbitRadius + (float)Math.Sin(Main.GameUpdateCount * 0.02f) * 30f;

            // 恒定切线速度（角速度 × 半径）+ 半径修正，保持玩家在圆心
            float tangentialSpeed = OrbitSpeed * targetRadius;
            float radialSpeed = MathHelper.Clamp((dist - targetRadius) * 0.08f, -18f, 18f);

            Vector2 desired = tangent * tangentialSpeed + dirToPlayer * radialSpeed;
            if (desired.Length() > MaxOrbitSpeed) desired = Vector2.Normalize(desired) * MaxOrbitSpeed;
            NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.25f);

            // 环绕时长随机（进入状态时重掷）
            if (_stateTimer == 1)
                _orbitDuration = Main.rand.Next(OrbitDurationMin, OrbitDurationMax + 1);

            // 环绕结束 → 前摇
            if (_stateTimer >= _orbitDuration)
                SetState(1);
        }

        /// <summary>前摇：减速蓄力、冒粒子，并用预判锁定冲锋方向</summary>
        private void StateWindUp(Player player)
        {
            // 前摇：逐渐减速
            NPC.velocity *= 0.9f;

            // 蓄力粒子（金色聚集）
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(2))
            {
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(30f, 30f),
                    DustID.GoldFlame, Vector2.Zero, 150, default, 1.8f).noGravity = true;
            }

            // 前摇时长随机（第二次前摇更短）
            if (_stateTimer == 1)
            {
                if (_state == 1)
                    _windupDuration = Main.rand.Next(WindupDurationMin, WindupDurationMax + 1);
                else
                    _windupDuration = Main.rand.Next(Windup2DurationMin, Windup2DurationMax + 1);
            }

            if (_stateTimer >= _windupDuration)
            {
                // 预判玩家位置（提前量）后启动冲锋
                Vector2 predicted = player.Center + player.velocity * ChargeLeadTime;
                NPC.velocity = (predicted - NPC.Center).SafeNormalize(Vector2.UnitY) * ChargeSpeed;
                SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
                if (Main.netMode != NetmodeID.Server)
                {
                    for (int i = 0; i < 10; i++)
                        Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.5f).noGravity = true;
                }
                SetState(_state == 1 ? 2 : 4);
            }
        }

        /// <summary>直线冲锋：穿过玩家（不追踪、不停留），沿途抛洒尾弹，然后进入第二次前摇或停顿</summary>
        private void StateCharge(Player player)
        {
            NPC.velocity = NPC.velocity.SafeNormalize(Vector2.UnitY) * ChargeSpeed;

            // 冲锋尾迹
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(2))
                Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, -NPC.velocity * 0.2f, 100, default, 1.2f).noGravity = true;

            // 沿途抛洒尾弹：从身后生成低速星弹，追击冲锋路径
            if (Main.netMode != NetmodeID.MultiplayerClient && _stateTimer % TrailStarInterval == 0)
            {
                Vector2 dir = NPC.velocity.SafeNormalize(Vector2.UnitY);
                Vector2 spawnPos = NPC.Center - dir * 70f;
                Vector2 starVel = -dir * TrailStarSpeed + Main.rand.NextVector2Circular(1f, 1f);
                Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, starVel,
                    ModContent.ProjectileType<StarDustHostile>(), TrailStarDamage, 2f);
            }

            // 结束条件：已冲过玩家 或 超时（保证穿透，不停在玩家位置）
            bool passedPlayer = Vector2.Dot(player.Center - NPC.Center, NPC.velocity) < 0f;
            if (_stateTimer >= ChargeMaxTime || passedPlayer)
                SetState(_state == 2 ? 3 : 5);
        }

        /// <summary>冲锋后停顿减速，然后重新环绕</summary>
        private void StateRest(Player player)
        {
            NPC.velocity *= 0.92f;
            if (_stateTimer == 1)
                _restDuration = Main.rand.Next(RestDurationMin, RestDurationMax + 1);
            if (_stateTimer >= _restDuration)
                SetState(0);
        }

        /// <summary>玩家死亡/离开时围绕柱子缓慢盘旋</summary>
        private void OrbitPillar(NPC pillar)
        {
            Vector2 toPillar = pillar.Center - NPC.Center;
            float dist = Math.Max(toPillar.Length(), 1f);
            Vector2 dirToPillar = toPillar / dist;
            Vector2 tangent = dirToPillar.RotatedBy(MathHelper.PiOver2 * _orbitDirection);
            NPC.velocity = Vector2.Lerp(NPC.velocity, tangent * 8f, 0.1f);
            NPC.rotation += 0.02f;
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
