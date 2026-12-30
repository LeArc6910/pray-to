using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The cherry blossom swordsman's look, finished (Docs/BossLook.md 2, 2026-12-31): the crimson lacquer in laced rows, the
    // cords and shin guards of dull iron, the wide hat of plaited straw with its ribs run out from the crown, the skirt and
    // the legs of dark cloth; lit as one body, the hat's shadow over the shoulders and the hem's over the legs.
    static partial class SamuraiArt
    {
        // What the finish does; None draws the picture just as it was.
        public static PlateWork.Trait Traits = PlateWork.Trait.All;

        static readonly Dictionary<BossView, PixelImage> Finished = new Dictionary<BossView, PixelImage>();
        static PlateWork.Trait _finishedWith;

        static readonly Rgba[] LacquerRamp = { new Rgba(16, 4, 14), new Rgba(48, 11, 32), new Rgba(88, 22, 42), new Rgba(126, 47, 52), new Rgba(158, 66, 60), new Rgba(190, 100, 80) };
        static readonly Rgba[] IronRamp = { new Rgba(8, 6, 12), new Rgba(26, 24, 32), new Rgba(46, 45, 52), new Rgba(76, 77, 82), new Rgba(118, 120, 120), new Rgba(176, 176, 168) };
        static readonly Rgba[] StrawRamp = { new Rgba(42, 20, 24), new Rgba(84, 52, 44), new Rgba(118, 83, 53), new Rgba(150, 114, 73), new Rgba(180, 144, 92), new Rgba(212, 181, 124) };
        static readonly Rgba[] BodyRamp = { new Rgba(58, 26, 28), new Rgba(112, 82, 58), new Rgba(150, 112, 74), new Rgba(186, 146, 100), new Rgba(222, 180, 132) };
        static readonly Rgba[] HakamaRamp = { new Rgba(9, 4, 11), new Rgba(24, 13, 26), new Rgba(44, 25, 40), new Rgba(72, 42, 56), new Rgba(104, 66, 74) };
        static readonly Rgba CastShade = new Rgba(14, 4, 20);

        static Rgba[] RampOf(PlateWork.Stuff of) => of switch
        {
            PlateWork.Stuff.Lacquer => LacquerRamp,
            PlateWork.Stuff.Plate => IronRamp,
            PlateWork.Stuff.Straw => StrawRamp,
            PlateWork.Stuff.Skin => BodyRamp,
            _ => HakamaRamp,
        };

        static bool Within((int X0, int Y0, int X1, int Y1) box, int x, int y) => x >= box.X0 && x <= box.X1 && y >= box.Y0 && y <= box.Y1;

        // A pixel of the picture's own right hand, or of the dark line round it.
        static bool OfHand(Rig rig, PixelImage raw, PixelImage art, int x, int y)
        {
            if (Within(rig.Hand, x, y) && raw[x, y].R > 100 && raw[x, y].G > 80) return true;
            var c = art[x, y];
            return Traits != PlateWork.Trait.None && Within((rig.Hand.X0 - 1, rig.Hand.Y0 - 1, rig.Hand.X1 + 1, rig.Hand.Y1 + 1), x, y) && PlateWork.Lum(raw[x, y]) < 13
                && c.R > c.B + 6 && c.G * 2 > c.R;
        }

        static PixelImage FinishedView(BossView view)
        {
            if (_finishedWith != Traits)
            {
                Finished.Clear();
                _finishedWith = Traits;
            }
            if (Finished.TryGetValue(view, out var known)) return known;
            var picture = ViewOf(view);
            var rig = Rigs[view];
            // The hat's crown, which its ribs run out from.
            float crown = 0;
            int found = 0, top = 0;
            for (int y = 0; y < picture.Height && found == 0; y++)
                for (int x = 0; x < picture.Width; x++)
                    if (picture.IsSet(x, y)) (crown, found, top) = (crown + x, found + 1, y);
            crown /= Math.Max(1, found);
            bool grain = (Traits & PlateWork.Trait.Grain) != 0;
            PlateWork.Stuff Stuff(int x, int y)
            {
                var c = picture[x, y];
                if (c.A == 0) return PlateWork.Stuff.None;
                if (PlateWork.Lum(c) < 13) return PlateWork.Stuff.Ink;
                if (y <= rig.Brim && (y < rig.Brim || c.R > c.B + 30)) return PlateWork.Stuff.Straw;
                if (c.R > c.B + 30 && c.G > 78) return PlateWork.Stuff.Skin;
                if (Math.Abs(c.R - c.B) < 8 || Within(rig.Tail, x, y) || Within(rig.Hilt, x, y)) return PlateWork.Stuff.Plate;
                return y > rig.Waist + 1 ? PlateWork.Stuff.Cloth : PlateWork.Stuff.Lacquer;
            }
            float Lit(int x, int y)
            {
                var of = Stuff(x, y);
                if (of == PlateWork.Stuff.Ink) return 0;
                float v = PlateWork.Along(RampOf(of), PlateWork.Lum(picture[x, y]));
                if (of != PlateWork.Stuff.Straw || !grain) return of == PlateWork.Stuff.Plate ? v + 0.04f : of == PlateWork.Stuff.Cloth ? v * 0.85f : v;
                // Plaited straw: ribs out from the crown, rings round it, lit from the upper left.
                float dx = x - crown, dy = (y - top + 2) * 1.5f;
                float ring = (float)Math.Sqrt(dx * dx + dy * dy), way = (float)Math.Atan2(dx, dy);
                float rib = (float)Math.Sin(way * 13 + 0.6f), plait = (float)Math.Sin(ring * 1.9f);
                return 0.6f + (v - 0.6f) * 0.3f + 0.09f * rib + 0.045f * plait - 0.012f * dx;
            }
            var study = PlateWork.Look(picture.Width, picture.Height, Stuff, Lit, Traits, 41);
            // The face stays in the dark under the brim.
            for (int y = rig.Brim; y <= rig.Brim + 2; y++)
                for (int x = 0; x < picture.Width; x++)
                    if (study.Of[x, y] == PlateWork.Stuff.Skin) study.Lit[x, y] *= PlateWork.Lum(picture[x, y]) < 13 ? 0.15f : y == rig.Brim ? 0.35f : 0.7f;
            return Finished[view] = PlateWork.Paint(study, picture, RampOf, Ink, Traits);
        }

        // The sleeve of the sword arm: rows of laced plates across it, each with its bead of light and the dark below it.
        static Rgba SleeveAt(int i, int k) => PlateWork.Tone(LacquerRamp, (k == 0 ? 0.7f : k == 1 ? 0.54f : 0.34f) - (i % 3 == 2 ? 0.2f : 0) + (i % 3 == 0 && k < 2 ? 0.06f : 0));

        // The forearm: splints of iron on the red cloth of the sleeve, which shows along the upper side.
        static Rgba BracerAt(int i, int k) => k == 0 ? PlateWork.Tone(LacquerRamp, i % 3 == 2 ? 0.44f : 0.6f) : PlateWork.Tone(IronRamp, i % 3 == 2 ? 0.2f : 0.34f);
    }
}
