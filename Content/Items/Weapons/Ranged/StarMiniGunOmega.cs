using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Players;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;
using TheStarGodSword.Content.Items.Materials;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// Ω 转轮机枪 —— StarMiniGunEndless 终极形态，秒伤 ~30,000
    /// 基础伤害 1，超暴击：超过 100% 部分每 1% 提高 2% 暴击伤害
    /// </summary>
    public class StarMiniGunOmega : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 90;
            Item.height = 30;
            Item.scale = 1.1f;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 20);

            Item.damage = 1;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 3f;
            Item.ArmorPenetration = 80;

            // 335% 暴击 → 235% 溢出 → +470% 暴伤 → 670% 总暴伤
            // 基础 = 1 + 20 = 21 → 每发 140.7 → 180/秒 → 25,326 DPS
            Item.crit = 150;

            Item.useTime = 2;
            Item.useAnimation = 2;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item11;
            Item.noMelee = true;
            Item.shootSpeed = 30f;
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
            var heatPlayer = player.GetModPlayer<WeaponHeatPlayer>();
            heatPlayer.continuousShootTimer = System.Math.Min(
                heatPlayer.continuousShootTimer + WeaponHeatPlayer.HeatPerShot,
                WeaponHeatPlayer.MaxHeat);

            int myType = ModContent.ProjectileType<StarShootEndless>();

            // 6 枚射弹
            Projectile.NewProjectile(source, position,
                velocity.SafeNormalize(Vector2.Zero) * 35f, myType, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position,
                velocity.SafeNormalize(Vector2.Zero) * 44f, myType, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position,
                velocity.SafeNormalize(Vector2.Zero) * 53f, myType, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position,
                velocity.SafeNormalize(Vector2.Zero) * 62f, myType, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position,
                velocity.SafeNormalize(Vector2.Zero) * 71f, myType, damage, knockback, player.whoAmI);
            Projectile.NewProjectile(source, position,
                velocity.SafeNormalize(Vector2.Zero) * 80f, myType, damage, knockback, player.whoAmI);

            return false;
        }

        public override void ModifyShootStats(Player player, ref Vector2 position,
            ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            var heatPlayer = player.GetModPlayer<WeaponHeatPlayer>();
            float baseSpread = 0f;
            float maxSpread = 0.35f;
            float progress = heatPlayer.continuousShootTimer / (float)WeaponHeatPlayer.MaxHeat;
            float currentSpread = MathHelper.Lerp(baseSpread, maxSpread, progress);
            velocity = velocity.RotatedByRandom(currentSpread);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarMiniGunEndless>(), 1)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 60)
                .AddIngredient(ItemID.LunarBar, 40)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
