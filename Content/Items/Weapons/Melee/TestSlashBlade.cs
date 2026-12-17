using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 刀光试验剑：只会生成 TestSlashProjectile（纯视觉、零伤害），
    /// 专门用来调刀光参数，不影响任何正式武器。
    /// 合成：1 个木头，工作台。
    /// </summary>
    // 暂时停用：刀光效果还不足以接进正式武器，先保留代码备查。
    // 想重新启用时删掉下面这一行即可（贴图 TestSlashBlade.png 仍在）。
    [Autoload(false)]
    public class TestSlashBlade : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.damage = 0;                 // 零伤害，纯测试
            Item.DamageType = DamageClass.Melee;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 12;
            Item.useAnimation = 12;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.TestSlashProjectile>();
            Item.shootSpeed = 1f;
            Item.rare = ItemRarityID.Gray;
        }

        public override bool Shoot(Player player, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 只生成一道，避免连点叠出一堆
            if (player.ownedProjectileCounts[type] > 0)
                return false;

            float aim = (Main.MouseWorld - player.Center).ToRotation();
            Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI, aim);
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
