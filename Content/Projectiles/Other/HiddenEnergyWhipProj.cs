using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Buffs;
using TheStarGodSword.Content.DamageClasses;

namespace TheStarGodSword.Content.Projectiles.Other
{
    /// <summary>
    /// 隐能鞭射弹：使用原版鞭类控制点/碰撞，绘制成金色能量链。
    /// 伤害类型为近战/召唤混合，可同时享受近战和召唤加成。
    /// </summary>
    public class HiddenEnergyWhipProj : ModProjectile
    {
        public override void SetStaticDefaults()
        {
            // 让该射弹使用原版鞭类碰撞判定
            ProjectileID.Sets.IsAWhip[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.DefaultToWhip();
            Projectile.DamageType = ModContent.GetInstance<MeleeSummonHybrid>();
            Projectile.WhipSettings.RangeMultiplier = 0.9f; // 范围稍微下降
        }

        public override void AI()
        {
            // 挥舞时沿鞭身随机冒金色粒子，增加视觉表现
            List<Vector2> list = new List<Vector2>();
            Projectile.FillWhipControlPoints(Projectile, list);
            if (list.Count > 0 && Main.rand.NextBool(2))
            {
                Vector2 pos = list[Main.rand.Next(list.Count)];
                Dust.NewDustPerfect(pos, DustID.GoldFlame, Vector2.Zero, 80, default, 1.2f).noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 标记为玩家召唤物攻击目标，同时保留近战/召唤混合伤害
            Main.player[Projectile.owner].MinionAttackTargetNPC = target.whoAmI;

            // 命中时给敌人挂上隐能侵蚀：后续近战/召唤伤害 +20%，并触发次生碎片
            target.AddBuff(ModContent.BuffType<HiddenEnergyMarkDebuff>(), 600);

            // 命中时爆一点金色粒子
            for (int i = 0; i < 4; i++)
            {
                Dust.NewDustPerfect(target.Center, DustID.GoldFlame,
                    Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.3f).noGravity = true;
            }

            // 鞭类多段命中惩罚
            Projectile.damage = (int)(Projectile.damage * 0.5f);
            if (Projectile.damage < 1)
                Projectile.damage = 1;
        }

        // 示例模组式绘制：绘制连接线 + 按贴图 spritesheet 绘制各段鞭身
        private void DrawLine(List<Vector2> list)
        {
            Texture2D texture = TextureAssets.FishingLine.Value;
            Rectangle frame = texture.Frame();
            Vector2 origin = new Vector2(frame.Width / 2, 2);

            Vector2 pos = list[0];
            for (int i = 0; i < list.Count - 1; i++)
            {
                Vector2 element = list[i];
                Vector2 diff = list[i + 1] - element;

                float rotation = diff.ToRotation() - MathHelper.PiOver2;
                Color color = Lighting.GetColor(element.ToTileCoordinates(), Color.Gold);
                Vector2 scale = new Vector2(1, (diff.Length() + 2) / frame.Height);

                Main.EntitySpriteDraw(texture, pos - Main.screenPosition, frame, color, rotation, origin, scale, SpriteEffects.None, 0);

                pos += diff;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            List<Vector2> list = new List<Vector2>();
            Projectile.FillWhipControlPoints(Projectile, list);

            DrawLine(list);

            SpriteEffects flip = Projectile.spriteDirection < 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            Texture2D texture = TextureAssets.Projectile[Type].Value;

            Vector2 pos = list[0];

            for (int i = 0; i < list.Count - 1; i++)
            {
                // 这些尺寸参考 ExampleMod 示例鞭子，按你的 HiddenEnergyWhipProj.png 可自行微调
                Rectangle frame = new Rectangle(0, 0, 10, 26); // 手柄
                Vector2 origin = new Vector2(5, 8);
                float scale = 1;

                if (i == list.Count - 2)
                {
                    frame.Y = 74;
                    frame.Height = 18;

                    Projectile.GetWhipSettings(Projectile, out float timeToFlyOut, out int _, out float _);
                    float t = Timer / timeToFlyOut;
                    scale = MathHelper.Lerp(0.5f, 1.5f, Utils.GetLerpValue(0.1f, 0.7f, t, true) * Utils.GetLerpValue(0.9f, 0.7f, t, true));
                }
                else if (i > 10)
                {
                    frame.Y = 58;
                    frame.Height = 16;
                }
                else if (i > 5)
                {
                    frame.Y = 42;
                    frame.Height = 16;
                }
                else if (i > 0)
                {
                    frame.Y = 26;
                    frame.Height = 16;
                }

                Vector2 element = list[i];
                Vector2 diff = list[i + 1] - element;

                float rotation = diff.ToRotation() - MathHelper.PiOver2;
                Color color = Lighting.GetColor(element.ToTileCoordinates());

                Main.EntitySpriteDraw(texture, pos - Main.screenPosition, frame, color, rotation, origin, scale, flip, 0);

                pos += diff;
            }

            return false;
        }

        private float Timer
        {
            get => Projectile.ai[0];
            set => Projectile.ai[0] = value;
        }
    }
}
