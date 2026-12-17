using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Consumables
{
    /// <summary>
    /// 星辉水晶座：使用后永久解锁专属水晶槽（每个角色一次）。
    /// </summary>
    public class StellarCrystalPedestal : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.LightPurple;
            Item.maxStack = 1;
            Item.consumable = true;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.UseSound = SoundID.Item29;
        }

        public override bool CanUseItem(Player player)
        {
            // 已经解锁的角色不能再使用，避免白白消耗。
            return !player.GetModPlayer<CrystalSlotPlayer>().crystalSlotUnlocked;
        }

        public override bool? UseItem(Player player)
        {
            CrystalSlotPlayer slotPlayer = player.GetModPlayer<CrystalSlotPlayer>();
            if (slotPlayer.crystalSlotUnlocked)
                return false;

            slotPlayer.crystalSlotUnlocked = true;

            if (player.whoAmI == Main.myPlayer)
            {
                Main.NewText(
                    Language.GetTextValue("Mods.TheStarGodSword.Items.StellarCrystalPedestal.Unlocked"),
                    120, 220, 255);
            }

            return true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            if (Main.LocalPlayer != null
                && Main.LocalPlayer.GetModPlayer<CrystalSlotPlayer>().crystalSlotUnlocked)
            {
                tooltips.Add(new TooltipLine(
                    Mod,
                    "CrystalSlotAlreadyUnlocked",
                    Language.GetTextValue("Mods.TheStarGodSword.Items.StellarCrystalPedestal.AlreadyUnlocked")));
            }
        }

        public override void AddRecipes()
        {
            // 魔矿锭路线（腐化世界）。
            Recipe recipe1 = CreateRecipe();
            recipe1.AddIngredient(ItemID.ManaCrystal, 1);
            recipe1.AddIngredient(ItemID.FallenStar, 396);
            recipe1.AddIngredient(ItemID.DemoniteBar, 30);
            recipe1.AddIngredient(ItemID.HellstoneBar, 20);
            recipe1.AddTile(TileID.TinkerersWorkbench);
            recipe1.Register();

            // 猩红锭路线（猩红世界）。
            Recipe recipe2 = CreateRecipe();
            recipe2.AddIngredient(ItemID.ManaCrystal, 1);
            recipe2.AddIngredient(ItemID.FallenStar, 396);
            recipe2.AddIngredient(ItemID.CrimtaneBar, 30);
            recipe2.AddIngredient(ItemID.HellstoneBar, 20);
            recipe2.AddTile(TileID.TinkerersWorkbench);
            recipe2.Register();
        }
    }
}
