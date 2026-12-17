using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 隐形能量发射器：以星星为弹药，发射类似 BOSS 追踪隐形弹的远程射弹。
    /// </summary>
    public class InvisibleEnergyLauncher : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 50;
            Item.height = 26;
            Item.scale = 1f;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.buyPrice(gold: 15);

            Item.damage = 65;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 6f;
            Item.crit = 14;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 25;
            Item.useAnimation = 25;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item11;
            Item.noMelee = true;
            Item.shootSpeed = 24f;

            // 以星星为弹药
            Item.useAmmo = AmmoID.FallenStar;
            Item.shoot = ModContent.ProjectileType<InvisibleEnergyShot>();
        }

        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-6f, 0f);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // 显式使用鼠标方向，避免星星弹药导致 velocity 异常而全部向右飞
            Vector2 mouse = Main.MouseWorld;
            Vector2 direction = mouse - player.Center;
            direction = direction.SafeNormalize(Vector2.Zero);

            Projectile.NewProjectile(source, position, direction * Item.shootSpeed,
                ModContent.ProjectileType<InvisibleEnergyShot>(), damage, knockback, player.whoAmI);
            return false;
        }
    }
}
