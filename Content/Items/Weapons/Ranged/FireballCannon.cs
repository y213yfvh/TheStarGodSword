using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 火球炮：发射追踪火球，命中敌人时生成火球外观与隐形静止伤害射弹。
    /// 攻击速度与基础属性类似耀星加农。
    /// </summary>
    public class FireballCannon : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 1100;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 40;
            Item.height = 24;
            Item.useTime = 45;
            Item.useAnimation = 45;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 2;
            Item.crit = 10;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item11;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<FireballCannonProjectile>();
            Item.shootSpeed = 35f;
            Item.noMelee = true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 朝鼠标方向发射
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDir = (mousePos - player.Center).SafeNormalize(Vector2.Zero);
            Vector2 shootVelocity = shootDir * Item.shootSpeed;
            Projectile.NewProjectile(source, position, shootVelocity, type, damage, knockback, player.whoAmI);
            return false;
        }

        public override void AddRecipes()
        {
            // 火球炮 = 耀星加农 + 396 坠落之星 + 1 Rebirth，在星辉重构器上合成
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StellarCannon>(), 1)
                .AddIngredient(ItemID.FallenStar, 396)
                .AddIngredient(ModContent.ItemType<Materials.Rebirth>(), 1)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}
