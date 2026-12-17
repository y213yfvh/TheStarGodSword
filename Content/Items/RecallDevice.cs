using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Terraria.Audio;

namespace TheStarGodSword.Content.Items
{
    public class RecallDevice : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 5);
            Item.useStyle = ItemUseStyleID.HiddenAnimation;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.autoReuse = false;
        }

        public override bool CanUseItem(Player player)
        {
            var rp = player.GetModPlayer<Players.RecallPlayer>();
            return !rp.IsRewinding
                && !player.HasBuff(ModContent.BuffType<Buffs.RecallReadyBuff>())
                && player.statMana >= 80;
        }

        public override bool? UseItem(Player player)
        {
            var rp = player.GetModPlayer<Players.RecallPlayer>();

            rp.RecordedPath.Clear();
            rp.RecordFrameCounter = 0;
            rp.RecordedPath.Add(player.Center);
            rp.RecordedHp = player.statLife;
            rp.RecordedMana = player.statMana;
            rp.RecordedVelocity = player.velocity;
            rp.RecallItemSlot = player.selectedItem;

            player.AddBuff(ModContent.BuffType<Buffs.RecallReadyBuff>(), 300);

            for (int i = 0; i < 15; i++)
            {
                Dust d = Dust.NewDustPerfect(player.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(4f, 4f), 100, default, 1.8f);
                d.noGravity = true;
            }
            SoundEngine.PlaySound(SoundID.Item4, player.Center);

            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 50)
                .AddIngredient(ModContent.ItemType<Materials.Rebirth>(), 1)
                .AddIngredient(ItemID.FallenStar, 200)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }
}
