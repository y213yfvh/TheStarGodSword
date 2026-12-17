using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;

namespace TheStarGodSword.Helpers
{
    /// <summary>
    /// 统一的震屏入口。
    ///
    /// 为什么要统一：<see cref="PunchCameraModifier"/> 的位移是【累加】的 ——
    /// 同一个画面里挂 N 个 modifier，镜头就会按 N 份幅度抖动。
    /// 而近战宽挥砍、穿透弹体（penetrate = -1）、爆炸范围伤害这些东西，
    /// 在"敌人聚在一起"时会在【同一帧】对所有重叠的敌人各回调一次 OnHitNPC，
    /// 于是每只怪都建一发震屏 —— 打 1 只怪正常，打 10 只怪就是 10 发同帧叠加，
    /// 观感直接变成"整屏爆炸式乱晃"。
    ///
    /// 所以这里做两件事：
    ///   1) 同帧去重：同一个 key 每帧最多只放一发（清空时机跟随 Main.GameUpdateCount）；
    ///   2) 固定 identity：Terraria 的 CameraModifiers 按 UniqueIdentity 去重，
    ///      相同 identity 的震屏会互相替换而不是叠加（见 StellarPillar.AddShake 的注释），
    ///      这样跨帧连续命中（比如持续挥砍）也只是"保持一发"，而不是越叠越猛。
    ///
    /// key 的取法：按"逻辑归属"取，比如武器名 "FusionStarSword"、爆裂 "GodCannon"。
    /// 不同来源用不同 key，同时发生时会各自生效；同一来源的多次命中只保留一发。
    /// </summary>
    public static class ScreenShake
    {
        private static uint _frame = uint.MaxValue;
        private static readonly HashSet<string> _firedThisFrame = new HashSet<string>();

        public static void Add(string key, Vector2 position, Vector2 direction,
            float strength, float vibrationCyclesPerSecond, int frames, float maxDistance = 2000f)
        {
            if (Main.dedServ || Main.instance == null)
                return;

            if (string.IsNullOrEmpty(key))
                key = "ScreenShake";

            if (_frame != Main.GameUpdateCount)
            {
                _frame = Main.GameUpdateCount;
                _firedThisFrame.Clear();
            }

            // 同一帧、同一个来源：只放第一发，其余全部丢掉。
            if (!_firedThisFrame.Add(key))
                return;

            PunchCameraModifier modifier = new PunchCameraModifier(
                position, direction.SafeNormalize(Vector2.UnitY),
                strength, vibrationCyclesPerSecond, frames, maxDistance,
                "ScreenShake_" + key);

            Main.instance.CameraModifiers.Add(modifier);
        }
    }
}
