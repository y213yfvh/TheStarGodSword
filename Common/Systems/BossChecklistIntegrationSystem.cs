using System;
using System.Collections.Generic;
using Terraria.Localization;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Mask;
using TheStarGodSword.Content.Items.Pets;
using TheStarGodSword.Content.Items.Relic;
using TheStarGodSword.Content.Items.Summoning;
using TheStarGodSword.Content.Items.Trophy;
using TheStarGodSword.Content.NPCs;

namespace TheStarGodSword.Common.Systems
{
    /// <summary>
    /// 可选接入 Boss Checklist。
    /// <para/> BossChecklist 2.x 使用 LogBoss；旧版 1.4 使用 AddBoss。这里按版本自动选择。
    /// HiddenEnergy 在新三王之后、世纪之花之前；其余 6 个在月亮领主之后。
    /// StellarWormGodHead 是隐藏 Boss，不登记到 Boss Checklist。
    /// </summary>
    public class BossChecklistIntegrationSystem : ModSystem
    {
        private static bool _registered;

        public override void PostSetupContent() => Register(Mod);

        public override void Unload() => _registered = false;

        public static void Register(Mod mod)
        {
            if (_registered)
                return;

            if (!ModLoader.TryGetMod("BossChecklist", out Mod bossChecklist))
            {
                mod.Logger.Info("BossChecklist not loaded; skipping boss checklist integration.");
                return;
            }

            _registered = true;
            bool useNewApi = bossChecklist.Version >= new Version(2, 0);

            try
            {
                // 隐藏 Boss：异界能量。新三王之后、世纪之花之前（三王 9/10/11，世纪之花 12，取 11.5）。
                AddBoss(bossChecklist, mod, useNewApi, 11.5f, "HiddenEnergy",
                    "$Mods.TheStarGodSword.NPCs.HiddenEnergy.DisplayName",
                    new List<int> { ModContent.NPCType<HiddenEnergy>() },
                    () => BossTrackingSystem.downedHiddenEnergy,
                    new List<int>(),
                    new List<int> { ModContent.ItemType<ResonanceStar>() });

                // 以下 6 个都在月亮领主之后（BossChecklist 原版 Moon Lord = 18，取 18.1 ~ 18.6）。
                // 星星聚合体：第一阶段（StellarWormPhase1）与第二阶段（StellarCore）算同一个 Boss。
                AddBoss(bossChecklist, mod, useNewApi, 18.1f, "StellarCore",
                    "$Mods.TheStarGodSword.NPCs.StellarCore.DisplayName",
                    new List<int> { ModContent.NPCType<StellarWormPhase1>(), ModContent.NPCType<StellarCore>() },
                    () => BossTrackingSystem.downedStellarCore,
                    new List<int>
                    {
                        ModContent.ItemType<StellarTrophy>(),
                        ModContent.ItemType<StellarMask>(),
                        ModContent.ItemType<StellarRelic>()
                    },
                    new List<int> { ModContent.ItemType<StarCaller>() });

                AddBoss(bossChecklist, mod, useNewApi, 18.2f, "StarRusher",
                    "$Mods.TheStarGodSword.NPCs.StarRusher.DisplayName",
                    new List<int> { ModContent.NPCType<StarRusher>() },
                    () => BossTrackingSystem.downedStarRusher,
                    new List<int>(),
                    new List<int> { ModContent.ItemType<StarRusherCaller>() });

                AddBoss(bossChecklist, mod, useNewApi, 18.3f, "StellarBeing",
                    "$Mods.TheStarGodSword.NPCs.StellarBeing.DisplayName",
                    new List<int> { ModContent.NPCType<StellarBeing>() },
                    () => BossTrackingSystem.downedStellarBeing,
                    new List<int>(),
                    new List<int> { ModContent.ItemType<StarBeingCaller>() });

                AddBoss(bossChecklist, mod, useNewApi, 18.4f, "MutantEye",
                    "$Mods.TheStarGodSword.NPCs.MutantEye.DisplayName",
                    new List<int> { ModContent.NPCType<MutantEye>() },
                    () => BossTrackingSystem.downedMutantEye,
                    new List<int>
                    {
                        ModContent.ItemType<MutantEyeTrophy>(),
                        ModContent.ItemType<MutantEyeRelic>(),
                        ModContent.ItemType<MutantEyePet>()
                    },
                    new List<int> { ModContent.ItemType<MutantEyeCaller>() });

                // 星辉柱在星蚀毁灭者之前。
                AddBoss(bossChecklist, mod, useNewApi, 18.5f, "StellarPillar",
                    "$Mods.TheStarGodSword.NPCs.StellarPillar.DisplayName",
                    new List<int> { ModContent.NPCType<StellarPillar>() },
                    () => BossTrackingSystem.downedStellarPillar,
                    new List<int>(),
                    new List<int> { ModContent.ItemType<StellarPillarCaller>() });

                AddBoss(bossChecklist, mod, useNewApi, 18.6f, "StellarDestroyer",
                    "$Mods.TheStarGodSword.NPCs.StellarDestroyerHead.DisplayName",
                    new List<int> { ModContent.NPCType<StellarDestroyerHead>(), ModContent.NPCType<StellarDestroyerRingHead>() },
                    () => BossTrackingSystem.downedStellarDestroyer,
                    new List<int>(),
                    new List<int> { ModContent.ItemType<StellarDestroyerCaller>() });

                // StellarWormGodHead 是隐藏 Boss，不登记到 Boss Checklist。

                mod.Logger.Info($"BossChecklist integration ({(useNewApi ? "LogBoss" : "AddBoss")}): registered 7 bosses (HiddenEnergy pre-Plantera; 6 after Moon Lord).");
            }
            catch (Exception e)
            {
                mod.Logger.Error("BossChecklist integration failed: " + e);
            }
        }

        private static void AddBoss(Mod bossChecklist, Mod mod, bool useNewApi, float progression,
            string internalName, string displayNameKey, List<int> npcTypes, Func<bool> downed,
            List<int> collection, List<int> spawnItems)
        {
            if (useNewApi)
            {
                var extraData = new Dictionary<string, object>
                {
                    ["displayName"] = Language.GetText(displayNameKey.TrimStart('$')),
                    ["collectibles"] = collection,
                    ["spawnItems"] = spawnItems,
                    ["availability"] = (Func<bool>)(() => true)
                };

                bossChecklist.Call(
                    "LogBoss",
                    mod,
                    internalName,
                    progression,
                    downed,
                    npcTypes,
                    extraData);
                return;
            }

            // BossChecklist 1.4.x 旧 API
            bossChecklist.Call(
                "AddBoss",
                mod,
                displayNameKey,
                npcTypes,
                progression,
                downed,
                (Func<bool>)(() => true),
                collection,
                spawnItems);
        }
    }
}
