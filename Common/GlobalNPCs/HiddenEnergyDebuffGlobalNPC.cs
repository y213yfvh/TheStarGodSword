using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Buffs;
using TheStarGodSword.Content.DamageClasses;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Common.GlobalNPCs{
    /// <summary>
    /// 处理隐能侵蚀 DeBuff：近战/召唤伤害 +20%，并且被近战/召唤命中时生成次生隐能碎片。
    /// </summary>
    public class HiddenEnergyDebuffGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        private int _markSpawnCooldown;

        public override bool PreAI(NPC npc)
        {
            if (_markSpawnCooldown > 0)
                _markSpawnCooldown--;
            return true;
        }

        private static bool IsMeleeSummon(DamageClass damageType)
        {
            if (damageType == DamageClass.Melee) return true;
            if (damageType == DamageClass.Summon) return true;
            if (damageType == DamageClass.SummonMeleeSpeed) return true;
            if (damageType.CountsAsClass<MeleeSummonHybrid>()) return true;
            return false;
        }

        public override void ModifyHitByItem(NPC npc, Player player, Item item, ref NPC.HitModifiers modifiers)
        {
            if (!npc.HasBuff(ModContent.BuffType<HiddenEnergyMarkDebuff>()))
                return;
            if (!IsMeleeSummon(item.DamageType))
                return;

            // 近战/召唤伤害 +20%
            modifiers.FinalDamage *= 1.2f;
        }

        public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers)
        {
            // 被次生隐能碎片命中不触发 DeBuff 增伤，避免干扰伤害
            if (projectile.type == ModContent.ProjectileType<HiddenEnergyWhipFragment>())
                return;

            if (!npc.HasBuff(ModContent.BuffType<HiddenEnergyMarkDebuff>()))
                return;
            if (!IsMeleeSummon(projectile.DamageType))
                return;

            modifiers.FinalDamage *= 1.2f;
        }

        public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            if (!npc.HasBuff(ModContent.BuffType<HiddenEnergyMarkDebuff>()))
                return;
            if (!IsMeleeSummon(item.DamageType))
                return;

            TrySpawnFragment(player, npc, damageDone);
        }

        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            // 被次生隐能碎片命中不生成新的次生弹
            if (projectile.type == ModContent.ProjectileType<HiddenEnergyWhipFragment>())
                return;

            if (!npc.HasBuff(ModContent.BuffType<HiddenEnergyMarkDebuff>()))
                return;
            if (!IsMeleeSummon(projectile.DamageType))
                return;

            Player player = Main.player[projectile.owner];
            if (player != null && player.active)
                TrySpawnFragment(player, npc, damageDone);
        }

        private void TrySpawnFragment(Player player, NPC npc, int damageDone)
        {
            if (_markSpawnCooldown > 0)
                return;

            _markSpawnCooldown = 60;

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // 初始伤害 = 敌人受到的实际伤害（100%）
            if (damageDone < 1)
                damageDone = 1;

            // 稍微错开目标位置生成，避免生成瞬间就命中同一个敌人导致看不见
            Vector2 spawnPos = npc.Center + Main.rand.NextVector2Circular(40f, 40f);
            Projectile.NewProjectile(player.GetSource_Misc("HiddenEnergyMark"), spawnPos, Main.rand.NextVector2Circular(2f, 2f),
                ModContent.ProjectileType<HiddenEnergyWhipFragment>(), damageDone, 2f, player.whoAmI);
        }
    }
}
