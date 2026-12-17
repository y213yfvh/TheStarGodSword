using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;
using TheStarGodSword.Content.NPCs;

namespace TheStarGodSword.Content.Scenes
{
    /// <summary>
    /// 异变魔眼 BOSS 战期间的环境滤镜，黄色调仿月亮领主风格
    /// </summary>
    public class MutantEyeSceneEffect : ModSceneEffect
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BossHigh;

        public override bool IsSceneEffectActive(Player player)
        {
            return NPC.AnyNPCs(ModContent.NPCType<MutantEye>());
        }

        public override void SpecialVisuals(Player player, bool isActive)
        {
            if (isActive)
            {
                float dayMult = Main.dayTime ? 0.6f : 1f;
                float opacity = (MutantEye.AnyInPhase2 ? 0.75f : 0.5f) * dayMult;
                Filters.Scene["TheStarGodSword:MutantEyeFilter"].GetShader()
                    .UseOpacity(opacity);
                Filters.Scene.Activate("TheStarGodSword:MutantEyeFilter", player.Center);
            }
            else
            {
                Filters.Scene["TheStarGodSword:MutantEyeFilter"].Deactivate();
            }
        }
    }
}
