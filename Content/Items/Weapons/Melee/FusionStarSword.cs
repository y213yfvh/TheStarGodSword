using Terraria;
using TheStarGodSword.Helpers;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using System;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class FusionStarSword : ModItem
    {
        public override void SetDefaults()
        {
            // ----- 融合自 TrueOriginalStarSword 的属性 -----
            Item.damage = 150;
            Item.DamageType = DamageClass.Melee;
            Item.width = 120;
            Item.height = 120;
            Item.scale = 1.55f;
            Item.useTime = 50;
            Item.useAnimation = 50;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 20;
            Item.crit = 30;
            Item.value = Item.sellPrice(gold: 15);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item71;
            Item.autoReuse = true;

            Item.noMelee = false;
            Item.shoot = ModContent.ProjectileType<StarSwordProjectile2>();
            Item.shootSpeed = 25f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 1. 刀光射弹（伤害比例不变）
            float direction = player.direction;
            float maxTime = player.itemAnimationMax;
            float scale = player.GetAdjustedItemScale(Item);
            int swordDamage = (int)(damage * 0.1f);
            Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                ModContent.ProjectileType<StarSwordSwingEnergyOfFusionStarSword>(),
                swordDamage, knockback, player.whoAmI, direction, maxTime, scale);

            // 2. 主远程射弹：5 枚散射
            int mainCount = 5;
            float spreadAngle = MathHelper.ToRadians(30);
            float baseSpeed = Item.shootSpeed;
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDirection = mousePos - player.Center;
            shootDirection.Normalize();

            int mainDamage = (int)(damage * 0.5f);

            for (int i = 0; i < mainCount; i++)
            {
                float angleOffset = MathHelper.Lerp(-spreadAngle / 2, spreadAngle / 2, i / (float)(mainCount - 1));
                angleOffset += Main.rand.NextFloat(-0.05f, 0.05f);
                Vector2 rotatedVelocity = shootDirection.RotatedBy(angleOffset) * baseSpeed;
                Projectile.NewProjectile(source, position, rotatedVelocity,
                    type, mainDamage, knockback, player.whoAmI);
            }

            return false;
        }

        // ★ 命中敌人时：从敌人位置向四面八方散射慢速弹幕
        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            int extraCount = 8;
            float baseSpeed = Item.shootSpeed * 0.3f; // 速度很慢
            Vector2 spawnPos = target.Center;         // ★ 从敌人中心生成

            int extraDamage = (int)(damageDone * 0.06f);

            for (int i = 0; i < extraCount; i++)
            {
                // 随机方向（360° 均匀分布）
                float angle = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 velocity = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * baseSpeed;
                // 加入微小随机速度变化，让弹幕更自然
                velocity *= Main.rand.NextFloat(0.8f, 1.2f);

                Projectile.NewProjectile(player.GetSource_ItemUse(Item), spawnPos, velocity,
                    ModContent.ProjectileType<StarSwordProjectile2>(),
                    extraDamage, Item.knockBack * 0.6f, player.whoAmI);
            }

            // --- 融合 TrueOriginalStarSword 的命中特效 ---
            target.AddBuff(ModContent.BuffType<Buffs.StarHotDefenseDebuff>(), 10 * 60);

            ScreenShake.Add("FusionStarSword", target.Center,
                (target.Center - player.Center).SafeNormalize(Vector2.Zero), 2.5f, 12f, 25);

            for (int i = 0; i < 3; i++)
                Dust.NewDust(target.position, target.width, target.height, DustID.GoldFlame, 0f, 0f, 0, default, 2.5f);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<BrightStarSword>(), 1)
                .AddIngredient(ModContent.ItemType<TrueOriginalStarSword>(), 1)
                .AddIngredient(ItemID.FragmentSolar, 120)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}