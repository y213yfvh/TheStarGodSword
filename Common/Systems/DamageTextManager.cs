using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Configs;

namespace TheStarGodSword.Common.Systems{
    /// <summary>
    /// 伤害数字合并/限制。
    /// 武器攻击频繁时，原版 Main.combatText 数组（有数量上限）很容易被塞满，
    /// 导致伤害数字过多、相互覆盖或卡顿。这里每帧检查活跃伤害数字数量，
    /// 超过配置上限时移除最旧（最先消失）的数字，只保留最新的若干个。
    /// 可通过模组配置开关与调整上限。
    /// </summary>
    public class DamageTextManager : ModSystem
    {
        public override void PostUpdateEverything()
        {
            var cfg = ModContent.GetInstance<StarGodSwordClientConfig>();
            if (!cfg.EnableDamageTextMerge)
                return;

            int limit = Math.Clamp(cfg.MaxDamageText, 1, Main.combatText.Length);

            // 收集所有活跃伤害数字的索引
            var activeIdx = new List<int>();
            for (int i = 0; i < Main.combatText.Length; i++)
            {
                var t = Main.combatText[i];
                if (t != null && t.active)
                    activeIdx.Add(i);
            }

            if (activeIdx.Count <= limit)
                return;

            // 按剩余寿命升序排序：lifeTime 越小 = 越接近消失 = 越旧，优先移除
            activeIdx.Sort((a, b) => Main.combatText[a].lifeTime.CompareTo(Main.combatText[b].lifeTime));

            int toRemove = activeIdx.Count - limit;
            for (int k = 0; k < toRemove; k++)
                Main.combatText[activeIdx[k]].active = false;
        }
    }
}