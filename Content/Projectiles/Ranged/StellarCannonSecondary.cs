using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public class StellarCannonSecondary : ModProjectile
    {
        private int _targetNPC = -1;
        private bool _hasSplit = false;

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 120;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 0.5f;
        }

        public override void AI()
        {
            if (Projectile.localAI[0] % 5 == 0)
            {
                _targetNPC = FindTarget();
            }
            Projectile.localAI[0]++;

            if (_targetNPC >= 0 && _targetNPC < Main.npc.Length)
            {
                NPC target = Main.npc[_targetNPC];
                if (target.active && target.CanBeChasedBy())
                {
                    Vector2 targetDir = target.Center - Projectile.Center;
                    targetDir.Normalize();
                    Vector2 currentDir = Projectile.velocity.SafeNormalize(Vector2.Zero);

                    float angleDiff = targetDir.ToRotation() - currentDir.ToRotation();
                    angleDiff = MathHelper.WrapAngle(angleDiff);
                    // ★ 增大转弯半径：减小 maxTurn，使转向更平缓
                    float maxTurn = 0.06f; // 从 0.2 降至 0.08
                    angleDiff = MathHelper.Clamp(angleDiff, -maxTurn, maxTurn);

                    Vector2 newDir = currentDir.RotatedBy(angleDiff);
                    float speed = Projectile.velocity.Length();
                    Projectile.velocity = newDir * speed;
                }
                else
                {
                    _targetNPC = -1;
                }
            }

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(3))
            {
                Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.Shadowflame, 0f, 0f, 0, default, 1f);
                dust.noGravity = true;
                dust.velocity = -Projectile.velocity * 0.05f;
                dust.alpha = 100;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Split(Projectile.Center);
            Projectile.Kill();
        }

        public override void OnKill(int timeLeft)
        {
            if (!_hasSplit)
            {
                Split(Projectile.Center);
            }
        }

        private void Split(Vector2 center)
        {
            if (_hasSplit) return;
            _hasSplit = true;

            int count = Main.rand.Next(5, 7);
            float speed = Main.rand.NextFloat(5f, 9f);
            int damage = (int)(Projectile.damage * 0.5f);

            for (int i = 0; i < count; i++)
            {
                float angle = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 velocity = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * speed;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, velocity,
                    ModContent.ProjectileType<StellarCannonTertiary>(), damage, Projectile.knockBack * 0.5f, Projectile.owner);
            }

            for (int i = 0; i < 8; i++)
            {
                Vector2 pos = center + Main.rand.NextVector2Circular(15f, 15f);
                Dust dust = Dust.NewDustDirect(pos, 0, 0, DustID.Shadowflame, 0f, 0f, 0, default, 1.2f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(1f, 2f);
                dust.alpha = 100;
            }
        }

        private int FindTarget()
        {
            int closest = -1;
            float closestDist = 400f;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.friendly) continue;
                float dist = Vector2.Distance(Projectile.Center, npc.Center);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = npc.whoAmI;
                }
            }
            return closest;
        }
        public override bool PreDraw(ref Color lightColor)
        {
            // 只有十字星（同一套紫色暗色系）
            OrbVisual.DrawStandalone(Projectile, new OrbStyle
            {
                Scale = 0.70f,
                CrossThicknessScale = 1.5f,
                DarkOutline = true,
                SoftMask = ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbWide").Value,
                HaloColor = new Color(95, 45, 175),
                BodyColor = new Color(150, 80, 235),
                CoreColor = new Color(175, 105, 255),
                DrawEllipse = false,
                DrawTrail = false,
            });
            return false;
        }

    }
}