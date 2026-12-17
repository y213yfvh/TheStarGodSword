using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 星辉激光隐形射弹 —— 帧伤，独立无敌帧，同帧不重复命中
    /// </summary>
    public class StarLaserShot : ModProjectile
    {
        private static int[] _lastHitFrame = new int[Main.maxNPCs];

        public override void SetDefaults()
        {
            Projectile.width = 60;
            Projectile.height = 60;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 99;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 50;
            Projectile.extraUpdates = 49;         // 50 tick/帧，速度60→3000px射程
            Projectile.hide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
        }

        public override bool? CanHitNPC(NPC target)
        {
            // 同帧不重复命中同一敌人
            int frame = (int)Main.GameUpdateCount;
            if (_lastHitFrame[target.whoAmI] == frame)
                return false;
            return null;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            _lastHitFrame[target.whoAmI] = (int)Main.GameUpdateCount;
        }

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
