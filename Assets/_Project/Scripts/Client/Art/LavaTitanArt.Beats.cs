using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the lava titan's on its way, as its mark tells it (WorldView.LavaTitan.Rocks.cs).
    sealed class TitanStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly LavaTitanPose Blow;
        // The way it turns for it; none for a blow round itself.
        public readonly Game.Core.Vec2 Way;

        public TitanStroke(int cause, int beat, float shown, float lands, LavaTitanPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Way) = (cause, beat, shown, lands, blow, way);
    }

    // The lava titan on the beats of its attacks (Docs/Bosses.md 용암 거인): the whole body wound up again for each blow it
    // makes itself, and the boulders it throws.
    static partial class LavaTitanArt
    {
        // Longest it stays down where it struck before it winds up for the next.
        const float StaysDown = 0.3f;
        // What the next blow needs to be drawn back and swung: blows closer together than this and that leave it down less.
        const float DrawsBack = 0.3f;

        // Its blow for a beat; null for what comes of itself (splinters, what wells up, what falls after).
        public static LavaTitanPose? BlowOfBeat(string attack, string beat)
        {
            bool Is(string name) => beat.StartsWith(name, StringComparison.Ordinal);
            // Its finishers' own: called down out of the sky, the lava of the whole crater beaten up with both fists, and
            // what comes of itself.
            if (Is("fall")) return LavaTitanPose.Hurl;
            if (Is("flood") && attack == "fire_rain") return LavaTitanPose.Smash;
            if (Is("shard") || Is("lava_boil") || Is("ember") || Is("vein") || Is("spurt")) return null;
            // A stone: smashed out of the floor, flung up at the roof, or stamped loose.
            if (Is("boulder")) return attack switch { "meteor" or "charge" => LavaTitanPose.Hurl, "fire_rain" => LavaTitanPose.Smash, "rift" => LavaTitanPose.Stomp, _ => LavaTitanPose.Smash };
            // Its heat: the arms crossed tight over the heart, then thrown wide.
            if (Is("heat")) return LavaTitanPose.Flare;
            if (Is("roll")) return LavaTitanPose.Sweep;
            // Its lava: torn out of the floor at its feet, or breaking by itself out of the stones it threw.
            if (Is("flow")) return attack == "meteor" ? (LavaTitanPose?)null : LavaTitanPose.Gouge;
            // A crust stamped alight again.
            if (Is("glow")) return LavaTitanPose.Stomp;
            // The ground between its cracks: both fists driven down on it, however often.
            if (Is("surge")) return LavaTitanPose.Smash;
            return beat switch
            {
                "foot" or "stamp" or "well" => LavaTitanPose.Stomp,
                "press" => LavaTitanPose.Smash,
                "hoop" or "last" => LavaTitanPose.Vent,
                "turned" => LavaTitanPose.Flare,
                "moat" or "flood" => LavaTitanPose.Gouge,
                "lava_well" or "spout" => LavaTitanPose.Punch,
                _ => (LavaTitanPose?)null,
            };
        }

        // One blow that runs on by itself after it has begun: its streams break out one after another, the lava runs its spiral.
        public static bool RunsOn(string attack, string beat) => attack != "fire_rain" && RunsOn(beat);
        static bool RunsOn(string beat) => beat.StartsWith("flow", StringComparison.Ordinal) || beat == "moat" || beat == "flood";

        // Its pose for the strokes (in the order they land; what: Linked), or false when none has it.
        public static bool StrokePose(IReadOnlyList<TitanStroke> strokes, float now, out int what, out int frame, out TitanStroke stroke)
        {
            TitanStroke last = null, next = null;
            foreach (var one in strokes)
            {
                if (one.Lands <= now) last = one;
                else
                {
                    next = one;
                    break;
                }
            }
            if (next != null)
            {
                float from = last == null ? next.Shown : Math.Max(next.Shown, last.Lands + Math.Min(StaysDown, Math.Max(0.1f * (next.Lands - last.Lands), Math.Min(0.4f * (next.Lands - last.Lands), next.Lands - last.Lands - DrawsBack))));
                int strike = StrikeFrame(next.Blow);
                float swing = Math.Min(strike * FrameSeconds(next.Blow, 0), (last == null ? 0.5f : 0.4f) * (next.Lands - from));
                if (now >= next.Lands - swing)
                {
                    (what, stroke) = ((int)next.Blow, next);
                    frame = Math.Clamp((int)((now - next.Lands + swing) / swing * strike), 0, strike - 1);
                    return true;
                }
                if (now >= from)
                {
                    var windUp = WindUpOf(next.Blow);
                    stroke = next;
                    frame = WindFrame(windUp, (now - from) / (next.Lands - swing - from), now);
                    what = Linked(windUp, frame, last != null && from <= last.Lands + HeldSeconds(last.Blow) ? last.Blow : (LavaTitanPose?)null);
                    return true;
                }
            }
            if (last != null)
            {
                float left = now - last.Lands;
                for (int f = StrikeFrame(last.Blow); f < FramesOf(last.Blow); f++)
                {
                    left -= FrameSeconds(last.Blow, f);
                    if (left >= 0) continue;
                    (what, frame, stroke) = ((int)last.Blow, f, last);
                    return true;
                }
            }
            (what, frame, stroke) = ((int)LavaTitanPose.Idle, 0, null);
            return false;
        }

        // ---- Its boulders ----

        public const int BoulderTurns = 12;
        const int BoulderFacets = 26;

        // What is left of one: whole, half of it burst off (BoulderSplit), or worn down by one heat or by two of the
        // finisher it hides from (World.LavaTitan.cs ChippedWide). Radius in pixels; how many of its seams run.
        public const int Whole = 0, Halved = 1, Chipped = 2, Stub = 3;
        static readonly (int Size, float Floor, float Radius, int Salt, float Runs)[] Cuts = { (52, 9, 20.5f, 3, 0.4f), (38, 7, 14, 7, 0.62f), (42, 7, 15.6f, 11, 0.58f), (32, 6, 11, 13, 0.8f) };

        // Where the picture stands: its middle this far up from the bottom, so a stone sits on its shadow.
        public static int BoulderSize(int cut) => Cuts[cut].Size;
        public static float BoulderFloor(int cut) => Cuts[cut].Floor;

        // A block of black basalt, chipped into flat faces with lava still running in the seams between some of them. turn:
        // how far it has rolled (0 to BoulderTurns - 1), way: the way it rolls in steps of 45 degrees (0 right, 2 up).
        // cut: what is left of it, the smaller the more it glows through. heat 0 to 1: how hot its seams burn.
        public static PixelImage Boulder(int cut, int turn, int way, float heat)
        {
            int size = BoulderSize(cut), salt = Cuts[cut].Salt;
            var image = new PixelImage(size, size);
            float radius = Cuts[cut].Radius, cx = size / 2f, cy = size - BoulderFloor(cut) - radius * 0.86f;
            Rgba[] stone = { new Rgba(20, 15, 21), new Rgba(36, 28, 35), new Rgba(56, 45, 51), new Rgba(82, 68, 71), new Rgba(114, 98, 97), new Rgba(150, 132, 126) };
            Rgba[] lava = { new Rgba(122, 30, 20), new Rgba(204, 62, 22), new Rgba(255, 134, 36), new Rgba(255, 216, 112) };
            // Its shadow, reddened by what drips off it.
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sx = (x + 0.5f - cx - 1) / (radius * 1.12f), sy = (y + 0.5f - (size - BoulderFloor(cut))) / (radius * 0.4f), d = sx * sx + sy * sy;
                    if (d < 1) image[x, y] = d < 0.72f ? new Rgba(14, 6, 9, 170) : new Rgba(88, 24, 14, 110);
                }
            double angle = way * Math.PI / 4, roll = turn * 2 * Math.PI / BoulderTurns;
            double wx = Math.Cos(angle), wy = Math.Sin(angle), cos = Math.Cos(roll), sin = Math.Sin(roll);
            // The faces' middles on the block, turned as it has rolled.
            var faces = new (double X, double Y, double Z, double Long)[BoulderFacets];
            for (int i = 0; i < BoulderFacets; i++)
            {
                double z = 1 - 2 * (i + 0.5) / BoulderFacets, around = i * 2.399963 + 0.5 * SkillFx.Rnd(salt, i, 51), flat = Math.Sqrt(1 - z * z);
                double x = Math.Cos(around) * flat, y = Math.Sin(around) * flat;
                double along = x * wx + y * wy, aside = -x * wy + y * wx;
                double rolled = along * cos + z * sin, up = -along * sin + z * cos;
                faces[i] = (rolled * wx - aside * wy, rolled * wy + aside * wx, up, 0.86 + 0.2 * SkillFx.Rnd(salt, i, 52));
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double px = (x + 0.5 - cx) / radius, py = -(y + 0.5 - cy) / radius, r2 = px * px + py * py;
                    if (r2 > 1.18) continue;
                    double pz = Math.Sqrt(Math.Max(0, 1.18 - r2));
                    int near = 0, second = 0;
                    double best = -9, next = -9;
                    for (int i = 0; i < BoulderFacets; i++)
                    {
                        double dot = px * faces[i].X + py * faces[i].Y + pz * faces[i].Z;
                        if (dot > best) (second, next, near, best) = (near, best, i, dot);
                        else if (dot > next) (second, next) = (i, dot);
                    }
                    var face = faces[near];
                    // A face is flat: the block ends where it is cut.
                    if (Math.Sqrt(r2) > face.Long + 0.02) continue;
                    double light = -0.5 * face.X + 0.62 * face.Y + 0.6 * face.Z;
                    int shade = Math.Clamp((int)Math.Round(2.1 + 2.7 * light - 0.8 * (py < -0.45 ? 1 : 0)), 0, 5);
                    var colour = stone[shade];
                    double seam = best - next;
                    int pair = Math.Min(near, second) * 31 + Math.Max(near, second);
                    bool runs = SkillFx.Rnd(pair, 5, 53) < Cuts[cut].Runs;
                    if (seam < 0.05)
                    {
                        // It cools from the floor up: half cold, its foot is dull and its top still burns.
                        float left = heat + 2 * heat * (1 - heat) * (float)py;
                        float hot = (float)(1 - seam / 0.05) * 0.8f + left * 1.6f + 0.5f * SkillFx.Rnd(pair, 6, 54);
                        colour = runs ? lava[Math.Clamp((int)(hot * 1.35f), 0, 3)] : stone[Math.Max(0, shade - 2)];
                    }
                    else if (seam < 0.1 && !runs && light > 0.35) colour = stone[Math.Min(5, shade + 1)];
                    image[x, y] = colour;
                }
            // A dark rim, so it stands off a floor as black as it is.
            var whole = new bool[size, size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) whole[x, y] = image[x, y].A == 255;
            bool Whole(int x, int y) => x >= 0 && y >= 0 && x < size && y < size && whole[x, y];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (!whole[x, y] && (Whole(x - 1, y) || Whole(x + 1, y) || Whole(x, y - 1) || Whole(x, y + 1)))
                        image[x, y] = Whole(x, y + 1) || Whole(x + 1, y) ? new Rgba(196, 92, 44) : new Rgba(10, 5, 9);
            return image;
        }
    }
}
