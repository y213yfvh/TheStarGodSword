using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace TheStarGodSword.Content.Buffs
{
    /// <summary>
    /// 回溯记录中 —— 5秒内每5帧记录位置，结束时自动倒带1秒
    /// </summary>
    public class RecallReadyBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = false;
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = false;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            var rp = player.GetModPlayer<Players.RecallPlayer>();

            // 每 5 帧记录一次位置
            rp.RecordFrameCounter++;
            if (rp.RecordFrameCounter >= 5)
            {
                rp.RecordFrameCounter = 0;
                rp.RecordedPath.Add(player.Center);
            }

            // Buff 即将到期 → 触发倒带
            if (player.buffTime[buffIndex] <= 2 && rp.RecordedPath.Count > 0)
            {
                player.buffTime[buffIndex] = 0; // 立即移除
                StartRewind(player, rp);
            }
        }

        private void StartRewind(Player player, Players.RecallPlayer rp)
        {
            rp.IsRewinding = true;
            rp.RewindIndex = rp.RecordedPath.Count - 1; // 从最后一个点开始

            // 记录粒子
            for (int i = 0; i < 20; i++)
            {
                Dust d = Dust.NewDustPerfect(player.Center, DustID.YellowStarDust,
                    Main.rand.NextVector2Circular(5f, 5f), 150, default, 2.5f);
                d.noGravity = true;
            }
            Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.Item6, player.Center);
        }
    }
}
