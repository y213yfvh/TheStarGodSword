using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 火星 —— 星辉喷火器，喷射高能火星火焰，消耗凝胶
    /// </summary>
    public class MarsFlame : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 70;
            Item.height = 30;
            Item.scale = 1.1f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 20);

            Item.damage = 100;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 1.5f;
            Item.crit = 24;
            Item.ArmorPenetration = 20;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 4;
            Item.useAnimation = 32;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item34;  // 喷火器音效
            Item.noMelee = true;
            Item.shootSpeed = 13f;
            Item.useAmmo = AmmoID.Gel;
            Item.shoot = ProjectileID.Flames;
        }

        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-10f, 2f);
        }

        public override bool CanConsumeAmmo(Item ammo, Player player)
        {
            // 90% 概率不消耗凝胶
            return Main.rand.Next(10) == 0;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 主火焰由 return true 让引擎自动发射 ProjectileID.Flames

            // 额外溅射火屑：每次 1~3 个
            int sparkCount = Main.rand.Next(1, 4);
            for (int i = 0; i < sparkCount; i++)
            {
                Vector2 sparkVel = velocity.RotatedByRandom(0.2f) * Main.rand.NextFloat(1.2f, 1.6f);
                Projectile.NewProjectile(source, position, sparkVel,
                    ModContent.ProjectileType<Projectiles.Ranged.MarsFlameSpark>(),
                    (int)(damage * 1.1f), knockback, player.whoAmI);
            }

            return true; // 让原版火焰正常发射
        }

        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            // 枪口前移，模拟喷火口
            position += velocity.SafeNormalize(Vector2.UnitX) * 40f;
        }
    }
}
