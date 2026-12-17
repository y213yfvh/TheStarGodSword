using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Weapons.Melee;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 星短剑的突刺射弹 —— 照原版短剑的做法：剑从手里往前推出、再收回，
    /// 贴图自己绘制（<c>player.heldProj</c>，所以本体要 noUseGraphic），命中判定也在这里。
    ///
    /// 首次命中敌人时，向该敌人方向甩出 <see cref="StarShortsword.StarCount"/> 发散射的
    /// 原版「超级星星炮」射弹。
    /// </summary>
    public class StarShortswordProjectile : ModProjectile
    {
        public const int FadeInDuration = 7;
        public const int FadeOutDuration = 4;

        /// <summary>整个突刺持续多少次 AI 更新（extraUpdates = 1，所以等于 8 帧）。</summary>
        public const int TotalDuration = 16;

        /// <summary>贴图边长（正方形贴图）。换贴图尺寸时改这里。</summary>
        public const int SpriteSize = 48;

        /// <summary>整体放大倍数。</summary>
        public const float VisualScale = 3f;

        /// <summary>突刺起点沿光标方向往前挪的距离，免得刀身一半卡在身后。</summary>
        public const float ForwardOffset = 32f;

        /// <summary>剑刃从中心到尖端的长度：正方形贴图的对角线一半。</summary>
        private const float HalfBladeLength = SpriteSize * 0.70710678f;

        /// <summary>剑刃宽度，用于 Colliding / CutTiles。</summary>
        public float CollisionWidth => 10f * Projectile.scale;

        public int Timer
        {
            get => (int)Projectile.ai[0];
            set => Projectile.ai[0] = value;
        }

        public override void SetDefaults()
        {
            Projectile.Size = new Vector2(SpriteSize);   // 可以旋转的射弹必须正方形
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.scale = VisualScale;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.ownerHitCheck = true;     // 不隔墙打人
            Projectile.extraUpdates = 1;
            Projectile.timeLeft = 360;           // 实际由 AI 里的 Timer 提前 Kill
            Projectile.hide = true;              // 配合 player.heldProj 的绘制规则

            // 一次突刺对同一个敌人只结算一次，否则重复命中会把 30 发星星刷爆。
            // 单位是 AI 更新次数，比 TotalDuration 大就够。
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = TotalDuration + 8;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];

            Timer += 1;
            if (Timer >= TotalDuration)
            {
                Projectile.Kill();
                return;
            }

            // 让贴图从玩家手里长出来，而不是整个飘在身前
            player.heldProj = Projectile.whoAmI;

            // 淡入 + 淡出
            Projectile.Opacity = Utils.GetLerpValue(0f, FadeInDuration, Timer, clamped: true)
                * Utils.GetLerpValue(TotalDuration, TotalDuration - FadeOutDuration, Timer, clamped: true);

            // 锁在玩家身上并按速度往外推（配合 ShouldUpdatePosition 返回 false）
            Vector2 playerCenter = player.RotatedRelativePoint(player.MountedCenter, reverseRotation: false, addGfxOffY: false);
            Vector2 forward = Projectile.velocity.SafeNormalize(-Vector2.UnitY);
            Projectile.Center = playerCenter + forward * ForwardOffset + Projectile.velocity * (Timer - 1f);

            Projectile.spriteDirection = (Vector2.Dot(Projectile.velocity, Vector2.UnitX) >= 0f).ToDirectionInt();
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2 - MathHelper.PiOver4 * Projectile.spriteDirection;

            SetVisualOffsets();
        }

        /// <summary>把贴图对准射弹判定框。</summary>
        private void SetVisualOffsets()
        {
            const int HalfSpriteWidth = SpriteSize / 2;
            const int HalfSpriteHeight = SpriteSize / 2;

            int halfProjWidth = Projectile.width / 2;
            int halfProjHeight = Projectile.height / 2;

            DrawOriginOffsetX = 0;
            DrawOffsetX = -(HalfSpriteWidth - halfProjWidth);
            DrawOriginOffsetY = -(HalfSpriteHeight - halfProjHeight);
        }

        public override bool ShouldUpdatePosition()
        {
            // 位置由 AI 手动算
            return false;
        }

        public override void CutTiles()
        {
            DelegateMethods.tilecut_0 = TileCuttingContext.AttackProjectile;
            Vector2 start = Projectile.Center;
            Vector2 end = start + Projectile.velocity.SafeNormalize(-Vector2.UnitY) * (HalfBladeLength * Projectile.scale);
            Utils.PlotTileLine(start, end, CollisionWidth, DelegateMethods.CutTiles);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            // 判定 = 从射弹中心沿突刺方向一直到刀尖的一条线，宽度 = 剑刃宽度
            Vector2 start = Projectile.Center;
            Vector2 end = start + Projectile.velocity.SafeNormalize(-Vector2.UnitY) * (HalfBladeLength * Projectile.scale);
            float collisionPoint = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                start, end, CollisionWidth, ref collisionPoint);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 只在本地玩家这边生成，避免多人重复
            if (Projectile.owner != Main.myPlayer)
            {
                return;
            }

            // 只有第一次命中才甩星星，之后再蹭到的敌人不再触发
            if (Projectile.localAI[0] != 0f)
            {
                return;
            }

            Projectile.localAI[0] = 1f;

            Player player = Main.player[Projectile.owner];

            // 朝敌人方向（玩家 -> 敌人）扇开
            Vector2 aim = (target.Center - player.Center).SafeNormalize(-Vector2.UnitY);

            int starDamage = (int)(Projectile.damage * StarShortsword.StarDamageMultiplier);
            if (starDamage < 1)
            {
                starDamage = 1;
            }

            float halfSpread = MathHelper.ToRadians(StarShortsword.StarScatterDegrees) * 0.1f;
            IEntitySource source = Projectile.GetSource_OnHit(target);

            for (int i = 0; i < StarShortsword.StarCount; i++)
            {
                float angle = Main.rand.NextFloat(-halfSpread, halfSpread);
                float speed = Main.rand.NextFloat(StarShortsword.StarSpeedMin, StarShortsword.StarSpeedMax);

                int star = Projectile.NewProjectile(source, player.Center, aim.RotatedBy(angle) * speed,
                    StarShortsword.StarProjectileId, starDamage,
                    StarShortsword.StarKnockback, Projectile.owner);

                // 原版射弹自带远程伤害类型和 60 秒寿命，这里按近战武器改掉
                Projectile starProjectile = Main.projectile[star];
                starProjectile.DamageType = DamageClass.Melee;
                starProjectile.friendly = true;
                starProjectile.hostile = false;
                starProjectile.timeLeft = StarShortsword.StarLifetime;
            }
        }
    }
}
