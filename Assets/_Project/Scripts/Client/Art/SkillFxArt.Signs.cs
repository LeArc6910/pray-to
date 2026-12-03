using System;

namespace Game.Client
{
    // The small signs of the monk, the warden, the bard and the chronomancer (Docs/ClassW2): a note, a fist, a pane of
    // the ward's glass, a clock. Each is a few rows of letters: 0 to 3 the ramp's colours from dark to its core, w white.
    static partial class SkillFxArt
    {
        public const int SignNote = 0, SignNotes = 1, SignFist = 2, SignPalm = 3, SignStep = 4, SignPane = 5, SignShard = 6, SignSliver = 7,
            SignClock = 8, SignGlass = 12, SignZ = 13, SignEye = 14, SignCharm = 15, SignPause = 16, SignBack = 17, SignWave = 18, SignRest = 19;

        static readonly string[][] SignRows =
        {
            new[] { "...33..", "...323.", "...3.23", "...3..2", "...3...", ".333...", "3223...", "3223...", ".33...." },
            new[] { "...333333", "...322223", "...3....3", "...3....3", "...3....3", ".333..333", "3223.3223", "3223.3223", ".33...33." },
            new[] { "..11111..", ".1323231.", "132323231", "132323231", "133333331", "123333321", ".1222221.", "..11111.." },
            new[] { "..3.3.3..", "..3.3.3.3", ".13131313", ".13232323", "313333333", "323333332", ".23333332", ".12333321", "..122221.", "...1111.." },
            new[] { ".3.3.", "3.3.3", ".....", ".333.", "33333", ".333.", ".333.", "..3.." },
            new[] { "....333....", "..3322233..", ".32.....23.", "32..3....23", "3..3......3", "3.3.......3", "3.........3", "3........23", "32......2.3", ".32....2.3.", "..3322233..", "....333...." },
            new[] { "..3..", ".32..", ".322.", "3221.", ".221.", "..21.", "...1." },
            new[] { "3.....", "232...", ".2233.", "..221.", "...1.." },
            null, null, null, null,
            new[] { "3333333", ".3...3.", ".32223.", "..323..", "...3...", "...3...", "..3.3..", ".3.2.3.", ".32223.", "3333333" },
            new[] { "33333", "...3.", "..3..", ".3...", "33333" },
            new[] { "...33333...", ".33.....33.", "3...232...3", "3..23w32..3", "3...232...3", ".33.....33.", "...33333..." },
            new[] { "3333333", "3222223", "3231323", "3211123", "3231323", "3221223", "3211123", "3221223", "3222223", "3232323", ".3.3.3." },
            new[] { "33...33", "32...32", "32...32", "32...32", "32...32", "32...32", "32...32", "33...33" },
            new[] { "...3...3.", "..32..32.", ".32..32..", "32..32...", ".32..32..", "..32..32.", "...3...3." },
            new[] { "3...", ".3..", "..3.", "..23", "...3", "..23", "..3.", ".3..", "3..." },
            new[] { "..3...", "..33..", "..3.3.", "..3...", "..3...", ".33...", "333...", ".3...." },
        };

        static PixelImage Sign(Rgba[] r, int size, int frame)
        {
            int scale = size >= 2 ? 2 : 1;
            if (frame >= SignClock && frame < SignClock + 4) return Clock(r, frame - SignClock, scale);
            string[] rows = SignRows[Math.Clamp(frame, 0, SignRows.Length - 1)] ?? SignRows[0];
            int wide = rows[0].Length, tall = rows.Length;
            var image = new PixelImage(wide * scale, tall * scale);
            for (int y = 0; y < tall; y++)
            {
                for (int x = 0; x < wide; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.') continue;
                    var colour = ch == 'w' ? Rgba.White : r[ch - '0'];
                    for (int j = 0; j < scale; j++)
                        for (int i = 0; i < scale; i++) image[x * scale + i, y * scale + j] = colour;
                }
            }
            return image;
        }

        // A clock's face, eleven pixels across: a rim, four ticks, a short hand that stays and a long one a quarter round a frame.
        static PixelImage Clock(Rgba[] r, int quarter, int scale)
        {
            const int D = 11, C = 5;
            var face = new PixelImage(D * scale, D * scale);
            void Dot(int x, int y, Rgba colour)
            {
                for (int j = 0; j < scale; j++)
                    for (int i = 0; i < scale; i++) face[x * scale + i, y * scale + j] = colour;
            }
            for (int y = 0; y < D; y++)
            {
                for (int x = 0; x < D; x++)
                {
                    float far = (float)Math.Sqrt((x - C) * (x - C) + (y - C) * (y - C));
                    if (far > 5.4f) continue;
                    if (far > 4.3f) Dot(x, y, r[2]);
                    else Dot(x, y, A(r[0], 150));
                }
            }
            Dot(C, 1, r[3]); Dot(C, D - 2, r[3]); Dot(1, C, r[3]); Dot(D - 2, C, r[3]);
            int hx = quarter == 1 ? 1 : quarter == 3 ? -1 : 0, hy = quarter == 0 ? -1 : quarter == 2 ? 1 : 0;
            for (int k = 1; k <= 3; k++) Dot(C + hx * k, C + hy * k, Rgba.White);
            Dot(C + 1, C - 1, r[3]); Dot(C + 2, C - 2, r[3]);
            Dot(C, C, Rgba.White);
            return face;
        }
    }
}
