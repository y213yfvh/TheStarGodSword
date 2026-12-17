using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Materials;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class SupernovaCannon : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 60;
            Item.height = 22;
            Item.scale = 1.6f;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 20);

            Item.damage = 396;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 6f;
            Item.crit = 14;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 18;
            Item.useAnimation = 18;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item9;
            Item.noMelee = true;
            Item.shootSpeed = 24f;
            Item.useAmmo = AmmoID.FallenStar;

            // 沿用超级星星炮射弹：穿透星 728 + 光斩 729
            Item.shoot = ProjectileID.SuperStarSlash;
        }

        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-6f, 2f);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Vector2 dir = velocity.SafeNormalize(Vector2.Zero);
            float sp = Item.shootSpeed;
            Projectile.NewProjectile(source, position, dir.RotatedBy(-0.005f) * sp,
                ProjectileID.SuperStar, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position, dir.RotatedBy(0.005f) * sp,
                ProjectileID.SuperStar, damage, knockback, player.whoAmI);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.SuperStarCannon, 1)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 396)
                .AddIngredient(ItemID.FallenStar, 396)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
