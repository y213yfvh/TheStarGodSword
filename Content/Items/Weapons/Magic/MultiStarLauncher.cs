using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Magic;

namespace TheStarGodSword.Content.Items.Weapons.Magic
{
    /// <summary>
    /// 多重星星发射器：一次攻击朝光标方向发射 3 发星星射弹，相邻两发间隔 20 度。
    /// </summary>
    public class MultiStarLauncher : ModItem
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
            Item.value = Item.sellPrice(gold: 1, silver: 20);
            Item.rare = ItemRarityID.Blue;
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

            // -20 度、0 度、+20 度，共 3 发，每发伤害都由 damage 传入，因此都是 15。
            for (int i = -1; i <= 1; i++)
            {
                float angle = baseAngle + SpreadAngle * i;
                Vector2 shotVelocity = new Vector2(Item.shootSpeed, 0f).RotatedBy(angle);

                Projectile.NewProjectile(source, position, shotVelocity, type, damage, knockback,
                    player.whoAmI, 1f);
            }

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarLauncher>(), 3)
                .AddTile(TileID.Anvils)
                .Register();
        }

    }
}
