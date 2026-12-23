using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The cave warden's pillars (Docs/Bosses.md 동굴 수호자): driven up out of the floor, leaning further and further
    // as the mark of their fall fills, lying along it with their drums scattered to its end, their foot kicked back, and
    // rolled over the hall. The rules are World.CaveWarden.cs; one that stands comes as a prop, the rest is told by the
    // marks. ----
    sealed partial class WorldView
    {
        const string WardenId = "cave_warden";
        const float WardenOneBeat = 0.25f, WardenEmerge = 0.16f, WardenRollSeconds = 0.42f, WardenLogFades = 0.4f;

        readonly List<WardenStroke> _wardenStrokes = new List<WardenStroke>();
        readonly HashSet<int> _wardenSeen = new HashSet<int>();
        readonly Dictionary<int, float> _wardenStruck = new Dictionary<int, float>();
        readonly Dictionary<int, float> _wardenCreaked = new Dictionary<int, float>();

        sealed class WardenColumn
        {
            public SpriteRenderer Renderer;
            public Vector3 At;
            public float Born;
            public bool Seen;
        }

        // One on its way down, by its mark: where its foot is, which way, how far.
        sealed class WardenLean
        {
            public Vector3 At;
            public Vec2 Way;
            public float Shown, Lands, Told;
        }

        sealed class WardenLog
        {
            public int Cause;
            // Its middle as it is drawn and where that goes, the middle of the whole mark being Reach / 2 from the foot.
            public Vector3 Foot, From, Goal;
            public Vector3 Way;
            public float Reach, Since, Until, Rolls = -1, Kicked = -1, Turned;
            public SpriteRenderer Shaft;
            // The drums broken off it: how far out along it (behind the foot below 0), aside, and since when they fly.
            public readonly List<(SpriteRenderer Renderer, float Out, float Aside, float Since)> Drums = new List<(SpriteRenderer, float, float, float)>();
        }

        readonly Dictionary<int, WardenColumn> _wardenColumns = new Dictionary<int, WardenColumn>();
        readonly Dictionary<int, WardenLean> _wardenLeans = new Dictionary<int, WardenLean>();
        readonly List<WardenLog> _wardenLogs = new List<WardenLog>();

        // For the playtests: pillars standing, lying, and how many have risen, fallen, kicked back and rolled.
        public int WardenPillarsUp => _wardenColumns.Count;
        public int WardenPillarsDown => _wardenLogs.Count;
        public int WardenSwings { get; private set; }
        public int WardenPillarsFell { get; private set; }
        public int WardenHeels { get; private set; }
        public int WardenRolls { get; private set; }

        static bool WardenBeat(BossBeat beat, params string[] names) => names.Any(n => beat.Id.StartsWith(n, System.StringComparison.Ordinal));
        static bool WardenTopples(BossBeat beat) => WardenBeat(beat, "fall", "one", "next", "pair", "you");

        // The marks on the floor made into blows to come. Ones called off are dropped.
        void TrackWardenMarks()
        {
            float now = Time.time;
            _wardenSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != WardenId || !(BeatOf(hazard) is BossBeat beat) || !(WardenArt.BlowOfBeat(attack, beat.Id) is WardenPose blow)) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                _wardenSeen.Add(hazard.Cause * 256 + hazard.Beat);
                bool ran = WardenArt.RunsOn(beat.Id);
                if (_wardenStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < WardenOneBeat))) continue;
                // Turned to where the pillar comes up or stands; the way of its arm for its own sweeps.
                var way = hazard.Shape == HazardShape.Cone ? hazard.Direction : Vec2.Zero;
                if (hazard.Shape != HazardShape.Cone && blow != WardenPose.Pound && blow != WardenPose.Stomp && FindWarden() is Vector3 stands)
                    way = new Vec2(hazard.Position.X - stands.x, hazard.Position.Y - stands.y);
                _wardenStrokes.Add(new WardenStroke(hazard.Cause, hazard.Beat, now, lands, blow, way.Length > 0.3f ? way.Normalized : Vec2.Zero));
            }
            _wardenStrokes.RemoveAll(s => now > s.Lands + 1.4f || s.Lands > now + 0.1f && !_wardenSeen.Contains(s.Cause * 256 + s.Beat));
            _wardenStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));

            Vector3? FindWarden()
            {
                foreach (var other in _client.Others())
                    if (other.Kind == EntityKind.Boss) return At3(other.Position);
                return null;
            }
        }

        bool WardenStrokePose(ref int sector, ref WardenPose pose, ref int frame)
        {
            if (!WardenArt.StrokePose(_wardenStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        static int WardenWay(Vector3 way) => ((Mathf.RoundToInt(Mathf.Atan2(way.y, way.x) / (2 * Mathf.PI) * WardenArt.ColumnWays) % WardenArt.ColumnWays) + WardenArt.ColumnWays) % WardenArt.ColumnWays;

        static Sprite WardenColumnSprite(int way, int lean, int turn = 0, int hot = 0, int up = 4, int drums = WardenArt.ColumnDrums, int from = 0)
        {
            // Upright, it is the same whichever way it will go.
            if (lean == 0) way = 0;
            turn = ((turn % WardenArt.ColumnTurns) + WardenArt.ColumnTurns) % WardenArt.ColumnTurns;
            var (width, height, x, y) = WardenArt.ColumnBox(way, lean, drums);
            return Sprites.Get($"fx/wardenpillar/{way}/{lean}/{turn}/{hot}/{up}/{drums}/{from}", () => WardenArt.Column(way, lean, turn, hot, up, drums, from), new Vector2((x + 0.5f) / width, (y + 0.5f) / height));
        }

        // What its marks bring with them while they fill.
        void WardenWarns(HazardState hazard, float progress)
        {
            if (hazard.Warning == AttackWarning.Safe || !(BeatOf(hazard) is BossBeat beat)) return;
            var at = At3(hazard.Position);
            var c = new BossContext { Ramp = FxRamp.Dust, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Progress = progress, Seed = hazard.Id & 0xFFFF };
            float seconds = hazard.Duration / (float)World.TicksPerSecond, lands = Time.time + (1 - progress) * seconds;
            if (WardenBeat(beat, "rise")) _bossDraws.Add((BossFx.WardenRising, c, at));
            else if (WardenBeat(beat, "butt"))
            {
                _bossDraws.Add((BossFx.WardenHeel, c, at));
                // It lies there until its foot has kicked, however long that is told.
                foreach (var log in _wardenLogs)
                    if ((log.Foot - at).sqrMagnitude < 0.5f) log.Until = Mathf.Max(log.Until, lands + 0.6f);
            }
            else if (WardenTopples(beat))
            {
                if (!_wardenLeans.TryGetValue(hazard.Id, out var lean))
                    _wardenLeans[hazard.Id] = lean = new WardenLean { At = at, Way = hazard.Direction, Shown = Time.time - progress * seconds };
                (lean.Lands, lean.Told) = (lands, Time.time);
                if (progress > 0.3f && KyleOnce(_wardenCreaked, hazard.Cause * 256 + hazard.Beat, 0.35f)) Hear(Sound.WardenCreak, at, 0.6f);
            }
            else if (WardenBeat(beat, "roll") && lands - Time.time <= WardenRollSeconds)
            {
                var log = _wardenLogs.LastOrDefault(l => l.Cause == hazard.Cause);
                var goal = at + At3(hazard.Direction) * (hazard.Size / 2);
                if (log == null || (log.Goal - goal).sqrMagnitude < 0.05f) return;
                (log.From, log.Goal, log.Rolls) = (log.Foot + log.Way * (log.Reach / 2), goal, Time.time);
                log.Until = Mathf.Max(log.Until, Time.time + 2.6f);
            }
        }

        // One of its pillars standing; false for any other prop.
        bool DrawWardenColumn(PropState prop)
        {
            if (prop.Kind != PropKind.Pillar || !_wardenColumns.ContainsKey(prop.Id) && _bossInView?.Id != WardenId) return false;
            var at = At3(prop.Position);
            if (!_wardenColumns.TryGetValue(prop.Id, out var column))
                _wardenColumns[prop.Id] = column = new WardenColumn { Renderer = Renderer(_root.transform, "Pillar", null, Color.white), At = at, Born = Time.time };
            column.Seen = true;
            WardenLean lean = null;
            foreach (var one in _wardenLeans.Values)
                if ((one.At - at).sqrMagnitude < 0.1f && (lean == null || one.Lands < lean.Lands)) lean = one;
            int over = 0, way = 0, hot = Mathf.Sin(Time.time * 2.4f + prop.Id) > 0.5f ? 1 : 0, up = Mathf.Clamp(1 + Mathf.FloorToInt((Time.time - column.Born) / WardenEmerge * 4), 1, 4);
            float shake = 0;
            if (lean != null)
            {
                // It shudders, gives, and comes down faster and faster, flat as the mark fills.
                float t = Mathf.Clamp01((Time.time - lean.Shown) / Mathf.Max(0.05f, lean.Lands - lean.Shown));
                over = Mathf.Clamp(Mathf.RoundToInt(WardenArt.ColumnLeans * (0.12f * t + 0.88f * Mathf.Pow(t, 4))), 0, WardenArt.ColumnLeans);
                (way, hot) = (WardenWay(At3(lean.Way)), t > 0.5f ? 2 : 1);
                if (t < 0.5f) shake = Mathf.Sin(Time.time * 70) * 0.045f;
            }
            column.Renderer.sprite = WardenColumnSprite(way, over, 0, hot, up);
            column.Renderer.transform.localPosition = at + new Vector3(shake, -0.25f, 0);
            column.Renderer.sortingOrder = FootOrder(at.y - 0.45f);
            return true;
        }

        // Those no longer standing (fallen where they were told to, or broken), and all that lies.
        void DrawWardenFallen()
        {
            if (_wardenColumns.Count > 0)
            {
                foreach (int id in _wardenColumns.Where(c => !c.Value.Seen).Select(c => c.Key).ToList())
                {
                    var column = _wardenColumns[id];
                    _wardenColumns.Remove(id);
                    Object.Destroy(column.Renderer.gameObject);
                    if (_wardenLeans.Values.Any(l => (l.At - column.At).sqrMagnitude < 0.1f && l.Lands < Time.time + 0.2f)) continue;
                    // Broken: run through by its boss, which stands stunned with its core bare, or crumbled with age.
                    bool stunned = _client.Others().Any(e => e.Kind == EntityKind.Boss && !e.IsDead && e.BossState == BossState.Stun);
                    AddBossFx(BossFx.WardenBurstOut, column.At, new BossContext { Ramp = FxRamp.Dust, Size = 2.4f * Ppu });
                    Impact(column.At, stunned ? 0.9f : 0.5f);
                    Hear(Sound.PillarCrash, column.At, stunned ? 1 : 0.6f);
                    if (stunned) Hear(Sound.CoreExposed, column.At, 0.9f);
                }
                foreach (var column in _wardenColumns.Values) column.Seen = false;
            }
            foreach (int id in _wardenLeans.Where(l => Time.time > l.Value.Told + 0.5f).Select(l => l.Key).ToList()) _wardenLeans.Remove(id);
            for (int i = _wardenLogs.Count - 1; i >= 0; i--)
                if (!DrawWardenLog(_wardenLogs[i])) _wardenLogs.RemoveAt(i);
        }

        bool DrawWardenLog(WardenLog log)
        {
            float now = Time.time, left = log.Until - now;
            if (left <= 0)
            {
                Object.Destroy(log.Shaft.gameObject);
                foreach (var drum in log.Drums) Object.Destroy(drum.Renderer.gameObject);
                return false;
            }
            var tint = new Color(1, 1, 1, Mathf.Clamp01(left / WardenLogFades));
            int way = WardenWay(log.Way);
            var aside = new Vector3(-log.Way.y, log.Way.x, 0);
            if (log.Rolls >= 0)
            {
                float p = Mathf.Clamp01((now - log.Rolls) / WardenRollSeconds);
                var middle = Vector3.Lerp(log.From, log.Goal, p * p * (3 - 2 * p));
                var foot = middle - log.Way * (log.Reach / 2);
                log.Turned += Vector3.Dot(foot - log.Foot, aside) / (2 * Mathf.PI * 0.8f) * WardenArt.ColumnTurns;
                log.Foot = foot;
                if (p >= 1) log.Rolls = -1;
            }
            // Its foot kicked: it jumps and settles.
            float jump = 0;
            if (log.Kicked >= 0 && now - log.Kicked < 0.24f) jump = 4 * 0.35f * (now - log.Kicked) / 0.24f * (1 - (now - log.Kicked) / 0.24f);
            // A moment after it lands it bounces once.
            float fell = now - log.Since;
            if (fell < 0.14f) jump += 4 * 0.12f * fell / 0.14f * (1 - fell / 0.14f);
            int turn = Mathf.RoundToInt(log.Turned), hot = fell < 0.5f || log.Rolls >= 0 ? 1 : 0;
            log.Shaft.sprite = WardenColumnSprite(way, WardenArt.ColumnLeans, turn, hot);
            log.Shaft.transform.localPosition = log.Foot + new Vector3(0, jump, 0);
            log.Shaft.color = tint;
            // Lying, it is under everyone.
            log.Shaft.sortingOrder = 37;
            foreach (var (renderer, reach, off, since) in log.Drums)
            {
                float t = now - since, p = Mathf.Clamp01(t / 0.34f), eased = 1 - (1 - p) * (1 - p);
                float start = reach < 0 ? 0 : Mathf.Min(reach, WardenArt.ColumnLies / Ppu - 0.4f);
                renderer.enabled = t >= 0;
                renderer.transform.localPosition = log.Foot + log.Way * Mathf.Lerp(start, reach, eased) + aside * (off * eased) + new Vector3(0, 4 * 0.7f * p * (1 - p), 0);
                int lies = (way + Mathf.RoundToInt(off * 5) + WardenArt.ColumnWays) % WardenArt.ColumnWays;
                renderer.sprite = WardenColumnSprite(lies, WardenArt.ColumnLeans, turn + Mathf.RoundToInt(7 * eased), 0, 4, 1, 2 + (Mathf.Abs(Mathf.RoundToInt(reach * 3)) & 3));
                renderer.color = tint;
                renderer.sortingOrder = p < 1 ? FootOrder(renderer.transform.localPosition.y) : 38;
            }
            return true;
        }

        // Down it comes along its mark: the shaft in one piece from its foot, its head in drums on to the end.
        void LayWardenLog(HazardState hazard, bool heel, bool rolls)
        {
            var log = new WardenLog
            {
                Cause = hazard.Cause, Foot = At3(hazard.Position), Way = At3(hazard.Direction), Reach = hazard.Size, Since = Time.time,
                Until = Time.time + (rolls ? 3.6f : heel ? 3.2f : 1.3f), Shaft = Renderer(_root.transform, "Pillar", null, Color.white),
            };
            log.Goal = log.Foot + log.Way * (log.Reach / 2);
            float bare = WardenArt.ColumnLies / Ppu;
            int drums = Mathf.Clamp(Mathf.FloorToInt((hazard.Size - bare) / 1.7f), 0, 4);
            for (int i = 0; i < drums; i++)
                log.Drums.Add((Renderer(_root.transform, "Drum", null, Color.white), bare + (hazard.Size - bare - 0.3f) * (i + 0.65f) / drums - 0.4f, ((i & 1) == 0 ? 1 : -1) * Random.Range(0.15f, 0.7f), Time.time + 0.02f * i));
            _wardenLogs.Add(log);
        }

        // Where one of its beats lands. A beat of many marks is heard and felt once.
        bool WardenBeatLanded(HazardState hazard, BossBeat beat)
        {
            if (hazard.Warning == AttackWarning.Safe) return true;
            var at = At3(hazard.Position);
            string attack = BlowOf(hazard).Attack;
            bool once = KyleOnce(_wardenStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            if (once && WardenArt.BlowOfBeat(attack, beat.Id) != null) WardenSwings++;
            var c = new BossContext { Ramp = FxRamp.Dust, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            void Jolt(float stop, float shake)
            {
                if (!once || !Settings.ScreenShake) return;
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                _shake = Mathf.Max(_shake, shake);
            }
            if (WardenBeat(beat, "rise"))
            {
                BlastLanded(hazard, FxRamp.Dust, sparks: false, chunks: false, light: false, wave: false);
                AddBossFx(BossFx.WardenBurstOut, at, c);
                Jolt(0.03f, 0.22f);
                if (once) Hear(Sound.WardenRise, at);
                return true;
            }
            if (WardenTopples(beat))
            {
                var beats = _client.BossAttackOf(WardenId, attack)?.Beats;
                bool Then(string name) => beats != null && beats.Any(b => WardenBeat(b, name));
                LayWardenLog(hazard, Then("butt"), Then("roll"));
                AddBossFx(BossFx.WardenFell, at, c);
                WardenPillarsFell++;
                Jolt(0.05f, hazard.Width > 6 ? 0.42f : 0.3f);
                if (once) Hear(Sound.WardenTopple, at);
                return true;
            }
            if (WardenBeat(beat, "butt"))
            {
                AddBossFx(BossFx.WardenKick, at, c);
                var log = _wardenLogs.Where(l => (l.Foot - at).sqrMagnitude < 0.5f).OrderByDescending(l => l.Since).FirstOrDefault();
                if (log != null)
                {
                    log.Kicked = Time.time;
                    log.Until = Mathf.Max(log.Until, Time.time + 1.1f);
                    for (int i = 0; i < 3; i++)
                        log.Drums.Add((Renderer(_root.transform, "Drum", null, Color.white), -hazard.Size * (0.38f + 0.25f * i), (i - 1) * hazard.Width * 0.27f, Time.time + 0.02f * i));
                }
                WardenHeels++;
                Jolt(0.03f, 0.26f);
                if (once) Hear(Sound.WardenHeel, at);
                return true;
            }
            if (WardenBeat(beat, "roll"))
            {
                // Which side it came from: from its boss, or back to it.
                var log = _wardenLogs.LastOrDefault(l => l.Cause == hazard.Cause);
                var along = At3(hazard.Direction);
                c.Count = log == null || Vector3.Dot(new Vector3(-along.y, along.x, 0), log.Goal - log.From) >= 0 ? 1 : -1;
                AddBossFx(BossFx.WardenGrind, at, c);
                WardenRolls++;
                Jolt(0, 0.28f);
                if (once) Hear(Sound.WardenRoll, at);
                return true;
            }
            if (hazard.Shape == HazardShape.Cone)
            {
                // Its arm, right round: a smear of dust, dust rolling off its arc, stones flung on.
                BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false);
                c.Width = hazard.Width;
                AddBossFx(BossFx.Sweep, at, c);
                Jolt(0.07f, 0.32f);
                if (once) Hear(Sound.Thump, at, 1);
                return true;
            }
            // Its fists or its foot on the floor; its core blazing through the cracks for the greater ones.
            bool core = WardenBeat(beat, "heart", "last");
            BlastLanded(hazard, FxRamp.Dust, sparks: false, light: false, wave: false);
            c.Big = core;
            AddBossFx(BossFx.Slam, at, c);
            Impact(at, core ? 1.4f : 1);
            if (core)
            {
                if (attack == "core_burst") AddBossFx(BossFx.WardenBurst, at, new BossContext { Size = hazard.Size * Ppu });
                AddFlash(at + new Vector3(0, 0.8f, 0), hazard.Size * 0.6f, AmberColor, FlashKind.Impact);
                ScreenFlash(new Color(1, 0.85f, 0.55f, beat.Id == "last" ? 0.35f : 0.2f), 0.08f);
            }
            Jolt(0.07f, core ? 0.5f : 0.36f);
            if (once) Hear(Sound.Boom, at, core ? 1 : 0.75f);
            return true;
        }
    }
}
