using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria.GameContent.ItemDropRules;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉冲刺者 —— 一个不断冲刺的 BOSS（非蠕虫）。
    /// 三种冲刺模式循环切换：蓄力冲刺 / 连续突刺 / 环绕俯冲。
    /// 血量越低冲刺越快、间隔越短。
    /// </summary>
    [AutoloadBossHead]
    public class StarRusher : ModNPC
    {
        // ── 距离追赶 ──
        private const float CatchUpDistance = 3000f;     // 超过此距离触发高速追赶
        private const float CatchUpSpeedFactor = 0.025f;  // 速度 = 距离 × 此系数
        private const float InertiaFactor = 0.06f;         // 惯性系数（越小越笨重）

        // ── 状态机 ──
        private int _currentState;          // 0=蓄力冲刺, 1=连续突刺, 2=环绕俯冲
        private int _stateTimer;            // 当前状态已持续帧数
        private int _stateDuration;         // 当前状态总帧数（动态计算）

        // ── 通用冲刺数据 ──
        private Vector2 _dashTarget;        // 冲刺目标点
        private bool _isDashing;            // 是否正在冲刺
        private int _dashTimer;             // 冲刺计时
        private int _dashCooldown;          // 冲刺冷却

        // ── 状态1：连续突刺 ──
        private int _rapidDashCount;        // 本轮已冲刺次数
        private const int MaxRapidDashes = 5;

        // ── 状态2：环绕 ──
        private float _orbitAngle;

        // ── 登场 ──
        private bool _introDone;
        private int _spawnTimer;

        // ── 难度缩放引用值 ──
        private float _difficultyMult = 1f;

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.TrailCacheLength[Type] = 10;
            NPCID.Sets.TrailingMode[Type] = 3;
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.4f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
        }

        public override void SetDefaults()
        {
            NPC.width = 72;
            NPC.height = 72;
            NPC.damage = 180;
            NPC.defense = 50;
            NPC.lifeMax = 420000;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(gold: 15);
            NPC.boss = true;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            Music = MusicID.Boss2;
            NPC.netAlways = true;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 420000;
            NPC.damage = 180;
            if (Main.getGoodWorld)      _difficultyMult = 1.8f;
            else if (Main.masterMode)   _difficultyMult = 1.5f;
            else if (Main.expertMode)   _difficultyMult = 1.3f;
            else                        _difficultyMult = 1f;
            NPC.lifeMax = (int)(NPC.lifeMax * _difficultyMult);
            NPC.damage = (int)(NPC.damage * _difficultyMult);
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_currentState);
            writer.Write(_stateTimer);
            writer.Write(_stateDuration);
            writer.Write(_isDashing);
            writer.Write(_dashTimer);
            writer.Write(_dashCooldown);
            writer.Write(_rapidDashCount);
            writer.Write(_orbitAngle);
            writer.Write(_introDone);
            writer.Write(_spawnTimer);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _currentState = reader.ReadInt32();
            _stateTimer = reader.ReadInt32();
            _stateDuration = reader.ReadInt32();
            _isDashing = reader.ReadBoolean();
            _dashTimer = reader.ReadInt32();
            _dashCooldown = reader.ReadInt32();
            _rapidDashCount = reader.ReadInt32();
            _orbitAngle = reader.ReadSingle();
            _introDone = reader.ReadBoolean();
            _spawnTimer = reader.ReadInt32();
        }

        // ─────────── 绘制：贴图居中 + 速度尾迹残影 ───────────
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;
            Vector2 origin = texture.Size() / 2f;
            SpriteEffects effects = NPC.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            // 尾迹残影（仅在高速移动时绘制）
            float speed = NPC.velocity.Length();
            if (speed > 5f)
            {
                int trailCount = NPCID.Sets.TrailCacheLength[Type];
                for (int i = 0; i < trailCount; i++)
                {
                    float progress = i / (float)trailCount;                      // 0=最近, 1=最远
                    float alpha = 0.5f * (1f - progress) * (1f - progress);      // 越近越亮
                    float scale = 1f - progress * 0.15f;                          // 越近越大
                    Color trailColor = drawColor * alpha;
                    Vector2 trailPos = NPC.oldPos[i] + NPC.Size / 2f - screenPos;
                    spriteBatch.Draw(texture, trailPos, null, trailColor, NPC.oldRot[i], origin, scale, effects, 0f);
                }
            }

            spriteBatch.Draw(texture, NPC.Center - screenPos, null, drawColor, NPC.rotation, origin, 1f, effects, 0f);
            return false;
        }

        // ─────────── 通用：向目标冲刺 ───────────
        /// <summary>开始一次冲刺（设置目标点与速度）</summary>
        private void BeginDash(Vector2 target, float speed)
        {
            _dashTarget = target;
            _isDashing = true;
            _dashTimer = 0;
            NPC.velocity = (target - NPC.Center).SafeNormalize(Vector2.UnitY) * speed;
            SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
        }

        // ─────────── AI 主入口 ───────────
        public override void AI()
        {
            Player player = Main.player[NPC.target];
            if (!player.active || player.dead)
            {
                NPC.EncourageDespawn(0);
                return;
            }
            NPC.TargetClosest(true);

            // ── 登场动画 ──
            if (!_introDone)
            {
                DoIntro(player);
                return;
            }

            // ── 距离追赶：离玩家超过 3000 像素时高速冲回，带惯性 ──
            float distToPlayer = Vector2.Distance(NPC.Center, player.Center);
            if (distToPlayer > CatchUpDistance)
            {
                float catchUpSpeed = distToPlayer * CatchUpSpeedFactor;
                Vector2 desiredVel = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * catchUpSpeed;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, InertiaFactor * 2f);
                if (_dashCooldown > 0) _dashCooldown--;
                return;
            }

            // ── 动态参数（血量越低越快，但幅度更温和） ──
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            float speedScale = 1f + (1f - hpRatio) * 1.5f;
            float playerFactor = GetPlayerSpeedFactor(player);

            // ── 状态机 ──
            _stateTimer++;
            if (_stateTimer >= _stateDuration)
                SwitchState();

            switch (_currentState)
            {
                case 0: StateChargeDash(player, speedScale, playerFactor); break;
                case 1: StateRapidDash(player, speedScale, playerFactor); break;
                case 2: StateOrbitDash(player, speedScale, playerFactor); break;
            }

            // 通用旋转（带惯性，缓慢转向）
            if (_isDashing)
                NPC.rotation = NPC.rotation.AngleLerp(NPC.velocity.ToRotation() + MathHelper.PiOver2, 0.08f);
            else if (NPC.velocity.Length() > 2f)
                NPC.rotation = NPC.rotation.AngleLerp(NPC.velocity.ToRotation() + MathHelper.PiOver2, 0.04f);

            // 冷却递减
            if (_dashCooldown > 0) _dashCooldown--;
        }

        /// <summary>检测玩家饰品：有Fast/FastPro则1.0倍，无则0.7倍</summary>
        private static float GetPlayerSpeedFactor(Player player)
        {
            for (int i = 3; i < 8 + player.extraAccessorySlots; i++)
            {
                if (player.armor[i].type == ModContent.ItemType<Items.Accessories.StarCoreFastPro>())
                    return 1f;
                if (player.armor[i].type == ModContent.ItemType<Items.Accessories.StarCoreFast>())
                    return 1f;
            }
            return 0.7f;
        }

        // ─────────── 登场 ───────────
        // 直线三段飞：屏外上方→右下(屏外)→左下(屏外)→玩家头顶，快速掠过
        private void DoIntro(Player player)
        {
            _spawnTimer++;
            NPC.dontTakeDamage = true;

            // 锚点（相对玩家），起点和底端均在屏幕外
            Vector2 above    = new Vector2(0f, -1000f);
            Vector2 offBR    = new Vector2(300f, 900f);
            Vector2 offBL    = new Vector2(-300f, 900f);
            Vector2 finalPos = new Vector2(0f, -280f);

            if (_spawnTimer == 1)
            {
                NPC.Center = player.Center + above;
                NPC.velocity = Vector2.Zero;
            }

            float t;
            Vector2 from, to;

            if (_spawnTimer <= 25)
            {
                // 段1：屏外上方 → 屏外右下
                t = _spawnTimer / 25f;
                from = player.Center + above;
                to   = player.Center + offBR;
                NPC.Center = Vector2.Lerp(from, to, t);
                NPC.velocity = (to - from) / 25f;
                NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
            }
            else if (_spawnTimer <= 45)
            {
                // 段2：屏外右下 → 屏外左下
                t = (_spawnTimer - 25f) / 20f;
                from = player.Center + offBR;
                to   = player.Center + offBL;
                NPC.Center = Vector2.Lerp(from, to, t);
                NPC.velocity = (to - from) / 20f;
                NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
            }
            else if (_spawnTimer <= 70)
            {
                // 段3：屏外左下 → 玩家头顶
                t = (_spawnTimer - 45f) / 25f;
                from = player.Center + offBL;
                to   = player.Center + finalPos;
                NPC.Center = Vector2.Lerp(from, to, t);
                NPC.velocity = (to - from) / 25f;
                NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
            }
            else
            {
                // 段4：悬停就位
                float settle = Math.Min((_spawnTimer - 70f) / 30f, 1f);
                NPC.Center = Vector2.Lerp(NPC.Center, player.Center + finalPos, settle * 0.1f);
                NPC.velocity *= 0.8f;
                NPC.rotation = NPC.rotation.AngleLerp(0f, 0.15f);
            }

            // 全程粒子拖尾
            if (_spawnTimer % 2 == 0 && Main.netMode != NetmodeID.Server)
            {
                Vector2 backDir = NPC.velocity.Length() > 1f ? -Vector2.Normalize(NPC.velocity) : Vector2.UnitY;
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(40f, 40f), DustID.YellowStarDust,
                    backDir * Main.rand.NextFloat(2f, 5f) + Main.rand.NextVector2Circular(2f, 2f),
                    150, default, 1.8f).noGravity = true;
            }

            if (_spawnTimer >= 100)
            {
                _introDone = true;
                NPC.dontTakeDamage = false;
                NPC.velocity = Vector2.Zero;
                _stateDuration = GetStateDuration(0);
                _currentState = 0;
                _stateTimer = 0;
                NPC.rotation = 0f;
                NPC.netUpdate = true;
            }
        }

        // ─────────── 状态切换 ───────────
        private void SwitchState()
        {
            // 血量低于 40% 后不再环绕，只会直冲/突刺
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            int newState;
            if (hpRatio < 0.4f)
                newState = Main.rand.Next(2); // 0 或 1
            else
                newState = (_currentState + 1 + Main.rand.Next(2)) % 3; // 随机切到不同状态

            _currentState = newState;
            _stateTimer = 0;
            _stateDuration = GetStateDuration(newState);
            _isDashing = false;
            _rapidDashCount = 0;
            _dashCooldown = 0;
            NPC.velocity *= 0.3f; // 切换时减速
            NPC.netUpdate = true;
        }

        private int GetStateDuration(int state)
        {
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            int baseDuration = state switch
            {
                0 => 360, // 蓄力冲刺（含多次蓄力→冲刺循环）
                1 => 300, // 连续突刺
                2 => 450, // 环绕俯冲
                _ => 360
            };
            // 血量越低状态持续越短
            return (int)(baseDuration * (0.65f + hpRatio * 0.35f));
        }

        // ─────────── 状态 0：蓄力冲刺 ───────────
        // 流程：移动到偏移位置 → 短暂蓄力(预警线) → 高速冲刺 → 滑行 → 循环
        private void StateChargeDash(Player player, float speedScale, float playerFactor)
        {
            float chargeSpeed = 20.7f * speedScale * playerFactor;
            int chargeUpTime = Math.Max(30, (int)(75 / speedScale));    // 蓄力帧数（更长）
            int dashTime = Math.Max(18, (int)(40 / speedScale));         // 冲刺帧数（更长）

            if (_dashCooldown > 0)
            {
                // 冷却期间缓慢漂移，带惯性
                Vector2 offset = (NPC.Center - player.Center).SafeNormalize(Vector2.UnitY) * 320f;
                offset = offset.RotatedBy(Math.Sin(_stateTimer * 0.012f) * 0.6f);
                Vector2 desiredVel = (player.Center + offset - NPC.Center) * 0.05f;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, InertiaFactor);
                return;
            }

            if (!_isDashing)
            {
                // 蓄力阶段：缓慢减速 + 预警粒子
                NPC.velocity *= 0.95f;
                Vector2 dashDir = (player.Center + player.velocity * 25f - NPC.Center).SafeNormalize(Vector2.UnitY);

                // 预警线
                if (_stateTimer % 8 == 0 && Main.netMode != NetmodeID.Server)
                {
                    for (float d = 0; d < 500f; d += 20f)
                    {
                        Vector2 pos = NPC.Center + dashDir * d;
                        Dust dust = Dust.NewDustPerfect(pos, DustID.GoldFlame,
                            dashDir * 0.3f, 180, default, 1.8f);
                        dust.noGravity = true;
                    }
                }

                // 蓄力完成 → 冲刺
                if (_stateTimer % chargeUpTime == chargeUpTime - 1)
                {
                    BeginDash(NPC.Center + dashDir * 600f, chargeSpeed);
                    NPC.netUpdate = true;
                }
            }
            else
            {
                // 冲刺中，带惯性微量追踪
                _dashTimer++;
                Vector2 toTarget = (player.Center + player.velocity * 10f - NPC.Center).SafeNormalize(Vector2.UnitY);
                NPC.velocity = Vector2.Lerp(NPC.velocity, toTarget * chargeSpeed, 0.015f);

                // 冲刺拖尾
                if (_dashTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
                    Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                        -NPC.velocity * 0.1f, 100, default, 2f).noGravity = true;

                // 冲刺结束 → 进入冷却
                if (_dashTimer >= dashTime)
                {
                    _isDashing = false;
                    _dashCooldown = Math.Max(25, (int)(60 / speedScale));
                }
            }
        }

        // ─────────── 状态 1：连续突刺 ───────────
        // 短蓄力 → 冲刺 → 立刻再蓄力 → 冲刺，连冲 5 次
        private void StateRapidDash(Player player, float speedScale, float playerFactor)
        {
            float rapidSpeed = 25.2f * speedScale * playerFactor;
            int rapidCharge = Math.Max(12, (int)(32 / speedScale));
            int rapidDashTime = Math.Max(12, (int)(24 / speedScale));
            int rapidCooldown = Math.Max(18, (int)(32 / speedScale));

            if (_dashCooldown > 0)
            {
                NPC.velocity *= 0.96f;
                return;
            }

            if (!_isDashing)
            {
                // 蓄力减速更温和
                NPC.velocity *= 0.94f;

                // 短蓄力预警（闪烁线）
                if (_stateTimer % 5 == 0 && Main.netMode != NetmodeID.Server)
                {
                    Vector2 dir = (player.Center + player.velocity * 15f - NPC.Center).SafeNormalize(Vector2.UnitY);
                    for (float d = 0; d < 400f; d += 25f)
                        Dust.NewDustPerfect(NPC.Center + dir * d, DustID.GoldFlame,
                            dir * 0.2f, 150, default, 1.2f).noGravity = true;
                }

                if (_stateTimer % rapidCharge == rapidCharge - 1)
                {
                    Vector2 dir = (player.Center + player.velocity * 25f - NPC.Center).SafeNormalize(Vector2.UnitY);
                    BeginDash(NPC.Center + dir * 500f, rapidSpeed);
                    _rapidDashCount++;
                    NPC.netUpdate = true;
                }
            }
            else
            {
                _dashTimer++;
                Vector2 toTarget = (player.Center + player.velocity * 8f - NPC.Center).SafeNormalize(Vector2.UnitY);
                NPC.velocity = Vector2.Lerp(NPC.velocity, toTarget * rapidSpeed, 0.02f);

                if (_dashTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
                    Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                        -NPC.velocity * 0.08f, 80, default, 1.5f).noGravity = true;

                if (_dashTimer >= rapidDashTime)
                {
                    _isDashing = false;
                    _dashCooldown = rapidCooldown;
                }
            }

            // 冲完 MaxRapidDashes 次后长时间休息
            if (_rapidDashCount >= MaxRapidDashes)
            {
                _dashCooldown = 100;
                _rapidDashCount = MaxRapidDashes + 1;
            }
        }

        // ─────────── 状态 2：环绕俯冲 ───────────
        // Boss 围绕玩家旋转，每旋转一定角度后突然俯冲
        private void StateOrbitDash(Player player, float speedScale, float playerFactor)
        {
            float orbitRadius = 200f + (float)Math.Sin(_stateTimer * 0.01f) * 70f;
                        float dashSpeed = 22.5f * speedScale * playerFactor;
            int orbitFramesPerDash = Math.Max(40, (int)(110 / speedScale)); // 每多少帧俯冲一次

            if (_dashCooldown > 0)
            {
                // 冷却中继续缓慢旋转
                _orbitAngle += 0.018f * speedScale;
                Vector2 orbitPos = player.Center + new Vector2(
                    (float)Math.Cos(_orbitAngle) * orbitRadius,
                    (float)Math.Sin(_orbitAngle) * orbitRadius * 0.6f);
                Vector2 desiredVel = (orbitPos - NPC.Center) * 0.1f;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, InertiaFactor * 0.7f);
                return;
            }

            if (!_isDashing)
            {
                // 旋转阶段，更平滑
                _orbitAngle += 0.02f * speedScale;
                Vector2 orbitPos = player.Center + new Vector2(
                    (float)Math.Cos(_orbitAngle) * orbitRadius,
                    (float)Math.Sin(_orbitAngle) * orbitRadius * 0.6f);
                Vector2 desiredVel = (orbitPos - NPC.Center) * 0.08f;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, InertiaFactor * 0.6f);

                // 环绕粒子轨迹
                if (_stateTimer % 4 == 0 && Main.netMode != NetmodeID.Server)
                    Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                        Vector2.Zero, 60, default, 1f).noGravity = true;

                // 俯冲前预警
                if (_stateTimer % orbitFramesPerDash >= orbitFramesPerDash - 20)
                {
                    Vector2 dashDir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                    if (_stateTimer % 5 == 0 && Main.netMode != NetmodeID.Server)
                    {
                        for (float d = 0; d < 450f; d += 18f)
                            Dust.NewDustPerfect(NPC.Center + dashDir * d, DustID.GoldFlame,
                                dashDir * 0.4f, 180, default, 2f).noGravity = true;
                    }
                }

                // 触发俯冲
                if (_stateTimer % orbitFramesPerDash == orbitFramesPerDash - 1)
                {
                    BeginDash(player.Center + player.velocity * 30f, dashSpeed);
                    NPC.netUpdate = true;
                }
            }
            else
            {
                // 俯冲中，惯性更大
                _dashTimer++;
                Vector2 toTarget = (player.Center + player.velocity * 15f - NPC.Center).SafeNormalize(Vector2.UnitY);
                NPC.velocity = Vector2.Lerp(NPC.velocity, toTarget * dashSpeed, 0.025f);

                if (_dashTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
                    Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                        -NPC.velocity * 0.1f, 100, default, 2f).noGravity = true;

                if (_dashTimer >= 25)
                {
                    _isDashing = false;
                    _dashCooldown = Math.Max(25, (int)(60 / speedScale));
                }
            }
        }
        public override void OnKill(){
            BossTrackingSystem.downedStarRusher = true;
            for (int i = 0; i < 40; i++)
            {
                float a = MathHelper.TwoPi * i / 40f;
                Vector2 vel = a.ToRotationVector2() * Main.rand.NextFloat(6f, 20f);
                // 用原版坠落之星做效果弹幕
                Projectile.NewProjectile(NPC.GetSource_Death(), NPC.Center, vel,
                    ProjectileID.FallingStar, 1, 0f);
            }
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            // 经典模式
            LeadingConditionRule classic = new LeadingConditionRule(new Conditions.NotExpert());
            classic.OnSuccess(ItemDropRule.Common(ItemID.FallenStar, 1, 20, 40));
            classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.StellarFragment>(), 1, 10, 20));
            classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.Accelerate>(), 1));
            npcLoot.Add(classic);

            // 专家+
            LeadingConditionRule expert = new LeadingConditionRule(new Conditions.IsExpert());
            expert.OnSuccess(ItemDropRule.Common(ItemID.FallenStar, 1, 30, 60));
            expert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.StellarFragment>(), 1, 15, 25));
            expert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.Accelerate>(), 1));
            npcLoot.Add(expert);
        }

        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.SuperHealingPotion;
        }
    }
}
