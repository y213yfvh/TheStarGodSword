using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.Drawing;
using Terraria.GameContent.ItemDropRules;
using Terraria.Graphics.CameraModifiers;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using TheStarGodSword.Common.GlobalNPCs;
using TheStarGodSword.Common.GlobalProjectiles;
using TheStarGodSword.Common.Systems;
using TheStarGodSword.Configs;
using TheStarGodSword.Content.AccessorySlots;
using TheStarGodSword.Content.Buffs;
using TheStarGodSword.Content.DamageClasses;
using TheStarGodSword.Content.Items.Accessories;
using TheStarGodSword.Content.Items.Armor;
using TheStarGodSword.Content.Items.Mask;
using TheStarGodSword.Content.Items.Materials;
using TheStarGodSword.Content.Items.Pets;
using TheStarGodSword.Content.Items.Placeable;
using TheStarGodSword.Content.Items.Relic;
using TheStarGodSword.Content.Items.Summoning;
using TheStarGodSword.Content.Items.TreasureBag;
using TheStarGodSword.Content.Items.Trophy;
using TheStarGodSword.Content.Items.Weapons.Magic;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Items.Weapons.Other;
using TheStarGodSword.Content.Items.Weapons.Ranged;
using TheStarGodSword.Content.NPCs;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Magic;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Minions;
using TheStarGodSword.Content.Projectiles.Other;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Tiles;
using TheStarGodSword.Helpers;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.NPCs
{
	[AutoloadBossHead]
	public class StellarPillar : ModNPC
	{
		private const float LandTolerance = 12f;

		private const float DescentMaxSpeed = 9f;

		private const float HoverBobAmplitude = 16f;

		private const float HoverBobSpeed = 0.02f;

		private const int WaveRespawnDelay = 1200;

		private const int SpawnRetryDelay = 30;

		private const float EliteSpawnRadius = 420f;

		private const float DpsThreshold = 20000f;

		private const int DpsWindow = 60;

		private const float LeashDistance = 3500f;

		private const float LeashStartDistance = 3000f;

		private const float LeashStepDistance = 500f;

		private const int LeashThreshold = 120;

		private const int LeashDecayEvery = 3;

		private const int NurseLeashBoost = 119;

		private const int BarrageInterval = 600;

		private const int BarrageADuration = 300;

		private const int BarrageAStarInterval = 5;

		private const int BarrageAStarPerTick = 2;

		private const float BarrageAStarSpeedMin = 30f;

		private const float BarrageAStarSpeedMax = 45f;

		private const float BarrageAStarEdgeMargin = 150f;

		private const int BarrageStarDamage = 100;

		private const int ContactDamage = 250;

		private const int MeteorInitialCount = 6;

		private const int MeteorPerTick = 2;

		private const int MeteorTickInterval = 15;

		private const int MeteorSustainTime = 180;

		private const float MeteorSpreadX = 1000f;

		private const float MeteorSpreadY = 600f;

		private const int MeteorMaxWarnings = 16;

		private const int MeteorDamage = 180;

		private const int DeathOverloadTime = 100;

		private const int DeathTrembleTime = 60;

		private const int DeathCrumbleTime = 80;

		private const int DeathSlamDelay = 28;

		private const int DeathTotalTime = 240;

		private const int ShardCount = 9;

		private const float HookEngageDistance = 250f;

		private const float HookFastDistance = 3000f;

		private const float HookPullSpeedFast = 25f;

		private const float HookPullSpeedMid = 12f;

		private const float HookPullSpeedSlow = 3f;

		private const float HookAnchorOffsetY = 140f;

		private const float HookTopMargin = 32f;

		public const float HookBoxHalfWidth = 1000f;

		public const float HookBoxHalfHeight = 650f;

		private bool _anchorSet;

		private Vector2 _anchor;

		private bool _landed;

		private bool _hookPulled;

		private int _hookOwner = -1;

		private bool _waveActive;

		private bool _shieldBroken;

		private bool _difficultyApplied;

		private bool _leashed;

		private int _leashCounter;

		private int _leashDecayFrame;

		private int _barrageTimer;

		private int _barrageStyle = 1;

		private bool _barrageActive;

		private int _barrageActiveTimer;

		private bool _contactDamageActive;

		private int _meteorSpawnLeft;

		private int _meteorSpawnTimer;

		private readonly Queue<(int frame, float damage)> _recentHits = new Queue<(int, float)>();

		private float _windowSum;

		private static int _shakeCounter;

		private bool _dying;

		private int _deathTimer;

		private Vector2 _deathHome;

		private bool _shardsReady;

		private readonly Vector2[] _shardOffset = new Vector2[9];

		private readonly Vector2[] _shardVelocity = new Vector2[9];

		private readonly float[] _shardRotation = new float[9];

		private readonly float[] _shardSpin = new float[9];

		public bool IsHookPulled => _hookPulled;

		public override void SetStaticDefaults()
		{
			NPCID.Sets.BossBestiaryPriority.Add(base.Type);
			NPCID.Sets.NPCBestiaryDrawModifiers nPCBestiaryDrawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers();
			nPCBestiaryDrawModifiers.PortraitScale = 1.8f;
			nPCBestiaryDrawModifiers.PortraitPositionYOverride = 80f;
			NPCID.Sets.NPCBestiaryDrawModifiers value = nPCBestiaryDrawModifiers;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(base.Type, value);
		}

		public override void SetDefaults()
		{
			base.NPC.width = 140;
			base.NPC.height = 250;
			base.NPC.damage = 0;
			base.NPC.defense = 60;
			base.NPC.lifeMax = 500000;
			base.NPC.knockBackResist = 0f;
			base.NPC.value = Item.buyPrice(2);
			base.NPC.boss = true;
			base.NPC.lavaImmune = true;
			base.NPC.noGravity = true;
			base.NPC.noTileCollide = true;
			base.NPC.HitSound = SoundID.NPCHit4;
			base.NPC.DeathSound = SoundID.NPCDeath14;
			base.NPC.aiStyle = -1;
			base.Music = 34;
			base.NPC.netAlways = true;
			base.NPC.dontTakeDamage = true;
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
		{
			base.NPC.lifeMax = 1500000;
			float num = 1f;
			if (Main.getGoodWorld)
			{
				num = 1.8f;
			}
			else if (Main.masterMode)
			{
				num = 1.5f;
			}
			else if (Main.expertMode)
			{
				num = 1.3f;
			}
			base.NPC.lifeMax = (int)((float)base.NPC.lifeMax * num);
			base.NPC.life = base.NPC.lifeMax;
			_difficultyApplied = true;
		}

		private void EnsureDifficultyScaling()
		{
			if (!_difficultyApplied && Main.netMode != 1)
			{
				_difficultyApplied = true;
				float num = 1f;
				if (Main.getGoodWorld)
				{
					num = 1.8f;
				}
				else if (Main.masterMode)
				{
					num = 1.5f;
				}
				else if (Main.expertMode)
				{
					num = 1.3f;
				}
				base.NPC.lifeMax = (int)((float)base.NPC.lifeMax * num);
				base.NPC.life = base.NPC.lifeMax;
				base.NPC.netUpdate = true;
			}
		}

		public override bool CheckActive()
		{
			return false;
		}

		public override bool CanHitPlayer(Player target, ref int cooldownSlot)
		{
			return _contactDamageActive;
		}

		public override bool? CanBeHitByItem(Player player, Item item)
		{
			return _shieldBroken || !AnyEliteAlive();
		}

		public override bool? CanBeHitByProjectile(Projectile projectile)
		{
			return _shieldBroken || !AnyEliteAlive();
		}

		public override void SendExtraAI(BinaryWriter writer)
		{
			writer.Write(_anchorSet);
			writer.Write(_anchor.X);
			writer.Write(_anchor.Y);
			writer.Write(_landed);
			writer.Write(_hookPulled);
			writer.Write(_hookOwner);
			writer.Write(_dying);
		}

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			_anchorSet = reader.ReadBoolean();
			_anchor = new Vector2(reader.ReadSingle(), reader.ReadSingle());
			_landed = reader.ReadBoolean();
			_hookPulled = reader.ReadBoolean();
			_hookOwner = reader.ReadInt32();
			if (reader.ReadBoolean() && !_dying)
			{
				BeginDeath();
				base.NPC.life = 1;
			}
		}

		public void BeginHookPull(int owner)
		{
			_hookPulled = true;
			_hookOwner = owner;
			_landed = false;
			base.NPC.dontTakeDamage = true;
			base.NPC.netUpdate = true;
		}

		public void FinishHookPull(Vector2 anchor)
		{
			_hookPulled = false;
			_hookOwner = -1;
			_anchor = anchor;
			_anchorSet = true;
			_landed = true;
			base.NPC.ai[2] = 1f;
			base.NPC.Center = anchor;
			base.NPC.velocity = Vector2.Zero;
			base.NPC.dontTakeDamage = false;
			base.NPC.netUpdate = true;
			KillHookProjectiles();
			SoundEngine.PlaySound(in SoundID.DD2_ExplosiveTrapExplode, base.NPC.Center);
			if (Main.netMode != 2)
			{
				for (int i = 0; i < 60; i++)
				{
					Dust.NewDustPerfect(base.NPC.Center + Main.rand.NextVector2Circular(60f, 60f), 228, Main.rand.NextVector2Circular(6f, 6f), 150, default(Color), 2f).noGravity = true;
				}
				Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarLanded"), byte.MaxValue, 215, 0);
			}
		}

		public void CancelHookPull(Vector2 anchor)
		{
			_hookPulled = false;
			_hookOwner = -1;
			_anchor = anchor;
			_anchorSet = true;
			base.NPC.netUpdate = true;
		}

		private void KillHookProjectiles()
		{
			int num = ModContent.ProjectileType<StellarPillarHook>();
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile projectile = Main.projectile[i];
				if (projectile.active && projectile.type == num)
				{
					projectile.Kill();
				}
			}
		}

		private void UpdateHookPull()
		{
			if (Main.netMode == 1)
			{
				return;
			}
			Player player = ((_hookOwner >= 0 && _hookOwner < 255) ? Main.player[_hookOwner] : null);
			if (player == null || !player.active || player.dead)
			{
				CancelHookPull(base.NPC.Center);
				return;
			}
			float num = Vector2.Distance(base.NPC.Center, player.Center);
			if (num <= 250f)
			{
				FinishHookPull(base.NPC.Center);
				return;
			}
			float num2 = ((num > 3000f) ? 25f : MathHelper.Lerp(3f, 12f, MathHelper.Clamp(num / 3000f, 0f, 1f)));
			Vector2 value = GetHookAnchor(player) - base.NPC.Center;
			if (value.LengthSquared() < 1f)
			{
				FinishHookPull(base.NPC.Center);
				return;
			}
			Vector2 vector = Vector2.Normalize(value) * num2;
			base.NPC.Center += vector;
			base.NPC.velocity = vector;
			base.NPC.netUpdate = true;
			SyncHookProjectile(player);
		}

		private Vector2 GetHookAnchor(Player player)
		{
			float num = player.position.Y + (float)player.height - 140f;
			float num2 = (float)base.NPC.height / 2f + 32f;
			if (num < num2)
			{
				num = num2;
			}
			return new Vector2(player.Center.X, num);
		}

		private void SyncHookProjectile(Player player)
		{
			int num = ModContent.ProjectileType<StellarPillarHook>();
			Vector2 vector = base.NPC.Center - player.Center;
			vector.X = MathHelper.Clamp(vector.X, -1000f, 1000f);
			vector.Y = MathHelper.Clamp(vector.Y, -650f, 650f);
			Vector2 center = player.Center + vector;
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile projectile = Main.projectile[i];
				if (projectile.active && projectile.type == num)
				{
					projectile.Center = center;
					projectile.velocity = base.NPC.velocity;
					projectile.netUpdate = true;
				}
			}
		}

		public override void AI()
		{
			if (_dying)
			{
				UpdateDeathSequence();
				return;
			}
			EnsureDifficultyScaling();
			if (_hookPulled)
			{
				UpdateHookPull();
				base.NPC.timeLeft = 7200;
				return;
			}
			base.NPC.TargetClosest();
			Player player = Main.player[base.NPC.target];
			if (player == null || !player.active || player.dead)
			{
				_leashCounter = 120;
				UpdateLeashLogic();
				return;
			}
			if (!_anchorSet)
			{
				if (base.NPC.ai[0] > 1f && base.NPC.ai[1] > 1f)
				{
					_anchor = new Vector2(base.NPC.ai[0], base.NPC.ai[1]);
				}
				else
				{
					_anchor = player.Center;
				}
				_anchorSet = true;
				base.NPC.netUpdate = true;
			}
			UpdateLeashLogic();
			if (_leashed)
			{
				base.NPC.velocity = Vector2.Zero;
				base.NPC.timeLeft = 7200;
				return;
			}
			if (!_landed)
			{
				DoDescent();
				return;
			}
			DoHover();
			UpdateWaveLogic();
			UpdateBarrageWave();
			AmbientEffects();
			base.NPC.timeLeft = 7200;
		}

		private void DoDescent()
		{
			base.NPC.dontTakeDamage = true;
			Vector2 v = _anchor - base.NPC.Center;
			float num = v.Length();
			if (num <= 12f)
			{
				_landed = true;
				base.NPC.ai[2] = 1f;
				base.NPC.Center = _anchor;
				base.NPC.velocity = Vector2.Zero;
				base.NPC.netUpdate = true;
				SoundEngine.PlaySound(in SoundID.DD2_ExplosiveTrapExplode, base.NPC.Center);
				if (Main.netMode != 2)
				{
					for (int i = 0; i < 60; i++)
					{
						Dust.NewDustPerfect(base.NPC.Center + Main.rand.NextVector2Circular(60f, 60f), 228, Main.rand.NextVector2Circular(6f, 6f), 150, default(Color), 2f).noGravity = true;
					}
					Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarLanded"), byte.MaxValue, 215, 0);
				}
			}
			else
			{
				float num2 = Math.Min(9f, 3f + num * 0.02f);
				base.NPC.velocity = v.SafeNormalize(Vector2.UnitY) * num2;
				if (Main.netMode != 2 && Main.rand.NextBool(3))
				{
					Dust.NewDustPerfect(base.NPC.Center + new Vector2(Main.rand.NextFloat(-60f, 60f), Main.rand.NextFloat(-140f, 140f)), 292, new Vector2(0f, 2f), 100, default(Color), 1.5f).noGravity = true;
				}
			}
		}

		private void DoHover()
		{
			float num = (float)Math.Sin((float)Main.GameUpdateCount * 0.02f) * 16f;
			base.NPC.Center = new Vector2(_anchor.X, _anchor.Y + num);
			base.NPC.velocity = Vector2.Zero;
		}

		private void UpdateWaveLogic()
		{
			if (AnyEliteAlive())
			{
				if (!_waveActive)
				{
					_waveActive = true;
				}
				base.NPC.ai[3] = 0f;
			}
			else if (_waveActive)
			{
				_waveActive = false;
				if (!_shieldBroken)
				{
					base.NPC.dontTakeDamage = false;
					_shieldBroken = true;
					BreakShield();
				}
				base.NPC.ai[3] = 1200f;
			}
			else if (base.NPC.ai[3] > 0f)
			{
				base.NPC.ai[3] -= 1f;
				if (base.NPC.ai[3] <= 0f)
				{
					SpawnWave();
				}
			}
			else
			{
				SpawnWave();
				base.NPC.ai[3] = 30f;
			}
		}

		private void BreakShield()
		{
			if (Main.netMode != 2)
			{
				Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarShieldDown"), byte.MaxValue, 200, 50);
			}
			SoundEngine.PlaySound(in SoundID.NPCHit4, base.NPC.Center);
			if (Main.netMode != 2)
			{
				for (int i = 0; i < 60; i++)
				{
					Dust.NewDustPerfect(base.NPC.Center + Main.rand.NextVector2Circular(90f, 90f), 228, Main.rand.NextVector2Circular(10f, 10f), 200, default(Color), 2.5f).noGravity = true;
				}
			}
		}

		private void UpdateBarrageWave()
		{
			if (!_shieldBroken || Main.netMode == 1)
			{
				return;
			}
			if (_barrageActive)
			{
				UpdateBarrageStyleA();
				return;
			}
			if (_meteorSpawnLeft > 0)
			{
				_meteorSpawnTimer++;
				if (_meteorSpawnTimer >= 15)
				{
					_meteorSpawnTimer = 0;
					_meteorSpawnLeft--;
					LaunchMeteorBatch(2);
				}
				return;
			}
			_barrageTimer++;
			if (_barrageTimer < 600)
			{
				return;
			}
			_barrageTimer = 0;
			_barrageStyle = (_barrageStyle + 1) % 2;
			if (_barrageStyle == 0)
			{
				_barrageActive = true;
				_barrageActiveTimer = 0;
				EnableContactDamage();
				SoundEngine.PlaySound(in SoundID.Item9, base.NPC.Center);
				return;
			}
			_meteorSpawnLeft = 12;
			_meteorSpawnTimer = 0;
			if (Main.netMode != 2)
			{
				Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarMeteorRain"), byte.MaxValue, 200, 50);
			}
			SoundEngine.PlaySound(in SoundID.Item28, base.NPC.Center);
			LaunchMeteorBatch(6);
		}

		private void UpdateBarrageStyleA()
		{
			_barrageActiveTimer++;
			if (_barrageActiveTimer % 5 == 0)
			{
				SpawnConvergingStars(2);
			}
			if (Main.netMode != 2 && Main.rand.NextBool(3))
			{
				Vector2 vector = base.NPC.Center + Main.rand.NextVector2Circular(320f, 320f);
				Vector2 vector2 = (base.NPC.Center - vector).SafeNormalize(Vector2.Zero);
				Dust.NewDustPerfect(vector, 228, vector2 * Main.rand.NextFloat(2f, 5f), 120, default(Color), 1.2f).noGravity = true;
			}
			if (_barrageActiveTimer >= 300)
			{
				_barrageActive = false;
				DisableContactDamage();
			}
		}

		private void SpawnConvergingStars(int count)
		{
			if (Main.netMode == 1)
			{
				return;
			}
			Player player = Main.player[base.NPC.target];
			if (player == null || !player.active || player.dead)
			{
				return;
			}
			IEntitySource source_FromAI = base.NPC.GetSource_FromAI();
			bool flag = Main.myPlayer == 255;
			for (int i = 0; i < count; i++)
			{
				Vector2 vector;
				if (!flag)
				{
					int num = Main.rand.Next(4);
					float x = Main.screenPosition.X;
					float num2 = x + (float)Main.screenWidth;
					float y = Main.screenPosition.Y;
					float num3 = y + (float)Main.screenHeight;
					float num4 = 150f;
					vector = num switch
					{
						0 => new Vector2(x - num4, Main.rand.NextFloat(y, num3)), 
						1 => new Vector2(num2 + num4, Main.rand.NextFloat(y, num3)), 
						2 => new Vector2(Main.rand.NextFloat(x, num2), y - num4), 
						_ => new Vector2(Main.rand.NextFloat(x, num2), num3 + num4), 
					};
				}
				else
				{
					float f = Main.rand.NextFloat((float)Math.PI * 2f);
					float num5 = Main.rand.NextFloat(1500f, 2000f);
					vector = player.Center + f.ToRotationVector2() * num5;
				}
				Vector2 vector2 = base.NPC.Center - vector;
				if (!(vector2.LengthSquared() < 1f))
				{
					vector2.Normalize();
					float num6 = Main.rand.NextFloat(30f, 45f);
					Projectile.NewProjectile(source_FromAI, vector, vector2 * num6, ModContent.ProjectileType<StarDustHostile>(), 100, 2f);
				}
			}
		}

		private void EnableContactDamage()
		{
			_contactDamageActive = true;
			base.NPC.damage = 250;
			base.NPC.netUpdate = true;
		}

		private void DisableContactDamage()
		{
			_contactDamageActive = false;
			base.NPC.damage = 0;
			base.NPC.netUpdate = true;
		}

		private void LaunchMeteorBatch(int count)
		{
			if (Main.netMode == 1)
			{
				return;
			}
			int num = ModContent.ProjectileType<StellarMeteorWarning>();
			int num2 = 0;
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				if (Main.projectile[i].active && Main.projectile[i].type == num)
				{
					num2++;
				}
			}
			if (num2 >= 16)
			{
				return;
			}
			Player player = Main.player[base.NPC.target];
			if (player == null || !player.active || player.dead)
			{
				return;
			}
			IEntitySource source_FromAI = base.NPC.GetSource_FromAI();
			int num3 = 0;
			for (int j = 0; j < count; j++)
			{
				if (num3 >= 16)
				{
					break;
				}
				Vector2 position = player.Center + new Vector2(Main.rand.NextFloat(-1000f, 1000f), Main.rand.NextFloat(-600f, 600f));
				position.Y += 40f;
				int num4 = Projectile.NewProjectile(source_FromAI, position, Vector2.Zero, num, 0, 0f);
				if (num4 >= 0 && num4 < Main.projectile.Length)
				{
					Main.projectile[num4].ai[1] = 180f;
					Main.projectile[num4].netUpdate = true;
					num3++;
				}
			}
			if (num3 > 0)
			{
				SoundEngine.PlaySound(in SoundID.Item28, base.NPC.Center);
			}
		}

		private void KillMeteorWarnings()
		{
			int num = ModContent.ProjectileType<StellarMeteorWarning>();
			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				if (Main.projectile[i].active && Main.projectile[i].type == num)
				{
					Main.projectile[i].active = false;
					Main.projectile[i].netUpdate = true;
				}
			}
		}

		private void SpawnWave()
		{
			if (Main.netMode != 1)
			{
				IEntitySource source_FromAI = base.NPC.GetSource_FromAI();
				Vector2 center = base.NPC.Center;
				SpawnElite<StellarPillarCharger>(source_FromAI, center);
				SpawnElite<StellarPillarGunner>(source_FromAI, center);
				SpawnElite<StellarPillarWarden>(source_FromAI, center);
				if (Main.netMode != 2)
				{
					Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarWaveSpawned"), byte.MaxValue, 200, 50);
				}
			}
		}

		private void SpawnElite(int npcType, IEntitySource source, Vector2 center)
		{
			float f = Main.rand.NextFloat((float)Math.PI * 2f);
			float num = 420f + Main.rand.NextFloat(-40f, 40f);
			Vector2 vector = center + f.ToRotationVector2() * num;
			vector.Y -= 60f;
			int num2 = NPC.NewNPC(source, (int)vector.X, (int)vector.Y, npcType);
			if (num2 >= 0 && num2 < Main.maxNPCs)
			{
				NPC obj = Main.npc[num2];
				obj.ai[0] = base.NPC.whoAmI;
				obj.netUpdate = true;
			}
		}

		private void SpawnElite<T>(IEntitySource source, Vector2 center) where T : ModNPC
		{
			SpawnElite(ModContent.NPCType<T>(), source, center);
		}

		private bool AnyEliteAlive()
		{
			int num = ModContent.NPCType<StellarPillarCharger>();
			int num2 = ModContent.NPCType<StellarPillarGunner>();
			int num3 = ModContent.NPCType<StellarPillarWarden>();
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC nPC = Main.npc[i];
				if (nPC.active && (nPC.type == num || nPC.type == num2 || nPC.type == num3))
				{
					return true;
				}
			}
			return false;
		}

		private void KillAllElites()
		{
			int num = ModContent.NPCType<StellarPillarCharger>();
			int num2 = ModContent.NPCType<StellarPillarGunner>();
			int num3 = ModContent.NPCType<StellarPillarWarden>();
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC nPC = Main.npc[i];
				if (nPC.active && (nPC.type == num || nPC.type == num2 || nPC.type == num3))
				{
					nPC.active = false;
					nPC.netUpdate = true;
				}
			}
		}

		private void UpdateLeashLogic()
		{
			float num = float.MaxValue;
			bool flag = false;
			bool flag2 = false;
			for (int i = 0; i < 255; i++)
			{
				Player player = Main.player[i];
				if (player != null && player.active)
				{
					flag = true;
					StellarPillarLeashPlayer modPlayer = player.GetModPlayer<StellarPillarLeashPlayer>();
					if (modPlayer.NurseHealFrames > 0)
					{
						flag2 = true;
					}
					if (modPlayer.JustNurseHealed)
					{
						modPlayer.JustNurseHealed = false;
						_leashCounter += 119;
					}
					float num2 = Vector2.Distance(player.Center, base.NPC.Center);
					if (num2 < num)
					{
						num = num2;
					}
				}
			}
			if (!flag)
			{
				_leashCounter = 120;
			}
			else if (num > 3500f)
			{
				_leashCounter = 120;
			}
			else if (num > 3000f)
			{
				int num3 = (int)((num - 3000f) / 500f) + 1;
				_leashCounter += num3;
			}
			else if (!flag2 && --_leashDecayFrame <= 0)
			{
				_leashDecayFrame = 3;
				_leashCounter--;
			}
			if (_leashCounter < 0)
			{
				_leashCounter = 0;
			}
			if (_leashCounter >= 120)
			{
				if (!_leashed)
				{
					_leashed = true;
					HandleLeash();
				}
			}
			else if (_leashed)
			{
				_leashed = false;
			}
		}

		private void HandleLeash()
		{
			if (Main.netMode != 1)
			{
				KillAllElites();
				KillMeteorWarnings();
				base.NPC.active = false;
				base.NPC.netUpdate = true;
			}
			if (Main.netMode != 2)
			{
				Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarLeashed"), byte.MaxValue, 215, 0);
			}
		}

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			if (_landed && _shieldBroken)
			{
				modifiers.ModifyHitInfo += ApplyDynamicDamageReduction;
			}
		}

		private void ApplyDynamicDamageReduction(ref NPC.HitInfo info)
		{
			int gameUpdateCount = (int)Main.GameUpdateCount;
			_recentHits.Enqueue((gameUpdateCount, info.Damage));
			_windowSum += info.Damage;
			while (_recentHits.Count > 0 && _recentHits.Peek().frame < gameUpdateCount - 60)
			{
				_windowSum -= _recentHits.Dequeue().damage;
			}
			float windowSum = _windowSum;
			if (windowSum > 20000f)
			{
				float num = (float)Math.Pow(windowSum / 20000f, -2.0 / 3.0);
				info.Damage = (int)Math.Max(1f, (float)info.Damage * num);
			}
		}

		private void AmbientEffects()
		{
			if (AnyEliteAlive() && !_shieldBroken && Main.netMode != 2)
			{
				float num = (float)Main.GameUpdateCount * 0.03f;
				for (int i = 0; i < 3; i++)
				{
					float f = num + (float)Math.PI * 2f * (float)i / 3f;
					Dust.NewDustPerfect(base.NPC.Center + f.ToRotationVector2() * 150f, 228, Vector2.Zero, 200, default(Color), 2f).noGravity = true;
				}
			}
			if (Main.netMode != 2 && Main.rand.NextBool(4))
			{
				Dust.NewDustPerfect(base.NPC.Center + new Vector2(Main.rand.NextFloat(-300f, 300f), Main.rand.NextFloat(-220f, 220f)), 292, new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), 0f - Main.rand.NextFloat(0.2f, 0.8f)), 100).noGravity = true;
			}
			if (_contactDamageActive && Main.netMode != 2)
			{
				float num2 = (float)Main.GameUpdateCount * 0.05f;
				for (int j = 0; j < 4; j++)
				{
					float f2 = num2 + (float)Math.PI * 2f * (float)j / 4f;
					Dust.NewDustPerfect(base.NPC.Center + f2.ToRotationVector2() * 120f, 228, Vector2.Zero, 200, default(Color), 2.4f).noGravity = true;
				}
				if (Main.rand.NextBool(3))
				{
					Dust.NewDustPerfect(base.NPC.Center + Main.rand.NextVector2Circular(80f, 80f), 60, Vector2.Zero, 150, default(Color), 2f).noGravity = true;
				}
			}
			Lighting.AddLight(base.NPC.Center, 0.9f, 0.7f, 0.2f);
		}

		public override void OnKill()
		{
			BossTrackingSystem.downedStellarPillar = true;

			if (!_dying)
			{
				PlayCollapseBurst();
			}
			KillAllElites();
			KillMeteorWarnings();
			Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarPillarDestroyed"), byte.MaxValue, 215, 0);
		}

		public override bool CheckDead()
		{
			if (!_dying)
			{
				BeginDeath();
				base.NPC.life = 1;
				return false;
			}
			if (_deathTimer >= 240)
			{
				base.NPC.life = 0;
				return true;
			}
			base.NPC.life = 1;
			return false;
		}

		private void BeginDeath()
		{
			_dying = true;
			_deathTimer = 0;
			_deathHome = base.NPC.Center;
			_shardsReady = false;
			_contactDamageActive = false;
			_barrageActive = false;
			base.NPC.damage = 0;
			base.NPC.dontTakeDamage = true;
			base.NPC.velocity = Vector2.Zero;
			base.NPC.netUpdate = true;
			if (Main.netMode != 2)
			{
				SoundEngine.PlaySound(in SoundID.Roar, base.NPC.Center);
			}
		}

		private void UpdateDeathSequence()
		{
			_deathTimer++;
			int num = 100;
			int num2 = 160;
			base.NPC.velocity = Vector2.Zero;
			base.NPC.Center = _deathHome;
			if (_deathTimer < num)
			{
				float num3 = (float)_deathTimer / (float)num * 3.5f;
				base.NPC.Center += Main.rand.NextVector2Circular(num3, num3) * 0.3f;
				if (Main.netMode != 2 && _deathTimer % 2 == 0)
				{
					for (int i = 0; i < 2; i++)
					{
						SafeDust.Spawn(base.NPC.Center + new Vector2(Main.rand.NextFloat(-80f, 80f), Main.rand.NextFloat(-170f, 170f)), 292, new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(-5.5f, -2f)), 120, 1.6f);
					}
				}
				if (_deathTimer % 20 == 0)
				{
					AddShake(5f + (float)_deathTimer * 0.07f, 14);
				}
			}
			if (_deathTimer >= num && _deathTimer < num2)
			{
				float num4 = (float)(_deathTimer - num) / 60f;
				float num5 = MathHelper.Lerp(4f, 14f, num4);
				Vector2 vector = new Vector2((float)Math.Sin((float)_deathTimer * 0.85f), (float)Math.Cos((float)_deathTimer * 1.25f)) * num5;
				base.NPC.Center += vector + Main.rand.NextVector2Circular(3f, 3f);
				if (_deathTimer == num)
				{
					PlayTremblePeak();
				}
				if (Main.netMode != 2 && _deathTimer % 2 == 0)
				{
					for (int j = 0; j < 3; j++)
					{
						SafeDust.Spawn(base.NPC.Center + new Vector2(Main.rand.NextFloat(-90f, 90f), Main.rand.NextFloat(-175f, 175f)), 228, new Vector2(Main.rand.NextFloat(-1.8f, 1.8f), Main.rand.NextFloat(0.5f, 3.5f)), 130, 1.8f);
					}
				}
				if (_deathTimer % 8 == 0)
				{
					AddShake(10f + num4 * 12f, 12);
				}
			}
			if (_deathTimer == num2)
			{
				StartCrumble();
			}
			if (_deathTimer == num2 + 28)
			{
				PlayGroundSlam();
			}
			if (_deathTimer > num2)
			{
				UpdateShards();
			}
			if (_deathTimer >= 240)
			{
				base.NPC.life = 0;
				base.NPC.dontTakeDamage = false;
				base.NPC.checkDead();
			}
		}

		private void PlayTremblePeak()
		{
			if (Main.netMode != 2)
			{
				SoundEngine.PlaySound(in SoundID.Roar, base.NPC.Center);
				AddShake(14f, 22);
			}
		}

		private void StartCrumble()
		{
			KillAllElites();
			KillMeteorWarnings();
			if (!_shardsReady)
			{
				_shardsReady = true;
				PlayCollapseBurst();
				for (int i = 0; i < 9; i++)
				{
					_shardOffset[i] = Vector2.Zero;
					_shardRotation[i] = base.NPC.rotation;
					float num = ((float)i - 4f) / 9f;
					_shardVelocity[i] = new Vector2(num * 7.5f, -5.5f + (float)i * 0.45f);
					_shardSpin[i] = num * 0.2f + Main.rand.NextFloat(-0.05f, 0.05f);
				}
			}
		}

		private void PlayCollapseBurst()
		{
			if (Main.netMode != 2)
			{
				AddShake(36f, 40, 13f);
				SoundEngine.PlaySound(in SoundID.DD2_ExplosiveTrapExplode, base.NPC.Center);
				SoundEngine.PlaySound(in SoundID.NPCDeath14, base.NPC.Center);
				for (int i = 0; i < 60; i++)
				{
					Vector2 velocity = ((float)Math.PI * 2f * (float)i / 40f + Main.rand.NextFloat(-0.08f, 0.08f)).ToRotationVector2() * Main.rand.NextFloat(6f, 20f);
					Projectile.NewProjectile(base.NPC.GetSource_Death(), base.NPC.Center, velocity, 12, 1, 0f);
				}
			}
		}

		private void PlayGroundSlam()
		{
			if (Main.netMode == 2)
			{
				return;
			}
			Vector2 vector = new Vector2(base.NPC.Center.X, _deathHome.Y + 150f);
			AddShake(30f, 26);
			SoundEngine.PlaySound(in SoundID.Item14, vector);
			for (int i = 0; i < 160; i++)
			{
				SafeDust.Spawn(vector + new Vector2(Main.rand.NextFloat(-520f, 520f), Main.rand.NextFloat(-180f, 120f)), (i % 3 == 0) ? 292 : 228, Main.rand.NextVector2Circular(2.6f, 2.6f) + new Vector2(0f, 0f - Main.rand.NextFloat(0f, 1.6f)), 150, Main.rand.NextFloat(1.6f, 3f));
			}
			for (int j = 0; j < 2; j++)
			{
				float num = 3.5f + (float)j * 4.5f;
				for (int k = 0; k < 60; k++)
				{
					Vector2 vector2 = ((float)Math.PI * 2f * (float)k / 60f).ToRotationVector2();
					SafeDust.Spawn(vector + vector2 * Main.rand.NextFloat(20f, 70f), (j == 1) ? 292 : 228, vector2 * num * Main.rand.NextFloat(0.7f, 1.3f), 160, Main.rand.NextFloat(1.8f, 2.6f));
				}
			}
		}

		private void UpdateShards()
		{
			for (int i = 0; i < 9; i++)
			{
				_shardVelocity[i].Y += 0.8f;
				_shardVelocity[i] *= 0.99f;
				_shardOffset[i] += _shardVelocity[i];
				_shardRotation[i] += _shardSpin[i];
			}
			if (Main.netMode != 2)
			{
				for (int j = 0; j < 4; j++)
				{
					int num = Main.rand.Next(9);
					SafeDust.Spawn(base.NPC.Center + _shardOffset[num] + Main.rand.NextVector2Circular(70f, 22f), 228, _shardVelocity[num] * 0.25f + Main.rand.NextVector2Circular(2f, 2f), 140, 2f);
				}
			}
		}

		private void AddShake(float strength, int frames, float vibration = 12f)
		{
			if (Main.netMode != 2)
			{
				string fullName = base.FullName;
				int num = ++_shakeCounter;
				string uniqueIdentity = fullName + "_shake" + num;
				PunchCameraModifier modifier = new PunchCameraModifier(base.NPC.Center, Main.rand.NextFloat((float)Math.PI * 2f).ToRotationVector2(), strength, vibration, frames, 2500f, uniqueIdentity);
				Main.instance.CameraModifiers.Add(modifier);
			}
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!_dying)
			{
				return true;
			}
			int num = 160;
			if (_deathTimer < num || !_shardsReady)
			{
				return _deathTimer < num;
			}
			Texture2D value = TextureAssets.Npc[base.Type].Value;
			int num2 = value.Height / 9;
			Vector2 origin = new Vector2((float)value.Width / 2f, (float)num2 / 2f);
			float num3 = (float)(-value.Height) * 0.5f;
			float num4 = 1f - MathHelper.Clamp(((float)(_deathTimer - num) - 40f) / 40f, 0f, 1f);
			Color color = new Color(255, 236, 195) * num4;
			for (int i = 0; i < 9; i++)
			{
				Rectangle value2 = new Rectangle(0, i * num2, value.Width, num2);
				Vector2 vector = new Vector2(0f, num3 + (float)num2 * ((float)i + 0.5f)).RotatedBy(base.NPC.rotation);
				Vector2 position = base.NPC.Center + vector + _shardOffset[i] - screenPos;
				spriteBatch.Draw(value, position, value2, color, _shardRotation[i], origin, base.NPC.scale, SpriteEffects.None, 0f);
			}
			return false;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot)
		{
			LeadingConditionRule leadingConditionRule = new LeadingConditionRule(new Conditions.NotExpert());
			leadingConditionRule.OnSuccess(ItemDropRule.Common(75, 1, 30, 60));
			leadingConditionRule.OnSuccess(ItemDropRule.Common(ModContent.ItemType<StellarFragment>(), 1, 20, 50));
			leadingConditionRule.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Pillar>()));
			npcLoot.Add(leadingConditionRule);
			LeadingConditionRule leadingConditionRule2 = new LeadingConditionRule(new Conditions.IsExpert());
			leadingConditionRule2.OnSuccess(ItemDropRule.Common(75, 1, 50, 100));
			leadingConditionRule2.OnSuccess(ItemDropRule.Common(ModContent.ItemType<StellarFragment>(), 1, 35, 80));
			leadingConditionRule2.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Pillar>()));
			npcLoot.Add(leadingConditionRule2);
		}

		public override void BossLoot(ref int potionType)
		{
			potionType = 3544;
		}
	}
}
