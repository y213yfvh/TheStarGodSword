using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Accessories
{
    /// <summary>
    /// 精准水晶：星星套装的“全伤害增加”变成 2 倍的“远程伤害增加”。
    /// 代价是防御力减少护甲防御之和的 10%，且除远程外全伤害降低 50%。
    /// 与魔能水晶、血肉水晶互斥，不能同时装备。
    /// </summary>
    public class PrecisionCrystal : ModItem, ICrystalAccessory
    {
        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.Orange;
            Item.accessory = true;
        }

        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            // 与同为水晶系的饰品互斥：精准水晶和魔能水晶、血肉水晶不能同时装备。
            if (equippedItem.ModItem is ICrystalAccessory && equippedItem.type != Item.type)
                return false;

            return true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // 互斥兜底：同时装上多颗水晶时，只有扫描顺序最靠前的那颗生效。
            if (!CrystalAccessoryHelper.IsActiveCrystal(player, Item.type))
                return;

            player.GetModPlayer<PrecisionCrystalPlayer>().equipped = true;
        }

        public override void AddRecipes()
        {
            // 配方一：化石盔甲路线。
            Recipe recipe1 = CreateRecipe();
            recipe1.AddIngredient(ItemID.ManaCrystal, 1);
            recipe1.AddIngredient(ItemID.FossilHelm, 1);
            recipe1.AddIngredient(ItemID.FossilShirt, 1);
            recipe1.AddIngredient(ItemID.FossilPants, 1);
            recipe1.AddIngredient(ItemID.SunplateBlock, 30);
            recipe1.AddIngredient(ItemID.FallenStar, 50);
            recipe1.AddTile(TileID.TinkerersWorkbench);
            recipe1.Register();

            // 配方二：徽章路线。
            Recipe recipe2 = CreateRecipe();
            recipe2.AddIngredient(ItemID.RangerEmblem, 1);
            recipe2.AddIngredient(ItemID.ManaCrystal, 1);
            recipe2.AddTile(TileID.MythrilAnvil);
            recipe2.Register();
        }
    }
}
