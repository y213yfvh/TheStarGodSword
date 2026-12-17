using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉“毁灭者”环形体的体节 —— 场地边缘本身。
    ///
    /// · 位置完全由环形体头部决定：落后头部固定弧度、贴在半径 ArenaRadius 的圆周上，
    ///   所以只要头部一直绕，这条虫就严丝合缝地闭合成一个环；
    /// · 和主蠕虫共用血条（realLife 指向主头），永不独立死亡；
    /// · 边缘节统一 90% 减伤（不跟主虫体节的变体表走）；
    /// · 贴图变体 3 的节参与同步齐射；
    /// · 环是闭合的、没有"尾端"，所以全部使用体节贴图（用尾节贴图会正好落在头部旁边一格）。
    /// </summary>
    [AutoloadBossHead]
    public class StellarDestroyerRingSegment : ModNPC
    {
        public const int BaseDamage = 150;
        public const float DamageReduction = 0.90f;   // 边缘节统一 90% 减伤

        private static readonly string[] VariantTextures =
        {
            "TheStarGodSword/Content/NPCs/StellarSuperWormBody1",
            "TheStarGodSword/Content/NPCs/StellarSuperWormBody2",
            "TheStarGodSword/Content/NPCs/StellarSuperWormBody3",
        };

        private static readonly Asset<Texture2D>[] VariantAssets = new Asset<Texture2D>[3];

        /// <summary>贴图变体号，生成时写进 ai[1]。</summary>
        public int Variant
        {
            get
            {
                int variant = (int)NPC.ai[1];
                return variant >= 1 && variant <= 3 ? variant : 1;
            }
        }

        public override string Texture => VariantTextures[0];

        public override void SetStaticDefaults()
        {
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
            NPCID.Sets.RespawnEnemyID[Type] = ModContent.NPCType<StellarDestroyerHead>();

            for (int i = 0; i < VariantTextures.Length; i++)
                VariantAssets[i] = ModContent.Request<Texture2D>(VariantTextures[i], AssetRequestMode.ImmediateLoad);
        }

        public override void SetDefaults()
        {
            NPC.width = DestroyerMetrics.BodyHitbox;
            NPC.height = DestroyerMetrics.BodyHitbox;
            NPC.scale = DestroyerMetrics.Scale;
            NPC.damage = BaseDamage;
            NPC.defense = 60;
            NPC.lifeMax = 10000;
            NPC.knockBackResist = 0f;
            NPC.boss = false;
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

        /// <summary>边缘节统一 90% 减伤（可打，但只有一成伤害传到主头血条上）。</summary>
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
            => modifiers.FinalDamage *= 1f - DamageReduction;

        /// <summary>只要主头还活着，边缘节绝不独立死亡。</summary>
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

            // ── 主头（血条归属）──
            int mainIndex = (int)NPC.realLife;
            if (mainIndex < 0 || mainIndex >= Main.maxNPCs)
            {
                Despawn();
                return;
            }

            NPC main = Main.npc[mainIndex];
            if (!main.active || main.ModNPC is not StellarDestroyerHead boss || !boss.ArenaReady)
            {
                Despawn();
                return;
            }

            // ── 直接共用主头的血条 ──
            // 打到边缘节时血条会切到它身上，血量镜像主头就不会出现"满血 ↔ 实际"高速闪动。
            NPC.lifeMax = main.lifeMax;
            NPC.life = main.life;

            // ── 环形体头部（决定自己的位置）──
            int ringIndex = (int)NPC.ai[3];
            if (ringIndex < 0 || ringIndex >= Main.maxNPCs)
            {
                Despawn();
                return;
            }

            NPC ringHead = Main.npc[ringIndex];
            if (!ringHead.active || ringHead.ModNPC is not StellarDestroyerRingHead ring)
            {
                Despawn();
                return;
            }

            // ── 死亡演出：整个场地跟着一起塌缩、然后被吹散 ──
            if (boss.DeathSequenceActive)
            {
                ApplyDeathMotion(boss);
                return;
            }

            float angle = ring.Angle - ring.Direction * NPC.ai[0];
            Vector2 outward = angle.ToRotationVector2();
            Vector2 position = boss.ArenaCenter + outward * StellarDestroyerHead.ArenaRadius;

            // 轻微的径向呼吸，让整圈看起来是活的
            float wave = (float)Math.Sin(Main.GlobalTimeWrappedHourly * 1.8f + angle * 3f) * 10f;

            NPC.Center = position + outward * wave;

            // 贴图朝向：沿切线、朝头部那一侧。必须带上绕行方向，否则顺时针时整圈反 180°。
            NPC.rotation = angle + ring.Direction * MathHelper.PiOver2 + MathHelper.PiOver2;
            NPC.velocity = Vector2.Zero;

            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(8))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 140, default, 1f);

            // ── 1 / 3 型边缘节：参与头部的同步齐射（方向只看自身朝向，不瞄玩家）──
            if (Variant == 1 || Variant == 3)
            {
                float windup = boss.VolleyWindup;
                if (windup > 0f && Main.rand.NextBool(2))
                    DestroyerVolley.SpawnWindupRing(NPC, windup);

                if (boss.VolleyFiring)
                {
                    // 3 型：贴着环切线，正左 / 正右 = 朝圈内、圈外各一发
                    // 1 型：沿环的前进方向一发
                    if (Variant == 3)
                        DestroyerVolley.FireSideways(NPC);
                    else
                        DestroyerVolley.FireForward(NPC);
                }
            }
        }

        private void Despawn()
        {
            NPC.life = 0;
            NPC.HitEffect(0, 10);
            NPC.active = false;
        }

        /// <summary>
        /// 超新星演出里环形节的运动：
        ///   内缩期 —— 朝核心一起收进去（整个场地被它自己吞掉）；
        ///   爆发后 —— 按【场地中心】向外炸开，整圈同时散掉。
        /// </summary>
        private void ApplyDeathMotion(StellarDestroyerHead destroyer)
        {
            float collapse = destroyer.DeathCollapseProgress;
            float scatter = destroyer.DeathScatterProgress;

            if (scatter <= 0f)
            {
                Vector2 offset = NPC.Center - destroyer.DeathCore;
                NPC.Center = destroyer.DeathCore + offset * (1f - collapse * 0.94f);
                NPC.rotation += 0.08f + collapse * 0.18f;
                NPC.velocity = Vector2.Zero;
                return;
            }

            Vector2 outward = (NPC.Center - destroyer.ArenaCenter).SafeNormalize(Vector2.UnitX);
            NPC.velocity = Vector2.Lerp(NPC.velocity, outward * 26f, 0.10f);
            NPC.velocity *= 0.985f;
            NPC.Center += NPC.velocity;
            NPC.rotation += 0.08f;

            if (scatter >= 1f)
                Despawn();
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            DestroyerDraw.DrawSegment(spriteBatch, screenPos, drawColor, VariantAssets[Variant - 1].Value, NPC);
            return false;
        }
    }
}
