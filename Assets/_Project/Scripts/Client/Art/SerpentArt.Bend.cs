using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How the tide serpent's body bends where it is not striking (2026-12-31): its walk, its rest, the blow it feels, its
    // turn, and how it goes down. The neck is drawn along a line of its own instead of leaning as one piece, the head turns
    // on the end of it, the loop it lies in is drawn out ahead while the back of it stays, a swelling runs round the coil,
    // the outer loop comes loose, and the tail is laid out in a curve. A pose with none of it is drawn as it always was.
    static partial class SerpentArt
    {
        // A pose's bending, all of it nothing for the blows and their wind-ups.
        struct Bend
        {
            // The middle of the neck to the side on the screen and lifted (pixels), the head carried round to its left, and
            // the foot of the neck the same way; how far the skin turns with the line of the neck (0 to 1).
            public float Bow, Arch, Aside, Root, Limp;
            // The chin lifted (radians), the head canted over to its left where it is seen end on, the frills laid back against the neck (0 to 1).
            public float Tilt, Roll, Fold;
            // The front of the loop ahead of the back of it (pixels), pressed down (0 to 1), a swelling going round the coil
            // (pixels, where Wave says), the outer loop come loose (0 to 1).
            public float Reach, Flat, Round, Loose;
            // The head down to where it lies on the floor ahead of the coils (0 to 1), and how far the tail curls where it lies.
            public float Drop, Curl;
            // The head laid down over its own coils (0 to 1), from where HeadAhead and HeadUp then shift it.
            public float Over;

            public bool Any => Math.Abs(Bow) + Math.Abs(Arch) + Math.Abs(Aside) + Math.Abs(Root) + Math.Abs(Tilt) * 8 + Math.Abs(Roll) * 8 + Fold * 8 + Math.Abs(Reach) + Flat * 8 + Math.Abs(Round) + Loose * 8 + Drop * 8 + Over * 8 > 0.05f;

            public static Bend Lerp(Bend a, Bend b, float u)
            {
                float L(float x, float y) => x + (y - x) * u;
                return new Bend
                {
                    Bow = L(a.Bow, b.Bow), Arch = L(a.Arch, b.Arch), Aside = L(a.Aside, b.Aside), Root = L(a.Root, b.Root), Limp = L(a.Limp, b.Limp),
                    Tilt = L(a.Tilt, b.Tilt), Roll = L(a.Roll, b.Roll), Fold = L(a.Fold, b.Fold),
                    Reach = L(a.Reach, b.Reach), Flat = L(a.Flat, b.Flat), Round = L(a.Round, b.Round), Loose = L(a.Loose, b.Loose),
                    Drop = L(a.Drop, b.Drop), Curl = L(a.Curl, b.Curl), Over = L(a.Over, b.Over),
                };
            }

            // The head and the neck of one, the coils of the other.
            public static Bend Led(Bend head, Bend coils)
            {
                (head.Root, head.Reach, head.Flat, head.Round, head.Loose, head.Curl) = (coils.Root, coils.Reach, coils.Flat, coils.Round, coils.Loose, coils.Curl);
                return head;
            }
        }

        static Pose With(Pose p, float bow = 0, float arch = 0, float aside = 0, float root = 0, float limp = 1, float tilt = 0, float roll = 0, float fold = 0,
            float reach = 0, float flat = 0, float round = 0, float loose = 0, float drop = 0, float curl = 0, float shove = 0, float tail = 0, float over = 0)
        {
            p.Bent = new Bend { Bow = bow, Arch = arch, Aside = aside, Root = root, Limp = limp, Tilt = tilt, Roll = roll, Fold = fold, Reach = reach, Flat = flat, Round = round, Loose = loose, Drop = drop, Curl = curl, Over = over };
            p.Shove = shove;
            if (tail > 0) p.Tail = tail;
            return p;
        }

        // What of the coils the neck hides, from the coil either side of it: seen once the neck is carried off it. Each is a
        // pixel under the neck and the pixel of the coil it is drawn as.
        static List<(int X, int Y, int From)> UnderNeck(Part[,] parts)
        {
            var under = new List<(int, int, int)>();
            bool Coil(int x, int y) => x >= 0 && x < 64 && parts[x, y] == Part.Coils;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (parts[x, y] != Part.Neck) continue;
                    int l = x, r = x;
                    while (l >= 0 && !Coil(l, y)) l--;
                    while (r < 64 && !Coil(r, y)) r++;
                    if (l < 0 || r >= 64) continue;
                    int near = x - l <= r - x ? l : r, from = 2 * near - x;
                    under.Add((x, y, Coil(from, y) ? from : near));
                }
            return under;
        }

        // The ends of the neck's fins that are drawn over the coils' edge: left sticking up by themselves once the neck has
        // gone. Thinner than three pixels, in the upper part of the coils.
        static HashSet<int> Stubs(Part[,] parts, int top)
        {
            bool Coil(int x, int y) => x >= 0 && x < 64 && y >= 0 && y < 64 && parts[x, y] == Part.Coils;
            bool Thick(int x, int y)
            {
                for (int k = 0; k < 9; k++)
                    if (!Coil(x + k % 3 - 1, y + k / 3 - 1)) return false;
                return true;
            }
            var stubs = new HashSet<int>();
            for (int y = top; y < top + 10; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (!Coil(x, y)) continue;
                    bool held = false;
                    for (int k = 0; k < 9 && !held; k++) held = Thick(x + k % 3 - 1, y + k / 3 - 1);
                    if (!held) stubs.Add(y * 64 + x);
                }
            return stubs;
        }

        // What of the neck's rows is the jaw hanging from the head beside it, parted from the neck by a gap: it goes with the head.
        static HashSet<int> JawOf(Part[,] parts)
        {
            var jaw = new HashSet<int>();
            bool Up(int x, int y) => x >= 0 && x < 64 && (parts[x, y] == Part.Head || jaw.Contains(y * 64 + x));
            for (int y = 1; y < 64; y++)
            {
                var runs = new List<(int From, int To)>();
                for (int x = 0; x < 64; x++)
                {
                    if (parts[x, y] != Part.Neck) continue;
                    if (runs.Count > 0 && runs[runs.Count - 1].To == x - 1) runs[runs.Count - 1] = (runs[runs.Count - 1].From, x);
                    else runs.Add((x, x));
                }
                if (runs.Count < 2) continue;
                var widest = runs[0];
                foreach (var run in runs)
                    if (run.To - run.From > widest.To - widest.From) widest = run;
                foreach (var run in runs)
                {
                    bool hangs = false;
                    for (int x = run.From - 1; x <= run.To + 1; x++) hangs |= Up(x, y - 1);
                    if (run == widest || !hangs) continue;
                    for (int x = run.From; x <= run.To; x++) jaw.Add(y * 64 + x);
                }
            }
            return jaw;
        }

        // Seen from the side, the top of the loop behind the neck, which the picture's parts count as the neck: past the pale
        // belly and its edge. It stays with the coils when the neck bends away.
        static HashSet<int> CoilBeside(ViewData data)
        {
            var beside = new HashSet<int>();
            for (int y = (int)data.Joint + 3; y < (int)data.Joint + 11; y++)
            {
                int edge = -1;
                for (int x = 0; x < 64; x++)
                    if (data.Parts[x, y] == Part.Neck && data.Image[x, y].R > data.Image[x, y].B + 10) edge = x;
                for (int x = edge + 2; edge >= 0 && x < 64; x++)
                    if (data.Parts[x, y] == Part.Neck) beside.Add(y * 64 + x);
            }
            return beside;
        }

        // Where a pixel of the coils goes: the front of the loop ahead of the back, the swelling, the outer loop loose.
        static (float X, float Y) LoopAt(ViewData data, Pose p, float ax, float x, float y)
        {
            var b = p.Bent;
            float middle = (data.CoilTop + Ground) / 2f, high = (Ground - data.CoilTop) / 2f;
            float kx = (x - data.MiddleX) / data.HalfWidth, ky = (y - middle) / high;
            float outer = Smooth(((float)Math.Sqrt(kx * kx + ky * ky) - 0.45f) / 0.45f);
            float ahead = Smooth((kx * ax + ky * data.AheadY + 0.75f) / 1.65f);
            // Toward the viewer there is little floor left in the picture.
            float dx = b.Reach * ahead * ax, dy = b.Reach * ahead * data.AheadY * (data.AheadY > 0 ? 0.34f : 0.5f);
            if (b.Round != 0)
            {
                // One broad swelling on its way round, hardly any of it where the lowest loop rests on the floor.
                double round = 0.5 + 0.5 * Math.Cos(Math.Atan2(ky, kx) - p.Wave);
                float swells = b.Round * (float)(round * round) * outer * (1 - 0.8f * Smooth(ky));
                dx += swells * kx;
                dy += swells * ky * 0.8f;
            }
            if (b.Loose != 0)
            {
                // Narrow as the coil is across the picture it has more room to fall open in.
                dx += b.Loose * outer * kx * (data.HalfWidth > 28 ? 6 : 9);
                dy += b.Loose * outer * Math.Max(0, ky) * 0.2f;
            }
            // (Less of it where that is the far side, or the near side would stand alone.)
            dy += b.Flat * (data.AheadY < 0 ? 0.55f : 1) * Smooth(ahead * 1.2f) * (Ground - y);
            return (dx, dy);
        }

        // Where the head lies once it is down on the floor, from where it was: past the edge of the coils, its jaw on the floor.
        static (float X, float Y) LiesAt(ViewData data, float ax)
        {
            float x = data.MiddleX + ax * (data.HalfWidth + 7) + (1 - Math.Abs(ax)) * 9;
            return (x - data.HeadX, Ground - data.HeadBottom + (data.AheadY < 0 ? -11 : -1.5f));
        }

        // Where the head lies over its coils, from where it was: on the loop on the side it goes down to, the chin out past it.
        static (float X, float Y) OverAt(ViewData data, float ax)
        {
            float x = data.MiddleX + ax * (data.HalfWidth - 3) + (1 - Math.Abs(ax)) * data.HalfWidth * 0.55f;
            return (x - data.HeadX, Ground - 27 + data.AheadY * (data.AheadY > 0 ? 13 : -4) - data.HeadY);
        }

        // Scraps of it left hanging in the air once what they were joined to has bent away: too small to be a part of it.
        static void DropScraps(PixelImage image)
        {
            var seen = new bool[image.Width, image.Height];
            var scrap = new List<(int X, int Y)>();
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (seen[x, y] || image[x, y].A == 0) continue;
                    scrap.Clear();
                    scrap.Add((x, y));
                    seen[x, y] = true;
                    for (int i = 0; i < scrap.Count; i++)
                        for (int k = 0; k < 9; k++)
                        {
                            int nx = scrap[i].X + k % 3 - 1, ny = scrap[i].Y + k / 3 - 1;
                            if (!image.Inside(nx, ny) || seen[nx, ny] || image[nx, ny].A == 0) continue;
                            seen[nx, ny] = true;
                            scrap.Add((nx, ny));
                        }
                    if (scrap.Count > 16) continue;
                    foreach (var (sx, sy) in scrap) image[sx, sy] = default;
                }
        }

        // The middle of the neck at a row, with the unevenness of the picture smoothed out of it.
        static float NeckAt(ViewData data, float y)
        {
            float sum = 0;
            for (int k = -2; k <= 2; k++) sum += data.NeckMiddle[Math.Max((int)data.Joint, Math.Min(data.NeckBottom, R(y) + k))];
            return sum / 5;
        }

        // A point of the head in its own place: the frills laid back and in, the chin lifted, the head canted. px, py: from the
        // middle of the head; the result from where the neck meets it.
        static (float X, float Y) HeadAt(ViewData data, Bend b, float ax, float px, float py)
        {
            if (b.Fold > 0.02f)
            {
                // The frills: behind the face, and above it. Seen end on they stand out either side.
                float side = Math.Abs(ax) < 0.3f ? (Math.Abs(px) - 5) / 4 : (-px * Math.Sign(ax) - 1) / 4;
                float w = b.Fold * Clamp01(Math.Max(side, (-py - 4) / 4));
                px = px * (1 - (Math.Abs(ax) < 0.3f ? 0.45f : 0.1f) * w) - ax * 3.5f * w;
                py = py * (1 - 0.6f * w) + 2.5f * w;
            }
            float hingeX = NeckAt(data, data.Joint) - data.HeadX, hingeY = data.Joint - data.HeadY;
            // Seen end on a lifted chin shows as the face drawn short.
            float nod = Math.Abs(b.Tilt) * (1 - Math.Abs(ax));
            float rx = px - hingeX, ry = (py - hingeY) * (1 - 0.3f * Math.Min(1, nod));
            double turned = b.Roll * data.AheadY - b.Tilt * ax;
            float c = (float)Math.Cos(turned), s = (float)Math.Sin(turned);
            return (rx * c - ry * s + hingeX, rx * s + ry * c + hingeY);
        }
    }
}
