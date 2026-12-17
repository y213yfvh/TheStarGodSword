using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;

namespace TheStarGodSword.Content.Items.Accessories
{
    // 自动加载翅膀外观贴图（需要 StarWing_Wings.png）
    [AutoloadEquip(EquipType.Wings)]
    public class StarWing : ModItem
    {
        // 注册飞行数据（你可以根据喜好调整数值）
        public override void SetStaticDefaults()
        {
            // 参数: 飞行时间(帧), 水平速度, 加速度倍率
            // 这里设置为 3秒飞行时间，速度9，加速度2.5（类似日耀翅膀）
            ArmorIDs.Wing.Sets.Stats[Item.wingSlot] = new WingStats(
                flyTime: 150,        // 3秒 (180帧)
                flySpeedOverride: 8.4f,
                accelerationMultiplier: 1.4f
            );
        }

        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 20;
            Item.value = Item.sellPrice(gold: 4);
            Item.rare = ItemRarityID.Pink;
            Item.accessory = true;
        }

        // 可选：精细调整飞行手感（如果不重写，会使用 WingStats 的默认值）
        public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling, ref float ascentWhenRising,
            ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
        {
            ascentWhenFalling = 0.85f;   // 滑翔下落速度（越大下落越慢）
            ascentWhenRising = 0.15f;    // 上升速度（越大上升越快）
            maxCanAscendMultiplier = 1f;
            maxAscentMultiplier = 3f;
            constantAscend = 0.135f;
        }

        // 配方：使用你模组内的材料
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.SoulofFlight, 30)   // 飞翔之魂
                .AddIngredient(ItemID.FallenStar, 300)     // 坠落之星
                .AddIngredient(ItemID.SoulofLight, 60)    // 光明之魂（可选）
                .AddTile(TileID.MythrilAnvil)             // 秘银砧
                .Register();
        }
    }
}