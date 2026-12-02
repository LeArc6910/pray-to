using System;

namespace Game.Client
{
    // The fallen apostle of the forgotten sanctum (2026-12-03, Docs/PostEndingBosses.md EB10, first pass): a slender
    // winged figure in a pale robe, two black feathered wings and a straight blade. Drawn procedurally rather than
    // from a baked picture (Docs/ArtSources.md "사도 그림 적용은 미룸": the chosen concept art still needs a part map,
    // which is hand work), so it has a real look instead of the default fallback while that is pending. It uses the
    // engine's own BossPose directly (no attack-specific stances yet), so WorldView's generic boss path (WorldView.cs,
    // the block after every named boss's own AnimateX) draws and sizes it with no dedicated WorldView file. Faces
    // right; WorldView flips it for the left.
    static class FallenApostleArt
    {
        public const int Width = 40;
        public const int Height = 52;

        static readonly Rgba Robe = Rgba.Hex("#E8E4D8");
        static readonly Rgba RobeShade = Rgba.Hex("#B8B2A0");
        static readonly Rgba RobeDark = Rgba.Hex("#8C8672");
        static readonly Rgba Wing = Rgba.Hex("#14141A");
        static readonly Rgba WingEdge = Rgba.Hex("#5A3EB8");
        static readonly Rgba Skin = Rgba.Hex("#E8C8A8");
        static readonly Rgba Hair = Rgba.Hex("#2A2A32");
        static readonly Rgba Blade = Rgba.Hex("#D8E0EC");
        static readonly Rgba BladeGlow = Rgba.Hex("#8CC8FF");
        static readonly Rgba Halo = Rgba.Hex("#C8C0E0");
        static readonly Rgba Outline = Rgba.Hex("#0C0C10");

        // Idle breathes over two frames; every other pose holds its one stance (no attack-specific wind-ups yet).
        public static int FramesOf(BossPose pose) => pose == BossPose.Idle ? 2 : 1;

        public static PixelImage Draw(BossView view, BossPose pose, int frame)
        {
            frame = ((frame % FramesOf(pose)) + FramesOf(pose)) % FramesOf(pose);
            var image = new PixelImage(Width, Height);
            void Set(int x, int y, Rgba c)
            {
                if (image.Inside(x, y)) image[x, y] = c;
            }

            int cx = Width / 2;
            // How far the view has turned the face toward the right (0 front/back, 1 three-quarter, 2 side).
            int turn = view == BossView.Side ? 2 : view == BossView.FrontSide || view == BossView.BackSide ? 1 : 0;
            bool behind = view == BossView.Back || view == BossView.BackSide;
            int bob = pose == BossPose.Idle ? (frame == 1 ? -1 : 0)
                : pose == BossPose.Windup ? -2
                : pose == BossPose.Strike ? 1
                : 0;
            int lean = pose == BossPose.Charge ? 3 : 0;
            float spread = pose == BossPose.Roar ? 1.35f : pose == BossPose.Windup ? 0.85f : 1f;
            float narrow = turn == 2 ? 0.6f : turn == 1 ? 0.8f : 1f;

            // The wings: two tapering rows of feathers from the shoulders, spread wide for the roar and tucked low
            // leaning into a charge. The far one is hidden side-on.
            int shoulderY = 16 + bob;
            int wingSpan = (int)(15 * spread * narrow);
            int wingDroop = pose == BossPose.Charge ? 7 : 2;
            for (int side = -1; side <= 1; side += 2)
            {
                if (side < 0 && turn == 2) continue;
                for (int i = 0; i <= wingSpan; i++)
                {
                    int wx = cx + side * (3 + i) - lean / 2;
                    int wy = shoulderY + i / 3 + i * wingDroop / Math.Max(1, wingSpan);
                    Set(wx, wy, i < 2 ? WingEdge : Wing);
                    Set(wx, wy + 1, Wing);
                }
            }

            // The legs, under the hem.
            for (int y = 40; y < 48; y++)
            {
                Set(cx - 3, y + bob / 2, RobeDark);
                Set(cx + 3, y + bob / 2, RobeDark);
            }

            // The robe: a dress tapering out toward the hem, a lit edge on the near side and a shaded one on the far.
            for (int y = 18; y < 42; y++)
            {
                int half = (int)((3 + (y - 18) * 6 / 24f) * narrow);
                for (int x = cx - half; x <= cx + half; x++)
                {
                    var color = x <= cx - half + 1 ? Robe : x >= cx + half - 1 ? RobeShade : (x + y) % 5 == 0 ? RobeShade : Robe;
                    Set(x + lean / 3, y + bob, color);
                }
            }

            // The torso and head, with a faint halo above it.
            for (int y = 8; y < 20; y++)
            {
                int half = y < 12 ? 3 : 4;
                for (int x = cx - half; x <= cx + half; x++) Set(x + lean / 2, y + bob, y < 12 ? Skin : Robe);
            }
            if (!behind)
            {
                Set(cx - 1 + turn, 9 + bob, Hair);
                Set(cx + 1, 9 + bob, Hair);
            }
            else
            {
                for (int y = 8; y < 12; y++) Set(cx, y + bob, Hair);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * MathF.PI * 2;
                int hx = cx + (int)MathF.Round(MathF.Cos(a) * 5);
                int hy = 5 + bob + (int)MathF.Round(MathF.Sin(a) * 2);
                Set(hx, hy, Halo);
            }

            // The blade: low at rest, raised on the wind-up, swept out level on the strike, held back in the roar.
            int handX = cx + 5 + turn, handY = 26 + bob;
            const int bladeLen = 14;
            float angle = (pose switch
            {
                BossPose.Windup => -70f,
                BossPose.Strike => -10f,
                BossPose.Charge => -30f,
                BossPose.Roar => -90f,
                _ => -45f,
            }) * MathF.PI / 180f;
            for (int i = 0; i < bladeLen; i++)
            {
                int bx = handX + (int)MathF.Round(MathF.Cos(angle) * i);
                int by = handY + (int)MathF.Round(MathF.Sin(angle) * i);
                Set(bx, by, i > bladeLen - 4 ? BladeGlow : Blade);
            }
            Set(handX, handY, RobeDark);

            return image.Outlined(Outline);
        }
    }
}
