using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The gate twins' look, finished (Docs/BossLook.md 2, 2026-12-31). The two are one body still, and each finishes it in
    // its own way: Frost's plate is pale and polished with its shadows gone to indigo, rime on its cape's hem and a blade
    // cut in facets; Ember's is burnt iron with its shadows gone to wine, the fire of its seams lying on the plate beside
    // them and a blade with the heat still in its middle. The arm is jointed plate and not a bar.
    static partial class GateTwinsArt
    {
        // What the finish does; None draws the picture just as it was.
        public static PlateWork.Trait Traits = PlateWork.Trait.All;

        sealed class Finish
        {
            // The view in the twin's own colours, and how lit each pixel is.
            public PixelImage Image;
            public float[,] Lit;
            // How near a seam that glows (0 to 1).
            public float[,] Warm;
        }

        static readonly Dictionary<(BossView, bool), Finish> Finished = new Dictionary<(BossView, bool), Finish>();
        static PlateWork.Trait _finishedWith;

        static readonly Rgba[] FrostPlateRamp = { new Rgba(9, 11, 30), new Rgba(24, 30, 64), new Rgba(41, 58, 104), new Rgba(70, 101, 152), new Rgba(108, 147, 190), new Rgba(156, 194, 222), new Rgba(204, 228, 241), new Rgba(242, 249, 250) };
        static readonly Rgba[] FrostCapeRamp = { new Rgba(9, 9, 32), new Rgba(16, 24, 58), new Rgba(23, 42, 88), new Rgba(39, 72, 124), new Rgba(66, 110, 160), new Rgba(108, 156, 198), new Rgba(148, 192, 220), new Rgba(188, 222, 238) };
        static readonly Rgba[] EmberPlateRamp = { new Rgba(11, 5, 12), new Rgba(21, 13, 21), new Rgba(34, 24, 31), new Rgba(48, 36, 40), new Rgba(72, 55, 55), new Rgba(102, 80, 74), new Rgba(138, 111, 97), new Rgba(178, 148, 122) };
        static readonly Rgba[] EmberCapeRamp = { new Rgba(22, 3, 14), new Rgba(44, 6, 17), new Rgba(72, 13, 17), new Rgba(108, 23, 16), new Rgba(144, 40, 20), new Rgba(182, 66, 26), new Rgba(212, 98, 36), new Rgba(238, 136, 52) };

        // Frost is drawn as Ember's mirror from the front and from behind: the light on it is mirrored beforehand, so that
        // it falls on both from the same side.
        static bool Mirrored(BossView view, bool ember) => !ember && (view == BossView.Front || view == BossView.Back);

        static Finish FinishedView(BossView view, bool ember)
        {
            if (_finishedWith != Traits)
            {
                Finished.Clear();
                _finishedWith = Traits;
            }
            if (Finished.TryGetValue((view, ember), out var known)) return known;
            var d = ViewOf(view);
            bool flip = Mirrored(view, ember);
            int From(int x) => flip ? 63 - x : x;
            PlateWork.Stuff Stuff(int x, int y)
            {
                x = From(x);
                var part = d.Parts[x, y];
                if (part == Part.None) return PlateWork.Stuff.None;
                if (part == Part.Eye) return PlateWork.Stuff.Keep;
                if (Lum(d.Image[x, y]) < 0.065f) return PlateWork.Stuff.Ink;
                return part == Part.Cape ? PlateWork.Stuff.Cloth : PlateWork.Stuff.Plate;
            }
            float Lit(int x, int y)
            {
                x = From(x);
                return Clamp01(Lum(d.Image[x, y]) * (d.Parts[x, y] == Part.Cape ? d.CapeShade * 1.05f : 1.06f));
            }
            Rgba[] Ramp(PlateWork.Stuff of) => of == PlateWork.Stuff.Cloth ? ember ? EmberCapeRamp : FrostCapeRamp : ember ? EmberPlateRamp : FrostPlateRamp;
            // The helm is small and exact: it is not smoothed and takes half the light.
            bool Fine(int x, int y) => d.Parts[From(x), y] == Part.Head;
            var study = PlateWork.Look(64, 64, Stuff, Lit, Traits, ember ? 131 : 127, ember ? 0.8f : 0.9f, Fine);
            var painted = PlateWork.Paint(study, d.Image, Ramp, ember ? new Rgba(8, 3, 6) : new Rgba(5, 7, 20), Traits);
            var finish = new Finish { Image = new PixelImage(64, 64), Lit = new float[64, 64], Warm = new float[64, 64] };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    finish.Image[x, y] = painted[From(x), y];
                    finish.Lit[x, y] = study.Lit[From(x), y];
                    for (int oy = -2; oy <= 2; oy++)
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            int sx = x + ox, sy = y + oy, far = Math.Abs(ox) + Math.Abs(oy);
                            if (far == 0 || far > 2 || sx < 0 || sy < 0 || sx > 63 || sy > 63 || !d.Seam[sx, sy]) continue;
                            finish.Warm[x, y] = Math.Max(finish.Warm[x, y], far == 1 ? 1 : 0.45f);
                        }
                }
            return Finished[(view, ember)] = finish;
        }

        // The plate and the cape at a pixel in this frame: the finished colour, and what lives on it (Ember's seams and the
        // coals of its hem, Frost's rime).
        static Rgba FinishedAt(ViewData d, Finish finish, Part part, int x, int y, int frame, bool ember, bool far, float light, float flicker, float frozen)
        {
            var c = finish.Image[x, y];
            if (part == Part.Cape)
            {
                int hem = d.Hem[x];
                if (hem < 0) return c;
                int above = hem - y;
                if (ember)
                {
                    if (frozen >= 0.5f) return c;
                    float coal = PixelNoise.Value(x, y + frame / 2, 31);
                    if (above < 3) return c.Mix(coal > 0.6f ? new Rgba(255, 214, 110) : new Rgba(255, 120, 30), (0.45f + 0.5f * coal) * (0.5f + 0.5f * light) * (above == 2 ? 0.75f : 1));
                    // Over the coals the cloth is burnt through in threads, and warm.
                    if (above < 9) return c.Mix(new Rgba(206, 66, 22), (9 - above) * 0.055f * (0.35f + 0.65f * light) * (0.5f + coal));
                    return c;
                }
                // The cold climbing the cape from its hem, along the folds.
                if (above < 7 && PixelNoise.Value(x, y / 3, 37) > 0.38f + above * 0.09f) c = c.Mix(new Rgba(196, 226, 244), 0.42f - above * 0.045f);
                return c;
            }
            if (far) c = c.Scale(0.62f);
            if (ember)
            {
                if (d.Seam[x, y]) return c.Mix(new Rgba(150, 36, 12).Mix(new Rgba(255, 156, 44), light * flicker), 0.35f + 0.6f * light);
                float warm = finish.Warm[x, y] * light * flicker;
                return warm > 0 ? c.Mix(new Rgba(196, 66, 24), 0.2f * warm) : c;
            }
            // Rime on what faces up.
            if (y > 0 && d.Parts[x, y - 1] == Part.None && PixelNoise.Value(x, y, 5) > 0.35f) c = c.Mix(new Rgba(236, 246, 252), 0.6f);
            return c;
        }

        // The arm at a pixel: so far from the shoulder (pixels) of so long, and to the side of its middle (-1 to 1). A round
        // cap at the shoulder, plates lapping down to the cop at the elbow, the bracer with a lip at the wrist.
        static Rgba ArmAt(float at, float length, float across, float ux, float uy, bool ember, bool flip, bool frozen)
        {
            float faces = 0.62f * uy * across * (flip ? -1 : 1) - 0.78f * ux * across;
            float elbow = length * 0.52f, off = Math.Abs(at - elbow);
            float v = 0.34f + 0.17f * faces;
            if (at < 2.6f) v += 0.12f - 0.03f * at;
            else if (at < 3.6f) v -= 0.16f;
            else if (off < 1.5f) v += 0.17f - 0.06f * off;
            else if (off < 2.5f) v -= 0.15f;
            else if (at > length - 2.8f) v += at > length - 1.8f ? 0.14f : -0.1f;
            else if (at < elbow && (int)(at * 0.7f) % 2 == 0) v -= 0.05f;
            if (!frozen) return PlateWork.Tone(ember ? EmberPlateRamp : FrostPlateRamp, v);
            // Under the shell: the shell's own colour, by the same light.
            return ember ? new Rgba(66, 60, 60).Mix(new Rgba(118, 112, 108), Clamp01(v * 1.7f)) : new Rgba(92, 134, 180).Mix(new Rgba(170, 208, 232), Clamp01(v * 1.7f));
        }

        // The blade at a pixel: so far along it (pixels) of so long, and to the side of its middle. The bevel turned to the
        // light pale and the other dark, with the lit core between; Frost's cut in facets, Ember's pitted by the fire.
        static Rgba EdgeAt(float at, float length, float across, float ux, float uy, Rgba core, Rgba edge, float lit, bool ember, bool flip)
        {
            if (Math.Abs(across) < 0.5f)
            {
                // Down the middle, letters cut in the steel: dark while it is cold, the brightest of it when it is lit.
                bool cut = at > 4 && at < length - 5 && (int)(at / 2) % 3 == 1;
                return cut ? core.Mix(edge, 0.5f * (1 - lit)).Mix(Bright(ember), 0.6f * lit) : core.Mix(Bright(ember), 0.25f * at / Math.Max(1, length));
            }
            float faces = 0.62f * uy * Math.Sign(across) * (flip ? -1 : 1) - 0.78f * ux * Math.Sign(across);
            var c = faces > 0 ? edge.Mix(core, 0.42f) : edge.Scale(0.86f + 0.1f * lit);
            if (!ember && (int)(at / 3 + (across > 0 ? 0.5f : 0)) % 2 == 0) c = c.Mix(core, 0.22f);
            if (ember && PixelNoise.Hash((int)at, across > 0 ? 1 : 0, 43) % 5 == 0) c = c.Mix(new Rgba(20, 10, 12), 0.3f * (1 - lit));
            return c;
        }

        // A line as Line draws it, each pixel coloured by where it lies: along it from its start, and to the side.
        static void LineBy(PixelImage image, float x0, float y0, float x1, float y1, int thick, float nx, float ny, Func<float, float, Rgba> colour)
        {
            float lx = x1 - x0, ly = y1 - y0, length = Math.Max(0.01f, (float)Math.Sqrt(lx * lx + ly * ly));
            float ux = lx / length, uy = ly / length;
            int steps = (int)Math.Ceiling(Math.Max(Math.Abs(lx), Math.Abs(ly))) * 2 + 1;
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps, x = x0 + lx * u, y = y0 + ly * u;
                for (int k = 0; k < thick; k++)
                {
                    float o = k - (thick - 1) * 0.5f;
                    int px = Round(x + nx * o), py = Round(y + ny * o);
                    if (!image.Inside(px, py)) continue;
                    float rx = px - x0, ry = py - y0;
                    image[px, py] = colour(rx * ux + ry * uy, ry * ux - rx * uy);
                }
            }
        }

        // The ring round everything drawn, in the dark of what it goes round: paler where that turns to the light.
        static void FinishedOutline(PixelImage image, Rgba dark, bool flip)
        {
            var known = image.Copy();
            bool Set(int x, int y) => known.Inside(x, y) && known[x, y].A > 0;
            int ahead = flip ? -1 : 1;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (Set(x, y)) continue;
                    // Up and to the light side of the body: what it bounds is below it or away from the light.
                    if (Set(x, y + 1)) image[x, y] = dark.Mix(known[x, y + 1].Scale(0.7f), 0.36f);
                    else if (Set(x + ahead, y)) image[x, y] = dark.Mix(known[x + ahead, y].Scale(0.7f), 0.3f);
                    else if (Set(x - ahead, y)) image[x, y] = dark.Mix(known[x - ahead, y].Scale(0.7f), 0.1f);
                    else if (Set(x, y - 1)) image[x, y] = dark;
                }
        }
    }
}
