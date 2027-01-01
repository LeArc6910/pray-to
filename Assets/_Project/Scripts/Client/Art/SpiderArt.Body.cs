using System;

namespace Game.Client
{
    // The silk mother modelled in one piece (Docs/BossLook.md): her body and legs stand in one depth buffer, so that
    // what touches runs together and only what is really apart is inked; one light from the upper left falls on all of
    // her and what is nearer shades what is behind it. The skeleton, the poses and every point other code reads
    // (JointsOf) are SpiderArt.cs's own. With Traits at None the older picture comes out, dot for dot.
    static partial class SpiderArt
    {
        [Flags]
        public enum Trait
        {
            None = 0,
            // Waist, chest, head and hips run into each other; ink only where a part stands clear of another.
            Joined = 1,
            // What is nearer the light shades what is behind it.
            Light = 2,
            // Legs with a swollen thigh, a knee and thinner and thinner joints; a lumpy abdomen; bristles past the edge.
            Rough = 4,
            // Fur, creases, bands and the grooves of the chest.
            Grain = 8,
            All = Joined | Light | Rough | Grain,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        enum Coat : byte
        {
            None,
            Fur,
            Shell,
            Limb,
        }

        struct Cell
        {
            // How near the viewer, the way the surface faces on the screen (right, down, toward the viewer), lightness
            // added by its texture (in steps of the ramp) and how green it is.
            public float Z, X, Y, N, Tone, Green;
            public Coat Coat;
            public sbyte Part;
        }

        const int BodyPart = 20, HeadPart = 21, JawPart = 22;
        // The length of a step along the line of sight, on the ground's depth and height.
        static readonly float Sight = (float)Math.Sqrt(Deep * Deep + Tall * Tall);

        [ThreadStatic] static Cell[] cells;

        static readonly Rgba[] FurRamp =
        {
            new Rgba(12, 6, 20), new Rgba(21, 12, 33), new Rgba(32, 20, 46), new Rgba(46, 30, 58), new Rgba(63, 42, 72), new Rgba(84, 58, 87), new Rgba(111, 80, 106), new Rgba(142, 108, 128),
        };
        static readonly Rgba[] ShellRamp =
        {
            new Rgba(11, 7, 21), new Rgba(20, 13, 35), new Rgba(31, 22, 49), new Rgba(45, 33, 65), new Rgba(64, 48, 84), new Rgba(91, 71, 109), new Rgba(130, 108, 142), new Rgba(174, 154, 181),
        };
        static readonly Rgba[] VenomRamp =
        {
            new Rgba(34, 52, 32), new Rgba(62, 98, 44), new Rgba(98, 158, 56), new Rgba(128, 199, 71), new Rgba(159, 227, 93), new Rgba(192, 246, 122),
        };

        // Smooth noise, 0..1.
        static float Fleece(float x, float y, int salt)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float u = x - x0, v = y - y0;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            float a = PixelNoise.Value(x0, y0, salt), b = PixelNoise.Value(x0 + 1, y0, salt), c = PixelNoise.Value(x0, y0 + 1, salt), d = PixelNoise.Value(x0 + 1, y0 + 1, salt);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        static float Egg(float a, float r, float u, float ra, float rr, float ru)
        {
            float k0 = (float)Math.Sqrt(a * a / (ra * ra) + r * r / (rr * rr) + u * u / (ru * ru));
            float k1 = (float)Math.Sqrt(a * a / (ra * ra * ra * ra) + r * r / (rr * rr * rr * rr) + u * u / (ru * ru * ru * ru));
            return k1 < 1e-5f ? -Math.Min(ra, Math.Min(rr, ru)) : k0 * (k0 - 1) / k1;
        }

        static float Melt(float a, float b, float k)
        {
            float h = Math.Max(0, k - Math.Abs(a - b)) / k;
            return Math.Min(a, b) - h * h * k * 0.25f;
        }

        // The abdomen about its middle: ahead, right, up. Broad behind, drawn in to the spinnerets.
        static float AbdomenField(float a, float r, float u)
        {
            float d = Egg(a - 0.3f, r, u - 0.2f, 9.6f, 10, 9.1f);
            d = Melt(d, Egg(a + 8.2f, r, u + 1.6f, 4, 4.6f, 4.2f), 4);
            // Two stubby spinnerets.
            float side = Math.Abs(r) - 1.5f;
            d = Melt(d, Egg(a + 12.4f, side, u + 2.4f, 2.2f, 1.1f, 1.1f), 0.8f);
            if (!Is(Trait.Rough)) return d;
            // Swollen unevenly: shoulders, a dent down the middle of the back, sagging folds across it.
            d -= 0.5f * (float)(Math.Sin(a * 0.52 + 0.9) * Math.Cos(r * 0.42 + 0.5 * Math.Sin(a * 0.3)));
            float fold = (float)Math.Sin(a * 1.05 + 0.03 * r * r + 0.6);
            if (fold > 0.55f) d += (fold - 0.55f) * 0.9f * Math.Min(1, Math.Abs(r) / 5);
            return d;
        }

        // The chest and head about the chest's middle.
        static float ChestField(float a, float r, float u)
        {
            float d = Egg(a + 0.6f, r, u + 0.4f, 6.4f, 5.9f, 4.1f);
            return Melt(d, Egg(a - 4.8f, r, u - 0.9f, 4.3f, 3.7f, 3.5f), 1.6f);
        }

        sealed class Model
        {
            public float Cos, Sin;
            // Where a point (ahead, right, up of the ground under the boss) lies on the screen, and how near it is.
            public (float X, float Y, float Z) Put(float f, float r, float u)
            {
                float gx = f * Cos - r * Sin, gy = f * Sin + r * Cos;
                return (OriginX + gx, OriginY + gy * Deep - u * Tall, (gy * Tall + u * Deep) / Sight);
            }
        }

        // A swollen form found by walking each line of sight into it. It is at where the pose has it; the shift is
        // how far the picture lays it from there; tilt turns it nose up, and it leans over onto its right.
        static void Form(Cell[] into, Model model, (float X, float Y, float Z) at, float shiftX, float shiftY, float tilt, float leans, float scale, float around, int part, bool abdomen)
        {
            float ct = (float)Math.Cos(tilt), st = (float)Math.Sin(tilt), cl = (float)Math.Cos(leans), sl = (float)Math.Sin(leans);
            float cx = at.X + shiftX, cy = at.Y + shiftY, reach = around * scale;
            int x0 = Math.Max(1, (int)(cx - reach)), x1 = Math.Min(Width - 2, (int)(cx + reach + 1)), y0 = Math.Max(1, (int)(cy - reach)), y1 = Math.Min(Height - 2, (int)(cy + reach + 1));
            float Field(float a, float r, float u) => abdomen ? AbdomenField(a, r, u) : ChestField(a, r, u);
            // The line of sight in the form's own directions.
            float dgy = Tall / Sight, dgu = Deep / Sight;
            float df = dgy * model.Sin, dr = dgy * model.Cos;
            float da = df * ct + dgu * st, du = -df * st + dgu * ct;
            (dr, du) = (dr * cl - du * sl, dr * sl + du * cl);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float gx = x - cx, sy = y - cy;
                    float gy = sy * Deep / (Sight * Sight), gu = -sy * Tall / (Sight * Sight);
                    float f = gx * model.Cos + gy * model.Sin, r = -gx * model.Sin + gy * model.Cos;
                    float a = (f * ct + gu * st) / scale, u = (-f * st + gu * ct) / scale;
                    r /= scale;
                    (r, u) = (r * cl - u * sl, r * sl + u * cl);
                    float depth = around;
                    float d = 0;
                    bool hit = false;
                    for (int step = 0; step < 44; step++)
                    {
                        d = Field(a + da * depth, r + dr * depth, u + du * depth);
                        if (d < 0.06f)
                        {
                            hit = true;
                            break;
                        }
                        depth -= Math.Max(0.12f, d * 0.92f);
                        if (depth < -around) break;
                    }
                    if (!hit) continue;
                    float z = at.Z + depth * scale;
                    ref var cell = ref into[y * Width + x];
                    if (cell.Coat != Coat.None && cell.Z > z) continue;
                    float ha = a + da * depth, hr = r + dr * depth, hu = u + du * depth;
                    const float e = 0.35f;
                    float na = Field(ha + e, hr, hu) - d, nr = Field(ha, hr + e, hu) - d, nu = Field(ha, hr, hu + e) - d;
                    float n = 1 / Math.Max(1e-4f, (float)Math.Sqrt(na * na + nr * nr + nu * nu));
                    na *= n;
                    nr *= n;
                    nu *= n;
                    (nr, nu) = (nr * cl + nu * sl, nu * cl - nr * sl);
                    float nf = na * ct - nu * st, up = na * st + nu * ct;
                    float ngx = nf * model.Cos - nr * model.Sin, ngy = nf * model.Sin + nr * model.Cos;
                    cell = new Cell { Z = z, X = ngx, Y = (ngy * Deep - up * Tall) / Sight, N = (ngy * Tall + up * Deep) / Sight, Part = (sbyte)part, Coat = abdomen ? Coat.Fur : Coat.Shell };
                    if (abdomen)
                    {
                        // The coat is turned a little toward the viewer about the body, so that the marking shows from
                        // every side as it does in the picture.
                        double nod = -0.55 * model.Sin, roll = 0.5 * ct * model.Cos;
                        float cn = (float)Math.Cos(nod), sn = (float)Math.Sin(nod), cr = (float)Math.Cos(roll), sr = (float)Math.Sin(roll);
                        float ta = ha * cn + hu * sn, tu = -ha * sn + hu * cn;
                        Furred(ref cell, ta, hr * cr - tu * sr, hr * sr + tu * cr);
                    }
                    else Grooved(ref cell, ha, hr, hu);
                }
        }

        // The abdomen's coat: its marking down the back, fur lying toward the spinnerets.
        static void Furred(ref Cell cell, float a, float r, float u)
        {
            float round = (float)Math.Atan2(r, u) * 9, side = Math.Abs(round);
            float rag = Is(Trait.Grain) ? Fleece(a * 0.9f, r * 0.9f + 40, 611) - 0.5f : 0;
            // The belly is marked as the back is: it is what shows when she swings it over to spin.
            if (Math.Abs(u) > 1.5f)
            {
                // A long blade, widest ahead of its middle and pinched twice, with broken lines either side.
                float along = (a + 6.6f) / 12.4f;
                if (along > 0 && along < 1)
                {
                    float wide = 2.7f * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(along, 0.8)), 0.75) - 0.55f * (float)Math.Max(0, Math.Sin(a * 1.5 + 0.4));
                    float away = wide + rag * 0.7f - Math.Abs(r);
                    if (away > 0)
                    {
                        cell.Green = away > 1.5f ? 1.25f : away > 0.7f ? 0.9f : 0.55f;
                        // Slits across it where the skin folds.
                        if (Is(Trait.Grain) && away < 1.7f && Math.Sin(a * 1.5 + 0.4) > 0.8) cell.Green = 0.3f;
                    }
                    else if (away > -0.9f) cell.Tone -= 0.8f;
                }
                float line = 5.6f - 0.05f * (a + 0.5f) * (a + 0.5f);
                float off = Math.Abs(Math.Abs(r) - line);
                float dash = (float)Math.Sin(a * 1.25 + 0.7);
                if (a > -6.5f && a < 6 && cell.Green == 0)
                {
                    if (off < 0.62f && dash > -0.35f) cell.Green = dash > 0.2f ? 0.86f : 0.6f;
                    else if (off < 1.5f && dash > -0.5f) cell.Tone -= 0.5f;
                }
            }
            if (!Is(Trait.Grain)) return;
            float strand = Fleece(round * 0.85f, a * 0.3f + 9, 613) - 0.5f, patch = Fleece(round * 0.22f, a * 0.24f, 617) - 0.5f;
            // The pile shows where the light catches it and is lost to either side.
            float pile = Math.Max(0.25f, Math.Min(1, 0.6f + patch * 1.6f));
            cell.Tone += strand * 3 * pile + patch * 1.3f;
            if (cell.Green > 0) return;
            // Pale slanting bars down the flanks, no two alike.
            float slant = a + side * 0.28f + 60;
            int bar = (int)(slant / 4.4f);
            float into = slant - bar * 4.4f, strength = PixelNoise.Value(bar, r < 0 ? 1 : 2, 619);
            if (side > 8.5f && side < 15 + 5 * strength && into < 1.1f + strength && strand > -0.28f) cell.Tone += 0.55f + 0.8f * strength;
            else if (into > 3.4f && side > 7) cell.Tone -= 0.5f;
        }

        // The chest's shell: grooves running out from the pit in its middle, a pale hem, a keel over the head.
        static void Grooved(ref Cell cell, float a, float r, float u)
        {
            if (!Is(Trait.Grain) || u < -1.5f) return;
            float pit = a + 1.4f, out2 = pit * pit + r * r * 1.2f;
            if (a < 3.6f)
            {
                double turn = Math.Atan2(Math.Abs(r), pit);
                float ray = (float)Math.Abs(Math.Sin(turn * 3.1 + 0.35));
                if (out2 < 1.6f) cell.Tone -= 2;
                else if (ray < 0.3f && out2 > 4) cell.Tone -= 1.1f;
                else if (out2 > 21) cell.Tone += 0.9f;
            }
            else
            {
                // Hair combed forward between the eyes.
                if (Math.Abs(r) < 0.8f && a < 7) cell.Tone += 1.1f;
                else if (Math.Abs(Math.Abs(r) - 1.9f) < 0.5f) cell.Tone -= 0.8f;
            }
            cell.Tone += (Fleece(a * 0.8f, r * 0.8f, 631) - 0.5f) * 1.1f;
        }

        // A round of a limb: a ball's near half, pressed into the buffer.
        static void Ball(Cell[] into, float x, float y, float z, float radius, float tone, float green, Coat coat, int part)
        {
            int x0 = Math.Max(1, (int)Math.Ceiling(x - radius)), x1 = Math.Min(Width - 2, (int)Math.Floor(x + radius));
            int y0 = Math.Max(1, (int)Math.Ceiling(y - radius)), y1 = Math.Min(Height - 2, (int)Math.Floor(y + radius));
            if (x1 < x0) x0 = x1 = (int)Math.Round(x);
            if (y1 < y0) y0 = y1 = (int)Math.Round(y);
            if (x0 < 1 || y0 < 1 || x1 > Width - 2 || y1 > Height - 2) return;
            for (int py = y0; py <= y1; py++)
                for (int px = x0; px <= x1; px++)
                {
                    float ox = (px - x) / (radius + 0.35f), oy = (py - y) / (radius + 0.35f), rest = 1 - ox * ox - oy * oy;
                    if (rest < 0) continue;
                    float n = (float)Math.Sqrt(rest), near = z + n * radius;
                    ref var cell = ref into[py * Width + px];
                    if (cell.Coat != Coat.None && cell.Z >= near) continue;
                    cell = new Cell { Z = near, X = ox, Y = oy, N = n, Tone = tone, Green = green, Coat = coat, Part = (sbyte)part };
                }
        }

        static void Bristle(PixelImage image, Cell[] cells, float x, float y, float z, float dx, float dy, int length, bool pale)
        {
            for (int i = 0; i <= length; i++)
            {
                int px = (int)Math.Round(x + dx * i), py = (int)Math.Round(y + dy * i);
                if (px < 0 || py < 0 || px >= Width || py >= Height) return;
                ref var cell = ref cells[py * Width + px];
                if (cell.Coat != Coat.None)
                {
                    if (cell.Z > z + 2.5f) return;
                    continue;
                }
                image[px, py] = i == length && pale ? FurRamp[4] : FurRamp[i == 0 ? 0 : 2];
            }
        }

        // How thick each stretch of a leg is, from hip (0) to knee (1) to claw (2), and how light its hair.
        static (float Radius, float Tone, bool Joint) LegAt(float s, int pair, int leg)
        {
            float stout = pair == 0 ? 1.12f : pair == 3 ? 1.05f : 0.95f;
            if (!Is(Trait.Rough)) return (s < 1 ? 1.45f : 1.3f - 0.7f * (s - 1), 0, false);
            float radius, tone = 0;
            bool joint = false;
            if (s < 0.84f)
            {
                // The thigh, swollen past its middle.
                float u = s / 0.84f;
                radius = 1.15f + 0.75f * (float)Math.Sin(Math.PI * Math.Pow(u, 1.15));
                if (u > 0.8f) tone = 1.5f;
                else if (u > 0.3f && u < 0.42f) tone = -0.7f;
            }
            else if (s < 1.12f)
            {
                // The knee, its own hard knob between two pinches.
                float u = (s - 0.84f) / 0.28f;
                radius = 0.95f + 0.75f * (float)Math.Sin(Math.PI * u);
                joint = u < 0.16f || u > 0.84f;
                tone = joint ? -2.2f : 0.9f;
            }
            else if (s < 1.52f)
            {
                float u = (s - 1.12f) / 0.4f;
                radius = 0.95f + 0.45f * (float)Math.Sin(Math.PI * Math.Pow(u, 0.7));
                if (u > 0.22f && u < 0.5f) tone = 1.7f;
                else if (u > 0.88f)
                {
                    tone = -2.2f;
                    joint = true;
                }
            }
            else if (s < 1.84f)
            {
                float u = (s - 1.52f) / 0.32f;
                radius = 0.85f - 0.25f * u;
                tone = u < 0.35f ? 1.8f : -0.2f;
            }
            else
            {
                radius = 0.55f - 0.25f * (s - 1.84f) / 0.16f;
                tone = -1.3f;
            }
            if (Is(Trait.Grain)) tone += (Fleece(s * 9, leg * 7, 641) - 0.5f) * 1.3f;
            return (radius * stout, tone, joint);
        }

        // Her whole body in a pose, laid over what is behind it.
        static void Compose(PixelImage image, BossView view, Rig rig, Skeleton body, Pose p, int phase, (float X, float Y) chestAt, (float X, float Y) abdomenAt, (float X, float Y) mouthAt)
        {
            var into = cells ??= new Cell[Width * Height];
            Array.Clear(into, 0, into.Length);
            double angle = rig.Angle * Math.PI / 180;
            var model = new Model { Cos = (float)Math.Cos(angle), Sin = (float)Math.Sin(angle) };
            float pitch = p.Pitch * (float)Math.PI / 180;

            var abdomen = model.Put(body.Abdomen.F, body.Abdomen.R, body.Abdomen.U);
            var chest = model.Put(body.Chest.F, body.Chest.R, body.Chest.U);
            var mouth = model.Put(body.Mouth.F, body.Mouth.R, body.Mouth.U);
            // The abdomen follows half the body's pitch, and turns right over to bring the spinnerets ahead.
            float back = 4.2f * p.Spin;
            // Which way the chest and the abdomen are turned themselves.
            Model Faced(float turn) => new Model { Cos = (float)Math.Cos(angle + turn * Math.PI / 180), Sin = (float)Math.Sin(angle + turn * Math.PI / 180) };
            Model headed = Faced(p.Yaw), trails = Faced(p.Yaw + p.AbTurn);
            float roll = p.Roll * (float)Math.PI / 180, abRoll = (p.Roll + p.AbRoll) * (float)Math.PI / 180;
            abdomenAt = (abdomenAt.X - trails.Cos * back, abdomenAt.Y - trails.Sin * back * Deep);
            float swing = pitch * 0.45f - p.Spin * 2.95f;
            Form(into, trails, abdomen, abdomenAt.X - abdomen.X, abdomenAt.Y - abdomen.Y, swing, abRoll, (1 + p.Swell) * 1.07f, 15.5f, BodyPart, true);
            Form(into, headed, chest, chestAt.X - chest.X, chestAt.Y - chest.Y, pitch * 0.75f, roll, 1, 11, HeadPart, false);
            // The waist.
            for (int i = 0; i <= 10; i++)
            {
                float u = i / 10f;
                Ball(into, chestAt.X + (abdomenAt.X - chestAt.X) * u, chestAt.Y + (abdomenAt.Y - chestAt.Y) * u + 1, chest.Z + (abdomen.Z - chest.Z) * u - 1, 2.1f + 1.7f * Math.Abs(u - 0.5f) * 2, i % 3 == 0 ? -1.6f : 0.2f, 0, Coat.Shell, BodyPart);
            }
            // The legs.
            var bends = new (float X, float Y, float Z)[8, 4];
            for (int leg = 0; leg < 8; leg++)
            {
                var h = body.Hip[leg];
                var k = body.Knee[leg];
                var f = body.Foot[leg];
                // The shin bows outward: its middle joint stands off the line from knee to claw, away from the hip.
                float mf = (h.F + f.F) / 2, mr = (h.R + f.R) / 2, mu = (h.U + f.U) / 2;
                float bf = k.F - mf, br = k.R - mr, bu = k.U - mu, bl = Math.Max(0.5f, (float)Math.Sqrt(bf * bf + br * br + bu * bu));
                float bow = Is(Trait.Rough) ? 1.5f / bl : 0;
                var t = (F: k.F + (f.F - k.F) * 0.52f + bf * bow, R: k.R + (f.R - k.R) * 0.52f + br * bow, U: Math.Max(0, k.U + (f.U - k.U) * 0.52f + bu * bow));
                bends[leg, 0] = model.Put(h.F, h.R, h.U);
                bends[leg, 1] = model.Put(k.F, k.R, k.U);
                bends[leg, 2] = model.Put(t.F, t.R, t.U);
                bends[leg, 3] = model.Put(f.F, f.R, f.U);
                for (int bone = 0; bone < 3; bone++)
                {
                    var from = bends[leg, bone];
                    var to = bends[leg, bone + 1];
                    float s0 = bone == 0 ? 0 : bone == 1 ? 1 : 1.52f, s1 = bone == 0 ? 1 : bone == 1 ? 1.52f : 2;
                    int steps = Math.Max(2, (int)(Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)) * 2.2f));
                    for (int i = 0; i <= steps; i++)
                    {
                        float u = i / (float)steps;
                        var (radius, tone, _) = LegAt(s0 + (s1 - s0) * u, leg % 4, leg);
                        Ball(into, from.X + (to.X - from.X) * u, from.Y + (to.Y - from.Y) * u, from.Z + (to.Z - from.Z) * u, radius, tone, 0, Coat.Limb, leg);
                    }
                }
            }
            // The jaws the fangs hang from, and the feelers either side of them.
            bool faceHidden = view == BossView.Back || view == BossView.BackSide;
            float ahead = headed.Cos, down = headed.Sin * Deep, across = -headed.Sin, over = headed.Cos * Deep;
            for (int side = -1; side <= 1; side += 2)
            {
                float wide = side * (1.5f + 0.9f * p.Fang), reach = 1.6f * p.Fang;
                for (int i = 0; i <= 6; i++)
                {
                    float u = i / 6f;
                    Ball(into, mouthAt.X + across * wide + ahead * (reach * u - 1.2f * (1 - u)), mouthAt.Y + over * wide + down * (reach * u - 1.2f * (1 - u)) - 3 + 3.4f * u, mouth.Z + side * headed.Cos * 1.3f + headed.Sin * 1.2f, 1.75f - 0.45f * u, u > 0.75f ? -1 : 0.2f, 0, Coat.Shell, JawPart);
                }
                float lift = 2.2f * p.Fang, sweep = side * 4.2f;
                var root = (X: mouthAt.X + across * side * 3.2f - ahead * 2, Y: mouthAt.Y + over * side * 3.2f - down * 2 - 2.5f);
                var bend = (X: mouthAt.X + across * sweep + ahead * 1.8f, Y: mouthAt.Y + over * sweep + down * 1.8f - 2.8f - lift);
                var tip = (X: mouthAt.X + across * sweep * 0.8f + ahead * 3.4f, Y: mouthAt.Y + over * sweep * 0.8f + down * 3.4f + 2 - lift);
                float palm = mouth.Z + side * headed.Cos * 3 + headed.Sin * 1.5f;
                for (int i = 0; i <= 14; i++)
                {
                    float u = i / 14f;
                    bool far = u > 0.5f;
                    float v = far ? u * 2 - 1 : u * 2;
                    var a = far ? bend : root;
                    var b = far ? tip : bend;
                    Ball(into, a.X + (b.X - a.X) * v, a.Y + (b.Y - a.Y) * v, palm, far ? 0.85f + 0.25f * v : 0.8f, far && v < 0.4f ? 1.4f : -0.2f, 0, Coat.Limb, 10 + side);
                }
            }

            Lit(image, into, chest.Z, phase);
            Bristles(image, into, trails, p, abdomenAt, abdomen, swing, abRoll, bends, chest.Z);
            if (phase >= 3)
                for (int leg = 0; leg < 8; leg++)
                {
                    // The knees run with venom.
                    var knee = bends[leg, 1];
                    for (int i = 0; i < 2; i++)
                    {
                        int x = (int)Math.Round(knee.X), y = (int)Math.Round(knee.Y) + i;
                        if (image.Inside(x, y) && into[y * Width + x].Part == leg && into[y * Width + x].Coat == Coat.Limb) image[x, y] = i == 0 ? Venom : VenomRamp[2];
                    }
                }
            Eyes(image, into, headed, chestAt, chest, pitch * 0.75f, roll, phase);
            if (!faceHidden) Hooks(image, mouthAt.X, mouthAt.Y, headed, p, phase);
        }

        static void Lit(PixelImage image, Cell[] into, float middle, int phase)
        {
            const float lx = -0.52f, ly = -0.66f, lz = 0.54f;
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int at = y * Width + x;
                    ref var cell = ref into[at];
                    if (cell.Coat == Coat.None)
                    {
                        if (into[at - 1].Coat != Coat.None || into[at + 1].Coat != Coat.None || into[at - Width].Coat != Coat.None || into[at + Width].Coat != Coat.None) image[x, y] = Ink;
                        continue;
                    }
                    // Ink where something stands clear in front of it; a crease where it only just does.
                    float gap = 0;
                    void Beside(int other)
                    {
                        if (into[other].Coat == Coat.None || into[other].Part == into[at].Part) return;
                        gap = Math.Max(gap, into[other].Z - into[at].Z);
                    }
                    Beside(at - 1);
                    Beside(at + 1);
                    Beside(at - Width);
                    Beside(at + Width);
                    if (gap > (Is(Trait.Joined) ? 3.4f : 0.6f))
                    {
                        image[x, y] = Ink;
                        continue;
                    }
                    float light = cell.X * lx + cell.Y * ly + cell.N * lz;
                    bool shell = cell.Coat == Coat.Shell;
                    float level = (cell.Coat == Coat.Limb ? 1.5f : 1.3f) + 4.1f * Math.Max(0, light) + (light < 0 ? light * 1.3f : 0);
                    if (Is(Trait.Light))
                    {
                        // Toward the light: anything standing in the way.
                        float shade = 0;
                        for (int step = 2; step <= 9; step++)
                        {
                            int sx = (int)Math.Round(x + lx * step), sy = (int)Math.Round(y + ly * step);
                            if (sx < 0 || sy < 0) break;
                            ref var other = ref into[sy * Width + sx];
                            if (other.Coat == Coat.None || other.Part == cell.Part) continue;
                            float above = other.Z - (cell.Z + lz * step);
                            if (above > 0.6f && above < 16) shade = Math.Max(shade, 1 - (step - 2) / 12f);
                        }
                        level -= shade * (cell.Green > 0 ? 0.9f : 1.7f);
                        // The far side falls away into the dark.
                        level -= Math.Max(0, Math.Min(1.3f, (middle - cell.Z - 3) * 0.13f));
                    }
                    level += cell.Tone;
                    // A hard gloss on the shell and the knees.
                    if (shell && light > 0.95f) level += 0.8f;
                    if (shell) level -= 0.7f;
                    if (gap > 0.9f) level -= 1.8f;
                    Rgba color;
                    if (cell.Green > 0)
                    {
                        float hue = 1.2f + 2.6f * cell.Green + (level - 3.4f) * 0.42f;
                        color = VenomRamp[Math.Max(1, Math.Min(VenomRamp.Length - 1, (int)Math.Round(hue)))];
                    }
                    else
                    {
                        var ramp = shell ? ShellRamp : FurRamp;
                        color = ramp[Math.Max(0, Math.Min(ramp.Length - 1, (int)Math.Round(level)))];
                    }
                    image[x, y] = color;
                }
        }

        // Hair standing past her edge: tufts round the abdomen thickest behind, bristles down the legs.
        static void Bristles(PixelImage image, Cell[] into, Model model, Pose p, (float X, float Y) abdomenAt, (float X, float Y, float Z) abdomen, float swing, float roll, (float X, float Y, float Z)[,] bends, float middle)
        {
            if (!Is(Trait.Rough)) return;
            float ct = (float)Math.Cos(swing), st = (float)Math.Sin(swing), size = (1 + p.Swell) * 1.07f;
            float cl = (float)Math.Cos(roll), sl = (float)Math.Sin(roll);
            for (int i = 0; i < 110; i++)
            {
                // Scattered over the whole of it by turns of the golden angle.
                float a = 1 - 2 * (i + 0.5f) / 110, round = i * 2.399963f, wide = (float)Math.Sqrt(1 - a * a);
                float r = wide * (float)Math.Sin(round), u = wide * (float)Math.Cos(round);
                float thick = PixelNoise.Value(i, 3, 653);
                if (thick < 0.3f + 0.3f * Math.Max(0, a)) continue;
                // Out from the skin and back along it.
                float ha = a * 9.8f, hr = r * 9.9f, hu = u * 9.2f, oa = a * 0.8f - 0.55f, or = r * 0.8f, ou = u * 0.8f - 0.1f;
                (float X, float Y, float Z) Turn(float la, float lr, float lu)
                {
                    (lr, lu) = (lr * cl + lu * sl, lu * cl - lr * sl);
                    var q = model.Put(la * ct - lu * st, lr, la * st + lu * ct);
                    return (q.X - OriginX, q.Y - OriginY, q.Z);
                }
                var root = Turn(ha * size, hr * size, hu * size);
                var lean = Turn(oa, or, ou);
                float flat = (float)Math.Sqrt(lean.X * lean.X + lean.Y * lean.Y);
                if (flat < 0.45f) continue;
                Bristle(image, into, abdomenAt.X + root.X, abdomenAt.Y + root.Y, abdomen.Z + root.Z, lean.X / flat, lean.Y / flat, thick > 0.86f ? 3 : 2, thick > 0.6f);
            }
            for (int leg = 0; leg < 8; leg++)
                for (int i = 0; i < 13; i++)
                {
                    float s = 0.25f + i * 0.125f + 0.09f * PixelNoise.Value(i, leg, 659);
                    if (PixelNoise.Value(i, leg, 661) < 0.35f) continue;
                    int bone = s < 1 ? 0 : s < 1.52f ? 1 : 2;
                    float u = bone == 0 ? s : bone == 1 ? (s - 1) / 0.52f : (s - 1.52f) / 0.48f;
                    var a = bends[leg, bone];
                    var b = bends[leg, bone + 1];
                    float dx = b.X - a.X, dy = b.Y - a.Y, length = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (length < 3) continue;
                    dx /= length;
                    dy /= length;
                    float side = PixelNoise.Value(i, leg, 673) < 0.5f ? -1 : 1;
                    float nx = -dy * side * 0.85f + dx * 0.5f, ny = dx * side * 0.85f + dy * 0.5f;
                    float radius = LegAt(s, leg % 4, leg).Radius;
                    float x = a.X + (b.X - a.X) * u - dy * side * radius, y = a.Y + (b.Y - a.Y) * u + dx * side * radius, z = a.Z + (b.Z - a.Z) * u;
                    Bristle(image, into, x, y, z, nx, ny, 2, z > middle - 2 && PixelNoise.Value(i, leg, 677) > 0.6f);
                }
        }

        // How far a dot of the marking burns up: its heart most, its torn edge least, so that it keeps its shape.
        static float Blaze(Rgba color, float heat) => heat * Math.Max(0.35f, Math.Min(1.35f, (color.G - 130) / 85f));

        // Silk being drawn: loose ends trailing off the gathered ball, so that it reads as thread and not as an eye.
        static void Loose(PixelImage image, float x, float y, float radius, float spin)
        {
            for (int i = 0; i < 5; i++)
            {
                float turn = -2.7f + i * 0.62f, length = radius + (2 + 4 * PixelNoise.Value(i, 5, 691)) * spin;
                float ex = x + (float)Math.Cos(turn) * length, ey = y - (float)Math.Sin(turn) * length * 0.9f;
                Line(image, x + (float)Math.Cos(turn) * radius, y - (float)Math.Sin(turn) * radius, ex, ey, Silk.WithAlpha(i % 2 == 0 ? 200 : 130));
            }
        }

        // Eight small eyes: the middle pair narrow and lit, the rest only points in the dark of her brow.
        static void Eyes(PixelImage image, Cell[] into, Model model, (float X, float Y) chestAt, (float X, float Y, float Z) chest, float tilt, float roll, int phase)
        {
            float ct = (float)Math.Cos(tilt), st = (float)Math.Sin(tilt), cl = (float)Math.Cos(roll), sl = (float)Math.Sin(roll);
            (int X, int Y, bool Seen) At(float a, float r, float u)
            {
                (r, u) = (r * cl + u * sl, u * cl - r * sl);
                var q = model.Put(a * ct - u * st, r, a * st + u * ct);
                int x = (int)Math.Round(chestAt.X + q.X - OriginX), y = (int)Math.Round(chestAt.Y + q.Y - OriginY);
                if (!image.Inside(x, y)) return (x, y, false);
                ref var cell = ref into[y * Width + x];
                return (x, y, cell.Part == HeadPart && cell.Coat == Coat.Shell && chest.Z + q.Z > cell.Z - 1.3f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var small = At(6.4f, side * 2.9f, 2.7f);
                if (small.Seen) image[small.X, small.Y] = VenomRamp[phase >= 3 ? 3 : 2];
                var upper = At(5.6f, side * 1.3f, 4.1f);
                if (upper.Seen) image[upper.X, upper.Y] = VenomRamp[phase >= 3 ? 3 : 1];
                var eye = At(8.1f, side * 1.5f, 2.4f);
                if (!eye.Seen) continue;
                var brow = At(7.9f, side * 1.6f, 3.6f);
                if (brow.Seen) image[brow.X, brow.Y] = Ink;
                // Slanted down toward the middle of the face.
                var outer = At(7.6f, side * 2.5f, 2.9f);
                if (outer.Seen && outer.X != eye.X) image[outer.X, outer.Y] = VenomRamp[2];
                image[eye.X, eye.Y] = phase >= 2 ? VenomBright : VenomRamp[4];
            }
        }

        // The fangs themselves, curved in from the jaws, and the venom welling between them.
        static void Hooks(PixelImage image, float mx, float my, Model model, Pose p, int phase)
        {
            float rx = -model.Sin, ry = model.Cos * Deep, ax = model.Cos, ay = model.Sin * Deep;
            for (int side = -1; side <= 1; side += 2)
            {
                float wide = side * (1.6f + 0.9f * p.Fang), open = 1.6f * p.Fang;
                float bx = mx + rx * wide + ax * open, by = my + ry * wide + ay * open + 1.4f;
                float spread = side * (0.3f + 1.9f * p.Fang), reach = 0.4f + 1.8f * p.Fang, drop = 3.1f - 0.6f * p.Fang;
                float tx = bx + rx * spread + ax * reach, ty = by + ry * spread + ay * reach + drop;
                float hx = (bx + tx) / 2 + rx * side * 0.9f + ax * 0.5f, hy = (by + ty) / 2;
                Line(image, bx, by, hx, hy, ShellRamp[1]);
                Line(image, hx, hy, tx, ty, p.Glow > 0.3f ? VenomBright : phase >= 2 || p.Fang > 0.5f ? Venom : VenomDim);
            }
            if (p.Glow <= 0.1f) return;
            float radius = 0.8f + 1.8f * p.Glow, gx = mx + ax * 1.5f, gy = my + ay * 1.5f + 2.5f;
            for (int y = (int)(gy - radius - 1); y <= (int)(gy + radius + 1); y++)
                for (int x = (int)(gx - radius - 1); x <= (int)(gx + radius + 1); x++)
                {
                    float d = (x - gx) * (x - gx) + (y - gy) * (y - gy);
                    if (!image.Inside(x, y) || d > radius * radius) continue;
                    image[x, y] = d < radius * radius * 0.35f ? VenomBright : Venom;
                }
        }
    }
}
