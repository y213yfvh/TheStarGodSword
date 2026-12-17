using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;

namespace TheStarGodSword.Content.Items.Accessories
{
    public class BlueShield : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.value = Item.sellPrice(gold: 15);
            Item.rare = ItemRarityID.Red;
            Item.accessory = true;
            Item.defense =8;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<BlueShieldPlayer>().Equipped = true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 300)
                .AddIngredient(ModContent.ItemType<Materials.StellarFragment>(), 100)
                .AddIngredient(ModContent.ItemType<Placeable.FallenStarBar>(), 15)
                .AddTile(ModContent.TileType<Tiles.StarReconstructorTile>())
                .Register();
        }
    }

    public class BlueShieldPlayer : ModPlayer
    {
        public bool Equipped;
        private int _absorbedThisPeriod;
        private int _periodTimer;
        private const int PeriodFrames = 1800;
        private const int AbsorbCap = 180;
        private int _prevMana;
        private int _regenCounter;

        public override void ResetEffects()
        {
            Equipped = false;
        }

        public override void OnRespawn()
        {
            _periodTimer = PeriodFrames;
            _absorbedThisPeriod = 0;
        }

        public override void PreUpdate()
        {
            if (!Equipped) return;
            _periodTimer--;
            if (_periodTimer <= 0)
            {
                _periodTimer = PeriodFrames;
                _absorbedThisPeriod = 0;
            }

            // 每10帧中7帧退回上一帧蓝量，等效回蓝-70%
            _regenCounter = (_regenCounter + 1) % 10;
            if (_regenCounter >= 3)
                Player.statMana = Math.Min(Player.statMana, _prevMana);
            else
                _prevMana = Player.statMana;
        }

        public override void PostUpdate()
        {
            if (!Equipped) return;

            // 魔法伤害 -150% 常驻
            Player.GetDamage(DamageClass.Magic) -= 1.5f;

            // 伤害加成与蓝量亏损成正比，空蓝时最多 30%
            float manaRatio = 1f - (float)Player.statMana / Player.statManaMax2;
            int per = (int)(manaRatio * 10);
            Player.GetDamage(DamageClass.Generic) += 0.03f * per;
        }
        public override bool CanUseItem(Item item)
        {
            // 装备时禁用魔力药水
            if (Equipped && item.healMana > 0)
                return false;
            return true;
        }
        public override void OnHurt(Player.HurtInfo info)
        {
            if (!Equipped || Player.statMana <= 0) return;
            if (_absorbedThisPeriod >= AbsorbCap) return;

            int damage = info.Damage;
            // 只吸收 50% 伤害，比例 1:1
            int absorbDamage = damage / 2;
            if (absorbDamage < 1) absorbDamage = 1;
            int manaCost = absorbDamage * 2;
            int remainCap = AbsorbCap - _absorbedThisPeriod;

            if (absorbDamage > remainCap)
            {
                absorbDamage = remainCap;
                manaCost = absorbDamage * 2;
            }

            if (Player.statMana >= manaCost)
            {
                Player.statMana -= manaCost;
                Player.manaRegenDelay = Math.Max(Player.manaRegenDelay, manaCost);
                _absorbedThisPeriod += absorbDamage;
                Player.statLife += absorbDamage;
            }
            else
            {
                int partial = Player.statMana / 2;
                Player.statMana = 0;
                Player.manaRegenDelay = Math.Max(Player.manaRegenDelay, partial * 2);
                _absorbedThisPeriod += partial;
                Player.statLife += partial;
            }
        }
    }
}