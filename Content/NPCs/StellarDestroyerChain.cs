using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星辉“毁灭者”的体型参数。
    ///
    /// 三张贴图都是“头朝上”画的：<b>贴图高度方向 = 沿链条方向</b>，宽度方向垂直于链条。
    /// 判定框一律取方形 —— 原版 NPC 的判定框不会跟着贴图旋转，
    /// 只有方形判定框才能在任意朝向下都和贴图对得上。
    ///
    /// 体节间距（BodySpacing）只用来决定链条上相邻两节沿弧长的距离，
    /// 和碰撞判定没有任何关系；贴图放大通过 Scale 单独控制，两者互不影响。
    /// </summary>
    internal static class DestroyerMetrics
    {
        /// <summary>贴图与方形判定框的放大倍率。</summary>
        public const float Scale = 3f;

        /// <summary>
        /// 体节串接间距的倍率 —— 故意与 Scale 解耦：
        /// 调大 Scale 只让虫子变粗变大，不会把身体一起拉长；间距只跟这个数走。
        /// </summary>
        public const float SpacingScale = 2f;

        // 贴图原始尺寸（像素）
        public const int HeadTextureWidth = 50;    // StellarSuperWormHead.png   50 x 70
        public const int HeadTextureHeight = 70;
        public const int BodyTextureWidth = 50;    // StellarSuperWormBody*.png  50 x 60
        public const int BodyTextureHeight = 60;
        public const int TailTextureWidth = 50;    // StellarSuperWormTail.png   50 x 75
        public const int TailTextureHeight = 75;

        /// <summary>沿链半长的基准值（贴图长轴的一半，未乘任何倍率）。</summary>
        public const float HeadBaseHalf = HeadTextureHeight * 0.5f;
        public const float BodyBaseHalf = BodyTextureHeight * 0.5f;
        public const float TailBaseHalf = TailTextureHeight * 0.5f;

        /// <summary>相邻两节贴图的接缝重叠（基准值，计算时再乘 SpacingScale）。</summary>
        public const float SeamOverlapBase = 8f;

        /// <summary>
        /// 链条上相邻两节沿弧长的距离。体节全部按这个间距在头部轨迹上取点，
        /// 所以整条虫的节距永远均匀，不会因为头部急停或反向而堆叠、折叠。
        /// </summary>
        public const float BodySpacing = (BodyBaseHalf + BodyBaseHalf - SeamOverlapBase) * SpacingScale;

        /// <summary>体节横向摆动幅度（像素）—— 让整条虫看起来是活的。远小于接缝重叠，不会露缝。</summary>
        public const float WritheAmplitude = 8f;

        /// <summary>
        /// 判定框缩放：判定框边长 = 贴图画布宽度 × Scale × HitboxFactor。
        /// 贴图里有大量透明留白，而且判定框是方形的（不会跟着贴图旋转），
        /// 所以判定框只取贴图宽度的三分之一 —— 手感上"擦边不算撞"。
        /// </summary>
        public const float HitboxFactor = 1f / 3f;

        /// <summary>方形判定框边长。</summary>
        public const int HeadHitbox = (int)(HeadTextureWidth * Scale * HitboxFactor);
        public const int BodyHitbox = (int)(BodyTextureWidth * Scale * HitboxFactor);
        public const int TailHitbox = (int)(TailTextureWidth * Scale * HitboxFactor);
    }

    /// <summary>
    /// 体节 / 尾节的每帧维护（头、体、尾共用）：
    ///   1. 血量永远回满 —— 体节只当受击判定用，绝不独立死亡；
    ///   2. 永不因离玩家过远或 timeLeft 归零被原版清除；
    ///   3. 头部死亡 → 全链陪葬，不留孤儿；
    ///   4. 前驱与后继双向互相保证（断链就反查修复），但不会分裂、不会变头变尾；
    ///   5. 定位走“头部轨迹弧长采样”：第 k 节取头部走过的路径上前 k × 间距 处的位置，
    ///      因此物理上不可能折叠、打结或堆叠，也不再依赖 NPC 的更新顺序。
    ///      轨迹不可用时（刚生成那几帧）自动退回刚性跟随，保证不会散架。
    /// </summary>
    internal static class DestroyerChain
    {
        public static void Tick(NPC npc, int chainIndex)
        {
            // ── 直接共用头部血量 ──
            // 打哪一节，血条就会切到哪一节身上；如果体节各自保持"满血"，
            // 血条就会在"满血"和"头部实际血量"之间高速闪动。
            // 这里让体节的血量始终镜像头部，无论血条画在谁身上，显示的都是同一条。
            int headIdx = (int)npc.realLife;
            NPC headNpc = SafeNPC(headIdx);
            if (headNpc is not null && headNpc.active)
            {
                npc.lifeMax = headNpc.lifeMax;
                npc.life = headNpc.life;
            }

            // ── 只做受击判定：不被自动清除 ──
            npc.timeLeft = 999999;

            if (!npc.HasValidTarget)
                npc.TargetClosest(true);

            // ── 头部已经不在：整条虫一起消失 ──
            NPC head = SafeNPC((int)npc.realLife);
            if (head is null || !head.active)
            {
                KillSegment(npc);
                return;
            }

            // ── 死亡演出：体节交给超新星演出接管（先螺旋内缩成球，再被吹散）──
            if (head.ModNPC is StellarDestroyerHead dying && dying.DeathSequenceActive)
            {
                ApplyDeathMotion(npc, dying, chainIndex);
                return;
            }

            // ── 头部死亡：整条虫子一起消失 ──
            if (head.life <= 0)
            {
                KillSegment(npc);
                return;
            }

            // ── 前后驱指针维护（只负责“存在性”，与定位解耦）──
            MaintainPointers(npc);

            // ── 定位优先：沿头部轨迹按弧长取点 ──
            if (head.ModNPC is StellarDestroyerHead destroyer &&
                destroyer.TryGetTrailPose(chainIndex, out Vector2 position, out Vector2 forward))
            {
                // 横向摆动：垂直于链条方向的小正弦偏移
                float phase = Main.GlobalTimeWrappedHourly * 3.2f + chainIndex * 0.45f;
                Vector2 lateral = new Vector2(-forward.Y, forward.X) *
                    ((float)Math.Sin(phase) * DestroyerMetrics.WritheAmplitude);

                npc.Center = position + lateral;
                npc.rotation = forward.ToRotation() + MathHelper.PiOver2;
                npc.velocity = Vector2.Zero;
                return;
            }

            // ── 兜底：刚性跟随前一节 ──
            RigidFollow(npc);
        }

        /// <summary>前驱与后继双向互相保证：断了就反查修复，找不到就原地等，绝不自杀或变形。</summary>
        private static void MaintainPointers(NPC npc)
        {
            // ai[1] 指向我的前一节；不用 Worm.FollowingNPC，因为它不做边界检查
            int followingIndex = (int)npc.ai[1];
            NPC following = followingIndex >= 0 && followingIndex < Main.maxNPCs && followingIndex != npc.whoAmI
                ? Main.npc[followingIndex]
                : null;

            if (following is null || !following.active || following.life <= 0)
            {
                following = FindPredecessor(npc);
                if (following is not null)
                {
                    npc.ai[1] = following.whoAmI;
                    npc.netUpdate = true;
                }
            }

            // ai[0] 指向我的后一节（尾节没有后继，应保持 0）
            int followerIndex = (int)npc.ai[0];
            NPC follower = followerIndex > 0 ? SafeNPC(followerIndex) : null;
            if (follower is null || !follower.active || follower.realLife != npc.realLife)
            {
                NPC next = FindFollower(npc);
                float expected = next is null ? 0f : next.whoAmI;

                // 只在指针确实需要改时才写：否则尾节每帧都会写一次 ai[0] 并发一次同步包
                if (npc.ai[0] != expected)
                {
                    npc.ai[0] = expected;
                    npc.netUpdate = true;
                }
            }
        }

        /// <summary>轨迹不可用时的兜底定位：把自己挪到前一节后方固定距离处。</summary>
        private static void RigidFollow(NPC npc)
        {
            int followingIndex = (int)npc.ai[1];
            NPC following = followingIndex >= 0 && followingIndex < Main.maxNPCs && followingIndex != npc.whoAmI
                ? Main.npc[followingIndex]
                : null;

            if (following is null || !following.active)
            {
                npc.velocity = Vector2.Zero;
                return;
            }

            Vector2 toForward = following.Center - npc.Center;
            if (toForward.LengthSquared() > 0.01f)
            {
                Vector2 direction = Vector2.Normalize(toForward);
                npc.rotation = direction.ToRotation() + MathHelper.PiOver2;
                npc.Center = following.Center - direction * DestroyerMetrics.BodySpacing;
            }

            npc.velocity = Vector2.Zero;
        }

        private static NPC SafeNPC(int index)
            => index >= 0 && index < Main.maxNPCs ? Main.npc[index] : null;

        /// <summary>体节退场（头部消失 / 演出结束后的清理）。</summary>
        private static void KillSegment(NPC npc)
        {
            npc.life = 0;
            npc.HitEffect(0, 10);
            npc.active = false;
        }

        /// <summary>
        /// 超新星演出里的体节运动：
        ///   内缩期 —— 朝核心螺旋收缩，越收越紧，最后挤成一颗球；
        ///   爆发后 —— 被向外吹散（淡出由 DestroyerDraw 按 DeathAlpha 处理）。
        /// </summary>
        private static void ApplyDeathMotion(NPC npc, StellarDestroyerHead destroyer, int chainIndex)
        {
            npc.timeLeft = 999999;

            float collapse = destroyer.DeathCollapseProgress;
            float scatter = destroyer.DeathScatterProgress;

            if (scatter <= 0f)
            {
                // 每帧按比例靠近核心 + 整体扭转 → 螺旋内缩
                Vector2 offset = npc.Center - destroyer.DeathCore;
                float twist = collapse * 5.5f + chainIndex * 0.05f;

                npc.Center = destroyer.DeathCore + offset.RotatedBy(twist) * (1f - collapse * 0.94f);
                npc.rotation += 0.10f + collapse * 0.22f;
                npc.velocity = Vector2.Zero;
                return;
            }

            // 爆发：向外抛散
            Vector2 outward = (npc.Center - destroyer.DeathCore).SafeNormalize(
                (chainIndex * 0.7f).ToRotationVector2());

            npc.velocity = Vector2.Lerp(npc.velocity, outward * 28f, 0.10f);
            npc.velocity *= 0.985f;
            npc.Center += npc.velocity;
            npc.rotation += 0.10f;

            if (scatter >= 1f)
                KillSegment(npc);
        }

        /// <summary>反查合法前驱：同一条虫上、ai[0]（后继指针）指向我的那一节。</summary>
        private static NPC FindPredecessor(NPC npc)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC candidate = Main.npc[i];
                if (candidate.active && candidate.realLife == npc.realLife &&
                    candidate.whoAmI != npc.whoAmI && (int)candidate.ai[0] == npc.whoAmI)
                    return candidate;
            }
            return null;
        }

        /// <summary>反查合法后继：同一条虫上、ai[1]（前驱指针）指向我的那一节。</summary>
        private static NPC FindFollower(NPC npc)
        {
            int headType = ModContent.NPCType<StellarDestroyerHead>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC candidate = Main.npc[i];
                // 排除头部：头的 ai[1] 恒为 0，若本节刚好占用了 0 号槽位会被误判成后继
                if (candidate.active && candidate.realLife == npc.realLife &&
                    candidate.whoAmI != npc.whoAmI && candidate.type != headType &&
                    (int)candidate.ai[1] == npc.whoAmI)
                    return candidate;
            }
            return null;
        }
    }

    /// <summary>
    /// 安全的粒子生成（星辉毁灭者与星辉柱的粒子都走这里）。
    ///
    /// 原版 <c>Dust.NewDustPerfect</c> 的实现是 <c>Main.dust[Dust.NewDust(...)]</c>，
    /// 而 <c>Dust.NewDust</c> 在粒子池（Main.maxDust = 6000）已满时会返回 6000，
    /// 于是直接索引越界抛 IndexOutOfRangeException。
    /// 毁灭者光体节就有近 100 个，特效一密就会把池子打满 ——
    /// 所以这里先拿索引、检查范围，再安全地设置属性；池满时这一颗直接跳过。
    /// </summary>
    internal static class SafeDust
    {
        public static void Spawn(Vector2 position, int type, Vector2 velocity, int alpha, float scale, bool noGravity = true)
        {
            int index = Dust.NewDust(position, 0, 0, type, velocity.X, velocity.Y, alpha, default, scale);
            if (index < 0 || index >= Main.maxDust)
                return;   // 池子满了（或处于服务端）：这次特效跳过，绝不越界

            Dust dust = Main.dust[index];
            dust.velocity = velocity;
            dust.noGravity = noGravity;
            dust.scale = scale;
        }
    }

    /// <summary>
    /// 体节炮击（主虫身体上的 + 环形体上的共用）。
    ///
    /// 头部维护一个计时器，归零的那一帧所有开火体节同时开火 ——
    /// 因为头部总在体节之前更新，同一帧里所有体节读到的结果一致，天然同步。
    ///
    /// 方向【完全不看玩家】，只跟体节自己的朝向有关：
    ///   · 3 型：朝正左 / 正右各发一发（垂直于身体）
    ///   · 1 型：朝自身前进方向发一发（顺着身体）
    /// 所以每轮齐射都是从整条虫身上"横向 / 纵向同时炸开"的几何弹幕，
    /// 玩家靠站位与走位躲，而不是被追踪 —— 也因此环形体上的 3 型节是朝圈内、圈外各打一发。
    /// </summary>
    internal static class DestroyerVolley
    {
        private const float SpawnOffset = 60f;      // 生成点沿飞行方向外移，避免贴脸凭空出现

        // 横向那一发（3 型）：原速短寿命，几十像素就离开身体轮廓，看得清
        private const float StarSpeed = 7.5f;
        private const int StarLife = 420;

        // 纵向那一发（1 型）：沿虫体自己飞，必须能飞完【整条身体】才不会"死在自己身体里"。
        //   主虫身体长 ≈ 43 段 × 104px ≈ 4472px
        //   环形体周长 ≈ 2π × 1100 ≈ 6912px
        // 12px/帧 × 560 帧 ≈ 6720px，两者都能飞完（环形差一点点，视觉上已绕完一圈）。
        private const float ForwardStarSpeed = 12f;
        private const int ForwardStarLife = 560;
        private const float ForwardStarScale = 1.35f;   // 稍大一点，压在金色身体上也能看清

        /// <summary>蓄力预警：一圈向内收缩的金色光环，让玩家看清哪几节要开火。</summary>
        public static void SpawnWindupRing(NPC npc, float windup)
        {
            if (Main.netMode == NetmodeID.Server)
                return;

            // 体节多、光环密，必须错峰：每节每 4 帧才出一次、且只有 4 颗，
            // 否则光这一项就能把 6000 的粒子池打满（打满后任何 NewDustPerfect 都会越界崩溃）
            if ((Main.GameUpdateCount + (ulong)npc.whoAmI) % 4 != 0)
                return;

            float radius = MathHelper.Lerp(56f, 18f, windup);

            for (int i = 0; i < 4; i++)
            {
                float angle = MathHelper.TwoPi * i / 4f + Main.GameUpdateCount * 0.05f;
                Vector2 position = npc.Center + angle.ToRotationVector2() * radius;
                SafeDust.Spawn(position, DustID.GoldFlame, Vector2.Zero, 130, 1.4f);
            }
        }

        /// <summary>3 型：朝自身正左、正右各发一发（垂直于自身朝向，不瞄玩家）。</summary>
        public static void FireSideways(NPC npc)
        {
            // 贴图的 rotation = 前进方向 + π/2，所以 rotation 方向本身就垂直于前进方向
            Vector2 side = npc.rotation.ToRotationVector2();

            Fire(npc, side, StarSpeed, StarLife, 1f);
            Fire(npc, -side, StarSpeed, StarLife, 1f);
        }

        /// <summary>
        /// 1 型：朝自身前进方向发一发（顺着身体）。
        ///
        /// 【关键】这一发是沿着虫体自己飞的，而虫体很长（主虫约 4472px、环形体周长约 6912px），
        /// 所以寿命和速度必须够它飞完全程 —— 否则它会在身体内部就 timeLeft 归零消失，
        /// 而那段飞行全程都被自己的身体轮廓盖住，玩家等于完全看不到。
        /// </summary>
        public static void FireForward(NPC npc)
        {
            Vector2 forward = (npc.rotation - MathHelper.PiOver2).ToRotationVector2();

            Fire(npc, forward, ForwardStarSpeed, ForwardStarLife, ForwardStarScale);
        }

        private static void Fire(NPC npc, Vector2 direction, float speed, int life, float scale)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int index = Projectile.NewProjectile(npc.GetSource_FromAI(),
                npc.Center + direction * SpawnOffset,
                direction * speed,
                ModContent.ProjectileType<Projectiles.Hostile.StellarDestroyerStar>(),
                StellarDestroyerHead.GetProjectileDamage(StellarDestroyerHead.BodyStarFinalDamage), 1f);

            if (index < 0 || index >= Main.maxProjectiles)
                return;

            Projectile star = Main.projectile[index];
            star.timeLeft = life;   // 射弹类默认 420 帧，对"顺着身体飞"的那一发不够
            star.scale = scale;
        }
    }

    /// <summary>
    /// 体节统一绘制。
    ///
    /// 头 / 体 / 尾必须都走这一条路径：贴图中心对齐 NPC 中心、按 NPC.scale 缩放、按 NPC.rotation 旋转。
    /// 一旦某个类改用原版默认绘制，缩放方式就可能和其它节不一致 ——
    /// 那一节会明显偏小、和邻居错开（看起来“断开”），判定框也会显得比外观大得多。
    /// </summary>
    internal static class DestroyerDraw
    {
        public static void DrawSegment(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor, Texture2D texture, NPC npc)
        {
            Vector2 origin = texture.Size() / 2f;
            spriteBatch.Draw(texture, npc.Center - screenPos, null, ApplyDeathTint(drawColor, npc),
                npc.rotation, origin, npc.scale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// 死亡演出期间的体节着色：内缩渐暗、静默最暗、爆发白闪时藏起来、之后随吹散淡出。
        /// 不在演出中时原样返回。
        /// </summary>
        private static Color ApplyDeathTint(Color drawColor, NPC npc)
        {
            int headIndex = (int)npc.realLife;
            if (headIndex < 0 || headIndex >= Main.maxNPCs)
                return drawColor;

            NPC head = Main.npc[headIndex];
            if (!head.active || head.ModNPC is not StellarDestroyerHead destroyer || !destroyer.DeathSequenceActive)
                return drawColor;

            return drawColor * (destroyer.DeathDim * destroyer.DeathAlpha);
        }
    }
}
