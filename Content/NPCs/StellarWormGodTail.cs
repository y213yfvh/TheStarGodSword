using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星神蠕虫尾巴 —— 独立血条。
    /// </summary>
    public class StellarWormGodTail : WormTail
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
            NPC.damage = 35; NPC.defense = 40;
            NPC.lifeMax = 7500;
            NPC.knockBackResist = 0f;
            NPC.lavaImmune = true; NPC.noGravity = true; NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1; NPC.netAlways = true;
            NPC.timeLeft = 999999;
        }

        public override void Init() { }

        public override bool CheckActive() => false;

        public override bool CheckDead()
        {
            // 尾巴可以被击杀，但如果头部还活着且前驱也存在则阻止死亡
            //（防止异常情况下尾巴被意外清理）
            if (NPC.life <= 0 && HeadSegment != null && HeadSegment.active && HeadSegment.life > 0)
            {
                NPC following = FollowingNPC;
                if (following != null && following.active && following.life > 0)
                    return false;
            }
            return base.CheckDead();
        }

        // 前驱死了 → 尾巴变头（单节蠕虫）
        internal override void BodyTailAI()
        {
            NPC following = FollowingNPC;
            if (following is null || !following.active || following.life <= 0)
            {
                // 尾巴变成独立的头
                Vector2 pos = NPC.Center;
                NPC.Transform(ModContent.NPCType<StellarWormGodHead>());
                if (NPC.lifeMax <= 0) NPC.lifeMax = 175000;
                NPC.life = NPC.lifeMax;
                NPC.ai[0] = 0; // 没有后继
                NPC.ai[1] = 0; // 没有前驱
                NPC.ai[2] = 0;
                NPC.ai[3] = 0;
                NPC.realLife = NPC.whoAmI;
                NPC.localAI[1] = 1f;
                NPC.Center = pos;
                NPC.timeLeft = 999999;
                NPC.dontTakeDamage = false;
                NPC.netUpdate = true;

                var head = NPC.ModNPC as StellarWormGodHead;
                if (head != null) head.SkipIntro();
                return;
            }

            // 正常跟随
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

        // 粒子
        public override void AI()
        {
            NPC.timeLeft = 7200;
            if (Main.rand.NextBool(3))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame,
                    0f, 0f, 0, default, 0.8f);
        }
    }
}
