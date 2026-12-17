using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Consumables
{
    public class StarGatherer : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 20;
            Item.height = 20;
            Item.maxStack = 99;
            Item.consumable = true;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.value = Item.buyPrice(silver: 50);
            Item.rare = ItemRarityID.Blue;
            Item.UseSound = SoundID.Item4;
        }

        public override bool CanUseItem(Player player)
        {
            var modPlayer = player.GetModPlayer<StarGodSwordPlayer>();
            if (modPlayer.usedStarGatherToday)
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StarGathererUsedToday"), Colors.RarityRed);
                return false;
            }
            return true;
        }

        public override bool? UseItem(Player player)
        {
            var modPlayer = player.GetModPlayer<StarGodSwordPlayer>();
            
            // 获取星星
            int count = Main.rand.Next(10, 26);
            player.QuickSpawnItem(Item.GetSource_FromThis(), ItemID.FallenStar, count);
            
            // 标记今日已使用
            modPlayer.usedStarGatherToday = true;
            
            Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StarGathererCollected", count), Colors.RarityGreen);
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Amethyst, 5)
                .AddIngredient(ItemID.FallenStar, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}