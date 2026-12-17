using System.Linq;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Content.Items.Placeable;

namespace TheStarGodSword.Content.Items.Accessories
{
    // ----- ModPlayer：存储每个玩家的平飞状态 -----
    public class WingHoverPlayer2 : ModPlayer
    {
        public bool wasHoveringLastFrame = false;
        public float hoverWingTime = -1f;
        public bool IsBraking;

        public override void PostUpdate()
        {
            IsBraking = false;
            if (Player.wingTime > 0 && Player.wingsLogic > 0 && !Player.mount.Active)
            {
                if (Main.keyState.IsKeyDown(Keys.LeftShift))
                {
                    IsBraking = true;
                    if (!Player.controlLeft && !Player.controlRight)
                        Player.velocity.X *= 0.7f;           // 不按方向 = 急停
                    else if (System.Math.Abs(Player.velocity.X) < 20f && Player.controlLeft){
                        if(Player.velocity.X>-4f){
                            Player.velocity.X *= 1.2f;           // 按方向 = 加速
                            if (Player.velocity.X > 0f){
                                Player.velocity.X -= 5f;
                                Player.velocity.X *= 0.7f;
                            }
                        }
                        else
                        {
                            Player.velocity.X *= 1.05f;
                        }
                    }else if (System.Math.Abs(Player.velocity.X) < 20f && Player.controlRight){
                        if(Player.velocity.X<4f){
                            Player.velocity.X *= 1.2f;           // 按方向 = 加速
                            if (Player.velocity.X < 0f){
                                Player.velocity.X += 5f;
                                Player.velocity.X *= 0.7f;
                            }
                        }
                        else
                        {
                            Player.velocity.X *= 1.05f;
                        }
                    }
                }
            }
        }
    }

    // ----- 翅膀主类 -----
    [AutoloadEquip(EquipType.Wings)]
    public class StarWingUltimate : ModItem
    {
        public override void SetStaticDefaults()
        {
            // flyTime: 飞行持续时间（帧），240 = 4 秒
            // flySpeedOverride: 水平滑翔最高速度，16 高于天界星盘(9.5)
            // accelerationMultiplier: 加速倍率，1.7 高于天界星盘(~1.5)
            ArmorIDs.Wing.Sets.Stats[Item.wingSlot] = new WingStats(
                flyTime: 240,
                flySpeedOverride: 16f,
                accelerationMultiplier: 1.7f
            );
        }

        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 20;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.accessory = true;
        }

        // 垂直速度控制
        // ascentWhenFalling: 下落时按↑的回升速度
        // ascentWhenRising: 上升时的加速度
        // maxCanAscendMultiplier: 最大上升倍率
        // maxAscentMultiplier: 最大上升速度上限
        // constantAscend: 恒定的向上漂移速度
        public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling, ref float ascentWhenRising,
            ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
        {
            var wingPlayer = player.GetModPlayer<WingHoverPlayer2>();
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
                ascentWhenFalling = 0.88f;
                ascentWhenRising = 0.18f;
                maxCanAscendMultiplier = 1.2f;
                maxAscentMultiplier = 4f;
                constantAscend = 0.15f;
            }

            // 记录当前帧是否在平飞，供下一帧判断
            wingPlayer.wasHoveringLastFrame = isHovering;
        }

        // 配方
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarWingPro>(), 1)
                .AddIngredient(ModContent.ItemType<Accelerate>(), 1)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 15)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}