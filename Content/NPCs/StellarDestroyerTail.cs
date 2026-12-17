using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉“毁灭者”的尾节。无减伤 —— 和头部一样是整条虫的弱点。
    /// 链条逻辑、防脱清除、前后驱互保全部交给 DestroyerChain。
    /// 带 [AutoloadBossHead]：让尾节也在地图上显示成 BOSS 头像图标。
    /// </summary>
    [AutoloadBossHead]
    public class StellarDestroyerTail : WormTail
    {
        // ─────────────────── 可调数值 ───────────────────
        /// <summary>尾节接触伤害（慢速控场后恢复）。</summary>
        public const int BaseDamage = 160;
        public const int BaseDefense = 80;
        public const int BaseLifeMax = 10000;

        /// <summary>尾节承伤倍率：0 = 正常伤害（不再额外增伤）。</summary>
        public const float DamageAmplification = 0.00f;
        // ────────────────────────────────────────────────

        public override string Texture => "TheStarGodSword/Content/NPCs/StellarSuperWormTail";

        public override void SetStaticDefaults()
        {
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
            NPCID.Sets.RespawnEnemyID[Type] = ModContent.NPCType<StellarDestroyerHead>();
        }

        public override void SetDefaults()
        {
            NPC.width = DestroyerMetrics.TailHitbox;    // 方形判定框，判定框不随贴图旋转
            NPC.height = DestroyerMetrics.TailHitbox;
            NPC.scale = DestroyerMetrics.Scale;
            NPC.damage = BaseDamage;
            NPC.defense = BaseDefense;
            NPC.lifeMax = BaseLifeMax;
            NPC.knockBackResist = 0f;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
            NPC.timeLeft = 999999;
        }

        /// <summary>
        /// 和头 / 体节走同一条绘制路径（贴图中心对齐 NPC 中心、按 NPC.scale 缩放）。
        /// 三个类必须一致：只要有一节用了别的绘制方式，它就会和邻居大小对不上、看起来断开。
        /// </summary>
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            DestroyerDraw.DrawSegment(spriteBatch, screenPos, drawColor, TextureAssets.Npc[Type].Value, NPC);
            return false;
        }

        /// <summary>尾节不允许因为离玩家过远 / timeLeft 归零被原版清除。</summary>
        public override bool CheckActive() => false;

        /// <summary>尾节承伤倍率（DamageAmplification = 0 时为正常伤害）。</summary>
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
            => modifiers.FinalDamage *= 1f + DamageAmplification;

        public override void Init() { }

        /// <summary>只要头还活着，尾节绝不独立死亡。</summary>
        public override bool CheckDead()
        {
            int headIndex = (int)NPC.realLife;
            if (headIndex >= 0 && headIndex < Main.maxNPCs &&
                Main.npc[headIndex].active && Main.npc[headIndex].life > 0)
                return false;

            return base.CheckDead();
        }

        /// <summary>尾节永远是链条上的最后一节（头 + 42 体节之后）。</summary>
        public const int ChainIndex = StellarDestroyerHead.BodySegmentCount + 1;

        internal override void BodyTailAI()
            => DestroyerChain.Tick(NPC, ChainIndex);

        public override void AI()
        {
            NPC.timeLeft = 999999;

            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(3))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 120, default, 0.9f);
        }
    }
}
