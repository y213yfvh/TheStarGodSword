using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class StarHandgun : ModItem
    {
        public override void SetDefaults()
        {
            // --- 1. 武器基本属性 ---
            Item.width = 48;                 // 武器贴图宽度
            Item.height = 30;                // 武器贴图高度
            Item.scale = 1f;              // 武器整体缩放
            Item.rare = ItemRarityID.Pink;   // 稀有度
            Item.value = Item.sellPrice(silver: 60);

            // --- 2. 战斗属性 ---
            Item.damage = 20;                 // 基础伤害
            Item.DamageType = DamageClass.Ranged; // 伤害类型为远程
            Item.knockBack = 3f;            // 击退力
            Item.crit = 20;

            // --- 3. 使用与弹药属性 ---
            Item.useStyle = ItemUseStyleID.Shoot; // 射击风格，适用于枪
            Item.useTime = 8;                 // 每次射击间隔（帧数）
            Item.useAnimation = 8;            // 动画持续时间（帧数）
            Item.autoReuse = false;            // 是否能连发（按住不放持续射击）
            Item.UseSound = SoundID.Item11;     // 射击音效，枪械一般用 Item11
            Item.noMelee = true;               // 重要！防止近战判定，确保这是纯粹的远程武器
            Item.shootSpeed = 30f;             // 射弹速度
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
            return Main.rand.Next(101) <= 67; // 60%概率消耗弹药（即40%不消耗）
        }
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int myType = ModContent.ProjectileType<StarShoot>();
            
            // 构造新速度：方向取玩家瞄准方向（鼠标），长度设为 35
            Vector2 mouse = Main.MouseWorld;
            Vector2 direction = mouse - player.Center;
            direction.Normalize();
            float speed = 35f;
            Vector2 newVelocity = direction * speed;
            
            Projectile.NewProjectile(source, position, newVelocity, myType, damage, knockback, player.whoAmI);
            return false;
        }
        public override void AddRecipes()
		{
			Recipe recipe1 = CreateRecipe();
            recipe1.AddIngredient(ModContent.ItemType<BeginStarGun>(), 1);
            recipe1.AddIngredient(ItemID.FallenStar, 60);
            recipe1.AddIngredient(ItemID.PalladiumBar, 60);
    		recipe1.AddTile(TileID.Anvils);
    		recipe1.Register();
            Recipe recipe2 = CreateRecipe();
            recipe2.AddIngredient(ModContent.ItemType<BeginStarGun>(), 1);
            recipe2.AddIngredient(ItemID.FallenStar, 60);
            recipe2.AddIngredient(ItemID.CobaltBar, 60);
    		recipe2.AddTile(TileID.Anvils);
    		recipe2.Register();
		}
    }
}