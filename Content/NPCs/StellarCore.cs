using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using Terraria.GameContent.ItemDropRules;
using Terraria.Graphics.CameraModifiers;
using Terraria.Localization;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Content.NPCs
{
    [AutoloadBossHead]
    public class StellarCore : ModNPC
    {
        private Vector2 _arenaCenter;
        private bool _arenaSet;
        private int _enrageTimer;
        private bool _finalAttackTriggered;
        private int _finalAttackTimer;
        private bool _allowDeath;
        private int _arenaStarCooldown;
        private const float ArenaRadius = 1920f;
        private const float DespawnRadius = 3840f;
        private const float FinalAttackHPThreshold = 0.05f;  // 5% 血量触发
        private const int FinalAttackChargeTime = 120;         // 蓄力缩圈 2 秒
        private const int FinalAttackBarrageTime = 1500;       // 弹幕 25 秒
        private const int FinalAttackDeathDelay = 120;         // 死亡延迟 2 秒
        private const int FinalAttackTotalTime = 1740;         // 总时长 29 秒

        public override void SetStaticDefaults()
        {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            var value = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                PortraitScale = 1.5f,
                PortraitPositionYOverride = 0f,
            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SetDefaults()
        {
            NPC.width = 80;
            NPC.height = 80;
            NPC.damage = 100;
            NPC.defense = 65;
            NPC.lifeMax = 350000;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(platinum: 1, gold: 20);
            NPC.boss = true;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            Music = MusicID.LunarBoss;
            NPC.netAlways = true;
        }

        // 完全覆盖原版缩放：先重置基础值，再应用自定义倍率
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 350000;
            NPC.damage = 100;
            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f;  // 传奇
            else if (Main.masterMode)   mult = 1.5f;  // 大师
            else if (Main.expertMode)   mult = 1.3f;  // 专家
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
            NPC.damage = (int)(NPC.damage * mult);
        }

        // 防止BOSS因 timeLeft 归零或距离等原因自动消失
        public override bool CheckActive()
        {
            return false; // BOSS永不自动消失
        }

        // 锁血 5% 且尾杀期间无敌
        public override bool CheckDead()
        {
            if (_allowDeath)
                return true;
            if (!_finalAttackTriggered)
            {
                NPC.life = 1;
                _finalAttackTriggered = true;
                _finalAttackTimer = 0;
                NPC.velocity = Vector2.Zero;
                NPC.timeLeft = 7200; // 尾杀保底2分钟
                NPC.netUpdate = true;
                if (Main.netMode != NetmodeID.Server)
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarCoreFinalAttack"), 255, 100, 50);
                return false;
            }
            NPC.life = Math.Max(NPC.life, 1);
            return false;
        }

        public override void AI()
        {
            if (NPC.target < 0 || NPC.target == 255 || Main.player[NPC.target].dead || !Main.player[NPC.target].active)
                NPC.TargetClosest();

            Player player = Main.player[NPC.target];
            if (player.dead)
            {
                // 玩家死亡 → 播放死亡动画并消失
                NPC.velocity = Vector2.Zero;
                NPC.rotation += 0.02f;
                NPC.ai[2]++;
                if (NPC.ai[2] > 180)
                {
                    NPC.EncourageDespawn(0);
                    NPC.active = false;
                }
                return;
            }

            // === 劲爆尾杀：血量 < 5% 触发（CheckDead 也会锁血触发） ===
            if (!_finalAttackTriggered && NPC.life < NPC.lifeMax * FinalAttackHPThreshold)
            {
                _finalAttackTriggered = true;
                _finalAttackTimer = 0;
                NPC.velocity = Vector2.Zero;
                NPC.timeLeft = 7200; // 尾杀保底2分钟
                NPC.netUpdate = true;
                if (Main.netMode != NetmodeID.Server)
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarCoreFinalAttack"), 255, 100, 50);
            }

            if (_finalAttackTriggered && _finalAttackTimer < FinalAttackTotalTime)
            {
                _finalAttackTimer++;
                NPC.timeLeft = 7200; // 每帧刷新，确保尾杀期间绝不因 timeLeft 消失
                bool charging = _finalAttackTimer <= FinalAttackChargeTime;
                bool dying = _finalAttackTimer > FinalAttackChargeTime + FinalAttackBarrageTime;

                // 尾杀期间也检查场地脱离
                if (!_arenaSet)
                {
                    _arenaCenter = player.Center;
                    _arenaSet = true;
                }
                float distFA = Vector2.Distance(player.Center, _arenaCenter);

                // 全程缩圈：先快后慢，缩到40%
                float shrinkProgress = MathHelper.Clamp(
                    _finalAttackTimer / (float)(FinalAttackChargeTime + FinalAttackBarrageTime), 0f, 1f);
                float easedProgress = 1f - (1f - shrinkProgress) * (1f - shrinkProgress); // ease-out
                float currentArenaR = MathHelper.Lerp(ArenaRadius, ArenaRadius * 0.4f, easedProgress);

                if (distFA > currentArenaR && _arenaStarCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    _arenaStarCooldown = 60;
                    SpawnPunishmentStar(player);
                }
                if (_arenaStarCooldown > 0)
                    _arenaStarCooldown--;

                // 尾杀期间玩家无限飞行
                player.wingTime = Math.Max(player.wingTime, player.wingTimeMax);

                // 尾杀期间不检查脱战消失，玩家跑远用惩罚弹幕处理

                // 场地粒子随圈收缩
                if (Main.netMode != NetmodeID.Server && _finalAttackTimer % 2 == 0)
                {
                    SpawnArenaRingAt(currentArenaR);
                    for (int j = 0; j < 25; j++)
                    {
                        float a = MathHelper.TwoPi * j / 25f;
                        Vector2 p = _arenaCenter + a.ToRotationVector2() * (currentArenaR - 10f);
                        Dust.NewDustPerfect(p, charging ? DustID.GoldFlame : DustID.YellowStarDust,
                            a.ToRotationVector2() * (charging ? 2f : 1f), 150, default,
                            charging ? 2.5f : 1.8f).noGravity = true;
                    }
                }

                if (charging) // ─── 蓄力缩圈 ───
                {
                    NPC.velocity = Vector2.Lerp(NPC.velocity,
                        (_arenaCenter - NPC.Center) * 0.025f, 0.08f);
                    NPC.rotation += 0.03f;
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 dustPos = NPC.Center + Main.rand.NextVector2Circular(
                            300f * (1f - shrinkProgress * 0.7f), 300f * (1f - shrinkProgress * 0.7f));
                        Dust d = Dust.NewDustPerfect(dustPos, DustID.GoldFlame,
                            (NPC.Center - dustPos) * 0.03f, 200, default, 3f);
                        d.noGravity = true;
                    }
                    Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(40f, 40f),
                        DustID.YellowStarDust, Vector2.Zero, 200, Color.White, 4f).noGravity = true;
                    if (Main.netMode != NetmodeID.Server && _finalAttackTimer % 10 == 0)
                    {
                        PunchCameraModifier shake = new PunchCameraModifier(
                            NPC.Center, Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(),
                            3f, 6f, 10, 2000f, "StellarCoreCharge");
                        Main.instance.CameraModifiers.Add(shake);
                    }
                    return;
                }

                if (dying) // ─── 死亡延迟：强光闪烁等死 ───
                {
                    NPC.velocity = Vector2.Lerp(NPC.velocity,
                        (_arenaCenter - NPC.Center) * 0.012f, 0.1f);
                    NPC.rotation += 0.1f;
                    // 剧烈闪烁
                    for (int i = 0; i < 8; i++)
                    {
                        Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(80f, 80f),
                            DustID.YellowStarDust, Main.rand.NextVector2Circular(3f, 3f),
                            200, Color.White, 3f).noGravity = true;
                    }
                    if (Main.netMode != NetmodeID.Server && _finalAttackTimer % 8 == 0)
                    {
                        PunchCameraModifier shake = new PunchCameraModifier(
                            NPC.Center, Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(),
                            10f, 12f, 12, 2000f, "StellarCoreDeath");
                        Main.instance.CameraModifiers.Add(shake);
                    }
                    return;
                }

                // ─── 弹幕阶段：高密度狂轰滥炸 ───
                NPC.velocity = Vector2.Lerp(NPC.velocity,
                    (_arenaCenter - NPC.Center) * 0.015f, 0.08f);
                NPC.rotation += 0.05f;

                // 螺旋弹幕：每 5 帧 6 发
                if (_finalAttackTimer % 5 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    float baseAngle = _finalAttackTimer * 0.08f;
                    int spiralCount = 6;
                    for (int i = 0; i < spiralCount; i++)
                    {
                        float angle = baseAngle + MathHelper.TwoPi * i / spiralCount;
                        Vector2 vel = angle.ToRotationVector2() * (4f + (i % 3) * 1.5f);
                        ShootFinalStar(NPC.Center, vel);
                    }
                }

                // 星雨：每 40 帧 2 发
                if (_finalAttackTimer % 40 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float x = player.Center.X + Main.rand.NextFloat(-500f, 500f);
                        ShootFinalStar(new Vector2(x, player.Center.Y - 600f),
                            new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), 5f + Main.rand.NextFloat(2f)));
                    }
                }

                if (Main.netMode != NetmodeID.Server && _finalAttackTimer % 15 == 0)
                {
                    PunchCameraModifier shake = new PunchCameraModifier(
                        NPC.Center, Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(),
                        8f, 10f, 15, 2000f, "StellarCoreBarrage");
                    Main.instance.CameraModifiers.Add(shake);
                }

                if (_finalAttackTimer % 2 == 0)
                {
                    Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(50f, 50f),
                        DustID.GoldFlame, Main.rand.NextVector2Circular(2f, 2f), 150, default, 3f).noGravity = true;
                }

                return;
            }

            // 尾杀结束 → 触发完整死亡特效
            if (_finalAttackTriggered && _finalAttackTimer >= FinalAttackTotalTime && !_allowDeath)
            {
                _allowDeath = true;
                NPC.life = 0;
                NPC.checkDead();
                return;
            }

            // === 场地限制 ===
            if (!_arenaSet)
            {
                _arenaCenter = player.Center;
                _arenaSet = true;
            }
            float distFromArena = Vector2.Distance(player.Center, _arenaCenter);
            // 暴怒滞留：出界后累积计时，回界内缓慢衰减
            if (distFromArena > ArenaRadius)
                _enrageTimer = 180; // 出界立刻充满 3 秒
            else if (_enrageTimer > 0)
                _enrageTimer--;
            bool enraged = _enrageTimer > 0;
            if (distFromArena > DespawnRadius)
            {
                NPC.EncourageDespawn(0);
                NPC.active = false;
                if (Main.netMode != NetmodeID.Server)
                    Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarCoreLostTarget"), 255, 100, 100);
                return;
            }
            // 场地边界粒子环
            if (Main.netMode != NetmodeID.Server && Main.GameUpdateCount % 2 == 0)
                SpawnArenaRing();
            // === 移动：悬浮在玩家斜上方，速度+惯性 ===
            float offsetX = NPC.direction * (enraged ? 100f : 200f);
            Vector2 targetPos = player.Top + new Vector2(offsetX, -120f);
            Vector2 toTarget = targetPos - NPC.Center;
            float speed = enraged ? 18f : 8f;
            float inertia = enraged ? 14f : 30f;
            if (NPC.Center.Y > player.Center.Y) speed += 4f;
            Vector2 moveTo = toTarget.SafeNormalize(Vector2.Zero) * speed;
            NPC.velocity = (NPC.velocity * (inertia - 1) + moveTo) / inertia;

            if ((NPC.direction == -1 && NPC.Center.X < targetPos.X + 60f) ||
                (NPC.direction == 1 && NPC.Center.X > targetPos.X - 60f))
                NPC.direction *= -1;

            // === 攻击：散射→追踪→星雨 循环，50%跳过一阶段 ===
            NPC.ai[2]++;
            int attackCycle = enraged ? 240 : 360;
            if (NPC.ai[2] >= attackCycle)
            {
                NPC.ai[2] = 0;
                NPC.ai[3] = ((int)NPC.ai[3] + 1) % 3;       // 下一阶段
                if (Main.rand.NextBool())                      // 50% 再跳
                    NPC.ai[3] = ((int)NPC.ai[3] + 1) % 3;
                NPC.netUpdate = true;
            }
            int attackType = (int)NPC.ai[3];

            // 随机射速和间隔
            float starSpeed = 7f + Main.rand.NextFloat(5f);     // 7-12 随机
            float spreadAngle = 0.15f + Main.rand.NextFloat(0.2f); // 随机散布角
            int fireInterval;
            switch (attackType)
            {
                case 0: fireInterval = enraged ? 12 + Main.rand.Next(8) : 18 + Main.rand.Next(12); break;
                case 1: fireInterval = enraged ? 20 + Main.rand.Next(10) : 30 + Main.rand.Next(15); break;
                default: fireInterval = enraged ? 15 + Main.rand.Next(8) : 22 + Main.rand.Next(15); break; // 星雨间隔加大
            }

            if (NPC.ai[2] % fireInterval == 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 toPlayer = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                int count = 4 + Main.rand.Next(4); // 4-7 发随机
                switch (attackType)
                {
                    case 0: // 扇形散射
                        SoundEngine.PlaySound(SoundID.Item9, NPC.Center);
                        for (int i = -(count/2); i <= count/2; i++)
                            ShootStar(NPC.Center, toPlayer.RotatedBy(i * spreadAngle) * starSpeed);
                        break;
                    case 1: // 追踪弹
                        for (int i = -2; i <= 1; i++)
                            ShootStar(NPC.Center, toPlayer.RotatedBy(i * 0.15f) * (starSpeed * 0.6f));
                        break;
                    case 2: // 星雨
                        for (int i = 0; i < 3; i++)
                        {
                            float x = player.Center.X + Main.rand.NextFloat(-500f, 500f);
                            ShootStar(new Vector2(x, player.Center.Y - 500f),
                                new Vector2(Main.rand.NextFloat(-1f, 1f), 5f + Main.rand.NextFloat(2f)));
                        }
                        break;
                }
            }

            // 随机传送 (每 5-10 秒概率触发)
            if (NPC.ai[2] % (300 + Main.rand.Next(300)) == 0)
            {
                for (int i = 0; i < 25; i++)
                    Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(40f, 40f),
                        DustID.GoldFlame, Vector2.Zero, 150, default, 2.5f).noGravity = true;
                NPC.Center = player.Center + new Vector2(0, -Main.rand.NextFloat(300f, 500f));
                NPC.velocity = Vector2.Zero;
            }

            // === 召唤小怪（上限12只） ===
            if (NPC.ai[2] % (enraged ? 480 : 800) == 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                int alive = 0;
                for (int i = 0; i < Main.maxNPCs; i++)
                    if (Main.npc[i].active && Main.npc[i].type == ModContent.NPCType<StarMinion>())
                        alive++;
                int count = Math.Min(enraged ? 5 : 3, 12 - alive);
                for (int i = 0; i < count; i++)
                {
                    int m = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                        ModContent.NPCType<StarMinion>(), 0, NPC.whoAmI, i, NPC.damage / 3);
                }
            }

            // 粒子 + 旋转
            NPC.rotation = NPC.velocity.X * 0.05f;
            if (Main.rand.NextBool(2))
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(50f, 50f),
                    DustID.GoldFlame, Vector2.Zero, 100, default, 1.5f).noGravity = true;
        }

        private void ShootStar(Vector2 pos, Vector2 vel)
        {
            int damage;
            if (!Main.expertMode)
                damage = NPC.damage * 8 / 10;        // 普通: 80
            else if (!Main.masterMode)
                damage = (int)(NPC.damage / 2.3f);   // 专家: 56
            else
                damage = NPC.damage / 3;             // 大师/传奇不变
            Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel,
                ModContent.ProjectileType<StarDustHostile>(), damage, 2f);
        }

        /// <summary>尾杀专用高伤弹幕，非传奇难度大幅提高</summary>
        private void ShootFinalStar(Vector2 pos, Vector2 vel)
        {
            int damage;
            if (Main.getGoodWorld)
                damage = NPC.damage / 3;              // 传奇不变: ~60
            else if (Main.masterMode)
                damage = 57;                           // 大师: 57
            else if (Main.expertMode)
                damage = 67;                           // 专家: ~73*0.92≈67
            else
                damage = 106;                          // 普通: 125*0.85≈106
            Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel,
                ModContent.ProjectileType<StarDustHostile>(), damage, 2f);
        }

        public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
        {
            if (_enrageTimer > 0)
                modifiers.FinalDamage *= 2.5f;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            modifiers.FinalDamage *= 0.6f; // 40% 伤害减免
        }

        private void SpawnPunishmentStar(Player player)
        {
            // 在玩家位置生成高伤必中星星，向下砸落
            Vector2 pos = player.Center;
            Vector2 vel = new Vector2(0, 8f);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel,
                ModContent.ProjectileType<StarDustHostile>(), 10000, 2f);
        }

        private void SpawnArenaRing()
        {
            SpawnArenaRingAt(ArenaRadius);
        }

        private void SpawnArenaRingAt(float radius)
        {
            float rot = (float)Main.GameUpdateCount * 0.005f;
            for (int i = 0; i < 100; i++)
            {
                float a = MathHelper.TwoPi * i / 100f + rot;
                Vector2 p = _arenaCenter + a.ToRotationVector2() * radius;
                Dust.NewDustPerfect(p, DustID.GoldFlame, Vector2.Zero, 120, default, 2f).noGravity = true;
            }
            for (int i = 0; i < 70; i++)
            {
                float a = MathHelper.TwoPi * i / 70f - rot * 0.7f;
                Vector2 p = _arenaCenter + a.ToRotationVector2() * (radius - 60f);
                Dust.NewDustPerfect(p, DustID.YellowStarDust, Vector2.Zero, 100, default, 1.5f).noGravity = true;
            }
        }

        public override void OnKill()
        {
            // === 屏幕震动 ===
            PunchCameraModifier modifier = new PunchCameraModifier(NPC.Center,
                Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(), 30f, 15f, 30, 2000f, FullName);
            Main.instance.CameraModifiers.Add(modifier);

            // === 音效层叠 ===
            SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, NPC.Center);
            SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
            SoundEngine.PlaySound(SoundID.NPCDeath14, NPC.Center);

            // === 全屏白闪（矩形覆盖确保铺满） ===
            for (int i = 0; i < 600; i++)
            {
                Vector2 pos = NPC.Center + new Vector2(
                    Main.rand.NextFloat(-1200f, 1200f),
                    Main.rand.NextFloat(-900f, 900f));
                Dust d = Dust.NewDustPerfect(pos, DustID.WhiteTorch,
                    Main.rand.NextVector2Circular(3f, 3f), 200, Color.White, Main.rand.NextFloat(2f, 5f));
                d.noGravity = true;
            }

            // === 冲击波环 x3 ===
            for (int ring = 0; ring < 3; ring++)
            {
                float speed = 4f + ring * 6f;
                for (int i = 0; i < 100; i++)
                {
                    float a = MathHelper.TwoPi * i / 100f;
                    Vector2 vel = a.ToRotationVector2() * Main.rand.NextFloat(speed * 0.7f, speed * 1.3f);
                    Dust d = Dust.NewDustPerfect(NPC.Center,
                        ring == 1 ? DustID.YellowStarDust : DustID.GoldFlame,
                        vel, 200, default, 2f + ring);
                    d.noGravity = true;
                }
            }

            // === 二次爆炸喷发 ===
            for (int i = 0; i < 200; i++)
            {
                Vector2 vel = new Vector2(Main.rand.NextFloat(-8f, 8f), -Main.rand.NextFloat(6f, 20f));
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(80f, 80f),
                    DustID.GoldFlame, vel, 200, default, Main.rand.NextFloat(2f, 5f));
                d.noGravity = true;
            }

            // === 余烬覆盖全屏 ===
            for (int i = 0; i < 300; i++)
            {
                Vector2 pos = NPC.Center + new Vector2(
                    Main.rand.NextFloat(-1000f, 1000f),
                    Main.rand.NextFloat(-700f, 300f));
                Dust d = Dust.NewDustPerfect(pos, DustID.YellowStarDust,
                    new Vector2(Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(1f, 3f)),
                    200, default, Main.rand.NextFloat(1f, 2f));
                d.noGravity = true;
            }

            // === 星星射弹飞散（纯视觉效果，1点伤害） ===
            for (int i = 0; i < 100; i++)
            {
                float a = MathHelper.TwoPi * i / 40f;
                Vector2 vel = a.ToRotationVector2() * Main.rand.NextFloat(6f, 20f);
                // 用原版坠落之星做效果弹幕
                Projectile.NewProjectile(NPC.GetSource_Death(), NPC.Center, vel,
                    ProjectileID.FallingStar, 1, 0f);
            }

            Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarCoreDestroyed"), 255, 215, 0);

            // === 首次击杀通知 ===
            if (!BossTrackingSystem.downedStellarCore)
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPowerSpreads"), 255, 200, 50);
            }

            // === 标记 BOSS 已被击败 ===
            BossTrackingSystem.downedStellarCore = true;

            // === 击败后触发星辉柱生成（与地牢不同侧的海边） ===
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                // StellarPillarSystem.TrySpawnPillar(); // TODO: 星辉柱重做
            }
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            // === 1. 纪念章 10% ===
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Items.Trophy.StellarTrophy>(), 10));

            // === 2. 经典模式掉落 ===
            LeadingConditionRule notExpert = new LeadingConditionRule(new Conditions.NotExpert());
            // 面具 1/7
            notExpert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Mask.StellarMask>(), 7));
            // 星辉碎片 10-25 个（必掉）
            notExpert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Materials.StellarFragment>(), 1, 10, 25));
            // 四把武器随机掉一把
            notExpert.OnSuccess(ItemDropRule.OneFromOptions(1,
                ModContent.ItemType<Items.Weapons.Melee.StellarBurst>(),
                ModContent.ItemType<Items.Weapons.Melee.StellarDagger>(),
                ModContent.ItemType<Items.Weapons.Ranged.StellarBow>(),
                ModContent.ItemType<Items.Weapons.Ranged.StellarCannon>()
            ));
            // 「起始」仅首次击杀掉落
            notExpert.OnSuccess(ItemDropRule.ByCondition(new NotDownedCondition("StellarCore"),
                ModContent.ItemType<Items.Materials.Origin>()));
            npcLoot.Add(notExpert);

            // === 3. 专家宝藏袋 ===
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Items.TreasureBag.StellarTreasureBag>()));

            // === 4. 大师模式遗物 ===
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<Items.Relic.StellarRelic>()));

            // === 5. 大师模式宠物 (1/4) ===
            npcLoot.Add(ItemDropRule.MasterModeDropOnAllPlayers(ModContent.ItemType<Items.Pets.StellarCorePet>(), 4));

            // 必定掉落：坠落之星 50-100
            npcLoot.Add(ItemDropRule.Common(ItemID.FallenStar, 1, 50, 100));
        }

        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.SuperHealingPotion;
        }
    }
}