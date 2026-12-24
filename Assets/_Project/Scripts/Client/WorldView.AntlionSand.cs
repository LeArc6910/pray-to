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
        // at, so it neither jumps between snapshots nor falls behind.
        const float SlideSpeed = 3.6f, SlideJump = 1.2f;

        // A mark that runs: where it is drawn, and the way it goes.
        sealed class RunningMark
        {
            public Vector2 At;
            public Vector2 Way;
            public bool Moves;
            public float Seen;
        }

        readonly Dictionary<int, RunningMark> _running = new Dictionary<int, RunningMark>();
        readonly List<int> _runningGone = new List<int>();
        readonly List<AntlionStroke> _antlionStrokes = new List<AntlionStroke>();
        readonly Dictionary<int, Vec2> _antlionAims = new Dictionary<int, Vec2>();
        readonly Dictionary<int, float> _antlionStruck = new Dictionary<int, float>();

        // For the playtests: marks seen running down the slope.
        public int SandSlides { get; private set; }

        // The way the sand of a mark goes before it has been seen to move: down the slope, across a slab, the way a fan
        // opens.
        static Vector2 SandWay(HazardState hazard) => hazard.Shape == HazardShape.Line
            ? new Vector2(-hazard.Direction.Y, hazard.Direction.X)
            : new Vector2(hazard.Direction.X, hazard.Direction.Y);

        // A mark of the running sand as it is drawn: put where it has run to, on the pixel grid, its sand going with it.
        // Anything else as it came.
        HazardState SlideWarn(Mark mark, HazardState hazard, float progress)
        {
            if (hazard.Beat == 0 || BlowOf(hazard).Boss != AntlionId || !(BeatOf(hazard) is BossBeat beat)) return hazard;
            var told = new Vector2(hazard.Position.X, hazard.Position.Y);
            if (!_running.TryGetValue(hazard.Id, out var run)) _running[hazard.Id] = run = new RunningMark { At = told, Way = SandWay(hazard) };
            run.Seen = Time.time;
            var gap = told - run.At;
            if (!run.Moves && gap.magnitude > 0.02f)
            {
                run.Moves = true;
                SandSlides++;
                if (KyleOnce(_antlionStruck, -1 - hazard.Cause * 256 - hazard.Beat, 0.4f)) Hear(Sound.AntlionSlide, new Vector3(told.x, told.y, 0), 0.8f);
            }
            if (gap.magnitude > 0.1f) run.Way = gap.normalized;
            float far = gap.magnitude, step = SlideSpeed * Time.deltaTime;
            run.At = far > SlideJump || far <= step ? told : run.At + gap * (step / far);
            var at = new Vector3(Mathf.Round(run.At.x * Ppu) / Ppu, Mathf.Round(run.At.y * Ppu) / Ppu, 0);
            mark.Root.localPosition = at;
            var drawn = new HazardState(hazard.Id, hazard.Shape, new Vec2(at.x, at.y), hazard.Direction, hazard.Size, hazard.Width, hazard.TicksLeft, hazard.Duration,
                hazard.Harmful, hazard.Warning, hazard.Cause, hazard.Sweep, hazard.Beat);
            // So that it bursts where it is seen to have come to.
            mark.State = drawn;
            if (AntlionArt.RunsDown(beat.Id))
            {
                var c = SandContext(drawn);
                c.Seed = hazard.Id & 0xFFFF;
                c.Progress = progress;
                _bossDraws.Add((BossFx.AntlionRun, c, at));
            }
            return drawn;
        }

        BossContext SandContext(HazardState hazard)
        {
            var form = FieldFormOf(hazard);
            var way = _running.TryGetValue(hazard.Id, out var run) ? run.Way : SandWay(hazard);
            return new BossContext
            {
                Ramp = FxRamp.Sand, Form = form, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu,
                Width = form == HazardForm.Cone ? hazard.Width : hazard.Width * Ppu, Inner = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg,
            };
        }

        // The marks on the floor made into blows to come. Ones called off (it was thrown off balance) are dropped.
        void TrackAntlionStrokes()
        {
            float now = Time.time;
            _antlionAims.Clear();
            // A beat of several marks is struck the way between them.
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Beat == 0 || BlowOf(hazard).Boss != AntlionId) continue;
                int key = hazard.Cause * 256 + hazard.Beat;
                _antlionAims.TryGetValue(key, out var sum);
                _antlionAims[key] = sum + hazard.Direction;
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
                _antlionStrokes.Add(new AntlionStroke(hazard.Cause, hazard.Beat, now, lands, blow, aims ? _antlionAims[hazard.Cause * 256 + hazard.Beat] : Vec2.Zero));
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
        bool AntlionStrokePose(ref int sector, ref AntlionPose pose, ref int frame)
        {
            if (!AntlionArt.StrokeFrame(_antlionStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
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
            void Pour(float strength = 0.55f) => BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false, wave: false, strength: strength);
            switch (AntlionArt.BeatName(beat.Id))
            {
                case "jaws":
                case "gape":
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false);
                    AddBossFx(BossFx.AntlionShears, at, c);
                    if (once) AddFlash(at + along * hazard.Size * 0.4f, 1.2f, Color.white, FlashKind.Impact);
                    Jolt(0.06f, 0.22f);
                    Say(Sound.AntlionShears);
                    return true;
                case "snap" when c.Form == HazardForm.Cone:
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, light: false);
                    AddBossFx(BossFx.AntlionShears, at, c);
                    AddBossFx(BossFx.SandBurst, at, c);
                    AddFlash(at + along * hazard.Size * 0.5f, 1.2f, Color.white, FlashKind.Impact);
                    Jolt(0.07f, 0.26f);
                    Say(Sound.AntlionShears);
                    Say(Sound.Bite, 0.7f);
                    return true;
                case "snap":
                    // All of it dropped on what it dragged in.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, light: false);
                    if (once) Impact(at, 1);
                    AddBossFx(BossFx.AntlionHeap, at, c);
                    Jolt(0.07f, 0.3f);
                    Say(Sound.Bite);
                    Say(Sound.AntlionSlump);
                    return true;
                case "jet":
                    Pour(0.8f);
                    AddBossFx(BossFx.SandJet, at, c);
                    Jolt(0, 0.14f);
                    Say(Sound.Splash, 0.6f);
                    return true;
                case "spout":
                    Pour(0.8f);
                    c.Width = 0;
                    AddBossFx(BossFx.SandBurst, at, c);
                    Jolt(0, 0.12f);
                    Say(Sound.Dig, 0.8f);
                    return true;
                case "heap":
                    Pour(0.8f);
                    AddBossFx(BossFx.AntlionHeap, at, c);
                    Jolt(0.02f, 0.18f);
                    Say(Sound.AntlionSlump, 0.8f);
                    return true;
                case "drain":
                    // The middle going down: grains running round and in.
                    Pour();
                    c.Big = attack is "maw" or "swallow";
                    AddBossFx(BossFx.Whirl, at, c);
                    Jolt(0.03f, c.Big ? 0.32f : 0.2f);
                    Say(Sound.Dig);
                    Say(Sound.Thump, 0.7f);
                    return true;
                default:
                    // A slab or a slide come to rest.
                    Pour();
                    AddBossFx(BossFx.AntlionSlump, at, c);
                    Jolt(0.03f, AntlionArt.BeatName(beat.Id) is "bank" or "crest" ? 0.26f : 0.2f);
                    Say(Sound.AntlionSlump);
                    return true;
            }
        }
    }
}
