using System;

namespace Game.Client
{
    // Hero Kyle looked at closer (Docs/BossLook.md): the same man in the same clothes, standing the same way, drawn finer.
    // His body is lit as one (BodyFinish) instead of part by part with a black line round each; the sleeves are quilted and
    // stitched, the trousers crease at the knee, the tunic gathers at the belt, the cape is worn at the hem with the gold
    // thread mostly gone from it; and his hair falls in locks over a set, unsmiling face. The poses, the blade's colours and
    // every point other code reads are HeroKyleArt.Body.cs's own. With Traits at None the older picture comes out, dot for dot.
    static partial class HeroKyleArt
    {
        [Flags]
        public enum Trait
        {
            None = 0,
            // One light over the whole of him, soft shade where his parts meet.
            Light = 1,
            // The nicked hem, and an outline dark in the colour of what it goes round.
            Rough = 2,
            // Quilting, creases, stitches, wear.
            Grain = 4,
            // The hair in locks, the narrowed eyes, the set mouth.
            Face = 8,
            // The knees less thrust out before him when he stands.
            Stance = 16,
            All = Light | Rough | Grain | Face | Stance,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        const byte TunicRamp = 0, CapeRamp = 1, LiningRamp = 2, CreamRamp = 3, TrouserRamp = 4, LeatherRamp = 5, SkinRamp = 6;

        static BodyFinish.Grade _grade;

        // Made at the first drawing: the ramps are in another file, and which file's statics come first is not ours to say.
        static BodyFinish.Grade Grades => _grade ??= new BodyFinish.Grade()
            .Add(Tunic, BodyStuff.Cloth).Add(CapeOut, BodyStuff.Cloth).Add(CapeIn, BodyStuff.Cloth).Add(Cream, BodyStuff.Cloth).Add(Trousers, BodyStuff.Cloth)
            .Add(Leather, BodyStuff.Leather).Add(Skin, BodyStuff.Skin).Add(Steel, BodyStuff.Metal).Add(Silver, BodyStuff.Metal);

        static float Worn(float hem, int i, bool torn) => torn ? hem - 0.03f * PixelNoise.Value(i / 3, 5, 71) : hem - 0.055f * PixelNoise.Value(i / 5, 4, 73) * (PixelNoise.Value(i / 11, 6, 73) > 0.4f ? 1 : 0.2f);

        static void Finish(Sheet s)
        {
            var finish = new BodyFinish(s.Image, s.Near, s.Part, s.U, s.V, Grades);
            bool grain = Is(Trait.Grain);
            finish.Light((in BodyFinish.Spot p) => grain ? Wear(p) : 0, part => part == HeadPart || part == BladePart || part == HiltPart, 5.2f);
            if (grain) Thread(s);
        }

        static float Wave(float v) => (float)Math.Sin(v);

        // What each stuff is made like: a tone up or down on the spot.
        static float Wear(in BodyFinish.Spot p)
        {
            float u = p.U, v = p.V;
            switch (p.Part)
            {
                case LegNear:
                case LegFar:
                    if (p.Ramp == TrouserRamp)
                    {
                        // A seam down the outside; the cloth pulled slantwise toward the knee.
                        float crease = Wave(u * 17 + v * 2.4f) * (0.25f + 0.45f * u);
                        return (crease > 0.3f ? 0.4f : crease < -0.36f ? -0.55f : 0) - (Math.Abs(v - 0.42f) < 0.14f ? 0.3f : 0);
                    }
                    if (p.Ramp == CreamRamp) return Math.Abs(v) < 0.16f ? -0.55f : Math.Abs(v) > 0.7f ? -0.35f : 0.1f;
                    // The boot: two straps, and scuffed at the toe.
                    return Math.Abs(u - 0.62f) < 0.07f || Math.Abs(u - 0.86f) < 0.06f ? -0.7f : Math.Abs(u - 0.72f) < 0.05f ? 0.45f : 0;
                case ArmRight:
                case ArmLeft:
                    if (p.Ramp == CreamRamp)
                    {
                        // Quilted: each roll stitched down on the slant.
                        float roll = u * 8 % 1f;
                        return (roll < 0.3f ? 0.35f : roll > 0.75f ? -0.3f : 0) - (Math.Abs(Wave(v * 4.2f + (float)Math.Floor(u * 8) * 1.6f)) < 0.24f ? 0.45f : 0);
                    }
                    if (p.Ramp == LeatherRamp) return Math.Abs(u - 0.55f) < 0.055f || Math.Abs(u - 0.74f) < 0.055f ? -0.8f : Math.Abs(u - 0.64f) < 0.05f ? 0.4f : 0;
                    return p.Ramp == SkinRamp && Math.Abs(v) > 0.2f && Math.Abs(v) < 0.45f ? -0.4f : 0;
                case BodyPart:
                    if (p.Ramp == TunicRamp)
                    {
                        // Gathered under the belt and over it, smooth across the breast.
                        if (v < 0) return Wave(u * 10.5f + v * 0.22f) * 0.7f;
                        float gather = Math.Max(0, 1 - Math.Max(0, v - 3) / 5);
                        return Wave(u * 9 + v * 0.5f) * (0.2f + 0.55f * gather) + (v > 9 && v < 12 && Math.Abs(u) > 0.35f && Math.Abs(u) < 1.1f ? 0.3f : 0);
                    }
                    if (p.Ramp == LeatherRamp && v > 3) return ((int)Math.Floor(u * 9 + 40) & 1) == 0 ? 0.2f : -0.25f;
                    if (p.Ramp == CapeRamp) return Wave(u * 8 + v) * 0.5f;
                    return 0;
                case CapePart:
                {
                    // Under the great folds, the finer ones they break into low down; and places rubbed thin.
                    float fine = Wave(u * 19 + v * 1.8f + 0.6f * Wave(v * 4)) * (0.08f + 0.42f * v);
                    float rubbed = PixelNoise.Value((int)Math.Floor(u * 7 + 20), (int)Math.Floor(v * 9), 77) > 0.88f ? 0.4f : 0;
                    float yoke = v > 0.2f && v < 0.235f ? -0.5f : 0;
                    return fine + rubbed + yoke;
                }
                default:
                    return 0;
            }
        }

        // The gold thread once sewn along the hem of the cape: a stitch left here and there.
        static void Thread(Sheet s)
        {
            var gold = new Rgba(226, 164, 74);
            for (int i = 0; i < s.Part.Length; i++)
            {
                if (s.Part[i] != CapePart || s.V[i] < 0.885f || s.V[i] > 0.925f) continue;
                if (PixelNoise.Value((int)Math.Floor(s.U[i] * 12 + 30), 1, 79) < 0.42f) continue;
                int x = i % Width, y = i / Width;
                var under = s.Image[x, y];
                if (under.R < 60) continue;
                s.Image[x, y] = under.Mix(gold, 0.55f);
            }
        }

        // ---- The head, a picture for each side: h hair, 0 the dark under a lock, k j q skin into shade, b brow, W e the eye,
        // m the mouth, S the scar. ----

        static readonly string[][] Faces =
        {
            new[]
            {
                "......h.......",
                "....hhhhhh....",
                "...hhhhhhhh...",
                "..hhhhhhhhhh..",
                "..hhhhhhhhhhh.",
                ".hhhhhhhhhhhh.",
                ".hhhhhhhhhhhhh",
                ".hhhhhhh0hhhh.",
                ".00bbhkhbb00..",
                "..qWebkbeWq0..",
                "..jkkjkjkSk...",
                "...jkkjkkSj...",
                "...qjmmmjq....",
                "....qqjqq.....",
            },
            new[]
            {
                "......h.......",
                ".....hhhhh....",
                "...hhhhhhhh...",
                "..hhhhhhhhhh..",
                "..hhhhhhhhhhh.",
                ".hhhhhhhhhhhh.",
                "hhhhhhhhhhhhh.",
                ".hhhhhh0hhhhh.",
                ".hhh0hbbhkbb0.",
                "..hh0qWebkeW..",
                "..hqjkkkjkSj..",
                "...qjkkkqkSj..",
                "....qjkmmmq...",
                ".....qqjjq....",
            },
            new[]
            {
                ".....h........",
                "....hhhhh.....",
                "..hhhhhhhh....",
                "..hhhhhhhhhh..",
                ".hhhhhhhhhhhh.",
                "hhhhhhhhhhhhhh",
                ".hhhhhhhhhhhh.",
                ".hhhhhhh0hhh..",
                "..hhhhh0hbbb..",
                "..hh0qqhqWe...",
                "..hh0jq0jkkk..",
                "...hqjjkkkk...",
                "....qjkkkmm...",
                ".....qqjj.....",
            },
            new[]
            {
                ".....hh.......",
                "....hhhhhh....",
                "..hhhhhhhhhh..",
                ".hhhhhhhhhhh..",
                ".hhhhhhhhhhhh.",
                "hhhhhhhhhhhhh.",
                ".hhhhhhhhhhhhh",
                ".hhhhhhhhhhhh.",
                "..hhhhhhhh0hh.",
                "..hhhhhhh0qj0.",
                "...hh0hh00qkk.",
                "...h0hh0qjkk..",
                "....0h0qqj....",
                ".....qqq......",
            },
            new[]
            {
                "......hh......",
                "....hhhhhh....",
                "..hhhhhhhhh...",
                "..hhhhhhhhhh..",
                ".hhhhhhhhhhhh.",
                ".hhhhhhhhhhhhh",
                "hhhhhhhhhhhhh.",
                ".hhhhhhhhhhhh.",
                ".hhhhhhhhhhhh.",
                "..hhhh0hhhhh..",
                "..qhh0hhh0hq..",
                "...h0hh0hh0...",
                "....0hh0h.....",
                ".....qqqq.....",
            },
        };

        // Where on each picture the hair grows out from.
        static readonly (float X, float Y)[] Crowns = { (6.4f, 1.6f), (5.6f, 1.6f), (4.4f, 2.4f), (5.2f, 3.6f), (6.4f, 4.2f) };

        static readonly string[] Locks = { "2A100A", "461C0E", "642C14", "88421E", "B0622E", "D48A4C" };

        static Rgba[] _locks;

        static Rgba HairAt(int side, int x, int y)
        {
            _locks ??= Tones(Locks);
            var (gx, gy) = Crowns[side];
            float dx = x - gx, dy = (y - gy) * 0.9f, far = (float)Math.Sqrt(dx * dx + dy * dy);
            // A lock is a slice out from the crown, curling to one side as it falls: light down its upper edge, a dark parting
            // under it.
            float turn = ((float)Math.Atan2(dy, dx) + far * 0.09f) * 2.1f + 20, at = turn - (float)Math.Floor(turn);
            int lockOf = (int)Math.Floor(turn);
            float tone = 2.3f - (x - 6) * 0.17f - (y - 4) * 0.13f + (PixelNoise.Value(lockOf, side, 83) - 0.5f) * 0.9f;
            if (far > 1.6f) tone += at < 0.24f ? -1.3f : at < 0.62f ? 0.45f : 0;
            // The gloss across the locks where the skull turns up to the light.
            if (Math.Abs(far - 3.6f) < 0.75f && dx < 2.5f && at > 0.24f) tone += 0.75f;
            return _locks[Math.Max(0, Math.Min(5, (int)Math.Floor(tone + 0.5f)))];
        }

        static void Face(Sheet s, int side, V3 at, in Pose p, int phase)
        {
            var rows = Faces[side];
            var (cx, cy, cz) = s.At(at);
            int left = Round(cx) - 7, top = Round(cy) - 8;
            bool grit = p.Grit > 0.5f || phase >= 3, shut = p.Eye < -0.3f, lit = p.Eye > 0.25f;
            var shade = Skin[2].Mix(Skin[1], 0.5f);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char ch = rows[y][x];
                    if (ch == '.') continue;
                    var color = ch switch
                    {
                        'h' => HairAt(side, x, y),
                        '0' => new Rgba(38, 14, 10),
                        'k' => Skin[2],
                        'j' => shade,
                        'q' => Skin[1],
                        'S' => new Rgba(158, 78, 58),
                        'b' => new Rgba(46, 18, 12),
                        'W' => shut ? Skin[1] : lit ? new Rgba(255, 250, 220) : new Rgba(186, 168, 160),
                        'e' => shut ? Skin[0] : lit ? new Rgba(140, 214, 255) : new Rgba(30, 28, 46),
                        'm' => grit ? new Rgba(250, 244, 236) : Skin[0],
                        _ => Skin[2],
                    };
                    s.Put(left + x, top + y, cz + 4.5f + (y > 10 ? -1.5f : 0), color, HeadPart);
                }
        }
    }
}
