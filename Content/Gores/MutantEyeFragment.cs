using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Gores
{
    public class MutantEyeFragment : ModGore
    {
        public override void OnSpawn(Gore gore, IEntitySource source)
        {
            gore.numFrames = 1;
            gore.frame = (byte)Main.rand.Next(1);
            gore.timeLeft = 240;
        }
    }
}
