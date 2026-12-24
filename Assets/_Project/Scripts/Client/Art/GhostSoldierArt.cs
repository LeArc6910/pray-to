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
            // The archer, his string drawn and let go; the man who carries the squad's colours, and the one with the torch
            // (two frames of the cloth and of the flame).
            Drawn,
            Loosed,
            ColoursA,
            ColoursB,
            TorchA,
            TorchB,
        }

        static readonly Rgba Ink = new Rgba(12, 38, 36);
        static readonly Rgba Dark = new Rgba(30, 80, 70);
        static readonly Rgba Main = new Rgba(66, 152, 118);
        static readonly Rgba Light = new Rgba(138, 222, 176);
        static readonly Rgba Pale = new Rgba(228, 254, 236);
        static readonly Rgba Red = new Rgba(196, 66, 74);
        static readonly Rgba Eye = new Rgba(255, 236, 200);
        static readonly Rgba RedDark = new Rgba(126, 30, 44);
        static readonly Rgba Gold = new Rgba(232, 188, 92);
        static readonly Rgba Wood = new Rgba(104, 62, 44);
        static readonly Rgba Flame = new Rgba(120, 226, 255);
        static readonly Rgba FlameDark = new Rgba(48, 128, 214);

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
            bool second = pose == Pose.StepB || pose == Pose.ColoursB || pose == Pose.TorchB;
            bool other = second || pose == Pose.Thrust;
            int up = second ? 1 : 0, foot = Size - Floor, middle = Size / 2;
            bool level = pose == Pose.Levelled || pose == Pose.Thrust, bow = pose == Pose.Drawn || pose == Pose.Loosed;
            float way = (float)(sector * Math.PI / 4);
            float dx = (float)Math.Cos(way), dy = -(float)Math.Sin(way);
            // A lunge carries the body a little into it.
            int into = pose == Pose.Thrust ? 2 : 0;
            int bx = (int)Math.Round(dx * into), by = (int)Math.Round(dy * into);
            // Behind his own back the spear goes over him, away from the viewer it goes under.
            bool under = (level || bow) && sector >= 1 && sector <= 3;
            if (under && bow) Bow(image, middle, foot - 11, dx, dy, pose == Pose.Drawn);
            else if (under) Spear(image, middle + bx, foot - 11 + by, dx, dy, pose == Pose.Thrust);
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
            if (bow)
            {
                if (!under) Bow(image, middle, foot - 10, dx, dy, pose == Pose.Drawn);
            }
            else if (level)
            {
                if (!under) Spear(image, middle + bx, foot - 10 + by, dx, dy, pose == Pose.Thrust);
            }
            else
            {
                // Upright in his right hand: on the viewer's left from the front, the far side from behind.
                int x = middle + (front ? -6 : back ? 5 : left ? 5 : -5), top = foot - 33 - up;
                bool colours = pose == Pose.ColoursA || pose == Pose.ColoursB, torch = pose == Pose.TorchA || pose == Pose.TorchB;
                if (colours) top -= 7;
                if (torch) top += 6;
                for (int y = top; y < foot - 2 - up; y++)
                {
                    if (torch) image[x, y] = Wood.WithAlpha(235);
                    else if (y < top + 5) Head(image, x, y, y - top);
                    else image[x, y] = (y % 5 == 0 ? Pale : Light).WithAlpha(y > foot - 7 ? 120 : 225);
                }
                if (colours) Cloth(image, x, top + 5, left || front ? -1 : 1, second);
                if (torch) Fire(image, x, top, second);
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

        // The army's red cloth from the pole, torn at its end, blown the other way with each step.
        static void Cloth(PixelImage image, int x, int y, int side, bool second)
        {
            for (int i = 1; i <= 13; i++)
            {
                int wave = (int)Math.Round(Math.Sin(i * 0.55 + (second ? Math.PI : 0)) * (i * 0.12f));
                int tall = i > 10 ? (i % 2 == 0 ? 6 : 9) : 10;
                for (int j = 0; j < tall; j++)
                {
                    bool edge = j == 0 || j == tall - 1 || i == 13;
                    var c = edge ? RedDark : (i + j + wave) % 7 == 0 ? RedDark : i >= 4 && i <= 7 && j >= 3 && j <= 6 ? Gold : Red;
                    image[x + side * i, y + j + wave] = c.WithAlpha(245);
                }
            }
        }

        // Blue soul fire on the torch's head.
        static void Fire(PixelImage image, int x, int y, bool second)
        {
            int[] half = { 0, 0, 1, 1, 2, 3, 3, 2 };
            for (int j = 0; j < half.Length; j++)
            {
                int lean = j < 4 ? (second ? 1 : -1) * (4 - j) / 2 : 0;
                for (int i = -half[j]; i <= half[j]; i++)
                    image[x + i + lean, y - half.Length + j + 1] = (j > 3 && Math.Abs(i) <= half[j] - 2 ? Pale : Math.Abs(i) < half[j] || j < 3 ? Flame : FlameDark).WithAlpha(250);
            }
        }

        // A tall bow across the way he faces, the arrow along it; loosed, the string is straight and the arrow gone.
        static void Bow(PixelImage image, int x, int y, float dx, float dy, bool drawn)
        {
            float sx = -dy, sy = dx;
            const int Half = 11, Out = 9;
            float pull = drawn ? -1 : 6;
            for (int k = -Half; k <= Half; k++)
            {
                float bend = Out - 5f * k * k / (Half * Half);
                Dot(image, x + dx * bend + sx * k, y + dy * bend + sy * k, Math.Abs(k) < 3 ? Red : Pale, 255);
                Dot(image, x + dx * (bend - 1) + sx * k, y + dy * (bend - 1) + sy * k, Wood, 235);
                // The string, from the bow's ends to the hand.
                float t = Math.Abs(k) / (float)Half, at = pull + (Out - 5 - pull) * t;
                Dot(image, x + dx * at + sx * k, y + dy * at + sy * k, Light, 190);
            }
            if (!drawn) return;
            for (int k = -1; k <= 17; k++) Dot(image, x + dx * k, y + dy * k, k > 13 ? Flame : Pale, 255);
        }

        static void Dot(PixelImage image, float x, float y, Rgba c, int alpha)
        {
            int px = (int)Math.Round(x), py = (int)Math.Round(y);
            if (image.Inside(px, py)) image[px, py] = c.WithAlpha(alpha);
        }

        // The drummer behind his war drum: frame 0 waiting, 1 both sticks up, 2 down on the skin. He is the one of the
        // company who can be struck, so he and his red drum are solid where the others are thin.
        public static PixelImage Drummer(int frame)
        {
            var image = new PixelImage(Size, Size);
            int foot = Size - Floor, middle = Size / 2, up = frame == 1 ? 1 : 0;
            for (int y = 0; y < Tall; y++)
                for (int x = 0; x < Wide; x++)
                    if (Front[y][x] != '.') image[middle + x - Wide / 2 + 1, foot - Tall - 7 + y - up] = Colour(Front[y][x]).WithAlpha(255);
            // The drum: a barrel of red wood, gold at both rims and gold studs, the pale skin on top.
            const int Half = 12, Deep = 13;
            for (int y = -5; y <= Deep + 5; y++)
                for (int x = -Half; x <= Half; x++)
                {
                    float round = 5 * (float)Math.Sqrt(Math.Max(0, 1 - x * x / (float)(Half * Half)));
                    int px = middle + x, py = foot - Deep - 1 + y;
                    if (y > Deep + round || y < -round) continue;
                    if (y <= round)
                    {
                        bool rim = y >= round - 1.2f || y <= -round + 1.2f || Math.Abs(x) >= Half - 1;
                        image[px, py] = rim ? Gold : frame == 2 && x * x + y * y * 5 < 40 ? Flame : Pale;
                    }
                    else
                    {
                        bool rim = y >= Deep + round - 1.5f, stud = (x + Half) % 6 == 2 && y > round + 2 && y < round + 4.2f;
                        image[px, py] = Math.Abs(x) == Half ? Ink : rim || stud ? Gold : x < -5 ? Red : x > 6 ? RedDark : (x + 40) % 5 == 0 ? RedDark : Red;
                    }
                }
            // The sticks, from his shoulders.
            for (int side = -1; side <= 1; side += 2)
            {
                float hx = middle + side * 8, hy = foot - 19 - up;
                float tx = frame == 0 ? side * 3 : frame == 1 ? side * 6 : -side * 4, ty = frame == 0 ? -2 : frame == 1 ? -15 : 5;
                for (int k = 0; k <= 16; k++)
                {
                    float px = hx + tx * k / 16f, py = hy + ty * k / 16f;
                    Dot(image, px, py, k > 12 ? Gold : Pale, 255);
                    Dot(image, px, py + 1, k > 12 ? Red : Ink, 255);
                }
            }
            return image;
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

        // The horse that has lost its master (WorldView.MadGeneral.Ultimates.cs): the same horse, its saddle empty, no lance,
        // and white where the others are green, so that it is the one that is found among them.
        static readonly string[] LooseSide =
        {
            "................................",
            "................................",
            "......................k.........",
            "...................k.kkk........",
            "..................krkklkk.......",
            ".................krrkllmmk......",
            ".................krkklmmemk.....",
            "................krrkklmmmmmk....",
            "................krkkllmmkmmmk...",
            "...............krrkkllmmdkkkk...",
            "...............krkkllmmdkrk.....",
            "...kkkkkkkkkkkkkkkkllmmdkrk.....",
            "..kdlllllllkrrrrrkllmmmdkrk.....",
            ".kddmmmmmmlkrrrrrklmmmmdrk......",
            ".kdkkmmmmmmmkrrrkmmmmmmdk.......",
            "kddk.kmmmmmmmkgkmmmmmmddk.......",
            "kdk..kdmmmmmmkgkmmmmmddk........",
            "kd...kddmmdddkkkddmmmdk.........",
        };

        static readonly string[] LooseFront =
        {
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            ".....kk..kk.....",
            ".....klkklk.....",
            ".....kllmdk.....",
            "....rkelmekr....",
            "...krkllmdkrk...",
            "..klrkllmdkrdk..",
            "..kmrkpmmdkrdk..",
            "..kmdkmkkdkddk..",
            "..kddkkkkkkddk..",
            "...kddmmmmddk...",
            "...kmmkkkkmdk...",
            "...kmdk..kmdk...",
            "...kmk...kdk....",
            "...kmk...kk.....",
            "...kkk..........",
        };

        static readonly string[] LooseBack =
        {
            "................",
            "................",
            "................",
            "................",
            "................",
            ".....k....k.....",
            ".....kk..kk.....",
            ".....kmkkmk.....",
            ".....kmmmdk.....",
            "....kkrrrrkk....",
            "...klrrrrrrdk...",
            "...klkrrrrkdk...",
            "..klmmkddkmmdk..",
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

        static Rgba LooseColour(char c) => c switch
        {
            'k' => new Rgba(38, 52, 74),
            'd' => new Rgba(134, 160, 190),
            'm' => new Rgba(214, 230, 240),
            'l' => new Rgba(250, 253, 255),
            'p' => Rgba.White,
            'e' => new Rgba(38, 52, 74),
            'g' => new Rgba(214, 168, 84),
            _ => new Rgba(206, 58, 66),
        };

        public static PixelImage Draw(int sector, bool gathered, bool loose = false)
        {
            sector = (sector % 8 + 8) % 8;
            var image = new PixelImage(Size, Size);
            bool left = sector >= 3 && sector <= 5, back = sector == 2, front = sector == 6, side = !back && !front;
            float way = (float)(sector * Math.PI / 4), dx = (float)Math.Cos(way), dy = -(float)Math.Sin(way);
            var rows = loose ? back ? LooseBack : front ? LooseFront : LooseSide : back ? Back : front ? Front : Side;
            var legs = gathered ? Gathered : Stretched;
            int tall = side ? Side.Length + legs.Length : rows.Length, wide = side ? 32 : 16;
            // Gathered, he is at the top of the bound.
            int foot = Size - Floor - (gathered ? 2 : 0), middle = Size / 2, hand = foot - tall + (side ? 11 : 9);
            bool under = sector >= 1 && sector <= 3;
            if (under && !loose) GhostSoldierArt.Spear(image, middle, hand, dx, dy, true);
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
                    if (image.Inside(px, py)) image[px, py] = loose ? LooseColour(c).WithAlpha(Math.Min(255, alpha + 40)) : GhostSoldierArt.Colour(c).WithAlpha(alpha);
                }
            if (!under && !loose) GhostSoldierArt.Spear(image, middle, hand + 1, dx, dy, true);
            return image;
        }
    }
}
