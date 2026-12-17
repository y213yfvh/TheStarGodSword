using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace TheStarGodSword.Players
{
    /// <summary>专属水晶槽的解锁状态（每个角色一次，写进角色存档）。</summary>
    public class CrystalSlotPlayer : ModPlayer
    {
        /// <summary>是否已用星辉水晶座永久解锁专属水晶槽。</summary>
        public bool crystalSlotUnlocked;

        public override void SaveData(TagCompound tag)
        {
            if (crystalSlotUnlocked)
                tag["crystalSlotUnlocked"] = true;
        }

        public override void LoadData(TagCompound tag)
        {
            crystalSlotUnlocked = tag.GetBool("crystalSlotUnlocked");
        }

        public override void CopyClientState(ModPlayer targetCopy)
        {
            ((CrystalSlotPlayer)targetCopy).crystalSlotUnlocked = crystalSlotUnlocked;
        }

        public override void SendClientChanges(ModPlayer clientPlayer)
        {
            // 解锁发生在客户端，需要同步给服务器和其它客户端。
            if (((CrystalSlotPlayer)clientPlayer).crystalSlotUnlocked != crystalSlotUnlocked)
                SyncPlayer(toWho: -1, fromWho: Main.myPlayer, newPlayer: false);
        }

        public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write(TheStarGodSword.PacketTypeCrystalSlotSync);
            packet.Write((byte)Player.whoAmI);
            packet.Write(crystalSlotUnlocked);
            packet.Send(toWho, fromWho);
        }
    }
}
