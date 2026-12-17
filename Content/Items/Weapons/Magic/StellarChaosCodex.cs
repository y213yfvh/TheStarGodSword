using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Items.Weapons.Magic
{
    public class StellarChaosCodex : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 250;
            Item.DamageType = DamageClass.Magic;
            Item.width = 28;
            Item.height = 30;
            Item.mana = 30;
            Item.useTime = 40;
            Item.useAnimation = 40;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 4f;
            Item.crit = 10;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shootSpeed = 1f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Ranged.ChaosCodexHoldout>();
        }

        public override bool CanUseItem(Player player)
        {
            return player.ownedProjectileCounts[Item.shoot] <= 0;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 60)
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 10)
                .AddIngredient(ModContent.ItemType<Materials.Origin>(), 1)
                .AddIngredient(ModContent.ItemType<Materials.Influence>(), 1)
                .AddIngredient(ModContent.ItemType<Materials.Accelerate>(), 1)
                .AddIngredient(ItemID.FragmentNebula, 15)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
