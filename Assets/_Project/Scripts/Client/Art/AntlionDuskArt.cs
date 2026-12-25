using System;

namespace Game.Client
{
    // Where the antlion's swallow is fought (WorldView.Antlion.Ultimates.cs, Docs/Bosses.md 삼키기): a sea of sand at dusk,
    // the sun low on the left of it, its near dunes long in the shade. Act by act more of it tilts into a funnel (Floor),
    // one side of that violet and the other still lit; at the last the pit fills up (Filled). Asked for by the pixel from
    // the middle of the arena, y down.
    static class AntlionDuskArt
    {
        public const int Across = 5, FillAcross = 3, Tilts = 3, Fills = 5;
        const int Size = UltimateArt.ChunkSize, Edge = 192;

        // From the deepest shade to where the sun still catches a crest.
        static readonly Rgba[] Dusk =
        {
            new Rgba(25, 17, 40), new Rgba(37, 25, 53), new Rgba(52, 34, 65), new Rgba(71, 45, 74), new Rgba(94, 57, 78),
            new Rgba(121, 71, 77), new Rgba(152, 91, 76), new Rgba(190, 122, 82), new Rgba(236, 176, 108),
        };
        public static readonly Rgba Beyond = Dusk[0];

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);
        static float Far(float x, float y) => MathF.Sqrt(x * x + y * y);
        // How far the funnel has come at each tilt, in pixels from its middle.
        static float Reach(int tilt) => tilt == 0 ? 118 : tilt == 1 ? 164 : 212;

        static Rgba Tone(float light, int x, int y)
        {
            // Between two tones a coarse weave of both, so that no edge of them runs smooth.
            float level = Math.Clamp(light, 0, 0.999f) * (Dusk.Length - 1), part = level - (int)level;
            bool up = part > (((x ^ y) & 1) == 0 ? 0.42f : 0.62f);
            return Dusk[(int)level + (up ? 1 : 0)];
        }

        public static PixelImage Floor(int cx, int cy, int tilt)
        {
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - Across / 2f) * Size), up = (int)((cy - Across / 2f) * Size);
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    int x = left + px, y = up + py;
                    float far = Far(x, y), wander = 26 * (Smooth(x / 41f + 9, y / 37f + 9, 701) - 0.5f), lip = Reach(tilt) + wander;
                    if (far < lip) image[px, py] = Funnel(x, y, far, lip, tilt);
                    // The lip itself, broken off: lit where it looks at the sun.
                    else if (far < lip + 3) image[px, py] = x > 0 ? Dusk[7] : Dusk[1];
                    else image[px, py] = Dune(x, y, far);
                }
            return image;
        }

        // Down to the middle in slipped courses, all of them wound the way the sand goes round.
        static Rgba Funnel(int x, int y, float far, float lip, int tilt)
        {
            float around = MathF.Atan2(y, x), nx = far < 1 ? 0 : x / far, ny = far < 1 ? 0 : y / far;
            // The wall that looks at the sun has what light there is.
            float faces = nx * 0.92f + ny * 0.38f, deep = 1 - far / lip;
            float course = far / (15 + 13 * far / Edge) + around * 3 / (2 * MathF.PI) + 1.1f * (Smooth(x / 27f + 30, y / 23f + 30, 702) - 0.5f);
            float in_ = course - MathF.Floor(course);
            float light = 0.4f + (0.2f + 0.05f * tilt) * faces - 0.16f * deep;
            // Every course a step: its own brow catching the light on one side and throwing a shadow on the other.
            if (in_ > 0.86f) light += faces > 0 ? 0.13f : -0.12f;
            else light += 0.05f * (0.5f - in_);
            // Threads of it running down.
            float thread = Smooth(around * 34 + far * 0.055f + 60, far / 34f, 703);
            if (thread > 0.74f) light += 0.07f;
            uint grain = PixelNoise.Hash(x, y, 704) % 97;
            if (grain < 2) light += 0.12f;
            else if (grain < 4) light -= 0.08f;
            if (far < 20) light -= 0.24f * (1 - far / 20);
            return Tone(light, x, y);
        }

        // Dunes one behind another like a swell: the side to the sun lit up to its crest, and over it a long shade.
        static Rgba Dune(int x, int y, float far)
        {
            float bend = 2.1f * Smooth(x / 120f + 20, y / 78f + 20, 705) + 0.35f * Smooth(x / 31f + 20, y / 26f + 20, 706);
            float swell = (x + 0.3f * y) / 74f + bend, in_ = swell - MathF.Floor(swell);
            float high = 0.55f + 0.75f * Smooth(MathF.Floor(swell) * 3 + 50, y / 66f + 50, 707), light;
            if (in_ < 0.6f)
            {
                light = 0.4f + 0.34f * high * in_ / 0.6f;
                float ripple = MathF.Sin(y * 0.75f + x * 0.16f + 7 * Smooth(x / 22f + 40, y / 17f + 40, 708));
                if (ripple > 0.7f) light += 0.055f;
                if (in_ > 0.575f && high > 0.8f) light = 0.97f;
            }
            else light = 0.09f + 0.24f * (in_ - 0.6f) / 0.4f;
            if (PixelNoise.Hash(x, y, 709) % 131 == 0) light += 0.1f;
            return Tone(light, x, y).Mix(Beyond, Math.Clamp((far - 262) / 52, 0, 1));
        }

        // The pit filled up from its bottom: level sand, a last wave of it going out ahead. At Fills all of the arena.
        public static PixelImage Filled(int cx, int cy, int step)
        {
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - FillAcross / 2f) * Size), up = (int)((cy - FillAcross / 2f) * Size);
            float full = Edge * step / (float)Fills - 2;
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    int x = left + px, y = up + py;
                    float far = Far(x, y) + 15 * (Smooth(x / 14f + 70, y / 12f + 70, 711) - 0.5f);
                    if (far > full) continue;
                    float ripple = MathF.Sin(y * 0.62f + x * 0.12f + 8 * Smooth(x / 30f + 80, y / 21f + 80, 712)), light = 0.55f + 0.09f * Smooth(x / 40f + 90, y / 30f + 90, 713);
                    light += ripple > 0.75f ? 0.1f : ripple < -0.8f ? -0.06f : 0;
                    float ahead = full - far;
                    if (ahead < 3) light = 0.95f;
                    else if (ahead < 11) light += x > 0 ? -0.18f : 0.14f;
                    image[px, py] = Tone(light, x, y);
                }
            return image;
        }

        // ---- its name ----

        static readonly Rgba Night = new Rgba(27, 16, 42), Gold = new Rgba(255, 228, 158), Sand = new Rgba(240, 184, 112), Rust = new Rgba(204, 128, 82), Wine = new Rgba(126, 66, 76);

        // How much of the sheet of sand has run off, from the top, at each picture.
        static readonly float[] Off = { 0, 0.3f, 0.62f, 0.94f, 9 };

        // Sand over all of it, running down; it runs off the letters and they are left standing.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            for (int x = 0; x < w; x++)
            {
                // It goes down in tongues, and its ends are ragged.
                float edge = Math.Min(x, w - 1 - x), ragged = 9 * Smooth(x / 3f, 1, 721);
                float front = (Off[frame] + 0.34f * (Smooth(x / 9f, frame, 722) - 0.5f) * (frame == 0 ? 0 : 1)) * h - (frame == 0 ? 2 : 0);
                for (int y = 0; y < h; y++)
                {
                    float shore = Math.Min(edge, Math.Min(y, h - 1 - y) * 1.6f) - ragged * Smooth(y / 4f, x / 9f, 723);
                    float thread = 0.6f * Smooth(x / 2.2f, (y - frame * 23) / 21f, 724) + 0.4f * Smooth(x / 7f, (y - frame * 31) / 13f, 725);
                    if (y > front && shore > 0)
                    {
                        // What lies under it can just be told.
                        bool swells = words[x, y + 1] && !words[x - 1, y] , hollow = words[x - 1, y] && !words[x, y];
                        image[x, y] = y < front + 2 ? Gold : swells ? Sand : hollow ? Wine : thread > 0.68f ? Sand : thread > 0.42f ? Rust : Rust.Mix(Wine, 0.45f);
                        continue;
                    }
                    if (words[x, y])
                    {
                        float in_ = words.In(x, y);
                        bool lit = !words[x - 1, y] || !words[x, y - 1] || !words[x - 1, y - 1], shade = !words[x + 1, y] || !words[x, y + 1];
                        float band = MathF.Sin(y * 0.8f + 5 * Smooth(x / 12f, y / 9f, 726));
                        image[x, y] = lit ? Gold : shade ? Rust : in_ > 1.5f && band > 0.72f ? Rust.Mix(Sand, 0.5f) : Sand;
                        continue;
                    }
                    // Still running off its lower edges.
                    if (frame is > 0 and < 4)
                    {
                        int above = 0;
                        while (above < 15 && !words[x, y - above]) above++;
                        if (above < 15 && above > 1 && Smooth(x / 1.7f, frame * 3, 727) > 0.5f + above * 0.028f) { image[x, y] = above < 6 ? Sand : Rust; continue; }
                    }
                    if (words.Out(x, y) <= 2.1f || words.Out(x - 2, y - 2) <= 1.5f) image[x, y] = Night;
                }
            }
            return image;
        }
    }
}
