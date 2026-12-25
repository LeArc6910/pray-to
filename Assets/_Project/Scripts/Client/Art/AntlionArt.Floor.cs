using System;

namespace Game.Client
{
    // The floor of the antlion's room (WorldView.AntlionSand.cs): a slope in courses running down to its pit, and the pit,
    // wider each phase. Under the marks and everyone, so it keeps to the dark half of the sand and is a little seen through.
    static partial class AntlionArt
    {
        static readonly Rgba[] PitCourses = { new Rgba(176, 128, 76), new Rgba(150, 104, 62), new Rgba(124, 84, 50), new Rgba(98, 64, 40), new Rgba(70, 45, 29), new Rgba(44, 28, 18) };

        // The pit from above, lit from the upper left: its far wall in shade, its near one lit, each course slumped over
        // the next, black at the very bottom. radius: pixels.
        public static PixelImage PitMouth(int radius)
        {
            var image = new PixelImage(2 * radius, 2 * radius);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    float dx = x + 0.5f - radius, dy = y + 0.5f - radius, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    float a = (float)Math.Atan2(dy, dx), edge = radius - 5 - 4 * Slumped(a, 11, 1);
                    if (r > edge) continue;
                    // -1 on the upper left wall, 1 on the lower right.
                    float side = r < 1 ? 0 : (dx + dy) / (r * 1.4142f), deep = 1 - r / edge;
                    if (edge - r < 2) { image[x, y] = side > 0 ? SandLight.WithAlpha(230) : SandDark.WithAlpha(220); continue; }
                    // Courses a tile or so apart, their lips wandering.
                    float level = 0.35f + 5.1f * deep + 0.32f * Slumped(a, 7, 2 + (int)(deep * 5)) - 0.55f * side;
                    int step = Math.Clamp((int)Math.Floor(level), 0, PitCourses.Length - 1);
                    float into = level - (float)Math.Floor(level);
                    var c = PitCourses[step];
                    if (step > 0 && step < PitCourses.Length && level < PitCourses.Length && into < 0.1f) c = side > -0.1f ? PitCourses[Math.Max(0, step - 2)] : PitCourses[Math.Min(PitCourses.Length - 1, step + 1)];
                    else if (into > 0.8f && ((x + y) & 1) == 0) c = PitCourses[Math.Min(PitCourses.Length - 1, step + 1)];
                    else if (PixelNoise.Hash(x, y, 1201) % 23 == 0) c = PitCourses[Math.Max(0, step - 1)];
                    image[x, y] = c.WithAlpha(215);
                }
            return image;
        }

        // A quarter of the slope round it, to be laid four times: the lips of the courses, broken where they have slid,
        // closer together the nearer the pit. mouth and floor: how far out it begins and ends (pixels). The middle is the
        // bottom left corner.
        public static PixelImage PitSlope(int mouth, int floor)
        {
            var image = new PixelImage(floor, floor);
            for (int y = 0; y < floor; y++)
                for (int x = 0; x < floor; x++)
                {
                    float dx = x + 0.5f, dy = floor - y - 0.5f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r < mouth - 6 || r > floor - 4) continue;
                    // The same at both edges of the quarter, so that the four meet.
                    float a = 4 * (float)Math.Atan2(dy, dx), out1 = (r - mouth) / (floor - mouth);
                    float at = 6.4f * (float)Math.Pow(Math.Max(0, out1), 0.8f) + 0.16f * Slumped(a, 3, 3) + 0.05f * Slumped(a, 8, 4);
                    int course = (int)Math.Floor(at);
                    float into = (at - course) * (floor - mouth) / 6.4f;
                    if (0.5f + 0.5f * Slumped(a, 2, 11 + course) < 0.3f) continue;
                    if (into < 2) image[x, y] = SandDark.WithAlpha(120);
                    else if (into < 4) image[x, y] = SandLight.WithAlpha(95);
                    else if (into < 13 && (x + 2 * y) % 4 == 0 && PixelNoise.Hash(x >> 1, y >> 1, 1203) % 3 != 0) image[x, y] = SandShade.WithAlpha(110);
                }
            return image;
        }

        // A lip wandering in and out round it, -1 to 1: the same after a whole turn of a.
        static float Slumped(float a, int waves, int seed) =>
            0.6f * (float)Math.Sin(a * waves + seed * 2.1f) + 0.4f * (float)Math.Sin(a * (waves * 2 + 1) + seed * 4.7f);
    }
}
