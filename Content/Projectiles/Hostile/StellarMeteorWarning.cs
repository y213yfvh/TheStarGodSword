using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Hostile
{
    /// <summary>
    /// 天降巨石预警 —— 星辉柱弹幕波样式 B 的落点标记。
    /// 悬浮在落点 60 帧（1 秒）：绘制一条从屏幕顶端延伸到落点的分层金色警示竖线
    /// （中间亮、两侧渐隐）+ 落点金色尘埃，提示玩家躲开。
    /// 寿命结束时在服务器端于落点上方 700 像素处生成一颗星辉巨石（StellarBoulder）——
    /// 水平速度为零（纯垂直下落）、下落初速很快，不启用虚拟反弹平面（无固定反弹下边界），落地后自由反弹。
    /// 复用 StellarBoulder 贴图，不新增美术资源。
    /// ai[1] = 巨石伤害（由星辉柱在生成时写入）。
    /// </summary>
    public class StellarMeteorWarning : ModProjectile
    {
        public const int TelegraphTime = 60;          // 预警时长（帧 = 1 秒）
        private const float MeteorSpawnHeight = 700f; // 巨石生成高度（落点上方）
        private const float MeteorFallSpeedY = 22f;   // 向下初速度（快速坠落，重力会加速至 MaxFallSpeed）

        public override string Texture => "TheStarGodSword/Content/Projectiles/Hostile/StellarBoulder";

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.hostile = false;   // 纯预兆，不造成伤害
            Projectile.tileCollide = false;
            Projectile.timeLeft = TelegraphTime;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.alpha = 0;
        }

        // 分层红色警示竖线：中心亮、向两侧过渡到透明（外宽内亮，多层叠加）；落点画红色脉动横条
        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D white = TextureAssets.MagicPixel.Value;
            float progress = 1f - Projectile.timeLeft / (float)TelegraphTime;

            // 警示线（世界坐标：屏幕上缘 → 落点底部）
            float lineTop = Main.screenPosition.Y;
            float lineBottom = Projectile.Bottom.Y;
            float lineHeight = MathHelper.Max(lineBottom - lineTop, 16f);
            Vector2 topPos = new Vector2(Projectile.Center.X, lineTop) - Main.screenPosition;

            // 5 层渐变：外层宽但透明，内层窄而亮 → 中间亮、两边渐隐
            float[] layerWidths = { 5f, 4f, 3f, 2f, 1f };
            float[] layerAlphas = { 0.05f, 0.10f, 0.20f, 0.38f, 0.70f };
            float pulse = 0.25f + progress * 0.45f;
            for (int j = 0; j < layerWidths.Length; j++)
            {
                float w = layerWidths[j] + progress * 0.5f;
                Color c = new Color(255, 215, 100) * (pulse * layerAlphas[j]);
                Main.spriteBatch.Draw(white, topPos, null, c, 0f,
                    new Vector2(white.Width / 2f, 0f), new Vector2(w, lineHeight), SpriteEffects.None, 0f);
            }

            // 落点横条（金色脉动，细）
            Color spotColor = new Color(255, 200, 80) * (0.35f + progress * 0.4f);
            Vector2 spotPos = Projectile.Bottom - Main.screenPosition;
            Main.spriteBatch.Draw(white, spotPos, null, spotColor, 0f,
                new Vector2(white.Width / 2f, white.Height / 2f),
                new Vector2(30f + progress * 30f, 2f + progress * 2f), SpriteEffects.None, 0f);

            return false;
        }

        public override void AI()
        {
            // 落点金色尘埃预兆（客户端）
            if (Main.netMode != NetmodeID.Server)
            {
                float progress = 1f - Projectile.timeLeft / (float)TelegraphTime;

                // 金色火星：沿地面随机散布
                if (Main.rand.NextBool(2))
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Bottom + Main.rand.NextVector2Circular(36f, 8f),
                        DustID.GoldFlame, Vector2.Zero, 120, default, 1.2f + progress * 1.2f);
                    d.noGravity = true;
                }

                // 金色星尘上飘（沿警示线方向）
                if (Main.rand.NextBool(3))
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Bottom + new Vector2(Main.rand.NextFloat(-20f, 20f), 0f),
                        DustID.GoldFlame, new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), -Main.rand.NextFloat(1f, 3f)),
                        100, default, 0.9f + progress);
                    d.noGravity = true;
                }
            }
        }

        public override void OnKill(int timeLeft)
        {
            // 预警结束：服务器/单机在落点上方生成巨石，纯垂直下落（水平速度为零）、无虚拟反弹平面
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int damage = (int)Projectile.ai[1];
            if (damage <= 0)
                damage = 180; // 兜底：未指定伤害时用默认值

            Vector2 spawnPos = new Vector2(Projectile.Center.X, Projectile.position.Y - MeteorSpawnHeight);
            Vector2 vel = new Vector2(0f, MeteorFallSpeedY); // 水平速度 = 0

            int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), spawnPos, vel,
                ModContent.ProjectileType<StellarBoulder>(), damage, 6f);
            if (idx >= 0 && idx < Main.projectile.Length)
            {
                Main.projectile[idx].ai[0] = 1f; // 跳过自动瞄准（已给出初速度）
                Main.projectile[idx].ai[1] = 0f; // 不启用虚拟反弹平面（无固定反弹下边界）
            }

            // 落点金色冲击尘埃（客户端）
            if (Main.netMode != NetmodeID.Server)
            {
                for (int i = 0; i < 10; i++)
                {
                    Dust.NewDustPerfect(Projectile.Bottom + Main.rand.NextVector2Circular(20f, 6f),
                        DustID.GoldFlame,
                        new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-1f, 0f)),
                        100, default, 1.5f).noGravity = true;
                }
            }
        }
    }
}
