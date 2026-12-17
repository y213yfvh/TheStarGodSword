using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using System.Data;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class GodCannon : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 10000;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 60;
            Item.height = 30;
            Item.useTime = 2;
            Item.useAnimation = 120;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 10;
            Item.crit = 20;
            Item.value = Item.sellPrice(platinum: 100);
            Item.rare = ItemRarityID.Expert;
            Item.UseSound = SoundID.Item36;
            Item.autoReuse = false;
            Item.shoot = ModContent.ProjectileType<GodCannonShot>();
            Item.shootSpeed = 14f;
            Item.noMelee = true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 超长前摇：只在动画末尾发射
            if (player.itemAnimation > 2)
                return false;

            // ai[0]=0 主弹, ai[1]=4f 超大黑洞
            Projectile.NewProjectile(source, position, velocity, type, damage*2, knockback, player.whoAmI, 0f, 4f);
            return false;
        }
    }
}
