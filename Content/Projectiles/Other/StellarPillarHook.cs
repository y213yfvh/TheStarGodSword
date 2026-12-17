using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.NPCs;

namespace TheStarGodSword.Content.Projectiles.Other
{
    /// <summary>
    /// 星辉钩爪 —— 星辉柱召唤物的射弹表现。
    /// 本质是召唤物（不能作为钩爪装备、不与物块交互、不牵引玩家）：
    ///   1. 升向地图顶端；
    ///   2. 到达顶端时在那里生成星辉柱，并让柱子进入被拉拽状态；
    ///   3. 之后钩爪只是"挂在柱子顶端"的表现——位置由柱子每帧设置，柱子自己缓慢下移到玩家处；
    ///   4. 柱子落地开战后钩爪自动消失。
    /// 玩家死亡时钩爪消失（柱子会解除拉拽自行下落）。
    /// 贴图：Content/Projectiles/Other/StellarPillarHook（链子）、StellarPillarHook2（爪头）。
    /// ai[0] = 状态（0=上升 1=挂在柱顶）；只使用 ai[0]。
    /// 注意：Projectile.ai 只有 2 个槽位（ai[0]、ai[1]），不要再使用 ai[2] 及之后。
    /// </summary>
    public class StellarPillarHook : ModProjectile
    {
        private const float RiseSpeed = 30f;          // 逻辑上升速度（像素/帧，决定发射到生成柱子的时长）
        private const float SkyTopY = 200f;           // 柱子生成高度（世界顶端下方 200px，保证柱子整体在世界内）

        private static Asset<Texture2D> chainTexture; // 链子贴图
        private static Asset<Texture2D> headTexture;  // 爪头贴图

        public override void Load()
        {
            chainTexture = ModContent.Request<Texture2D>("TheStarGodSword/Content/Projectiles/Other/StellarPillarHook");
            headTexture = ModContent.Request<Texture2D>("TheStarGodSword/Content/Projectiles/Other/StellarPillarHook2");
        }

        public override void Unload()
        {
            chainTexture = null;
            headTexture = null;
        }

        public override void SetDefaults()
        {
            Projectile.width = 32;
            Projectile.height = 32;
            Projectile.friendly = false;   // 纯表现，不造成任何伤害
            Projectile.hostile = false;
            Projectile.tileCollide = false; // 不与物块交互
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 3600;
            Projectile.aiStyle = -1;
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            // owner 边界检查（无主射弹 owner 可能为 255，Main.player 长度为 maxPlayers）
            if (Projectile.owner < 0 || Projectile.owner >= Main.maxPlayers)
            {
                Projectile.Kill();
                return;
            }

            Player player = Main.player[Projectile.owner];
            if (player == null || !player.active || player.dead)
            {
                Projectile.Kill();
                return;
            }

            switch ((int)Projectile.ai[0])
            {
                case 0: RiseToSky(player); break;
                default: HoldAtPillar(); break;
            }

            // 爪头朝向链条方向（不再自转，避免看起来"鬼畜"）
            Vector2 chainDir = Projectile.Center - player.MountedCenter;
            if (chainDir.LengthSquared() > 1f)
                Projectile.rotation = chainDir.ToRotation() + MathHelper.PiOver2;
        }

        /// <summary>
        /// 阶段一：钩爪射出并"伸向天上"。
        /// 视觉上钩爪从玩家位置向上伸出，最多到方框上边界（StellarPillar.HookBoxHalfHeight）——
        /// 与拉拽阶段的方框限制统一，钩爪不会飞出去消失；
        /// 逻辑上升用 localAI[0] 计时推进；推进到"天上"（玩家到 SkyTopY 的距离）后生成星辉柱。
        /// </summary>
        private void RiseToSky(Player player)
        {
            // 逻辑上升进度（像素）
            Projectile.localAI[0] += RiseSpeed;

            // 视觉位置：从玩家位置向上伸出，最多到方框上边界
            float visualDist = MathHelper.Min(Projectile.localAI[0], StellarPillar.HookBoxHalfHeight);
            Projectile.Center = player.Center - new Vector2(0f, visualDist);
            Projectile.velocity = Vector2.Zero;

            // 客户端不生成本体，等服务器同步
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // 逻辑上还没到达天上：继续推进
            float riseDistance = MathHelper.Max(player.Center.Y - SkyTopY, 200f);
            if (Projectile.localAI[0] < riseDistance)
                return;

            // 已有星辉柱（例如多人下重复触发）：不重复生成，钩爪直接结束，柱子会自己处理拉拽
            if (NPC.AnyNPCs(ModContent.NPCType<StellarPillar>()))
            {
                Projectile.Kill();
                return;
            }

            // 到达天上：在钩子对应的天上位置生成星辉柱，并让它进入被拉拽状态
            Vector2 spawnCenter = new Vector2(player.Center.X, SkyTopY);

            int idx = NPC.NewNPC(Projectile.GetSource_FromAI(),
                (int)player.Center.X, (int)SkyTopY, ModContent.NPCType<StellarPillar>());
            if (idx < 0 || idx >= Main.maxNPCs)
            {
                Projectile.Kill(); // NPC 槽位满
                return;
            }

            NPC pillarNpc = Main.npc[idx];
            pillarNpc.Center = spawnCenter;
            pillarNpc.velocity = Vector2.Zero;
            pillarNpc.netUpdate = true;

            if (pillarNpc.ModNPC is StellarPillar pillar)
                pillar.BeginHookPull(Projectile.owner);

            Projectile.ai[0] = 1f;   // 进入"挂在柱顶"阶段（位置由柱子每帧设置）
            Projectile.netUpdate = true;
            SoundEngine.PlaySound(SoundID.Roar, Projectile.Center);
        }

        /// <summary>阶段二：挂在柱子顶端，位置由柱子设置；柱子落地/拉拽结束时钩爪消失</summary>
        private void HoldAtPillar()
        {
            // 位置由柱子的 SyncHookProjectile 设置，这里清零速度避免本地漂移
            Projectile.velocity = Vector2.Zero;

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // 场上已没有处于拉拽状态的柱子 → 拉拽结束，钩爪消失
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.type == ModContent.NPCType<StellarPillar>()
                    && n.ModNPC is StellarPillar pillar && pillar.IsHookPulled)
                {
                    return;
                }
            }

            Projectile.Kill();
        }

        /// <summary>绘制爪头（StellarPillarHook2）</summary>
        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D head = headTexture.Value;
            Vector2 origin = head.Size() / 2f;

            // 外圈光晕
            Main.EntitySpriteDraw(head, Projectile.Center - Main.screenPosition, null,
                new Color(255, 215, 100) * 0.45f, Projectile.rotation, origin, 1.5f, SpriteEffects.None, 0f);
            // 爪头本体
            Main.EntitySpriteDraw(head, Projectile.Center - Main.screenPosition, null,
                Color.White, Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);

            Lighting.AddLight(Projectile.Center, 0.9f, 0.75f, 0.3f);
            return false;
        }

        /// <summary>绘制从玩家到钩爪的链条（StellarPillarHook 链节贴图循环铺设）</summary>
        public override bool PreDrawExtras()
        {
            if (Projectile.owner < 0 || Projectile.owner >= Main.maxPlayers)
                return false;

            Player player = Main.player[Projectile.owner];
            if (player == null || !player.active)
                return false;

            Texture2D chain = chainTexture.Value;
            Vector2 playerCenter = player.MountedCenter;
            Vector2 center = Projectile.Center;
            Vector2 directionToPlayer = playerCenter - Projectile.Center;
            float chainRotation = directionToPlayer.ToRotation() - MathHelper.PiOver2;
            float distanceToPlayer = directionToPlayer.Length();

            while (distanceToPlayer > 20f && !float.IsNaN(distanceToPlayer))
            {
                directionToPlayer /= distanceToPlayer;      // 单位向量
                directionToPlayer *= chain.Height;          // 乘链节长度
                center += directionToPlayer;                // 前进一节
                directionToPlayer = playerCenter - center;  // 更新剩余距离
                distanceToPlayer = directionToPlayer.Length();

                // 坐标 clamp，避免链节接近地图边界时光照查询越界
                int tx = Math.Clamp((int)center.X / 16, 0, Main.maxTilesX - 1);
                int ty = Math.Clamp((int)center.Y / 16, 0, Main.maxTilesY - 1);
                Color drawColor = Lighting.GetColor(tx, ty);

                Main.EntitySpriteDraw(chain, center - Main.screenPosition, chain.Bounds, drawColor,
                    chainRotation, chain.Size() * 0.5f, 1f, SpriteEffects.None, 0);
            }

            return false; // 阻止原版默认链条绘制
        }
    }
}
