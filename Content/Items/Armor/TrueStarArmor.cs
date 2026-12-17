using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Accessories;
using TheStarGodSword.Content.Items.Placeable;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Armor
{
	// The AutoloadEquip attribute automatically attaches an equip texture to this item.
	// Providing the EquipType.Body value here will result in TML expecting a X_Body.png file to be placed next to the item's main texture.
	[AutoloadEquip(EquipType.Body)]
	public class TrueStarArmor : ModItem
	{
		public override void SetDefaults() {
			Item.width = 18; // Width of the item
			Item.height = 18; // Height of the item
			Item.value = Item.sellPrice(gold: 20);
			Item.rare = ItemRarityID.Red; // The rarity of the item
			Item.defense = 35; // The amount of defense the item will give when equipped
		}

		public override void UpdateEquip(Player player)
		{
			player.GetDamage(DamageClass.Generic) += 0.15f;
			player.GetCritChance(DamageClass.Generic) += 10;

		}


		// Please see Content/ExampleRecipes.cs for a detailed explanation of recipe creation.
		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<StarArmor>(), 1)
				.AddIngredient(ModContent.ItemType<FallenStarBar>(), 40)
				.AddIngredient(ItemID.SolarFlareBreastplate, 1)
				.AddTile(TileID.MythrilAnvil)
				.Register();
		}
	}
}
