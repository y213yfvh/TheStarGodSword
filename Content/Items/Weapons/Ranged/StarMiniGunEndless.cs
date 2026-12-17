using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Players;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;
using Humanizer;
using TheStarGodSword.Content.Items.Placeable;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class StarMiniGunEndless : ModItem
    {
        public override void SetDefaults()
        {
            // --- 1. 武器基本属性 ---
            Item.width = 90;                 // 武器贴图宽度
            Item.height = 30;                // 武器贴图高度
            Item.scale = 1f;              // 武器整体缩放
            Item.rare = ItemRarityID.Red;   // 稀有度
            Item.value = Item.sellPrice(gold: 18);

            // --- 2. 战斗属性 ---
            Item.damage = 1;                 // 基础伤害
            Item.DamageType = DamageClass.Ranged; // 伤害类型为远程
            Item.knockBack = 3f;            // 击退力
            Item.ArmorPenetration = 70;     // 穿甲属性，直接减少敌人防御55点
            Item.crit =100;

            // --- 3. 使用与弹药属性 ---
            Item.useStyle = ItemUseStyleID.Shoot; // 射击风格，适用于枪
            Item.useTime = 4;                 // 每次射击间隔（帧数）
            Item.useAnimation = 4;            // 动画持续时间（帧数）
            Item.autoReuse = true;            // 是否能连发（按住不放持续射击）
            Item.UseSound = SoundID.Item11;     // 射击音效，枪械一般用 Item11
            Item.noMelee = true;               // 重要！防止近战判定，确保这是纯粹的远程武器
            Item.shootSpeed = 28f;             // 射弹速度
            Item.useAmmo = AmmoID.Bullet;      // 指定使用的弹药类型为子弹

            // --- 4. 射弹属性 ---
            // 这个值会被弹药覆盖，但必须设置一个有效值
            Item.shoot = ProjectileID.Bullet;   
        }

        // 辅助方法：调整手持位置偏移（如枪口太靠下或太靠内）
        public override Vector2? HoldoutOffset()
        {
            // X: 正数往右移，负数往左移；Y: 正数向上移，负数向下移
            return new Vector2(-8f, 0f);
        }

        // 可选方法：实现不消耗弹药概率（如迷你鲨）
        public override bool CanConsumeAmmo(Item ammo, Player player)
        {
            // 返回true表示消耗弹药，false表示不消耗
            return Main.rand.Next(101) <= 33; // 33%概率消耗弹药（即67%不消耗）
        }
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            var heatPlayer = player.GetModPlayer<WeaponHeatPlayer>();
            heatPlayer.continuousShootTimer = System.Math.Min(heatPlayer.continuousShootTimer + WeaponHeatPlayer.HeatPerShot, WeaponHeatPlayer.MaxHeat);
            
            int myType = ModContent.ProjectileType<StarShootEndless>();
            Vector2 newVelocity = velocity.SafeNormalize(Vector2.Zero) * 42f;
            Projectile.NewProjectile(source, position, newVelocity, myType, damage, knockback, player.whoAmI);
            // 直接使用修改后的 velocity，它已经包含了散布偏移
            newVelocity = velocity.SafeNormalize(Vector2.Zero) * 35f;
            Projectile.NewProjectile(source, position, newVelocity, myType, damage, knockback, player.whoAmI);
            newVelocity = velocity.SafeNormalize(Vector2.Zero) * 49f;
            Projectile.NewProjectile(source, position, newVelocity, myType, damage, knockback, player.whoAmI);
            newVelocity = velocity.SafeNormalize(Vector2.Zero) * 56f;
            Projectile.NewProjectile(source, position, newVelocity, myType, damage, knockback, player.whoAmI);
            newVelocity = velocity.SafeNormalize(Vector2.Zero) * 63f;
            Projectile.NewProjectile(source, position, newVelocity, myType, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position, velocity, myType, damage, knockback, player.whoAmI);
            return false;
        }
        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            var heatPlayer = player.GetModPlayer<WeaponHeatPlayer>();
            // 基础散布（精准时）
            float baseSpread = 0f;   // 约 1.15°
            // 最大散布（过热时）
            float maxSpread = 0.25f;     // 约 22.9°

            // 根据当前热度计算散布进度（0 ~ 1）
            float progress = heatPlayer.continuousShootTimer / (float)WeaponHeatPlayer.MaxHeat;
            // 当前散布角度
            float currentSpread = MathHelper.Lerp(baseSpread, maxSpread, progress);

            // 将速度方向随机旋转
            velocity = velocity.RotatedByRandom(currentSpread);

            // 可选：同时随机调整速度大小（散射）
            // velocity *= Main.rand.NextFloat(0.9f, 1.1f);
        }
        public override void AddRecipes()
		{
			Recipe recipe1 = CreateRecipe();
    		recipe1.AddIngredient(ModContent.ItemType<StarMiniGunEnd>(), 3);
            recipe1.AddIngredient(ItemID.FragmentVortex, 100);
            recipe1.AddIngredient(ItemID.FragmentNebula, 100);
            recipe1.AddIngredient(ItemID.FragmentSolar, 100);
            recipe1.AddIngredient(ItemID.FragmentStardust, 100);
    		recipe1.AddTile(TileID.MythrilAnvil);
    		recipe1.Register();
            Recipe recipe2 = CreateRecipe();
    		recipe2.AddIngredient(ModContent.ItemType<StarMiniGun5Furious>(),1);
            recipe2.AddIngredient(ModContent.ItemType<FallenStarBar>(), 100);
    		recipe2.AddTile(TileID.LunarCraftingStation);
    		recipe2.Register();
		}
    }
}