using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Other;
using TheStarGodSword.Helpers; // 引用 WeaponEffectRegistry

namespace TheStarGodSword.Content.Items.Accessories
{
    public class StarCorePro : ModItem, IStarCore
    {
        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            // 检查已装备的饰品是否也是 IStarCore
            if (equippedItem.ModItem is IStarCore && equippedItem.type != Item.type)
                return false; // 阻止装备

            return true;
        }
        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.value = Item.sellPrice(gold: 2);
            Item.rare = ItemRarityID.Orange;
            Item.accessory = true; // [!code highlight] 关键属性，标记为饰品
        }
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // 在这里实现你的饰品效果
            player.moveSpeed += 0.1f;    // 增加 10% 移动速度
            player.statDefense += 5;     // 增加 5 点防御
            player.GetDamage(DamageClass.Generic) += 0.1f; // 增加 10% 通用伤害
            player.GetCritChance(DamageClass.Generic) += 5; // 增加 5% 全局暴击率
            WeaponEffectRegistry.ApplyWeaponEffects(player, player.HeldItem);
        }
        
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarCore>(), 1)
                .AddIngredient(ItemID.MeteoriteBar, 100)
                .AddIngredient(ItemID.FallenStar, 80)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}