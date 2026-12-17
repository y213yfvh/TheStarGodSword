using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 未知标枪 —— StellarJavelin与XxX合成，命中满员时引爆结算所有残留伤害
    /// </summary>
    public class XxXJavelin : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 60;
            Item.height = 60;
            Item.scale = 1.2f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 28);
            Item.damage = 175;   // 基础伤害 250 → 175（削弱 30%）
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 4f;
            Item.crit = 10;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shootSpeed = 22f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.XxXJavelinProjectile>();
        }

        public override bool CanUseItem(Player player)
        {
            // 限制同时存在的标枪数量（最多3发，预留空间）
            return player.ownedProjectileCounts[Item.shoot] < 33;
        }

        public override bool Shoot(Player player, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int count = Main.rand.Next(1, 4); // 1~3 均匀分布
            for (int i = 0; i < count; i++)
                Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI);
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StellarJavelin>(), 1)
                .AddIngredient(ModContent.ItemType<Materials.XxX>(), 1)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
