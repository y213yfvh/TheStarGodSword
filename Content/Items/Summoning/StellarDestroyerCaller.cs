using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Summoning
{
    /// <summary>
    /// 星星诱饵 —— 召唤星辉探查者（原星辉“毁灭者”）。
    ///
    /// 配方：1 个「柱」+ 100 个星辉碎片。
    ///
    /// TODO(正式版)：
    ///   1. 删掉下面的 Texture 覆写，把正式贴图放到 Content/Items/Summoning/StellarDestroyerCaller.png；
    ///   2. 需要的话补上使用条件（例如击败某个 BOSS 之后才能使用）。
    /// </summary>
    public class StellarDestroyerCaller : ModItem
    {
        // 暂时复用星星召唤物的贴图
        public override string Texture => "TheStarGodSword/Content/Items/Summoning/StarCaller";

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 1;
            Item.consumable = false;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override bool CanUseItem(Player player)
        {
            if (NPC.AnyNPCs(ModContent.NPCType<NPCs.StellarDestroyerHead>()))
            {
                Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarDestroyerAlreadyExists"), Colors.RarityRed);
                return false;
            }

            return true;
        }

        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return true;

            int index = NPC.NewNPC(Item.GetSource_FromThis(),
                (int)player.Center.X, (int)player.Center.Y - 400,
                ModContent.NPCType<NPCs.StellarDestroyerHead>());

            // 生成位置在玩家上方，必须手动锁定目标，否则 AI 可能立刻判定脱战
            if (index >= 0 && index < Main.maxNPCs)
            {
                Main.npc[index].target = player.whoAmI;
                Main.npc[index].netUpdate = true;
            }

            SoundEngine.PlaySound(SoundID.Roar, player.Center);
            return true;
        }

        public override void AddRecipes()
        {
            // 1 个「柱」+ 100 个星辉碎片
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.Pillar>(), 1)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 100)
                .Register();
        }
    }
}