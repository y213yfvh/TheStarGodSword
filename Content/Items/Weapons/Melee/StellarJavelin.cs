using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 星辉标枪 —— 投掷型长矛，命中后扎入敌人持续造成伤害（类似破晓之光）
    /// </summary>
    public class StellarJavelin : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 60;
            Item.height = 60;
            Item.scale = 1.2f;
            Item.rare = ItemRarityID.Red;
            Item.damage = 400;
            Item.DamageType = DamageClass.Melee;
            Item.value = Item.sellPrice(silver: 20);
            Item.knockBack = 4f;
            Item.crit = 10;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shootSpeed = 22f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.StellarJavelinProjectile>();
        }

        public override bool CanUseItem(Player player)
        {
            // 限制同时存在的标枪数量（所有者的总数）
            return player.ownedProjectileCounts[Item.shoot] < 35;
        }
        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 60)
                .AddIngredient(ItemID.DayBreak, 1)
                .AddIngredient(ItemID.LunarBar, 40)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
