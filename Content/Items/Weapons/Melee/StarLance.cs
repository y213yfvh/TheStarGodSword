using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Content.Items.Placeable;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class StarLance : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 80;
            Item.height = 80;
            Item.scale = 1.3f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 20);
            Item.damage = 1667;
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
            Item.channel = true;
            Item.shootSpeed = 1f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.StarLanceProjectile>();
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 200)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 50)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 20)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
