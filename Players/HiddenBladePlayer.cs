using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Weapons.Melee;
using TheStarGodSword.Content.Projectiles.Melee;
using TheStarGodSword.Content.Projectiles.Ranged;
using TheStarGodSword.Content.Projectiles.Hostile;
using TheStarGodSword.Content.Projectiles.Other;

namespace TheStarGodSword.Players
{
    /// <summary>
    /// 隐匿之刃的冲刺/回原位状态。
    /// </summary>
    public class HiddenBladePlayer : ModPlayer
    {
        public const int DashDistance = 360;
        public const int DashCooldown = 60;        // 1 秒
        public const int DashInvincibleTime = 20;  // 短暂无敌约 0.33 秒

        /// <summary>回原位窗口在「无敌时间」和「本次挥砍动作」之上额外多给的帧数，留给人反应。10 帧 ≈ 0.17 秒。</summary>
        public const int DashReturnMargin = 10;

        /// <summary>右键冲刺/回程斩的基础伤害倍数（相对武器面板），两把武器共有。</summary>
        public const float DashBaseDamageMultiplier = 3f;

        public int dashCooldown;
        public bool dashing;
        public int returnWindow;   // 还能按右键回原位的剩余帧数
        public Vector2 dashStart;
        public Vector2 dashEnd;

        /// <summary>这次冲刺的额外伤害倍数，由武器在 StartDash 时传进来；回原位时沿用同一个值。</summary>
        private float _dashExtraDamageMultiplier = 1f;

        private float _preservedWingTime;
        private int _preservedRocketTime;
        private int _wingTimeLockFrames;

        /// <summary>上一帧右键是否按着，用来做「刚按下」的边沿检测。</summary>
        private bool _prevRightClick;

        public bool CanDash => dashCooldown <= 0;

        /// <summary>
        /// 能不能按右键回原位。
        ///
        /// 这里**不能**拿 Player.immuneTime 当窗口：挥砍动作（Item.useAnimation）会把无敌时间吃掉。
        /// 隐匿之刃 useAnimation = 14 时动作结束后还剩 6 帧无敌，所以能回去；
        /// 隐藏能量刃改成 20 之后，等你能再按右键，20 帧无敌刚好走完 —— 窗口变成 0，永远回不去。
        /// 所以改用独立的倒计时，长度由 StartDash 按当前武器的动画长度算出来。
        /// </summary>
        public bool CanReturn => dashing && returnWindow > 0;

        public override void PreUpdate()
        {
            if (dashCooldown > 0)
                dashCooldown--;

            if (returnWindow > 0)
                returnWindow--;

            // 回原位窗口结束
            if (dashing && returnWindow <= 0)
                dashing = false;

            HandleQuickReturn();
        }

        /// <summary>
        /// 「再按一次右键回原位」走输入层的快速通道。
        ///
        /// 只走武器的 AltFunctionUse 是不够的：挥砍动作没播完，根本轮不到 CanUseItem，
        /// 于是最短间隔就等于武器的攻速 —— 隐匿之刃 14 帧勉强能连按，
        /// 隐藏能量刃 20 帧就明显卡手。这里直接判一次右键的按下边沿，按下即回。
        ///
        /// 武器那条路留着不删：按住右键自动连发、以及动画结束后才按的情况由它兜底。
        /// 两边不会重复触发 —— 这里先执行（PreUpdate 在 ItemCheck 之前），
        /// 回完之后 CanReturn 就变成 false 了。
        /// </summary>
        private void HandleQuickReturn()
        {
            bool right = Main.mouseRight;
            bool justPressed = right && !_prevRightClick;
            _prevRightClick = right;

            if (!justPressed || !CanReturn)
                return;

            // 输入只有本地玩家有
            if (Player.whoAmI != Main.myPlayer)
                return;

            // 鼠标压在 UI 上时不要把人传送走
            if (Player.mouseInterface)
                return;

            // 手里得确实拿着这套武器（中途换武器就别响应了）
            ModItem heldItem = Player.HeldItem.ModItem;
            if (heldItem is not HiddenBlade && heldItem is not HiddenEnergyBlade)
                return;

            ReturnDash();
        }

        public override void PostUpdate()
        {
            // 瞬移后连续几帧锁定飞行时间，抵消原版把飞行时间刷回满值的现象
            if (_wingTimeLockFrames > 0)
            {
                Player.wingTime = System.Math.Min(Player.wingTime, _preservedWingTime);
                Player.rocketTime = System.Math.Min(Player.rocketTime, _preservedRocketTime);
                _wingTimeLockFrames--;
            }
        }

        /// <summary>
        /// 开始冲刺。
        /// </summary>
        /// <param name="extraDamageMultiplier">
        /// 这把武器在 <see cref="DashBaseDamageMultiplier"/> 之上的额外伤害倍数，
        /// 由武器自己传进来。隐匿之刃传默认值 1，隐藏能量刃传 3（→ 总共 ×9）。
        /// </param>
        public void StartDash(float extraDamageMultiplier = 1f)
        {
            if (!CanDash)
                return;

            _dashExtraDamageMultiplier = extraDamageMultiplier;

            Vector2 dir = Main.MouseWorld - Player.Center;
            if (dir.LengthSquared() < 1f)
                dir = new Vector2(Player.direction, 0f);
            dir.Normalize();

            dashStart = Player.Center;

            // 从起点向终点逐小步检测墙体，避免冲刺进地里
            int steps = (int)(DashDistance / 8f);
            Vector2 current = dashStart;
            Vector2 step = dir * 8f;
            for (int i = 0; i < steps; i++)
            {
                Vector2 next = current + step;
                Vector2 nextPos = next - new Vector2(Player.width / 2f, Player.height / 2f);
                if (Collision.SolidCollision(nextPos, Player.width, Player.height))
                    break;
                current = next;
            }
            dashEnd = current;

            // 保存飞行/火箭剩余时间，并在随后几帧锁定，避免瞬移导致无限飞行
            _preservedWingTime = Player.wingTime;
            _preservedRocketTime = Player.rocketTime;
            _wingTimeLockFrames = 10;

            Player.Center = dashEnd;
            Player.wingTime = _preservedWingTime;
            Player.rocketTime = _preservedRocketTime;
            Player.velocity = Vector2.Zero;
            Player.immune = true;
            Player.immuneTime = DashInvincibleTime;
            dashing = true;
            dashCooldown = DashCooldown;

            // 回原位窗口必须长过这次挥砍动作，否则「右键两次」根本按不出来（详见 CanReturn 的注释）
            returnWindow = System.Math.Max(DashInvincibleTime,
                Player.HeldItem.useAnimation + DashReturnMargin);

            // 居合斩冲刺特效：固定起点→终点，不随玩家移动
            int effectDamage = (int)(Player.HeldItem.damage
                * DashBaseDamageMultiplier * _dashExtraDamageMultiplier);
            int dashFx = Projectile.NewProjectile(Player.GetSource_Misc("HiddenBladeDash"), dashStart, Vector2.Zero,
                ModContent.ProjectileType<HiddenBladeDashEffect>(), effectDamage, Player.HeldItem.knockBack, Player.whoAmI,
                0f, dashStart.X, dashStart.Y);
            if (dashFx >= 0 && dashFx < Main.maxProjectiles)
            {
                Main.projectile[dashFx].localAI[0] = dashEnd.X;
                Main.projectile[dashFx].localAI[1] = dashEnd.Y;
            }
        }

        public void ReturnDash()
        {
            if (!CanReturn)
                return;

            // 保存飞行/火箭剩余时间，并在随后几帧锁定，避免瞬移导致无限飞行
            _preservedWingTime = Player.wingTime;
            _preservedRocketTime = Player.rocketTime;
            _wingTimeLockFrames = 10;

            Player.Center = dashStart;
            Player.wingTime = _preservedWingTime;
            Player.rocketTime = _preservedRocketTime;
            Player.velocity = Vector2.Zero;
            Player.immuneTime = System.Math.Max(Player.immuneTime, 5);
            dashing = false;
            returnWindow = 0;

            // 回原位居合斩特效：固定终点→起点；倍数跟这次冲刺保持一致
            int effectDamage = (int)(Player.HeldItem.damage
                * DashBaseDamageMultiplier * _dashExtraDamageMultiplier);
            int returnFx = Projectile.NewProjectile(Player.GetSource_Misc("HiddenBladeReturn"), Player.Center, Vector2.Zero,
                ModContent.ProjectileType<HiddenBladeDashEffect>(), effectDamage, Player.HeldItem.knockBack, Player.whoAmI,
                1f, dashEnd.X, dashEnd.Y);
            if (returnFx >= 0 && returnFx < Main.maxProjectiles)
            {
                Main.projectile[returnFx].localAI[0] = dashStart.X;
                Main.projectile[returnFx].localAI[1] = dashStart.Y;
            }
        }
    }
}
