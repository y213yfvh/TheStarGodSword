using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using TheStarGodSword.Content.Projectiles.Melee;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class ChaosCodexHoldout : ModProjectile
    {
        private int _storedDamage;
        private int _chargeFrames = 25;
        private int _pattern;
        private bool _fired;

        private Player Owner => Main.player[Projectile.owner];

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 3600;
        }

        public override void AI()
        {
            Player owner = Owner;
            if (owner.dead || !owner.active || owner.HeldItem?.type != ModContent.ItemType<Items.Weapons.Magic.StellarChaosCodex>())
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = owner.RotatedRelativePoint(owner.MountedCenter);
            Projectile.velocity = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitY);
            owner.direction = Projectile.velocity.X > 0 ? 1 : -1;

            if (Projectile.localAI[0] == 0)
            {
                _storedDamage = owner.GetWeaponDamage(owner.HeldItem);
                _pattern = Main.rand.Next(5);
            }

            Projectile.localAI[0]++;

            if (Projectile.localAI[0] == 1)
            {
                _storedDamage = owner.GetWeaponDamage(owner.HeldItem);
                _pattern = Main.rand.Next(8);
            }

            if (Projectile.localAI[0] >= _chargeFrames && !_fired)
                Fire(owner);
        }

        private void Fire(Player owner)
        {
            _fired = true;
            Vector2 dir = Projectile.velocity;
            Vector2 muzzle = owner.MountedCenter + dir * 40f;
            int d = _storedDamage;

            switch (_pattern)
            {
                case 0: // 小黑洞弹幕
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 vel = dir.RotatedBy((i - 2) * 0.12f) * 12f;
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<GodCannonShot>(), d / 4, 3f, owner.whoAmI, 2, 1f);
                    }
                    break;

                case 1: // 追踪类星体扇射
                    for (int i = 0; i < 7; i++)
                    {
                        Vector2 vel = dir.RotatedBy((i - 3) * 0.18f) * 14f;
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<QuasarBlast>(), d / 4, 2f, owner.whoAmI);
                    }
                    break;

                case 2: // 星爆散射环
                    for (int i = 0; i < 48; i++)
                    {
                        float angle = MathHelper.TwoPi * i / 48f;
                        Vector2 vel = angle.ToRotationVector2() * 14f;
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<StarBurstSecondary>(), d / 12, 1f, owner.whoAmI);
                    }
                    break;

                case 3: // 追踪黑洞
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle,
                        dir * 16f, ModContent.ProjectileType<BlackHoleLaunched>(),
                        d * 2, 5f, owner.whoAmI);
                    break;

                case 4: // 加农炮散射
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 vel = dir.RotatedBy((i - 3.5f) * 0.12f) * (10f + Math.Abs(i - 3.5f) * 1.5f);
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<StellarCannonSecondary>(), d / 4, 1.5f, owner.whoAmI);
                    }
                    break;

                case 5: // 匕首风暴
                    for (int i = 0; i < 16; i++)
                    {
                        float angle = MathHelper.TwoPi * i / 16f + Main.rand.NextFloat(-0.1f, 0.1f);
                        Vector2 vel = angle.ToRotationVector2() * (10f + Main.rand.NextFloat(3f));
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<StellarDaggerProjectile>(), d / 5, 2f, owner.whoAmI);
                    }
                    break;

                case 6: // 主星爆扫射
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 vel = dir.RotatedBy(Main.rand.NextFloat(-0.4f, 0.4f)) * (12f + Main.rand.NextFloat(4f));
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<StarBurstProjectile>(), d / 3, 3f, owner.whoAmI);
                    }
                    break;

                case 7: // 混合：类星体+加农炮
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 vel = dir.RotatedBy((i - 1.5f) * 0.25f) * 13f;
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<QuasarBlast>(), d / 4, 2f, owner.whoAmI);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 vel = dir.RotatedBy((i - 1.5f) * 0.2f) * 11f;
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle, vel,
                            ModContent.ProjectileType<StellarCannonSecondary>(), d / 4, 1.5f, owner.whoAmI);
                    }
                    break;
            }

            SoundEngine.PlaySound(SoundID.Item43, owner.Center);
            for (int i = 0; i < 10; i++)
                Dust.NewDustPerfect(muzzle, DustID.PurpleCrystalShard,
                    dir * Main.rand.NextFloat(2f, 5f) + Main.rand.NextVector2Circular(2f, 2f),
                    100, default, 1.5f).noGravity = true;

            Projectile.Kill();
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool PreDraw(ref Color lightColor)
        {
            Player owner = Owner;
            int itemType = ModContent.ItemType<Items.Weapons.Magic.StellarChaosCodex>();
            Texture2D tex = TextureAssets.Item[itemType].Value;
            if (tex == null) return false;

            Vector2 direction = Projectile.velocity;
            float rotation = direction.ToRotation();
            SpriteEffects fx = direction.X < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Vector2 origin = new Vector2(0, tex.Height / 2f);
            Vector2 drawPos = Projectile.Center - Main.screenPosition;

            float progress = Projectile.localAI[0] / _chargeFrames;
            Color glow = Color.Lerp(Color.Black, new Color(180, 60, 255), progress);
            Color drawColor = new Color(
                (int)(lightColor.R * 0.5f + glow.R * 0.5f),
                (int)(lightColor.G * 0.5f + glow.G * 0.5f),
                (int)(lightColor.B * 0.5f + glow.B * 0.5f));

            Main.spriteBatch.Draw(tex, drawPos, null, drawColor, rotation, origin, 1f, fx, 0f);
            return false;
        }
    }
}
