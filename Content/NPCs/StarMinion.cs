using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.NPCs
{
    public class StarMinion : ModNPC
    {
        private int _parentIndex = -1;

        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SetDefaults()
        {
            NPC.width = 30;
            NPC.height = 30;
            NPC.damage = 0;   // 碰撞无伤害，射弹伤害由父体传入
            NPC.defense = 10;
            NPC.lifeMax = 25000;
            NPC.knockBackResist = 0.3f;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
            NPC.timeLeft = 1800; // 30秒后自动消失
        }

        public override void AI()
        {
            NPC.TargetClosest(false);
            Player player = Main.player[NPC.target];

            // ai[0] = 父体索引, ai[1] = 环绕角度偏移, ai[2] = 计时器
            int parentIdx = (int)NPC.ai[0];
            if (parentIdx < 0 || parentIdx >= Main.maxNPCs || !Main.npc[parentIdx].active)
            {
                NPC.active = false;
                return;
            }

            NPC parent = Main.npc[parentIdx];
            NPC.ai[2]++;

            // 环绕父体
            float orbitRadius = 150f + (float)System.Math.Sin(NPC.ai[2] * 0.03f) * 50f;
            float angle = NPC.ai[2] * 0.02f + NPC.ai[1] * 2f;
            Vector2 target = parent.Center + angle.ToRotationVector2() * orbitRadius;
            NPC.velocity = (target - NPC.Center) * 0.08f;

            NPC.rotation += 0.03f;

            // 偶尔发射小星星（每90帧，伤害与父体射弹一致）
            if (NPC.ai[2] % 90 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 dir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                int dmg = (int)NPC.ai[3]; // 父体传过来的射弹伤害
                if (dmg <= 0) dmg = 30;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                    dir * 5f, ModContent.ProjectileType<Projectiles.Hostile.StarDustHostile>(), dmg, 1f);
            }

            // 粒子
            if (Main.rand.NextBool(4))
                Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                    Vector2.Zero, 80, default, 0.8f).noGravity = true;
        }

        public override bool CheckDead()
        {
            // 死亡粒子
            for (int i = 0; i < 10; i++)
                Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame,
                    Main.rand.NextVector2Circular(2f, 2f), 100, default, 1.5f).noGravity = true;
            return true;
        }
    }
}
