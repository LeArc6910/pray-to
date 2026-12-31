using System;

namespace Game.Client
{
    // What is seen on a mark's inside once its filling has reached there (Docs/EffectReview). Never where the filling
    // starts or which way it goes: that is WarnWay's.
    enum WarnGrain : byte
    {
        // The shared one: stripes behind a bright line (HazardArt.Warn).
        Plain,
        // A pillar coming over: short splits that run out along the way it falls.
        Split,
        // Something coming up out of the floor, or a blow that bursts it: splits out from the middle.
        Burst,
        // Something coming down on it: a shadow that grows from the middle.
        Drop,
        // An arm right round: strokes that thin out the way it goes.
        Wind,
        // The whole of a hall: hardly more than its edge, for what matters is where it is safe.
        Whole,
        // A shock through the floor: thin rings running out to an edge that stands still.
        Ripple,
        // Flagstones lifting one after another from the middle.
        Tiles,
        // A beam: both of its sides, and a thread down the middle.
        Beam,
        // Something heavy rolling: clusters of broken stone along its way.
        Rubble,
        // Crystal growing: facets that close from the edge along the way it runs.
        Facet,
        // Jaws: teeth along both sides, that shut with the filling when it comes from there (WarnWay.Shut).
        Teeth,
        // Silk: the threads of a web between spokes; along a band, threads drawn taut to a knot and back.
        Web,
        // A note: two waves going out as the crystal's own six sides.
        Echo,
        // Two that meet: a dashed rail down either side.
        Cross,
        // Venom: beads that run out from where it is shot.
        Bead,
    }

    // Which way a mark fills. Out is everyone's (HazardField.Fill: from a circle's middle, a wedge's tip, a band's start) and
    // the rule. The others were each approved by the owner for the blows named here and for no more (2026-12-31,
    // Docs/EffectReview): another blow takes one only once they have said yes to it.
    enum WarnWay : byte
    {
        Out,
        // A circle's rim draws in to its middle, shut as what falls lands: the warden's falling rocks and its ceiling's
        // pillars, the queen coming down.
        In,
        // A wedge from the side the arm comes from round to the other: the warden's sweep.
        Round,
        // A wedge from both its sides to its middle, as jaws do: the queen's bite.
        Shut,
        // A band from both its ends to its middle, where two lights meet: the queen's crystal cross.
        Meet,
    }

    // A boss's own way of filling its marks (the cave warden's, the crystal queen's). Four things hold for all of them:
    // the filling grows behind a bright front as everyone's does (from everyone's place, but for WarnWay's few), and nothing of
    // the grain runs ahead of it; stripes lie only near the edge, so that whoever stands inside is seen; where two lie over each
    // other the ground is coloured once, by the one that lands first; and those that land later are fainter than the one that is
    // next.
    static class BossWarnArt
    {
        const float StripeDeep = 10;

        // glass: the crystal queen's. What is not next has a dotted edge, and a mark so wide that its pixels are drawn
        // larger has no edge here (BossFx.QueenEdge draws it, a pixel wide).
        // cover: for each pixel whether a mark that lands sooner lies there (1: its inside is not drawn, 2: nor its edge,
        // since both land at once and are one shape, 3: its edge thinly). next: it is the next to land.
        public static void Warn(HazardField field, WarnTone tone, WarnGrain grain, float progress, bool blink, bool next, byte[] cover, float gridX, float gridY, byte[] buffer, bool flip, bool glass = false, WarnWay way = WarnWay.Out)
        {
            var ramp = HazardArt.Tone(tone);
            int w = field.Width, h = field.Height, filled = (int)(progress * 255);
            float extent = 1, start = field.Form == HazardForm.Donut || field.Form == HazardForm.Gapped ? float.MaxValue : 0;
            for (int i = 0; i < field.Depth.Length; i++)
            {
                if (field.Depth[i] == 0) continue;
                float reach = Reach(field, i, w);
                extent = Math.Max(extent, reach);
                start = Math.Min(start, reach);
            }
            way = WayOn(field.Form, way);
            float firm = next ? 1 : 0.62f, wash = grain == WarnGrain.Whole ? 0.07f : next ? 0.15f : 0.1f, done = grain == WarnGrain.Whole ? 0.13f : next ? 0.25f : 0.14f;
            int rim = !glass || field.Scale == 1 ? 2 : field.Scale == 2 ? 1 : 0;
            float deep = glass ? StripeDeep / field.Scale : StripeDeep;
            if (glass && grain == WarnGrain.Whole) (wash, done) = (0.1f, 0.18f);
            // The widest ones lie on her dark sky, and one side must be told from the other at a glance.
            if (glass && field.Scale >= 4) (wash, done) = (wash * 1.35f, done * 1.25f);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = row + x * 4, depth = field.Depth[i], over = cover == null ? 0 : cover[i];
                    float wide = 1;
                    int due = depth == 0 ? 0 : Due(field, way, i, extent, out wide);
                    bool behind = depth != 0 && due <= filled && progress > 0, leads = behind && due > filled - field.Front * wide;
                    if (depth == 0 || depth > rim && over != 0 || over == 2)
                    {
                        // Where a sooner one colours the ground, this one's front is still seen to run out, thinly.
                        if (over == 1 && leads)
                        {
                            HazardArt.Put(buffer, at, ramp[1], 0.3f);
                            continue;
                        }
                        buffer[at + 3] = 0;
                        continue;
                    }
                    bool dots = glass && !next && (depth == 2 || ((x >> 2 ^ y >> 2) & 1) != 0);
                    if (depth <= rim && !dots)
                    {
                        float thin = over == 3 ? 0.5f : firm;
                        HazardArt.Put(buffer, at, depth == 1 ? blink && next ? ramp[0] : ramp[1] : ramp[3], (depth == 1 ? 0.95f : 0.72f) * thin);
                        continue;
                    }
                    if (leads)
                    {
                        HazardArt.Put(buffer, at, ramp[1], next ? 0.8f : 0.5f);
                        continue;
                    }
                    float a = !behind ? wash : blink && next ? grain == WarnGrain.Whole ? 0.26f : 0.4f : done;
                    var color = ramp[2];
                    // Stripes behind the front and at the edge only, thinning as they go in.
                    if (behind && depth <= deep && ((x + y) & 3) == 0) a = Math.Max(a, (glass && field.Scale > 1 ? 0.3f : 0.46f) * firm * (1 - 0.6f * Math.Max(0, depth - 3) / deep));
                    float line = Grain(field, grain, way, x, y, i, progress, extent, start, behind, (progress - due / 255f) * (extent - start) / wide, gridX, gridY, out int shade);
                    if (line > 0)
                    {
                        color = ramp[shade];
                        a = Math.Max(a, line * (next ? 0.85f : 0.42f));
                    }
                    HazardArt.Put(buffer, at, color, a);
                }
            }
        }

        // Everyone's where the shape has no such way.
        internal static WarnWay WayOn(HazardForm form, WarnWay way) => way switch
        {
            WarnWay.In when form == HazardForm.Circle => way,
            WarnWay.Round or WarnWay.Shut when form == HazardForm.Cone => way,
            WarnWay.Meet when form == HazardForm.Band => way,
            _ => WarnWay.Out,
        };

        // When the front comes to a pixel, 0 to 255 of the mark's time. wide: how many times faster than everyone's it is due from
        // one pixel to the next there, so that the front is drawn as thick.
        internal static int Due(HazardField f, WarnWay way, int i, float extent, out float wide)
        {
            wide = 1;
            switch (way)
            {
                case WarnWay.In: return 255 - f.Fill[i];
                case WarnWay.Meet:
                    wide = 2;
                    return Math.Min(f.Fill[i], 255 - f.Fill[i]) * 2;
                case WarnWay.Round:
                case WarnWay.Shut:
                {
                    // How far round the whole wedge is where the pixel lies; near the tip no less than a part of it, or all of
                    // that is front.
                    float round = Math.Max(0.3f * extent, Reach(f, i, f.Width)) * f.Turn;
                    wide = extent / Math.Max(1, round) * (way == WarnWay.Shut ? 2 : 1);
                    return way == WarnWay.Round ? f.Sweep[i] : Math.Min(f.Sweep[i], 255 - f.Sweep[i]) * 2;
                }
                default: return f.Fill[i];
            }
        }

        internal static float Reach(HazardField f, int i, int w)
        {
            float wx = i % w + 0.5f - f.OriginX, wy = f.OriginY - (i / w + 0.5f);
            return f.Form == HazardForm.Band ? wx * f.Cos + wy * f.Sin : (float)Math.Sqrt(wx * wx + wy * wy);
        }

        static float Rnd(int a, int b, int c = 0)
        {
            uint n = (uint)(a * 374761393 + b * 668265263 + c * 1274126177);
            n = (n ^ n >> 13) * 1274126177;
            return ((n ^ n >> 16) & 0xFFFF) / 65536f;
        }

        // How strongly the grain's own line lies on a pixel (0: not), and which of the ramp it takes.
        static float Grain(HazardField f, WarnGrain grain, WarnWay way, int x, int y, int i, float p, float extent, float start, bool behind, float lag, float gridX, float gridY, out int shade)
        {
            shade = 1;
            float wx = x + 0.5f - f.OriginX, wy = f.OriginY - (y + 0.5f);
            float u = wx * f.Cos + wy * f.Sin, v = -wx * f.Sin + wy * f.Cos, d = (float)Math.Sqrt(wx * wx + wy * wy);
            bool band = f.Form == HazardForm.Band;
            // lag: how far behind the front the pixel lies, in pixels.
            float along = band ? u : d;
            if (way == WarnWay.Out) lag = start + p * (extent - start) - along;
            // Ahead of it only what stands still and tells the way or the width of a band: its far end, its sides.
            if (!behind && !(way == WarnWay.In && grain == WarnGrain.Drop) && !(band && (grain == WarnGrain.Split || grain == WarnGrain.Beam || grain == WarnGrain.Rubble))) return 0;
            switch (grain)
            {
                case WarnGrain.Split when band:
                {
                    // Where it starts, and the end it will reach.
                    if (u < 4 && lag > 0) return 0.8f;
                    if (u > extent - 6) return 0.4f;
                    int lane = (int)Math.Floor(v / 13f);
                    float off = v - lane * 13f - 6.5f;
                    int joint = (int)Math.Floor((u + 40 * Rnd(lane, 3)) / 11f);
                    float bend = Lerp(Rnd(lane, joint), Rnd(lane, joint + 1), (u + 40 * Rnd(lane, 3)) / 11f - joint) * 8 - 4;
                    if (lag < 0 || Rnd(lane, joint, 7) < 0.3f || Math.Abs(off - bend) > (lag < 16 ? 1f : 0.6f)) return 0;
                    shade = lag < 10 ? 0 : lag < 48 ? 1 : 4;
                    return lag < 10 ? 0.9f : lag < 48 ? 0.75f : 0.6f;
                }
                case WarnGrain.Split:
                case WarnGrain.Burst:
                {
                    int n = Math.Clamp((int)(extent * 6.28f / 46), 5, 15);
                    float turn = (float)(Math.Atan2(wy, wx) / (2 * Math.PI)) * n + n;
                    int spoke = (int)turn;
                    float joints = d / 12f + Rnd(spoke, 9);
                    int joint = (int)joints;
                    float bend = Lerp(Rnd(spoke, joint, 1), Rnd(spoke, joint + 1, 1), joints - joint) * 0.5f + 0.25f;
                    float off = Math.Abs(turn - spoke - bend) * 6.28f / n * d;
                    float reach = extent * (0.72f + 0.28f * Rnd(spoke, 4));
                    if (lag < 0 || d > reach || d < 4 || off > (lag < 12 ? 1.1f : 0.65f)) return 0;
                    shade = lag < 8 ? 0 : lag < 34 ? 1 : 4;
                    return lag < 34 ? 0.85f : 0.6f;
                }
                case WarnGrain.Drop:
                {
                    // The shadow of what comes, wider and darker: behind the front, or in the middle of the rim that draws in on it.
                    if (d >= extent * 0.62f * p + 2) return 0;
                    shade = 4;
                    return 0.2f + 0.3f * p;
                }
                case WarnGrain.Wind:
                {
                    if (f.Form != HazardForm.Cone) goto case WarnGrain.Burst;
                    // Short strokes across the wedge, each thinning out the way the arm goes; seen once the front has passed.
                    const float each = 34;
                    int lane = (int)(d / 12);
                    float round = f.Sweep[i] / 255f * extent * 1.2f / each + Rnd(lane, 5);
                    int stroke = (int)Math.Floor(round);
                    float gone = (round - stroke) / (0.55f + 0.35f * Rnd(lane, stroke, 8)), off = d - lane * 12 - 3 - 6 * Rnd(lane, stroke, 6);
                    if (lane == 0 || gone > 1 || Rnd(lane, stroke, 3) < 0.25f || off < 0 || off > 0.6f + 1.8f * (1 - gone)) return 0;
                    shade = lag < 20 ? 0 : 1;
                    return (lag < 20 ? 0.9f : 0.62f) * (1 - 0.6f * gone);
                }
                case WarnGrain.Whole:
                    return 0;
                case WarnGrain.Ripple:
                {
                    if (lag < 0) return 0;
                    float ring = lag % 15f;
                    if (lag > 62 || ring > 1.1f) return 0;
                    return 0.62f * (1 - lag / 70f);
                }
                case WarnGrain.Tiles:
                {
                    // The floor's own joints, lit a stone at a time.
                    float tile = TileArt.Size / (float)f.Scale, tx = wx / tile + gridX, ty = wy / tile + gridY;
                    int cx = (int)Math.Floor(tx), cy = (int)Math.Floor(ty);
                    float mx = (cx + 0.5f - gridX) * tile, my = (cy + 0.5f - gridY) * tile, own = p * extent - (float)Math.Sqrt(mx * mx + my * my) - 8 * Rnd(cx, cy, 2);
                    if (own < 0) return 0;
                    float px = (tx - cx) * tile, py = (ty - cy) * tile;
                    float lift = own < 20 ? 2 : 1;
                    bool top = py > tile - 1 - lift && py <= tile - lift, left = px < 1, low = py < lift;
                    if (low) { shade = 4; return own < 20 ? 0.75f : 0.5f; }
                    if (!top && !left) return 0;
                    shade = own < 20 ? 0 : 1;
                    return own < 20 ? 0.85f : 0.42f;
                }
                case WarnGrain.Beam when band:
                {
                    float side = Math.Abs(v), half = Half(f, extent);
                    if (side < 0.8f) { shade = 0; return lag > 0 ? 0.95f : 0; }
                    if (side > half - 5 && side < half - 3.6f) return lag > 0 ? 0.8f : 0.4f;
                    if (lag > 0 && lag < 40 && side < 3 + lag * 0.12f && ((int)(u + side) & 7) < 3) return 0.6f;
                    return 0;
                }
                case WarnGrain.Rubble when band:
                {
                    // Splinters in clusters across its way, each row lit as it is reached and dull once passed.
                    int cell = (int)Math.Floor(u / 15f), lane = (int)Math.Floor((v + 7 * (cell & 1)) / 14f);
                    if (u > extent - 6) return 0.4f;
                    if (Rnd(cell, lane, 3) < 0.35f) return 0;
                    float fx = u - cell * 15f - 7.5f - 4 * (Rnd(cell, lane, 4) - 0.5f), fy = v + 7 * (cell & 1) - lane * 14f - 7f - 4 * (Rnd(cell, lane, 5) - 0.5f);
                    // An arrow of stone: its point the way it rolls.
                    float s = 3.2f + 2 * Rnd(cell, lane, 6), inside = s - Math.Abs(fy) * 1.2f - Math.Abs(fx) * 0.6f - (fx < 0 ? 0 : 0.35f * fx);
                    if (inside < 0) return 0;
                    if (lag < 0) { shade = 3; return 0.4f; }
                    shade = lag < 14 ? fy > 0 ? 0 : 1 : fy > 0 ? 2 : 3;
                    return lag < 14 ? 0.95f : 0.45f;
                }
                case WarnGrain.Facet:
                {
                    // Three families of lines, as light in cut crystal: only where the growth has been.
                    float a1 = band ? u + v * 1.7f : (float)(Math.Atan2(wy, wx) * extent * 0.35f) + d * 0.7f, a2 = band ? u - v * 1.7f : (float)(Math.Atan2(wy, wx) * extent * 0.35f) - d * 0.7f;
                    float one = Math.Abs(Wrap(a1, 34) - 17), two = Math.Abs(Wrap(a2, 34) - 17);
                    float edge = band ? 1.4f : 1f;
                    if (one > edge && two > edge) return 0;
                    shade = lag < 18 ? 0 : 1;
                    return lag < 18 ? 0.8f : Math.Max(0.16f, 0.45f - lag * 0.004f);
                }
                case WarnGrain.Teeth:
                {
                    if (f.Form != HazardForm.Cone) goto case WarnGrain.Burst;
                    // Along both sides of the wedge, points inward, standing still: seen as the front goes by them from the tip out.
                    float side = f.Sweep[i] / 255f, near = Math.Min(side, 1 - side) * 2;
                    float pitch = extent / 7f, tooth = Math.Abs(Wrap(d + (side < 0.5f ? 0 : pitch / 2), pitch) - pitch / 2) / (pitch / 2);
                    // Shutting, their roots come in with the front and their points are on it.
                    if (way == WarnWay.Shut)
                    {
                        float bite = p - 0.42f * p * tooth;
                        if (d < extent * 0.16f || near > bite) return 0;
                        bool lip = near > bite - 0.04f - 1.6f / Math.Max(8, d);
                        shade = lip ? 0 : 1;
                        return lip ? 0.9f : near > bite - 0.3f ? 0.24f : 0;
                    }
                    float tip = 0.1f + 0.42f * (1 - tooth);
                    if (d < extent * 0.16f || near > tip) return 0;
                    bool rim = near > tip - 0.05f - 1.6f / Math.Max(8, d);
                    shade = rim ? 0 : 1;
                    return rim ? 0.85f : 0.3f;
                }
                case WarnGrain.Web when band:
                {
                    float half = Half(f, extent), side = Math.Abs(v);
                    // The thread down the middle, knotted, and short ones hanging in from both edges.
                    float knot = Math.Abs(Wrap(u, 48) - 24) + side;
                    if (knot < 3.4f) { shade = lag > 0 ? 0 : 1; return lag > 0 ? 0.95f : 0.55f; }
                    if (side < 0.8f) { shade = lag > 0 && lag < 30 ? 0 : 1; return lag > 0 ? 0.75f : 0.35f; }
                    if (side < half - 11) return 0;
                    float slack = lag > 0 && lag < 40 ? 0 : 5, hang = (side - half + 11) / 11;
                    if (Wrap(u + slack * hang * hang, 16) > 1.1f) return 0;
                    shade = lag > 0 && lag < 40 ? 0 : 1;
                    return lag > 0 ? lag < 40 ? 0.85f : 0.5f : 0.3f;
                }
                case WarnGrain.Echo when band:
                {
                    // Bars across it, bent at the middle, going out from the queen one behind the other.
                    float bent = lag - 5 - Math.Abs(v) * 0.5f, back = bent - 20;
                    if (Math.Abs(bent) < 1.1f) { shade = 0; return 0.9f; }
                    if (Math.Abs(back) < 0.9f) return 0.6f;
                    return bent > 40 && Wrap(bent, 20) < 1.1f ? 0.25f : 0;
                }
                case WarnGrain.Echo:
                {
                    float hex = Math.Max(Math.Abs(wx), Math.Max(Math.Abs(wx * 0.5f + wy * 0.866f), Math.Abs(wx * 0.5f - wy * 0.866f))) / 0.93f;
                    float first = start + p * (extent - start) - 6 - hex, second = first - 22;
                    if (Math.Abs(first) < 1.1f) { shade = 0; return 0.95f; }
                    return Math.Abs(second) < 0.9f ? 0.65f : 0;
                }
                case WarnGrain.Cross when band:
                {
                    float half = Half(f, extent), side = Math.Abs(v);
                    if (Math.Abs(side - half * 0.45f) > 0.8f || Wrap(way == WarnWay.Meet ? Math.Min(u, extent - u) : u, 14) > 8) return 0;
                    shade = lag < 24 ? 0 : 1;
                    return lag < 24 ? 0.85f : 0.5f;
                }
                case WarnGrain.Bead:
                {
                    float unit = 1f / f.Scale, lane, off, far = along;
                    if (band)
                    {
                        lane = (float)Math.Floor(v / (12 * unit));
                        off = v - (lane + 0.5f) * 12 * unit;
                    }
                    else
                    {
                        // Lanes a turn apart; far out, where they would part, each has another beside it.
                        int n = d < 70 * unit ? 24 : d < 150 * unit ? 48 : 96;
                        float turn = (float)(Math.Atan2(wy, wx) / (2 * Math.PI)) * n + n;
                        lane = (float)Math.Floor(turn);
                        off = (turn - lane - 0.5f) * 6.28f / n * d;
                    }
                    float gap = 26 * unit, place = Wrap(far - p * extent - Rnd((int)lane, 5) * gap, gap) - gap / 2, size = 2.3f * Math.Max(unit, 0.5f);
                    float inside = size - (float)Math.Sqrt(place * place + off * off);
                    if (inside < 0) return 0;
                    shade = lag < 40 * unit ? 0 : 1;
                    return 0.62f;
                }
                case WarnGrain.Web:
                {
                    int n = 12;
                    float turn = (float)(Math.Atan2(wy, wx) / (2 * Math.PI)) * n + n, across = Math.Abs(turn - (float)Math.Round(turn)) * 6.28f / n * d;
                    float sag = (float)Math.Sin((turn - Math.Floor(turn)) * Math.PI), rung = d + 4 * sag;
                    if (lag < 0) return 0;
                    if (across < 0.7f) { shade = lag < 12 ? 0 : 1; return lag < 12 ? 0.9f : 0.42f; }
                    if (Wrap(rung, 16) < 1.1f) { shade = lag < 12 ? 0 : 1; return lag < 12 ? 0.9f : 0.36f; }
                    return 0;
                }
                default:
                    if (grain != WarnGrain.Plain && band) goto case WarnGrain.Split;
                    return 0;
            }
        }

        static float Half(HazardField f, float extent)
        {
            // A band's box is its length and width turned; which of the two is known gives the other.
            float c = Math.Abs(f.Cos), s = Math.Abs(f.Sin);
            return s < 0.7f ? (f.Height - extent * s) / Math.Max(0.1f, c) / 2 : (f.Width - extent * c) / Math.Max(0.1f, s) / 2;
        }

        static float Wrap(float v, float by) => v - by * (float)Math.Floor(v / by);

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
