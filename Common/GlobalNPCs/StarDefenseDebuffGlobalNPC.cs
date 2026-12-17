using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Common.GlobalNPCs{
    public class StarDefenseDebuffGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public bool hasDefenseDebuff;
        public int originalDefense;
        private bool _hadDefenseDebuff;

        // ── DOT 结算 ──
        // 原版 npc.lifeRegen 对 NPC 是每帧结算且单次伤害数字被限制（永远显示小数字"2"），
        // 数值再大也刷屏。这里改为：debuff 累加 DotDps（每秒伤害），每 30 帧合并结算一次，
        // 弹一个合并后的大数字（多 debuff 共享一个数字）。
        /// <summary>本帧累计的每秒伤害（各扣血 debuff 累加，无视防御）</summary>
        public int DotDps;
        /// <summary>结算计时（帧）</summary>
        public int DotTimer;

        public override void ResetEffects(NPC npc)
        {
            // 只在 DeBuff 结束的那一帧恢复防御，避免每帧覆盖其它模组对 defense 的动态修改。
            if (_hadDefenseDebuff && !hasDefenseDebuff)
                npc.defense = originalDefense;

            // 没有 DeBuff 时持续更新基准值，避免其它模组在 SetDefaults 之后改 defDefense 导致恢复旧值。
            if (!hasDefenseDebuff)
                originalDefense = npc.defDefense;

            _hadDefenseDebuff = hasDefenseDebuff;
            hasDefenseDebuff = false;
            DotDps = 0;
        }

        public override void PostAI(NPC npc)
        {
            if (DotDps <= 0)
            {
                DotTimer = 0;
                return;
            }

            // 每 30 帧（0.5 秒）结算一次，扣 DotDps/2 点（每秒合计 DotDps 点）
            if (++DotTimer < 30)
                return;
            DotTimer = 0;

            int damage = Math.Max(1, DotDps / 2);
            npc.life -= damage;
            npc.checkDead();
            npc.netUpdate = true;

            // 客户端显示合并后的单个伤害数字（服务器端不渲染）
            if (Main.netMode != NetmodeID.Server)
                CombatText.NewText(npc.getRect(), CombatText.DamagedFriendly, damage);
        }

        public override void SetDefaults(NPC npc)
        {
            originalDefense = npc.defDefense;
        }
    }
}