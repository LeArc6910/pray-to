using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- How the royal colossus moves (Docs/BossMotion.md): by the tick. Standing, its spring draws tight through each
    // beat of the great clock and lets go with the tick, its arms going on by a tooth; a wind-up is as many clicks as it
    // has time for, then a strain; between two blows it rings and is wound up again; and its end is a clock running down.
    // The poses are Art/ColossusArt.Motion.cs. ----
    sealed partial class WorldView
    {
        // Its arms go round by so much with each tick it gives itself (the hour's, the minute's), and on their way to a hand
        // that stands on the floor by a tooth each so often; past each notch for a moment.
        static readonly float[] ColossusTickTurn = { 7.5f, 15 };
        const float ColossusTooth = 15, ColossusToothSeconds = 0.07f, ColossusPast = 7.5f, ColossusPastSeconds = 0.035f;
        // Of so many ticks standing about, the one that jams and the one its whole body rings with.
        const int ColossusHabits = 7, ColossusJams = 2, ColossusChimes = 5;
        const float ColossusFlinchEvery = 0.9f;
        // How high an arm is brought before it comes down on a number, by how many clicks, and how low it lies there (degrees).
        const float ColossusRaised = 66, ColossusLaid = -12;
        const int ColossusRaiseClicks = 5;
        // How long an arm lies on the number it struck before it is hauled up again (seconds).
        const float ColossusLies = 0.12f;

        sealed class ColossusMotion : BossMotion
        {
            // The clock's last tick: which way it went, when, and how many it has stood through.
            public bool Tock;
            public float TickAt = -9;
            public int Ticks, Stood;
            // What it does with this tick.
            public ColossusPose Does = ColossusPose.Idle;
            public float WokeAt = -9;
            // Where its arms are drawn (the second hand last), and where they were as the way to another pose began.
            public readonly float[] Turn = new float[3], Lift = new float[3], JointTurn = new float[3], JointLift = new float[3];
            // How far round from its hand an arm is held by the pose, so that it does not go over to the other way round.
            public readonly float[] Apart = new float[3];
            public readonly bool[] Held = new bool[3];
            // Where its arms go by themselves, and their last tooth.
            public readonly float[] Goal = { 30, 150 }, SteppedAt = { -9, -9 }, StepWay = new float[2];
            // When an arm last came down; and the number it is being raised for, since when and from where.
            public readonly float[] LaidAt = { -9, -9 }, RaisedFor = { -1, -1 }, RaiseSince = new float[2], RaiseTurn = new float[2], RaiseLift = new float[2];
            public int Phase = 1;
            public float Feet;
        }

        ColossusMotion _colossusMotion;

        // The arms follow the hands on the floor: jump for jump as they go, by the tooth while they only stand there. With
        // none, they go on by themselves with each tick.
        void FollowHands(ColossusMotion m, bool ticked)
        {
            float now = Time.time;
            bool floor0 = false, floor1 = false;
            foreach (var view in _client.Hazards())
            {
                var line = view.State;
                if (line.Shape != HazardShape.Sweep || line.FromMonster) continue;
                int hand = ColossusHandOf(line);
                float to = line.Direction.Angle * Mathf.Rad2Deg;
                if (hand == 2)
                {
                    _colossusHands[2] = Mathf.MoveTowardsAngle(_colossusHands[2], to, (line.Sweep.Live ? 900 : 160) * Time.deltaTime);
                    continue;
                }
                if (hand == 0) floor0 = true;
                else floor1 = true;
                if (now < _clockAimed[hand]) continue;
                m.Goal[hand] = to;
                // Left far behind by a hand that goes, it is after it by the tooth as well, twice as fast.
                bool far = Mathf.Abs(Mathf.DeltaAngle(_colossusHands[hand], to)) > 2 * ColossusTooth;
                if (line.Sweep.Live && !far) StepHand(m, hand, 900 * Time.deltaTime);
                else if (line.Sweep.Live && now - m.SteppedAt[hand] < ColossusToothSeconds / 2) continue;
                else if (line.Sweep.Live || now - m.SteppedAt[hand] >= ColossusToothSeconds) StepHand(m, hand, ColossusTooth);
            }
            for (int hand = 0; hand < 2; hand++)
            {
                if ((hand == 0 ? floor0 : floor1) || now < _clockAimed[hand]) continue;
                // Time stopped, they stand with it.
                if (ticked && m.Does != ColossusPose.Jam && _colossusPose != ColossusPose.StopWind && _colossusPose != ColossusPose.StopSweep) m.Goal[hand] = _colossusHands[hand] + _clockWay * ColossusTickTurn[hand] * (m.Does == ColossusPose.Free ? 2 : 1);
                if (now - m.SteppedAt[hand] >= ColossusToothSeconds) StepHand(m, hand, ColossusTooth);
            }
            AimArms(m, now);
        }

        void StepHand(ColossusMotion m, int hand, float most)
        {
            float was = _colossusHands[hand];
            _colossusHands[hand] = Mathf.MoveTowardsAngle(was, m.Goal[hand], most);
            float went = Mathf.DeltaAngle(was, _colossusHands[hand]);
            // A hand that goes round smoothly goes past nothing.
            if (Mathf.Abs(went) < 4) return;
            m.SteppedAt[hand] = Time.time;
            m.StepWay[hand] = Mathf.Sign(went);
        }

        // The arms of its body go with the two hands it swings (its hour hand's beat and its minute hand's): each is hauled up
        // by the click over the number it is to strike, and comes down on it with the hand on the floor.
        void AimArms(ColossusMotion m, float now)
        {
            for (int hand = 0; hand < 2; hand++)
            {
                // Down on its number: from there it goes on to the next.
                var aim = _clockAims[hand];
                if (_clockAttack != "arm_slam" || aim.Lands > now || aim.Lands < now - 0.7f || m.LaidAt[hand] == aim.Lands) continue;
                m.LaidAt[hand] = aim.Lands;
                m.Turn[hand] = _colossusHands[hand] = m.Goal[hand] = aim.Angle;
            }
            foreach (var mark in _clockMarks.Values)
                if (mark.Hand >= 0 && mark.Lands > now)
                {
                    ref var aim = ref _clockAims[mark.Hand];
                    // The next to land, and of the two that land together the one nearer the arm.
                    if (aim.Lands <= now || mark.Lands < aim.Lands - 0.05f || mark.Lands < aim.Lands + 0.05f && Mathf.Abs(Mathf.DeltaAngle(_colossusHands[mark.Hand], mark.Angle)) < Mathf.Abs(Mathf.DeltaAngle(_colossusHands[mark.Hand], aim.Angle)) - 1)
                        aim = (mark.Lands, mark.Angle);
                }
            for (int hand = 0; hand < 2; hand++)
            {
                var (lands, angle) = _clockAims[hand];
                // Nothing to strike, struck and done with, or called off before it fell.
                if (_clockAttack != "arm_slam" || lands < now - 0.7f || lands > now && _clockMarks.Count == 0)
                {
                    m.RaisedFor[hand] = -1;
                    continue;
                }
                // Longer than a frame lasts: the hands on the floor have no say in it meanwhile.
                _clockAimed[hand] = now + 0.2f;
                float lain = now - m.LaidAt[hand];
                if (lands <= now || lain < ColossusLies)
                {
                    // Bouncing off the floor, and lying there; let go of at the last.
                    m.Turn[hand] = _colossusHands[hand];
                    m.Lift[hand] = ColossusLaid + 16 * Mathf.Exp(-lain * 9) * Mathf.Abs(Mathf.Sin(lain * 22)) - ColossusLaid * Mathf.Clamp01((lain - 0.5f) / 0.2f);
                    continue;
                }
                if (m.RaisedFor[hand] != angle || m.RaiseSince[hand] < m.LaidAt[hand])
                    (m.RaisedFor[hand], m.RaiseSince[hand], m.RaiseTurn[hand], m.RaiseLift[hand]) = (angle, now, m.Turn[hand], m.Lift[hand]);
                float falls = lands - HandLeaps, up = m.RaiseSince[hand];
                float whole = Mathf.Clamp01((now - up) / Mathf.Max(0.05f, falls - up)) * ColossusRaiseClicks, click = Mathf.Floor(whole);
                // Each click a little over, and back into its notch.
                float u = click > 0 && (whole - click) * (falls - up) / ColossusRaiseClicks < ColossusPastSeconds ? (click + 0.4f) / ColossusRaiseClicks : click / ColossusRaiseClicks;
                float drop = Mathf.Clamp01((now - falls) / HandLeaps);
                m.Turn[hand] = m.RaiseTurn[hand] + Mathf.DeltaAngle(m.RaiseTurn[hand], angle) * Mathf.Min(1, u);
                m.Lift[hand] = Mathf.Lerp(Mathf.LerpUnclamped(m.RaiseLift[hand], ColossusRaised, u), ColossusLaid, drop * drop);
            }
        }

        // What it is at while its beats fall: brought down in time for the next, ringing after the last, wound up again
        // between the two. False with none about.
        bool ClockStroke(ColossusPose windUp, ColossusPose blow, out ColossusPose pose, out int frame, float since = -99)
        {
            (pose, frame) = (blow, 0);
            float now = Time.time, last = -1, next = -1, each = ColossusArt.FrameSeconds(blow);
            foreach (float at in _clockStrikes)
                if (at <= now) last = at >= since ? at : last;
                else if (next < 0) next = at;
            int strike = ColossusArt.StrikeFrame(blow);
            float swing = strike * each;
            if (next > 0 && next - now <= swing)
            {
                frame = Mathf.Clamp(Mathf.FloorToInt((swing - next + now) / each), 0, strike - 1);
                return true;
            }
            if (last < 0) return false;
            frame = strike + Mathf.FloorToInt((now - last) / each);
            if (next < 0) return frame < ColossusArt.FramesOf(blow);
            float gap = next - swing - last;
            int rings = Mathf.Clamp(Mathf.FloorToInt(gap * 0.6f / each), 1, ColossusArt.RingsOf(blow));
            if (frame <= strike + rings) return true;
            float from = last + (rings + 1) * each, lasts = Mathf.Max(0.05f, next - swing - from);
            (pose, frame) = (windUp, ColossusArt.WoundFrame(windUp, (now - from) / lasts, lasts, ColossusArt.FramesOf(windUp) / 3));
            return true;
        }

        // Its beats and what it does with each: most of the time only the tick; now and then one jams and the next goes
        // through two teeth at once, or its whole body rings with it.
        bool ColossusTicks(ColossusMotion m, bool stands)
        {
            float now = Time.time;
            bool ticked = m.Tock != _clockTock || now - m.TickAt > World.ClockBeat(m.Phase) * 1.9f;
            m.Tock = _clockTock;
            if (!ticked) return false;
            m.TickAt = now;
            m.Ticks++;
            if (!stands)
            {
                m.Does = ColossusPose.Idle;
                return true;
            }
            int at = m.Stood++ % ColossusHabits;
            m.Does = m.Does == ColossusPose.Jam ? ColossusPose.Free : at == ColossusJams ? ColossusPose.Jam : at == ColossusChimes ? ColossusPose.Chime : ColossusPose.Idle;
            return true;
        }

        // The tick to come is one that jams: nothing is heard of it.
        bool ColossusSticks => _colossusMotion is ColossusMotion m && (_colossusPose == ColossusPose.Idle || _colossusPose == ColossusPose.Hurt) && m.Stood % ColossusHabits == ColossusJams;

        void ColossusStands(ColossusMotion m, Body body, out ColossusPose pose, out int frame)
        {
            float now = Time.time, s = now - m.TickAt;
            var was = (ColossusPose)m.Pose;
            if (was == ColossusPose.Broken) m.WokeAt = now;
            int woken = Mathf.FloorToInt((now - m.WokeAt) / ColossusArt.FrameSeconds(ColossusPose.Wake));
            if (woken < ColossusArt.FramesOf(ColossusPose.Wake) && (was == ColossusPose.Broken || was == ColossusPose.Wake))
            {
                (pose, frame) = (ColossusPose.Wake, woken);
                return;
            }
            if (m.Does != ColossusPose.Idle)
            {
                int does = Mathf.FloorToInt(s / ColossusArt.FrameSeconds(m.Does));
                if (m.Does == ColossusPose.Jam || does < ColossusArt.FramesOf(m.Does))
                {
                    (pose, frame) = (m.Does, does % ColossusArt.FramesOf(m.Does));
                    return;
                }
            }
            int felt = Mathf.FloorToInt(SinceFlinch(m, body, ColossusFlinchEvery) / ColossusArt.FrameSeconds(ColossusPose.Hurt));
            if (felt < ColossusArt.HurtFrames)
            {
                (pose, frame) = (ColossusPose.Hurt, felt);
                return;
            }
            pose = ColossusPose.Idle;
            const float Ticking = ColossusArt.TickFrames * ColossusArt.TickSeconds;
            if (s < Ticking) frame = Mathf.FloorToInt(s / ColossusArt.TickSeconds);
            else
            {
                float drawn = (s - Ticking) / Mathf.Max(0.1f, World.ClockBeat(m.Phase) - Ticking);
                int f = Mathf.FloorToInt(drawn * ColossusArt.DrawFrames);
                // The tick late: straining at it.
                if (f >= ColossusArt.DrawFrames) f = ColossusArt.DrawFrames - 2 + Mathf.FloorToInt(s / 0.06f) % 2;
                frame = ColossusArt.TickFrames + f;
            }
            frame = Mathf.Min(frame, ColossusArt.BeatFrames - 1) + (m.Ticks & 1) * ColossusArt.BeatFrames;
        }

        void AnimateColossus(Body body, Vec2 facing, bool dead)
        {
            var m = _colossusMotion = MotionOf<ColossusMotion>(body);
            if (dead && m.Pose >= 0) return;
            var attack = body.BossAttack;
            float now = Time.time, since = now - body.BossSince;
            m.Phase = _clockPhase = Mathf.Clamp(body.BossPhase, 1, 3);
            m.Feet = body.Feet;
            var pose = ColossusPose.Idle;
            int frame = 0;
            bool stands = false, ticked;
            if (dead) ticked = false;
            else if (Entering(body))
            {
                ticked = ColossusTicks(m, false);
                if (body.BossState == BossState.Dormant)
                {
                    pose = ColossusPose.Chained;
                    frame = Mathf.FloorToInt(now / ColossusArt.FrameSeconds(pose)) % ColossusArt.FramesOf(pose);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = ColossusPose.Enter;
                    frame = ColossusArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            else
            {
                stands = !ColossusActs(body, attack, since, ref pose, ref frame);
                ticked = ColossusTicks(m, stands);
                if (stands) ColossusStands(m, body, out pose, out frame);
            }
            _colossusPose = pose;
            _colossusFrame = frame;
            if (!dead) FollowHands(m, ticked);

            bool swings = ColossusBlows(pose) && frame <= ColossusArt.StrikeFrame(pose);
            if (swings) m.Joints = 0;
            int to = pose == ColossusPose.Idle ? ColossusArt.TickFrames - 1 : frame;
            int step = JointStep(m, (int)pose, frame, swings || ColossusRunsOn((ColossusPose)m.Pose, m.Frame, pose, frame), ColossusLeaves((ColossusPose)Mathf.Max(0, m.Pose), m.Frame), to, ColossusJoints);
            var shown = ColossusArt.PoseOf(pose, frame);
            int phase = m.Phase, code = 1300000 + ((int)pose * 128 + frame) * 4 + phase;
            string key = $"colossus/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => ColossusArt.Draw(pose, frame, phase);
            if (step > 0)
            {
                if (step == 1 && m.JointSince == now)
                    for (int hand = 0; hand < 3; hand++) (m.JointTurn[hand], m.JointLift[hand]) = (m.Turn[hand], m.Lift[hand]);
                var (from, at, into, then, joints) = ((ColossusPose)m.From, m.FromFrame, (ColossusPose)m.To, m.ToFrame, m.Joints);
                var between = shown = ColossusArt.Between(ColossusArt.PoseOf(from, at), ColossusArt.PoseOf(into, then), step / (joints + 1f));
                key = $"colossus/J/{from}/{at}/{into}/{then}/{step}of{joints}/{phase}";
                draw = () => ColossusArt.Draw(between, step, phase);
                code = JointCode(key);
            }
            PlaceArms(body, m, shown, step > 0 ? step : frame, step > 0 ? step / (m.Joints + 1f) : 1, facing.Angle * Mathf.Rad2Deg);
            if (code == body.Frame) return;
            body.Frame = code;
            var pivot = new Vector2(0.5f, ColossusArt.Floor / (float)ColossusArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Made only when a blow lands on it.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = body.Glow.flipX = false;
            body.Top = -body.Feet + ColossusArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // What it does in a fight; false while it only stands.
        bool ColossusActs(Body body, BossAttack attack, float since, ref ColossusPose pose, ref int frame)
        {
            if (body.BossState == BossState.Roar)
            {
                pose = ColossusPose.Roar;
                int frames = ColossusArt.FramesOf(pose), rise = ColossusArt.StrikeFrame(pose) + 3;
                int f = Mathf.FloorToInt(since / ColossusArt.FrameSeconds(pose));
                frame = f < rise ? f : rise + (f - rise) % (frames - rise);
                return true;
            }
            // Run down by its finisher (BossTired): sunk on its dial, letting off steam, and wound up again at the end of it.
            if (body.BossState == BossState.Groggy)
            {
                (pose, frame) = BossTired.RoyalColossus(TiredOf(body));
                return true;
            }
            if (body.BossState == BossState.Stun)
            {
                pose = ColossusPose.Broken;
                int f = Mathf.FloorToInt(since / ColossusArt.FrameSeconds(pose));
                frame = f < ColossusArt.BrokenFall ? f : ColossusArt.BrokenFall + (f - ColossusArt.BrokenFall) % (ColossusArt.FramesOf(pose) - ColossusArt.BrokenFall);
                return true;
            }
            if (body.BossState == BossState.Telegraph && attack != null)
            {
                ColossusPoses(attack, out var windUp, out var blow);
                bool own = _clockAttack == attack.Id;
                float last = -1, next = -1;
                if (own)
                    foreach (float at in _clockStrikes)
                        if (at <= Time.time) last = at;
                        else if (next < 0) next = at;
                // Its first beats falling before it is done winding up.
                if (last >= body.BossSince) return ClockStroke(windUp, blow, out pose, out frame, body.BossSince);
                float each = ColossusArt.FrameSeconds(blow), swing = ColossusArt.StrikeFrame(blow) * each;
                float whole = next > 0 ? next - body.BossSince : TelegraphOf(body, attack), left = whole - since;
                // With beats of its own it strikes when the first of them falls, however long that is.
                bool strikes = left <= swing && (next > 0 || attack.Beats.Count == 0);
                if (strikes) (pose, frame) = (blow, Mathf.Clamp(Mathf.FloorToInt((swing - left) / each), 0, Mathf.Max(0, ColossusArt.StrikeFrame(blow) - 1)));
                else (pose, frame) = (windUp, ColossusArt.WoundFrame(windUp, since / Mathf.Max(0.1f, whole - swing), whole - swing));
                return true;
            }
            if (body.BossState == BossState.Recover && attack != null)
            {
                // Each time one of its beats lands it strikes again; what lays none, once.
                ColossusPoses(attack, out var windUp, out var blow);
                if (attack.Beats.Count > 0) return ClockStroke(windUp, blow, out pose, out frame);
                (pose, frame) = (blow, ColossusArt.StrikeFrame(blow) + Mathf.FloorToInt(since / ColossusArt.FrameSeconds(blow)));
                return frame < ColossusArt.FramesOf(blow);
            }
            return _clockAttack != null && ColossusArt.PosesOf(_clockAttack, out var winds, out var going) && ClockStroke(winds, going, out pose, out frame);
        }

        static bool ColossusBlows(ColossusPose pose) => pose is ColossusPose.BellRing or ColossusPose.SlamDrop or ColossusPose.CogShoot or ColossusPose.WindTurn or ColossusPose.NoonToll or ColossusPose.StopSweep;
        static bool ColossusHabit(ColossusPose pose) => pose is ColossusPose.Idle or ColossusPose.Hurt or ColossusPose.Chime or ColossusPose.Jam or ColossusPose.Free;

        // Whether a frame follows the one before it by itself: nothing need be drawn between.
        static bool ColossusRunsOn(ColossusPose was, int last, ColossusPose pose, int frame)
        {
            if (was < 0) return true;
            if (pose == was) return frame >= last || pose is ColossusPose.Idle or ColossusPose.Jam or ColossusPose.Roar or ColossusPose.Broken or ColossusPose.Chained || ColossusArt.HoldOf(pose) is int hold && hold > 0 && frame >= ColossusArt.FramesOf(pose) - hold;
            bool rests = ColossusHabit(pose) && frame < ColossusArt.TickFrames || pose == ColossusPose.Idle;
            // Its habits begin where it stands, and what brings it back to rest ends there.
            if (ColossusHabit(was)) return ColossusHabit(pose) || pose == ColossusPose.Enter;
            bool done = last >= ColossusArt.FramesOf(was) - 2;
            return rests && done && (ColossusBlows(was) || was == ColossusPose.Enter || was == ColossusPose.Wake) || pose == ColossusPose.Enter && was == ColossusPose.Chained || pose == ColossusPose.Wake && was == ColossusPose.Broken && frame == 0 && last < ColossusArt.BrokenFall;
        }

        static readonly System.Func<int, int, int, int, int> ColossusJoints = (from, at, to, then) => ColossusArt.JointsBetween((ColossusPose)from, at, (ColossusPose)to, then);

        // The frame a pose is left from: few of one that goes round and round, so there are not too many pictures to keep.
        static int ColossusLeaves(ColossusPose pose, int frame) => pose switch
        {
            ColossusPose.Idle or ColossusPose.Hurt or ColossusPose.Jam or ColossusPose.Chime or ColossusPose.Free => ColossusArt.TickFrames - 1,
            ColossusPose.Broken when frame >= ColossusArt.BrokenFall => ColossusArt.BrokenFall + (frame - ColossusArt.BrokenFall) / 6 * 6,
            ColossusPose.Roar when frame >= ColossusArt.StrikeFrame(pose) + 3 => ColossusArt.StrikeFrame(pose) + 3,
            ColossusPose.Chained => 0,
            _ => frame / 2 * 2,
        };

        // The three arms at their shoulders, before or behind the body as they point. way: how far it is into the pose from the
        // one before (1 all the way).
        void PlaceArms(Body body, ColossusMotion m, ColossusArt.Pose pose, int frame, float way, float facing)
        {
            if (_colossusBody != body || _colossusArms[0] == null)
            {
                _colossusBody = body;
                for (int hand = 0; hand < 3; hand++) _colossusArms[hand] = Renderer(body.Shape.transform, "Colossus arm", null, Color.white);
            }
            float now = Time.time;
            bool slams = _colossusPose is ColossusPose.SlamRaise or ColossusPose.SlamDrop;
            for (int hand = 0; hand < 3; hand++)
            {
                if (hand == 2 || now >= _clockAimed[hand])
                {
                    // Both arms go up and down by their own numbers in the slam (AimArms), whatever the pose has one do.
                    var reach = hand == 2 || slams ? default : hand == 0 ? pose.Left : pose.Right;
                    float at = _colossusHands[hand];
                    if (hand < 2 && now - m.SteppedAt[hand] < ColossusPastSeconds) at += m.StepWay[hand] * ColossusPast;
                    float apart = reach.Own > 0 ? Mathf.DeltaAngle(at, reach.Aimed ? reach.Turn + facing : reach.Turn) : 0;
                    if (m.Held[hand] && reach.Own > 0) apart = m.Apart[hand] + Mathf.DeltaAngle(m.Apart[hand], apart);
                    (m.Held[hand], m.Apart[hand]) = (reach.Own > 0, apart);
                    float turn = at + apart * reach.Own, lift = reach.Lift * (reach.Own > 0 ? reach.Own : 1);
                    // From where they were drawn as it left what it was at.
                    if (way < 1 && hand < 2) (turn, lift) = (m.JointTurn[hand] + Mathf.DeltaAngle(m.JointTurn[hand], turn) * way, Mathf.Lerp(m.JointLift[hand], lift, way));
                    (m.Turn[hand], m.Lift[hand]) = (Mathf.Repeat(turn, 360), lift);
                }
                var arm = _colossusArms[hand];
                arm.enabled = body.Shape.enabled && (hand < 2 || m.Phase >= 3);
                if (!arm.enabled) continue;
                DrawColossusArm(arm, hand, m.Turn[hand], m.Lift[hand], hand < 2 && ColossusArt.Hot(pose), ColossusArt.Shoulder(pose, frame, hand), 0, body.Shape);
            }
        }

        // One arm at its shoulder (dots from the feet, which are so far under the picture it hangs on), before or behind it.
        void DrawColossusArm(SpriteRenderer arm, int hand, float turns, float lifts, bool hot, (int X, int Y) shoulder, float feet, SpriteRenderer body)
        {
            var (turn, lift) = ColossusArt.Bins(new ColossusArt.Reach { Lift = lifts }, turns, 0);
            // Raised it only passes through, so by every other step: a drawing once made is kept for good.
            if (lift != 0) (turn, lift) = ((turn + 1) / 2 * 2 % ColossusArt.Turns, lift > 0 ? (lift + 1) / 2 * 2 : -(1 - lift) / 2 * 2);
            arm.sprite = Sprites.Centered($"colossus/arm/{hand}/{turn}/{lift}/{(hot ? 1 : 0)}", () => ColossusArt.Arm(hand, turn, lift, hot));
            arm.transform.localPosition = new Vector3(shoulder.X / (float)Sprites.PixelsPerUnit, shoulder.Y / (float)Sprites.PixelsPerUnit - feet, 0);
            arm.color = body.color;
            arm.sortingOrder = body.sortingOrder + (hand < 2 && ColossusArt.InFront(turn, lift) ? 1 : -1);
        }

        // ---- Its fall: the spring gone, it runs away backwards; ticks on, slower and slower; hangs on the last tooth, shaking,
        // and lets go: its arms drop to six o'clock and swing there, and its eyes go out. ----

        const float ColossusFallLie = 1.2f;
        const float ColossusFallFade = 1f;

        readonly SpriteRenderer[] _fallenArms = new SpriteRenderer[3];
        readonly float[] _fallenFrom = new float[3], _fallenLift = new float[3];
        float _fallenFeet;
        int _fallenPhase, _fallenTicks;
        (ColossusPose Pose, int Frame) _fallenAt;

        void ColossusFalls(Vector3 at)
        {
            var m = _colossusMotion ?? new ColossusMotion();
            _fallenFeet = m.Feet;
            _fallenPhase = m.Phase;
            _fallenTicks = 0;
            _fallenAt = m.Pose < 0 ? (ColossusPose.Idle, 0) : ((ColossusPose)m.Pose, m.Frame);
            // Where its middle was, with its feet as far under it as before (the pivot): the floor under it does not jump.
            var renderer = Renderer(_root.transform, "Fallen colossus", null, Color.white);
            renderer.transform.localPosition = at;
            at -= new Vector3(0, _fallenFeet, 0);
            renderer.sortingOrder = FootOrder(at.y);
            for (int hand = 0; hand < 3; hand++)
            {
                _fallenArms[hand] = Renderer(renderer.transform, "Fallen colossus arm", null, Color.white);
                (_fallenFrom[hand], _fallenLift[hand]) = (m.Turn[hand], m.Lift[hand]);
            }
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, Colossus = true });
            if (_colossusBody != null) _bossMotions.Remove(_colossusBody.EntityId);
            _colossusMotion = null;
            Hear(Sound.ColossusFall, at, 1);
            HearRoar(ColossusId, at, 0.8f);
            AddFlash(at + new Vector3(0, 2.4f, 0), 2.4f, ColossusBright, FlashKind.Impact);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            ScreenFlash(Faded(ColossusBright, 0.3f), 0.18f);
        }

        // Where an arm is so long into its end.
        (float Turn, float Lift) FallenArm(int hand, float age)
        {
            float first = ColossusArt.LastTicks[0], from = _fallenFrom[hand], way = _clockWay;
            float jolt = Mathf.FloorToInt(age / 0.05f) % 2 == 0 ? ColossusPast : 0;
            if (age < ColossusArt.RunsBack) return (from + jolt * way, _fallenLift[hand]);
            // Whirled back the way it came.
            float back = Mathf.Clamp01((age - ColossusArt.RunsBack) / (first - ColossusArt.RunsBack)), whirl = back * (2 - back);
            float turn = from - way * (hand == 0 ? 210 : hand == 1 ? 480 : 300) * whirl, lift = _fallenLift[hand] * (1 - back);
            if (age < first) return (turn, lift);
            foreach (float tick in ColossusArt.LastTicks)
                if (age >= tick) turn += way * (ColossusTooth + (age - tick < ColossusPastSeconds ? ColossusPast : 0));
            if (age < ColossusArt.LetsGo) return (turn + (age - ColossusArt.LastTicks[ColossusArt.LastTicks.Length - 1] > 0.12f ? jolt * way : 0), lift);
            // Let go: down to six o'clock, and past it, and back.
            float s = age - ColossusArt.LetsGo;
            return (270 + Mathf.DeltaAngle(270, turn) * Mathf.Exp(-s * 2.2f) * Mathf.Cos(s * Mathf.PI * 2 / (hand == 0 ? 0.95f : 1.15f)), -30 * Mathf.Clamp01(s / 0.25f));
        }

        // One frame of its fall; false once gone.
        bool UpdateColossusFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            float down = ColossusArt.LengthOf(ColossusPose.Die);
            if (age > down + ColossusFallLie + ColossusFallFade)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            var at = fall.Renderer.transform.localPosition - new Vector3(0, _fallenFeet, 0);
            var heart = at + new Vector3(0, 1.9f, 0);
            int frame = Mathf.Min(ColossusArt.FramesOf(ColossusPose.Die) - 1, Mathf.FloorToInt(age / ColossusArt.DieFrame));
            fall.Renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((age - down - ColossusFallLie) / ColossusFallFade));
            var pivot = new Vector2(0.5f, (ColossusArt.Floor + _fallenFeet * Sprites.PixelsPerUnit) / ColossusArt.Height);
            // Out of whatever it was doing in its first frames.
            const int Into = 3;
            var pose = ColossusArt.PoseOf(ColossusPose.Die, frame);
            int phase = _fallenPhase;
            if (frame < Into)
            {
                var (last, held) = _fallenAt;
                var from = pose = ColossusArt.Between(ColossusArt.PoseOf(last, held), pose, (frame + 1f) / (Into + 1));
                fall.Renderer.sprite = Sprites.Get($"colossus/J/{last}/{held}/Die/{frame}/{phase}", () => ColossusArt.Draw(from, frame, phase), pivot);
            }
            else fall.Renderer.sprite = Sprites.Get($"colossus/fall/{frame}/{phase}", () => ColossusArt.Draw(ColossusPose.Die, frame, phase), pivot);
            for (int hand = 0; hand < 3; hand++)
            {
                if (_fallenArms[hand] == null) continue;
                _fallenArms[hand].enabled = hand < 2 || phase >= 3;
                var (turn, lift) = FallenArm(hand, age);
                DrawColossusArm(_fallenArms[hand], hand, turn, lift, hand < 2 && ColossusArt.Hot(pose), ColossusArt.Shoulder(pose, frame, hand), _fallenFeet, fall.Renderer);
            }
            while (_fallenTicks < ColossusArt.LastTicks.Length && age >= ColossusArt.LastTicks[_fallenTicks])
            {
                Hear(_fallenTicks % 2 == 0 ? Sound.ColossusTick : Sound.ColossusTock, at, 0.8f - 0.1f * _fallenTicks);
                Chips(heart, Vector3.up, FxRamp.Gold, 5 - _fallenTicks, 22, 120);
                _fallenTicks++;
            }
            if (frame != fall.Frame)
            {
                int last = fall.Frame, lands = ColossusArt.DieLands;
                fall.Frame = frame;
                if (age < ColossusArt.LastTicks[0]) Chips(heart + (Vector3)(Random.insideUnitCircle * 1.4f), Vector3.up, frame % 2 == 0 ? FxRamp.Steel : FxRamp.Gold, 3, 26, 160);
                if (age < ColossusArt.LetsGo && frame % 2 == 0) Chips(at + new Vector3(frame % 4 == 0 ? -1.9f : 1.9f, 3, 0), Vector3.up, FxRamp.Mist, 2, 24, 40);
                if (last < lands && frame >= lands)
                {
                    Hear(Sound.ColossusSlam, at, 0.8f);
                    Cracks(at, 3, 6);
                    AddFlash(at, 3, ColossusGold, FlashKind.Ring);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
                }
            }
            // Its core, shaking still, throws its sparks all to one side: something calls it.
            else if (age > down && age < down + ColossusFallLie && Random.value < Time.deltaTime * 14)
                Chips(heart + new Vector3(-0.4f, 0, 0), new Vector3(-1, 0.25f, 0), FxRamp.Cold, 1, 30, 12);
            return true;
        }
    }
}
