using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The artillerist's guns (Docs/ClassW3/artillery.md): each kind is built once out of iron rods, tubes, plates and
    // wheels standing in the round, then seen from where the player looks down, so a gun turns through sixteen ways,
    // folds open as it is set up and has its barrel thrown back as it fires, all from the one model. Forward is where it
    // aims; its feet stay where they were put while the head turns.
    static class TurretArt
    {
        public const int Turns = 16, OpenSteps = 4, RecoilSteps = 3;
        public const int Gun = 0, Mortar = 1, Scatter = 2, Siege = 3, Small = 4;

        // Which fork a gun was made with: the first two change its shape (World.TurretLook), the third its charge.
        public const int Plain = 0, Twin = 1, Long = 2, Charged = 3;

        static readonly Ramp Iron = new Ramp(Rgba.Hex("#AEB8C4"), Rgba.Hex("#6E7886"), Rgba.Hex("#474E5C"), Rgba.Hex("#2E323E"));
        static readonly Ramp Brass = new Ramp(Rgba.Hex("#FFE79A"), Rgba.Hex("#D9A23C"), Rgba.Hex("#9C6A26"), Rgba.Hex("#5E3C1C"));
        static readonly Ramp Copper = new Ramp(Rgba.Hex("#F0AE7C"), Rgba.Hex("#BE6E42"), Rgba.Hex("#84462C"), Rgba.Hex("#502A20"));
        static readonly Ramp Timber = new Ramp(Rgba.Hex("#C08A58"), Rgba.Hex("#8C5C38"), Rgba.Hex("#603C28"), Rgba.Hex("#3E261E"));
        static readonly Ramp Hot = new Ramp(Rgba.Hex("#FFF6C8"), Rgba.Hex("#FFC24A"), Rgba.Hex("#F08428"), Rgba.Hex("#A8481C"));
        static readonly Ramp Frost = new Ramp(Rgba.Hex("#F2FCFF"), Rgba.Hex("#A8DCF2"), Rgba.Hex("#6AA6CE"), Rgba.Hex("#3E6A98"));
        // What tells a kind at a glance whichever way it is turned: the plain gun's bright ash legs, the small gun's pale plate.
        static readonly Ramp Ash = new Ramp(Rgba.Hex("#E8B67C"), Rgba.Hex("#BE8450"), Rgba.Hex("#885634"), Rgba.Hex("#4E3222"));
        static readonly Ramp Ember = new Ramp(Rgba.Hex("#FFD08A"), Rgba.Hex("#FF9434"), Rgba.Hex("#DA6420"), Rgba.Hex("#8C3A18"));
        // (A battery's plates: light enough to count four of them, not so light that they are all one sees.)
        static readonly Ramp Slab = new Ramp(Rgba.Hex("#A9B4C2"), Rgba.Hex("#8590A0"), Rgba.Hex("#626D7D"), Rgba.Hex("#434B59"));
        static readonly Ramp Pale = new Ramp(Rgba.Hex("#E6EBF0"), Rgba.Hex("#B4BECA"), Rgba.Hex("#7C8796"), Rgba.Hex("#4A5260"));
        static readonly Rgba Bore = Rgba.Hex("#14121A");
        static readonly Rgba Edge = Rgba.Hex("#1C1822");

        // How the ground is looked down on: a step toward the player is this much down the picture, a step up this much up.
        const float Flat = 0.62f, Tall = 0.84f;

        // The picture's size and where its foot stands in it, by kind.
        public static (int W, int H, int X, int Y) Frame(int kind) => kind switch
        {
            Mortar => (44, 44, 22, 29),
            Scatter => (44, 40, 22, 25),
            Siege => (104, 96, 52, 60),
            Small => (36, 38, 18, 25),
            _ => (54, 48, 27, 30),
        };

        // Where a shot leaves it, in pixels from its foot, up being up.
        public static (float X, float Y) Muzzle(int kind, int turn, int look = Plain)
        {
            var (f, u) = kind switch
            {
                Mortar => (7f, 17f),
                Scatter => (13f, 8.5f),
                Siege => (32f, 31f),
                Small => (11f, 13.5f),
                _ => (look == Long ? 24f : 20.5f, 13.5f),
            };
            double a = turn * Math.PI * 2 / Turns;
            return ((float)Math.Cos(a) * f, (float)Math.Sin(a) * f * Flat + u * Tall);
        }

        // The way a gun looks, 0 to 15, counted up from the right and on by way of up.
        public static int TurnOf(float x, float y)
        {
            int turn = (int)Math.Round(Math.Atan2(y, x) / (Math.PI * 2) * Turns);
            return (turn % Turns + Turns) % Turns;
        }

        // One gun. recoil: 0 at rest, 1 thrown right back, 2 coming home. open: 0 a folded kit, 3 stood. fed: 0 no, else
        // which beat of its lit belt. supplied: a gilt edge round it. dark: without its shadow, for one in the air.
        public static PixelImage Draw(int kind, int turn, int recoil, int open, int look, int fed, bool supplied, bool shadow = true)
        {
            var (w, h, x, y) = Frame(kind);
            var bench = new Bench(w - 2, h - 2, x - 1, y - 1, turn * Math.PI * 2 / Turns);
            float o = open / (float)(OpenSteps - 1), k = recoil == 1 ? 1 : recoil == 2 ? 0.45f : 0;
            switch (kind)
            {
                case Mortar: BuildMortar(bench, o, k, look, fed); break;
                case Scatter: BuildScatter(bench, o, k, look, fed); break;
                case Siege: BuildSiege(bench, o, k, fed); break;
                case Small: BuildSmall(bench, o, k, fed); break;
                default: BuildGun(bench, o, k, look, fed); break;
            }
            var image = bench.Finish(supplied ? Hot.Shade : Edge);
            return shadow ? Shaded(image, kind, x, y, 0.55f + 0.45f * o) : image;
        }

        // The shadow alone, for one that is in the air.
        public static PixelImage Shadow(int kind)
        {
            var (w, h, x, y) = Frame(kind);
            return Shaded(new PixelImage(w, h), kind, x, y, 0.8f);
        }

        static PixelImage Shaded(PixelImage over, int kind, int cx, int cy, float wide)
        {
            float rx = (kind == Siege ? 27 : kind == Gun ? 13 : kind == Small ? 10 : 12) * wide, ry = rx * 0.55f;
            for (int y = 0; y < over.Height; y++)
                for (int x = 0; x < over.Width; x++)
                {
                    float dx = (x - cx - 1.5f) / rx, dy = (y - cy - 1) / ry, r = dx * dx + dy * dy;
                    if (r <= 1 && over[x, y].A == 0) over[x, y] = new Rgba(12, 10, 18, r > 0.72f ? 60 : 105);
                }
            return over;
        }

        // ---- the models. f forward, s to its left, u up, in pixels; W: from its foot by the compass, not turning ----

        // 기관포: four bright wooden legs thrown out in an X, a small toothed turntable, a slit shield, a drum of rounds at its
        // side and a barrel long and thin enough to be told from every other gun's.
        static void BuildGun(Bench b, float o, float k, int look, int fed)
        {
            float up = 4 + 6 * o;
            for (int i = 0; i < 4; i++)
            {
                float a = 40 + i * 90 + (i % 2) * 10;
                var foot = b.W(a, 3 + 10 * o, 0.4f);
                b.Rod(b.W(a, 1, up - 1), foot, 1.5f, 1.3f, Ash);
                b.Ball(foot, 1.5f, Iron);
            }
            b.Rod(b.P(0, 0, 1.5f), b.P(0, 0, up), 1.6f, 2, Iron);
            b.Gear(b.P(0, 0, up), 3.6f, 8, Brass);
            float z = up + 3.2f, back = k * 4;
            // The drum and its belt.
            b.Rod(b.P(-3, -5.5f, z - 0.5f), b.P(2.5f, -5.5f, z - 0.5f), 3.1f, 3.1f, Brass, u => u > 0.42f && u < 0.58f ? Iron : null);
            for (int i = 0; i < 4; i++) b.Ball(b.P(0, -4.6f + i * 1.2f, z + 2.6f + (i == 1 || i == 2 ? 0.8f : 0)), 1.2f, fed > 0 && (i + fed) % 2 == 0 ? Hot : Brass);
            // The receiver, its crank behind.
            b.Rod(b.P(-6 - back * 0.4f, 0, z), b.P(3, 0, z), 2.6f, 2.9f, Iron, u => u > 0.55f && u < 0.68f ? Brass : null);
            b.Ball(b.P(-6.5f - back * 0.4f, 0, z), 2, Brass);
            b.Rod(b.P(-6, 2, z), b.P(-6, 4.4f, z), 0.7f, 0.7f, Iron);
            b.Rod(b.P(-6, 4.4f, z), b.P(-8.5f, 4.4f, z + 1), 0.9f, 0.9f, Timber);
            float reach = (look == Long ? 24.5f : 20.5f) * (0.35f + 0.65f * o);
            void Barrel(float s, float lift, float r) =>
                b.Rod(b.P(2 - back, s, z + lift), b.P(reach - back, s, z + lift + reach * 0.06f), r, r, Iron,
                    u => u > 0.9f || u > 0.44f && u < 0.5f || look == Long && u > 0.64f && u < 0.69f ? Brass : null, true);
            if (look == Twin)
            {
                Barrel(-1.9f, 0.4f, 1.2f);
                Barrel(1.9f, 0.4f, 1.2f);
            }
            else Barrel(0, 0, look == Long ? 1.5f : 1.3f);
            if (look == Long)
            {
                // A brace under the long barrel and a sight along it.
                b.Rod(b.P(4, 0, up + 0.5f), b.P(12 * o, 0, z - 0.6f), 0.8f, 0.8f, Brass);
                b.Rod(b.P(-3, 0, z + 4), b.P(4, 0, z + 4), 1, 1, Brass);
            }
            // The shield, in two leaves either side of the slit.
            if (o > 0.5f)
                foreach (int side in new[] { -1, 1 })
                {
                    float lean = 1.5f;
                    b.Plate(Iron, Brass, b.P(4.5f, side * 1.4f, z - 4), b.P(4.5f - lean, side * 5.4f, z - 3), b.P(3.5f - lean, side * 5, z + 2.2f), b.P(3.5f, side * 1.4f, z + 4));
                }
        }

        // 박격포: a wide round plate on the ground, two cheeks and a stubby fat tube looking at the sky.
        static void BuildMortar(Bench b, float o, float k, int look, int fed)
        {
            b.Gear(b.P(0, 0, 0.8f), 9.5f * (0.6f + 0.4f * o), 12, Iron);
            b.Gear(b.P(0, 0, 1.6f), 6.2f, 0, Brass);
            // Shells stood ready by it, lit as it is fed.
            for (int i = 0; i < 3; i++)
            {
                var foot = b.W(200 + i * 24, 11.5f, 0);
                var top = new V3(foot.X, foot.Y, 4.2f * o + 0.5f);
                b.Rod(foot, top, 1.5f, 1.5f, Brass);
                b.Ball(new V3(top.X, top.Y, top.Z + 1), 1.4f, fed > 0 && (i + fed) % 2 == 0 ? Hot : Iron);
            }
            float tilt = (float)Math.PI / 180 * (34 + 28 * o), cos = (float)Math.Cos(tilt), sin = (float)Math.Sin(tilt), slide = k * 4.5f;
            foreach (int side in new[] { -1, 1 })
            {
                float s = side * (look == Twin ? 6.6f : 5);
                b.Plate(Iron, Brass, b.P(-5, s, 1), b.P(5, s, 1), b.P(2.6f, s, 8 * (0.4f + 0.6f * o)), b.P(-1.5f, s, 9 * (0.4f + 0.6f * o)));
                b.Ball(b.P(0.6f, s + side * 0.8f, 6.4f * (0.4f + 0.6f * o)), 1.5f, Brass);
                b.Rod(b.P(8 * o, side * 3, 1), b.P(5 * cos + 1, side * 2, 5 * sin + 3), 1, 1, Brass);
            }
            void Tube(float s, float r)
            {
                var foot = b.P(-3.5f - slide * cos, s, 3 - slide * sin * 0.5f);
                var mouth = b.P(-3.5f + (15.5f - slide) * cos, s, 3 + (15.5f - slide) * sin);
                b.Ball(foot, r + 0.4f, Iron);
                b.Rod(foot, mouth, r, r + 0.5f, Iron, u => u > 0.9f || u > 0.2f && u < 0.28f ? Brass : u > 0.55f && u < 0.66f ? (look == Charged ? Hot : Brass) : null, true, look == Charged ? Hot.Shade : (Rgba?)null);
            }
            if (look == Twin)
            {
                Tube(-3.1f, 2.9f);
                Tube(3.1f, 2.9f);
            }
            else Tube(0, 4);
        }

        // 산탄 포탑: low on four bent legs like a crab, a wide copper magazine across its
        // back and a flared mouth in front with a hot orange lip, both past its sides so they show from any way.
        static void BuildScatter(Bench b, float o, float k, int look, int fed)
        {
            float up = 3 + 4 * o, back = k * 3;
            for (int i = 0; i < 4; i++)
            {
                float a = 45 + i * 90;
                var knee = b.W(a, 4 + 5.5f * o, up + 1.8f * o);
                var foot = b.W(a, 4 + 8 * o, 0.3f);
                b.Rod(b.W(a, 2.5f, up - 0.5f), knee, 1.5f, 1.4f, Iron);
                b.Rod(knee, foot, 1.4f, 0.9f, Iron);
                b.Ball(knee, 1.7f, Brass);
            }
            b.Ball(b.P(-0.5f - back * 0.5f, 0, up + 0.8f), 5, Iron);
            b.Gear(b.P(0, 0, up - 1), 5.6f, 0, Brass);
            b.Ball(b.P(-0.5f - back * 0.5f, 0, up + 4.4f), 2, Brass);
            var kettle = look == Charged ? Frost : Copper;
            b.Rod(b.P(-6 - back * 0.5f, -4 - 3.6f * o, up + 2), b.P(-6 - back * 0.5f, 4 + 3.6f * o, up + 2), 2.9f, 2.9f, kettle, u => u < 0.1f || u > 0.9f || u > 0.46f && u < 0.54f ? Brass : null);
            if (fed > 0)
                for (int i = 0; i < 3; i++) b.Ball(b.P(-6 - back * 0.5f, -4.4f + i * 4.4f, up + 5), 1.1f, (i + fed) % 2 == 0 ? Hot : Brass);
            var lip = look == Charged ? Frost : Ember;
            void Horn(float off, float r)
            {
                double a = off * Math.PI / 180;
                float f = (float)Math.Cos(a), s = (float)Math.Sin(a), far = 6 + 7.5f * o - back;
                b.Rod(b.P(3 * f - back, 3 * s, up + 1), b.P(6 * f - back, 6 * s, up + 1.2f), r * 0.55f, r * 0.55f, Iron);
                b.Rod(b.P(6 * f - back, 6 * s, up + 1.2f), b.P(far * f, far * s, up + 1.8f), r * 0.5f, r, Brass, u => u > 0.68f ? lip : null, true);
            }
            if (look == Twin || look == Long)
                foreach (int off in new[] { -44, 44, 0 }) Horn(off, 3.6f);
            else Horn(0, 5.8f);
        }

        // 공성포: a great barrel ringed with brass on a toothed turntable, wheels at its sides, a crane with the next shell.
        static void BuildSiege(Bench b, float o, float k, int fed)
        {
            b.Gear(b.P(0, 0, 1), 23, 28, Iron);
            b.Gear(b.P(0, 0, 2.2f), 19, 0, Brass);
            b.Gear(b.P(0, 0, 2.8f), 17.4f, 0, Iron);
            for (int i = 0; i < 8; i++) b.Ball(b.W(22.5f + i * 45, 20.8f, 2.4f), 1.3f, Brass);
            float z = 7 + 13 * o, back = k * 8;
            // The crane behind, the next shell on its hook.
            var post = b.P(-15, 9, 2);
            var head = b.P(-15, 9, 6 + 25 * o);
            b.Rod(post, head, 1.5f, 1.3f, Timber);
            var hook = b.P(-15 + 1, 9 - 8 * o, 6 + 25 * o);
            b.Rod(head, hook, 1.2f, 1, Timber);
            b.Ball(head, 1.8f, Brass);
            if (k < 0.9f)
            {
                var low = new V3(hook.X, hook.Y, hook.Z - 5);
                b.Rod(hook, low, 0.5f, 0.5f, Iron);
                b.Rod(new V3(low.X, low.Y, low.Z - 5), low, 2.8f, 1.4f, fed > 0 ? Hot : Brass);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float s = side * 8.6f;
                b.Plate(Iron, Brass, b.P(-13, s, 3), b.P(11, s, 3), b.P(6, s, z + 2.5f), b.P(-3, s, z + 3), b.P(-11, s, z - 7 * o));
                b.Wheel(b.P(-2, side * 12, 9.5f), 9.2f, Timber, Brass);
                b.Ball(b.P(1, side * 9.6f, z), 2.6f, Brass);
                // The two brass cylinders that take the kick.
                b.Rod(b.P(-6 - back * 0.6f, side * 4, z - 6.5f), b.P(17, side * 4, z - 1.5f), 1.9f, 1.6f, Brass);
            }
            float rise = 0.33f * o, reach = 20 + 14 * o;
            V3 Along(float f) => b.P((f - back) * (1 - rise * 0.15f), 0, z + (f - back) * rise);
            b.Ball(Along(-13.5f), 6.6f, Iron);
            b.Ball(Along(-20), 2.4f, Brass);
            b.Rod(Along(-13), Along(2), 7.6f, 7.2f, Iron, u => u < 0.12f || u > 0.86f ? Brass : null);
            b.Rod(Along(2), Along(reach - 5), 6.2f, 5.2f, Iron, u => u > 0.42f && u < 0.55f ? Brass : null);
            b.Rod(Along(reach - 6), Along(reach), 5.4f, 6.6f, Brass, u => u > 0.35f && u < 0.7f ? Iron : null, true, k > 0 ? Hot.Shade : (Rgba?)null);
        }

        // 포대 전개's: a crate whose pale sides have dropped open into a square plate, a short gun risen out of it on crossed arms.
        static void BuildSmall(Bench b, float o, float k, int fed)
        {
            float up = 3 + 5.5f * o, back = k * 3;
            // The crate: four sides, let down flat as it opens.
            for (int i = 0; i < 4; i++)
            {
                float a = 45 + i * 90;
                V3 Side(float along, float outward, float high)
                {
                    double way = (a + 45) * Math.PI / 180;
                    return new V3((float)(Math.Cos(way) * outward - Math.Sin(way) * along), (float)(Math.Sin(way) * outward + Math.Cos(way) * along), high);
                }
                float fall = o * 4.2f, stand = 5.5f * (1 - o) + 0.7f;
                b.Plate(Slab, Iron, Side(-4.4f, 4.4f, 0.4f), Side(4.4f, 4.4f, 0.4f), Side(4.2f, 4.4f + fall, stand), Side(-4.2f, 4.4f + fall, stand));
            }
            float half = 4.2f + 4.4f * o;
            b.Plate(Slab, Iron, new V3(-half, -half, 0.8f), new V3(half, -half, 0.8f), new V3(half, half, 0.8f), new V3(-half, half, 0.8f));
            // A bolt shining at each corner keeps the square to be seen.
            for (int i = 0; i < 4; i++) b.Ball(new V3((i % 2 == 0 ? -1 : 1) * (half - 1.3f), (i < 2 ? -1 : 1) * (half - 1.3f), 1.2f), 1.1f, Pale);
            foreach (int side in new[] { -1, 1 })
            {
                b.Rod(b.P(-3, side * 2, 1), b.P(3, side * 2, up), 0.9f, 0.9f, Iron);
                b.Rod(b.P(3, side * 2, 1), b.P(-3, side * 2, up), 0.9f, 0.9f, Brass);
            }
            b.Gear(b.P(0, 0, up), 3.6f, 8, Brass);
            float z = up + 3;
            b.Ball(b.P(-4 - back, 0, z), 2.9f, Iron);
            b.Rod(b.P(-4 - back, 0, z), b.P((3 + 7.5f * o) - back, 0, z + 1), 3, 2.2f, Iron, u => u > 0.86f || u > 0.28f && u < 0.42f ? Brass : null, true);
            // The gilt mark that goes round with it, out in front over its plate: which way each of the four is looking.
            b.Ball(b.P(6.6f * o, 0, 1.4f), 1.5f, Hot);
            b.Rod(b.P(1.5f, 0, 1.3f), b.P(6 * o, 0, 1.3f), 0.8f, 0.8f, Brass);
            // A clip of rounds stood on it.
            for (int i = 0; i < 3; i++) b.Ball(b.P(-3 + i * 1.6f - back, 0, z + 3.6f), 1.1f, fed > 0 && (i + fed) % 2 == 0 ? Hot : Brass);
        }

        public const int CrateW = 38, CrateH = 34, CrateX = 19, CrateY = 23;

        // 보급 상자: a long chest with its lid thrown back and shells stood in it. blast: packed with powder to go up when it is
        // done, a fuse smouldering over its side. open: 0 shut to 3 thrown wide. beat: which shells catch the light, 0 to 3.
        public static PixelImage Crate(bool blast, int open, int beat)
        {
            var b = new Bench(CrateW - 2, CrateH - 2, CrateX - 1, CrateY - 1, 0);
            float o = open / 3f;
            const float X = 9.5f, Y = 5.2f, High = 7.5f;
            var trim = blast ? Hot : Brass;
            // Its back, its two ends and its front, planked.
            b.Plate(Timber, Iron, new V3(-X, Y, 0.4f), new V3(X, Y, 0.4f), new V3(X, Y, High), new V3(-X, Y, High));
            b.Plate(Timber, Iron, new V3(-X, -Y, 0.4f), new V3(X, -Y, 0.4f), new V3(X, -Y, High), new V3(-X, -Y, High));
            foreach (int side in new[] { -1, 1 })
            {
                b.Rod(new V3(side * 6, -Y - 0.6f, 0.6f), new V3(side * 6, -Y - 0.6f, High), 0.9f, 0.9f, trim);
                b.Ball(new V3(side * (X + 0.8f), 0, 4.5f), 1.4f, Brass);
            }
            // Bound at its corners in metal, a hasp on its front that hangs down once it is thrown open.
            foreach (int side in new[] { -1, 1 })
            {
                b.Rod(new V3(side * X, -Y - 0.4f, 0.4f), new V3(side * X, -Y - 0.4f, High + 0.3f), 1.1f, 1.1f, Pale);
                b.Rod(new V3(side * X, Y, 0.4f), new V3(side * X, Y, High + 0.3f), 1, 1, Pale);
                b.Ball(new V3(side * X, -Y - 0.6f, High + 0.3f), 1.4f, Brass);
            }
            b.Rod(new V3(-X, -Y - 0.3f, High + 0.3f), new V3(X, -Y - 0.3f, High + 0.3f), 0.7f, 0.7f, trim);
            b.Rod(new V3(0, -Y - 0.8f, High + 1.5f * (1 - o)), new V3(0, -Y - 1, High - 2.2f - 1.4f * o), 1.2f, 1, Pale);
            b.Rod(new V3(-X, -Y - 0.5f, 3.8f), new V3(X, -Y - 0.5f, 3.8f), 0.5f, 0.5f, Iron);
            if (blast)
            {
                // A stencilled spark on its front, kegs of powder in it for shells.
                b.Ball(new V3(0, -Y - 1, 4), 2.1f, Hot);
                b.Ball(new V3(0, -Y - 2.2f, 4), 1, Iron);
            }
            else b.Rod(new V3(-2.2f, -Y - 1, 4), new V3(2.6f, -Y - 1, 4), 1.4f, 0.6f, Brass);
            // The lid, swung up and back on its hinge.
            double swing = Math.PI * 0.62 * o;
            float ly = -(float)Math.Cos(swing) * 2 * Y, lz = (float)Math.Sin(swing) * 2 * Y;
            b.Plate(o > 0.5f ? Ash : Timber, trim, new V3(-X, Y, High + 0.6f), new V3(X, Y, High + 0.6f), new V3(X, Y + ly, High + 0.6f + lz), new V3(-X, Y + ly, High + 0.6f + lz));
            foreach (int side in new[] { -1, 1 })
                b.Rod(new V3(side * 5.5f, Y - 0.3f, High + 0.9f), new V3(side * 5.5f, Y + ly - 0.3f, High + 0.9f + lz), 0.7f, 0.7f, Pale);
            if (o > 0.4f)
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -7 + i * 3.5f, y = 2.4f - row * 4.2f;
                        bool lit = (i + row * 2) % 4 == beat;
                        b.Rod(new V3(x, y, 2), new V3(x, y, High + 1.5f), 1.6f, 1.6f, blast ? Copper : lit ? Hot : Brass);
                        b.Ball(new V3(x, y, High + 2.6f), 1.35f, blast && lit ? Hot : Iron);
                    }
            var image = b.Finish(Edge);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    float dx = (x - CrateX - 1.5f) / 14, dy = (y - CrateY) / 6f, r = dx * dx + dy * dy;
                    if (r <= 1 && image[x, y].A == 0) image[x, y] = new Rgba(12, 10, 18, r > 0.72f ? 60 : 105);
                }
            return image;
        }

        readonly struct V3
        {
            public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
            public readonly float X, Y, Z;
        }

        // Where the pieces are put together: every pixel keeps the nearest piece.
        sealed class Bench
        {
            readonly PixelImage _image;
            readonly float[,] _near;
            readonly int[,] _piece;
            readonly int _ox, _oy;
            readonly float _cos, _sin;
            int _count;

            public Bench(int w, int h, int x, int y, double turn)
            {
                _image = new PixelImage(w, h);
                _near = new float[w, h];
                _piece = new int[w, h];
                for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) _near[i, j] = float.MinValue;
                _ox = x;
                _oy = y;
                _cos = (float)Math.Cos(turn);
                _sin = (float)Math.Sin(turn);
            }

            public V3 P(float f, float s, float u) => new V3(f * _cos - s * _sin, f * _sin + s * _cos, u);

            public V3 W(float degrees, float far, float u) => new V3((float)Math.Cos(degrees * Math.PI / 180) * far, (float)Math.Sin(degrees * Math.PI / 180) * far, u);

            // To the picture: across, down it, and how near.
            static V3 See(V3 p) => new V3(p.X, -p.Y * Flat - p.Z * Tall, -p.Y * Tall + p.Z * Flat);

            void Set(float x, float y, float near, Rgba colour)
            {
                int px = (int)Math.Floor(_ox + x + 0.5f), py = (int)Math.Floor(_oy + y + 0.5f);
                if (!_image.Inside(px, py) || _near[px, py] >= near) return;
                _near[px, py] = near;
                _piece[px, py] = _count;
                _image[px, py] = colour;
            }

            // The light comes from the upper left, a little toward the player.
            static Rgba Lit(Ramp ramp, float nx, float ny, float nz)
            {
                float v = -0.5f * nx - 0.66f * ny + 0.56f * nz;
                return v > 0.84f ? ramp.Light : v > 0.4f ? ramp.Main : v > -0.02f ? ramp.Shade : ramp.Dark;
            }

            public void Ball(V3 at, float r, Ramp ramp)
            {
                _count++;
                var c = See(at);
                for (float y = -r; y <= r; y += 0.5f)
                    for (float x = -r; x <= r; x += 0.5f)
                    {
                        float left = r * r - x * x - y * y;
                        if (left < 0) continue;
                        float n = (float)Math.Sqrt(left);
                        Set(c.X + x, c.Y + y, c.Z + n, Lit(ramp, x / r, y / r, n / r));
                    }
            }

            // A tube, ra thick at a and rb at b. band says another metal for a stretch of it; mouth: hollow at b.
            public void Rod(V3 a, V3 b, float ra, float rb, Ramp ramp, Func<float, Ramp?> band = null, bool mouth = false, Rgba? inside = null)
            {
                _count++;
                V3 p = See(a), q = See(b);
                float dx = q.X - p.X, dy = q.Y - p.Y, dz = q.Z - p.Z, length = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (length < 0.01f) return;
                float ax = dx / length, ay = dy / length, az = dz / length;
                int steps = Math.Max(2, (int)(length * 2.5f));
                for (int i = 0; i <= steps; i++)
                {
                    float u = i / (float)steps, r = ra + (rb - ra) * u, cx = p.X + dx * u, cy = p.Y + dy * u, cz = p.Z + dz * u;
                    var other = band?.Invoke(u);
                    var metal = other ?? ramp;
                    if (other != null) r += 0.45f;
                    // Round the tube at this step: the ring of points square to its length.
                    Around(ax, ay, az, out var e, out var g);
                    int round = Math.Max(10, (int)(r * 9));
                    for (int j = 0; j < round; j++)
                    {
                        double t = j * Math.PI * 2 / round;
                        float c = (float)Math.Cos(t), s = (float)Math.Sin(t);
                        float nx = e.X * c + g.X * s, ny = e.Y * c + g.Y * s, nz = e.Z * c + g.Z * s;
                        if (nz < -0.05f) continue;
                        Set(cx + nx * r, cy + ny * r, cz + nz * r, Lit(metal, nx, ny, nz));
                    }
                }
                // Its end: a flat face or the dark of the bore with a lit lip, if it looks at the player at all.
                if (az > 0.02f) Face(q, ax, ay, az, rb + (mouth && band != null ? 0.45f : 0), mouth, band?.Invoke(1) ?? ramp, inside ?? Bore);
                else if (az < -0.02f) Face(p, -ax, -ay, -az, ra, false, band?.Invoke(0) ?? ramp, Bore);
            }

            void Face(V3 c, float ax, float ay, float az, float r, bool hollow, Ramp ramp, Rgba inside)
            {
                Around(ax, ay, az, out var e, out var g);
                for (float d = 0; d <= r; d += 0.4f)
                {
                    int round = Math.Max(1, (int)(d * 9));
                    for (int j = 0; j < round; j++)
                    {
                        double t = j * Math.PI * 2 / round;
                        float s = (float)Math.Sin(t) * d, o = (float)Math.Cos(t) * d;
                        bool bore = hollow && d < r - Math.Max(0.9f, r * 0.26f);
                        Set(c.X + e.X * o + g.X * s, c.Y + e.Y * o + g.Y * s, c.Z + e.Z * o + g.Z * s + 0.3f,
                            bore ? (r > 3 && s > r * 0.3f ? inside.Mix(ramp.Dark, 0.5f) : inside) : hollow ? (s < 0 ? ramp.Light : ramp.Main) : Lit(ramp, ax, ay, az));
                    }
                }
            }

            static void Around(float ax, float ay, float az, out V3 e, out V3 g)
            {
                // Two ways square to the length and to each other.
                float bx, by, bz;
                if (Math.Abs(az) < 0.9f) { bx = ay; by = -ax; bz = 0; }
                else { bx = 0; by = az; bz = -ay; }
                float l = (float)Math.Sqrt(bx * bx + by * by + bz * bz);
                e = new V3(bx / l, by / l, bz / l);
                g = new V3(ay * e.Z - az * e.Y, az * e.X - ax * e.Z, ax * e.Y - ay * e.X);
            }

            // A flat many-sided plate, its edge in another metal.
            public void Plate(Ramp ramp, Ramp rim, params V3[] corners)
            {
                _count++;
                var seen = new V3[corners.Length];
                for (int i = 0; i < corners.Length; i++) seen[i] = See(corners[i]);
                V3 a = seen[0], b = seen[1], d = seen[seen.Length - 1];
                float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = d.X - a.X, vy = d.Y - a.Y, vz = d.Z - a.Z;
                float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (l < 0.001f) return;
                if (nz < 0) l = -l;
                nx /= l;
                ny /= l;
                nz /= l;
                float x0 = float.MaxValue, x1 = float.MinValue, y0 = x0, y1 = x1;
                foreach (var p in seen)
                {
                    x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y);
                }
                // Seen on its edge it is still a line.
                for (int i = 0; i < seen.Length; i++)
                {
                    V3 p = seen[i], q = seen[(i + 1) % seen.Length];
                    int steps = Math.Max(1, (int)(Math.Max(Math.Abs(q.X - p.X), Math.Abs(q.Y - p.Y)) * 2));
                    for (int j = 0; j <= steps; j++)
                    {
                        float u = j / (float)steps;
                        Set(p.X + (q.X - p.X) * u, p.Y + (q.Y - p.Y) * u, p.Z + (q.Z - p.Z) * u + 0.4f, Lit(rim, nx, ny, nz));
                    }
                }
                if (nz < 0.05f) return;
                var face = Lit(ramp, nx, ny, nz);
                for (float y = y0; y <= y1; y += 0.5f)
                    for (float x = x0; x <= x1; x += 0.5f)
                    {
                        bool inside = false;
                        for (int i = 0, j = seen.Length - 1; i < seen.Length; j = i++)
                            if (seen[i].Y > y != seen[j].Y > y && x < (seen[j].X - seen[i].X) * (y - seen[i].Y) / (seen[j].Y - seen[i].Y) + seen[i].X) inside = !inside;
                        if (inside) Set(x, y, a.Z - (nx * (x - a.X) + ny * (y - a.Y)) / nz, face);
                    }
            }

            // A wheel lying flat, toothed if it has teeth.
            public void Gear(V3 at, float r, int teeth, Ramp ramp)
            {
                _count++;
                var c = See(at);
                for (float y = -r - 1.5f; y <= r + 1.5f; y += 0.5f)
                    for (float x = -r - 1.5f; x <= r + 1.5f; x += 0.5f)
                    {
                        float d = (float)Math.Sqrt(x * x + y * y);
                        double a = Math.Atan2(y, x) - Math.Atan2(_sin, _cos);
                        float edge = r + (teeth > 0 && Math.Cos(a * teeth) > 0 ? 1.2f : 0);
                        if (d > edge) continue;
                        var colour = d > r - 1.1f ? (x - y < 0 ? ramp.Light : ramp.Main) : d > r * 0.6f ? ramp.Main : ramp.Shade;
                        var p = See(new V3(at.X + x, at.Y + y, at.Z));
                        Set(p.X, p.Y, p.Z, colour);
                        // How thick it is, below its near edge.
                        if (y < 0 && d > edge - 1.2f) Set(p.X, p.Y + 1, p.Z - 0.8f, ramp.Dark);
                    }
            }

            // A wheel stood on its edge beside the gun, rolling the way the gun looks.
            public void Wheel(V3 at, float r, Ramp wood, Ramp tyre)
            {
                _count++;
                for (float d = 0; d <= r; d += 0.4f)
                {
                    int round = Math.Max(1, (int)(d * 9));
                    for (int j = 0; j < round; j++)
                    {
                        double t = j * Math.PI * 2 / round;
                        bool hub = d < r * 0.24f, rim = d > r * 0.76f, spoke = Math.Abs(Math.Sin(t * 4)) < 0.9f / Math.Max(1, d) * 1.6f;
                        if (!hub && !rim && !spoke) continue;
                        float f = (float)Math.Cos(t) * d, u = (float)Math.Sin(t) * d;
                        var p = See(new V3(at.X + f * _cos, at.Y + f * _sin, at.Z + u));
                        var ramp = hub || d > r * 0.9f ? tyre : wood;
                        Set(p.X, p.Y, p.Z, u > d * 0.5f ? ramp.Light : u > -d * 0.4f ? ramp.Main : ramp.Shade);
                    }
                }
            }

            // A dark line where one piece stands before another, then one round it all.
            public PixelImage Finish(Rgba outline)
            {
                int w = _image.Width, h = _image.Height;
                var lines = new List<(int X, int Y)>();
                for (int y = 1; y < h - 1; y++)
                    for (int x = 1; x < w - 1; x++)
                    {
                        if (_piece[x, y] == 0) continue;
                        bool Over(int i, int j) => _piece[i, j] != 0 && _piece[i, j] != _piece[x, y] && _near[i, j] > _near[x, y] + 2.6f;
                        if (Over(x - 1, y) || Over(x + 1, y) || Over(x, y - 1) || Over(x, y + 1)) lines.Add((x, y));
                    }
                foreach (var (x, y) in lines) _image[x, y] = _image[x, y].Scale(0.5f);
                return _image.Outlined(outline);
            }
        }
    }
}
