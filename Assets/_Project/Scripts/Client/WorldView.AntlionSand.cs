using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The antlion on the beats of its attacks (Docs/BossRemake.md 4): marks that run down the slope while they are
    // up, its body for each of them, and the sand that comes to rest where they land. The rules are World.Antlion.cs. ----
    sealed partial class WorldView
    {
        const string AntlionId = "antlion";
        const float AntlionOneBeat = 0.25f;
        // How fast a mark is drawn after where the last snapshot had it (tiles a second): a little over what it runs
        // at, so it neither jumps between snapshots nor falls behind; and how much of what is left of its turning and
        // closing it makes up in a second.
        const float SlideSpeed = 4.6f, SlideJump = 1.2f, SlideTurn = 22;

        // A mark that runs: where it is drawn, the way it goes, and how it was when its picture was made.
        sealed class RunningMark
        {
            public Vector2 At;
            public Vector2 Way;
            public bool Moves;
            public float Seen;
            // Degrees and tiles: as first drawn and as drawn now.
            public float FirstAngle, FirstSize, Angle, Size;
            // Of a ring whose inner edge alone runs: where that is drawn, whether it goes out, and its picture.
            public float Width;
            public bool Outward;
            public RunningRing Ring;
        }

        readonly Dictionary<int, RunningMark> _running = new Dictionary<int, RunningMark>();
        readonly List<int> _runningGone = new List<int>();
        readonly List<AntlionStroke> _antlionStrokes = new List<AntlionStroke>();
        readonly Dictionary<int, Vec2> _antlionAims = new Dictionary<int, Vec2>();
        // How many marks each of its beats has laid.
        readonly Dictionary<int, HashSet<int>> _antlionMarks = new Dictionary<int, HashSet<int>>();
        readonly Dictionary<int, float> _antlionStruck = new Dictionary<int, float>();
        // Which way round its sand goes now: 1 against the clock.
        int _sandSide = 1;
        // The middle of its pit, and how wide its floor is; none until it wakes.
        Vector2? _pitAt;
        float _pitFloor;

        // For the playtests: marks seen running down the slope.
        public int SandSlides { get; private set; }

        // The way the sand of a mark goes before it has been seen to move: the way it points, down the slope.
        static Vector2 SandWay(HazardState hazard) => new Vector2(hazard.Direction.X, hazard.Direction.Y);

        // A mark of the running sand as it is drawn: put where it has run to, on the pixel grid, turned and closed as far
        // as it has gone, its sand going with it. Anything else as it came.
        HazardState SlideWarn(Mark mark, HazardState hazard, float progress)
        {
            if (hazard.Beat == 0 || BlowOf(hazard).Boss != AntlionId || !(BeatOf(hazard) is BossBeat beat)) return hazard;
            var told = new Vector2(hazard.Position.X, hazard.Position.Y);
            float angle = hazard.Direction.Angle * Mathf.Rad2Deg;
            if (!_running.TryGetValue(hazard.Id, out var run))
            {
                // The picture was made of the mark as it was first seen, which need not be this moment.
                float first = mark.State.Id == hazard.Id && mark.State.Size > 0 ? mark.State.Direction.Angle * Mathf.Rad2Deg : angle, size = mark.State.Id == hazard.Id && mark.State.Size > 0 ? mark.State.Size : hazard.Size;
                _running[hazard.Id] = run = new RunningMark { At = told, Way = SandWay(hazard), FirstAngle = first, FirstSize = size, Angle = first, Size = size, Width = hazard.Width, Outward = BeatNameOf(beat) == "gush" };
                if (BeatNameOf(beat) is "gush" or "jaw") run.Ring = new RunningRing(mark.Warn.Field, hazard.Size);
            }
            run.Seen = Time.time;
            var gap = told - run.At;
            float turned = Mathf.DeltaAngle(run.Angle, angle), closed = run.Size - hazard.Size, shut = run.Ring == null ? 0 : hazard.Width - run.Width;
            if (!run.Moves && (gap.magnitude > 0.02f || Mathf.Abs(turned) > 0.2f || closed > 0.02f || Mathf.Abs(shut) > 0.02f))
            {
                run.Moves = true;
                SandSlides++;
                if (KyleOnce(_antlionStruck, -1 - hazard.Cause * 256 - hazard.Beat, 0.4f)) Hear(Sound.AntlionSlide, new Vector3(told.x, told.y, 0), 0.8f);
            }
            if (Mathf.Abs(turned) > 0.2f) _sandSide = turned > 0 ? 1 : -1;
            float far = gap.magnitude, step = SlideSpeed * Time.deltaTime, near = 1 - Mathf.Exp(-SlideTurn * Time.deltaTime);
            if (far > 0.1f) run.Way = gap / far;
            // Swept round where it lies, its sand goes across it.
            else if (hazard.Shape == HazardShape.Cone && Mathf.Abs(turned) > 0.2f && progress < 1 && !_wanders.Contains(BeatNameOf(beat))) run.Way = new Vector2(-hazard.Direction.Y, hazard.Direction.X) * _sandSide;
            run.At = far > SlideJump || far <= step ? told : run.At + gap * (step / far);
            run.Angle += turned * near;
            run.Size -= closed * near;
            if (run.Ring != null)
            {
                run.Width = Mathf.Abs(shut) > SlideJump || Mathf.Abs(shut) <= step ? hazard.Width : run.Width + Mathf.Sign(shut) * step;
                mark.Warn.Field = run.Ring.Field;
                if (run.Ring.Opens(run.Width)) mark.Warn.Shown = -1;
            }
            var at = new Vector3(Mathf.Round(run.At.x * Ppu) / Ppu, Mathf.Round(run.At.y * Ppu) / Ppu, 0);
            mark.Root.localPosition = at;
            mark.Root.localRotation = Quaternion.Euler(0, 0, hazard.Shape == HazardShape.Cone ? run.Angle - run.FirstAngle : 0);
            float scale = run.Size / run.FirstSize;
            mark.Root.localScale = new Vector3(scale, scale, 1);
            var drawn = new HazardState(hazard.Id, hazard.Shape, new Vec2(at.x, at.y), Vec2.FromAngle(run.Angle * Mathf.Deg2Rad), run.Size, run.Ring != null ? run.Width : hazard.Shape == HazardShape.Ring ? hazard.Width * run.Size / hazard.Size : hazard.Width, hazard.TicksLeft, hazard.Duration,
                hazard.Harmful, hazard.Warning, hazard.Cause, hazard.Sweep, hazard.Beat);
            // So that it bursts where it is seen to have come to.
            mark.State = drawn;
            if (AntlionArt.RunsDown(beat.Id))
            {
                var c = SandContext(drawn);
                c.Progress = progress;
                _bossDraws.Add((BossFx.AntlionRun, c, at));
            }
            return drawn;
        }

        // Slides that go down as they turn, so that their heads lead.
        static readonly HashSet<string> _wanders = new HashSet<string> { "sluice", "tongue", "slough" };

        const float SandSeen = 13.5f;

        static string BeatNameOf(BossBeat beat) => AntlionArt.BeatName(beat.Id);

        BossContext SandContext(HazardState hazard)
        {
            var form = FieldFormOf(hazard);
            var way = _running.TryGetValue(hazard.Id, out var run) ? run.Way : SandWay(hazard);
            // What reaches out past the room is told as far as its wall, so that its sand is not spent where nobody sees it.
            float size = Mathf.Min(hazard.Size, Mathf.Max(SandSeen, form == HazardForm.Donut ? hazard.Width + 3 : 0));
            return new BossContext
            {
                Ramp = FxRamp.Sand, Form = form, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = size * Ppu, Seed = hazard.Id & 0xFFFF, Plain = form == HazardForm.Donut && run != null && run.Outward,
                Width = form == HazardForm.Cone ? hazard.Width : hazard.Width * Ppu, Inner = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Big = _sandSide > 0,
                Count = _antlionMarks.TryGetValue(AntlionKey(hazard), out var marks) ? marks.Count : 1,
            };
        }

        static int AntlionKey(HazardState hazard) => hazard.Cause * 256 + hazard.Beat;

        // ---- The pit: the floor of its room runs down to it in courses, and it is wider each phase (World.RunningSand). ----

        SpriteRenderer _pitMouth;
        readonly SpriteRenderer[] _pitSlope = new SpriteRenderer[4];
        int _pitPhase;
        float _pitSince;
        const float PitGrows = 1.4f;

        // For the playtests: how wide its pit is drawn now (tiles from its middle), 0 for none.
        public float SandPit => _pitMouth != null && _pitMouth.enabled ? World.RunningSand.Mouth(_pitPhase) * _pitMouth.transform.localScale.x : 0;

        void DrawFunnel(List<EntityView> bosses)
        {
            EntityView? shown = null;
            foreach (var boss in bosses)
                if (boss.Boss.Id == AntlionId) shown = boss;
            if (shown == null)
            {
                _pitAt = null;
                _pitPhase = 0;
                if (_pitMouth != null) _pitMouth.enabled = false;
                foreach (var part in _pitSlope)
                    if (part != null) part.enabled = false;
                return;
            }
            var ground = _client.GroundAt(shown.Value.Position);
            if (_pitAt == null && ground != null) (_pitAt, _pitFloor) = (new Vector2(ground.Middle.X, ground.Middle.Y), Boss.ReachOf(ground));
            if (!(_pitAt is Vector2 at)) return;
            int phase = Mathf.Clamp(shown.Value.Phase, 1, 3);
            if (_pitMouth == null)
            {
                _pitMouth = Renderer(_root.transform, "SandPit", null, Color.white);
                _pitMouth.sortingOrder = 30;
                for (int i = 0; i < 4; i++)
                {
                    _pitSlope[i] = Renderer(_root.transform, "SandSlope", null, Color.white);
                    _pitSlope[i].sortingOrder = 29;
                    _pitSlope[i].transform.localRotation = Quaternion.Euler(0, 0, 90 * i);
                }
            }
            if (phase != _pitPhase)
            {
                // The lip gives way all round and the pit is wider.
                if (_pitPhase != 0) Hear(Sound.AntlionSlump, new Vector3(at.x, at.y, 0));
                (_pitPhase, _pitSince) = (phase, Time.time);
                int mouth = Mathf.RoundToInt(World.RunningSand.Mouth(phase) * Ppu), floor = Mathf.RoundToInt(_pitFloor * Ppu);
                _pitMouth.sprite = Sprites.Get($"fx/sandpit/{mouth}", () => AntlionArt.PitMouth(mouth), new Vector2(0.5f, 0.5f));
                var slope = Sprites.Get($"fx/sandslope/{mouth}/{floor}", () => AntlionArt.PitSlope(mouth, floor), Vector2.zero);
                foreach (var part in _pitSlope) part.sprite = slope;
            }
            float grown = Mathf.Clamp01((Time.time - _pitSince) / PitGrows), before = phase == 1 ? 0.2f : World.RunningSand.Mouth(phase - 1) / World.RunningSand.Mouth(phase);
            // Its finishers bring a pit of their own (WorldView.Antlion.Ultimates.cs).
            float seen = _pitAt == null || SceneNow == null && SceneShown <= 0 ? 1 : 1 - Mathf.Clamp01(SceneShown * 2.6f);
            _pitMouth.enabled = seen > 0;
            _pitMouth.color = new Color(1, 1, 1, seen);
            _pitMouth.transform.localPosition = new Vector3(at.x, at.y, 0);
            _pitMouth.transform.localScale = Vector3.one * Mathf.Lerp(before, 1, 1 - (1 - grown) * (1 - grown));
            foreach (var part in _pitSlope)
            {
                part.enabled = seen > 0;
                part.transform.localPosition = new Vector3(at.x, at.y, 0);
                part.color = new Color(1, 1, 1, grown * seen);
            }
        }

        // The marks on the floor made into blows to come. Ones called off (it was thrown off balance) are dropped.
        void TrackAntlionStrokes(Vec2 facing)
        {
            float now = Time.time;
            _antlionAims.Clear();
            // A beat of several marks is struck the way between them.
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Beat == 0 || BlowOf(hazard).Boss != AntlionId) continue;
                int key = AntlionKey(hazard);
                _antlionAims.TryGetValue(key, out var sum);
                _antlionAims[key] = sum + hazard.Direction;
                if (!_antlionMarks.TryGetValue(key, out var marks))
                {
                    if (_antlionMarks.Count > 24) _antlionMarks.Clear();
                    _antlionMarks[key] = marks = new HashSet<int>();
                }
                if (marks.Count > 0 && !_running.Keys.Any(marks.Contains)) marks.Clear();
                marks.Add(hazard.Id);
            }
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != AntlionId || !(BeatOf(hazard) is BossBeat beat)) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (_antlionStrokes.Any(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < AntlionOneBeat)) continue;
                var blow = AntlionArt.BlowOfBeat(attack, beat.Id);
                bool aims = blow == AntlionPose.Snap || blow == AntlionPose.Clap || blow == AntlionPose.Flick;
                var way = aims ? _antlionAims[hazard.Cause * 256 + hazard.Beat] : Vec2.Zero;
                // Marks on opposite sides have no way between them: at the one it faces the most.
                if (aims && way.Length <= 0.3f)
                    foreach (var other in _client.Hazards())
                        if (other.State.Cause == hazard.Cause && other.State.Beat == hazard.Beat && (way.Length <= 0.3f || Vec2.Dot(other.State.Direction, facing) > Vec2.Dot(way, facing))) way = other.State.Direction;
                _antlionStrokes.Add(new AntlionStroke(hazard.Cause, hazard.Beat, now, lands, blow, way));
            }
            _antlionStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_antlionAims.ContainsKey(s.Cause * 256 + s.Beat));
            _antlionStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));

            _runningGone.Clear();
            foreach (var pair in _running)
                if (now - pair.Value.Seen > 2) _runningGone.Add(pair.Key);
            foreach (int id in _runningGone) _running.Remove(id);
        }

        // Not while it is under the sand, winds up a blow that is no beat, or has just come up out of the floor.
        static bool AntlionFreeToStrike(Body body, BossAttack attack, float since) =>
            body.BossState != BossState.Charge
            && (body.BossState != BossState.Telegraph || attack?.Shape == AttackShape.Beats)
            && !(body.BossState == BossState.Recover && attack != null && (attack.Shape == AttackShape.Charge || attack.Chases) && since < 0.5f);

        // Its pose for the blows on their way, turned to the one it strikes.
        bool AntlionStrokePose(ref int sector, ref AntlionPose pose, ref int frame, out bool aims)
        {
            aims = false;
            if (!AntlionArt.StrokeFrame(_antlionStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            aims = stroke.Way.Length > 0.3f;
            if (aims) sector = SectorOf(stroke.Way);
            return true;
        }

        // Where one of its beats lands. A beat of many marks is heard and felt once.
        bool AntlionBeatLanded(HazardState hazard, string attack, BossBeat beat)
        {
            var at = At3(hazard.Position);
            bool once = KyleOnce(_antlionStruck, hazard.Cause * 256 + hazard.Beat, 0.12f);
            var c = SandContext(hazard);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            void Say(Sound sound, float volume = 1)
            {
                if (once) Hear(sound, at, volume);
            }
            // Sand burns faint: the drift of it over the shape is what is seen.
            void Pour(float strength = 0.55f) => BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false, wave: false, strength: strength,
                // What the blow leaves lying is off the floor before the next mark is read.
                scars: hazard.Size > 10 ? 0.3f : 0.45f);
            // One thing of its own each, in the sand it is made of (BossFx.Antlion.Sands.cs).
            void Sand(BossFx fx) => AddBossFx(fx, at, c);
            switch (AntlionArt.BeatName(beat.Id))
            {
                case "jaws":
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false, strength: 0.6f, scars: 0.45f);
                    Sand(BossFx.AntlionShears);
                    if (once) AddFlash(at + along * hazard.Size * 0.55f, 0.9f, Color.white, FlashKind.Impact);
                    Jolt(0.06f, 0.22f);
                    Say(Sound.AntlionShears);
                    return true;
                case "gape":
                    // It breathes in: all of the wedge towards one point.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false, strength: 0.5f, scars: 0.45f);
                    Sand(BossFx.AntlionPull);
                    Jolt(0.06f, 0.22f);
                    Say(Sound.AntlionShears);
                    return true;
                case "chute":
                    Pour(0.5f);
                    Sand(BossFx.AntlionPull);
                    Jolt(0.03f, 0.2f);
                    Say(Sound.AntlionSlump);
                    return true;
                case "snap" when c.Form == HazardForm.Cone:
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false, strength: 0.6f, scars: 0.45f);
                    Sand(BossFx.AntlionShears);
                    AddFlash(at + along * hazard.Size * 0.55f, 1.1f, Color.white, FlashKind.Impact);
                    Jolt(0.07f, 0.26f);
                    Say(Sound.AntlionShears);
                    Say(Sound.Bite, 0.7f);
                    return true;
                case "snap":
                    // The jaws over the middle of all it dragged in.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, light: false, strength: 0.6f, scars: 0.45f);
                    if (once) Impact(at, 1);
                    Sand(BossFx.AntlionSnap);
                    Jolt(0.07f, 0.3f);
                    Say(Sound.Bite);
                    Say(Sound.AntlionSlump);
                    return true;
                case "flick":
                    Pour(0.6f);
                    Sand(BossFx.AntlionSpray);
                    Jolt(0, 0.14f);
                    Say(Sound.Splash, 0.6f);
                    return true;
                case "hump":
                    // Its back going by under the floor.
                    Pour(0.6f);
                    Sand(BossFx.AntlionHump);
                    Jolt(0.02f, 0.16f);
                    Say(Sound.Tunnel, 0.8f);
                    Say(Sound.Bite, 0.45f);
                    return true;
                case "trod":
                    // Gone from under whoever stood there.
                    Pour(0.45f);
                    Sand(BossFx.AntlionPuff);
                    (SceneNow as WellBottom)?.GivesWay(at);
                    Jolt(0.02f, 0.18f);
                    Say(Sound.Dig, 0.8f);
                    return true;
                case "coil":
                case "slough":
                    Pour(0.45f);
                    Sand(BossFx.AntlionPuff);
                    Jolt(0.02f, 0.18f);
                    Say(Sound.AntlionSlump, 0.8f);
                    return true;
                case "gush":
                    // Everything it took, spat out all round; the last of them is the place's own (SandSea.Closes).
                    Pour(0.6f);
                    if (beat.Id == "gush") Sand(BossFx.AntlionSlump);
                    Jolt(0.05f, 0.34f);
                    Say(Sound.Splash);
                    Say(Sound.Thump, 0.9f);
                    return true;
                case "spout":
                    Pour(0.55f);
                    Sand(BossFx.AntlionSpray);
                    Jolt(0.04f, 0.28f);
                    Say(Sound.Splash);
                    return true;
                case "jaw":
                    // The teeth shut from the rim in (WellBottom.Closes has the teeth): what is outside them goes dark.
                    Pour(0.45f);
                    Sand(BossFx.AntlionStrata);
                    Jolt(0.07f, 0.34f);
                    Say(Sound.AntlionShears);
                    return true;
                case "gulp":
                    Pour(0.7f);
                    if (once) Impact(at, 1);
                    Sand(BossFx.AntlionSnap);
                    Jolt(0.07f, 0.34f);
                    Say(Sound.Bite);
                    return true;
                case "heap":
                case "rain":
                    Pour(0.55f);
                    Sand(attack == "sand_fountain" ? BossFx.AntlionFount : BossFx.AntlionCave);
                    Jolt(0.02f, 0.18f);
                    Say(Sound.AntlionSlump, 0.8f);
                    return true;
                case "spill":
                    Pour(0.5f);
                    Sand(BossFx.AntlionFurrow);
                    Jolt(0.02f, 0.18f);
                    Say(Sound.AntlionSlump, 0.8f);
                    return true;
                case "arm":
                    // A length of the path; where it ends, the whole of it bursts.
                    Pour(0.5f);
                    c.Big = beat.Id == "arm3";
                    Sand(BossFx.AntlionTrail);
                    Jolt(0.02f, c.Big ? 0.26f : 0.18f);
                    Say(Sound.AntlionSlump, 0.8f);
                    return true;
                case "drain":
                    // The middle going down, and what fell going on after it.
                    Pour(0.45f);
                    Sand(BossFx.AntlionSink);
                    bool deep = attack is "maw" or "swallow";
                    Jolt(0.03f, deep ? 0.32f : 0.2f);
                    Say(Sound.Dig);
                    Say(Sound.Thump, 0.7f);
                    return true;
                default:
                    // A wave or a slide come to rest: sinking, thrown up, or down a step at a time.
                    Pour(0.45f);
                    Sand(attack == "quicksand" ? BossFx.AntlionSink : attack == "mound" ? BossFx.AntlionRise : BossFx.AntlionStrata);
                    Jolt(0.03f, c.Form == HazardForm.Donut ? 0.26f : 0.2f);
                    Say(Sound.AntlionSlump);
                    return true;
            }
        }
    }
}
