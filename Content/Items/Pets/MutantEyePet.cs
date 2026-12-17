using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Pets
{
    public class MutantEyePet : ModItem
    {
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
            Item.shoot = ModContent.ProjectileType<Projectiles.Other.MutantEyePetProjectile>();
            Item.buffType = ModContent.BuffType<Buffs.MutantEyePetBuff>();
            Item.buffTime = 3600;
        }
    }
}
