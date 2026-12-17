using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    /// <summary>
    /// 隐匿之刃居合斩特效射弹。
    /// 占位实现：绘制一条从起点到当前玩家位置的金色能量斩线。
    /// 用户可以提供自己准备的图片贴图替换。
    /// </summary>
    public class HiddenBladeDashEffect : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 18;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.aiStyle = -1;
            Projectile.alpha = 255;
        }

        public override void AI()
        {
            // 特效静止不跟随玩家；只做淡出
            Projectile.alpha = (int)(255f * (Projectile.timeLeft / 18f));

            // 让伤害判定覆盖起点→终点的居合斩路径
            Vector2 start = new Vector2(Projectile.ai[1], Projectile.ai[2]);
            Vector2 end = new Vector2(Projectile.localAI[0], Projectile.localAI[1]);
            float spanX = end.X - start.X;
            if (spanX < 0) spanX = -spanX;
            float spanY = end.Y - start.Y;
            if (spanY < 0) spanY = -spanY;

            Projectile.Center = (start + end) / 2f;
            Projectile.width = (int)MathHelper.Max(20f, spanX + 40f);
            Projectile.height = (int)MathHelper.Max(20f, spanY + 40f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Vector2 start = new Vector2(Projectile.ai[1], Projectile.ai[2]);
            Vector2 end = new Vector2(Projectile.localAI[0], Projectile.localAI[1]);
            Vector2 diff = end - start;
            if (diff.LengthSquared() < 0.1f)
                return false;

            Texture2D tex = TextureAssets.Projectile[Type].Value;
            float len = diff.Length();
            float rot = diff.ToRotation() - MathHelper.PiOver2; // 贴图“向下”对齐玩家位移方向
            Vector2 origin = new Vector2(tex.Width / 2f, 0f);    // 以顶部中心为锚点，向下拉伸
            float alpha = Projectile.alpha / 255f;

            // 高度方向拉伸到居合斩长度，宽度保持原比例；贴图整体固定不动
            Main.EntitySpriteDraw(tex, start - Main.screenPosition, null,
                Color.White * alpha, rot, origin,
                new Vector2(1f, len / tex.Height * 0.9f), SpriteEffects.None, 0);

            return false;
        }
    }
}
