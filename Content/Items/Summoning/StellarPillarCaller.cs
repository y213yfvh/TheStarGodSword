using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Summoning
{
    /// <summary>
    /// 星辉柱召唤物（星辉钩爪）—— 在星星重构器处合成。
    /// 本质是召唤物（不是钩爪装备，不能装备到钩爪栏、不牵引玩家），
    /// 表现上像钩爪：使用后射出钩爪射弹，以 200 的速度升到地图顶端抓住星辉柱，
    /// 再把柱子一路拉到玩家处落地开战。详见 StellarPillarHook。
    /// </summary>
    public class StellarPillarCaller : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 20;
            Item.consumable = false;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.Shoot;   // 像发射钩爪一样使用
            Item.noMelee = true;
            Item.shoot = ModContent.ProjectileType<StellarPillarHook>();
            Item.shootSpeed = 200f;                 // 钩爪射出速度
            Item.UseSound = SoundID.Item1;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 25);
        }

        public override bool CanUseItem(Player player)
        {
            if (NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarPillar>()))
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarAlreadyExists"), Colors.RarityRed);
                return false;
            }
            // 已有一枚钩爪在飞时不重复发射
            if (player.ownedProjectileCounts[ModContent.ProjectileType<StellarPillarHook>()] > 0)
                return false;
            return true;
        }

        public override bool? UseItem(Player player)
        {
            SoundEngine.PlaySound(SoundID.Item1, player.Center);
            if (Main.netMode != NetmodeID.Server)
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarSummoned"), 255, 215, 0);
            return true;
        }

        public override void AddRecipes()
        {
            // 星星重构器：40 星辉碎片 + 396 坠落之星
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 40)
                .AddIngredient(ItemID.FallenStar, 396)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}
