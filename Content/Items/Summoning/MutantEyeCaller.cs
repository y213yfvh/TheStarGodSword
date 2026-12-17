using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Materials;

namespace TheStarGodSword.Content.Items.Summoning
{
    public class MutantEyeCaller : ModItem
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
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override bool CanUseItem(Player player)
        {
            if (NPC.AnyNPCs(ModContent.NPCType<NPCs.MutantEye>()))
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.MutantEyeAlreadyExists"), Colors.RarityRed);
                return false;
            }
            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return true;

            NPC.SpawnOnPlayer(player.whoAmI, ModContent.NPCType<NPCs.MutantEye>());
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, player.Center);
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.LunarBar, 35)
                .AddIngredient(ItemID.FallenStar, 50)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 20)
                .AddIngredient(ModContent.ItemType<Accelerate>(), 1)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}