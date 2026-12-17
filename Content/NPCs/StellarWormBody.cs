using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;

namespace TheStarGodSword.Content.NPCs
{
    public class StellarWormBody : WormBody
    {
        public static int HitCountThisFrame;
        public static int HitCountLastReset;

        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
            NPCID.Sets.RespawnEnemyID[Type] = ModContent.NPCType<StellarWormHead>();
        }

        public override void SetDefaults()
        {
            NPC.width = 68; NPC.height = 68; NPC.damage = 55; NPC.defense = 30;
            NPC.lifeMax = 10000; NPC.knockBackResist = 0f;
            NPC.lavaImmune = true; NPC.noGravity = true; NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1; NPC.netAlways = true;
            NPC.timeLeft = 999999;
        }

        public override void Init() { }

        // 关键修复：realLife 是"复制伤害"而非"重定向伤害"——
        // 体节被击中时伤害同时作用于体节自身和头部。体节只有 5000 HP，
        // 累积伤害后 HP 归零就会死。因此每帧将 HP 重置为满值。
        // CheckDead 作为双重保险：只要头部活着，体节绝不独立死亡。
        public override bool CheckDead()
        {
            if (HeadSegment != null && HeadSegment.active && HeadSegment.life > 0)
                return false;
            return base.CheckDead();
        }

        // 链修复：通过 ai[0]（follower 指针）反向查找正确的前一节。
        // 找到"谁的 ai[0] 指向我"的那一节——只有它才是链上合法的前一节。
        // 这与之前无差别搜索最近体节完全不同，保证不会接错链。
        private NPC FindPrecedingSegment()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.realLife == NPC.realLife && (int)n.ai[0] == NPC.whoAmI)
                    return n;
            }
            return null;
        }

        internal override void BodyTailAI()
        {
            // === 核心修复：每帧将体节血量重置为满值 ===
            // realLife 机制下体节自身也会累积伤害，必须主动清零防止独立死亡
            if (NPC.life < NPC.lifeMax)
                NPC.life = NPC.lifeMax;

            // 帧计数器重置（每帧只重置一次，所有体节共享同一帧）
            int frame = (int)Main.GameUpdateCount;
            if (frame != HitCountLastReset) { HitCountThisFrame = 0; HitCountLastReset = frame; }

            // 粒子特效
            if (Main.rand.NextBool(2))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 0, default, 1f);

            if (!NPC.HasValidTarget) NPC.TargetClosest(true);

            // 只有头部死了才自杀
            if (!HeadSegment.active)
            {
                NPC.life = 0; NPC.HitEffect(0, 10); NPC.active = false;
                return;
            }

            // 获取要跟随的前一节。如果 ai[1] 异常（NPC 槽位复用等极端情况），
            // 通过 ai[0] 反向查找正确前一节来修复链。修复失败则原地等待，不自杀。
            NPC following = FollowingNPC;
            if (following is null || !following.active)
            {
                following = FindPrecedingSegment();
                if (following is not null)
                {
                    NPC.ai[1] = following.whoAmI;
                    NPC.netUpdate = true;
                }
                else
                {
                    // 真孤儿：链完全断裂且无法修复，原地等待（不自杀）
                    return;
                }
            }

            // 标准跟随逻辑
            float dirX = following.Center.X - NPC.Center.X;
            float dirY = following.Center.Y - NPC.Center.Y;
            NPC.rotation = (float)Math.Atan2(dirY, dirX) + MathHelper.PiOver2;
            float length = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            if (length > 0f)
            {
                float dist = (length - NPC.width) / length;
                NPC.position.X += dirX * dist;
                NPC.position.Y += dirY * dist;
            }
            NPC.velocity = Vector2.Zero;
        }

        // 多体节命中衰减（下调：每额外一节-10%，最低25%）

        private static void ApplyMultiHitDR(ref NPC.HitModifiers modifiers)
        {
            StellarWormBody.HitCountThisFrame++;
            if (StellarWormBody.HitCountThisFrame > 1)
            {
                float mult = 1f - (StellarWormBody.HitCountThisFrame - 1) * 0.10f;
                if (mult < 0.10f) mult = 0.10f;
                modifiers.FinalDamage *= mult;
            }
        }

        public override void ModifyHitByItem(Player player, Item item, ref NPC.HitModifiers modifiers)
            => ApplyMultiHitDR(ref modifiers);

        public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers)
            => ApplyMultiHitDR(ref modifiers);
    }
}