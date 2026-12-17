using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
namespace TheStarGodSword.Content.Items.Weapons.Melee
{
	// This is a basic item template.
	// Please see tModLoader's ExampleMod for every other example:
	// https://github.com/tModLoader/tModLoader/tree/stable/ExampleMod
	public class BeginStarSword : ModItem
	{
		// The Display Name and Tooltip of this item can be edited in the 'Localization/en-US_Mods.TheStarGodSword.hjson' file.
		public override void SetDefaults()
		{
			Item.damage = 20;
			Item.DamageType = DamageClass.Melee;
			Item.width = 40;
			Item.height = 40;
			Item.useTime = 25;
			Item.useAnimation = 25;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.knockBack = 8;
			Item.value = Item.sellPrice(silver: 50);
			Item.rare = ItemRarityID.Green;
			Item.UseSound = SoundID.Item1;
			Item.autoReuse = true;
			Item.shoot = ModContent.ProjectileType<StarSwordProjectile>(); // 射弹的ID是什么
			Item.shootSpeed = 30f; // 射弹的初速度，数值越大越快
		}

		public override void AddRecipes()
		{
			Recipe recipe1 = CreateRecipe();
    		recipe1.AddIngredient(ItemID.GoldBar, 35);
   			recipe1.AddIngredient(ItemID.Obsidian, 300);
			recipe1.AddIngredient(ItemID.FallenStar, 30);
			//recipe1.AddIngredient(ItemID.FallenStar, 1);
    		recipe1.AddTile(TileID.Anvils);
    		recipe1.Register();
			Recipe recipe2 = CreateRecipe();
    		recipe2.AddIngredient(ItemID.PlatinumBar, 35);
    		recipe2.AddIngredient(ItemID.Obsidian, 300);
			recipe2.AddIngredient(ItemID.FallenStar, 30);
    		recipe2.AddTile(TileID.Anvils);
    		recipe2.Register();
		}
	}
}
