using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
namespace TheStarGodSword.Content.Items.Weapons.Melee
{
	public class OldStarSword : ModItem
	{
		public override void SetDefaults()
		{
			Item.damage = 30;
			Item.DamageType = DamageClass.Melee;
			Item.width = 60;
			Item.height = 60;
			Item.useTime = 35;
			Item.useAnimation = 35;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.knockBack = 10;
			Item.value = Item.sellPrice(silver: 80);
			Item.rare = ItemRarityID.Green;
			Item.UseSound = SoundID.Item1;
			Item.autoReuse = true;
			Item.shoot = ModContent.ProjectileType<StarSwordProjectile>(); // 射弹的ID是什么
			Item.shootSpeed = 20f; // 射弹的初速度，数值越大越快
		}

		public override void AddRecipes()
		{
			Recipe recipe1 = CreateRecipe();
    		recipe1.AddIngredient(ModContent.ItemType<BeginStarSword>(), 1);
			recipe1.AddIngredient(ItemID.FallenStar, 50);
   			recipe1.AddIngredient(ItemID.MeteoriteBar, 50);
    		recipe1.AddTile(TileID.Anvils);
    		recipe1.Register();
		}
	}
}
