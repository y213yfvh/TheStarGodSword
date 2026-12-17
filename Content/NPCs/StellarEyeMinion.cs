using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉魔眼 —— 异变魔眼召唤的小弟，使用恶魔眼风格的飞行 AI。
    /// </summary>
    public class StellarEyeMinion : ModNPC
    {
        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SetDefaults()
        {
            NPC.width = 40;
            NPC.height = 40;
            NPC.damage = 100;
            NPC.defense = 25;
            NPC.lifeMax = 2000;
            NPC.knockBackResist = 0.4f;
            NPC.value = 0f;
            NPC.lavaImmune = false;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 6000;
            NPC.damage = 170;
            if (Main.getGoodWorld)      { NPC.lifeMax = 12000; NPC.damage = 360; }
            else if (Main.masterMode)   { NPC.lifeMax = 10000; NPC.damage = 330; }
            else if (Main.expertMode)   { NPC.lifeMax = 8000; NPC.damage = 250; }
        }

        public override void AI()
        {
            NPC.TargetClosest(true);
            Player player = Main.player[NPC.target];

            if (!player.active || player.dead)
            {
                NPC.EncourageDespawn(5);
                return;
            }

            // 恶魔眼式 AI：向玩家浮动，接近后回弹
            float dist = Vector2.Distance(NPC.Center, player.Center);

            // 加速度：越远越快
            float acceleration = 0.08f;
            float maxSpeed = 14f;

            if (dist > 600f)
            {
                acceleration = 0.18f;
                maxSpeed = 22f;
            }
            else if (dist < 120f)
            {
                acceleration = 0.14f;
                maxSpeed = 18f;
            }

            // 目标方向
            Vector2 direction;
            if (dist < 100f)
                direction = (NPC.Center - player.Center).SafeNormalize(Vector2.UnitY); // 远离
            else
                direction = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);  // 接近

            // 远距离时加环绕偏移，近距离直线弹开
            if (dist > 200f)
            {
                direction = direction.RotatedBy(MathHelper.ToRadians(NPC.ai[0]));
                NPC.ai[0] += 0.03f;
                if (NPC.ai[0] > MathHelper.TwoPi) NPC.ai[0] -= MathHelper.TwoPi;
            }

            // 平滑加速
            Vector2 targetVel = direction * maxSpeed;
            NPC.velocity = Vector2.Lerp(NPC.velocity, targetVel, acceleration);

            // 旋转面向移动方向
            if (NPC.velocity.Length() > 0.5f)
                NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;

            // 防止出界
            if (NPC.Center.X < 200f) NPC.velocity.X += 0.5f;
            if (NPC.Center.X > Main.maxTilesX * 16f - 200f) NPC.velocity.X -= 0.5f;
            if (NPC.Center.Y < 200f) NPC.velocity.Y += 0.5f;
            if (NPC.Center.Y > Main.maxTilesY * 16f - 200f) NPC.velocity.Y -= 0.5f;

            // 粒子
            if (Main.rand.NextBool(5) && Main.netMode != NetmodeID.Server)
            {
                Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(20f, 20f),
                    DustID.YellowStarDust, -NPC.velocity * 0.1f, 80, default, 1f).noGravity = true;
            }
        }

        public override bool CheckDead()
        {
            // 死后给一些粒子
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 15; i++)
                {
                    Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                        Main.rand.NextVector2Circular(4f, 4f), 100, default, 1.5f).noGravity = true;
                }
            }
            return true;
        }
    }
}
