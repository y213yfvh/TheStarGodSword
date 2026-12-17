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
using TheStarGodSword.Content.Buffs;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class TrueUniverseStarSword : ModItem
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
            Item.crit = 24;
            Item.value = Item.sellPrice(gold: 24);
            Item.rare = ItemRarityID.Purple;
            Item.UseSound = SoundID.Item71;
            Item.autoReuse = true;
            Item.noMelee = false;
            Item.shoot = ModContent.ProjectileType<StarSwordUniverseStar>();
            Item.shootSpeed = 25f;
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            var sp = player.GetModPlayer<Players.StarGodSwordPlayer>();

            bool rightClick = player.altFunctionUse == 2;
            if (player.whoAmI == Main.myPlayer && !Main.mouseRight)
                rightClick = false;

            sp.pendingTrueUniverseRightClick = rightClick;

            if (rightClick)
            {
                if (player.HasBuff(ModContent.BuffType<TrueUniverseCooldownBuff>()))
                {
                    sp.pendingTrueUniverseRightClick = false;
                    return false;
                }
                Item.useTime = 10;
                Item.useAnimation = 10;
                Item.shoot = ModContent.ProjectileType<StarSwordUniverseStar>();
            }
            else
            {
                Item.useTime = 50;
                Item.useAnimation = 50;
                Item.shoot = ModContent.ProjectileType<StarSwordUniverseStar>();
            }
            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            var sp = player.GetModPlayer<Players.StarGodSwordPlayer>();
            bool rightClick = sp.pendingTrueUniverseRightClick;
            sp.pendingTrueUniverseRightClick = false;

            if (rightClick)
            {
                player.AddBuff(ModContent.BuffType<TrueUniverseBuff>(), 300);
                player.AddBuff(ModContent.BuffType<TrueUniverseCooldownBuff>(), 1200);

                for (int i = 0; i < 40; i++)
                {
                    Dust d = Dust.NewDustPerfect(player.Center, DustID.Shadowflame,
                        Main.rand.NextVector2Circular(6f, 6f) - Vector2.UnitY * 2f, 150, default, 3f);
                    d.noGravity = true;
                }

                ScreenShake.Add("TrueUniverseStarSword_RightClick", player.Center, Vector2.UnitY, 10f, 15f, 20);
                return false;
            }

            // ====== 左键攻击 ======
            bool buffed = player.HasBuff(ModContent.BuffType<TrueUniverseBuff>());
            float direction = player.direction;
            Vector2 mousePos = Main.MouseWorld;
            Vector2 shootDir = mousePos - player.Center;
            if (shootDir == Vector2.Zero)
                shootDir = Vector2.UnitX * direction;
            shootDir.Normalize();

            // 刀光：平时暗紫 → BUFF 类星体
            int swingType = buffed
                ? ModContent.ProjectileType<QuasarSwingEnergy>()
                : ModContent.ProjectileType<StarSwordSwingEnergyOfUniverse>();
            Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                swingType, (int)(damage * 0.4f), knockback, player.whoAmI, direction, player.itemAnimationMax, player.GetAdjustedItemScale(Item));

            // 5 枚散射星：平时暗色 → BUFF 类星体碎片
            int fragType = buffed
                ? ModContent.ProjectileType<QuasarFragment>()
                : type; // type = StarSwordUniverseStar
            int mainDamage = buffed
                ? (int)(damage * 1.8f)   // BUFF 期间伤害 +50%
                : (int)(damage * 0.6f);
            float spreadAngle = MathHelper.ToRadians(30);
            for (int i = 0; i < 5; i++)
            {
                float offset = MathHelper.Lerp(-spreadAngle / 2, spreadAngle / 2, i / 4f);
                offset += Main.rand.NextFloat(-0.05f, 0.05f);
                Vector2 vel = shootDir.RotatedBy(offset) * Item.shootSpeed;
                Projectile.NewProjectile(source, position, vel, fragType, mainDamage, knockback, player.whoAmI);
            }

            // BUFF 期间：额外快速挥砍
            if (buffed)
            {
                float extraDir = direction;
                Projectile.NewProjectile(source, player.Center, Vector2.Zero,
                    ModContent.ProjectileType<QuasarSwingEnergy>(),
                    (int)(damage * 0.85f), knockback, player.whoAmI, extraDir, player.itemAnimationMax, player.GetAdjustedItemScale(Item));

                for (int i = 0; i < 3; i++)
                {
                    Vector2 fastVel = shootDir.RotatedBy(Main.rand.NextFloat(-0.08f, 0.08f))
                        * (Item.shootSpeed * 1.3f);
                    Projectile.NewProjectile(source, position, fastVel,
                        ModContent.ProjectileType<QuasarFragment>(),
                        (int)(damage * 0.4f), knockback, player.whoAmI);
                }

                Projectile.NewProjectile(source, position, shootDir * 28f,
                    ModContent.ProjectileType<QuasarBlast>(),
                    (int)(damage * 2.1f), knockback, player.whoAmI);
            }

            return false;
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            bool buffed = player.HasBuff(ModContent.BuffType<TrueUniverseBuff>());

            // 命中减冷却
            for (int i = 0; i < Player.MaxBuffs; i++)
            {
                if (player.buffType[i] == ModContent.BuffType<TrueUniverseCooldownBuff>() && player.buffTime[i] > 0)
                {
                    player.buffTime[i] = System.Math.Max(1, player.buffTime[i] - 120);
                    break;
                }
            }

            // 原地效果：平时黑洞 → BUFF 类星体
            int areaType = buffed
                ? ModContent.ProjectileType<QuasarProjectile>()
                : ModContent.ProjectileType<BlackHoleProjectile>();
            float areaSize = buffed ? 2.5f : 1f; // 类星体更大
            int area = Projectile.NewProjectile(player.GetSource_ItemUse(Item), target.Center, Vector2.Zero,
                areaType, (int)(damageDone * 1.8f), 5f, player.whoAmI, areaSize);
            if (area >= 0 && area < Main.projectile.Length)
            {
                Main.projectile[area].Center = target.Center;
                Main.projectile[area].velocity = Vector2.Zero;
            }

            // 屏幕边缘星：平时暗色 → BUFF 类星体碎片
            int edgeType = buffed
                ? ModContent.ProjectileType<QuasarFragment>()
                : ModContent.ProjectileType<StarSwordUniverseStar>();
            float edgeSpeedMin = buffed ? 40f : 35f;
            float edgeSpeedMax = buffed ? 60f : 55f;
            for (int i = 0; i < 15; i++)
            {
                int edge = Main.rand.Next(4);
                Vector2 spawnPos = Vector2.Zero;
                float sl = Main.screenPosition.X, sr = sl + Main.screenWidth;
                float st = Main.screenPosition.Y, sb = st + Main.screenHeight;
                float m = 100f;

                switch (edge)
                {
                    case 0: spawnPos = new Vector2(sl - m, Main.rand.NextFloat(st, sb)); break;
                    case 1: spawnPos = new Vector2(sr + m, Main.rand.NextFloat(st, sb)); break;
                    case 2: spawnPos = new Vector2(Main.rand.NextFloat(sl, sr), st - m); break;
                    case 3: spawnPos = new Vector2(Main.rand.NextFloat(sl, sr), sb + m); break;
                }

                Vector2 dir = target.Center - spawnPos;
                dir.Normalize();
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), spawnPos,
                    dir * Main.rand.NextFloat(edgeSpeedMin, edgeSpeedMax),
                    edgeType, (int)(damageDone * 0.2f), 5f, player.whoAmI);
            }

            // Debuff：平时黑洞 → BUFF 类星体辐射
            int debuffType = buffed
                ? ModContent.BuffType<QuasarDebuff>()
                : ModContent.BuffType<BlackHole>();
            target.AddBuff(debuffType, 15 * 60);

            ScreenShake.Add("TrueUniverseStarSword", target.Center,
                (target.Center - player.Center).SafeNormalize(Vector2.Zero), 5f, 15f, 30);

            for (int i = 0; i < 10; i++)
                Dust.NewDust(target.position, target.width, target.height,
                    DustID.Shadowflame, 0f, 0f, 0, default, 2.5f);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<UniverseStarSword>(), 1)
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 25)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 100)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
