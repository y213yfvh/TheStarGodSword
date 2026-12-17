using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 试验杖：现在用来生成尖头子弹形光弹 StellarSharpBulletProjectile（会造成伤害，便于看命中特效）。
    /// 合成：1 个木头 + 工作台。
    /// </summary>
    [Autoload(false)]   // 测试用，发布时停用；恢复时删掉这一行
    public class TestRiftStaff : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.damage = 120;
            Item.DamageType = DamageClass.Melee;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shoot = ModContent.ProjectileType<Projectiles.Ranged.StellarSharpBulletProjectile>();
            Item.shootSpeed = 32f;
            Item.rare = ItemRarityID.Gray;
        }

        public override bool Shoot(Player player, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            float aim = (Main.MouseWorld - player.Center).ToRotation();
            Vector2 vel = (Main.MouseWorld - player.Center).SafeNormalize(Vector2.UnitY) * 32f;
            Projectile.NewProjectile(source, player.Center, vel, type, damage, 4f, player.whoAmI, aim);
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Wood, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}