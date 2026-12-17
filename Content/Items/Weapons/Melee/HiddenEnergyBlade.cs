using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 隐藏能量刃 —— 隐匿之刃的升级版。
    ///
    /// 左键：换成 Arkhalis（泰拉魔刃）式的攻击。不挥出实体剑身，
    ///       而是在光标方向连续甩出能量斩击射弹，斩击在原地旋转扫过一小片区域。
    /// 右键：与隐匿之刃完全一致 —— 向光标冲刺 + 短暂无敌，无敌期间再按右键回原位。
    ///
    /// 面板数值（伤害 / 击退 / 暴击 / 攻速 / 稀有度 / 售价）与隐匿之刃保持完全一致。
    /// </summary>
    public class HiddenEnergyBlade : ModItem
    {
        /// <summary>
        /// 左键攻击时是否隐藏手中的剑身。
        /// 原版 Arkhalis 是隐藏的（只看到斩击），想看到剑身在挥就看改成 false。
        /// </summary>
        private const bool HideBladeOnSwing = true;

        /// <summary>
        /// 右键冲刺/回程斩的额外伤害倍数。
        /// 隐匿之刃的右键本来就是「面板 × 3」，隐藏能量刃在这之上**再翻 3 倍**，
        /// 所以实际是 面板 × 3 × 3 = ×9（60 面板 → 540）。
        /// </summary>
        public const float DashExtraDamageMultiplier = 3f;

        public override void SetDefaults()
        {
            Item.width = 52;
            Item.height = 52;
            Item.scale = 2.5f;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 5);

            // ---- 以下数值与 HiddenBlade 逐项一致 ----
            Item.damage = 60;
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 7f;
            Item.crit = 10;
            Item.useTime = 20;
            Item.useAnimation = 20;

            Item.ArmorPenetration = 40;

            Item.useStyle = ItemUseStyleID.Swing;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;

            // 伤害全部来自射弹，挥砍本身不结算命中
            Item.noMelee = true;

            Item.shoot = ModContent.ProjectileType<HiddenEnergyBladeSlash>();
            Item.shootSpeed = 15f;
            Item.noUseGraphic = HideBladeOnSwing;
        }

        public override void HoldItem(Player player)
        {
            // 挥砍时剑身发光
            if (player.itemAnimation > 0)
                Lighting.AddLight(player.Center, 1f, 0.8f, 0.3f);
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            // 右键：与隐匿之刃共用同一套冲刺状态机（HiddenBladePlayer）
            if (player.altFunctionUse == 2)
            {
                var sp = player.GetModPlayer<HiddenBladePlayer>();

                Item.shoot = ProjectileID.None;
                Item.noUseGraphic = true;

                // 无敌期间可以回原位；否则必须冲刺可用
                if (sp.CanReturn)
                    return true;

                return sp.CanDash;
            }

            // 左键：甩出能量斩击
            Item.shoot = ModContent.ProjectileType<HiddenEnergyBladeSlash>();
            Item.noUseGraphic = HideBladeOnSwing;
            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                var sp = player.GetModPlayer<HiddenBladePlayer>();

                // 优先回原位，其次冲刺
                if (sp.CanReturn)
                    sp.ReturnDash();
                else
                    sp.StartDash(DashExtraDamageMultiplier);
            }

            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)
                return false;

            // 斩击不飞出去，而是挂在玩家身上朝光标方向扫 —— 所以要自己决定生成位置，
            // 并把瞄准角度塞进 ai0 传给射弹。
            float aim = (Main.MouseWorld - player.Center).ToRotation();
            Vector2 spawn = player.Center + aim.ToRotationVector2() * HiddenEnergyBladeSlash.ForwardOffset;

            Projectile.NewProjectile(source, spawn, Vector2.Zero, type, (int)(damage * 0.9f), knockback,
                player.whoAmI, aim);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<HiddenBlade>(), 1)
                .AddIngredient(ItemID.FragmentSolar, 20)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
