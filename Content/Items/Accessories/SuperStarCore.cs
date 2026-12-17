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
    public class SuperStarCore : ModItem, IStarCore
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
            Item.value = Item.sellPrice(gold: 4);
            Item.rare = ItemRarityID.Orange;
            Item.accessory = true; // [!code highlight] 关键属性，标记为饰品
        }
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // 在这里实现你的饰品效果
            player.moveSpeed += 0.2f;    // 增加 20% 移动速度
            player.statDefense += 8;     // 增加 8 点防御
            player.GetDamage(DamageClass.Generic) += 0.1f; // 增加 10% 通用伤害
            player.GetCritChance(DamageClass.Generic) += 5; // 增加 5% 全局暴击率
            player.moveSpeed += 0.08f;      // 8% 额外移速
            player.accRunSpeed = System.Math.Max(player.accRunSpeed, 7.5f);      // 奔跑最高速度
            // 2. 飞行能力
            player.rocketBoots = System.Math.Max(player.rocketBoots, 3);         // 火箭靴等级 3（最高）
            // 3. 下落与掉落
            player.noFallDmg = true;        // 【新增】免疫所有掉落伤害（幸运马掌效果）
            // 4. 液体行走
            player.waterWalk = true;        // 水上行走
            player.fireWalk = true;         // 熔岩上行走
            player.lavaImmune = true;       // 免疫熔岩伤害
            // 5. 冰面滑行
            player.iceSkate = true;         // 冰靴效果
            // 6. 游泳加速（脚蹼）
            player.accFlipper = true;       // 水中游泳加速
            WeaponEffectRegistry.ApplyWeaponEffects(player, player.HeldItem);
        }
        
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarCorePro>(), 1)
                .AddIngredient(ItemID.TerrasparkBoots, 1)
                .AddIngredient(ItemID.LuckyHorseshoe, 1)
                .AddIngredient(ItemID.Obsidian, 100)
                .AddTile(TileID.TinkerersWorkbench)
                .Register();
        }
    }
}