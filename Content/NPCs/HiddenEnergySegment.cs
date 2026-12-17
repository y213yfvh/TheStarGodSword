using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 隐藏能量的额外受击体节。
    /// 透明贴图，不显示血条、不主动攻击；被击中时通过 realLife 把伤害转给主 BOSS。
    /// </summary>
    public class HiddenEnergySegment : ModNPC
    {
        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SetDefaults()
        {
            NPC.width = 60;
            NPC.height = 60;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.lifeMax = 999999999;
            NPC.knockBackResist = 0f;
            NPC.value = 0f;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
            NPC.timeLeft = 999999;
        }

        public override void AI()
        {
            int parentIdx = (int)NPC.ai[0];
            if (parentIdx < 0 || parentIdx >= Main.maxNPCs || !Main.npc[parentIdx].active)
            {
                NPC.active = false;
                return;
            }

            NPC parent = Main.npc[parentIdx];

            // 保持自身血量满值：体节只提供受击判定，不独立死亡
            NPC.life = NPC.lifeMax;

            // 跟随在主 BOSS 后方，形成一条可被命中的“体节”
            Vector2 facing = (parent.rotation - MathHelper.PiOver2).ToRotationVector2();
            NPC.Center = parent.Center - facing * 75f;
            NPC.velocity = Vector2.Zero;
            NPC.rotation = parent.rotation;
        }

        public override bool CheckDead()
        {
            int parentIdx = (int)NPC.ai[0];
            if (parentIdx >= 0 && parentIdx < Main.maxNPCs && Main.npc[parentIdx].active)
                return false;
            return true;
        }
    }
}
