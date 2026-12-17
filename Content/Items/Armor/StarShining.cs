using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Armor
{
	// The AutoloadEquip attribute automatically attaches an equip texture to this item.
	// Providing the EquipType.Legs value here will result in TML expecting a X_Legs.png file to be placed next to the item's main texture.
	[AutoloadEquip(EquipType.Legs)]
	public class StarShining : ModItem
	{
		public override void SetDefaults() {
			Item.width = 18; // Width of the item
			Item.height = 18; // Height of the item
			Item.value = Item.sellPrice(gold: 2);
			Item.rare = ItemRarityID.LightPurple; // The rarity of the item
			Item.defense = 20; // The amount of defense the item will give when equipped
		}

		public override void UpdateEquip(Player player) {
			player.moveSpeed +=0.15f; // Increase the movement speed of the player
			player.GetDamage(DamageClass.Generic) += 0.05f;
			player.GetCritChance(DamageClass.Generic) += 2;
		}
		public override bool IsArmorSet(Item head, Item body, Item legs)
        {
            return body.type == ModContent.ItemType<FollowingTheStars>()
                && head.type == ModContent.ItemType<StarHood>();
        }

        // 套装效果：全伤害+10%，并激活ModPlayer中的星星召唤标志
        public override void UpdateArmorSet(Player player)
        {
            player.setBonus = Language.GetTextValue("Mods.TheStarGodSword.ArmorSet.StarShining");
            player.GetDamage(DamageClass.Generic) += 0.10f;
            // 获取我们的ModPlayer实例，激活套装标志
			var starPlayer = player.GetModPlayer<StarSetPlayer>();
    		starPlayer.starSetActive = true;
			var starPlayer2 = player.GetModPlayer<StarGodSwordPlayer>();
            starPlayer2.starSetActive = true;
        }

		// Please see Content/ExampleRecipes.cs for a detailed explanation of recipe creation.
		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<StarTravelLeggings>(), 1)
				.AddIngredient(ItemID.HallowedBar, 150)
				.AddTile(TileID.MythrilAnvil)
				.Register();
		}
	}
}
