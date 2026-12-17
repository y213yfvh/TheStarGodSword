using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.DamageClasses
{
    /// <summary>
    /// 近战/召唤混合伤害类：同时享受近战和召唤的伤害加成、暴击、前缀与效果继承。
    /// </summary>
    public class MeleeSummonHybrid : DamageClass
    {
        public override bool UseStandardCritCalcs => true;

        public override LocalizedText DisplayName => this.GetLocalization("DisplayName");

        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            if (damageClass == DamageClass.Generic ||
                damageClass == DamageClass.Melee ||
                damageClass == DamageClass.Summon ||
                damageClass == DamageClass.SummonMeleeSpeed)
                return StatInheritanceData.Full;
            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(DamageClass damageClass)
        {
            return damageClass == DamageClass.Generic ||
                damageClass == DamageClass.Melee ||
                damageClass == DamageClass.Summon ||
                damageClass == DamageClass.SummonMeleeSpeed;
        }

        public override bool GetPrefixInheritance(DamageClass damageClass)
        {
            return damageClass == DamageClass.Melee ||
                damageClass == DamageClass.Summon ||
                damageClass == DamageClass.SummonMeleeSpeed;
        }
    }
}
