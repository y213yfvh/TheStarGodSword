using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉守卫者 —— 星辉柱召唤的精英护卫（第三种）。
    /// 缓慢向玩家移动；存在期间使其它两种精英（冲锋者/炮手）受伤下降 70%；
    /// 周期性释放治疗波，为周围的其他精英回血。
    /// </summary>
    public class StellarPillarWarden : ModNPC
    {
        private const float MoveSpeed = 12f;     // 缓慢移动速度
        private const float LeashRadius = 900f;  // 不离开柱子的最大距离（束缚半径）
        private const int HealInterval = 240;    // 治疗波间隔（帧 = 4 秒）
        private const float HealRadius = 650f;   // 治疗波作用半径
        private const int HealAmount = 9000;     // 每次治疗量

        // ai[0] = 父体（星辉柱）索引
        // ai[1] = 光环粒子计时

        public override string Texture => "TheStarGodSword/Content/NPCs/StellarPillarWarden";

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1; // 单帧贴图
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        // 贴图以命中体积中心为原点绘制（同星辉冲刺者）
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = ModContent.Request<Texture2D>(Texture).Value;
            Vector2 origin = texture.Size() / 2f;
            spriteBatch.Draw(texture, NPC.Center - screenPos, null, drawColor, NPC.rotation, origin, 1f, SpriteEffects.None, 0f);
            return false;
        }

        public override void SetDefaults()
        {
            NPC.width = 120;
            NPC.height = 120;
            NPC.damage = 0;                // 无碰撞伤害（纯辅助）
            NPC.defense = 60;
            NPC.lifeMax = 450000;
            NPC.knockBackResist = 0.05f;
            NPC.value = 0f;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
        }

        // 与其它 BOSS 相同的血量缩放方式，并同步当前生命
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 450000;
            float mult = 1f;
            if (Main.getGoodWorld)      mult = 1.8f; // 传奇
            else if (Main.masterMode)   mult = 1.5f; // 大师
            else if (Main.expertMode)   mult = 1.3f; // 专家
            NPC.lifeMax = (int)(NPC.lifeMax * mult);
            NPC.life = NPC.lifeMax; // 同步当前生命
        }

        public override bool CheckActive() => false;

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override void AI()
        {
            // 父体检查：柱子消失则一同消散
            int parentIdx = (int)NPC.ai[0];
            if (parentIdx < 0 || parentIdx >= Main.maxNPCs || !Main.npc[parentIdx].active ||
                Main.npc[parentIdx].type != ModContent.NPCType<StellarPillar>())
            {
                Despawn();
                return;
            }
            NPC pillar = Main.npc[parentIdx];

            NPC.TargetClosest();
            Player player = Main.player[NPC.target];
            if (player == null || !player.active || player.dead)
            {
                NPC.velocity *= 0.95f;
                NPC.timeLeft = 7200;
                return;
            }

            // 守卫者不会离柱子太远：超出束缚半径时先回柱子
            float distToPillar = Vector2.Distance(NPC.Center, pillar.Center);
            if (distToPillar > LeashRadius)
            {
                Vector2 back = (pillar.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                NPC.velocity = Vector2.Lerp(NPC.velocity, back * MoveSpeed, 0.2f);
                NPC.timeLeft = 7200;
                return;
            }

            // 缓慢向玩家移动
            Vector2 toPlayer = player.Center - NPC.Center;
            Vector2 desired = toPlayer.SafeNormalize(Vector2.UnitY) * MoveSpeed;
            NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.1f);
            if (NPC.velocity.Length() > MoveSpeed)
                NPC.velocity = Vector2.Normalize(NPC.velocity) * MoveSpeed;

            // 治疗波：每 4 秒为周围其他精英回血（服务器执行），客户端渲染脉冲视觉
            if (Main.GameUpdateCount % HealInterval == 0)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    HealAllies();
                if (Main.netMode != NetmodeID.Server)
                    PulseVisual();
            }

            // 增益光环粒子（金色扩散）
            NPC.ai[1]++;
            if (Main.netMode != NetmodeID.Server && NPC.ai[1] % 4 == 0)
            {
                Vector2 p = NPC.Center + Main.rand.NextVector2Circular(70f, 70f);
                Dust.NewDustPerfect(p, DustID.GoldFlame, Vector2.Zero, 120, default, 1.3f).noGravity = true;
            }
            Lighting.AddLight(NPC.Center, 0.9f, 0.7f, 0.1f);

            NPC.timeLeft = 7200;
        }

        /// <summary>治疗波：给治疗半径内的其他星辉精英回血（服务器/单机执行）</summary>
        private void HealAllies()
        {
            int charger = ModContent.NPCType<StellarPillarCharger>();
            int gunner = ModContent.NPCType<StellarPillarGunner>();
            int warden = ModContent.NPCType<StellarPillarWarden>();

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (!n.active || n.whoAmI == NPC.whoAmI)
                    continue;
                if (n.type != charger && n.type != gunner && n.type != warden)
                    continue;
                if (Vector2.Distance(n.Center, NPC.Center) > HealRadius)
                    continue;

                n.life = Math.Min(n.lifeMax, n.life + HealAmount);
                n.netUpdate = true;
            }
        }

        /// <summary>治疗波视觉：金色脉冲环 + 飞向被治疗目标的光点（客户端）</summary>
        private void PulseVisual()
        {
            // 自身扩散脉冲环
            for (int i = 0; i < 14; i++)
            {
                float a = MathHelper.TwoPi * i / 14f;
                Dust.NewDustPerfect(NPC.Center + a.ToRotationVector2() * 50f, DustID.GoldFlame,
                    a.ToRotationVector2() * 3f, 160, default, 1.5f).noGravity = true;
            }

            // 飞向治疗半径内的其他精英
            int charger = ModContent.NPCType<StellarPillarCharger>();
            int gunner = ModContent.NPCType<StellarPillarGunner>();
            int warden = ModContent.NPCType<StellarPillarWarden>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (!n.active || n.whoAmI == NPC.whoAmI)
                    continue;
                if (n.type != charger && n.type != gunner && n.type != warden)
                    continue;
                if (Vector2.Distance(n.Center, NPC.Center) > HealRadius)
                    continue;

                for (int j = 0; j < 5; j++)
                {
                    Vector2 dir = (n.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                    Dust.NewDustPerfect(NPC.Center + dir * Main.rand.NextFloat(10f, 60f), DustID.GoldFlame,
                        dir * Main.rand.NextFloat(2f, 6f), 160, default, 1.2f).noGravity = true;
                }
            }
        }

        /// <summary>检测场上是否存在存活的守卫者（供冲锋者/炮手减伤调用）</summary>
        public static bool IsWardenActive()
        {
            int wardenType = ModContent.NPCType<StellarPillarWarden>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && Main.npc[i].type == wardenType)
                    return true;
            }
            return false;
        }

        private void Despawn()
        {
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 12; i++)
                    Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(3f, 3f), 120, default, 1.5f).noGravity = true;
            }
            NPC.active = false;
        }

        public override void OnKill(){
            for (int i = -10; i < 11; i++)
            {
                float a = MathHelper.TwoPi * i / 80f - MathHelper.PiOver2;
                Vector2 vel = a.ToRotationVector2() * Main.rand.NextFloat(6f, 20f);
                // 用原版坠落之星做效果弹幕
                Projectile.NewProjectile(NPC.GetSource_Death(), NPC.Center, vel,
                    ProjectileID.FallingStar, 1, 0f);
            }
        }
    }
}
