using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Helpers;
using Microsoft.Xna.Framework;
using System;
using System.ComponentModel.DataAnnotations;

namespace TheStarGodSword.Content.Items.Accessories
{
    /// <summary>
    /// 星核·极速 PRO —— 移速转减伤 + 撞击吸血 + 武器属性大幅降低
    /// </summary>
    public class StarCoreFastPro : ModItem, IStarCore
    {
        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            if (equippedItem.ModItem is IStarCore && equippedItem.type != Item.type)
                return false;
            return true;
        }

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.value = Item.sellPrice(gold: 8);
            Item.rare = ItemRarityID.Purple;
            Item.accessory = true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // ---------- 移速加成 ----------
            player.moveSpeed += 0.25f;
            player.accRunSpeed = System.Math.Max(player.accRunSpeed, 25f);
            player.rocketBoots = System.Math.Max(player.rocketBoots, 3);
            player.noFallDmg = true;
            player.waterWalk = true;
            player.fireWalk = true;
            player.lavaImmune = true;
            player.iceSkate = true;
            player.accFlipper = true;
            player.noKnockback = true;

            // ---------- ★ 移速 → 减伤（乘性，最高 75%）---------- 
            float speed = player.velocity.Length();
            float speedRatio = MathHelper.Clamp(speed / 30f, 0f, 1f);
            float speedDR = speedRatio * 0.9f;
            player.endurance = 1f - (1f - player.endurance) * (1f - speedDR);

            // ---------- ★ 移速 → 防御（最高 +50%）---------- 
            int currentDef = (int)player.statDefense;
            int targetDef = (int)(currentDef * (1f + speedRatio * 0.50f));
            player.statDefense += targetDef - currentDef;

            // ---------- 武器属性大幅降低 ----------
            player.GetDamage(DamageClass.Generic) -= 0.70f;   // -70% 伤害
            player.GetAttackSpeed(DamageClass.Generic) -= 0.70f; // -70% 攻速
            player.GetCritChance(DamageClass.Generic) -= 20;     // -20% 暴击率

            // ---------- 尾迹（PRO版更华丽） ----------
            if (speed > 8f && player.whoAmI == Main.myPlayer)
            {
                Vector2 backDir = -Vector2.Normalize(player.velocity);
                int trailLen = (int)(speed * speed * 0.06f);
                for (int j = 0; j < trailLen; j++)
                {
                    float t = j / (float)Math.Max(trailLen, 1);
                    Vector2 pos = player.Center + backDir * (8f + t * 45f) + Main.rand.NextVector2Circular(5f, 5f);

                    int dustType = t < 0.3f ? DustID.WhiteTorch :
                                   t < 0.6f ? DustID.YellowStarDust :
                                   DustID.GoldFlame;
                    float scale = MathHelper.Lerp(2.5f, 0.4f, t);
                    int alpha = (int)(t * 120f);

                    Dust d = Dust.NewDustPerfect(pos, dustType,
                        backDir * Main.rand.NextFloat(1f, 2.5f) + Main.rand.NextVector2Circular(0.8f, 0.8f),
                        alpha, default, scale);
                    d.noGravity = true;
                }
            }

            // ---------- 撞击：范围伤害 + 吸血 ----------
            if (speed > 15f && player.whoAmI == Main.myPlayer)
            {
                var sp2 = player.GetModPlayer<StarGodSwordPlayer>();
                if (sp2.fastImpactCooldown > 0) goto skipImpact;

                // 近身触发（玩家周围 60px 内有敌怪即触发）
                bool triggered = false;
                Vector2 impactCenter = player.Center;
                float triggerDist = 40f + speed * 2f;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC npc = Main.npc[i];
                    if (!npc.active || npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage || !npc.CanBeChasedBy())
                        continue;
                    if (Vector2.Distance(npc.Center, player.Center) < triggerDist)
                    {
                        triggered = true;
                        impactCenter = npc.Center;
                        break;
                    }
                }

                if (triggered)
                {
                    int damage = (int)((speed - 15f) * (speed - 15f) * 200f);
                    float kbForce = speed * speed * 2.5f;
                    float aoeRadius = 30f + (speed - 15f) * 8f; // 20速 = 70px

                    // 范围伤害
                    for (int i = 0; i < Main.maxNPCs; i++)
                    {
                        NPC npc = Main.npc[i];
                        if (!npc.active || npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage || !npc.CanBeChasedBy())
                            continue;
                        if (Vector2.Distance(npc.Center, impactCenter) > aoeRadius)
                            continue;

                        NPC.HitInfo hit = new NPC.HitInfo
                        {
                            Damage = damage,
                            Knockback = kbForce,
                            HitDirection = player.direction,
                            Crit = false
                        };
                        npc.StrikeNPC(hit);
                        npc.immune[player.whoAmI] = 60;

                        if (Main.netMode != NetmodeID.SinglePlayer)
                            NetMessage.SendStrikeNPC(npc, hit);
                    }

                    // 吸血（20秒累积衰减：超过100后回复量递减）
                    var healPlayer = player.GetModPlayer<StarGodSwordPlayer>();
                    if (healPlayer.fastHealTimer <= 0) healPlayer.fastHealAccumulated = 0f;
                    healPlayer.fastHealTimer = 1200;

                    float speedLost = speed - 5f;
                    float rawHeal = speedLost * speedLost * 0.15f;
                    float divisor = healPlayer.fastHealAccumulated / 200f + 0.5f;
                    int healAmount = Math.Min((int)(rawHeal / divisor), 100);
                    if (healAmount > 0 && player.statLife < player.statLifeMax2)
                    {
                        player.statLife += healAmount;
                        healPlayer.fastHealAccumulated += healAmount;
                        player.HealEffect(healAmount);
                        for (int h = 0; h < healAmount / 5; h++)
                            Dust.NewDustPerfect(player.Center, DustID.GreenTorch,
                                Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.5f).noGravity = true;
                    }

                    // 粒子（从撞击中心向外爆破）
                    int goldCount = 20 + (int)(speed - 15f) * 3;
                    for (int j = 0; j < goldCount; j++)
                    {
                        Vector2 dustVel = Main.rand.NextVector2Circular(9f, 9f) + Main.rand.NextVector2Circular(5f, 5f);
                        Dust d = Dust.NewDustPerfect(impactCenter, DustID.YellowStarDust,
                            dustVel, 60, default, 1.8f + speed * 0.05f);
                        d.noGravity = true;
                        d.fadeIn = 0.3f;
                    }

                    // 震屏
                    float shakePower = 3f + (speed - 15f) * 2f;
                    ScreenShake.Add("StarCoreFastProImpact", impactCenter,
                        Main.rand.NextVector2Circular(1f, 1f), shakePower, 10f, 20, 1200f);

                    player.velocity = Vector2.Normalize(player.velocity) * 5f;
                    sp2.fastImpactCooldown = 60; // 1秒冷却
                }
                skipImpact:;
            }

            // 撞击后短时间额外减伤（乘性）
            var sp = player.GetModPlayer<Players.StarGodSwordPlayer>();
            if (sp.fastImpactDefenseTimer > 0)
                player.endurance = 1f - (1f - player.endurance) * (1f - 0.85f);

            WeaponEffectRegistry.ApplyWeaponEffects(player, player.HeldItem);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StarCoreFast>(), 1)
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 66)
                .AddIngredient(ItemID.LunarBar, 30)
                .AddIngredient(ItemID.FallenStar, 150)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}