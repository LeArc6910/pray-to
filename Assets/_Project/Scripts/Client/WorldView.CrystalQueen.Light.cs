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
        // The lines of her light, by their marks: where each runs from and to, and how many crystals had turned it before
        // (none: she lets it go herself), so that a line's colour tells how far on it is.
        readonly Dictionary<int, QueenPath> _queenPaths = new Dictionary<int, QueenPath>();
        readonly HashSet<int> _queenCrowned = new HashSet<int>();

        sealed class QueenPath
        {
            public int Cause, Beat, Turn;
            public Vec2 From, Way, End;
            public float Lands;
        }
        // When the next of her light goes: only what goes then stands out, and the rest shows where it will be.
        float _queenNext;
        const float QueenTogether = 0.08f;
        // The note, and with it the colour, a crystal was given when its mark was first seen.
        readonly Dictionary<int, (int Cause, Vec2 At, int Note, float Seen)> _queenNotes = new Dictionary<int, (int, Vec2, int, float)>();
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
            TrackQueenLeaps();
            foreach (int old in _queenPaths.Where(p => p.Value.Lands < now - 5).Select(p => p.Key).ToList()) _queenPaths.Remove(old);
            foreach (int old in _queenNotes.Where(n => n.Value.Seen < now - 12).Select(n => n.Key).ToList()) _queenNotes.Remove(old);
            _queenCrowned.Clear();
            _queenSeen.Clear();
            _queenNext = float.MaxValue;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (BlowOf(hazard).Boss != CrystalQueenId || !(BeatOf(hazard) is BossBeat beat)) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (beat.Id != "plant" && !CrystalQueenArt.LeapsOn(beat.Id)) _queenNext = Mathf.Min(_queenNext, lands);
                if (!(CrystalQueenArt.BlowOfBeat(beat.Id) is CrystalQueenPose blow)) continue;
                _queenSeen.Add(hazard.Cause * 256 + hazard.Beat);
                bool ran = CrystalQueenArt.RunsOn(beat.Id);
                if (_queenStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < QueenOneBeat))) continue;
                // She turns only to bite; the rest goes out from the crystals or all round her.
                _queenStrokes.Add(new QueenStroke(hazard.Cause, hazard.Beat, now, lands, blow, blow == CrystalQueenPose.Bite ? hazard.Direction : Vec2.Zero));
            }
            _queenStrokes.RemoveAll(s => now > s.Lands + 1.4f || s.Lands > now + 0.1f && !_queenSeen.Contains(s.Cause * 256 + s.Beat));
            _queenStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        bool QueenStrokePose(QueenMotion m, ref int sector, ref CrystalQueenPose pose, ref int frame)
        {
            if (!CrystalQueenArt.StrokePose(_queenStrokes, Time.time, _queenFree ??= QueenFree, out var struck, out int at, out var stroke, out float pace)) return false;
            (pose, frame, m.Pace, m.Left) = (struck, at, pace, stroke.Lands - Time.time);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // The line a mark of hers is: from her seat it has not turned yet, from a crystal another line reached before it is
        // one turn on from that one, and the same line drawn again keeps the colour it had.
        QueenPath PathOf(HazardState hazard, float lands)
        {
            if (_queenPaths.TryGetValue(hazard.Id, out var path)) return path;
            path = new QueenPath { Cause = hazard.Cause, Beat = hazard.Beat, From = hazard.Position, Way = hazard.Direction, End = hazard.Position + hazard.Direction * hazard.Size, Lands = lands, Turn = 1 };
            QueenPath before = null, same = null;
            foreach (var other in _queenPaths.Values)
            {
                if (other.Cause != path.Cause || other.Lands > lands + 0.02f) continue;
                if (Vec2.Distance(other.From, path.From) < 0.3f && Vec2.Distance(other.Way, path.Way) < 0.05f) same = other;
                if (Vec2.Distance(other.End, path.From) < 0.7f && (before == null || other.Lands >= before.Lands)) before = other;
            }
            if (same != null) path.Turn = same.Turn;
            else if (QueenSitsAt(path.From, lands)) path.Turn = 0;
            else if (before != null) path.Turn = before.Turn + 1;
            _queenPaths[hazard.Id] = path;
            return path;
        }

        // How light of hers runs, by its attack (BossEffects.QueenGuide, QueenRay).
        static int QueenStyleOf(string attack, string plain) => plain == "sign" ? BossEffects.QueenSign : plain == "glint" ? BossEffects.QueenLight : attack switch
        {
            "web_quake" or "prison" => BossEffects.QueenSilk,
            "shard_ring" => BossEffects.QueenCut,
            "crystal_cross" => BossEffects.QueenMeet,
            "venom_share" => BossEffects.QueenVenom,
            "resonance" => BossEffects.QueenNote,
            _ => BossEffects.QueenLight,
        };

        // The note of a crystal: by the order they are to sound in, and the same again when all of them do.
        int QueenNoteOf(HazardState hazard, string plain)
        {
            if (_queenNotes.TryGetValue(hazard.Id, out var had)) return had.Note;
            int note = 0;
            bool found = false;
            foreach (var other in _queenNotes.Values)
            {
                if (other.Cause != hazard.Cause) continue;
                if (plain == "chord" && !found && Vec2.Distance(other.At, hazard.Position) < 0.7f) (note, found) = (other.Note, true);
                else if (!found) note++;
            }
            note &= 3;
            _queenNotes[hazard.Id] = (hazard.Cause, hazard.Position, note, Time.time);
            return note;
        }

        // The other crystal light leaves at the same beat, for the first of them only.
        HazardState? QueenPartner(HazardState hazard)
        {
            HazardState? found = null;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Id == hazard.Id || other.Cause != hazard.Cause || other.Beat != hazard.Beat || BlowOf(other).Boss != CrystalQueenId) continue;
                if (other.Id < hazard.Id) return null;
                if (Vec2.Distance(other.Position, hazard.Position) > 1 && (found == null || other.Id < found.Value.Id)) found = other;
            }
            return found;
        }

        // What is seen on her warnings before they land; true when nothing else is to fall on them.
        bool QueenWarns(HazardState hazard, float progress)
        {
            if (!(BeatOf(hazard) is BossBeat beat)) return false;
            string plain = CrystalQueenArt.Plain(beat.Id), attack = BlowOf(hazard).Attack;
            bool ray = CrystalQueenArt.RayOf(beat.Id), fan = CrystalQueenArt.FanOf(beat.Id);
            float lands = Time.time + (1 - progress) * hazard.Duration / World.TicksPerSecond, dir = hazard.Direction.Angle * Mathf.Rad2Deg;
            bool next = lands <= _queenNext + QueenTogether;
            int seed = hazard.Id & 0xFFFF;
            var at = At3(hazard.Position);
            if (ray || fan)
            {
                var path = ray ? PathOf(hazard, lands) : null;
                int turn = path?.Turn ?? 0, style = QueenStyleOf(attack, plain), third = 0;
                if (style == BossEffects.QueenCut) third = _queenPaths.Count(p => p.Key < hazard.Id && p.Value.Cause == path.Cause && p.Value.Beat == path.Beat) % 3;
                // What she lets go herself gathers in her crown first.
                if (ray && next && turn == 0 && _queenCrowned.Add(hazard.Cause * 256 + hazard.Beat))
                    _bossDraws.Add((BossFx.QueenGuide, new BossContext { Ramp = FxRamp.Cold, Size = 0, Width = 0, Progress = progress, Seed = seed, Big = true }, _queenCrown));
                _bossDraws.Add((BossFx.QueenGuide, new BossContext
                {
                    Ramp = BossEffects.QueenBentTo(turn), Dir = dir, Size = hazard.Size * Ppu, Count = style, Inner = third / 3f, Big = next,
                    Width = hazard.Shape == HazardShape.Cone ? hazard.Width : 0, Progress = progress, Seed = seed,
                }, at));
                // A wedge too wide for the floor's picture to have an edge of its own.
                if (fan && _marks.TryGetValue(hazard.Id, out var mark) && mark.Warn != null && mark.Warn.Field.Scale >= 4)
                    _bossDraws.Add((BossFx.QueenEdge, new BossContext { Dir = dir, Width = hazard.Width, Size = hazard.Size * Ppu, Progress = progress, Big = next, Seed = seed }, at));
                if (next && (plain == "prism" || plain == "part") && QueenPartner(hazard) is HazardState other)
                {
                    var over = other.Position - hazard.Position;
                    _bossDraws.Add((BossFx.QueenBead, new BossContext { Dir = over.Angle * Mathf.Rad2Deg, Size = over.Length * Ppu, Progress = progress, Seed = seed }, at));
                }
            }
            else if (plain is "tone" or "chord")
                _bossDraws.Add((BossFx.QueenCharge, new BossContext { Ramp = BossEffects.QueenBentTo(QueenNoteOf(hazard, plain)), Progress = progress, Big = next, Seed = seed }, at));
            else if (plain is "within" or "beyond")
            {
                // Glass caught in the round edge where the six crystals stand.
                foreach (var path in _queenPaths.Values)
                {
                    if (path.Cause != hazard.Cause || Vec2.Distance(path.From, hazard.Position) < 1) continue;
                    dir = (path.From - hazard.Position).Angle * Mathf.Rad2Deg;
                    break;
                }
                _bossDraws.Add((BossFx.QueenEdge, new BossContext
                {
                    Dir = dir, Size = hazard.Size * Ppu, Inner = plain == "beyond" ? hazard.Width * Ppu : 0, Progress = progress, Big = next, Seed = seed,
                }, at));
            }
            // What is left of the light before goes before the jaws shut, so that they are seen.
            else if (plain == "fang" && progress > 0.85f) QueenPutsOut();
            return true;
        }

        // Light and petals already burning out are put out at once: what comes now is to be seen by itself.
        void QueenPutsOut() => _bossFx.RemoveAll(e => e.Age > 0.24f && (e.Fx == BossFx.QueenRay || e.Fx == BossFx.QueenPetals));

        // How bright a crystal stands for what is about to leave it: the next of them rising as the mark fills.
        float QueenLit(PropState prop)
        {
            if (_bossInView?.Id != CrystalQueenId) return 0;
            float best = 0;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (Vec2.Distance(hazard.Position, prop.Position) > 0.3f || !(BeatOf(hazard) is BossBeat beat) || beat.Id == "plant" || CrystalQueenArt.LeapsOn(beat.Id)) continue;
                bool next = Time.time + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond <= _queenNext + QueenTogether;
                best = Mathf.Max(best, next ? 0.2f + 0.8f * view.Progress : 0.25f);
            }
            if (best > 0) QueenCrystalsLit++;
            return best;
        }

        // Which side of a line round a facet is out (1: to the left of the way it runs): its splinters fly there.
        int QueenOuter(QueenPath path)
        {
            var sum = Vec2.Zero;
            int n = 0;
            foreach (var other in _queenPaths.Values)
                if (other.Cause == path.Cause && other.Beat == path.Beat) (sum, n) = (sum + (other.From + other.End) * 0.5f, n + 1);
            var outward = (path.From + path.End) * 0.5f - sum * (1f / Mathf.Max(1, n));
            return path.Way.X * outward.Y - path.Way.Y * outward.X < 0 ? -1 : 1;
        }

        // Where lines that run together meet, one star each, from the one nearest where they came from.
        void QueenMeets(int id, QueenPath path)
        {
            var met = new List<(float Far, Vec2 At, float Turn)>();
            foreach (var (key, other) in _queenPaths)
            {
                if (key >= id || other.Cause != path.Cause || other.Beat != path.Beat || Mathf.Abs(other.Lands - path.Lands) > QueenTogether) continue;
                Vec2 a = path.End - path.From, b = other.End - other.From, off = other.From - path.From;
                float cross = a.X * b.Y - a.Y * b.X;
                if (Mathf.Abs(cross) < 0.01f) continue;
                float u = (off.X * b.Y - off.Y * b.X) / cross, v = (off.X * a.Y - off.Y * a.X) / cross;
                if (u is < 0.03f or > 0.97f || v is < 0.03f or > 0.97f) continue;
                met.Add((u, path.From + a * u, (other.Way.Angle - path.Way.Angle) * Mathf.Rad2Deg));
            }
            met.Sort((x, y) => x.Far.CompareTo(y.Far));
            for (int k = 0; k < met.Count && k < 4; k++)
            {
                var (_, at, turn) = met[k];
                var c = new BossContext { Ramp = BossEffects.QueenBentTo(path.Turn), Dir = path.Way.Angle * Mathf.Rad2Deg, Width = turn };
                Later(0.05f * k, () => QueenFx(BossFx.QueenCross, At3(at), c));
            }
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
                if (!(work.Fx is BossFx.QueenPetals or BossFx.QueenGeode) && !(work.Fx == BossFx.QueenRay && work.Context.Plain)) continue;
                int top = _bossFx.Count - 1 - found++;
                if (i == top) continue;
                _bossFx.RemoveAt(i);
                _bossFx.Insert(top, work);
            }
        }

        // One blow after another of her finishers fills most of the screen. What such a one burns white is held down, so that
        // the walls and the colours of the stars are still read through it, and no blow leaves its glitter lying for longer
        // than it takes the next to come.
        void QueenSoftens(HazardState hazard)
        {
            bool wide = hazard.Size > QueenFarSeen && hazard.Shape != HazardShape.Line;
            if (_scars.Count > 0) _scars[_scars.Count - 1].Life = wide ? 1 : 1.8f;
            if (!wide || _blasts.Count == 0) return;
            var blast = _blasts[_blasts.Count - 1];
            (blast.Strength, blast.Frame) = (0.24f, -1);
            UpdateBlast(blast, 0);
        }

        // Of what goes on past her hall, how far its burst is drawn (tiles).
        const float QueenFarSeen = 13;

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
            // The floor only glitters where a line went; the light itself is the thin ray over it.
            void Struck(FxRamp ramp, float strength, bool chunks = false)
            {
                BlastLanded(hazard, ramp, sparks: false, chunks: chunks, light: false, wave: false, strength: strength);
                if (SceneOf(hazard) != null) QueenSoftens(hazard);
            }
            string plain = CrystalQueenArt.Plain(beat.Id);
            if (CrystalQueenArt.RayOf(beat.Id))
            {
                var path = PathOf(hazard, Time.time);
                bool all = plain is "back" or "flash" or "blaze";
                // Many at once: plain feet, so that a frame has room for them all.
                int many = _queenPaths.Values.Count(p => p.Cause == path.Cause && p.Beat == path.Beat && Mathf.Abs(p.Lands - path.Lands) < 0.1f);
                c.Ramp = BossEffects.QueenBentTo(path.Turn);
                c.Big = all || beat.Id.EndsWith("_again") || plain is "split" or "glint";
                c.Plain = many > 6;
                c.Count = QueenStyleOf(BlowOf(hazard).Attack, plain);
                if (c.Count == BossEffects.QueenCut) c.Inner = QueenOuter(path);
                if (c.Count == BossEffects.QueenMeet) QueenMeets(hazard.Id, path);
                Struck(c.Ramp, 0.3f);
                QueenFx(BossFx.QueenRay, at, c);
                // Several split at one crystal turn there once.
                if (path.Turn > 0 && KyleOnce(_queenStruck, 100000 + Mathf.RoundToInt(hazard.Position.X * 2) * 512 + Mathf.RoundToInt(hazard.Position.Y * 2), 0.1f))
                {
                    QueenFx(BossFx.QueenBend, at, c);
                    QueenBends++;
                }
                Jolt(all ? 0.08f : c.Big ? 0.05f : 0, all ? 0.32f : c.Big ? 0.2f : 0.13f);
                Sing(all ? Sound.QueenRayBack : Sound.QueenRay, all ? 1 : path.Turn > 0 ? 0.5f : 0.85f);
                // Every turn a note higher.
                if (!all && path.Turn > 0) Sing(Sound.QueenTurn1 + (path.Turn - 1 & 3), 0.8f);
                if (all && once) ScreenFlash(new Color(0.9f, 0.95f, 1, 0.18f), 0.06f);
                return true;
            }
            switch (plain)
            {
                case "land":
                case "drop":
                    Struck(FxRamp.Cold, 0.55f, chunks: true);
                    QueenFx(BossFx.QueenPerch, at, c);
                    Jolt(0.05f, 0.26f);
                    Sing(Sound.QueenPerch, 1);
                    return true;
                case "fang":
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, light: false);
                    QueenFx(BossFx.QueenJaws, at, c);
                    Jolt(0.06f, 0.18f);
                    Sing(Sound.Bite, 0.9f);
                    Sing(Sound.QueenHedge, 0.5f);
                    return true;
                case "plant":
                    Struck(FxRamp.Cold, 0.8f, chunks: true);
                    QueenFx(BossFx.QueenPlant, at, c);
                    Jolt(0, 0.14f);
                    Sing(Sound.QueenPlant, 0.8f);
                    return true;
                case "prism":
                case "part":
                    Struck(FxRamp.Cold, 0.45f);
                    // Where the two lights meet they part again.
                    bool parts = plain == "part";
                    QueenFx(BossFx.QueenPrism, at, c);
                    if (parts && once) QueenFx(BossFx.QueenBend, at, c);
                    Jolt(parts ? 0.07f : 0.04f, parts ? 0.28f : 0.16f);
                    Sing(parts ? Sound.QueenRayBack : Sound.QueenPrism, parts ? 0.9f : 0.8f);
                    return true;
                case "tone":
                case "chord":
                    // One after another each has its own note and colour, and all of them together at the end.
                    c.Count = QueenNoteOf(hazard, plain);
                    c.Big = plain == "chord";
                    Struck(BossEffects.QueenBentTo(c.Count), 0.6f, chunks: c.Big);
                    QueenFx(BossFx.QueenTone, at, c);
                    QueenNotesRung++;
                    Jolt(c.Big ? 0.08f : 0, c.Big ? 0.34f : 0.12f);
                    if (c.Big) Sing(Sound.QueenChord, 1);
                    else Sing(Sound.QueenTone1 + c.Count, 0.9f);
                    return true;
                case "bloom":
                case "flare":
                    Struck(FxRamp.Cold, 0.5f);
                    QueenFx(BossFx.QueenPetals, at, c);
                    Jolt(0.05f, 0.24f);
                    Sing(Sound.QueenGeode, 0.7f);
                    return true;
                case "inside":
                case "meet":
                case "even":
                case "odd":
                    Struck(plain == "odd" ? FxRamp.Crystal : FxRamp.Cold, 0.7f, chunks: true);
                    QueenFx(BossFx.QueenGeode, at, c);
                    Jolt(0.08f, 0.34f);
                    Sing(Sound.QueenGeode, 1);
                    return true;
                case "within":
                case "beyond":
                    // Without, it goes on past what is seen: as wide as a screen of it is drawn.
                    Struck(FxRamp.Cold, 0.7f, chunks: true);
                    c.Size = Mathf.Min(hazard.Size, QueenFarSeen) * Ppu;
                    c.Inner = plain == "beyond" ? hazard.Width * Ppu : 0;
                    QueenFx(BossFx.QueenGeode, at, c);
                    Jolt(0.08f, 0.34f);
                    Sing(Sound.QueenGeode, 1);
                    return true;
                case "ripe":
                case "full":
                case "lone":
                    // What has turned green bursts, a note higher from one to the next.
                    if (Time.time - _queenNoteAt > 2.5f) _queenNote = 0;
                    if (once) _queenNote++;
                    _queenNoteAt = Time.time;
                    bool most = plain != "ripe";
                    if (once) QueenPutsOut();
                    c.Ramp = FxRamp.Heal;
                    c.Size = Mathf.Min(hazard.Size, QueenFarSeen) * Ppu;
                    Struck(FxRamp.Heal, 0.5f);
                    QueenFx(BossFx.QueenPetals, at, c);
                    if (once) QueenNotesRung++;
                    Jolt(most ? 0.08f : 0.04f, most ? 0.34f : 0.2f);
                    if (most) Sing(Sound.QueenChord, 1);
                    else Sing(Sound.QueenTone1 + (_queenNote - 1 & 3), 0.9f);
                    Sing(Sound.QueenGeode, most ? 0.8f : 0.5f);
                    return true;
            }
            return false;
        }

        // ---- Her seats: she never walks. She gathers, springs, and comes down on a seat of crystal, and everything she
        // lets go herself leaves from there. ----

        // How high her feet are on a seat, and how much higher the top of a leap is.
        const float QueenSeatHigh = 0.6f, QueenLeapHigh = 2.1f;
        const float QueenShardSeconds = World.QueenShardSeconds;

        sealed class QueenLeap
        {
            public int Id;
            public Vec2 At;
            public float Lands;
        }

        readonly List<QueenLeap> _queenLeaps = new List<QueenLeap>();
        readonly List<(Vector3 At, float Since, int Seed)> _queenShards = new List<(Vector3, float, int)>();
        SpriteRenderer _queenSeatBack, _queenSeatFront;
        // The seat under her: where, how far grown (0 to 1), and how high her feet are now.
        Vector3 _queenSeatAt, _queenCrown;
        float _queenGrown, _queenHigh;
        // How far from where she is her picture stands, and how high over that, while she lives.
        Vector3 _queenStands;
        float _queenOver;
        bool _queenAloft;

        // For the playtests: leaps landed, and whether she sits on crystal now.
        public int QueenLeaps { get; private set; }
        public bool QueenSeated => _queenGrown > 0.9f;
        public int QueenShardsLying => _queenShards.Count;

        void TrackQueenLeaps()
        {
            float now = Time.time;
            _queenSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (BlowOf(hazard).Boss != CrystalQueenId || !(BeatOf(hazard) is BossBeat beat) || !CrystalQueenArt.LeapsOn(beat.Id)) continue;
                _queenSeen.Add(hazard.Id);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                var leap = _queenLeaps.Find(l => l.Id == hazard.Id);
                if (leap == null) _queenLeaps.Add(new QueenLeap { Id = hazard.Id, At = hazard.Position, Lands = lands });
                else if (lands > now) leap.Lands = lands;
            }
            _queenLeaps.RemoveAll(l => now > l.Lands + 12 || l.Lands > now + 0.1f && !_queenSeen.Contains(l.Id));
            _queenLeaps.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // Whether that spot is the seat she will be on then.
        bool QueenSitsAt(Vec2 at, float then)
        {
            var leap = _queenLeaps.FindLast(l => l.Lands <= then + 0.05f);
            var seat = leap != null ? leap.At : new Vec2(_queenSeatAt.x, _queenSeatAt.y);
            return Vec2.Distance(at, seat) < 0.7f;
        }

        // The leap she is about: the one to come once she gathers for it, or the one just landed.
        QueenLeap QueenLeapNow(out float left)
        {
            float now = Time.time;
            QueenLeap found = null;
            foreach (var leap in _queenLeaps)
            {
                left = leap.Lands - now;
                if (left > -CrystalQueenArt.SettleSeconds && left < CrystalQueenArt.LeapSeconds + CrystalQueenArt.GatherSeconds && (found == null || found.Lands < now)) found = leap;
            }
            left = found == null ? 0 : found.Lands - now;
            return found;
        }

        bool QueenLeapPose(Body body, QueenMotion m, ref int sector, ref CrystalQueenPose pose, ref int frame)
        {
            var leap = QueenLeapNow(out float left);
            if (leap == null) return false;
            // What she does next on the seat cuts short how long she settles on it.
            if (left < 0)
                foreach (var stroke in _queenStrokes)
                    if (stroke.Lands > leap.Lands && Time.time >= leap.Lands + CrystalQueenArt.PerchFor(stroke.Lands - leap.Lands) && stroke.Shown <= Time.time) return false;
            if (!CrystalQueenArt.LeapPose(left, out var found, out int at)) return false;
            (pose, frame) = (found, at);
            if (found == CrystalQueenPose.Crouch) (m.Pace, m.Left) = (CrystalQueenArt.GatherSeconds / CrystalQueenArt.FramesOf(found), left - CrystalQueenArt.LeapSeconds);
            var way = leap.At - new Vec2(body.Position.x, body.Position.y);
            // Once she is off she goes the way she sprang.
            if (left > CrystalQueenArt.LeapSeconds * 0.5f && way.Length > 0.4f) m.Leaps = SectorOf(way);
            if (left > 0 && m.Leaps >= 0) sector = m.Leaps;
            else if (left <= 0) sector = Mathf.Max(0, m.Shown);
            return true;
        }

        // From when on she can wind up for a blow that lands then: once she is down on the last crystal she leaps to before it.
        System.Func<float, float> _queenFree;

        float QueenFree(float lands)
        {
            float free = 0;
            foreach (var leap in _queenLeaps)
                if (leap.Lands < lands) free = Mathf.Max(free, leap.Lands + CrystalQueenArt.PerchFor(lands - leap.Lands));
            return free;
        }

        Vector3 _queenHopFrom;

        // Her body off the floor, on her seat or in the air, once it has been placed; and the seat itself.
        void HangQueen(Body body, bool still)
        {
            var leap = QueenLeapNow(out float left);
            bool aloft = leap != null && left > 0 && left < CrystalQueenArt.LeapSeconds;
            float dt = Time.deltaTime;
            if (!aloft) _queenHopFrom = body.Position + new Vector3(0, -body.Feet, 0);
            // Where she will come down is told by a thread thrown there before she goes.
            if (leap != null && left > 0)
            {
                var over = At3(leap.At) - _queenHopFrom;
                if (over.magnitude > 0.4f)
                    _bossDraws.Add((BossFx.QueenHop, new BossContext
                    {
                        Dir = Mathf.Atan2(over.y, over.x) * Mathf.Rad2Deg, Size = over.magnitude * Ppu, Seed = leap.Id & 0xFFFF,
                        Progress = 1 - left / (CrystalQueenArt.LeapSeconds + CrystalQueenArt.GatherSeconds),
                    }, _queenHopFrom));
            }
            // In the air and as she lands her own outline stays over everything the floor throws up.
            if (aloft || leap != null && left <= 0) (body.RimTint, body.RimUntil) = (CrystalBlue, Time.time + 0.1f);
            if (aloft && !_queenAloft)
            {
                Hear(Sound.QueenLeap, body.Position, 0.8f);
                Bits(body.Position, Vector3.up, CrystalBlue, 5);
            }
            if (!aloft && _queenAloft) QueenLeaps++;
            _queenAloft = aloft;
            bool sits = still && !aloft;
            if (sits && (_queenGrown <= 0 || Vector3.Distance(_queenSeatAt, body.Position) > 0.9f)) (_queenSeatAt, _queenGrown) = (body.Position, 0);
            _queenGrown = Mathf.Clamp01(_queenGrown + (sits ? dt / 0.14f : -dt / 0.2f));
            _queenHigh = Mathf.MoveTowards(_queenHigh, still ? QueenSeatHigh : 0, dt * 6);
            // Thrown up and falling again, as anything thrown is.
            float through = 1 - left / CrystalQueenArt.LeapSeconds;
            float high = _queenHigh + (aloft ? 4 * through * (1 - through) * QueenLeapHigh : 0);
            // Where she is drawn, for her fall to begin there.
            if (still) (_queenStands, _queenOver) = (body.Shape.transform.localPosition, high);
            body.Shape.transform.localPosition += new Vector3(0, high, 0);
            body.Glow.transform.localPosition = body.Shape.transform.localPosition;
            body.Top += high;
            _queenCrown = body.Position + new Vector3(0, 1.9f + high, 0);
            if (aloft) (body.Shape.sortingOrder, body.Glow.sortingOrder) = (20600, 20601);

            if (_queenSeatBack == null)
            {
                _queenSeatBack = Renderer(_root.transform, "Queen's seat", null, Color.white);
                _queenSeatFront = Renderer(_root.transform, "Queen's seat, front", null, Color.white);
            }
            float lit = 0;
            foreach (var path in _queenPaths.Values)
                if (path.Turn == 0 && path.Lands > Time.time) lit = Mathf.Max(lit, 1 - (path.Lands - Time.time));
            DrawQueenSeat(_queenSeatBack, false, lit, body.Feet);
            DrawQueenSeat(_queenSeatFront, true, lit, body.Feet);
        }

        void DrawQueenSeat(SpriteRenderer seat, bool front, float lit, float feet)
        {
            seat.enabled = _queenGrown > 0;
            if (!seat.enabled) return;
            int glint = Mathf.FloorToInt(Time.time * 5) % GroundArt.Frames, grown = Mathf.CeilToInt(_queenGrown * 4), light = Mathf.CeilToInt(Mathf.Clamp01(lit) * 3);
            seat.sprite = Sprites.Get($"queen/seat/{front}/{glint}/{grown}/{light}", () => GroundArt.QueenSeat(front, glint, grown / 4f, light / 3f), new Vector2(0.5f, GroundArt.QueenSeatPivot));
            seat.transform.localPosition = _queenSeatAt + new Vector3(0, -feet, 0);
            seat.sortingOrder = FootOrder(_queenSeatAt.y - feet) + (front ? 2 : -2);
        }

        void ClearQueenSeat()
        {
            _queenLeaps.Clear();
            _queenShards.Clear();
            _queenGrown = _queenHigh = 0;
            if (_queenSeatBack != null) (_queenSeatBack.enabled, _queenSeatFront.enabled) = (false, false);
        }

        // A crystal broken by a blow: its light let out, and shards that lie a while and scatter hers.
        void QueenCrystalBroken(Vector3 at)
        {
            QueenFx(BossFx.QueenShatter, at, new BossContext { Ramp = FxRamp.Cold });
            _queenShards.Add((at, Time.time, Random.Range(0, 9999)));
            Hear(Sound.QueenShatter, at, 0.9f);
            _shake = Mathf.Max(_shake, 0.1f);
        }

        // Whether a crystal that is gone went without a crash of its own: under her, or broken a moment ago.
        bool QueenTook(Vector3 at) => _bossInView?.Id == CrystalQueenId
            && (Vector3.Distance(at, _queenSeatAt) < 1.2f || _queenShards.Exists(s => Time.time - s.Since < 0.5f && Vector3.Distance(s.At, at) < 0.3f));

        void DrawQueenShards()
        {
            _queenShards.RemoveAll(s => Time.time - s.Since > QueenShardSeconds);
            foreach (var shard in _queenShards)
                _bossDraws.Add((BossFx.QueenGlitter, new BossContext { Progress = (Time.time - shard.Since) / QueenShardSeconds, Seed = shard.Seed }, shard.At));
        }
    }
}
