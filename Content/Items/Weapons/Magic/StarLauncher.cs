using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Magic;

namespace TheStarGodSword.Content.Items.Weapons.Magic
{
    /// <summary>
    /// 星星发射器：直接朝光标方向发射星星射弹。
    /// </summary>
    public class StarLauncher : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 15;
            Item.DamageType = DamageClass.Magic;
            Item.width = 34;
            Item.height = 34;
            Item.mana = 20;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 3f;
            Item.value = Item.sellPrice(silver: 80);
            Item.rare = ItemRarityID.Blue;
            Item.UseSound = SoundID.Item43;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.shootSpeed = 14f;
            Item.shoot = ModContent.ProjectileType<StarRodStar>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // ai[0] = 1f：让星星射弹直线飞行，不走星星棒的下落逻辑。
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, 1f);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarRod>(), 1)
                .AddIngredient(ItemID.FallenStar, 10)
                .AddIngredient(ItemID.GoldBar, 5)
                .AddTile(TileID.Anvils)
                .Register();

            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarRod>(), 1)
                .AddIngredient(ItemID.FallenStar, 10)
                .AddIngredient(ItemID.PlatinumBar, 5)
                .AddTile(TileID.Anvils)
                .Register();
        }

    }
}
