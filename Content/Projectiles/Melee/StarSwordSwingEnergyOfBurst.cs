using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarSwordSwingEnergyOfBurst : ModProjectile
    {

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.AllowsContactDamageFromJellyfish[Type] = true;
            Main.projFrames[Type] = 4;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 3;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.ownerHitCheck = true;
            Projectile.ownerHitCheckDistance = 300f;
            Projectile.usesOwnerMeleeHitCD = true;
            Projectile.stopsDealingDamageAfterPenetrateHits = true;

            Projectile.aiStyle = ProjAIStyleID.NightsEdge;
            AIType = ProjectileID.Excalibur;
            Projectile.noEnchantmentVisuals = true;
        }

        public override void PostAI()
        {
            // 修正旋转以匹配贴图方向，同时影响绘制和伤害判定
            // 向左挥砍时旋转180°，使贴图和hitbox保持一致
            if (Projectile.ai[0] < 0)
            {
                Projectile.rotation += MathHelper.Pi;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 position = Projectile.Center - Main.screenPosition;
            // 直接引用原版那张白色挥砍弧光，靠下面的颜色各自上色
            Texture2D texture = VanillaProjectileTextures.SlashArc();
            Rectangle sourceRectangle = texture.Frame(1, 4);
            Vector2 origin = sourceRectangle.Size() / 2f;

            float direction = Projectile.ai[0];
            float percentageOfLife = Projectile.localAI[0] / Projectile.ai[1];
            float lerpTime = Utils.Remap(percentageOfLife, 0f, 0.6f, 0f, 1f) * Utils.Remap(percentageOfLife, 0.6f, 1f, 1f, 0f);
            float lightingColor = Lighting.GetColor(Projectile.Center.ToTileCoordinates()).ToVector3().Length() / (float)Math.Sqrt(3.0);
            lightingColor = Utils.Remap(lightingColor, 0.2f, 1f, 0f, 1f);

            // 星星主题颜色
        // 复制 StarSwordSwingEnergyOfFusionStarSword.cs 的内容
        // 只修改 PreDraw 中的颜色变量：
            Color backDarkColor = new Color(180, 100, 30);      // 暖橙色
            Color middleMediumColor = new Color(255, 200, 50);  // 亮金
            Color frontLightColor = new Color(255, 230, 180);   // 暖白
            Color whiteTimesLerpTime = Color.White * lerpTime * 0.5f;
            whiteTimesLerpTime.A = (byte)(whiteTimesLerpTime.A * (1f - lightingColor));
            Color faintLightingColor = whiteTimesLerpTime * lightingColor * 0.5f;
            faintLightingColor.G = (byte)(faintLightingColor.G * lightingColor);
            faintLightingColor.B = (byte)(faintLightingColor.R * (0.25f + lightingColor * 0.75f));

            // 尺寸放大：使用 Projectile.scale * 1.6f（比之前大）
            float scale = Projectile.scale * 1.6f;

            // PostAI 中已修正 Projectile.rotation，直接使用即可
            float drawRotation = Projectile.rotation;
            SpriteEffects spriteEffects = SpriteEffects.None;

            // 图层深度：1f 确保在剑之上
            float layerDepth = 1f;

            // 绘制层
            Main.EntitySpriteDraw(texture, position, sourceRectangle, backDarkColor * lightingColor * lerpTime,
                drawRotation + direction * MathHelper.PiOver4 * -1f * (1f - percentageOfLife),
                origin, scale, spriteEffects, layerDepth);

            Main.EntitySpriteDraw(texture, position, sourceRectangle, faintLightingColor * 0.15f,
                drawRotation + direction * 0.01f, origin, scale, spriteEffects, layerDepth);

            Main.EntitySpriteDraw(texture, position, sourceRectangle, middleMediumColor * lightingColor * lerpTime * 0.3f,
                drawRotation, origin, scale, spriteEffects, layerDepth);

            Main.EntitySpriteDraw(texture, position, sourceRectangle, frontLightColor * lightingColor * lerpTime * 0.5f,
                drawRotation, origin, scale * 0.975f, spriteEffects, layerDepth);

            Main.EntitySpriteDraw(texture, position, texture.Frame(1, 4, 0, 3), Color.White * 0.6f * lerpTime,
                drawRotation + direction * 0.01f, origin, scale, spriteEffects, layerDepth);

            Main.EntitySpriteDraw(texture, position, texture.Frame(1, 4, 0, 3), Color.White * 0.5f * lerpTime,
                drawRotation + direction * -0.05f, origin, scale * 0.8f, spriteEffects, layerDepth);

            Main.EntitySpriteDraw(texture, position, texture.Frame(1, 4, 0, 3), Color.White * 0.4f * lerpTime,
                drawRotation + direction * -0.1f, origin, scale * 0.6f, spriteEffects, layerDepth);

            // 星星闪光（也使用同样的 scale 和 layerDepth）
            for (float i = 0f; i < 8f; i += 1f)
            {
                float edgeRotation = drawRotation + direction * i * (MathHelper.Pi * -2f) * 0.025f + Utils.Remap(percentageOfLife, 0f, 1f, 0f, MathHelper.PiOver4) * direction;
                Vector2 drawPos = position + edgeRotation.ToRotationVector2() * ((float)texture.Width * 0.5f - 6f) * scale;
                DrawPrettyStarSparkle(Projectile.Opacity, SpriteEffects.None, drawPos,
                    new Color(255, 255, 255, 0) * lerpTime * (i / 9f),
                    middleMediumColor, percentageOfLife, 0f, 0.5f, 0.5f, 1f,
                    edgeRotation, new Vector2(0f, Utils.Remap(percentageOfLife, 0f, 1f, 3f, 0f)) * scale, Vector2.One * scale,
                    layerDepth);
            }

            Vector2 drawPos2 = position + (drawRotation + Utils.Remap(percentageOfLife, 0f, 1f, 0f, MathHelper.PiOver4) * direction).ToRotationVector2() * ((float)texture.Width * 0.5f - 4f) * scale;
            DrawPrettyStarSparkle(Projectile.Opacity, SpriteEffects.None, drawPos2,
                new Color(255, 255, 255, 0) * lerpTime * 0.5f,
                middleMediumColor, percentageOfLife, 0f, 0.5f, 0.5f, 1f,
                0f, new Vector2(2f, Utils.Remap(percentageOfLife, 0f, 1f, 4f, 1f)) * scale, Vector2.One * scale,
                layerDepth);

            return false;
        }

        // 辅助绘制星星闪光（添加 layerDepth 参数）
        private static void DrawPrettyStarSparkle(float opacity, SpriteEffects dir, Vector2 drawPos, Color drawColor, Color shineColor, float flareCounter, float fadeInStart, float fadeInEnd, float fadeOutStart, float fadeOutEnd, float rotation, Vector2 scale, Vector2 fatness, float layerDepth = 0f)
        {
            Texture2D sparkleTexture = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Color bigColor = shineColor * opacity * 0.5f;
            bigColor.A = 0;
            Vector2 origin = sparkleTexture.Size() / 2f;
            Color smallColor = drawColor * 0.5f;
            float lerpValue = Utils.GetLerpValue(fadeInStart, fadeInEnd, flareCounter, clamped: true) * Utils.GetLerpValue(fadeOutEnd, fadeOutStart, flareCounter, clamped: true);
            Vector2 scaleLeftRight = new Vector2(fatness.X * 0.5f, scale.X) * lerpValue;
            Vector2 scaleUpDown = new Vector2(fatness.Y * 0.5f, scale.Y) * lerpValue;
            bigColor *= lerpValue;
            smallColor *= lerpValue;
            Main.EntitySpriteDraw(sparkleTexture, drawPos, null, bigColor, MathHelper.PiOver2 + rotation, origin, scaleLeftRight, dir, layerDepth);
            Main.EntitySpriteDraw(sparkleTexture, drawPos, null, bigColor, 0f + rotation, origin, scaleUpDown, dir, layerDepth);
            Main.EntitySpriteDraw(sparkleTexture, drawPos, null, smallColor, MathHelper.PiOver2 + rotation, origin, scaleLeftRight * 0.6f, dir, layerDepth);
            Main.EntitySpriteDraw(sparkleTexture, drawPos, null, smallColor, 0f + rotation, origin, scaleUpDown * 0.6f, dir, layerDepth);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            ParticleOrchestrator.RequestParticleSpawn(clientOnly: false, ParticleOrchestraType.Excalibur,
                new ParticleOrchestraSettings { PositionInWorld = Main.rand.NextVector2FromRectangle(target.Hitbox) },
                Projectile.owner);
            hit.HitDirection = (Main.player[Projectile.owner].Center.X < target.Center.X) ? 1 : (-1);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            ParticleOrchestrator.RequestParticleSpawn(clientOnly: false, ParticleOrchestraType.Excalibur,
                new ParticleOrchestraSettings { PositionInWorld = Main.rand.NextVector2FromRectangle(target.Hitbox) },
                Projectile.owner);
            info.HitDirection = (Main.player[Projectile.owner].Center.X < target.Center.X) ? 1 : (-1);
        }
    }
}