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
    /// 黑洞炮蓄力 Holdout —— 60秒蓄力，绘制瞄准激光，蓄满发射黑洞
    /// </summary>
    public class BlackHoleCannonHoldout : ModProjectile
    {
        private bool _fired;
        private int _storedDamage;
        private int _chargeFrames = 3600; // 60 秒

        private Player Owner => Main.player[Projectile.owner];
        private float Progress => Math.Min(Projectile.localAI[0] / (float)_chargeFrames, 1f);

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 7200;
        }

        public override void AI()
        {
            Player owner = Owner;

            if (owner.dead || !owner.active || owner.HeldItem?.type != ModContent.ItemType<Items.Weapons.Ranged.BlackHoleCannon>()
                || (!owner.channel && Projectile.localAI[0] < 300))
            {
                owner.itemAnimation = 0;
                owner.itemTime = 0;
                Projectile.Kill();
                return;
            }

            // 松手且满 5 秒 → 直接发射
            if (!owner.channel && Projectile.localAI[0] >= 300)
            {
                Fire(owner);
                return;
            }
            if (!_fired)
                owner.direction = Main.MouseWorld.X > owner.Center.X ? 1 : -1;

            Projectile.Center = owner.RotatedRelativePoint(owner.MountedCenter);
            Projectile.velocity = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitY);

            if (Projectile.localAI[0] == 0)
                _storedDamage = owner.GetWeaponDamage(owner.HeldItem);

            if (!_fired)
            {
                Projectile.localAI[0]++;

                // 已充能光点处粒子 + 每 30 帧发射次级弹幕
                int totalDots = 12;
                int framesPerDot = _chargeFrames / totalDots;

                // 每个亮起的光点提供 +6% 乘性减伤（在 AI 里结算，避免 PostDraw 只在客户端生效）
                int chargedCount = 0;
                for (int i = 0; i < totalDots; i++)
                    if (Projectile.localAI[0] >= i * framesPerDot)
                        chargedCount++;
                owner.endurance = 1f - (1f - owner.endurance) * (1f - chargedCount * 0.06f);
                for (int i = 0; i < totalDots; i++)
                {
                    bool charged = Projectile.localAI[0] >= i * framesPerDot;
                    if (!charged) continue;

                    float angle = MathHelper.TwoPi * i / totalDots - MathHelper.PiOver2 + Main.GameUpdateCount * 0.015f;
                    Vector2 dotPos = owner.MountedCenter + angle.ToRotationVector2() * 70f;

                    // 粒子
                    if (Main.rand.NextBool(4))
                    {
                        Dust d = Dust.NewDustPerfect(dotPos + Main.rand.NextVector2Circular(4f, 4f),
                            DustID.Electric, Vector2.Zero, 80, default, 1.2f);
                        d.noGravity = true;
                    }

                    // 变蓝瞬间发射一发
                    if (Projectile.localAI[0] == i * framesPerDot)
                    {
                        NPC target = FindNearestEnemy(owner);
                        Vector2 shootDir = target != null
                            ? (target.Center - dotPos).SafeNormalize(Vector2.UnitY)
                            : (dotPos - owner.Center).SafeNormalize(Vector2.UnitY);
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), dotPos,
                            shootDir * 8f, ModContent.ProjectileType<StellarCannonSecondary>(),
                            _storedDamage / 20, 2f, owner.whoAmI);
                    }
                }

                // 蓄满自动发射
                if (Projectile.localAI[0] >= _chargeFrames)
                    Fire(owner);
            }
        }

        private NPC FindNearestEnemy(Player owner)
        {
            NPC nearest = null;
            float minDist = 800f;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && !npc.friendly && npc.lifeMax > 5 && npc.CanBeChasedBy())
                {
                    float dist = Vector2.Distance(owner.Center, npc.Center);
                    if (dist < minDist) { minDist = dist; nearest = npc; }
                }
            }
            return nearest;
        }

        private void Fire(Player owner)
        {
            _fired = true;
            Vector2 fireDir = Projectile.velocity;
            Vector2 muzzlePos = owner.MountedCenter + fireDir * 55f;

            // 根据蓄力时间决定等级（直接对应神之炮的 tier）
            float chargeTime = Projectile.localAI[0] / 60f;
            int tier;
            float dmgMult, recoil, shakeStr, bhSize;
            int particles;
            if (chargeTime >= 60f)
            {
                tier = 0; bhSize = 4f; dmgMult = 1f; recoil = 12f; shakeStr = 10f; particles = 30;
            }
            else if (chargeTime >= 15f)
            {
                tier = 1; bhSize = 2f; dmgMult = 0.5f; recoil = 8f; shakeStr = 6f; particles = 20;
            }
            else
            {
                tier = 2; bhSize = 1f; dmgMult = 0.12f; recoil = 4f; shakeStr = 3f; particles = 10;
            }

            int dmg = (int)(_storedDamage * dmgMult);
            Projectile.NewProjectile(owner.GetSource_ItemUse(owner.HeldItem), muzzlePos,
                fireDir * 12f, ModContent.ProjectileType<GodCannonShot>(),
                dmg, Projectile.knockBack, owner.whoAmI, tier, bhSize);

            SoundEngine.PlaySound(SoundID.Item14, owner.Center);

            for (int i = 0; i < particles; i++)
                Dust.NewDustPerfect(muzzlePos, DustID.Shadowflame,
                    fireDir * Main.rand.NextFloat(2f, 8f) + Main.rand.NextVector2Circular(3f, 3f),
                    150, default, 2.5f).noGravity = true;

            owner.velocity -= fireDir * recoil;
            owner.itemAnimation = 0;
            owner.itemTime = 0;
            ScreenShake.Add("BlackHoleCannon", owner.Center, -fireDir, shakeStr, 10f, 20);

            Projectile.Kill();
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool PreDraw(ref Color lightColor)
        {
            if (_fired) return false;

            Player owner = Owner;
            int itemType = ModContent.ItemType<Items.Weapons.Ranged.BlackHoleCannon>();
            Texture2D weaponTex = TextureAssets.Item[itemType].Value;
            if (weaponTex == null) return false;

            Vector2 direction = Projectile.velocity;
            float rotation = direction.ToRotation();
            SpriteEffects fx = direction.X < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Vector2 origin = new Vector2(0, weaponTex.Height / 2f);
            Vector2 drawPos = Projectile.Center - Main.screenPosition;

            Color glow = Color.Lerp(Color.Black, new Color(180, 80, 255), Progress);
            Color drawColor = new Color(
                (int)(lightColor.R * 0.6f + glow.R * 0.4f),
                (int)(lightColor.G * 0.6f + glow.G * 0.4f),
                (int)(lightColor.B * 0.6f + glow.B * 0.4f));
            Main.spriteBatch.Draw(weaponTex, drawPos, null, drawColor,
                rotation, origin, 1f, fx, 0f);

            // ── 12 个蓄力光点环绕玩家 ──
            var tex = TextureAssets.MagicPixel.Value;
            int totalDots = 12;
            int framesPerDot = _chargeFrames / totalDots;
            float dotRadius = 70f;
            int dotSize = 6;

            for (int i = 0; i < totalDots; i++)
            {
                float angle = MathHelper.TwoPi * i / totalDots - MathHelper.PiOver2 + Main.GameUpdateCount * 0.015f;
                Vector2 dotPos = owner.MountedCenter + angle.ToRotationVector2() * dotRadius - Main.screenPosition;
                bool charged = Projectile.localAI[0] >= i * framesPerDot;

                Color dotColor = charged
                    ? new Color(80, 160, 255) * (0.8f + (float)Math.Sin(Main.GameUpdateCount * 0.08f + i) * 0.2f)
                    : new Color(255, 200, 40) * 0.85f;

                // 外圈光晕
                Rectangle glowRect = new Rectangle(
                    (int)(dotPos.X - dotSize), (int)(dotPos.Y - dotSize),
                    dotSize * 2, dotSize * 2);
                Main.spriteBatch.Draw(tex, glowRect, null, dotColor * 0.3f, 0f, Vector2.Zero, SpriteEffects.None, 0f);

                // 中心亮点
                Rectangle dotRect = new Rectangle(
                    (int)(dotPos.X - dotSize / 2f), (int)(dotPos.Y - dotSize / 2f),
                    dotSize, dotSize);
                Main.spriteBatch.Draw(tex, dotRect, null, dotColor, 0f, Vector2.Zero, SpriteEffects.None, 0f);
            }

            return false;
        }
    }
}