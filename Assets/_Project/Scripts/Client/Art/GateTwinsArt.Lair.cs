namespace Game.Client
{
    // The gate twins' hall (Docs/EndgameBosses.md 2.3): the black castle's shut gate they guard, and the wall of ice
    // that runs down the middle of the floor.
    static partial class GateTwinsArt
    {
        // ---- The black gate: two leaves shut, Frost's mark on the left, Ember's on the right. 80 by 64 (five cells
        // by four); its bottom row stands on the floor. glow: 0 dark, to 1 the marks and the seam blazing (the door
        // vow). ----

        public const int GateWidth = 80;
        public const int GateHeight = 64;

        public static PixelImage BlackGate() => BlackGate(0);

        public static PixelImage BlackGate(float glow)
        {
            glow = Clamp01(glow);
            var image = new PixelImage(GateWidth, GateHeight);
            var edge = new Rgba(4, 4, 8);
            var stone = new Rgba(40, 38, 48);
            var stoneLight = new Rgba(64, 62, 76);
            var stoneDark = new Rgba(24, 22, 30);
            var wood = new Rgba(22, 20, 28);
            var woodLight = new Rgba(34, 32, 42);
            var woodDark = new Rgba(13, 12, 18);
            var iron = new Rgba(58, 60, 72);
            var ironLight = new Rgba(96, 100, 116);
            const int frame = 6;
            for (int y = 0; y < GateHeight; y++)
                for (int x = 0; x < GateWidth; x++)
                {
                    // A pointed arch: the top corners cut away.
                    int fromSide = System.Math.Min(x, GateWidth - 1 - x);
                    int cut = y < 14 ? (14 - y) * (14 - y) / 12 : 0;
                    if (fromSide < cut) continue;
                    bool inFrame = fromSide < cut + frame || y < frame + (fromSide < 30 ? (30 - fromSide) / 6 : 0);
                    if (inFrame)
                    {
                        // The stone frame: blocks, each lit on its top.
                        int block = (y + (fromSide / 3) * 2) % 9;
                        image[x, y] = block == 0 ? stoneDark : block == 1 ? stoneLight : stone;
                        if ((PixelNoise.Hash(x / 2, y / 2, 131) & 7) == 0) image[x, y] = stoneDark;
                        continue;
                    }
                    // The leaves: tall planks, lighter at their left edge; the seam down the middle.
                    int leafX = x < GateWidth / 2 ? x : GateWidth - 1 - x;
                    int plank = (leafX - frame) % 6;
                    var c = plank == 0 ? woodDark : plank == 1 ? woodLight : wood;
                    if ((PixelNoise.Hash(x, y / 5, 137) & 15) == 0) c = woodDark;
                    if (x == GateWidth / 2 - 1 || x == GateWidth / 2) c = edge;
                    image[x, y] = c;
                }
            // Iron bands across each leaf, studded.
            foreach (int by in new[] { 18, 48 })
                for (int x = frame; x < GateWidth - frame; x++)
                {
                    if (x == GateWidth / 2 - 1 || x == GateWidth / 2) continue;
                    if (image[x, by].A == 0) continue;
                    image[x, by] = ironLight;
                    image[x, by + 1] = iron;
                    image[x, by + 2] = iron.Scale(0.6f);
                    if (x % 6 == 3) image[x, by + 1] = ironLight;
                }
            // Ring handles by the seam.
            foreach (int hx in new[] { GateWidth / 2 - 6, GateWidth / 2 + 4 })
            {
                image[hx, 36] = ironLight;
                image[hx + 1, 36] = ironLight;
                image[hx - 1, 37] = iron;
                image[hx + 2, 37] = iron;
                image[hx - 1, 38] = iron;
                image[hx + 2, 38] = iron;
                image[hx, 39] = ironLight;
                image[hx + 1, 39] = iron;
            }
            // Frost's mark on the left leaf: a six-armed star of ice.
            var cold = new Rgba(52, 84, 124).Mix(Bright(false), glow);
            var coldDim = new Rgba(34, 54, 86).Mix(Plain(false), glow);
            int fx = 23, fy = 33;
            for (int k = -7; k <= 7; k++)
            {
                image[fx, fy + k] = cold;
                image[fx + k * 6 / 7, fy + k / 2] = cold;
                image[fx + k * 6 / 7, fy - k / 2] = cold;
            }
            foreach (int s in new[] { -1, 1 })
            {
                image[fx - 1, fy + s * 5] = coldDim;
                image[fx + 1, fy + s * 5] = coldDim;
                image[fx - 2, fy + s * 6] = coldDim;
                image[fx + 2, fy + s * 6] = coldDim;
                image[fx + s * 4, fy - 4] = coldDim;
                image[fx + s * 4, fy + 4] = coldDim;
                image[fx + s * 6, fy - 1] = coldDim;
                image[fx + s * 6, fy + 1] = coldDim;
            }
            image[fx, fy] = Rgba.White.Mix(cold, 1 - glow * 0.8f);
            // Ember's on the right: a flame.
            var hot = new Rgba(124, 44, 20).Mix(Bright(true), glow);
            var hotDim = new Rgba(84, 26, 14).Mix(Plain(true), glow);
            int ex = 56, ey = 40;
            string[] flame =
            {
                "....#....",
                "....#....",
                "...##....",
                "...##.#..",
                "..###.#..",
                "..#####..",
                ".##o###..",
                ".#ooo###.",
                "##ooo####",
                "##oooo###",
                "###ooo###",
                ".###o###.",
                ".#######.",
                "..#####..",
                "...###...",
            };
            for (int y = 0; y < flame.Length; y++)
                for (int x = 0; x < 9; x++)
                {
                    char ch = flame[y][x];
                    if (ch == '.') continue;
                    image[ex - 4 + x, ey - 14 + y + 1] = ch == 'o' ? hot : hotDim;
                }
            // The sill: the floor's shadow at the foot.
            for (int x = 0; x < GateWidth; x++)
                if (image[x, GateHeight - 1].A > 0) image[x, GateHeight - 1] = edge;
            Outline(image, edge);
            if (glow > 0.02f)
            {
                // The seam lit: cold up its left side, fire up its right, and light leaking under the bands.
                for (int y = frame + 6; y < GateHeight - 1; y++)
                {
                    float flick = 0.7f + 0.3f * PixelNoise.Value(0, y, 139);
                    image[GateWidth / 2 - 1, y] = edge.Mix(Bright(false), glow * flick);
                    image[GateWidth / 2, y] = edge.Mix(Bright(true), glow * flick);
                    image.Blend(GateWidth / 2 - 2, y, Plain(false).WithAlpha((int)(170 * glow * flick)));
                    image.Blend(GateWidth / 2 + 1, y, Plain(true).WithAlpha((int)(170 * glow * flick)));
                    if (glow > 0.5f)
                    {
                        image.Blend(GateWidth / 2 - 3, y, Plain(false).WithAlpha((int)(120 * (glow - 0.5f) * 2 * flick)));
                        image.Blend(GateWidth / 2 + 2, y, Plain(true).WithAlpha((int)(120 * (glow - 0.5f) * 2 * flick)));
                    }
                }
                // The marks' own light on the planks round them.
                for (int y = 0; y < GateHeight; y++)
                    for (int x = frame; x < GateWidth - frame; x++)
                    {
                        bool left = x < GateWidth / 2;
                        float dx = x - (left ? fx : ex), dy = y - (left ? fy : ey - 6);
                        float far = (float)System.Math.Sqrt(dx * dx + dy * dy);
                        if (far > 15 || image[x, y].A == 0) continue;
                        var c = image[x, y];
                        if (c.R + c.G + c.B > 300) continue;
                        image[x, y] = c.Mix(Plain(!left), glow * 0.4f * (1 - far / 15));
                    }
            }
            return image;
        }

        // ---- A cell of the ice wall that runs up and down the middle of the hall. 16 wide, 30 tall: the bottom 16
        // rows are the floor cell, the 14 above are its height (drawn over the cell behind). shape: one of three cuts
        // (IceColumnShapes). top: the wall goes on in the cell above (north); bottom: it goes on in the cell below
        // (south). Where it does not, that end is finished: a broken crest at the north end, the wall's face down to
        // the floor at the south end. Cells are drawn from the top of the hall down. ----

        public const int IceColumnWidth = 16;
        public const int IceColumnHeight = 30;
        public const int IceColumnShapes = 3;

        public static PixelImage IceWall(int shape, bool top, bool bottom)
        {
            shape = ((shape % IceColumnShapes) + IceColumnShapes) % IceColumnShapes;
            var image = new PixelImage(IceColumnWidth, IceColumnHeight);
            var edge = new Rgba(12, 26, 58);
            var crest = new Rgba(240, 250, 255);
            var topLight = new Rgba(206, 236, 250);
            var topPlain = new Rgba(160, 208, 238);
            var topShade = new Rgba(118, 172, 216);
            var face = new Rgba(78, 132, 190);
            var faceDark = new Rgba(40, 80, 144);
            const int rise = 14;
            // The wall's top: a ridge four to twelve across, its west slope lit, its east in shade, wandering a
            // little by shape but meeting the next cell at the same columns (3 and 12) at both ends.
            int topFrom = top ? 0 : 3;
            int topTo = bottom ? IceColumnHeight - 1 : IceColumnHeight - 1 - rise;
            for (int y = topFrom; y <= topTo; y++)
            {
                int row = y % 16;
                float ends = System.Math.Min(row, 15 - row) / 7.5f;
                int wander = Round((PixelNoise.Value(row / 3, shape, 149) - 0.5f) * 2.4f * System.Math.Min(1, ends * 2));
                int from = 3 + wander, to = 12 + wander;
                if (!top && y < 6) { from += 6 - y; to -= (6 - y) / 2; }
                int ridge = (from + to) / 2 - 1 + ((row / 4 + shape) % 2);
                for (int x = from; x <= to; x++)
                {
                    Rgba c;
                    if (x == from) c = crest;
                    else if (x < ridge) c = ((x + row * 2 + shape * 3) / 5) % 2 == 0 ? topLight : topLight.Mix(topPlain, 0.6f);
                    else if (x == ridge) c = crest;
                    else if (x < to - 1) c = ((x * 2 - row + 40 + shape * 5) / 6) % 2 == 0 ? topPlain : topShade;
                    else c = face;
                    image[x, y] = c;
                }
                // Splinters standing off the ridge, by shape.
                if ((row + shape * 5) % 11 == 2 && image.Inside(ridge + 2, y - 1) && y > topFrom)
                {
                    image[ridge + 2, y] = crest;
                    image[ridge + 2, y - 1] = crest;
                }
            }
            if (!bottom)
            {
                // The south end: the wall's cut face down to the floor, streaked, and frost at its foot.
                for (int y = topTo + 1; y < IceColumnHeight - 1; y++)
                    for (int x = 3; x <= 12; x++)
                    {
                        float streak = PixelNoise.Value(x, shape, 151);
                        float down = (y - topTo) / (float)rise;
                        var c = (streak > 0.72f ? face.Mix(topPlain, 0.5f) : streak < 0.3f ? faceDark : face).Mix(faceDark, down * 0.6f);
                        if (y == topTo + 1) c = crest;
                        image[x, y] = c;
                    }
                for (int x = 2; x <= 13; x++)
                    if (PixelNoise.Value(x, shape, 157) > 0.3f) image[x, IceColumnHeight - 1] = new Rgba(196, 230, 248, 210);
            }
            // The outline down both sides and round the ends, but not across the joins.
            var set = new bool[IceColumnWidth, IceColumnHeight];
            for (int y = 0; y < IceColumnHeight; y++)
                for (int x = 0; x < IceColumnWidth; x++) set[x, y] = image[x, y].A > 0;
            for (int y = 0; y < IceColumnHeight; y++)
                for (int x = 0; x < IceColumnWidth; x++)
                {
                    if (set[x, y]) continue;
                    bool side = x > 0 && set[x - 1, y] || x < IceColumnWidth - 1 && set[x + 1, y];
                    bool above = y < IceColumnHeight - 1 && set[x, y + 1], below = y > 0 && set[x, y - 1];
                    if (side || above || below) image[x, y] = edge;
                }
            return image;
        }
    }
}
