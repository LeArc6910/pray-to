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

        static readonly Rgba SnareIron = new Rgba(112, 106, 100, 250);
        static readonly Rgba SnareIronLight = new Rgba(188, 180, 168, 255);
        static readonly Rgba SnareIronDark = new Rgba(40, 34, 34, 250);
        static readonly Rgba SnareGlint = new Rgba(236, 230, 210, 255);
        static readonly Rgba SnarePlate = new Rgba(150, 62, 48, 245);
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
                    // The jaws' bar: lit on the far side, with a dark line inside it so the ring stands off the ground.
                    else if (r > 0.7f) image[x, y] = dy < 0 ? SnareIron : SnareIronDark;
                    else if (r > 0.62f) image[x, y] = SnareIronDark;
                    else if (r < 0.1f) image[x, y] = SnareGlint;
                    else if (r < 0.3f) image[x, y] = r > 0.25f ? SnareIronDark : PixelNoise.Value(x, y, 911) > 0.7f ? SnareIronLight : SnarePlate;
                    else if (Math.Abs(Math.Sin(angle * 2)) < 0.12f) image[x, y] = SnareRope;
                }
            return image;
        }

        static readonly Rgba SpringRim = new Rgba(96, 176, 240, 235);
        static readonly Rgba SpringMain = new Rgba(58, 146, 228, 135);
        static readonly Rgba SpringRipple = new Rgba(190, 230, 255, 170);
        static readonly Rgba SpringDeep = new Rgba(34, 104, 206, 165);
        static readonly Rgba HolyGlow = new Rgba(255, 248, 204, 120);
        static readonly Rgba HolyRim = new Rgba(250, 226, 140, 215);
        static readonly Rgba HolyMain = new Rgba(255, 232, 140, 62);
        static readonly Rgba HolyRipple = new Rgba(255, 255, 236, 180);

        public static PixelImage Spring(int frame, bool holy)
        {
            frame = (frame % Frames + Frames) % Frames;
            var image = new PixelImage(SpringSize, SpringSize);
            float c = SpringSize / 2f - 0.5f;
            var rim = holy ? HolyRim : SpringRim;
            var main = holy ? HolyMain : SpringMain;
            var ripple = holy ? HolyRipple : SpringRipple;
            var soft = new Rgba(ripple.R, ripple.G, ripple.B, (byte)(ripple.A / 2));
            float wave = 0.2f + frame * 0.2f, second = wave > 0.5f ? wave - 0.45f : wave + 0.4f;
            for (int y = 0; y < SpringSize; y++)
                for (int x = 0; x < SpringSize; x++)
                {
                    float dx = x - c, dy = y - c;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy) / (SpringSize / 2f);
                    if (r > 1) continue;
                    double angle = Math.Atan2(dy, dx);
                    if (r > 0.9f)
                    {
                        // The rim: lit on the far side; the holy one carries eight bright studs, the water one a
                        // gap of foam that walks round with the frames.
                        bool stud = holy ? Math.Cos(angle * 8) > 0.86f : Math.Cos(angle * 3 + frame * Math.PI / 2) > 0.93f;
                        image[x, y] = stud ? ripple : dy < 0 ? rim : new Rgba((byte)(rim.R * 4 / 5), (byte)(rim.G * 4 / 5), (byte)(rim.B * 4 / 5), rim.A);
                    }
                    else if (r > 0.82f) image[x, y] = soft;
                    else if (Math.Abs(r - wave) < 0.05f) image[x, y] = ripple;
                    else if (Math.Abs(r - second) < 0.035f && r < 0.8f) image[x, y] = soft;
                    else if (holy && (Math.Abs(dx) < 1 && Math.Abs(dy) < 4.6f || Math.Abs(dy) < 1 && Math.Abs(dx) < 4.6f))
                        // The sign at its middle: a small cross of light, its heart brightest.
                        image[x, y] = Math.Abs(dx) < 1 && Math.Abs(dy) < 1 ? new Rgba(255, 255, 255, 235) : ripple;
                    // Light wells up at its middle: a warmer, fuller glow inside a third of the way out.
                    else if (holy) image[x, y] = PixelNoise.Value(x, y, 917 + frame) > 0.965f ? ripple : r < 0.36f ? HolyGlow : main;
                    // Water: a glint of sky on the near-left, shifting a pixel with the ripple.
                    // The water is deeper at its middle.
                    else image[x, y] = dy < -3 && dx < -2 && Math.Abs(r - 0.55f) < 0.04f && ((x + frame) & 3) != 0 ? soft : r < 0.34f ? SpringDeep : main;
                }
            return image;
        }
    }
}
