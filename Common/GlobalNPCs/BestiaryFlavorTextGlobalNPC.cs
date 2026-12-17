using System.Linq;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ModLoader;

namespace TheStarGodSword.Common.GlobalNPCs{
    /// <summary>
    /// 确保本 mod 每个 NPC 的图鉴条目都带有描述文本元素（Bestiary 本地化）。
    /// 某些 tML 版本不会自动把 Bestiary 文本挂到图鉴条目，导致图鉴里看不到介绍。
    /// 这里在 SetBestiary 钩子里幂等补齐：条目已存在 FlavorText 元素时跳过，避免重复。
    /// </summary>
    public class BestiaryFlavorTextGlobalNPC : GlobalNPC
    {
        public override void SetBestiary(NPC npc, BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            if (npc.ModNPC == null || npc.ModNPC.Mod != Mod)
                return;

            // 已存在描述元素则跳过（可能是 tML 自动添加的，避免重复显示两遍）
            if (bestiaryEntry.Info.Any(e => e is FlavorTextBestiaryInfoElement))
                return;

            string key = $"Mods.{Mod.Name}.NPCs.{npc.ModNPC.Name}.Bestiary";
            bestiaryEntry.AddTags(new FlavorTextBestiaryInfoElement(key));
        }
    }
}
