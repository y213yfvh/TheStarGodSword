using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Configs;

namespace TheStarGodSword.Content.Items.Armor
{
    [AutoloadEquip(EquipType.Body)]
    public class LegendaryStarArmor : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 18;
            Item.height = 18;
            Item.value = Item.sellPrice(gold: 25);
            Item.rare = ItemRarityID.Red;
            Item.defense = 45;
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Generic) += 0.15f;
            player.GetCritChance(DamageClass.Generic) += 10;
        }

        public override bool IsArmorSet(Item head, Item body, Item legs)
        {
            return legs.type == ModContent.ItemType<TrueStarLeggings>()
                && head.type == ModContent.ItemType<TrueStarHood>();
        }

        public override void UpdateArmorSet(Player player)
        {
            player.setBonus = Language.GetTextValue(
                ModContent.GetInstance<StarGodSwordConfig>().EnableLegendaryRevive
                    ? "Mods.TheStarGodSword.ArmorSet.LegendaryStar"
                    : "Mods.TheStarGodSword.ArmorSet.LegendaryStarNoRevive");
            player.GetDamage(DamageClass.Generic) += 0.40f;
            var starPlayer = player.GetModPlayer<Players.StarSetPlayer>();
            starPlayer.starSetActive = true;
            var starPlayer2 = player.GetModPlayer<Players.StarGodSwordPlayer>();
            starPlayer2.starSetActive = true;

            // 激活重生标记
            player.GetModPlayer<Players.LegendaryStarPlayer>().Equipped = true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<TrueStarArmor>(), 1)
                .AddIngredient(ModContent.ItemType<Materials.Rebirth>(), 1)
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 40)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 200)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}