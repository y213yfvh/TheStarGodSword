using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;

namespace TheStarGodSword.Content.NPCs
{
    public class StellarWormTail : WormTail
    {
        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
            NPCID.Sets.RespawnEnemyID[Type] = ModContent.NPCType<StellarWormHead>();
        }

        public override void SetDefaults()
        {
            NPC.width = 68; NPC.height = 68; NPC.damage = 35; NPC.defense = 40;
            NPC.lifeMax = 5000; NPC.knockBackResist = 0f;
            NPC.lavaImmune = true; NPC.noGravity = true; NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1; NPC.netAlways = true;
            NPC.timeLeft = 999999;
        }

        public override void Init() { }

        // 与 StellarWormBody 相同：realLife 复制伤害，每帧重置 HP + CheckDead 双保险
        public override bool CheckDead()
        {
            if (HeadSegment != null && HeadSegment.active && HeadSegment.life > 0)
                return false;
            return base.CheckDead();
        }

        // 链修复：通过 ai[0] 反向查找正确的前一节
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
            if (NPC.life < NPC.lifeMax)
                NPC.life = NPC.lifeMax;

            if (!NPC.HasValidTarget) NPC.TargetClosest(true);

            if (!HeadSegment.active)
            {
                NPC.life = 0; NPC.HitEffect(0, 10); NPC.active = false;
                return;
            }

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
                    return;
                }
            }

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

        public override void AI()
        {
            if (Main.rand.NextBool(3))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 0, default, 0.8f);
        }

        // 共享身体段的同帧多体节衰减
        public override void ModifyHitByItem(Player player, Item item, ref NPC.HitModifiers modifiers)
        {
            StellarWormBody.HitCountThisFrame++;
            if (StellarWormBody.HitCountThisFrame > 1)
            {
                float mult = 1f - (StellarWormBody.HitCountThisFrame - 1) * 0.15f;
                if (mult < 0.1f) mult = 0.1f;
                modifiers.FinalDamage *= mult;
            }
        }

        public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers)
        {
            StellarWormBody.HitCountThisFrame++;
            if (StellarWormBody.HitCountThisFrame > 1)
            {
                float mult = 1f - (StellarWormBody.HitCountThisFrame - 1) * 0.15f;
                if (mult < 0.1f) mult = 0.1f;
                modifiers.FinalDamage *= mult;
            }
        }
    }
}