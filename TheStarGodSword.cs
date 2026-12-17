using System.IO;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;
using TheStarGodSword.Common.Systems;
using TheStarGodSword.Helpers;
using TheStarGodSword.Helpers.Vfx;
using TheStarGodSword.Players;

namespace TheStarGodSword
{
    public class TheStarGodSword : Mod
    {
        public override void Load()
        {
            if (Main.netMode != Terraria.ID.NetmodeID.Server)
            {
                Filters.Scene["TheStarGodSword:MutantEyeFilter"] = new Filter(
                    new ScreenShaderData("FilterMiniTower")
                        .UseColor(0.85f, 0.55f, 0.05f)
                        .UseOpacity(0.5f),
                    EffectPriority.VeryHigh);
            }

            // 预加载火焰特效贴图（避免运行时异步加载返回 1x1 占位符）
            FlameEffect.PreloadTextures(this);

            // 预加载 VfxKit 的通用贴图（光球等）
            VfxKit.Preload(this);
        }

        public override void PostSetupContent()
        {
            // Boss Checklist 要求在它最终确定条目前登记 Boss，所以放在最前面。
            BossChecklistIntegrationSystem.Register(this);

            // 图鉴条目默认只有"遇到过/击杀过"的 NPC 才显示（原版机制）。
            // 这里把本 mod 所有 NPC 标记为"已见"，强制解锁图鉴条目，
            // 让 NPCs 里配置的 Bestiary 介绍无需先遇到也能在图鉴中看到。
            foreach (var npc in GetContent<ModNPC>())
            {
                if (Terraria.ID.ContentSamples.NpcPersistentIdsByNetIds.TryGetValue(npc.Type, out string persistentId))
                {
                    Main.BestiaryTracker.Sights.SetWasSeenDirectly(persistentId);
                }
            }
        }

        /// <summary>消息类型：护士治疗（客户端 → 服务器）。</summary>
        public const byte PacketTypeNurseHeal = 0;

        /// <summary>消息类型：专属水晶槽解锁状态同步。</summary>
        public const byte PacketTypeCrystalSlotSync = 1;

        // 接收客户端发来的"使用护士"消息（ModPacket），让服务器端的星辉柱脱战计数感知到。
        // （PostNurseHeal 只在客户端调用，因此需要客户端发送、服务器在此接收。）
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            byte type = reader.ReadByte();
            switch (type)
            {
                case PacketTypeNurseHeal:
                    HandleNurseHealPacket(reader);
                    break;

                case PacketTypeCrystalSlotSync:
                    HandleCrystalSlotSyncPacket(reader);
                    break;
            }
        }

        private void HandleNurseHealPacket(BinaryReader reader)
        {
            int playerIndex = reader.ReadInt32();
            if (playerIndex >= 0 && playerIndex < Main.maxPlayers)
            {
                Player p = Main.player[playerIndex];
                if (p != null && p.active)
                {
                    var lp = p.GetModPlayer<StellarPillarLeashPlayer>();
                    lp.NurseHealFrames = StellarPillarLeashPlayer.NurseHoldFrames;
                    lp.JustNurseHealed = true;
                }
            }
        }

        private void HandleCrystalSlotSyncPacket(BinaryReader reader)
        {
            int playerIndex = reader.ReadByte();
            bool unlocked = reader.ReadBoolean();

            if (playerIndex < 0 || playerIndex >= Main.maxPlayers)
                return;

            Player p = Main.player[playerIndex];
            if (p == null || !p.active)
                return;

            p.GetModPlayer<CrystalSlotPlayer>().crystalSlotUnlocked = unlocked;

            // 服务器收到客户端的变更后，转发给其它客户端。
            if (Main.netMode == Terraria.ID.NetmodeID.Server)
            {
                ModPacket packet = GetPacket();
                packet.Write(PacketTypeCrystalSlotSync);
                packet.Write((byte)playerIndex);
                packet.Write(unlocked);
                packet.Send(-1, playerIndex);
            }
        }
    }
}