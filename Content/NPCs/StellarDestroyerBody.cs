using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉“毁灭者”的体节。
    ///
    /// 42 节全部是同一个 NPC 类型，靠 ai[2] 里的变体号（1/2/3）区分贴图和减伤档位：
    ///   1 型 90% 减伤 / 2 型 99% 减伤 / 3 型 70% 减伤，并且 3 型会发射星星射弹。
    /// 之所以不拆成三个 NPC 类型：WormHead 基类会按 BodyType 统计节数，
    /// 拆开后数量永远对不上，基类会把体节全部清掉。
    ///
    /// 带 [AutoloadBossHead]：让体节在地图上显示成 BOSS 头像那样的一串图标
    /// （图标文件跟着 Texture 属性走，所以是 StellarSuperWormBody1_Head_Boss.png）。
    /// </summary>
    [AutoloadBossHead]
    public class StellarDestroyerBody : WormBody
    {
        // ─────────────────── 可调数值 ───────────────────
        /// <summary>
        /// 体节接触伤害。BOSS 改成慢速控场之后，身体不再频繁糊到玩家身上，
        /// 所以恢复接触伤害，让"那条缓缓移动的墙"重新有威胁。
        /// </summary>
        public const int BaseDamage = 180;
        public const int BaseDefense = 60;
        public const int BaseLifeMax = 10000;

        public const float ReductionVariant1 = 0.75f;   // 1 型：75% 减伤
        public const float ReductionVariant2 = 0.98f;   // 2 型：98% 减伤
        public const float ReductionVariant3 = 0.50f;   // 3 型：50% 减伤（还会参与齐射 —— 相对最值得打）
        // ────────────────────────────────────────────────

        private static readonly string[] VariantTextures =
        {
            "TheStarGodSword/Content/NPCs/StellarSuperWormBody1",
            "TheStarGodSword/Content/NPCs/StellarSuperWormBody2",
            "TheStarGodSword/Content/NPCs/StellarSuperWormBody3",
        };

        private static readonly Asset<Texture2D>[] VariantAssets = new Asset<Texture2D>[3];

        /// <summary>变体号，生成时由头部写进 ai[2] 并随原版 NPC 同步。</summary>
        public int Variant
        {
            get
            {
                int variant = (int)NPC.ai[2];
                // 异常值统一按 2 型处理（贴图和减伤都取最保守的一档）
                return variant >= 1 && variant <= 3 ? variant : 2;
            }
        }

        /// <summary>只用第一张贴图占位，实际绘制在 PreDraw 里按变体号取图。</summary>
        public override string Texture => VariantTextures[0];

        public override void SetStaticDefaults()
        {
            var drawModifier = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifier);
            NPCID.Sets.RespawnEnemyID[Type] = ModContent.NPCType<StellarDestroyerHead>();

            // 三张贴图一次性预加载完，避免运行中途取到未加载的占位贴图
            for (int i = 0; i < VariantTextures.Length; i++)
                VariantAssets[i] = ModContent.Request<Texture2D>(VariantTextures[i], AssetRequestMode.ImmediateLoad);
        }

        public override void SetDefaults()
        {
            NPC.width = DestroyerMetrics.BodyHitbox;    // 方形判定框，判定框不随贴图旋转
            NPC.height = DestroyerMetrics.BodyHitbox;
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

        /// <summary>体节不允许因为离玩家过远 / timeLeft 归零被原版清除。</summary>
        public override bool CheckActive() => false;

        public override void Init() { }

        /// <summary>
        /// 分档减伤：体节只是判定区，真正的血条在头上。
        /// realLife 会把体节受到的伤害复制给头部，所以这里减掉的伤害同时也保护了头部。
        /// </summary>
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            float reduction = Variant switch
            {
                1 => ReductionVariant1,
                3 => ReductionVariant3,
                _ => ReductionVariant2,
            };

            modifiers.FinalDamage *= 1f - reduction;
        }

        /// <summary>只要头还活着，体节绝不独立死亡。</summary>
        public override bool CheckDead()
        {
            int headIndex = (int)NPC.realLife;
            if (headIndex >= 0 && headIndex < Main.maxNPCs &&
                Main.npc[headIndex].active && Main.npc[headIndex].life > 0)
                return false;

            return base.CheckDead();
        }

        internal override void BodyTailAI()
            => DestroyerChain.Tick(NPC, ChainIndex);

        /// <summary>链条序号（1 = 紧挨头的第一节），生成时由头部写进 ai[3]。</summary>
        public int ChainIndex
        {
            get
            {
                int index = (int)NPC.ai[3];
                return index >= 1 && index < StellarDestroyerHead.SampleCount ? index : 1;
            }
        }

        public override void AI()
        {
            NPC.timeLeft = 999999;

            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(4))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 120, default, 1.1f);

            if (Variant == 1 || Variant == 3)
                UpdateStarArtillery();
        }

        /// <summary>
        /// 体节炮击：参与头部的同步齐射 ——
        /// 头部计时器进入蓄力段时冒光环预警，归零那一帧所有开火体节同时开火。
        /// 方向只看体节自己的朝向（不瞄玩家）：
        ///   · 3 型：正左 / 正右各一发（垂直于身体），身体扫过时两侧一起炸开
        ///   · 1 型：自身前进方向一发（顺着身体，射向头部那一侧）
        /// </summary>
        private void UpdateStarArtillery()
        {
            if (!NPC.HasValidTarget)
                return;

            int headIndex = (int)NPC.realLife;
            if (headIndex < 0 || headIndex >= Main.maxNPCs)
                return;

            NPC head = Main.npc[headIndex];
            if (!head.active || head.ModNPC is not StellarDestroyerHead destroyer)
                return;

            float windup = destroyer.VolleyWindup;
            if (windup > 0f && Main.rand.NextBool(2))
                DestroyerVolley.SpawnWindupRing(NPC, windup);

            if (!destroyer.VolleyFiring)
                return;

            if (Variant == 3)
                DestroyerVolley.FireSideways(NPC);
            else
                DestroyerVolley.FireForward(NPC);
        }

        /// <summary>
        /// 按变体号挑贴图，并走统一的体节绘制路径。
        /// 贴图原点取贴图中心、绘制位置取 NPC 中心 ——
        /// 这样即使头 / 体 / 尾三张贴图尺寸各不相同，旋转轴心也永远在链条中线上，不会歪。
        /// </summary>
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            DestroyerDraw.DrawSegment(spriteBatch, screenPos, drawColor, VariantAssets[Variant - 1].Value, NPC);
            return false;
        }
    }
}
