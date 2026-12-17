using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Magic;

namespace TheStarGodSword.Content.Items.Weapons.Magic
{
    /// <summary>
    /// 智能多重星星发射器：直接发射 3 发智能星星射弹，相邻星星间隔 15 度。
    /// </summary>
    public class SmartMultiStarLauncher : ModItem
    {
        private const float SpreadAngle = MathHelper.Pi / 12f; // 15 度

        public override void SetDefaults()
        {
            Item.damage = 15;
            Item.DamageType = DamageClass.Magic;
            Item.width = 34;
            Item.height = 34;
            Item.mana = 40;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 3f;
            Item.value = Item.sellPrice(gold: 2);
            Item.rare = ItemRarityID.Orange;
            Item.UseSound = SoundID.Item43;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.shootSpeed = 14f;
            Item.shoot = ModContent.ProjectileType<StarRodStar>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            float baseAngle = velocity.ToRotation();

            for (int i = -1; i <= 1; i++)
            {
                float angle = baseAngle + SpreadAngle * i;
                Vector2 shotVelocity = new Vector2(Item.shootSpeed, 0f).RotatedBy(angle);

                // ai[0] = 1f：直接直线发射，不从天而降。
                // ai[1] = 1f：启用智能偏折 AI。
                Projectile.NewProjectile(source, position, shotVelocity, type, damage, knockback,
                    player.whoAmI, 1f, 1f);
            }

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<MultiStarLauncher>(), 1)
                .AddIngredient(ModContent.ItemType<SmartStarRod>(), 1)
                .AddIngredient(ItemID.HellstoneBar, 10)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
