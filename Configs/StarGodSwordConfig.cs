using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace TheStarGodSword.Configs
{
    /// <summary>
    /// 服务端玩法配置：由服务器维护并同步给所有客户端。
    /// 只放会影响所有玩家一致性的数值（原版 NPC 倍率、超暴击、复活等）。
    /// </summary>
    public class StarGodSwordConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ServerSide;

        // ---------- 超暴击作用范围 ----------
        [DefaultValue(true)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.SuperCritOnModWeapons.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.SuperCritOnModWeapons.Tooltip")]
        public bool SuperCritOnModWeapons { get; set; } = true;

        [DefaultValue(true)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.SuperCritOnVanillaWeapons.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.SuperCritOnVanillaWeapons.Tooltip")]
        public bool SuperCritOnVanillaWeapons { get; set; } = true;

        [DefaultValue(false)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.SuperCritOnAllWeapons.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.SuperCritOnAllWeapons.Tooltip")]
        public bool SuperCritOnAllWeapons { get; set; } = false;

        [DefaultValue(true)]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.EnableLegendaryRevive.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.EnableLegendaryRevive.Tooltip")]
        public bool EnableLegendaryRevive { get; set; } = true;

        // ---------- 普通怪物血量 = 粗调 × 精调 ----------
        [DefaultValue(1f)]
        [Range(1f, 20f)]
        [Increment(1f)]
        [Slider]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.NormalHPCoarse.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.NormalHPCoarse.Tooltip")]
        public float NormalHPCoarse { get; set; } = 1f;

        [DefaultValue(1f)]
        [Range(1f, 10f)]
        [Increment(0.1f)]
        [Slider]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.NormalHPFine.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.NormalHPFine.Tooltip")]
        public float NormalHPFine { get; set; } = 1f;

        // ---------- Boss 血量 = 粗调 × 精调 ----------
        [DefaultValue(1f)]
        [Range(1f, 20f)]
        [Increment(1f)]
        [Slider]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.BossHPCoarse.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.BossHPCoarse.Tooltip")]
        public float BossHPCoarse { get; set; } = 1f;

        [DefaultValue(1.4f)]
        [Range(1f, 10f)]
        [Increment(0.1f)]
        [Slider]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.BossHPFine.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.BossHPFine.Tooltip")]
        public float BossHPFine { get; set; } = 1.4f;

        // ---------- 伤害（范围小，单条即可） ----------
        [DefaultValue(1f)]
        [Range(1f, 5f)]
        [Increment(0.05f)]
        [Slider]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.NormalDamageMultiplier.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.NormalDamageMultiplier.Tooltip")]
        public float NormalDamageMultiplier { get; set; } = 1f;

        [DefaultValue(1.1f)]
        [Range(1f, 5f)]
        [Increment(0.05f)]
        [Slider]
        [LabelKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.BossDamageMultiplier.Label")]
        [TooltipKey("$Mods.TheStarGodSword.Configs.StarGodSwordConfig.BossDamageMultiplier.Tooltip")]
        public float BossDamageMultiplier { get; set; } = 1.1f;
    }
}