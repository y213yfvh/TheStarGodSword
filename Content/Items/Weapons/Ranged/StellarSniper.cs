using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Placeable;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 星辉狙击枪 —— 前摇蓄力后发射高伤穿透弹
    /// </summary>
    public class StellarSniper : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 5000;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 60;
            Item.height = 20;
            Item.useTime = 90;
            Item.useAnimation = 90;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 6f;
            Item.crit = 19;
            Item.scale = 1.3f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 20);
            Item.autoReuse = false;
            Item.channel = false;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shootSpeed = 1f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Ranged.StellarSniperHoldout>();
        }

        public override bool CanUseItem(Player player)
        {
            return player.ownedProjectileCounts[Item.shoot] <= 0;
        }
                public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 80)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 20)
                .AddIngredient(ItemID.SniperRifle, 1)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
