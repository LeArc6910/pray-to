using System;

namespace Game.Client
{
    // One man of the mad general's ghost company (Docs/BossRemake.md 4), as his phantom phalanx has them (ForceArt.R4a):
    // the pale green of a soul, see-through and thinner toward the hem, a red crest on the helmet and a round shield. Stood up on his own
    // here, seen from the front, the side and behind, stepping with the drum, his spear carried upright on the march,
    // levelled the way the company faces and thrust as the beat lands.
    static class GhostSoldierArt
    {
        public const int Size = 72;
        // Rows under his feet; the picture stands on this row.
        public const int Floor = 24;
        const int Wide = 16, Tall = 22;

        public enum Pose : byte
        {
            StepA,
            StepB,
            Levelled,
            Thrust,
        }

        static readonly Rgba Ink = new Rgba(12, 38, 36);
        static readonly Rgba Dark = new Rgba(30, 80, 70);
        static readonly Rgba Main = new Rgba(66, 152, 118);
        static readonly Rgba Light = new Rgba(138, 222, 176);
        static readonly Rgba Pale = new Rgba(228, 254, 236);
        static readonly Rgba Red = new Rgba(196, 66, 74);
        static readonly Rgba Eye = new Rgba(255, 236, 200);

        static readonly string[] Front =
        {
            "......rr........",
            ".....rrrr.......",
            ".....krrk.......",
            "....kpllmk......",
            "...kplmmmdk.....",
            "...klkkkkdk.....",
            "...kmekkedk.....",
            "...kmkkkkdk.....",
            "....kdmmdk......",
            "..kkllmmddkkk...",
            ".klpmlmmdkllmk..",
            ".klmmlmmkllmmmk.",
            ".kmdkmmmklmrrdk.",
            ".kmdkmmdklmrrdk.",
            ".kpdkmmdkmmmmdk.",
            "..kdkmmddkmddk..",
            "...kmmmddkkkk...",
            "...kmmddmdk.....",
            "...kmdkkmdk.....",
            "...kmdk.kmk.....",
            "...kmk..kdk.....",
            "...kdk..........",
        };

        static readonly string[] Side =
        {
            "....rrrr........",
            "...rrrrrr.......",
            "..rrkkrrkk......",
            "..r.kpllmmk.....",
            "....klmmmmdk....",
            "....klmkkkkk....",
            "....kmmkkekk....",
            "....kmmkkkdk....",
            ".....kdmmdk.....",
            "....kllmmdkkk...",
            "...klmmmdklpmk..",
            "...kmmmdklmmmmk.",
            "...kmddmklmrrmk.",
            "...kpdmmkmmrrdk.",
            "....kdmmkmmmddk.",
            "....kmmmdkdddk..",
            "....kmmddmkkk...",
            "....kmmddmk.....",
            "....kmdkkmdk....",
            "...kmdk..kmk....",
            "...kmk...kdk....",
            "...kdk..........",
        };

        static readonly string[] Back =
        {
            "......rr........",
            ".....rrrr.......",
            ".....krrk.......",
            "....klrrmk......",
            "...kllrrmdk.....",
            "...klmrrmdk.....",
            "...kmmrrmdk.....",
            "...kdmmmddk.....",
            "....kkddkk......",
            "..kkllmmddkk....",
            ".kllmlmmdmmdk...",
            "kmlmmlmmdmmddk..",
            "kmmdkmmmmdkmdk..",
            "kmddkmmmddkmdk..",
            ".kddkmmmddkpdk..",
            "..kkkmmmddkkk...",
            "...kmmmmddk.....",
            "...kmmddmdk.....",
            "...kmdkkmdk.....",
            "...kmdk.kmk.....",
            "...kmk..kdk.....",
            "...kdk..........",
        };

        internal static Rgba Colour(char c) => c switch
        {
            'k' => Ink,
            'd' => Dark,
            'm' => Main,
            'l' => Light,
            'p' => Pale,
            'e' => Eye,
            _ => Red,
        };

        // sector: which of the eight ways he faces (0 along +x, counter-clockwise, as WorldView.SectorOf).
        public static PixelImage Draw(int sector, Pose pose)
        {
            sector = (sector % 8 + 8) % 8;
            var image = new PixelImage(Size, Size);
            bool left = sector >= 3 && sector <= 5, back = sector == 2, front = sector == 6;
            var rows = back ? Back : front ? Front : Side;
            // On the off step the other leg is forward and he has come up a pixel.
            bool other = pose == Pose.StepB || pose == Pose.Thrust;
            int up = pose == Pose.StepB ? 1 : 0, foot = Size - Floor, middle = Size / 2;
            bool level = pose == Pose.Levelled || pose == Pose.Thrust;
            float way = (float)(sector * Math.PI / 4);
            float dx = (float)Math.Cos(way), dy = -(float)Math.Sin(way);
            // A lunge carries the body a little into it.
            int into = pose == Pose.Thrust ? 2 : 0;
            int bx = (int)Math.Round(dx * into), by = (int)Math.Round(dy * into);
            // Behind his own back the spear goes over him, away from the viewer it goes under.
            bool under = level && sector >= 1 && sector <= 3;
            if (under) Spear(image, middle + bx, foot - 11 + by, dx, dy, pose == Pose.Thrust);
            for (int y = 0; y < Tall; y++)
                for (int x = 0; x < Wide; x++)
                {
                    // The legs alone change places.
                    int from = other && y >= 18 ? (back || front ? 13 - x : 14 - x) : x;
                    char c = from < 0 || from >= Wide ? '.' : rows[y][from];
                    if (c == '.') continue;
                    int px = middle + (left ? Wide / 2 - 2 - x : x - Wide / 2 + 1) + bx, py = foot - Tall + y - up + by;
                    // Thinner toward the hem.
                    int alpha = y <= 9 ? 240 : y <= 15 ? 222 : y <= 17 ? 190 : y == 18 ? 160 : y == 19 ? 128 : 96;
                    image[px, py] = Colour(c).WithAlpha(alpha);
                }
            if (level)
            {
                if (!under) Spear(image, middle + bx, foot - 10 + by, dx, dy, pose == Pose.Thrust);
            }
            else
            {
                // Upright in his right hand: on the viewer's left from the front, the far side from behind.
                int x = middle + (front ? -6 : back ? 5 : left ? 5 : -5), top = foot - 33 - up;
                for (int y = top; y < foot - 2 - up; y++)
                {
                    if (y < top + 5) Head(image, x, y, y - top);
                    else image[x, y] = (y % 5 == 0 ? Pale : Light).WithAlpha(y > foot - 7 ? 120 : 225);
                }
            }
            return image;
        }

        static void Head(PixelImage image, int x, int y, int along)
        {
            image[x, y] = Pale.WithAlpha(250);
            if (along >= 2 && along <= 3)
            {
                image[x - 1, y] = Light.WithAlpha(240);
                image[x + 1, y] = Main.WithAlpha(240);
            }
        }

        internal static void Spear(PixelImage image, int x, int y, float dx, float dy, bool thrust)
        {
            int from = thrust ? -5 : -9, to = thrust ? 25 : 19;
            for (int k = from; k <= to; k++)
            {
                int px = x + (int)Math.Round(dx * k), py = y + (int)Math.Round(dy * k);
                bool head = k > to - 7;
                var c = head ? Pale : k % 5 == 0 ? Pale : Light;
                // An edge of ink under it keeps the shaft apart from the floor and from him.
                if (image.Inside(px, py + 1) && image[px, py + 1].A == 0) image[px, py + 1] = Ink.WithAlpha(150);
                image[px, py] = c.WithAlpha(head ? 255 : 230);
                if (head && k < to - 2 && k > to - 6)
                {
                    int sx = (int)Math.Round(-dy), sy = (int)Math.Round(dx);
                    image[px + sx, py + sy] = Light.WithAlpha(245);
                    image[px - sx, py - sy] = Light.WithAlpha(245);
                }
            }
        }
    }

    // One of the general's ghost riders: the same green soul on a ghost horse, red crest and shield, his lance couched
    // the way the column goes. Two frames of the gallop: stretched out and gathered.
    static class GhostRiderArt
    {
        public const int Size = 72;
        public const int Floor = 24;

        static readonly string[] Side =
        {
            "............rrrr................",
            "...........rrrrrr...............",
            "..........rrkkrrkk..............",
            "..........r.kpllmmk...kk........",
            "............klmkkkk..klkk.......",
            "............kmmkkek.kllmmk......",
            "............kkmmdkk.dklmmemk....",
            "...........kllllmdkkdklmmmmmk...",
            "..........klmmmdkkmkdllmmkmmmk..",
            "..........kmmmdklpmmkllmmdkkkk..",
            "..........kmdmdklmrrkllmmdk.....",
            "...kkkkkkkkmdddkmmrrkllmmdk.....",
            "..kdlllllllkmmmkdddkllmmmdk.....",
            ".kddmmmmmmllkmmmkkkllmmmmdk.....",
            ".kdkkmmmmmmmlkmmdkmmmmmmdk......",
            "kddk.kmmmmmmmkmmdkmmmmmddk......",
            "kdk..kdmmmmmmmkkdkmmmmddk.......",
            "kd...kddmmdddddkkddmmmdk........",
        };

        static readonly string[] Stretched =
        {
            "k...kdmmdkkkkkkkkkkkdmmmdk......",
            "...kdmdk............kdkkmmdk....",
            "..kdmdk..............kdk.kdmdk..",
            ".kdmk.................kmk..kdmk.",
            ".kmk...................kmk...kmk",
            "kkk.....................kk....kk",
        };

        static readonly string[] Gathered =
        {
            "k....kdmmdkkkkkkkkkkdmmdk.......",
            "......kdmmdk......kdmmdk........",
            ".......kddmdk....kdmddk.........",
            "........kdkmk...kmkdk...........",
            ".........kkkmk.kmkkk............",
            "............kk.kk...............",
        };

        static readonly string[] Front =
        {
            ".......rr.......",
            "......rrrr......",
            ".....kprrlk.....",
            ".....klmmdk.....",
            ".....kekkek.....",
            "....kkdmmdkk....",
            "...klmkkkkmlkk..",
            "..klmklmmdklmmk.",
            "..kmdkllmdkmrrk.",
            "..kddklmmdkmrrk.",
            "...kkkllmdkkdk..",
            "...klkelmekkk...",
            "..klmkllmdkmdk..",
            "..kmmkklmkkmdk..",
            "..kmmkpmmdkmdk..",
            "..kmdkmkkdkddk..",
            "..kddkkkkkkddk..",
            "...kddmmmmddk...",
            "...kmmkkkkmdk...",
            "...kmdk..kmdk...",
            "...kmk...kdk....",
            "...kmk...kk.....",
            "...kkk..........",
        };

        static readonly string[] Back =
        {
            ".......rr.......",
            "......rrrr......",
            ".....klrrmk.....",
            ".....klrrdk.....",
            ".....kmrrdk.....",
            "....kkdddkkk....",
            "...kllmmmmddk...",
            "..klmklmmdkmdk..",
            "..kmmklmmdkmdk..",
            "..kddkmmddkddk..",
            "...kkkkkkkkkk...",
            "...klllmmmmdk...",
            "..klmmmddmmmdk..",
            "..kmmmdkkdmmdk..",
            "..kmmmdlddmmdk..",
            "..kmmddlkddmdk..",
            "...kmdkldkdmk...",
            "...kmdkldkdmk...",
            "...kmdk.kkdmk...",
            "...kmk....kdk...",
            "...kmk....kdk...",
            "...kkk....kk....",
        };

        public static PixelImage Draw(int sector, bool gathered)
        {
            sector = (sector % 8 + 8) % 8;
            var image = new PixelImage(Size, Size);
            bool left = sector >= 3 && sector <= 5, back = sector == 2, front = sector == 6, side = !back && !front;
            float way = (float)(sector * Math.PI / 4), dx = (float)Math.Cos(way), dy = -(float)Math.Sin(way);
            var rows = back ? Back : front ? Front : Side;
            var legs = gathered ? Gathered : Stretched;
            int tall = side ? Side.Length + legs.Length : rows.Length, wide = side ? 32 : 16;
            // Gathered, he is at the top of the bound.
            int foot = Size - Floor - (gathered ? 2 : 0), middle = Size / 2, hand = foot - tall + (side ? 11 : 9);
            bool under = sector >= 1 && sector <= 3;
            if (under) GhostSoldierArt.Spear(image, middle, hand, dx, dy, true);
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    // From before and behind the legs change places from one bound to the next.
                    int from = !side && gathered && y >= 17 ? wide - 1 - x : x;
                    char c = side && y >= Side.Length ? legs[y - Side.Length][from] : rows[y][from];
                    if (c == '.') continue;
                    // Climbing or coming down the screen the horse's head end goes with it.
                    int slope = side && sector % 4 != 0 ? (int)Math.Round((x - wide / 2) * 0.28f) * (sector < 4 ? -1 : 1) : 0;
                    int px = middle + (left ? wide / 2 - 1 - x : x - wide / 2), py = foot - tall + y + slope;
                    int down = tall - y;
                    int alpha = down > 9 ? 238 : down > 6 ? 205 : down > 4 ? 165 : down > 2 ? 125 : 90;
                    if (image.Inside(px, py)) image[px, py] = GhostSoldierArt.Colour(c).WithAlpha(alpha);
                }
            if (!under) GhostSoldierArt.Spear(image, middle, hand + 1, dx, dy, true);
            return image;
        }
    }
}
