using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;
using TheStarGodSword.Content.Items.Placeable;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Content.Items.Accessories;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class StarLanceThrow : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 80;
            Item.height = 80;
            Item.scale = 1.3f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(platinum: 11, gold: 45, silver: 14, copper: 19);
            Item.damage = 5000;
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 8f;
            Item.crit = 10;
            Item.useStyle = ItemUseStyleID.Thrust;
            Item.useTime = 35;
            Item.useAnimation = 35;
            Item.autoReuse = false;
            Item.UseSound = SoundID.Item1;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shootSpeed = 16f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.StarLanceThrownProjectile>();
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 9999)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 9999)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 9999)
                .AddIngredient(ModContent.ItemType<StarCoreStellarGOD>(), 15)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
