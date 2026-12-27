using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // What the sword does on one of her beats: through the air, right round, or home into the scabbard.
    enum SamuraiStroke : byte
    {
        None,
        // Leaves its line hanging.
        Cut,
        // Leaves nothing: the blow is all there is of it.
        Sweep,
        Round,
        Home,
        // Home again, for all that hangs there at once, and what it opened goes on hanging (the ougi).
        Open,
        // Home as well, and where the last line ran lotuses open, all the rest of the floor struck (the renka).
        Bloom,
        // Not the sword but the wind: blossom blown across the floor.
        Gust,
    }

    // The shrine samurai on the beats of her attacks (Docs/BossRemake.md 4.4, Docs/BossPersonality.md). Once out the blade stays out while its
    // cuts hang in the air, so whether it is bare says whether anything is still to come apart; then it goes home
    // slowly, over all of the warning, and the click comes just before the first cut opens.
    static partial class SamuraiArt
    {
        public static SamuraiStroke StrokeOf(string beat) =>
            beat.StartsWith("noto", System.StringComparison.Ordinal) || beat == "ghost" ? SamuraiStroke.Home
            : beat.StartsWith("open", System.StringComparison.Ordinal) ? SamuraiStroke.Open
            : beat.StartsWith("lotus", System.StringComparison.Ordinal) ? SamuraiStroke.Bloom
            : beat.StartsWith("cut", System.StringComparison.Ordinal) ? SamuraiStroke.Cut
            : beat is "ring" or "moon" or "spin" or "spin2" or "turn" or "core" ? SamuraiStroke.Round
            : beat.StartsWith("gust", System.StringComparison.Ordinal) ? SamuraiStroke.Gust
            : beat.StartsWith("petal", System.StringComparison.Ordinal) || beat.StartsWith("bloom", System.StringComparison.Ordinal) || beat.StartsWith("heart", System.StringComparison.Ordinal) || beat == "fall" ? SamuraiStroke.None
            : SamuraiStroke.Sweep;

        // The click comes this long before the first of the cuts opens.
        public const float ClickBefore = 0.12f;
        // How long before it lands a cut out of the scabbard is eased out.
        public const float PullSeconds = 0.4f;

        static float SecondsOf(SamuraiPose pose) => Enumerable.Range(0, FramesOf(pose)).Sum(f => FrameSeconds(pose, f));

        public static float StrokeSeconds => SecondsOf(SamuraiPose.Draw);
        public static float FlickSeconds => SecondsOf(SamuraiPose.Chiburi);

        // The frame of a pose played by its own times, so long after it began; its last once it is over.
        public static int FrameAt(SamuraiPose pose, float since)
        {
            int last = FramesOf(pose) - 1;
            for (int f = 0; f < last; f++)
            {
                since -= FrameSeconds(pose, f);
                if (since < 0) return f;
            }
            return last;
        }

        // The blade going home over the whole of its warning, u from 0 to 1: held out low a moment, laid to the mouth of
        // the scabbard, then slid in, slower than she ever does it in a fight.
        public static (SamuraiPose Pose, int Frame) Homeward(float u)
        {
            if (u < 0.22f) return (SamuraiPose.Chiburi, FramesOf(SamuraiPose.Chiburi) - 1);
            return (SamuraiPose.Homing, System.Math.Min(HomingFrames.Length - 1, (int)((u - 0.22f) / 0.78f * HomingFrames.Length)));
        }

        // A tile a cut hangs over: a few petals sliced off the air, lying where they fell, each with the shade it throws.
        // The line itself is drawn over it, whole (WorldView.ShrineSamurai.cs).
        public static PixelImage SeveredTile(int mask, int variant)
        {
            const int S = TileArt.Size;
            var image = new PixelImage(S, S);
            Rgba shade = new Rgba(20, 8, 16, 90), petal = new Rgba(255, 178, 206, 225), deep = new Rgba(214, 104, 146, 225), pale = new Rgba(255, 226, 236, 235);
            int petals = 2 + (int)(PixelNoise.Hash(variant, mask, 941) % 2);
            for (int k = 0; k < petals; k++)
            {
                int x = 1 + (int)(PixelNoise.Hash(k, variant, 943 + mask) % (S - 4)), y = 1 + (int)(PixelNoise.Hash(k, variant, 947 + mask) % (S - 4));
                bool lying = PixelNoise.Hash(k, variant, 953) % 2 == 0;
                image[x + 1, y + 2] = shade;
                image[x + 2, y + 1] = shade;
                image[x, y] = pale;
                image[x + 1, y] = petal;
                image[lying ? x + 2 : x, lying ? y : y + 1] = petal;
                image[x + 1, y + 1] = deep;
            }
            return image;
        }
    }
}
