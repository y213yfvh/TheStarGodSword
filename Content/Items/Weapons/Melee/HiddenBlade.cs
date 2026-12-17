using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
    /// <summary>
    /// 隐匿之刃：
    /// 左键近战挥砍。
    /// 右键向光标方向冲刺，获得短暂无敌；无敌期间再按右键可回到原位（无冷却）。
    /// </summary>
    public class HiddenBlade : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 52;
            Item.height = 52;
            Item.scale = 2.5f;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 5);

            Item.damage = 60;
            Item.DamageType = DamageClass.Melee;
            Item.knockBack = 7f;
            Item.crit = 10;

            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = 14;
            Item.useAnimation = 14;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.noMelee = false;

            // 默认不射出射弹，右键用 AltFunctionUse 处理
            Item.shoot = ProjectileID.None;
        }

        public override void HoldItem(Player player)
        {
            // 挥砍/冲刺时剑身发光
            if (player.itemAnimation > 0)
                Lighting.AddLight(player.Center, 1f, 0.8f, 0.3f);
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            var sp = player.GetModPlayer<HiddenBladePlayer>();

            if (player.altFunctionUse == 2)
            {
                // 无敌期间可以回原位；否则必须冲刺可用
                if (sp.CanReturn)
                {
                    Item.noUseGraphic = true;
                    return true;
                }

                if (!sp.CanDash)
                    return false;

                Item.noUseGraphic = true;
                return true;
            }

            Item.noUseGraphic = false;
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
                    sp.StartDash();
            }

            return true;
        }
    }
}
