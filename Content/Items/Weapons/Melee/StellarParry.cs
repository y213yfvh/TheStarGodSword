using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 星辉格挡剑 —— 右键格挡0.2秒，受击清冷却+大范围AOE
    /// </summary>
    public class StellarParry : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 1000;
            Item.DamageType = DamageClass.Melee;
            Item.width = 80;
            Item.height = 80;
            Item.scale = 1.7f;
            Item.useTime = 16;
            Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 10;
            Item.crit = 0;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.noMelee = false;
            Item.shoot = ModContent.ProjectileType<StarSwordSwingEnergyOfBurst>();
            Item.shootSpeed = 1f;
        }

        public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
        {
            if (player.altFunctionUse == 2) damage *= 0f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)
            {
                Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                    ModContent.ProjectileType<ParrySwordVisual>(),
                    0, 0f, player.whoAmI, Item.type);
                return false;
            }
            Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                ModContent.ProjectileType<StarSwordSwingEnergyOfBurst>(),
                0, 0f, player.whoAmI, player.direction, player.itemAnimationMax, player.GetAdjustedItemScale(Item) * 80f / 120f);
            return false;
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            var sp = player.GetModPlayer<StarGodSwordPlayer>();
            if (player.altFunctionUse == 2)
            {
                if (sp.parryCooldown > 0) return false;
                Item.noUseGraphic = true;
                return true;
            }
            Item.noUseGraphic = false;
            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                var sp = player.GetModPlayer<StarGodSwordPlayer>();
                sp.parryTimer = 30; // 0.5秒
                sp.parryCooldown = 300;
                sp.parryActive = true;
                sp.parryTriggered = false;
            }
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 100)
                .AddIngredient(ItemID.LunarBar, 20)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
