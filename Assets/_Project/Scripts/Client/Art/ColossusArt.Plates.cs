using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The royal colossus worked over in detail: its trunk, head and shoulder plates in the colours of ColossusDetail, and
    // what the code draws (the cogs in the floor, the key, the crown, the clock, the arms) in the same worn bronze and
    // brass under the same light from the upper left. Every outline, place and turn is the one of ColossusArt.
    static partial class ColossusArt
    {
        // Off: every pixel as it was drawn before.
        public static bool Detailed = true;

        // Dark to light: the shade goes to plum, the light to straw.
        static readonly Rgba[] WornBronze =
        {
            new Rgba(14, 10, 23), new Rgba(36, 19, 34), new Rgba(63, 31, 39), new Rgba(94, 45, 43), new Rgba(127, 61, 47),
            new Rgba(163, 82, 56), new Rgba(198, 109, 69), new Rgba(228, 144, 90), new Rgba(246, 184, 115), new Rgba(251, 224, 147),
        };
        static readonly Rgba[] WornBrass =
        {
            new Rgba(24, 15, 22), new Rgba(50, 31, 30), new Rgba(80, 52, 36), new Rgba(112, 76, 42), new Rgba(146, 106, 50),
            new Rgba(180, 138, 62), new Rgba(210, 172, 82), new Rgba(234, 204, 116), new Rgba(249, 231, 164), new Rgba(255, 247, 212),
        };
        static readonly Rgba[] Verdigris9 = { new Rgba(15, 21, 28), new Rgba(27, 43, 48), new Rgba(41, 68, 64), new Rgba(58, 95, 85), new Rgba(79, 125, 107), new Rgba(109, 155, 130), new Rgba(147, 184, 150) };
        static readonly Rgba[] WornSteel = { new Rgba(18, 26, 40), new Rgba(34, 48, 66), new Rgba(54, 73, 95), new Rgba(78, 101, 126), new Rgba(108, 134, 158), new Rgba(150, 174, 192) };
        static readonly Rgba Rim = new Rgba(14, 10, 23);

        static Rgba Tone(Rgba[] ramp, float light) => ramp[Math.Max(0, Math.Min(ramp.Length - 1, (int)(light * ramp.Length)))];

        static float Part(float a) => a - (float)Math.Floor(a);

        static readonly Dictionary<string, PixelImage> WornPieces = new Dictionary<string, PixelImage>();

        static PixelImage WornPiece(string name)
        {
            if (WornPieces.TryGetValue(name, out var known)) return known;
            var image = PixelImage.FromRows(ColossusDetail.Palette, name switch
            {
                "Torso" => ColossusDetail.TorsoRows,
                "Head" => ColossusDetail.HeadRows,
                "PadL" => ColossusDetail.PadLRows,
                _ => ColossusDetail.PadRRows,
            });
            WornPieces[name] = image;
            return image;
        }

        // The cogs in the floor: turned brass and bronze, so that they shine in a fan toward the light and away from it,
        // each ring bevelled at its rims, a slot cut in every tooth, and the body's shade lying over the far right of them.
        static void WornCollar(PixelImage image, bool near, float gear)
        {
            for (int y = Base - 24; y < Math.Min(Height, Base + 28); y++)
                for (int x = 0; x < Width; x++)
                {
                    float dx = x - Width / 2 + 0.5f, dy = (y - Base) / 0.36f;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 66 || (y >= Base) != near && r > 27) continue;
                    if (r <= 27)
                    {
                        // The shaft below: its wall catches a little light on the side away from the lamp.
                        if (!near) image[x, y] = r > 25.6f ? WornBrass[dx > 0 || dy > 0 ? 2 : 1] : r > 23.5f ? WornBrass[1] : r > 21 && dx + dy > 0 ? WornBronze[1] : Black;
                        continue;
                    }
                    float round = (float)(Math.Atan2(dy, dx) / (Math.PI * 2));
                    float cos = dx / r, sin = dy / r;
                    // How much a rim that falls away outward faces the light.
                    float facing = -0.62f * cos - 0.78f * sin;
                    // The sheen of turned metal: twice round, brightest toward the light.
                    float sheen = 2 * (0.62f * cos + 0.78f * sin) * (0.62f * cos + 0.78f * sin) - 1;
                    float light = 0.53f - dx * 0.003f + 0.1f * sheen;
                    float sx = (dx - 17) / 33f, sy = (dy - 8) / 38f, under = 1 - (sx * sx + sy * sy);
                    if (under > 0) light -= Math.Min(0.13f, under * 0.35f);
                    Rgba[] ramp;
                    float worn = Smooth(x + (near ? 300 : 0), dy, 91, 9);
                    if (r < 43)
                    {
                        ramp = WornBronze;
                        float a = Part(round * 18 - gear * 4);
                        if (r > 38 && a >= 0.55f)
                        {
                            // Between two teeth: down to the wall of the one behind.
                            float up = (y - 2 - Base) / 0.36f, ur = (float)Math.Sqrt(dx * dx + up * up);
                            float ua = Part((float)(Math.Atan2(up, dx) / (Math.PI * 2)) * 18 - gear * 4);
                            image[x, y] = WornBronze[ur < 38 || ur < 43 && ua < 0.55f ? 1 : 0];
                            continue;
                        }
                        if (r < 29.4f) light += 0.16f - 0.2f * facing;
                        else if (r < 30.6f) light -= 0.14f;
                        else if (r > 33 && r < 34.2f) light -= 0.2f;
                        else if (r >= 34.2f && r < 35.4f) light += 0.1f;
                        else if (r > 41.6f) light += 0.2f * facing - 0.08f;
                        else if (r > 38 && (a < 0.08f || a > 0.47f)) light += (a < 0.08f) == (sin * 0.62f - cos * 0.78f > 0) ? 0.1f : -0.12f;
                    }
                    else
                    {
                        ramp = WornBrass;
                        float a = Part(round * 26 + gear * 4);
                        if (r > 60 && a >= 0.55f) continue;
                        float rivet = round * 13 + gear * 2;
                        rivet = Math.Abs(rivet - (float)Math.Round(rivet));
                        if (r < 44.5f) light = 0.12f;
                        else if (r < 46.4f) light += 0.12f - 0.16f * facing;
                        else if (r < 47.6f) light -= 0.12f;
                        else if (r > 57 && r < 58.6f) light -= 0.24f;
                        else if (r >= 58.6f && r < 60) light += 0.1f;
                        else if (r > 64.2f) light += 0.16f * facing;
                        // The minute marks, one to a tooth.
                        if (r > 48.4f && r < 50.6f && Math.Abs(a - 0.275f) < 0.09f) light -= 0.24f;
                        if (r > 50.6f && r < 54 && rivet < 0.05f) light = 0.95f;
                        else if (r > 50 && r < 55.6f && rivet < 0.085f) light -= 0.2f;
                        // Long scratches round it, from the turning.
                        if (PixelNoise.Value((int)(r * 0.8f), (int)((round + gear * 2 / 13f) * 26 + 60) / 3, 57) > 0.88f) light -= 0.05f;
                    }
                    var c = Tone(ramp, light);
                    if (worn > 0.68f && light < 0.8f) c = Tone(Verdigris9, light + 0.02f).Mix(c, worn > 0.72f ? 0.3f : 0.6f);
                    image[x, y] = c;
                }
            if (!near) return;
            // The thickness of its near edge: lit along the top, darker to the right and below.
            for (int x = 0; x < Width; x++)
                for (int y = Height - 5; y > Base; y--)
                {
                    if (image[x, y].A == 0) continue;
                    float light = 0.4f - (x - Width / 2) * 0.0032f;
                    for (int d = 1; d <= 4 && y + d < Height; d++) image[x, y + d] = d == 4 ? Rim : Tone(WornBrass, light - (d - 1) * 0.1f);
                    break;
                }
        }

        // The noise under Green, for how much rather than whether.
        static float Smooth(float x, float y, int salt, float size)
        {
            float u = x / size + 50, v = y / (size * 0.75f) + 50;
            int i = (int)u, j = (int)v;
            float fx = u - i, fy = v - j;
            return L(L(PixelNoise.Value(i, j, salt), PixelNoise.Value(i + 1, j, salt), fx), L(PixelNoise.Value(i, j + 1, salt), PixelNoise.Value(i + 1, j + 1, salt), fx), fy)
                + (PixelNoise.Value((int)x + 200, (int)y + 200, salt + 1) - 0.5f) * 0.12f;
        }

        // The key in its back: two hoops of round bar, dimmer than the body in front of them.
        static void WornKey(PixelImage image, int cx, int cy, float turns)
        {
            float wide = Math.Max(0.14f, Math.Abs((float)Math.Cos(turns * Math.PI * 2)));
            float half = 19 * wide;
            for (int side = -1; side <= 1; side += 2)
                for (int y = -16; y <= 16; y++)
                    for (int x = -48; x <= 48; x++)
                    {
                        float dx = (x - side * (half + 6 * wide)) / half, dy = y / (13f - 3f * Math.Min(1, Math.Abs(x) / 44f));
                        float r = (float)Math.Sqrt(dx * dx + dy * dy);
                        float hx = (x - side * (half + 11 * wide)) / (half * 0.42f), hy = dy / 0.42f;
                        float h = half < 6 ? 9 : (float)Math.Sqrt(hx * hx + hy * hy);
                        if (r > 1 || h < 1 || !image.Inside(cx + x, cy + y)) continue;
                        bool edge = r > 0.92f || h < 1.18f;
                        // Across the bar: 0 at the hole, 1 at the outside.
                        float inner = (h - 1) / 1.38f, across = half < 6 ? r : inner / Math.Max(0.05f, inner + (1 - r) * 2.4f);
                        float n = across * 2 - 1, up = (float)Math.Sqrt(Math.Max(0, 1 - n * n));
                        float light = 0.26f + 0.3f * up - n * (0.24f * dx + 0.34f * dy);
                        // Knurled where a hand would turn it.
                        if (Math.Abs(dy) < 0.5f && Math.Abs(dx) > 0.6f && (y & 1) == 0) light -= 0.07f;
                        var c = edge ? Rim : Tone(WornBronze, light).Mix(Tone(WornBrass, light), 0.35f);
                        if (!edge && dy > 0 && Green(x, y, 17, 0.6f)) c = c.Mix(Tone(Verdigris9, light + 0.05f), 0.7f);
                        image[cx + x, cy + y] = edge ? c : c.Scale(0.68f);
                    }
        }

        // The crown: a band round the helm, lit from the left, its points bevelled down their middles, rust in its foot.
        static void WornCrown(PixelImage image, int cx, int y)
        {
            for (int x = -10; x <= 10; x++)
            {
                int curve = -(int)(x * x / 34f);
                int at = (x + 10) % 5, off = Math.Min(at, 5 - at);
                int spike = off == 0 ? (x == 0 ? 6 : 5) : off == 1 ? 3 : 1;
                float round = 0.7f - Math.Abs(x + 4) * 0.036f;
                for (int k = -spike - 1; k <= 4; k++)
                {
                    Rgba c;
                    if (k == 4 || k == -spike - 1) c = Rim;
                    else
                    {
                        // The left side of a point toward the light, its right away; the band rolled over at both rims.
                        float light = round + (k < 0 ? (off == 0 ? 0.16f : at >= 3 ? 0.06f : -0.12f) - k * -0.012f : k == 0 ? 0.22f : k == 1 ? -0.1f : k == 2 ? 0 : -0.24f);
                        if (Math.Abs(x) == 10) light = Math.Min(light - 0.2f, 0.4f);
                        c = Tone(WornBrass, light);
                        if (k >= 0 && Green(x, k, 5, 0.6f, 4)) c = c.Mix(new Rgba(116, 54, 36), 0.55f);
                        if (k == 2 && Math.Abs(x) < 10)
                        {
                            if (off == 0) c = x == 0 ? Eye : new Rgba(196, 52, 54);
                            else if (off == 1) c = Tone(WornBrass, round - 0.3f);
                        }
                    }
                    image[cx + x, y + k + curve] = c;
                }
            }
        }

        // Two slits that fall toward the nose, the white of the lamp only in their middles.
        static readonly (int X, int Y, float Much, bool Core)[] Slits =
        {
            (75, 25, 0.5f, false), (76, 25, 0.95f, false), (77, 26, 1.2f, true), (78, 26, 1.2f, true), (79, 27, 0.7f, false),
            (83, 27, 0.7f, false), (84, 26, 1.2f, true), (85, 26, 1.2f, true), (86, 25, 0.95f, false), (87, 25, 0.5f, false),
        };
        static readonly (int X, int Y)[] SlitGlow = { (76, 26), (78, 27), (84, 27), (86, 26), (77, 25), (85, 25) };

        static void WornSlits(PixelImage image, int x, int y, float light, Rgba glow)
        {
            foreach (var (ex, ey, much, core) in Slits)
                image[x + ex, y + ey] = Black.Mix(core && light > 0.7f ? glow.Mix(Rgba.White, 0.5f) : glow, Math.Min(1, light * much));
            if (light > 0.5f)
                foreach (var (ex, ey) in SlitGlow) image.Blend(x + ex, y + ey, glow.WithAlpha((int)(110 * Math.Min(1, light))));
        }

        // The clock's face: a ring of blued steel turned to a sheen with the twelve old letters inlaid, sunk in its hoop; under
        // the glass the works lie deep, dark along the side of the light and with a lit edge to every tooth.
        static Rgba WornDial(float r, float a, float dx, float dy, float gear, float heat, bool open)
        {
            float turn = (float)(a / (Math.PI * 2)), hour = turn * 12;
            float sunk = -0.6f * dx - 0.8f * dy; // plus toward the light
            if (r > 0.94f) return Rim;
            if (r > 0.64f)
            {
                int which = ((int)Math.Round(hour) % 12 + 12) % 12;
                float off = hour - (float)Math.Round(hour), wide = Math.Abs(off);
                // Each letter a stem with something of its own: a bar at its head, at its foot, a gap, a stroke beside it.
                bool mark = r > 0.69f && r < 0.9f && (wide < 0.1f
                    || which % 4 == 0 && r > 0.82f && wide < 0.2f || which % 4 == 1 && r < 0.77f && wide < 0.22f || which % 4 == 3 && off > 0 && off < 0.21f);
                if (mark && which % 4 == 2 && r > 0.77f && r < 0.82f) mark = false;
                float sheen = (float)Math.Cos(2 * (a + 2.23f));
                float light = 0.52f + 0.2f * sheen + (r > 0.88f ? -0.26f * sunk : r < 0.69f ? 0.3f * sunk : 0) - 0.06f * dy;
                var steel = Tone(WornSteel, light);
                return mark ? new Rgba(232, 238, 236).Scale(sunk > -0.35f ? 1 : 0.84f).Mix(Gold, heat) : steel.Mix(Gold.Scale(0.6f), heat * 0.6f);
            }
            if (r > 0.58f) return Rim;
            if (open)
            {
                // The mainspring, a round bright wire coiled in the dark.
                float coil = Part(r * 5.2f - turn + gear * 2);
                if (r < 0.12f) return Rgba.White;
                if (coil < 0.5f) return Gold.Mix(Rgba.White, 0.12f + 0.5f * heat + (coil > 0.1f && coil < 0.34f ? 0.3f : 0)).Scale(sunk < -0.34f && heat < 0.5f ? 0.92f : 1);
                return new Rgba(120, 62, 24).Scale(coil < 0.68f ? 0.72f : 1.05f).Mix(Gold, 0.12f + heat * 0.36f);
            }
            float tooth = Part(turn * 9 + gear * 8), rim = tooth < 0.55f ? 0.52f : 0.43f;
            float spoke = Part(turn * 4 + gear * 4);
            var c = new Rgba(40, 30, 38).Scale(r > 0.5f && sunk > 0.1f ? 0.6f : 1);
            if (r <= rim && (r > 0.33f || spoke < 0.32f || r < 0.14f))
            {
                float light = 0.62f + 0.3f * sunk + (r > rim - 0.09f ? 0.36f * sunk : r > 0.33f && r < 0.4f ? -0.34f * sunk : 0);
                c = Tone(WornBrass, r < 0.07f ? 0.2f : light);
            }
            return c.Mix(Gold, heat * 0.4f);
        }

        // An arm: a tube of bronze in lengths, brass collars shrunk on over the joints with two rivets each, a channel cut down
        // it, verdigris under the collars, and at its end a blade with a ridge.
        static PixelImage WornArm(int hand, int turn, int lift, bool hot)
        {
            var image = new PixelImage(ArmSize, ArmSize);
            double a = turn * Math.PI * 2 / Turns, e = lift * Math.PI / 20;
            double sx = Math.Cos(a) * Math.Cos(e), sy = -(Math.Sin(a) * Math.Cos(e) * 0.86 + Math.Sin(e) * 0.95);
            float length = hand == 0 ? 56 : hand == 1 ? 70 : 78;
            float seen = (float)Math.Sqrt(sx * sx + sy * sy);
            float reach = Math.Max(14, length * seen);
            double ux = seen < 0.02 ? 0 : sx / seen, uy = seen < 0.02 ? 1 : sy / seen;
            const int c = ArmSize / 2;
            // Whether its end, or its root, is the end toward the light.
            float ahead = (float)(-ux * 0.55 - uy * 0.83);
            float bladeFrom = hand == 0 ? 0.68f : hand == 1 ? 0.72f : 0.8f;
            // Only the box it can be in.
            double tipX = ux * reach, tipY = uy * reach;
            int x0 = Math.Max(0, (int)(c + Math.Min(0, tipX)) - 17), x1 = Math.Min(ArmSize - 1, (int)(c + Math.Max(0, tipX)) + 17);
            int y0 = Math.Max(0, (int)(c + Math.Min(0, tipY)) - 17), y1 = Math.Min(ArmSize - 1, (int)(c + Math.Max(0, tipY)) + 17);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double dx = x + 0.5 - c, dy = y + 0.5 - c;
                    float along = (float)(dx * ux + dy * uy), side = (float)(-dx * uy + dy * ux);
                    float t = along / reach;
                    if (t < -0.12f || t > 1.02f) continue;
                    float half = Half(hand, t, length);
                    if (half <= 0 || Math.Abs(side) > half) continue;
                    bool ring = hand == 1 && Math.Abs(t - 0.62f) < 0.08f;
                    if (ring && Math.Abs(t - 0.62f) < 0.05f && Math.Abs(side) < half * 0.42f) continue;
                    float n = side / half;
                    float faceX = (float)(-uy * n), faceY = (float)(ux * n), toward = -faceX * 0.55f - faceY * 0.83f;
                    float light = 0.3f + 0.42f * toward + 0.24f * (float)Math.Sqrt(Math.Max(0, 1 - n * n))
                        + (PixelNoise.Value((int)(along + 90) / 3, (int)(side + 40) / 2, 11 + hand) - 0.5f) * 0.05f;
                    // The light that comes back up off the floor.
                    if (toward < -0.8f) light += 0.09f;
                    bool blade = t > bladeFrom;
                    var ramp = hand == 2 || t > 0.8f ? WornBrass : WornBronze;
                    bool green = false;
                    if (blade)
                    {
                        // Two flats that meet in a ridge, the one toward the light bright, honed at its edge.
                        float flat = side < 0 ? (float)(ux * 0.83 - uy * 0.55) : (float)(uy * 0.55 - ux * 0.83);
                        light = 0.5f + 0.22f * flat - 0.1f * (t - bladeFrom) + (Math.Abs(n) - 0.5f) * -0.1f;
                        if (Math.Abs(side) < 0.75f && half > 2) light += 0.24f;
                        else if (half - Math.Abs(side) < 1.1f) light += flat > 0 ? 0.2f : -0.14f;
                        if (hand < 2 && t > 0.79f && t < 0.81f + 1f / reach) light -= 0.26f;
                    }
                    else if (hand < 2)
                    {
                        float band = along % 17;
                        bool banded = t > 0.2f && t < 0.86f && !ring;
                        if (banded && band >= 0 && band < 3.4f)
                        {
                            ramp = WornBrass;
                            light += 0.12f;
                            bool first = band < 1.1f, last = band > 2.4f;
                            if (first || last) light += (last ? ahead : -ahead) * 0.2f - 0.02f;
                            else if (Math.Abs(Math.Abs(n) - 0.5f) < 0.5f / half) light += 0.3f;
                        }
                        else
                        {
                            // In the lee of a collar it is dark, and there the green sits.
                            float past = band - 3.4f, before = 17 - band;
                            if (banded && (ahead < 0 ? past < 1.2f : before < 1.2f)) light -= 0.24f;
                            float channel = side - half * 0.12f;
                            if (t > 0.05f && !ring && past > 2.4f && before > 2.4f)
                                if (Math.Abs(channel) < 0.55f) light -= 0.17f;
                                else if (channel * (float)(ux * 0.83 - uy * 0.55) > 0 && Math.Abs(channel) < 1.6f) light += 0.08f;
                            float damp = Smooth(along + 90, side + 40, 23 + hand, 6);
                            if (banded && past < 6) damp += 0.1f - past * 0.015f;
                            if (toward < -0.1f) damp += 0.05f;
                            green = damp > 0.7f && light < 0.62f;
                        }
                        if (ring)
                        {
                            // The eye of the minute hand: a hoop, its inside edge turned the other way.
                            float hx = (t - 0.62f) / 0.05f, hy = side / (half * 0.42f), h = Math.Max(Math.Abs(hx), Math.Abs(hy));
                            if (h < 1.45f) light -= 0.42f * toward + (Math.Abs(hx) > Math.Abs(hy) ? (hx > 0 ? ahead : -ahead) * 0.2f : 0);
                        }
                    }
                    var color = Tone(ramp, light);
                    if (green) color = Tone(Verdigris9, light).Mix(color, 0.25f);
                    if (hot) color = color.Mix(Gold, t > 0.72f ? 0.75f : 0.3f);
                    image[x, y] = color;
                }
            image = image.Outlined(Rim);
            if (hand == 2) return image;
            bool front = InFront(turn, lift);
            int padX = c + (hand == 0 ? PadLX - 45 : PadRX - 110), padY = c + (hand == 0 ? PadLY - 48 : PadRY - 43);
            var pad = WornPiece(hand == 0 ? "PadL" : "PadR");
            float lip = 0;
            for (float d = 0; d < 34; d += 0.5f)
                if (pad.Inside((int)(c + ux * d) - padX, (int)(c + uy * d) - padY) && pad.IsSet((int)(c + ux * d) - padX, (int)(c + uy * d) - padY)) lip = d;
            JointArm(image, hand, ux, uy, reach, length, lip, hot);
            // The lens at its elbow in a brass socket.
            int lx = (int)(c + ux * reach * 0.36), ly = (int)(c + uy * reach * 0.36);
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float r = x * x + y * y;
                    if (r > 18) continue;
                    image[lx + x, ly + y] = r > 12 ? (x + y < 0 ? WornBrass[6] : WornBrass[1]) : r > 8 ? (x + y < 0 ? WornBrass[1] : WornBrass[4])
                        : x < 0 && y < 0 && r < 5 ? Rgba.White : (hot ? Gold : Eye).Scale(x + y > 2 ? 0.95f : y > 0 ? 0.55f : 0.8f);
                }
            if (front) image.Draw(pad, padX, padY);
            return image;
        }
    }
}
