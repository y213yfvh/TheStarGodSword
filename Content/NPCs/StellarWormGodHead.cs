using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;
using System.IO;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星神蠕虫（世界吞噬者风格） —— 50 节固定体节，每个体节独立血条。
    /// 体节被击杀后，后续体节会变成新头部继续战斗（类似世界吞噬者分裂）。
    /// 无场地限制，合体后切换为 StellarCore（二阶段）。
    /// </summary>
    [AutoloadBossHead]
    public class StellarWormGodHead : WormHead
    {
        private const int FixedSegmentCount = 50; // 固定 50 体节
        // Worm 总段数 = 头(1) + 体节(50) + 尾(1) = 52
        private const int TotalWormLength = FixedSegmentCount + 2;

        private int _attackCounter;
        private bool _introDone;
        private int _spawnTimer;
        private Vector2 _introTarget;   // 入场冲刺目标（出生时玩家位置）
        private int _currentState;
        private int _stateTimer;
        private int _playerDeathCount; // 本头实例记录的玩家死亡次数
        private bool _playerWasAlive = true; // 追踪玩家是否从存活切到死亡

        public override int BodyType => ModContent.NPCType<StellarWormGodBody>();
        public override int TailType => ModContent.NPCType<StellarWormGodTail>();
        public override bool HasCustomBodySegments => true;

        // 绕过 Worm 基类的计数检查，手动创建所有体节
        public override int SpawnBodySegments(int segmentCount)
        {
            // segmentCount = TotalWormLength - 2 = 50（体节数量，不含头尾）
            int latest = NPC.whoAmI;
            var source = NPC.GetSource_FromAI();
            for (int i = 0; i < 50; i++)
            {
                latest = SpawnSegment(source, BodyType, latest);
            }
            return latest; // 返回最后一个体节，基类会在其后接尾巴
        }

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.5f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
            NPCID.Sets.RespawnEnemyID[Type] = Type;
        }

        public override void SetDefaults()
        {
            NPC.width = 80;
            NPC.height = 80;
            NPC.damage = 160;
            NPC.defense = 65;
            NPC.lifeMax = 175000;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(gold: 3);
            NPC.boss = true;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            Music = MusicID.Boss2;
            NPC.netAlways = true;
            CanFly = true;
        }

        public override bool CheckActive() => false; // 防止距离/timeLeft 自动消失

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 175000;
            NPC.damage = 160;
            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f;
            else if (Main.masterMode)   mult = 1.5f;
            else if (Main.expertMode)   mult = 1.3f;
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
            NPC.damage = (int)(NPC.damage * mult);
        }



        public override void Init()
        {
            MoveSpeed = 14f;
            Acceleration = 0.12f;
            NPC.dontTakeDamage = true;

            // 分裂头已有体节（ai[0] > 0），跳过段长度设置
            if (NPC.ai[0] > 0) return;

            // Worm 基类根据 Min/MaxSegmentLength 自动生成体节
            // 总长度 52 = 1头 + 50体 + 1尾
            MinSegmentLength = TotalWormLength;
            MaxSegmentLength = TotalWormLength;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_attackCounter);
            writer.Write(_currentState);
            writer.Write(_stateTimer);
            writer.Write(_playerDeathCount);
            writer.Write(_introDone);
            writer.Write(_spawnTimer);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _attackCounter = reader.ReadInt32();
            _currentState = reader.ReadInt32();
            _stateTimer = reader.ReadInt32();
            _playerDeathCount = reader.ReadInt32();
            _introDone = reader.ReadBoolean();
            _spawnTimer = reader.ReadInt32();
        }

        /// <summary>
        /// 供分裂头调用：跳过入场动画，直接进入战斗状态。
        /// </summary>
        public void SkipIntro()
        {
            _introDone = true;
            _spawnTimer = 999;
            NPC.dontTakeDamage = false;
            // 不要重复调用 MarkFightStarted —— 战斗已在进行中
        }

        public override void AI()
        {
            Player player = Main.player[NPC.target];
            if (!player.active || player.dead)
            {
                // 玩家从存活切换到死亡：每个头独立计数一次
                if (player.dead && _playerWasAlive && _introDone && NPC.ai[2] > 10)
                {
                    _playerDeathCount++;
                    _playerWasAlive = false;
                    NPC.netUpdate = true;
                }
                if (_playerDeathCount >= 5)
                {
                    if (!BossTrackingSystem.godWormHasDespawned)
                    {
                        string msg = Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarWormGodLeftBattle");
                        Main.NewText(msg, new Color(175, 75, 255));
                    }
                    BossTrackingSystem.godWormHasDespawned = true;
                    DespawnAllGodWorms();
                    return;
                }
                // 抵消 Worm 基类 PreAI 的钻地脱战（velocity.Y += 8f）
                // 同时防止基类设置 timeLeft=90 导致快速消失
                NPC.velocity.Y -= 8f;
                NPC.velocity *= 0.95f;
                ForcedTargetPosition = NPC.Center;
                MoveSpeed = 0.5f;
                NPC.rotation += 0.05f;
                NPC.timeLeft = 7200;
                NPC.TargetClosest(true);
                return;
            }
            // 玩家存活，标记为"存活"状态以便下次死亡时触发计数
            _playerWasAlive = true;
            NPC.TargetClosest(true);

            // === 登场动画：从出生点冲刺掠过玩家（锁定出生时位置），拉直虫体 ===
            if (!_introDone)
            {
                _spawnTimer++;
                NPC.dontTakeDamage = true;

                if (_spawnTimer == 1)
                    _introTarget = player.Center; // 锁定出生时玩家位置

                if (_spawnTimer <= 30)
                {
                    MoveSpeed = 6f;
                    Acceleration = 0.06f;
                    ForcedTargetPosition = _introTarget;
                }
                else if (_spawnTimer <= 130)
                {
                    Vector2 fromSpawn = (_introTarget - NPC.Center).SafeNormalize(Vector2.UnitY);
                    Vector2 beyond = _introTarget + fromSpawn * 4000f;
                    MoveSpeed = 55f;
                    Acceleration = 0.5f;
                    ForcedTargetPosition = beyond;
                }
                else
                {
                    MoveSpeed = 10f;
                    Acceleration = 0.08f;
                    ForcedTargetPosition = _introTarget;
                }

                if (_spawnTimer > 30 && _spawnTimer % 2 == 0 && Main.netMode != NetmodeID.Server)
                {
                    Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame,
                        -NPC.velocity.SafeNormalize(Vector2.UnitY) * 3f, 150, default, 2f).noGravity = true;
                }

                if (_spawnTimer >= 180)
                {
                    _introDone = true;
                    NPC.dontTakeDamage = false;
                    NPC.ai[2] = 0;
                    BossTrackingSystem.MarkFightStarted();
                }
                return;
            }

            // === 距离追赶：超过 4000 像素时高速追向玩家 ===
            float distToPlayer = Vector2.Distance(NPC.Center, player.Center);
            if (distToPlayer > 4000f)
            {
                float catchUpSpeed = distToPlayer * 0.018f; // 速度与距离成正比
                ForcedTargetPosition = player.Center;
                MoveSpeed = catchUpSpeed;
                Acceleration = catchUpSpeed * 0.03f;
                NPC.ai[2]++;
                return;
            }

            // === 正常战斗 AI ===
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            float speedMult = 1f + (1f - hpRatio) * 3f;
            float cycle = 360f / speedMult;

            // === 随机状态切换 ===
            _stateTimer++;
            if (_stateTimer >= (int)cycle)
            {
                _currentState = Main.rand.Next(3);
                _stateTimer = 0;
                NPC.netUpdate = true;
            }

            if (NPC.life < NPC.lifeMax * 0.2f)
                _currentState = 0;
            float progress = _stateTimer / cycle;

            if (_currentState == 0)
            {
                MoveSpeed = 25f * speedMult;
                Acceleration = MoveSpeed * 0.02f;
                Vector2 predicted = player.Center + player.velocity * 30f;
                ForcedTargetPosition = predicted;

                if (_attackCounter <= 0 && _stateTimer > 10)
                {
                    _attackCounter = 8;
                    Vector2 dir = NPC.velocity.SafeNormalize(Vector2.UnitY);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                        dir * 10f, ModContent.ProjectileType<StarDustHostile>(), 50, 3f);
                }
            }
            else if (_currentState == 1)
            {
                MoveSpeed = 9f * speedMult;
                Acceleration = MoveSpeed * 0.015f;

                float r = 160f + (float)Math.Sin(progress * MathHelper.TwoPi * 2f) * 80f;
                float a = progress * MathHelper.TwoPi * 2f;
                ForcedTargetPosition = player.Center + new Vector2(
                    (float)Math.Cos(a) * r,
                    (float)Math.Sin(a * 0.7f) * r * 0.45f - 60f);

                if (_attackCounter <= 0 && _stateTimer > 15)
                {
                    _attackCounter = 20;
                    Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                    for (int i = -2; i <= 2; i++)
                    {
                        Vector2 spread = dir.RotatedBy(i * 0.15f) * 9f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, spread,
                            ModContent.ProjectileType<StarDustHostile>(), 45, 2f);
                    }
                    NPC.netUpdate = true;
                }
            }
            else
            {
                MoveSpeed = 18f * speedMult;
                Acceleration = MoveSpeed * 0.02f;
                float sweepX = player.Center.X + (float)Math.Sin(progress * MathHelper.TwoPi * 2f) * 350f;
                float sweepY = player.Center.Y - 100f + (float)Math.Cos(progress * MathHelper.TwoPi * 2f) * 180f;
                ForcedTargetPosition = new Vector2(sweepX, sweepY);
            }

            if (_attackCounter > 0) _attackCounter--;
            NPC.ai[2]++;
        }

        // 头不掉落任何物品，也不掉药水
        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.None;
        }

        public override void OnKill()
        {
            int aliveHeads = 0;
            int headType = ModContent.NPCType<StellarWormGodHead>();
            for (int i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i].active && Main.npc[i].type == headType && i != NPC.whoAmI)
                    aliveHeads++;

            if (aliveHeads == 0)
            {
                BossTrackingSystem.downedStellarWormGod = true;
                BossTrackingSystem.OnLastHeadKilled();
            }
        }

        private static void DespawnAllGodWorms()
        {
            int type = ModContent.NPCType<StellarWormGodHead>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && Main.npc[i].type == type)
                {
                    Main.npc[i].active = false;
                    Main.npc[i].netUpdate = true;
                }
            }
        }
    }
}