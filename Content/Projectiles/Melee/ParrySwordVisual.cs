using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class ParrySwordVisual : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 1;
            Projectile.height = 1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.timeLeft = 30;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            if (!player.active || player.dead) { Projectile.Kill(); return; }
            var sp = player.GetModPlayer<Players.StarGodSwordPlayer>();
            if (sp.parryTimer <= 0) { Projectile.Kill(); return; }

            float offsetX = 36f * player.direction;
            Projectile.Center = player.Center + new Vector2(offsetX, -8f);
            Projectile.rotation = MathHelper.PiOver4 * -player.direction;
            Projectile.spriteDirection = player.direction;
            Projectile.timeLeft = sp.parryTimer + 2;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int itemType = (int)Projectile.ai[0];
            if (itemType <= 0) return false;
            Main.instance.LoadItem(itemType);
            Texture2D tex = Terraria.GameContent.TextureAssets.Item[itemType].Value;
            Vector2 origin = tex.Size() / 2;
            SpriteEffects fx = Projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, lightColor,
                Projectile.rotation, origin, 1f, fx, 0);
            return false;
        }
    }
}
