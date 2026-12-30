using System;

namespace Game.Client
{
    // The length of the tide serpent itself (Docs/BossPersonality.md): a joint of its back as it lies in the water, laid
    // one after another along a mark so that the bends of it are its body; the same drawn round into a knot; its fin, the
    // only thing to be seen of it under water; and the floor still wet where the tide has gone.
    static partial class SerpentArt
    {
        public const int BackSize = 48, BackFloor = 14, BackWays = 16, BackPhases = 3, BackSteps = 3;
        // How thick it is, in pixels to each side, and its tail's thin end.
        const float BackThick = 14;
        public static readonly float[] BackSizes = { 1, 0.7f, 0.42f };

        // Behind all of a body's joints the water it breaks and its outline, then its scales, then its fin over them.
        public enum BackLayer
        {
            Wake,
            Scales,
            Fin,
        }

        // step: 0 just under the surface, to BackSteps - 1 all the way out.
        public static PixelImage Back(BackLayer layer, int way, int part, int step, int size, int phase)
        {
            var image = new PixelImage(BackSize, BackSize);
            float r = BackThick * BackSizes[size] * (0.5f + 0.5f * (step + 1) / BackSteps);
            BackJoint(image, layer, BackSize / 2f, BackSize - BackFloor - r * 0.45f, r, way * 2 * (float)Math.PI / BackWays, part, phase, way * 7 + part);
            return image;
        }

        static void BackJoint(PixelImage image, BackLayer layer, float mx, float my, float r, float angle, float part, int phase, int seed)
        {
            var data = ViewOf(BossView.Side);
            var fin = phase >= 3 ? data.TailLight.Mix(Storm, 0.5f) : data.TailLight;
            // The way it runs, the picture's rows going down.
            float wx = (float)Math.Cos(angle), wy = -(float)Math.Sin(angle);
            int reach = (int)r + 7;
            if (layer == BackLayer.Fin)
            {
                // One spine with the web behind it, leaning back from the way it swims.
                float tall = r * 0.95f, lean = -wx * r * 0.55f;
                for (int k = 0; k <= (int)tall; k++)
                {
                    float u = k / tall, half = (1 - u) * (r * 0.30f + r * 0.28f * Math.Abs(wx)) + 0.6f, x0 = mx + lean * u * u, y = my - r * 0.45f - k;
                    for (int i = (int)Math.Floor(x0 - half); i <= x0 + half; i++)
                    {
                        if (!image.Inside(i, (int)y)) continue;
                        float edge = Math.Min(i - x0 + half, x0 + half - i);
                        bool spine = wx >= 0 ? x0 + half - i < 2.2f : i - x0 + half < 2.2f;
                        image[i, (int)y] = edge < 0.9f || k + 1 > tall ? Outline : spine ? data.TailBelly : fin.Mix(data.TailDark, 0.25f);
                        if (Detailed && edge >= 0.9f && k + 1 <= tall)
                        {
                            float w = (wx >= 0 ? x0 + half - i : i - x0 + half) / (2 * half);
                            image[i, (int)y] = spine ? Shade(Plates, 0.45f + 0.45f * u) : WebAt(w * 1.6f % 1, u, phase);
                        }
                    }
                }
                return;
            }
            for (int y = (int)my - reach; y <= my + reach; y++)
                for (int x = (int)mx - reach; x <= mx + reach; x++)
                {
                    if (!image.Inside(x, y)) continue;
                    float dx = x + 0.5f - mx, dy = y + 0.5f - my, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (layer == BackLayer.Wake)
                    {
                        // Foam lies to both sides of it and none on what is behind or ahead.
                        if (d < r + 1.4f) image[x, y] = Outline;
                        else if (dy > -r * 0.3f && d < r + 2 + 4 * PixelNoise.Value(x >> 1, y >> 1, 5101 + seed) && Math.Abs(dx * wx + dy * wy) < r * 0.75f)
                            image[x, y] = d < r + 3 ? Foam : WaterLight.WithAlpha(210);
                        continue;
                    }
                    if (d >= r) continue;
                    float along = dx * wx + dy * wy + part * 4, across = dx * -wy + dy * wx;
                    // Lit from above: a bright back in few large scales, its side plain, its pale belly just over the water.
                    float light = -dy / r;
                    int row = (int)Math.Floor((across + 60) / 5f);
                    float scale = ((along + (row & 1) * 6) % 12 + 12) % 12, slant = Math.Abs((across + 60) % 5 - 2.5f);
                    var tone = light > 0.30f ? data.TailLight : light > -0.42f ? data.TailMain.Mix(data.TailLight, 0.28f) : data.TailMain;
                    if (scale + slant < 1.7f + slant * 0.2f) tone = tone.Mix(data.TailDark, light > 0.30f ? 0.55f : 0.75f);
                    else if (light > 0.45f && scale > 4 && scale < 7) tone = tone.Mix(Foam, 0.55f);
                    if (light < -0.50f) tone = scale < 1.2f || scale >= 6 && scale < 7.2f ? data.TailMain : data.TailBelly;
                    if (light < -0.80f) tone = tone.Mix(WaterDark, 0.6f);
                    if (Detailed) tone = BackAt(along, across, wx, r);
                    image[x, y] = tone;
                }
        }

        // ---- A knot of it: once and a half round, drawn tight, held, let go under. ----

        public const int KnotWidth = 124, KnotHeight = 104, KnotFrames = 12;
        public const float KnotFrameSeconds = 0.06f;
        const int KnotTight = 4, KnotDown = 9;

        public static PixelImage Knot(int frame, int phase)
        {
            var image = new PixelImage(KnotWidth, KnotHeight);
            float drawn = Smooth(Math.Min(1, frame / (float)KnotTight)), down = frame < KnotDown ? 0 : (frame - KnotDown + 1f) / (KnotFrames - KnotDown + 1);
            float radius = 46 - 20 * drawn, thick = (9.5f + 2.5f * drawn) * (1 - 0.75f * down);
            const int joints = 46;
            const float turns = 1.55f;
            (float X, float Y, float Way, float R) At(int i)
            {
                float u = i / (joints - 1f), a = (u * turns + frame * 0.045f) * 2 * (float)Math.PI, far = radius * (1 - 0.30f * u);
                // Its end laid over what it went round first, higher as it climbs over itself.
                float x = KnotWidth / 2f + far * (float)Math.Cos(a), y = KnotHeight * 0.62f - far * 0.72f * (float)Math.Sin(a) - 15 * u * drawn * (1 - down);
                return (x, y, a + (float)Math.PI / 2, thick * Math.Min(1, 0.35f + u * 6));
            }
            // Laid from the outer turn to the inner, a turn's outline over the turn before it.
            const int stretch = 5;
            for (int from = 0; from < joints; from += stretch)
                foreach (var layer in new[] { BackLayer.Wake, BackLayer.Scales, BackLayer.Fin })
                    for (int i = Math.Max(0, layer == BackLayer.Wake ? from : from - 2); i < Math.Min(joints, from + stretch); i++)
                    {
                        if (layer == BackLayer.Fin && (i % 3 != 0 || i < from)) continue;
                        var (x, y, way, r) = At(i);
                        BackJoint(image, layer, x, y, r, way, i + frame, phase, i);
                    }
            return image;
        }

        // ---- Under water: its fin, the dark of it below, and the water parted behind. ----

        // wave: how far the sway has run down it (radians); up: how much of it is there yet (0 to 1).
        static PixelImage Swimming(BossView view, float wave, float up, int frame, int phase, out Joints joints)
        {
            var data = ViewOf(view);
            var image = new PixelImage(Width, Height);
            float ax = data.AheadX, ay = data.AheadY, middle = Width / 2f, line = Height - Floor - 12;
            var fin = phase >= 3 ? data.TailLight.Mix(Storm, 0.5f) : data.TailLight;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float dx = x + 0.5f - middle, dy = (y + 0.5f - line) * 1.6f, along = dx * ax + dy * ay, across = -dx * ay + dy * ax;
                    // The body as a shadow, bending as it swims.
                    float bend = 4 * (float)Math.Sin(along * 0.13f + wave) * (along < 0 ? 1 : 0.4f), half = along > 0 ? 9 * (1 - along / 26) : 9 * (1 + along / 42);
                    if (along > -42 && along < 26 && Math.Abs(across - bend) < half) image[x, y] = Math.Abs(across - bend) > half - 2 ? new Rgba(16, 48, 84, (byte)(170 * up)) : new Rgba(8, 26, 54, (byte)(215 * up));
                    // The water parted to both sides, wider the further behind.
                    float behind = 20 - along, open = Math.Abs(across) - behind * 0.42f;
                    if (behind > 0 && behind < 58 * up && Math.Abs(open) < 1.9f - behind * 0.014f && ((int)(behind + wave * 8 / Math.PI) % 16 < 11 || behind < 18)) image[x, y] = open > 0 ? Foam : WaterLight;
                }
            // Three spines and the web between them, swept back; end on it is a blade.
            float wide = 6 + 17 * Math.Abs(ax), tall = 30 * Smooth(up), sway = 2.2f * (float)Math.Sin(wave);
            int to = ax < -0.1f ? -1 : 1;
            for (int k = 0; k <= (int)tall && tall > 2; k++)
            {
                float u = k / tall;
                for (int i = -(int)wide - 12; i <= wide + 12; i++)
                {
                    // Where across the web, from its front edge (1) to its back (-1).
                    float w = (i * to + 12 * Math.Abs(ax) * u * u - sway * u * to) / wide;
                    if (Math.Abs(w) > 1) continue;
                    // Its top scalloped between the spines.
                    float top = 1 - 0.62f * (1 - w) / 2 - 0.12f * (float)Math.Abs(Math.Sin((w + 1) * 1.5f * Math.PI));
                    if (u > top) continue;
                    bool edge = u > top - 0.05f || Math.Abs(w) > 1 - 1.3f / wide, spine = Math.Abs((w + 1) * 1.5f - Math.Round((w + 1) * 1.5f)) < 1.5f / wide;
                    int px = (int)middle + i, py = (int)line - k;
                    if (image.Inside(px, py)) image[px, py] = edge ? Outline : spine ? data.TailBelly : k < 5 ? fin.Mix(WaterDark, 0.5f) : fin.Mix(data.TailMain, 0.3f + 0.4f * (1 - u));
                    if (!Detailed || edge || !image.Inside(px, py)) continue;
                    float ahead = Turned((1 - w) * 1.5f, 1);
                    var skin = spine ? Shade(Plates, 0.40f + 0.5f * u) : WebAt(ahead, u / top, phase);
                    image[px, py] = k < 5 ? skin.Mix(WaterDark, 0.5f) : skin;
                }
            }
            // Broken water where it comes out.
            for (int i = -(int)wide - 5; i <= wide + 5; i++)
            {
                int high = (int)(3.4f * PixelNoise.Value(i + 50, frame, 5111));
                for (int k = -1; k <= high; k++)
                    if (image.Inside((int)middle + i, (int)line + 1 - k)) image[(int)middle + i, (int)line + 1 - k] = k == high ? Foam : WaterLight;
            }
            joints = new Joints { HeadX = middle, HeadY = line - tall / 2, Top = (int)(line - tall), Bottom = (int)line, Left = (int)(middle - wide), Right = (int)(middle + wide) };
            return image;
        }

        // ---- The front of the tide: a piece of its crest, laid one beside another into one long curl of water. ----

        public const int CrestSize = 56, CrestParts = 4, CrestSteps = 3, CrestSpan = 12, CrestStep = 18;

        // How far each claw of its lip hangs over, one to a piece.
        static readonly float[] CrestClaws = { 1, 0.45f, 0.8f, 0.3f };

        // Its body behind, then the curl over it. way: where the water goes.
        public static PixelImage Crest(int way, int part, int step)
        {
            var image = new PixelImage(CrestSize, CrestSize);
            float r = 8 + 4 * step, mx = CrestSize / 2f, my = CrestSize / 2f + 6, angle = way * 2 * (float)Math.PI / BackWays;
            float wx = (float)Math.Cos(angle), wy = -(float)Math.Sin(angle);
            for (int y = 0; y < CrestSize; y++)
                for (int x = 0; x < CrestSize; x++)
                {
                    float dx = x + 0.5f - mx, dy = y + 0.5f - my, go = dx * wx + dy * wy, along = dx * -wy + dy * wx;
                    if (Math.Abs(along) > CrestSpan) continue;
                    // The lip hangs over in claws, the same all along whatever piece it is.
                    float down = (along + part * CrestStep + CrestStep * CrestParts * 4) % (CrestStep * CrestParts), beat = down / CrestStep;
                    float claw = (float)Math.Sin((beat % 1) * Math.PI) * CrestClaws[(int)beat % CrestParts];
                    // Seen from above it stands up: the curl lies higher in the picture than its foot.
                    float curl = go + r * 0.55f * wy;
                    float back = go + r * 1.5f, face = r * (0.45f + 0.35f * claw) - go;
                    if (face >= 0 && back >= 0)
                    {
                        // Streaks of the water drawn up into it.
                        bool streak = PixelNoise.Value((int)(down / 2), (int)(back / 7), 5131) > 0.62f;
                        image[x, y] = face < 1.6f ? Outline : back < r * 0.5f ? WaterMain.WithAlpha((byte)(70 + 130 * back / (r * 0.5f))) : streak ? WaterLight : face < r * 0.7f ? WaterDark : WaterMain;
                    }
                    float front = r * 0.16f + r * 0.62f * claw, rear = -r * 0.42f - 1.5f * claw;
                    if (curl > front || curl < rear) continue;
                    image[x, y] = curl > front - 1.3f ? WaterDark : curl > front - r * 0.34f ? Foam.Mix(WaterLight, 0.35f) : curl < rear + 1.6f ? WaterLight : Foam;
                }
            return image;
        }

        // ---- The floor the water has gone from: dark with it, the light lying on it in short glints. ----

        public static PixelImage WetTile(int variant, int frame)
        {
            const int S = TileArt.Size;
            var image = new PixelImage(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    image[x, y] = new Rgba(12, 42, 78, (byte)(PixelNoise.Value(x / 4, y / 3, 5121 + variant) > 0.35f ? 92 : 62));
            for (int k = 0; k < 2; k++)
            {
                int x = 1 + (int)(PixelNoise.Value(k, variant, 5123) * 10), y = 2 + (int)(PixelNoise.Value(k, variant, 5125) * 11), n = 3 + (int)(PixelNoise.Value(k, variant, 5127) * 3);
                bool lit = (frame + k * 2 + variant) % 4 == 0;
                for (int i = 0; i < n; i++)
                    if (image.Inside(x + i, y)) image[x + i, y] = lit ? Foam.WithAlpha(230) : WaterLight.WithAlpha(110);
                if (lit && image.Inside(x + n / 2, y - 1)) image[x + n / 2, y - 1] = Foam.WithAlpha(150);
            }
            return image;
        }
    }
}
