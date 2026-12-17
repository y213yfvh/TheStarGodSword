using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;

namespace TheStarGodSword.Content.Projectiles.Other
{
    public class MutantEyePetProjectile : ModProjectile
    {
        private float _orbitAngle;
        private float _orbitRadius = 70f;
        private float _orbitSpeed = 0.025f;
        private float _targetRadius = 70f;
        private float _targetSpeed = 0.025f;
        private int _changeTimer;
        private Vector2 _oldCenter;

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

            // 每 40~120 帧随机切换目标半径和速度
            if (--_changeTimer <= 0)
            {
                _changeTimer = Main.rand.Next(40, 120);
                _targetRadius = Main.rand.NextFloat(40f, 110f);
                _targetSpeed = Main.rand.NextFloat(0.015f, 0.045f) * (Main.rand.NextBool() ? 1f : -1f);
            }

            // 轨道参数平滑过渡 + 随机扰动
            _orbitRadius += (_targetRadius - _orbitRadius) * 0.03f;
            _orbitSpeed += (_targetSpeed - _orbitSpeed) * 0.05f;
            _orbitAngle += _orbitSpeed + Main.rand.NextFloat(-0.005f, 0.005f);

            Vector2 orbitOffset = _orbitAngle.ToRotationVector2() * _orbitRadius;
            Vector2 targetPos = player.Center + orbitOffset;
            Projectile.Center = Vector2.Lerp(Projectile.Center, targetPos, 0.07f);

            // 朝向运动方向
            Vector2 moveDir = Projectile.Center - _oldCenter;
            if (moveDir.Length() > 0.5f)
                Projectile.rotation = moveDir.ToRotation() + MathHelper.PiOver2;
            _oldCenter = Projectile.Center;

            Lighting.AddLight(Projectile.Center, 1.5f, 1.2f, 0.3f);

            if (Main.rand.NextBool(5))
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height,
                    DustID.GoldFlame, 0f, 0f, 0, default, 1f);
        }
    }
}
