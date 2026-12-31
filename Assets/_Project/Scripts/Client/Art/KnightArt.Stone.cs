using System;

namespace Game.Client
{
    // The hall's own flagstones as the black knight's hammer moves them (Docs/BossRemake.md 4.1): square blocks of iron
    // grey stone pushed up out of the floor, seen a little from above, with a glow in the gap they leave.
    static partial class KnightArt
    {
        // What shows in the gap round a block: the red of the deep under the floor, or the cold of his blue blows.
        public enum StoneGap { Dark, Red, Cold }

        // A block turns by an eighth of a right angle at a time.
        public const int StoneTurns = 16;
        public const float StoneTurn = 11.25f;

        public static int StoneTurnOf(float degrees) => (((int)MathF.Round(degrees / StoneTurn) % StoneTurns) + StoneTurns) % StoneTurns;

        // A block wide along its own way (turn, counterclockwise from the right) and deep across it, standing tall out
        // of the floor. Worn 0 whole, 1 cracked, 2 nearly broken. The picture's middle is the middle of its foot.
        public static PixelImage Stone(int wide, int deep, int turn, int tall, StoneGap gap, int worn, int kind)
        {
            float angle = turn * StoneTurn * MathF.PI / 180, cos = MathF.Cos(angle), sin = MathF.Sin(angle);
            float halfW = wide / 2f, halfD = deep / 2f;
            int half = (int)MathF.Ceiling(MathF.Max(MathF.Abs(cos) * halfW + MathF.Abs(sin) * halfD, MathF.Abs(sin) * halfW + MathF.Abs(cos) * halfD)) + 2;
            int width = half * 2, height = (half + tall) * 2;
            var image = new PixelImage(width, height);
            // Along and across the block of a pixel of the floor (y down).
            (float U, float V) Local(int x, int y)
            {
                float dx = x + 0.5f - width / 2f, dy = height / 2f - y - 0.5f;
                return (dx * cos + dy * sin, -dx * sin + dy * cos);
            }
            bool Foot(int x, int y, float more = 0)
            {
                var (u, v) = Local(x, y);
                if (MathF.Abs(u) > halfW + more || MathF.Abs(v) > halfD + more) return false;
                // Each broken in its own way: a corner off, a larger one off another, a bite out of one side, or whole.
                if (tall == 0 || kind == 0) return true;
                float su = (kind & 1) == 0 ? 1 : -1, sv = kind < 3 ? 1 : -1, off = MathF.Min(wide, deep) * (kind == 2 ? 0.42f : 0.28f);
                if (kind == 4) return MathF.Abs(u - halfW * 0.2f) + (halfD + more + v) * 1.2f > off * 0.8f;
                return halfW + more - u * su + (halfD + more - v * sv) * 1.3f > off + 1.5f * MathF.Sin(u * 1.3f + kind);
            }
            Rgba light = Rgba.Hex("#A8A1AD"), top = Rgba.Hex("#6E6874"), dull = Rgba.Hex("#5F5965"), seam = Rgba.Hex("#3C3741");
            Rgba wall = Rgba.Hex("#403B46"), shade = Rgba.Hex("#2C2832"), dark = Rgba.Hex("#17131A");
            Rgba glow = gap == StoneGap.Red ? Rgba.Hex("#D23A3A") : gap == StoneGap.Cold ? Rgba.Hex("#6FB8E8") : dark;
            Rgba deepGlow = gap == StoneGap.Red ? Rgba.Hex("#7A1620") : gap == StoneGap.Cold ? Rgba.Hex("#2C5688") : dark;
            // The gap round its foot.
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (Foot(x, y, 1.5f)) image[x, y] = tall == 0 || gap == StoneGap.Dark ? dark : Foot(x, y, 0.6f) ? glow : deepGlow;
            // Which of the two faces that show is which: they meet under the lowest corner.
            int corner = width / 2;
            float lowest = float.MinValue;
            for (int k = 0; k < 4; k++)
            {
                float u = (k & 1) == 0 ? halfW : -halfW, v = k < 2 ? halfD : -halfD;
                float px = u * cos - v * sin, py = -(u * sin + v * cos);
                if (py <= lowest + 0.5f) continue;
                (lowest, corner) = (py, (int)(px + width / 2f));
            }
            bool square = turn % 8 == 0;
            for (int x = 0; x < width; x++)
            {
                int from = -1, to = -1;
                for (int y = 0; y < height; y++)
                    if (Foot(x, y))
                    {
                        if (from < 0) from = y;
                        to = y;
                    }
                if (from < 0) continue;
                for (int y = from - tall; y <= to; y++)
                {
                    if (y > to - tall)
                    {
                        // A face: lit on the left, dark on the right, red light licking up its foot.
                        int up = to - y;
                        var face = square || x < corner ? wall : shade;
                        if (PixelNoise.Hash(x / 3, y / 2, 3001 + kind) % 7 == 0) face = shade;
                        if (gap != StoneGap.Dark && up < 1 + tall / 6) face = up == 0 ? glow : deepGlow;
                        if (y == to - tall + 1) face = seam;
                        // The crack in its top runs on down its side.
                        int split = width / 2 + (int)((kind * 7 % 11 - 5) * wide / 24f) + ((up / 3 + kind) & 1);
                        if (tall >= 8 && wide >= 14 && x == split) face = dark;
                        else if (tall >= 8 && wide >= 14 && x == split + 1 && kind != 0) face = seam;
                        image[x, y] = face;
                        continue;
                    }
                    var (u, v) = Local(x, y + tall);
                    float edge = MathF.Min(halfW - MathF.Abs(u), halfD - MathF.Abs(v));
                    // The rim away from the viewer and to the left catches the light.
                    bool lit = !Foot(x - 1, y + tall) || !Foot(x, y + tall - 1);
                    var c = PixelNoise.Hash((int)MathF.Floor(u / 3), (int)MathF.Floor(v / 3), 3011 + kind) % 5 == 0 ? dull : top;
                    if (lit) c = light;
                    else if (edge < 1) c = dull;
                    // A mason's border cut into the face, on stones large enough for one.
                    else if (MathF.Min(wide, deep) >= 30 && edge >= 5 && edge < 6) c = seam;
                    else if (MathF.Min(wide, deep) >= 30 && edge >= 6 && edge < 7 && v > 0) c = light;
                    // Cracks across it, one from the start and more as it is broken.
                    int cuts = (MathF.Min(wide, deep) >= 20 ? 1 : 0) + worn * 2;
                    for (int k = 0; k < cuts; k++)
                    {
                        float lean = (PixelNoise.Hash(k, kind, 3021) % 100) / 100f * MathF.PI, off = ((PixelNoise.Hash(k, kind, 3023) % 100) / 100f - 0.5f) * MathF.Min(wide, deep) * 0.6f;
                        float along = u * MathF.Cos(lean) + v * MathF.Sin(lean), across = -u * MathF.Sin(lean) + v * MathF.Cos(lean) - off + 2.2f * MathF.Sin(along * 0.45f + k * 2 + kind);
                        if (MathF.Abs(across) >= 0.8f || along * ((k & 1) == 0 ? 1 : -1) < -MathF.Min(wide, deep) * 0.15f) continue;
                        c = gap == StoneGap.Dark || worn == 0 ? seam : glow;
                        if (gap == StoneGap.Dark && worn > 1) c = dark;
                    }
                    image[x, y] = c;
                }
            }
            return image;
        }

        // A piece of floor his blow has jarred loose, as the scar under a mark (written over the shared one's buffer): the
        // flagstones out of line, some sunk, some tipped to the light, red showing in a few of the gaps, and the outer
        // ones missing here and there so that it ends in steps and not along a ruler.
        public static void StoneScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            const int side = 14;
            int w = field.Width, h = field.Height;
            float cos = field.Cos, sin = field.Sin;
            if (cos * cos + sin * sin < 0.5f) (cos, sin) = (1, 0);
            Rgba joint = Rgba.Hex("#0C090E"), sunk = Rgba.Hex("#17141B"), lit = Rgba.Hex("#8C8690"), pale = Rgba.Hex("#5C5662"), red = Rgba.Hex("#8A1822");
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x];
                    buffer[at + 3] = 0;
                    if (depth < 2) continue;
                    float dx = (x + 0.5f - field.OriginX) * field.Scale, dy = (field.OriginY - y - 0.5f) * field.Scale;
                    float u = dx * cos + dy * sin, v = -dx * sin + dy * cos + side / 2f;
                    int line = (int)MathF.Floor(v / side);
                    float shifted = u + ((line & 1) == 0 ? 0 : side / 2f);
                    int stone = (int)MathF.Floor(shifted / side);
                    float a = shifted - stone * side, b = v - line * side;
                    uint chance = PixelNoise.Hash(stone, line, 3041 + seed) % 100;
                    if (depth * field.Scale < side && chance < 45) continue;
                    void Lay(Rgba c, float alpha)
                    {
                        buffer[at] = c.R;
                        buffer[at + 1] = c.G;
                        buffer[at + 2] = c.B;
                        buffer[at + 3] = (byte)(255 * alpha);
                    }
                    bool gap = a < 1.5f || b < 1.5f;
                    if (gap) Lay(chance % 9 == 0 ? red : joint, 0.85f);
                    else if (chance < 38) Lay(sunk, 0.6f);
                    else if (chance > 78)
                    {
                        bool rim = b > side - 2 || a < 2.8f;
                        Lay(rim ? lit : pale, rim ? 0.75f : 0.4f);
                    }
                    else if (b > side - 1.2f) Lay(pale, 0.55f);
                }
            }
        }
    }
}
