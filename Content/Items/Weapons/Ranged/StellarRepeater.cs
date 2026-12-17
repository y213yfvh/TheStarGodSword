using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Common.GlobalProjectiles;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 星辉连弩 —— 三波并排三连射，首发中间为高伤星光矢（共 9 发）
    /// </summary>
    public class StellarRepeater : ModItem
    {
        private const float Spread = 0.05f; // 并排散射弧度

        public override void SetDefaults()
        {
            Item.damage = 80;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 54;
            Item.height = 24;
            Item.useTime = 10;       // 波次间隔
            Item.useAnimation = 30;  // 3 波一轮
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 3f;
            Item.value = Item.sellPrice(gold: 20);
            Item.crit = 4;
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item5;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<StellarRepeaterBolt>();
            Item.shootSpeed = 80f;
            Item.useAmmo = AmmoID.Arrow;
            Item.noMelee = true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Vector2 dir = (Main.MouseWorld - player.Center).SafeNormalize(Vector2.UnitY);
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            int boltType = ModContent.ProjectileType<StellarRepeaterBolt>();

            // 第几波：0=首发, 1=第二波, 2=第三波
            int waveIndex = (player.itemAnimationMax - player.itemAnimation) / Item.useTime;

            for (int i = -1; i <= 1; i++)
            {
                Vector2 pos = position + perp * (i * 8f);
                Vector2 vel = dir * Item.shootSpeed;

                // 首发中间：高伤星光矢（4x 伤害）
                bool isFirstCenter = (waveIndex == 0 && i == 0);
                int projType = isFirstCenter ? boltType : type;
                int projDamage = isFirstCenter ? damage * 8 : damage;

                int idx = Projectile.NewProjectile(source, pos, vel, projType, projDamage, knockback, player.whoAmI);

                // 普通箭矢：无重力 + 高速（PreAI/AI 保存恢复机制已修复重力问题）
                if (!isFirstCenter && idx >= 0 && idx < Main.projectile.Length)
                {
                    Main.projectile[idx].extraUpdates = 5;
                    StellarBowGlobalProjectile.NoGravityArrows.Add(idx);
                }
            }

            return false;
        }

        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-4f, 2f);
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
