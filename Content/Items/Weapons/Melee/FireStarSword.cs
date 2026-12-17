using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
	// This is a basic item template.
	// Please see tModLoader's ExampleMod for every other example:
	// https://github.com/tModLoader/tModLoader/tree/stable/ExampleMod
	public class FireStarSword : ModItem
	{
		// The Display Name and Tooltip of this item can be edited in the 'Localization/en-US_Mods.TheStarGodSword.hjson' file.
		public override void SetDefaults()
		{
			Item.damage = 95;
			Item.DamageType = DamageClass.Melee;
			Item.width = 120;
			Item.height = 120;
			Item.useTime = 40;
			Item.useAnimation = 40;
			Item.crit = 20;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.knockBack = 13;
			Item.value = Item.sellPrice(gold: 3);
			Item.rare = ItemRarityID.Orange;
			Item.UseSound = SoundID.Item1;
			Item.autoReuse = false;
		}
        public override void MeleeEffects(Player player, Rectangle hitbox)
        {
            // 每次挥砍，有1/3的几率在攻击轨迹上生成一个火焰粒子
            if (Main.rand.NextBool(3)) {
                Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height,
                    DustID.Torch, 0f, 0f, 0, default(Color), 1.5f);
            }
        }
		 public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            // 为目标NPC添加“着火了！”减益，持续3秒（60帧/秒 * 3秒）
            target.AddBuff(BuffID.OnFire, 5 * 60);
            // 或者让攻击100%概率附加减益，并持续5秒
            // target.AddBuff(BuffID.OnFire, 5 * 60);
        }
		public override void AddRecipes()
		{
			Recipe recipe1 = CreateRecipe();
    		recipe1.AddIngredient(ModContent.ItemType<BeginStarSword>(), 1);
			recipe1.AddIngredient(ItemID.FallenStar, 50);
   			recipe1.AddIngredient(ItemID.HellstoneBar, 175);
    		recipe1.AddTile(TileID.Anvils);
    		recipe1.Register();
		}
	}
}
