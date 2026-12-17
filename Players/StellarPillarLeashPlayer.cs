using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Players
{
    /// <summary>
    /// 记录玩家被护士治疗的状态，供星辉柱脱战计数使用。
    /// 使用护士治疗会大幅推进脱战计数，并在 60 秒内禁止计数衰减。
    /// </summary>
    public class StellarPillarLeashPlayer : ModPlayer
    {
        public const int NurseHoldFrames = 3600; // 护士治疗后 60 秒内脱战计数不减少

        /// <summary>护士治疗后的保护帧数（&gt;0 期间脱战计数不因靠近而减少）</summary>
        public int NurseHealFrames;

        /// <summary>本帧刚被护士治疗过（供星辉柱一次性读取）</summary>
        public bool JustNurseHealed;

        // 护士治疗专属 hook（本方法只在本地客户端调用，联机时需同步到服务器）
        public override void PostNurseHeal(NPC nurse, int health, bool removeDebuffs, int price)
        {
            NurseHealFrames = NurseHoldFrames;
            JustNurseHealed = true;

            // 联机：通知服务器，让服务器端的星辉柱脱战计数感知到
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write(TheStarGodSword.PacketTypeNurseHeal); // 消息类型：护士治疗
                packet.Write(Player.whoAmI); // 玩家索引
                packet.Send();
            }
        }

        public override void PostUpdate()
        {
            if (NurseHealFrames > 0)
                NurseHealFrames--;
        }
    }
}
