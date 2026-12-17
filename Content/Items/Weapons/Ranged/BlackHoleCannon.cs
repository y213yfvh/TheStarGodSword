using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    public class BlackHoleCannon : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 10000;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 60;
            Item.height = 30;
            Item.useTime = 3600;
            Item.useAnimation = 3600;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 8f;
            Item.crit = 15;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item36;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shootSpeed = 1f;
            Item.shoot = ModContent.ProjectileType<BlackHoleCannonHoldout>();
        }

        public override bool CanUseItem(Player player)
        {
            return player.ownedProjectileCounts[Item.shoot] <= 0;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StellarCannon>(), 1)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 50)
                .AddIngredient(ItemID.FallenStar, 300)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
