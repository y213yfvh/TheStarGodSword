using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Content.Items.Accessories
{
    [AutoloadEquip(EquipType.Shield)]
    public class StellarDashShield : ModItem
    {
        public static readonly int Defense = 15;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 32;
            Item.value = Item.sellPrice(gold: 20);
            Item.rare = ItemRarityID.Red;
            Item.accessory = true;
            Item.defense = Defense;
        }

        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            if (equippedItem.type == ItemID.EoCShield || incomingItem.type == ItemID.EoCShield)
                return false;
            if (equippedItem.type == ItemID.MasterNinjaGear || incomingItem.type == ItemID.MasterNinjaGear)
                return false;
            if (equippedItem.type == ItemID.Tabi || incomingItem.type == ItemID.Tabi)
                return false;
            return true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<StellarDashPlayer>().DashEquipped = true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 50)
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 25)
                .AddIngredient(ModContent.ItemType<Materials.Accelerate>(), 2)
                .AddIngredient(ItemID.FallenStar, 100)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    public class StellarDashPlayer : ModPlayer
    {
        public const int DashDown = 0;
        public const int DashUp = 1;
        public const int DashRight = 2;
        public const int DashLeft = 3;
        public const int DashCooldown = 60;
        public const int DashDuration = 24;
        public const float DashSpeedBonus = 4f;
        public const float DashSpeedMin = 24f;

        public bool DashEquipped;
        public int DashDir = -1;
        public int DashDelay;
        public int DashTimer;
        public int _dashDirLocked = -1;
        public int _downDashTotal;     // 下冲已持续帧数
        public bool _tileHitDone;       // 已触发撞地
        public const int DownDashMax = 180; // 下冲最长3秒
        public int InvincibleTimer;
        public int DamageBoostTimer;
        public int DashHitCount;

        public override void ResetEffects()
        {
            DashEquipped = false;

            bool canVerticalDash = BossTrackingSystem.downedMutantEye;
            if (canVerticalDash && Player.controlDown && Player.releaseDown && Player.doubleTapCardinalTimer[DashDown] < 15)
                DashDir = DashDown;
            else if (canVerticalDash && Player.controlUp && Player.releaseUp && Player.doubleTapCardinalTimer[DashUp] < 15)
                DashDir = DashUp;
            else if (Player.controlRight && Player.releaseRight && Player.doubleTapCardinalTimer[DashRight] < 15)
                DashDir = DashRight;
            else if (Player.controlLeft && Player.releaseLeft && Player.doubleTapCardinalTimer[DashLeft] < 15)
                DashDir = DashLeft;
            else
                DashDir = -1;
        }

        public override void ModifyHurt(ref Player.HurtModifiers modifiers)
        {
            if (DashTimer > 0 || InvincibleTimer > 0)
            {
                // 下冲延长期间有减伤，否则完全无敌
                if (_dashDirLocked == DashDown && _downDashTotal > DashDuration)
                {
                    float extendFrames = _downDashTotal - DashDuration;
                    float maxExtend = DownDashMax - DashDuration;
                    float dr = 0.8f * (1f - extendFrames / maxExtend);
                    if (dr < 0f) dr = 0f;
                    modifiers.FinalDamage *= (1f - dr);
                }
                else
                    modifiers.FinalDamage *= 0f;
            }
        }

        public override void PreUpdateMovement()
        {
            if (DashTimer > 0 || InvincibleTimer > 0)
            {
                Player.immune = true;
                Player.immuneTime = Math.Max(Player.immuneTime, 2);
            }

            if (CanUseDash() && DashDir != -1 && DashDelay == 0)
            {
                float baseSpeed = System.Math.Max(Player.accRunSpeed, Player.maxRunSpeed);
                float dashSpeed = System.Math.Max(baseSpeed + DashSpeedBonus, DashSpeedMin);

                Vector2 newVelocity = Player.velocity;
                switch (DashDir)
                {
                    case DashUp when Player.velocity.Y > -dashSpeed:
                    case DashDown when Player.velocity.Y < dashSpeed:
                        newVelocity.Y = DashDir == DashDown ? dashSpeed : -dashSpeed * 0.975f;
                        break;
                    case DashLeft when Player.velocity.X > -dashSpeed:
                    case DashRight when Player.velocity.X < dashSpeed:
                        newVelocity.X = DashDir == DashRight ? dashSpeed : -dashSpeed;
                        break;
                    default:
                        return;
                }

                DashDelay = DashCooldown;
                DashTimer = DashDuration;
                DashHitCount = 0;
                _dashDirLocked = DashDir;
                _downDashTotal = 0; _tileHitDone = false;
                Player.velocity = newVelocity;

                // 接入原版冲刺系统，让其他 Mod 识别到冲刺在进行
                Player.dashType = 1;
                Player.dashDelay = DashCooldown;

                // 启动爆发粒子
                for (int i = 0; i < 12; i++)
                {
                    Dust d = Dust.NewDustPerfect(Player.Center, DustID.YellowStarDust,
                        Main.rand.NextVector2Circular(5f, 5f), 150, default, 2f);
                    d.noGravity = true;
                }
            }

            if (DashDelay > 0)
                DashDelay--;
            if (InvincibleTimer > 0)
                InvincibleTimer--;

            // 命中敌人后伤害提升
            if (DamageBoostTimer > 0)
            {
                DamageBoostTimer--;
                Player.GetDamage(DamageClass.Generic) += 0.3f;
            }

            if (DashTimer > 0)
            {
                // 下冲每帧直接下移位置
                if (_dashDirLocked == DashDown)
                {
                    float s = Math.Max(Player.accRunSpeed, Player.maxRunSpeed) + DashSpeedBonus;
                    s = Math.Max(s, DashSpeedMin);
                    s *= 0.5f;  // 下冲速度减半
                    int steps = (int)Math.Ceiling(s);
                    bool hitTile = false;
                    for (int i = 0; i < steps; i++)
                    {
                        Player.position.Y += 1f;
                        if (Collision.SolidCollision(Player.position, Player.width, Player.height))
                        {
                            Player.position.Y -= 1f;
                            hitTile = true;
                            break;
                        }
                    }
                    // 撞墙：冲击波 + 6倍伤害（立即触发，优先级最高）
                    if (hitTile && !_tileHitDone)
                    {
                        Projectile.NewProjectile(Player.GetSource_Misc("StellarDash"), Player.Bottom, Vector2.Zero,
                            ModContent.ProjectileType<Projectiles.Melee.DashImpactShockwave>(), 0, 0f, Player.whoAmI);
                        int impactDmg = (int)(Player.GetTotalDamage(DamageClass.Melee).ApplyTo(5000) * 2);
                        for (int j = 0; j < Main.maxNPCs; j++)
                        {
                            NPC npc = Main.npc[j];
                            if (!npc.active || npc.friendly || npc.dontTakeDamage) continue;
                            if (Vector2.Distance(Player.Bottom, npc.Center) > 200f) continue;
                            DealDashDamage(npc, impactDmg, 15f, 0, crit: false);
                        }
                        for (int j = 0; j < 40; j++)
                        {
                            Dust d = Dust.NewDustPerfect(Player.Bottom, DustID.GoldFlame,
                                Main.rand.NextVector2Circular(10f, 10f), 200, default, 3f);
                            d.noGravity = true;
                        }
                        _tileHitDone = true; DashTimer = 0;
                    }
                }

                Player.eocDash = DashTimer;
                Player.armorEffectDrawShadowEOCShield = true;

                // 拖尾粒子
                if (DashTimer % 3 == 0)
                {
                    Vector2 back = -Player.velocity.SafeNormalize(Vector2.Zero);
                    Dust d = Dust.NewDustPerfect(Player.Center + Main.rand.NextVector2Circular(12f, 12f),
                        DustID.GoldFlame,
                        back * Main.rand.NextFloat(2f, 4f) + Main.rand.NextVector2Circular(1f, 1f),
                        100, default, 1.5f);
                    d.noGravity = true;
                }

                // 护盾光环
                for (int i = 0; i < 3; i++)
                {
                    float a = MathHelper.TwoPi * i / 3f;
                    Vector2 pos = Player.Center + a.ToRotationVector2() * 22f;
                    Dust d = Dust.NewDustPerfect(pos, DustID.YellowStarDust,
                        Vector2.Zero, 80, default, 1.5f);
                    d.noGravity = true;
                }

                if (Player.whoAmI == Main.myPlayer)
                    HitEnemiesDuringDash();

                _downDashTotal++;
                // 下冲持续时间管理
                if (_dashDirLocked == DashDown)
                {
                    if (!_tileHitDone)
                    {
                        if (_downDashTotal < DashDuration)
                            DashTimer = 1; // 前25帧强制持续，无需长按
                        else if (Player.controlDown && _downDashTotal < DownDashMax)
                            DashTimer = 1; // 25帧后长按可延长至3秒
                        else
                            DashTimer--;
                    }
                    // 撞地后 DashTimer 已在撞地逻辑中设为0，不再修改
                }
                else
                {
                    DashTimer--;
                }
            }
        }

        /// <summary>
        /// 冲刺伤害专用入口。
        /// <para/>伤害走常规路线：防御 / 各类减伤(含 <c>ModifyIncomingHit</c>、`takenDamageMultiplier`) /
        /// 伤害波动 / 真暴击 / on-hit 钩子 / DPS / 联机同步，全部与普通攻击一致。
        /// <para/>击退则**保持原样**：<see cref="NPC.HitModifiers.ToHitInfo"/> 内部的 <c>GetKnockback</c> 会把击退乘上
        /// <see cref="NPC.knockBackResist"/>（完全免疫的 BOSS 会被乘成 0，并导致 <see cref="NPC.StrikeNPC"/> 整段跳过），
        /// 所以这里在生成 HitInfo 之后把击退数值显式写回，保留"撞上去把 BOSS 钉住"的手感。
        /// </summary>
        /// <param name="npc">被命中的 NPC</param>
        /// <param name="damage">未经任何修改的原始伤害（防御/减伤/波动/暴击都会在此之后计算）</param>
        /// <param name="knockback">原样施加的击退值（不做击退抗性修正）</param>
        /// <param name="hitDirection">击退方向，0 表示沿用原版对方向 0 的处理</param>
        /// <param name="crit">是否暴击（真暴击，会正常吃到暴击伤害倍率）</param>
        private void DealDashDamage(NPC npc, int damage, float knockback, int hitDirection, bool crit)
        {
            NPC.HitModifiers modifiers = npc.GetIncomingStrikeModifiers(DamageClass.Melee, hitDirection);
            PlayerLoader.ModifyHitNPC(Player, npc, ref modifiers);            // ModPlayer / GlobalNPC 的 ModifyHitNPC 钩子
            Player.ApplyBannerOffenseBuff(npc, ref modifiers);                 // 旗帜加成，与普通攻击一致
            modifiers.ArmorPenetration += Player.GetTotalArmorPenetration(DamageClass.Melee);

            NPC.HitInfo hit = modifiers.ToHitInfo(damage, crit, knockback,
                damageVariation: true, luck: Player.luck);

            // 显式保留击退（绕过 GetKnockback 的 knockBackResist 乘算与 DisableKnockback）
            hit.Knockback = knockback;

            // StrikeNPCDirect 自带 OnHit/OnKill 钩子、DPS 记录与联机同步，因此不要再手动调用 NetMessage.SendStrikeNPC
            Player.StrikeNPCDirect(npc, hit);
        }

        private bool CanUseDash()
        {
            return DashEquipped
                && Player.dashType == DashID.None
                && !Player.setSolar
                && !Player.mount.Active
                && !Player.GetModPlayer<WingHoverPlayer2>().IsBraking;
        }

        private void HitEnemiesDuringDash()
        {
            bool isDown = _dashDirLocked == DashDown;
            int baseDmg = (int)Player.GetTotalDamage(DamageClass.Melee).ApplyTo(5000);
            double decay = isDown ? 0.875 : 0.5;
            int damage = (int)(baseDmg * Math.Pow(decay, DashHitCount));
            if (isDown) damage *= 2;
            if (damage < baseDmg / 100) damage = baseDmg / 100;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (!npc.active || npc.friendly || npc.dontTakeDamage) continue;
                if (npc.immune[Player.whoAmI] > 0) continue;
                if (!Player.Hitbox.Intersects(npc.Hitbox)) continue;

                bool crit = Main.rand.NextFloat(100) < Player.GetTotalCritChance(DamageClass.Melee);
                DealDashDamage(npc, damage, isDown ? 15f : 8f, Player.direction, crit);
                npc.immune[Player.whoAmI] = 20;
                DashHitCount++;

                // 下冲特效加强
                int dust1 = isDown ? 30 : 12;
                int dust2 = isDown ? 20 : 8;
                float scale1 = isDown ? 3f : 2.2f;
                float scale2 = isDown ? 2.5f : 1.8f;
                Vector2 impactDir = Player.velocity.SafeNormalize(Vector2.UnitX);
                for (int j = 0; j < dust1; j++)
                {
                    Dust d = Dust.NewDustPerfect(npc.Center, DustID.YellowStarDust,
                        impactDir * Main.rand.NextFloat(3f, 8f) + Main.rand.NextVector2Circular(4f, 4f),
                        150, default, scale1);
                    d.noGravity = true;
                }
                for (int j = 0; j < dust2; j++)
                {
                    Dust d = Dust.NewDustPerfect(npc.Center, DustID.GoldFlame,
                        Main.rand.NextVector2Circular(5f, 5f), 100, default, scale2);
                    d.noGravity = true;
                }

                // 命中冲击波（下冲更大更明显）
                int p = Projectile.NewProjectile(Player.GetSource_Misc("StellarDash"), npc.Center, Vector2.Zero,
                    ModContent.ProjectileType<Projectiles.Melee.DashImpactShockwave>(), 0, 0f, Player.whoAmI);
                if (isDown) Main.projectile[p].ai[0] = 1.5f;

                InvincibleTimer = isDown ? 0 : DashTimer + 15;
                DamageBoostTimer = 120;
            }
        }
    }
}
