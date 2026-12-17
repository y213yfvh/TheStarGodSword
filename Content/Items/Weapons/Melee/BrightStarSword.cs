using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class BrightStarSword : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 50;
            Item.DamageType = DamageClass.Melee;
            Item.width = 80;
            Item.height = 80;
            Item.scale = 1.1f;
            Item.useTime = 25;
            Item.useAnimation = 25;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 12;
            Item.crit = 5;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.LightPurple;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.noMelee = false;

            // 设置远程射弹类型和速度（会被 Shoot 方法覆盖，但需要占位）
            Item.shoot = ModContent.ProjectileType<StarSwordProjectile2>();
            Item.shootSpeed = 35f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 1. 生成刀光射弹，伤害80%
            float direction = player.direction;
            float maxTime = player.itemAnimationMax;
            float scale = player.GetAdjustedItemScale(Item) * 80f / 120f;
            int swordDamage = (int)(damage * 0.2f);
            Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                ModContent.ProjectileType<StarSwordSwingEnergy>(),
                swordDamage, knockback, player.whoAmI, direction, maxTime, scale);

            // 2. 生成主远程射弹（指向鼠标）
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDirection = mousePos - player.Center;
            shootDirection.Normalize();
            Vector2 shootVelocity = shootDirection * Item.shootSpeed;
            Projectile.NewProjectile(source, position, shootVelocity,
                type, damage, knockback, player.whoAmI);

            return false;
        }

        // ★ 命中敌人时额外散射弹幕
        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 散射 3 枚额外射弹，伤害为主伤害的 30%，带有随机散射角度
            int extraCount = 3;
            float spreadAngle = MathHelper.ToRadians(20); // 散射角度 20°
            float baseSpeed = Item.shootSpeed * 0.7f;     // 速度略低

            for (int i = 0; i < extraCount; i++)
            {
                Vector2 spawnPos = player.Center + new Vector2(player.direction * 40f, 0f);
                Vector2 directionToTarget = (target.Center - spawnPos).SafeNormalize(Vector2.Zero);
                Vector2 velocity = directionToTarget * baseSpeed;
                velocity = velocity.RotatedByRandom(spreadAngle); // 随机散射

                int extraDamage = (int)(damageDone * 0.3f); // 额外射弹伤害30%
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), spawnPos, velocity,
                    ModContent.ProjectileType<StarSwordProjectile2>(),
                    extraDamage, Item.knockBack * 0.6f, player.whoAmI);
            }
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StandardStarSword>(), 1)
                .AddIngredient(ItemID.SoulofMight, 50)
                .AddIngredient(ItemID.SoulofSight, 50)
                .AddIngredient(ItemID.SoulofFright, 50)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}