using System;

namespace Game.Client
{
    // Marks a player lays on the ground (World.GroundMarks, PropKind.Snare and Spring): drawn flat under everyone and
    // walked over. The ranger's trap is a ring of iron jaws round a trigger plate, its teeth glinting in turn; a spring
    // is a ring of water (the summoner's) or of light (the priest's 치유의 샘, 천상의 은총) one tile across, drawn
    // stretched to its reach, a ripple running out from its middle over the four frames.
    static partial class GroundArt
    {
        public const int SnareSize = 22;
        public const int SpringSize = 32;

        static readonly Rgba SnareIron = new Rgba(70, 64, 60, 240);
        static readonly Rgba SnareIronLight = new Rgba(140, 132, 122, 245);
        static readonly Rgba SnareIronDark = new Rgba(30, 26, 26, 245);
        static readonly Rgba SnareGlint = new Rgba(236, 230, 210, 255);
        static readonly Rgba SnarePlate = new Rgba(108, 80, 50, 235);
        static readonly Rgba SnareRope = new Rgba(150, 120, 76, 230);

        public static PixelImage Snare(int frame)
        {
            frame = (frame % Frames + Frames) % Frames;
            var image = new PixelImage(SnareSize, SnareSize);
            float c = SnareSize / 2f - 0.5f;
            for (int y = 0; y < SnareSize; y++)
                for (int x = 0; x < SnareSize; x++)
                {
                    float dx = x - c, dy = (y - c) * 1.3f;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy) / (SnareSize / 2f);
                    if (r > 1) continue;
                    double angle = Math.Atan2(dy, dx);
                    if (r > 0.78f)
                    {
                        // The jaws' teeth: twelve round the ring, one of the four quarters glinting each frame.
                        int tooth = (int)Math.Floor((angle + Math.PI) / (2 * Math.PI) * 12) % 12;
                        bool point = Math.Cos((angle + Math.PI) * 12) > 0.2f;
                        if (r > 0.9f && !point) continue;
                        image[x, y] = tooth / 3 == frame && point ? SnareGlint : dy < 0 ? SnareIronLight : SnareIron;
                    }
                    else if (r > 0.66f) image[x, y] = SnareIronDark;
                    else if (r < 0.3f) image[x, y] = PixelNoise.Value(x, y, 911) > 0.7f ? SnareIronLight : SnarePlate;
                    else if (Math.Abs(Math.Sin(angle * 2)) < 0.12f) image[x, y] = SnareRope;
                }
            return image;
        }

        static readonly Rgba SpringRim = new Rgba(60, 120, 190, 200);
        static readonly Rgba SpringMain = new Rgba(90, 160, 220, 90);
        static readonly Rgba SpringRipple = new Rgba(190, 230, 255, 170);
        static readonly Rgba HolyRim = new Rgba(250, 226, 140, 215);
        static readonly Rgba HolyMain = new Rgba(255, 244, 190, 70);
        static readonly Rgba HolyRipple = new Rgba(255, 255, 236, 180);

        public static PixelImage Spring(int frame, bool holy)
        {
            frame = (frame % Frames + Frames) % Frames;
            var image = new PixelImage(SpringSize, SpringSize);
            float c = SpringSize / 2f - 0.5f;
            var rim = holy ? HolyRim : SpringRim;
            var main = holy ? HolyMain : SpringMain;
            var ripple = holy ? HolyRipple : SpringRipple;
            float wave = 0.2f + frame * 0.2f;
            for (int y = 0; y < SpringSize; y++)
                for (int x = 0; x < SpringSize; x++)
                {
                    float dx = x - c, dy = y - c;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy) / (SpringSize / 2f);
                    if (r > 1) continue;
                    if (r > 0.9f) image[x, y] = rim;
                    else if (Math.Abs(r - wave) < 0.05f) image[x, y] = ripple;
                    else image[x, y] = holy && PixelNoise.Value(x, y, 917 + frame) > 0.97f ? ripple : main;
                }
            return image;
        }
    }
}
