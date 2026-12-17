using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 星辉激光 —— 长按蓄力后持续发射激光，松手即停
    /// </summary>
    public class StarLaser : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 70;
            Item.height = 30;
            Item.scale = 1.2f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 20);

            Item.damage = 360;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 3f;
            Item.crit = 4;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 2;
            Item.useAnimation = 2;
            Item.autoReuse = true;
            Item.channel = true;
            // 关键：holdout 类武器必须关掉"原版把手持物品画在手上"这一层，
            // 否则屏幕上会多出一把按 Item.scale 画的枪（而且会被加法光束冲淡成半透明）。
            // 这个 mod 里其它 holdout 武器（BlackHoleCannon / StellarSniper / StarLance…）都设了这一行。
            Item.noUseGraphic = true;
            Item.UseSound = SoundID.Item15;
            Item.noMelee = true;
            Item.shootSpeed = 1f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Ranged.StarLaserHoldout>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 防止创建多个 Holdout 导致叠伤和粒子暴增
            return player.ownedProjectileCounts[type] <= 0;
        }
    }
}
