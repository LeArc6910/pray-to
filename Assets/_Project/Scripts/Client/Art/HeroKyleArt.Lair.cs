using System;

namespace Game.Client
{
    // What stands in Kyle's clearing behind the hut (Docs/EndgameBosses.md EB2): the straw dummies he has cut at every
    // dawn, his own cottage beyond the trees, the mist, and the castle gate of the last day that is only in his head.
    static partial class HeroKyleArt
    {
        public const int DummyWidth = 30;
        public const int DummyHeight = 38;
        public const int HouseWidth = 104;
        public const int HouseHeight = 74;
        public const int MistWidth = 72;
        public const int MistHeight = 18;

        public enum DummyPart { Whole, Upper, Lower }

        // Where the stroke goes through a dummy: from its right shoulder down to its left hip.
        static bool AboveCut(int x, int y) => y < 21 - (x - DummyWidth / 2) * 0.55f;

        // A dummy he has cut, in the light of the echo that comes next: its straw and sack dyed, its post left as it is.
        public static PixelImage Dummy(int variant, DummyPart part, KyleTint tint)
        {
            var image = Dummy(variant, part);
            Rgba bright = Bright(tint), plain = Plain(tint), deep = Deep(tint);
            for (int y = 0; y < DummyHeight; y++)
                for (int x = 0; x < DummyWidth; x++)
                {
                    var c = image[x, y];
                    float light = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;
                    if (c.A == 0 || light < 0.3f || c.R - c.B < 34 || y > 30) continue;
                    image[x, y] = (light > 0.78f ? bright : light > 0.62f ? plain.Mix(bright, 0.35f) : light > 0.48f ? plain : plain.Mix(deep, 0.6f)).WithAlpha(c.A);
                }
            return image;
        }

        // A straw man on a post: a sack for a head, straw tied round with rope, a cross-arm; old cuts all over it.
        // Three of them differ in their cuts and in what they wear.
        public static PixelImage Dummy(int variant, DummyPart part = DummyPart.Whole)
        {
            variant = ((variant % 3) + 3) % 3;
            var image = new PixelImage(DummyWidth, DummyHeight);
            var wood = Ramp.Of("#7A5638");
            Rgba straw = Rgba.Hex("#D2AC5C"), strawLight = Rgba.Hex("#F0D58C"), strawShade = Rgba.Hex("#A67C3A"), strawDark = Rgba.Hex("#74532A");
            Rgba rope = Rgba.Hex("#8E6B42"), ropeLight = Rgba.Hex("#BC9764"), sack = Rgba.Hex("#C9B48C"), sackShade = Rgba.Hex("#9A8460"), sackLight = Rgba.Hex("#E6D6B0");
            const int cx = DummyWidth / 2;
            // The post, down into the ground.
            for (int y = 28; y < DummyHeight - 1; y++)
            {
                image[cx - 2, y] = wood.Light;
                image[cx - 1, y] = wood.Main;
                image[cx, y] = wood.Main;
                image[cx + 1, y] = wood.Shade;
            }
            // The cross-arm and the straw bound at its ends.
            for (int x = 1; x < DummyWidth - 1; x++)
            {
                image[x, 14] = wood.Light;
                image[x, 15] = wood.Main;
                image[x, 16] = wood.Shade;
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 6; i++)
                {
                    int x = cx - (side < 0 ? 0 : 1) + side * (8 + i);
                    int half = i < 2 ? 2 : i < 5 ? 3 : 2;
                    for (int y = -half; y <= half; y++)
                    {
                        uint grain = PixelNoise.Hash(x, y / 2, 701 + variant) & 7;
                        image[x, 15 + y] = i == 1 ? (y < 0 ? ropeLight : rope) : y == -half ? strawLight : y == half ? strawDark : grain < 2 ? strawShade : grain > 5 ? strawLight : straw;
                    }
                }
            // The body: a sheaf, bound at the chest and the waist, flaring below.
            for (int y = 11; y < 31; y++)
            {
                int half = y < 13 ? 4 : y < 18 ? 6 : y < 22 ? 5 : y < 26 ? 6 : 7;
                if (y > 28) half -= (int)(PixelNoise.Hash(y, variant, 703) & 1);
                for (int x = cx - half; x < cx + half; x++)
                {
                    float across = (x - cx + half + 0.5f) / (2f * half);
                    uint grain = PixelNoise.Hash(x, y / 4, 707 + variant) & 7;
                    var c = across < 0.22f ? strawLight : across > 0.8f ? strawDark : across > 0.62f ? strawShade : straw;
                    if (grain < 2 && across > 0.15f) c = across < 0.22f ? straw : strawShade;
                    if (grain == 7 && across < 0.7f) c = strawLight;
                    image[x, y] = c;
                    if (y == 18 || y == 25) image[x, y] = across > 0.6f ? rope.Scale(0.8f) : across < 0.3f ? ropeLight : rope;
                    if ((y == 19 || y == 26) && across > 0.1f) image[x, y] = rope.Scale(0.7f);
                }
            }
            // Loose ends at the hem.
            for (int x = cx - 7; x < cx + 7; x++)
                if ((PixelNoise.Hash(x, 31, 709 + variant) & 3) != 0) image[x, 31] = (x & 1) == 0 ? strawShade : strawDark;
            // The head: a stuffed sack, tied at the neck.
            for (int y = 1; y < 11; y++)
            {
                int half = y == 1 ? 3 : y == 2 || y == 9 ? 4 : y == 10 ? 3 : 5;
                for (int x = cx - half; x < cx + half; x++)
                {
                    float across = (x - cx + half + 0.5f) / (2f * half);
                    image[x, y] = y > 8 ? sackShade : across < 0.28f || y == 2 ? sackLight : across > 0.75f ? sackShade : sack;
                }
            }
            for (int x = cx - 3; x < cx + 3; x++) image[x, 11] = x < cx ? ropeLight : rope;
            // A stitched face: nobody in particular.
            foreach (int x in new[] { cx - 3, cx + 1 })
            {
                image[x, 5] = strawDark;
                image[x + 1, 6] = strawDark;
                image[x + 1, 5] = strawShade;
            }
            for (int x = cx - 2; x < cx + 2; x++) image[x, 8] = (x & 1) == 0 ? strawDark : sackShade;
            if (variant == 1)
            {
                // A dented pot for a helmet.
                Rgba iron = Rgba.Hex("#6C7684"), ironLight = Rgba.Hex("#A9B5C2"), ironDark = Rgba.Hex("#434B58");
                for (int y = 0; y < 4; y++)
                    for (int x = cx - 5 + (y == 0 ? 2 : 0); x < cx + 5 - (y == 0 ? 2 : 0); x++)
                        image[x, y] = y == 3 ? ironDark : x < cx - 2 ? ironLight : x > cx + 2 ? ironDark : iron;
                for (int x = cx - 6; x < cx + 6; x++) image[x, 3] = x < cx ? iron : ironDark;
            }
            if (variant == 2)
            {
                // A scrap of a dark red cloak at the shoulder: the demon king's colours.
                Rgba cloth = Rgba.Hex("#6E2230"), clothLight = Rgba.Hex("#96323F");
                for (int y = 12; y < 23; y++)
                    for (int x = cx + 1; x < cx + 8 - (y > 19 ? (y - 19) * 2 : 0); x++)
                        image[x, y] = x == cx + 1 || y == 12 ? clothLight : cloth;
            }
            // The cuts of all those mornings: dark slits with a pale lip.
            var cuts = variant == 0 ? new[] { (11, 14, 9, 1), (12, 22, 6, -1), (9, 27, 5, 1) } : variant == 1 ? new[] { (12, 13, 7, -1), (10, 21, 9, 1) } : new[] { (9, 20, 6, 1), (11, 27, 7, -1), (10, 13, 4, 1) };
            foreach (var (x0, y0, length, slope) in cuts)
                for (int i = 0; i < length; i++)
                {
                    int x = x0 + i, y = y0 + slope * i / 2;
                    if (!image.IsSet(x, y)) continue;
                    image[x, y] = strawDark.Scale(0.6f);
                    if (image.IsSet(x, y + 1)) image[x, y + 1] = strawLight;
                }
            image = Lined(image, new Rgba(38, 24, 18));
            if (part == DummyPart.Whole) return image;
            // Cut through: the straw shows pale and fresh along the stroke.
            var half2 = new PixelImage(DummyWidth, DummyHeight);
            for (int y = 0; y < DummyHeight; y++)
                for (int x = 0; x < DummyWidth; x++)
                {
                    if (!image.IsSet(x, y) || AboveCut(x, y) != (part == DummyPart.Upper)) continue;
                    bool edge = AboveCut(x, y + (part == DummyPart.Upper ? 1 : -1)) != (part == DummyPart.Upper);
                    half2[x, y] = edge ? new Rgba(255, 240, 190) : image[x, y];
                }
            return half2;
        }

        static PixelImage Lined(PixelImage image, Rgba color)
        {
            var lined = image.Copy();
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (!image.IsSet(x, y) && (image.IsSet(x - 1, y) || image.IsSet(x + 1, y) || image.IsSet(x, y - 1) || image.IsSet(x, y + 1))) lined[x, y] = color;
            return lined;
        }

        // His cottage, seen over the hedge: a steep thatched roof, one window with a candle in it, a door that is shut,
        // a chimney. The light in the window goes on when he has been beaten (lit 1).
        public static PixelImage House(float lit)
        {
            lit = Math.Max(0, Math.Min(1, lit));
            var image = new PixelImage(HouseWidth, HouseHeight);
            Rgba thatch = Rgba.Hex("#7E6A4E"), thatchLight = Rgba.Hex("#A98F68"), thatchDark = Rgba.Hex("#54452F"), ridge = Rgba.Hex("#C2A87C");
            Rgba plaster = Rgba.Hex("#9A8F84"), plasterShade = Rgba.Hex("#766C66"), beam = Rgba.Hex("#4A3426"), beamLight = Rgba.Hex("#6B4C36");
            Rgba stone = Rgba.Hex("#5E6068"), stoneLight = Rgba.Hex("#83868F"), stoneDark = Rgba.Hex("#3E4048");
            const int eaves = 46, top = 8, ridgeHalf = 26, middle = HouseWidth / 2;
            // The chimney, behind the roof.
            for (int y = 0; y < 26; y++)
                for (int x = 74; x < 84; x++)
                    image[x, y] = y < 2 ? stoneLight : (y % 4 == 3 || (x + (y / 4 & 1) * 3) % 5 == 0) ? stoneDark : x < 77 ? stoneLight : stone;
            // The wall under the eaves.
            for (int y = eaves - 4; y < HouseHeight; y++)
                for (int x = 12; x < HouseWidth - 12; x++)
                {
                    var c = y < eaves + 3 ? plasterShade.Scale(0.75f) : y > HouseHeight - 7 ? ((x + y / 3 * 4) % 8 == 0 || y == HouseHeight - 6 ? stoneDark : x % 8 < 3 ? stoneLight : stone) : (PixelNoise.Hash(x / 2, y / 2, 741) & 15) == 0 ? plasterShade : plaster;
                    image[x, y] = c;
                }
            foreach (int x0 in new[] { 12, 34, 67, HouseWidth - 15 })
                for (int y = eaves; y < HouseHeight; y++)
                    for (int x = x0; x < x0 + 3; x++) image[x, y] = x == x0 ? beamLight : beam;
            // The door, shut.
            for (int y = eaves + 4; y < HouseHeight; y++)
                for (int x = 44; x < 58; x++)
                    image[x, y] = x == 44 || x == 57 || y == eaves + 4 ? beam : (x - 44) % 4 == 0 ? beam : beamLight;
            image[54, eaves + 16] = Rgba.Hex("#D9B45A");
            image[54, eaves + 17] = Rgba.Hex("#8E7030");
            // The two windows.
            foreach (int x0 in new[] { 20, 74 })
                for (int y = eaves + 7; y < eaves + 18; y++)
                    for (int x = x0; x < x0 + 11; x++)
                    {
                        bool bars = x == x0 || x == x0 + 10 || y == eaves + 7 || y == eaves + 17 || x == x0 + 5 || y == eaves + 12;
                        var glow = Rgba.Hex("#2C3142").Mix(Rgba.Hex(y > eaves + 13 ? "#FFD27A" : "#F2A94E"), x0 == 20 ? Math.Max(0.35f, lit) : lit);
                        image[x, y] = bars ? beam : glow;
                    }
            // The thatch: rows of it, each lit along its lower edge, the ridge bound down.
            for (int y = top; y < eaves; y++)
            {
                float down = (y - top) / (float)(eaves - top);
                int half = ridgeHalf + (int)(down * (middle - 3 - ridgeHalf));
                for (int x = middle - half; x < middle + half; x++)
                {
                    int row = (y - top + (int)(PixelNoise.Hash(x / 3, 1, 743) % 3)) % 8;
                    uint grain = PixelNoise.Hash(x, y / 3, 745) & 7;
                    var c = row == 7 ? thatchDark : row == 6 ? thatchLight : grain < 2 ? thatchDark.Mix(thatch, 0.5f) : grain == 7 ? thatchLight : thatch;
                    if (y < top + 4) c = (x + y) % 6 == 0 ? thatchDark : ridge;
                    if (x < middle - half + 2) c = thatchLight;
                    if (x >= middle + half - 2) c = thatchDark;
                    image[x, y] = c;
                }
            }
            for (int x = 5; x < HouseWidth - 5; x++)
                if ((PixelNoise.Hash(x, 7, 747) & 1) == 0) image[x, eaves] = thatchDark;
            return Lined(image, new Rgba(26, 20, 26));
        }

        // The gate of the demon king's castle as he remembers it: only a red shape in the air, its towers burning at
        // their edges. cracks 0 to 1: how far it has broken (the strokes break it).
        public const int CastleWidth = 176;
        public const int CastleHeight = 104;

        public static PixelImage Castle(int cracks)
        {
            var image = new PixelImage(CastleWidth, CastleHeight);
            Rgba dark = Rgba.Hex("#2A0A16"), body = Rgba.Hex("#4C1220"), light = Rgba.Hex("#8E2430"), burn = Rgba.Hex("#FF7A48"), gate = Rgba.Hex("#12050C");
            const int middle = CastleWidth / 2;
            // How high the castle stands over each column: two gate towers, the wall between, two outer towers.
            int TopOf(int x)
            {
                int off = Math.Abs(x - middle);
                if (off < 26) return 40 + ((off / 4 & 1) == 0 ? 0 : 5);
                if (off < 44) return off < 35 ? 26 - (off - 26) * 2 : 8 + (off - 35) * 2;
                if (off < 66) return 48 + ((off / 4 & 1) == 0 ? 0 : 5);
                if (off < 82) return off < 74 ? 42 - (off - 66) * 2 : 26 + (off - 74) * 2;
                return 200;
            }
            for (int x = 0; x < CastleWidth; x++)
            {
                int topY = TopOf(x);
                for (int y = Math.Max(0, topY); y < CastleHeight; y++)
                {
                    int off = Math.Abs(x - middle);
                    var c = (PixelNoise.Hash(x / 6, y / 4, 761) & 3) == 0 ? dark : body;
                    if (y - topY < 2) c = burn;
                    else if (y - topY < 5) c = light;
                    // The gate's mouth, pointed, with the glow of the hall in it.
                    int mouth = y < 58 ? 0 : Math.Min(16, (y - 58) * 2);
                    if (off < mouth) c = off > mouth - 2 ? light : y > 92 ? Rgba.Hex("#A8303A") : gate;
                    // Lit windows, like eyes.
                    if (off is > 32 and < 38 && y is > 46 and < 54) c = burn;
                    if (off is > 71 and < 76 && y is > 58 and < 64) c = burn;
                    // It has no foot: it thins away into the mist.
                    if (y > CastleHeight - 26 && (PixelNoise.Hash(x, y, 763) & 31) < (y - CastleHeight + 26) * 1.3f) continue;
                    image[x, y] = c;
                }
            }
            for (int k = 0; k < cracks; k++)
            {
                // A crack for each stroke: a bright broken line from edge to edge.
                float x = 14 + 148 * ((k * 0.618034f + 0.2f) % 1f), y = 4, way = (k & 1) == 0 ? 0.55f : -0.6f;
                for (; y < CastleHeight; y++)
                {
                    x += way + (PixelNoise.Hash((int)y / 5, k, 767) & 3) * 0.5f - 0.75f;
                    if (!image.IsSet((int)x, (int)y)) continue;
                    image[(int)x, (int)y] = new Rgba(255, 236, 214);
                    if (image.IsSet((int)x + 1, (int)y)) image[(int)x + 1, (int)y] = new Rgba(255, 170, 120);
                }
            }
            return image;
        }

        // A bank of mist low over the grass, three of them, thinned at the rim in a pattern.
        public static PixelImage Mist(int variant)
        {
            var image = new PixelImage(MistWidth, MistHeight);
            Rgba pale = new Rgba(222, 226, 240), blue = new Rgba(182, 192, 222);
            for (int y = 0; y < MistHeight; y++)
                for (int x = 0; x < MistWidth; x++)
                {
                    float best = 0;
                    for (int k = 0; k < 6; k++)
                    {
                        float bx = 15 + k * 8 + 3 * PixelNoise.Value(k, variant, 771), by = 9 + 3 * (PixelNoise.Value(k, variant, 773) - 0.5f), wide = 9 + 5 * PixelNoise.Value(k, variant, 775), tall = 4 + 3 * PixelNoise.Value(k, variant, 777);
                        float d = (x - bx) * (x - bx) / (wide * wide) + (y - by) * (y - by) / (tall * tall);
                        best = Math.Max(best, 1 - d);
                    }
                    if (best <= 0) continue;
                    if (best < 0.25f && ((x + y) & 1) == 0 || best < 0.1f && (x & 1) == 0) continue;
                    image[x, y] = best > 0.55f && y < 11 ? pale : blue;
                }
            return image;
        }

        // The ring at his feet while he holds the noto stance: the warning of it. Drawn flat, its arcs turning in on
        // him; answered at the wrong moment it is where his sword goes. frame 0 to 7 round once.
        public const int RingSize = 60;

        public static PixelImage NotoRing(int frame)
        {
            var image = new PixelImage(RingSize, RingSize * 2 / 3);
            Rgba bright = new Rgba(255, 255, 255), pale = new Rgba(196, 226, 255), dark = new Rgba(58, 92, 150);
            float cx = (RingSize - 1) / 2f, cy = (RingSize * 2 / 3 - 1) / 2f;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    float dx = (x - cx) / cx, dy = (y - cy) / cy, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    double turn = Math.Atan2(dy, dx) / (Math.PI * 2) * 4 + frame / 8.0;
                    double part = turn - Math.Floor(turn);
                    if (d is > 0.9f and <= 1f && part < 0.72) image[x, y] = part > 0.6 ? bright : pale;
                    else if (d is > 0.84f and <= 0.9f && part < 0.72) image[x, y] = dark;
                    else if (d is > 0.7f and <= 0.74f && ((x ^ y) & 1) == 0) image[x, y] = pale;
                }
            return image;
        }
    }
}
