using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Content.Items.Placeable;
using TheStarGodSword.Content.Projectiles.Melee;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 星短剑 —— 攻击方式和原版短剑一致（Rapier 突刺 + 射弹判定），
    /// 命中敌人时向外甩出一片散射的星星射弹。
    ///
    /// 本体不挥砍也不吃图标：真正打人的是 <see cref="StarShortswordProjectile"/>，
    /// 所以 <c>noMelee</c> / <c>noUseGraphic</c> 都为真，同时要显式
    /// <see cref="MeleePrefix"/> 才能吃到近战词缀。
    /// </summary>
    public class StarShortsword : ModItem
    {
        /// <summary>一次命中甩出的星星数量。</summary>
        public const int StarCount = 6;

        /// <summary>原版「超级星星炮」的星星射弹（728）。729 是它命中时溅出的那道剑气。</summary>
        public const int StarProjectileId = 728;

        /// <summary>散射扇形总角度（度）。180 = 前半球，360 = 一圈。</summary>
        public const float StarScatterDegrees = 120f;

        /// <summary>每颗星星的伤害 = 面板 × 这个倍数。</summary>
        public const float StarDamageMultiplier = 1f;

        /// <summary>星星初速度的随机范围。</summary>
        public const float StarSpeedMin = 6f;
        public const float StarSpeedMax = 14f;

        /// <summary>星星的存活帧数。原版是 60 秒，这里压到 3 秒，免得高速挥砍时堆满屏幕。</summary>
        public const int StarLifetime = 180;

        /// <summary>星星的击退。多发同时命中会叠加，所以留 0 免得把敌人打飞。</summary>
        public const float StarKnockback = 0f;

        public override void SetDefaults()
        {
            Item.width = 48;
            Item.height = 48;
            Item.scale = 3f;   // 武器整体放大三倍（真正在战斗里显示的是射弹的 scale）

            Item.damage = 180;
            Item.DamageType = DamageClass.MeleeNoSpeed;
            Item.knockBack = 10f;
            Item.crit = 4;

            Item.useStyle = ItemUseStyleID.Rapier;   // 短剑的突刺手臂动作
            Item.useTime = 12;
            Item.useAnimation = 12;
            Item.autoReuse = false;

            Item.UseSound = SoundID.Item1;
            Item.noUseGraphic = true;   // 剑由射弹绘制
            Item.noMelee = true;        // 伤害也由射弹结算

            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 20);

            Item.shoot = ModContent.ProjectileType<StarShortswordProjectile>();
            Item.shootSpeed = 4f;       // 会当作射弹速度用，直接决定突刺距离
        }

        // 因为 noUseGraphic，引擎默认不把它当近战武器，不写这一行就没有近战词缀。
        public override bool MeleePrefix() => true;

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<FallenStarBar>(), 20)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 100)
                .AddIngredient(ItemID.LunarBar, 50)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
