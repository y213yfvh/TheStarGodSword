using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Helpers.Vfx;

namespace TheStarGodSword.Content.Projectiles.Ranged
{
    public enum StarShootLook
    {
        Gold,
        Endless,
        Magic,
    }

    /// <summary>
    /// StarShoot 系列的外观：和试验杖的十字光弹同一套（椭圆 + 十字 + 拖尾），
    /// 体积缩小 30%。只画外观，不改判定/伤害/AI。
    ///
    /// 批量绘制：每个 StarShoot 的 PreDraw 不再各自 Begin/End；
    /// 一帧里第一个被画的 StarShoot 负责把全部 StarShoot 一次画完（只有一个加法批次）。
    /// 否则 Ω 机枪的 ~720 枚弹幕每帧会做 ~720 次批次切换。
    /// </summary>
    public static class StarShootVisual
    {
        /// <summary>相对实验杖射弹的缩放（缩小 30%）。</summary>
        private const float StyleScale = 0.70f;
        private const float CullMargin = 260f;

        private static readonly Color CoreColor = new Color(255, 250, 230);
        private static readonly Color BodyColor = new Color(255, 208, 110);
        private static readonly Color HaloColor = new Color(255, 160, 60);

        private static Asset<Texture2D> _endlessAsset;
        private static Asset<Texture2D> _magicAsset;
        private static int _typeGold = -1;
        private static int _typeEndless = -1;
        private static int _typeMagic = -1;

        // 上一次批量绘制的帧号（Main.GameUpdateCount）
        private static long _lastFlushFrame = long.MinValue;
        private static bool _flushing;

        public static void ClearCache()
        {
            _endlessAsset = null;
            _magicAsset = null;
            _typeGold = -1;
            _typeEndless = -1;
            _typeMagic = -1;
            _lastFlushFrame = long.MinValue;
        }

        private static void EnsureTypes()
        {
            if (_typeGold >= 0)
                return;
            _typeGold = ModContent.ProjectileType<StarShoot>();
            _typeEndless = ModContent.ProjectileType<StarShootEndless>();
            _typeMagic = ModContent.ProjectileType<StarShootMagic>();
        }

        /// <summary>
        /// 由三个 StarShoot 射弹的 PreDraw 调用。
        /// 一帧只会真正画一次：所有 StarShoot 系列在一个加法批次里一次画完。
        /// </summary>
        public static void Draw(Projectile trigger)
        {
            if (_flushing)
                return;
            if (_lastFlushFrame == (long)Main.GameUpdateCount)
                return;
            _lastFlushFrame = (long)Main.GameUpdateCount;

            Texture2D orb = VfxKit.SoftOrb;
            if (orb == null)
                return;

            EnsureTypes();
            _flushing = true;

try
            {
                SpriteBatch sb = Main.spriteBatch;
                sb.End();
                sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null,
                    Main.GameViewMatrix.TransformationMatrix);

                Projectile[] list = Main.projectile;
                for (int i = 0; i < list.Length; i++)
                {
                    Projectile p = list[i];
                    if (!p.active)
                        continue;

                    StarShootLook look;
                    if (p.type == _typeGold)
                        look = StarShootLook.Gold;
                    else if (p.type == _typeEndless)
                        look = StarShootLook.Endless;
                    else if (p.type == _typeMagic)
                        look = StarShootLook.Magic;
                    else
                        continue;

                    // 视野外的不画（Terraria 不会给被裁剪的射弹调 PreDraw，但这里遍历了全部数组）
                    Vector2 sp = p.Center - Main.screenPosition;
                    if (sp.X < -CullMargin || sp.X > Main.screenWidth + CullMargin ||
                        sp.Y < -CullMargin || sp.Y > Main.screenHeight + CullMargin)
                        continue;

                    DrawOne(sb, orb, p, look);
                }

                sb.End();
                VfxBatch.RestoreDefault();
            }
            finally
            {
                _flushing = false;
            }
        }

        private static void DrawOne(SpriteBatch sb, Texture2D orb, Projectile proj, StarShootLook look)
        {
            // 缓存渐变贴图（Asset，不是 .Value 的结果）：直接缓存 .Value 会把"还没加载完的占位贴图"锁死。
            var style = new OrbStyle
            {
                Scale = StyleScale,
                HaloColor = HaloColor,
                BodyColor = BodyColor,
                CoreColor = CoreColor,
            };

            if (look == StarShootLook.Endless)
                style.Gradient = (_endlessAsset ??= ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbBlueYellow")).Value;
            else if (look == StarShootLook.Magic)
                style.Gradient = (_magicAsset ??= ModContent.Request<Texture2D>("TheStarGodSword/Assets/SoftOrbYGB")).Value;

            OrbVisual.DrawAdditive(sb, proj, style);
        }
    }
}