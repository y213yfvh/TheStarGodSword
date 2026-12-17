using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Players;   // 引入ModPlayer命名空间

namespace TheStarGodSword.Content.Items.Armor
{
    [AutoloadEquip(EquipType.Head)]
    public class StarTravelHelmet : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 18;
            Item.height = 18;
            Item.value = Item.sellPrice(gold: 1);
            Item.rare = ItemRarityID.Green;
            Item.defense = 8;
        }

        // 单件效果：增加3%暴击率，每秒恢复2生命
        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Generic) += 3;
            player.lifeRegen += 2; // lifeRegen是每秒生命恢复的数值，4表示每秒恢复2点生命（因为它是以0.5为单位的）
        }

        // 套装判断：胸甲 = StarTravel，腿甲 = StarTravelLeggings
        public override bool IsArmorSet(Item head, Item body, Item legs)
        {
            return body.type == ModContent.ItemType<StarTravel>()
                && legs.type == ModContent.ItemType<StarTravelLeggings>();
        }

        // 套装效果：全伤害+6%，并激活协同星星标志
        public override void UpdateArmorSet(Player player)
        {
            player.setBonus = Language.GetTextValue("Mods.TheStarGodSword.ArmorSet.StarTravel");
            player.GetDamage(DamageClass.Generic) += 0.06f;

            // 获取我们的ModPlayer实例，激活协同星星标志
            var starPlayer = player.GetModPlayer<StarSetPlayer>();
            starPlayer.starSetActive = true;
        }

        // 配方（示例：15坠落之星 + 30铂金锭）
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 15)
                .AddIngredient(ItemID.PlatinumBar, 30)
                .AddTile(TileID.Anvils)
                .Register();
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 15)
                .AddIngredient(ItemID.GoldBar, 30)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}