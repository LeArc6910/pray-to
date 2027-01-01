using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The black knight's look, finished (Docs/BossLook.md 2, 2026-12-31): black iron with its shadows gone to a cold
    // violet and its worn lips pale, the grooves between the plates in shade and not in ink, the torn blue cloth in folds,
    // the arms he swings round and jointed at a cop, and the hammer's head a forged block with its cheeks, its collars
    // and its two ground faces.
    static partial class KnightArt
    {
        // What the finish does; None draws the picture just as it was.
        public static PlateWork.Trait Traits = PlateWork.Trait.All;

        static readonly Dictionary<(BossView, bool), (PixelImage Image, PlateWork.Study Study)> Finished = new Dictionary<(BossView, bool), (PixelImage, PlateWork.Study)>();
        static PlateWork.Trait _finishedWith;

        static readonly Rgba[] IronRamp = { new Rgba(8, 7, 15), new Rgba(24, 21, 31), new Rgba(44, 44, 53), new Rgba(70, 75, 82), new Rgba(102, 111, 114), new Rgba(147, 155, 156), new Rgba(199, 200, 198), new Rgba(234, 232, 224) };
        // The torn cloth: every one of these is blood red in the last phase (IsTabard).
        static readonly Rgba[] TabardRamp = { new Rgba(11, 18, 44), new Rgba(17, 32, 60), new Rgba(25, 48, 79), new Rgba(41, 69, 101), new Rgba(60, 92, 126), new Rgba(82, 113, 146) };
        static readonly Rgba[] GreyHairRamp = { new Rgba(38, 34, 46), new Rgba(70, 65, 76), new Rgba(108, 103, 111), new Rgba(148, 143, 145), new Rgba(184, 180, 176), new Rgba(214, 210, 202) };
        static readonly Rgba[] FaceRamp = { new Rgba(48, 28, 40), new Rgba(82, 50, 56), new Rgba(114, 76, 72), new Rgba(158, 112, 95), new Rgba(198, 152, 124), new Rgba(220, 180, 148) };
        static readonly Rgba[] SteelRamp = { new Rgba(22, 21, 32), new Rgba(48, 51, 61), new Rgba(80, 87, 95), new Rgba(114, 122, 127), new Rgba(152, 160, 162), new Rgba(190, 196, 195), new Rgba(228, 230, 228) };
        static readonly Rgba[] WoodRamp = { new Rgba(34, 22, 26), new Rgba(58, 40, 36), new Rgba(84, 62, 48), new Rgba(112, 86, 64), new Rgba(142, 114, 84) };
        static readonly Rgba CastShade = new Rgba(6, 5, 16);

        static Rgba[] RampOf(PlateWork.Stuff of) => of switch
        {
            PlateWork.Stuff.Cloth => TabardRamp,
            PlateWork.Stuff.Hair => GreyHairRamp,
            PlateWork.Stuff.Skin => FaceRamp,
            _ => IronRamp,
        };

        static (PixelImage Image, PlateWork.Study Study) FinishedView(BossView view, bool bare)
        {
            if (_finishedWith != Traits)
            {
                Finished.Clear();
                Trunks.Clear();
                _finishedWith = Traits;
            }
            if (Finished.TryGetValue((view, bare), out var known)) return known;
            var picture = ViewOf(view, bare);
            var (left, top, rows) = BareHeadOf(view);
            // The mark the bare head has at a pixel, '.' where it leaves the picture.
            char Mark(int x, int y) => bare && y >= top && y < top + rows.Length && x >= left && x < left + rows[y - top].Length ? rows[y - top][x - left] : '.';
            PlateWork.Stuff Stuff(int x, int y)
            {
                var c = picture[x, y];
                if (c.A == 0) return PlateWork.Stuff.None;
                switch (Mark(x, y))
                {
                    case 'H':
                    case 'h':
                    case 'd':
                    case 'B':
                    case 'b':
                        return PlateWork.Stuff.Hair;
                    case 'S':
                    case 's':
                    case 'f':
                        return PlateWork.Stuff.Skin;
                    case 'e':
                        return PlateWork.Stuff.Keep;
                }
                if (PlateWork.Lum(c) < 11) return Slit(x, y) ? PlateWork.Stuff.Keep : PlateWork.Stuff.Ink;
                return c.B > c.R + 20 ? PlateWork.Stuff.Cloth : PlateWork.Stuff.Plate;
            }
            // The slit he looks out of: it stays as black as it is, the darkest thing on him.
            bool Slit(int x, int y) => !bare && (view == BossView.Front && x >= 32 && x <= 38 && y >= 11 && y <= 16 || view == BossView.FrontSide && x >= 34 && x <= 42 && y >= 10 && y <= 14);
            float Lit(int x, int y)
            {
                var of = Stuff(x, y);
                return of <= PlateWork.Stuff.Ink ? 0 : PlateWork.Along(RampOf(of), PlateWork.Lum(picture[x, y]));
            }
            var study = PlateWork.Look(picture.Width, picture.Height, Stuff, Lit, Traits, 83, 1, (x, y) => Mark(x, y) != '.');
            return Finished[(view, bare)] = (PlateWork.Paint(study, picture, RampOf, Ink, Traits), study);
        }

        static readonly Dictionary<BossView, Part[,]> FinishedParts = new Dictionary<BossView, Part[,]>();

        // The parts, with the black line round an arm or a leg that lay just outside its box going with it (it stayed
        // hanging in the air by his knee as the arm moved off).
        static Part[,] FinishedPartsOf(BossView view)
        {
            if (FinishedParts.TryGetValue(view, out var known)) return known;
            var picture = ViewOf(view);
            var parts = (Part[,])PartsOf(view).Clone();
            var plain = PartsOf(view);
            for (int y = 0; y < picture.Height; y++)
                for (int x = 0; x < picture.Width; x++)
                {
                    if (!picture.IsSet(x, y) || plain[x, y] != Part.Body || PlateWork.Lum(picture[x, y]) >= 11) continue;
                    var limb = Part.Body;
                    bool only = true;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            if (!picture.IsSet(x + ox, y + oy) || PlateWork.Lum(picture[x + ox, y + oy]) < 11) continue;
                            var part = plain[x + ox, y + oy];
                            if (part == Part.Body || limb != Part.Body && limb != part) only = false;
                            limb = part;
                        }
                    if (only) parts[x, y] = limb;
                }
            return FinishedParts[view] = parts;
        }

        // ---- His trunk under the arms. ----
        // The pictures from the side have an arm painted across his belly and nothing behind it, so an arm that moved off
        // left him a waist as thin as that arm (2027-01-02). What is behind is painted here: where his back and his front
        // are at some rows, and the rows it is painted on.
        static readonly (float Y, float Back, float Front)[] SideTrunk = { (12, 24, 41), (18, 23, 42), (26, 21, 43), (30, 23, 42.4f), (35, 25, 40), (38, 25, 40.4f), (41, 24.6f, 42), (44, 24, 43) };
        static readonly (float Y, float Back, float Front)[] FrontSideTrunk = { (16, 24, 44), (21, 22, 46), (27, 21, 46), (31, 22.5f, 44.5f), (36, 24, 42), (40, 23.6f, 42.4f), (45, 23, 44) };

        static readonly Dictionary<(BossView, bool), PixelImage> Trunks = new Dictionary<(BossView, bool), PixelImage>();

        // The trunk of a view that needs one, clear where the picture's own pixel is to stay; null for the others.
        // A black pixel of the picture inside it that is no longer his edge is painted over too.
        static PixelImage TrunkOf(BossView view, bool bare)
        {
            if (Traits == PlateWork.Trait.None || view != BossView.Side && view != BossView.FrontSide) return null;
            if (Trunks.TryGetValue((view, bare), out var known)) return known;
            bool side = view == BossView.Side;
            var rows = side ? SideTrunk : FrontSideTrunk;
            var image = FinishedView(view, bare).Image;
            var parts = FinishedPartsOf(view);
            var (helmLeft, helmTop, helm) = BareHeadOf(view);
            bool Helm(int x, int y) => y >= helmTop && y < helmTop + helm.Length && x >= helmLeft && x < helmLeft + helm[y - helmTop].Length && helm[y - helmTop][x - helmLeft] != '.';
            var pad = FrameOf(view).PadA;
            bool Pad(int x, int y)
            {
                float ox = (x - pad.X) / pad.Rx, oy = (y - pad.Y) / pad.Ry;
                return ox * ox + oy * oy <= 1;
            }
            // The cloth that hangs from his belt before him, which the arm's box takes in.
            bool Hung(int x, int y) => side && y >= 37 && x >= 37 && image[x, y].A > 0;
            // The arm painted over his belly, which the picture counts as his body.
            bool Painted(int x, int y) => side && y >= 28 && !Pad(x, y);
            var trunk = new PixelImage(image.Width, image.Height);
            int first = (int)rows[0].Y, last = (int)rows[rows.Length - 1].Y;
            (float Back, float Front) Wide(float y)
            {
                int i = 0;
                while (i < rows.Length - 2 && y > rows[i + 1].Y) i++;
                float u = Math.Max(0, Math.Min(1, (y - rows[i].Y) / (rows[i + 1].Y - rows[i].Y)));
                return (rows[i].Back + (rows[i + 1].Back - rows[i].Back) * u, rows[i].Front + (rows[i + 1].Front - rows[i].Front) * u);
            }
            for (int y = first; y <= last; y++)
            {
                var (back, front) = Wide(y);
                for (int x = (int)Math.Round(back); x <= (int)Math.Round(front); x++)
                {
                    if (Helm(x, y) || Hung(x, y)) continue;
                    if (image[x, y].A > 0 && parts[x, y] == Part.Body && !Painted(x, y)) continue;
                    trunk[x, y] = x == (int)Math.Round(back) || x == (int)Math.Round(front) ? Ink.Mix(IronRamp[2], 0.25f) : BellyAt(x, y, (x - back) / (front - back), side);
                }
            }
            for (int y = first; y <= last; y++)
                for (int x = 0; x < image.Width; x++)
                    if (Hung(x, y)) trunk[x, y] = image[x, y];
            return Trunks[(view, bare)] = trunk;
        }

        // His trunk at a pixel: so far from his back to his front (0 to 1). A breastplate rounded to the light, three
        // plates lapping down over the belly under it, the belt over the lowest.
        static Rgba BellyAt(int x, int y, float u, bool side)
        {
            float middle = side ? 0.58f : 0.5f, off = (u - middle) / Math.Max(middle, 1 - middle);
            float v = 0.5f - 0.3f * off * off;
            // A plate's lip sags at the middle of him.
            float down = y - 2.2f * (1 - off * off);
            const float breast = 29, lap = 4;
            if (down < breast)
            {
                // Under the plate of his shoulder, and turning in to its lower lip.
                v -= 0.02f + 0.016f * Math.Max(0, down - 23);
                if (down > breast - 1.1f) v += 0.2f;
            }
            else
            {
                float into = (down - breast) % lap;
                v -= 0.05f;
                if (into < 1) v -= 0.15f;
                else if (into < 2 && Math.Abs(off) < 0.7f) v += 0.07f;
                else if (into >= 3) v -= 0.05f;
            }
            return PlateWork.Tone(IronRamp, Math.Max(0.1f, v));
        }

        // An arm he has moved, at a pixel: so far along it (0 the shoulder, 1 the wrist) and to the side of its middle (-1
        // to 1). Two tubes of plate that turn from the light, a cop over the elbow between them with a lip each side, a
        // plate lapping over the wrist.
        static Rgba ArmAt(float along, float length, float across, float ux, float uy)
        {
            float faces = 0.62f * uy * across - 0.78f * ux * across;
            float d = along * length, elbow = length * 0.47f, off = Math.Abs(d - elbow);
            float v = 0.4f + 0.2f * faces - 0.12f * across * across;
            // The ridge of light down the side turned to it.
            if (faces > 0.25f && faces < 0.62f) v += 0.13f;
            if (off < 2.6f) v += 0.16f - 0.045f * off * off;
            else if (off < 3.7f) v -= 0.24f;
            else
            {
                float lap = (d < elbow ? elbow - d : d - elbow) - 3.7f;
                int plate = (int)(lap / 4.2f);
                float into = lap - plate * 4.2f;
                if (into > 3.2f) v -= 0.17f;
                else if (into < 1) v += 0.07f;
            }
            return PlateWork.Tone(IronRamp, v);
        }

        // The hammer's head at a pixel: u along the haft from the head's middle, v across it, and where that lies on the
        // screen. A forged block: its cheeks in the middle with the haft's wedge in them, a collar to each side, then the
        // two faces it strikes with, ground bright and nicked (or glowing). The lips toward the light are pale.
        static Rgba HeadAt(float u, float v, float rx, float ry, float ux, float uy, float halfAlong, float halfAcross, bool hot)
        {
            float au = Math.Abs(u), av = Math.Abs(v);
            float vx = -uy, vy = ux;
            int iu = (int)Math.Round(u), iv = (int)Math.Round(v);
            float lit = 0.54f - 0.066f * ry - 0.02f * rx;
            float Faces(float nx, float ny) => -(0.5f * nx + 0.86f * ny);
            // Which side of the block's long way the pixel is on: its lip.
            float along = Faces(ux * Math.Sign(u), uy * Math.Sign(u)), across = Faces(vx * Math.Sign(v), vy * Math.Sign(v));
            if (av > halfAcross - 1.2f)
            {
                bool nick = PixelNoise.Value(iu, iv > 0 ? 1 : 0, 61) > 0.84f;
                if (hot) return nick ? Ember.Scale(0.72f) : au < halfAlong - 1.6f ? Ember.Mix(new Rgba(255, 206, 122), 0.45f) : Ember;
                return PlateWork.Tone(SteelRamp, (nick ? 0.66f : 0.97f) + 0.04f * across);
            }
            if (av > halfAcross - 2.4f) lit += 0.1f * across + 0.04f;
            else if (av > halfAcross - 3.5f) lit -= 0.24f;
            else if (av < 2.6f)
            {
                lit += 0.05f;
                // The end of the haft wedged in it.
                if (av < 1.1f && au < halfAlong - 1) lit = 0.17f + (u < 0 ? 0.1f : 0);
            }
            else lit += PixelNoise.Value(iu, iv, 67) > 0.86f ? -0.13f : 0;
            if (au > halfAlong - 1.1f) lit += 0.17f * along;
            var c = PlateWork.Tone(SteelRamp, lit);
            return hot ? c.Mix(Ember, av > halfAcross - 2.4f ? 0.34f : av > halfAcross - 3.5f ? 0.16f : 0) : c;
        }

        // The haft at a step along it: ash with its grain, the side from the light darker, iron bands with a pale lip.
        static Rgba HaftAt(int i, bool far)
        {
            bool band = i % 9 == 0;
            if (band) return PlateWork.Tone(SteelRamp, far ? 0.26f : 0.62f);
            float v = (far ? 0.3f : 0.68f) + (PixelNoise.Value(i / 2, far ? 1 : 0, 71) - 0.5f) * 0.24f;
            if ((i + 90) % 9 == 1) v -= 0.2f;
            return PlateWork.Tone(WoodRamp, v);
        }
    }
}
