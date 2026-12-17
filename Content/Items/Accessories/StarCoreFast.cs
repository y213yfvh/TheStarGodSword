using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Players;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Helpers;
using TheStarGodSword.Content.Items.Placeable;
using Microsoft.Xna.Framework;

namespace TheStarGodSword.Content.Items.Accessories
{
    public class StarCoreFast : ModItem, IStarCore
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
            Item.value = Item.sellPrice(gold: 6);
            Item.rare = ItemRarityID.Red;
            Item.accessory = true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // ---------- 基础加成 ----------
            player.moveSpeed += 0.2f;
            player.moveSpeed += 0.1f;
            player.accRunSpeed = System.Math.Max(player.accRunSpeed, 20f);
            player.rocketBoots = System.Math.Max(player.rocketBoots, 3);
            player.noFallDmg = true;
            player.waterWalk = true;
            player.fireWalk = true;
            player.lavaImmune = true;
            player.iceSkate = true;
            player.accFlipper = true;
            player.noKnockback = true; // 免疫击退

            // ---------- 高速撞击 & 尾迹 ----------
            float speed = player.velocity.Length();
            if (speed > 10f && player.whoAmI == Main.myPlayer)
            {
                // 大气摩擦尾迹：粒子数随速度平方增长
                Vector2 backDir = -Vector2.Normalize(player.velocity);
                int trailLen = (int)(speed * speed * 0.08f);
                for (int j = 0; j < trailLen; j++)
                {
                    float t = j / (float)trailLen;
                    Vector2 pos = player.Center + backDir * (8f + t * 50f) + Main.rand.NextVector2Circular(6f, 6f);

                    int dustType = t < 0.2f ? DustID.WhiteTorch :
                                   t < 0.5f ? DustID.YellowStarDust :
                                   DustID.GoldFlame;
                    float scale = MathHelper.Lerp(2f, 0.5f, t);
                    int alpha = (int)(t * 100f);

                    Dust d = Dust.NewDustPerfect(pos, dustType,
                        backDir * Main.rand.NextFloat(1f, 3f) + Main.rand.NextVector2Circular(1f, 1f),
                        alpha, default, scale);
                    d.noGravity = true;
                }
            }

            // 碰撞：仅极速时触发
            if (speed > 10f && player.whoAmI == Main.myPlayer)
            {
                bool hitAnything = false;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC npc = Main.npc[i];
                    if (!npc.active || npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage || !npc.CanBeChasedBy())
                        continue;
                    if (npc.immune[player.whoAmI] > 0)
                        continue;

                    if (player.Hitbox.Intersects(npc.Hitbox))
                    {
                        hitAnything = true;
                        int damage = (int)((speed - 10f) * (speed - 10f) * 200f);

                        float kbForce = speed * speed * 2f;
                        NPC.HitInfo hit = new NPC.HitInfo
                        {
                            Damage = damage,
                            Knockback = kbForce,
                            HitDirection = player.direction,
                            Crit = false
                        };
                        npc.StrikeNPC(hit);
                        npc.immune[player.whoAmI] = 60;

                        // 撞击粒子：数量、范围随速度飙升
                        int impactScale = (int)((speed - 10f) * 3f);
                        int goldCount = 30 + impactScale;
                        int whiteCount = 10 + impactScale / 2;
                        float scatter = 10f + impactScale;

                        for (int j = 0; j < goldCount; j++)
                        {
                            Vector2 vel = Main.rand.NextVector2Circular(scatter, scatter);
                            Dust d = Dust.NewDustPerfect(npc.Center, DustID.YellowStarDust,
                                vel, 80, default, 2f + speed * 0.1f);
                            d.noGravity = true;
                        }
                        for (int j = 0; j < whiteCount; j++)
                        {
                            Vector2 vel = Main.rand.NextVector2Circular(scatter * 0.7f, scatter * 0.7f);
                            Dust d = Dust.NewDustPerfect(npc.Center, DustID.WhiteTorch,
                                vel, 40, default, 2.5f + speed * 0.1f);
                            d.noGravity = true;
                        }

                        // 震屏随速度增强
                        float shakePower = 3f + (speed - 10f) * 1.5f;
                        ScreenShake.Add("StarCoreFastImpact", npc.Center,
                            Main.rand.NextVector2Circular(1f, 1f), shakePower, 8f, 15, 1000f);

                        if (Main.netMode != NetmodeID.SinglePlayer)
                            NetMessage.SendStrikeNPC(npc, hit);
                    }
                }

                if (hitAnything)
                {
                    var sp = player.GetModPlayer<Players.StarGodSwordPlayer>();
                    sp.fastImpactDefenseTimer = 120; // 2 秒减伤
                    player.velocity = Vector2.Normalize(player.velocity) * 5f;
                }
            }

            // 撞击后短时间减伤
            if (player.GetModPlayer<Players.StarGodSwordPlayer>().fastImpactDefenseTimer > 0)
                player.endurance = 1f - (1f - player.endurance) * (1f - 0.7f);

            WeaponEffectRegistry.ApplyWeaponEffects(player, player.HeldItem);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<StellarFragment>(), 150)
                .AddIngredient(ItemID.LunarBar, 20)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}