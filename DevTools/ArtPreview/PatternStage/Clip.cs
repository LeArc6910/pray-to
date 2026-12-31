using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

// One motion of a boss at a time, the same every time it is filmed, for laying an old motion and a new one side by side
// (Docs/BossMotion.md): the player stands still on one side of it, so it faces that way, and it does one thing between
// standing and standing.
//
//   ... -- <boss id> --clip <what>[,<what>...] [--face side|front|frontside|back|backside|left] [--phase n] [--portrait] [--game] [--dump folder | --frames folder] --out folder
//
// <what> is the id of an attack, or enter or sleep (first), idle, walk, turn, roar, hurt, stun, reel (stunned with nothing
// cut off it) or fall (last), and of the void devourer belly (swallowed by it, Inside.cs). Each is a film of the game's picture
// (clip_<what>.mp4), one of the body alone (body_<what>.mp4) and a list of the pictures shown (clip_<what>.csv).
namespace Game.Client
{
    sealed partial class Stage
    {
        static readonly Dictionary<string, Vec2> Faces = new Dictionary<string, Vec2>
        {
            ["side"] = new Vec2(1, 0), ["front"] = new Vec2(0, -1), ["frontside"] = new Vec2(1, -1).Normalized,
            ["back"] = new Vec2(0, 1), ["backside"] = new Vec2(1, 1).Normalized, ["left"] = new Vec2(-1, 0),
        };

        const float ClipLead = 0.6f, ClipTail = 1.1f, ClipMost = 9;

        public bool Clip(string id, string what, string face, int phase, string folder, string tag = "")
        {
            var way = Faces[face];
            var body = Bodies.First(b => b.Definition.Id == id);
            if (what == "belly") return Belly(body, way, phase, folder, $"{what}{tag}");
            var attack = body.Definition.Attacks.FirstOrDefault(a => a.Id == what);
            if (attack == null && what != "enter" && what != "idle" && what != "hurt" && what != "walk" && what != "roar" && what != "stun" && what != "fall" && what != "sleep" && what != "turn" && what != "reel") return false;
            if ((what == "enter" || what == "sleep") && _boss.State != BossState.Dormant) return false;
            bool unwoken = what == "enter" || what == "sleep";
            if (!unwoken) Prepare(id, attack, what == "roar" ? Math.Max(1, phase - 1) : phase, 0);
            float reach = attack == null ? 4.5f : Math.Clamp(attack.Shape == AttackShape.Cone ? attack.Radius * 0.7f : 5, body.Definition.Radius + 1.2f, 5);
            // Far enough not to wake it.
            if (what == "sleep") reach = body.Arena.Reach(way) - 1;
            // Out of the reach of every blow it would come up for, or it stands where it is.
            var shortest = body.Definition.Attacks.Where(a => a.Phases.Count == 0 || a.Phases.Contains(body.Phase)).OrderBy(a => a.Range).First();
            // One whose blows reach anywhere (the warden's pillars) never comes up by itself: it is walked here, at its own pace.
            bool led = shortest.Range > 12;
            float near = led ? 2.4f : shortest.Range + 0.4f;
            if (what == "walk") reach = Math.Max(reach, near + 0.4f);
            Vec2 Before() => body.Position + way * reach;
            if (what == "walk") body.Position = body.Start - way * 3;
            Put(Before());
            // Not still turned the way its last clip ended.
            if (!unwoken) body.Facing = way;
            _width = ReelTiles.Wide * PixelsPerTile;
            _height = ReelTiles.High * PixelsPerTile;
            _camera.aspect = _width / (float)_height;
            if (GameScreen is (int Wide, int High) screen) _camera.aspect = screen.Wide / (float)screen.High;
            string name = $"{what}{tag}{(GameScreen == null ? "" : "_game")}";
            using var movie = GameScreen == null ? new Movie(Path.Combine(folder, $"clip_{name}.mp4"), _width, _height, FramesPerSecond, 3)
                : new Movie(Path.Combine(folder, $"clip_{name}.mp4"), GameFilm.Wide, GameFilm.High, FramesPerSecond, 1);
            // The whale, the dragon and the hydra are as long as the screen is wide: a wider picture of it, drawn as large as the others'.
            bool wide = id == "red_dragon" || id == "black_hydra", whale = id == "void_devourer";
            BareSide = whale ? 400 : wide ? 352 : 112;
            BareLow = BareFeet ?? (whale ? 170 : wide ? 92 : BareSide / 3);
            using var bare = new Movie(Path.Combine(folder, $"body_{name}.mp4"), BareSide, BareSide, FramesPerSecond, wide || whale ? 2 : 3);
            var log = new StringBuilder("t,state,key,flip,x,y\n");
            int filmed = 0, quiet = 0;
            Live?.Begin(name, face);
            var held = Follow;

            // Standing with nothing on its mind (Hold leaves it at the end of its last blow).
            void Stand()
            {
                Hold(null, null);
                foreach (var b in Bodies.Where(b => b.State == BossState.Recover)) b.Attack = null;
            }

            // The boss stood where it is unless the clip is what it does by itself.
            void Shoot(Vec2 move, bool free)
            {
                if (!free) Stand();
                LiveAt = filmed / (float)FramesPerSecond;
                Step(move, (body.Position - _player.Position).Normalized, movie, body);
                var shot = _view.ShotOf(body.Id);
                if (body.IsDead || shot == null) shot = _view.ShotOfFall() ?? shot;
                if (shot != null)
                {
                    bare.Add(Bare(shot));
                    log.AppendLine(string.Join(",", (filmed / (float)FramesPerSecond).ToString("0.00", CultureInfo.InvariantCulture), shot.State, shot.Key, shot.Flip ? "1" : "0",
                        shot.At.x.ToString("0.00", CultureInfo.InvariantCulture), shot.At.y.ToString("0.00", CultureInfo.InvariantCulture)));
                }
                filmed++;
            }

            for (int t = 0; !unwoken && t < World.Ticks(1.2f); t++)
            {
                Stand();
                Idle();
            }
            int Frames(float seconds) => (int)(seconds * FramesPerSecond);
            for (int i = 0; i < Frames(ClipLead); i++) Shoot(Vec2.Zero, unwoken);
            switch (what)
            {
                case "enter":
                    World.WakeNow(_boss);
                    for (int i = 0; i < Frames(ClipMost) && (i < 5 || body.State == BossState.Enter); i++) Shoot(Vec2.Zero, true);
                    break;
                case "roar":
                    // The next one from where it is: the phases only go up.
                    if (body.Phase > _definition.Thresholds.Count) return false;
                    float line = _definition.Thresholds[body.Phase - 1] / 100f;
                    foreach (var b in Bodies) BringTo(b, line - 0.02f);
                    for (int i = 0; i < Frames(ClipMost) && (i < Frames(0.8f) || body.State == BossState.Roar || body.State == BossState.Interlude); i++) Shoot(Vec2.Zero, true);
                    break;
                case "sleep":
                    for (int i = 0; i < Frames(6); i++) Shoot(Vec2.Zero, true);
                    break;
                case "turn":
                    // Whoever it watches is behind it all at once, then to one side: more than half round, and a quarter back.
                    foreach (float by in new[] { -170f, -80f })
                    {
                        var to = Vec2.FromAngle(way.Angle + by * MathF.PI / 180);
                        Put(body.Position + to * reach);
                        for (int i = 0; i < Frames(by < -100 ? 2.8f : 1.8f); i++)
                        {
                            body.Facing = to;
                            Shoot(Vec2.Zero, false);
                        }
                    }
                    break;
                case "idle":
                    for (int i = 0; i < Frames(7); i++) Shoot(Vec2.Zero, false);
                    break;
                case "hurt":
                    // Small blows while it stands: only the flinch, no phase and no broken part.
                    for (int i = 0; i < Frames(2.8f); i++)
                    {
                        if (i % Frames(0.7f) == 0) World.Hurt(body, (int)Math.Max(1, body.MaxHealth * 0.002f));
                        Shoot(Vec2.Zero, false);
                    }
                    break;
                case "stun" when body.Device is World.HydraBody hydra:
                    // A head is cut off it: it writhes, and the wait before that head is there again is left out.
                    hydra.Force(1);
                    for (int i = 0; i < Frames(3.2f); i++) Shoot(Vec2.Zero, body.State == BossState.Stun);
                    for (int t = 0; t < World.Ticks(20) && hydra.WindowSeconds > 0.8f; t++)
                    {
                        Stand();
                        Idle();
                    }
                    for (int i = 0; i < Frames(2.6f); i++) Shoot(Vec2.Zero, false);
                    break;
                case "stun":
                case "reel":
                    body.State = BossState.Stun;
                    body.StateTicks = World.Ticks(2.4f);
                    for (int i = 0; i < Frames(ClipMost) && (i < 5 || body.State == BossState.Stun); i++) Shoot(Vec2.Zero, true);
                    break;
                case "walk":
                    // After a player walking off, who then stops: it comes up to them and stands.
                    // With the blow of the shortest reach in mind, and stood before it comes to that.
                    for (int i = 0; i < Frames(3.4f); i++)
                    {
                        bool comes = Vec2.Distance(_player.Position, body.Position) > near;
                        if (comes && led) (body.Position, body.Facing) = (body.Position + way * (body.Definition.Speed / FramesPerSecond), way);
                        else if (comes) (body.State, body.StateTicks, body.Attack) = (BossState.Approach, 1000, shortest);
                        // One that goes about by its doors alone (the void lord, no speed) never glides by itself: led after them, so what it has for a walk is seen.
                        if (body.Definition.Speed <= 0 && body.Definition.Id == "void_lord" && (led || !comes) && Vec2.Distance(_player.Position, body.Position) > 4.4f)
                        {
                            body.Facing = (_player.Position - body.Position).Normalized;
                            body.Position += body.Facing * (2.6f / FramesPerSecond);
                        }
                        Shoot(i < Frames(2.2f) ? way : Vec2.Zero, comes && !led);
                    }
                    break;
                case "fall":
                    // One blow takes no more than the part it lands on (World.RedDragon.cs): struck until it is dead.
                    foreach (var b in Bodies.ToList())
                        for (int i = 0; i < 60 && !b.IsDead; i++)
                        {
                            World.Hurt(b, (int)Math.Ceiling(b.Health));
                            if (!b.IsDead) Shoot(Vec2.Zero, true);
                        }
                    for (int i = 0; i < Frames(wide ? 5.6f : 3); i++) Shoot(Vec2.Zero, true);
                    break;
                default:
                    if (!World.ForceAttack(body, attack.Id)) return false;
                    // Its own recovery to the end as well, up to the moment it would think of the next thing.
                    for (int i = 0; i < Frames(ClipMost + 4) && quiet < 2; i++)
                    {
                        Hold(body, attack);
                        Shoot(Vec2.Zero, true);
                        quiet = Busy(body) || body.State == BossState.Recover && body.StateTicks > 0 && body.StateTicks < 900 ? 0 : quiet + 1;
                    }
                    break;
            }
            if (what != "fall" && what != "sleep") for (int i = 0; i < Frames(ClipTail); i++) Shoot(Vec2.Zero, false);
            Follow = held;
            Live?.End();
            File.WriteAllText(Path.Combine(folder, $"clip_{name}.csv"), log.ToString());
            Console.WriteLine($"{what} {face}: {filmed / (float)FramesPerSecond:0.0}초");
            return true;
        }
    }
}
