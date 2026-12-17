using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Pets
{
    public class StellarCorePet : ModItem
    {
        public override void SetStaticDefaults()
        {
            // 移除 Main.RegisterItemAnimation
            // 移除 ItemID.Sets.ItemIconPulse
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item2;
            Item.noMelee = true;
            Item.shoot = ModContent.ProjectileType<Projectiles.Other.StellarCorePetProjectile>();
            Item.buffType = ModContent.BuffType<Buffs.StellarCorePetBuff>();
            Item.buffTime = 3600;
        }
    }
}