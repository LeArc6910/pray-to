using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One blow of the tide serpent's on its way, as its mark tells it (WorldView.TideSerpent.cs).
    sealed class SerpentStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock); a blow that runs on goes on until Ends.
        public readonly float Shown, Lands;
        public float Ends;
        public readonly SerpentPose Blow;
        // The way it turns for it; none for a blow all round it.
        public Game.Core.Vec2 Way;
        // While it runs on: how far from now the nearest of its marks lands, and how far round that one is.
        public float Nearest { get; set; }
        public float Round { get; set; }
        public Game.Core.Vec2 Aim { get; set; }

        public SerpentStroke(int cause, int beat, float shown, float lands, SerpentPose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Ends, Blow, Way) = (cause, beat, shown, lands, lands, blow, way);
    }

    // The tide serpent on the beats of its attacks (Docs/BossRemake.md 4): its body for every one of them, the jet held
    // while it is swept, the loops of its back that break the surface, and the deep water that stands in the hall.
    static partial class SerpentArt
    {
        // Longest it lies where it struck before it gathers itself for the next.
        const float StaysDown = 0.3f;

        // A beat's name without the number that tells it from another of the same kind.
        public static string BeatName(string beat) => beat.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9');

        public static SerpentPose BlowOfBeat(string attack, string beat) => BeatName(beat) switch
        {
            "sweep" or "back" or "push" => SerpentPose.Lash,
            "hose" or "spill" or "spit" or "breath" => SerpentPose.Spit,
            "rows" or "burst" or "bubble" => SerpentPose.Burst,
            // Its head goes ahead of its body, low along the water.
            "flow" or "front" or "swim" or "wind" or "loop" or "body" => SerpentPose.Surge,
            "eddy" or "coil" or "clench" or "well" => SerpentPose.Whirl,
            "sea" or "wet" or "spout" or "spire" or "roar" => SerpentPose.Spout,
            "dry" or "maw" => SerpentPose.Crash,
            // The tide called over, and the edge or a half of the hall struck: a blow straight down with the frills flared.
            _ => SerpentPose.Slam,
        };

        // A beat of which the later marks are the same blow going on.
        public static bool RunsOn(string beat) => BeatName(beat) is "hose" or "rows" or "push" or "front" or "spire" || BodyRuns(beat);

        // A beat of which each mark is a length of its body.
        public static bool BodyRuns(string beat) => BeatName(beat) is "swim" or "wind" or "loop" or "body";

        // Its picture for the strokes (in the order they land), or false when none has it. lands: how long until the one
        // it is winding up for does.
        public static bool StrokeFrame(IReadOnlyList<SerpentStroke> strokes, float now, out SerpentLook look, out SerpentStroke stroke, out float lands)
        {
            SerpentStroke last = null, next = null;
            foreach (var one in strokes)
            {
                if (one.Lands <= now) last = one;
                else
                {
                    next = one;
                    break;
                }
            }
            lands = next == null ? 99 : next.Lands - now;
            bool goesOn = last != null && last.Ends > last.Lands + 0.12f;
            if (last != null && last.Ends > now && (next == null || now < next.Lands - 0.4f))
            {
                // At full stretch while the blow goes on, working.
                int strike = StrikeFrame(last.Blow);
                float since = now - last.Lands - 2 * StageSeconds(Stage.Strike);
                (look, stroke) = (new SerpentLook(last.Blow, since < 0 ? strike + (now - last.Lands < StageSeconds(Stage.Strike) ? 0 : 1) : FramesOf(last.Blow) + (int)(since * 11) % HoldFrames), last);
                return true;
            }
            if (next != null)
            {
                float from = last == null ? next.Shown : Math.Max(next.Shown, last.Ends + Math.Min(StaysDown, 0.4f * Math.Max(0, next.Lands - last.Ends)));
                from = Math.Min(from, next.Lands - 0.2f);
                int strike = StrikeFrame(next.Blow);
                float swing = Math.Min(strike * FrameSeconds(next.Blow, 0), 0.5f * (next.Lands - from));
                if (now >= next.Lands - swing)
                {
                    (look, stroke) = (new SerpentLook(next.Blow, Math.Clamp((int)((now - next.Lands + swing) / swing * strike), 0, strike - 1)), next);
                    return true;
                }
                if (now >= from)
                {
                    // Out of where the last one left it, when there was no time to come to rest between.
                    var windUp = WindUpOf(next.Blow);
                    int count = FramesOf(windUp);
                    var after = last != null && from - last.Ends < 0.45f ? last.Blow : SerpentPose.Idle;
                    (look, stroke) = (new SerpentLook(windUp, Math.Clamp((int)((now - from) / (next.Lands - swing - from) * count), 0, count - 1), after), next);
                    return true;
                }
            }
            if (last != null)
            {
                float left = now - last.Ends;
                for (int f = StrikeFrame(last.Blow) + (goesOn ? 2 : 0); f < FramesOf(last.Blow); f++)
                {
                    left -= FrameSeconds(last.Blow, f);
                    if (left >= 0) continue;
                    (look, stroke) = (new SerpentLook(last.Blow, f), last);
                    return true;
                }
            }
            (look, stroke) = (default, null);
            return false;
        }

        // ---- A loop of its back out of the water: up at once, its scales running through it while it stands, down. ----

        public const int LoopWidth = 88, LoopHeight = 62, LoopFrames = 14, LoopFloor = 8;
        public const float LoopFrameSeconds = 0.06f;
        // Frames it takes to come up, and the one it starts to go down at.
        const int LoopUp = 2, LoopDown = 9;

        public static PixelImage Loop(int frame, int phase)
        {
            var image = new PixelImage(LoopWidth, LoopHeight);
            var data = ViewOf(BossView.Side);
            float up = frame < LoopUp ? (frame + 1f) / (LoopUp + 1) : frame < LoopDown ? 1 : 1 - (frame - LoopDown + 1f) / (LoopFrames - LoopDown);
            const float middle = LoopWidth / 2f, wide = 26, high = 34, thick = 8.5f;
            int line = LoopHeight - LoopFloor;
            float drop = (high + thick + 7) * (1 - up);
            var fin = phase >= 3 ? data.TailLight.Mix(Storm, 0.5f) : data.TailLight;
            for (int y = 0; y < line; y++)
                for (int x = 0; x < LoopWidth; x++)
                {
                    // How far from the middle of the body's width (across, in pixels) and where along the arch (way).
                    float dx = x + 0.5f - middle, dy = line + 2 + drop - y;
                    float far = (float)Math.Sqrt(dx * dx + dy * dy * (wide * wide) / (high * high));
                    if (far < 1) continue;
                    float way = (float)Math.Atan2(dy / high, dx / wide), stretch = 1 + (high / wide - 1) * Math.Abs((float)Math.Sin(way));
                    float across = (far - wide) * stretch;
                    // The body runs through the loop from the left foot to the right.
                    float along = way * 30 + frame * 4.5f;
                    if (Math.Abs(across) > thick)
                    {
                        // The fin along its back, in spines that lean the way it runs.
                        float tooth = (((along + across * 0.8f) % 11) + 11) % 11 / 11, tall = 7 * (float)Math.Sin(Math.Max(0, way));
                        float rise = across - thick;
                        if (rise > 0 && rise < tall * tooth) image[x, y] = rise > tall * tooth - 1.2f ? Outline : tooth > 0.8f ? data.TailBelly.Mix(fin, 0.4f) : fin.Mix(data.TailMain, 0.35f);
                        if (Detailed && rise > 0 && rise <= tall * tooth - 1.2f) image[x, y] = tooth > 0.8f ? Shade(Plates, 0.5f + 0.05f * rise) : WebAt(1 - tooth / 0.8f, rise / tall, phase);
                        continue;
                    }
                    if (Math.Abs(across) > thick - 1.3f)
                    {
                        image[x, y] = Outline;
                        continue;
                    }
                    Rgba tone;
                    if (across < -3)
                    {
                        // Its pale belly, in plates.
                        float plate = (((along) % 6) + 6) % 6;
                        tone = plate < 1.1f ? data.TailBelly.Mix(data.TailDark, 0.5f) : across < -5.5f ? data.TailBelly.Mix(data.TailMain, 0.35f) : data.TailBelly;
                    }
                    else
                    {
                        // Scales in rows, each row half a scale on from the last, lit along the back.
                        int row = (int)Math.Floor((across + 3) / 3.2f);
                        float scale = (((along + (row & 1) * 3) % 6) + 6) % 6;
                        tone = scale < 1.2f ? data.TailDark : across > 4 ? data.TailLight : scale > 4.4f ? data.TailMain.Mix(data.TailLight, 0.6f) : data.TailMain;
                    }
                    if (Detailed)
                    {
                        float side = across / thick, round = (float)Math.Sqrt(Math.Max(0, 1 - side * side));
                        float light = 0.11f + 0.42f * round + side * (0.32f * (float)Math.Sin(way) - 0.22f * (float)Math.Cos(way));
                        tone = across < -3 ? PlateAt(along, 0.36f + light * 0.95f, 5) : ScaleAt(along, across + 3, light + 0.04f, across > 1.5f ? 6 : 4);
                    }
                    // Wet and dark at the water.
                    if (y > line - 5) tone = tone.Mix(WaterDark, 0.45f);
                    image[x, y] = tone;
                }
            // Water broken round both of its feet, running down off it as it comes.
            for (int foot = -1; foot <= 1; foot += 2)
                for (int x = -15; x <= 15; x++)
                {
                    float u = Math.Abs(x) / 15f;
                    int px = (int)(middle + foot * wide) + x;
                    int lift = (int)((1 - u) * (3 + 4 * up * PixelNoise.Value(x + 40, frame, 5021 + foot)));
                    for (int k = -2; k <= lift; k++)
                    {
                        int py = line - k + (int)(2 * (1 - u * u));
                        if (!image.Inside(px, py)) continue;
                        image[px, py] = k >= lift - 1 ? Foam : k < 0 ? WaterMain.WithAlpha(200) : WaterLight;
                    }
                }
            for (int i = 0; i < 16 && up > 0.3f; i++)
            {
                float way = (float)Math.PI * (0.1f + 0.8f * PixelNoise.Value(i, 3, 5031)), fall = (frame * 3.5f + 20 * PixelNoise.Value(i, 5, 5033)) % 26;
                int px = (int)(middle + Math.Cos(way) * (wide + thick)), py = (int)(line + drop - Math.Sin(way) * (high + thick) + fall);
                if (py >= line || !image.Inside(px, py) || !image.Inside(px, py + 1)) continue;
                image[px, py] = Foam;
                image[px, py + 1] = WaterLight;
            }
            return image;
        }

        // ---- The deep water that stands in from one side: dark over the hall's shallows, a line of foam along its edge
        // (where the tile that way is dry), and light moving in it. ----

        public static PixelImage TideTile(int mask, int variant, int frame)
        {
            const int S = TileArt.Size;
            var image = new PixelImage(S, S);
            float lap = 0.9f * (float)Math.Sin(frame * Math.PI / 2 + variant);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float right = (mask & 1) != 0 ? 99 : S - 1 - x, above = (mask & 2) != 0 ? 99 : y, left = (mask & 4) != 0 ? 99 : x, below = (mask & 8) != 0 ? 99 : S - 1 - y;
                    float a = Math.Min(right, left), b = Math.Min(above, below);
                    float d = a < 7 && b < 7 ? 7 - (float)Math.Sqrt((7 - a) * (7 - a) + (7 - b) * (7 - b)) : Math.Min(a, b);
                    d += lap - 2.2f * PixelNoise.Value(x / 3, y / 3, 5041 + variant);
                    if (d < 0) continue;
                    if (d < 1.6f)
                    {
                        image[x, y] = Foam.WithAlpha(235);
                        continue;
                    }
                    if (d < 3f)
                    {
                        image[x, y] = WaterLight.WithAlpha(215);
                        continue;
                    }
                    if (d > 5f && d < 6.2f && PixelNoise.Value(x / 3, y / 2, 5043 + variant) > 0.45f)
                    {
                        // The last lap's foam, broken.
                        image[x, y] = Foam.WithAlpha(120);
                        continue;
                    }
                    image[x, y] = new Rgba(10, 34, 74, 196);
                }
            // Light in the water: two short wavering threads a tile, drifting.
            for (int k = 0; k < 2; k++)
            {
                int sx = (int)(PixelNoise.Value(k, variant, 5047) * 9) + (frame & 1), sy = 3 + (int)(PixelNoise.Value(k, variant, 5049) * 10), n = 4 + (int)(PixelNoise.Value(k, variant, 5051) * 4);
                for (int i = 0; i < n; i++)
                {
                    int px = sx + i, py = sy + ((i + frame + k) / 2 & 1);
                    if (image.Inside(px, py) && image[px, py].A == 196) image[px, py] = (i == n / 2 ? WaterMain : new Rgba(30, 78, 122)).WithAlpha(205);
                }
            }
            return image;
        }

        // ---- what its water leaves on the floor ----

        const int LaceSize = 96;
        static byte[] _lace;

        // Foam as it lies when the water has gone by: a net of thin threads that comes round on itself, thicker where
        // the threads meet (0 none, 1 a thread, 2 the thick of it).
        static byte[] Lace()
        {
            if (_lace != null) return _lace;
            const int Cell = 12, Cells = LaceSize / Cell;
            var lace = new byte[LaceSize * LaceSize];
            for (int y = 0; y < LaceSize; y++)
                for (int x = 0; x < LaceSize; x++)
                {
                    float first = 999, second = 999;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            int cx = x / Cell + i, cy = y / Cell + j, wx = (cx + Cells) % Cells, wy = (cy + Cells) % Cells;
                            float dx = (cx + PixelNoise.Value(wx, wy, 5061)) * Cell - x, dy = (cy + PixelNoise.Value(wx, wy, 5063)) * Cell - y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                            if (d < first) (first, second) = (d, first);
                            else if (d < second) second = d;
                        }
                    // Broken here and there, so it does not read as a net laid over the floor.
                    bool gone = PixelNoise.Value(x / 7, y / 7, 5065) < 0.55f;
                    if (!gone && second - first < 1.3f) lace[y * LaceSize + x] = (byte)(first > 7.5f ? 2 : 1);
                }
            return _lace = lace;
        }

        // The scar of its blows, written over the shared one's: wet floor, and the foam lying on it.
        public static void FoamLeft(HazardField field, int seed, byte[] buffer, bool flip)
        {
            var lace = Lace();
            int w = field.Width, h = field.Height, shift = (seed * 37 % LaceSize + LaceSize) % LaceSize;
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x];
                    buffer[at + 3] = 0;
                    float ragged = 3 + 6 * PixelNoise.Value(x >> 2, y >> 2, seed);
                    if (depth <= ragged) continue;
                    int foam = lace[(y * field.Scale + shift) % LaceSize * LaceSize + (x * field.Scale + 2 * shift) % LaceSize];
                    var c = foam == 0 ? new Rgba(16, 52, 92) : foam == 1 ? WaterLight : Foam;
                    // Thinnest at its edge: an old border is not to be taken for a new one.
                    float inward = Math.Min(1, (depth - ragged) / 26f);
                    (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (c.R, c.G, c.B, (byte)((foam == 0 ? 30 : foam == 1 ? 54 : 92) * inward));
                }
            }
        }
    }
}
