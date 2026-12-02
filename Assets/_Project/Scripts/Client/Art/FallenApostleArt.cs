using System.Collections.Generic;

namespace Game.Client
{
    // The fallen apostle of the forgotten sanctum (2026-12-03, Docs/PostEndingBosses.md EB10, first pass): the chosen
    // local-AI concept (Docs/ArtSources.md), turned five ways and baked in code (FallenApostleArt.Rows.cs) rather than
    // split into moving parts, so every view is the real picture but every pose only bobs the whole body (no
    // attack-specific wind-ups yet). It uses the engine's own BossPose directly, so WorldView's generic boss path
    // (WorldView.cs, the block after every named boss's own AnimateX) draws and sizes it with no dedicated WorldView
    // file. Faces right; WorldView flips it for the left.
    static partial class FallenApostleArt
    {
        public const int Width = 112;
        public const int Height = 112;
        static readonly Rgba Outline = Rgba.Hex("#0C0C10");

        static readonly Dictionary<BossView, PixelImage> Baked = new Dictionary<BossView, PixelImage>();

        static PixelImage Baseline(BossView view)
        {
            if (Baked.TryGetValue(view, out var image)) return image;
            var rows = view switch
            {
                BossView.Front => FrontRows,
                BossView.FrontSide => FrontSideRows,
                BossView.Side => SideRows,
                BossView.BackSide => BackSideRows,
                _ => BackRows,
            };
            return Baked[view] = PixelImage.FromRows(Palette, rows).Outlined(Outline);
        }

        // Idle breathes a pixel over two frames; every other pose holds its one stance (no part map yet to move
        // separately for a wind-up or a strike).
        public static int FramesOf(BossPose pose) => pose == BossPose.Idle ? 2 : 1;

        public static PixelImage Draw(BossView view, BossPose pose, int frame)
        {
            frame = ((frame % FramesOf(pose)) + FramesOf(pose)) % FramesOf(pose);
            int bob = pose == BossPose.Idle ? (frame == 1 ? -1 : 0)
                : pose == BossPose.Windup ? -2
                : pose == BossPose.Strike ? 1
                : 0;
            var image = Baseline(view);
            return bob == 0 ? image : image.Shifted(bob);
        }
    }
}
