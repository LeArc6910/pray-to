using System;

namespace Game.Client
{
    // A line that turns (N4, Docs/Bosses.md "도는 선"): a beam of pale light any length and width, for a boss whose sheet
    // uses one before it has a picture of its own, and the arrowhead that shows which way it goes. It lies on its side:
    // from its start at the left to its end at the right.
    static partial class ForceArt
    {
        static readonly Rgba BeamRim = new Rgba(92, 40, 118);
        static readonly Rgba BeamDeep = new Rgba(158, 74, 188);
        static readonly Rgba BeamMain = new Rgba(214, 138, 232);
        static readonly Rgba BeamLight = new Rgba(248, 210, 250);
        static readonly Rgba BeamCore = new Rgba(255, 250, 255);

        // widthPx tall, as wide as it strikes. A dark rim that keeps it off any floor, the body, and a bright core whose
        // beads run out along it a quarter of Period a frame; its last pixels round off.
        public static PixelImage SweepBand(int lengthPx, int widthPx, int frame)
        {
            lengthPx = Math.Max(1, lengthPx);
            widthPx = Math.Max(3, widthPx);
            frame = Loop(frame, Frames);
            var image = new PixelImage(lengthPx, widthPx);
            float middle = (widthPx - 1) / 2f;
            for (int y = 0; y < widthPx; y++)
            {
                float off = Math.Abs(y - middle) / Math.Max(1, middle);
                int trim = (int)Math.Round(off * off * Math.Min(5, widthPx / 2));
                for (int x = 0; x < lengthPx - trim; x++)
                {
                    int run = Wrap(x - frame * Period / Frames);
                    // The core swells where a bead passes.
                    float core = run % 16 < 6 ? 0.42f : 0.22f;
                    uint h = PixelNoise.Hash(run, y, 640);
                    bool end = x >= lengthPx - trim - 1;
                    image[x, y] = y == 0 || y == widthPx - 1 || end ? BeamRim.WithAlpha(235)
                        : off <= core ? BeamCore
                        : off <= core + 0.25f ? (h % 5 == 0 ? BeamCore : BeamLight).WithAlpha(250)
                        : off <= 0.8f ? (h % 6 == 0 ? BeamLight : BeamMain).WithAlpha(240)
                        : (h % 4 == 0 ? BeamMain : BeamDeep).WithAlpha(235);
                }
            }
            return image;
        }

        // An arrowhead pointing right, light with a dark rim.
        public static PixelImage SweepHead()
        {
            string[] rows =
            {
                "##.....",
                "#o##...",
                ".#oo##.",
                "..#ooo#",
                ".#oo##.",
                "#o##...",
                "##.....",
            };
            var image = new PixelImage(rows[0].Length, rows.Length);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] != '.') image[x, y] = rows[y][x] == '#' ? BeamRim : BeamCore;
            return image;
        }
    }
}
