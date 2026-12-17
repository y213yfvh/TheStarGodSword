using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Ranged;

namespace TheStarGodSword.Content.Items.Weapons.Ranged
{
    /// <summary>
    /// 喷发 —— 在玩家中心炸开，由爆炸核心分三轮甩出一片火射弹。
    ///
    /// 左键一次只在玩家中心放一个爆炸核心（贴图 = 原版射弹 612）。
    /// 之后火射弹的齐射完全由 <see cref="EruptionBlast"/> 自己按帧数发射：
    /// 持续 40 帧、缓慢旋转，在第 0 / 20 / 40 帧各发一轮（每轮 3 组朝光标 + 6 发随机）。
    ///
    /// 贴图全部运行时引用原版，不往 mod 里打包任何原版素材。
    /// </summary>
    public class Eruption : ModItem
    {
        /// <summary>爆炸伤害 = 面板 × 这个倍数。</summary>
        private const float BlastDamageMultiplier = 0.5f;

        /// <summary>每发火射弹伤害 = 面板 × 这个倍数。</summary>
        private const float FlameDamageMultiplier = 1f;

        public override void SetDefaults()
        {
            Item.width = 70;
            Item.height = 30;
            Item.scale = 1.1f;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 24);

            Item.damage = 200;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = 4f;
            Item.crit = 50;

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = 36;
            Item.useAnimation = 36;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item14;   // 爆炸音
            Item.noMelee = true;

            // 26 降低 60% -> 10.4
            Item.shootSpeed = 10.4f;
            Item.shoot = ModContent.ProjectileType<EruptionBlast>();
        }

        public override Vector2? HoldoutOffset() => new Vector2(-10f, 2f);

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            // 只放爆炸核心；三轮齐射交给它自己按帧数发。
            // ai0 = 每发火射弹伤害，ai1 = 火射弹速度 —— 都跟着射弹一起同步到各客户端。
            Projectile.NewProjectile(source, player.Center, Vector2.Zero, type,
                (int)(damage * BlastDamageMultiplier), knockback, player.whoAmI,
                (int)(damage * FlameDamageMultiplier),
                Item.shootSpeed);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<MarsFlame>(), 3)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 100)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}
