using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The crystal queen on the beats of her attacks (Docs/Bosses.md 수정 거미 여왕): crystals driven up out of the
    // floor, light that leaves one, turns at the next and comes back, the same light split into its colours, the four
    // crystals' notes. The rules are World.CrystalQueen.cs; a crystal glows as the light that will leave it gathers,
    // so where the light turns is read off the crystals. ----
    sealed partial class WorldView
    {
        const string CrystalQueenId = "crystal_queen";
        // Marks of one attack this near each other land as one blow of hers.
        const float QueenOneBeat = 0.25f;

        readonly List<QueenStroke> _queenStrokes = new List<QueenStroke>();
        readonly HashSet<int> _queenSeen = new HashSet<int>();
        readonly Dictionary<int, float> _queenStruck = new Dictionary<int, float>();
        // How many times each beat's light has turned so far, by its attack and beat.
        readonly Dictionary<int, int> _queenTurns = new Dictionary<int, int>();
        // Which crystal sings next, and when the last one did.
        int _queenNote;
        float _queenNoteAt = -9;

        // For the playtests: blows she made on a beat, light turned at a crystal, crystals' notes, and crystals lit now.
        public int QueenSwings { get; private set; }
        public int QueenBends { get; private set; }
        public int QueenNotesRung { get; private set; }
        public int QueenCrystalsLit { get; private set; }

        // The marks on the floor made into blows of hers to come. Ones called off (a crystal broken) are dropped.
        void TrackQueenStrokes()
        {
            float now = Time.time;
            QueenCrystalsLit = 0;
            KeepQueenWorks();
            _queenSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (BlowOf(hazard).Boss != CrystalQueenId || !(BeatOf(hazard) is BossBeat beat) || !(CrystalQueenArt.BlowOfBeat(beat.Id) is CrystalQueenPose blow)) continue;
                _queenSeen.Add(hazard.Cause * 256 + hazard.Beat);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                bool ran = CrystalQueenArt.RunsOn(beat.Id);
                if (_queenStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < QueenOneBeat))) continue;
                // She turns only to bite; the rest goes out from the crystals or all round her.
                _queenStrokes.Add(new QueenStroke(hazard.Cause, hazard.Beat, now, lands, blow, blow == CrystalQueenPose.Bite ? hazard.Direction : Vec2.Zero));
            }
            _queenStrokes.RemoveAll(s => now > s.Lands + 1.4f || s.Lands > now + 0.1f && !_queenSeen.Contains(s.Cause * 256 + s.Beat));
            _queenStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        bool QueenStrokePose(ref int sector, ref CrystalQueenPose pose, ref int frame)
        {
            if (!CrystalQueenArt.StrokePose(_queenStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // Light let go from a crystal, told by the beat's name.
        static bool QueenLightBeat(string beat) => beat is "ray" or "back" or "split" or "glance" or "prism" or "part" or "wall" or "flash" or "star" or "bloom" or "flare";

        // What is seen on her warnings before they land; true when nothing else is to fall on them.
        bool QueenWarns(HazardState hazard, float progress)
        {
            if (!(BeatOf(hazard) is BossBeat beat)) return false;
            if (QueenLightBeat(beat.Id))
                _bossDraws.Add((BossFx.QueenGuide, new BossContext
                {
                    Ramp = FxRamp.Cold, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu,
                    Width = hazard.Shape == HazardShape.Cone ? hazard.Width : 0, Progress = progress, Seed = hazard.Id & 0xFFFF,
                }, At3(hazard.Position)));
            return true;
        }

        // How bright a crystal stands for what is about to leave it: rising as the mark fills.
        float QueenLit(PropState prop)
        {
            if (_bossInView?.Id != CrystalQueenId) return 0;
            float best = 0;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (Vec2.Distance(hazard.Position, prop.Position) > 0.3f || !(BeatOf(hazard) is BossBeat beat) || beat.Id == "plant") continue;
                best = Mathf.Max(best, 0.2f + 0.8f * view.Progress);
            }
            if (best > 0) QueenCrystalsLit++;
            return best;
        }

        // Her own effect always has room: with a dozen marks landing at once, the oldest of the ash still hanging goes.
        void QueenFx(BossFx fx, Vector3 at, BossContext context)
        {
            if (_bossFx.Count >= FxMostAlive)
            {
                int oldest = _bossFx.FindIndex(e => e.Fx is BossFx.SurgeAsh or BossFx.SurgeBurst or BossFx.SurgeThread);
                _bossFx.RemoveAt(Mathf.Max(0, oldest));
            }
            AddBossFx(fx, at, context);
        }

        // Twelve marks land at once in her prison, and a frame lays only so many pieces, the newest effect's first: the
        // flowers, the walls behind them and the burst inside are kept newest, so what the frame has no room for is ash.
        void KeepQueenWorks()
        {
            int found = 0;
            for (int i = _bossFx.Count - 1; i >= 0; i--)
            {
                var work = _bossFx[i];
                if (!(work.Fx is BossFx.QueenPetals or BossFx.QueenGeode) && !(work.Fx == BossFx.QueenRay && work.Context.Count > 0)) continue;
                int top = _bossFx.Count - 1 - found++;
                if (i == top) continue;
                _bossFx.RemoveAt(i);
                _bossFx.Insert(top, work);
            }
        }

        // Where one of her beats lands. A beat of many marks is heard and felt once.
        bool QueenBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            bool once = KyleOnce(_queenStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            if (once && CrystalQueenArt.BlowOfBeat(beat.Id) != null) QueenSwings++;
            bool cone = hazard.Shape == HazardShape.Cone;
            var c = new BossContext { Ramp = FxRamp.Crystal, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = cone ? hazard.Width : hazard.Width * Ppu };
            void Jolt(float stop, float shake)
            {
                if (!once || !Settings.ScreenShake) return;
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                _shake = Mathf.Max(_shake, shake);
            }
            void Sing(Sound sound, float volume)
            {
                if (once) Hear(sound, at, volume);
            }
            // How many turns it had made before this stroke: four split at one crystal are one.
            int Turns(bool count)
            {
                int key = hazard.Cause * 256 + hazard.Beat;
                int turns = _queenTurns.TryGetValue(key, out int made) ? made : 0;
                if (!count) return Mathf.Max(0, turns - 1);
                if (_queenTurns.Count > 32) _queenTurns.Clear();
                _queenTurns[key] = turns + 1;
                return turns;
            }
            switch (beat.Id)
            {
                case "fang":
                case "snap":
                case "chew":
                case "gulp":
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, light: false);
                    QueenFx(BossFx.QueenJaws, at, c);
                    Jolt(0.06f, 0.18f);
                    Sing(Sound.Bite, 0.9f);
                    Sing(Sound.QueenHedge, 0.5f);
                    return true;
                case "plant":
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, light: false, wave: false);
                    QueenFx(BossFx.QueenPlant, at, c);
                    Jolt(0, 0.14f);
                    Sing(Sound.QueenPlant, 0.8f);
                    return true;
                case "ray":
                case "wall":
                case "star":
                case "split":
                case "glance":
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, chunks: false, light: false, wave: false);
                    int turned = Turns(once || beat.Id != "split");
                    c.Ramp = BossEffects.QueenBentTo(turned);
                    QueenFx(BossFx.QueenRay, at, c);
                    // A star split four ways at one crystal turns there once, and what follows her pounce has not turned yet.
                    if (beat.Id == "split" ? once : beat.Id != "glance" || turned > 0)
                    {
                        QueenFx(BossFx.QueenBend, at, c);
                        QueenBends++;
                    }
                    Jolt(beat.Id == "split" ? 0.04f : 0, 0.13f);
                    Sing(Sound.QueenRay, beat.Id == "wall" ? 0.6f : 0.85f);
                    return true;
                case "back":
                case "flash":
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, chunks: false, light: false, wave: false);
                    c.Big = true;
                    c.Count = beat.Id == "flash" ? 1 : 0;
                    // Every stroke in the colour it ran in.
                    c.Ramp = BossEffects.QueenBentTo(Turns(true));
                    QueenFx(BossFx.QueenRay, at, c);
                    Jolt(0.08f, 0.32f);
                    Sing(Sound.QueenRayBack, 1);
                    if (once) ScreenFlash(new Color(0.9f, 0.95f, 1, 0.18f), 0.06f);
                    return true;
                case "prism":
                case "part":
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, chunks: false, light: false, wave: false);
                    // Where the two lights meet they burst.
                    bool met = beat.Id == "part" && Turns(once) == 0;
                    QueenFx(BossFx.QueenPrism, at, c);
                    if (met && once) QueenFx(BossFx.QueenBend, at, c);
                    Jolt(met ? 0.07f : 0.04f, met ? 0.28f : 0.16f);
                    Sing(met ? Sound.QueenRayBack : Sound.QueenPrism, met ? 0.9f : 0.8f);
                    return true;
                case "tone":
                case "chord":
                    // One after another each has its own note and colour, and all of them together at the end.
                    if (Time.time - _queenNoteAt > 2.5f) _queenNote = 0;
                    _queenNoteAt = Time.time;
                    c.Count = _queenNote++ & 3;
                    c.Big = beat.Id == "chord";
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, chunks: c.Big, light: false, wave: false);
                    QueenFx(BossFx.QueenTone, at, c);
                    QueenNotesRung++;
                    Jolt(c.Big ? 0.08f : 0, c.Big ? 0.34f : 0.12f);
                    if (c.Big) Sing(Sound.QueenChord, 1);
                    else Sing(Sound.QueenTone1 + c.Count, 0.9f);
                    return true;
                case "cut":
                case "cutback":
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false, wave: false);
                    QueenFx(BossFx.QueenHedge, at, c);
                    Jolt(0.04f, 0.2f);
                    Sing(Sound.QueenHedge, 0.9f);
                    return true;
                case "bloom":
                case "flare":
                    BlastLanded(hazard, FxRamp.Violet, sparks: false, chunks: false, light: false, wave: false);
                    QueenFx(BossFx.QueenPetals, at, c);
                    Jolt(0.05f, 0.24f);
                    Sing(Sound.QueenGeode, 0.7f);
                    return true;
                case "heart":
                case "inside":
                case "inside_again":
                case "even":
                case "odd":
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, light: false, wave: false);
                    QueenFx(BossFx.QueenGeode, at, c);
                    Jolt(0.08f, 0.34f);
                    Sing(Sound.QueenGeode, 1);
                    return true;
            }
            return false;
        }
    }
}
