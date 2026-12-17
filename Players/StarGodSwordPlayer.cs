using Terraria;
using TheStarGodSword.Helpers;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Other;
using Microsoft.Xna.Framework;
using System;
using Terraria.ModLoader.IO;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using TheStarGodSword.Content.Buffs;
using TheStarGodSword.Content.NPCs;

namespace TheStarGodSword.Players
{
    public class StarGodSwordPlayer : ModPlayer
    {
        // 在现有的 StarGodSwordPlayer 类中添加
        public bool usedStarGatherToday; // 今天是否已经使用过星辉收集器

        public override void SaveData(TagCompound tag)
        {
            tag["usedStarGatherToday"] = usedStarGatherToday;
        }

        public override void LoadData(TagCompound tag)
        {
            usedStarGatherToday = tag.GetBool("usedStarGatherToday");
        }
        public bool starSetActive;   // 套装是否激活
        public int starTimer;        // 星星召唤计时器
        public bool pendingTrueUniverseRightClick; // CanUseItem→Shoot 传递右键标记
        public int fastImpactDefenseTimer; // 高速撞击后减伤计时
        public int fastImpactCooldown;     // 撞击冷却（1秒）
        public int fastHealTimer;          // 20秒回血计数器
        public float fastHealAccumulated;  // 累积回血量
        public int parryTimer;
        public int parryCooldown;
        public bool parryActive;
        public bool parryTriggered; // 防止同一窗口内重复触发

        // 每帧重置标志（套装未激活时自动失效）
        public override void ResetEffects()
        {
            starSetActive = false;

        }

        // 每帧更新
        public override void PostUpdate()
        {
            // === 星星人BOSS战：无限飞行 + 禁止坐骑 ===
            if (NPC.AnyNPCs(ModContent.NPCType<StellarBeing>()))
            {
                Player.wingTime = Math.Max(Player.wingTime, 600);
                if (Player.mount.Active)
                    Player.mount.Dismount(Player);
            }

            if (fastImpactDefenseTimer > 0)
                fastImpactDefenseTimer--;
            if (fastImpactCooldown > 0)
                fastImpactCooldown--;

            // 20秒回血计数器衰减
            if (fastHealTimer > 0)
                fastHealTimer--;
            else
                fastHealAccumulated = 0f;

            // 格挡冷却递减
            if (parryCooldown > 0)
            {
                parryCooldown--;
                Player.AddBuff(ModContent.BuffType<ParryCooldownBuff>(), 2);
            }

            // 格挡窗口递减
            if (parryTimer > 0)
            {
                parryTimer--;
                // 无敌帧期间也能通过碰撞检测触发格挡成功
                if (parryActive && parryTimer > 0 && Player.immune)
                    CheckParryContact();
                if (parryTimer <= 0)
                    parryActive = false;
            }

            if (Main.dayTime && Main.time == 0 && usedStarGatherToday)
            {
                usedStarGatherToday = false;
            }
            if (starSetActive
                && !Player.GetModPlayer<MagicEnergyCrystalPlayer>().transformAutoStar
                && !Player.GetModPlayer<DominationCrystalPlayer>().transformAutoStar
                && Player.active
                && !Player.dead)
            {
                // 血肉水晶会把自动星星间隔从 60 帧缩短到 40 帧。
                int autoStarInterval = Player.GetModPlayer<BloodCrystalPlayer>().equipped
                    ? Content.Items.Accessories.BloodCrystal.AutoStarInterval
                    : Content.Items.Accessories.BloodCrystal.DefaultAutoStarInterval;

                if (++starTimer >= autoStarInterval)   // 默认每60帧（1秒）召唤一次
                {
                    starTimer = 0;
                    SummonStarAboveEnemy();
                }
            }
            else
            {
                starTimer = 0;   // 未激活时重置计时器
            }
        }

        // 在附近敌人头顶召唤星星
        private void SummonStarAboveEnemy()
        {
            int range = 30 * 16;
            NPC target = null;
            float closestDist = range;

            for (int i = 0; i < Main.npc.Length; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && !npc.friendly && npc.lifeMax > 5 && npc.CanBeChasedBy())
                {
                    float dist = Vector2.Distance(Player.Center, npc.Center);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        target = npc;
                    }
                }
            }

            if (target == null) return;

            // 获取当前手持武器
            Item heldItem = Player.HeldItem;
            float weaponDamage = (heldItem != null && heldItem.damage > 0) ? heldItem.damage : 30f; // 保底30

            // 攻速修正：useTime 越小，因子越大
            float speedFactor = 1f;
            if (heldItem != null && heldItem.useTime > 0)
            {
                speedFactor = 30f / heldItem.useTime;
                speedFactor = MathHelper.Clamp(speedFactor, 0.01f, 100f);
            }

            // 神之炮单独降低协同伤害（useTime极小导致因子过高）
            if (heldItem != null && heldItem.type == ModContent.ItemType<GodCannon>())
                speedFactor = 0.1f;

            // 黑洞炮协同伤害极低
            if (heldItem != null && heldItem.type == ModContent.ItemType<BlackHoleCannon>())
                speedFactor = 0.04f;

            // 狙击枪面板极高，星星协同降速
            if (heldItem != null && heldItem.type == ModContent.ItemType<StellarSniper>())
                speedFactor = 0.01f;

            // 星星骑枪伤害10000，协同星星需要降低99%
            if (heldItem != null && heldItem.type == ModContent.ItemType<StarLance>())
                speedFactor *= 0.01f;
            if (heldItem != null && heldItem.type == ModContent.ItemType<StellarClaw>())
                speedFactor *= 0.08f;
            if (heldItem != null && heldItem.type == ModContent.ItemType<StarLaser>())
                speedFactor *= 0.1f;
            // 最终伤害 = 武器伤害 × 攻速因子，保底1
            int damage = (int)(weaponDamage * speedFactor);
            if (damage < 1) damage = 1;

            // 生成星星
            // 预判敌人移动位置（星星下落约 12 帧）
            Vector2 predictedPos = target.Center + target.velocity * 12f;
            Vector2 spawnPos = predictedPos - new Vector2(0, 750);
            spawnPos.X = MathHelper.Clamp(spawnPos.X, 50, Main.maxTilesX * 16 - 50);
            spawnPos.Y = MathHelper.Clamp(spawnPos.Y, 50, Main.maxTilesY * 16 - 50);

            Projectile.NewProjectile(Player.GetSource_FromThis(), spawnPos,
                new Vector2(0, 60f),
                ModContent.ProjectileType<StarAttack>(), damage, 3f, Player.whoAmI);
        }

        // 格挡期间100%减伤 + 受击触发AOE
        public override void ModifyHurt(ref Player.HurtModifiers modifiers)
        {
            if (parryActive && parryTimer > 0)
            {
                modifiers.FinalDamage *= 0.2f; // 80%减伤
                // 仅首次受击触发AOE
                if (parryTimer > 1 && !parryTriggered)
                {
                    parryTriggered = true;
                    parryActive = false;
                    parryTimer = 0;
                    ParryAOE(Vector2.Zero);
                    parryCooldown = Math.Max(parryCooldown - 180, 0);
                    Player.immune = true;
                    Player.immuneTime = 60;
                }
            }
        }

        // 无敌帧期间用碰撞检测触发格挡
        private void CheckParryContact()
        {
            if (parryTriggered) return;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (!npc.active || npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage)
                    continue;
                if (npc.Hitbox.Intersects(Player.Hitbox) || Vector2.Distance(npc.Center, Player.Center) < 40f)
                {
                    parryTriggered = true;
                    parryActive = false;
                    parryTimer = 0;
                    ParryAOE(npc.Center);
                    parryCooldown = Math.Max(parryCooldown - 180, 0);
                    Player.immuneTime = Math.Max(Player.immuneTime, 60);
                    return;
                }
            }
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile proj = Main.projectile[i];
                if (!proj.active || !proj.hostile || proj.damage <= 0) continue;
                if (proj.Hitbox.Intersects(Player.Hitbox) || Vector2.Distance(proj.Center, Player.Center) < 30f)
                {
                    parryTriggered = true;
                    parryActive = false;
                    parryTimer = 0;
                    ParryAOE(proj.Center);
                    parryCooldown = Math.Max(parryCooldown - 180, 0);
                    Player.immuneTime = Math.Max(Player.immuneTime, 60);
                    return;
                }
            }
        }

        private void ParryAOE(Vector2 hitSource)
        {
            float radius = 500f;
            // 使用玩家手持武器伤害（含所有增伤），格挡AOE倍率 3x
            int aoeDamage = (int)(Player.GetWeaponDamage(Player.HeldItem) * 3f);
            if (aoeDamage < 1) aoeDamage = 1;

            // 火花方向：从竖剑指向受击来源
            Vector2 swordPos = Player.Center + new Vector2(36f * Player.direction, -8f);
            Vector2 sparkDir = hitSource != Vector2.Zero
                ? (hitSource - swordPos).SafeNormalize(Vector2.Zero)
                : new Vector2(Player.direction, 0);
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (!npc.active || npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage)
                    continue;
                if (Vector2.Distance(npc.Center, Player.Center) > radius)
                    continue;
                NPC.HitInfo hit = new NPC.HitInfo
                {
                    Damage = aoeDamage,
                    Knockback = 20f,
                    HitDirection = Player.direction,
                    Crit = Main.rand.NextFloat(100) < Player.GetTotalCritChance(DamageClass.Melee)
                };
                npc.StrikeNPC(hit);
                if (Main.netMode != NetmodeID.SinglePlayer)
                    NetMessage.SendStrikeNPC(npc, hit);
            }

            // 打火石式火花：从竖剑位置向受击方向高速喷出
            for (int i = 0; i < 80; i++)
            {
                float angle = sparkDir.ToRotation() + Main.rand.NextFloat(-0.6f, 0.6f);
                Vector2 vel = angle.ToRotationVector2() * Main.rand.NextFloat(8f, 20f);
                Dust d = Dust.NewDustPerfect(swordPos, DustID.YellowStarDust, vel, 40, default, 2.5f);
                d.noGravity = true;
                d.fadeIn = 0.5f;
            }
            for (int i = 0; i < 50; i++)
            {
                Vector2 vel = sparkDir * Main.rand.NextFloat(6f, 16f) + Main.rand.NextVector2Circular(4f, 4f);
                Dust d = Dust.NewDustPerfect(swordPos, DustID.GoldFlame, vel, 30, default, 2f);
                d.noGravity = true;
            }
            SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, Player.Center);

            // 小幅震屏
            ScreenShake.Add("StellarParry", Player.Center,
                Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(), 5f, 8f, 10, 800f);
        }
    }
}