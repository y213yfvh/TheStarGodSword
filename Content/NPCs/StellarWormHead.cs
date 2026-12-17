using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;
using System.IO;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Content.Items.Accessories;
using Terraria.Localization;

namespace TheStarGodSword.Content.NPCs
{
    [AutoloadBossHead]
    public class StellarWormHead : WormHead
    {
        private const float MergeHealthPercent = 0.6f;
        private const float ArenaRadius = 1920f; // 120 格场地半径
        private const float DespawnRadius = 3840f; // 240 格脱战距离
        private bool _isMerging;
        private float _mergeTimer;
        private Vector2 _mergeTarget;
        private int _attackCounter;
        private bool _segmentsCreated;
        private Vector2 _arenaCenter;
        private bool _arenaSet;
        private int _enrageTimer;
        private bool _introDone;
        private int _spawnTimer;
        private int _currentState;
        private int _stateTimer;

        public override int BodyType => ModContent.NPCType<StellarWormBody>();
        public override int TailType => ModContent.NPCType<StellarWormTail>();
        public override bool HasCustomBodySegments => true;

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.5f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
        }

        public override void SetDefaults()
        {
            NPC.width = 80;
            NPC.height = 80;
            NPC.damage = 160;
            NPC.defense = 65;
            NPC.lifeMax = 350000;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(platinum: 1);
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
            NPCID.Sets.RespawnEnemyID[Type] = Type;
        }

        // 完全覆盖原版缩放：先重置基础值，再应用自定义倍率
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 350000;
            NPC.damage = 160;
            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f;
            else if (Main.masterMode)   mult = 1.5f;
            else if (Main.expertMode)   mult = 1.3f;
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
            NPC.damage = (int)(NPC.damage * mult);
        }

        /// <summary>是否有玩家装备了星核·恒星上帝饰品</summary>
        private static bool AnyPlayerHasGodAccessory()
        {
            int godType = ModContent.ItemType<StarCoreStellarGOD>();
            for (int j = 0; j < Main.maxPlayers; j++)
            {
                Player p = Main.player[j];
                if (!p.active) continue;
                for (int i = 3; i < 8 + p.extraAccessorySlots; i++)
                {
                    if (p.armor[i].type == godType)
                        return true;
                }
            }
            return false;
        }

        // 锁血 59%：防止神之炮多次伤害直接跳过合体阶段
        public override bool CheckDead()
        {
            if (!_isMerging)
            {
                NPC.life = (int)(NPC.lifeMax * 0.59f);
                return false;
            }
            return true;
        }

        public override void Init()
        {
            MinSegmentLength = 200;
            MaxSegmentLength = 200;
            MoveSpeed = 14f;
            Acceleration = 0.12f;
            NPC.dontTakeDamage = true;

            if (Main.netMode != NetmodeID.MultiplayerClient && !_segmentsCreated)
            {
                _segmentsCreated = true;
                CreateSegments();
                NPC.netUpdate = true;
            }
        }

        private void CreateSegments()
        {
            if (AnyPlayerHasGodAccessory())
            {
                CreateGodSegments();
                return;
            }

            // === 普通模式：原始逻辑（大量体节自然失败 → 只剩头） ===
            int length = Math.Max(Main.rand.Next(MinSegmentLength, MaxSegmentLength + 1), 3);
            int firstBody = -1;
            int latest = NPC.whoAmI;
            NPC.realLife = NPC.whoAmI;

            for (int i = 0; i < length - 2; i++)
            {
                int old = latest;
                latest = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                    ModContent.NPCType<StellarWormBody>(), 0, old, 0, 0);
                if (firstBody == -1) firstBody = latest;
                if (latest >= 0 && latest < Main.maxNPCs)
                {
                    NPC body = Main.npc[latest];
                    body.realLife = NPC.whoAmI;
                    Main.npc[old].ai[0] = latest;
                    body.timeLeft = 999999;
                }
            }

            int tail = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                ModContent.NPCType<StellarWormTail>(), 0, latest, 0, 0);
            if (tail >= 0 && tail < Main.maxNPCs)
            {
                Main.npc[tail].realLife = NPC.whoAmI;
                Main.npc[tail].timeLeft = 999999;
                Main.npc[latest].ai[0] = tail;
            }

            NPC.ai[0] = firstBody;
            NPC.netUpdate = true;
        }

        private void CreateGodSegments()
        {
            int bodyCount = 48;
            int firstBody = -1;
            int latest = NPC.whoAmI;
            NPC.realLife = NPC.whoAmI;

            for (int i = 0; i < bodyCount; i++)
            {
                int prev = latest;
                latest = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                    ModContent.NPCType<StellarWormBody>(), 0, prev, 0, 0);
                if (latest < 0 || latest >= Main.maxNPCs) break;
                if (firstBody == -1) firstBody = latest;
                Main.npc[latest].realLife = NPC.whoAmI;
                Main.npc[prev].ai[0] = latest;
                Main.npc[latest].timeLeft = 999999;
            }

            int tail = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                ModContent.NPCType<StellarWormTail>(), 0, latest, 0, 0);
            if (tail >= 0 && tail < Main.maxNPCs)
            {
                Main.npc[tail].realLife = NPC.whoAmI;
                Main.npc[tail].timeLeft = 999999;
                Main.npc[latest].ai[0] = tail;
            }

            NPC.ai[0] = firstBody;

            // 100倍血量
            NPC.lifeMax *= 1;
            NPC.life = NPC.lifeMax;

            NPC.netUpdate = true;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_attackCounter);
            writer.Write(_isMerging);
            writer.Write(_mergeTimer);
            writer.Write(_currentState);
            writer.Write(_stateTimer);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _attackCounter = reader.ReadInt32();
            _isMerging = reader.ReadBoolean();
            _mergeTimer = reader.ReadSingle();
            _currentState = reader.ReadInt32();
            _stateTimer = reader.ReadInt32();
        }

        public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
        {
            if (_enrageTimer > 0)
                modifiers.FinalDamage *= 2.5f;
        }

        // 在场地边界生成浓密双环粒子效果
        private void SpawnArenaParticles()
        {
            float rotation = (float)Main.GameUpdateCount * 0.005f;
            // 外环：密集大粒子
            for (int i = 0; i < 100; i++)
            {
                float angle = MathHelper.TwoPi * i / 100f + rotation;
                Vector2 pos = _arenaCenter + angle.ToRotationVector2() * ArenaRadius;
                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, Vector2.Zero, 120, default, 2.0f);
                d.noGravity = true;
            }
            // 内环：密集星尘粒子
            for (int i = 0; i < 70; i++)
            {
                float angle = MathHelper.TwoPi * i / 70f - rotation * 0.7f;
                Vector2 pos = _arenaCenter + angle.ToRotationVector2() * (ArenaRadius - 60f);
                Dust d = Dust.NewDustPerfect(pos, DustID.YellowStarDust, Vector2.Zero, 100, default, 1.5f);
                d.noGravity = true;
            }
        }

        public override void AI()
        {
            // 未合体前血量不低于 59%，防止被神之炮秒杀
            if (!_isMerging && NPC.life < NPC.lifeMax * 0.59f)
                NPC.life = (int)(NPC.lifeMax * 0.59f);

            Player player = Main.player[NPC.target];
            if (!player.active || player.dead)
            {
                NPC.EncourageDespawn(0);
                return;
            }
            NPC.TargetClosest(true);

            // === 登场动画 ===
            if (!_introDone)
            {
                _spawnTimer++;
                NPC.dontTakeDamage = true;
                if (_spawnTimer == 1)
                    NPC.Center = player.Center + new Vector2(0, -900f);
                if (_spawnTimer < 90 && _spawnTimer % 3 == 0)
                {
                    Vector2 pos = player.Center + new Vector2(Main.rand.NextFloat(-120f, 120f), Main.rand.NextFloat(20f, 100f));
                    Dust.NewDustPerfect(pos, DustID.YellowStarDust,
                        -Vector2.UnitY * Main.rand.NextFloat(3f, 8f), 150, default, 2f).noGravity = true;
                }
                if (_spawnTimer == 45 && Main.netMode != NetmodeID.Server)
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarWormTheftKnown"), 255, 200, 100);
                if (_spawnTimer == 135)
                {
                    if (Main.netMode != NetmodeID.Server)
                        Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarWormWillDescends"), 255, 100, 100);
                    for (int i = 0; i < Main.maxNPCs; i++)
                        if (Main.npc[i].active && Main.npc[i].type == NPCID.Guide)
                            Main.npc[i].StrikeInstantKill();
                }
                if (_spawnTimer >= 135)
                {
                    NPC.rotation = 0f;
                    NPC.Center = Vector2.Lerp(NPC.Center, player.Center + new Vector2(0, -350f), 0.025f);
                }
                NPC.velocity = Vector2.Zero;
                if (_spawnTimer >= 250)
                {
                    _introDone = true;
                    NPC.dontTakeDamage = false;
                    NPC.ai[2] = 0;
                }
                return;
            }

            // === 场地限制 ===
            if (!_arenaSet)
            {
                _arenaCenter = player.Center;
                _arenaSet = true;
            }
            float distFromArena = Vector2.Distance(player.Center, _arenaCenter);
            if (distFromArena > ArenaRadius)
                _enrageTimer = 180;
            else if (_enrageTimer > 0)
                _enrageTimer--;
            bool enraged = _enrageTimer > 0;
            // 脱战：玩家离场地中心超过 600 格则 BOSS 消失
            if (distFromArena > DespawnRadius)
            {
                NPC.EncourageDespawn(0);
                NPC.active = false;
                if (Main.netMode != NetmodeID.Server)
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarCoreLeftBattle"), 255, 100, 100);
                return;
            }
            // 场地边界粒子双环（每帧刷新）
            if (Main.netMode != NetmodeID.Server)
                SpawnArenaParticles();

            bool spawning = NPC.ai[2] < 300;
            bool invincible = spawning || _isMerging;
            NPC.dontTakeDamage = invincible;
            foreach (var npc in Main.ActiveNPCs)
                if (npc.realLife == NPC.whoAmI) npc.dontTakeDamage = invincible;

            if (!_isMerging && NPC.life < NPC.lifeMax * MergeHealthPercent)
                StartMerge(player);
            if (_isMerging) { MergeUpdate(player); return; }

            float hpRatio = (float)NPC.life / NPC.lifeMax;
            float speedMult = 1f + (1f - hpRatio) * 3f; // 降低狂暴加速
            if (enraged) speedMult *= 3.5f;
            float cycle = 360f / speedMult;

            // === 随机状态切换 ===
            _stateTimer++;
            if (_stateTimer >= (int)cycle)
            {
                _currentState = Main.rand.Next(3); // 0=冲锋 1=环绕 2=横扫
                _stateTimer = 0;
                NPC.netUpdate = true;
            }

            // 血量低于 70% 时强制锁定冲锋状态（绝望阶段）
            if (NPC.life < NPC.lifeMax * 0.7f)
                _currentState = 0;
            float progress = _stateTimer / cycle; // 0→1 的进度

            if (_currentState == 0)
            {
                // 🔴 冲锋
                float baseSpeed = 25f * speedMult;
                MoveSpeed = baseSpeed;
                Acceleration = baseSpeed * 0.02f;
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
                // 🔵 环绕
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
                    for (int i = -2; i <= 2; i++) // 5发扇形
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
                // 🟡 横扫
                MoveSpeed = 18f * speedMult;
                Acceleration = MoveSpeed * 0.02f;
                float sweepX = player.Center.X + (float)Math.Sin(progress * MathHelper.TwoPi * 2f) * 350f;
                float sweepY = player.Center.Y - 100f + (float)Math.Cos(progress * MathHelper.TwoPi * 2f) * 180f;
                ForcedTargetPosition = new Vector2(sweepX, sweepY);
            }

            if (_attackCounter > 0) _attackCounter--;
            NPC.ai[2]++;
        }

        private void StartMerge(Player player)
        {
            _isMerging = true;
            _mergeTarget = player.Center + new Vector2(0, -300f);
            _mergeTimer = 0f;
            MoveSpeed = 20f;
            if (Main.netMode != NetmodeID.Server)
            {
                SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
            }
        }

        private void MergeUpdate(Player player)
        {
            _mergeTimer++;
            ForcedTargetPosition = _mergeTarget;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && npc.realLife == NPC.whoAmI && npc.whoAmI != NPC.whoAmI)
                    npc.Center = Vector2.Lerp(npc.Center, _mergeTarget, 0.06f);
            }

            if (_mergeTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
            {
                for (int j = 0; j < 5; j++)
                {
                    Vector2 pos = _mergeTarget + Main.rand.NextVector2Circular(200f, 200f);
                    Dust dust = Dust.NewDustPerfect(pos, DustID.GoldFlame, Vector2.Zero, 0, default, 2f);
                    dust.velocity = (_mergeTarget - pos) * 0.05f;
                }
            }

            if (_mergeTimer > 180)
            {
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC npc = Main.npc[i];
                    if (npc.active && npc.realLife == NPC.whoAmI && npc.whoAmI != NPC.whoAmI)
                    {
                        npc.life = 0;
                        npc.HitEffect(0, 1);
                        npc.active = false;
                    }
                }
                int coreIndex = NPC.NewNPC(NPC.GetSource_FromAI(), (int)_mergeTarget.X, (int)_mergeTarget.Y,
                    ModContent.NPCType<StellarCore>());
                if (coreIndex >= 0 && coreIndex < Main.maxNPCs)
                    Main.npc[coreIndex].life = (int)(Main.npc[coreIndex].lifeMax * 0.6f); // 出场 60% 血
                NPC.active = false; // 直接移除，不触发死亡掉落
            }
        }
    }
}