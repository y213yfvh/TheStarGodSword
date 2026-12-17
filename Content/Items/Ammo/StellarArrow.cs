using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Ammo
{
    public class StellarArrow : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 14;
            Item.height = 36;
            Item.damage = 20;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 3f;
            Item.maxStack = 9999;
            Item.consumable = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(silver: 1);
            Item.ammo = AmmoID.Arrow;
            Item.shoot = ModContent.ProjectileType<Projectiles.Ranged.StellarAmmoArrow>();
        }

        public override void AddRecipes()
        {
            CreateRecipe(333)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 10)
                .AddIngredient(ItemID.WoodenArrow, 333)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}
