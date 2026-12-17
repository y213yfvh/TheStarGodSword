using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Ammo
{
    /// <summary>
    /// 星光弹（子弹类弹药）：命中的光弹，体积只有试验版的一半，
    /// 命中会给敌人附加"星星碎甲"(StarDefenseDebuff)。
    /// </summary>
    public class StellarLightBullet : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 16;
            Item.height = 16;
            Item.damage = 12;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 3f;
            Item.maxStack = 9999;
            Item.consumable = true;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(copper: 3);
            Item.ammo = AmmoID.Bullet;
            Item.shoot = ModContent.ProjectileType<Projectiles.Ranged.StellarLightBulletProjectile>();
            Item.shootSpeed = 16f;
        }

        public override void AddRecipes()
        {
            CreateRecipe(333)
                .AddIngredient(ItemID.FallenStar, 10)
                .AddIngredient(ItemID.MusketBall, 333)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}