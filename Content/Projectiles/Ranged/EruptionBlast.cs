using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 喷发的中心爆炸核心。
    ///
    /// 贴图 = 原版射弹 612（日耀爆炸，整图 52 x 260 = 5 帧，每帧 52 x 52），运行时引用。
    ///
    /// 它不只是特效：
    ///   * **跟着玩家走** —— 爆炸本身和喷发中心始终位于玩家中心；
    ///   * 持续 <see cref="Lifetime"/> 帧（不旋转），每隔 <see cref="VolleyInterval"/> 帧发一轮火射弹；
    ///   * **淡出期间停止喷发**，所以齐射只发生在淡出开始之前的前几帧。
    ///
    /// 火射弹直接用原版喷火器射弹（ProjectileID.Flames = 85），手感和外观完全跟着原版走。
    /// 伤害参数由武器通过 ai0 / ai1 传进来。
    /// </summary>
    public class EruptionBlast : ModProjectile
    {
        // ---------------- 齐射形状 ----------------

        /// <summary>朝光标发射几组。</summary>
        private const int AimedGroupCount = 3;

        /// <summary>相邻两组之间夹多少度。3 组 + 30° → -30° / 0° / +30°。</summary>
        private const float GroupSpacingDegrees = 30f;

        /// <summary>每组几发。</summary>
        private const int PerGroupCount = 3;

        /// <summary>
        /// 每组内部再散开多少度。
        /// 0  = 同组 3 发平行同向（每组是一条火线，默认）；
        /// 30 = 同组 3 发铺开 30°（-15 / 0 / +15），三组连成一片更宽的扇面。
        /// </summary>
        private const float IntraGroupSpreadDegrees = 0f;

        /// <summary>完全随机方向的射弹数。</summary>
        private const int RandomFlameCount = 6;

        // ---------------- 生命周期 ----------------

        private const int FrameCount = 5;

        /// <summary>爆炸持续多少帧。</summary>
        private const int Lifetime = 20;

        /// <summary>每隔多少帧发一轮火射弹。</summary>
        private const int VolleyInterval = 5;

        /// <summary>
        /// 淡出占生命最后这一段比例。**淡出期间不再喷发**。
        /// 0.5 → 最后 10 帧在淡出，喷发只发生在前 10 帧。
        /// </summary>
        private const float FadeOutFraction = 0.5f;

        /// <summary>淡出从第几帧开始 —— 同时也是喷发的截止帧。</summary>
        private const int FadeStartFrame = (int)(Lifetime * (1f - FadeOutFraction));

        /// <summary>
        /// 一共发几轮。由「能喷发的帧数 ÷ 间隔」推出来，改上面任一常量都会自动跟着变。
        /// 现在 = 10 / 5 + 1 = 3 轮，落在第 0 / 5 / 10 帧。
        /// </summary>
        private const int VolleyCount = FadeStartFrame / VolleyInterval + 1;

        /// <summary>爆炸生效半径（像素），判定框就是它的直径。</summary>
        private const float Radius = 260f;

        /// <summary>贴图放大倍数。原版一帧只有 52x52，要放大才像一次爆炸。</summary>
        private const float DrawScale = 9.2f;

        private int _elapsed;
        private int _volleysFired;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = FrameCount;
        }

        public override void SetDefaults()
        {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);

            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;

            // 每个敌人只结算一次
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 1;
        }

        public override void AI()
        {
            // 跟着玩家走 —— 爆炸和喷发中心始终位于玩家中心
            Player owner = Main.player[Projectile.owner];
            if (owner.active && !owner.dead)
            {
                Projectile.velocity = Vector2.Zero;
                Projectile.Center = owner.Center;
            }

            // 喷发：只在淡出开始之前，每隔 VolleyInterval 帧一轮
            if (_volleysFired < VolleyCount
                && _elapsed <= FadeStartFrame
                && _elapsed % VolleyInterval == 0)
            {
                FireVolley();
            }

            _elapsed++;

            // 5 帧动画，整段 20 帧生命正好播一遍（每帧 4 帧）
            Projectile.frameCounter++;
            if (Projectile.frameCounter >= Lifetime / FrameCount)
            {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % FrameCount;
            }

            // 淡出 —— 这段时间里已经不再喷发了
            float fadeWindow = Lifetime * FadeOutFraction;
            if (Projectile.timeLeft < fadeWindow)
                Projectile.alpha = (int)(255f * (1f - Projectile.timeLeft / fadeWindow));

            Lighting.AddLight(Projectile.Center, 1.2f, 0.6f, 0.15f);
        }

        /// <summary>发一轮火射弹。</summary>
        private void FireVolley()
        {
            // 先计数：所有客户端都要推进，才能和 AI 的节奏保持一致
            _volleysFired++;

            // 只有拥有者真正生成射弹，其它客户端靠同步拿到
            if (Projectile.owner != Main.myPlayer)
                return;

            int flameDamage = (int)Projectile.ai[0];
            float flameSpeed = Projectile.ai[1];

            // Projectile.Center 就是玩家中心
            Vector2 center = Projectile.Center;
            float aim = (Main.MouseWorld - center).ToRotation();
            IEntitySource source = Projectile.GetSource_FromAI();

            float spacing = MathHelper.ToRadians(GroupSpacingDegrees);
            float inner = MathHelper.ToRadians(IntraGroupSpreadDegrees);

            // 朝光标的 3 组
            for (int g = 0; g < AimedGroupCount; g++)
            {
                // 让整排以光标准线为中心左右对称：3 组就是 -1 / 0 / +1 个间隔
                float groupOffset = (g - (AimedGroupCount - 1) * 0.5f) * spacing;

                for (int i = 0; i < PerGroupCount; i++)
                {
                    float innerOffset = PerGroupCount > 1
                        ? (i / (float)(PerGroupCount - 1) - 0.5f) * inner
                        : 0f;

                    SpawnFlame(source, center, aim + groupOffset + innerOffset,
                        flameDamage, flameSpeed);
                }
            }

            // 随机方向
            for (int i = 0; i < RandomFlameCount; i++)
            {
                SpawnFlame(source, center, Main.rand.NextFloat(MathHelper.TwoPi),
                    flameDamage, flameSpeed);
            }
        }

        private void SpawnFlame(IEntitySource source, Vector2 center, float angle,
            int damage, float speed)
        {
            // 速度带点随机，几发不会完全重叠成一条线
            float v = speed * Main.rand.NextFloat(0.85f, 1.15f);

            // 直接用原版喷火器射弹，手感和外观跟着原版走
            int idx = Projectile.NewProjectile(source, center, angle.ToRotationVector2() * v,
                ProjectileID.Flames, damage, Projectile.knockBack, Projectile.owner);

            // 原版火焰的伤害类型不一定标成远程，显式盖一下，
            // 保证它吃的是这把武器的远程加成
            if (idx >= 0 && idx < Main.maxProjectiles)
                Main.projectile[idx].DamageType = DamageClass.Ranged;
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 24; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame,
                    Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * Main.rand.NextFloat(3f, 11f),
                    40, default, Main.rand.NextFloat(1.4f, 2.4f));
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = VanillaProjectileTextures.Get(VanillaProjectileTextures.SolarExplosionId);

            // 帧高由「贴图高度 / 帧数」推出来，换贴图也不会画错
            int frameHeight = tex.Height / FrameCount;
            if (frameHeight < 1)
                frameHeight = tex.Height;

            int frame = Projectile.frame % FrameCount;
            Rectangle source = new Rectangle(0, frame * frameHeight, tex.Width, frameHeight);
            Vector2 origin = new Vector2(source.Width / 2f, source.Height / 2f);
            Vector2 pos = Projectile.Center - Main.screenPosition;

            // 越到后面越大、越淡
            float progress = 1f - Projectile.timeLeft / (float)Lifetime;
            float scale = DrawScale * (0.7f + progress * 0.5f);
            float opacity = Projectile.Opacity;

            Main.EntitySpriteDraw(tex, pos, source,
                new Color(255, 210, 150) * opacity, 0f, origin, scale, SpriteEffects.None, 0);

            // 叠一层白热核心
            Main.EntitySpriteDraw(tex, pos, source,
                Color.White * opacity * 0.6f, 0f, origin, scale * 0.65f, SpriteEffects.None, 0);

            return false;
        }
    }
}
