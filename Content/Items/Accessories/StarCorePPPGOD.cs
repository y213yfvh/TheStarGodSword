using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using TheStarGodSword.Players;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Other;
using TheStarGodSword.Helpers; // 引用 WeaponEffectRegistry

namespace TheStarGodSword.Content.Items.Accessories
{
    public class StarCorePPPGOD : ModItem, IStarCore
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
            Item.value = Item.sellPrice(gold: 30);
            Item.rare = ItemRarityID.LightRed;
            Item.accessory = true; // 标记为饰品
        }
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // ---------- 基础加成 ----------
            player.moveSpeed += 0.2f;          // 增加 20% 移动速度
            player.statDefense += 32;           // 增加 32 点防御
            player.GetDamage(DamageClass.Generic) += 0.10f; // 增加 10% 通用伤害
            player.GetCritChance(DamageClass.Generic) += 10; // 增加 10% 全局暴击率
            player.lifeRegen += 20;             // 增加 10 点生命回复
            player.statLifeMax2 += 700;            // 增加 700 点最大生命值
            player.endurance = 1f - (1f - player.endurance) * (1f - 0.7f);
            // ---------- 泰拉靴功能 ----------
            player.moveSpeed += 0.1f;          // 额外 10% 移速
            player.accRunSpeed = System.Math.Max(player.accRunSpeed, 8.5f);          // 奔跑最高速度
            player.rocketBoots = System.Math.Max(player.rocketBoots, 3);             // 火箭靴等级 3（最高）
            player.noFallDmg = true;            // 免疫掉落伤害
            player.waterWalk = true;            // 水上行走
            player.fireWalk = true;             // 熔岩上行走
            player.lavaImmune = true;           // 免疫熔岩伤害
            player.iceSkate = true;             // 冰面滑行
            player.accFlipper = true;           // 水中游泳加速
            // --- 2. 集成神话护身符的效果 ---
            // 生命再生 +1 HP/s
            player.lifeRegen += 2; // 注意：player.lifeRegen 单位是 "每 0.5 秒"，所以 +2 约等于 1 HP/s
            // 缩短耐药性减益持续时间 25%
            player.pStone = true;

            // --- 3. 集成十字项链的效果 ---
            // 延长受伤后的无敌时间
            player.longInvince = true;

            // --- 4. 集成毒刺项链的效果 ---
            player.GetArmorPenetration(DamageClass.Generic) += 5f; // 护甲穿透 +5
            player.honeyCombItem = Item;                           // 受伤释放蜜蜂 + 获得蜂蜜增益

            // ---------- 武器专属联动 ----------
            WeaponEffectRegistry.ApplyWeaponEffects(player, player.HeldItem);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarCorePPP>(), 8)
                .AddIngredient(ItemID.BeetleHusk, 900)
                .AddIngredient(ItemID.FallenStar, 1500)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}