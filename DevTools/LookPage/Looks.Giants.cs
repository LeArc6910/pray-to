using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // The four giants made of one hand-pixelled picture seen five ways (용암 거인, 왕국 거신, 파도 뱀, 광맥 포식자).
    static partial class Looks
    {
        static readonly (BossView View, bool Mirrored)[] EightWays =
        {
            (BossView.Front, false), (BossView.FrontSide, false), (BossView.Side, false), (BossView.BackSide, false),
            (BossView.Back, false), (BossView.BackSide, true), (BossView.Side, true), (BossView.FrontSide, true),
        };

        // A motion as poses one after another, every frame of each, seen from the front quarter, the side and the back.
        static void Motion<TPose>(Shots shots, string name, Func<TPose, int> frames, Func<TPose, int, float> seconds, Func<BossView, TPose, int, PixelImage> draw, params TPose[] poses) =>
            shots.Clip(name, poses.SelectMany(pose => Enumerable.Range(0, frames(pose)).Select(f => (new[] { BossView.FrontSide, BossView.Side, BossView.BackSide }.Select(v => draw(v, pose, f)).ToArray(), Math.Max(0.06f, seconds(pose, f))))));
    }
}
