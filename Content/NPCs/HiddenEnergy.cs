using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 隐藏能量 —— 新三王之后时期BOSS。
    /// 本体贴图为透明素材，靠左右两个按余弦波动、静止冒出的金色粒子显示存在。
    /// AI：绕玩家公转，并周期性发射专属穿墙射弹。
    /// 玩家死亡或位于地表及以上时脱战。
    /// </summary>
    [AutoloadBossHead]
    public class HiddenEnergy : ModNPC
    {
        private const float OrbitSpeed = 0.02f;
        private const int OrbitStateDuration = 180;
        private const int FanStateDuration = 120;
        private const int DashStateDuration = DashInitFrames + DashActiveFrames + DashRecoveryFrames;
        private const int HomingStateDuration = 100;
        private const int DashInitFrames = 20;   // 突进前摇（缩短一些，节奏更利落）
        private const int DashActiveFrames = 25; // 实际突进
        private const int DashRecoveryFrames = 30; // 突进后的滑行/恢复时间
        private const int OrbitShootInterval = 80;
        private const int FanBarrageInterval = 45;

        private float _orbitAngle;
        private float _particleTimer;
        private bool _leftBattleMessageShown;
        private int _segmentIndex = -1; // 额外受击判定体节

        // ── 攻击状态机 ──
        private int _currentState;            // 0=环绕射击, 1=扇形弹幕, 2=突进
        private int _stateTimer;
        private int _shootTimer;
        private int _dashTimer;
        private bool _dashActive;
        private Vector2 _dashTarget;
        private Vector2 _dashDir;

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.1f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
        }

        public override void SetDefaults()
        {
            NPC.width = 70;
            NPC.height = 70;
            NPC.damage = 67;
            NPC.defense = 30;
            NPC.lifeMax = 60000;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(gold: 30);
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
            NPC.lifeMax = 60000;
            NPC.damage = 50;

            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f;
            else if (Main.masterMode)   mult = 1.5f;
            else if (Main.expertMode)   mult = 1.3f;
            NPC.lifeMax = (int)(NPC.lifeMax * mult);

            // 碰撞伤害参考激光眼：普通 67 / 专家 114 / 大师、传奇 172
            if (Main.getGoodWorld)      NPC.damage = 172;
            else if (Main.masterMode)   NPC.damage = 172;
            else if (Main.expertMode)   NPC.damage = 114;
            else                        NPC.damage = 67;
        }

        // BOSS 生成在玩家 3000 像素外，必须禁止因距离过远而被游戏自动清除
        public override bool CheckActive() => false;

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_orbitAngle);
            writer.Write(_particleTimer);
            writer.Write(_leftBattleMessageShown);
            writer.Write(_currentState);
            writer.Write(_stateTimer);
            writer.Write(_shootTimer);
            writer.Write(_dashTimer);
            writer.Write(_dashActive);
            writer.Write(_dashTarget.X);
            writer.Write(_dashTarget.Y);
            writer.Write(_dashDir.X);
            writer.Write(_dashDir.Y);
            writer.Write(_segmentIndex);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _orbitAngle = reader.ReadSingle();
            _particleTimer = reader.ReadSingle();
            _leftBattleMessageShown = reader.ReadBoolean();
            _currentState = reader.ReadInt32();
            _stateTimer = reader.ReadInt32();
            _shootTimer = reader.ReadInt32();
            _dashTimer = reader.ReadInt32();
            _dashActive = reader.ReadBoolean();
            _dashTarget.X = reader.ReadSingle();
            _dashTarget.Y = reader.ReadSingle();
            _dashDir.X = reader.ReadSingle();
            _dashDir.Y = reader.ReadSingle();
            _segmentIndex = reader.ReadInt32();
        }

        public override void AI()
        {
            NPC.timeLeft = 7200;

            // 先锁定目标，避免生成在远处时 target 无效导致立即脱战
            NPC.TargetClosest(true);
            Player player = Main.player[NPC.target];
            bool atSurfaceOrAbove = player != null && player.active &&
                (player.ZoneOverworldHeight || player.ZoneSkyHeight);

            // 玩家死亡 / 玩家位于地表及以上 → 脱战
            if (player == null || !player.active || player.dead || atSurfaceOrAbove)
            {
                if (atSurfaceOrAbove && !_leftBattleMessageShown && Main.netMode != NetmodeID.Server)
                {
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.HiddenEnergyLeftBattle"), Colors.RarityRed);
                    _leftBattleMessageShown = true;
                }
                // CheckActive() 返回 false 时 EncourageDespawn 不一定生效，必须显式移除
                NPC.EncourageDespawn(0);
                NPC.timeLeft = 0;
                NPC.active = false;
                return;
            }

            // ── 保证额外受击体节存在 ──
            EnsureSegment();

            // ── 攻击状态机 ──
            _stateTimer++;
            if (_stateTimer >= GetStateDuration(_currentState))
                SwitchState();

            switch (_currentState)
            {
                case 0: DoOrbitShoot(player); break;
                case 1: DoFanBarrage(player); break;
                case 2: DoDash(player); break;
                case 3: DoHomingBarrage(player); break;
            }

            // ── 两组金色粒子：从 BOSS 中心出发，沿 BOSS 左右方向做相反方向的简谐运动 ──
            // 周期 90 帧，振幅 80 像素，粒子自身静止不飘；scale 稍大增强可视度
            if (Main.netMode != NetmodeID.Server)
            {
                _particleTimer++;
                Vector2 facingDir = (NPC.rotation - MathHelper.PiOver2).ToRotationVector2();
                Vector2 sideDir = new Vector2(-facingDir.Y, facingDir.X); // BOSS 左右方向

                float angle = MathHelper.TwoPi * _particleTimer / 90f;
                float offset = 80f * (float)Math.Sin(angle);

                Vector2 posA = NPC.Center + sideDir * offset;
                Vector2 posB = NPC.Center - sideDir * offset;

                Dust.NewDustPerfect(posA, DustID.GoldFlame, Vector2.Zero, 130, default, 2.0f).noGravity = true;
                Dust.NewDustPerfect(posB, DustID.GoldFlame, Vector2.Zero, 130, default, 2.0f).noGravity = true;
            }
        }

        // ── 额外受击体节：扩大可命中的总判定区 ──
        private void EnsureSegment()
        {
            if (_segmentIndex >= 0 && _segmentIndex < Main.maxNPCs && Main.npc[_segmentIndex].active)
                return;

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                ModContent.NPCType<HiddenEnergySegment>(), 0, NPC.whoAmI, 0);
            if (idx >= 0 && idx < Main.maxNPCs)
            {
                _segmentIndex = idx;
                Main.npc[idx].realLife = NPC.whoAmI; // 伤害同步到主 BOSS
                Main.npc[idx].ai[0] = NPC.whoAmI;    // 体节跟随主 BOSS
                Main.npc[idx].netUpdate = true;
                NPC.netUpdate = true;
            }
        }

        private int GetStateDuration(int state) => state switch
        {
            0 => OrbitStateDuration,
            1 => FanStateDuration,
            2 => DashStateDuration,
            3 => HomingStateDuration,
            _ => OrbitStateDuration
        };

        private void SwitchState()
        {
            _stateTimer = 0;
            _shootTimer = 0;
            _dashTimer = 0;
            _dashActive = false;

            // 低于半血后多一种“追踪隐形弹”攻击
            bool lowHp = (float)NPC.life / NPC.lifeMax < 0.5f;
            int stateCount = lowHp ? 4 : 3;
            _currentState = Main.rand.Next(stateCount);
            NPC.netUpdate = true;
        }

        // ── 环绕射击 ──
        private void DoOrbitShoot(Player player)
        {
            Orbit(player);

            _shootTimer++;
            if (_shootTimer >= OrbitShootInterval && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _shootTimer = 0;
                Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                dir = dir.RotatedByRandom(0.15f);
                ShootProjectile(NPC.Center, dir * 13f);
            }
        }

        // ── 扇形弹幕（减少数量、放慢速度、放宽夹角，降低躲避难度） ──
        private void DoFanBarrage(Player player)
        {
            Orbit(player);

            _shootTimer++;
            if (_shootTimer >= FanBarrageInterval && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _shootTimer = 0;
                Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                int count = 3;
                for (int i = 0; i < count; i++)
                {
                    float t = i - (count - 1) / 2f;
                    Vector2 spread = dir.RotatedBy(t * 0.25f) * 11f;
                    ShootProjectile(NPC.Center, spread);
                }
            }
        }

        // ── 突进：加长前摇 + 更明显的粒子预警，突进速度降低 ──
        private void DoDash(Player player)
        {
            _dashTimer = _stateTimer; // 状态内帧数，windup 0~69，dash 70~94

            if (_dashTimer == 1)
            {
                _dashTarget = player.Center;
                _dashDir = (_dashTarget - NPC.Center).SafeNormalize(Vector2.UnitY);
            }

            if (_dashTimer < DashInitFrames)
            {
                // 前摇：几乎停住，粒子向中心汇聚 + 沿突进方向排布预警粒子
                NPC.velocity *= 0.95f;
                if (Main.netMode != NetmodeID.Server)
                {
                    // 向中心汇聚的粒子
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 from = NPC.Center + Main.rand.NextVector2Circular(140f, 140f);
                        Dust d = Dust.NewDustPerfect(from, DustID.GoldFlame,
                            (NPC.Center - from).SafeNormalize(Vector2.Zero) * 3f, 150, default, 1.9f);
                        d.noGravity = true;
                    }

                    // 突进方向上的预警粒子，让玩家能提前看到冲刺路线
                    if (_dashTimer % 5 == 0)
                    {
                        for (int i = 1; i <= 3; i++)
                        {
                            Vector2 warnPos = NPC.Center + _dashDir * (i * 60f) + Main.rand.NextVector2Circular(6f, 6f);
                            Dust.NewDustPerfect(warnPos, DustID.GoldFlame,
                                Vector2.Zero, 120, default, 1.4f).noGravity = true;
                        }
                    }
                }
            }
            else if (_dashTimer < DashInitFrames + DashActiveFrames)
            {
                // 突进：速度提高一些，增强压制力
                _dashActive = true;
                NPC.velocity = _dashDir * 17f;
                NPC.rotation = _dashDir.ToRotation() + MathHelper.PiOver2;

                // 第一次进入突进时爆一圈粒子，提示已经起步
                if (_dashTimer == DashInitFrames && Main.netMode != NetmodeID.Server)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        Vector2 dir = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
                        Dust d = Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame,
                            dir * Main.rand.NextFloat(3f, 6f), 150, default, 1.6f);
                        d.noGravity = true;
                    }
                }

                if (Main.netMode != NetmodeID.Server && _dashTimer % 2 == 0)
                {
                    Dust.NewDustPerfect(NPC.Center - _dashDir * 40f + Main.rand.NextVector2Circular(12f, 12f),
                        DustID.GoldFlame, -_dashDir * 3f, 100, default, 1.4f).noGravity = true;
                }
            }
            else
            {
                // 突进结束后的恢复帧：缓慢滑行减速，不要直接瞬回轨道
                _dashActive = false;
                NPC.velocity *= 0.8f;
            }
        }

        // ── 半血后新增：追踪隐形弹 ──
        private void DoHomingBarrage(Player player)
        {
            Orbit(player);

            _shootTimer++;
            if (_shootTimer >= 55 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _shootTimer = 0;
                Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                ShootProjectile(NPC.Center, dir * 9f, homing: true);
            }
        }

        private void Orbit(Player player)
        {
            _orbitAngle += OrbitSpeed;
            float radius = 360f + (float)Math.Sin(_orbitAngle * 0.5f) * 60f;
            Vector2 targetPos = player.Center + _orbitAngle.ToRotationVector2() * radius;

            if (!_dashActive)
            {
                Vector2 desired = (targetPos - NPC.Center) * 0.08f;

                // 防止突进后距离轨道太远时，直接以极高速度“瞬回”轨道
                const float maxOrbitSpeed = 12f;
                if (desired.Length() > maxOrbitSpeed)
                    desired = desired.SafeNormalize(Vector2.UnitY) * maxOrbitSpeed;

                NPC.velocity = desired;
            }
            NPC.rotation += 0.02f;
        }

        /// <summary>
        /// 射弹伤害不直接取 NPC.damage，避免 NPC.damage 已经被难度缩放后又缩放一次。
        /// 同时传进去的伤害必须除以游戏自带的射弹难度倍率，否则高难度会达到 300+。
        /// </summary>
        private int GetProjectileDamage()
        {
            // 目标最终伤害（自动缩放后的实际伤害），参考激光眼激光：普通 50 / 专家 92 / 大师、传奇 138
            int finalDamage;
            if (Main.getGoodWorld)      finalDamage = 138;
            else if (Main.masterMode)   finalDamage = 138;
            else if (Main.expertMode)   finalDamage = 92;
            else                        finalDamage = 50;

            // 抵消游戏自动进行的射弹伤害缩放
            float autoScale = GetProjectileAutoScale();
            return Math.Max(1, (int)(finalDamage / autoScale));
        }

        private float GetProjectileAutoScale()
        {
            if (Main.getGoodWorld) return 4f;
            if (Main.masterMode) return 3f;
            if (Main.expertMode) return 2f;
            return 1f;
        }

        private void ShootProjectile(Vector2 pos, Vector2 vel, bool homing = false)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel,
                ModContent.ProjectileType<Projectiles.Hostile.HiddenEnergyShot>(), GetProjectileDamage(), 2f);

            if (homing && idx >= 0 && idx < Main.maxProjectiles)
            {
                Main.projectile[idx].ai[0] = 1; // 标记为追踪隐形弹
                Main.projectile[idx].timeLeft = 840; // 基础 600 帧延长 40%
            }
        }

        public override void OnKill()
        {
            BossTrackingSystem.downedHiddenEnergy = true;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            // 每次只掉落四把武器中的一把
            npcLoot.Add(ItemDropRule.OneFromOptions(1,
                ModContent.ItemType<Items.Weapons.Ranged.InvisibleEnergyLauncher>(),
                ModContent.ItemType<Items.Weapons.Ranged.BulletRain>(),
                ModContent.ItemType<Items.Weapons.Other.HiddenEnergyWhip>(),
                ModContent.ItemType<Items.Weapons.Melee.HiddenBlade>()));

            // 额外掉落星星
            npcLoot.Add(ItemDropRule.Common(ItemID.FallenStar, 1, 20, 40));
        }

        // BOSS 掉落的治疗药水改为强效治疗药水
        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.GreaterHealingPotion;
        }
    }
}