using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Materials;

namespace TheStarGodSword.Content.Items.Summoning
{
    public class StarBeingCaller : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 1;
            Item.consumable = false;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override bool CanUseItem(Player player)
        {
            if (Main.dayTime)
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StarCallerNightOnly"), Colors.RarityRed);
                return false;
            }
            if (NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarBeing>()))
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarBeingAlreadyExists"), Colors.RarityRed);
                return false;
            }

            if (NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarWormPhase1>()) ||
                NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarCore>()))
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StarCallerAlreadyExists"), Colors.RarityRed);
                return false;
            }
            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return true;

            NPC.SpawnOnPlayer(player.whoAmI, ModContent.NPCType<NPCs.StellarBeing>());
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, player.Center);
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 50)
                .AddIngredient(ItemID.FallenStar, 100)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}