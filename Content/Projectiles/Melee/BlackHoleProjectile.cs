using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class BlackHoleProjectile : ModProjectile
    {
        private Vector2 _fixedPosition = Vector2.Zero;
        private int _spawnTimer = 0; // 生成计时器
        private const int SpawnInterval = 20; // 每20帧生成一次（约0.33秒）

        public override void SetDefaults()
        {
            Projectile.width = 120;
            Projectile.height = 120;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 80;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 50;
            Projectile.aiStyle = -1;
            Projectile.scale = 1f;
            Projectile.velocity = Vector2.Zero;
        }

        public override void AI()
        {
            // ai[0] 控制尺寸倍率（默认1.0，神之炮传2.0）
            float sizeMult = Projectile.ai[0];
            if (sizeMult <= 0f) sizeMult = 1f;

            // 让黑洞贴图跟随 sizeMult 缩放
            Projectile.scale = sizeMult;

            // 锁定位置
            if (_fixedPosition == Vector2.Zero)
                _fixedPosition = Projectile.Center;
            Projectile.Center = _fixedPosition;
            Projectile.velocity = Vector2.Zero;

            // ---- 漩涡粒子 ----
            int particleCount = 8 + (int)(4 * sizeMult);
            float dustScale = 1.2f + 0.6f * sizeMult;
            float tangentSpeed = 2f + 1.5f * sizeMult;
            for (int i = 0; i < particleCount; i++)
            {
                float angle = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                float radius = Main.rand.NextFloat(60f, 160f) * sizeMult;
                Vector2 dustPos = Projectile.Center + new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * radius;

                Dust dust = Dust.NewDustDirect(dustPos, 0, 0, DustID.Shadowflame, 0f, 0f, 0, default, dustScale);
                dust.noGravity = true;
                Vector2 tangent = new Vector2(-(float)System.Math.Sin(angle), (float)System.Math.Cos(angle));
                dust.velocity = tangent * Main.rand.NextFloat(1.5f, tangentSpeed) + (Projectile.Center - dustPos) * 0.02f;

                if (i % 3 == 0)
                {
                    Dust brightDust = Dust.NewDustDirect(dustPos, 0, 0, DustID.Electric, 0f, 0f, 0, default, 0.6f + 0.4f * sizeMult);
                    brightDust.noGravity = true;
                    brightDust.velocity = tangent * Main.rand.NextFloat(2f, 4f) * (0.5f + 0.5f * sizeMult);
                }
            }

            // 核心粒子（随黑洞大小缩放）
            int coreCount = 2 + (int)sizeMult;
            float coreRadius = 15f * sizeMult;
            for (int i = 0; i < coreCount; i++)
            {
                Vector2 centerPos = Projectile.Center + Main.rand.NextVector2Circular(coreRadius, coreRadius);
                Dust centerDust = Dust.NewDustDirect(centerPos, 0, 0, DustID.Shadowflame, 0f, 0f, 0, default, 1.0f + 1.0f * sizeMult);
                centerDust.noGravity = true;
                centerDust.velocity = Main.rand.NextVector2Circular(0.5f, 0.5f) * (0.5f + 0.5f * sizeMult);
            }

            // ---- 持续生成射弹 ----
            _spawnTimer++;
            if (_spawnTimer >= SpawnInterval)
            {
                _spawnTimer = 0;
                SpawnProjectilesToBlackHole();
            }
        }

        private void SpawnProjectilesToBlackHole()
        {
            Player player = Main.player[Projectile.owner];
            if (player == null || !player.active) return;

            int count = 3; // 每次生成3枚
            Vector2 targetPos = _fixedPosition;

            for (int i = 0; i < count; i++)
            {
                // 随机屏幕边缘
                int edge = Main.rand.Next(4);
                Vector2 spawnPos = Vector2.Zero;
                float screenLeft = Main.screenPosition.X;
                float screenRight = Main.screenPosition.X + Main.screenWidth;
                float screenTop = Main.screenPosition.Y;
                float screenBottom = Main.screenPosition.Y + Main.screenHeight;
                float margin = 100f;

                switch (edge)
                {
                    case 0: spawnPos = new Vector2(screenLeft - margin, Main.rand.NextFloat(screenTop, screenBottom)); break;
                    case 1: spawnPos = new Vector2(screenRight + margin, Main.rand.NextFloat(screenTop, screenBottom)); break;
                    case 2: spawnPos = new Vector2(Main.rand.NextFloat(screenLeft, screenRight), screenTop - margin); break;
                    case 3: spawnPos = new Vector2(Main.rand.NextFloat(screenLeft, screenRight), screenBottom + margin); break;
                }

                Vector2 direction = targetPos - spawnPos;
                direction.Normalize();
                float speed = Main.rand.NextFloat(30f, 50f);
                Vector2 velocity = direction * speed;

                // 生成射弹，设置目标点为黑洞中心（传入 ai[0] 和 ai[1]）
                int projType = ModContent.ProjectileType<StarSwordUniverseStar>();
                int damage = (int)(Projectile.damage * 0.15f); // 继承黑洞的部分伤害
                int projIndex = Projectile.NewProjectile(Projectile.GetSource_FromThis(), spawnPos, velocity,
                    projType, damage, 5f, Projectile.owner);
                if (projIndex >= 0 && projIndex < Main.projectile.Length)
                {
                    Main.projectile[projIndex].ai[0] = targetPos.X;
                    Main.projectile[projIndex].ai[1] = targetPos.Y;
                }
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float sizeMult = Projectile.ai[0];
            if (sizeMult <= 0f) sizeMult = 1f;

            // 大黑洞在底层绘制
            if (sizeMult > 2f)
                DrawBlackHole(lightColor);

            return false; // 跳过默认绘制
        }

        public override void PostDraw(Color lightColor)
        {
            float sizeMult = Projectile.ai[0];
            if (sizeMult <= 0f) sizeMult = 1f;

            // 小黑洞在上层绘制，防止被大黑洞遮挡
            if (sizeMult <= 2f)
                DrawBlackHole(lightColor);
        }

        private void DrawBlackHole(Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Vector2 drawPosition = Projectile.Center - Main.screenPosition;
            Vector2 origin = new Vector2(texture.Width / 2f, texture.Height / 2f);
            Main.EntitySpriteDraw(texture, drawPosition, null, lightColor, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            for (int i = 0; i < 15; i++)
                Dust.NewDustDirect(target.Center + Main.rand.NextVector2Circular(40f, 40f), 0, 0,
                    DustID.Shadowflame, 0f, 0f, 0, default, 2.0f).noGravity = true;
        }
    }
}