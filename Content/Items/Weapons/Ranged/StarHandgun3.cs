using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;
using TheStarGodSword.Content.Items.Placeable;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class StarHandgun3 : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 48;
            Item.height = 30;
            Item.scale = 1f;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 10);

            Item.damage = 240;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 4f;
            Item.ArmorPenetration = 50;
            Item.crit = 30;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 6;
            Item.useAnimation = 6;
            Item.autoReuse = false;
            Item.UseSound = SoundID.Item11;
            Item.noMelee = true;
            Item.shootSpeed = 36f;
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
            int projType = ModContent.ProjectileType<StarShootMagic>();

            Vector2 mouse = Main.MouseWorld;
            Vector2 dir = mouse - player.Center;
            dir.Normalize();

            // 3 枚弹，不同速度层次
            Projectile.NewProjectile(source, position, dir * 36f,
                projType, damage, knockback, player.whoAmI);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarHandgun2>(), 1)
                .AddIngredient(ItemID.FragmentVortex, 20)
                .AddIngredient(ItemID.LunarBar, 12)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 20)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
