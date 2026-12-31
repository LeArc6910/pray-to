using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

// A boss's motions as the game plays them, watched and measured (Docs/BossMotion.md): the boss is left to its own mind
// and the player walks round it, so standing, walking, turning about, wind-ups, blows, being hurt and going down all come
// one out of another as in a fight. Every frame's body is measured against the one before it, and the worst joins are listed.
//
//   dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- <boss id> --motion 30 [--phase n] [--reel] [--portrait] [--out folder]
namespace Game.Client
{
    // One frame of a boss's body: what it shows and where.
    sealed class BodyShot
    {
        public string Key, State, Attack;
        public Sprite Sprite;
        public SpriteRenderer Shape;
        public bool Flip, Hidden;
        // Where the entity stands, where its picture stands (both in the world), how big it is drawn.
        public Vector3 At, Feet, Scale;
        public Vec2 Facing;
    }

    sealed partial class WorldView
    {
        internal BodyShot ShotOf(int id)
        {
            var body = Find(id);
            if (body == null) return null;
            var s = body.Shape;
            return new BodyShot
            {
                Key = s.sprite == null ? "-" : s.sprite.name, State = body.BossState.ToString(), Attack = body.BossAttack?.Id ?? "", Sprite = s.sprite, Shape = s, Flip = s.flipX,
                Hidden = !s.enabled || s.color.a < 0.05f, At = body.Position, Feet = s.transform.position, Scale = s.transform.localScale,
            };
        }
    }

    sealed partial class WorldView
    {
        // What is left of a boss that fell and is drawn apart from its body.
        internal BodyShot ShotOfFall()
        {
            var s = _bossFalls.Count > 0 ? _bossFalls[0].Renderer : _falls.Count > 0 ? _falls[0].Renderer : null;
            if (s == null) return null;
            return new BodyShot { Key = s.sprite == null ? "-" : s.sprite.name, State = "Fallen", Attack = "", Sprite = s.sprite, Shape = s, Flip = s.flipX, Hidden = s.color.a < 0.05f, At = s.transform.position, Feet = s.transform.position, Scale = s.transform.localScale };
        }
    }

    sealed partial class Stage
    {
        // The film shown: how many tiles of ground, and how large each of its pixels is.
        public (int Wide, int High) ReelTiles = (20, 14);
        // A body drawn as it goes: its pictures written out, or others laid over it (LiveFrames.cs), at this time of the clip.
        public LiveFrames Live;
        float LiveAt;
        // What fills the picture from the edges: the body alone in the middle, followed.
        public bool Follow = true;
        // The picture about the player as in the game, not about the boss: what a mark far from its body looks like (--eyes).
        public bool Eyes;
        // The game's own view (--game): as wide and as far drawn back as WorldView would have it on a screen of this many pixels.
        public (int Wide, int High)? GameScreen;

        // As GameRoot.ViewHalfHeight.
        static float HalfHigh((int Wide, int High) screen) => screen.High / (2f * PixelsPerTile * Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(screen.Wide, screen.High) / (14f * PixelsPerTile))));

        // Half the screen's pixels: a phone's picture is as large as a film needs to be.
        (int Wide, int High) GameFilm => GameScreen is (int Wide, int High) screen ? screen.High > screen.Wide ? (screen.Wide / 4 * 2, screen.High / 4 * 2) : (screen.Wide, screen.High) : (0, 0);

        void ShootGame(Movie movie)
        {
            float half = _camera.orthographicSize;
            int high = Mathf.RoundToInt(half * 2 * PixelsPerTile), wide = Mathf.RoundToInt(half * 2 * PixelsPerTile * _camera.aspect);
            var drawn = Scene.Draw(_camera, wide, high, PixelsPerTile, OnPicture, Vector3.zero);
            var film = GameFilm;
            var large = new Color32[film.Wide * film.High];
            for (int y = 0; y < film.High; y++)
                for (int x = 0; x < film.Wide; x++) large[y * film.Wide + x] = drawn[y * high / film.High * wide + x * wide / film.Wide];
            movie.Add(large);
        }

        sealed class Outline
        {
            public HashSet<(int X, int Y)> Filled = new HashSet<(int, int)>();
            public float X, Y;
            public int Top, Bottom;

            public static Outline Of(BodyShot shot)
            {
                var o = new Outline();
                if (shot == null || shot.Sprite == null || shot.Hidden) return o;
                var rect = shot.Sprite.textureRect;
                var data = shot.Sprite.texture.Data;
                int w = (int)rect.width, h = (int)rect.height;
                var off = (shot.Feet - shot.At) * PixelsPerTile;
                o.Top = int.MinValue;
                o.Bottom = int.MaxValue;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (data[((int)rect.y + y) * shot.Sprite.texture.width + (int)rect.x + x].a < 128) continue;
                        float px = x + 0.5f - shot.Sprite.pivot.x, py = y + 0.5f - shot.Sprite.pivot.y;
                        int ix = (int)MathF.Floor((shot.Flip ? -px : px) * shot.Scale.x + off.x), iy = (int)MathF.Floor(py * shot.Scale.y + off.y);
                        if (!o.Filled.Add((ix, iy))) continue;
                        o.X += ix;
                        o.Y += iy;
                        o.Top = Math.Max(o.Top, iy);
                        o.Bottom = Math.Min(o.Bottom, iy);
                    }
                if (o.Filled.Count > 0) (o.X, o.Y) = (o.X / o.Filled.Count, o.Y / o.Filled.Count);
                return o;
            }
        }

        // The first two or three words of a sprite's key that are not a number: which pose, not which frame of it.
        static string PoseOf(BodyShot s) => s == null ? "-" : string.Join("/", s.Key.Split('/').Where(w => w.Length > 0 && !char.IsDigit(w[0]) && w[0] != '-'));

        sealed class Joint
        {
            public string From, To, State;
            public float At, Changed, Shift;
            public int Top;
        }

        public void Reel(string id, float seconds, int phase, string folder, bool film, string tag = "", bool falls = true)
        {
            var inv = CultureInfo.InvariantCulture;
            var actor = Prepare(id, null, phase, 0);
            foreach (var body in Bodies) body.StateTicks = 1;
            Put(actor.Position + new Vec2(0, -4.5f));
            _width = ReelTiles.Wide * PixelsPerTile;
            _height = ReelTiles.High * PixelsPerTile;
            _camera.aspect = _width / (float)_height;
            using var movie = film ? new Movie(Path.Combine(folder, $"motion_{tag}p{phase}.mp4"), _width, _height, FramesPerSecond, 3) : null;
            using var bare = film ? new Movie(Path.Combine(folder, $"body_{tag}p{phase}.mp4"), BareSide, BareSide, FramesPerSecond, 2) : null;
            var log = new StringBuilder("t,state,attack,key,flip,x,y,feetx,feety,moved,changed,shift,top\n");
            var joints = new List<Joint>();
            BodyShot was = null;
            Outline wasDrawn = null;
            float spent = 0;
            int frames = (int)(seconds * FramesPerSecond), turnsAtOnce = 0, slid = 0, stood = 0;
            float walked = 0, walkTime = 0;
            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)FramesPerSecond;
                // Round the boss, the other way every four seconds, straight across it now and then, and stood still between.
                float beat = t % 8;
                var from = _player.Position - actor.Position;
                var round = new Vec2(-from.Y, from.X).Normalized * (t % 16 < 8 ? 1 : -1);
                var move = beat < 3 ? round + from.Normalized * (5 - from.Length) * 0.4f : beat < 4.2f ? from.Normalized * -1 : beat < 6 ? from.Normalized * (from.Length < 7 ? 1 : 0) : Vec2.Zero;
                if (move.LengthSquared > 1) move = move.Normalized;
                Step(move, from.Normalized * -1, film ? movie : null, actor);
                // Hurt now and then, as in a fight.
                if (i % (FramesPerSecond * 3) == FramesPerSecond) World.Hurt(actor, 1);
                var shot = _view.ShotOf(actor.Id);
                if (shot == null) continue;
                bare?.Add(Bare(shot));
                var drawn = Outline.Of(shot);
                if (was != null)
                {
                    var moved = (shot.At - was.At).magnitude * PixelsPerTile;
                    bool same = shot.Sprite == was.Sprite && shot.Flip == was.Flip && shot.Hidden == was.Hidden;
                    float changed = 0, shift = 0;
                    int top = 0;
                    if (drawn.Filled.Count > 0 && wasDrawn.Filled.Count > 0)
                    {
                        if (!same)
                        {
                            int both = drawn.Filled.Count(wasDrawn.Filled.Contains);
                            changed = 1 - both / (float)(drawn.Filled.Count + wasDrawn.Filled.Count - both);
                        }
                        shift = MathF.Sqrt((drawn.X - wasDrawn.X) * (drawn.X - wasDrawn.X) + (drawn.Y - wasDrawn.Y) * (drawn.Y - wasDrawn.Y));
                        top = drawn.Top - wasDrawn.Top;
                    }
                    else if (drawn.Filled.Count != wasDrawn.Filled.Count) changed = 1;
                    joints.Add(new Joint { From = PoseOf(was), To = PoseOf(shot), State = was.State == shot.State ? shot.State : was.State + ">" + shot.State, At = t, Changed = changed, Shift = shift, Top = top });
                    // A picture that stands still while the ground goes by under it.
                    if (moved > 0.6f && moved < 20) { walked += moved; walkTime += 1f / FramesPerSecond; stood = shot.Sprite == was.Sprite ? stood + 1 : 0; if (stood >= FramesPerSecond / 5) slid++; } else stood = 0;
                    log.AppendLine(string.Join(",", new[] { t.ToString("0.00", inv), shot.State, shot.Attack, shot.Key, shot.Flip ? "1" : "0", shot.At.x.ToString("0.00", inv), shot.At.y.ToString("0.00", inv), ((shot.Feet - shot.At).x * 16).ToString("0.0", inv), ((shot.Feet - shot.At).y * 16).ToString("0.0", inv), moved.ToString("0.0", inv), changed.ToString("0.00", inv), shift.ToString("0.0", inv), top.ToString() }));
                }
                was = shot;
                wasDrawn = drawn;
            }
            spent = seconds;
            // And down it goes.
            if (film && falls)
            {
                var fall = new System.Text.StringBuilder("t,state,key,flip,x,y\n");
                foreach (var body in Bodies.ToList()) Fell(body);
                for (int i = 0; i < FramesPerSecond * 4; i++)
                {
                    Step(Vec2.Zero, new Vec2(0, 1), movie, actor);
                    var gone = _view.ShotOfFall() ?? _view.ShotOf(actor.Id) ?? new BodyShot { At = was.At, Feet = was.Feet, Scale = was.Scale };
                    bare.Add(Bare(gone));
                    fall.AppendLine(string.Join(",", new[] { (i / (float)FramesPerSecond).ToString("0.00", inv), gone.State ?? "", gone.Key ?? "-", gone.Flip ? "1" : "0", gone.At.x.ToString("0.00", inv), gone.At.y.ToString("0.00", inv) }));
                }
                File.WriteAllText(Path.Combine(folder, $"fall_{tag}p{phase}.csv"), fall.ToString());
            }
            File.WriteAllText(Path.Combine(folder, $"motion_{tag}p{phase}.csv"), log.ToString());
            Console.WriteLine($"{id} {phase}페이즈 {spent:0}초: 걷는 동안 {(walkTime > 0 ? walked / walkTime / PixelsPerTile : 0):0.0}칸/초 {walkTime:0.0}초, 멈춘 그림으로 미끄러진 장 {slid}");
            foreach (var g in joints.Where(j => j.Changed > 0.3f || j.Shift > 6).GroupBy(j => (j.From, j.To)).OrderByDescending(g => g.Count() * g.Average(j => j.Changed)).Take(14))
                Console.WriteLine($"  {g.Count(),3}번 바뀐 넓이 {g.Average(j => j.Changed),5:0.00} 옮김 {g.Average(j => j.Shift),5:0.0}px 키 {g.Average(j => j.Top),5:0.0} | {g.Key.From} -> {g.Key.To} | {g.First().State} @{g.First().At:0.0}");
        }

        int BareSide = 112;
        // How far up the picture its feet stand: lower for a body that flies, for its wings to stay in.
        int BareLow = 112 / 3;
        public int? BareFeet;

        // The body alone on a chequered floor that goes by under it: nothing of the blows' light over it, sliding shows at once.
        Color32[] Bare(BodyShot shot)
        {
            var picture = new Color32[BareSide * BareSide];
            int left = (int)MathF.Round(shot.At.x * PixelsPerTile) - BareSide / 2, low = (int)MathF.Round(shot.At.y * PixelsPerTile) - BareLow;
            for (int y = 0; y < BareSide; y++)
                for (int x = 0; x < BareSide; x++)
                {
                    bool dark = ((((left + x) >> 4) + ((low + y) >> 4)) & 1) == 0;
                    picture[(BareSide - 1 - y) * BareSide + x] = dark ? new Color32(96, 100, 112, 255) : new Color32(112, 116, 128, 255);
                }
            if (shot.Sprite == null || shot.Hidden) return picture;
            var rect = shot.Sprite.textureRect;
            var data = shot.Sprite.texture.Data;
            int offX = (int)MathF.Round(shot.Feet.x * PixelsPerTile) - left, offY = (int)MathF.Round(shot.Feet.y * PixelsPerTile) - low;
            for (int y = 0; y < (int)rect.height; y++)
                for (int x = 0; x < (int)rect.width; x++)
                {
                    var c = data[((int)rect.y + y) * shot.Sprite.texture.width + (int)rect.x + x];
                    if (c.a < 128) continue;
                    float px = x + 0.5f - shot.Sprite.pivot.x;
                    int ix = offX + (int)MathF.Floor(shot.Flip ? -px : px), iy = offY + (int)MathF.Floor(y + 0.5f - shot.Sprite.pivot.y);
                    if (ix >= 0 && iy >= 0 && ix < BareSide && iy < BareSide) picture[(BareSide - 1 - iy) * BareSide + ix] = c;
                }
            return picture;
        }

        // A frame with the boss left to itself.
        void Step(Vec2 move, Vec2 aim, Movie movie, Boss actor)
        {
            float seconds = 1f / FramesPerSecond;
            _tickClock += seconds;
            while (_tickClock >= World.TickSeconds)
            {
                _tickClock -= World.TickSeconds;
                Tick(move, aim, false);
            }
            Time.deltaTime = seconds;
            Time.time += seconds;
            Time.frameCount++;
            _client.AdvanceRenderClock(seconds);
            _view.UpdateTiles(_client.TakeChangedTiles());
            Live?.Restore();
            if (GameScreen is (int Wide, int High) screen) _camera.orthographicSize = HalfHigh(screen) * _view.ViewScale;
            Render(_tickClock / World.TickSeconds, seconds);
            if (Live != null && movie != null)
            {
                var shown = _view.ShotOf(actor.Id);
                bool sunk = false;
                if (actor.IsDead || shown == null) shown = _view.ShotOfFall() ?? shown;
                else _view.DrawnLive(actor.Id, out sunk);
                Live.Show(shown, sunk, LiveAt);
            }
            if (movie == null) return;
            if (GameScreen != null)
            {
                ShootGame(movie);
                return;
            }
            var kept = _camera.transform.position;
            if (Eyes) _middle = _player.Position;
            else if (Follow && _view.ShotOf(actor.Id) is BodyShot shot) _middle = new Vec2(shot.At.x, shot.At.y + 0.8f);
            _camera.transform.position = new Vector3(_middle.X, _middle.Y, kept.z);
            movie.Add(Scene.Draw(_camera, _width, _height, PixelsPerTile, OnPicture, kept - _camera.transform.position));
            _camera.transform.position = kept;
        }
    }

    // A film written straight through ffmpeg, every pixel so many across.
    sealed class Movie : IDisposable
    {
        readonly Process _ffmpeg;
        readonly byte[] _raw;

        public Movie(string path, int width, int height, int fps, int zoom)
        {
            _raw = new byte[width * height * 3];
            _ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -loglevel error -f rawvideo -pix_fmt rgb24 -s {width}x{height} -r {fps} -i - -vf scale=iw*{zoom}:ih*{zoom}:flags=neighbor -c:v libx264 -preset fast -crf 20 -pix_fmt yuv420p -movflags +faststart \"{path}\"") { RedirectStandardInput = true, UseShellExecute = false });
        }

        public void Add(Color32[] pixels)
        {
            for (int i = 0; i < pixels.Length; i++) (_raw[i * 3], _raw[i * 3 + 1], _raw[i * 3 + 2]) = (pixels[i].r, pixels[i].g, pixels[i].b);
            _ffmpeg.StandardInput.BaseStream.Write(_raw, 0, _raw.Length);
        }

        public void Dispose()
        {
            _ffmpeg.StandardInput.Close();
            _ffmpeg.WaitForExit();
        }
    }
}
