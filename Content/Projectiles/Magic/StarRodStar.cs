using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Magic
{
    /// <summary>
    /// 星星棒射弹：从光标上方降下，带有旋转、残影、光晕和星尘尾迹。
    /// </summary>
    public class StarRodStar : ModProjectile
    {
        private const int TrailDustId = 15;
        private const int DeflectDustId1 = 57;
        private const int DeflectDustId2 = 58;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 10;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.scale = 1f;
            Projectile.alpha = 0;

            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 2;
            Projectile.timeLeft = 300;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.light = 1f;
        }

        public override void AI()
        {
            // ai[1] == 1f：智能星星射弹。
            // 飞行 300 像素后进行一次偏折，转向离射弹最近的敌人；
            // 偏折角度最多 45 度，ai[2] < 0 表示已经偏折过。
            if (Projectile.ai[1] == 1f && Projectile.ai[2] >= 0f)
            {
                Projectile.ai[2] += Projectile.velocity.Length();

                if (Projectile.ai[2] >= 300f)
                {
                    Projectile.ai[2] = -1f;
                    DeflectTowardNearestEnemy();
                }
            }

            // ai[0] == 1f 时不额外施加下落重力，初始速度直接决定飞行方向；
            // 否则保留原本的缓慢下落效果。
            if (Projectile.ai[0] != 1f)
            {
                Projectile.velocity.Y = MathHelper.Min(Projectile.velocity.Y + 0.08f, 20f);
            }

            // 星星自转。
            Projectile.rotation += 0.15f;

            Lighting.AddLight(Projectile.Center, 1.1f, 0.85f, 0.25f);

            if (Main.netMode == NetmodeID.Server)
                return;

            // 15 号尘埃尾迹。
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(
                    Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
                    TrailDustId,
                    -Projectile.velocity * 0.05f + Main.rand.NextVector2Circular(0.6f, 0.6f),
                    100,
                    default,
                    0.95f);
                d.noGravity = true;
                d.fadeIn = 0.2f;
            }
        }

        private void DeflectTowardNearestEnemy()
        {
            NPC target = FindNearestNPC(Projectile.Center);
            if (target == null)
                return;

            float currentAngle = Projectile.velocity.ToRotation();
            Vector2 predictedTargetPosition = PredictTargetPosition(target);
            float targetAngle = (predictedTargetPosition - Projectile.Center).ToRotation();
            float difference = MathHelper.WrapAngle(targetAngle - currentAngle);

            // 偏折角度上限 45 度。
            const float MaxDeflection = MathHelper.Pi / 4f;
            float appliedDeflection = MathHelper.Clamp(difference, -MaxDeflection, MaxDeflection);

            Projectile.velocity = Projectile.velocity.RotatedBy(appliedDeflection);

            if (Main.netMode == NetmodeID.Server)
                return;

            // 偏折/转向特效：57、58 号尘埃。
            for (int i = 0; i < 10; i++)
            {
                int dustType = i % 2 == 0 ? DeflectDustId1 : DeflectDustId2;

                Dust d = Dust.NewDustPerfect(
                    Projectile.Center + Main.rand.NextVector2Circular(9f, 9f),
                    dustType,
                    Main.rand.NextVector2Circular(2.2f, 2.2f),
                    0,
                    default,
                    1.05f);
                d.noGravity = true;
            }
        }

        private Vector2 PredictTargetPosition(NPC target)
        {
            float projectileSpeed = Projectile.velocity.Length();
            if (projectileSpeed <= 0.01f)
                return target.Center;

            Vector2 predictedPosition = target.Center;

            // 迭代几次，让预判点逐步逼近实际拦截位置。
            for (int i = 0; i < 3; i++)
            {
                float travelTime = Vector2.Distance(Projectile.Center, predictedPosition) / projectileSpeed;
                predictedPosition = target.Center + target.velocity * travelTime;
            }

            return predictedPosition;
        }

        private NPC FindNearestNPC(Vector2 position)
        {
            NPC nearest = null;
            float nearestDistance = float.MaxValue;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy() || npc.friendly)
                    continue;

                float distance = Vector2.Distance(position, npc.Center);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = npc;
                }
            }

            return nearest;
        }


        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.netMode == NetmodeID.Server)
                return;

            // 消散特效：57、58 号尘埃。
            for (int i = 0; i < 8; i++)
            {
                int dustType = i % 2 == 0 ? DeflectDustId1 : DeflectDustId2;

                Dust d = Dust.NewDustPerfect(
                    target.Center + Main.rand.NextVector2Circular(target.width * 0.4f, target.height * 0.4f),
                    dustType,
                    Main.rand.NextVector2Circular(3.2f, 3.2f),
                    0,
                    default,
                    1.1f);
                d.noGravity = true;
            }
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.netMode == NetmodeID.Server)
                return;

            // 消散特效：57、58 号尘埃。
            for (int i = 0; i < 12; i++)
            {
                int dustType = i % 2 == 0 ? DeflectDustId1 : DeflectDustId2;

                Dust d = Dust.NewDustPerfect(
                    Projectile.Center + Main.rand.NextVector2Circular(13f, 13f),
                    dustType,
                    Main.rand.NextVector2Circular(3.6f, 3.6f),
                    0,
                    default,
                    1.15f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Vector2 origin = texture.Size() / 2f;
            float pulse = 0.9f + 0.1f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 7f);

            // 残影。
            for (int i = 0; i < Projectile.oldPos.Length; i++)
            {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;

                float progress = 1f - i / (float)Projectile.oldPos.Length;
                Color trailColor = new Color(255, 220, 110, 0) * (0.30f * progress);

                Main.EntitySpriteDraw(
                    texture,
                    Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition,
                    null,
                    trailColor,
                    Projectile.oldRot[i],
                    origin,
                    Projectile.scale * (0.8f + progress * 0.2f),
                    SpriteEffects.None,
                    0);
            }

            // 多层光晕。
            for (int i = 0; i < 3; i++)
            {
                float scale = Projectile.scale * (1.2f + i * 0.22f) * pulse;
                Color glowColor = new Color(255, 210, 80, 0) * (0.22f - i * 0.05f);

                Main.EntitySpriteDraw(
                    texture,
                    Projectile.Center - Main.screenPosition,
                    null,
                    glowColor,
                    Projectile.rotation,
                    origin,
                    scale,
                    SpriteEffects.None,
                    0);
            }

            return true;
        }
    }
}
