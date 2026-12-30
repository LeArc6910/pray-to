using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The mad general's look, finished (Docs/BossLook.md 2, 2026-12-31): his skin smooth over the muscle with its shadows
    // gone to wine, the pauldrons and bracers of dark bronze worn bright at the lip, the belts of black leather, the torn
    // apron and the banner of cloth hanging in folds, the mane in strands with its shadows cold, the horns ringed; the
    // great blade with its two bevels, its fuller and the heat at its edge.
    static partial class GeneralArt
    {
        // What the finish does; None draws the picture just as it was.
        public static PlateWork.Trait Traits = PlateWork.Trait.All;

        static readonly Dictionary<BossView, (PixelImage Image, PlateWork.Study Study)> Finished = new Dictionary<BossView, (PixelImage, PlateWork.Study)>();
        static PlateWork.Trait _finishedWith;

        // From the dark to 70 of red the skin keeps to what IsSkin knows, so that the flush of the last phase takes it all.
        static readonly Rgba[] SkinRamp = { new Rgba(22, 6, 18), new Rgba(54, 14, 30), new Rgba(94, 28, 42), new Rgba(135, 48, 52), new Rgba(172, 68, 64), new Rgba(204, 94, 78), new Rgba(224, 111, 90) };
        static readonly Rgba[] BronzeRamp = { new Rgba(12, 8, 15), new Rgba(33, 24, 31), new Rgba(60, 46, 48), new Rgba(91, 73, 65), new Rgba(121, 106, 92), new Rgba(161, 146, 126), new Rgba(212, 200, 178) };
        static readonly Rgba[] LeatherRamp = { new Rgba(10, 6, 13), new Rgba(28, 19, 25), new Rgba(48, 33, 34), new Rgba(76, 53, 46), new Rgba(108, 80, 64), new Rgba(146, 114, 88) };
        static readonly Rgba[] ApronRamp = { new Rgba(18, 5, 18), new Rgba(44, 11, 28), new Rgba(76, 18, 34), new Rgba(108, 30, 40), new Rgba(138, 46, 48), new Rgba(166, 66, 58) };
        static readonly Rgba[] ManeRamp = { new Rgba(46, 38, 52), new Rgba(92, 84, 94), new Rgba(142, 134, 138), new Rgba(188, 180, 174), new Rgba(224, 216, 202), new Rgba(246, 243, 234) };
        static readonly Rgba[] HornRamp = { new Rgba(12, 8, 14), new Rgba(34, 26, 32), new Rgba(60, 48, 50), new Rgba(94, 80, 72), new Rgba(136, 122, 104), new Rgba(186, 174, 148) };
        static readonly Rgba[] BladeRamp = { new Rgba(24, 18, 28), new Rgba(58, 50, 60), new Rgba(98, 90, 96), new Rgba(146, 138, 136), new Rgba(194, 186, 178), new Rgba(234, 228, 216) };
        static readonly Rgba[] BannerRamp = { new Rgba(30, 5, 18), new Rgba(66, 10, 24), new Rgba(104, 15, 26), new Rgba(146, 25, 32), new Rgba(178, 42, 38), new Rgba(204, 70, 50) };
        static readonly Rgba CastShade = new Rgba(20, 4, 20);

        static Rgba[] RampOf(PlateWork.Stuff of) => of switch
        {
            PlateWork.Stuff.Plate => BronzeRamp,
            PlateWork.Stuff.Leather => LeatherRamp,
            PlateWork.Stuff.Cloth => ApronRamp,
            PlateWork.Stuff.Hair => ManeRamp,
            PlateWork.Stuff.Bone => HornRamp,
            _ => SkinRamp,
        };

        static (PixelImage Image, PlateWork.Study Study) FinishedView(BossView view)
        {
            if (_finishedWith != Traits)
            {
                Finished.Clear();
                _finishedWith = Traits;
            }
            if (Finished.TryGetValue(view, out var known)) return known;
            var picture = ViewOf(view);
            var parts = PartsOf(view);
            bool Red(int x, int y) => picture.Inside(x, y) && picture[x, y].A > 0 && picture[x, y].R > 2 * picture[x, y].G && picture[x, y].R > picture[x, y].B + 14;
            bool Pale(int x, int y) => picture.Inside(x, y) && picture[x, y].A > 0 && !Red(x, y) && PlateWork.Lum(picture[x, y]) > 105;
            const int Brow = 14, Chin = 25, Belt = 33, Apron = 38;
            PlateWork.Stuff Stuff(int x, int y)
            {
                var c = picture[x, y];
                if (c.A == 0) return PlateWork.Stuff.None;
                float lum = PlateWork.Lum(c);
                if (lum < 11) return PlateWork.Stuff.Ink;
                if (Red(x, y)) return y >= Apron && parts[x, y] == Part.Body && lum < 66 ? PlateWork.Stuff.Cloth : PlateWork.Stuff.Skin;
                if (lum > 105)
                {
                    // The eyes and the bared teeth: pale in the middle of the face.
                    int red = 0, pale = 0;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                            if (ox != 0 || oy != 0) (red, pale) = (red + (Red(x + ox, y + oy) ? 1 : 0), pale + (Pale(x + ox, y + oy) ? 1 : 0));
                    if (y < Chin && red >= 4 && pale <= 2) return PlateWork.Stuff.Keep;
                }
                if (y < Belt && y > 6 && lum > 62)
                {
                    // The thin ends of the mane, gray where they are only half a pixel wide.
                    int mane = 0, near = 0;
                    bool open = false;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            if (picture.Inside(x + ox, y + oy) && !Red(x + ox, y + oy) && PlateWork.Lum(picture[x + ox, y + oy]) > 165) mane++;
                            if (!picture.IsSet(x + ox, y + oy)) open = true;
                            else if (ox != 0 || oy != 0) near++;
                        }
                    // A wisp of it blown clear stays as faint as it was.
                    if (near <= 3 && mane == 0) return PlateWork.Stuff.Keep;
                    if (mane >= 3 || open && mane >= 1) return PlateWork.Stuff.Hair;
                }
                if (lum > 105)
                {
                    // The skull on his belt.
                    if (y >= Belt && parts[x, y] == Part.Body) return PlateWork.Stuff.Keep;
                    return y < Belt && lum > 135 ? PlateWork.Stuff.Hair : PlateWork.Stuff.Plate;
                }
                if (y <= Brow) return PlateWork.Stuff.Bone;
                return y >= Belt && parts[x, y] == Part.Body ? PlateWork.Stuff.Leather : PlateWork.Stuff.Plate;
            }
            float Lit(int x, int y)
            {
                var of = Stuff(x, y);
                return of <= PlateWork.Stuff.Ink ? 0 : PlateWork.Along(RampOf(of), PlateWork.Lum(picture[x, y]));
            }
            var study = PlateWork.Look(picture.Width, picture.Height, Stuff, Lit, Traits, 57, 1, (x, y) => y < Chin && y > 9);
            return Finished[view] = (PlateWork.Paint(study, picture, RampOf, Ink, Traits), study);
        }

        // The great blade at a pixel: so far along it from the hilt (0 to 1) and so far to the side of its middle. A bevel to
        // each side, the one turned to the light bright, a fuller down the middle, the lips ground pale and nicked, and
        // the heat of its fire in the steel toward the point.
        static Rgba BladeAt(float u, float o, float half, float ux, float uy, int notch)
        {
            float edge = Math.Abs(o), way = o < 0 ? -1 : 1;
            float faces = (uy * way * 0.62f - ux * way * 0.78f);
            float v = 0.5f + 0.2f * faces;
            if (u < 0.78f) v -= 0.36f * Math.Max(0, 1 - edge / 1.2f);
            if (edge > half - 0.75f) v += Hash(notch, 31) > 0.84f ? -0.2f : 0.26f;
            var c = PlateWork.Tone(BladeRamp, v);
            if (edge > half) return Ink.Mix(BladeRamp[1], 0.35f);
            return c.Mix(Flame, 0.34f * u * u * (0.5f + 0.5f * edge / Math.Max(0.5f, half)));
        }

        // The banner's cloth: so far from the pole and so far down it, hanging in folds that travel with the wave, faded
        // where it catches the light, dark toward the torn hem.
        static Rgba BannerAt(int i, int j, int ragged, float wave, bool hem, bool sigil)
        {
            float fold = (float)Math.Cos(wave + i * 0.7f) * 0.6f + (float)Math.Sin(wave + i * 1.57f + j * 0.12f) * 0.4f;
            float v = 0.55f + 0.21f * fold - 0.13f * j / Math.Max(1, ragged) - (i == 1 ? 0.14f : 0) + (Hash(i, j + 40) - 0.5f) * 0.07f;
            if (j == 2) v -= 0.16f;
            if (hem) return PlateWork.Tone(GoldRamp, v + (j == 0 ? 0.14f : -0.14f) + (i % 3 == 0 ? -0.08f : 0));
            if (sigil) return Ink.Mix(PlateWork.Tone(BannerRamp, v), 0.16f);
            return PlateWork.Tone(BannerRamp, v);
        }

        static readonly Rgba[] GoldRamp = { new Rgba(54, 30, 28), new Rgba(108, 70, 38), new Rgba(162, 116, 52), new Rgba(206, 164, 76), new Rgba(238, 210, 132) };
    }
}
