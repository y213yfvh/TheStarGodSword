using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Other;
using TheStarGodSword.Players; // 引用 WeaponSizePlayer

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 武器效果注册表：把"手持某武器时的属性加成"声明为数据表。
    /// 表在首次访问时构建一次（每个 ModContent.ItemType 只算一次），
    /// 之后每帧只需一次字典查找，避免原来的长 if/else 链逐分支查询。
    /// </summary>
    public static class WeaponEffectRegistry
    {
        /// <summary>每种武器对应的属性加成（0 表示无该项加成，不写入）</summary>
        private struct WeaponStats
        {
            public float AttackSpeed;   // DamageClass.Generic 攻速加成
            public float MeleeDamage;   // DamageClass.Melee 伤害加成
            public float RangedDamage;  // DamageClass.Ranged 伤害加成
            public float GenericDamage; // DamageClass.Generic 伤害加成
            public int GenericCrit;     // DamageClass.Generic 暴击点数
            public int MeleeCrit;       // DamageClass.Melee 暴击点数
            public bool Enlarge;        // 是否放大武器（WeaponSizePlayer）
        }

        // 类型初始化时构建一次；本类首次被访问发生在游戏运行时的 UpdateAccessory 中，调用 ItemType 安全。
        private static readonly Dictionary<int, WeaponStats> Table = BuildTable();

        public static void ApplyWeaponEffects(Player player, Item heldItem)
        {
            if (!Table.TryGetValue(heldItem.type, out WeaponStats s))
                return;

            if (s.AttackSpeed != 0f)
                player.GetAttackSpeed(DamageClass.Generic) += s.AttackSpeed;
            if (s.MeleeDamage != 0f)
                player.GetDamage(DamageClass.Melee) += s.MeleeDamage;
            if (s.RangedDamage != 0f)
                player.GetDamage(DamageClass.Ranged) += s.RangedDamage;
            if (s.GenericDamage != 0f)
                player.GetDamage(DamageClass.Generic) += s.GenericDamage;
            if (s.GenericCrit != 0)
                player.GetCritChance(DamageClass.Generic) += s.GenericCrit;
            if (s.MeleeCrit != 0)
                player.GetCritChance(DamageClass.Melee) += s.MeleeCrit;
            if (s.Enlarge)
                player.GetModPlayer<WeaponSizePlayer>().enlargeWeapon = true;
        }

        private static Dictionary<int, WeaponStats> BuildTable()
        {
            var table = new Dictionary<int, WeaponStats>();

            // ---------- 近战剑类 ----------
            Add<BeginStarSword>(table, attackSpeed: 0.3f, meleeDamage: 0.2f);
            Add<OldStarSword>(table, attackSpeed: 0.3f, meleeDamage: 0.2f);
            Add<FireStarSword>(table, attackSpeed: 0.1f, meleeDamage: 0.1f, enlarge: true);
            Add<OriginalStarSword>(table, attackSpeed: 0.2f, enlarge: true);
            Add<StandardStarSword>(table, attackSpeed: 0.3f, meleeDamage: 0.2f, enlarge: true);
            Add<TrueOriginalStarSword>(table, attackSpeed: 0.4f, enlarge: true);
            Add<BrightStarSword>(table, attackSpeed: 0.2f, enlarge: true);
            Add<FusionStarSword>(table, meleeDamage: 0.3f, enlarge: true);
            Add<UniverseStarSword>(table, meleeDamage: 0.1f, enlarge: true);
            Add<StellarBurst>(table, meleeDamage: 0.1f, enlarge: true);
            Add<StellarDagger>(table, attackSpeed: 0.2f);
            Add(table, ItemID.Starfury, attackSpeed: 0.1f, meleeDamage: 0.2f);
            Add(table, ItemID.StarWrath, attackSpeed: 0.2f, meleeDamage: 0.3f);
            Add<TrueUniverseStarSword>(table, meleeDamage: 0.1f, enlarge: true);
            Add<StellarParry>(table, meleeDamage: 0.1f, enlarge: true);
            Add<StarLance>(table, meleeDamage: 0.3f);
            Add<StarLanceThrow>(table, meleeDamage: 0.3f);
            Add<StellarJavelin>(table, meleeDamage: 0.2f, meleeCrit: 20);
            Add<XxXJavelin>(table, meleeDamage: 0.4f);
            Add<FlyingEye>(table, meleeCrit: 30);
            Add<StellarClaw>(table, meleeDamage: 0.15f, meleeCrit: 20);
            Add<HiddenBlade>(table, meleeDamage: 0.05f, meleeCrit: 10, enlarge: true);
            Add<HiddenEnergyBlade>(table, meleeDamage: 0.05f, meleeCrit: 10, enlarge: true);
            Add<HiddenEnergyWhip>(table, genericDamage: 0.25f);
            Add<StellarBurstParry>(table, meleeDamage: 0.15f, attackSpeed: 0.1f, enlarge: true);

            // ---------- 枪械类 ----------
            Add<BeginStarGun>(table, rangedDamage: 0.6f);
            Add<StarMiniGun>(table, genericCrit: 5);
            Add<StarMiniGun2>(table, genericCrit: 10);
            Add<StarMiniGunEnd>(table, genericCrit: 45);
            Add<StarMiniGunEndless>(table, genericCrit: 55);
            Add<StarMiniGunTranscend>(table, genericCrit: 15);
            Add<StarHandgun>(table, rangedDamage: 0.6f);
            Add<StarMiniGun3>(table, genericCrit: 5);
            Add<StarMiniGun4>(table, genericCrit: 25);
            Add<StarHandgun2>(table, rangedDamage: 0.6f);
            Add<StarMiniGun5>(table, genericCrit: 25);
            Add<StarMiniGun5Furious>(table, genericCrit: 25);
            Add<StellarBow>(table, genericCrit: 25);
            Add<StellarCannon>(table, genericDamage: 0.25f);
            Add(table, ItemID.StarCannon, genericCrit: 25);
            Add(table, ItemID.SuperStarCannon, genericCrit: 25);
            Add<StarHandgun15>(table, rangedDamage: 0.6f);
            Add<StarHandgun3>(table, rangedDamage: 0.3f);
            Add<StarHandgun4>(table, rangedDamage: 0.6f);
            Add<SupernovaCannon>(table, genericCrit: 35);
            Add<StarMiniGunOmega>(table, genericCrit: 60);
            Add<StellarRepeater>(table, genericCrit: 30);
            Add<StellarSniper>(table, genericCrit: 30);
            Add<MarsFlame>(table, genericCrit: 10, genericDamage: 0.2f);
            Add<StarLaser>(table, genericDamage: 0.3f);
            Add<InvisibleEnergyLauncher>(table, rangedDamage: 0.3f, attackSpeed: 0.3f);
            Add<BulletRain>(table, rangedDamage: 0.1f, attackSpeed: 0.34f);

            return table;
        }

        /// <summary>登记 ModItem 类型对应的加成（ItemType 只在建表时计算一次）</summary>
        private static void Add<T>(Dictionary<int, WeaponStats> table,
            float attackSpeed = 0f, float meleeDamage = 0f, float rangedDamage = 0f,
            float genericDamage = 0f, int genericCrit = 0, int meleeCrit = 0, bool enlarge = false)
            where T : ModItem
            => Add(table, ModContent.ItemType<T>(), attackSpeed, meleeDamage, rangedDamage,
                genericDamage, genericCrit, meleeCrit, enlarge);

        /// <summary>按物品 ID 登记加成（用于原版物品如 Starfury）</summary>
        private static void Add(Dictionary<int, WeaponStats> table, int itemType,
            float attackSpeed = 0f, float meleeDamage = 0f, float rangedDamage = 0f,
            float genericDamage = 0f, int genericCrit = 0, int meleeCrit = 0, bool enlarge = false)
            => table[itemType] = new WeaponStats
            {
                AttackSpeed = attackSpeed,
                MeleeDamage = meleeDamage,
                RangedDamage = rangedDamage,
                GenericDamage = genericDamage,
                GenericCrit = genericCrit,
                MeleeCrit = meleeCrit,
                Enlarge = enlarge
            };
    }
}
