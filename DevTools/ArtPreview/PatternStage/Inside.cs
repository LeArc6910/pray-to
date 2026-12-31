using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

// Swallowed by the void devourer: no attack of its own but what comes of one (swallow), and nearly all of it pictures and
// words over the world (WorldView.DrawBelly). The player stands still till its jaws take them, looks about for a moment and
// strikes till it coughs them up; what the screen asks of the GUI is laid over the film, a point of it to a pixel.
namespace Game.Client
{
    sealed partial class WorldView
    {
        internal void StageBelly() => DrawBelly();
    }

    sealed partial class Stage
    {
        const int InsideZoom = 3;

        bool Belly(Boss body, Vec2 way, int phase, string folder, string name)
        {
            var attack = body.Definition.Attacks.FirstOrDefault(a => a.Id == "swallow");
            if (attack == null) return false;
            Prepare(body.Definition.Id, attack, phase, 0);
            Put(body.Position + way * 4.5f);
            body.Facing = way;
            _width = ReelTiles.Wide * PixelsPerTile;
            _height = ReelTiles.High * PixelsPerTile;
            _camera.aspect = _width / (float)_height;
            int wide = _width * InsideZoom, high = _height * InsideZoom;
            string film = Path.Combine(folder, $"clip_{name}.mp4"), bare = Path.Combine(folder, $"bare_{name}.mp4"), words = Path.Combine(folder, $"words_{name}.ass");
            var lines = new StringBuilder($"[Script Info]\nPlayResX: {wide}\nPlayResY: {high}\n[V4+ Styles]\nFormat: Name, Fontname, Fontsize, PrimaryColour, Bold, BorderStyle, Outline, Shadow, Alignment, Encoding\nStyle: Default,WenQuanYi Zen Hei,14,&H00FFFFFF,0,1,0,0,5,1\n[Events]\nFormat: Layer, Start, End, Style, MarginL, MarginR, MarginV, Text\n");
            var log = new StringBuilder("t,inside,beats,x,y\n");
            int filmed = 0;
            using (var movie = new Movie(bare, wide, high, FramesPerSecond, 1))
            {
                void Shoot(bool strike)
                {
                    float seconds = 1f / FramesPerSecond;
                    _tickClock += seconds;
                    while (_tickClock >= World.TickSeconds)
                    {
                        _tickClock -= World.TickSeconds;
                        Tick(Vec2.Zero, (body.Position - _player.Position).Normalized, false, strike);
                    }
                    Time.deltaTime = seconds;
                    Time.time += seconds;
                    Time.frameCount++;
                    _client.AdvanceRenderClock(seconds);
                    _view.UpdateTiles(_client.TakeChangedTiles());
                    Render(_tickClock / World.TickSeconds, seconds);
                    // The game's own camera: on whoever is inside.
                    var small = Scene.Draw(_camera, _width, _height, PixelsPerTile, OnPicture, Vector3.zero);
                    var large = new Color32[wide * high];
                    for (int y = 0; y < high; y++)
                        for (int x = 0; x < wide; x++) large[y * wide + x] = small[y / InsideZoom * _width + x / InsideZoom];
                    var asked = new List<GuiDraw>();
                    var (screenWide, screenHigh) = (Screen.width, Screen.height);
                    (Screen.width, Screen.height, GUI.Drawn) = (wide, high, asked);
                    _view.StageBelly();
                    (Screen.width, Screen.height, GUI.Drawn) = (screenWide, screenHigh, null);
                    foreach (var draw in asked)
                        if (draw.Words == null) Lay(large, wide, high, draw);
                        else lines.AppendLine($"Dialogue: 0,{Clock(filmed)},{Clock(filmed + 1)},Default,0,0,0,{{\\pos({F(draw.At.x + draw.At.width / 2)},{F(draw.At.y + draw.At.height / 2)})\\fs{draw.Size}\\b{(draw.Bold ? 1 : 0)}\\c&H{Byte(draw.Color.b)}{Byte(draw.Color.g)}{Byte(draw.Color.r)}&\\1a&H{Byte(1 - draw.Color.a)}&}}{draw.Words}");
                    movie.Add(large);
                    log.AppendLine($"{F(filmed / (float)FramesPerSecond)},{_player.SwallowedBy != 0},{_player.SwallowBeats},{F(_player.Position.X)},{F(_player.Position.Y)}");
                    filmed++;
                }

                for (int t = 0; t < World.Ticks(1.2f); t++)
                {
                    Hold(null, null);
                    foreach (var b in Bodies.Where(b => b.State == BossState.Recover)) b.Attack = null;
                    Idle();
                }
                if (!World.ForceAttack(body, attack.Id)) return false;
                int inside = 0;
                for (int i = 0; i < FramesPerSecond * 14 && !(inside > 0 && _player.SwallowedBy == 0); i++)
                {
                    Hold(body, attack);
                    Shoot(inside > FramesPerSecond * 0.7f);
                    if (_player.SwallowedBy != 0) inside++;
                }
                for (int i = 0; i < FramesPerSecond * ClipTail; i++)
                {
                    Hold(body, attack);
                    Shoot(false);
                }
                if (inside == 0) return false;
            }
            File.WriteAllText(words, lines.ToString());
            using (var burn = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -loglevel error -i \"{bare}\" -vf \"ass='{words}'\" -c:v libx264 -preset fast -crf 20 -pix_fmt yuv420p -movflags +faststart \"{film}\"") { UseShellExecute = false })) burn.WaitForExit();
            File.Delete(bare);
            File.Delete(words);
            File.WriteAllText(Path.Combine(folder, $"clip_{name}.csv"), log.ToString());
            Console.WriteLine($"belly: {filmed / (float)FramesPerSecond:0.0}초");
            return true;
        }

        static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
        static string Byte(float share) => ((int)(Math.Clamp(share, 0, 1) * 255)).ToString("X2");
        static string Clock(int frame) => TimeSpan.FromSeconds(frame / (double)FramesPerSecond).ToString(@"h\:mm\:ss\.ff", CultureInfo.InvariantCulture);

        // A picture of the GUI over the film; a texture's rows go up, the film's down.
        static void Lay(Color32[] film, int wide, int high, GuiDraw draw)
        {
            var picture = draw.Picture;
            int left = (int)MathF.Round(draw.At.x), top = (int)MathF.Round(draw.At.y), across = (int)MathF.Round(draw.At.width), down = (int)MathF.Round(draw.At.height);
            if (picture == null || across <= 0 || down <= 0) return;
            for (int y = Math.Max(0, top); y < Math.Min(high, top + down); y++)
                for (int x = Math.Max(0, left); x < Math.Min(wide, left + across); x++)
                {
                    var c = picture.Data[(picture.height - 1 - (y - top) * picture.height / down) * picture.width + (x - left) * picture.width / across];
                    float a = c.a / 255f * draw.Color.a;
                    if (a <= 0) continue;
                    ref var on = ref film[y * wide + x];
                    on = new Color32((byte)(on.r + (c.r * draw.Color.r - on.r) * a), (byte)(on.g + (c.g * draw.Color.g - on.g) * a), (byte)(on.b + (c.b * draw.Color.b - on.b) * a), 255);
                }
        }
    }
}
