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
    /// <summary>
    /// 一阶段 BOSS —— 星星聚合体（无体节版本）。
    /// AI 使用旧版 StellarWormHead 的行为：三状态循环（冲锋 / 环绕 / 横扫）+ 旧版框架的惯性移动，
    /// 但不继承 Worm/WormHead、也不生成任何体节，彻底避开旧版体节生成的 BUG。
    /// 合体后切换为 StellarCore（二阶段）。
    /// </summary>
    [AutoloadBossHead]
    public class StellarWormPhase1 : ModNPC
    {
        private const float MergeHealthPercent = 0.6f;
        private const float ArenaRadius = 1920f; // 120 格场地半径
        private const float DespawnRadius = 3840f; // 240 格脱战距离

        private bool _isMerging;
        private float _mergeTimer;
        private Vector2 _mergeTarget;
        private Vector2 _arenaCenter;
        private bool _arenaSet;
        private int _enrageTimer;
        private bool _introDone;
        private int _spawnTimer;
        private int _currentState;       // 0=冲锋 1=环绕 2=横扫（旧版 AI 的三状态）
        private int _stateTimer;         // 当前状态计时器
        private int _attackCounter;      // 攻击间隔计时器

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);

            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.5f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);

            // 二阶段复活 NPC 指向自身
            NPCID.Sets.RespawnEnemyID[Type] = Type;
        }

        public override void SetDefaults()
        {
            NPC.width = 80;
            NPC.height = 80;
            NPC.damage = 120;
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
        }

        /// <summary>防止 BOSS 因 timeLeft 归零自动消失</summary>
        public override bool CheckActive()
        {
            return false;
        }

        // === 难度缩放：与原版完全一致 ===
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 350000;
            NPC.damage = 120;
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

        // === 锁血 59%：防止神之炮多次伤害直接跳过合体阶段 ===
        public override bool CheckDead()
        {
            if (!_isMerging)
            {
                NPC.life = (int)(NPC.lifeMax * 0.59f);
                return false;
            }
            return true;
        }

        public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
        {
            if (_enrageTimer > 0)
                modifiers.FinalDamage *= 2.0f;
        }

        // === 网络同步 ===
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_isMerging);
            writer.Write(_mergeTimer);
            writer.Write(_currentState);
            writer.Write(_stateTimer);
            writer.Write(_attackCounter);
            writer.Write(_spawnTimer);
            writer.Write(_introDone);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _isMerging = reader.ReadBoolean();
            _mergeTimer = reader.ReadSingle();
            _currentState = reader.ReadInt32();
            _stateTimer = reader.ReadInt32();
            _attackCounter = reader.ReadInt32();
            _spawnTimer = reader.ReadInt32();
            _introDone = reader.ReadBoolean();
        }

        // === 场地边界双环粒子 ===
        private void SpawnArenaParticles()
        {
            float rotation = (float)Main.GameUpdateCount * 0.005f;
            for (int i = 0; i < 100; i++)
            {
                float angle = MathHelper.TwoPi * i / 100f + rotation;
                Vector2 pos = _arenaCenter + angle.ToRotationVector2() * ArenaRadius;
                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, Vector2.Zero, 120, default, 2.0f);
                d.noGravity = true;
            }
            for (int i = 0; i < 70; i++)
            {
                float angle = MathHelper.TwoPi * i / 70f - rotation * 0.7f;
                Vector2 pos = _arenaCenter + angle.ToRotationVector2() * (ArenaRadius - 60f);
                Dust d = Dust.NewDustPerfect(pos, DustID.YellowStarDust, Vector2.Zero, 100, default, 1.5f);
                d.noGravity = true;
            }
        }

        // === 旧版移动：从 WormHead 框架的 HeadAI_Movement 原样搬过来，自包含不依赖体节 ===
        // 位置先按 16 像素对齐求出方向，再把 dir 归一化到 speed/length 后逐帧加减速。
        private void MoveLikeOldHead(float speed, float acceleration, Vector2? forcedTarget)
        {
            Vector2 target = forcedTarget ?? Main.player[NPC.target].Center;
            Vector2 npcCenter = NPC.Center;
            float targetRoundedPosX = (int)(target.X / 16f) * 16;
            float targetRoundedPosY = (int)(target.Y / 16f) * 16;
            npcCenter.X = (int)(npcCenter.X / 16f) * 16;
            npcCenter.Y = (int)(npcCenter.Y / 16f) * 16;
            float dirX = targetRoundedPosX - npcCenter.X;
            float dirY = targetRoundedPosY - npcCenter.Y;
            float length = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (length < 0.01f) length = 0.01f; // 防止除零

            float absDirX = Math.Abs(dirX);
            float absDirY = Math.Abs(dirY);
            float newSpeed = speed / length;
            dirX *= newSpeed;
            dirY *= newSpeed;

            if ((NPC.velocity.X > 0 && dirX > 0) || (NPC.velocity.X < 0 && dirX < 0) || (NPC.velocity.Y > 0 && dirY > 0) || (NPC.velocity.Y < 0 && dirY < 0))
            {
                if (NPC.velocity.X < dirX) NPC.velocity.X += acceleration;
                else if (NPC.velocity.X > dirX) NPC.velocity.X -= acceleration;
                if (NPC.velocity.Y < dirY) NPC.velocity.Y += acceleration;
                else if (NPC.velocity.Y > dirY) NPC.velocity.Y -= acceleration;
                if (Math.Abs(dirY) < speed * 0.2f && ((NPC.velocity.X > 0 && dirX < 0) || (NPC.velocity.X < 0 && dirX > 0)))
                {
                    if (NPC.velocity.Y > 0) NPC.velocity.Y += acceleration * 2f;
                    else NPC.velocity.Y -= acceleration * 2f;
                }
                if (Math.Abs(dirX) < speed * 0.2f && ((NPC.velocity.Y > 0 && dirY < 0) || (NPC.velocity.Y < 0 && dirY > 0)))
                {
                    if (NPC.velocity.X > 0) NPC.velocity.X += acceleration * 2f;
                    else NPC.velocity.X -= acceleration * 2f;
                }
            }
            else if (absDirX > absDirY)
            {
                if (NPC.velocity.X < dirX) NPC.velocity.X += acceleration * 1.1f;
                else if (NPC.velocity.X > dirX) NPC.velocity.X -= acceleration * 1.1f;
                if (Math.Abs(NPC.velocity.X) + Math.Abs(NPC.velocity.Y) < speed * 0.5f)
                {
                    if (NPC.velocity.Y > 0) NPC.velocity.Y += acceleration;
                    else NPC.velocity.Y -= acceleration;
                }
            }
            else
            {
                if (NPC.velocity.Y < dirY) NPC.velocity.Y += acceleration * 1.1f;
                else if (NPC.velocity.Y > dirY) NPC.velocity.Y -= acceleration * 1.1f;
                if (Math.Abs(NPC.velocity.X) + Math.Abs(NPC.velocity.Y) < speed * 0.5f)
                {
                    if (NPC.velocity.X > 0) NPC.velocity.X += acceleration;
                    else NPC.velocity.X -= acceleration;
                }
            }

            NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
        }

        // === 主 AI（旧版 StellarWormHead 的三状态循环）===
        public override void AI()
        {
            // 未合体前血量不低于 59%，防止被神之炮秒杀
            if (!_isMerging && NPC.life < NPC.lifeMax * 0.59f)
                NPC.life = (int)(NPC.lifeMax * 0.59f);

            Player player = Main.player[NPC.target];
            if (!player.active || player.dead)
            {
                // 玩家死亡 → 播放退场动画后消失
                NPC.dontTakeDamage = true;
                NPC.velocity.Y += 0.3f;
                NPC.velocity.X *= 0.95f;
                NPC.rotation += 0.03f;
                _stateTimer++;
                if (_stateTimer > 120)
                    NPC.active = false;
                return;
            }
            NPC.TargetClosest(true);

            // ========== 登场动画 ==========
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

            // ========== 场地限制 ==========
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

            // 脱战：玩家离场地中心超过 240 格则 BOSS 消失
            if (distFromArena > DespawnRadius)
            {
                NPC.EncourageDespawn(0);
                NPC.active = false;
                if (Main.netMode != NetmodeID.Server)
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarCoreLeftBattle"), 255, 100, 100);
                return;
            }
            // 场地边界粒子双环
            if (Main.netMode != NetmodeID.Server)
                SpawnArenaParticles();

            // 合体期间无敌
            NPC.dontTakeDamage = _isMerging;

            // ========== 合体触发 ==========
            if (!_isMerging && NPC.life < NPC.lifeMax * MergeHealthPercent)
                StartMerge(player);
            if (_isMerging) { MergeUpdate(player); return; }

            // ========== 旧版战斗 AI：冲锋 / 环绕 / 横扫 三状态循环 ==========
            float hpRatio = (float)NPC.life / NPC.lifeMax;
            float speedMult = 1f + (1f - hpRatio) * 3f;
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

            float moveSpeed;
            float acceleration;
            Vector2? forcedTarget = null;

            if (_currentState == 0)
            {
                // 🔴 冲锋
                float baseSpeed = 25f * speedMult;
                moveSpeed = baseSpeed;
                acceleration = baseSpeed * 0.02f;
                Vector2 predicted = player.Center + player.velocity * 30f;
                forcedTarget = predicted;

                if (_attackCounter <= 0 && _stateTimer > 10)
                {
                    _attackCounter = 8;
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Vector2 dir = NPC.velocity.SafeNormalize(Vector2.UnitY);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                            dir * 10f, ModContent.ProjectileType<StarDustHostile>(), 38, 3f);
                    }
                }
            }
            else if (_currentState == 1)
            {
                // 🔵 环绕
                moveSpeed = 9f * speedMult;
                acceleration = moveSpeed * 0.015f;

                float r = 160f + (float)Math.Sin(progress * MathHelper.TwoPi * 2f) * 80f;
                float a = progress * MathHelper.TwoPi * 2f;
                forcedTarget = player.Center + new Vector2(
                    (float)Math.Cos(a) * r,
                    (float)Math.Sin(a * 0.7f) * r * 0.45f - 60f);

                if (_attackCounter <= 0 && _stateTimer > 15)
                {
                    _attackCounter = 20;
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                        for (int i = -2; i <= 2; i++) // 5发扇形
                        {
                            Vector2 spread = dir.RotatedBy(i * 0.15f) * 9f;
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, spread,
                                ModContent.ProjectileType<StarDustHostile>(), 34, 2f);
                        }
                    }
                    NPC.netUpdate = true;
                }
            }
            else
            {
                // 🟡 横扫
                moveSpeed = 18f * speedMult;
                acceleration = moveSpeed * 0.02f;
                float sweepX = player.Center.X + (float)Math.Sin(progress * MathHelper.TwoPi * 2f) * 350f;
                float sweepY = player.Center.Y - 100f + (float)Math.Cos(progress * MathHelper.TwoPi * 2f) * 180f;
                forcedTarget = new Vector2(sweepX, sweepY);
            }

            if (_attackCounter > 0) _attackCounter--;
            MoveLikeOldHead(moveSpeed, acceleration, forcedTarget);
            NPC.ai[2]++;
        }

        // ========== 合体逻辑 ==========

        private void StartMerge(Player player)
        {
            _isMerging = true;
            _mergeTarget = player.Center + new Vector2(0, -300f);
            _mergeTimer = 0f;
            if (Main.netMode != NetmodeID.Server)
            {
                SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
            }
        }

        private void MergeUpdate(Player player)
        {
            _mergeTimer++;

            // 缓慢移向合体点
            NPC.velocity = Vector2.Lerp(NPC.velocity,
                (_mergeTarget - NPC.Center).SafeNormalize(Vector2.Zero) * 20f, 0.06f);
            NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;

            // 合体粒子效果
            if (_mergeTimer % 3 == 0 && Main.netMode != NetmodeID.Server)
            {
                for (int j = 0; j < 5; j++)
                {
                    Vector2 pos = _mergeTarget + Main.rand.NextVector2Circular(200f, 200f);
                    Dust dust = Dust.NewDustPerfect(pos, DustID.GoldFlame, Vector2.Zero, 0, default, 2f);
                    dust.velocity = (_mergeTarget - pos) * 0.05f;
                }
            }

            // 合体完成 → 生成二阶段 StellarCore
            if (_mergeTimer > 180)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int coreIndex = NPC.NewNPC(NPC.GetSource_FromAI(), (int)_mergeTarget.X, (int)_mergeTarget.Y,
                        ModContent.NPCType<StellarCore>());
                    if (coreIndex >= 0 && coreIndex < Main.maxNPCs)
                        Main.npc[coreIndex].life = (int)(Main.npc[coreIndex].lifeMax * 0.6f); // 出场 60% 血
                }
                NPC.active = false; // 直接移除，不触发死亡掉落
            }
        }
    }
}
