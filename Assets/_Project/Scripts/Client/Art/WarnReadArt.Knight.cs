using System;

namespace Game.Client
{
    // The insides of the black knight's warnings and blows (iron and stone), by the rules of WarnReadArt: what is ahead of the front is
    // the same from the first moment to the front's coming, on the front there is only the front, and what is a blow's own is
    // what it leaves behind it.
    internal static partial class WarnReadArt
    {
        // The light of a blade of his red blow and of his blue one, the dark side of the blue one, and iron at a dull glow.
        static readonly Rgba Spark = new Rgba(255, 196, 128, 255), Crest = new Rgba(232, 246, 255, 255), Navy = new Rgba(10, 18, 52, 255), Rivet = new Rgba(255, 176, 96, 255);

        // Where in the wedge of his downward blow the hammer comes down, and half the size of its flat face in pixels.
        const float FaceAt = 0.65f, FaceDeep = 9, FaceWide = 17;

        // What a warning's pixel is (the numbers: Draw's kinds).
        static int KnightMark(in Spot s, WarnFill fill, out Rgba? own)
        {
            own = null;
            if (s.Come && s.Behind < s.Field.Front) return 2;
            int plain = s.Come ? 1 : 0, bright = s.Next ? 3 : 5;
            float side = Side(s.U, s.Dv, s.R, s.Length, s.Half, s.Rim, s.Hole), end = s.Length - s.U;
            switch (fill)
            {
                case WarnFill.KnightFace:
                {
                    // The hammer's flat face where it will come down: its four corners from the first, its edge and the stone
                    // split away from it once the front is past.
                    float fu = s.U - s.Length * FaceAt, au = Math.Abs(fu);
                    if (au <= FaceDeep && s.Dv <= FaceWide)
                    {
                        bool edge = au > FaceDeep - 1.5f || s.Dv > FaceWide - 1.5f;
                        if (edge && au > FaceDeep - 5 && s.Dv > FaceWide - 6) return bright;
                        if (edge) return s.Come ? 6 : 0;
                        own = Under;
                        return s.Come ? 5 : 0;
                    }
                    if (RimTick(s, 14, 5)) { own = Tick; return bright; }
                    return s.Come && Grain(fu, s.V, 9, s.Length * 0.34f) ? 6 : plain;
                }
                case WarnFill.KnightGrain:
                    // Stone split to both sides from a crooked middle, and a tick on both sides at every step.
                    if (end < 10 && s.Dv < 1.2f || side < 6 && Frac(s.U / 20) < 0.09f) { own = Tick; return bright; }
                    if (!s.Come) return 0;
                    return Branch(s.U, s.V, s.Half, 15) ? 6 : 1;
                case WarnFill.KnightGroove:
                {
                    // The way it is swept (to the left of its line) told by the ticks along its rim, each longer than the last, a small
                    // spark where it starts and a great one where it ends; grooves scraped behind the front, longer farther out.
                    float a = (float)Math.Atan2(s.V, s.U), open = Math.Max(0.2f, Reach(s)), way = (a + open) / (2 * open);
                    float at = way * 9, off = Math.Abs(Frac(at) - 0.5f) / 9 * 2 * open * s.R;
                    float deep = s.Rim - s.R;
                    if (off < 1.2f && deep < 5 + 11 * way) { own = Tick; return bright; }
                    float edge = s.R * Math.Min(Math.Abs(a + open), Math.Abs(open - a)), spark = a > 0 ? 9 : 4;
                    if (Math.Abs(edge - 12) + Math.Abs(deep - 14) < spark && Math.Abs(edge - 12) * Math.Abs(deep - 14) < spark * 0.8f) return bright;
                    if (!s.Come) return 0;
                    int ring = (int)Math.Floor(s.R / 9);
                    float along = Frac(way * 2.2f + ring * 0.37f);
                    return Frac(s.R / 9) < 0.2f && along < 0.18f + 0.55f * s.R / s.Rim ? 6 : 1;
                }
                case WarnFill.KnightScratch:
                {
                    // The same grooves where a split is struck out of the sweep: they bend more and run longer the farther out.
                    if (end < 8 && s.Dv < s.Half * 0.5f && end > 5) { own = Tick; return bright; }
                    if (!s.Come) return 0;
                    float bent = s.V + s.U * s.U / 420f;
                    int lane = (int)Math.Floor(bent / 7);
                    return Frac(bent / 7) < 0.22f && Frac(s.U / 46 + lane * 0.41f) < 0.3f + 0.5f * s.U / s.Length ? 6 : 1;
                }
                case WarnFill.KnightRoad:
                {
                    // His charge. Both sides and the end of it in gold on black, whatever crosses it; pauldrons one after another down
                    // the middle behind the front, and the wind bent round his shoulder where he sets off.
                    own = Gold;
                    if (end < 5.5f) return 3;
                    if (end < 8.5f) { own = Under; return 3; }
                    if (s.Half - s.Dv < 4) return 3;
                    if (s.Half - s.Dv < 6) { own = Under; return 3; }
                    if (s.Half - s.Dv < 10 && s.Half - s.Dv > 7 && Frac(s.U / 24) < 0.13f) return 5;
                    if (!s.Come) { own = null; return 0; }
                    float cap = Frac((s.U + s.V * s.V * 0.055f) / 30);
                    if (s.Dv < 11 && s.U > 34 && cap < 0.2f) return s.Dv < 3 && cap > 0.06f && cap < 0.15f ? 1 : 3;
                    own = null;
                    float round = (float)Math.Sqrt((s.U + 6) * (s.U + 6) + s.V * s.V);
                    return s.U < 34 && Frac(round / 10) < 0.18f ? 6 : 1;
                }
                case WarnFill.KnightPlate:
                {
                    // An iron plate: a rivet at each corner and along its sides, the corners cut out in bright from the first (of a
                    // long one only where it ends: many of them start in one place).
                    float cu = s.Length > s.Half * 5.2f ? end : Math.Min(s.U, end), cv = s.Half - s.Dv;
                    if (cu < 11 && cv < 11 && cu > 2 && cv > 2 && (cu < 4.5f || cv < 4.5f)) return bright;
                    if (!s.Come) return 0;
                    float ru = Frac(s.U / 26) * 26 - 13;
                    if (cv < 14 && ru * ru + (cv - 9) * (cv - 9) < 4) { own = Rivet; return bright; }
                    return cv > 14 && cv < 15.5f || cu > 14 && cu < 15.5f && cv > 14 ? 6 : 1;
                }
                case WarnFill.KnightFlags:
                {
                    // Flagstones laid round the rim, each with its own joint, and splits from the hammer's place out to the foot of each.
                    float turn = (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)) + 0.5f;
                    int stones = Math.Max(6, (int)(s.Rim / 6)), one = (int)(turn * stones);
                    float into = Frac(turn * stones), deep = s.Rim - s.R, foot = 22 + PixelNoise.Hash(one, 3, 41) % 9;
                    float gap = Math.Min(into, 1 - into) / stones * 2 * (float)Math.PI * s.R;
                    if (deep < foot && gap < 1.1f || Math.Abs(deep - foot) < 0.8f) { own = Tick; return 5; }
                    if (!s.Come) return 0;
                    if (deep < foot) return 1;
                    float crook = (into - 0.5f) / stones * 2 * (float)Math.PI * s.R + 3.5f * (PixelNoise.Value((int)(s.R * 0.8f), one * 40, 19) - 0.5f) * 2;
                    return s.R > 16 && Math.Abs(crook) < 1 && (s.R > s.Rim * 0.3f || one % 2 == 0) ? 6 : 1;
                }
                case WarnFill.KnightWave:
                case WarnFill.KnightFork:
                {
                    // The arms of a fan: a fine bright line down both long sides, so that the gap left between two of them is
                    // drawn on both its sides. Where one arm lies over another there is no gap, and no line (the mask).
                    float rail = s.Half - s.Dv;
                    if (fill == WarnFill.KnightFork && rail > 2 && rail < 3.3f) return bright;
                    // Waves bent forward in the middle; the end has one of its own from the first, the same on every arm.
                    float ahead = s.V * s.V / s.Half * 0.4f, tip = end - 7 - ahead;
                    if (s.Dv < s.Half * 0.62f && Math.Abs(tip) < 1.4f) return bright;
                    if (!s.Come) return 0;
                    float wave = Frac((s.U + ahead) / 19);
                    return wave < 0.13f && s.Dv < s.Half - 5 ? 6 : 1;
                }
                case WarnFill.KnightSplit:
                {
                    // A split that branches. White at its heart only in the bunch that opens next; a tick where each ends, and
                    // a notch at the root of each from the first.
                    if (end < 7 && end > 4 && s.Dv < s.Half * 0.6f || s.U < 14 && s.U > 5 && s.Dv < 1.5f) { own = s.Next ? (Rgba?)null : Tick; return bright; }
                    float off = Math.Abs(s.V - Bend(s.U, s.Half));
                    if (!s.Come)
                    {
                        if (off > 1) return 0;
                        own = Under;
                        return 5;
                    }
                    if (off < 1.6f) return s.Next ? 3 : 5;
                    return Branch(s.U, s.V, s.Half, 22) ? 6 : 1;
                }
                case WarnFill.KnightDrop:
                {
                    // What is above it: the shadow of the slab grows with the front, a corner of it broken off.
                    float cu = Math.Min(s.U, end), cv = s.Half - s.Dv;
                    if (cu < 9 && cv < 9 && cu > 2 && cv > 2 && (cu < 4 || cv < 4)) return bright;
                    if (!s.Come) return 0;
                    if (end + (s.Half - s.V) < 17 + 3 * PixelNoise.Value((int)s.U, (int)s.V, 23)) return 1;
                    own = Under;
                    return cu > 5 && cv > 5 ? 5 : 1;
                }
                case WarnFill.KnightIron:
                {
                    // Sparks swept round it: each with a long tail behind it, the ones along the rim there from the first.
                    float turn = (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)) + 0.5f, deep = s.Rim - s.R;
                    if (deep > 4 && deep < 10)
                    {
                        float tail = Frac(turn * 7), thin = 2.6f * tail * tail;
                        if (Math.Abs(deep - 7) < thin) { own = tail > 0.9f ? Crest : Spark; return bright; }
                    }
                    if (!s.Come) return 0;
                    int ring = (int)Math.Floor(s.R / 13);
                    float along = Frac(turn * (2 + ring / 3) + ring * 0.381f), from = Frac(s.R / 13);
                    return ring > 0 && along > 0.35f && from < 0.24f * along ? 6 : 1;
                }
                case WarnFill.KnightIronBand:
                {
                    // Iron drawn over the stone in one bent stroke, thick at its head.
                    if (end < 7 && end > 4.5f && s.Dv < s.Half * 0.6f) { own = Spark; return bright; }
                    if (!s.Come) return 0;
                    float bent = s.V + 0.0045f * (s.U - s.Length / 2) * (s.U - s.Length / 2);
                    int lane = (int)Math.Floor(bent / 11);
                    float along = Frac(s.U / 64 + lane * 0.43f);
                    return Frac(bent / 11) < 0.26f * along && along > 0.2f ? 6 : 1;
                }
                case WarnFill.KnightTide:
                case WarnFill.KnightTideBand:
                {
                    // Short crests side by side, each step farther from the middle, broken up toward the edges; a navy side.
                    bool round = fill == WarnFill.KnightTide;
                    if (side < 5) { own = Navy; return 5; }
                    float far = round ? s.R : s.U, sideways = round ? (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI) + 0.5) * Math.Max(6, (float)Math.Round(s.R / 5)) : s.V / 15 + 0.5f;
                    if (!round && Math.Abs(end - 7 - Math.Abs(Frac(sideways) - 0.5f) * 8) < 0.9f && Math.Abs(Frac(sideways) - 0.5f) < 0.4f && side > 7) { own = Crest; return bright; }
                    if (!s.Come) return 0;
                    float bow = Frac(sideways) - 0.5f;
                    float wave = Frac((far + bow * bow * 22) / 17);
                    uint kept = PixelNoise.Hash((int)Math.Floor(sideways), (int)Math.Floor((far + bow * bow * 22) / 17), 67) % 10;
                    float calm = round ? 1 - s.R / s.Rim : side / s.Half;
                    return wave < 0.14f && Math.Abs(bow) < 0.36f && kept < 3 + 9 * calm ? 6 : 1;
                }
                case WarnFill.KnightStrip:
                {
                    // Riveted along both sides from the first, before the floor has turned to iron.
                    float cv = s.Half - s.Dv, ru = Frac(s.U / 24) * 24 - 12;
                    if (ru * ru + (cv - 8) * (cv - 8) < 5) { own = Rivet; return bright; }
                    return s.Come && cv > 13 && cv < 14.5f ? 6 : plain;
                }
                case WarnFill.KnightHeat:
                {
                    // A plate about to shut: the ends of its width from the first; behind the front the heat runs out of its
                    // seams and rivets, and nowhere else.
                    float cu = Math.Min(s.U, end), cv = s.Half - s.Dv;
                    if (cv < 5 && cv > 2 && cu < 18 || cu < 5 && cu > 2 && cv < 11) return bright;
                    if (!s.Come) return 0;
                    float ru = Frac(s.U / 28) * 28 - 14, rv = cv - 11, rivet = (float)Math.Sqrt(ru * ru + rv * rv);
                    if (rivet < 2.2f) { own = Rivet; return bright; }
                    float heat = Math.Min(rivet - 2, cu) + 5 * (PixelNoise.Value((int)s.U >> 1, (int)s.V >> 1, 29) - 0.5f);
                    return heat < 5 ? 6 : 1;
                }
                case WarnFill.KnightKnot:
                {
                    // Where he comes down: a ring of ticks in from the rim, split off from the splits that will run out of it.
                    if (RimTick(s, 18, 8)) { own = Tick; return bright; }
                    float cross = Math.Min(Math.Abs(s.X), Math.Abs(s.Y));
                    if (cross < 1 && s.R < 9) return bright;
                    return s.Come && Math.Abs(s.R - s.Rim * 0.55f) < 1 ? 6 : plain;
                }
                case WarnFill.KnightRift:
                {
                    // The split that will open along it, a dark hair till the front is past, its branches those of the open one.
                    float mid = s.U - s.Length / 2, off = Math.Abs(s.V - Bend(Math.Abs(mid) + 7, s.Half));
                    if (side < 6 && Frac(s.U / 32) < 0.06f) { own = Tick; return bright; }
                    if (off < 1.3f) { own = Under; return s.Come ? 3 : 5; }
                    return s.Come && Branch(Math.Abs(mid), s.V, s.Half, 26) ? 6 : plain;
                }
                case WarnFill.KnightNail:
                {
                    // A nail's head: its four sides.
                    float square = Math.Max(Math.Abs(s.X), Math.Abs(s.Y)), slant = Math.Abs(s.X) + Math.Abs(s.Y);
                    if (Math.Abs(square - 6) < 1 && slant < 11) return bright;
                    if (RimTick(s, 24, 6)) { own = Rivet; return bright; }
                    return plain;
                }
            }
            return plain;
        }

        // Half how open a wedge is, from its own measures (half its width at the rim, or more than a right angle).
        static float Reach(in Spot s) => s.Half < s.Rim * 0.985f ? (float)Math.Asin(Math.Min(1, s.Half / s.Rim)) : 65 * (float)Math.PI / 180;

        // Ticks in from a round rim, every so many pixels.
        static bool RimTick(in Spot s, float apart, float deep)
        {
            if (s.Rim - s.R > deep) return false;
            float ticks = Math.Max(8, (float)Math.Round(2 * Math.PI * s.Rim / apart / 4) * 4), at = (float)(Math.Atan2(s.V, s.U) / (2 * Math.PI)) * ticks;
            return Math.Abs(at - (float)Math.Round(at)) / ticks * 2 * (float)Math.PI * s.R < 0.9f;
        }

        // The crooked line a split takes.
        static float Bend(float u, float half) => half * 0.3f * ((float)Math.Sin(u * 0.09f + 0.6f) + 0.7f * (float)Math.Sin(u * 0.21f)) * Math.Min(1, u / 24);

        // Its branches: a crooked trunk, and arms off it to both sides in turn, leaning the way it runs.
        static bool Branch(float u, float v, float half, float apart)
        {
            float off = v - Bend(u, half), dv = Math.Abs(off);
            if (dv < 1) return true;
            float at = (u - dv * 0.9f + (off > 0 ? apart / 2 : 0) + 2.5f * (float)Math.Sin(dv * 0.7f)) / apart;
            int arm = (int)Math.Floor(at);
            return Frac(at) * apart < 1.5f && dv < half * (0.45f + 0.09f * (PixelNoise.Hash(arm, off > 0 ? 1 : 0, 53) % 6));
        }

        // Stone split away all round from the edge of the hammer's face.
        static bool Grain(float fu, float v, float from, float to)
        {
            float r = (float)Math.Sqrt(fu * fu + v * v);
            if (r < from + 8 || r > to) return false;
            float turn = (float)(Math.Atan2(v, fu) / (2 * Math.PI) + 0.5) * 11 + 0.14f * (float)Math.Sin(r * 0.22f);
            int one = (int)Math.Floor(turn);
            return Math.Abs(Frac(turn) - 0.5f) / 11 * 2 * (float)Math.PI * r < 0.9f && r < to * (0.6f + 0.1f * (PixelNoise.Hash(one, 7, 61) % 5));
        }

        // Where a blow's light falls: in the hammer's print, in the grooves, on the crest. The rest is left to be seen through.
        static void KnightStrike(in Spot s, WarnFill fill, int seed, ref float arrives, ref float weight)
        {
            float side = Side(s.U, s.Dv, s.R, s.Length, s.Half, s.Rim, s.Hole), along = s.U / s.Length;
            switch (fill)
            {
                case WarnFill.KnightFace:
                {
                    // The hammer's face first, white; the stone split away from it after.
                    float fu = s.U - s.Length * FaceAt, r = (float)Math.Sqrt(fu * fu + s.V * s.V);
                    bool face = Math.Abs(fu) <= FaceDeep && s.Dv <= FaceWide;
                    arrives = face ? 0 : r / s.Length;
                    weight = face ? 1 : Grain(fu, s.V, 9, s.Length * 0.5f) ? 0.7f : 0.2f;
                    break;
                }
                case WarnFill.KnightGrain:
                    arrives = along;
                    weight = Branch(s.U, s.V, s.Half, 15) ? 0.9f : 0.26f;
                    break;
                case WarnFill.KnightGroove:
                {
                    // Round with the hammer, not out from the knight, and only where its head goes.
                    float a = (float)Math.Atan2(s.V, s.U), open = Math.Max(0.2f, Reach(s)), far = s.R / s.Rim;
                    arrives = (a + open) / (2 * open);
                    weight = far < 0.55f ? 0.1f : Frac(s.R / 9) < 0.3f ? 0.95f : 0.2f + 0.35f * (far - 0.55f);
                    break;
                }
                case WarnFill.KnightScratch:
                    arrives = along;
                    weight = Frac((s.V + s.U * s.U / 420f) / 7) < 0.3f ? 0.85f : 0.2f;
                    break;
                case WarnFill.KnightRoad:
                    arrives = along;
                    weight = s.Length - s.U < 9 ? 1 : s.Half - s.Dv < 5 ? 0.8f : 0.16f;
                    break;
                case WarnFill.KnightPlate:
                case WarnFill.KnightDrop:
                    // Its edges take it all; on its top nothing.
                    arrives = 0;
                    weight = side < 5 ? 0.8f : 0.1f;
                    break;
                case WarnFill.KnightFlags:
                {
                    float turn = (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)) + 0.5f;
                    int stones = Math.Max(6, (int)(s.Rim / 6));
                    arrives = s.R / s.Rim;
                    weight = Math.Abs(Frac(turn * stones) - 0.5f) / stones * 2 * (float)Math.PI * s.R < 1.6f ? 0.8f : side < 6 ? 0.6f : 0.14f;
                    break;
                }
                case WarnFill.KnightWave:
                case WarnFill.KnightFork:
                    arrives = along + 0.2f * s.V * s.V / (s.Half * s.Half);
                    weight = 0.22f + (Frac((s.U + s.V * s.V / s.Half * 0.4f) / 19) < 0.25f ? 0.5f : 0);
                    break;
                case WarnFill.KnightSplit:
                case WarnFill.KnightRift:
                {
                    float u = fill == WarnFill.KnightRift ? s.Du : s.U, off = Math.Abs(s.V - Bend(u, s.Half));
                    arrives = fill == WarnFill.KnightRift ? s.Du / s.Length * 2 : along;
                    weight = off < 2.5f ? 1 : Branch(u, s.V, s.Half, 22) ? 0.6f : 0.16f;
                    break;
                }
                case WarnFill.KnightIron:
                {
                    // Round the way it is swept.
                    float turn = (float)(Math.Atan2(s.Y, s.X) / (2 * Math.PI)) + 0.5f, far = s.R / s.Rim;
                    arrives = turn;
                    weight = far < 0.5f ? 0.14f : Frac(s.R / 13) < 0.3f ? 0.9f : 0.25f;
                    break;
                }
                case WarnFill.KnightIronBand:
                    arrives = along;
                    weight = Frac((s.V + 0.0045f * (s.U - s.Length / 2) * (s.U - s.Length / 2)) / 11) < 0.3f ? 0.85f : 0.2f;
                    break;
                case WarnFill.KnightTide:
                case WarnFill.KnightTideBand:
                {
                    float far = fill == WarnFill.KnightTide ? s.R / s.Rim : along;
                    arrives = far;
                    weight = Frac(far * 5 + 0.2f * (float)Math.Sin((fill == WarnFill.KnightTide ? Math.Atan2(s.Y, s.X) * 9 : s.V * 0.35f))) < 0.22f ? 0.85f : 0.2f;
                    break;
                }
                case WarnFill.KnightStrip:
                case WarnFill.KnightHeat:
                    arrives = fill == WarnFill.KnightStrip ? along : 0;
                    weight = side < 6 ? 0.8f : 0.2f;
                    break;
                case WarnFill.KnightKnot:
                    arrives = s.R / s.Rim;
                    weight = s.R < 14 ? 1 : side < 7 ? 0.6f : 0.16f;
                    break;
                case WarnFill.KnightNail:
                    arrives = s.R / s.Rim;
                    weight = s.R < 8 ? 1 : 0.2f;
                    break;
            }
        }
    }

    static partial class KnightArt
    {
        // How each of his blows is marked on the floor, by its attack and its beat.
        internal static WarnFill FillOf(string attack, string beat, bool line)
        {
            bool Is(string name) => beat.StartsWith(name, StringComparison.Ordinal);
            beat ??= "";
            bool flags = Is("slab") || Is("plate") || Is("stand") || Is("topple"), torn = Is("fault") || Is("lip");
            switch (attack)
            {
                case "smash": return !line ? WarnFill.KnightFace : flags ? WarnFill.KnightPlate : torn ? WarnFill.KnightSplit : WarnFill.KnightGrain;
                case "sweep": return !line ? WarnFill.KnightGroove : flags ? WarnFill.KnightPlate : WarnFill.KnightScratch;
                case "charge":
                case "bash": return beat == "" ? WarnFill.KnightRoad : WarnFill.KnightPlate;
                case "quake": return !line ? WarnFill.KnightFlags : flags ? WarnFill.KnightPlate : Is("wave") ? WarnFill.KnightWave : WarnFill.KnightGrain;
                case "shockwave": return torn ? WarnFill.KnightSplit : WarnFill.KnightFork;
                case "leap": return line ? WarnFill.KnightRift : WarnFill.KnightKnot;
                case "fissure": return flags ? WarnFill.KnightPlate : WarnFill.KnightSplit;
                case "rubble": return Is("stone") || flags ? WarnFill.KnightDrop : WarnFill.KnightGrain;
                case "judgement": return !line ? WarnFill.KnightNail : Is("leg") ? WarnFill.KnightStrip : WarnFill.KnightHeat;
                case "crimson": return !line ? WarnFill.KnightIron : flags ? WarnFill.KnightPlate : WarnFill.KnightIronBand;
                case "azure": return line ? WarnFill.KnightTideBand : WarnFill.KnightTide;
                default: return WarnFill.Knight;
            }
        }
    }
}
