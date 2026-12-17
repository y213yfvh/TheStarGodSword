using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameContent.ItemDropRules;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Other;
using TheStarGodSword.Content.Items.Materials;

namespace TheStarGodSword.Content.Items.TreasureBag
{
    public class MutantEyeTreasureBag : ModItem
    {
        public override void SetStaticDefaults()
        {
            ItemID.Sets.BossBag[Type] = true;
            Item.ResearchUnlockCount = 3;
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 999;
            Item.consumable = true;
            Item.rare = ItemRarityID.Cyan;
            Item.expert = true;
        }

        public override bool CanRightClick()
        {
            return true;
        }

        public override void ModifyItemLoot(ItemLoot itemLoot)
        {
            itemLoot.Add(ItemDropRule.Common(ItemID.FallenStar, 1, 50, 100));
            itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<Rebirth>(), 1));
            itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<StellarFragment>(), 1, 20, 40));
            itemLoot.Add(ItemDropRule.OneFromOptions(1,
                ModContent.ItemType<FlyingEye>(),
                ModContent.ItemType<MarsFlame>(),
                ModContent.ItemType<StellarClaw>(),
                ModContent.ItemType<StarLaser>()
            ));
        }
    }
}
