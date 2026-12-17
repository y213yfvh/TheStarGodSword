using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 飞行眼 —— 星辉回旋镖，最多同时20个
    /// </summary>
    public class FlyingEye : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 34;
            Item.height = 34;
            Item.scale = 1.2f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 20);

            Item.damage = 520;
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 6f;
            Item.crit = 4;

            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = 9;
            Item.useAnimation = 9;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shootSpeed = 18f;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.FlyingEyeProjectile>();
        }

        public override bool CanUseItem(Player player)
        {
            return player.ownedProjectileCounts[Item.shoot] < 20;
        }
    }
}
