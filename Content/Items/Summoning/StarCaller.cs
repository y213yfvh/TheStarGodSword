using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Content.Items.Summoning
{
    public class StarCaller : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 20;
            Item.consumable = false;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override bool CanUseItem(Player player)
        {
            bool godsUnlocked = BossTrackingSystem.downedStellarCore
                && BossTrackingSystem.downedStarRusher
                && BossTrackingSystem.downedStellarBeing;

            // 夜晚正常使用；白天仅在两 BOSS 均被击败后可用（不提示）
            if (Main.dayTime && !godsUnlocked)
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StarCallerNightOnly"), Colors.RarityRed);
                return false;
            }

            // 检查 BOSS 是否已存在
            if (NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarWormPhase1>()) ||
                NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarCore>()) ||
                NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarWormGodHead>()))
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StarCallerAlreadyExists"), Colors.RarityRed);
                return false;
            }
            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return true;

            // 白天 → 神级 BOSS（出生点生成）；夜晚 → 普通 BOSS（玩家位置）
            if (Main.dayTime)
            {
                int spawnX = (int)player.Center.X;
                int spawnY = (int)player.Center.Y - 2000;
                NPC.NewNPC(Item.GetSource_FromThis(), spawnX, spawnY,
                    ModContent.NPCType<NPCs.StellarWormGodHead>());
            }
            else
            {
                NPC.SpawnOnPlayer(player.whoAmI, ModContent.NPCType<NPCs.StellarWormPhase1>());
            }

            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, player.Center);
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 30)
                .AddIngredient(ItemID.FallenStar, 150)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}