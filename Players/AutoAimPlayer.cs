using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Players
{
    public class AutoAimPlayer : ModPlayer
    {
        public bool Equipped;
        private bool _aimEnabled;
        private int _savedMouseX, _savedMouseY;
        private bool _mouseSaved;

        public override void ResetEffects()
        {
            Equipped = false;
        }

        public override void PreUpdate()
        {
            if (!Equipped) return;

            // 切换键检测
            var config = ModContent.GetInstance<Configs.StarGodSwordClientConfig>();
            if (Main.keyState.IsKeyDown(config.AutoAimKey) && !Main.oldKeyState.IsKeyDown(config.AutoAimKey))
            {
                _aimEnabled = !_aimEnabled;
                Main.NewText(Language.GetTextValue(_aimEnabled
                    ? "Mods.TheStarGodSword.Misc.AutoAimOn"
                    : "Mods.TheStarGodSword.Misc.AutoAimOff"));
            }

            if (!_aimEnabled) return;

            // 眼睛金色粒子：每帧上飘
            Vector2 eyePos = Player.MountedCenter + new Vector2(Player.direction * 6, -12);
            for (int i = 0; i < 2; i++)
            {
                Dust d = Dust.NewDustPerfect(eyePos + Main.rand.NextVector2Circular(2, 1),
                    DustID.GoldFlame,
                    new Vector2(0, -Main.rand.NextFloat(0.3f, 1.2f)),
                    15, default, Main.rand.NextFloat(1.2f, 2f));
                d.noGravity = true;
            }

            NPC target = FindBestTarget();
            if (target == null)
            {
                RestoreMouse();
                return;
            }

            // 距离自适应预判（配置可调）
            var cfg = ModContent.GetInstance<Configs.StarGodSwordClientConfig>();
            float dist = Vector2.Distance(Player.Center, target.Center);
            float leadFrames = cfg.AutoAimLeadBase + dist * cfg.AutoAimLeadPerDistance;
            Vector2 predicted = target.Center + target.velocity * leadFrames;
            SetMouseTo(predicted);
        }

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {
            if (_aimEnabled)
                damage -= 0.4f;  // 加性-40%，可被稀释
        }

        private NPC FindBestTarget()
        {
            // 1. 优先：血量最高的 BOSS（不限距离）
            NPC bossTarget = null;
            int maxBossHp = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (!npc.active || !npc.boss || npc.lifeMax <= 5) continue;
                if (npc.lifeMax > maxBossHp)
                {
                    maxBossHp = npc.lifeMax;
                    bossTarget = npc;
                }
            }
            if (bossTarget != null) return bossTarget;

            // 2. 屏幕内最近的敌人
            NPC nearest = null;
            float minDist = float.MaxValue;
            // 屏幕范围（2880×1920，用当前实际屏幕）
            Rectangle screen = new Rectangle(
                (int)Main.screenPosition.X - 200, (int)Main.screenPosition.Y - 200,
                Main.screenWidth + 400, Main.screenHeight + 400);

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (!npc.active || npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage)
                    continue;
                if (!screen.Intersects(npc.Hitbox)) continue;

                float dist = Vector2.DistanceSquared(Player.Center, npc.Center);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = npc;
                }
            }
            return nearest; // 屏幕无敌人时返回 null
        }

        private void SetMouseTo(Vector2 worldPos)
        {
            if (!_mouseSaved)
            {
                _savedMouseX = Main.mouseX;
                _savedMouseY = Main.mouseY;
                _mouseSaved = true;
            }
            Main.mouseX = (int)(worldPos.X - Main.screenPosition.X);
            Main.mouseY = (int)(worldPos.Y - Main.screenPosition.Y);
        }

        private void RestoreMouse()
        {
            if (_mouseSaved)
            {
                Main.mouseX = _savedMouseX;
                Main.mouseY = _savedMouseY;
                _mouseSaved = false;
            }
        }
    }
}