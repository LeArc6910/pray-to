using System;

namespace Game.Client
{
    // The small pictures that tell Ember's own four blows apart (Docs/EffectReview/gate_twins_ember.md,
    // WorldView.GateTwins.Embers.cs): the ends of a wall's gap, the sign a lane starts from, the way a wheel of lanes
    // turns, the edge of the wedge that is cut first, ash that falls and cools, and frost running out from a new stand.
    static partial class GateTwinsArt
    {
        static readonly Rgba AshDark = new Rgba(40, 30, 32), AshGrey = new Rgba(104, 92, 92);

        // One end of a wall's gap: a white hook that opens to the right, the way one may go through.
        public static PixelImage GapHook()
        {
            const int w = 11, h = 25;
            var image = new PixelImage(w, h);
            for (int y = 2; y < h - 2; y++)
                for (int x = 1; x < 4; x++) image[x, y] = x == 1 ? new Rgba(214, 222, 236) : Rgba.White;
            for (int x = 3; x < w - 2; x++)
                for (int t = 0; t < 3 - (x > 6 ? 1 : 0); t++) image[x, 2 + t] = image[x, h - 3 - t] = Rgba.White;
            return image.Outlined(new Rgba(20, 12, 18));
        }

        // The wall of fire: what WaveBand burning is, with short tongues laid along its leading edge, all the same way,
        // and black crumbs coming off behind it. As much room below as above, so that it stays where it is.
        public const int WallPad = 9;

        public static PixelImage AshWall(int lengthPx, int frame)
        {
            var wall = FireWall(lengthPx, frame);
            var image = new PixelImage(lengthPx, wall.Height + 2 * WallPad);
            for (int root = -8; root < lengthPx + 8; root += 13)
            {
                int kind = (root + 8) / 13;
                float tall = 8 + 4 * PixelNoise.Value(kind % 8, frame, 971);
                for (float k = 0; k < tall; k += 0.5f)
                {
                    // Up out of the edge and then over, along the wall.
                    float u = k / tall, half = 2.6f * (1 - u) + 0.3f;
                    float px = root + 3.5f * u + 7 * u * u, py = WallPad + 5 - 9.5f * u + 3 * u * u;
                    for (int x = (int)(px - half); x <= (int)(px + half); x++)
                    {
                        float side = Math.Abs(x - px) / half;
                        image[x, Round(py)] = u < 0.35f && side < 0.5f ? Rgba.White.Mix(Bright(true), 0.5f) : u < 0.7f && side < 0.7f ? Bright(true) : Plain(true);
                    }
                }
            }
            image.Draw(wall, 0, WallPad);
            for (int x = 0; x < lengthPx; x++)
            {
                uint h = PixelNoise.Hash(x / 2 % 64, frame, 973) % 9;
                if (h > 2) continue;
                int y = WallPad + wall.Height - 2 + (int)(h * 3) + (x / 2 % 3);
                if (image[x, y].A == 0) image[x, y] = h == 0 ? Plain(true) : AshDark;
            }
            return image;
        }

        // A crumb of ash as it cools: heat 3 still alight, 0 grey on the floor.
        public const int AshKinds = 3;

        public static PixelImage AshCrumb(int kind, int heat)
        {
            var image = new PixelImage(7, 7);
            var body = heat == 3 ? Plain(true) : heat == 2 ? Deep(true) : heat == 1 ? new Rgba(70, 34, 30) : AshDark;
            var lit = heat == 3 ? Bright(true) : heat == 2 ? Plain(true) : heat == 1 ? Deep(true) : AshGrey;
            image[3, 3] = lit;
            image[2, 3] = image[3, 4] = body;
            if (kind != 1) image[4, 3] = body;
            if (kind != 0) image[3, 2] = body;
            if (kind == 2) image[2, 4] = AshDark;
            return heat == 0 ? image : image.Outlined(new Rgba(24, 10, 12, 170));
        }

        // Where one lane starts: the flame or the flake of the door, small, lying in a dark plate.
        public static PixelImage RootSign(bool ember)
        {
            const int w = 23, h = 17;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f), d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d <= 1) image[x, y] = d > 0.84f ? Plain(ember) : Ink(ember).WithAlpha(215);
                }
            var rows = ember ? Flame : Flake;
            for (int y = 0; y < 11; y++)
                for (int x = 0; x < 13; x++)
                {
                    char c = rows[y * 13 / 11][x];
                    if (c != '.') image[x + 5, y + 3] = c == '#' ? (ember ? Plain(true) : Bright(false)) : c == 'o' ? Bright(ember) : Rgba.White;
                }
            return image;
        }

        // Round the hub, which way the next three lie: an arrow bent along the turn (turn: against the clock), from the
        // right. Turned with the lane it belongs to.
        public const int HookRadius = 44;

        public static PixelImage TurnHook(bool ember, bool turn)
        {
            const int size = 2 * HookRadius + 13;
            var image = new PixelImage(size, size);
            float mid = size / 2f;
            void Dot(float r, float a, float half, Rgba c)
            {
                float x = mid + (float)Math.Cos(a) * r, y = mid - (float)Math.Sin(a) * r * (turn ? 1 : -1);
                for (int py = (int)(y - half); py <= (int)(y + half); py++)
                    for (int px = (int)(x - half); px <= (int)(x + half); px++) image[px, py] = c;
            }
            const float from = 0.16f, to = 0.62f;
            for (float a = from; a < to; a += 0.012f) Dot(HookRadius, a, 0.4f + 0.9f * (a - from) / (to - from), Bright(ember));
            for (float k = 0; k < 7; k += 0.5f)
                for (float s = -k * 0.85f; s <= k * 0.85f; s += 0.5f) Dot(HookRadius + s, to + 0.13f - k / HookRadius, 0.3f, Rgba.White);
            return image.Outlined(Ink(ember));
        }

        // One of the three coals that go round the hub: heat 2 whole, 0 nearly out.
        public static PixelImage HubCoal(int heat)
        {
            var image = new PixelImage(9, 9);
            for (int y = 1; y < 8; y++)
                for (int x = 1; x < 8; x++)
                {
                    float d = Math.Abs(x - 4) + Math.Abs(y - 4);
                    if (d > 3.5f) continue;
                    image[x, y] = d < 1 ? (heat == 2 ? Rgba.White : heat == 1 ? Bright(true) : Plain(true)) : d < 2.5f ? (heat == 2 ? Bright(true) : heat == 1 ? Plain(true) : Deep(true)) : heat == 0 ? AshDark : Plain(true);
                }
            return image.Outlined(EmberInk);
        }

        // The dark edge of a sign on the floor with a thin light in it: laid over the light of a blow, so that the sign is
        // not lost in it, and lit once as the sign over the head changes.
        public static PixelImage SealRim(bool ember)
        {
            const int w = SealWidth + 6, h = SealHeight + 6;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f), d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > 1 || d < 0.78f) continue;
                    image[x, y] = d > 0.93f || d < 0.84f ? Ink(ember) : Bright(ember);
                }
            return image;
        }

        // The edge of the wedge that is cut first, white on dark, a little inside of it (to the right).
        public static PixelImage WedgeRim(int radius, int degrees)
        {
            int size = radius * 2 + 3;
            var image = new PixelImage(size, size);
            double half = degrees / 2.0 * Math.PI / 180, mid = size / 2.0;
            void Dot(double r, double a, Rgba c, bool over)
            {
                int x = (int)Math.Floor(mid + Math.Cos(a) * r), y = (int)Math.Floor(mid + Math.Sin(a) * r);
                if (over || image[x, y].A == 0) image[x, y] = c;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                var c = pass == 0 ? Rgba.White : EmberInk.WithAlpha(190);
                int into = pass == 0 ? 1 : 3;
                for (double a = -half; a <= half; a += 0.5 / radius)
                {
                    Dot(radius - into, a, c, pass == 0);
                    Dot(radius - into - 1, a, c, pass == 0);
                }
                for (double r = 24; r < radius - 1; r += 0.5)
                {
                    Dot(r, -half + into / r, c, pass == 0);
                    Dot(r, half - into / r, c, pass == 0);
                    Dot(r, -half + (into + 1) / r, c, pass == 0);
                    Dot(r, half - (into + 1) / r, c, pass == 0);
                }
            }
            return image;
        }

        // The middle of the circle that comes next.
        public static PixelImage Middle(bool ember)
        {
            var image = new PixelImage(13, 13);
            for (int k = 2; k <= 4; k++)
                image[6 - k, 6] = image[6 + k, 6] = image[6, 6 - k] = image[6, 6 + k] = k == 4 ? Bright(ember) : Rgba.White;
            image[6, 6] = Rgba.White;
            return image.Outlined(Ink(ember));
        }

        // A circle's own count of its time, just inside its edge: eight short marks, the first lit of them white.
        public static PixelImage RimTicks(int radius, int lit)
        {
            int size = radius * 2 + 3;
            var image = new PixelImage(size, size);
            double mid = size / 2.0;
            for (int i = 0; i < GreatMarkArt.Notches; i++)
            {
                double a = Math.PI / 2 - (i + 0.5) * 2 * Math.PI / GreatMarkArt.Notches;
                for (double r = radius - 8; r < radius - 2; r += 0.5)
                    for (double t = -1; t <= 1; t += 0.5)
                    {
                        int x = (int)Math.Floor(mid + Math.Cos(a) * r - Math.Sin(a) * t), y = (int)Math.Floor(mid - Math.Sin(a) * r - Math.Cos(a) * t);
                        image[x, y] = i < lit ? Rgba.White : new Rgba(120, 30, 34);
                    }
            }
            return image.Outlined(new Rgba(30, 8, 14));
        }

        // Sparks that jump aside where a flame stands on the floor.
        public const int SideSteps = 5;

        public static PixelImage SideSparks(int variant, int step)
        {
            const int w = 37, h = 11, mid = w / 2, ground = h - 3;
            var image = new PixelImage(w, h);
            float t = (step + 1) / (float)SideSteps;
            for (int i = 0; i < 6; i++)
            {
                int way = i % 2 == 0 ? 1 : -1;
                float far = (7 + 9 * PixelNoise.Value(i, variant, 977)) * (float)Math.Sqrt(t) + 2, up = 5 * PixelNoise.Value(i, variant, 979) * 4 * t * (1 - t);
                int x = mid + Round(way * far), y = ground - Round(up);
                var c = t < 0.5f ? Bright(true) : t < 0.8f ? Plain(true) : Deep(true);
                image[x, y] = c;
                if (t < 0.9f) image[x - way, y] = t < 0.5f ? Plain(true) : Deep(true);
                if (t < 0.5f) image[x - 2 * way, y] = Deep(true);
            }
            // The glow it stands in, rounded, soon only soot.
            for (int y = ground - 2; y <= ground + 2; y++)
                for (int x = mid - 9; x <= mid + 9; x++)
                {
                    float dx = (x - mid) / 9.5f, dy = (y - ground) / 2.6f, d = dx * dx + dy * dy;
                    if (d > 1 || PixelNoise.Value(x, y, 981 + variant) < t * 0.5f) continue;
                    image[x, y] = t > 0.6f ? AshDark.WithAlpha(150) : d < 0.35f ? Bright(true) : d < 0.7f ? Plain(true) : Deep(true);
                }
            return image;
        }

        // Frost running out over the floor from the foot of a new stand of ice, in branches.
        public const int CreepSteps = 5;

        public static PixelImage FrostCreep(int step)
        {
            const int w = 97, h = 73;
            var image = new PixelImage(w, h);
            float reach = (step + 1) / (float)CreepSteps;
            for (int arm = 0; arm < 9; arm++)
            {
                double a = arm * 2 * Math.PI / 9 + 0.3 * PixelNoise.Value(arm, 0, 983);
                float far = reach * (0.72f + 0.28f * PixelNoise.Value(arm, 1, 983));
                float x = 0, y = 0;
                for (float r = 0; r < far * 47; r += 0.6f)
                {
                    a += (PixelNoise.Value((int)(r / 5), arm, 985) - 0.5) * 0.09;
                    x += (float)Math.Cos(a) * 0.6f;
                    y += (float)Math.Sin(a) * 0.6f;
                    int px = w / 2 + Round(x), py = h / 2 + Round(y * 0.75f);
                    image[px, py] = r > far * 47 - 5 ? Rgba.White : Bright(false).WithAlpha(220);
                    image[px, py + 1] = Plain(false).WithAlpha(170);
                    if ((int)(r / 0.6f) % 14 != 9 || r < 8) continue;
                    for (int way = -1; way <= 1; way += 2)
                        for (int k = 1; k < 6; k++)
                            image[px + Round((float)Math.Cos(a + way * 0.9) * k), py + Round((float)Math.Sin(a + way * 0.9) * k * 0.75f)] = Plain(false).WithAlpha(210);
                }
            }
            return image;
        }

        // A corner of the ground that is safe, over whatever burns: two white strokes that meet at the top right.
        public static PixelImage SafeCorner()
        {
            var image = new PixelImage(9, 9);
            for (int k = 0; k < 7; k++)
                for (int t = 0; t < 2; t++) image[1 + k, 1 + t] = image[6 + t, 1 + k] = Rgba.White;
            return image.Outlined(FrostInk);
        }
    }
}
