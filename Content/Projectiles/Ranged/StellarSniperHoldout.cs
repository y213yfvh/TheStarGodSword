using System;
using TheStarGodSword.Helpers;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    /// <summary>
    /// 狙击枪 Holdout —— 60帧瞄准前摇，绘制激光瞄准线，最后发射子弹
    /// </summary>
    public class StellarSniperHoldout : ModProjectile
    {
        private bool _fired;
        private int _storedDamage;
        private int _windUpFrames;        // 实际前摇帧数（受攻速影响）

        private Player Owner => Main.player[Projectile.owner];
        private float Progress => _windUpFrames > 0 ? Math.Min(Projectile.localAI[0] / (float)_windUpFrames, 1f) : 1f;

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.hide = false;
            Projectile.timeLeft = 3600;
        }

        public override void AI()
        {
            Player owner = Owner;

            if (owner.dead || !owner.active || owner.HeldItem?.type != ModContent.ItemType<Items.Weapons.Ranged.StellarSniper>())
            {
                Projectile.Kill();
                return;
            }
            if (!_fired)
                owner.direction = Main.MouseWorld.X > owner.Center.X ? 1 : -1;

            Projectile.Center = owner.RotatedRelativePoint(owner.MountedCenter);
            Projectile.velocity = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitY);

            // 第一帧：缓存伤害和前摇帧数（同步玩家攻速）
            if (Projectile.localAI[0] == 0)
            {
                _storedDamage = owner.GetWeaponDamage(owner.HeldItem);
                _windUpFrames = owner.itemAnimationMax;
                if (_windUpFrames <= 0) _windUpFrames = 90;
            }

            if (!_fired)
            {
                Projectile.localAI[0]++;

                if (Projectile.localAI[0] >= _windUpFrames)
                    Fire(owner);

                // 枪口粒子（固定在枪口附近）
                if (Main.rand.NextFloat() < Progress * 0.6f)
                {
                    Vector2 dir = Projectile.velocity;
                    Vector2 muzzlePos = owner.MountedCenter + dir * 75f;
                    Dust d = Dust.NewDustPerfect(muzzlePos + Main.rand.NextVector2Circular(3f, 3f), DustID.GoldFlame,
                        dir * Main.rand.NextFloat(0.5f, 2f), 100, default, 1f + Progress);
                    d.noGravity = true;
                }
            }
        }

        private void Fire(Player owner)
        {
            _fired = true;
            Vector2 fireDir = Projectile.velocity;
            Vector2 muzzlePos = owner.MountedCenter + fireDir * 50f;

            Projectile.NewProjectile(owner.GetSource_ItemUse(owner.HeldItem), muzzlePos,
                fireDir * 15f, ModContent.ProjectileType<StellarSniperShot>(),
                _storedDamage, Projectile.knockBack, owner.whoAmI);

            SoundEngine.PlaySound(SoundID.Item40, owner.Center);

            for (int i = 0; i < 15; i++)
                Dust.NewDustPerfect(muzzlePos, DustID.GoldFlame,
                    fireDir * Main.rand.NextFloat(2f, 6f) + Main.rand.NextVector2Circular(2f, 2f),
                    150, default, 2f).noGravity = true;

            // 后坐 + 震屏
            owner.velocity -= fireDir * 8f;
            ScreenShake.Add("StellarSniper", owner.Center, -fireDir, 5f, 8f, 15);

            Projectile.Kill();
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool PreDraw(ref Color lightColor)
        {
            if (_fired) return false;

            Player owner = Owner;
            int itemType = ModContent.ItemType<Items.Weapons.Ranged.StellarSniper>();
            Texture2D weaponTex = TextureAssets.Item[itemType].Value;
            if (weaponTex == null) return false;

            Vector2 direction = Projectile.velocity;
            float rotation = direction.ToRotation();
            SpriteEffects fx = SpriteEffects.None;
            Vector2 origin = new Vector2(0, weaponTex.Height / 2f);
            if (System.Math.Abs(rotation) > MathHelper.PiOver2)
                fx = SpriteEffects.FlipVertically;

            Vector2 drawPos = owner.MountedCenter - Main.screenPosition;
            drawPos += direction * 10f;
            drawPos += new Vector2(0f, owner.gfxOffY);

            Main.EntitySpriteDraw(weaponTex, drawPos, null, lightColor, rotation, origin, Projectile.scale, fx, 0);
            return false;
        }
    }
}
