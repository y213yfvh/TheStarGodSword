using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria.GameContent.ItemDropRules;
using Terraria.Graphics.CameraModifiers;
using Terraria.Localization;
using TheStarGodSword.Content.Tiles;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Content.NPCs
{
    [AutoloadBossHead]
    public class StellarBeing : ModNPC
    {
        private const float ArenaRadius = 960f;
        private const int ArenaTileRadius = 60;

        private Vector2 _arenaCenter;
        private bool _arenaSet;
        private bool _arenaBuilt;
        private int _phase;
        private int _enrageTimer;
        private float _totalAliveFrames; // 累计存活帧数，用于渐减伤
        private bool _finalPhase;
        private int _finalPhaseTimer;
        private int _finalPhaseShootTimer;
        private bool _allowDeath;
        private float _randOffH;
        private float _randOffV;
        private float _randOffD;
        // 警告光线缓存
        private Vector2[] _warningDirs;
        private bool _warningActive;
        private bool _introDone;
        private int _spawnTimer;

        private struct SavedTile
        {
            public int x, y;
            public ushort type, wall;
            public short frameX, frameY;
            public byte color, liquid;
            public bool hasTile;
        }
        private static List<SavedTile> _savedTiles = new List<SavedTile>();

        /// <summary>世界切换/卸载时清掉上一场战斗的坐标记录，避免用旧世界坐标还原新世界图格。</summary>
        internal static void ClearSavedTiles() => _savedTiles.Clear();

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.3f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
        }

        public override void SetDefaults()
        {
            NPC.width = 100;
            NPC.height = 150;
            NPC.damage = 80;
            NPC.defense = 40;
            NPC.lifeMax = 600000;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(platinum: 1, gold: 40);
            NPC.boss = true;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            Music = MusicID.Boss3;
            NPC.netAlways = true;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 600000;
            NPC.damage = 80;
            float mult = 1f;
            if (Main.getGoodWorld) mult = 1.8f;
            else if (Main.masterMode) mult = 1.5f;
            else if (Main.expertMode) mult = 1.3f;
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
            NPC.damage = (int)(NPC.damage * mult);
        }

        public override bool CheckActive() => false;

        /// <summary>尾杀锁血：未到死亡时间则锁1血不死</summary>
        public override bool CheckDead()
        {
            if (_allowDeath)
                return true;
            if (!_finalPhase)
            {
                // 首次触发尾杀
                _finalPhase = true;
                _finalPhaseTimer = 3000;
                _finalPhaseShootTimer = 0;
                NPC.life = 1;
                NPC.Center = _arenaCenter;
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                if (Main.netMode != NetmodeID.Server)
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarBeingFinal"), 255, 60, 60);
                return false;
            }
            NPC.life = Math.Max(NPC.life, 1);
            return false;
        }

        public override bool PreAI()
        {
            if (!NPC.active && NPC.life > 0)
            {
                NPC.active = true;
                NPC.timeLeft = 7200;
            }
            NPC.timeLeft = Math.Max(NPC.timeLeft, 7200);
            return true;
        }

        public override void AI()
        {
            NPC.TargetClosest();
            if (NPC.target < 0 || NPC.target >= Main.maxPlayers ||
                Main.player[NPC.target].dead || !Main.player[NPC.target].active)
            {
                NPC.TargetClosest();
                if (NPC.target < 0 || NPC.target >= Main.maxPlayers ||
                    Main.player[NPC.target].dead || !Main.player[NPC.target].active)
                {
                    DestroyArena();
                    NPC.EncourageDespawn(0);
                    NPC.active = false;
                    return;
                }
            }

            Player player = Main.player[NPC.target];
            _totalAliveFrames++;

            // === 登场动画：从上方降下 ===
            if (!_introDone)
            {
                _spawnTimer++;
                NPC.dontTakeDamage = true;
                if (_spawnTimer == 1)
                    NPC.Center = player.Center + new Vector2(0, -900f);
                // 星尘围绕BOSS旋转下落
                if (_spawnTimer % 3 == 0)
                {
                    float a = _spawnTimer * 0.15f;
                    Vector2 pos = NPC.Center + new Vector2((float)Math.Cos(a) * 60f, (float)Math.Sin(a * 1.7f) * 40f);
                    Dust.NewDustPerfect(pos, DustID.YellowStarDust,
                        Vector2.Zero, 100, default, 2f).noGravity = true;
                }
                if (_spawnTimer >= 80)
                    NPC.Center = Vector2.Lerp(NPC.Center, player.Center + new Vector2(0, -300f), 0.03f);
                NPC.velocity = Vector2.Zero;
                if (_spawnTimer >= 200)
                {
                    _introDone = true;
                    NPC.dontTakeDamage = false;
                }
                return;
            }

            _phase = NPC.life < NPC.lifeMax * 0.5f ? 1 : 0;
            bool enraged = _enrageTimer > 0;

            // === 尾杀阶段 ===
            if (_finalPhase)
            {
                FinalPhaseAI(player);
                return;
            }

            // === 场地 ===
            if (!_arenaSet)
            {
                _arenaCenter = player.Center;
                _arenaSet = true;
            }
            if (!_arenaBuilt && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _arenaBuilt = true;
                BuildArena();
            }

            // === 出界传送 ===
            int cx = (int)(_arenaCenter.X / 16f);
            int cy = (int)(_arenaCenter.Y / 16f);
            int r = ArenaTileRadius;
            float leftW = (cx - r - 1) * 16f;
            float rightW = (cx + r + 1) * 16f;
            float topW = (cy - r - 1) * 16f;
            float botW = (cy + r + 1) * 16f;

            bool teleported = false;
            if (player.Center.X < leftW) { player.Center = new Vector2(leftW + 32f, player.Center.Y); teleported = true; }
            if (player.Center.X > rightW) { player.Center = new Vector2(rightW - 32f, player.Center.Y); teleported = true; }
            if (player.Center.Y < topW) { player.Center = new Vector2(player.Center.X, topW + 32f); teleported = true; }
            if (player.Center.Y > botW) { player.Center = new Vector2(player.Center.X, botW - 32f); teleported = true; }

            if (teleported)
            {
                player.velocity = (_arenaCenter - player.Center).SafeNormalize(Vector2.Zero) * 4f;
                for (int i = 0; i < 15; i++)
                    Dust.NewDustPerfect(player.Center, DustID.YellowStarDust,
                        Main.rand.NextVector2Circular(3f, 3f), 80, default, 1.5f).noGravity = true;
                _enrageTimer = 180;
            }

            float distFromArena = Vector2.Distance(player.Center, _arenaCenter);
            if (distFromArena > ArenaRadius)
                _enrageTimer = 180;
            else if (_enrageTimer > 0)
                _enrageTimer--;

            float distFromPlayer = Vector2.Distance(player.Center, NPC.Center);
            if (distFromPlayer > 1920f) _enrageTimer = 180;

            // === 场地粒子 ===
            if (Main.netMode != NetmodeID.Server && Main.GameUpdateCount % 15 == 0)
                SpawnArenaParticles();

            // === 瞬移 ai[3] ===
            NPC.ai[3]++;
            if (NPC.ai[3] >= (enraged ? 180 : 300))
            {
                NPC.ai[3] = 0;
                Teleport(player, enraged);
            }

            // === 螺旋敌怪 ai[0] ===
            NPC.ai[0]++;
            if (NPC.ai[0] >= (enraged ? 300 : 420) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.ai[0] = 0;
                SpawnSpiralMinions();
            }

            // === 直线敌怪 ai[1] ===
            NPC.ai[1]++;
            if (NPC.ai[1] >= (enraged ? 150 : 210) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.ai[1] = 0;
                SpawnStraightMinions(player);
            }

            // === 十字星3D敌怪 ai[2] ===
            NPC.ai[2]++;
            if (NPC.ai[2] >= (enraged ? 360 : 480) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.ai[2] = 0;
                SpawnCrossStarMinions(player);
            }

            if (Main.rand.NextBool(3))
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(30f, 30f),
                    DustID.YellowStarDust, Vector2.Zero, 80, default, 1.5f).noGravity = true;

            Lighting.AddLight(NPC.Center, 1.2f, 1.0f, 0.4f);
            NPC.timeLeft = 7200;
        }

        /// <summary>尾杀阶段：场地中心不动，弹幕网覆盖全场20秒后死亡</summary>
        /// <summary>获取当前阶段的弹幕参数（渐进取值）</summary>
        private void GetWaveParams(out int interval, out int warnStart, out float speed, out Vector2[] dirs)
        {
            float progress = 1f - (_finalPhaseTimer / 3000f);
            Vector2[] cardDirs = new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) };
            Vector2[] diagDirs = new[] { new Vector2(0.707f, 0.707f), new Vector2(-0.707f, -0.707f), new Vector2(-0.707f, 0.707f), new Vector2(0.707f, -0.707f) };
            Vector2[] allDirs = new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(0.707f, 0.707f), new Vector2(-0.707f, -0.707f), new Vector2(-0.707f, 0.707f), new Vector2(0.707f, -0.707f) };

            if (progress < 0.33f)
            {
                interval = 120; warnStart = 90; speed = 80f;
                bool cardWave = _finalPhaseTimer % 240 < 120;
                dirs = cardWave ? cardDirs : diagDirs;
            }
            else if (progress < 0.66f)
            {
                interval = 90; warnStart = 60; speed = 80f;
                bool mixed = _finalPhaseTimer % 270 < 90;
                dirs = mixed ? allDirs : (_finalPhaseTimer % 180 < 90 ? cardDirs : diagDirs);
            }
            else
            {
                interval = 60; warnStart = 30; speed = 80f;
                dirs = allDirs;
            }
        }

        private void FinalPhaseAI(Player player)
        {
            NPC.Center = _arenaCenter;
            NPC.velocity = Vector2.Zero;

            _finalPhaseTimer--;
            _finalPhaseShootTimer++;

            // === 出界传送（尾杀期间也生效） ===
            int cx = (int)(_arenaCenter.X / 16f);
            int cy = (int)(_arenaCenter.Y / 16f);
            int ar = ArenaTileRadius;
            float leftW = (cx - ar - 1) * 16f;
            float rightW = (cx + ar + 1) * 16f;
            float topW = (cy - ar - 1) * 16f;
            float botW = (cy + ar + 1) * 16f;
            bool tp = false;
            if (player.Center.X < leftW) { player.Center = new Vector2(leftW + 32f, player.Center.Y); tp = true; }
            if (player.Center.X > rightW) { player.Center = new Vector2(rightW - 32f, player.Center.Y); tp = true; }
            if (player.Center.Y < topW) { player.Center = new Vector2(player.Center.X, topW + 32f); tp = true; }
            if (player.Center.Y > botW) { player.Center = new Vector2(player.Center.X, botW - 32f); tp = true; }
            if (tp)
            {
                player.velocity = (_arenaCenter - player.Center).SafeNormalize(Vector2.Zero) * 4f;
                for (int i = 0; i < 15; i++)
                    Dust.NewDustPerfect(player.Center, DustID.YellowStarDust,
                        Main.rand.NextVector2Circular(3f, 3f), 80, default, 1.5f).noGravity = true;
            }

            if (Main.netMode != NetmodeID.Server && Main.GameUpdateCount % 10 == 0)
                SpawnArenaParticles();

            GetWaveParams(out int interval, out int warnStart, out float speed, out Vector2[] dirs);

            if (_finalPhaseShootTimer == warnStart)
            {
                _randOffH = Main.rand.NextFloat(-100f, 100f);
                _randOffV = Main.rand.NextFloat(-100f, 100f);
                _randOffD = Main.rand.NextFloat(-100f, 100f);
            }

            if (_finalPhaseShootTimer >= warnStart && _finalPhaseShootTimer < interval)
            {
                _warningDirs = dirs;
                _warningActive = true;
            }
            else
                _warningActive = false;

            if (_finalPhaseShootTimer >= interval && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _finalPhaseShootTimer = 0;
                SpawnFinalCrossMinions(player, dirs, speed);
            }

            if (Main.rand.NextBool(2))
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(80f, 80f),
                    DustID.GoldFlame, Main.rand.NextVector2Circular(4f, 4f), 200, default, 2.5f).noGravity = true;
            Lighting.AddLight(NPC.Center, 2f, 1.2f, 0.3f);

            if (_finalPhaseTimer <= 0)
            {
                _allowDeath = true;
                NPC.life = 0;
                NPC.checkDead();
            }
        }

        /// <summary>直接画金色亮线，MagicPixel拉伸，不受粒子上限影响</summary>
        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (!_warningActive || _warningDirs == null) return;

            var tex = Terraria.GameContent.TextureAssets.MagicPixel.Value;
            foreach (var dir in _warningDirs)
            {
                bool diagonal = dir.X != 0 && dir.Y != 0;
                float offset = diagonal ? ArenaRadius * 1.414f + 40f : ArenaRadius + 40f;
                int perSide = diagonal ? 16 : 13;
                float spacing = diagonal ? 260f : 220f;
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                float goff = dir.Y == 0 ? _randOffH : (dir.X == 0 ? _randOffV : _randOffD);

                // 一条"极淡的引导线 + 一个沿线扫过的亮点"，代替原来 alpha 80 的整条实心亮线。
                // 六十多条 2500px 的实心亮线叠在一起就是满屏光刃，既刺眼又盖住画面；
                // 扫描亮点既保留了"这条线上会来东西"的信息，又不会把屏幕糊满。
                float sweepLen = 2500f;
                float sweep = (float)Main.GlobalTimeWrappedHourly * 1500f % (sweepLen + 260f) - 130f;

                for (int i = 0; i < perSide; i++)
                {
                    float off = (i - (perSide - 1) / 2f) * spacing;
                    Vector2 start = _arenaCenter + dir * (-offset) + perp * (off + goff) - screenPos;
                    float angle = dir.ToRotation();

                    // 底：几乎不可见的引导线（alpha 26）
                    Rectangle guide = new Rectangle((int)start.X, (int)start.Y, (int)sweepLen, 2);
                    spriteBatch.Draw(tex, guide, null, new Color(255, 205, 80, 26), angle,
                        Vector2.Zero, SpriteEffects.None, 0f);

                    // 亮：沿线快速掠过的一小段（alpha 130，长 150px）
                    if (sweep > -120f && sweep < sweepLen)
                    {
                        Vector2 head = start + dir * sweep;
                        Rectangle dash = new Rectangle((int)head.X, (int)head.Y, 150, 2);
                        spriteBatch.Draw(tex, dash, null, new Color(255, 230, 150, 130), angle,
                            Vector2.Zero, SpriteEffects.None, 0f);
                    }
                }
            }
        }

        private void SpawnWarningParticles(Vector2[] dirs) { }

        private void SpawnFinalCrossMinions(Player player, Vector2[] dirs, float speed)
        {
            foreach (var dir in dirs)
            {
                bool diagonal = dir.X != 0 && dir.Y != 0;
                float offset = diagonal ? ArenaRadius * 1.414f + 40f : ArenaRadius + 40f;
                int perSide = diagonal ? 16 : 13;
                float spacing = diagonal ? 260f : 220f;
                int life = diagonal ? (int)(3000f / speed) : (int)(2000f / speed);
                Vector2 perp = new Vector2(-dir.Y, dir.X);
                float goff = dir.Y == 0 ? _randOffH : (dir.X == 0 ? _randOffV : _randOffD);
                for (int i = 0; i < perSide; i++)
                {
                    float off = (i - (perSide - 1) / 2f) * spacing;
                    Vector2 sp = _arenaCenter + dir * (-offset) + perp * (off + goff);
                    int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)sp.X, (int)sp.Y,
                        ModContent.NPCType<StellarBeingMinion>(), 0, 0, 0);
                    if (m >= 0 && m < Main.maxNPCs)
                    {
                        Main.npc[m].damage = GetFinalMinionDamage();
                        Main.npc[m].velocity = dir * speed;
                        Main.npc[m].localAI[1] = 2;
                        Main.npc[m].timeLeft = life;
                        Main.npc[m].netUpdate = true;
                    }
                }
            }

            SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
        }

        private void Teleport(Player player, bool enraged)
        {
            for (int i = 0; i < 30; i++)
            {
                Dust d = Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame,
                    Main.rand.NextVector2Circular(5f, 5f), 150, default, 3f);
                d.noGravity = true;
            }
            SoundEngine.PlaySound(SoundID.Item8, NPC.Center);

            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            float dist = enraged ? Main.rand.NextFloat(250f, 400f) : Main.rand.NextFloat(350f, 550f);
            Vector2 target = player.Center + angle.ToRotationVector2() * dist;
            // 约束在场地内，不让BOSS传送到场地外
            if (Vector2.Distance(target, _arenaCenter) > ArenaRadius - 120f)
                target = _arenaCenter + Vector2.Normalize(target - _arenaCenter) * (ArenaRadius - 120f);
            NPC.Center = target;
            NPC.velocity = Vector2.Zero;

            for (int i = 0; i < 30; i++)
            {
                Dust d = Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(4f, 4f), 150, default, 2.5f);
                d.noGravity = true;
            }

            if (Main.netMode != NetmodeID.Server)
            {
                PunchCameraModifier shake = new PunchCameraModifier(
                    NPC.Center, Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(),
                    3f, 5f, 8, 1500f, "StellarBeingTP");
                Main.instance.CameraModifiers.Add(shake);
            }
        }

        private void SpawnSpiralMinions()
        {
            int count = _phase == 0 ? 8 : 12;
            for (int i = 0; i < count; i++)
            {
                float angle = MathHelper.TwoPi * i / count;
                int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                    ModContent.NPCType<StellarBeingMinion>(), 0, angle, 0);
                if (m >= 0 && m < Main.maxNPCs)
                {
                    Main.npc[m].damage = GetMinionDamage();
                    Main.npc[m].localAI[1] = 0; // 螺旋模式
                    Main.npc[m].netUpdate = true;
                }
            }
            SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
        }

        private int GetMinionDamage()
        {
            if (Main.getGoodWorld) return 260;
            if (Main.masterMode) return 240;
            if (Main.expertMode) return 200;
            return 160;
        }

        // 尾杀高伤：考虑防御减免后依然致命
        private int GetFinalMinionDamage()
        {
            if (Main.getGoodWorld) return 450;
            if (Main.masterMode) return 380;
            if (Main.expertMode) return 320;
            return 250;
        }

        private void SpawnStraightMinions(Player player)
        {
            int count = _phase == 0 ? 5 : 8;
            Vector2 toPlayer = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
            float spread = MathHelper.Pi / 5f;
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0f : (i - (count - 1) / 2f) / ((count - 1) / 2f);
                Vector2 dir = toPlayer.RotatedBy(t * spread);
                int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                    ModContent.NPCType<StellarBeingMinion>(), 0, 0, 0);
                if (m >= 0 && m < Main.maxNPCs)
                {
                    Main.npc[m].damage = GetMinionDamage();
                    Main.npc[m].velocity = dir * 10f;
                    Main.npc[m].localAI[1] = 1; // 直线模式
                    Main.npc[m].localAI[2] = _arenaCenter.X;
                    Main.npc[m].localAI[3] = _arenaCenter.Y;
                    Main.npc[m].netUpdate = true;
                }
            }
            SoundEngine.PlaySound(SoundID.Item9, NPC.Center);
        }

        /// <summary>
        /// 十字扫射：在玩家上下左右四个方向生成水平/竖直飞行的敌怪，
        /// 存在时间极短（2秒），始终无敌，形成弹幕扫射效果。
        /// </summary>
        private void SpawnCrossStarMinions(Player player)
        {
            int perSide = 3;
            float spacing = 80f;
            float offset = 550f;
            float speed = 9f;
            int life = 120;

            // 左→右
            for (int i = 0; i < perSide; i++)
            {
                float yOff = (i - (perSide - 1) / 2f) * spacing;
                Vector2 sp = player.Center + new Vector2(-offset, yOff);
                int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)sp.X, (int)sp.Y,
                    ModContent.NPCType<StellarBeingMinion>(), 0, 0, 0);
                if (m >= 0 && m < Main.maxNPCs)
                {
                    Main.npc[m].damage = GetMinionDamage();
                    Main.npc[m].velocity = new Vector2(speed, 0);
                    Main.npc[m].localAI[1] = 2;
                    Main.npc[m].timeLeft = life;
                    Main.npc[m].netUpdate = true;
                }
            }

            // 右→左
            for (int i = 0; i < perSide; i++)
            {
                float yOff = (i - (perSide - 1) / 2f) * spacing;
                Vector2 sp = player.Center + new Vector2(offset, yOff);
                int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)sp.X, (int)sp.Y,
                    ModContent.NPCType<StellarBeingMinion>(), 0, 0, 0);
                if (m >= 0 && m < Main.maxNPCs)
                {
                    Main.npc[m].damage = GetMinionDamage();
                    Main.npc[m].velocity = new Vector2(-speed, 0);
                    Main.npc[m].localAI[1] = 2;
                    Main.npc[m].timeLeft = life;
                    Main.npc[m].netUpdate = true;
                }
            }

            // 上→下
            for (int i = 0; i < perSide; i++)
            {
                float xOff = (i - (perSide - 1) / 2f) * spacing;
                Vector2 sp = player.Center + new Vector2(xOff, -offset);
                int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)sp.X, (int)sp.Y,
                    ModContent.NPCType<StellarBeingMinion>(), 0, 0, 0);
                if (m >= 0 && m < Main.maxNPCs)
                {
                    Main.npc[m].damage = GetMinionDamage();
                    Main.npc[m].velocity = new Vector2(0, speed);
                    Main.npc[m].localAI[1] = 2;
                    Main.npc[m].timeLeft = life;
                    Main.npc[m].netUpdate = true;
                }
            }

            // 下→上
            for (int i = 0; i < perSide; i++)
            {
                float xOff = (i - (perSide - 1) / 2f) * spacing;
                Vector2 sp = player.Center + new Vector2(xOff, offset);
                int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)sp.X, (int)sp.Y,
                    ModContent.NPCType<StellarBeingMinion>(), 0, 0, 0);
                if (m >= 0 && m < Main.maxNPCs)
                {
                    Main.npc[m].damage = GetMinionDamage();
                    Main.npc[m].velocity = new Vector2(0, -speed);
                    Main.npc[m].localAI[1] = 2;
                    Main.npc[m].timeLeft = life;
                    Main.npc[m].netUpdate = true;
                }
            }

            SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
        }
        private void SpawnArenaParticles()
        {
            int r = ArenaTileRadius;
            int cx = (int)(_arenaCenter.X / 16f);
            int cy = (int)(_arenaCenter.Y / 16f);

            for (int x = cx - r; x <= cx + r; x++)
            {
                Dust.NewDustPerfect(new Vector2(x * 16f + 8f, (cy - r) * 16f + 8f),
                    DustID.YellowStarDust, Vector2.Zero, 100, default, 2f).noGravity = true;
                Dust.NewDustPerfect(new Vector2(x * 16f + 8f, (cy + r) * 16f + 8f),
                    DustID.YellowStarDust, Vector2.Zero, 100, default, 2f).noGravity = true;
            }
            for (int y = cy - r + 1; y < cy + r; y++)
            {
                Dust.NewDustPerfect(new Vector2((cx - r) * 16f + 8f, y * 16f + 8f),
                    DustID.YellowStarDust, Vector2.Zero, 100, default, 2f).noGravity = true;
                Dust.NewDustPerfect(new Vector2((cx + r) * 16f + 8f, y * 16f + 8f),
                    DustID.YellowStarDust, Vector2.Zero, 100, default, 2f).noGravity = true;
            }
        }

        private void BuildArena()
        {
            int cx = (int)(_arenaCenter.X / 16f);
            int cy = (int)(_arenaCenter.Y / 16f);
            int r = ArenaTileRadius;
            ushort tileType = (ushort)ModContent.TileType<ArenaBarrier>();

            for (int x = cx - r; x <= cx + r; x++)
            {
                PlaceBarrier(x, cy - r, tileType);
                PlaceBarrier(x, cy + r, tileType);
            }
            for (int y = cy - r + 1; y < cy + r; y++)
            {
                PlaceBarrier(cx - r, y, tileType);
                PlaceBarrier(cx + r, y, tileType);
            }

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendTileSquare(-1, cx - r, cy - r, r * 2 + 1, r * 2 + 1);
        }

        private void PlaceBarrier(int x, int y, ushort tileType)
        {
            if (y < 10 || y >= Main.maxTilesY - 10) return;
            if (x < 10 || x >= Main.maxTilesX - 10) return;

            Tile tile = Main.tile[x, y];
            if (tile == null) return;
            if (tile.HasTile) return;

            _savedTiles.Add(new SavedTile
            {
                x = x, y = y,
                type = tile.TileType, wall = tile.WallType,
                frameX = tile.TileFrameX, frameY = tile.TileFrameY,
                color = tile.TileColor, liquid = tile.LiquidAmount,
                hasTile = tile.HasTile
            });

            tile.ClearEverything();
            tile.TileType = tileType;
            tile.HasTile = true;
            WorldGen.SquareTileFrame(x, y);
        }

        private void DestroyArena()
        {
            foreach (var saved in _savedTiles)
            {
                int x = saved.x, y = saved.y;
                if (x < 10 || x >= Main.maxTilesX - 10) continue;
                if (y < 10 || y >= Main.maxTilesY - 10) continue;

                Tile tile = Main.tile[x, y];
                if (tile == null) continue;

                tile.ClearEverything();
                tile.TileType = saved.type;
                tile.WallType = saved.wall;
                tile.TileFrameX = saved.frameX;
                tile.TileFrameY = saved.frameY;
                tile.TileColor = saved.color;
                tile.LiquidAmount = saved.liquid;
                tile.HasTile = saved.hasTile;
                WorldGen.SquareTileFrame(x, y);
            }

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendTileSquare(-1, (int)(_arenaCenter.X / 16f) - ArenaTileRadius,
                    (int)(_arenaCenter.Y / 16f) - ArenaTileRadius,
                    ArenaTileRadius * 2 + 1, ArenaTileRadius * 2 + 1);

            _savedTiles.Clear();
        }

        public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
        {
            if (_enrageTimer > 0)
                modifiers.FinalDamage *= 2f;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            // 动态减伤已移除
        }

        public override void OnKill()
        {
            DestroyArena();

            PunchCameraModifier modifier = new PunchCameraModifier(NPC.Center,
                Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(), 25f, 12f, 25, 2000f, FullName);
            Main.instance.CameraModifiers.Add(modifier);

            SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, NPC.Center);
            SoundEngine.PlaySound(SoundID.NPCDeath14, NPC.Center);

            for (int i = 0; i < 400; i++)
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(200f, 200f),
                    DustID.YellowStarDust, Main.rand.NextVector2Circular(8f, 8f), 150, default, 2f).noGravity = true;

            for (int i = 0; i < 200; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(6f, 6f);
                Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, vel, 200, default, 3f).noGravity = true;
            }

            Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarBeingDestroyed"), 255, 215, 0);

            BossTrackingSystem.downedStellarBeing = true;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            // 经典模式掉落
            LeadingConditionRule classic = new LeadingConditionRule(new Conditions.NotExpert());
            classic.OnSuccess(ItemDropRule.Common(ItemID.FallenStar, 1, 30, 60));
            classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.StellarFragment>(), 1, 20, 25));
            classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Placeable.FallenStarOreItem>(), 1, 70, 100));
            classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.Influence>(), 1));
            npcLoot.Add(classic);

            // 专家+翻倍
            LeadingConditionRule expert = new LeadingConditionRule(new Conditions.IsExpert());
            expert.OnSuccess(ItemDropRule.Common(ItemID.FallenStar, 1, 50, 100));
            expert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.StellarFragment>(), 1, 25, 30));
            expert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Placeable.FallenStarOreItem>(), 1, 100, 150));
            expert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.Influence>(), 1));
            npcLoot.Add(expert);
        }

        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.SuperHealingPotion;
        }
    }
}