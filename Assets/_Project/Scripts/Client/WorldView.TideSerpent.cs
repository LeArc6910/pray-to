using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The tide serpent on the beats of its attacks (Docs/BossRemake.md 4): its body for each of them, the water
    // running in and out over the hall, and the loops of its back that break it. The rules are World.TideSerpent.cs, the
    // deep water comes as the boss's floor (WorldView.PlagueMarshal.Rot.cs draws it). ----
    sealed partial class WorldView
    {
        const string SerpentId = "tide_serpent";
        const float SerpentOneBeat = 0.25f;
        const float SerpentWashStrength = 0.4f;
        // Over the burning of its mark and the water it throws up (both of the boss's effects), under the texts.
        const int SerpentLoopOrder = 19990;

        readonly List<SerpentStroke> _serpentStrokes = new List<SerpentStroke>();
        readonly HashSet<int> _serpentSeen = new HashSet<int>();
        readonly Dictionary<int, float> _serpentStruck = new Dictionary<int, float>();
        // Whether a mark lay under water when it was last seen: what the tide is about to take, or give back.
        readonly Dictionary<int, bool> _serpentWet = new Dictionary<int, bool>();

        // For the playtests: tiles of the hall under water, times it came in or went out, and loops of its back seen.
        public int TideTiles { get; private set; }
        public int SerpentTides { get; private set; }
        public int SerpentLoops { get; private set; }

        bool UnderTide(Vec2 at)
        {
            foreach (var floor in _client.BossFloors)
                if (floor.At(at) == BossFloor.Tide) return true;
            return false;
        }

        static Vec2 MiddleOf(HazardState hazard) => hazard.Shape == HazardShape.Line ? hazard.Position + hazard.Direction * (hazard.Size / 2) : hazard.Position;

        // Which side of a mark that runs along the water's edge the land is on: 1 to the right of the way it lies.
        int LandSide(HazardState hazard)
        {
            // The sea is where the deep water is, seen from the middle of the hall.
            float x = 0, y = 0;
            int wet = 0;
            foreach (var floor in _client.BossFloors)
                for (int j = floor.Bottom; j < floor.Bottom + floor.Height; j++)
                    for (int i = floor.Left; i < floor.Left + floor.Width; i++)
                    {
                        if (floor.At(i, j) != BossFloor.Tide) continue;
                        x += i + 0.5f - floor.Left - floor.Width / 2f;
                        y += j + 0.5f - floor.Bottom - floor.Height / 2f;
                        wet++;
                    }
            if (wet == 0) return 1;
            var right = new Vec2(hazard.Direction.Y, -hazard.Direction.X);
            return right.X * x + right.Y * y <= 0 ? 1 : -1;
        }

        // The marks on the floor made into blows to come. Ones called off (it was thrown off balance) are dropped.
        void TrackSerpentStrokes()
        {
            float now = Time.time;
            _serpentSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != SerpentId || !(BeatOf(hazard) is BossBeat beat)) continue;
                int key = hazard.Cause * 256 + hazard.Beat;
                _serpentSeen.Add(key);
                if (view.Progress < 0.97f) _serpentWet[hazard.Id] = UnderTide(MiddleOf(hazard));
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                var blow = SerpentArt.BlowOfBeat(attack, beat.Id);
                bool aims = blow == SerpentPose.Lash || blow == SerpentPose.Spit;
                if (SerpentArt.RunsOn(beat.Id))
                {
                    var going = _serpentStrokes.Find(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat);
                    if (going != null)
                    {
                        // The same blow going on: held until the last of it, turning with it.
                        going.Ends = Mathf.Max(going.Ends, lands);
                        if (aims && going.Lands <= now && Mathf.Abs(lands - now) < 0.3f) going.Way = hazard.Direction;
                        continue;
                    }
                }
                if (_serpentStrokes.Any(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < SerpentOneBeat)) continue;
                _serpentStrokes.Add(new SerpentStroke(hazard.Cause, hazard.Beat, now, lands, blow, aims ? hazard.Direction : Vec2.Zero));
            }
            _serpentStrokes.RemoveAll(s => now > s.Ends + 1.2f || s.Lands > now + 0.1f && !_serpentSeen.Contains(s.Cause * 256 + s.Beat));
            _serpentStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
            if (_serpentWet.Count > 200) _serpentWet.Clear();
        }

        // Its pose for the blows on their way, turned to the one it strikes.
        bool SerpentStrokePose(ref int sector, ref SerpentPose pose, ref int frame)
        {
            if (!SerpentArt.StrokeFrame(_serpentStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // A loop of its back up out of the water at a spot, running through it and down again.
        void SerpentLoop(Vector3 at, float across, int phase)
        {
            float scale = Mathf.Clamp(across / 3.6f, 0.9f, 1.3f);
            var pivot = new Vector2(0.5f, SerpentArt.LoopFloor / (float)SerpentArt.LoopHeight);
            var fx = Plague(Time.time, SerpentArt.LoopFrames * SerpentArt.LoopFrameSeconds, 0.05f, age =>
            {
                int frame = Mathf.Clamp(Mathf.FloorToInt(age / SerpentArt.LoopFrameSeconds), 0, SerpentArt.LoopFrames - 1);
                return Sprites.Get($"serpent/loop/{frame}/{phase}", () => SerpentArt.Loop(frame, phase), pivot);
            }, _ => at + new Vector3(0, -0.6f, 0));
            if (fx == null) return;
            fx.Order = SerpentLoopOrder;
            fx.Renderer.transform.localScale = new Vector3(scale, scale, 1);
            SerpentLoops++;
        }

        // Where one of its beats lands. A beat of many marks is heard and felt once.
        bool SerpentBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            var middle = At3(MiddleOf(hazard));
            bool once = KyleOnce(_serpentStruck, hazard.Cause * 256 + hazard.Beat, 0.12f);
            bool wasWet = _serpentWet.TryGetValue(hazard.Id, out bool wet) && wet;
            _serpentWet.Remove(hazard.Id);
            var form = FieldFormOf(hazard);
            var c = new BossContext
            {
                Ramp = FxRamp.Cold, Form = form, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu,
                Width = form == HazardForm.Cone ? hazard.Width : hazard.Width * Ppu,
            };
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            void Say(Sound sound, Vector3 from, float volume = 1)
            {
                if (once) Hear(sound, from, volume);
            }
            void Burn(bool wave = false, float strength = 1)
            {
                BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false, wave: wave, strength: strength);
                // Water leaves foam lying on the floor, not cracks in it.
                if (_scars.Count == 0) return;
                var left = _scars[_scars.Count - 1].Layer;
                SerpentArt.FoamLeft(left.Field, hazard.Id, left.Buffer, true);
                Upload(left);
            }
            // Water going over the floor burns faint, so the front of it is seen.
            void Wash() => Burn(strength: SerpentWashStrength);
            switch (SerpentArt.BeatName(beat.Id))
            {
                case "sweep":
                case "back":
                    Burn(true);
                    AddBossFx(BossFx.Wave, at, c);
                    Jolt(0.06f, 0.24f);
                    Say(Sound.Splash, at);
                    Say(Sound.Heavy, at, 0.6f);
                    return true;
                case "turn":
                case "flow":
                case "sea":
                case "dry":
                {
                    // The tide itself: in over what was dry, or out of what was not. "dry" is the lake thrown over the land.
                    bool drains = SerpentArt.BeatName(beat.Id) == "turn" && wasWet;
                    c.Inner = 1;
                    c.Big = drains;
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    SerpentTides++;
                    Jolt(0.03f, SerpentArt.BeatName(beat.Id) == "flow" ? 0.14f : 0.26f);
                    Say(drains ? Sound.SerpentDrain : Sound.SerpentTide, middle);
                    return true;
                }
                case "under" when !UnderTide(MiddleOf(hazard)):
                    c.Inner = LandSide(hazard);
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    Jolt(0.03f, 0.22f);
                    Say(Sound.SerpentTide, middle);
                    return true;
                case "front":
                    // A step of the wave: both halves of it go the way the tide does.
                    c.Inner = LandSide(hazard);
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    Jolt(0, 0.12f);
                    Say(Sound.SerpentTide, middle, 0.7f);
                    return true;
                case "banks":
                case "channel":
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    Jolt(0.02f, 0.2f);
                    Say(Sound.SerpentTide, middle, 0.8f);
                    return true;
                case "spill":
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    Jolt(0.03f, 0.2f);
                    Say(Sound.Splash, at);
                    return true;
                case "hose":
                    Wash();
                    AddBossFx(BossFx.Torrent, at, c);
                    Jolt(0, 0.12f);
                    Say(Sound.Splash, at, 0.7f);
                    return true;
                case "rows":
                case "burst":
                    Wash();
                    AddBossFx(BossFx.SerpentBubble, at, c);
                    Jolt(0, 0.1f);
                    Say(Sound.SerpentBubble, at, 0.9f);
                    return true;
                case "eddy":
                    Wash();
                    AddBossFx(BossFx.Maelstrom, at, c);
                    Jolt(0.03f, 0.22f);
                    Say(Sound.Water, at);
                    return true;
                case "coil":
                {
                    Burn(strength: 0.6f);
                    SerpentLoop(at, hazard.Size, Mathf.Clamp(_others.Values.FirstOrDefault(b => b.Kind == BodyKind.Boss && b.Id == SerpentId)?.BossPhase ?? 1, 1, 3));
                    // The column goes up behind the loop, so its back is seen through all of it.
                    AddBossFx(BossFx.Geyser, at + new Vector3(0, 0.5f, 0), c);
                    Jolt(0.05f, 0.3f);
                    Say(Sound.SerpentCoil, at);
                    return true;
                }
                case "maw":
                    Burn(true);
                    if (once) Impact(at, 1.2f);
                    AddBossFx(BossFx.SerpentMaw, at, c);
                    Say(Sound.SerpentCoil, at);
                    Say(Sound.SerpentHeave, at);
                    return true;
                default:
                    // The bed heaved up: all of the water, or the line of its edge.
                    Wash();
                    AddBossFx(BossFx.SerpentHeave, at, c);
                    Jolt(0.04f, 0.26f);
                    Say(Sound.SerpentHeave, middle);
                    return true;
            }
        }
    }
}
