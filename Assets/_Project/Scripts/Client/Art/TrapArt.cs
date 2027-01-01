using System;

namespace Game.Client
{
    // What a gunner and a hunter set down on the ground (Docs/ClassW3): the sandbags and iron plates of a cover, the
    // stakes of a thorn fence, powder kegs, the three traps and the straw decoy. A cover and a fence run whichever way
    // they were set, so they are not one long picture turned about but single bags and stakes, stood side by side along
    // the line and each sorted by where it stands (WorldView.Shown.Hunt.cs).
    static class TrapArt
    {
        public const int CoverLooks = 3, StakeLooks = 3, DecoyWounds = 3;

        static readonly Ramp Sack = Ramp.Of("#B79A66"), Iron = Ramp.Of("#8E98A6"), Rust = Ramp.Of("#A8663C"), Wood = Ramp.Of("#95673A"), Staves = Ramp.Of("#A05A34"),
            Rope = Ramp.Of("#D2B27A"), Soil = Ramp.Of("#6E5A44"), Straw = Ramp.Of("#DDB650"), Cloak = Ramp.Of("#5E7C45"), Bramble = Ramp.Of("#4F7A3C"), Venom = Ramp.Of("#8FCB3E"), Lamp = Ramp.Of("#F08A2C");

        static void Dot(PixelImage image, int x, int y, Rgba color)
        {
            if (image.Inside(x, y)) image[x, y] = color;
        }

        static void Row(PixelImage image, int x, int y, int wide, Rgba color)
        {
            for (int i = 0; i < wide; i++) Dot(image, x + i, y, color);
        }

        // ---- a gunner's ----

        // One pile of a cover, three bags high. worn: 0 whole, 1 the top bag slumped and leaking, 2 only the bottom two left.
        // plated: an iron plate stands before the bags, dented as it wears. rows: how many of the three are laid yet.
        public static PixelImage CoverPile(int look, int worn, bool plated, int rows = 3)
        {
            var image = new PixelImage(15, 18);
            int shift = look % CoverLooks - 1;
            Bag(image, 1, 12, 12, 5, 0);
            if (rows < 2) plated = false;
            else if (worn < 2) Bag(image, 2 + shift, 8, 11, 5, 1);
            else
            {
                // A split bag, its sand run out over the one beneath.
                Row(image, 4, 11, 7, Sack.Light);
                Row(image, 3, 12, 9, Sack.Main);
            }
            if (rows < 3) plated = false;
            else if (worn == 0) Bag(image, 2 - shift, 4, 10, 5, 0);
            else if (worn == 1)
            {
                Bag(image, 4 - shift, 6, 7, 3, 1);
                for (int y = 9; y < 14; y++) Dot(image, 9 - shift, y, Sack.Light);
            }
            if (plated)
            {
                int top = worn == 2 ? 7 : 3;
                for (int y = top; y < 17; y++)
                    for (int x = 3; x < 12; x++)
                    {
                        if (worn > 0 && x > 9 && y < top + 3 * worn) continue;
                        image[x, y] = x == 3 || y == top ? Iron.Light : x == 11 || y == 16 ? Iron.Dark : (x + y) % 9 == 0 ? Iron.Light : x > 8 ? Iron.Shade : Iron.Main;
                    }
                foreach (var (x, y) in new[] { (4, top + 1), (4, 15), (10, 15) }) Dot(image, x, y, Iron.Dark);
                Row(image, 4, 12, 7, Iron.Shade);
                // Where shots have struck.
                for (int i = 0; i < worn * 2; i++)
                {
                    int x = 5 + (i * 3 + look) % 5, y = top + 4 + (i * 4 + look) % 6;
                    Dot(image, x, y, Iron.Dark);
                    Dot(image, x + 1, y + 1, Iron.Light);
                }
            }
            // Earth trodden up against its foot, never in a straight line.
            for (int x = 0; x < 15; x++)
            {
                int heap = (x * 5 + look * 7) % 4 == 0 || x == 0 || x == 14 ? 1 : (x * 3 + look) % 5 == 0 ? 3 : 2;
                for (int y = 0; y < heap; y++) Dot(image, x, 17 - y, y == heap - 1 ? Soil.Main : Soil.Shade);
            }
            return image.Outlined((plated ? Iron : Sack).Outline);
        }

        static void Bag(PixelImage image, int x, int y, int wide, int high, int tie)
        {
            for (int row = 0; row < high; row++)
            {
                int inset = row == 0 || row == high - 1 ? 1 : 0;
                for (int i = inset; i < wide - inset; i++)
                    Dot(image, x + i, y + row, row == 0 ? Sack.Light : row == high - 1 ? Sack.Dark : i == wide - 1 ? Sack.Shade : row == 1 && i < wide / 2 ? Sack.Light : row == high - 2 ? Sack.Shade : Sack.Main);
            }
            // The seam and its stitches, at one end or the other.
            int seam = tie == 0 ? x + 2 : x + wide - 3;
            for (int row = 1; row < high - 1; row++) Dot(image, seam, y + row, row % 2 == 1 ? Sack.Dark : Sack.Shade);
        }

        // A keg of powder on its end, a fuse curling from its lid. How far the fuse has burnt is a mark over it.
        public static PixelImage Keg(bool small)
        {
            int wide = small ? 8 : 12, high = small ? 10 : 15, top = small ? 3 : 4;
            var image = new PixelImage(wide + 2, high + 2);
            for (int y = top; y < high + 1; y++)
            {
                // Its belly.
                bool narrow = y == top || y == high || !small && (y == top + 1 || y == high - 1);
                int from = 1 + (narrow ? 1 : 0), to = wide - (narrow ? 1 : 0);
                bool hoop = y == top + 2 || y == high - 2;
                for (int x = from; x <= to; x++)
                {
                    float across = (x - from) / (float)Math.Max(1, to - from);
                    var ramp = hoop ? Iron : Staves;
                    image[x, y] = across < 0.15f ? ramp.Main : across < 0.4f ? ramp.Light : across < 0.7f ? ramp.Main : across < 0.9f ? ramp.Shade : ramp.Dark;
                    if (!hoop && (x - 1) % 3 == 2) image[x, y] = image[x, y].Scale(0.82f);
                }
            }
            // The lid seen from above.
            for (int y = 0; y < 3; y++)
            {
                int inset = y == 1 ? 2 : 3;
                for (int x = inset; x <= wide + 1 - inset; x++) image[x, top - 1 + y] = y == 2 ? Staves.Dark : x < wide / 2 ? Staves.Light : Staves.Main;
            }
            // The powder mark: a flame painted on its side.
            int mx = wide / 2 + 1, my = (top + high) / 2 + 1;
            Dot(image, mx, my - 1, Lamp.Light);
            Row(image, mx - 1, my, small ? 2 : 3, Lamp.Main);
            if (!small) Row(image, mx - 1, my + 1, 3, Lamp.Shade);
            // The fuse.
            Dot(image, wide / 2, top, Rope.Dark);
            Dot(image, wide / 2, top - 1, Rope.Shade);
            Dot(image, wide / 2 + 1, top - 2, Rope.Main);
            Dot(image, wide / 2 + 2, top - 2, Rope.Light);
            if (!small) Dot(image, wide / 2 + 3, top - 3, Rope.Light);
            return image.Outlined(Staves.Outline);
        }

        // Where a keg's fuse ends, from its foot in pixels.
        public static (int X, int Y) FuseTip(bool small) => small ? (2, 10) : (3, 16);

        // ---- a hunter's ----

        // A noose laid open on the ground, tied to a bent peg.
        public static PixelImage Snare()
        {
            var image = new PixelImage(20, 13);
            Loop(image, 9, 7, 7, 4, Rope, 2);
            // The knot and the line to its peg.
            Row(image, 15, 6, 2, Rope.Light);
            Row(image, 15, 7, 2, Rope.Dark);
            Dot(image, 17, 5, Rope.Main);
            for (int y = 1; y < 9; y++)
            {
                Dot(image, 17, y, y < 3 ? Wood.Light : Wood.Main);
                Dot(image, 18, y, y == 1 ? Wood.Light : Wood.Shade);
            }
            Row(image, 16, 4, 3, Rope.Main);
            return image.Outlined(Rope.Outline);
        }

        // An iron trap, its jaws laid open: two rows of teeth round a plate, a spring at each side. big: what the great
        // trap's fork lays, half as wide again.
        public static PixelImage BearTrap(bool big)
        {
            int rx = big ? 12 : 8, ry = big ? 6 : 4, cx = rx + 4, cy = ry + 4;
            var image = new PixelImage(cx * 2 + 1, cy + ry + 3);
            // The springs under the jaws.
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    Dot(image, cx + side * (rx + i), cy - (i == 2 ? 0 : 1), Rust.Light);
                    Dot(image, cx + side * (rx + i), cy, Rust.Main);
                    Dot(image, cx + side * (rx + i), cy + 1, Rust.Dark);
                }
            // The plate that is trodden on. Nothing goes across behind the teeth.
            for (int y = -1; y <= 1; y++)
                for (int x = -(big ? 4 : 2); x <= (big ? 4 : 2); x++)
                    Dot(image, cx + x, cy + y, y < 0 ? Rust.Light : y > 0 ? Rust.Dark : Rust.Main);
            Loop(image, cx, cy, rx, ry, Iron, big ? 2 : 1);
            int teeth = big ? 6 : 4;
            for (int i = 0; i <= teeth; i++)
            {
                float across = -0.82f + 1.64f * i / teeth, down = (float)Math.Sqrt(1 - across * across);
                int x = cx + (int)Math.Round(across * rx);
                // The far jaw's teeth stand up from it, the near jaw's lean in over the plate.
                int far = cy - (int)Math.Round(down * ry), near = cy + (int)Math.Round(down * ry);
                Dot(image, x, far - 1, Iron.Light);
                Dot(image, x, far - 2, Rgba.White);
                if (big) Dot(image, x + 1, far - 1, Iron.Shade);
                Dot(image, x, near - 1, Iron.Light);
                Dot(image, x, near - 2, Rgba.White);
                // The two pairs in the middle are the heavy ones.
                if (Math.Abs(across) > 0.5f || Math.Abs(across) < 0.05f) continue;
                int to = across < 0 ? 1 : -1;
                Dot(image, x + to, far - 1, Iron.Light);
                Dot(image, x + to, near - 1, Iron.Light);
                Dot(image, x, far - 3, Rgba.White);
            }
            return image.Outlined(Iron.Outline);
        }

        // A flat plate over a charge: rivets round it, a warning stripe, a lamp that blinks (lit).
        public static PixelImage BlastTrap(bool lit)
        {
            var image = new PixelImage(19, 13);
            for (int y = 0; y < 11; y++)
                for (int x = 0; x < 17; x++)
                {
                    float dx = (x - 8) / 8f, dy = (y - 4) / 4f, low = (y - 6) / 4f;
                    bool lid = dx * dx + dy * dy <= 1.02f, side = dx * dx + low * low <= 1.02f || Math.Abs(dx) <= 1 && y >= 4 && y <= 6;
                    if (!lid && !side) continue;
                    image[x + 1, y + 1] = !lid ? (x < 5 ? Rust.Shade : Rust.Dark) : dx * dx + dy * dy > 0.72f ? (y < 4 ? Iron.Light : Iron.Shade) : ((x + y) / 2) % 3 == 0 ? Lamp.Shade : Iron.Dark;
                }
            // The lamp in the middle.
            for (int y = 3; y <= 6; y++)
                for (int x = 8; x <= 10; x++) image[x, y] = lit ? (y == 3 ? Rgba.White : Lamp.Light) : y == 3 ? Lamp.Main : Lamp.Dark;
            foreach (var (x, y) in new[] { (2, 5), (16, 5), (5, 2), (13, 2) }) Dot(image, x, y, Rgba.White);
            return image.Outlined(Iron.Outline);
        }

        // A stake of the fence, sharpened, leaning its own way, brambles wound round it. poisoned: its point and thorns wet.
        public static PixelImage Stake(int look, bool poisoned, int bent = 0)
        {
            var image = new PixelImage(13, 19);
            int lean = look % StakeLooks - 1, high = 16 - (look == 1 ? 0 : 2);
            for (int i = 0; i < high; i++)
            {
                int y = 17 - i, x = 5 + (int)Math.Round(lean * i / 6f) + (i > 7 ? bent * (i > 11 ? 2 : 1) : 0);
                bool point = i >= high - 4;
                if (point)
                {
                    int left = high - i;
                    if (left > 2) Row(image, x, y, 2, poisoned ? Venom.Main : Wood.Light);
                    else Dot(image, x + (lean > 0 ? 1 : 0), y, poisoned ? Venom.Light : Rgba.White);
                    continue;
                }
                Dot(image, x, y, Wood.Light);
                Dot(image, x + 1, y, Wood.Main);
                Dot(image, x + 2, y, Wood.Dark);
            }
            // The bramble: two stems across it, each climbing steeply to the stake beside it, thorns out to the sides. Pressed
            // on, the upper one gives and a leaf comes off.
            for (int turn = 0; turn < 2; turn++)
                for (int x = 1; x < 12; x++)
                {
                    int y = 12 - turn * 4 - (int)Math.Round((x - 6) * 0.62f * ((turn + look) % 2 == 0 ? 1 : -1)) + (bent != 0 && turn == 1 ? 1 + (x - 6) * bent / 3 : 0);
                    Dot(image, x, y, x % 4 == 1 ? Bramble.Light : Bramble.Main);
                    if (x % 4 == 1) Dot(image, x, y - 1, poisoned ? Venom.Light : Rope.Light);
                    if (x % 4 == 3) Dot(image, x, y + 1, poisoned ? Venom.Main : Bramble.Dark);
                }
            if (bent != 0)
            {
                Dot(image, 6 - bent * 4, 3, Bramble.Light);
                Dot(image, 6 - bent * 4, 4, Bramble.Main);
            }
            return image.Outlined(Wood.Outline);
        }

        // A man of straw in a hunter's hood on a post, a bell at its neck. wounds: 0 whole, 1 torn, 2 its cloak gone and
        // the straw hanging out.
        public static PixelImage Decoy(int wounds, int sway = 0)
        {
            var image = new PixelImage(21, 27);
            const int cx = 10;
            // The post and the arms.
            for (int y = 17; y < 26; y++)
            {
                Dot(image, cx - 1, y, Rope.Light);
                Dot(image, cx, y, Wood.Light);
                Dot(image, cx + 1, y, Wood.Shade);
            }
            for (int x = 2; x <= 18; x++)
            {
                Dot(image, x, 11, Rope.Light);
                Dot(image, x, 12, Wood.Main);
                // The sleeves, hung on the arms and stirring.
                if (x > 2 && x < 7 || x > 13 && x < 18)
                {
                    Dot(image, x + sway, 13, Cloak.Main);
                    Dot(image, x + sway, 14, x % 2 == 0 ? Cloak.Light : Cloak.Shade);
                }
            }
            // Straw at the hands.
            foreach (int hand in new[] { 1, 18 })
                for (int i = 0; i < 3; i++)
                {
                    if (wounds > 0 && hand == 18 && i > 0) continue;
                    Dot(image, hand + i % 2, 10 + i, Straw.Light);
                    Dot(image, hand + (i + 1) % 2, 10 + i, Straw.Main);
                }
            // The body, in its cloak or bare straw.
            for (int y = 9; y < 20; y++)
            {
                int half = 3 + (y - 9) / 4;
                for (int x = -half; x <= half; x++)
                {
                    bool torn = wounds == 2 ? Math.Abs(x) < 3 || y > 14 : wounds == 1 && x > 0 && y > 14;
                    if (torn && y > 17 && (x + y) % 2 == 0) continue;
                    var ramp = torn ? Straw : Cloak;
                    image[cx + x, y] = x == -half ? ramp.Light : x == half ? ramp.Dark : torn ? ((x + 20) % 3 == 0 ? ramp.Shade : ramp.Main) : x > 1 ? ramp.Shade : y == 9 ? ramp.Light : ramp.Main;
                }
            }
            Row(image, cx - 4, 15, 9, Rope.Main);
            Row(image, cx - 4, 16, 9, Rope.Dark);
            // The head: a sack in a hood, a face drawn on.
            for (int y = 1; y < 9; y++)
            {
                int half = y == 1 ? 1 : y == 2 || y == 8 ? 2 : 4;
                for (int x = -half; x <= half; x++)
                {
                    bool face = Math.Abs(x) < 3 && y > 3;
                    var ramp = face ? Sack : wounds == 2 && x > 0 ? Straw : Cloak;
                    image[cx + x + (y < 3 ? sway : 0), y] = x == -half || y == 1 ? ramp.Light : x == half ? ramp.Dark : face && y == 4 ? Sack.Shade : ramp.Main;
                }
            }
            Dot(image, cx - 1, 6, Sack.Outline);
            Dot(image, cx + 1, 6, Sack.Outline);
            Dot(image, cx, 7, Sack.Dark);
            // The bell.
            Dot(image, cx, 9, Straw.Light);
            Dot(image, cx - 1, 10, Straw.Light);
            Dot(image, cx, 10, Straw.Main);
            Dot(image, cx + 1, 10, Straw.Dark);
            return image.Outlined(Cloak.Outline);
        }

        // A hoop lying on the ground, lit from above: its far side shows the inside, its near side the top edge.
        static void Loop(PixelImage image, int cx, int cy, int rx, int ry, Ramp ramp, int thick)
        {
            for (int a = 0; a < 360; a += 3)
            {
                double at = a * Math.PI / 180;
                int x = cx + (int)Math.Round(Math.Cos(at) * rx), y = cy + (int)Math.Round(Math.Sin(at) * ry);
                Dot(image, x, y, a > 180 ? ramp.Main : ramp.Light);
                if (thick > 1) Dot(image, x, y + 1, a > 180 ? ramp.Shade : ramp.Main);
                if (a < 180) Dot(image, x, y + thick, ramp.Dark);
            }
            // A twist in it every few pixels.
            for (int a = 0; a < 360; a += 30)
                Dot(image, cx + (int)Math.Round(Math.Cos(a * Math.PI / 180) * rx), cy + (int)Math.Round(Math.Sin(a * Math.PI / 180) * ry), ramp.Shade);
        }
    }
}
