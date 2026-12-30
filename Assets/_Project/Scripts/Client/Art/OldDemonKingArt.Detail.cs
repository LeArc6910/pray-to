using System;

namespace Game.Client
{
    // The old demon king looked at closer (Docs/BossLook.md): the same robed king, the same poses, drawn finer. One light
    // falls on the whole of him (BodyFinish); the cloak has weight in its folds, the copper is worked and worn at its
    // edges, the fur stands in tufts, the horns are ridged, the hair falls in strands with a gloss across them, and his
    // gold eyes are small under a drawn brow. His fires, the stones and the lit eye are signs and are left as they were.
    // With Traits at None the older picture comes out, dot for dot.
    static partial class OldDemonKingArt
    {
        [Flags]
        public enum Trait
        {
            None = 0,
            // One light over the whole of him, soft shade where his parts meet.
            Light = 1,
            // Tufts, split ends, a frayed hem, and an outline dark in the colour of what it goes round.
            Rough = 2,
            // Folds, worked copper, strands, ridges.
            Grain = 4,
            // The narrowed eyes, the brow and the closed mouth.
            Face = 8,
            All = Light | Rough | Grain | Face,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        const byte CloakRamp = 0, LiningRamp = 1, GownRamp = 2, FrontRamp = 3, CopperRamp = 4, HornRamp = 5, FurRamp = 6, HairRamp = 7, SkinRamp = 8;

        static BodyFinish.Grade _grade;

        // Made at the first drawing: the ramps are in another file, and which file's statics come first is not ours to say.
        static BodyFinish.Grade Grades => _grade ??= new BodyFinish.Grade()
            .Add(CloakOut, BodyStuff.Cloth).Add(CloakIn, BodyStuff.Cloth).Add(Gown, BodyStuff.Cloth).Add(Front, BodyStuff.Cloth).Add(Copper, BodyStuff.Metal)
            .Add(HornTone, BodyStuff.Horn).Add(Fur, BodyStuff.Fur).Add(Hair, BodyStuff.Hair).Add(Skin, BodyStuff.Skin);

        // The fur ends in points: long and short by turns.
        static float Tuft(float ang, float tuft)
        {
            float at = ang * 5.2f - (float)Math.Floor(ang * 5.2f);
            return tuft * 0.5f + 1.3f * (1 - Math.Abs(at - 0.4f) * 1.8f) * (0.5f + PixelNoise.Value((int)Math.Floor(ang * 5.2f), 3, 57));
        }

        static void Finish(Sheet s)
        {
            bool grain = Is(Trait.Grain);
            new BodyFinish(s.Image, s.Near, s.Part, s.U, s.V, Grades).Light((in BodyFinish.Spot p) => grain ? Wear(p) + Lap(s, p) : 0, part => false, 5.6f, 0.9f);
        }

        // Plate laid over plate: the lower edge of the upper one catches the light, and the one under it is dark along it.
        static float Lap(Sheet s, in BodyFinish.Spot p)
        {
            if (p.Part != PlateRight && p.Part != PlateLeft && p.Part != ArmRight && p.Part != ArmLeft) return 0;
            int i = p.Y * Width + p.X, own = (int)p.U >> 1;
            // The turned-up point grows out of the plate; it lies on nothing.
            if (p.U >= 6) return 0;
            if (p.Y > 0 && s.Part[i - Width] == p.Part && s.U[i - Width] < 6 && (int)s.U[i - Width] >> 1 != own) return -1.1f;
            return p.Y < Height - 1 && s.Part[i + Width] == p.Part && s.U[i + Width] < 6 && (int)s.U[i + Width] >> 1 != own ? 0.7f : 0;
        }

        static float Wave(float v) => (float)Math.Sin(v);

        // What each stuff is made like: a tone up or down on the spot.
        static float Wear(in BodyFinish.Spot p)
        {
            float u = p.U, v = p.V;
            switch (p.Part)
            {
                case GownPart:
                    if (p.Ramp == GownRamp) return Wave(u * 19 + v * 2.6f + 0.5f * Wave(v * 5)) * (0.15f + 0.5f * v);
                    // Down the dark front, a faint woven lozenge.
                    if (p.Ramp == FrontRamp) return Math.Abs(Wave(u * 16) + Wave(v * 34)) < 0.35f ? 0.45f : -0.1f;
                    // The gold edging: small links.
                    return v > 0.9f ? Wave(u * 34) * 0.6f : Wave(v * 74) * 0.45f;
                case CloakPart:
                {
                    if (p.Ramp == CopperRamp) return Wave(v > 0.88f ? u * 58 : v * 88) * 0.5f;
                    // Heavy cloth: under the great folds, narrower ones that begin at the shoulder and spread; a nap that takes the light on the crest.
                    float great = Wave(u * 10 + 1.1f + v * 2.2f), fine = Wave(u * 24 + v * 1.6f + 0.7f * Wave(v * 3.5f));
                    return fine * (0.12f + 0.4f * v) + (great > 0.72f ? 0.45f : great < -0.6f ? -0.3f : 0) + (p.Ramp == CloakRamp ? 0.18f : 0);
                }
                case ArmRight:
                case ArmLeft:
                    if (p.Ramp == GownRamp) return Wave(u * 14 + v * 1.8f) * 0.55f;
                    if (p.Ramp == CopperRamp) return Math.Abs(v) < 0.18f ? 0.4f : Math.Abs(v) > 0.36f && Math.Abs(v) < 0.6f ? -0.3f : 0;
                    return p.Ramp == SkinRamp && u > 4.35f && Math.Abs(Wave(v * 5.2f)) < 0.35f ? -0.55f : 0;
                case PlateRight:
                case PlateLeft:
                    // One ridge along each lame.
                    return u >= 6 ? 0 : Math.Abs(v + 0.15f) < 0.13f ? 0.35f : 0;
                case BodyPart:
                    if (p.Ramp == CopperRamp && v > 2.6f) return Math.Abs(Math.Abs(u) - 0.72f) < 0.09f ? 0.5f : Math.Abs(Math.Abs(u) - 0.92f) < 0.08f ? -0.5f : 0;
                    if (p.Ramp == CopperRamp) return Wave(u * 17) * 0.45f;
                    return p.Ramp == GownRamp ? Wave(v * 1.5f + u) * 0.4f : 0;
                case CollarPart:
                    return p.Ramp == CopperRamp ? Wave(u * 30) * 0.4f : (Math.Abs(Wave(u * 9)) < 0.3f ? -0.4f : 0.1f);
                case FurPart:
                {
                    float at = u * 5.2f - (float)Math.Floor(u * 5.2f);
                    return (at < 0.2f ? -0.7f : at < 0.5f ? 0.6f : 0) + v * 0.12f;
                }
                case HairPart:
                {
                    // Strands, parted here and there down to the dark, and a gloss across them where the head rounds.
                    float strand = Wave(u * 41 + v * 2.2f) * 0.4f, part = Math.Abs(Wave(u * 11.5f + 0.7f + v * 0.9f)) < 0.17f ? -0.85f : 0;
                    float gloss = Math.Abs(v - 0.17f - 0.03f * Wave(u * 13)) < 0.045f ? 0.65f : 0;
                    return strand + part * Math.Min(1, v * 2.5f) + gloss;
                }
                case HeadPart:
                    return p.Ramp == HairRamp ? Wave(u * 2.7f + v * 0.5f) * 0.45f + (v < 5 ? 0.2f : 0) : 0.12f;
                case HornPart:
                    return Wave(u * 74 - v * 0.8f) * (0.75f - 0.35f * u) + (v > 0.55f ? -0.3f : u > 0.82f ? 0.4f : 0);
                case CrownPart:
                    return v < 0.7f ? 0.35f : v < 1.5f ? -0.45f : 0;
                default:
                    return 0;
            }
        }

        // The heads of OldDemonKingArt.Body.cs with the brow drawn down over smaller eyes (e the shade of the lid).
        static readonly string[][] Faces =
        {
            new[]
            {
                "...2333332...",
                "..233323332..",
                ".23332323332.",
                ".23321213332.",
                "2332k212k2332",
                "232bkk2kkb232",
                "232kbbkbbk232",
                "232qeGkGeq232",
                "232kqkkkqk232",
                "2321kkqkk1232",
                "2321qkkkq1232",
                "23321mmmq1232",
                "2.321qkkq12.2",
                "..2.1.qq1.2..",
            },
            new[]
            {
                "....233332...",
                "..2333323332.",
                ".233332321332",
                ".233323212132",
                "233322k21k232",
                "23322kbk2k132",
                "2332kqbbkbb32",
                "2332kqeGkeG2.",
                "23321kkqkkk2.",
                "233211kkkkq2.",
                "233211qkkkk..",
                "2332.1kmmm2..",
                "233.2.1qkq2..",
                ".2..2...qq...",
            },
            new[]
            {
                "...233332....",
                ".2333323332..",
                "233332332332.",
                "2333233232332",
                "2332332321232",
                "2323322321k2.",
                "2332322kbbb..",
                "2323321kqeG..",
                "2332321kkqkk.",
                "233232k1kkkq.",
                "2332322qkkk..",
                "2.323221kmm..",
                "2.32322.qkk..",
                "..2.32...q...",
            },
            new[]
            {
                "...2333332...",
                ".23333233332.",
                "2333323323332",
                "2333233332332",
                "2332333233232",
                "2332333233231",
                "2323323323322",
                "2323323323k2.",
                "2332332323kk.",
                "2323323321qk.",
                "233233233.1k.",
                "232332332....",
                "2323323.2....",
                "2.2332.......",
            },
            new[]
            {
                "...2333332...",
                "..233323332..",
                ".23332323332.",
                "2333233323332",
                "2332333233232",
                "2332333233232",
                "2323323323232",
                "2323323323232",
                "2332332332332",
                "2323323323232",
                "2332332332332",
                "2323323323232",
                "2323323323232",
                ".23.232.23.2.",
            },
        };
    }
}
