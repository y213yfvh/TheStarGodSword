using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉“毁灭者”的环形体头部 —— 第二条蠕虫，它的身体就是场地边缘本身。
    ///
    /// · 和主蠕虫【共用一条血条】：realLife 指向主头，打在它身上的伤害会复制到主头血条上；
    /// · 但带 90% 减伤、永不独立死亡、不显示血条 —— 它是"场地"，不是第二个血量池；
    /// · 入场时沿场地边缘跑一圈，一边跑一边把体节贴在身后；跑满一圈再多绕约 50° 收口后，
    ///   就永远沿着这条圆边缓慢巡行；
    /// · 因为体节是"落后头部固定弧度"排布的，节数 × 间距正好等于圆周长，
    ///   所以这条虫会严丝合缝地闭合成一个环。
    /// </summary>
    [AutoloadBossHead]
    public class StellarDestroyerRingHead : ModNPC
    {
        // ─────────────────── 可调数值 ───────────────────
        public const int BaseDamage = 150;                   // 接触伤害（和身体节同档）
        public const float DamageReduction = 0.90f;          // 和身体的 1 型同档：能打，但只有一成伤害

        private const float RingSpacing = 130f;              // 环形体节间距（比身体稀疏，像栏栅）
        private const int MaxRingSegments = 64;

        private const float WeaveAngularSpeed = 0.024f;      // 铺环角速度：约 4.4 秒绕完一圈
        private const float WeaveOvershoot = 0.873f;         // 满一圈后再多绕约 50° 保证收口
        private const float RingAngularSpeed = 0.0035f;      // 铺完之后永不停息的缓慢绕行（约 30 秒一圈）
        // ────────────────────────────────────────────────

        /// <summary>环形体的体节总数（由场地半径和间距算出，节数 × 间距 = 圆周长）。</summary>
        public static int RingSegmentCount =>
            Math.Clamp((int)(MathHelper.TwoPi * StellarDestroyerHead.ArenaRadius / RingSpacing), 8, MaxRingSegments);

        // ai[0] = 已铺出的体节数；ai[1] = 当前极角（单调累加，不回绕）；
        // ai[2] = 绕行方向(±1)；ai[3] = 起始极角
        public float Angle => NPC.ai[1];
        public float Direction => NPC.ai[2] >= 0f ? 1f : -1f;

        public override string Texture => "TheStarGodSword/Content/NPCs/StellarSuperWormHead";

        public override void SetStaticDefaults()
        {
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
            NPCID.Sets.RespawnEnemyID[Type] = ModContent.NPCType<StellarDestroyerHead>();
        }

        public override void SetDefaults()
        {
            NPC.width = DestroyerMetrics.HeadHitbox;
            NPC.height = DestroyerMetrics.HeadHitbox;
            NPC.scale = DestroyerMetrics.Scale;
            NPC.damage = BaseDamage;
            NPC.defense = 80;
            NPC.lifeMax = 10000;
            NPC.knockBackResist = 0f;
            NPC.boss = false;                 // 不占 BOSS 血条，那条血条归主头
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
            NPC.timeLeft = 999999;
        }

        public override bool CheckActive() => false;

        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

        /// <summary>分档减伤：环形体是可打的，但只有一成伤害能传到主头血条上。</summary>
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
            => modifiers.FinalDamage *= 1f - DamageReduction;

        /// <summary>主头还活着时，环形体绝不独立死亡。</summary>
        public override bool CheckDead()
        {
            int mainIndex = (int)NPC.realLife;
            if (mainIndex >= 0 && mainIndex < Main.maxNPCs &&
                Main.npc[mainIndex].active && Main.npc[mainIndex].life > 0)
                return false;

            return base.CheckDead();
        }

        public override void AI()
        {
            NPC.timeLeft = 999999;

            if (!NPC.HasValidTarget)
                NPC.TargetClosest(true);

            if (!TryGetMainHead(out StellarDestroyerHead boss))
            {
                Despawn();
                return;
            }

            // ── 直接共用主头的血条 ──
            // 打到环形体时血条会切到它身上；如果它自己始终保持满血，
            // 就会和主头的实际血量高速闪动。这里让血量始终镜像主头。
            NPC mainHead = Main.npc[(int)NPC.realLife];
            NPC.lifeMax = mainHead.lifeMax;
            NPC.life = mainHead.life;

            // ── 死亡演出：环形体头部也跟着一起塌缩、最后散掉 ──
            if (boss.DeathSequenceActive)
            {
                float collapse = boss.DeathCollapseProgress;
                Vector2 offset = NPC.Center - boss.DeathCore;

                NPC.Center = boss.DeathCore + offset * (1f - collapse * 0.94f);
                NPC.rotation += 0.08f + collapse * 0.18f;
                NPC.velocity = Vector2.Zero;

                if (boss.DeathScatterProgress >= 1f)
                    Despawn();

                return;
            }

            int total = RingSegmentCount;
            int segmentCount = total - 1;          // 头部自己占一个位置，所以体节数是总数减一
            int laid = (int)NPC.ai[0];

            // 已绕过的角度（ai[1] 是单调累加的，直接相减即可）
            float travelled = (NPC.ai[1] - NPC.ai[3]) * Direction;
            bool weaving = travelled < MathHelper.TwoPi + WeaveOvershoot;

            NPC.ai[1] += (weaving ? WeaveAngularSpeed : RingAngularSpeed) * Direction;

            Vector2 center = boss.ArenaCenter;
            Vector2 outward = NPC.ai[1].ToRotationVector2();

            NPC.Center = center + outward * StellarDestroyerHead.ArenaRadius;

            // 贴图朝向：沿切线前进。必须带上绕行方向 ——
            // 逆时针(D=+1)是 θ+π，顺时针(D=-1)是 θ；漏掉方向会正好反 180°。
            NPC.rotation = NPC.ai[1] + Direction * MathHelper.PiOver2 + MathHelper.PiOver2;
            NPC.velocity = Vector2.Zero;

            // 铺体节：按【实际】绕过的角度，保证一定铺满、而且每一节都出现在头部当下所在的位置
            int shouldBeLaid = Math.Min(segmentCount, (int)(travelled / MathHelper.TwoPi * segmentCount));
            while (laid < segmentCount && laid < shouldBeLaid)
            {
                SpawnSegment(laid, center, total);
                laid++;
            }

            // 收口：把可能因滞后没来得及铺的补齐
            if (!weaving && laid < segmentCount)
            {
                while (laid < segmentCount)
                {
                    SpawnSegment(laid, center, total);
                    laid++;
                }
            }

            NPC.ai[0] = laid;

            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(5))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 140, default, 1.2f);
        }

        private void SpawnSegment(int index, Vector2 center, int total)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            float step = MathHelper.TwoPi / total;
            float offset = (index + 1) * step;                       // 落后头部多少弧度（头部占 0）
            float angle = NPC.ai[1] - Direction * offset;
            Vector2 position = center + angle.ToRotationVector2() * StellarDestroyerHead.ArenaRadius;

            // ai0 = 落后弧度、ai1 = 贴图变体、ai2 = 未用、ai3 = 环形体头部索引
            // 全部用体节贴图：环是闭合的、没有"尾端"，
            // 而收口那一节（最后一节）正好落在头部旁边一格，用尾节贴图会看起来像"头接了一条尾巴"。
            int spawned = NPC.NewNPC(NPC.GetSource_FromAI(), (int)position.X, (int)position.Y,
                ModContent.NPCType<StellarDestroyerRingSegment>(), NPC.whoAmI,
                offset, StellarDestroyerHead.VariantAtIndex(index), 0f, NPC.whoAmI);

            if (spawned < 0 || spawned >= Main.maxNPCs)
                return;

            NPC segment = Main.npc[spawned];
            segment.realLife = NPC.realLife;   // 主头：共用血条 + 一起清理
            segment.timeLeft = 999999;

            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 8; i++)
                {
                    float spread = MathHelper.TwoPi * i / 8f;
                    SafeDust.Spawn(position + spread.ToRotationVector2() * 28f,
                        DustID.YellowStarDust, spread.ToRotationVector2() * 3f, 120, 1.5f);
                }
            }
        }

        private bool TryGetMainHead(out StellarDestroyerHead boss)
        {
            boss = null;

            int index = (int)NPC.realLife;
            if (index < 0 || index >= Main.maxNPCs)
                return false;

            NPC main = Main.npc[index];
            if (!main.active || main.ModNPC is not StellarDestroyerHead head || !head.ArenaReady)
                return false;

            boss = head;
            return true;
        }

        private void Despawn()
        {
            NPC.life = 0;
            NPC.HitEffect(0, 10);
            NPC.active = false;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            DestroyerDraw.DrawSegment(spriteBatch, screenPos, drawColor, TextureAssets.Npc[Type].Value, NPC);
            return false;
        }
    }
}
