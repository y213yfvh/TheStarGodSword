using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Pets;

namespace TheStarGodSword.Content.Buffs
{
    public class StellarCorePetBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.lightPet[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            bool petProjectileNotSpawned = player.ownedProjectileCounts[ModContent.ProjectileType<Projectiles.Other.StellarCorePetProjectile>()] <= 0;
            if (petProjectileNotSpawned && player.whoAmI == Main.myPlayer)
            {
                Projectile.NewProjectile(player.GetSource_Buff(buffIndex), player.Center.X, player.Center.Y, 0f, 0f, ModContent.ProjectileType<Projectiles.Other.StellarCorePetProjectile>(), 0, 0f, player.whoAmI);
            }
        }
    }
}