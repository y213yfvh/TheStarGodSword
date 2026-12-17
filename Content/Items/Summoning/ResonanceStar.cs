using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Summoning
{
    /// <summary>
    /// 共鸣星星 —— 召唤隐藏能量。
    /// 只能在地下/洞穴深度使用，BOSS 在玩家左或右 3000 像素处生成。
    /// </summary>
    public class ResonanceStar : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 1;
            Item.consumable = false;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.buyPrice(gold: 5);
        }

        public override bool CanUseItem(Player player)
        {
            // 只能在地下或洞穴深度召唤
            if (!player.ZoneDirtLayerHeight && !player.ZoneRockLayerHeight)
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.HiddenEnergyUndergroundOnly"), Colors.RarityRed);
                return false;
            }

            // 不能重复召唤
            if (NPC.AnyNPCs(ModContent.NPCType<NPCs.HiddenEnergy>()))
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.HiddenEnergyAlreadyExists"), Colors.RarityRed);
                return false;
            }

            return true;
        }

        public override bool? UseItem(Player player)
        {
            // BOSS 生成在玩家左或右 3000 像素处
            float side = Main.rand.NextBool() ? 1f : -1f;
            Vector2 spawnPos = player.Center + new Vector2(side * 3000f, 0f);

            int idx = NPC.NewNPC(Item.GetSource_FromThis(), (int)spawnPos.X, (int)spawnPos.Y,
                ModContent.NPCType<NPCs.HiddenEnergy>());

            // 生成在远处时必须手动锁定玩家目标，否则 AI 可能立刻判定脱战
            if (idx >= 0 && idx < Main.maxNPCs)
            {
                Main.npc[idx].target = player.whoAmI;
                Main.npc[idx].netUpdate = true;
            }

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, player.Center);
            return true;
        }

        public override void AddRecipes()
        {
            // 秘银砧与山铜砧在代码中是同一个物块 ID（MythrilAnvil）
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 396)
                .AddIngredient(ItemID.HallowedBar, 5)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
}
