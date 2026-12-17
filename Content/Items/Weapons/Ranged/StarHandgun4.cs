using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Content.Items.Materials;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class StarHandgun4 : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 48;
            Item.height = 30;
            Item.scale = 1f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 20);

            Item.damage = 240;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 5f;
            Item.ArmorPenetration = 60;
            Item.crit = 35;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 6;
            Item.useAnimation = 6;
            Item.autoReuse = false;
            Item.UseSound = SoundID.Item11;
            Item.noMelee = true;
            Item.shootSpeed = 40f;
            Item.useAmmo = AmmoID.Bullet;

            Item.shoot = ProjectileID.Bullet;
        }

        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-8f, 0f);
        }

        public override bool CanConsumeAmmo(Item ammo, Player player)
        {
            return Main.rand.Next(101) <= 50;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int bulletType = ModContent.ProjectileType<StarShootMagic>();

            Vector2 mouse = Main.MouseWorld;
            Vector2 dir = mouse - player.Center;
            dir.Normalize();

            // 子弹 + 超级星星炮的星星
            Projectile.NewProjectile(source, position, dir * 36f,
                bulletType, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position, dir * 44f,
                ProjectileID.SuperStar, damage, knockback * 2f, player.whoAmI);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarHandgun3>(), 1)
                .AddIngredient(ItemID.SuperStarCannon, 1)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 30)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
