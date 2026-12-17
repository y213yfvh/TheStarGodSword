using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TheStarGodSword.Common.Systems
{
    /// <summary>
    /// 向导阶段性帮助对话。拦截 GetChat（首次对话）+ 监控 npcChatText（帮助按钮刷新）
    /// </summary>
    public class GuideChatSystem : ModSystem
    {
        private string _lastGuideChat;

        public override void PostUpdateNPCs()
        {
            // 只在单人/客户端运行
            if (Main.netMode == NetmodeID.Server) return;

            string current = Main.npcChatText;
            // 快速退出：文本未变或为空
            if (current == _lastGuideChat || string.IsNullOrEmpty(current)) return;
            _lastGuideChat = current;

            // 检查是否有向导正在被对话
            if (Main.LocalPlayer.talkNPC < 0 || Main.LocalPlayer.talkNPC >= Main.maxNPCs) return;
            NPC guide = Main.npc[Main.LocalPlayer.talkNPC];
            if (guide.type != NPCID.Guide) return;

            // 概率替换
            var available = GetAvailableChats();
            double probability = available.Count / (available.Count + 12.0);
            if (Main.rand.NextDouble() > probability) return;

            Main.npcChatText = Get(available[Main.rand.Next(available.Count)]);
        }

        private static string Get(string key) =>
            Language.GetTextValue($"Mods.TheStarGodSword.GuideChat.{key}");

        private static List<string> GetAvailableChats()
        {
            var available = new List<string> { "Chat1", "Chat2" };

            if (NPC.downedAncientCultist && !NPC.downedMoonlord)
                available.Add("Chat3");
            if (FallenStarOreSystem.oreGenerated)
            { available.Add("Chat4"); available.Add("Chat5"); }
            if (BossTrackingSystem.downedStellarBeing)
            { available.Add("Chat6"); available.Add("Chat7"); }
            if (BossTrackingSystem.downedStarRusher)
                available.Add("Chat8");
            if (BossTrackingSystem.downedStellarBeing && Main.dayTime)
                available.Add("Chat9");

            return available;
        }
    }
}

