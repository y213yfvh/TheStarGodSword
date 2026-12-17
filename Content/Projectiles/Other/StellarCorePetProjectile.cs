using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Other
{
    public class StellarCorePetProjectile : ModProjectile
    {
        private Vector2 _oldPosition; // 记录上一帧位置

        public override void SetStaticDefaults()
        {
            Main.projPet[Type] = true;
            ProjectileID.Sets.LightPet[Type] = true;
            ProjectileID.Sets.TrailCacheLength[Type] = 5;
        }

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.netImportant = true;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 999999;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            if (!player.active || player.dead || player.ghost)
            {
                Projectile.Kill();
                return;
            }

            // 跟随玩家（悬浮在玩家左上方）
            Vector2 targetPos = player.Center + new Vector2(40f * -player.direction, -40f);
            Projectile.Center = Vector2.Lerp(Projectile.Center, targetPos, 0.1f);

            // ★ 根据实际移动方向旋转
            Vector2 currentPos = Projectile.Center;
            if (_oldPosition != Vector2.Zero)
            {
                Vector2 moveDir = currentPos - _oldPosition;
                if (moveDir.Length() > 1f) // 只有实际移动时才旋转
                {
                    float angle = moveDir.ToRotation() + MathHelper.PiOver2; // 贴图默认朝上
                    Projectile.rotation = angle;
                }
            }
            _oldPosition = currentPos; // 更新上一帧位置

            // ★ 进一步提升亮度
            Lighting.AddLight(Projectile.Center, 2.0f, 1.5f, 0.8f);

            // 粒子
            if (Main.rand.NextBool(5))
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 1f);
        }
    }
}