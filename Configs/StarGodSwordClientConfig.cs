using System.ComponentModel;
using Microsoft.Xna.Framework.Input;
using Terraria.ModLoader.Config;

namespace TheStarGodSword.Configs
{
    /// <summary>
    /// 客户端配置：只放个人偏好（自动瞄准键位/预判、伤害数字显示），
    /// 不参与服务端玩法数值同步。
    /// </summary>
    public class StarGodSwordClientConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;

        [DefaultValue(Keys.Z)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.AutoAimKey.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.AutoAimKey.Tooltip")]
        public Keys AutoAimKey { get; set; } = Keys.Z;

        [DefaultValue(0f)]
        [Range(0f, 20f)]
        [Increment(0.5f)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.AutoAimLeadBase.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.AutoAimLeadBase.Tooltip")]
        public float AutoAimLeadBase { get; set; } = 0f;

        [DefaultValue(0.01f)]
        [Range(0f, 0.05f)]
        [Increment(0.001f)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.AutoAimLeadPerDistance.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.AutoAimLeadPerDistance.Tooltip")]
        public float AutoAimLeadPerDistance { get; set; } = 0.01f;

        // ---------- 伤害数字合并/限制 ----------
        [DefaultValue(true)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.EnableDamageTextMerge.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.EnableDamageTextMerge.Tooltip")]
        public bool EnableDamageTextMerge { get; set; } = true;

        [DefaultValue(60)]
        [Range(1, 100)]
        [Increment(1)]
        [Slider]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.MaxDamageText.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordClientConfig.MaxDamageText.Tooltip")]
        public int MaxDamageText { get; set; } = 60;
    }
}
