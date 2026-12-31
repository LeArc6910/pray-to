using System;

namespace Game.Client
{
    // 갱도 붕괴: the working the vein eater brings down (Docs/BossUltimate.md 5). A floor of trodden slag with rails through
    // it, props of timber along the rock, and the lamps the miners left, that go out one after another.
    static class VeinMineArt
    {
        public const int Across = VeinSectionArt.Across;
        const int Size = UltimateArt.ChunkSize;

        public static readonly Rgba Beyond = Rgba.Hex("#0C0B10");
        static readonly Rgba Ink = Rgba.Hex("#0E0C12"), Slag = Rgba.Hex("#2F2D35"), SlagLit = Rgba.Hex("#3D3A43"), SlagLow = Rgba.Hex("#24222A");
        static readonly Rgba Rock = Rgba.Hex("#17151C"), RockLit = Rgba.Hex("#25222B"), Lip = Rgba.Hex("#575058");
        static readonly Rgba WoodDark = Rgba.Hex("#3A2618"), Wood = Rgba.Hex("#5E4027"), WoodLit = Rgba.Hex("#8A6239"), WoodPale = Rgba.Hex("#BC9058");
        static readonly Rgba Steel = Rgba.Hex("#6F7480"), SteelLit = Rgba.Hex("#A4ABB8");

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);

        // The rails, in tiles from the middle, y down: from the gate through to the far room, and off to those at the sides.
        static readonly (float X, float Y, float ToX, float ToY)[] Rails = { (0, 24, 0, -13.5f), (0, 2.5f, 12.5f, -4.5f), (0, 2.5f, -12.5f, -4.5f) };

        public static PixelImage Floor(int cx, int cy, Func<int, int, bool> rock)
        {
            const int m = 26;
            int left = (int)((cx - Across / 2f) * Size), up = (int)((cy - Across / 2f) * Size);
            var image = new PixelImage(Size, Size);
            var solid = VeinSectionArt.Rocks(left, up, m, rock);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int px = left + x, py = up + y, sx = x + m, sy = y + m;
                    if (solid[sx, sy])
                    {
                        // How far over the floor: the face of the rock, shored up with timber.
                        int over = 0;
                        for (int k = 1; k <= 20 && over == 0; k++) if (!solid[sx, sy + k]) over = k;
                        if (over > 0 && over <= 20) { image[x, y] = Shoring(px, over); continue; }
                        bool near = !solid[sx - 2, sy] || !solid[sx + 2, sy] || !solid[sx, sy - 2];
                        if (near) { image[x, y] = Lip; continue; }
                        float a = Smooth(px / 11f, py / 11f, 7301), b = Smooth(px / 11f, (py - 1) / 11f, 7301);
                        image[x, y] = (int)(a * 5) < (int)(b * 5) ? RockLit : Rock;
                        continue;
                    }
                    bool dark = solid[sx, sy - 4] || solid[sx - 2, sy] || solid[sx + 2, sy] || solid[sx, sy + 2];
                    var c = Rail(px, py) ?? Trodden(px, py);
                    image[x, y] = solid[sx, sy - 1] ? Ink : dark ? c.Mix(Ink, 0.55f) : c;
                }
            return image;
        }

        // The rock's face over the floor, over pixels up: a beam along its top, posts under it, darkness between.
        static Rgba Shoring(int px, int over)
        {
            int at = ((px % 40) + 40) % 40;
            if (over >= 15) return over == 20 ? Ink : over >= 18 ? WoodLit : over == 15 ? WoodDark : Wood;
            if (at < 6) return at == 0 || at == 5 ? WoodDark : at == 1 ? WoodLit : Wood;
            return over < 3 ? Ink : ((int)(Smooth(px / 7f, over / 6f, 7310) * 4) & 1) == 0 ? Rock : RockLit;
        }

        static Rgba Trodden(int px, int py)
        {
            float a = Smooth(px / 23f, py / 17f, 7320);
            var c = a > 0.62f ? SlagLit : a < 0.36f ? SlagLow : Slag;
            int gx = (int)MathF.Floor(px / 9f), gy = (int)MathF.Floor(py / 8f);
            float pick = PixelNoise.Value(gx, gy, 7321);
            if (pick < 0.16f)
            {
                float x = gx * 9 + 2 + 4 * PixelNoise.Value(gx, gy, 7322), y = gy * 8 + 2 + 3 * PixelNoise.Value(gx, gy, 7323), d = MathF.Abs(px - x) + MathF.Abs(py - y);
                if (d < 2.2f) return py < y ? c.Mix(Lip, 0.55f) : c.Mix(Ink, 0.4f);
            }
            return PixelNoise.Value(px, py, 7324) < 0.04f ? c.Mix(Ink, 0.3f) : c;
        }

        // Sleepers across, two rails over them.
        static Rgba? Rail(int px, int py)
        {
            Rgba? wood = null;
            foreach (var (x, y, tx, ty) in Rails)
            {
                float ax = x * 16, ay = y * 16, wx = (tx - x) * 16, wy = (ty - y) * 16, length = MathF.Sqrt(wx * wx + wy * wy);
                (wx, wy) = (wx / length, wy / length);
                float along = (px - ax) * wx + (py - ay) * wy, off = (px - ax) * -wy + (py - ay) * wx;
                if (along < 0 || along > length || MathF.Abs(off) > 11) continue;
                float rail = MathF.Abs(MathF.Abs(off) - 6.5f);
                if (rail < 1.1f) return off < 0 == wx <= 0 ? SteelLit.Mix(Slag, 0.3f) : Steel.Mix(Slag, 0.25f);
                float beat = along % 12;
                // Some are missing, some have slipped.
                if (beat < 4.4f && PixelNoise.Value((int)(along / 12), (int)x * 7 + (int)tx, 7330) > 0.14f) wood = beat < 1 ? Wood : beat > 3.4f ? Ink : WoodDark;
                else if (rail < 2.2f && wood == null) wood = Ink.Mix(Slag, 0.4f);
            }
            return wood;
        }

        // A lamp on its hook: lit two ways, or out.
        public const int LampWide = 14, LampTall = 22;

        public static PixelImage Lamp(int frame)
        {
            var image = new PixelImage(LampWide, LampTall);
            bool lit = frame < 2;
            for (int y = 0; y < LampTall; y++)
                for (int x = 0; x < LampWide; x++)
                {
                    float dx = MathF.Abs(x + 0.5f - LampWide / 2f);
                    if (y < 5) { if (dx < 1) image[x, y] = Steel; continue; }
                    if (y < 8) { if (dx < 1.6f + (y - 5) * 1.3f) image[x, y] = y == 5 ? Steel : Ink; continue; }
                    if (y >= 18) { if (dx < 5) image[x, y] = y == 18 ? Steel : Ink; continue; }
                    if (dx > 4.8f) continue;
                    if (dx > 3.8f) { image[x, y] = Ink; continue; }
                    float flame = dx + MathF.Abs(y - 14 + frame) * 0.7f;
                    image[x, y] = !lit ? Rgba.Hex("#1C2028") : flame < 2.2f ? Rgba.Hex("#FFF6D0") : flame < 4 ? Rgba.Hex("#FFC65A") : Rgba.Hex("#C8742A");
                }
            return image;
        }

        // The light it lays on the floor, in rings that let the floor through.
        public const int GlowSize = 144;

        public static PixelImage Glow()
        {
            var image = new PixelImage(GlowSize, GlowSize);
            for (int y = 0; y < GlowSize; y++)
                for (int x = 0; x < GlowSize; x++)
                {
                    float dx = x + 0.5f - GlowSize / 2f, dy = (y + 0.5f - GlowSize / 2f) * 1.15f, d = MathF.Sqrt(dx * dx + dy * dy) / (GlowSize / 2f);
                    if (d >= 1) continue;
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    int ring = (int)((1 - d) * 4 + (bayer + 0.5f) / 16);
                    if (ring > 0) image[x, y] = Rgba.White.WithAlpha(ring * 34);
                }
            return image;
        }

        // A beam of the roof come down along its mark: whole as it strikes, broken through after.
        public const int BeamLong = 288, BeamTall = 26;

        public static PixelImage Beam(int frame)
        {
            var image = new PixelImage(BeamLong, BeamTall);
            for (int x = 0; x < BeamLong; x++)
            {
                // Where it breaks, and how far each piece has jumped out of line.
                int piece = x < 92 ? 0 : x < 187 ? 1 : 2;
                float near = MathF.Min(MathF.Abs(x - 92), MathF.Abs(x - 187));
                if (frame > 0 && near < (frame == 1 ? 1.5f : 5) + 5 * PixelNoise.Value(x, 3, 7341)) continue;
                float off = frame == 0 ? 0 : (piece - 1) * (frame == 1 ? 1.6f : 3) + (x - (piece == 0 ? 46 : piece == 1 ? 140 : 237)) * (piece == 1 ? 0.03f : -0.022f) * frame;
                for (int y = 0; y < BeamTall; y++)
                {
                    float at = y + 0.5f - BeamTall / 2f - off;
                    if (MathF.Abs(at) > 7.5f || x < 2 || x > BeamLong - 3) continue;
                    bool band = x % 95 > 20 && x % 95 < 27;
                    var c = at < -6.5f || at > 6.5f ? Ink : at < -3 ? WoodPale : at > 3.4f ? WoodDark : (int)(Smooth(x / 26f, at / 1.6f, 7342) * 6) % 3 == 0 ? Wood : WoodLit;
                    image[x, y] = band && MathF.Abs(at) < 6.5f ? at < -2 ? SteelLit : Steel.Scale(0.7f) : c;
                }
            }
            return image;
        }

        // Daylight in at the end of the working, falling up the floor from the gate.
        public const int DayWide = 208, DayTall = 288;

        public static PixelImage Day()
        {
            var image = new PixelImage(DayWide, DayTall);
            for (int y = 0; y < DayTall; y++)
                for (int x = 0; x < DayWide; x++)
                {
                    float up = 1 - (y + 0.5f) / DayTall, half = 34 + 66 * up, off = MathF.Abs(x + 0.5f - DayWide / 2f);
                    if (off > half) continue;
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    float light = (1 - up) * 4.2f * MathF.Min(1, (half - off) / 14 + 0.25f);
                    int ring = (int)(light + (bayer + 0.5f) / 16);
                    if (ring > 0) image[x, y] = Rgba.Hex("#FFF3CC").WithAlpha(Math.Min(4, ring) * 46);
                }
            return image;
        }

        // Ground that has fallen in and will not come up again: a dark line and a bright one round it, open sides by the mask
        // (1 right, 2 up, 4 left, 8 down joined to more of it; 16, 32, 64 and 128 its corners from the upper right round by
        // the left), and only a breath of colour inside, for who stands there. Edge: the lines alone.
        public static PixelImage Haven(int mask, int frame, bool edgeOnly = false)
        {
            const int s = 16;
            var image = new PixelImage(s, s);
            var edge = frame == 0 ? Rgba.Hex("#7CF08A") : Rgba.Hex("#D6FFD0");
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int far = 99, right = s - 1 - x, down = s - 1 - y;
                    if ((mask & 1) == 0) far = Math.Min(far, right);
                    if ((mask & 2) == 0) far = Math.Min(far, y);
                    if ((mask & 4) == 0) far = Math.Min(far, x);
                    if ((mask & 8) == 0) far = Math.Min(far, down);
                    if ((mask & 16) == 0) far = Math.Min(far, Math.Max(right, y));
                    if ((mask & 32) == 0) far = Math.Min(far, Math.Max(x, y));
                    if ((mask & 64) == 0) far = Math.Min(far, Math.Max(x, down));
                    if ((mask & 128) == 0) far = Math.Min(far, Math.Max(right, down));
                    if (far <= 3) image[x, y] = far <= 1 ? Rgba.Hex("#0C2014") : edge;
                    else if (!edgeOnly) image[x, y] = Rgba.Hex("#5CE070").WithAlpha(((x + y) & 3) == 0 ? 96 : 54);
                }
            return image;
        }

        // The name in the dark, one lamp carried past it: only what it passes is seen, and at the end every lamp is lit.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            bool all = frame == 5;
            float lampX = w * (frame + 0.5f) / 5, reach = MathF.Max(34, w * 0.17f);
            var warm = Rgba.Hex("#FFE3A0");
            var rim = Rgba.Hex("#F0A040");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float away = words.Out(x, y), dx = x - lampX, dy = (y - h / 2f) * 0.55f, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (words[x, y])
                    {
                        // Those it has gone past keep a last glow.
                        image[x, y] = all || d < reach ? words.In(x, y) < 1.5f ? rim : warm : x < lampX ? Rgba.Hex("#6A4522") : Rgba.Hex("#1B1820");
                        continue;
                    }
                    if (away < 2.6f && (all || x < lampX + reach)) { image[x, y] = Ink; continue; }
                    float light = all ? 0.55f : 1 - d / (reach * 1.25f);
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3), edge = Math.Min(Math.Min(x, w - 1 - x) / 2, Math.Min(y, h - 1 - y));
                    int step = (int)(light * 3 + (bayer + 0.5f) / 16);
                    if (step > 0 && edge > 1) image[x, y] = Rgba.Hex("#B4682A").WithAlpha(Math.Min(3, step) * 30);
                }
            // The lamps themselves, over the writing.
            for (int i = 0; i < 5; i++)
            {
                if (!all && i != frame) continue;
                var lamp = Lamp(i & 1);
                int left = (int)(w * (i + 0.5f) / 5) - LampWide / 2;
                for (int y = 4; y < LampTall; y++)
                    for (int x = 0; x < LampWide; x++)
                        if (lamp[x, y].A > 0 && left + x >= 0 && left + x < w && y - 4 < h) image[left + x, y - 4] = lamp[x, y];
            }
            return image;
        }
    }
}
