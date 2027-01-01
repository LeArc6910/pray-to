using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The antlion of the sand cave (2026-11-27, Docs/Bosses.md 개미귀신): the second boss, a pit-trap larva. Every
    // attack has its own wind-up of the whole body (the jaws spread wide before a bite, the head shoved into the sand
    // before it is flicked out, turning round and round as it rakes the sand into a whirl, gone under before the pit
    // gives way), the blow lands as the mark fills, and after a bite the jaws stay clamped in the sand a moment, the
    // opening to hit back. It does not walk (2026-12-24, Docs/BossPersonality.md): it lies in its pit with only its
    // jaws and back showing, goes under, and comes up at another side of it. ----
    sealed partial class WorldView
    {
        static readonly Color SandColor = new Color(0.86f, 0.68f, 0.42f);
        static readonly Color SandDarkColor = new Color(0.55f, 0.4f, 0.25f);

        // How long a chasing mound's boss takes to go under before the mound runs (R3).
        const float MoundDive = 0.3f;

        // Which blow follows each of its attacks (by the attack's id, boss_attacks.csv; an attack it does not know by
        // name by its shape).
        static AntlionPose AntlionBlowOf(BossAttack attack) => attack.Id switch
        {
            "bite" => AntlionPose.Snap,
            "sand_jet" => AntlionPose.Flick,
            "pit" => AntlionPose.Toss,
            "sand_trail" => AntlionPose.Gouge,
            "quicksand" or "sand_fountain" or "mound" => AntlionPose.Churn,
            "sandstorm" => AntlionPose.Crash,
            "sand_cross" => AntlionPose.Clap,
            "sinkholes" or "maw" or "swallow" => AntlionPose.Erupt,
            "drag_bite" => AntlionPose.Snap,
            _ => attack.Shape switch
            {
                AttackShape.Cone => AntlionPose.Snap,
                AttackShape.Line => AntlionPose.Flick,
                AttackShape.Trail => AntlionPose.Gouge,
                AttackShape.Ring or AttackShape.Spiral or AttackShape.Burst => AntlionPose.Churn,
                AttackShape.Cross => AntlionPose.Clap,
                _ => AntlionPose.Toss,
            },
        };

        // When it was last seen under the sand, so that it comes up out of it; and whether it was, so its going is heard.
        float _antlionDug = -10;
        bool _antlionUnder;

        // Whether it is under for the opening of an attack: going round beneath the humps, or down in the pit while the
        // sand runs in over it. Until the first beat of another kind shows.
        static bool AntlionLiesUnder(Body body, BossAttack attack, float since)
        {
            if (body.BossState != BossState.Telegraph || attack == null || attack.Id != "mound" && attack.Id != "swallow") return false;
            foreach (var beat in attack.Beats)
                if (beat.InPhase(body.BossPhase) && !(AntlionArt.BeatName(beat.Id) is "hump" or "tongue" or "slough")) return since < beat.At;
            return true;
        }

        // What it was doing a frame ago (Docs/BossMotion.md).
        sealed class AntlionMotion : AfterMotion
        {
            public int Phase = 1;
            public float StruckAt = -99, SteppedAt = -99, Feet, Slid;
            // The nearest of them: how far off it was last, and how fast it is getting away (tiles a second, evened out).
            public float Near = -1, Flees;
            // Creeping after it where it lies, and since how many seconds.
            public bool Creeps;
            public float Crept;
            // The blow felt last: when, and whether it came from its left.
            public float FeltAt = -99;
            public bool OnLeft;
            // Since when it goes down or lies under the sand (below 0: it does not), how long the going takes, whether it
            // is down, and when it last was.
            public float UnderSince = -1, GoesDown;
            public bool Down;
            public float DugAt = -99;
            // When it last went round with the sand: whatever comes next it does the way it has come to face.
            public float ChurnedAt = -99;
        }

        // How long it takes to slip under on its way across its pit, and how long after it has come to a stop it lies there.
        const float SlipsUnder = 0.2f, LiesStill = 0.3f;

        // The few frames of a pose that others are gone to and from, so that there are not too many pictures between.
        static int AntlionLeaves(AntlionPose pose, int frame) => pose switch
        {
            AntlionPose.Burrow => 0,
            // Out of the middle of flicking sand from its head, its tail is still up.
            AntlionPose.Idle => AntlionArt.Flicks(frame) ? frame / 4 * 4 : 0,
            AntlionPose.Shuffle => frame % AntlionArt.TurnWay <= AntlionArt.TurnTreads ? frame - frame % AntlionArt.TurnWay % 2 : frame - frame % AntlionArt.TurnWay + AntlionArt.TurnWay - 1,
            AntlionPose.Broken when frame >= AntlionArt.BrokenFall && frame < AntlionArt.BrokenFall + AntlionArt.BrokenHold => AntlionArt.BrokenFall,
            AntlionPose.Walk or AntlionPose.Dive or AntlionPose.Die or AntlionPose.Flinch => frame / 3 * 3,
            _ when AntlionArt.WindsUp(pose) && frame < AntlionArt.FramesOf(pose) - 2 => frame / 3 * 3,
            _ => frame,
        };

        // The frame between its last pose and this one to draw, if any. held: a blow falling, drawn as it is. soon: the
        // frame the pose will have come to meanwhile, and room: how many there is time for.
        static int AntlionJoint(AntlionMotion m, AntlionPose pose, int frame, bool held, int soon, int room)
        {
            if (held) m.Joints = 0;
            var last = m.Pose < 0 ? pose : (AntlionPose)m.Pose;
            // What it does lying at rest follows on by itself: each of them begins and ends as it lies. Out of the middle of a
            // step or of drawing back it has to come first; but a blow is felt at once.
            bool still = last == AntlionPose.Idle && !AntlionArt.Flicks(m.Frame) || last == AntlionPose.Shuffle && m.Frame % AntlionArt.TurnWay > AntlionArt.TurnTreads
                || last == AntlionPose.Walk && m.Frame >= AntlionArt.WalkSets + AntlionArt.WalkCycle || last == AntlionPose.Flinch && m.Frame % AntlionArt.FlinchFrames >= AntlionArt.FlinchFrames - 2;
            bool runsOn = held
                || still && (pose == AntlionPose.Idle || pose == AntlionPose.Shuffle || pose == AntlionPose.Walk)
                || pose == AntlionPose.Flinch && (still || last == AntlionPose.Idle || last == AntlionPose.Walk || last == AntlionPose.Shuffle)
                || last == pose && (AntlionArt.GoesRound(pose) || frame >= m.Frame || AntlionArt.WindsUp(pose) && frame >= AntlionArt.FramesOf(pose) - 2 || pose == AntlionPose.Roar || pose == AntlionPose.Broken && frame >= AntlionArt.BrokenFall && m.Frame < AntlionArt.BrokenFall + AntlionArt.BrokenHold)
                || last == AntlionPose.Dive && pose == AntlionPose.Burrow && m.Frame >= 9 || last == AntlionPose.Burrow && pose == AntlionPose.Emerge && frame < 2;
            int step = JointStep(m, (int)pose, frame, runsOn, m.Pose < 0 ? 0 : AntlionLeaves(last, m.Frame), AntlionLeaves(pose, soon), AntlionArt.JointsBetween);
            if (!runsOn && m.Joints > room) m.Joints = room;
            return m.Joints == 0 ? 0 : step;
        }

        // Down under the sand, head first and in so many seconds, and then running beneath it.
        void AntlionGoesUnder(AntlionMotion m, float seconds, ref AntlionPose pose, ref int frame)
        {
            if (m.UnderSince < 0) (m.UnderSince, m.GoesDown, m.Down) = (Time.time, seconds, false);
            int gone = Mathf.FloorToInt((Time.time - m.UnderSince) / m.GoesDown * AntlionArt.FramesOf(AntlionPose.Dive));
            if (gone >= AntlionArt.FramesOf(AntlionPose.Dive)) m.Down = true;
            (pose, frame) = m.Down
                ? (AntlionPose.Burrow, Mathf.FloorToInt(m.Slid * 3 + Time.time * 5) % AntlionArt.FramesOf(AntlionPose.Burrow))
                : (AntlionPose.Dive, Mathf.Max(0, gone));
            // Half in, it has to come up out of it again.
            if (gone >= 6) m.DugAt = Time.time;
            _antlionDug = Time.time;
        }

        // How long one view takes it, turning its weight where it lies; a frame of its creeping; and how often at most a blow
        // rocks it.
        const float AntlionTurns = 0.085f, AntlionCreep = 0.07f, AntlionFlinchEvery = 1.2f;

        // The nearest of them to it, seen from its middle.
        Vector2 AntlionNearest(Body body)
        {
            Vector2 nearest = _self.Position - body.Position;
            foreach (var other in _others.Values)
                if (other.Kind == BodyKind.Player && ((Vector2)(other.Position - body.Position)).sqrMagnitude < nearest.sqrMagnitude) nearest = other.Position - body.Position;
            return nearest;
        }

        // Whether it creeps, and how long it has: it never leaves its pit, but while the nearest of them gets away from it, it
        // claws after them against the sand that runs down under it, and gets nowhere (only the picture: where it lies is the
        // host's). Once they stop it goes on to where a hind leg is left behind, and stands from there.
        static bool AntlionCreeps(AntlionMotion m, float away, bool may)
        {
            float gone = m.Near < 0 ? 0 : (away - m.Near) / Mathf.Max(0.001f, Time.deltaTime);
            m.Near = away;
            // One put down somewhere else has not run.
            if (Mathf.Abs(gone) < 30) m.Flees = Mathf.Lerp(m.Flees, gone, 1 - Mathf.Exp(-Time.deltaTime / 0.1f));
            if (!may) return m.Creeps = false;
            if (!m.Creeps)
            {
                if (m.Flees > 1.2f && away < 12) (m.Creeps, m.Crept) = (true, 0);
                return m.Creeps;
            }
            m.Crept += Time.deltaTime;
            int round = Mathf.FloorToInt(m.Crept / AntlionCreep) - AntlionArt.WalkSets;
            return m.Creeps = m.Flees > 0.5f && away < 13 || round < 0 || round % (AntlionArt.WalkCycle / 2) > 1;
        }

        // The frame of a blow so many seconds after its first, each frame for its own time; -1 past its end.
        static int AntlionBlowFrame(AntlionPose blow, float seconds)
        {
            for (int f = 0; f < AntlionArt.FramesOf(blow); f++)
            {
                seconds -= AntlionArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        // Its pose from what it is doing. A wind-up runs through its telegraph, and the blow's lunge frames fill the
        // moment before it lands; after it, each frame of the blow for its own time, then rest.
        void AnimateAntlion(Body body, Vec2 facing, bool dead, bool moving)
        {
            var m = MotionOf<AntlionMotion>(body);
            m.Feet = body.Feet;
            // The fall is drawn on its own (AntlionFalls), from the picture it had.
            if (dead && m.Shown >= 0)
            {
                _bossesFelled.Add(body.EntityId);
                if (body.Frame >= 0) return;
            }
            TrackAntlionStrokes(facing);
            var attack = body.BossAttack;
            // Its shadow under the middle of its body, where the sand closes over it as it goes under (2026-11-29).
            body.Shadow.transform.localPosition = new Vector3(0, -body.Feet + (1f + AntlionArt.ShadowRise) / Sprites.PixelsPerUnit, 0);
            float since = Time.time - body.BossSince;
            int sector = Steady(m, facing);
            var pose = AntlionPose.Idle;
            int frame = 0;
            body.Shape.color = Color.white;
            if (moving)
            {
                m.Slid += Vector3.Distance(body.Position, body.LastPosition);
                m.MovedAt = Time.time;
            }
            int Through(AntlionPose p, float progress) => AntlionArt.WindsUp(p) ? AntlionArt.WindFrame(p, progress, Time.time) : Mathf.Clamp(Mathf.FloorToInt(progress * AntlionArt.FramesOf(p)), 0, AntlionArt.FramesOf(p) - 1);
            bool winding = body.BossState == BossState.Telegraph && attack != null;
            // Gone under, to come up at another side of its pit: only the sand over its back is seen to go. It lies there a
            // moment after it has stopped, unless there is a blow to come up for.
            bool crosses = (body.BossState == BossState.Approach || body.BossState == BossState.Recover) && (moving || m.UnderSince >= 0 && Time.time - m.MovedAt < LiesStill)
                // The mound it heaps up as it goes along is all there is to see of it.
                || attack != null && attack.Id == "mound" && m.UnderSince >= 0 && (_antlionStrokes.Find(s => s.Lands > Time.time) is AntlionStroke coming ? coming.Blow == AntlionPose.Churn || coming.Lands - Time.time > 0.6f : Time.time - m.MovedAt < 0.7f);
            bool beneath = false, byStroke = false, aims = false;
            if (dead)
            {
            }
            else if (Entering(body))
            {
                // Buried at the bottom of its pit, the jaw tips showing; woken, it flicks sand out and bursts up.
                pose = AntlionPose.Enter;
                frame = body.BossState == BossState.Dormant ? 0 : AntlionArt.EnterFrameAt((Time.time - body.BossSince) / body.EnterSeconds, body.EntersAgain);
                body.EnterFrame = body.BossState == BossState.Dormant ? -1 : frame;
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.Antlion(TiredOf(body));
            else if (body.BossState == BossState.Roar || winding && attack.Shape == AttackShape.Summon)
            {
                // The jaws thrown high and wide, then shaking there.
                pose = AntlionPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < AntlionArt.RoarRise ? rise : AntlionArt.RoarRise + Mathf.FloorToInt(Time.time * 10) % 4;
            }
            else if (body.BossState == BossState.Stun)
            {
                // Its finisher broken (World.Ultimate.cs): thrown out on the sand, the jaws slack.
                pose = AntlionPose.Broken;
                int fell = Mathf.FloorToInt(since / AntlionArt.BrokenSeconds);
                float rises = GetsUp(body, since, AntlionArt.RiseSeconds, body.BossTook?.Id == "swallow" ? World.SwallowBrokenSeconds : body.BossTook?.Id == "maw" ? World.MawBrokenSeconds : 0);
                // At the end of it the feet are drawn in, and the forelegs push the head up again.
                if (rises >= 0) frame = AntlionArt.BrokenFall + AntlionArt.BrokenHold + Mathf.Min(AntlionArt.BrokenRise - 1, Mathf.FloorToInt(rises * AntlionArt.BrokenRise));
                else frame = fell < AntlionArt.BrokenFall ? fell : AntlionArt.BrokenFall + Mathf.FloorToInt((since - AntlionArt.BrokenFall * AntlionArt.BrokenSeconds) * 6) % AntlionArt.BrokenHold;
            }
            else if (AntlionLiesUnder(body, attack, since) || winding && attack.Chases)
            {
                // R3: under the sand at once, then a mound runs after its target (and sits still once it stops).
                beneath = true;
                AntlionGoesUnder(m, MoundDive, ref pose, ref frame);
            }
            else if (body.BossState == BossState.Charge || crosses)
            {
                beneath = true;
                AntlionGoesUnder(m, SlipsUnder, ref pose, ref frame);
            }
            else if (AntlionComesUp(m, body, attack, since) is int up && up >= 0)
            {
                (pose, frame) = (AntlionPose.Emerge, up);
            }
            else if (AntlionFreeToStrike(body, attack, since) && AntlionStrokePose(ref sector, ref pose, ref frame, out aims))
            {
                // On the beats of an attack of many blows (WorldView.AntlionSand.cs).
                byStroke = true;
            }
            else if (moving && body.BossState == BossState.Dormant)
            {
                // Six legs scuttling, about two steps a tile.
                pose = AntlionPose.Walk;
                frame = AntlionArt.WalkSets + Mathf.FloorToInt(body.Walked * 10) % AntlionArt.WalkCycle;
            }
            else if (winding)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                if (attack.Shape == AttackShape.Charge) (pose, frame) = (AntlionPose.Dive, Through(AntlionPose.Dive, progress));
                else
                {
                    var blow = AntlionBlowOf(attack);
                    var windUp = AntlionArt.WindUpOf(blow);
                    int strike = AntlionArt.StrikeFrame(blow);
                    float swing = strike * AntlionArt.FrameSeconds(blow, 0);
                    float wound = 1 - Mathf.Min(0.5f, swing / TelegraphOf(body, attack));
                    if (progress < wound) (pose, frame) = (windUp, Through(windUp, progress / wound));
                    else
                    {
                        int f = AntlionBlowFrame(blow, (progress - wound) * TelegraphOf(body, attack));
                        (pose, frame) = (blow, f < 0 ? strike - 1 : Mathf.Min(strike - 1, f));
                    }
                }
            }
            else if (body.BossState == BossState.Recover && attack != null)
            {
                // From the strike on, each frame for its own time.
                var blow = AntlionBlowOf(attack);
                if (attack.Shape != AttackShape.Summon && attack.Shape != AttackShape.Charge && !attack.Chases)
                {
                    float left = since;
                    for (int k = AntlionArt.StrikeFrame(blow); k < AntlionArt.FramesOf(blow); k++)
                    {
                        left -= AntlionArt.FrameSeconds(blow, k);
                        if (left >= 0) continue;
                        (pose, frame) = (blow, k);
                        break;
                    }
                }
            }
            if (!beneath) (m.UnderSince, m.Down) = (-1, false);
            int strikes = AntlionArt.StrikeFrame(pose);
            bool blows = strikes > 0, struck = blows && frame >= strikes;
            if (struck && (m.Pose != (int)pose || m.Frame < strikes)) m.StruckAt = Time.time;

            // Churning the sand it turns round and round with it, the way the sand goes; else round to where it means to
            // face a view at a time, at once where a blow is falling, and out of sight under the sand.
            bool turning = false;
            bool round = attack != null && (attack.Shape == AttackShape.Spiral || attack.Shape == AttackShape.Beats) && pose == AntlionPose.Churn && frame < AntlionArt.FramesOf(pose) - 6;
            if (dead) sector = Mathf.Max(0, m.Shown);
            else if (body.BossState == BossState.Dormant || pose == AntlionPose.Enter || m.Shown < 0) m.Shown = sector;
            else if (round)
            {
                if (Time.time >= m.TurnsOn) (m.Shown, m.TurnsOn) = ((m.Shown + (attack.Shape == AttackShape.Spiral ? 1 : _sandSide) + 8) % 8, Time.time + (attack.Shape == AttackShape.Spiral ? 0.07f : 0.11f));
                sector = m.Shown;
                m.ChurnedAt = Time.time;
            }
            else if (byStroke && !aims && Time.time - m.ChurnedAt < 2) (sector, m.TurningSince) = (m.Shown, -1);
            else
            {
                int was = m.Shown;
                if (pose == AntlionPose.Idle) turning = TurnsHeadFirst(m, sector);
                sector = TurnTo(m, sector, blows || beneath ? 0 : 1);
                // Heavy, where it has nothing to hurry for.
                if (turning && sector != was) m.TurnsOn = Time.time + AntlionTurns;
            }
            if (pose == AntlionPose.Idle && !dead) AntlionRests(m, body, sector, turning, ref pose, ref frame);

            var (view, turned) = BossSectors[sector];
            // Only its last phase is drawn any different (its jaws bloody).
            int phase = m.Phase = body.BossPhase >= 3 ? 3 : 1;
            // A blow right after another is gone to straight from it, with no swing of its own.
            bool hurried = blows && frame == strikes - 1 && (m.Pose != (int)pose || m.Joints > 0 && m.To == (int)pose);
            bool begins = frame == 0 && blows && m.Pose != (int)pose;
            int soon = frame, room = 5;
            if (m.Pose != (int)pose)
            {
                if (byStroke)
                {
                    room = 0;
                    for (int n = 1; n <= 5 && AntlionArt.StrokeFrame(_antlionStrokes, Time.time + n * JointSeconds, out var next, out int at, out _) && next == pose && (struck || !blows || at < strikes); n++) (soon, room) = (at, n);
                }
                else if (AntlionArt.WindsUp(pose)) soon = Mathf.Min(frame + 3, AntlionArt.FramesOf(pose) - 3);
                else if (pose == AntlionPose.Broken && frame < AntlionArt.BrokenFall) soon = m.Pose == (int)AntlionPose.Idle ? 1 : 3;
                else if (pose == AntlionPose.Dive) (soon, room) = (Mathf.Min(frame + 4, AntlionArt.FramesOf(pose) - 1), 3);
            }
            int step = dead ? 0 : AntlionJoint(m, pose, frame, blows && !struck && !hurried && pose != AntlionPose.Emerge || pose == AntlionPose.Enter, soon % AntlionArt.FramesOf(pose), room);
            var (from, fromFrame, to, toFrame, joints) = ((AntlionPose)m.From, m.FromFrame, (AntlionPose)m.To, m.ToFrame, m.Joints);
            string key = step > 0 ? $"antlion/{view}/J/{from}/{fromFrame}/{to}/{toFrame}/{step}of{joints}/{phase}" : $"antlion/{view}/{pose}/{frame}/{phase}";
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0) : 700000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            // The lunge begins: a hiss of sand.
            if (begins && pose != AntlionPose.Enter) Hear(Sound.Dig, body.Position, 0.7f);
            if (code == body.Frame) return;
            body.Frame = code;
            System.Func<PixelImage> draw = () => step > 0 ? AntlionArt.DrawJoint(view, from, fromFrame, to, toFrame, step, joints, phase) : AntlionArt.Draw(view, pose, frame, phase);
            body.Shape.sprite = Sprites.Get(key, draw, AntlionPivot);
            // Its white picture waits until a flash shows it (WhiteOf): most of its many frames are never struck.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), AntlionPivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + AntlionArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // Lying at rest: turning where it lies, a blow felt, the last of the turn, creeping after whoever gets away and standing
        // again from that, or lying in wait.
        void AntlionRests(AntlionMotion m, Body body, int sector, bool turning, ref AntlionPose pose, ref int frame)
        {
            bool mirrored = BossSectors[sector].Left, dormant = body.BossState == BossState.Dormant;
            var to = AntlionNearest(body);
            float settled = SinceTurn(m, turning);
            // Every so often; one on top of another throws it back again.
            float felt = dormant ? 99 : SinceBlow(m, body, AntlionFlinchEvery, AntlionArt.FlinchHeld, AntlionArt.FlinchSeconds);
            if (felt < AntlionArt.FlinchSeconds && m.FlinchAt - m.FeltAt > AntlionArt.FlinchSeconds)
            {
                // Away from the side the nearest of them stands on; from straight ahead, the one side and then the other.
                float aim = sector * Mathf.PI / 4, left = (Mathf.Cos(aim) * to.y - Mathf.Sin(aim) * to.x) / Mathf.Max(0.1f, to.magnitude);
                (m.FeltAt, m.OnLeft) = (m.FlinchAt, Mathf.Abs(left) < 0.15f ? !m.OnLeft : left > 0);
            }
            bool creeps = AntlionCreeps(m, to.magnitude, !dormant && settled > 0 && felt >= AntlionArt.FlinchSeconds);
            if (creeps) m.Ran = m.Crept;
            float halted = SinceHalt(m, creeps);
            if (settled <= 0)
            {
                // The head, then the legs of the outer side carried round one after another. Which way, as its picture is drawn.
                pose = AntlionPose.Shuffle;
                int from = (mirrored ? -m.Way : m.Way) > 0 ? 0 : AntlionArt.TurnWay;
                bool on = m.Pose == (int)pose && m.Frame % AntlionArt.TurnWay <= AntlionArt.TurnTreads;
                int tread = on ? m.Frame % AntlionArt.TurnWay : 0;
                if (!on) m.SteppedAt = Time.time;
                else if (Time.time - m.SteppedAt >= (tread == 0 ? HeadFirst : AntlionTurns / 2)) (tread, m.SteppedAt) = (1 + tread % AntlionArt.TurnTreads, Time.time);
                frame = from + tread;
            }
            else if (felt < AntlionArt.FlinchSeconds) (pose, frame) = (AntlionPose.Flinch, AntlionArt.FlinchAt(felt) + (m.OnLeft != mirrored ? 0 : AntlionArt.FlinchFrames));
            else if (settled < AntlionArt.TurnSettles * AntlionArt.SettleSeconds)
                (pose, frame) = (AntlionPose.Shuffle, ((mirrored ? -m.Way : m.Way) > 0 ? 0 : AntlionArt.TurnWay) + 1 + AntlionArt.TurnTreads + Mathf.FloorToInt(settled / AntlionArt.SettleSeconds));
            else if (creeps || halted < AntlionArt.HaltFrames * AntlionArt.HaltSeconds)
            {
                pose = AntlionPose.Walk;
                int crept = Mathf.FloorToInt(m.HaltedRan / AntlionCreep);
                if (creeps) frame = crept < AntlionArt.WalkSets ? crept : AntlionArt.WalkSets + (crept - AntlionArt.WalkSets) % AntlionArt.WalkCycle;
                else
                {
                    // Its left hind leg is the one behind at the start of a round, its right one half way through it.
                    int behind = (crept - AntlionArt.WalkSets + AntlionArt.WalkCycle + AntlionArt.WalkCycle / 4) % AntlionArt.WalkCycle / (AntlionArt.WalkCycle / 2);
                    frame = AntlionArt.WalkSets + AntlionArt.WalkCycle + behind * AntlionArt.HaltFrames + Mathf.FloorToInt(halted / AntlionArt.HaltSeconds);
                }
            }
            else frame = AntlionArt.WaitFrame(Breathes(m, m.Pose == (int)AntlionPose.Idle, Time.time - m.StruckAt < 3 ? 5 : 7));
        }

        static readonly Vector2 AntlionPivot = new Vector2(0.5f, AntlionArt.Floor / (float)AntlionArt.Height);

        // The frame of its coming up out of the sand, jaws first, since it was last down in it; -1 once it is up. Up as far
        // as its burst it goes on to what it has to do next, and to a blow about to fall at once.
        int AntlionComesUp(AntlionMotion m, Body body, BossAttack attack, float since)
        {
            int up = AntlionBlowFrame(AntlionPose.Emerge, Time.time - m.DugAt);
            if (up < 0) return -1;
            bool clear = up >= AntlionArt.StrikeFrame(AntlionPose.Emerge) + 3;
            if (body.BossState == BossState.Telegraph && attack != null && attack.Shape != AttackShape.Beats)
                return clear || TelegraphOf(body, attack) - since < 0.3f ? -1 : up;
            if (AntlionFreeToStrike(body, attack, since) && AntlionArt.StrokeFrame(_antlionStrokes, Time.time, out var pose, out _, out _) && (clear || AntlionArt.StrikeFrame(pose) > 0)) return -1;
            return up;
        }

        // ---- Its fall: propped high on its forelegs, they give way and the chest drops, it rolls over on one side and lies
        // there with its legs curled, and then the sand it lived in takes it, a ring of it at a time. ----

        const float AntlionFallFrame = 0.052f, AntlionFallSinks = 0.085f, AntlionFallJoint = 0.04f, AntlionFallLies = 0.05f, AntlionFallFades = 0.5f;
        // The frame of the fall it is come to from whatever it was doing.
        const int AntlionFallsInto = 3;

        partial void AntlionFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<AntlionMotion>(id);
            if (m == null || m.Shown < 0) return;
            var (view, turned) = BossSectors[m.Shown];
            // Where its feet are drawn while it lives.
            at.y -= m.Feet;
            var renderer = Renderer(_root.transform, "Fallen antlion", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            var (from, fromFrame) = m.Pose < 0 ? (AntlionPose.Idle, 0) : m.Joints > 0 ? ((AntlionPose)m.From, m.FromFrame) : ((AntlionPose)m.Pose, m.Frame);
            int joints = Mathf.Max(3, AntlionArt.JointsBetween((int)from, fromFrame, (int)AntlionPose.Die, AntlionFallsInto));
            int phase = m.Phase, shown = int.MinValue;
            float began = Time.time;
            bool Goes()
            {
                float age = Time.time - began, falls = age - joints * AntlionFallJoint;
                // Down fast; the sand takes its time over it.
                float down = (AntlionArt.DieSinks - AntlionFallsInto) * AntlionFallFrame, sinks = down + (AntlionArt.DieGone - AntlionArt.DieSinks) * AntlionFallSinks + AntlionFallLies;
                if (falls > sinks + AntlionFallFades) return false;
                int step = Mathf.FloorToInt(age / AntlionFallJoint) + 1;
                int frame = falls < 0 ? -Mathf.Min(step, joints) : falls < down ? AntlionFallsInto + Mathf.FloorToInt(falls / AntlionFallFrame)
                    : Mathf.Min(AntlionArt.DieGone, AntlionArt.DieSinks + Mathf.FloorToInt((falls - down) / AntlionFallSinks));
                if (frame != shown)
                {
                    shown = frame;
                    renderer.sprite = frame < 0
                        ? Sprites.Get($"antlion/{view}/J/{from}/{fromFrame}/{AntlionPose.Die}/{AntlionFallsInto}/{-frame}of{joints}/{phase}", () => AntlionArt.DrawJoint(view, from, fromFrame, AntlionPose.Die, AntlionFallsInto, -frame, joints, phase), AntlionPivot)
                        : Sprites.Get($"antlion/{view}/{AntlionPose.Die}/{frame}/{phase}", () => AntlionArt.Draw(view, AntlionPose.Die, frame, phase), AntlionPivot);
                    // Sand thrown up as the chest comes down and as it rolls over, and pouring in after it as it goes down.
                    if (frame == AntlionArt.DieDrops || frame == AntlionArt.DieRolls)
                    {
                        Hear(Sound.Dig, at, 0.9f);
                        Chips(at + new Vector3(0, 0.7f, 0), Vector3.up, FxRamp.Sand, 9, 30, 220);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f);
                    }
                    else if (frame == AntlionArt.DieSinks) Hear(Sound.Tunnel, at, 0.8f);
                    if (frame > AntlionArt.DieSinks && frame < AntlionArt.DieGone)
                    {
                        var side = (Vector3)(Random.insideUnitCircle.normalized * 1.6f);
                        side.y *= 0.5f;
                        Chips(at + new Vector3(0, 0.7f, 0) + side, -side, FxRamp.Sand, 2, 18, 30);
                    }
                }
                renderer.color = new Color(1, 1, 1, Mathf.Clamp01(1 - (falls - sinks) / AntlionFallFades));
                return true;
            }
            fall = new BossFall { Renderer = renderer, Goes = Goes };
            Goes();
            Hear(Sound.AntlionShears, at, 1);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
            ScreenFlash(new Color(1, 1, 1, 0.35f), 0.15f);
        }

        // While it winds up: sand trickles and skips round it, swirls up as it rears for the sandstorm, pours into the
        // hole as it goes under; a run under the sand throws up a wake.
        void AntlionExtras(Body body, EntityView view)
        {
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            // Under the sand and on its way: a wake over its back, and where it goes down and comes up sand thrown out.
            bool under = Time.time - _antlionDug < Time.deltaTime * 1.5f;
            if (under != _antlionUnder)
            {
                _antlionUnder = under;
                Hear(under ? Sound.Tunnel : Sound.Dig, feet, 0.7f);
                Chips(feet, Vector3.up, FxRamp.Sand, 7, 26, 200);
                Chips(feet, Vector3.up, FxRamp.Dust, 4, 20, 260);
            }
            if (under && puff)
            {
                var gone = body.Position - body.LastPosition;
                Chips(feet, Vector3.up - gone.normalized * 0.8f, FxRamp.Sand, 2, 16, 80);
            }
            // R3: the mound running after its target throws sand up off its back.
            if (view.BossState == BossState.Telegraph && attack != null && attack.Chases)
            {
                if (since < Time.deltaTime * 1.5f) Hear(Sound.Tunnel, feet, 0.8f);
                if (puff && since >= MoundDive) Chips(feet, Vector3.up - ahead * 0.6f, FxRamp.Dust, 2, 12, 60);
                return;
            }
            if (view.BossState == BossState.Telegraph && attack != null && attack.Shape != AttackShape.Summon)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                var windUp = attack.Shape == AttackShape.Charge ? AntlionPose.Dive : AntlionArt.WindUpOf(AntlionBlowOf(attack));
                switch (windUp)
                {
                    case AntlionPose.Scoop:
                    case AntlionPose.Plow:
                        // Sand heaped up on its head.
                        if (puff) Chips(feet + ahead * 1.2f, Vector3.up * 0.5f + ahead * 0.3f, FxRamp.Sand, 1);
                        break;
                    case AntlionPose.Dig:
                    case AntlionPose.Dive:
                        // Sand raked out behind it.
                        if (puff) Chips(feet - ahead * 0.8f + (Vector3)(Random.insideUnitCircle * 0.5f), -ahead + Vector3.up * 0.4f, FxRamp.Sand, 2, 18);
                        break;
                    case AntlionPose.Sink:
                    case AntlionPose.Submerge:
                        // Sand pouring in round it as it goes down; the floor trembling before the cave-in.
                        if (puff)
                        {
                            var from = feet + (Vector3)(Random.insideUnitCircle.normalized * 1.8f);
                            Chips(from, feet - from, FxRamp.Sand, 1, 20, 20);
                        }
                        if (windUp == AntlionPose.Submerge && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.08f * progress);
                        break;
                    case AntlionPose.Rear:
                        // Sand swirling up round it.
                        if (puff)
                        {
                            float a = Time.time * 9;
                            Chips(feet + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.5f, 0) * 1.6f, new Vector3(-Mathf.Sin(a), Mathf.Cos(a) * 0.5f + 0.6f, 0), FxRamp.Sand, 1, 18, 20);
                        }
                        break;
                }
            }
            if (view.BossState == BossState.Charge)
            {
                // A wake of sand thrown up behind the mound.
                var moved = body.Position - body.LastPosition;
                if (puff)
                {
                    Chips(feet, -moved + Vector3.up * 0.3f, FxRamp.Sand, 3, 20);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.05f);
                    Hear(Sound.Dig, feet, 0.4f);
                }
            }
        }

        // Where one of its blows lands, sand of its own over the blow's shape; false for anyone else's.
        bool AntlionLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != "antlion") return false;
            if (BeatOf(hazard) is BossBeat beat) return AntlionBeatLanded(hazard, id, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Sand, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            switch (id)
            {
                case "bite":
                    // The jaws snapping shut on the sand ahead: sand sprayed on through the wedge and a short stop.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, light: false);
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.SandBurst, at, c);
                    AddFlash(at + along * hazard.Size * 0.5f, 1.2f, Color.white, FlashKind.Impact);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.07f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
                    Hear(Sound.Bite, at, 1);
                    return true;
                case "sand_jet":
                    // A jet of sand along the line: streams of grains driven down it.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false);
                    AddBossFx(BossFx.SandJet, at, c);
                    Hear(Sound.Splash, at, 0.6f);
                    return true;
                case "pit":
                case "sinkholes":
                    // The floor sliding into a funnel: grains running round and in, rings closing on a dark middle.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false, wave: false, strength: id == "pit" ? 0.5f : (float?)null, scars: id == "pit" ? 0.45f : 0);
                    // His pit caves in from its edge; the older sinkholes keep their whirl.
                    AddBossFx(id == "pit" ? BossFx.AntlionCave : BossFx.Whirl, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, id == "sinkholes" ? 0.3f : 0.18f);
                    Hear(Sound.Dig, at, 1);
                    Hear(Sound.Thump, at, 0.7f);
                    return true;
                case "sand_trail":
                    // Each burst of the furrow: sand flung up out of the floor in a fan.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false, wave: false);
                    c.Width = 0;
                    AddBossFx(BossFx.SandBurst, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                    Hear(Sound.Dig, at, 0.7f);
                    return true;
                case "quicksand":
                case "sand_ripple":
                    // A ring of sand thrown out all round its band in streaks, over rolling dust.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false);
                    c.Inner = hazard.Width * Ppu;
                    AddBossFx(BossFx.Rumble, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.18f);
                    Hear(Sound.Dig, at, 0.8f);
                    return true;
                case "sandstorm":
                    // The front crashing down where it is shared (the gold circle burns gold): a whirl of sand thrown up.
                    BlastLanded(hazard, null, sparks: false, chunks: false, light: false);
                    Impact(at, 0.9f);
                    c.Big = true;
                    AddBossFx(BossFx.Whirl, at, c);
                    return true;
                case "sand_cross":
                    // Sand driven out along the arm.
                    BlastLanded(hazard, FxRamp.Sand, sparks: false, chunks: false, light: false);
                    AddBossFx(BossFx.SandJet, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
                    Hear(Sound.Thump, at, 0.8f);
                    return true;
            }
            // Any other of its blows: the shared landing, in sand.
            BlastLanded(hazard, FxRamp.Sand, light: false);
            return true;
        }
    }
}
