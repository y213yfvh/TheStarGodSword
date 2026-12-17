using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Magic;

namespace TheStarGodSword.Content.Items.Weapons.Magic
{
    /// <summary>
    /// 星星棒：每次攻击在光标上方 1200 像素处生成一颗下落星星。
    /// </summary>
    public class StarRod : ModItem
    {
        private const float SkySpawnHeight = 1200f;
        private const float HorizontalSpawnOffset = 180f;
        private const float VerticalSpawnOffset = 120f;

        public override void SetDefaults()
        {
            Item.damage = 25;
            Item.DamageType = DamageClass.Magic;
            Item.width = 34;
            Item.height = 34;
            Item.mana = 20;
            Item.useTime = 28;
            Item.useAnimation = 28;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 4f;
            Item.value = Item.sellPrice(silver: 50);
            Item.rare = ItemRarityID.Blue;
            Item.UseSound = SoundID.Item43;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.shootSpeed = 12f;
            Item.shoot = ModContent.ProjectileType<StarRodStar>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Vector2 targetPosition = Main.MouseWorld;

            // 从光标上方随机偏移处生成，但初始速度仍然朝光标方向。
            Vector2 spawnPosition = targetPosition + new Vector2(
                Main.rand.NextFloat(-HorizontalSpawnOffset, HorizontalSpawnOffset),
                -SkySpawnHeight + Main.rand.NextFloat(-VerticalSpawnOffset, VerticalSpawnOffset));

            Vector2 fallVelocity = (targetPosition - spawnPosition).SafeNormalize(Vector2.UnitY) * Item.shootSpeed;

            // ai[0] = 1f：不额外加重力，让初始速度直接指向光标。
            Projectile.NewProjectile(source, spawnPosition, fallVelocity, type, damage, knockback, player.whoAmI, 1f);

            // 返回 false：完全接管发射逻辑，避免额外生成默认射弹。
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.ManaCrystal, 5)
                .AddIngredient(ItemID.Wood, 10)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
