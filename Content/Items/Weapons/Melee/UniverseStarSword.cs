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
using TheStarGodSword.Content.Items.Placeable;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class UniverseStarSword : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 150;
            Item.DamageType = DamageClass.Melee;
            Item.width = 120;
            Item.height = 120;
            Item.scale = 1.78f;
            Item.useTime = 50;
            Item.useAnimation = 50;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 20;
            Item.crit = 10;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Purple;
            Item.UseSound = SoundID.Item71;
            Item.autoReuse = true;
            Item.noMelee = false;
            Item.shoot = ModContent.ProjectileType<StarSwordUniverseStar>();
            Item.shootSpeed = 25f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 1. 刀光射弹（伤害比例不变）
            float direction = player.direction;
            float maxTime = player.itemAnimationMax;
            float scale = player.GetAdjustedItemScale(Item);
            int swordDamage = (int)(damage * 0.4f);
            Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                ModContent.ProjectileType<StarSwordSwingEnergyOfUniverse>(),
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

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 生成黑洞射弹（在原地停留）
            int blackHoleDamage = (int)(damageDone * 1.8f);
            int blackHoleType = ModContent.ProjectileType<BlackHoleProjectile>();

            int index = Projectile.NewProjectile(player.GetSource_ItemUse(Item), target.Center, Vector2.Zero,
                blackHoleType, blackHoleDamage, 5f, player.whoAmI, 1f); // ai[0]=1.0 默认尺寸
            
            if (index >= 0 && index < Main.projectile.Length)
            {
                Main.projectile[index].Center = target.Center;
                Main.projectile[index].velocity = Vector2.Zero;
            }

            int edgeStarCount = 15;
            Vector2 blackHolePos = target.Center;

            for (int i = 0; i < edgeStarCount; i++)
            {
                int edge = Main.rand.Next(4);
                Vector2 spawnPos = Vector2.Zero;
                float screenLeft = Main.screenPosition.X;
                float screenRight = Main.screenPosition.X + Main.screenWidth;
                float screenTop = Main.screenPosition.Y;
                float screenBottom = Main.screenPosition.Y + Main.screenHeight;
                float margin = 100f;

                switch (edge)
                {
                    case 0:
                        spawnPos = new Vector2(screenLeft - margin, Main.rand.NextFloat(screenTop, screenBottom));
                        break;
                    case 1:
                        spawnPos = new Vector2(screenRight + margin, Main.rand.NextFloat(screenTop, screenBottom));
                        break;
                    case 2:
                        spawnPos = new Vector2(Main.rand.NextFloat(screenLeft, screenRight), screenTop - margin);
                        break;
                    case 3:
                        spawnPos = new Vector2(Main.rand.NextFloat(screenLeft, screenRight), screenBottom + margin);
                        break;
                }

                Vector2 direction = blackHolePos - spawnPos;
                direction.Normalize();
                float speed = Main.rand.NextFloat(35f, 55f);
                Vector2 velocity = direction * speed;

                int edgeStarDamage = (int)(damageDone * 0.2f);
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), spawnPos, velocity,
                    ModContent.ProjectileType<StarSwordUniverseStar>(), edgeStarDamage, 5f, player.whoAmI);
            }

            // 减益效果
            target.AddBuff(ModContent.BuffType<Buffs.BlackHole>(), 15 * 60);

            // 屏幕震动
            ScreenShake.Add("UniverseStarSword", target.Center,
                (target.Center - player.Center).SafeNormalize(Vector2.Zero), 5.0f, 15f, 30);

            // 暗色粒子特效
            for (int i = 0; i < 10; i++)
                Dust.NewDust(target.position, target.width, target.height, DustID.Shadowflame, 0f, 0f, 0, default, 2.5f);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<FusionStarSword>(), 1)
                .AddIngredient(ItemID.LunarBar, 200)
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 20)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}