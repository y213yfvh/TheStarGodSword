using Terraria;
using Terraria.ModLoader;

namespace TheStarGodSword.Players
{
    public class WeaponHeatPlayer : ModPlayer
    {
        // 当前连续射击累积值（越大，精度越低）
        public int continuousShootTimer;
        // 每次射击增加的“热度”
        public const int HeatPerShot = 8;
        // 最大热度值（达到后精度最差）
        public const int MaxHeat = 400;

        public override void PostUpdate()
        {
            // 每帧减少 1 点热度（即停止射击后逐渐恢复）
            if (continuousShootTimer > 0)
                continuousShootTimer--;
        }

        // 重置（可选，用于切换世界等，通常不需要手动调用）
        public override void ResetEffects()
        {
            // 注意：这里不要重置 continuousShootTimer，否则会丢失状态
        }
    }
}