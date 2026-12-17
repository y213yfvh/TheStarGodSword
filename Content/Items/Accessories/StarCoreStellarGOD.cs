using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Helpers;

namespace TheStarGodSword.Content.Items.Accessories
{
    public class StarCoreStellarGOD : ModItem, IStarCore
    {
        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            if (equippedItem.ModItem is IStarCore && equippedItem.type != Item.type)
                return false;
            return true;
        }

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.value = Item.sellPrice(gold: 36);
            Item.rare = ItemRarityID.Purple;
            Item.accessory = true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // ---------- 上帝模式基础加成 ----------
            player.moveSpeed += 0.2f;
            player.statDefense += 38;
            player.GetDamage(DamageClass.Generic) += 0.1f;
            player.GetCritChance(DamageClass.Generic) += 15;
            player.lifeRegen += 20;
            player.statLifeMax2 += 700;
            player.endurance = 1f - (1f - player.endurance) * (1f - 0.7f);

            // ---------- 泰拉靴功能 ----------
            player.moveSpeed += 0.1f;
            player.accRunSpeed = System.Math.Max(player.accRunSpeed, 10f);
            player.rocketBoots = System.Math.Max(player.rocketBoots, 3);
            player.noFallDmg = true;
            player.waterWalk = true;
            player.fireWalk = true;
            player.lavaImmune = true;
            player.iceSkate = true;
            player.accFlipper = true;

            // --- 2. 集成神话护身符的效果 ---
            player.lifeRegen += 3;
            player.pStone = true;

            // --- 3. 集成十字项链的效果 ---
            player.longInvince = true;

            // --- 4. 集成毒刺项链的效果 ---
            player.GetArmorPenetration(DamageClass.Generic) += 10f;
            player.honeyCombItem = Item;

            // --- 5. 集成冰冻护盾的效果 ---
            player.statDefense += 6;
            player.noKnockback = true;
            player.hasPaladinShield = true;
            if (player.statLife < player.statLifeMax2 * 0.5f)
                player.AddBuff(BuffID.IceBarrier, 2);

            // ---------- 武器专属联动 ----------
            WeaponEffectRegistry.ApplyWeaponEffects(player, player.HeldItem);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarCoreStellar>(), 4)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 400)
                .AddIngredient(ItemID.FallenStar, 2000)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}