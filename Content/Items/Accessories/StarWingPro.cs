using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;

namespace TheStarGodSword.Content.Items.Accessories
{
    // ----- ModPlayer：存储每个玩家的平飞状态 -----
    public class WingHoverPlayer : ModPlayer
    {
        public bool wasHoveringLastFrame = false; // 上一帧是否在平飞
        public float hoverWingTime = -1f;         // 进入平飞时的飞行时间
    }

    // ----- 翅膀主类 -----
    [AutoloadEquip(EquipType.Wings)]
    public class StarWingPro : ModItem
    {
        public override void SetStaticDefaults()
        {
            ArmorIDs.Wing.Sets.Stats[Item.wingSlot] = new WingStats(
                flyTime: 200,
                flySpeedOverride: 8.7f,
                accelerationMultiplier: 1.4f
            );
        }

        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 20;
            Item.value = Item.sellPrice(gold: 6);
            Item.rare = ItemRarityID.Pink;
            Item.accessory = true;
        }

        // 垂直速度控制
        public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling, ref float ascentWhenRising,
            ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
        {
            var wingPlayer = player.GetModPlayer<WingHoverPlayer>();
            bool isHovering = player.controlDown && player.wingTime > 0f;

            if (isHovering)
            {
                // ===== 进入平飞 =====
                // 如果上一帧不在平飞，说明刚刚切换进来，保存当前飞行时间
                if (!wingPlayer.wasHoveringLastFrame)
                {
                    wingPlayer.hoverWingTime = player.wingTime;
                }
                else
                {
                    // 已经处于平飞状态：如果飞行时间被异常恢复了，强制恢复到保存值
                    // 注意：这里只在飞行时间**增加**时才干预（异常恢复），正常消耗则允许
                    if (player.wingTime > wingPlayer.hoverWingTime)
                    {
                        player.wingTime = wingPlayer.hoverWingTime;
                    }
                }

                // 完全悬停：所有垂直速度归零
                ascentWhenFalling = 0f;
                ascentWhenRising = 0f;
                maxCanAscendMultiplier = 0f;
                maxAscentMultiplier = 0f;
                constantAscend = 0f;
            }
            else
            {
                // ===== 退出平飞 =====
                // 恢复普通飞行数值
                ascentWhenFalling = 0.85f;
                ascentWhenRising = 0.15f;
                maxCanAscendMultiplier = 1f;
                maxAscentMultiplier = 3f;
                constantAscend = 0.135f;
            }

            // 记录当前帧是否在平飞，供下一帧判断
            wingPlayer.wasHoveringLastFrame = isHovering;
        }

        // 水平速度控制
        public override void HorizontalWingSpeeds(Player player, ref float speed, ref float acceleration)
        {
            if (player.controlDown && player.wingTime > 0f)
            {
                speed = 12f;
                acceleration = 2.5f;
            }
            else
            {
                speed = 10f;
                acceleration = 1.6f;
            }
        }

        // 配方
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarWing>(), 1)
                .AddIngredient(ItemID.FallenStar, 300)
                .AddIngredient(ItemID.BeetleHusk, 60)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}