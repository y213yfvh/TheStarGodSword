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
	public class StarArmor : ModItem
	{
		public override void SetDefaults() {
			Item.width = 18; // Width of the item
			Item.height = 18; // Height of the item
			Item.value = Item.sellPrice(gold: 10);
			Item.rare = ItemRarityID.Lime; // The rarity of the item
			Item.defense = 28; // The amount of defense the item will give when equipped
		}

		public override void UpdateEquip(Player player)
		{
			player.GetDamage(DamageClass.Generic) += 0.12f;
			player.GetCritChance(DamageClass.Generic) += 12;

		}
		public override bool IsArmorSet(Item head, Item body, Item legs)
        {
            return head.type == ModContent.ItemType<StarHood>()
                && legs.type == ModContent.ItemType<StarShining>();
        }
		public override void UpdateArmorSet(Player player)
        {
            player.setBonus = Language.GetTextValue("Mods.TheStarGodSword.ArmorSet.StarArmor");
            player.GetDamage(DamageClass.Generic) += 0.23f;
            // 获取我们的ModPlayer实例，激活套装标志
			var starPlayer = player.GetModPlayer<StarSetPlayer>();
    		starPlayer.starSetActive = true;
			var starPlayer2 = player.GetModPlayer<StarGodSwordPlayer>();
            starPlayer2.starSetActive = true;
        }


		// Please see Content/ExampleRecipes.cs for a detailed explanation of recipe creation.
		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<FollowingTheStars>(), 1)
				.AddIngredient(ItemID.FallenStar, 100)
				.AddIngredient(ItemID.BeetleHusk, 120)
				.AddTile(TileID.MythrilAnvil)
				.Register();
		}
	}
}
