using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria.GameContent.ItemDropRules;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Content.Items.Accessories;
using TheStarGodSword.Common.Systems;
using TheStarGodSword.Helpers;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 异变魔眼 —— 类似双子魔眼·魔焰眼的运动方式。
    /// 一阶段：盘旋射击 + 冲刺。半血进入二阶段：狂暴冲刺 + 召唤小弟 + 连续喷吐。
    /// </summary>
    [AutoloadBossHead]
    public class MutantEye : ModNPC
    {
        /// <summary>是否存在处于二阶段的异变魔眼，供 SceneEffect 等读取</summary>
        public static bool AnyInPhase2;

        private const float CatchUpDistance = 3000f;
        private const float CatchUpSpeedFactor = 0.025f;

        // ── 状态机 ──
        private int _currentState;       // 0=盘旋射击, 1=冲刺攻击
        private int _stateTimer;
        private int _stateDuration;
        private bool _isPhase2;

        // ── 冲刺 ──
        private bool _isCharging;
        private int _chargeTimer;
        private int _chargeCooldown;
        private Vector2 _chargeTarget;
        private int _chargeCount;        // 本轮已冲刺次数

        // ── 射击 ──
        private int _shootTimer;

        // ── 激光 ──
        private int _laserTimer;
        private float _laserAngle;
        private float _laserLength;
        private float _laserWidthScale;

        // ── 小弟 ──
        private int _minionTimer;

        // ── 登场 ──
        private bool _introDone;
        private int _spawnTimer;
        private Vector2 _flyStart;    // 飞来起点

        // ── 转阶段 ──
        private int _transitionTimer;

        /// <summary>变身结束后的光球爆发计时（倒计时到 0）。</summary>
        private int _shockwaveTimer;




        // ── 二阶段动态减伤：DPS 窗口缩放 ──
        private const float DrBaseThreshold = 5000f; // 二阶段开始时秒伤线
        private const int DrStageFrames = 20 * 60;   // 每 20 秒抬高一次
        private const int DrStageCount = 3;          // 抬高 3 次后取消
        private const int DrWindow = 60;             // 秒伤统计窗口（1 秒）
        private readonly Queue<(int frame, float damage)> _recentHits = new Queue<(int frame, float damage)>();
        private float _windowSum;
        private int _drStage;
        private int _drStageTimer;

        // ── 死亡动画 ──
        private bool _isDying;
        private int _deathTimer;
        private bool _deathComplete;

        // ── 反风筝 ──
        private int _originalDamage = -1;

        // ── 绘制 ──
        private float _pulseTimer;

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.TrailCacheLength[Type] = 8;
            NPCID.Sets.TrailingMode[Type] = 3;
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.3f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
        }

        public override void SetDefaults()
        {
            NPC.width = 110;
            NPC.height = 110;
            NPC.damage = 200;
            NPC.defense = 80;
            NPC.lifeMax = 760000;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(platinum: 1, gold: 80);
            NPC.boss = true;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.aiStyle = -1;
            Music = MusicID.Boss2;
            NPC.netAlways = true;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 760000;
            NPC.damage = 200;
            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f;
            else if (Main.masterMode)   mult = 1.5f;
            else if (Main.expertMode)   mult = 1.3f;
            NPC.damage = (int)(NPC.damage * mult);
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_currentState);
            writer.Write(_stateTimer);
            writer.Write(_stateDuration);
            writer.Write(_isPhase2);
            writer.Write(_isCharging);
            writer.Write(_chargeTimer);
            writer.Write(_chargeCooldown);
            writer.Write(_chargeCount);
            writer.Write(_shootTimer);
            writer.Write(_laserTimer);
            writer.Write(_laserAngle);
            writer.Write(_laserLength);
            writer.Write(_laserWidthScale);
            writer.Write(_minionTimer);
            writer.Write(_introDone);
            writer.Write(_spawnTimer);
            writer.Write(_transitionTimer);
            writer.Write(_isDying);
            writer.Write(_deathTimer);
            writer.Write(_deathComplete);
            writer.Write(_drStage);
            writer.Write(_drStageTimer);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _currentState = reader.ReadInt32();
            _stateTimer = reader.ReadInt32();
            _stateDuration = reader.ReadInt32();
            _isPhase2 = reader.ReadBoolean();
            _isCharging = reader.ReadBoolean();
            _chargeTimer = reader.ReadInt32();
            _chargeCooldown = reader.ReadInt32();
            _chargeCount = reader.ReadInt32();
            _shootTimer = reader.ReadInt32();
            _laserTimer = reader.ReadInt32();
            _laserAngle = reader.ReadSingle();
            _laserLength = reader.ReadSingle();
            _laserWidthScale = reader.ReadSingle();
            _minionTimer = reader.ReadInt32();
            _introDone = reader.ReadBoolean();
            _spawnTimer = reader.ReadInt32();
            _transitionTimer = reader.ReadInt32();
            _isDying = reader.ReadBoolean();
            _deathTimer = reader.ReadInt32();
            _deathComplete = reader.ReadBoolean();
            _drStage = reader.ReadInt32();
            _drStageTimer = reader.ReadInt32();
        }

        // ─────────── 绘制 ───────────
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // 二阶段换贴图（类似克眼），没有 Phase2 贴图则退化为原贴图
            Texture2D texture;
            if (_isPhase2 && ModContent.HasAsset(Texture + "_Phase2"))
                texture = ModContent.Request<Texture2D>(Texture + "_Phase2").Value;
            else
                texture = ModContent.Request<Texture2D>(Texture).Value;

            Vector2 origin = texture.Size() / 2f;
            SpriteEffects effects = NPC.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            // 发光贴图：Glow_Phase2 > Glow > 原贴图
            Texture2D glowTex;
            if (_isPhase2 && ModContent.HasAsset(Texture + "_Glow_Phase2"))
                glowTex = ModContent.Request<Texture2D>(Texture + "_Glow_Phase2").Value;
            else if (ModContent.HasAsset(Texture + "_Glow"))
                glowTex = ModContent.Request<Texture2D>(Texture + "_Glow").Value;
            else
                glowTex = texture;

            float baseScale = 1.5f;
            float rot = NPC.rotation + MathHelper.Pi + MathHelper.ToRadians(15);

            // 贴图沿面向方向偏移（基于旋转而非速度，静止时不跳变）
            Vector2 facingDir = (NPC.rotation - MathHelper.PiOver2).ToRotationVector2();
            Vector2 drawOffset = facingDir * -45f;
            Vector2 drawPos = NPC.Center + drawOffset - screenPos;

            // ── 发光层：16层纯白剪影，心跳脉动，外层胀缩为主 ──
            float raw = (float)Math.Sin(_pulseTimer);
            float pulse = raw * raw;  // 0→1 尖锐峰值
            int glowLayers = 16;
            for (int g = 0; g < glowLayers; g++)
            {
                float t = g / (float)(glowLayers - 1);  // 0 → 1
                float baseGlowScale = baseScale + 0.007f * (g + 1);
                // 小幅胀缩：内层微动，外层略大，总体克制
                float scalePulse = baseGlowScale * (1f + pulse * 0.006f * (g + 1));
                // 透明度：快降长尾，最外层趋近于 0
                float glowAlpha = (1f / (1f + t * 10f)) * (0.5f + 0.5f * pulse);
                spriteBatch.Draw(glowTex, drawPos, null,
                    Color.White * glowAlpha, rot, origin, scalePulse, effects, 0f);
            }

            // ── 残影：加法叠加滞后副本（冲刺时更多、更亮） ──
            // 原来只在普通过渡时画 3~6 层 AlphaBlend 副本，冲刺时速度太快、副本间隔 22px 以上，
            // 看起来只是"糊了几个影子"。改成加法 + 发光贴图 + 更密的层数，冲刺才有"拖出残像"的速度感。
            float speed = NPC.velocity.Length();
            if (speed > 4f && Main.netMode != NetmodeID.Server)
            {
                bool dashing = _isCharging;
                int copies = dashing ? (_isPhase2 ? 9 : 7) : (_isPhase2 ? 4 : 2);
                float baseAlpha = dashing ? 0.34f : 0.20f;
                Color ghostColor = _isPhase2 ? new Color(255, 120, 60) : new Color(255, 215, 120);

                VfxBatch.BeginAdditive();
                for (int i = 0; i < copies; i++)
                {
                    int idx = i + 1;
                    if (idx >= NPC.oldPos.Length)
                        break;

                    float progress = i / (float)copies;
                    float alpha = baseAlpha * (1f - progress) * (1f - progress);   // 平方衰减，尾巴收得干净
                    float scale = baseScale * (1f - progress * 0.15f);             // 越旧越小，产生纵深
                    Vector2 oldFacing = (NPC.oldRot[idx] - MathHelper.PiOver2).ToRotationVector2();
                    Vector2 trailPos = NPC.oldPos[idx] + NPC.Size / 2f - oldFacing * 45f - screenPos;
                    float trailRot = NPC.oldRot[idx] + MathHelper.Pi + MathHelper.ToRadians(15);

                    spriteBatch.Draw(glowTex, trailPos, null, ghostColor * alpha,
                        trailRot, origin, scale, effects, 0f);
                }
                VfxBatch.End();
            }

            // ── 激光：与星辉激光同源，直接共用 LaserBeam 的双高斯剖面（外晕 + 锐白芯 + 边缘火花） ──
            if (_currentState == 2 && _transitionTimer <= 0 && (_laserTimer < 45 || _laserLength > 10f))
            {
                Vector2 laserDir = _laserAngle.ToRotationVector2();
                // drawPos 是屏幕坐标，LaserBeam 要世界坐标
                Vector2 laserStartWorld = NPC.Center + drawOffset + laserDir * 82.5f;
                float vfxTime = (float)Main.GlobalTimeWrappedHourly * 60f;

                // 同源：一阶段沿用金色，二阶段换成"灼热红橙"
                LaserBeam.Style style = _isPhase2 ? LaserBeam.MutantEye : LaserBeam.StarLaser;

                VfxBatch.BeginAdditive();

                if (_laserTimer < 45)
                {
                    // 蓄力：向内收缩的星芒环 + 极淡瞄准线（原来是 alpha 0.08 的实心矩形，又粗又假）
                    float cp = _laserTimer / 45f;
                    LaserBeam.DrawChargeRing(laserStartWorld, _laserAngle, cp, vfxTime, style.Body);

                    style.Opacity = 0.03f + cp * 0.09f;
                    style.SparkCount = 0;
                    LaserBeam.DrawBeam(laserStartWorld, _laserAngle, 1200f, 0.6f + cp * 2.0f, style, vfxTime * 0.5f);
                }
                else if (_laserLength > 10f)
                {
                    int firingTime = _laserTimer - 45;

                    // 开火前 6 帧过冲
                    float over = 1f;
                    if (firingTime < 6)
                        over = 1.8f - firingTime / 6f * 0.8f;

                    float coreHalf = 34f * _laserWidthScale;
                    LaserBeam.DrawBeam(laserStartWorld, _laserAngle, _laserLength, coreHalf, style, vfxTime, over);

                    LaserBeam.DrawMuzzleFlare(laserStartWorld, _laserAngle,
                        26f + _laserWidthScale * 44f, style.Body, 0.45f + _laserWidthScale * 0.5f);
                }

                VfxBatch.End();
            }

            // ── 本体 ──
            spriteBatch.Draw(texture, drawPos, null, Color.White, rot, origin, baseScale, effects, 0f);

            // ── 转阶段光球：盖在本体上，中心缓慢膨胀、由白转黄；变身结束瞬间迅速扩大消散 ──
            Texture2D orbTex = VfxKit.SoftOrb;
            if (orbTex != null && (_transitionTimer > 0 || _shockwaveTimer > 0))
            {
                float size;
                float alpha;
                Color orbColor;

                if (_transitionTimer > 0)
                {
                    float p = 1f - _transitionTimer / 150f;                       // 0 → 1
                    // 直径要盖过 Boss 本体（约 160~180px），末段到 620px 才能"淹没"它
                    size = MathHelper.Lerp(180f, 620f, p * p);                    // 先慢后快的膨胀
                    alpha = 0.50f + 0.40f * p;
                    orbColor = Color.Lerp(Color.White, new Color(255, 215, 110),
                        MathHelper.Clamp(p * 1.25f, 0f, 1f));                     // 白 → 黄
                }
                else
                {
                    float p = 1f - _shockwaveTimer / 26f;                         // 0 → 1
                    size = MathHelper.Lerp(620f, 1700f, 1f - (1f - p) * (1f - p)); // 迅速扩散到整屏
                    alpha = (1f - p) * (1f - p) * 0.95f;                          // 平方衰减
                    orbColor = new Color(255, 235, 175);
                }

                VfxBatch.BeginAdditive();
                VfxKit.Glow(NPC.Center, orbTex, orbColor, size, alpha, 0f, 4, 0.45f);
                VfxBatch.End();
            }

            return false;
        }

        // ─────────── AI 主入口 ───────────
        public override void AI()
        {
            NPC.timeLeft = 7200; // 防止自动消失

            if (_shockwaveTimer > 0)
                _shockwaveTimer--;

            // ── 死亡动画 ──
            if (_isDying)
            {
                DoDeathAnimation();
                return;
            }
            Player player = Main.player[NPC.target];
            if (!player.active || player.dead)
            {
                NPC.EncourageDespawn(0);
                NPC.timeLeft = 0;
                AnyInPhase2 = false;
                return;
            }
            NPC.TargetClosest(true);

            // 登场动画
            if (!_introDone)
            {
                DoIntro(player);
                return;
            }

            // 距离追赶
            float distToPlayer = Vector2.Distance(NPC.Center, player.Center);
            if (distToPlayer > CatchUpDistance)
            {
                float playerFactor = GetPlayerSpeedFactor(player);
                float catchUpSpeed = distToPlayer * CatchUpSpeedFactor * playerFactor;
                Vector2 desiredVel = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * catchUpSpeed;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.12f * playerFactor);
                if (_chargeCooldown > 0) _chargeCooldown--;
                return;
            }

            // 半血换阶段（_transitionTimer > 0 期间不重复触发）
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            if (hpRatio <= 0.5f && !_isPhase2 && _transitionTimer <= 0)
            {
                EnterPhase2();
            }

            // 转阶段旋转过渡中（克眼式），暂停正常 AI
            if (_transitionTimer > 0)
            {
                DoPhaseTransition(player);
                return;
            }

            float speedScale = _isPhase2 ? (1f + (0.5f - hpRatio) * 4f) : 1f;

            // 反风筝：检测 Fast/FastPro 饰品
            float playerSpeedFactor = GetPlayerSpeedFactor(player);
            speedScale *= playerSpeedFactor;

            // 伤害同步提速
            if (_originalDamage < 0) _originalDamage = NPC.damage;
            NPC.damage = (int)(_originalDamage * playerSpeedFactor);

            // 状态机
            _stateTimer++;
            if (_stateTimer >= _stateDuration)
                SwitchState(speedScale);

            switch (_currentState)
            {
                case 0: StateHoverShoot(player, speedScale); break;
                case 1: StateChargeAttack(player, speedScale); break;
                case 2: StateLaser(player, speedScale); break;
            }

            // 旋转（激光状态由 StateLaser 自行控制）
            if (_currentState != 2)
            {
                if (_isCharging)
                    NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
                else if (NPC.velocity.Length() > 0.5f)
                    NPC.rotation = NPC.rotation.AngleLerp(NPC.velocity.ToRotation() + MathHelper.PiOver2, 0.06f);
            }

            // 冷却递减
            if (_chargeCooldown > 0) _chargeCooldown--;
            if (_shootTimer > 0) _shootTimer--;

            // 二阶段动态减伤：每 20 秒抬高一次 DPS 阈值，3 次后取消
            if (_isPhase2 && _drStage < DrStageCount)
            {
                _drStageTimer++;
                if (_drStageTimer >= DrStageFrames)
                {
                    _drStageTimer = 0;
                    _drStage++;
                    NPC.netUpdate = true;
                }
            }

            // 发光脉动：血量越低越快，60→180次/分钟
            float pulseMin = MathHelper.TwoPi / 60f;
            float pulseMax = MathHelper.TwoPi / 20f;
            _pulseTimer += MathHelper.Lerp(pulseMin, pulseMax, 1f - hpRatio);
        }

        private static float GetPlayerSpeedFactor(Player player)
        {
            for (int i = 3; i < 8 + player.extraAccessorySlots; i++)
            {
                if (player.armor[i].type == ModContent.ItemType<Items.Accessories.StarCoreFastPro>())
                    return 2.5f;  // FastPro: 2.5×
                if (player.armor[i].type == ModContent.ItemType<Items.Accessories.StarCoreFast>())
                    return 1.8f;  // Fast: 1.8×
            }
            return 1f;  // Stellar/无: 不变
        }

        // ─────────── 登场：远程高速飞来 ───────────
        private void DoIntro(Player player)
        {
            _spawnTimer++;
            NPC.dontTakeDamage = true;

            if (_spawnTimer == 1)
            {
                // 从玩家一侧 1800 像素外出发
                float side = Main.rand.NextBool() ? 1f : -1f;
                _flyStart = player.Center + new Vector2(side * 1800f, -400f);
                NPC.Center = _flyStart;
            }

            Vector2 target = player.Center + new Vector2(0, -280);

            if (_spawnTimer <= 50)
            {
                // 加速冲向玩家
                float t = _spawnTimer / 50f;
                NPC.Center = Vector2.Lerp(_flyStart, target, t * t);  // 加速曲线
                NPC.velocity = (target - _flyStart) / 50f * (t * 2f);
                NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
            }
            else if (_spawnTimer <= 80)
            {
                // 掠过玩家后减速
                float t = (_spawnTimer - 50f) / 30f;
                NPC.Center = Vector2.Lerp(NPC.Center, target, t * 0.15f);
                NPC.velocity *= 0.85f;
                NPC.rotation = NPC.rotation.AngleLerp(
                    (player.Center - NPC.Center).ToRotation() + MathHelper.PiOver2, 0.1f);
            }

            // 尾迹粒子
            if (_spawnTimer % 2 == 0 && Main.netMode != NetmodeID.Server)
            {
                Vector2 back = NPC.velocity.Length() > 0.5f ? -Vector2.Normalize(NPC.velocity) : Vector2.UnitY;
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(40f, 40f),
                    DustID.YellowStarDust, back * 4f + Main.rand.NextVector2Circular(2f, 2f),
                    150, default, 2f).noGravity = true;
            }

            if (_spawnTimer >= 80)
            {
                _introDone = true;
                NPC.dontTakeDamage = false;
                NPC.velocity = Vector2.Zero;
                _stateDuration = GetStateDuration(0);
                _currentState = 0;
                _stateTimer = 0;
                NPC.rotation = (player.Center - NPC.Center).ToRotation() + MathHelper.PiOver2;
                NPC.netUpdate = true;
            }
        }

        // ─────────── 半血进入二阶段 ───────────
        private void EnterPhase2()
        {
            // 不立即设 _isPhase2，外观在旋转结束后才切换
            _transitionTimer = 150; // 2.5 秒旋转过渡
            _isCharging = false;
            _chargeCooldown = 0;
            _chargeCount = 0;
            _drStage = 0;
            _drStageTimer = 0;
            _recentHits.Clear();
            _windowSum = 0f;
            NPC.velocity = Vector2.Zero;
            NPC.dontTakeDamage = true;
            NPC.netUpdate = true;

            SoundEngine.PlaySound(SoundID.NPCDeath13, NPC.Center);
        }

        // ─────────── 转阶段过渡（克眼式旋转） ───────────
        private void DoPhaseTransition(Player player)
        {
            _transitionTimer--;

            // 疯狂旋转
            // 开始慢后面快
            float spinSpeed = 0.1f + (1f - _transitionTimer / 150f) * 0.5f;
            NPC.rotation += spinSpeed;
            NPC.velocity *= 0.9f;

            // 旋转粒子
            if (_transitionTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
            {
                Vector2 orbit = (NPC.rotation + Main.rand.NextFloat(-0.5f, 0.5f)).ToRotationVector2() * 60f;
                Dust.NewDustPerfect(NPC.Center + orbit, DustID.GoldFlame,
                    orbit.SafeNormalize(Vector2.UnitY) * 2f, 150, default, 2f).noGravity = true;
            }

            // 过渡期间召唤小弟
            if (_transitionTimer % 15 == 0)
                SpawnMinion();

            // 旋转结束，正式切换外观 + 粒子爆炸
            if (_transitionTimer <= 0)
            {
                _isPhase2 = true;
                AnyInPhase2 = true;
                NPC.dontTakeDamage = false;
                NPC.velocity = Vector2.Zero;
                NPC.rotation = (player.Center - NPC.Center).ToRotation() + MathHelper.PiOver2;
                _stateDuration = GetStateDuration(0);
                _currentState = 0;
                _stateTimer = 0;
                NPC.netUpdate = true;

                // 变阶段：180 颗 dust → 两层配方爆发 + 屏幕闪 + 两圈冲击环
                // 观感提升靠的是"层次 + 时间曲线 + 屏幕反馈"，不是数量。
                SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, NPC.Center);
                if (Main.netMode != NetmodeID.Server)
                {
                    VfxKit.Burst(NPC.Center, new Color(255, 200, 110), 2);
                    VfxKit.Burst(NPC.Center, new Color(255, 240, 220), 1);
                    VfxKit.Flash(new Color(255, 235, 210), 0.34f, 16);
                    // 光球爆发计时：PreDraw 里会画一颗迅速扩大并消散的光球
                    _shockwaveTimer = 26;

                    // ── 星屑爆发：3 圈速度不同的尘埃，形成"由内向外推开"的层次 ──
                    // 单圈看起来只是一次闪光，三圈不同速度才有"冲击波一层层推出去"的观感。
                    for (int ring = 0; ring < 3; ring++)
                    {
                        int count = 48;
                        float speed = 5f + ring * 5f;
                        for (int i = 0; i < count; i++)
                        {
                            float ang = MathHelper.TwoPi * i / count + ring * 0.07f;
                            Vector2 vel = ang.ToRotationVector2() * Main.rand.NextFloat(speed * 0.8f, speed * 1.2f);
                            Dust d = Dust.NewDustPerfect(NPC.Center,
                                ring == 1 ? DustID.YellowStarDust : DustID.GoldFlame,
                                vel, 100, default, 1.8f + ring * 0.7f);
                            d.noGravity = true;
                        }
                    }

                    // ── 星星射弹：一圈小星星向外飞散（纯视觉，伤害 0） ──
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        const int starCount = 22;
                        for (int i = 0; i < starCount; i++)
                        {
                            float ang = MathHelper.TwoPi * i / starCount + Main.rand.NextFloat(-0.08f, 0.08f);
                            Vector2 vel = ang.ToRotationVector2() * Main.rand.NextFloat(8f, 16f);
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, vel,
                                ProjectileID.FallingStar, 0, 0f);
                        }
                    }

                    // 震屏：短促、强、带方向感
                    ScreenShake.Add("MutantEyePhase2", NPC.Center,
                        Main.rand.NextVector2Circular(1f, 1f), 16f, 7f, 34, 1800f);
                }
            }
        }

        // ─────────── 状态切换 ───────────
        private void SwitchState(float speedScale)
        {
            int maxState = _isPhase2 ? 3 : 2;
            int newState = (_currentState + 1) % maxState;
            _currentState = newState;
            _stateTimer = 0;
            _stateDuration = GetStateDuration(newState);
            _isCharging = false;
            _chargeCount = 0;
            _chargeCooldown = 0;
            if (newState == 2)
            {
                _laserTimer = 0;
                _laserLength = 0;
                _laserWidthScale = 0f;
                _laserAngle = (Main.player[NPC.target].Center - NPC.Center).ToRotation();
            }
            NPC.velocity *= 0.3f;
            NPC.netUpdate = true;
        }

        private int GetStateDuration(int state)
        {
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            int baseDuration = state switch
            {
                0 => _isPhase2 ? 240 : 360,
                1 => _isPhase2 ? 650 : 360,
                2 => 504,  // 激光持续 8.4 秒
                _ => 360
            };
            return (int)(baseDuration * (0.6f + hpRatio * 0.4f));
        }

        // ─────────── 状态 0：盘旋射击 ───────────
        private void StateHoverShoot(Player player, float speedScale)
        {
            float hoverSpeed = (_isPhase2 ? 14f : 10f) * speedScale;
            float hoverRadius = _isPhase2 ? 180f : 260f;

            // 围绕玩家盘旋的偏移位置
            float angle = _stateTimer * (_isPhase2 ? 0.04f : 0.025f);
            Vector2 hoverOffset = new Vector2(
                (float)Math.Cos(angle) * hoverRadius,
                (float)Math.Sin(angle * 0.7f) * hoverRadius * 0.5f - 60f);
            Vector2 targetPos = player.Center + hoverOffset;

            // 平滑移向盘旋位置
            Vector2 desiredVel = (targetPos - NPC.Center) * 0.06f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.05f);

            // 面向玩家
            NPC.rotation = NPC.rotation.AngleLerp(
                (player.Center - NPC.Center).ToRotation() + MathHelper.PiOver2, 0.03f);

            // 射击逻辑
            int shootInterval = _isPhase2 ? 25 : 40;
            if (_shootTimer <= 0 && _stateTimer > 30)
            {
                ShootAtPlayer(player);
                _shootTimer = shootInterval;
            }

            // 一阶段偶尔召唤，二阶段频繁召唤
            int minionInterval = _isPhase2 ? 40 : 100;
            if (_stateTimer > 30 && _stateTimer % minionInterval == 0)
            {
                SpawnMinion();
            }
        }

        private void ShootAtPlayer(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
            float speed = _isPhase2 ? 9f : 7f;
            int projectileType = ModContent.ProjectileType<StarDustHostile>();

            // 与 StellarCore.ShootFinalStar 相同
            int damage;
            if (Main.getGoodWorld)
                damage = 70;
            else if (Main.masterMode)
                damage = 75;
            else if (Main.expertMode)
                damage = 90;
            else
                damage = 140;

            if (_isPhase2)
            {
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 spread = dir.RotatedBy(i * 0.15f) * speed;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, spread,
                        projectileType, damage, 3f);
                }
            }
            else
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 spread = dir.RotatedBy(i * 0.12f) * speed;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, spread,
                        projectileType, damage, 2.5f);
                }
            }

            SoundEngine.PlaySound(SoundID.Item17, NPC.Center);
        }

        // ─────────── 状态 1：冲刺攻击 ───────────
        private void StateChargeAttack(Player player, float speedScale)
        {
            float chargeSpeed = (_isPhase2 ? 22f : 16f) * speedScale;
            int chargeUpTime = _isPhase2 ? 25 : 45;     // 蓄力帧数
            int chargeDashTime = _isPhase2 ? 22 : 30;    // 冲刺帧数
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            int maxCharges;
            if (!_isPhase2)
                maxCharges = 3;
            else if (hpRatio <= 0.1f)
                maxCharges = 6;
            else if (hpRatio <= 0.3f)
                maxCharges = 5;
            else
                maxCharges = 4;

            // 冲完所有段数且不在冲刺中 → 直接切下一状态
            if (_chargeCount >= maxCharges && !_isCharging)
            {
                SwitchState(speedScale);
                return;
            }

            if (_chargeCooldown > 0)
            {
                // 冷却中缓慢接近玩家
                Vector2 offset = (NPC.Center - player.Center).SafeNormalize(Vector2.UnitY) * 300f;
                Vector2 desiredVel = (player.Center + offset - NPC.Center) * 0.04f;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.04f);
                return;
            }

            if (!_isCharging)
            {
                // 蓄力阶段
                NPC.velocity *= 0.94f;

                Vector2 dashDir = (player.Center + player.velocity * (_isPhase2 ? 30f : 20f) - NPC.Center)
                    .SafeNormalize(Vector2.UnitY);

                // 触发冲刺
                if (_stateTimer % chargeUpTime == chargeUpTime - 1)
                {
                    BeginCharge(NPC.Center + dashDir * 650f, chargeSpeed);

                    // 二阶段冲刺时也发射弹幕
                    if (_isPhase2)
                        ShootAtPlayer(player);

                    _chargeCount++;
                    NPC.netUpdate = true;
                }
            }
            else
            {
                // 冲刺中
                _chargeTimer++;

                // 二阶段：冲刺过程中持续在身后撒弹幕
                if (_isPhase2 && _chargeTimer % 15 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 back = -NPC.velocity.SafeNormalize(Vector2.UnitY);
                    int trailDmg;
                    if (Main.getGoodWorld)
                        trailDmg = 70;
                    else if (Main.masterMode)
                        trailDmg = 70;
                    else if (Main.expertMode)
                        trailDmg = 85;
                    else
                        trailDmg = 140;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                        back.RotatedBy(Main.rand.NextFloat(-0.4f, 0.4f)) * 5f,
                        ModContent.ProjectileType<StarDustHostile>(), trailDmg, 2f);
                }

                // 微量追踪
                Vector2 toTarget = (player.Center + player.velocity * 10f - NPC.Center)
                    .SafeNormalize(Vector2.UnitY);
                NPC.velocity = Vector2.Lerp(NPC.velocity, toTarget * chargeSpeed, 0.02f);

                // 拖尾
                if (_chargeTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
                {
                    Color trailColor = _isPhase2 ? new Color(255, 100, 30) : new Color(255, 200, 50);
                    Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame,
                        -NPC.velocity * 0.08f, 100, trailColor, 2f).noGravity = true;
                }

                if (_chargeTimer >= chargeDashTime)
                {
                    _isCharging = false;
                    _chargeCooldown = _isPhase2 ? (int)MathHelper.Lerp(5, 25, hpRatio) : Math.Max(20, (int)(50 / speedScale));
                }
            }
        }

        private void BeginCharge(Vector2 target, float speed)
        {
            _chargeTarget = target;
            _isCharging = true;
            _chargeTimer = 0;
            NPC.velocity = (target - NPC.Center).SafeNormalize(Vector2.UnitY) * speed;
            SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
        }

        // ─────────── 状态 2：持续激光 ───────────
        private void StateLaser(Player player, float speedScale)
        {
            int chargeTime = 45;  // 蓄力前摇

            if (_laserTimer < chargeTime)
            {
                // ── 蓄力阶段：减速，粒子往 BOSS 汇聚 ──
                NPC.velocity *= 0.9f;
                NPC.rotation = NPC.rotation.AngleLerp(
                    (player.Center - NPC.Center).ToRotation() + MathHelper.PiOver2, 0.06f);
                _laserAngle = _laserAngle.AngleLerp(
                    (player.Center - NPC.Center).ToRotation(), 0.06f);

                // 蓄力不再生成 dust：改用 PreDraw 里的加法蓄力环（向心收缩的星芒 + 中心核）。
                // 原版 GoldFlame / YellowStarDust 不参与加法光效的色彩体系，混进来只会让画面发脏。
                if (Main.netMode != NetmodeID.Server)
                {
                    // 枪口随蓄力逐渐照亮周围
                    Vector2 muzzle = NPC.Center + (_laserAngle.ToRotationVector2() * 82.5f);
                    float cp = _laserTimer / (float)chargeTime;
                    Lighting.AddLight(muzzle, 1.1f * cp, 0.85f * cp, 0.35f * cp);
                }
                _laserTimer++;
                return;
            }

            // ── 发射阶段 ──
            // 开火瞬间：全屏闪一下（"冲击帧"），这是最便宜的打击感
            if (_laserTimer == chargeTime && Main.netMode != NetmodeID.Server)
            {
                VfxKit.Flash(_isPhase2 ? new Color(255, 120, 60) : new Color(255, 220, 140), 0.32f, 14);
            }

            _laserTimer++;

            // 激光长度从 0 开始延伸：快→慢
            if (_laserLength < 1200f)
                _laserLength += (1200f - _laserLength) * 0.12f;
            if (_laserLength > 1195f) _laserLength = 1200f;

            // 激光宽度随发射时间逐渐展开
            int firingTime = _laserTimer - 45;
            _laserWidthScale = Math.Min(1f, firingTime / 150f);

            // 位置：缓慢漂移
            Vector2 offset = (NPC.Center - player.Center).SafeNormalize(Vector2.UnitY) * 350f;
            Vector2 desiredVel = (player.Center + offset - NPC.Center) * 0.02f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.02f);

            // 比例追踪，加阈值防振荡
            float targetRot = (player.Center - NPC.Center).ToRotation() + MathHelper.PiOver2;
            float diff = targetRot - NPC.rotation;
            while (diff > MathHelper.Pi) diff -= MathHelper.TwoPi;
            while (diff < -MathHelper.Pi) diff += MathHelper.TwoPi;
            if (Math.Abs(diff) < 0.015f)
                NPC.rotation = targetRot;
            else
                NPC.rotation += Math.Sign(diff) * Math.Abs(diff) * 0.06f;
            _laserAngle = NPC.rotation - MathHelper.PiOver2;

            // 震屏（低强度，激光方向）
            if (Main.netMode != NetmodeID.Server && _laserTimer % 5 == 0)
            {
                Terraria.Graphics.CameraModifiers.PunchCameraModifier shake =
                    new Terraria.Graphics.CameraModifiers.PunchCameraModifier(
                        NPC.Center, _laserAngle.ToRotationVector2(), 4f, 7f, 10, 1000f, "MutantEyeLaser");
                Main.instance.CameraModifiers.Add(shake);
            }

            // 伤害判定
            HurtPlayerWithLaser();
        }

        /// <summary>激光伤害判定，对所有玩家生效</summary>
        private void HurtPlayerWithLaser()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || _laserLength <= 50f)
                return;

            Vector2 laserStart = NPC.Center;
            Vector2 laserEnd = laserStart + _laserAngle.ToRotationVector2() * _laserLength;

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player plr = Main.player[i];
                if (!plr.active || plr.dead) continue;

                float collisionPoint = 0f;
                if (!Collision.CheckAABBvLineCollision(plr.position, plr.Size, laserStart, laserEnd, (int)(48 * _laserWidthScale), ref collisionPoint))
                    continue;

                plr.velocity = Vector2.Zero;
                var dashPlayer = plr.GetModPlayer<StellarDashPlayer>();
                if (dashPlayer.DashTimer > 0)
                    dashPlayer.DashTimer = 0;

                int laserDamage;
                if (Main.getGoodWorld)      laserDamage = 50;
                else if (Main.masterMode)   laserDamage = 40;
                else if (Main.expertMode)   laserDamage = 30;
                else                        laserDamage = 20;

                plr.statLife -= laserDamage;
                plr.immune = false;
                plr.immuneTime = 0;
                if (plr.statLife <= 0)
                    plr.KillMe(Terraria.DataStructures.PlayerDeathReason.ByNPC(NPC.whoAmI), laserDamage, 0);
            }
        }

        // ─────────── 召唤小弟 ───────────
        private void SpawnMinion()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            int count = NPC.CountNPCS(ModContent.NPCType<StellarEyeMinion>());
            if (count >= 25) return;

            Vector2 spawnPos = NPC.Center + Main.rand.NextVector2Circular(120f, 120f);
            int index = NPC.NewNPC(NPC.GetSource_FromAI(), (int)spawnPos.X, (int)spawnPos.Y,
                ModContent.NPCType<StellarEyeMinion>());

            if (index >= 0 && index < Main.maxNPCs)
            {
                Main.npc[index].velocity = Main.rand.NextVector2Circular(4f, 4f);
                Main.npc[index].netUpdate = true;
            }
        }

        // ─────────── 死亡动画（克眼风格：旋转上升 → 爆炸） ───────────
        public override bool CheckDead()
        {
            // 动画播完后允许真正死亡（参考 StellarCore/StellarBeing 模式）
            if (_deathComplete)
                return true;

            if (!_isDying)
            {
                _isDying = true;
                _deathTimer = 0;
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;
            }
            NPC.life = Math.Max(NPC.life, 1);
            return false;
        }

        private void DoDeathAnimation()
        {
            _deathTimer++;

            if (_deathTimer <= 50)
            {
                // 阶段1：越来越慢的旋转
                float spinSpeed = 0.6f - _deathTimer * 0.01f;
                NPC.rotation += spinSpeed;
                NPC.velocity.Y -= 0.15f;  // 缓慢上升
                NPC.velocity *= 0.97f;

                // 激光状态同步旋转
                if (_currentState == 2)
                {
                    _laserAngle = NPC.rotation - MathHelper.PiOver2;
                    HurtPlayerWithLaser();
                }

                // 旋转粒子
                if (_deathTimer % 2 == 0 && Main.netMode != NetmodeID.Server)
                {
                    Vector2 orbit = NPC.rotation.ToRotationVector2() * 40f;
                    Dust.NewDustPerfect(NPC.Center + orbit, DustID.GoldFlame,
                        orbit.SafeNormalize(Vector2.UnitY) * 3f, 180, default, 2.5f).noGravity = true;
                }
            }
            else if (_deathTimer <= 90)
            {
                // 阶段2：减速旋转，蓄力
                NPC.rotation += 0.15f;
                NPC.velocity *= 0.95f;

                if (_currentState == 2)
                {
                    _laserAngle = NPC.rotation - MathHelper.PiOver2;
                    HurtPlayerWithLaser();
                }

                // 收缩粒子
                if (_deathTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
                {
                    for (int i = 0; i < 3; i++)
                        Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(30f, 30f),
                            DustID.YellowStarDust, -NPC.Center.DirectionTo(Main.rand.NextVector2Circular(1f, 1f)) * 2f,
                            150, default, 1.5f).noGravity = true;
                }
            }
            else
            {
                // 阶段3：爆炸 + 尸块 + 真正死亡
                BossTrackingSystem.downedMutantEye = true;

                SoundEngine.PlaySound(SoundID.NPCDeath14, NPC.Center);
                SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, NPC.Center);

                var source = NPC.GetSource_Death();

                int leftGore = ModContent.Find<ModGore>("TheStarGodSword/MutantEyeLeft").Type;
                int rightGore = ModContent.Find<ModGore>("TheStarGodSword/MutantEyeRight").Type;
                int fragGore = ModContent.Find<ModGore>("TheStarGodSword/MutantEyeFragment").Type;

                // 左右半边尸块各一块（1.5x 缩放 + 更大初速度）
                Gore.NewGore(source, NPC.Center, new Vector2(-6, -5), leftGore, 1.5f);
                Gore.NewGore(source, NPC.Center, new Vector2(6, -5), rightGore, 1.5f);

                // 中间碎片 4-6 块
                int frags = Main.rand.Next(4, 7);
                for (int i = 0; i < frags; i++)
                {
                    Vector2 vel = new Vector2(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-8f, -2f));
                    Gore.NewGore(source, NPC.Center, vel, fragGore, Main.rand.NextFloat(1.2f, 1.6f));
                }

                // 粒子爆炸
                if (Main.netMode != NetmodeID.Server)
                {
                    for (int i = 0; i < 100; i++)
                    {
                        Vector2 vel = Main.rand.NextVector2Circular(10f, 10f);
                        Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, vel, 200, default, 3f).noGravity = true;
                    }
                    for (int i = 0; i < 60; i++)
                    {
                        Vector2 vel = Main.rand.NextVector2Circular(7f, 7f);
                        Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust, vel, 150, default, 2.5f).noGravity = true;
                    }
                }

                // 真正死亡（参考 StellarCore 模式）
                _deathComplete = true;
                _isDying = false;
                AnyInPhase2 = false;
                NPC.life = 0;
                NPC.checkDead();
            }
        }

        // ── 二阶段动态减伤：秒伤越高，单次伤害被压得越多；阈值每 20 秒 +5000 ──
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (_isPhase2 && _drStage < DrStageCount)
                modifiers.ModifyHitInfo += ApplyDynamicDamageReduction;
        }

        private void ApplyDynamicDamageReduction(ref NPC.HitInfo info)
        {
            int now = (int)Main.GameUpdateCount;
            _recentHits.Enqueue((now, info.Damage));
            _windowSum += info.Damage;

            while (_recentHits.Count > 0 && _recentHits.Peek().frame < now - DrWindow)
                _windowSum -= _recentHits.Dequeue().damage;

            float threshold = DrBaseThreshold + _drStage * DrBaseThreshold;
            if (_windowSum > threshold)
            {
                float factor = (float)Math.Pow(_windowSum / threshold, -2.0 / 3.0);
                info.Damage = (int)Math.Max(1f, info.Damage * factor);
            }
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            // 纪念章 10%
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Items.Trophy.MutantEyeTrophy>(), 10));

            // 经典模式
            LeadingConditionRule classic = new LeadingConditionRule(new Conditions.NotExpert());
            classic.OnSuccess(ItemDropRule.Common(ItemID.FallenStar, 1, 20, 40));
            classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.StellarFragment>(), 1, 15, 20));
            classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.Rebirth>(), 1));
            classic.OnSuccess(ItemDropRule.OneFromOptions(1,
                ModContent.ItemType<Items.Weapons.Melee.FlyingEye>(),
                ModContent.ItemType<Items.Weapons.Ranged.MarsFlame>(),
                ModContent.ItemType<Items.Weapons.Melee.StellarClaw>(),
                ModContent.ItemType<Items.Weapons.Ranged.StarLaser>()
            ));
            npcLoot.Add(classic);

            // 专家宝藏袋
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Items.TreasureBag.MutantEyeTreasureBag>()));

            // 大师圣物
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<Items.Relic.MutantEyeRelic>()));

            // 大师宠物 1/4
            npcLoot.Add(ItemDropRule.MasterModeDropOnAllPlayers(ModContent.ItemType<Items.Pets.MutantEyePet>(), 4));
        }

        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.SuperHealingPotion;
        }
    }
}