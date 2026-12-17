using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 火球静止射弹：命中后原地停留，渲染 FireballEffect 火球外观，同时接触伤害
    /// （本体隐形，伤害范围与火球大小相符）。
    /// </summary>
    public class FireballDamageProjectile : ModProjectile
    {
        /// <summary>火球半径（像素）——接触范围与外观大小相符</summary>
        public const float FireballRadius = 150f;

        private FireballEffect _fireball;
        private bool _initialized;

        public override void SetDefaults()
        {
            // 大小与火球直径相符（圆形接触范围）
            int diameter = (int)(FireballRadius * 2f);
            Projectile.width = diameter;
            Projectile.height = diameter;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 90;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
            Projectile.aiStyle = -1;
            Projectile.alpha = 255; // 本体不可见，只画火球
            Projectile.noEnchantmentVisuals = true;
        }

        public override void AI()
        {
            // 静止不动
            Projectile.velocity = Vector2.Zero;

            if (!_initialized)
            {
                _initialized = true;
                _fireball = new FireballEffect
                {
                    Position = Projectile.Center,
                    Radius = FireballRadius,
                    Lifetime = 90,
                    RingCount = 7,
                };
            }

            _fireball.Position = Projectile.Center;
            _fireball.Update();

            // 隐形但提供光源，体现火球存在
            Lighting.AddLight(Projectile.Center, 1f, 0.4f, 0.1f);

            if (_fireball.IsDone)
                Projectile.Kill();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            _fireball?.Draw();
            return false; // 不绘制本体贴图（隐形），只画火球
        }
    }
}
