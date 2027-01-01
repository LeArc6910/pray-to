using System;

namespace Game.Client
{
    // How the inside of a warning tells its time (WarnReadArt): each blow of the lava titan's and the void lord's its own.
    internal enum WarnFill
    {
        // Stripes behind a bright front, as every warning (HazardArt.Warn).
        Plain,
        // A small cross in the middle, four rays to the corners behind the front (the stars).
        Rays,
        // Notches on the rim (the rings of lava).
        Rim,
        // Notches along both long sides, lit behind the front; where the bands cross it stays clean.
        Cross,
        // A thin light runs down the middle of a road (the beams).
        Axis,
        // The grain behind the front is bent as fingers are (the hand).
        Fingers,
        // Sand running behind the front, gold notches at the corners (what is given back).
        Sand,
        // Two halves, their marks leaning toward each other (what is folded together).
        Pair,
        // Bright only close to its border and on its front: most of the hall is inside it.
        Border,
        // Lines run together on one far point.
        Depths,
        // The floor's slabs, their seams dark.
        Slabs,
        // A crack lights from its root to its tip.
        Crack,
        // Tongues of fire run out from the vent.
        Vent,
        // Waves behind the front, their middles ahead, as what flows has.
        Flow,
        // Safe ground: its border lights as its time comes, besides the front.
        Shelter,

        // ---- Below: those that do not fill from the inside out as every warning does (HazardField.Fill), which stays the
        // rule. Each was approved by the owner for the one blow named here and for no more (2026-12-31, Docs/EffectReview:
        // lava_titan, void_lord): another blow takes one only once they have said yes to it. ----

        // Lava comes in over the floor from the edge of the screen (fire_rain's floods).
        FloodIn,
        // Safe ground with nothing in it: fire runs round its border (fire_rain's green pads).
        StillShelter,
        // Fingers shut on the middle from both sides (grasp).
        FingersIn,
        // Four rays and a diamond draw together on the middle (star_fall).
        RaysIn,
        // Both long sides fold onto the line between them (gravity_share).
        PairIn,
        // Step by step from the far end back to the near one (rewind).
        SandBack,

        // From here on the tide serpent's (Art/WarnReadArt.Trio.cs): bent arcs round the tip, crests of a front going one way,
        // two lines of foam in a current, a bright core with waves at its sides, scales along a body, arms turning into an eye,
        // the shine on a bubble, a hole deepening in the water, rings of a voice, streams spilling out of a tip.
        Arcs, Crest, Current, Jet, Scales, Spiral, Knot, Bubble, Deep, Sonar, Spill,
        // The antlion's (WarnReadArt.Antlion.cs): jaws along both sides; furrows drawn in to one line; strands flung out; the
        // floor going down at a point; courses of the slope; a length of a path (far: the way it goes); a ridge that rises; a
        // funnel; a slot with stems jumping out of it; the gums of its teeth; cliffs that curl over.
        Fangs, Suck, Spurt, Cave, Strata, Track, Ridge, Funnel, Fount, Gums, Cliff,
        // The vein eater's (WarnReadArt.VeinEater.cs): three furrows of his claw (far: half of how far it opens, the ore); a
        // stone's cut faces; a length of his tunnel (far: the way it goes); the hole he comes out of; a row of spikes (far:
        // along it); layers of rock; a slab of the roof; a timber; the whole floor split; rock parting away from where he
        // came down (far: away from there); his three ores; teeth on what he eats.
        VeinClaw, VeinRock, VeinDig, VeinMouth, VeinRoot, VeinStrata, VeinFallen, VeinTimber, VeinStorm, VeinScrew, VeinIron, VeinCrystal, VeinCoal, VeinBite,

        // The mad general's (WarnReadArt.General.cs), the black knight's (.Knight.cs) and the shrine samurai's (.Samurai.cs), a
        // hundred to each. What each looks like is written in its own file.
        General = 100,
        GeneralCrack = 101, GeneralPike = 102, GeneralTrap = 103, GeneralBend = 104, GeneralWake = 105, GeneralBanner = 106, GeneralRally = 107,
        GeneralMist = 108, GeneralLane = 109, GeneralHeart = 110, GeneralArrow = 111, GeneralQuarrel = 112, GeneralAimed = 113,
        GeneralFalling = 114, GeneralSpark = 115, GeneralHooves = 116, GeneralTeeth = 117,
        Knight = 200,
        KnightFace, KnightGrain, KnightGroove, KnightScratch, KnightRoad, KnightPlate, KnightFlags, KnightWave, KnightSplit, KnightDrop,
        KnightIron, KnightIronBand, KnightTide, KnightTideBand, KnightStrip, KnightHeat, KnightKnot, KnightRift, KnightNail, KnightFork,
        Samurai = 300,
        // Hers one by one (WarnReadArt.Samurai.cs).
        SamuraiFan, SamuraiEdge, SamuraiPoint, SamuraiRail, SamuraiCross, SamuraiFirst, SamuraiSecond, SamuraiThird, SamuraiTurn,
        SamuraiMoon, SamuraiMoonRoad, SamuraiWhirl, SamuraiWhirlRoad, SamuraiLens, SamuraiShut, SamuraiPetal, SamuraiFlower, SamuraiStamen,
        SamuraiTwo, SamuraiLoose, SamuraiWane, SamuraiWater, SamuraiBrush, SamuraiBlot, SamuraiWind,
        // The kingdom colossus's (WarnReadArt.Colossus.cs), the hero Kyle's (.Kyle.cs) and the plague marshal's (.Plague.cs), a
        // hundred to each, named in those files as steps from here.
        Colossus = 400, Kyle = 500, Plague = 600,
    }

    // The warnings of the lava titan and the void lord drawn so that one screen of many tells its order (the external review of
    // 2026-12, Docs/EffectReview): the blow that lands next has a bright border on a dark one and is laid once more over
    // the effects, the ones after it only a thin border and a breath of colour, and marks that land together are one shape:
    // what they share is painted once and only the outside of them all has a border. The shape is the judged one as ever
    // (HazardArt's field); only what is drawn in it is new.
    internal static partial class WarnReadArt
    {
        // What another mark that lands with it leaves a pixel to be (Share).
        public const byte Own = 0, Inside = 1, Theirs = 2, Crossed = 3, Foot = 4, Rock = 5;

        static readonly Rgba Under = new Rgba(14, 7, 14, 255);
        static readonly Rgba Gold = new Rgba(255, 214, 106, 255), Sand = new Rgba(196, 158, 255, 255), Tick = new Rgba(255, 132, 92, 255);

        internal static bool Turned(WarnFill fill) => fill >= WarnFill.FloodIn && fill <= WarnFill.SandBack;

        // What one of those is besides how it tells its time: its measures and its blow are those of the filling it stands for.
        static WarnFill Base(WarnFill fill) => fill switch
        {
            WarnFill.FloodIn => WarnFill.Rim,
            WarnFill.StillShelter => WarnFill.Shelter,
            WarnFill.FingersIn => WarnFill.Fingers,
            WarnFill.RaysIn => WarnFill.Rays,
            WarnFill.PairIn => WarnFill.Pair,
            WarnFill.SandBack => WarnFill.Sand,
            _ => fill,
        };

        static void Put(byte[] b, int at, Rgba c, float alpha)
        {
            b[at] = c.R;
            b[at + 1] = c.G;
            b[at + 2] = c.B;
            b[at + 3] = (byte)(alpha >= 1 ? 255 : alpha <= 0 ? 0 : (int)(alpha * 255));
        }

        // Marks on mask what of a field another one covers. dx, dy: the other's middle from this one's in pixels (y up).
        // leaves: what it makes of that (Theirs: the other comes first, and paints what both cover; Crossed: a blow goes
        // over this safe ground before it is of use).
        internal static void Share(HazardField field, HazardField other, float dx, float dy, byte leaves, byte[] mask)
        {
            int w = field.Width, h = field.Height;
            float scale = field.Scale / (float)other.Scale;
            for (int y = 0; y < h; y++)
            {
                float py = (field.OriginY - (y + 0.5f)) * scale - dy / other.Scale;
                int oy = (int)Math.Floor(other.OriginY - py);
                if (oy < 0 || oy >= other.Height) continue;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (field.Depth[i] == 0 || mask[i] == Theirs || mask[i] == Rock) continue;
                    int ox = (int)Math.Floor((x + 0.5f - field.OriginX) * scale - dx / other.Scale + other.OriginX);
                    if (ox < 0 || ox >= other.Width) continue;
                    if (other.Depth[oy * other.Width + ox] <= 2) continue;
                    mask[i] = leaves;
                }
            }
        }

        // Its own measures, from the picture itself: how long, half how wide, how far out, how far its hole, half how open.
        static void Measure(HazardField field, WarnFill fill, out float length, out float half, out float rim, out float hole, out float open)
        {
            int w = field.Width, h = field.Height, scale = field.Scale;
            (length, half, rim, hole, open) = (0, 0, 0, float.MaxValue, 0);
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                {
                    if (field.Depth[y * w + x] == 0) continue;
                    float wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - (y + 0.5f)) * scale;
                    float r = (float)Math.Sqrt(wx * wx + wy * wy), u = wx * field.Cos + wy * field.Sin, v = -wx * field.Sin + wy * field.Cos;
                    length = Math.Max(length, u);
                    half = Math.Max(half, Math.Abs(v));
                    rim = Math.Max(rim, r);
                    hole = Math.Min(hole, r);
                    if (fill == WarnFill.Fingers && r > 20) open = Math.Max(open, (float)Math.Abs(Math.Atan2(v, u)));
                }
            if (hole < 12) hole = 0;
        }

        // One moment of a warning (0 to 1). next: it is of those that land next. mask: Share's, or null. top: what is laid
        // over the effects, the border and the marks that tell the time (null: not wanted). far: where Depths' lines run
        // together, in pixels from the field's middle.
        internal static void Draw(HazardField field, WarnTone tone, WarnFill fill, float progress, bool blink, bool next, byte[] mask, byte[] buffer, byte[] top, float farX = 0, float farY = 0)
        {
            var ramp = HazardArt.Tone(tone);
            int w = field.Width, h = field.Height, filled = (int)(progress * 255), scale = field.Scale;
            Measure(field, Base(fill), out float length, out float half, out float rim, out float hole, out float open);
            bool safe = Base(fill) == WarnFill.Shelter, turned = Turned(fill);
            float wash = !next ? 0.09f : blink ? 0.3f : 0.15f, hot = !next ? 0.17f : blink ? 0.42f : 0.3f;
            // What covers the whole floor says so from the start: its rim is off the screen.
            if (Base(fill) == WarnFill.Rim && hole == 0 && rim > 200) (wash, hot) = (Math.Max(wash, 0.2f), Math.Max(hot, 0.32f));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = ((h - 1 - y) * w + x) * 4;
                    if (top != null) top[at + 3] = 0;
                    int depth = field.Depth[i];
                    byte share = mask == null ? Own : mask[i];
                    if (share == Foot) (depth, share) = (1, Own);
                    bool come = progress > 0 && field.Fill[i] <= filled, front = !turned && come && field.Fill[i] > filled - field.Front;
                    if (depth == 0 || share == Theirs || share == Rock || safe && share == Crossed && depth > 2)
                    {
                        // Where another paints the floor they share its front still goes through, faint.
                        if (front && depth > 2 && share != Rock) Put(buffer, at, ramp[1], 0.3f);
                        else buffer[at + 3] = 0;
                        continue;
                    }
                    float wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - (y + 0.5f)) * scale;
                    float u = wx * field.Cos + wy * field.Sin, v = -wx * field.Sin + wy * field.Cos;
                    if (depth <= 2 && (share == Own || share == Crossed))
                    {
                        Rgba c;
                        float a;
                        if (safe)
                        {
                            // Lit so far round (or so far along) as its time has come.
                            float way = half * 2 > length * 1.6f || hole == 0 && Math.Abs(length - rim) < 3 && Math.Abs(half - rim) < 3
                                ? (float)(0.5 + Math.Atan2(wx, wy) / (2 * Math.PI)) : u / Math.Max(1, length);
                            bool lit = way <= progress || blink;
                            c = depth == 1 ? blink ? ramp[0] : lit ? ramp[1] : ramp[2] : lit ? ramp[2] : Under;
                            a = depth == 1 ? 1 : 0.85f;
                        }
                        // Bands that fill the whole field touch one another: at full strength their borders were a grid.
                        else if (!next && fill == WarnFill.GeneralFalling) (c, a) = depth == 1 ? (ramp[2], 0.3f) : (Under, 0.12f);
                        else if (!next && fill >= WarnFill.Arcs && fill < WarnFill.General && !Dash(u, v, length, half, rim, hole)) (c, a) = (Under, 0.3f);
                        else if (!next) (c, a) = depth == 1 ? (ramp[2], 0.8f) : (Under, 0.4f);
                        else (c, a) = depth == 1 ? (blink ? ramp[0] : ramp[1], 1f) : (Under, 0.85f);
                        Put(buffer, at, c, a);
                        if (top != null) Put(top, at, c, a);
                        continue;
                    }
                    if (fill == WarnFill.StillShelter)
                    {
                        // Its border's fire, as far round as its time has come, tallest where it is running.
                        float round = (float)(0.5 + Math.Atan2(wx, wy) / (2 * Math.PI)), behind = progress - round;
                        float flame = behind < 0 && !blink ? 0 : 2.5f + 3.5f * PixelNoise.Value((int)(round * 90), (int)(progress * 16), 53) + (behind >= 0 && behind < 0.05f ? 4 : 0);
                        if (depth - 2 < flame * 0.55f) Put(buffer, at, ramp[0], 0.95f);
                        else if (depth - 2 < flame) Put(buffer, at, ramp[1], 0.85f);
                        else Put(buffer, at, ramp[3], ((x + y) & 3) == 0 ? 0.56f : 0.44f);
                        continue;
                    }
                    if (safe)
                    {
                        // It fills as every warning does. Behind the front lies the shadow of what stands before it, longer as the
                        // time comes; small arrows tell the way in from the end that is on the screen.
                        bool strip = length > half * 2.2f;
                        float shade = 1 - u / Math.Max(1, length * (0.25f + 0.55f * progress)), dv = Math.Abs(v);
                        float arrow = (u + dv - progress * 48) % 48;
                        if (front) Put(buffer, at, ramp[1], 0.7f);
                        else if (strip && dv < 9 && (arrow + 48) % 48 < 4) Put(buffer, at, ramp[1], 0.75f);
                        else if (strip && come && shade > 0 && dv < half * (0.55f + 0.3f * shade)) Put(buffer, at, ramp[4], 0.35f + 0.45f * shade);
                        else if (come) Put(buffer, at, ramp[3], ((x + y) & 3) == 0 ? 0.62f : 0.48f);
                        else Put(buffer, at, ramp[3], 0.3f);
                        continue;
                    }
                    // 0: not reached; 1: reached; 2: its front; 3: a mark that is kept over the effects; 4: cut out; 5: a dim mark;
                    // 6: a mark in what is reached; 7: one of its own colour under the effects.
                    int kind = turned ? TurnedMark(field, fill, progress, next, wx, wy, u, v, length, half, rim, open, out var own)
                        : Mark(field, fill, progress, next, i, wx, wy, u, v, length, half, rim, hole, farX, farY, out own);
                    // (Where its arms lie over one another there is no gap to line.)
                    if (fill == WarnFill.KnightFork && share == Inside && (kind == 3 || kind == 5)) kind = come ? 1 : 0;
                    if (fill >= WarnFill.Arcs && fill < WarnFill.General)
                    {
                        PutTrio(buffer, top, at, ramp, kind, own, next, blink, length * half > 9000, filled - field.Fill[i], filled, x, y);
                        continue;
                    }
                    switch (kind)
                    {
                        case 0: Put(buffer, at, ramp[2], wash); break;
                        // (The colossus's floor is a dial of lines already: what is reached of it is even, without stripes.)
                        case 1: Put(buffer, at, ramp[2], fill >= WarnFill.Colossus && fill < WarnFill.Kyle ? hot + 0.025f : ((x + y) & 3) == 0 ? hot + 0.1f : hot); break;
                        case 2: Put(buffer, at, ramp[1], next ? 0.7f : 0.3f); break;
                        case 4: Put(buffer, at, ramp[3], next ? 0.1f : 0.05f); break;
                        case 5: Put(buffer, at, own ?? ramp[1], 0.38f); break;
                        case 6: Put(buffer, at, ramp[1], next ? 0.5f : 0.22f); break;
                        case 7: Put(buffer, at, own ?? ramp[3], next ? 0.75f : 0.3f); break;
                        default:
                            Put(buffer, at, own ?? ramp[0], next ? 0.95f : 0.35f);
                            if (top != null) Put(top, at, own ?? ramp[0], 0.9f);
                            break;
                    }
                }
        }

        // How long a blow burns where it has come to, and how long it takes over its whole shape, in seconds.
        const float Burns = 0.3f, Crosses = 0.13f;

        // The blow of one of these at an age in seconds, over (false) once it is out. Not the whole shape white as an
        // ordinary one is (HazardArt.Blast): its border for a moment, and the light only where this blow has its weight, so
        // that several at once leave the next border and whoever stands there to be seen.
        internal static bool Blow(HazardField field, Rgba[] ramp, WarnFill fill, float age, int seed, float strength, byte[] mask, byte[] buffer, float farX = 0, float farY = 0)
        {
            int w = field.Width, h = field.Height, scale = field.Scale, flicker = seed * 31 + (int)(age * 20);
            if (age > Burns + Crosses) return false;
            fill = Base(fill);
            Measure(field, fill, out float length, out float half, out float rim, out float hole, out float open);
            float line = 1 - age / 0.2f, wide = Math.Max(length, rim) > 300 || half > 150 ? 0.45f : 1;
            bool strip = (fill == WarnFill.Axis || fill == WarnFill.Plain) && length > half * 3;
            // What covers most of the hall lights it only a little.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = ((h - 1 - y) * w + x) * 4, depth = field.Depth[i];
                    buffer[at + 3] = 0;
                    byte share = mask == null ? Own : mask[i];
                    if (share == Foot) (depth, share) = (1, Own);
                    if (depth == 0 || share == Theirs || share == Rock) continue;
                    if (depth <= 2 && share == Own && line > 0)
                    {
                        Put(buffer, at, depth == 1 ? ramp[0] : ramp[1], (depth == 1 ? 1 : 0.6f) * line * Math.Min(1, strength * 1.6f));
                        continue;
                    }
                    float wx = (x + 0.5f - field.OriginX) * scale, wy = (field.OriginY - (y + 0.5f)) * scale;
                    float u = wx * field.Cos + wy * field.Sin, v = -wx * field.Sin + wy * field.Cos;
                    // The ends of a line stay lit till it is over, at the doors or gaps it runs between.
                    if (strip && (u < 3 || u > length - 3))
                    {
                        Put(buffer, at, ramp[1], 0.9f * (1 - age / (Burns + Crosses)));
                        continue;
                    }
                    Strike(field, fill, i, wx, wy, u, v, length, half, rim, hole, open, farX, farY, seed, out float arrives, out float weight);
                    float tau = age - Crosses * Math.Clamp(arrives, 0, 1);
                    if (tau < 0) continue;
                    float level = (1 - tau / Burns) * weight + (PixelNoise.Value(x >> 1, y >> 1, flicker) - 0.5f) * 0.16f * weight;
                    if (level > 0.74f) Put(buffer, at, ramp[0], 0.95f * strength);
                    else if (level > 0.55f) Put(buffer, at, ramp[1], 0.85f * strength);
                    else if (level > 0.36f) Put(buffer, at, ramp[2], 0.62f * strength * wide);
                    else if (level > 0.18f) Put(buffer, at, ramp[3], 0.42f * strength * wide);
                    // (No lattice left where a hand has shut or a thing been taken back.)
                    else if (level > 0.07f && ((x + y) & 1) == 0 && fill != WarnFill.Fingers && fill != WarnFill.Sand && fill < WarnFill.Arcs) Put(buffer, at, ramp[4], 0.35f * strength * wide);
                }
            return true;
        }

        // When a blow comes to a place in it (0 to 1 of Crosses) and how much of its light falls there (0 to 1).
        static void Strike(HazardField field, WarnFill fill, int i, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float open, float farX, float farY, int seed, out float arrives, out float weight)
        {
            float r = (float)Math.Sqrt(wx * wx + wy * wy), dv = Math.Abs(v), across = dv / Math.Max(1, half), along = u / Math.Max(1, length);
            switch (fill)
            {
                case WarnFill.Rays:
                {
                    // Four points, long ones to the corners' middles cut off at its sides, round a middle that stays dark.
                    float du = Math.Abs(u - length / 2), reach = Math.Max(1, length / 2), d = du + dv;
                    float spike = Math.Min(du, dv), thick = 5 * (1 - Math.Max(du, dv) / (reach * 1.05f)) + 0.6f;
                    arrives = 0.7f * d / (2 * reach);
                    weight = d < 5 ? 0 : d < 15 ? 1 : spike < thick ? 0.95f : Math.Abs(du - dv * reach / Math.Max(1, half)) < 1.4f && d < reach ? 0.7f : 0.24f;
                    break;
                }
                case WarnFill.Rim:
                {
                    // In from the rim, and out of the middle once it is all there.
                    float band = Math.Max(1, rim - hole), inward = (rim - r) / band;
                    arrives = inward;
                    weight = hole > 0 ? 0.3f + 0.5f * (1 - Math.Abs(2 * inward - 1)) : 0.3f + 0.7f * inward * inward;
                    break;
                }
                case WarnFill.Cross:
                {
                    float du = Math.Abs(u - length / 2) / Math.Max(1, length / 2);
                    arrives = du;
                    // The crossing goes up by itself (Magma): bright only at its very middle.
                    float core = Math.Abs(u - length / 2) + dv;
                    weight = core < half ? 0.2f + 0.8f * Math.Max(0, 1 - core / 16) : (0.6f - 0.3f * du) * (1 - 0.65f * across);
                    break;
                }
                case WarnFill.Axis:
                    arrives = along;
                    // A white core in a pale sheath, all of it as wide as it was warned of.
                    weight = across < 0.24f ? 1 : across > 0.86f ? 0.75f : 0.66f - 0.26f * across;
                    break;
                case WarnFill.Fingers:
                {
                    // Both sides shut on the middle, which is where it is brightest; the grain is that of bent fingers.
                    float a = (float)Math.Abs(Math.Atan2(v, u)), shut = a / Math.Max(0.1f, open);
                    arrives = 1 - shut;
                    weight = (a * r < 7 ? 1 : 0.24f + 0.3f * (1 - shut)) + (Frac(r / 26 + a * a * 1.6f) < 0.14f ? 0.3f : 0);
                    break;
                }
                case WarnFill.Sand:
                {
                    arrives = 1 - (float)Math.Floor(Math.Min(1, r / Math.Max(1, length)) * 14) / 14;
                    weight = PixelNoise.Hash((int)Math.Floor(u / 5), (int)Math.Floor(v / 5), 71) % 5 == 0 ? 0.9f : 0.24f;
                    break;
                }
                case WarnFill.Pair:
                    // Drawn together on the line between the two.
                    arrives = 1 - across;
                    weight = 0.2f + 0.8f * (1 - across) * (1 - across);
                    break;
                case WarnFill.Border:
                {
                    float side = Side(u, dv, r, length, half, rim, hole);
                    arrives = side / 90;
                    weight = side < 22 ? 1 - 0.7f * side / 22 : 0.2f;
                    break;
                }
                case WarnFill.Depths:
                {
                    double turn = Math.Atan2(wy - farY, wx - farX) / (2 * Math.PI) * 48;
                    arrives = field.Sweep[i] / 255f;
                    weight = Math.Abs(turn - Math.Round(turn)) < 0.09 ? 0.8f : field.Depth[i] < 12 ? 0.6f : 0.2f;
                    break;
                }
                case WarnFill.Slabs:
                    arrives = along;
                    weight = Frac(u / 32) < 0.07f || Frac(v / 32) < 0.07f ? 0.95f : field.Depth[i] < 8 ? 0.6f : 0.22f;
                    break;
                case WarnFill.Crack:
                {
                    float bend = half * 0.34f * ((float)Math.Sin(u * 0.045f) + 0.6f * (float)Math.Sin(u * 0.11f + 1.7f)) * Math.Min(1, u / 30), off = Math.Abs(v - bend) / Math.Max(1, half);
                    arrives = along;
                    weight = off < 0.16f ? 1 : 0.5f * (1 - off) + 0.12f;
                    break;
                }
                case WarnFill.Vent:
                {
                    float a = (float)Math.Atan2(v, u), far = r / Math.Max(1, rim);
                    arrives = far;
                    weight = (0.42f + 0.3f * (float)Math.Sin(a * 13 + seed)) * (1 - 0.35f * far) + (r < 22 ? 0.6f : 0);
                    break;
                }
                case WarnFill.Flow:
                    // Its middle ahead of its sides, and its sides the first to cool.
                    arrives = along + 0.25f * across * across;
                    weight = 0.5f * (1 - 0.7f * across * across);
                    break;
                case >= WarnFill.Arcs and < WarnFill.General:
                    StrikeTrio(field, fill, i, wx, wy, u, v, length, half, rim, hole, farX, farY, seed, out arrives, out weight);
                    break;
                default:
                    arrives = field.Sweep[i] / 255f;
                    weight = field.Depth[i] < 10 ? 0.62f : 0.34f;
                    if (fill < WarnFill.General) break;
                    var spot = new Spot(field, 1, true, i, true, 999, wx, wy, u, v, length, half, rim, hole);
                    if (fill < WarnFill.Knight) GeneralStrike(spot, fill, seed, ref arrives, ref weight);
                    else if (fill < WarnFill.Samurai) KnightStrike(spot, fill, seed, ref arrives, ref weight);
                    else if (fill < WarnFill.Colossus) SamuraiStrike(spot, fill, seed, ref arrives, ref weight);
                    else if (fill < WarnFill.Kyle) ColossusStrike(spot, fill, seed, ref arrives, ref weight);
                    else if (fill < WarnFill.Plague) KyleStrike(spot, fill, seed, ref arrives, ref weight);
                    else PlagueStrike(spot, fill, seed, ref arrives, ref weight);
                    break;
            }
        }

        // One pixel of a mark and all that is known of it, for the bosses whose fills have files of their own.
        readonly struct Spot
        {
            public readonly HazardField Field;
            // How far the warning has come (0 to 1); whether it lands next; the pixel's place in the field.
            public readonly float P;
            public readonly bool Next;
            public readonly int I;
            // Whether the front has passed here, and by how much (of 255).
            public readonly bool Come;
            public readonly int Behind;
            // From its place in pixels, y up; along it and across it (v: signed); its own measures (Measure). R, Dv, Du: how far
            // out, how far from the line down its middle, how far along from its middle.
            public readonly float X, Y, U, V, Length, Half, Rim, Hole, R, Dv, Du;

            public Spot(HazardField field, float p, bool next, int i, bool come, int behind, float x, float y, float u, float v, float length, float half, float rim, float hole)
            {
                (Field, P, Next, I, Come, Behind) = (field, p, next, i, come, behind);
                (X, Y, U, V) = (x, y, u, v);
                (Length, Half, Rim, Hole) = (Math.Max(1, length), Math.Max(1, half), Math.Max(1, rim), hole);
                (R, Dv, Du) = ((float)Math.Sqrt(x * x + y * y), Math.Abs(v), Math.Abs(u - length / 2));
            }
        }

        // Whether a shape is a whole circle or a ring; how far in from its side a place is, whatever it is.
        static bool Round(float length, float half, float rim) => half > rim * 0.9f && length > rim * 0.9f;

        static float Side(float u, float dv, float r, float length, float half, float rim, float hole) =>
            Round(length, half, rim) ? Math.Min(rim - r, hole > 0 ? r - hole : rim) : Math.Min(half - dv, Math.Min(u, length - u));

        static float Frac(float v) => v - (float)Math.Floor(v);

        // How long the notches on a round mark's rim are, and how deep from its sides a wide one is bright, in pixels.
        const float Notch = 7, Lit = 12;

        // How far from its middle a flood that covers the whole hall is first seen, in pixels: past the edge of the screen.
        const float FloodFrom = 208;

        // What a pixel is of one that fills another way (Turned). The numbers are Mark's.
        static int TurnedMark(HazardField field, WarnFill fill, float p, bool next, float wx, float wy, float u, float v, float length, float half, float rim, float open, out Rgba? own)
        {
            own = null;
            float dv = Math.Abs(v), r = (float)Math.Sqrt(wx * wx + wy * wy), du = Math.Abs(u - length / 2), s = Math.Max(1, field.Scale);
            switch (fill)
            {
                case WarnFill.FloodIn:
                {
                    // An uneven edge of lava, bright where it runs, streaks of it behind.
                    double turn = Math.Atan2(wy, wx);
                    float left = Math.Min(rim, FloodFrom) * (1 - p);
                    float edge = left + Math.Min(9, left * 0.22f) * (float)(0.6 * Math.Sin(turn * 7 + p * 5) + 0.4 * Math.Sin(turn * 13 - p * 7));
                    if (r < edge) return 0;
                    if (r < edge + 5 * s) return 2;
                    int ray = (int)Math.Floor((turn / (2 * Math.PI) + 0.5) * 96);
                    return r < edge + 10 + 46 * PixelNoise.Hash(ray, 3, 29) % 8 / 8f && PixelNoise.Hash(ray, 5, 31) % 3 == 0 ? 6 : 1;
                }
                case WarnFill.FingersIn:
                {
                    // Fingers of one side lie in the gaps of the other's; round tips ahead, two joints behind each.
                    const float finger = 44;
                    float a = (float)Math.Abs(Math.Atan2(v, u)), across = Frac(r / finger + (v < 0 ? 0.5f : 0)) * 2 - 1;
                    float tip = finger * 0.42f * (1 - (float)Math.Sqrt(Math.Max(0, 1 - across * across)));
                    // Not all of one length, till they are shut.
                    tip += (((int)Math.Floor(r / finger + (v < 0 ? 0.5f : 0)) & 3) switch { 0 => 16, 1 => 5, 2 => 0, _ => 9 }) * (1 - p * p);
                    float into = (a - open * (1 - 1.06f * p)) * r - tip;
                    if (into < 0) return 0;
                    if (into < 4) return 2;
                    if (Math.Abs(across) > 0.93f) return into < 60 ? 0 : 6;
                    return Math.Abs(into - 24) < 1 || Math.Abs(into - 48) < 1 ? 6 : 1;
                }
                case WarnFill.RaysIn:
                {
                    if (next && (du < 5 && dv < 1 || dv < 5 && du < 1)) return 3;
                    float reach = length / 2, square = du + dv, left = 7 + (reach + half) * (1 - p);
                    if (square < left) return 0;
                    if (square < left + 3) return 2;
                    if (Math.Abs(du - dv * reach / Math.Max(1, half)) >= 1.6f) return 1;
                    return next && square < left + 40 ? 3 : 6;
                }
                case WarnFill.PairIn:
                {
                    if (next && half - dv < 5) return 3;
                    float from = v + half, left = half * (1 - p);
                    if (half < length && Math.Max(du, from) is > 11 and < 14 && from < 14) return next ? 3 : 5;
                    if (dv < left) return next && dv < 0.8f && Frac(u / 10) < 0.5f ? 5 : 0;
                    if (dv < left + 4) return 2;
                    return Frac((dv - du * 0.7f) / 14) < 0.14f ? 6 : 1;
                }
                case WarnFill.SandBack:
                {
                    float cu = Math.Min(u, length - u), cv = half - dv;
                    bool cone = open > 0.1f && half > length * 0.3f && rim > 200;
                    if (!cone && cu > 2 && cv > 2 && cu < 10 && cv < 10 && (cu < 5 || cv < 5))
                    {
                        own = Gold;
                        return next ? 3 : 5;
                    }
                    // Fourteen steps back along the way it came.
                    float along = Math.Min(0.999f, (length > half * 1.5f && rim < 200 ? u : r) / Math.Max(1, length)) * 14, back = 14 * (1 - p);
                    float step = (float)Math.Floor(along), at = (float)Math.Ceiling(back);
                    if (step < at) return Frac(along) < 0.07f ? 5 : 0;
                    if (step < at + 0.5f && Frac(along) < Math.Min(0.4f, 5 * 14 / Math.Max(1, length))) return 2;
                    int cx = (int)Math.Floor(u / 6 + p * 9), cy = (int)Math.Floor(v / 6);
                    if (PixelNoise.Hash(cx, cy, 71) % 7 != 0 || Frac(u / 6 + p * 9) >= 0.34f || Frac(v / 6) >= 0.34f) return 1;
                    own = Sand;
                    return next ? 3 : 5;
                }
            }
            return 0;
        }

        // What a warning's pixel is, by the rule every warning is read by: it fills from the same place the same way with the
        // same front (HazardArt.Warn). Ahead of the front nothing changes, on it there is only the front, and what is a
        // blow's own is what the front leaves behind it.
        static int Mark(HazardField field, WarnFill fill, float p, bool next, int i, float wx, float wy, float u, float v, float length, float half, float rim, float hole, float farX, float farY, out Rgba? own)
        {
            own = null;
            int filled = (int)(p * 255), behind = filled - field.Fill[i];
            bool come = p > 0 && behind >= 0;
            if (come && behind < field.Front) return 2;
            float dv = Math.Abs(v), r = (float)Math.Sqrt(wx * wx + wy * wy), du = Math.Abs(u - length / 2);
            int plain = come ? 1 : 0;
            switch (fill)
            {
                case WarnFill.Rays:
                {
                    // The middle: a small cross, there from the first.
                    if (next && (du < 5 && dv < 1 || dv < 5 && du < 1)) return 3;
                    if (!come || du <= 6) return plain;
                    return Math.Abs(du - dv * length / 2 / Math.Max(1, half)) < 1.6f ? next ? 3 : 5 : 1;
                }
                case WarnFill.Rim:
                {
                    // The bigger the circle the more notches.
                    double notches = Math.Max(8, Math.Round(2 * Math.PI * rim / 20)), way = Math.Atan2(wy, wx) / (2 * Math.PI);
                    double off = Math.Abs(way * notches - Math.Round(way * notches)) / notches * 2 * Math.PI * r;
                    if (off >= 1.1 || rim - r >= Math.Min(Notch, 3 + (rim - hole) * 0.12f)) return plain;
                    own = Tick;
                    return next ? 3 : 5;
                }
                case WarnFill.Cross:
                    if (du + dv < half) return 4;
                    if (half - dv < 7 && Frac(du / 16) < 0.13f) return come && next ? 3 : 5;
                    return plain;
                case WarnFill.Axis:
                    if (!come) return 0;
                    return dv < 1.2f ? next ? 3 : 5 : dv < half * 0.45f ? 1 : 0;
                case WarnFill.Fingers:
                {
                    // Bent the way fingers are, four to a side.
                    float a = (float)Math.Abs(Math.Atan2(v, u));
                    return come && Frac(r / 26 + a * a * 1.6f) < 0.12f ? 6 : plain;
                }
                case WarnFill.Sand:
                {
                    float cu = Math.Min(u, length - u), cv = half - dv;
                    if (cu > 2 && cv > 2 && cu < 10 && cv < 10 && (cu < 5 || cv < 5))
                    {
                        own = Gold;
                        return next ? 3 : 5;
                    }
                    if (!come) return 0;
                    int cx = (int)Math.Floor(u / 6 + p * 9), cy = (int)Math.Floor(v / 6);
                    if (PixelNoise.Hash(cx, cy, 71) % 7 != 0 || Frac(u / 6 + p * 9) >= 0.34f || Frac(v / 6) >= 0.34f) return 1;
                    own = Sand;
                    return next ? 3 : 5;
                }
                case WarnFill.Pair:
                {
                    if (next && half - dv < 5) return 3;
                    // The half of a square on the side it is folded over to: the other one lies there.
                    float from = v + half;
                    if (half < length && Math.Max(du, from) is > 11 and < 14 && from < 14) return next ? 3 : 5;
                    return come && Frac((dv - du * 0.7f) / 14) < 0.14f ? 6 : plain;
                }
                case WarnFill.Border:
                {
                    float side = Side(u, dv, r, length, half, rim, hole);
                    // Specks near the side of a wide band, drawn out toward it.
                    if (!Round(length, half, rim) && side < 26 && PixelNoise.Hash((int)Math.Floor(u / 11), (int)Math.Floor(v / 11), 37) % 5 == 0
                        && (half - dv < Math.Min(u, length - u) ? Frac(u / 11) < 0.12f : Frac(v / 11) < 0.12f)) return 6;
                    return side < Lit ? plain : come ? 0 : 4;
                }
                case WarnFill.Depths:
                {
                    double turn = Math.Atan2(wy - farY, wx - farX) / (2 * Math.PI) * 48;
                    return Math.Abs(turn - Math.Round(turn)) < 0.1 ? come ? 6 : 1 : plain;
                }
                case WarnFill.Slabs:
                    // The seams dark.
                    return Frac(u / 32) < 0.05f || Frac(v / 32) < 0.05f ? 4 : plain;
                case WarnFill.Crack:
                {
                    // The crack the fire comes out of, dark where it has not come yet.
                    float bend = half * 0.34f * ((float)Math.Sin(u * 0.045f) + 0.6f * (float)Math.Sin(u * 0.11f + 1.7f)) * Math.Min(1, u / 30);
                    if (Math.Abs(v - bend) < 0.8f + 1.3f * (1 - u / Math.Max(1, length)))
                    {
                        // White only where it is opening just now, the fire standing in it behind that.
                        if (come) return next && (behind - field.Front) * length / 255 < 26 ? 3 : 6;
                        own = Under;
                        return next ? 5 : 1;
                    }
                    // A branch every so far, one side and the other.
                    float br = Frac(u / 44), side = ((int)(u / 44) & 1) == 0 ? 1 : -1;
                    if (br < 0.45f && Math.Abs((v - bend) * side - br * 44 * 0.9f) < 1.1f) return come ? 6 : 1;
                    return plain;
                }
                case WarnFill.Vent:
                    // The vent's own lip, hot from the first; tongues of fire behind the front.
                    if (next && r > 9 && r < 11.5f) return 3;
                    return come && r > 14 && Math.Sin(Math.Atan2(v, u) * 13 + 0.6 * Math.Sin(r * 0.09)) > 0.86 ? 6 : plain;
                case WarnFill.Flow:
                    // Waves lying behind the front, their middles ahead.
                    return come && Frac((u + v * v / Math.Max(1, half) * 0.6f) / 22) < 0.1f ? 6 : plain;
                case >= WarnFill.Arcs and < WarnFill.General:
                    return MarkTrio(field, fill, p, i, wx, wy, u, v, length, half, rim, hole, farX, farY, plain, out own);
                default:
                    if (fill < WarnFill.General) return plain;
                    var spot = new Spot(field, p, next, i, come, behind, wx, wy, u, v, length, half, rim, hole);
                    return fill < WarnFill.Knight ? GeneralMark(spot, fill, out own) : fill < WarnFill.Samurai ? KnightMark(spot, fill, out own)
                        : fill < WarnFill.Colossus ? SamuraiMark(spot, fill, out own) : fill < WarnFill.Kyle ? ColossusMark(spot, fill, out own)
                        : fill < WarnFill.Plague ? KyleMark(spot, fill, out own) : PlagueMark(spot, fill, out own);
            }
        }
    }
}
