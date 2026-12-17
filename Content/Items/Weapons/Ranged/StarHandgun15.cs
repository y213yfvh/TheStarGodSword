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
    public class StarHandgun15 : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 48;
            Item.height = 30;
            Item.scale = 1f;
            Item.rare = ItemRarityID.LightPurple;
            Item.value = Item.buyPrice(gold: 8);

            // 肉后中期，机械三王后
            Item.damage = 20;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 3.5f;
            Item.crit = 5;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 8;
            Item.useAnimation = 8;
            Item.autoReuse = false;
            Item.UseSound = SoundID.Item11;
            Item.noMelee = true;
            Item.shootSpeed = 33f;
            Item.useAmmo = AmmoID.Bullet;

            Item.shoot = ProjectileID.Bullet;
        }

        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-8f, 0f);
        }

        public override bool CanConsumeAmmo(Item ammo, Player player)
        {
            return Main.rand.Next(101) <= 60; // 40% 不消耗
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int myType = ModContent.ProjectileType<StarShootMagic>();

            Vector2 mouse = Main.MouseWorld;
            Vector2 direction = mouse - player.Center;
            direction.Normalize();

            Projectile.NewProjectile(source, position, direction * 33f,
                myType, damage, knockback, player.whoAmI);
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarHandgun>(), 1)
                .AddIngredient(ItemID.HallowedBar, 15)
                .AddIngredient(ItemID.SoulofSight, 8)
                .AddIngredient(ItemID.SoulofMight, 8)
                .AddIngredient(ItemID.SoulofFright, 8)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}
