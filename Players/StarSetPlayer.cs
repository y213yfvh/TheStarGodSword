using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Configs;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Other;

namespace TheStarGodSword.Players
{
    public class StarSetPlayer : ModPlayer
    {
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            var cfg = ModContent.GetInstance<StarGodSwordConfig>();
            Item held = Player.HeldItem;
            if (held == null || held.IsAir)
                return;

            bool isModWeapon = held.ModItem?.Mod == Mod;
            bool isVanillaWeapon = held.ModItem == null;
            bool allowed = cfg.SuperCritOnAllWeapons
                || (isModWeapon && cfg.SuperCritOnModWeapons)
                || (isVanillaWeapon && cfg.SuperCritOnVanillaWeapons);
            if (!allowed)
                return;

            // 1. 获取玩家自身的总暴击率（不含武器）
            float playerCrit = Player.GetTotalCritChance(DamageClass.Generic);
            
            // 2. 获取当前武器的暴击率
            // 注意：Item.crit 的值就是武器面板上显示的暴击率，比如 4% 就存为 4
            float weaponCrit = Player.HeldItem.crit; 

            // 3. 计算最终的总暴击率
            float totalCritChance = playerCrit + weaponCrit;

            // 调试信息，方便你验证
            // Main.NewText($"玩家暴击: {playerCrit}%, 武器暴击: {weaponCrit}%, 总暴击: {totalCritChance}%");

            if (totalCritChance > 100f)
            {
                modifiers.SetCrit();
                float excessCrit = totalCritChance - 100f;
                modifiers.CritDamage += excessCrit / 50f; 
            }
        }
        public int resetTimer;              // 计时器（帧数）
        public const int ResetInterval = 300; // 5 秒（300帧 = 5秒 × 60帧/秒）
        // 套装激活标志（由头盔设置）
        public bool starSetActive;

        // 当前攻击计数
        public int hitCounter;

        // 已生成的星星数量（用于增加阈值）
        public int starCount;

        // 基础所需攻击次数
        public const int BaseHitsRequired = 5;

        // 每次生成星星后，阈值增加的值（无上限）
        public const int HitsIncreasePerStar = 1;

        public override void ResetEffects()
        {
            // 每帧重置激活标志，由头盔的 UpdateArmorSet 重新设置
            starSetActive = false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 只在套装激活时生效（被魔能水晶或统御水晶转化后，就不再自己召唤协同星星）
            if (!starSetActive
                || Player.GetModPlayer<MagicEnergyCrystalPlayer>().transformCoopStar
                || Player.GetModPlayer<DominationCrystalPlayer>().transformCoopStar) return;

            // 增加攻击计数
            hitCounter+=2;

            // 计算当前所需攻击次数
            int requiredHits = BaseHitsRequired + starCount * HitsIncreasePerStar;

            // 检查是否达到阈值
            if (hitCounter >= requiredHits)
            {
                // 触发星星
                SummonStar(target);

                // 重置计数，增加星星计数
                hitCounter = 0;
                starCount++;
            }
        }

        private void SummonStar(NPC target)
        {
            // --- 1. 计算基础伤害 ---
            int baseDamage = 20; // 保底基础伤害

            // --- 2. 获取当前手持武器伤害 ---
            int weaponDamage = 0;
            if (Player.HeldItem.damage > 0)
            {
                weaponDamage = Player.HeldItem.damage;
            }

            // --- 3. 最终伤害计算 ---
            // 基础 + 武器伤害的 30%
            float damageMultiplier = 0.5f;
            if (Player.HeldItem != null && Player.HeldItem.type == ModContent.ItemType<GodCannon>())
                damageMultiplier = 0.04f;
            if (Player.HeldItem != null && Player.HeldItem.type == ModContent.ItemType<StarLance>())
                damageMultiplier = 0.005f;
            // 狙击枪面板极高，星星协同降至 4%
            if (Player.HeldItem != null && Player.HeldItem.type == ModContent.ItemType<StellarSniper>())
                damageMultiplier = 0.008f;
            if (Player.HeldItem != null && Player.HeldItem.type == ModContent.ItemType<BlackHoleCannon>())
                damageMultiplier = 0.01f;
            if (Player.HeldItem != null && Player.HeldItem.type == ModContent.ItemType<StellarClaw>())
                damageMultiplier = 0.08f;
            if (Player.HeldItem != null && Player.HeldItem.type == ModContent.ItemType<StarLaser>())
                damageMultiplier = 0.1f;
            int totalDamage = System.Math.Min(baseDamage , (int)(weaponDamage * damageMultiplier));

            // --- 4. 应用玩家伤害加成（通用伤害） ---
            // 注意：GetTotalDamage 返回的是最终加成系数（如 1.2 表示 +20%）
            totalDamage = (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(totalDamage);

            // --- 5. 血肉水晶：协同星星攻击伤害提高 20% ---
            if (Player.GetModPlayer<BloodCrystalPlayer>().equipped)
                totalDamage = (int)(totalDamage * Content.Items.Accessories.BloodCrystal.CoopStarDamageMultiplier);

            // 可选：限制最小值，防止意外归零
            if (totalDamage < 1) totalDamage = 1;

            // --- 生成星星 ---
            // 预判敌人移动位置（星星下落约 12 帧）
            Vector2 predictedPos = target.Center + target.velocity * 12f;
            Vector2 spawnPos = predictedPos - new Vector2(0, 750);
            // 根据敌人宽度决定偏移范围（敌人越大，偏移可以越大）
            float maxOffset = System.Math.Min(target.width, 80f); // 最大不超过 80
            float offsetX = Main.rand.NextFloat(-maxOffset * 0.6f, maxOffset * 0.6f);
            spawnPos.X += offsetX;
            int type = ModContent.ProjectileType<Content.Projectiles.Melee.StarAttack>();
            float knockback = 4f;
            Projectile.NewProjectile(Player.GetSource_FromThis(), spawnPos,
                new Vector2(0, 60f), type, totalDamage, knockback, Player.whoAmI);
        }
        public override void PostUpdate()
        {
            if (starSetActive)
            {
                // 每帧增加计时器
                resetTimer++;

                // 达到重置间隔时，重置所有计数
                if (resetTimer >= ResetInterval)
                {
                    starCount = 0;
                    hitCounter = 0;
                    resetTimer = 0; // 重置计时器

                }
            }
            else
            {
                // 未激活套装时，重置计时器（避免换装后立刻触发）
                resetTimer = 0;
            }
        }
    }
}