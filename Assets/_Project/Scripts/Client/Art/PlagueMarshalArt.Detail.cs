using System;

namespace Game.Client
{
    // The plague marshal looked at closer (Docs/BossLook.md): the same armour full of rats, the same poses, drawn finer.
    // One light falls on the whole of him (BodyFinish) and his plates run into one body instead of being cut out one by
    // one; the brass is hammered, riveted and streaked with rust where the old one was speckled, the helm has its crest and
    // is dinted, the cape has fine folds and a frayed hem, and the eyes in the helm are narrow slits. The rot, the lit
    // blade, the banner and the colour of the eyes tell how far he has gone and were left as they were.
    // With Traits at None the older picture comes out, dot for dot.
    static partial class PlagueMarshalArt
    {
        [Flags]
        public enum Trait
        {
            None = 0,
            // One light over the whole of him, soft shade where his parts meet.
            Light = 1,
            // Dinted edges, a frayed hem, and an outline dark in the colour of what it goes round.
            Rough = 2,
            // Plate, rivets, rust, folds.
            Grain = 4,
            // The narrow eyes.
            Face = 8,
            // Knees that do not stick out when he stands.
            Stance = 16,
            All = Light | Rough | Grain | Face | Stance,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        static BodyFinish.Grade _grade;

        // Made at the first drawing: which file's statics come first is not ours to say. The rot is not in it, and so keeps its green.
        static BodyFinish.Grade Grades => _grade ??= new BodyFinish.Grade()
            .Add(Brass, BodyStuff.Metal).Add(Rust, BodyStuff.Metal).Add(Horn, BodyStuff.Horn).Add(Cloth, BodyStuff.Cloth).Add(Fur, BodyStuff.Fur).Add(Hide, BodyStuff.Leather);

        const byte RustRamp = 1;

        static void Finish(Sheet s)
        {
            bool grain = Is(Trait.Grain);
            new BodyFinish(s.Image, s.Near, s.Part, s.U, s.V, Grades).Light((in BodyFinish.Spot p) => grain ? Wear(p) : 0, part => part == EyePart || part == SpearPart || part == FlagPart, 5.2f, 0.9f);
        }

        // The knee drawn in toward the leg's own line while he stands on it; a leg that is folded stays folded.
        static V3 Eased(V3 hip, V3 knee, V3 ankle) => Mix(knee, Mix(hip, ankle, 0.525f), 0.42f * Clamp01(((ankle - hip).Length - 19) / 6));

        // A worked plate of a limb: the seam, the edge over it lit, a rivet to each side, a dint, and rust run down from the seam.
        static Rgba Worked(float t, float across, float l, float bands, float rot, int salt)
        {
            if (rot > 0 && PixelNoise.Value((int)(t * 9), (int)(across * 2.4f + 9), salt + 7) < rot)
                return Tone(Rot, l - 0.02f + PixelNoise.Value((int)(t * 26), (int)(across * 5 + 9), salt) * 0.12f);
            float at = t * bands, part = at - (float)Math.Floor(at), w = Math.Abs(across);
            int band = (int)Math.Floor(at);
            if (part < 0.17f) return Tone(Brass, 0.12f);
            if (part < 0.36f) return Tone(Brass, l + 0.24f);
            if (w > 0.46f && w < 0.66f && part < 0.6f) return Tone(Brass, l + 0.3f);
            if (w > 0.46f && w < 0.66f && part < 0.8f) return Tone(Brass, l - 0.24f);
            float run = PixelNoise.Value((int)(across * 4 + 9), band + 5, salt + 3);
            if (run > 0.74f && part < 0.36f + (run - 0.7f) * 2.2f) return Tone(Rust, l - 0.02f);
            float dint = PixelNoise.Value((int)(across * 3 + 9), (int)(at * 2) + 3, salt + 5);
            return Tone(Brass, l + 0.05f - part * 0.12f - (dint > 0.88f ? 0.2f : 0));
        }

        // The breastplate is beaten out over the ribs: full on both sides of the keel, falling in toward the belt.
        static float Breast(float around, float h)
        {
            float w = (Math.Abs(around) - 0.58f) / 0.55f, v = (h - 18.4f) / 5.5f;
            return Math.Max(-0.1f, 0.09f * (1 - w * w - v * v));
        }

        // What lies on it: rivets under the upper seam, and rust run down from both seams.
        static Rgba Stained(float around, float h, float l)
        {
            float w = Math.Abs(around);
            if (h > 20.2f && h < 21.2f && Math.Abs(w * 3.4f - (float)Math.Round(w * 3.4f)) < 0.16f && w > 0.2f) return Tone(Brass, l + 0.34f);
            int column = (int)(around * 8 + 40);
            float run = PixelNoise.Value(column, h > 12.6f ? 7 : 8, 43), from = h > 12.6f ? 21.5f - h : 12.1f - h;
            if (run > 0.72f && from > 0 && from < (run - 0.66f) * 16) return Tone(Rust, l - 0.02f);
            return Tone(Brass, l + 0.05f - (PixelNoise.Value((int)(around * 4 + 30), (int)(h / 1.8f), 45) > 0.9f ? 0.2f : 0));
        }

        // The shoulder's edge is dinted: no two blows alike.
        static float Beaten(float dx, float dy, int ring, bool right)
        {
            float ang = (float)Math.Atan2(dy, dx);
            float blow = PixelNoise.Value((int)(ang * 2.3f + 20), ring * 2 + (right ? 1 : 0), 61);
            return 1 - 0.05f - 0.05f * Sin(ang * 5 + ring * 2 + (right ? 1.3f : 0)) - (blow > 0.72f ? 0.1f : 0);
        }

        static Rgba PadAt(Rgba old, float dx, float dy, float l, float from, int ring, bool right)
        {
            // Rot stays where it was.
            if (old.G > old.R) return old;
            // The finishing pass lights it again from above.
            l -= 0.1f;
            if (from < 1) return Tone(Brass, l - 0.34f);
            if (from < 2) return Tone(Brass, l + (ring > 0 ? 0.16f : 0.22f));
            if (ring > 0) return Tone(Brass, l - 0.06f);
            if (from < 2.9f) return Tone(Brass, l - 0.3f);
            // Rivets along the rim, each with its shadow; the crown of it is a plate of its own, laid on the rest.
            float at = dx * 2.6f + 0.2f, rivet = Math.Abs(at - (float)Math.Round(at));
            if (from < 4.1f && rivet < 0.2f) return Tone(Brass, l + 0.3f);
            if (from < 4.1f && at - (float)Math.Round(at) > 0 && rivet < 0.42f) return Tone(Brass, l - 0.2f);
            float edge = dy + 0.36f + dx * dx * 0.4f;
            if (edge > 0 && edge < 0.17f) return Tone(Brass, l - 0.24f);
            float stain = PixelNoise.Value((int)(dx * 4 + 9), right ? 3 : 4, 49);
            if (stain > 0.7f && from < 3 + stain * 4) return Tone(Rust, l - 0.14f);
            float ox = dx - (right ? 0.3f : -0.34f), oy = dy + 0.08f, dint = ox * ox * 6 + oy * oy * 12;
            return Tone(Brass, l + (dint < 0.28f ? (ox + oy < 0 ? -0.22f : 0.16f) : 0.02f));
        }

        // The helm's crest and brow stand off it, and it has taken a blow or two.
        static float Ridge(float r, float u, float ang)
        {
            if (u > 0.05f && Math.Abs(r) < 0.12f) return 1 + 0.12f * Clamp01(u * 3);
            if (Math.Abs(u - 0.2f) < 0.09f) return 1.04f;
            return u > 0.3f && PixelNoise.Value((int)(ang * 2.4f), (int)(u * 3), 67) > 0.7f ? 0.955f : 1;
        }

        // The hem of the cape is worn to threads, between the rags it already hangs in.
        static float Frayed(float hem, int column) => hem - 0.07f * PixelNoise.Value(column / 2, 5, 77) - (PixelNoise.Value(column, 6, 78) > 0.8f ? 0.04f : 0);

        // What each stuff is made like: a tone up or down on the spot.
        static float Wear(in BodyFinish.Spot p)
        {
            float u = p.U, v = p.V;
            switch (p.Part)
            {
                case CapePart:
                {
                    // Under the great folds narrower ones, wandering a little; the crest of each worn pale lower down.
                    float fine = Sin(u * 27 + v * 2.4f + 0.8f * Sin(v * 4 + u * 3));
                    return fine * (0.15f + 0.45f * v) + (fine > 0.8f && v > 0.35f ? 0.3f : 0);
                }
                case CowlPart:
                    return Sin(v * 6 + u * 2) * 0.3f - 0.35f;
                case BodyPart:
                    // The front cloth: folds down it. The belt: stitches.
                    if (v < 0) return Math.Abs(u) < 0.55f ? Sin(u * 21 + v * 0.12f) * 0.4f : 0;
                    return v < 3.2f && Math.Abs(u) > 0.22f && v > 1 && v < 1.9f && Sin(u * 24) > 0.4f ? 0.7f : 0;
                case HeadPart:
                    // Plates that meet at the crown.
                    return p.Ramp == RustRamp ? 0 : v > 0.32f && Math.Abs(Sin(u * 2 + 0.55f)) < 0.13f ? -0.9f : v < -0.34f ? Sin(u * 9) * 0.25f : 0;
                case BeakPart:
                    // Fine cracks the way the horn grew.
                    return Math.Abs(Sin(v * 6.5f + 0.4f)) < 0.2f ? -0.3f : 0.25f;
                default:
                    return 0;
            }
        }
    }
}
