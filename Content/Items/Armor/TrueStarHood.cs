using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Placeable;
using TheStarGodSword.Players;   // 引入ModPlayer命名空间

namespace TheStarGodSword.Content.Items.Armor
{
    [AutoloadEquip(EquipType.Head)]
    public class TrueStarHood : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 18;
            Item.height = 18;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.defense = 25;
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Generic) += 10;
            player.lifeRegen += 10; // lifeRegen是每秒生命恢复的数值，4表示每秒恢复2点生命（因为它是以0.5为单位的）
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarHood>(), 1)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 20)
                .AddIngredient(ItemID.NebulaHelmet, 1)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}