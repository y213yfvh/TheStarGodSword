using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Accessories;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Armor
{
	// The AutoloadEquip attribute automatically attaches an equip texture to this item.
	// Providing the EquipType.Body value here will result in TML expecting a X_Body.png file to be placed next to the item's main texture.
	[AutoloadEquip(EquipType.Body)]
	public class FollowingTheStars : ModItem
	{
		public override void SetDefaults() {
			Item.width = 18; // Width of the item
			Item.height = 18; // Height of the item
			Item.value = Item.sellPrice(gold: 3);
			Item.rare = ItemRarityID.Orange; // The rarity of the item
			Item.defense = 8; // The amount of defense the item will give when equipped
		}

		public override void UpdateEquip(Player player)
		{
			player.GetDamage(DamageClass.Generic) += 0.05f;
			player.GetCritChance(DamageClass.Generic) += 4;

		}
		public override bool IsArmorSet(Item head, Item body, Item legs)
        {
            return head.type == ModContent.ItemType<StarTravelHelmet>()
                && legs.type == ModContent.ItemType<StarTravelLeggings>();
        }
		public override void UpdateArmorSet(Player player)
        {
            player.setBonus = Language.GetTextValue("Mods.TheStarGodSword.ArmorSet.FollowingTheStars");
            player.GetDamage(DamageClass.Generic) += 0.08f;
            // 获取我们的ModPlayer实例，激活自动星星标志
			var starPlayer = player.GetModPlayer<StarGodSwordPlayer>();
    		starPlayer.starSetActive = true;
        }


		// Please see Content/ExampleRecipes.cs for a detailed explanation of recipe creation.
		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<StarTravel>(), 1)
				.AddIngredient(ItemID.FallenStar, 100)
				.AddIngredient(ModContent.ItemType<StarCorePro>(), 1)
				.AddTile(TileID.Anvils)
				.Register();
		}
	}
}
