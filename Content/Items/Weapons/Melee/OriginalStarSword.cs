using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Items.Weapons.Melee
{
	// This is a basic item template.
	// Please see tModLoader's ExampleMod for every other example:
	// https://github.com/tModLoader/tModLoader/tree/stable/ExampleMod
	public class OriginalStarSword : ModItem
	{
		// The Display Name and Tooltip of this item can be edited in the 'Localization/en-US_Mods.TheStarGodSword.hjson' file.
		public override void SetDefaults()
		{
			Item.damage = 160;
			Item.DamageType = DamageClass.Melee;
			Item.width = 120;
			Item.height = 120;
			Item.useTime = 60;
			Item.useAnimation = 60;
			Item.crit = 30;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.knockBack = 14;
			Item.value = Item.sellPrice(gold: 12);
			Item.rare = ItemRarityID.Orange;
			Item.UseSound = SoundID.Item1;
			Item.autoReuse = false;
		}
        public override void MeleeEffects(Player player, Rectangle hitbox)
        {
            if (Main.rand.NextBool(3)) {
                Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height,
                    DustID.Terra, 0f, 0f, 0, default(Color), 1.5f);
            }
        }
		 public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(ModContent.BuffType<Buffs.StarDefenseDebuff>(), 5 * 60);
        }
		public override void AddRecipes()
		{
			Recipe recipe1 = CreateRecipe();
    		recipe1.AddIngredient(ModContent.ItemType<FireStarSword>(), 1);
			recipe1.AddIngredient(ItemID.FallenStar, 100);
			recipe1.AddIngredient(ItemID.MeteoriteBar, 50);
   			recipe1.AddIngredient(ItemID.NightsEdge, 1);
    		recipe1.AddTile(TileID.Anvils);
    		recipe1.Register();
		}
	}
}
