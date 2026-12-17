using Microsoft.Xna.Framework;
using TheStarGodSword.Helpers;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Graphics.CameraModifiers;
using Terraria.DataStructures;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    public class TrueOriginalStarSword : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 150;
            Item.DamageType = DamageClass.Melee;
            Item.width = 120;
            Item.height = 120;
            Item.crit = 30;
            Item.knockBack = 20;
            Item.value = Item.sellPrice(gold: 15);
            Item.rare = ItemRarityID.LightPurple;
            Item.UseSound = SoundID.Item71;

            // 速度提升：30帧 ≈ 0.5秒（比之前60帧快一倍）
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.autoReuse = false;

            Item.noMelee = true;
            Item.shoot = ModContent.ProjectileType<Projectiles.Melee.StarSwordSwingEnergy>();
            Item.shootSpeed = 0f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			// 注意这三个参数的顺序和含义
			float direction = player.direction; // 1 为右，-1 为左
			float maxTime = player.itemAnimationMax;               // 跟随武器攻速
			float scale = player.GetAdjustedItemScale(Item);                // 跟随武器大小（含词条/加成）

			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, direction, maxTime, scale);
			return false;
		}

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(ModContent.BuffType<Buffs.StarDefenseDebuff>(), 5 * 60);

            ScreenShake.Add("TrueOriginalStarSword", target.Center,
                (target.Center - player.Center).SafeNormalize(Vector2.Zero), 2.5f, 12f, 25);

            for (int i = 0; i < 30; i++)
                Dust.NewDust(target.position, target.width, target.height, DustID.Terra, 0f, 0f, 0, default, 2.5f);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<OriginalStarSword>(), 1)
                .AddIngredient(ItemID.TrueExcalibur, 1)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}