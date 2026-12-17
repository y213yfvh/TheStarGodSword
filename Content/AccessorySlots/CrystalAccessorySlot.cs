using Terraria;
using Terraria.ModLoader;
using TheStarGodSword.Content.Items.Accessories;
using TheStarGodSword.Players;

namespace TheStarGodSword.Content.AccessorySlots
{
    /// <summary>
    /// 专属水晶槽：只能放入水晶系饰品（ICrystalAccessory），
    /// 并且与普通饰品槽共用同一套互斥规则（任何槽位同时只能有一颗水晶生效）。
    /// 需要先用星辉水晶座解锁。
    /// </summary>
    public class CrystalAccessorySlot : ModAccessorySlot
    {
        public override bool IsEnabled()
        {
            return Player.GetModPlayer<CrystalSlotPlayer>().crystalSlotUnlocked;
        }

        public override bool IsVisibleWhenNotEnabled()
        {
            // 解锁后一直显示（空槽也显示），未解锁完全不显示。
            return Player.GetModPlayer<CrystalSlotPlayer>().crystalSlotUnlocked;
        }

        public override bool CanAcceptItem(Item checkItem, AccessorySlotType context)
        {
            // 染料槽沿用默认规则，这样可以给槽里的水晶上染料。
            if (context == AccessorySlotType.DyeSlot)
                return base.CanAcceptItem(checkItem, context);

            if (checkItem.ModItem is not ICrystalAccessory)
                return false;

            // 全局互斥：普通饰品槽里已经有别的水晶时，这颗不能放进来。
            // 这里只查普通槽位，不查本槽：本槽当前那颗马上会被替换下来，不能算冲突。
            return !CrystalAccessoryHelper.HasCrystalInNormalSlots(Player, checkItem.type);
        }
    }
}
