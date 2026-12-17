using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉史莱姆 —— 在星辉柱区域生成的专属敌怪。类似丛林史莱姆，会跳跃并发射星星射弹。
    /// </summary>
    public class StellarSlime : ModNPC
    {
        private int _shootCooldown;
        private bool _wasOnGround;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1; // 单帧贴图
        }

        public override void SetDefaults()
        {
            NPC.width = 72;
            NPC.height = 56;
            NPC.damage = 120;
            NPC.defense = 30;
            NPC.lifeMax = 80000;
            NPC.knockBackResist = 0.3f;
            NPC.value = 0f; // 星辉柱区域敌怪不掉钱
            NPC.lavaImmune = false;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.aiStyle = NPCAIStyleID.Slime;
            AIType = NPCID.JungleSlime;
            NPC.netAlways = true;
            Banner = Item.NPCtoBanner(NPCID.BlueSlime); // 复用蓝史莱姆旗帜
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 8000;
            NPC.damage = 80;
            if (Main.getGoodWorld)      { NPC.lifeMax = 144000; NPC.damage = 160; }
            else if (Main.masterMode)   { NPC.lifeMax = 120000; NPC.damage = 140; }
            else if (Main.expertMode)   { NPC.lifeMax = 104000; NPC.damage = 125; }
        }

        public override void FindFrame(int frameHeight)
        {
            // 单帧贴图，不需要切换
            NPC.frame.Y = 0;
        }

        public override void PostAI()
        {
            // 仅在起跳瞬间加速（地面→空中的过渡帧），避免每帧倍增
            bool onGround = NPC.velocity.Y == 0;
            if (!onGround && _wasOnGround && Math.Abs(NPC.velocity.X) < 12f)
            {
                NPC.velocity.X *= 1.8f;
            }
            _wasOnGround = onGround;

            // 在史莱姆AI基础上叠加发射星星逻辑
            NPC.TargetClosest(false);
            Player player = Main.player[NPC.target];

            if (player == null || !player.active || player.dead)
                return;

            float dist = Vector2.Distance(NPC.Center, player.Center);

            if (dist < 600f && dist > 120f && Collision.CanHit(NPC.position, NPC.width, NPC.height, player.position, player.width, player.height))
            {
                _shootCooldown++;
                int shootInterval = Main.expertMode ? 40 : 55;
                if (_shootCooldown >= shootInterval)
                {
                    _shootCooldown = 0;
                    ShootStar(player);
                }
            }
            else
            {
                _shootCooldown = Math.Max(0, _shootCooldown - 1);
            }
        }

        private void ShootStar(Player target)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            Vector2 direction = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
            // 轻微随机散布
            direction = direction.RotatedByRandom(0.2f);

            float speed = 7f + Main.rand.NextFloat(3f);
            int damage = NPC.damage / 2;

            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center,
                direction * speed,
                ModContent.ProjectileType<StellarSlimeStar>(),
                damage, 2f, Main.myPlayer);

            // 发射粒子
            for (int i = 0; i < 6; i++)
            {
                Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                    direction * Main.rand.NextFloat(2f, 5f), 60, default, 1.2f).noGravity = true;
            }
        }

        public override void OnKill()
        {
            for (int i = 0; i < 12; i++)
            {
                Dust.NewDust(NPC.position, NPC.width, NPC.height,
                    DustID.YellowStarDust, 0f, 0f, 60, default, 1.5f);
            }
        }
    }
}
