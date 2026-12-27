using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEngine;

// The bosses that are no set of frames but a body drawn afresh into one page as it moves (the whale, the dragon, the hydra):
// what the page shows through a motion as pictures in a folder, and a folder's pictures laid over the page, for the motions
// a local video model makes (Docs/BossMotion.md, LOCAL_TASKS.md). Nothing here goes into the game.
//
//   ... -- red_dragon --clip dragon_claw --dump <folder> ...     <Way>/<clip>_<nnn>.png and <clip>.csv, sixteen pictures a second
//   ... -- red_dragon --clip dragon_claw --frames <folder> ...   filmed with those of the pictures that are there
//
// Such a body has no frame numbers, so its pictures are told by the clock of the clip: picture nnn is what is seen from
// nnn/16 of a second after the clip begins, and the same clip runs the same every time. <folder> may also hold one such folder
// for each motion (pick/). Before the first picture of a clip the first is shown and after the last the last: a motion drawn from
// another picture of the boss must not turn into the game's body half way. A picture is as large as the page and lies on it as the drawn one does: where the body is, how
// high it flies and what is thrown stay the game's.
namespace Game.Client
{
    sealed partial class WorldView
    {
        // The page's sprite of a body drawn as it goes, and whether it can be laid over: not while it goes under the ground.
        internal bool DrawnLive(int id, out bool sunk)
        {
            sunk = false;
            var body = Find(id);
            if (body == null) return false;
            if (_whales.TryGetValue(body, out var whale)) sunk = whale.Pose.Sunk > 0.3f;
            return true;
        }
    }

    sealed class LiveFrames
    {
        public const int PerSecond = 16;
        static readonly string[] Bosses = { "void_devourer", "red_dragon", "black_hydra" };
        static readonly Dictionary<string, string> Ways = new Dictionary<string, string>
        {
            ["side"] = "Side", ["front"] = "Front", ["frontside"] = "FrontSide", ["back"] = "Back", ["backside"] = "BackSide",
        };

        public static bool Draws(string boss) => Bosses.Contains(boss);

        readonly string _dump;
        readonly string[] _folders = Array.Empty<string>();
        readonly Dictionary<string, Color32[]> _read = new Dictionary<string, Color32[]>();
        readonly List<string> _log = new List<string>();
        string _clip = "", _way = "Side";
        int _last = -1;
        // The first and the last number of the clip's pictures.
        (int From, int To)? _span;
        // The page laid over, and what the game had drawn on it.
        Texture2D _page;
        Color32[] _drawn;

        // How many of the film's frames showed a picture put in, out of how many.
        public int Shown { get; private set; }
        public int Filmed { get; private set; }
        public int Used => _read.Count(r => r.Value != null);

        LiveFrames(string dump, string[] folders) => (_dump, _folders) = (dump, folders);

        public static LiveFrames Dump(string folder) => new LiveFrames(folder, Array.Empty<string>());

        public static LiveFrames Put(string root)
        {
            bool Holds(string folder) => Ways.Values.Any(w => Directory.Exists(Path.Combine(folder, w)));
            var folders = !Directory.Exists(root) ? Array.Empty<string>() : Holds(root) ? new[] { root } : Directory.GetDirectories(root).Where(Holds).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            if (folders.Length == 0) throw new InvalidDataException($"{root}: 끼울 장이 없다");
            return new LiveFrames(null, folders);
        }

        public void Begin(string clip, string face)
        {
            (_clip, _last, Shown, Filmed) = (clip, -1, 0, 0);
            if (!Ways.TryGetValue(face, out _way)) throw new InvalidDataException($"--face {face}: 왼쪽은 장이 없다(오른쪽 side로 찍는다)");
            _log.Clear();
            _read.Clear();
            var numbers = _folders.Select(f => Path.Combine(f, _way)).Where(Directory.Exists)
                .SelectMany(f => Directory.GetFiles(f, clip + "_*.png")).Select(f => Path.GetFileNameWithoutExtension(f).Substring(clip.Length + 1))
                .Where(n => n.Length > 0 && n.All(char.IsDigit)).Select(n => int.Parse(n, CultureInfo.InvariantCulture)).ToArray();
            _span = numbers.Length > 0 ? (numbers.Min(), numbers.Max()) : null;
        }

        // Before the game draws: the page as the game left it, for it may not draw it anew this time.
        public void Restore()
        {
            if (_page is null) return;
            _page.SetPixels32(_drawn);
            _page = null;
        }

        // After the game has drawn and before the film sees it.
        public void Show(BodyShot shot, bool sunk, float at)
        {
            Filmed++;
            if (shot?.Sprite == null) return;
            int n = (int)MathF.Floor(at * PerSecond + 1e-3f);
            var page = shot.Sprite.texture;
            if (_dump != null)
            {
                if (n == _last) return;
                _last = n;
                Directory.CreateDirectory(Path.Combine(_dump, _way));
                Png.Save(Image(page), Path.Combine(_dump, _way, $"{_clip}_{n:000}.png"));
                var off = shot.Feet - shot.At;
                _log.Add(string.Join(",", n, (n / (float)PerSecond).ToString("0.000", CultureInfo.InvariantCulture), shot.State, Tenth(off.x * Sprites.PixelsPerUnit), Tenth(off.y * Sprites.PixelsPerUnit),
                    shot.Scale.x.ToString("0.00", CultureInfo.InvariantCulture), shot.Hidden ? 1 : 0, sunk ? 1 : 0));
                return;
            }
            if (sunk || shot.Hidden || Find(n, page) is not Color32[] picture) return;
            (_page, _drawn) = (page, page.GetPixels32());
            page.SetPixels32(picture);
            Shown++;
        }

        public void End()
        {
            Restore();
            if (_dump != null) File.WriteAllLines(Path.Combine(_dump, $"{_clip}.csv"), _log.Prepend("n,t,state,x,y,scale,hidden,sunk"));
            else Console.WriteLine($"  영상 장 {Used}장이 {Filmed}장 가운데 {Shown}장({100 * Shown / Math.Max(1, Filmed)}%)에 나왔다");
        }

        static string Tenth(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        Color32[] Find(int n, Texture2D page)
        {
            if (_span is not (int from, int to)) return null;
            string name = $"{_clip}_{Math.Clamp(n, from, to):000}.png";
            if (_read.TryGetValue(name, out var kept)) return kept;
            string path = _folders.Select(f => Path.Combine(f, _way, name)).FirstOrDefault(File.Exists);
            if (path == null) return _read[name] = null;
            var image = SamuraiFrames.Read(path);
            if (image.Width != page.width || image.Height != page.height) throw new InvalidDataException($"{path}: {image.Width}×{image.Height}, {page.width}×{page.height}이어야 한다");
            var pixels = new Color32[page.width * page.height];
            for (int y = 0; y < page.height; y++)
                for (int x = 0; x < page.width; x++)
                {
                    var c = image[x, y];
                    if (c.A > 0) pixels[(page.height - 1 - y) * page.width + x] = new Color32(c.R, c.G, c.B, c.A);
                }
            return _read[name] = pixels;
        }

        static PixelImage Image(Texture2D page)
        {
            var image = new PixelImage(page.width, page.height);
            for (int y = 0; y < page.height; y++)
                for (int x = 0; x < page.width; x++)
                {
                    var c = page.Data[(page.height - 1 - y) * page.width + x];
                    if (c.a > 0) image[x, y] = new Rgba(c.r, c.g, c.b, c.a);
                }
            return image;
        }
    }
}
