using System;

namespace Game.Client
{
    // The black knight bent (Docs/BossMotion.md): the poses of his own weight (rest, walking, turning, a blow felt, worn
    // down, his fall, his entrance) are not squashed and leaned whole as the blows are, but folded where a man folds: two
    // legs jointed at the knee under a hip that sinks and goes back, the trunk tipped over at the waist, the great helm and
    // each shoulder on their own, an elbow in each arm, a hand that lets go, and the hammer's head left where it stands on
    // the floor while the haft goes over.
    static partial class KnightArt
    {
        // A is his right side and B his left here, whichever is nearer to the viewer.
        struct Bend
        {
            // The hip let down (pixels) and carried ahead; the trunk tipped over ahead of it (degrees).
            public float Sink, Hip, Bow;
            // Tipped over to his right, and his hip carried over to that side (pixels): seen from the front and behind.
            public float Roll, Sway;
            // The helm by itself: ahead, down, and nodded (degrees, ahead and down).
            public float HeadX, HeadY, Nod;
            // His right shoulder back and the left one ahead.
            public float Twist;
            // The heels off the floor (degrees, over the toes).
            public float HeelA, HeelB;
            // A hand off the haft (0 to 1), and where it hangs from its shoulder then.
            public float LooseA, AX, AY, LooseB, BX, BY;
            // Both hands drawn in to his body; the elbows out.
            public float Tuck, Elbow;
            // The hammer's head stood on the floor so far ahead of him, and how much it is that which holds the haft.
            public float Plant, PlantX;
            // The hammer's way on the screen set by itself (turning round): degrees, and how much so.
            public float Way, Set;

            public static Bend Lerp(Bend a, Bend b, float u)
            {
                float L(float x, float y) => x + (y - x) * u;
                // A place only one of the two knows is that one's.
                float Own(float x, float y, float knowsX, float knowsY) => knowsX <= 0 ? y : knowsY <= 0 ? x : L(x, y);
                return new Bend
                {
                    Sink = L(a.Sink, b.Sink), Hip = L(a.Hip, b.Hip), Bow = L(a.Bow, b.Bow), Roll = L(a.Roll, b.Roll), Sway = L(a.Sway, b.Sway), HeadX = L(a.HeadX, b.HeadX), HeadY = L(a.HeadY, b.HeadY), Nod = L(a.Nod, b.Nod),
                    Twist = L(a.Twist, b.Twist), HeelA = L(a.HeelA, b.HeelA), HeelB = L(a.HeelB, b.HeelB),
                    LooseA = L(a.LooseA, b.LooseA), AX = Own(a.AX, b.AX, a.LooseA, b.LooseA), AY = Own(a.AY, b.AY, a.LooseA, b.LooseA),
                    LooseB = L(a.LooseB, b.LooseB), BX = Own(a.BX, b.BX, a.LooseB, b.LooseB), BY = Own(a.BY, b.BY, a.LooseB, b.LooseB),
                    Tuck = L(a.Tuck, b.Tuck), Elbow = L(a.Elbow, b.Elbow), Plant = L(a.Plant, b.Plant), PlantX = Own(a.PlantX, b.PlantX, a.Plant, b.Plant),
                    Way = Own(a.Way, b.Way, a.Set, b.Set), Set = L(a.Set, b.Set),
                };
            }

            // How far apart two are, in frames between them.
            public static float Apart(Bend a, Bend b)
            {
                float D(float x, float y, float of) => Math.Abs(x - y) / of;
                return Math.Max(Math.Max(D(a.Sink, b.Sink, 3), D(a.Hip, b.Hip, 4)), Math.Max(Math.Max(D(a.Bow, b.Bow, 9), D(a.Nod, b.Nod, 14)), Math.Max(D(a.Twist, b.Twist, 3.5f), D(a.Tuck, b.Tuck, 0.5f))));
            }
        }

        // What there is to bend in each view, in the picture's own pixels.
        sealed class Frame
        {
            // Where he folds, and the last row of him that goes with the trunk's foot and not with his legs.
            public (float X, float Y) Waist;
            public int Skirt;
            // A step ahead on the screen.
            public (float X, float Y) Ahead;
            // His right side is the picture's second limb (seen from behind).
            public bool Behind;
            // The hips, the boots (boxes of the picture) and where each boot's ankle stands at rest; the nearer leg last.
            public (float X, float Y) HipA, HipB, AnkleA, AnkleB;
            public Box BootA, BootB;
            public bool NearA;
            // The plates of his shoulders: a round each (the middle and how far across and down).
            public (float X, float Y, float Rx, float Ry) PadA, PadB;
            public (float X, float Y) Neck;
            // The helm goes down behind the plates of his shoulders, not in front of his breast.
            public bool HelmUnder;
            // Where the hammer's head stands to the side of him when it is stood ahead.
            public float Aside;
        }

        static readonly Frame SideFrame = new Frame
        {
            Waist = (31, 42), Skirt = 47, Ahead = (1, 0),
            HipA = (30, 45), HipB = (33, 44), AnkleA = (31, 55), AnkleB = (33, 54), BootA = new Box(27, 53, 39, 62), BootB = new Box(27, 53, 39, 62), NearA = true,
            PadA = (31, 18, 10.5f, 10), PadB = (0, 0, 0, 0), Neck = (35, 10), HelmUnder = true,
        };

        static readonly Frame FrontSideFrame = new Frame
        {
            Waist = (30, 42), Skirt = 47, Ahead = (0.85f, 0.3f),
            HipA = (26, 45), HipB = (36, 44), AnkleA = (25, 55), AnkleB = (37, 51), BootA = new Box(20, 53, 30, 62), BootB = new Box(20, 53, 30, 62), NearA = true,
            PadA = (24, 16.5f, 10, 9), PadB = (0, 0, 0, 0), Neck = (37, 12),
        };

        static readonly Frame FrontFrame = new Frame
        {
            Waist = (32, 43), Skirt = 48, Ahead = (0, 0.5f),
            HipA = (22, 45), HipB = (41, 44), AnkleA = (19, 55), AnkleB = (45, 51), BootA = new Box(14, 53, 23, 62), BootB = new Box(40, 49, 52, 57), NearA = true,
            PadA = (17, 15, 9.5f, 8.5f), PadB = (48.5f, 13, 8, 9), Neck = (34, 13), Aside = 9,
        };

        static readonly Frame BackSideFrame = new Frame
        {
            Waist = (30, 42), Skirt = 47, Ahead = (0.85f, -0.3f), Behind = true,
            HipA = (40, 45), HipB = (24, 44), AnkleA = (40, 54), AnkleB = (22, 50), BootA = new Box(36, 51, 48, 62), BootB = new Box(17, 48, 26, 57),  NearA = true,
            PadA = (44, 18, 8.5f, 9), PadB = (15, 13, 6, 9), Neck = (33, 9), HelmUnder = true,
        };

        static readonly Frame BackFrame = new Frame
        {
            Waist = (32, 43), Skirt = 48, Ahead = (0, -0.4f), Behind = true,
            HipA = (41, 45), HipB = (23, 45), AnkleA = (43, 54), AnkleB = (20, 54), BootA = new Box(37, 51, 49, 61), BootB = new Box(14, 51, 25, 61), NearA = true,
            PadA = (48, 15, 7.5f, 8), PadB = (16, 15, 7.5f, 8), Neck = (30, 10), HelmUnder = true, Aside = -6,
        };

        static Frame FrameOf(BossView view) => view == BossView.Side ? SideFrame : view == BossView.FrontSide ? FrontSideFrame : view == BossView.Front ? FrontFrame : view == BossView.BackSide ? BackSideFrame : BackFrame;

        // The row of the picture the floor lies on under the nearer foot.
        const int Ground = 62;

        static (float X, float Y) Turned(float x, float y, float degrees)
        {
            float a = degrees * (float)Math.PI / 180, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return (x * c - y * s, x * s + y * c);
        }

        // Where a joint between two bones goes: out of the straight to the side (sign) asked for.
        static (float X, float Y) Bent((float X, float Y) from, (float X, float Y) to, float upper, float lower, float sign)
        {
            float dx = to.X - from.X, dy = to.Y - from.Y, far = Math.Max(0.01f, (float)Math.Sqrt(dx * dx + dy * dy));
            if (far >= upper + lower) return (from.X + dx * upper / (upper + lower), from.Y + dy * upper / (upper + lower));
            float along = (upper * upper - lower * lower + far * far) / (2 * far), off = (float)Math.Sqrt(Math.Max(0, upper * upper - along * along));
            return (from.X + dx / far * along + sign * dy / far * off, from.Y + dy / far * along - sign * dx / far * off);
        }

        // A plated limb of two bones; dim: further from the viewer, so darker.
        static void Limb(PixelImage canvas, (float X, float Y) a, (float X, float Y) k, (float X, float Y) b, float thick, float thin, float dim)
        {
            float Long((float X, float Y) p, (float X, float Y) q) => Math.Max(0.5f, (float)Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y)));
            float upper = Long(a, k), lower = Long(k, b), whole = upper + lower;
            int x0 = (int)(Math.Min(a.X, Math.Min(k.X, b.X)) - thick - 2), x1 = (int)(Math.Max(a.X, Math.Max(k.X, b.X)) + thick + 2);
            int y0 = (int)(Math.Min(a.Y, Math.Min(k.Y, b.Y)) - thick - 2), y1 = (int)(Math.Max(a.Y, Math.Max(k.Y, b.Y)) + thick + 2);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (!canvas.Inside(x, y)) continue;
                    (float Off, float Along, float Across, float Ux, float Uy) On((float X, float Y) p, (float X, float Y) q, float length)
                    {
                        float ux = (q.X - p.X) / length, uy = (q.Y - p.Y) / length, rx = x - p.X, ry = y - p.Y;
                        float along = Math.Max(0, Math.Min(length, rx * ux + ry * uy));
                        float ox = rx - ux * along, oy = ry - uy * along;
                        return ((float)Math.Sqrt(ox * ox + oy * oy), along, ry * ux - rx * uy, ux, uy);
                    }
                    var first = On(a, k, upper);
                    var second = On(k, b, lower);
                    bool over = first.Off < second.Off;
                    var on = over ? first : second;
                    float at = over ? on.Along : upper + on.Along, wide = thick + (thin - thick) * at / whole;
                    if (on.Off > wide) continue;
                    // The plates are laid along the limb with the cop at the joint, wherever that is.
                    float spread = at < upper ? at / upper * 0.47f : 0.47f + (at - upper) / lower * 0.53f;
                    var c = on.Off > wide - 0.9f ? Ink.Mix(IronRamp[2], 0.3f) : ArmAt(spread, whole, Math.Max(-1, Math.Min(1, on.Across / (wide - 0.6f))), on.Ux, on.Uy);
                    canvas[x, y] = dim > 0 ? c.Mix(Shade, dim) : c;
                }
            }
        }

        // The picture folded at his joints, as Compose gives it whole. helm: another view's helm on his shoulders (he looks
        // round before the rest of him comes), mirrored or not.
        static PixelImage ComposeBent(BossView view, Pose pose, bool bare, (BossView View, bool Flipped)? helm, out (float X, float Y) hands, out (float X, float Y)? stood)
        {
            var bend = pose.Bend;
            var of = FrameOf(view);
            var image = Traits != PlateWork.Trait.None ? FinishedView(view, bare).Image : ViewOf(view, bare);
            var parts = Traits != PlateWork.Trait.None ? FinishedPartsOf(view) : PartsOf(view);
            var boxes = BoxesOf(view);
            var (right, left) = of.Behind ? (boxes.ArmB, boxes.ArmA) : (boxes.ArmA, boxes.ArmB);
            var (rightPart, leftPart) = of.Behind ? (Part.ArmB, Part.ArmA) : (Part.ArmA, Part.ArmB);
            int w = image.Width, h = image.Height;
            bool flat = view == BossView.Front || view == BossView.Back;
            var canvas = new PixelImage(w + 2 * Margin, h + Headroom);
            (float X, float Y) Out((float X, float Y) p) => (p.X + Margin, p.Y + Headroom);

            // ---- The trunk: tipped over at the waist from the side, drawn in and brought nearer from the front. ----
            float tip = flat ? bend.Roll * (of.Behind ? 1 : -1) : bend.Bow * (view == BossView.Side ? 1 : 0.85f);
            float sway = bend.Sway * (view == BossView.Side ? 0 : view == BossView.FrontSide ? -0.5f : view == BossView.BackSide ? 0.5f : of.Behind ? 1 : -1);
            float bow = bend.Bow * (float)Math.PI / 180, sin = (float)Math.Sin(bow);
            float fold = flat ? Math.Max(0.5f, (float)Math.Cos(bow)) : 1;
            // Rolled right over on his side he lies along the floor, away from the eye.
            float low = flat ? 1 - 0.34f * Part01(bend.Roll, 25, 60) : 1;
            float cx = of.Waist.X + sway + bend.Hip * of.Ahead.X, cy = of.Waist.Y + bend.Sink + bend.Hip * of.Ahead.Y - (1 - low) * 22;
            (float X, float Y) Trunk(float x, float y)
            {
                var (rx, ry) = Turned(x - of.Waist.X, (y - of.Waist.Y) * fold, tip);
                return (cx + rx, cy + ry * low);
            }
            // Painted through the trunk's turn, from where a pixel lies now back to the picture's.
            void Paint(Func<int, int, Rgba> from, float dx, float dy, float nod, (float X, float Y) about, float dim = 0)
            {
                for (int y = 0; y < canvas.Height; y++)
                {
                    for (int x = 0; x < canvas.Width; x++)
                    {
                        var (px, py) = Turned(x - Margin - cx, (y - Headroom - cy) / low, -tip);
                        px += of.Waist.X;
                        py = py / fold + of.Waist.Y;
                        px -= dx;
                        py -= dy;
                        if (nod != 0)
                        {
                            (px, py) = Turned(px - about.X, py - about.Y, -nod);
                            px += about.X;
                            py += about.Y;
                        }
                        int sx = (int)Math.Round(px), sy = (int)Math.Round(py);
                        if (sx < 0 || sy < 0 || sx >= w || sy >= h) continue;
                        var c = from(sx, sy);
                        if (c.A > 0) canvas[x, y] = dim > 0 ? c.Mix(Shade, dim) : c;
                    }
                }
            }

            var (helmLeft, helmTop, helmRows) = BareHeadOf(view);
            bool Helm(int x, int y) => y >= helmTop && y < helmTop + helmRows.Length && x >= helmLeft && x < helmLeft + helmRows[y - helmTop].Length && helmRows[y - helmTop][x - helmLeft] != '.';
            bool Pad(int x, int y, (float X, float Y, float Rx, float Ry) pad)
            {
                if (pad.Rx <= 0 || Helm(x, y)) return false;
                float ox = (x - pad.X) / pad.Rx, oy = (y - pad.Y) / pad.Ry;
                return ox * ox + oy * oy <= 1;
            }

            // ---- His legs: the hips where the trunk's foot is, the boots where they stand, the knees ahead between. ----
            void Leg(bool a)
            {
                var hip = a ? of.HipA : of.HipB;
                var ankle = a ? of.AnkleA : of.AnkleB;
                var boot = a ? of.BootA : of.BootB;
                float step = a ? pose.StepA : pose.StepB, lift = a ? pose.LiftA : pose.LiftB, heel = a ? bend.HeelA : bend.HeelB;
                // Ahead of him and up, in the plane he walks in.
                float stands = ankle.Y - hip.Y, bone = stands * 0.56f + 0.6f;
                float sole = boot.Y1 - ankle.Y, toe = 6;
                var (backX, backY) = Turned(-toe, -sole, heel);
                float ankleZ = step + toe + backX, ankleUp = lift - sole - backY;
                float hipUp = stands - bend.Sink, far = Math.Max(0.01f, (float)Math.Sqrt((ankleZ - bend.Hip) * (ankleZ - bend.Hip) + (hipUp - ankleUp) * (hipUp - ankleUp)));
                float reach = bone * 2 < far ? far / 2 : bone;
                var knee = Bent((bend.Hip, -hipUp), (ankleZ, -ankleUp), reach, reach, 1);
                (float X, float Y) Seen(float z, float up, float between) =>
                    Out((hip.X + (ankle.X - hip.X) * between + z * of.Ahead.X, ankle.Y - up + z * of.Ahead.Y));
                var top = Seen(bend.Hip, hipUp, 0);
                top.X += sway;
                var mid = Seen(knee.X, -knee.Y, 0.45f);
                mid.X += sway * 0.5f;
                var foot = Seen(ankleZ, ankleUp, 1);
                bool near = a == of.NearA;
                float dim = near ? 0 : 0.34f;
                // The boot, tipped over its toes.
                float seenHeel = flat ? 0 : heel;
                var at = Seen(step, lift, 1);
                float middle = (boot.X0 + boot.X1) / 2f;
                if (view == BossView.Side || view == BossView.FrontSide) middle = boot.X0 + 4;
                float drawnUp = flat ? heel * 0.05f : 0;
                for (int y = (int)at.Y - 14; y <= (int)at.Y + 14; y++)
                {
                    for (int x = (int)at.X - 14; x <= (int)at.X + 14; x++)
                    {
                        if (!canvas.Inside(x, y)) continue;
                        var (rx, ry) = Turned(x - at.X - toe * (flat ? 0 : 1), y + drawnUp - at.Y - sole, -seenHeel);
                        int sx = (int)Math.Round(middle + rx + toe * (flat ? 0 : 1)), sy = (int)Math.Round(boot.Y1 + ry);
                        if (!boot.Holds(sx, sy) || image[sx, sy].A == 0 || parts[sx, sy] == Part.ArmA || parts[sx, sy] == Part.ArmB || IsTabard(image[sx, sy])) continue;
                        canvas[x, y] = dim > 0 ? image[sx, sy].Mix(Shade, dim) : image[sx, sy];
                    }
                }
                Limb(canvas, top, mid, foot, 5.2f, 4.1f, dim);
            }

            Leg(!of.NearA);
            Leg(of.NearA);

            // ---- What hangs from his waist goes with the hip, and lies on the floor as he comes down to it. ----
            int hx = (int)Math.Round(sway + bend.Hip * of.Ahead.X), hy = (int)Math.Round(bend.Sink + bend.Hip * of.Ahead.Y);
            for (int y = (int)of.Waist.Y - 3; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0) continue;
                    bool cloth = IsTabard(c);
                    if (parts[x, y] == Part.ArmA || parts[x, y] == Part.ArmB) continue;
                    if (!cloth && y > of.Skirt && !(Traits != PlateWork.Trait.None && Cloth(x, y))) continue;
                    if (y + hy > Ground) continue;
                    canvas[x + hx + Margin, y + hy + Headroom] = c;
                }
            }
            // The dark line round the cloth is the cloth's.
            bool Cloth(int x, int y)
            {
                if (PlateWork.Lum(image[x, y]) > 24) return false;
                for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                        if (image.IsSet(x + ox, y + oy) && IsTabard(image[x + ox, y + oy])) return true;
                return false;
            }

            bool plated = Traits != PlateWork.Trait.None;
            var before = plated ? canvas.Copy() : null;
            void Shadow(float strength)
            {
                if (!plated) return;
                PlateWork.Cast(canvas, PlateWork.Changed(before, canvas), CastShade, strength);
                before = canvas.Copy();
            }

            // ---- The helm. ----
            var (helmView, mirrored) = helm ?? (view, false);
            var helmImage = helmView == view ? image : plated ? FinishedView(helmView, bare).Image : ViewOf(helmView, bare);
            var (otherLeft, otherTop, otherRows) = BareHeadOf(helmView);
            var neck = FrameOf(helmView).Neck;
            Rgba HelmAt(int x, int y)
            {
                // From this view's neck to the other's.
                int ox = (int)Math.Round((x - of.Neck.X) * (mirrored ? -1 : 1) + neck.X), oy = (int)Math.Round(y - of.Neck.Y + neck.Y);
                int row = oy - otherTop, column = ox - otherLeft;
                if (row < 0 || row >= otherRows.Length || column < 0 || column >= otherRows[row].Length || otherRows[row][column] == '.') return Rgba.Clear;
                return helmImage[ox, oy];
            }
            float helmX = flat ? bend.HeadX * 0.15f : bend.HeadX, helmY = bend.HeadY + (view == BossView.Front ? sin * 9 + bend.HeadX * 0.5f : view == BossView.Back ? -bend.HeadX * 0.3f + sin * 2 : 0) + (flat ? bend.Nod * (view == BossView.Front ? 0.09f : -0.05f) : 0);
            void LayHelm() => Paint(HelmAt, helmX, helmY / fold, flat ? 0 : bend.Nod, of.Neck);

            // ---- The trunk, its shoulders carried round each other. ----
            float padY = view == BossView.Front ? sin * 3 : 0;
            (float X, float Y) Round(float way) => flat ? (way * 0.35f * (of.Behind ? 1 : -1), (view == BossView.Front ? -way : way) * 0.55f) : (-way * of.Ahead.X, -way * of.Ahead.Y * 0.8f);
            var roundA = Round(bend.Twist);
            var roundB = Round(-bend.Twist);
            int waist = (int)of.Waist.Y + 1;
            var trunk = TrunkOf(view, bare);
            Rgba TrunkAt(int x, int y)
            {
                if (y > waist || Helm(x, y) && y < of.Neck.Y - 1) return Rgba.Clear;
                var c = image[x, y];
                if (trunk != null && trunk[x, y].A > 0) return trunk[x, y];
                if (c.A == 0) return c;
                if (Helm(x, y)) return Shade;
                if (parts[x, y] != Part.Body)
                {
                    // Behind an arm that has moved off: him in shade, where he is on both sides of it.
                    bool Body(int k) => image[k, y].A > 0 && parts[k, y] == Part.Body;
                    int l = -1, r = -1;
                    for (int k = x - 1; k >= 0 && l < 0; k--) if (Body(k)) l = k;
                    for (int k = x + 1; k < w && r < 0; k++) if (Body(k)) r = k;
                    return l >= 0 && r >= 0 ? image.MirrorInto(x, y, x - l <= r - x ? l : r, Body).Mix(Shade, 0.35f) : Rgba.Clear;
                }
                bool moved = Math.Abs(bend.Twist) >= 1 && (Pad(x, y, of.PadA) || Pad(x, y, of.PadB));
                return moved ? c.Mix(Shade, 0.6f) : c;
            }
            Rgba PadAt(int x, int y, (float X, float Y, float Rx, float Ry) pad) => Pad(x, y, pad) && parts[x, y] == Part.Body ? image[x, y] : Rgba.Clear;

            // ---- The hands: on the haft, or hanging from the shoulder. ----
            var fistA = right.Fist;
            var fistB = left.Fist;
            float mx = (fistA.X + fistB.X) / 2f;
            float dip = !flat ? 0 : view == BossView.Front ? 0.4f : -0.3f, ahead = flat ? 0 : pose.Reach;
            (float X, float Y) Held((int X, int Y) fist, (float X, float Y) round)
            {
                // Drawn in: to the middle of his belly.
                float x = fist.X + (mx - fist.X) * pose.Together, y = fist.Y;
                x += (of.Waist.X - 1 - x) * bend.Tuck * 0.5f;
                y += (30 - y) * bend.Tuck * 0.6f;
                var p = Trunk(x + round.X * 0.5f, y + round.Y * 0.5f + padY);
                return (p.X + ahead, p.Y - pose.Raise + pose.Reach * dip);
            }
            var handA = Held(fistA, roundA);
            var handB = Held(fistB, roundB);
            (float X, float Y) grip = ((handA.X + handB.X) / 2, (handA.Y + handB.Y) / 2);
            stood = null;
            if (bend.Plant > 0)
            {
                // Its head on the floor ahead of him: the haft goes from there to where his hands must be.
                var way = Way(view, pose.Angle);
                float haft = HaftLength * pose.Foreshorten * Math.Max(0.3f, (float)Math.Sqrt(way.X * way.X + way.Y * way.Y));
                float n = Math.Max(0.01f, (float)Math.Sqrt(way.X * way.X + way.Y * way.Y));
                float hxAt = 32 + of.Aside + bend.PlantX * of.Ahead.X, hyAt = Math.Min(Ground + 4, Ground - 5 + bend.PlantX * of.Ahead.Y * 0.8f);
                var from = (X: hxAt - way.X / n * haft, Y: hyAt + way.Y / n * haft);
                float dx = (from.X - grip.X) * bend.Plant, dy = (from.Y - grip.Y) * bend.Plant;
                grip = (grip.X + dx, grip.Y + dy);
                // One hand over the other on it.
                handA = (handA.X + (grip.X + way.X / n * 2 - handA.X) * bend.Plant, handA.Y + (grip.Y - way.Y / n * 2 - handA.Y) * bend.Plant);
                handB = (handB.X + (grip.X - way.X / n * 3 - handB.X) * bend.Plant, handB.Y + (grip.Y + way.Y / n * 3 - handB.Y) * bend.Plant);
                stood = Out((hxAt, hyAt));
            }
            (float X, float Y) Shoulder(Box box, (float X, float Y) round) => Trunk((box.X0 + box.X1) / 2f + round.X, box.Y0 + 1 + round.Y + padY);
            var shoulderA = Shoulder(right, roundA);
            var shoulderB = Shoulder(left, roundB);
            // Let go: ahead of him is down the picture from the front, and hardly seen from behind.
            (float X, float Y) Hangs(float x, float y) => flat ? (x * 0.3f, y + x * (of.Behind ? 0.1f : 0.5f)) : (x, y);
            var (ax, ay) = Hangs(bend.AX, bend.AY);
            var (bx, by) = Hangs(bend.BX, bend.BY);
            handA = (handA.X + (shoulderA.X + ax - handA.X) * bend.LooseA, handA.Y + (shoulderA.Y + ay - handA.Y) * bend.LooseA);
            handB = (handB.X + (shoulderB.X + bx - handB.X) * bend.LooseB, handB.Y + (shoulderB.Y + by - handB.Y) * bend.LooseB);
            hands = Out(grip);

            void Arm(Part part, Box box, (float X, float Y) shoulder, (float X, float Y) hand, (float X, float Y) round, bool near, float outward)
            {
                float dim = near ? 0 : 0.2f;
                var fist = box.Fist;
                float bone = (box.Y1 - box.Y0) * 0.43f + 1.5f;
                // Never quite straight while the elbow is asked for: out to its side.
                var elbow = Bent(shoulder, hand, bone, bone, outward);
                elbow = (elbow.X + outward * bend.Elbow * (flat ? 3.5f : 2.5f), elbow.Y + bend.Elbow);
                Limb(canvas, Out(shoulder), Out(elbow), Out(hand), 4.3f, 3.7f, dim);
                int rx = (int)Math.Round(hand.X - fist.X), ry = (int)Math.Round(hand.Y - fist.Y);
                for (int y = Math.Max(box.Y0, box.Y1 - 9); y <= Math.Min(h - 1, box.Y1 + 1); y++)
                    for (int x = Math.Max(0, box.X0 - 1); x <= Math.Min(w - 1, box.X1 + 1); x++)
                        if (parts[x, y] == part && image[x, y].A > 0 && canvas.Inside(x + Margin + rx, y + Headroom + ry)) canvas[x + Margin + rx, y + Headroom + ry] = dim > 0 ? image[x, y].Mix(Shade, dim) : image[x, y];
            }

            // Elbows back from the side, out from the front.
            float outA = flat && of.Behind ? 1 : -1, outB = flat ? -outA : -1;
            // Hands on the haft stood ahead of him are beyond his back.
            bool beyond = of.Behind && bend.Plant > 0.5f, both = beyond && flat;
            if (both)
            {
                // Never up past his bowed head.
                handA.Y = Math.Max(handA.Y, shoulderA.Y + 3);
                handB.Y = Math.Max(handB.Y, shoulderB.Y + 3);
                Arm(rightPart, right, shoulderA, handA, roundA, true, outA);
            }
            if (beyond) Arm(leftPart, left, shoulderB, handB, roundB, flat, outB);
            if (of.HelmUnder) LayHelm();
            Paint(TrunkAt, 0, 0, 0, default);
            Shadow(0.4f);
            if (!beyond) Arm(leftPart, left, shoulderB, handB, roundB, flat, outB);
            Shadow(0.45f);
            if (of.PadB.Rx > 0) Paint((x, y) => PadAt(x, y, of.PadB), roundB.X, roundB.Y + padY / fold, 0, default);
            if (!of.HelmUnder) LayHelm();
            if (!both) Arm(rightPart, right, shoulderA, handA, roundA, true, outA);
            Shadow(0.45f);
            Paint((x, y) => PadAt(x, y, of.PadA), roundA.X, roundA.Y + padY / fold, 0, default);

            Close(canvas);
            return canvas;
        }

        // A turned picture's frayed edge: holes of a pixel closed, and the dark line all round him whole again.
        static void Close(PixelImage canvas)
        {
            var was = canvas.Copy();
            for (int y = 1; y < canvas.Height - 1; y++)
            {
                for (int x = 1; x < canvas.Width - 1; x++)
                {
                    bool l = was[x - 1, y].A > 0, r = was[x + 1, y].A > 0, u = was[x, y - 1].A > 0, d = was[x, y + 1].A > 0;
                    if (was[x, y].A == 0)
                    {
                        if (l && r && u && d) canvas[x, y] = Shade;
                    }
                    else if ((!l || !r || !u || !d) && PlateWork.Lum(was[x, y]) > 26)
                    {
                        // The lip toward the light keeps a little of it.
                        canvas[x, y] = Ink.Mix(was[x, y], !u && d ? 0.3f : 0.14f);
                    }
                }
            }
        }
    }
}
