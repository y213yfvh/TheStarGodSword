using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Configs;

namespace TheStarGodSword.Common.GlobalNPCs{
    public class VanillaNPCStatMultiplier : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        private bool _applied;

        public override void SetDefaults(NPC npc)
        {
            Apply(npc);
        }

        public override void PostAI(NPC npc)
        {
            // 兜底：一些 NPC 在 SetDefaults 后还会被其他逻辑改血量
            if (!_applied)
                Apply(npc);
        }

        private void Apply(NPC npc)
        {
            if (_applied) return;
            if (npc.ModNPC != null) return;
            if (npc.friendly || npc.townNPC || npc.CountsAsACritter) return;
            if (npc.type == NPCID.None) return;

            var cfg = ModContent.GetInstance<StarGodSwordConfig>();
            if (cfg == null) return;

            float hpMul = npc.boss
                ? cfg.BossHPCoarse * cfg.BossHPFine
                : cfg.NormalHPCoarse * cfg.NormalHPFine;
            float dmgMul = npc.boss ? cfg.BossDamageMultiplier : cfg.NormalDamageMultiplier;

            if (hpMul != 1f)
            {
                npc.lifeMax = (int)(npc.lifeMax * hpMul);
                npc.life = npc.lifeMax;
            }

            if (dmgMul != 1f)
            {
                npc.damage = (int)(npc.damage * dmgMul);
            }

            _applied = true;
        }
    }
}
