using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using System;

namespace TheStarGodSword.Content.NPCs
{
    /// <summary>
    /// 星星人伪弹幕敌怪 —— 1血+无敌时间，模拟射弹效果。
    /// localAI[1]=模式(0螺旋,1直线,2十字星3D)
    /// 无敌期间 dontTakeDamage=true，结束后一碰即死。
    /// </summary>
    public class StellarBeingMinion : ModNPC
    {
        private int _mode;
        private Vector2 _origin;
        private Vector2 _arenaCenter;
        private float _arenaRadius;
        private float _startAngle;
        private int _baseDamage;
        private float _targetSpeed;       // 目标速度（0=不加速，保持原速）
        private Vector2 _targetDir;       // 目标方向（直线/十字模式）
        private bool _useAccel;           // 是否启用加速
        private const float StartSpeed = 2f;       // 初始速度
        private const int AccelFrames = 45;        // 加速帧数

        public override void SetStaticDefaults()
        {
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }

        public override void SetDefaults()
        {
            NPC.width = 18;
            NPC.height = 18;
            NPC.damage = 160;
            NPC.defense = 0;
            NPC.lifeMax = 1;
            NPC.knockBackResist = 0f;
            NPC.lavaImmune = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
            NPC.timeLeft = 600;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = 1;
            NPC.damage = 160;
            if (Main.getGoodWorld)      NPC.damage = 260;
            else if (Main.masterMode)   NPC.damage = 240;
            else if (Main.expertMode)   NPC.damage = 200;
        }

        public override void AI()
        {
            if (NPC.ai[2] == 0)
            {
                NPC.ai[2] = 1;
                _mode = (int)NPC.localAI[1];
                _origin = NPC.Center;
                _startAngle = NPC.ai[0];
                _arenaCenter = new Vector2(NPC.localAI[2], NPC.localAI[3]);
                _arenaRadius = 960f;
                _baseDamage = NPC.damage;
                // 直线/十字模式：记录目标速度方向，尾杀高速弹幕不加速
                if (_mode == 1 || _mode == 2)
                {
                    _targetSpeed = NPC.velocity.Length();
                    _targetDir = _targetSpeed > 0.1f ? Vector2.Normalize(NPC.velocity) : Vector2.Zero;
                    _useAccel = _targetSpeed < 30f;  // 尾杀速度>=30，不加速
                    if (_targetSpeed < StartSpeed) _targetSpeed = StartSpeed + 1f;
                }
            }

            // 无敌时间：十字全程无敌(>timeLeft)，螺旋/直线3秒
            float invTime = _mode == 2 ? 300f : 180f;
            NPC.dontTakeDamage = NPC.localAI[0] < invTime;

            switch (_mode)
            {
                case 0: SpiralAI(); break;
                case 1: StraightAI(); break;
                case 2: CrossAI(); break;
            }

            NPC.localAI[0]++;

            if (Main.rand.NextBool(3))
                Dust.NewDustPerfect(NPC.Center, DustID.YellowStarDust,
                    -NPC.velocity * 0.3f, 60, default, 1.2f).noGravity = true;

            Lighting.AddLight(NPC.Center, 0.4f, 0.35f, 0.1f);
        }

        private void SpiralAI()
        {
            float traveledDist = Vector2.Distance(NPC.Center, _origin);
            float maxDist = 800f;

            if (traveledDist >= maxDist)
            {
                NPC.StrikeInstantKill();
                return;
            }

            float angle = _startAngle + traveledDist * 0.04f;
            NPC.velocity = angle.ToRotationVector2() * 8f;
            NPC.rotation = angle + MathHelper.PiOver2;
        }

        /// <summary>根据存活帧数计算当前速度（从 StartSpeed 加速到 _targetSpeed）</summary>
        private float CurrentSpeed()
        {
            if (!_useAccel) return _targetSpeed;
            float t = Math.Min(NPC.localAI[0] / (float)AccelFrames, 1f);
            return MathHelper.Lerp(StartSpeed, _targetSpeed, t);
        }

        private void StraightAI()
        {
            float speed = CurrentSpeed();
            float margin = 24f;
            float left = _arenaCenter.X - _arenaRadius + margin;
            float right = _arenaCenter.X + _arenaRadius - margin;
            float top = _arenaCenter.Y - _arenaRadius + margin;
            float bottom = _arenaCenter.Y + _arenaRadius - margin;

            bool bounced = false;
            if (NPC.Center.X < left) { NPC.Center = new Vector2(left, NPC.Center.Y); NPC.velocity.X = Math.Abs(NPC.velocity.X); bounced = true; }
            if (NPC.Center.X > right) { NPC.Center = new Vector2(right, NPC.Center.Y); NPC.velocity.X = -Math.Abs(NPC.velocity.X); bounced = true; }
            if (NPC.Center.Y < top) { NPC.Center = new Vector2(NPC.Center.X, top); NPC.velocity.Y = Math.Abs(NPC.velocity.Y); bounced = true; }
            if (NPC.Center.Y > bottom) { NPC.Center = new Vector2(NPC.Center.X, bottom); NPC.velocity.Y = -Math.Abs(NPC.velocity.Y); bounced = true; }

            if (bounced)
            {
                NPC.ai[3]++;
                for (int i = 0; i < 6; i++)
                    Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame,
                        Main.rand.NextVector2Circular(3f, 3f), 60, default, 1.5f).noGravity = true;
                if (NPC.ai[3] >= 3)
                {
                    NPC.StrikeInstantKill();
                    return;
                }
            }

            if (NPC.velocity.Length() < 1f)
                NPC.velocity = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * speed;
            else
                NPC.velocity = Vector2.Normalize(NPC.velocity) * speed;

            NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver2;
        }

        /// <summary>十字扫射模式：起始慢速，逐渐加速到目标速度</summary>
        private void CrossAI()
        {
            float speed = CurrentSpeed();
            if (_targetDir != Vector2.Zero)
                NPC.velocity = _targetDir * speed;
            NPC.rotation = _targetDir.ToRotation() + MathHelper.PiOver2;
        }

        public override void OnKill()
        {
            for (int i = 0; i < 8; i++)
                Dust.NewDustPerfect(NPC.Center, DustID.GoldFlame,
                    Main.rand.NextVector2Circular(3f, 3f), 60, default, 1.5f).noGravity = true;
        }

        public override bool CheckDead() => true;
    }
}
