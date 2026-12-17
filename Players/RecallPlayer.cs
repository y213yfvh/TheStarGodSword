using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Players
{
    public class RecallPlayer : ModPlayer
    {
        public List<Vector2> RecordedPath = new List<Vector2>();
        public bool IsRewinding;
        public int RewindIndex;
        public int RecordFrameCounter;
        public int RecordedHp;
        public int RecordedMana;
        public Vector2 RecordedVelocity;
        public int RecallItemSlot;  // 回溯器的物品栏位

        public override void Initialize()
        {
            RecordedPath.Clear();
            IsRewinding = false;
            RewindIndex = 0;
            RecordFrameCounter = 0;
        }

        public override void PreUpdateMovement()
        {
            if (!IsRewinding) return;

            // 强制手持回溯器
            Player.selectedItem = RecallItemSlot;
            Player.controlUseItem = true;
            Player.itemAnimation = 2;
            Player.itemTime = 2;

            if (RewindIndex >= 0 && RecordedPath.Count > 0)
            {
                Player.velocity = Vector2.Zero;
                Player.Center = RecordedPath[RewindIndex];
                Player.fallStart = (int)(Player.position.Y / 16f);
                RewindIndex--;

                if (RewindIndex < 0)
                {
                    // 倒带结束：恢复血量，蓝量扣减80防止无限回溯
                    IsRewinding = false;
                    Player.statLife = RecordedHp;
                    Player.statMana = Math.Max(RecordedMana - 80, 0);
                    Player.velocity = RecordedVelocity;
                    RecordedPath.Clear();

                    for (int i = 0; i < 15; i++)
                    {
                        Dust d = Dust.NewDustPerfect(Player.Center, DustID.GoldFlame,
                            Main.rand.NextVector2Circular(4f, 4f), 150, default, 2f);
                        d.noGravity = true;
                    }
                }
            }
        }

        public override void ModifyHurt(ref Player.HurtModifiers modifiers)
        {
            // 倒带期间受到伤害 -50%（乘性叠加）
            if (IsRewinding)
                modifiers.FinalDamage *= 0.5f;
        }
    }
}
