using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using TheStarGodSword.Common.Systems;

namespace TheStarGodSword.Common.GlobalNPCs{
    public class MoonLordDeathHandler : GlobalNPC
    {
        public override void OnKill(NPC npc)
        {
            // 检测月亮领主核心死亡
            if (npc.type == NPCID.MoonLordCore)
            {
                // 确保还未生成
                if (!FallenStarOreSystem.oreGenerated)
                {
                    // 延迟几帧生成，避免与世界加载冲突
                    // 但这里直接调用即可，因为 OnKill 在服务端和客户端都会执行
                    // 检查是否为主机/服务器端，避免在客户端重复执行
                    if (Main.netMode == NetmodeID.SinglePlayer || Main.netMode == NetmodeID.Server)
                    {
                        FallenStarOreSystem.GenerateOre();
                    }
                }
            }
        }
    }
}