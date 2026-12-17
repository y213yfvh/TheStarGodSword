using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;

namespace TheStarGodSword.Content.NPCs
{
    public class StellarWormGodBody : WormBody
    {
        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
            NPCID.Sets.RespawnEnemyID[Type] = ModContent.NPCType<StellarWormGodHead>();
        }

        public override void SetDefaults()
        {
            NPC.width = 68; NPC.height = 68;
            NPC.damage = 55; NPC.defense = 30;
            NPC.lifeMax = 10000;
            NPC.knockBackResist = 0f;
            NPC.lavaImmune = true; NPC.noGravity = true; NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1; NPC.netAlways = true;
            NPC.timeLeft = 999999;
        }

        public override void Init() { }

        public override bool CheckActive() => false;

        // 前驱死了→变头，后继没了→变尾
        internal override void BodyTailAI()
        {
            if (!NPC.HasValidTarget) NPC.TargetClosest(true);

            NPC following = FollowingNPC;
            int followerIdx = (int)NPC.ai[0];
            NPC follower = followerIdx > 0 && followerIdx < Main.maxNPCs ? Main.npc[followerIdx] : null;

            // 前驱死亡、不活跃 或 已判定死亡（life<=0）→ 本段变头
            if (following is null || !following.active || following.life <= 0)
            {
                BecomeHead();
                return;
            }

            // 后继死亡、不活跃、已判定死亡 或 realLife 不匹配 → 本段变尾
            if (follower is null || !follower.active || follower.life <= 0 || follower.realLife != NPC.realLife)
            {
                BecomeTail();
                return;
            }

            float dx = following.Center.X - NPC.Center.X;
            float dy = following.Center.Y - NPC.Center.Y;
            NPC.rotation = (float)Math.Atan2(dy, dx) + MathHelper.PiOver2;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len > 0f)
            {
                float dist = (len - NPC.width) / len;
                NPC.position.X += dx * dist;
                NPC.position.Y += dy * dist;
            }
            NPC.velocity = Vector2.Zero;
        }

        private void BecomeHead()
        {
            int oldRealLife = NPC.realLife;
            float nextSeg = NPC.ai[0];
            Vector2 pos = NPC.Center;

            NPC.Transform(ModContent.NPCType<StellarWormGodHead>());

            // 确保 Transform 后血量正确（防止负血 bug）
            if (NPC.lifeMax <= 0) NPC.lifeMax = 175000;
            NPC.life = NPC.lifeMax;

            NPC.ai[0] = nextSeg;
            NPC.ai[1] = 0; // 头没有前驱
            NPC.ai[2] = 0;
            NPC.ai[3] = 0;
            NPC.realLife = NPC.whoAmI;
            NPC.localAI[1] = 1f; // 阻止 Init 重新生成体节
            NPC.Center = pos;
            NPC.timeLeft = 999999;
            NPC.dontTakeDamage = false;
            NPC.netUpdate = true;

            // 跳过入场动画：分裂头直接进入战斗
            var head = NPC.ModNPC as StellarWormGodHead;
            if (head != null)
            {
                head.SkipIntro();
            }

            int next = (int)nextSeg;
            while (next > 0 && next < Main.maxNPCs && Main.npc[next].active)
            {
                NPC seg = Main.npc[next];
                if (seg.realLife != oldRealLife) break;
                seg.realLife = NPC.whoAmI;
                seg.timeLeft = 999999;
                next = (int)seg.ai[0];
            }
        }

        private void BecomeTail()
        {
            // Transform 会重置 ai[1] 和 realLife，必须先全部保存再恢复
            float prevFollowing = NPC.ai[1];
            int prevRealLife = NPC.realLife;
            Vector2 pos = NPC.Center;
            NPC.Transform(ModContent.NPCType<StellarWormGodTail>());
            NPC.ai[0] = 0; // 尾巴没有后继
            NPC.ai[1] = prevFollowing; // 恢复前驱链接，否则尾巴无法跟随
            NPC.realLife = prevRealLife; // 恢复 realLife，否则前驱体节检测到不匹配会连锁变尾
            NPC.Center = pos;
            if (NPC.lifeMax <= 0) NPC.lifeMax = 7500;
            NPC.life = NPC.lifeMax;
            NPC.timeLeft = 999999;
            NPC.netUpdate = true;
        }

        public override bool CheckDead()
        {
            // 头部还活着就允许死亡，后续体节的 BodyTailAI 会自动变成新头
            if (HeadSegment != null && HeadSegment.active && HeadSegment.life > 0)
                return true;
            return false;
        }

        public override void AI()
        {
            NPC.timeLeft = 7200; // 防止基类把 timeLeft 设短后消失
            if (Main.rand.NextBool(2))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame,
                    0f, 0f, 0, default, 1f);
        }
    }
}

