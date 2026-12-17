using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Players
{
    public class WeaponSizePlayer : ModPlayer
    {
        public bool enlargeWeapon;
        public override void ResetEffects() {
            enlargeWeapon = false;
        }
        public override void ModifyItemScale(Item item, ref float scale) {
          if (enlargeWeapon && item.damage > 0 && item.CountsAsClass(DamageClass.Melee)) {
              scale *= 1.3f;
            }
        }
    }
}