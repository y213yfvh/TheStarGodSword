using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Materials;

namespace TheStarGodSword.Content.Items.Summoning
{
    public class StarRusherCaller : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 20;
            Item.consumable = false;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 3);
        }

        public override bool CanUseItem(Player player)
        {
            if (Main.dayTime)
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StarCallerNightOnly"), Colors.RarityRed);
                return false;
            }
            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return true;

            NPC.SpawnOnPlayer(player.whoAmI, ModContent.NPCType<NPCs.StarRusher>());
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, player.Center);
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 40)
                .AddIngredient(ItemID.FallenStar, 100)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}