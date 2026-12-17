using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameContent.ItemDropRules;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Other;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Content.Items.Mask;

namespace TheStarGodSword.Content.Items.TreasureBag
{
    public class StellarTreasureBag : ModItem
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
            // 必定掉落：坠落之星 50-100
            itemLoot.Add(ItemDropRule.Common(ItemID.FallenStar, 1, 50, 100));
            // 必定掉落：星辉碎片（20-40个）
            itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<StellarFragment>(), 1, 20, 40));
            // 面具 1/7（专家模式从宝藏袋掉落）
            itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<StellarMask>(), 7));

            // ★ 四把武器中随机掉落一把（概率均等）
            itemLoot.Add(ItemDropRule.OneFromOptions(1,
                ModContent.ItemType<StellarBurst>(),
                ModContent.ItemType<StellarDagger>(),
                ModContent.ItemType<StellarBow>(),
                ModContent.ItemType<StellarCannon>()
            ));

            // ★ 额外概率：10% 掉落第二把武器（可选）
            // 如果想增加爆率，可以取消注释下面这行
            // itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<StellarBurst>(), 10));
        }
    }
}