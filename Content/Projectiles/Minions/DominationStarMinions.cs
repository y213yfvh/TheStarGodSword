using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Content.DamageClasses;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.Projectiles.Minions
{
    /// <summary>
    /// 统御水晶的两个召唤物（智能撞击星星 / 智能射击星星）以及射击仆从用的星星射弹。
    /// 按 ExampleMod 的做法（Content/Projectiles/Minions/ExampleSimpleMinion.cs 把一个召唤物的相关类塞进同一个文件），
    /// 这三者关系紧密，也放在同一个文件里。
    ///
    /// 两个召唤物都**不是** minion 弹幕（不设 Projectile.minion / minionSlots），所以不占仆从栏；
    /// 它们由 DominationCrystalPlayer 负责补生成，并在"玩家死亡 / 没装统御水晶 / 套装效果不存在"时自我销毁。
    /// 伤害不写死：每帧按玩家**当前手持武器**的面板伤害重算，换武器立刻生效。
    /// </summary>
    public static class DominationMinionHelper
    {
        /// <summary>撞击仆从：伤害 = 玩家手持武器面板伤害 × 该倍率。</summary>
        public const float RamDamageFactor = 0.1f;

        /// <summary>射击仆从的射弹：伤害 = 玩家手持武器面板伤害 × 该倍率。</summary>
        public const float ShootDamageFactor = 0.02f;

        /// <summary>手持召唤系（含召唤混伤）武器时的额外伤害倍率。</summary>
        public const float SummonWeaponMultiplier = 4f;

        /// <summary>伤害保底：相当于手持一把基础伤害 60 的非召唤武器。</summary>
        public const float WeaponDamageFloor = 60f;

        /// <summary>手持的武器是否属于召唤系：召唤 / 鞭子(SummonMeleeSpeed) / 本模组的近战召唤混伤。</summary>
        public static bool IsSummonWeapon(Item item)
        {
            if (item == null || item.IsAir)
                return false;

            return item.CountsAsClass(DamageClass.Summon)
                || item.CountsAsClass(DamageClass.SummonMeleeSpeed)
                || item.DamageType == ModContent.GetInstance<MeleeSummonHybrid>();
        }

        /// <summary>按"手持武器面板伤害 × 倍率 ×（召唤系武器再 ×4）"算出伤害；不足保底时按保底算。</summary>
        public static int ComputeDamage(Player owner, float factor)
        {
            Item held = owner.HeldItem;
            float weaponDamage = (held != null && !held.IsAir && held.damage > 0) ? owner.GetWeaponDamage(held) : 0f;
            float multiplier = IsSummonWeapon(held) ? SummonWeaponMultiplier : 1f;

            // 保底：相当于手持一把基础伤害 60 的非召唤武器（空手 / 拿方块也至少有这个量）
            float effectiveDamage = Math.Max(weaponDamage * multiplier, WeaponDamageFloor);
            return (int)Math.Max(1f, effectiveDamage * factor);
        }

        /// <summary>每帧刷新弹幕伤害。只有拥有者客户端需要算，其余端沿用同步过来的值。</summary>
        public static void RefreshDamage(Projectile projectile, Player owner, float factor)
        {
            if (projectile.owner != Main.myPlayer)
                return;

            projectile.damage = ComputeDamage(owner, factor);
        }

        /// <summary>预判提前量的上限（帧），防止超远距离把瞄准点甩飞。</summary>
        private const float MaxLeadFrames = 30f;

        /// <summary>
        /// 按弹幕速度估算飞行帧数，预判敌人的落点；叠一次迭代提高精度。
        /// </summary>
        public static Vector2 PredictAimPoint(Vector2 from, NPC target, float projectileSpeed)
        {
            Vector2 targetCenter = target.Center;
            if (projectileSpeed <= 0.01f)
                return targetCenter;

            float travelTime = Math.Clamp(Vector2.Distance(from, targetCenter) / projectileSpeed, 0f, MaxLeadFrames);
            Vector2 firstGuess = targetCenter + target.velocity * travelTime;
            float refinedTime = Math.Clamp(Vector2.Distance(from, firstGuess) / projectileSpeed, 0f, MaxLeadFrames);
            return targetCenter + target.velocity * refinedTime;
        }

        /// <summary>
        /// 找攻击目标：优先返回玩家用右键标记的敌人（召唤标记），否则返回离玩家最近的可攻击敌人。
        /// </summary>
        public static NPC FindNearestEnemy(Player owner, float maxDistance)
        {
            // 召唤标记（右键锁定）：优先集火
            if (owner.HasMinionAttackTargetNPC)
            {
                NPC marked = Main.npc[owner.MinionAttackTargetNPC];
                if (marked.active && marked.CanBeChasedBy()
                    && Vector2.Distance(owner.Center, marked.Center) < maxDistance)
                    return marked;
            }

            NPC best = null;
            float bestDistance = maxDistance;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy())
                    continue;

                float distance = Vector2.Distance(owner.Center, npc.Center);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = npc;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// 智能撞击星星：飞行追击离玩家最近的敌人；与敌人距离小于 300 像素时进入撞击模式，
    /// 高速冲出 400 像素后休息 0.8 秒。套装 tier&lt;3 时不能穿墙。
    /// </summary>
    public class SmartRamStar : ModProjectile
    {
        private const float ChaseSpeed = 9f;           // 追击速度
        private const float ChaseInertia = 20f;        // 追击惯性（越大转向越慢）
        private const float ChaseRange = 1400f;        // 索敌范围（以玩家为中心）
        private const float RamTriggerDistance = 300f; // 与敌人距离小于该值时进入撞击模式
        private const float RamSpeed = 16f;            // 撞击速度
        private const float RamDistance = 400f;        // 单次撞击冲出的距离
        private const int RestTime = 48;               // 撞击后休息 0.8 秒（48 帧）

        private const int StateChase = 0;
        private const int StateRam = 1;
        private const int StateRest = 2;

        private int _state = StateChase;
        private int _timer;
        private float _ramTravelled;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 26;
            Projectile.height = 26;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            // 必须标成 minion，鞭子的召唤标记增伤/额外暴击才会生效（IsMinionOrSentryRelated）；
            // minionSlots = 0 所以依然不占仆从栏。
            Projectile.minion = true;
            Projectile.minionSlots = 0f;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false; // 挡不挡墙由 AI 按 tier 手动处理，避免撞墙即死
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = 2;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        // 撞击型：靠接触造成伤害
        public override bool MinionContactDamage() => true;

        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            DominationCrystalPlayer domination = owner.GetModPlayer<DominationCrystalPlayer>();

            // 失效条件：玩家死亡 / 没装统御水晶 / 当前套装没有"自动星星"效果
            if (!owner.active || owner.dead || !domination.equipped || !domination.transformAutoStar)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            DominationMinionHelper.RefreshDamage(Projectile, owner, DominationMinionHelper.RamDamageFactor);

            // tier<3：不能穿墙
            bool blockedByTiles = domination.starSetTier < 3;

            NPC target = DominationMinionHelper.FindNearestEnemy(owner, ChaseRange);

            switch (_state)
            {
                case StateChase:
                    if (target == null)
                    {
                        IdleNearOwner(owner);
                    }
                    else
                    {
                        float distanceToTarget = Vector2.Distance(Projectile.Center, target.Center);
                        if (distanceToTarget < RamTriggerDistance)
                        {
                            // 进入撞击模式：按撞击速度预估飞行帧数，朝敌人落点一次性高速冲出
                            Vector2 aimPoint = DominationMinionHelper.PredictAimPoint(Projectile.Center, target, RamSpeed);
                            Vector2 aim = aimPoint - Projectile.Center;
                            Projectile.velocity = aim.SafeNormalize(Vector2.UnitY) * RamSpeed;
                            _state = StateRam;
                            _ramTravelled = 0f;
                            Projectile.netUpdate = true;
                        }
                        else
                        {
                            Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * ChaseSpeed;
                            Projectile.velocity = (Projectile.velocity * (ChaseInertia - 1f) + desired) / ChaseInertia;
                        }
                    }
                    break;

                case StateRam:
                    _ramTravelled += Projectile.velocity.Length();
                    if (_ramTravelled >= RamDistance)
                    {
                        _state = StateRest;
                        _timer = 0;
                    }
                    break;

                case StateRest:
                    Projectile.velocity *= 0.9f;
                    if (++_timer >= RestTime)
                    {
                        _state = StateChase;
                        _timer = 0;
                    }
                    break;
            }

            // 手动物块碰撞：撞墙就中断撞击，直接进入休息
            if (blockedByTiles && ApplyTileCollision() && _state == StateRam)
            {
                _state = StateRest;
                _timer = 0;
            }

            if (Projectile.velocity.Length() > 0.5f)
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    -Projectile.velocity * 0.1f, 100, default, 1.2f);
                dust.noGravity = true;
            }
        }

        /// <summary>没有敌人时回到玩家身边待命。</summary>
        private void IdleNearOwner(Player owner)
        {
            Vector2 idlePosition = owner.Center + new Vector2(46f * owner.direction, -56f);
            Vector2 toIdle = idlePosition - Projectile.Center;

            if (toIdle.Length() > 1600f && Projectile.owner == Main.myPlayer)
            {
                Projectile.Center = owner.Center;
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
                return;
            }

            Projectile.velocity = Vector2.Lerp(Projectile.velocity, toIdle * 0.1f, 0.15f);
        }

        /// <summary>手动做物块碰撞（tileCollide 保持 false，这样撞墙不会直接死亡）。返回是否撞到墙。</summary>
        private bool ApplyTileCollision()
        {
            Vector2 collided = Collision.TileCollision(Projectile.position, Projectile.velocity,
                Projectile.width, Projectile.height, false, false, 1);
            bool hitWall = collided != Projectile.velocity;
            Projectile.velocity = collided;
            return hitWall;
        }
    }

    /// <summary>
    /// 智能射击星星：跟随玩家悬浮，每 0.2 秒向离玩家最近的敌人发射一发星星射弹。
    /// 本体不参与碰撞伤害，只负责发射。套装 tier&lt;5 时射弹会被物块挡住。
    /// </summary>
    public class SmartShootStar : ModProjectile
    {
        private const float ShootRange = 1000f; // 索敌范围
        private const float ShootSpeed = 11f;   // 射弹速度
        private const int ShootInterval = 12;   // 攻击间隔 0.2 秒（12 帧）

        private int _shootTimer;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.friendly = false; // 本体不打架，只发射射弹
            Projectile.damage = 0;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = 2;
        }

        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            DominationCrystalPlayer domination = owner.GetModPlayer<DominationCrystalPlayer>();

            // 失效条件：玩家死亡 / 没装统御水晶 / 当前套装没有"协同星星"效果
            if (!owner.active || owner.dead || !domination.equipped || !domination.transformCoopStar)
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;

            // 跟随玩家悬浮
            Vector2 idlePosition = owner.Center + new Vector2(-46f * owner.direction, -56f);
            Vector2 toIdle = idlePosition - Projectile.Center;

            if (toIdle.Length() > 1600f && Projectile.owner == Main.myPlayer)
            {
                Projectile.Center = owner.Center;
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
            }
            else
            {
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, toIdle * 0.08f, 0.15f);
            }

            Projectile.rotation += 0.04f;

            // 周期开火
            if (++_shootTimer >= ShootInterval)
            {
                _shootTimer = 0;

                NPC target = DominationMinionHelper.FindNearestEnemy(owner, ShootRange);
                if (target != null && Projectile.owner == Main.myPlayer)
                {
                    // 预判：按射弹速度预估飞行帧数，瞄敌人落点
                    Vector2 aimPoint = DominationMinionHelper.PredictAimPoint(Projectile.Center, target, ShootSpeed);
                    Vector2 direction = (aimPoint - Projectile.Center).SafeNormalize(Vector2.UnitY);
                    int damage = DominationMinionHelper.ComputeDamage(owner, DominationMinionHelper.ShootDamageFactor);

                    // 用 ai[0] 告诉射弹要不要被物块挡住：tier<5 会被挡住
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center,
                        direction * ShootSpeed, ModContent.ProjectileType<SmartStarShot>(), damage, 2f, Projectile.owner,
                        domination.starSetTier < 5 ? 1f : 0f);
                }
            }
        }
    }

    /// <summary>智能射击星星发射的小型星星射弹。ai[0] == 1 表示会被物块挡住（tier&lt;5）。</summary>
    public class SmartStarShot : ModProjectile
    {
        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
            ProjectileID.Sets.TrailCacheLength[Type] = 5;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            // 标成"仆从发射的射弹"，鞭子的召唤标记增伤/额外暴击才会生效
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 240;
            Projectile.ignoreWater = true;
            Projectile.light = 0.6f;
        }

        public override bool? CanCutTiles() => false;

        public override void AI()
        {
            Projectile.tileCollide = Projectile.ai[0] == 1f;
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

            if (Main.rand.NextBool(2))
            {
                Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    -Projectile.velocity * 0.1f, 100, default, 1f);
                dust.noGravity = true;
            }
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 8; i++)
            {
                Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(3f, 3f), 100, default, 1.2f);
                dust.noGravity = true;
            }
        }
    }
}
