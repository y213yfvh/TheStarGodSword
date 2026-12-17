using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.GameContent.ItemDropRules;
using TheStarGodSword.Content.NPCs;
using TheStarGodSword.Content.Items.Materials;

namespace TheStarGodSword.Common.Systems
{
    /// <summary>
    /// 统一的 BOSS 击杀追踪系统，世界级持久化。
    /// 用法：在 BOSS 的 OnKill 中设置对应 bool，ModifyNPCLoot 中判断即可。
    /// </summary>
    public class BossTrackingSystem : ModSystem
    {
        public static bool downedStellarCore;
        public static bool downedStarRusher;
        public static bool downedStellarBeing;
        public static bool downedMutantEye;

        // 其它独立 Boss（星星聚合体的第一阶段与二阶段共用一个 downedStellarCore）
        public static bool downedHiddenEnergy;
        public static bool downedStellarDestroyer;
        public static bool downedStellarPillar;
        public static bool downedStellarWormGod;

        // ── 星神蠕虫·神 战斗状态 ──
        /// <summary>本场战斗中是否有 Boss 因死亡次数过多而脱战（由头部传入）</summary>
        public static bool godWormHasDespawned;
        /// <summary>是否有神蠕虫战斗正在进行</summary>
        public static bool godWormFightInProgress;
        /// <summary>等待发放奖励的帧数倒计时</summary>
        private static int _godWormRewardDelay;

        public static void ResetGodWormFight()
        {
            godWormHasDespawned = false;
            godWormFightInProgress = false;
            _godWormRewardDelay = 0;
        }

        /// <summary>标记战斗开始</summary>
        public static void MarkFightStarted()
        {
            godWormFightInProgress = true;
            _godWormRewardDelay = 0;
        }

        /// <summary>最后一个头死亡时调用，延迟发放奖励</summary>
        public static void OnLastHeadKilled()
        {
            _godWormRewardDelay = 10;
        }

        // 战斗期间每帧刷新所有头的 timeLeft，防止原版玩家死亡清除机制
        public override void PreUpdateNPCs()
        {
            if (!godWormFightInProgress || godWormHasDespawned) return;
            int headType = ModContent.NPCType<StellarWormGodHead>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && Main.npc[i].type == headType)
                    Main.npc[i].timeLeft = Math.Max(Main.npc[i].timeLeft, 7200);
            }
        }

        public override void PostUpdateNPCs()
        {
            if (!godWormFightInProgress || _godWormRewardDelay <= 0) return;
            _godWormRewardDelay--;
            if (_godWormRewardDelay > 0) return;
            if (NPC.AnyNPCs(ModContent.NPCType<StellarWormGodHead>())) return;
            // 奖励只由服务端/单人生成，客户端只负责收同步，避免 QuickSpawnItem 在客户端也生成本地物品。
            if (Main.netMode != NetmodeID.MultiplayerClient && !godWormHasDespawned)
            {
                int fragType = ModContent.ItemType<StellarFragment>();
                foreach (var p in Main.ActivePlayers){
                    p.QuickSpawnItem(p.GetSource_GiftOrReward(), fragType, 100);
                    p.QuickSpawnItem(p.GetSource_GiftOrReward(), ModContent.ItemType<Content.Items.Materials.XxX>(), 1);
                }
            }
            ResetGodWormFight();
        }

        public override void SaveWorldData(TagCompound tag)
        {
            tag["downedStellarCore"] = downedStellarCore;
            tag["downedStarRusher"] = downedStarRusher;
            tag["downedStellarBeing"] = downedStellarBeing;
            tag["downedMutantEye"] = downedMutantEye;
            tag["downedHiddenEnergy"] = downedHiddenEnergy;
            tag["downedStellarDestroyer"] = downedStellarDestroyer;
            tag["downedStellarPillar"] = downedStellarPillar;
            tag["downedStellarWormGod"] = downedStellarWormGod;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            downedStellarCore = tag.GetBool("downedStellarCore");
            downedStarRusher = tag.GetBool("downedStarRusher");
            downedStellarBeing = tag.GetBool("downedStellarBeing");
            downedMutantEye = tag.GetBool("downedMutantEye");
            downedHiddenEnergy = tag.GetBool("downedHiddenEnergy");
            downedStellarDestroyer = tag.GetBool("downedStellarDestroyer");
            downedStellarPillar = tag.GetBool("downedStellarPillar");
            downedStellarWormGod = tag.GetBool("downedStellarWormGod");
        }

        public override void NetSend(BinaryWriter writer)
        {
            var bosses = new BitsByte();
            bosses[0] = downedStellarCore;
            bosses[1] = downedStarRusher;
            bosses[2] = downedStellarBeing;
            bosses[3] = downedMutantEye;
            bosses[4] = downedHiddenEnergy;
            bosses[5] = downedStellarDestroyer;
            bosses[6] = downedStellarPillar;
            bosses[7] = downedStellarWormGod;
            writer.Write((byte)bosses);
        }

        public override void NetReceive(BinaryReader reader)
        {
            var bosses = (BitsByte)reader.ReadByte();
            downedStellarCore = bosses[0];
            downedStarRusher = bosses[1];
            downedStellarBeing = bosses[2];
            downedMutantEye = bosses[3];
            downedHiddenEnergy = bosses[4];
            downedStellarDestroyer = bosses[5];
            downedStellarPillar = bosses[6];
            downedStellarWormGod = bosses[7];
        }
    }

    /// <summary>
    /// 仅在 BOSS 尚未被击败时掉落物品的条件。
    /// 使用：ItemDropRule.ByCondition(new NotDownedCondition("StellarCore"), itemType)
    /// </summary>
    public class NotDownedCondition : IItemDropRuleCondition
    {
        private readonly string _bossName;

        public NotDownedCondition(string bossName)
        {
            _bossName = bossName;
        }

        public bool CanDrop(DropAttemptInfo info)
        {
            return _bossName switch
            {
                "StellarCore" => !BossTrackingSystem.downedStellarCore,
                "StarRusher"  => !BossTrackingSystem.downedStarRusher,
                "StellarBeing" => !BossTrackingSystem.downedStellarBeing,
                "MutantEye"   => !BossTrackingSystem.downedMutantEye,
                "HiddenEnergy" => !BossTrackingSystem.downedHiddenEnergy,
                "StellarDestroyer" => !BossTrackingSystem.downedStellarDestroyer,
                "StellarPillar" => !BossTrackingSystem.downedStellarPillar,
                "StellarWormGod" => !BossTrackingSystem.downedStellarWormGod,
                _ => true
            };
        }

        public bool CanShowItemDropInUI()
        {
            return true;
        }

        public string GetConditionDescription()
        {
            return "首次击败时掉落";
        }
    }
}