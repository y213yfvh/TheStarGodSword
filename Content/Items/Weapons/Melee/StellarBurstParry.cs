using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Items.Placeable;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 组合·星爆 —— 融合星爆的散射弹幕与星辉守卫者的格挡能力
    /// </summary>
    public class StellarBurstParry : ModItem
    {
        public override void SetDefaults()
        {
            // 基础属性：在星爆与星辉守卫者之间取一个融合档位
            Item.damage = 500;
            Item.DamageType = DamageClass.Melee;
            Item.width = 80;
            Item.height = 80;
            Item.scale = 1.3f;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 12;
            Item.crit = 15;
            Item.value = Item.sellPrice(gold: 24);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.noMelee = false;

            // 左键发射星爆弹幕
            Item.shoot = ModContent.ProjectileType<StarBurstProjectile>();
            Item.shootSpeed = 25f;
        }

        public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
        {
            // 右键格挡时不给近战伤害
            if (player.altFunctionUse == 2)
                damage *= 0f;
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            var sp = player.GetModPlayer<StarGodSwordPlayer>();
            if (player.altFunctionUse == 2)
            {
                if (sp.parryCooldown > 0)
                    return false;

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
                sp.parryTimer = 30;        // 0.5秒格挡窗口
                sp.parryCooldown = 300;    // 5秒冷却
                sp.parryActive = true;
                sp.parryTriggered = false;
            }
            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)
            {
                // 右键：格挡视觉
                Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                    ModContent.ProjectileType<ParrySwordVisual>(),
                    0, 0f, player.whoAmI, Item.type);
                return false;
            }

            // 左键：星爆刀光（纯视觉）
            float direction = player.direction;
            float maxTime = player.itemAnimationMax;
            float scale = player.GetAdjustedItemScale(Item) * 80f / 120f;
            Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                ModContent.ProjectileType<StarSwordSwingEnergyOfBurst>(),
                0, 0f, player.whoAmI, direction, maxTime, scale);

            // 左键：散射星星碎片，伤害为本体的 8%
            int count = Main.rand.Next(5, 15);
            float spreadAngle = MathHelper.ToRadians(25);
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDir = (mousePos - player.Center).SafeNormalize(Vector2.Zero);

            int starDamage = (int)(damage * 0.08f);
            if (starDamage < 1) starDamage = 1;

            for (int i = 0; i < count; i++)
            {
                float angleOffset = Main.rand.NextFloat(-spreadAngle / 2, spreadAngle / 2);
                Vector2 vel = shootDir.RotatedBy(angleOffset) * Item.shootSpeed * Main.rand.NextFloat(0.85f, 1.15f);
                Projectile.NewProjectile(source, position, vel, type, starDamage, knockback, player.whoAmI);
            }

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StellarBurst>(), 1)
                .AddIngredient(ModContent.ItemType<StellarParry>(), 1)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 20)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 40)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}
