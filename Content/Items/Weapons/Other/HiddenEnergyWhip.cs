using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.DamageClasses;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Content.Items.Weapons.Other
{
    /// <summary>
    /// 隐能鞭：近战/召唤混合伤害的鞭类武器，可以同时享受近战和召唤伤害加成。
    /// </summary>
    public class HiddenEnergyWhip : ModItem
    {
        public override void SetDefaults()
        {
            // 与 ExampleMod 鞭子相同：使用原版鞭类的 DefaultToWhip 快速设置
            // 攻速约提升 40%（24 → 17），同时提高 shootSpeed 补偿范围，保证范围基本不变
            Item.DefaultToWhip(ModContent.ProjectileType<HiddenEnergyWhipProj>(), 15, 6f, 20f, 17);
            Item.rare = ItemRarityID.Pink;
            Item.ArmorPenetration = 25;
            Item.value = Item.buyPrice(gold: 15);
            Item.crit = 5;
            Item.channel = true;
            Item.autoReuse = true; // 自动挥舞

            // 覆盖 DefaultToWhip 的召唤伤害：改为近战/召唤混合伤害类
            Item.DamageType = ModContent.GetInstance<MeleeSummonHybrid>();
        }

        // 同时允许近战前缀
        public override bool MeleePrefix() => true;
    }
}
