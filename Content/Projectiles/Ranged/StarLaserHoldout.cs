using System;
using TheStarGodSword.Helpers;
using TheStarGodSword.Helpers.Vfx;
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
    /// 星辉激光 Holdout —— 只负责绘制激光，伤害由隐形射弹处理
    /// </summary>
    public class StarLaserHoldout : ModProjectile
    {
        private const int ChargeTime = 90;         // 蓄力 1.5 秒
        private const int MaxLength = 3200;         // 射程翻倍
        private const int MaxFireFrames = 600;
        private const int WidthGrowFrames = 360;    // 宽度完全展开需 6 秒

        private ref float Timer => ref Projectile.localAI[0];
        private ref float FireDuration => ref Projectile.localAI[1];

        private Player Owner => Main.player[Projectile.owner];
        private bool IsCharging => Timer < ChargeTime;
        private float ChargeProgress => Math.Min(Timer / (float)ChargeTime, 1f);
        private float WidthScale =>
            0.5f * Math.Min(1f, FireDuration / (float)WidthGrowFrames);    // 视觉宽度 0 → 0.5
        private float DamageScale
        {
            get
            {
                float t = Math.Min(1f, FireDuration / (float)WidthGrowFrames);
                return t * t;    // 伤害 ∝ 宽度²，满宽时 = 1.0
            }
        }

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 7200;
        }

        public override void AI()
        {
            Player owner = Owner;
            int weaponType = ModContent.ItemType<Items.Weapons.Ranged.StarLaser>();

            // 防止重复 Holdout：如果有同类型的且索引更小的，杀掉自己
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                if (i == Projectile.whoAmI) break;
                Projectile p = Main.projectile[i];
                if (p.active && p.type == Type && p.owner == Projectile.owner)
                {
                    Projectile.Kill();
                    return;
                }
            }

            // 松手立刻结束。
            // 原来的条件是 (!owner.channel && !IsCharging)：只有在"蓄力已经走完"之后才检查松手，
            // 于是轻点一下鼠标会白播一整套 90 帧蓄力动画（不会发射，但光效全放完了），像卡住了一样。
            // 现在只要没在按住就结束；Timer > 1 是给开局两帧的容差 —— item.channel 在 Shoot 触发的当帧
            // 可能还没被 Player.ItemCheck 写上来，不留容差会被瞬间杀掉。
            bool holding = owner.channel;

            if (owner.dead || !owner.active || owner.HeldItem?.type != weaponType
                || (!holding && Timer > 1))
            {
                owner.itemAnimation = 0;
                owner.itemTime = 0;
                Projectile.Kill();
                return;
            }

            // 朝向死区：垂直于玩家瞄准时，MouseWorld.X - Center.X 会在 0 附近抖动，
            // 原来每帧直接取符号 → direction 在 ±1 之间跳，武器一帧朝左一帧朝右，
            // 表现就是"从上面突然跳到下面又跳回去"。加 6px 死区后只有明显偏左右才换手。
            float aimDx = Main.MouseWorld.X - owner.Center.X;
            if (Math.Abs(aimDx) > 6f)
                owner.direction = aimDx > 0f ? 1 : -1;
            owner.heldProj = Projectile.whoAmI;

            Vector2 aimDir = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitY);
            float aimAngle = aimDir.ToRotation();

            Timer++;

            if (IsCharging)
            {
                // 蓄力阶段不再生成任何 dust —— 全部交给 PreDraw 里的加法蓄力环（14 个向内收缩的星芒 + 中心核）。
                // 之前那些 YellowStarDust / GoldFlame 是原版贴图 + 原版颜色曲线，混在干净的光效里只会让画面发脏。
                // 这里只保留"枪口照亮"，因为那是光照而不是粒子，能让蓄力有存在感又不弄脏画面。
                if (Main.netMode != NetmodeID.Server)
                {
                    Lighting.AddLight(owner.MountedCenter + aimDir * 80f,
                        0.9f * ChargeProgress, 0.7f * ChargeProgress, 0.3f * ChargeProgress);
                }

                Projectile.rotation = aimAngle;

                if (Timer == 1)
                    SoundEngine.PlaySound(SoundID.Item15, owner.Center);
            }
            else
            {
                FireDuration++;
                Projectile.rotation = aimAngle;

                // 持续轻微震屏
                if (FireDuration % 4 == 0)
                {
                    ScreenShake.Add("StarLaser", owner.Center,
                        Main.rand.NextVector2Circular(1f, 1f), 0.8f, 3f, 4, 400f);
                }

                // 光束沿途照亮：让激光"真的在点亮世界"，比再堆 20 颗粒子有效得多
                if (Main.netMode != NetmodeID.Server && WidthScale > 0.02f)
                {
                    float lit = 0.5f + WidthScale * 1.6f;
                    Vector2 lightStart = owner.MountedCenter + aimDir * 80f;
                    for (int i = 1; i <= 8; i++)
                        Lighting.AddLight(lightStart + aimDir * (i * 340f),
                            1.0f * lit, 0.8f * lit, 0.35f * lit);
                }

                // 每帧发射隐形射弹，伤害随宽度增长
                if (Main.myPlayer == Projectile.owner)
                {
                    int baseDamage = owner.HeldItem.damage;  // 原始面板，避免双重加成
                    int scaledDamage = (int)(baseDamage * DamageScale);
                    Vector2 muzzle = owner.MountedCenter + aimDir * 80f;
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), muzzle,
                        aimDir * 60f, ModContent.ProjectileType<StarLaserShot>(),
                        scaledDamage, 0f, owner.whoAmI);
                }

                // 10 秒后强制停火
                if (FireDuration >= MaxFireFrames)
                {
                    owner.itemAnimation = 0;
                    owner.itemTime = 0;
                    Projectile.Kill();
                    return;
                }

                if (Timer == ChargeTime)
                    SoundEngine.PlaySound(SoundID.Item12, owner.Center);
            }
        }

        public override bool ShouldUpdatePosition() => false;

        /// <summary>
        /// 激光渲染：加法混合 + 双高斯剖面（宽外晕 + 锐白芯）+ 边缘火花 + 枪口星芒 + 蓄力环。
        /// 原来那 5 个硬边矩形（AlphaBlend）换成了两层叠层剖面：外晕负责体积，锐芯负责"这是激光"。
        /// 真正的视觉参数都在 Helpers/Vfx/LaserBeam.cs 的 Style 里，改配色/宽度/流速去那里改。
        /// </summary>
        public override bool PreDraw(ref Color lightColor)
        {
            Player owner = Owner;
            float rotation = Projectile.rotation;  // 使用 AI 存的方向，保证一致
            Vector2 aimDir = rotation.ToRotationVector2();
            Vector2 muzzle = owner.MountedCenter + aimDir * 80f;

            // 连续时间（帧）：用全局时间保证不随弹幕重开而跳帧
            float time = (float)Main.GlobalTimeWrappedHourly * 60f;

            LaserBeam.Style style = LaserBeam.StarLaser;

            // ── 武器本体 ──
            // Item.noUseGraphic = true 关掉了原版那一层，所以这里由 Holdout 自己画唯一的一把枪。
            // 与 BlackHoleCannonHoldout / StellarSniperHoldout 同一套约定：左端锚点 + 沿瞄准方向旋转 + 朝左时垂直翻转。
            // 画在光束之前，让枪口的辉光自然地"从枪管里溢出来"。
            Texture2D gunTex = TextureAssets.Item[ModContent.ItemType<Items.Weapons.Ranged.StarLaser>()].Value;
            if (gunTex != null)
            {
                Color light = Lighting.GetColor((int)(owner.MountedCenter.X / 16f), (int)(owner.MountedCenter.Y / 16f));
                Color gunColor = Color.Lerp(light, Color.White, 0.35f);   // 环境光为主，混一点白保证暗处也看得见
                SpriteEffects gunFx = owner.direction < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
                Vector2 gunOrigin = new Vector2(0f, gunTex.Height / 2f);
                Vector2 gunPos = owner.MountedCenter - Main.screenPosition + aimDir * 2f;
                float gunScale = owner.HeldItem?.scale ?? 1.3f;

                Main.spriteBatch.Draw(gunTex, gunPos, null, gunColor, rotation, gunOrigin, gunScale, gunFx, 0f);
            }

            VfxBatch.BeginAdditive();

            if (IsCharging)
            {
                float cp = ChargeProgress;

                // 蓄力环：14 个星芒向内收缩 + 中心核逐渐变亮
                LaserBeam.DrawChargeRing(muzzle, rotation, cp, time, style.Body);

                // 瞄准预览线：只做"指向提示"，压得很淡，不跟开火后的实体光束抢亮度
                style.Opacity = 0.035f + cp * 0.09f;   // 真加法下这个透明度已经很淡了
                style.SparkCount = 0;
                LaserBeam.DrawBeam(muzzle, rotation, MaxLength, 0.6f + cp * 2.0f, style, time * 0.5f);
            }
            else
            {
                float width = WidthScale;              // 0 → 0.5
                float coreHalf = 32f * width;          // 核心半宽（满蓄力 16px）；外晕半宽 = 该值 * 3.0

                // 开火前 6 帧做一次"过冲"：更宽更亮，然后回落 —— 这是"发射"的观感来源
                float over = 1f;
                if (FireDuration < 6f)
                    over = 1.8f - FireDuration / 6f * 0.8f;

                // 轻微的呼吸 / 抖动，避免看起来像一张静止的图
                float pulse = 1f + 0.05f * MathF.Sin(time * 0.45f);

                style.Opacity = 1.05f;
                LaserBeam.DrawBeam(muzzle, rotation, MaxLength, coreHalf * pulse, style, time, over);

                // 枪口星芒：把"硬起点"盖住，同时加强枪口的存在感（第三个参数是主星芒的像素直径）
                LaserBeam.DrawMuzzleFlare(muzzle, rotation, 26f + width * 44f, style.Body,
                    0.45f + width * 0.5f);
            }

            VfxBatch.End();

            return false;
        }
    }
}
