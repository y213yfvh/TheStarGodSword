using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Magic;

namespace TheStarGodSword.Content.Items.Weapons.Magic
{
    /// <summary>
    /// 智能星星棒：从光标上方降下智能星星射弹，飞行 300 像素后自动偏折追踪最近敌人。
    /// </summary>
    public class SmartStarRod : ModItem
    {
        private const float SkySpawnHeight = 1200f;
        private const float HorizontalSpawnOffset = 180f;
        private const float VerticalSpawnOffset = 120f;

        public override void SetDefaults()
        {
            Item.damage = 35;
            Item.DamageType = DamageClass.Magic;
            Item.width = 34;
            Item.height = 34;
            Item.mana = 20;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 4f;
            Item.value = Item.sellPrice(silver: 80);
            Item.rare = ItemRarityID.Green;
            Item.UseSound = SoundID.Item43;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.shootSpeed = 14f;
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
            // ai[1] = 1f：启用智能偏折 AI。
            Projectile.NewProjectile(source, spawnPosition, fallVelocity, type, damage, knockback,
                player.whoAmI, 1f, 1f);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarRod>(), 1)
                .AddIngredient(ItemID.MeteoriteBar, 30)
                .AddIngredient(ItemID.StoneBlock, 50)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
