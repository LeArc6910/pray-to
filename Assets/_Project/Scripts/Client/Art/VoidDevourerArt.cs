using System;

namespace Game.Client
{
    // The void devourer (EB6, Docs/EndgameBosses.md 2.6절): a whale as long as a hall that swallowed the stars beyond the
    // gate. Nobody could hold it in frames: its head turns on its own, its body swings round after it, and it is fourteen
    // tiles long. So it is not a stack of pictures but one figure drawn afresh for each pose: a spine of round slices from
    // the nose to the tail laid over the floor and seen from the same slant as everything else, each pixel coloured by
    // where on its hide it lies (the black back, the white lip and its teeth, the pleated throat, the bright band of its
    // belly), with its fins and flukes as thin blades and its eyes, its line of lights and the stars inside it as points on
    // the hide. The look is the human's drawing of 2026-12-22 (a flat black whale, a row of white dots down its flank, a
    // crescent eye, a striped throat behind a row of small sharp teeth, a blue line of light along its underside).
    struct WhalePose
    {
        // Where its head points and which way its body lies from the head back (radians).
        public float Facing, Body;
        // How far along its slow beat it is (radians) and how strongly its tail beats.
        public float Swim, Beat;
        // How wide its mouth is open (0 to 1), and how far its lower jaw is split in two (from the third awakening).
        public float Mouth, Split;
        // How high its head is (tiles) and the whole of it; below nothing it is sunk in the void.
        public float HeadLift, Height;
        // Its body bent to one side behind the chest, more the further back (how far the root of its flukes has turned,
        // radians), its tail raised (tiles), and the last third of it curled further than that (radians).
        public float Bend, TailLift, Tip;
        // The whole of it leaning over its own length at once (radians; above nothing to its left): how it turns and tires.
        public float Roll;
        // Its tail wrung further over than its chest (radians).
        public float Twist;
        // Its body run up against its own head: shorter and thicker (0 to 1; below nothing it is drawn out). Its chest full
        // of breath (0 to 1).
        public float Squash, Swell;
        // Its fins: raised (radians) and swept back (0 to 1, a little over laid flat to its sides); how much higher and how
        // much further back the right one is than the middle of the two, the left one as much the other way.
        public float FinRaise, FinSweep, FinTilt, FinSkew;
        // How far the ends of its fins and of its flukes trail behind the rest of them (radians, above nothing up).
        public float FlexLeft, FlexRight, Fluke;
        // The scales over its throat alight, the stars in it alight, the stars turned red (0 to 1 each).
        public float Throat, Stars, Red;
        // Light in its open mouth (0 to 1).
        public float Maw;
        // Its eyes shut for a moment.
        public bool Blink;
        public bool Blind, NoLeftFin, NoRightFin, NoTail;
        // The scales over the throat laid bare: someone is inside.
        public bool Full;
        // Struck: the hide a shade brighter.
        public bool Hurt;
        // How much of it has come apart into stars (0 to 1).
        public float Gone;
        // Not of the picture but of where it is shown (WorldView, the previews): how deep it lies in the void (0 on the
        // floor's level, 1 out of sight), how far it is up off its spot and how far ahead of it (tiles).
        public float Sunk, Lift, Surge;

        public static WhalePose Rest(float facing, float body) => new WhalePose { Facing = facing, Body = body, Beat = 1, FinSweep = 0.5f, Stars = 0.35f, Throat = 0.25f, Height = 1.1f };
    }

    static partial class VoidDevourerArt
    {
        const int Ppu = TileArt.Size;
        // Its head is at the middle of the picture, with room for the whole body whichever way it lies.
        public const int Size = 400;
        // How high its back stands over the point it is at, for the name and marks over it (pixels).
        public const int BodyHeight = 60;

        // The slant everything is seen from: how much of the height and of the way toward the camera shows.
        const float Down = 0.34f, Toward = 0.94f;
        const float HeightShown = 0.72f;

        static readonly Rgba Hide = Rgba.Hex("#090D24"), HideLit = Rgba.Hex("#121A40"), HideDeep = Rgba.Hex("#05071A");
        static readonly Rgba Rim = Rgba.Hex("#3F63B8"), RimDim = Rgba.Hex("#223472"), RimBright = Rgba.Hex("#8FB4EC");
        static readonly Rgba Pale = Rgba.Hex("#F4F8FF"), Pleat = Rgba.Hex("#A9C4EC"), PleatDeep = Rgba.Hex("#5E80C4"), Groove = Rgba.Hex("#1A2350");
        static readonly Rgba Glow = Rgba.Hex("#7FE6FF"), GlowDeep = Rgba.Hex("#2E7FC8"), RedStar = Rgba.Hex("#FF5A4A"), RedDeep = Rgba.Hex("#9A1E3C");
        static readonly Rgba Edge = Rgba.Hex("#02030C");
        static readonly Rgba MawDeep = Rgba.Hex("#080C28"), MawMid = Rgba.Hex("#1C2C78"), MawLit = Rgba.Hex("#5C8AF0");
        static readonly Rgba AuroraA = Rgba.Hex("#3FD0B8"), AuroraB = Rgba.Hex("#3A72DC");

        // Along the spine from the nose (below nothing) to the root of the flukes: how thick it is there (tiles).
        const float Nose = -2.9f, TailRoot = 9.3f;
        static readonly float[] AlongAt = { -2.9f, -2.6f, -2.0f, -1.0f, 0.2f, 1.6f, 3.2f, 5f, 7f, 8.6f, 9.3f };
        static readonly float[] ThickAt = { 0.45f, 0.85f, 1.25f, 1.65f, 1.92f, 2.05f, 1.95f, 1.5f, 0.92f, 0.5f, 0.36f };
        // Where its mouth ends and its lower jaw hangs from.
        const float Corner = 0.1f;
        // How far each jaw swings when it gapes (radians).
        const float UpperSwing = 0.5f, LowerSwing = 0.78f;

        static float Thick(float l)
        {
            if (l <= AlongAt[0]) return ThickAt[0];
            for (int i = 1; i < AlongAt.Length; i++)
            {
                if (l > AlongAt[i]) continue;
                float t = (l - AlongAt[i - 1]) / (AlongAt[i] - AlongAt[i - 1]);
                return ThickAt[i - 1] + (ThickAt[i] - ThickAt[i - 1]) * t;
            }
            return ThickAt[ThickAt.Length - 1];
        }

        readonly struct V3
        {
            public readonly float X, Y, Z;
            public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
            public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
            public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
            public static V3 operator *(V3 a, float k) => new V3(a.X * k, a.Y * k, a.Z * k);
            public float Dot(V3 b) => X * b.X + Y * b.Y + Z * b.Z;
            public V3 Cross(V3 b) => new V3(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
            public V3 Unit { get { float n = MathF.Sqrt(Dot(this)); return n < 1e-5f ? new V3(1, 0, 0) : this * (1 / n); } }
        }

        // Toward the camera, and the way up the picture.
        static readonly V3 Eye3 = new V3(0, -Toward, Down), Up3 = new V3(0, Down, Toward);

        // One slice of it: its middle, the way to the tail, its up and its side, how thick.
        struct Slice
        {
            public V3 At, Back, Up, Side;
            public float L, R;
        }

        enum Kind : byte { None, Back, Jaw, Fin, Fluke, Palate, Tongue, Web, Tooth, Stump }

        // Drawn into again and again: how near each pixel is, what of it shows there.
        static readonly float[] Near = new float[Size * Size];
        static readonly Kind[] What = new Kind[Size * Size];
        static readonly Rgba[] Paint = new Rgba[Size * Size];

        static float Smooth(float a, float b, float x)
        {
            float t = Math.Clamp((x - a) / (b - a), 0, 1);
            return t * t * (3 - 2 * t);
        }

        // The spine of the pose being drawn, laid once a picture: a slice every tenth of a tile from before the nose to
        // past the flukes. Its head and chest are one stiff piece; behind them it turns little by little, so however far
        // round its tail lies it is one curve and never a fold.
        const float SpineFrom = -3.2f, SpineStep = 0.1f;
        const int SpineLong = 129, SpineHead = 32;
        static readonly Slice[] Spine = new Slice[SpineLong];
        // How much of the way its body lies, of its bend and of the curl of its tail has been turned so far along it, and
        // how much its breath and its own weight make it thicker there.
        static readonly float[] Laid = new float[SpineLong], Bent = new float[SpineLong], Curled = new float[SpineLong], Chest = new float[SpineLong], Pressed = new float[SpineLong];
        // How far round its flukes have to lie for its tail to be where the simulation has it (World.PartAt).
        static readonly float LaidRound = SpineMade();

        static float SpineMade()
        {
            for (int i = 0; i < SpineLong; i++)
            {
                float l = SpineFrom + i * SpineStep;
                Chest[i] = MathF.Exp(-(l - 1.9f) * (l - 1.9f) / 5.5f);
                Pressed[i] = Smooth(0.2f, 2.4f, l) * (1 - 0.6f * Smooth(6, TailRoot, l));
                if (i == 0) continue;
                Laid[i] = Laid[i - 1] + Smooth(0.5f, 2.6f, l) * (1 - 0.7f * Smooth(7, TailRoot, l));
                Bent[i] = Bent[i - 1] + Smooth(1.2f, 3.6f, l) * (0.35f + l / TailRoot);
                Curled[i] = Curled[i - 1] + Smooth(4.6f, 7.5f, l);
            }
            int root = SpineHead + (int)(TailRoot / SpineStep);
            float mean = 0;
            for (int i = 0; i < SpineLong; i++)
            {
                (Laid[i], Bent[i], Curled[i]) = (Laid[i] / Laid[root], Bent[i] / Bent[root], Curled[i] / Curled[root]);
                if (i > SpineHead && i <= SpineHead + 86) mean += Laid[i] / 86;
            }
            return 1 / mean;
        }

        static void LaySpine(in WhalePose p)
        {
            float ahead = p.Facing + MathF.PI, lies = p.Body - ahead;
            lies -= 2 * MathF.PI * MathF.Round(lies / (2 * MathF.PI));
            // Folded right back on itself it goes round less, so that it comes to lie by its own side.
            float round = lies * LaidRound * (1 - 0.28f * MathF.Abs(lies) / MathF.PI);
            float hx = MathF.Cos(ahead), hy = MathF.Sin(ahead), x = 0, y = 0;
            for (int i = 0; i < SpineLong; i++)
            {
                float l = SpineFrom + i * SpineStep;
                ref var s = ref Spine[i];
                s.L = l;
                if (i <= SpineHead) s.At = new V3(hx * l, hy * l, HeightAt(p, l));
                else
                {
                    // Pushed up from behind it is shorter there.
                    float step = SpineStep * (1 - p.Squash * 0.5f * (Pressed[i] + Pressed[i - 1]));
                    float way = ahead + 0.5f * (round * (Laid[i] + Laid[i - 1]) + p.Bend * (Bent[i] + Bent[i - 1]) + p.Tip * (Curled[i] + Curled[i - 1]));
                    x += MathF.Cos(way) * step;
                    y += MathF.Sin(way) * step;
                    s.At = new V3(x, y, HeightAt(p, l));
                }
                s.R = Thick(l) * (1 + p.Swell * 0.3f * Chest[i] + p.Squash * 0.75f * Pressed[i]);
            }
            for (int i = 0; i < SpineLong; i++)
            {
                ref var s = ref Spine[i];
                s.Back = (Spine[Math.Min(i + 2, SpineLong - 1)].At - Spine[Math.Max(i - 2, 0)].At).Unit;
                s.Side = new V3(-s.Back.Y, s.Back.X, 0).Unit;
                s.Up = s.Back.Cross(s.Side).Unit;
                if (s.Up.Z < 0) s.Up = s.Up * -1;
                Rolled(p, s.L, ref s.Side, ref s.Up);
            }
        }

        static float HeightAt(in WhalePose p, float l)
        {
            float beat = p.Beat * (0.06f + 0.075f * MathF.Max(0, l)) * MathF.Sin(p.Swim - l * 0.55f);
            float head = p.HeadLift * (1 - Smooth(-1f, 5f, l));
            if (l < 0) head += p.HeadLift * -l * 0.28f;
            return p.Height + beat + head + p.TailLift * Smooth(3, TailRoot, l) + 0.9f;
        }

        // The slice so far along the spine that has been laid (LaySpine).
        static Slice SliceAt(float l)
        {
            float at = Math.Clamp((l - SpineFrom) / SpineStep, 0, SpineLong - 1.001f);
            int i = (int)at;
            float k = at - i, h = 1 - k;
            ref var a = ref Spine[i];
            ref var b = ref Spine[i + 1];
            return new Slice { At = a.At * h + b.At * k, Back = a.Back * h + b.Back * k, Side = a.Side * h + b.Side * k, Up = a.Up * h + b.Up * k, L = l, R = a.R * h + b.R * k };
        }

        // The side and the up of a slice of it as it leans.
        static void Rolled(in WhalePose p, float l, ref V3 side, ref V3 up)
        {
            float roll = p.Roll + p.Twist * Smooth(2.2f, TailRoot, l);
            if (roll == 0) return;
            float cos = MathF.Cos(roll), sin = MathF.Sin(roll);
            (side, up) = (side * cos + up * sin, up * cos - side * sin);
        }

        static void Where(V3 at, out float sx, out float sy, out float depth)
        {
            sx = Size / 2 + at.X * Ppu;
            sy = Size / 2 - (at.Y + (at.Z - 0.9f) * HeightShown) * Ppu;
            depth = at.Dot(Eye3);
        }

        // Where a point on or by a slice shows: the slice where it lies, the point off it as the camera sees it, the way
        // its hide is coloured (Round).
        static void Where(V3 at, V3 off, out float sx, out float sy, out float depth)
        {
            Where(at, out sx, out sy, out depth);
            sx += off.X * Ppu;
            sy -= off.Dot(Up3) * Ppu;
            depth += off.Dot(Eye3);
        }

        public static PixelImage Draw(in WhalePose pose)
        {
            var image = new PixelImage(Size, Size);
            Draw(pose, image);
            return image;
        }

        public static void Draw(in WhalePose p, PixelImage image)
        {
            if (Traits != Trait.None)
            {
                DrawFlesh(p, image);
                return;
            }
            Array.Fill(Near, float.MinValue);
            Array.Clear(What, 0, What.Length);
            float open = Math.Clamp(p.Mouth, 0, 1);
            LaySpine(p);
            // The far fin, then the body from the tail to the nose; what is nearer covers what is not either way.
            if (!p.NoTail) Flukes(p);
            if (!p.NoLeftFin) Fin(p, -1);
            if (!p.NoRightFin) Fin(p, 1);
            for (float l = TailRoot; l > Corner; l -= 0.22f) Round(SliceAt(l), p, 0, 0);
            for (float l = Corner; l >= Nose; l -= 0.16f)
            {
                // The upper jaw thrown up and the lower dropped, both from the corner of the mouth.
                var top = SliceAt(l);
                float far = Corner - l;
                if (open <= 0.02f)
                {
                    Round(top, p, 0, 0);
                    continue;
                }
                float up = open * UpperSwing, down = open * LowerSwing;
                Round(Tilted(p, top, far, up, 0), p, 1, open);
                if (p.Split > 0.02f)
                {
                    Round(Tilted(p, top, far, -down, 0.34f * p.Split * open), p, -1, open, 0.8f);
                    Round(Tilted(p, top, far, -down, -0.34f * p.Split * open), p, -1, open, 0.8f);
                }
                else Round(Tilted(p, top, far, -down, 0), p, -1, open);
            }
            if (open > 0.02f) Fangs(p, open);
            Lights(p);
            Finish(p, image);
        }

        // A slice of a jaw swung about the corner of the mouth, up and to the side (radians).
        static Slice Tilted(in WhalePose p, Slice s, float far, float pitch, float yaw)
        {
            var hinge = SliceAt(Corner);
            var ahead = hinge.Back * -1;
            var way = (ahead * MathF.Cos(yaw) + hinge.Side * MathF.Sin(yaw)).Unit;
            var lie = (way * MathF.Cos(pitch) + hinge.Up * MathF.Sin(pitch)).Unit;
            s.At = hinge.At + lie * far;
            s.Back = lie * -1;
            s.Side = new V3(-s.Back.Y, s.Back.X, 0).Unit;
            var u = s.Back.Cross(s.Side).Unit;
            s.Up = u.Z < 0 ? u * -1 : u;
            Rolled(p, s.L, ref s.Side, ref s.Up);
            return s;
        }

        // Where the lip runs round the head: level at the nose, falling a little toward the corner.
        static float Lip(float l) => 0.16f - 0.20f * Smooth(Nose + 0.6f, Corner, l);

        // A round slice painted: the whole of it (half 0), or only what is above its lip (1) or below it (-1), closed off
        // with the roof or the floor of the mouth.
        static void Round(in Slice s, in WhalePose p, int half, float open, float thin = 1)
        {
            float r = s.R * thin * Ppu;
            Where(s.At, out float cx, out float cy, out float depth);
            int x0 = Math.Max(0, (int)(cx - r)), x1 = Math.Min(Size - 1, (int)(cx + r) + 1);
            int y0 = Math.Max(0, (int)(cy - r)), y1 = Math.Min(Size - 1, (int)(cy + r) + 1);
            // The axes of the slice as the camera sees them.
            float ux = s.Up.X, uy = s.Up.Dot(Up3), uz = s.Up.Dot(Eye3);
            float bx = s.Back.X, by = s.Back.Dot(Up3), bz = s.Back.Dot(Eye3);
            float wx = s.Side.X, wy = s.Side.Dot(Up3), wz = s.Side.Dot(Eye3);
            float lip = Lip(s.L), tiles = r / Ppu;
            for (int y = y0; y <= y1; y++)
            {
                float dy = (cy - y - 0.5f) / r;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / r;
                    float n = dx * dx + dy * dy;
                    if (n > 1) continue;
                    float dz = MathF.Sqrt(1 - n);
                    int i = y * Size + x;
                    if (depth + dz * tiles <= Near[i]) continue;
                    float up = dx * ux + dy * uy + dz * uz;
                    if (half != 0 && (half > 0 ? up < lip : up > lip))
                    {
                        // Cut away there: the roof or the floor of the mouth where the ray meets the cut.
                        if (Math.Abs(uz) < 0.05f) continue;
                        float z = (lip - dx * ux - dy * uy) / uz;
                        if (z > dz || z < -dz) continue;
                        float d = depth + z * tiles;
                        if (d <= Near[i]) continue;
                        Near[i] = d;
                        What[i] = half > 0 ? Kind.Palate : Kind.Tongue;
                        float across = dx * wx + dy * wy + z * wz;
                        Paint[i] = Inside(s.L + (dx * bx + dy * by + z * bz) * tiles, across, half > 0, p);
                        continue;
                    }
                    Near[i] = depth + dz * tiles;
                    float along = s.L + (dx * bx + dy * by + dz * bz) * tiles;
                    float side = dx * wx + dy * wy + dz * wz;
                    // Round the slice alone, without its lean along the body, so what is drawn on it runs smoothly.
                    float turn = dx * bx + dy * by + dz * bz;
                    float round = 1 / MathF.Sqrt(MathF.Max(0.12f, 1 - turn * turn));
                    up = Math.Clamp(up * round, -1, 1);
                    side *= round;
                    What[i] = half < 0 || along < 1.8f && up < lip ? Kind.Jaw : Kind.Back;
                    Paint[i] = Skin(along, up, side, dx, dy, half, p);
                }
            }
        }

        // The mouth within: dark and starry, its floor lit when it draws breath.
        static Rgba Inside(float l, float across, bool roof, in WhalePose p)
        {
            float deep = Smooth(Nose, Corner, l);
            if (roof)
            {
                // The comb of its roof.
                bool comb = (int)MathF.Floor(across * 9 + 100) % 2 == 0;
                var plate = comb ? Pleat : PleatDeep;
                return plate.Mix(MawDeep, 0.25f + 0.75f * deep);
            }
            var c = MawMid.Mix(MawDeep, deep);
            if (MathF.Abs(across) < 0.09f) c = MawDeep;
            if (MathF.Abs(across) > 0.8f) c = Pleat;
            return c.Mix(p.Red > 0.5f ? RedStar : MawLit, p.Maw * (0.35f + 0.45f * deep));
        }

        static Rgba Skin(float l, float up, float side, float dx, float dy, int half, in WhalePose p)
        {
            float lip = Lip(l);
            bool throat = l < 2.4f;
            if (half == 0 && l < Corner || half != 0)
            {
                // The lip: a white line, a blue one over it.
                float line = 0.055f;
                if (up >= lip && up < lip + line) return Pale;
                if (up >= lip + line && up < lip + line * 2.2f) return Rim;
                if (half == 0 && up < lip)
                {
                    // Its teeth, hanging over the throat: larger toward the corner.
                    float size = 0.13f + 0.12f * Smooth(Nose, Corner - 0.6f, l);
                    float tooth = l * 2.2f - MathF.Floor(l * 2.2f);
                    float drop = size * (1 - MathF.Abs(tooth * 2 - 1)) * 1.4f;
                    if (up > lip - 0.03f) return Edge;
                    if (up > lip - 0.03f - drop) return Pale;
                    if (up > lip - 0.03f - drop - 0.05f) return Edge;
                }
            }
            if (throat && up < lip - 0.55f * Smooth(Corner - 0.1f, 2.4f, l))
            {
                // The pleats of its throat, running back and closing toward the belly.
                float around = MathF.Atan2(-up, MathF.Abs(side)) * 4.6f + l * 0.5f;
                float f = around - MathF.Floor(around);
                var c = f < 0.18f ? Groove : f < 0.42f ? PleatDeep : f < 0.68f ? Pleat : Pale;
                if (p.Full && l > -1.6f) c = c.Mix(p.Red > 0.5f ? RedStar : Glow, 0.25f + 0.2f * MathF.Sin(p.Swim * 5));
                return p.Hurt ? c.Mix(Pale, 0.4f) : c;
            }
            // The belly: a bright band where the light from below catches it.
            if (up < -0.5f) return up < -0.72f && l < 6.2f ? (up < -0.82f ? Pale : Pleat) : up < -0.62f ? Rim : RimDim;
            var hide = up > 0.8f ? HideLit : up < 0.05f ? HideDeep : Hide;
            return p.Hurt ? hide.Mix(Rim, 0.45f) : hide;
        }

        // ---- Blades: the fins and the flukes ----

        static void Dot(V3 at, V3 off, Rgba color, Kind kind, float nearer = 0)
        {
            Where(at, off, out float sx, out float sy, out float depth);
            int x = (int)sx, y = (int)sy;
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            int i = y * Size + x;
            if (depth + nearer <= Near[i]) return;
            Near[i] = depth + nearer;
            What[i] = kind;
            Paint[i] = color;
        }

        // A blade from its root along a way, curving back and its end trailing (trails: how far for each tile of it), its front edge pale and its back edge the colours of an aurora.
        static void Blade(V3 from, V3 root, V3 way, V3 back, float length, float wide, float curve, V3 trails, Kind kind, in WhalePose p, bool aurora)
        {
            const float step = 0.6f / Ppu;
            for (float a = 0; a <= length; a += step)
            {
                float t = a / length;
                float width = wide * (0.62f + 0.75f * t - 1.32f * t * t) * (t > 0.93f ? 1 - (t - 0.93f) * 8 : 1);
                if (width <= 0) break;
                var mid = way * a + back * (curve * t * t * length) + trails * (t * t * length);
                for (float b = -width * 0.5f; b <= width * 0.5f; b += step)
                {
                    float v = b / width + 0.5f;
                    var c = v < 0.06f + 0.6f / (width * Ppu) ? Pleat : v < 0.16f ? Hide : HideDeep;
                    if (aurora && v > 0.62f)
                    {
                        float wave = MathF.Sin(t * 9 - p.Swim * 2) * 0.12f;
                        float lit = Smooth(0.62f + wave, 1.05f, v);
                        var hue = p.Red > 0.5f ? RedDeep.Mix(AuroraB, t * 0.6f) : AuroraA.Mix(AuroraB, Math.Clamp(t + wave, 0, 1));
                        if (lit > 0.15f) c = Hide.Mix(hue, MathF.Round(lit * 4) / 4 * 0.75f);
                    }
                    Dot(from + mid + back * b, root, p.Hurt ? c.Mix(Rim, 0.4f) : c, kind);
                }
            }
        }

        static void Fin(in WhalePose p, int which)
        {
            var s = SliceAt(2.3f);
            // The same side the simulation counts from (World.PartAt).
            var outward = s.Side * which;
            float raise = p.FinRaise + which * p.FinTilt - 0.32f + 0.12f * MathF.Sin(p.Swim + 0.6f);
            // Raised from its back, so that both go over with it.
            V3 level = new V3(-s.Back.Y, s.Back.X, 0).Unit, high = new V3(0, 0, 1);
            Rolled(p, s.L, ref level, ref high);
            var way = (outward * MathF.Cos(raise) + high * MathF.Sin(raise)).Unit;
            float sweep = 0.25f + 0.9f * (p.FinSweep + which * p.FinSkew);
            way = (way * MathF.Cos(sweep) + s.Back * MathF.Sin(sweep)).Unit;
            var back = (s.Back - way * s.Back.Dot(way)).Unit;
            Blade(s.At, outward * (s.R * 0.72f) - s.Up * (s.R * 0.5f), way, back, 4.6f, 1.75f, 0.22f, high * (which < 0 ? p.FlexLeft : p.FlexRight), Kind.Fin, p, aurora: true);
        }

        static void Flukes(in WhalePose p)
        {
            var s = SliceAt(TailRoot);
            float flap = 0.35f * MathF.Sin(p.Swim - TailRoot * 0.55f - 0.8f) * p.Beat + p.Fluke;
            for (int which = -1; which <= 1; which += 2)
            {
                var way = (s.Side * which * 0.86f + s.Back * 0.62f + s.Up * (0.15f + flap)).Unit;
                var back = (s.Back - way * s.Back.Dot(way)).Unit;
                Blade(s.At, s.Back * -0.15f, way, back, 2.7f, 1.35f, -0.02f, s.Up * (p.Fluke * 0.8f), Kind.Fluke, p, aurora: true);
            }
        }

        // The teeth of an open mouth, hanging from the upper lip and standing in the lower.
        static void Fangs(in WhalePose p, float open)
        {
            for (int part = 0; part < 2; part++)
                for (int which = -1; which <= 1; which += 2)
                    for (float l = Nose + 0.25f; l < Corner - 0.3f; l += 0.36f)
                    {
                        bool upper = part == 0;
                        var top = SliceAt(l);
                        float yaw = !upper && p.Split > 0.02f ? 0.34f * p.Split * open * which : 0;
                        var s = Tilted(p, top, Corner - l, upper ? open * UpperSwing : -open * LowerSwing, yaw);
                        float lip = Lip(l), out_ = MathF.Sqrt(1 - lip * lip) * 0.94f;
                        var root = s.Side * (which * out_ * s.R) + s.Up * (lip * s.R);
                        float tall = (upper ? 0.62f : 0.4f) * (0.6f + 0.4f * open);
                        for (float h = 0; h <= tall; h += 0.5f / Ppu)
                            for (float b = -0.15f * (1 - h / tall); b <= 0.15f * (1 - h / tall); b += 0.5f / Ppu)
                                Dot(s.At, root + s.Up * (upper ? -h : h) + s.Back * b, h < tall * 0.7f ? Pale : Pleat, Kind.Jaw, 0.06f);
                    }
        }

        // ---- Points of light on and in its hide ----

        // A point of the hide, so far along and so high round (-1 the belly, 1 the back) on one side, if it can be seen.
        static bool OnHide(in WhalePose p, float l, float up, int which, out int x, out int y)
        {
            var s = l < Corner && p.Mouth > 0.02f ? Tilted(p, SliceAt(l), Corner - l, (up > Lip(l) ? UpperSwing : -LowerSwing) * p.Mouth, 0) : SliceAt(l);
            var n = (s.Up * up + s.Side * (which * MathF.Sqrt(MathF.Max(0, 1 - up * up)))).Unit;
            Where(s.At, n * s.R, out float sx, out float sy, out float depth);
            x = (int)sx;
            y = (int)sy;
            if (n.Dot(Eye3) < 0.12f || x < 2 || y < 2 || x >= Size - 2 || y >= Size - 2) return false;
            return depth >= Near[y * Size + x] - 0.28f;
        }

        static void Put(int x, int y, Rgba color)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            int i = y * Size + x;
            if (What[i] != Kind.None) Paint[i] = What[i] == Kind.Palate || What[i] == Kind.Tongue ? Paint[i] : color;
        }

        static void Lights(in WhalePose p)
        {
            var star = Pale.Mix(RedStar, p.Red);
            // The stars it swallowed, deep in its hide: each beating in its own time, more of them as it draws on them.
            for (int k = 0; k < 110; k++)
            {
                float l = Nose + 1.2f + PixelNoise.Value(k, 1, 61) * (TailRoot - Nose - 1.6f);
                float up = -0.1f + 1.08f * PixelNoise.Value(k, 2, 61);
                int which = k % 2 == 0 ? 1 : -1;
                float beat = 0.5f + 0.5f * MathF.Sin(p.Swim * (0.6f + PixelNoise.Value(k, 3, 61)) + k * 1.7f);
                float lit = p.Stars * (0.35f + 0.65f * beat) * (k % 5 == 0 ? 1.5f : 0.8f);
                if (lit < 0.12f || PixelNoise.Value(k, 4, 61) > 0.35f + 0.65f * p.Stars || !OnHide(p, l, up, which, out int x, out int y)) continue;
                var hue = (k % 3 == 0 ? Glow : k % 3 == 1 ? Pale : MawLit).Mix(RedStar, p.Red);
                Put(x, y, Hide.Mix(hue, Math.Min(1, lit)));
                if (k % 5 != 0 || p.Stars < 0.6f) continue;
                var arm = Hide.Mix(hue, Math.Min(1, lit) * 0.45f);
                Put(x - 1, y, arm);
                Put(x + 1, y, arm);
                Put(x, y - 1, arm);
                Put(x, y + 1, arm);
            }
            // The line of lights down its flank.
            for (int which = -1; which <= 1; which += 2)
            {
                for (float l = 0.75f; l < 8.4f; l += 0.46f)
                {
                    if (!OnHide(p, l, 0.36f - 0.16f * Smooth(1, 7, l), which, out int x, out int y)) continue;
                    Put(x, y, star);
                    if ((int)(l * 10) % 3 == 0) Put(x + 1, y, star.Mix(Hide, 0.35f));
                }
                // The scales over its throat: two rows of them, a pulse of light running down.
                for (int row = 0; row < 3; row++)
                    for (int j = 0; j < 15; j++)
                    {
                        float up = -0.95f + (j + (row % 2) * 0.5f) * 0.12f;
                        if (up > 0.62f || !OnHide(p, 1.35f + row * 0.3f, up, which, out int x, out int y)) continue;
                        float pulse = 0.5f + 0.5f * MathF.Sin(p.Swim * 2.2f - row * 0.9f - j * 0.35f);
                        float lit = Math.Clamp(p.Throat * (0.45f + 0.75f * pulse) + (p.Full ? 0.45f : 0), 0, 1);
                        var hue = (p.Full ? Pale : Glow).Mix(RedStar, p.Red * 0.85f);
                        Put(x, y, GlowDeep.Mix(RedDeep, p.Red).Mix(hue, lit));
                        Put(x + 1, y, GlowDeep.Mix(RedDeep, p.Red).Mix(hue, lit * 0.6f));
                        Put(x, y + 1, Hide.Mix(GlowDeep, 0.3f + 0.7f * lit));
                    }
                // Its eye: a crescent with a bright point in it, or shut and leaking light.
                if (!OnHide(p, 0.35f, 0.24f, which, out int ex, out int ey)) continue;
                int dir = MathF.Cos(p.Facing) * 1f >= 0 ? 1 : -1;
                if (p.Blind)
                {
                    for (int k = -2; k <= 2; k++) Put(ex + k, ey + (k == 0 ? 1 : 0), RimDim);
                    Put(ex, ey + 2, star);
                    Put(ex - dir, ey + 3, Rim);
                    continue;
                }
                if (p.Blink)
                {
                    for (int k = -3; k <= 3; k++) Put(ex + k, ey + (k is -3 or 3 ? 0 : 1), Rim);
                    continue;
                }
                for (int yy = -4; yy <= 4; yy++) for (int xx = -3; xx <= 3; xx++) if (xx * xx + yy * yy * 0.8f <= 12) Put(ex + xx, ey + yy, Edge);
                foreach (var (ax, ay) in EyeShape) Put(ex - ax * dir, ey + ay, star);
            }
        }

        static readonly (int, int)[] EyeShape = { (-1, -3), (0, -3), (1, -2), (2, -1), (2, 0), (2, 1), (1, 2), (0, 3), (-1, 3), (0, 0), (-1, 0) };

        // ---- The edge of light round it ----

        static void Finish(in WhalePose p, PixelImage image)
        {
            var rim = Rim.Mix(RedDeep, p.Red * 0.7f);
            var bright = RimBright.Mix(RedStar, p.Red * 0.6f);
            for (int y = 1; y < Size - 1; y++)
            {
                for (int x = 1; x < Size - 1; x++)
                {
                    int i = y * Size + x;
                    if (What[i] == Kind.None)
                    {
                        image[x, y] = What[i - 1] != Kind.None || What[i + 1] != Kind.None || What[i - Size] != Kind.None || What[i + Size] != Kind.None ? Edge : Rgba.Clear;
                        continue;
                    }
                    var c = Paint[i];
                    float near = Near[i];
                    // Lit from the void below: bright under it, dim at its sides, the least over its back; and where one
                    // part of it lies over another, the nearer one's edge.
                    bool low = What[i + Size] == Kind.None, high = What[i - Size] == Kind.None;
                    bool aside = What[i - 1] == Kind.None || What[i + 1] == Kind.None;
                    if (What[i] != Kind.Palate && What[i] != Kind.Tongue)
                    {
                        if (low) c = bright;
                        else if (aside) c = rim;
                        else if (high) c = RimDim;
                        else if (near - Near[i + Size] > 0.9f || near - Near[i - 1] > 0.9f || near - Near[i + 1] > 0.9f) c = rim;
                        else if (near - Near[i - Size] > 0.9f) c = RimDim;
                    }
                    if (p.Gone > 0 && PixelNoise.Value(x / 2, y / 2, 17) < p.Gone * 1.15f)
                    {
                        // Coming apart: here a hole, there a star set free.
                        float s = PixelNoise.Value(x, y, 23);
                        c = s < 0.06f ? Pale.Mix(RedStar, p.Red) : s < 0.12f ? Glow : Rgba.Clear;
                    }
                    image[x, y] = c;
                }
            }
        }
    }
}
