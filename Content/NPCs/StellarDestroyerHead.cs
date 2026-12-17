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
	public class StellarDestroyerHead : WormHead
	{
		public const int BodySegmentCount = 42;

		private const int CountedSegmentTotal = 43;

		public const int BaseLifeMax = 1500000;

		public const int BaseDamage = 360;

		public const int BaseDefense = 90;

		public const float DamageAmplification = 0f;

		public const int BodyStarFinalDamage = 120;

		public const float ProjectileDamageMultiplier = 1.6f;

		private const int PlayerDeathLimit = 5;

		private const float CatchUpDistance = 4000f;

		private const float DespawnDistance = 9000f;

		private const float IntroRiseHeight = 900f;

		private const float IntroHoverHeight = 320f;

		private const int IntroDuration = 150;

		private const int TrailCapacity = 1024;

		private const float TrailMinStep = 6f;

		public const int SampleCount = 44;

		private const int StateCircle = 0;

		private const int StateTelegraph = 1;

		private const int StateDash = 2;

		private const int StateRecover = 3;

		private const int StateCoil = 4;

		private const int StateBurrow = 5;

		private const int StateBurst = 6;

		private const int StatePatrol = 7;

		private const int StatePursuit = 8;

		public const float ArenaRadius = 1100f;

		private const float ArenaExitMargin = 180f;

		private const float ArenaReturnMargin = 220f;

		private const int ArenaExitDebounce = 10;

		private const int PatrolDuration = 300;

		private const float PatrolAngularSpeed = 0.006f;

		private const float PatrolRadiusFactor = 0.55f;

		private const int VolleyInterval = 336;

		private const float VolleyMinIntervalFactor = 0.5f;

		private const int VolleyWindupTime = 30;

		private const float PursuitMinSpeed = 32f;

		private const float PursuitMaxSpeed = 56f;

		private const float PursuitSpeedPerDistance = 0.085f;

		private const float PursuitTurnRate = 6f;

		private const int CircleDuration = 110;

		private const float CircleRadius = 330f;

		private const float CircleSpeed = 15f;

		private const float CircleTurnRate = 5.5f;

		private const int TelegraphTime = 38;

		private const float TelegraphRadius = 165f;

		private const float TelegraphSpin = 0.055f;

		private const float TelegraphSpeed = 15f;

		private const float TelegraphAimTurnRate = 2.2f;

		private const int TelegraphWarnLength = 620;

		private const float TelegraphWarnWidth = 30f;

		private const float TelegraphWarnStart = 70f;

		private const int DashTime = 46;

		private const int DashRampFrames = 7;

		private const float DashEntryTurnRate = 24f;

		private const float DashSpeed = 22f;

		private const float DashTurnRate = 0.45f;

		private const int RecoverTime = 45;

		private const float RecoverSpeed = 6f;

		private const float RecoverTurnRate = 2.2f;

		private const int CoilRiseTime = 40;

		private const int CoilTightenTime = 135;

		private const int CoilReleaseTime = 34;

		private const float CoilRiseHeight = 430f;

		private const float CoilRiseSpeed = 9f;

		private const float CoilStartRadius = 440f;

		private const float CoilEndRadius = 180f;

		private const float CoilSpinBase = 0.012f;

		private const float CoilSpinMax = 0.028f;

		private const float CoilReleaseSpeed = 10f;

		private const float CoilReleaseTurnRate = 9f;

		private const int BurrowSinkTime = 38;

		private const int BurrowAimTime = 38;

		private const int BurstTime = 34;

		private const float BurrowDepth = 620f;

		private const float BurrowSinkSpeed = 9f;

		private const float BurrowTrackSpeed = 8f;

		private const float BurstSpeed = 10f;

		private const float PointBlankRange = 200f;

		private const float PassThroughDistance = 420f;

		private const int DeathCollapseTime = 120;

		private const int DeathSilenceTime = 45;

		private const int DeathBlastTime = 45;

		private const int DeathScatterTime = 95;

		private const int DeathTotalTime = 305;

		private const int DeathFlashTime = 24;

		private static readonly int[] VariantPattern = new int[6] { 2, 2, 2, 3, 1, 2 };

		private bool _introDone;

		private int _spawnTimer;

		private int _currentState;

		private int _stateTimer;

		private int _cycleStep;

		private int _dashesLeft;

		private int _playerDeathCount;

		private bool _playerWasAlive = true;

		private float _hpRatio = 1f;

		private int _phase = 1;

		private float _orbitAngle;

		private float _spinDir = 1f;

		private Vector2 _introTarget;

		private Vector2 _dashDir;

		private float _dashSpeed;

		private Vector2 _arenaCenter;

		private bool _arenaSet;

		private bool _arenaReady;

		private int _outsideTimer;

		private int _volleyTimer;

		private bool _dying;

		private int _deathTimer;

		private Vector2 _deathCore;

		private static Asset<Texture2D> _starTexture;

		private readonly Vector2[] _trail = new Vector2[1024];

		private readonly Vector2[] _samplePosition = new Vector2[44];

		private readonly Vector2[] _sampleForward = new Vector2[44];

		private int _trailNewest;

		private int _trailCount;

		private Vector2 _trailLastRecorded;

		private bool _hasTrail;

		private bool _samplesReady;

		public override int BodyType => ModContent.NPCType<StellarDestroyerBody>();

		public override int TailType => ModContent.NPCType<StellarDestroyerTail>();

		public override bool HasCustomBodySegments => true;

		public override int MaxDistanceForUsingTileCollision => 4000;

		public override string Texture => "TheStarGodSword/Content/NPCs/StellarSuperWormHead";

		public bool IsCoiling
		{
			get
			{
				if (_currentState == 4 && _stateTimer >= 40)
				{
					return _stateTimer < 175;
				}
				return false;
			}
		}

		public Vector2 ArenaCenter => _arenaCenter;

		public bool ArenaReady => _arenaReady;

		public int CurrentVolleyInterval
		{
			get
			{
				float amount = ((base.NPC.lifeMax > 0) ? MathHelper.Clamp((float)base.NPC.life / (float)base.NPC.lifeMax, 0f, 1f) : 0f);
				float num = MathHelper.Lerp(0.5f, 1f, amount);
				int val = (int)(336f * num);
				return Math.Max(60, val);
			}
		}

		public float VolleyWindup
		{
			get
			{
				if (_dying)
				{
					return 0f;
				}
				int num = CurrentVolleyInterval - 30;
				if (_volleyTimer < num)
				{
					return 0f;
				}
				return (float)(_volleyTimer - num) / 30f;
			}
		}

		public bool VolleyFiring
		{
			get
			{
				if (_introDone && !_dying)
				{
					return _volleyTimer == 0;
				}
				return false;
			}
		}

		public bool DeathSequenceActive => _dying;

		public Vector2 DeathCore => _deathCore;

		public float DeathCollapseProgress
		{
			get
			{
				if (_dying)
				{
					return MathHelper.Clamp((float)_deathTimer / 120f, 0f, 1f);
				}
				return 0f;
			}
		}

		public float DeathScatterProgress
		{
			get
			{
				if (_dying)
				{
					return MathHelper.Clamp((float)(_deathTimer - 120 - 45 - 45) / 95f, 0f, 1f);
				}
				return 0f;
			}
		}

		public float DeathDim
		{
			get
			{
				if (!_dying)
				{
					return 1f;
				}
				if (_deathTimer < 120)
				{
					return MathHelper.Lerp(1f, 0.5f, (float)_deathTimer / 120f);
				}
				if (_deathTimer < 165)
				{
					return MathHelper.Lerp(0.5f, 0.12f, (float)(_deathTimer - 120) / 45f);
				}
				return 1f;
			}
		}

		public float DeathAlpha
		{
			get
			{
				if (!_dying)
				{
					return 1f;
				}
				int num = _deathTimer - 165;
				if (num < 0)
				{
					return 1f;
				}
				if (num < 45)
				{
					return MathHelper.Clamp(((float)num / 45f - 0.65f) / 0.35f, 0f, 1f);
				}
				return 1f - DeathScatterProgress;
			}
		}

		private float SpeedMultiplier => _phase switch
		{
			1 => 1f, 
			2 => 1.08f, 
			_ => 1.18f, 
		};

		private int DashesPerCycle => _phase switch
		{
			1 => 1, 
			2 => 2, 
			_ => 3, 
		};

		public static int VariantAtIndex(int index)
		{
			return VariantPattern[index % VariantPattern.Length];
		}

		public override void SetStaticDefaults()
		{
			NPCID.Sets.BossBestiaryPriority.Add(base.Type);
			NPCID.Sets.NPCBestiaryDrawModifiers nPCBestiaryDrawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers();
			nPCBestiaryDrawModifiers.PortraitScale = 1.5f;
			nPCBestiaryDrawModifiers.PortraitPositionYOverride = 0f;
			NPCID.Sets.NPCBestiaryDrawModifiers value = nPCBestiaryDrawModifiers;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(base.Type, value);
			NPCID.Sets.RespawnEnemyID[base.Type] = base.Type;
			_starTexture = ModContent.Request<Texture2D>("TheStarGodSword/Content/Projectiles/Magic/StarRodStar");
		}

		public override void SetDefaults()
		{
			base.NPC.width = 50;
			base.NPC.height = 50;
			base.NPC.scale = 3f;
			base.NPC.damage = 360;
			base.NPC.defense = 90;
			base.NPC.lifeMax = 1500000;
			base.NPC.knockBackResist = 0f;
			base.NPC.value = Item.buyPrice(2, 10);
			base.NPC.boss = true;
			base.NPC.lavaImmune = true;
			base.NPC.noGravity = true;
			base.NPC.noTileCollide = true;
			base.NPC.HitSound = SoundID.NPCHit4;
			base.NPC.DeathSound = SoundID.NPCDeath14;
			base.NPC.aiStyle = -1;
			base.Music = 12;
			base.NPC.netAlways = true;
			base.CanFly = true;
		}

		public override bool CheckActive()
		{
			return false;
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
		{
			base.NPC.lifeMax = 1500000;
			base.NPC.damage = 360;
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
			base.NPC.damage = (int)((float)base.NPC.damage * num);
		}

		public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
		{
			modifiers.FinalDamage *= 1f;
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (_dying)
			{
				DrawSupernova(spriteBatch, screenPos);
				return false;
			}
			DrawDashWarning(spriteBatch, screenPos);
			DestroyerDraw.DrawSegment(spriteBatch, screenPos, drawColor, TextureAssets.Npc[base.Type].Value, base.NPC);
			return false;
		}

		private void DrawDashWarning(SpriteBatch spriteBatch, Vector2 screenPos)
		{
			if (_introDone && _currentState == 1)
			{
				Texture2D value = TextureAssets.MagicPixel.Value;
				float num = MathHelper.Clamp((float)_stateTimer / 38f, 0f, 1f);
				Vector2 vector = _dashDir.SafeNormalize(-Vector2.UnitY);
				float rotation = vector.ToRotation() - (float)Math.PI / 2f;
				Vector2 origin = new Vector2(0.5f, 0f);
				Vector2 position = base.NPC.Center - screenPos + vector * 70f;
				spriteBatch.Draw(value, position, null, new Color(255, 90, 60) * (0.05f + num * 0.1f), rotation, origin, new Vector2(30f, 620f), SpriteEffects.None, 0f);
				float num2 = 2f + num * 5f;
				spriteBatch.Draw(value, position, null, new Color(255, 210, 60) * (0.1f + num * 0.3f), rotation, origin, new Vector2(num2, 620f), SpriteEffects.None, 0f);
				if (num > 0.35f)
				{
					float num3 = (num - 0.35f) / 0.65f;
					spriteBatch.Draw(value, position, null, new Color(255, 250, 230) * (num3 * 0.55f), rotation, origin, new Vector2(Math.Max(1.5f, num2 * 0.35f), 620f), SpriteEffects.None, 0f);
				}
			}
		}

		public override void Init()
		{
			base.MinSegmentLength = 43;
			base.MaxSegmentLength = 43;
			base.MoveSpeed = 0f;
			base.Acceleration = 0f;
			base.NPC.dontTakeDamage = true;
			base.NPC.realLife = -1;
			if (base.NPC.ai[0] > 0f)
			{
				_introDone = true;
				_spawnTimer = 150;
				base.NPC.dontTakeDamage = false;
				return;
			}
			base.NPC.TargetClosest();
			if (base.NPC.HasValidTarget && Main.player[base.NPC.target].active)
			{
				base.NPC.Center = Main.player[base.NPC.target].Center + new Vector2(0f, 900f);
			}
		}

		public override int SpawnBodySegments(int segmentCount)
		{
			int num = base.NPC.whoAmI;
			IEntitySource source_FromAI = base.NPC.GetSource_FromAI();
			base.NPC.realLife = -1;
			for (int i = 0; i < 42; i++)
			{
				int num2 = num;
				num = NPC.NewNPC(source_FromAI, (int)base.NPC.Center.X, (int)base.NPC.Center.Y, BodyType, base.NPC.whoAmI, 0f, num2, VariantAtIndex(i), i + 1);
				if (num < 0 || num >= Main.maxNPCs)
				{
					return num2;
				}
				NPC obj = Main.npc[num];
				obj.realLife = base.NPC.whoAmI;
				obj.timeLeft = 999999;
				Main.npc[num2].ai[0] = num;
			}
			return num;
		}

		public override void SendExtraAI(BinaryWriter writer)
		{
			writer.Write(_introDone);
			writer.Write(_spawnTimer);
			writer.Write(_currentState);
			writer.Write(_stateTimer);
			writer.Write(_cycleStep);
			writer.Write(_dashesLeft);
			writer.Write(_playerDeathCount);
			writer.Write(_playerWasAlive);
			writer.Write(_orbitAngle);
			writer.Write(_spinDir);
			writer.Write(_introTarget.X);
			writer.Write(_introTarget.Y);
			writer.Write(_dashDir.X);
			writer.Write(_dashDir.Y);
			writer.Write(_dying);
		}

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			_introDone = reader.ReadBoolean();
			_spawnTimer = reader.ReadInt32();
			_currentState = reader.ReadInt32();
			_stateTimer = reader.ReadInt32();
			_cycleStep = reader.ReadInt32();
			_dashesLeft = reader.ReadInt32();
			_playerDeathCount = reader.ReadInt32();
			_playerWasAlive = reader.ReadBoolean();
			_orbitAngle = reader.ReadSingle();
			_spinDir = reader.ReadSingle();
			_introTarget.X = reader.ReadSingle();
			_introTarget.Y = reader.ReadSingle();
			_dashDir.X = reader.ReadSingle();
			_dashDir.Y = reader.ReadSingle();
			if (reader.ReadBoolean() && !_dying)
			{
				BeginDeath();
				base.NPC.life = 1;
			}
		}

		public override void AI()
		{
			if (_dying)
			{
				UpdateDeathSequence();
				return;
			}
			UpdateAI();
			RecordTrailPoint();
			UpdateTrailSamples();
			AlignHeadToChain();
		}

		public override bool CheckDead()
		{
			if (!_dying)
			{
				BeginDeath();
				base.NPC.life = 1;
				return false;
			}
			if (_deathTimer >= 305)
			{
				base.NPC.life = 0;
				return true;
			}
			base.NPC.life = 1;
			return false;
		}

		private void RecordTrailPoint()
		{
			Vector2 vector = base.NPC.Center + base.NPC.velocity;
			if (!_hasTrail)
			{
				_hasTrail = true;
				_trail[0] = vector;
				_trailNewest = 0;
				_trailCount = 1;
				_trailLastRecorded = vector;
			}
			else if (!(Vector2.DistanceSquared(vector, _trailLastRecorded) < 36f))
			{
				_trailNewest = (_trailNewest + 1) % 1024;
				_trail[_trailNewest] = vector;
				_trailLastRecorded = vector;
				if (_trailCount < 1024)
				{
					_trailCount++;
				}
			}
		}

		private void UpdateTrailSamples()
		{
			_samplesReady = false;
			if (!_hasTrail || _trailCount < 1)
			{
				return;
			}
			float num = 104f;
			_samplePosition[0] = _trail[_trailNewest];
			_samplesReady = true;
			float num2 = 0f;
			float num3 = num;
			int i = 1;
			int num4 = _trailNewest;
			Vector2 vector = _trail[_trailNewest];
			Vector2 vector2 = -base.NPC.velocity.SafeNormalize(-Vector2.UnitY);
			for (int j = 1; j < _trailCount; j++)
			{
				if (i >= 44)
				{
					break;
				}
				int num5 = num4 - 1;
				if (num5 < 0)
				{
					num5 += 1024;
				}
				Vector2 vector3 = _trail[num5];
				Vector2 vector4 = vector3 - vector;
				float num6 = vector4.Length();
				if (num6 > 0.0001f)
				{
					vector2 = vector4 / num6;
					while (i < 44 && num2 + num6 >= num3)
					{
						float amount = (num3 - num2) / num6;
						_samplePosition[i] = Vector2.Lerp(vector, vector3, amount);
						i++;
						num3 += num;
					}
					num2 += num6;
				}
				vector = vector3;
				num4 = num5;
			}
			for (; i < 44; i++)
			{
				_samplePosition[i] = _samplePosition[i - 1] + vector2 * num;
			}
			for (int k = 0; k < 44; k++)
			{
				Vector2 obj = ((k == 0) ? _samplePosition[0] : _samplePosition[k - 1]);
				Vector2 vector5 = ((k == 43) ? _samplePosition[k] : _samplePosition[k + 1]);
				Vector2 value = obj - vector5;
				_sampleForward[k] = ((value.LengthSquared() > 0.01f) ? Vector2.Normalize(value) : base.NPC.velocity.SafeNormalize(-Vector2.UnitY));
			}
		}

		public bool TryGetTrailPose(int index, out Vector2 position, out Vector2 forward)
		{
			position = base.NPC.Center;
			forward = base.NPC.velocity.SafeNormalize(-Vector2.UnitY);
			if (!_samplesReady || index < 0 || index >= 44)
			{
				return false;
			}
			position = _samplePosition[index];
			forward = _sampleForward[index];
			return true;
		}

		private void AlignHeadToChain()
		{
			if (base.NPC.active && TryGetTrailPose(0, out var _, out var forward))
			{
				base.NPC.rotation = forward.ToRotation() + (float)Math.PI / 2f;
			}
		}

		private void UpdateAI()
		{
			base.NPC.timeLeft = 999999;
			base.MoveSpeed = 0f;
			base.Acceleration = 0f;
			Player player = Main.player[base.NPC.target];
			if (player == null || !player.active || player.dead)
			{
				if (player != null && player.dead && _playerWasAlive && _introDone)
				{
					_playerDeathCount++;
					_playerWasAlive = false;
					base.NPC.netUpdate = true;
				}
				if (_playerDeathCount >= 5)
				{
					DespawnAll(showMessage: true);
					return;
				}
				base.NPC.velocity.Y -= 8f;
				base.NPC.velocity *= 0.95f;
				base.ForcedTargetPosition = base.NPC.Center;
				base.NPC.TargetClosest();
				return;
			}
			_playerWasAlive = true;
			base.NPC.TargetClosest();
			float num = Vector2.Distance(base.NPC.Center, player.Center);
			if (num > 9000f)
			{
				DespawnAll(showMessage: true);
				return;
			}
			if (!_introDone)
			{
				RunIntro(player);
				return;
			}
			SetInvincible(invincible: false);
			if (_currentState != 8 && ++_volleyTimer >= CurrentVolleyInterval)
			{
				_volleyTimer = 0;
			}
			if (num > 4000f)
			{
				float speed = Math.Min(num * 0.018f, 44f);
				SteerTowards(player.Center, speed, 6f);
			}
			else
			{
				RunCombat(player);
			}
		}

		private void SetInvincible(bool invincible)
		{
			base.NPC.dontTakeDamage = invincible;
			int num = ModContent.NPCType<StellarDestroyerRingHead>();
			int num2 = ModContent.NPCType<StellarDestroyerRingSegment>();
			ActiveEntityIterator<NPC>.Enumerator enumerator = Main.ActiveNPCs.GetEnumerator();
			while (enumerator.MoveNext())
			{
				NPC current = enumerator.Current;
				if (current.realLife == base.NPC.whoAmI && current.type != num && current.type != num2)
				{
					current.dontTakeDamage = invincible;
				}
			}
		}

		private void RunIntro(Player player)
		{
			_spawnTimer++;
			SetInvincible(invincible: true);
			if (_spawnTimer == 1)
			{
				_introTarget = player.Center + new Vector2(0f, -320f);
				SoundEngine.PlaySound(in SoundID.Roar, player.Center);
				if (Main.netMode != 2)
				{
					Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarDestroyerAwakened"), new Color(255, 210, 90));
				}
				base.NPC.netUpdate = true;
			}
			bool flag = _spawnTimer < 100;
			SteerTowards(_introTarget, flag ? 34f : 9f, flag ? 5f : 3f);
			if (Main.netMode != 2 && _spawnTimer % 3 == 0)
			{
				SafeDust.Spawn(base.NPC.Center + Main.rand.NextVector2Circular(60f, 60f), 228, -Vector2.UnitY * Main.rand.NextFloat(3f, 8f), 130, 1.8f);
			}
			if (_spawnTimer >= 150)
			{
				_introDone = true;
				SetInvincible(invincible: false);
				if (!_arenaSet)
				{
					_arenaCenter = player.Center;
					_arenaSet = true;
				}
				_arenaReady = true;
				_spinDir = (Main.rand.NextBool() ? 1f : (-1f));
				SpawnRingWorm();
				SetState(7, player);
			}
		}

		private void RunCombat(Player player)
		{
			_hpRatio = (float)base.NPC.life / (float)base.NPC.lifeMax;
			_phase = ((_hpRatio >= 0.7f) ? 1 : ((_hpRatio >= 0.35f) ? 2 : 3));
			_stateTimer++;
			UpdateArenaTransition(player);
			switch (_currentState)
			{
			case 0:
				UpdateCircle(player);
				break;
			case 1:
				UpdateTelegraph(player);
				break;
			case 2:
				UpdateDash(player);
				break;
			case 3:
				UpdateRecover(player);
				break;
			case 4:
				UpdateCoil(player);
				break;
			case 5:
				UpdateBurrow(player);
				break;
			case 7:
				UpdatePatrol(player);
				break;
			case 8:
				UpdatePursuit(player);
				break;
			default:
				UpdateBurst(player);
				break;
			}
		}

		private void SetState(int state, Player player)
		{
			_currentState = state;
			_stateTimer = 0;
			base.NPC.netUpdate = true;
			switch (state)
			{
			case 0:
				_orbitAngle = (base.NPC.Center - player.Center).ToRotation();
				break;
			case 1:
				_dashDir = (player.Center + player.velocity * 24f - base.NPC.Center).SafeNormalize(Vector2.UnitY);
				_orbitAngle = (base.NPC.Center - player.Center).ToRotation();
				break;
			case 7:
				_orbitAngle = (base.NPC.Center - _arenaCenter).ToRotation();
				break;
			case 2:
				_dashSpeed = base.NPC.velocity.Length();
				break;
			case 4:
				_orbitAngle = (base.NPC.Center - player.Center).ToRotation();
				_spinDir = (Main.rand.NextBool() ? 1f : (-1f));
				break;
			case 6:
				_dashDir = (player.Center - base.NPC.Center).SafeNormalize(-Vector2.UnitY);
				if (Main.netMode != 2)
				{
					for (int i = 0; i < 24; i++)
					{
						float f = (float)Math.PI * 2f * (float)i / 24f;
						SafeDust.Spawn(base.NPC.Center + f.ToRotationVector2() * 40f, 228, f.ToRotationVector2() * Main.rand.NextFloat(4f, 9f), 120, 2f);
					}
				}
				SoundEngine.PlaySound(in SoundID.Roar, base.NPC.Center);
				break;
			case 3:
			case 5:
			case 8:
				break;
			}
		}

		private void UpdateCircle(Player player)
		{
			_orbitAngle += 0.022f * _spinDir;
			Vector2 target = player.Center + _orbitAngle.ToRotationVector2() * 330f;
			SteerTowards(ApplyPointBlankRule(player, target), 15f * SpeedMultiplier, 5.5f);
			SpawnTrailDust(3);
			if (_stateTimer >= 110)
			{
				SetState(1, player);
			}
		}

		private void UpdateTelegraph(Player player)
		{
			float amount = (float)_stateTimer / 38f;
			float num = MathHelper.Lerp(247.5f, 165f, amount);
			_orbitAngle += 0.055f * _spinDir * SpeedMultiplier;
			Vector2 target = player.Center + _orbitAngle.ToRotationVector2() * num;
			SteerTowards(ApplyPointBlankRule(player, target), 15f * SpeedMultiplier, 8f);
			float value = MathHelper.WrapAngle((player.Center + player.velocity * 18f - base.NPC.Center).SafeNormalize(_dashDir).ToRotation() - _dashDir.ToRotation());
			float num2 = MathHelper.ToRadians(2.2f);
			_dashDir = _dashDir.RotatedBy(MathHelper.Clamp(value, 0f - num2, num2));
			if (Main.netMode != 2 && _stateTimer % 4 == 0)
			{
				for (float num3 = 60f; num3 < 260f; num3 += 50f)
				{
					SafeDust.Spawn(base.NPC.Center + _dashDir * num3, 228, _dashDir * 0.6f, 150, 1.8f);
				}
			}
			if (_stateTimer == 1)
			{
				SoundEngine.PlaySound(in SoundID.Item71, base.NPC.Center);
			}
			if (_stateTimer >= 38)
			{
				SetState(2, player);
			}
		}

		private void UpdateDash(Player player)
		{
			Vector2 vector = base.NPC.velocity.SafeNormalize(_dashDir);
			bool flag = _stateTimer <= 7;
			float num = MathHelper.ToRadians(flag ? 24f : (0.45f * ((_phase >= 3) ? 1.6f : 1f)));
			float value = MathHelper.WrapAngle((flag ? _dashDir : (player.Center - base.NPC.Center).SafeNormalize(_dashDir)).ToRotation() - vector.ToRotation());
			_dashDir = vector.RotatedBy(MathHelper.Clamp(value, 0f - num, num));
			float num2 = 22f * SpeedMultiplier;
			_dashSpeed = (flag ? MathHelper.Lerp(_dashSpeed, num2, 0.28f) : num2);
			base.NPC.velocity = _dashDir * _dashSpeed;
			SpawnTrailDust(2);
			if (_stateTimer >= 46)
			{
				if (_dashesLeft > 0)
				{
					_dashesLeft--;
					SetState(1, player);
				}
				else
				{
					SetState(3, player);
				}
			}
		}

		private void UpdateRecover(Player player)
		{
			Vector2 vector = (base.NPC.Center - player.Center).SafeNormalize(-Vector2.UnitY);
			Vector2 target = player.Center + vector * 330f;
			SteerTowards(ApplyPointBlankRule(player, target), 6f, 2.2f);
			if (_stateTimer >= 45)
			{
				AdvanceFromRecover(player);
			}
		}

		private void AdvanceFromRecover(Player player)
		{
			SetState(7, player);
		}

		private void UpdateCoil(Player player)
		{
			int num = 40;
			int num2 = 175;
			if (_stateTimer < num)
			{
				SteerTowards(player.Center + new Vector2(0f, -430f), 9f, 4f);
				if (Main.netMode != 2 && _stateTimer % 2 == 0)
				{
					Vector2 vector = player.Center + Main.rand.NextVector2Circular(380f, 380f);
					SafeDust.Spawn(vector, 228, (player.Center - vector).SafeNormalize(Vector2.Zero) * 3.2f, 150, 1.7f);
				}
				return;
			}
			if (_stateTimer < num2)
			{
				float amount = (float)(_stateTimer - num) / 135f;
				float num3 = MathHelper.Lerp(440f, 180f, amount);
				float num4 = MathHelper.Lerp(0.012f, 0.028f, amount) * SpeedMultiplier;
				_orbitAngle += num4 * _spinDir;
				Vector2 vector2 = player.Center + _orbitAngle.ToRotationVector2() * num3;
				float speed = num3 * num4 + 3f;
				SteerTowards(vector2, speed, 12f);
				if (Main.netMode != 2 && Main.rand.NextBool(2))
				{
					SafeDust.Spawn(vector2 + Main.rand.NextVector2Circular(30f, 30f), 292, Vector2.Zero, 110, 1.4f);
				}
				return;
			}
			Vector2 vector3 = (base.NPC.Center - player.Center).SafeNormalize(-Vector2.UnitY);
			if (_stateTimer == num2)
			{
				_dashDir = base.NPC.velocity.SafeNormalize(vector3);
			}
			float value = MathHelper.WrapAngle(vector3.ToRotation() - _dashDir.ToRotation());
			float num5 = MathHelper.ToRadians(9f);
			_dashDir = _dashDir.RotatedBy(MathHelper.Clamp(value, 0f - num5, num5));
			float num6 = MathHelper.Lerp(base.NPC.velocity.Length(), 10f, 0.22f);
			base.NPC.velocity = _dashDir * num6;
			if (_stateTimer >= num2 + 34)
			{
				SetState(3, player);
			}
		}

		private void UpdateBurrow(Player player)
		{
			Vector2 target = new Vector2(player.Center.X, player.Center.Y + 620f);
			if (_stateTimer < 38)
			{
				SteerTowards(target, 9f, 6f);
				if (_stateTimer == 1)
				{
					SoundEngine.PlaySound(in SoundID.WormDig, base.NPC.Center);
				}
				if (Main.netMode != 2 && _stateTimer % 3 == 0)
				{
					SafeDust.Spawn(base.NPC.Center + Main.rand.NextVector2Circular(60f, 60f), 228, -Vector2.UnitY * 2f, 130, 1.6f);
				}
				return;
			}
			SteerTowards(target, 8f, 6f);
			if (Main.netMode != 2 && _stateTimer % 2 == 0)
			{
				float amount = (float)(_stateTimer - 38) / 38f;
				float num = MathHelper.Lerp(150f, 40f, amount);
				Vector2 vector = player.Center + new Vector2(0f, (float)player.height * 0.5f);
				for (int i = 0; i < 18; i++)
				{
					Vector2 vector2 = ((float)Math.PI * 2f * (float)i / 18f + (float)Main.GameUpdateCount * 0.03f).ToRotationVector2();
					SafeDust.Spawn(vector + vector2 * num, 228, Vector2.Zero, 100, 2.1f);
					SafeDust.Spawn(vector + vector2 * num * 0.55f, 292, Vector2.Zero, 110, 1.6f);
				}
			}
			if (_stateTimer >= 76)
			{
				SetState(6, player);
			}
		}

		private void UpdateBurst(Player player)
		{
			base.NPC.velocity = Vector2.Lerp(base.NPC.velocity, _dashDir * 10f * SpeedMultiplier, 0.3f);
			if (Main.netMode != 2 && _stateTimer % 2 == 0)
			{
				SafeDust.Spawn(base.NPC.Center - _dashDir * 40f + Main.rand.NextVector2Circular(30f, 30f), 292, -_dashDir * 5f, 100, 1.8f);
			}
			if (_stateTimer >= 34)
			{
				SetState(3, player);
			}
		}

		private void SteerTowards(Vector2 target, float speed, float turnRateDegPerTick)
		{
			Vector2 vector = (target - base.NPC.Center).SafeNormalize(Vector2.Zero);
			if (!(vector == Vector2.Zero))
			{
				float num = base.NPC.velocity.Length();
				Vector2 v = ((num < 0.5f) ? vector : (base.NPC.velocity / num));
				float value = MathHelper.WrapAngle(vector.ToRotation() - v.ToRotation());
				float num2 = MathHelper.ToRadians(turnRateDegPerTick);
				float num3 = MathHelper.Clamp(value, 0f - num2, num2);
				float f = v.ToRotation() + num3;
				float num4 = MathHelper.Lerp(num, speed, 0.09f);
				base.NPC.velocity = f.ToRotationVector2() * num4;
			}
		}

		private Vector2 ApplyPointBlankRule(Player player, Vector2 target)
		{
			float num = Vector2.Distance(base.NPC.Center, player.Center);
			float num2 = 1f - MathHelper.Clamp(num / 200f, 0f, 1f);
			if (num2 <= 0f)
			{
				return target;
			}
			Vector2 vector = base.NPC.velocity.SafeNormalize(Vector2.Zero);
			if (vector == Vector2.Zero)
			{
				vector = (base.NPC.Center - player.Center).SafeNormalize(-Vector2.UnitY);
			}
			Vector2 value = player.Center + vector * 420f;
			return Vector2.Lerp(target, value, num2 * 0.85f);
		}

		private void SpawnTrailDust(int interval)
		{
			if (Main.netMode != 2 && _stateTimer % interval == 0)
			{
				SafeDust.Spawn(base.NPC.Center - base.NPC.velocity.SafeNormalize(Vector2.Zero) * 45f + Main.rand.NextVector2Circular(18f, 18f), 292, -base.NPC.velocity * 0.08f, 100, 1.6f);
			}
		}

		public static int GetProjectileDamage(int finalDamage)
		{
			float num = 1f;
			if (Main.getGoodWorld)
			{
				num = 4f;
			}
			else if (Main.masterMode)
			{
				num = 3f;
			}
			else if (Main.expertMode)
			{
				num = 2f;
			}
			return Math.Max(1, (int)((float)finalDamage / num * 1.6f));
		}

		private void SpawnRingWorm()
		{
			if (Main.netMode != 1)
			{
				float num = -(float)Math.PI / 2f;
				Vector2 vector = _arenaCenter + num.ToRotationVector2() * 1100f;
				int num2 = NPC.NewNPC(base.NPC.GetSource_FromAI(), (int)vector.X, (int)vector.Y, ModContent.NPCType<StellarDestroyerRingHead>(), base.NPC.whoAmI, 0f, num, _spinDir, num);
				if (num2 >= 0 && num2 < Main.maxNPCs)
				{
					NPC obj = Main.npc[num2];
					obj.realLife = base.NPC.whoAmI;
					obj.timeLeft = 999999;
				}
			}
		}

		private void UpdateArenaTransition(Player player)
		{
			if (_arenaSet && _arenaReady)
			{
				float num = Vector2.Distance(player.Center, _arenaCenter);
				if (num > 1280f)
				{
					_outsideTimer++;
				}
				else if (num < 880f)
				{
					_outsideTimer = 0;
				}
				bool flag = _outsideTimer >= 10;
				if (flag && _currentState != 8)
				{
					SetState(8, player);
				}
				else if (!flag && _currentState == 8)
				{
					SetState(7, player);
				}
			}
		}

		private void UpdatePatrol(Player player)
		{
			float num = 0.006f * SpeedMultiplier;
			_orbitAngle += num * _spinDir;
			float num2 = 605f;
			Vector2 target = _arenaCenter + _orbitAngle.ToRotationVector2() * num2;
			SteerTowards(target, num2 * num + 3f, 7f);
			SpawnTrailDust(4);
			if (_stateTimer >= 300)
			{
				_cycleStep++;
				if (_phase >= 2 && _cycleStep % 2 == 0)
				{
					SetState(5, player);
				}
				else
				{
					SetState(4, player);
				}
			}
		}

		private void UpdatePursuit(Player player)
		{
			float speed = MathHelper.Clamp(Vector2.Distance(base.NPC.Center, player.Center) * 0.085f, 32f, 56f);
			Vector2 target = player.Center + player.velocity * 20f;
			SteerTowards(target, speed, 6f);
			SpawnTrailDust(1);
			if (Main.netMode != 2 && _stateTimer % 25 == 0)
			{
				SoundEngine.PlaySound(in SoundID.WormDig, base.NPC.Center);
			}
		}

		private void BeginDeath()
		{
			_dying = true;
			_deathTimer = 0;
			_deathCore = base.NPC.Center;
			_introDone = false;
			_volleyTimer = 0;
			base.NPC.velocity = Vector2.Zero;
			base.NPC.dontTakeDamage = true;
			base.NPC.damage = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC nPC = Main.npc[i];
				if (nPC.active && (i == base.NPC.whoAmI || nPC.realLife == base.NPC.whoAmI))
				{
					nPC.dontTakeDamage = true;
					nPC.damage = 0;
				}
			}
			if (Main.netMode != 2)
			{
				SoundEngine.PlaySound(in SoundID.Roar, base.NPC.Center);
			}
		}

		private void UpdateDeathSequence()
		{
			_deathTimer++;
			int num = 120;
			int num2 = 165;
			base.NPC.Center = _deathCore + new Vector2(0f, (float)Math.Sin((float)_deathTimer * 0.06f) * 5f);
			base.NPC.velocity = Vector2.Zero;
			base.NPC.rotation += 0.02f + DeathCollapseProgress * 0.3f;
			Lighting.AddLight(base.NPC.Center, 1.6f, 1.25f, 0.45f);
			if (_deathTimer < num && Main.netMode != 2 && _deathTimer % 2 == 0)
			{
				for (int i = 0; i < 3; i++)
				{
					float f = Main.rand.NextFloat((float)Math.PI * 2f);
					float num3 = MathHelper.Lerp(700f, 90f, DeathCollapseProgress) * Main.rand.NextFloat(0.6f, 1.4f);
					Vector2 vector = base.NPC.Center + f.ToRotationVector2() * num3;
					SafeDust.Spawn(vector, 292, (base.NPC.Center - vector) * 0.05f, 120, 1.7f);
				}
			}
			if (_deathTimer == num2)
			{
				Detonate();
			}
			if (_deathTimer > num2 && (_deathTimer - num2) % 3 == 0)
			{
				SpawnShockRing((float)(_deathTimer - num2) / 140f);
			}
			if (_deathTimer >= 305)
			{
				base.NPC.life = 0;
				base.NPC.dontTakeDamage = false;
				base.NPC.checkDead();
			}
		}

		private void Detonate()
		{
			if (Main.netMode != 2)
			{
				SoundEngine.PlaySound(in SoundID.Item14, base.NPC.Center);
				SoundEngine.PlaySound(in SoundID.Roar, base.NPC.Center);
				PunchCameraModifier modifier = new PunchCameraModifier(base.NPC.Center, Vector2.UnitY, 24f, 14f, 46, 2200f, "StellarDestroyerNova");
				Main.instance.CameraModifiers.Add(modifier);
			}
		}

		private void SpawnShockRing(float progress)
		{
			if (Main.netMode != 2)
			{
				float num = MathHelper.Lerp(70f, 1700f, progress);
				for (int i = 0; i < 40; i++)
				{
					Vector2 vector = ((float)Math.PI * 2f * (float)i / 40f).ToRotationVector2();
					SafeDust.Spawn(base.NPC.Center + vector * num, (i % 3 == 0) ? 228 : 292, vector * 2.6f, 100, 2f);
				}
				float num2 = 1f - progress;
				Lighting.AddLight(base.NPC.Center, 3.2f * num2, 2.5f * num2, 1.1f * num2);
			}
		}

		private void DrawSupernova(SpriteBatch spriteBatch, Vector2 screenPos)
		{
			if (_starTexture == null || !_starTexture.IsLoaded)
			{
				return;
			}
			Texture2D value = _starTexture.Value;
			Vector2 origin = value.Size() / 2f;
			Vector2 position = base.NPC.Center - screenPos;
			int num = 165;
			int num2 = _deathTimer - num;
			if (num2 >= 0 && num2 < 24)
			{
				float num3 = 1f - (float)num2 / 24f;
				Vector2 position2 = new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
				float value2 = (float)Math.Max(Main.screenWidth, Main.screenHeight) * 2.6f;
				spriteBatch.Draw(TextureAssets.MagicPixel.Value, position2, null, Color.White * (num3 * 0.95f), 0f, new Vector2(0.5f, 0.5f), new Vector2(value2), SpriteEffects.None, 0f);
			}
			float num4;
			float num5;
			if (num2 < 0)
			{
				num4 = DeathDim * MathHelper.Lerp(0.45f, 1.7f, DeathCollapseProgress);
				num5 = MathHelper.Lerp(1.6f, 3.4f, DeathCollapseProgress);
			}
			else
			{
				float num6 = MathHelper.Clamp((float)num2 / 140f, 0f, 1f);
				num4 = (1f - num6) * 2.2f;
				num5 = MathHelper.Lerp(12f, 4f, num6);
			}
			if (!(num4 <= 0.02f))
			{
				for (int i = 0; i < 3; i++)
				{
					float num7 = 1f + (float)i * 0.55f;
					float num8 = (0.34f - (float)i * 0.09f) * num4;
					spriteBatch.Draw(value, position, null, new Color(255, 215, 110) * num8, Main.GlobalTimeWrappedHourly * (1.6f + (float)i * 0.8f), origin, num5 * num7, SpriteEffects.None, 0f);
				}
			}
		}

		private void DespawnAll(bool showMessage)
		{
			if (showMessage && Main.netMode != 2)
			{
				Main.NewText(Language.GetTextValue("Mods.TheStarGodSword.Misc.StellarDestroyerLeftBattle"), new Color(180, 190, 255));
			}
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC nPC = Main.npc[i];
				if (nPC.active && (i == base.NPC.whoAmI || nPC.realLife == base.NPC.whoAmI))
				{
					if (i != base.NPC.whoAmI)
					{
						nPC.life = 0;
						nPC.HitEffect();
					}
					nPC.active = false;
					nPC.netUpdate = true;
				}
			}
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot)
		{
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Energy>()));
		}

		public override void OnKill()
		{
			BossTrackingSystem.downedStellarDestroyer = true;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC nPC = Main.npc[i];
				if (nPC.active && i != base.NPC.whoAmI && nPC.realLife == base.NPC.whoAmI)
				{
					nPC.life = 0;
					nPC.HitEffect();
					nPC.active = false;
					nPC.netUpdate = true;
				}
			}
		}
	}
}
