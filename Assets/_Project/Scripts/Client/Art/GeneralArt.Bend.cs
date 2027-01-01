using System;

namespace Game.Client
{
    // The mad general's own picture bent where a body bends (Docs/BossMotion.md): at the waist with his feet where they are, his
    // head on its neck, his shoulders folded in, his mane left behind by it all. Only what he does between his blows asks for
    // it: a pose with none of this in it is drawn as it always was.
    static partial class GeneralArt
    {
        partial struct Pose
        {
            // (Its values are with the others in GeneralArt.cs: a struct's fields are all in one place.)
            public bool Bent => Bend != 0 || Fold != 0 || Nod != 0 || Cock != 0 || Look != 0 || Hair != 0 || HairUp != 0 || Mane != 0 || Hem != 0;

            public Pose Bends(float bend, float fold = 0, float sink = 0)
            {
                var p = this;
                (p.Bend, p.Fold, p.Sink) = (bend, fold, sink);
                return p;
            }

            public Pose Heads(float nod, float cock = 0, float look = 0)
            {
                var p = this;
                (p.Nod, p.Cock, p.Look) = (nod, cock, look);
                return p;
            }

            public Pose Hairs(float ahead, float up, float mane = 0)
            {
                var p = this;
                (p.Hair, p.HairUp, p.Mane) = (ahead, up, mane);
                return p;
            }

            public Pose Legs(float kneeA, float heelA, float kneeB, float heelB)
            {
                var p = this;
                (p.KneeA, p.HeelA, p.KneeB, p.HeelB) = (kneeA, heelA, kneeB, heelB);
                return p;
            }

            // The sword, its point out from his side, and how far behind his turning body it is.
            public Pose Blade(float angle, float outward, float yaw = 0)
            {
                var p = this;
                (p.Sword, p.Out, p.Yaw) = (angle, outward, yaw);
                return p;
            }

            public Pose Steps(float stepA, float stepB, float liftA = 0, float liftB = 0)
            {
                var p = this;
                (p.StepA, p.StepB, p.LiftA, p.LiftB) = (stepA, stepB, liftA, liftB);
                return p;
            }
        }

        static void LerpBent(ref Pose p, Pose a, Pose b, float u)
        {
            float L(float x, float y) => x + (y - x) * u;
            (p.Bend, p.Fold, p.Sink, p.Hem) = (L(a.Bend, b.Bend), L(a.Fold, b.Fold), L(a.Sink, b.Sink), L(a.Hem, b.Hem));
            (p.Nod, p.Cock, p.Look) = (L(a.Nod, b.Nod), L(a.Cock, b.Cock), L(a.Look, b.Look));
            (p.Hair, p.HairUp, p.Mane, p.Yaw, p.Out) = (L(a.Hair, b.Hair), L(a.HairUp, b.HairUp), L(a.Mane, b.Mane), L(a.Yaw, b.Yaw), L(a.Out, b.Out));
            (p.KneeA, p.HeelA, p.KneeB, p.HeelB) = (L(a.KneeA, b.KneeA), L(a.HeelA, b.HeelA), L(a.KneeB, b.KneeB), L(a.HeelB, b.HeelB));
            p.Dropped = u < 0.5f ? a.Dropped : b.Dropped;
        }

        // How far round each view is from facing the viewer (in views), drawn facing right.
        static int RoundOf(BossView view) => view switch
        {
            BossView.Front => 0,
            BossView.FrontSide => 1,
            BossView.Side => 2,
            BossView.BackSide => 3,
            _ => 4,
        };

        // The view so many round from facing the viewer, and whether it is that one's mirror image.
        static (BossView View, bool Mirrored) ViewAt(int round)
        {
            round = ((round % 8) + 8) % 8;
            bool mirrored = round > 4;
            return ((mirrored ? 8 - round : round) switch
            {
                0 => BossView.Front,
                1 => BossView.FrontSide,
                2 => BossView.Side,
                3 => BossView.BackSide,
                _ => BossView.Back,
            }, mirrored);
        }

        // Where the head sits on the neck in each view.
        static (float X, float Y) NeckOf(BossView view) => view switch
        {
            BossView.Side => (33, 24),
            BossView.FrontSide => (34, 24),
            BossView.Front => (33, 25),
            BossView.BackSide => (32, 22),
            _ => (33, 22),
        };

        // His head in each view: the horns, the face and the hair on it, without the tail of the mane.
        static bool IsHead(BossView view, int x, int y) => view switch
        {
            BossView.Side => y <= 22 ? x >= 24 : y <= 25 && x >= 34,
            BossView.FrontSide => y <= 19 ? x >= 26 : y <= 25 && x >= 31,
            BossView.Front => y <= 17 || y <= 25 && x >= 26 && x <= 39,
            _ => y <= 16,
        };

        // The tail of it: blown behind him from the side, down his back from behind. From the front it is hidden.
        static bool IsMane(BossView view, int x, int y) => view switch
        {
            BossView.Side => x < 24 && y <= 30,
            BossView.FrontSide => y <= 19 ? x < 26 : y <= 28 && x < 24,
            BossView.BackSide => y > 16 && y <= 27 && x >= 25 && x <= 36,
            BossView.Back => y > 16 && y <= 26 && x >= 28 && x <= 39,
            _ => false,
        };

        static float Ease(float v) => v <= 0 ? 0 : v >= 1 ? 1 : v * v * (3 - 2 * v);

        // How far a point of his trunk (in the picture) goes: with the chest over the belt, in with the shoulders, out with the
        // hem of his apron over a long step.
        static (float X, float Y) Moves(BossView view, Pose p, float x, float y)
        {
            float b = p.Bend * Ease((39 - y) / 19), dx = 0, dy = 0;
            switch (view)
            {
                case BossView.Side: (dx, dy) = (b, Math.Abs(b) * 0.12f); break;
                case BossView.FrontSide: (dx, dy) = (0.8f * b, b * 0.25f); break;
                case BossView.BackSide: (dx, dy) = (0.8f * b, Math.Abs(b) * 0.15f); break;
                case BossView.Front: dy = b * 0.45f; break;
                default: dy = b > 0 ? 0.25f * b : -0.4f * b; break;
            }
            if (p.Fold != 0)
            {
                float w = Math.Max(0, Math.Min(1, (y - 15) / 4)) * Math.Max(0, Math.Min(1, (36 - y) / 7));
                float side = view == BossView.Side ? 1 : Math.Max(-1, Math.Min(1, ((view == BossView.FrontSide ? 34 : 31.5f) - x) / 9));
                dx += p.Fold * side * w * 0.8f;
                dy += p.Fold * 0.7f * Math.Abs(side) * w;
            }
            if (p.Hem != 0 && y > 40 && view != BossView.Front && view != BossView.Back)
            {
                float down = Math.Min(1, (y - 40) / 10), scale = (view == BossView.Side ? 1 : 0.7f) * p.Hem, middle = 32;
                dx += (x > middle ? Math.Max(p.StepA, p.StepB) : Math.Min(p.StepA, p.StepB)) * scale * down * Math.Min(1, Math.Abs(x - middle) / 6);
            }
            return (dx, dy);
        }

        static (int X, int Y) ShoulderShift(BossView view, Pose p, Box box)
        {
            if (!p.Bent || box.Empty) return (0, 0);
            var (x, y) = Moves(view, p, (box.X0 + box.X1) / 2f, Math.Min(28, box.Y0));
            return (R(x), R(y));
        }

        // The trunk, the mane and the head, each carried where the pose takes it. "trunk" is the picture with his arms and legs
        // out of it, where it lies on the canvas.
        static void LayBent(PixelImage canvas, PixelImage trunk, BossView view, Pose p)
        {
            bool plated = Traits != PlateWork.Trait.None;
            PixelImage Picture(BossView v) => plated ? FinishedView(v).Image : ViewOf(v);
            void Put(int x, int y, Rgba c)
            {
                if (c.A > 0 && canvas.Inside(x + Margin, y + Headroom)) canvas[x + Margin, y + Headroom] = c;
            }
            Sweep(trunk);
            bool back = view == BossView.Back || view == BossView.BackSide, side = view == BossView.Side || view == BossView.FrontSide;
            var neck = NeckOf(view);
            var moved = Moves(view, p, neck.X, neck.Y);
            int from = -4, to = 68;

            // The tail of the mane, out on the side it was on so many views ago, as long as it is seen from there.
            float round = (RoundOf(view) + p.Mane) * (float)Math.PI / 4, lies = (float)Math.Sin(round);
            void Tail()
            {
                var of = view == BossView.FrontSide ? BossView.FrontSide : BossView.Side;
                var picture = Picture(of);
                float whole = of == BossView.Side ? 1 : 0.85f, seen = Math.Min(1.15f, Math.Abs(lies) / whole);
                if (p.Mane != 0 && !side) seen = Math.Min(1.1f, 1.45f * Math.Abs(lies));
                if (seen < 0.3f) return;
                bool left = lies > 0;
                float root = of == BossView.Side ? 24 : 25, at = side && left ? root : left ? neck.X - 5 : neck.X + 5;
                for (int y = 4; y < 40; y++)
                    for (int x = from; x < to; x++)
                    {
                        float u = (left ? at + moved.X - x : x - at - moved.X) / seen;
                        float far = Math.Max(0, Math.Min(1.2f, u / 10));
                        u += (left ? 1 : -1) * p.Hair * far;
                        int px = R(root - u), py = R(y - moved.Y + p.HairUp * far);
                        if (picture.Inside(px, py) && IsMane(of, px, py)) Put(x, y, picture[px, py]);
                    }
            }
            if (!side && !back && p.Mane != 0) Tail();

            // The trunk; under the head, where the neck is, what it throws its shadow on.
            for (int y = from; y < to; y++)
                for (int x = from; x < to; x++)
                {
                    var d = Moves(view, p, x, y);
                    d = Moves(view, p, x - d.X, y - d.Y);
                    int px = R(x - d.X), py = R(y - d.Y);
                    if (px < 0 || py < 0 || px >= trunk.Width - 2 * Margin || py >= trunk.Height - Headroom) continue;
                    var c = trunk[px + Margin, py + Headroom];
                    if (c.A == 0) continue;
                    bool head = IsHead(view, px, py), mane = IsMane(view, px, py);
                    if (head && (py < neck.Y - 5 || Math.Abs(px - neck.X) > 4)) continue;
                    if (mane && !back) continue;
                    if (head || mane) c = c.Scale(0.45f);
                    Put(x, y, c);
                }

            if (side) Tail();
            float deg = (float)Math.PI / 180;
            // Ahead is round to the right from the side; from the front the head only goes down, and cocks to a side.
            float turn = deg * (view == BossView.Side ? p.Nod + 0.5f * p.Cock : view == BossView.FrontSide ? 0.7f * p.Nod + 0.7f * p.Cock : view == BossView.BackSide ? 0.5f * p.Nod + 0.7f * p.Cock : p.Cock);
            // The chin up, the face comes round over the neck and not off it: the head goes back, and hardly up.
            float down = p.Nod * (view == BossView.Side ? 0.06f : p.Nod < 0 ? 0.02f : view == BossView.FrontSide ? 0.09f : 0.13f), ahead = view == BossView.Side ? 0.06f * p.Cock : 0;
            float bowed = view == BossView.Front || view == BossView.FrontSide ? (p.Nod < 0 ? 0.05f : 0.11f) * p.Nod : 0;
            (float X, float Y) on = (neck.X + moved.X + ahead, neck.Y + moved.Y + down);
            float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);

            if (back)
            {
                // Down his back: it hangs from the head, and swings out at its end.
                var picture = Picture(view);
                float swings = p.Hair * 0.7f + (p.Mane == 0 ? 0 : Math.Max(-5, Math.Min(5, -9 * (lies - (float)Math.Sin(RoundOf(view) * Math.PI / 4)))));
                float root = 17;
                for (int y = 10; y < 44; y++)
                    for (int x = from; x < to; x++)
                    {
                        float v = y - moved.Y - down, far = Math.Max(0, Math.Min(1, (v - root + 4) / 12));
                        int px = R(x - moved.X - swings * far - sin * (neck.Y - root)), py = R(v + 0.6f * p.HairUp * far);
                        if (picture.Inside(px, py) && IsMane(view, px, py)) Put(x, y, picture[px, py]);
                    }
            }

            // The head: this view's, or the next one's, the body still to follow.
            var (seenFrom, mirrored) = Math.Abs(p.Look) > 0.5f ? ViewAt(RoundOf(view) + (p.Look > 0 ? 1 : -1)) : (view, false);
            var faces = Picture(seenFrom);
            var its = NeckOf(seenFrom);
            for (int y = from - 10; y < 40; y++)
                for (int x = from; x < to; x++)
                {
                    float dx = x - on.X, dy = y - on.Y;
                    float hx = dx * cos + dy * sin, hy = -dx * sin + dy * cos;
                    // Bowed toward the viewer the crown takes the room of the face, and thrown back the face that of the crown.
                    if (bowed != 0) hy = hy > -11 + bowed ? hy * 11 / (11 - bowed) : hy < -20 ? hy : -20 + (hy + 20) * 9 / (9 + bowed);
                    int px = R(its.X + (mirrored ? -hx : hx)), py = R(its.Y + hy);
                    if (faces.Inside(px, py) && IsHead(seenFrom, px, py)) Put(x, y, faces[px, py]);
                }
        }

        // The specks an arm's outline leaves in the air where it was taken out of the picture.
        static void Sweep(PixelImage trunk)
        {
            const int Speck = 14;
            var seen = new bool[trunk.Width, trunk.Height];
            var found = new System.Collections.Generic.List<(int X, int Y)>();
            for (int y = 0; y < trunk.Height; y++)
                for (int x = 0; x < trunk.Width; x++)
                {
                    if (seen[x, y] || trunk[x, y].A == 0) continue;
                    found.Clear();
                    found.Add((x, y));
                    seen[x, y] = true;
                    for (int i = 0; i < found.Count; i++)
                        for (int k = 0; k < 9; k++)
                        {
                            int nx = found[i].X + k % 3 - 1, ny = found[i].Y + k / 3 - 1;
                            if (!trunk.Inside(nx, ny) || seen[nx, ny] || trunk[nx, ny].A == 0) continue;
                            seen[nx, ny] = true;
                            found.Add((nx, ny));
                        }
                    if (found.Count > Speck) continue;
                    foreach (var at in found) trunk[at.X, at.Y] = default;
                }
        }

        // The sword falling over on the floor where his hand left it, and lying there under him.
        static void DrawDropped(PixelImage image, int frame, bool mad, float falls)
        {
            float y = image.Height - Floor - 2, x = image.Width / 2f + 17, a = (1 - falls * falls) * 0.7f;
            (float X, float Y) hilt = (x, y - 27 * (float)Math.Sin(a));
            var under = new PixelImage(image.Width, image.Height);
            DrawSword(under, hilt, (hilt.X + BladeLength * (float)Math.Cos(a), hilt.Y + BladeLength * (float)Math.Sin(a)), frame, mad);
            for (int py = 0; py < image.Height; py++)
                for (int px = 0; px < image.Width; px++)
                    if (image[px, py].A == 0) image[px, py] = under[px, py];
        }
    }
}
