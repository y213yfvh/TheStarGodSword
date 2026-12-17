using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Projectiles.Melee
{
    public class StarSwordProjectile : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 10;                  // 射弹的判定宽度 (像素)
            Projectile.height = 10;                 // 射弹的判定高度 (像素)
            Projectile.friendly = true;             // 是否对敌人造成伤害
            Projectile.DamageType = DamageClass.Melee; // 伤害类型：近战
            Projectile.penetrate = 3;               // 穿透力：1 表示击中一个敌人后消失
            Projectile.timeLeft = 60;              // 存在时间 (帧数，此处为5秒)
            Projectile.tileCollide = true;          // 能否撞墙并反弹
            Projectile.aiStyle = ProjAIStyleID.Bounce; // AI 类型：星辰射弹风格
            // 可选：为射弹添加一个发光效果
            Projectile.light = 0.8f;                // 发射出的光亮度
        }
    }
}