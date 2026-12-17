using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using TheStarGodSword.Content.NPCs;
using Terraria.ID;

namespace TheStarGodSword.Content.Biomes
{
    /// <summary>
    /// 星辉柱区域场景效果 —— 改变背景音乐和光照颜色为金黄色调。
    /// </summary>
#if false // TODO: 星辉柱重做，暂时禁用
    public class StellarPillarSceneEffect : ModSceneEffect
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BossHigh;
        public override int Music => MusicID.TheTowers;

        public override bool IsSceneEffectActive(Player player)
        {
            if (!StellarPillarSystem.PillarAlive || StellarPillarSystem.PillarDefeated)
                return false;

            float dist = Vector2.Distance(player.Center, StellarPillarSystem.PillarZoneCenter);
            return dist < 3000f;
        }
    }
#endif
}
