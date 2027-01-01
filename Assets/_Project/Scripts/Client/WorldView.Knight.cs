using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The black knight of the hero's hut (2026-11-12, Docs/Bosses.md 흑철 기사 발두인): the samurai's opposite.
    // Every blow is slow to come and plain to read, the great hammer hauled up or drawn back through a long wind-up
    // with the whole body turning into it; and when it lands it lands like a falling wall: the picture stops, the
    // screen jolts, the floor cracks and throws up stone and a ring of dust, and the hammer stays in the floor a moment
    // before it is hauled out. It walks heavily, each step a thud, the hammer's head dragging behind it. ----
    sealed partial class WorldView
    {
        // The black knight's own: iron grey, no sand in it.
        static readonly Color IronDust = new Color(0.56f, 0.53f, 0.59f);
        static readonly Color DustColor = new Color(0.62f, 0.56f, 0.5f);
        static readonly Color CrackColor = new Color(0.06f, 0.04f, 0.04f, 0.9f);
        static readonly Color SparkColor = new Color(1f, 0.82f, 0.5f);

        // How far through a leap's telegraph it springs up and away.
        const float KnightSpring = 0.55f;

        // A sweep is a wide cone; a narrower one is brought down from overhead.
        static bool Sweeps(BossAttack attack) => attack.Shape == AttackShape.Cone && attack.Angle >= 120;

        // The blow that follows a wind-up: a sweep, a smash ahead (and the shockwave, which starts from one), or the hammer
        // pounded at its feet (everything else).
        static KnightPose BlowOf(BossAttack attack) => attack.Shape switch
        {
            AttackShape.Cone when Sweeps(attack) => KnightPose.Sweep,
            AttackShape.Cone or AttackShape.Trail => KnightPose.Smash,
            _ => KnightPose.Pound,
        };

        // Its pose from what it is doing (2026-11-13, more frames: KnightArt.FramesOf). A wind-up runs through its
        // telegraph, and the blow's swing frames fill the telegraph's last moment so the hammer meets the floor as the
        // mark lands; after it, each frame of the blow for its own time (KnightArt.FrameSeconds), then rest.
        void AnimateKnight(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<KnightMotion>(body);
            // His fall is drawn on its own (KnightFalls), from the pose he was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            bool walks = Walks(body, m, moving);
            int sector = Steady(m, facing);
            var pose = KnightPose.Idle;
            int frame = 0;
            body.Shape.color = Color.white;
            TrackKnightStrokes(facing);
            int Through(KnightPose p, float progress) => Mathf.Clamp(Mathf.FloorToInt(progress * KnightArt.FramesOf(p)), 0, KnightArt.FramesOf(p) - 1);
            if (dead)
            {
                // His fall is drawn on its own (KnightFalls).
            }
            else if (Entering(body))
            {
                // Down on one knee behind its hammer; woken, it gets up, strides out and brings the hammer down
                // (KnightPose.Enter, each frame for its own time).
                pose = KnightPose.Enter;
                frame = body.BossState == BossState.Dormant ? 0 : KnightArt.EnterFrameAt((Time.time - body.BossSince) / body.EnterSeconds, body.EntersAgain);
                body.EnterFrame = body.BossState == BossState.Dormant ? -1 : frame;
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.BlackKnight(TiredOf(body));
            else if (body.BossState == BossState.Roar)
            {
                // The hammer lifted overhead, then shaking there.
                pose = KnightPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.08f);
                frame = rise < KnightArt.RoarRise ? rise : KnightArt.RoarRise + Mathf.FloorToInt(Time.time * 10) % 4;
            }
            else if (body.BossState == BossState.Stun)
            {
                // His knees give and he hangs on the hammer stuck in the floor; before it is over he is on his feet again behind
                // it. He hauls it back only once he is let go (KnightGetsUp).
                float up = StaysDown(body, World.StunSeconds) ? -1 : since - (World.StunSeconds - KnightArt.RiseStood * KnightArt.RiseSeconds);
                (pose, frame) = KnightArt.WornAt(since, up < 0 ? -1 : Mathf.Min(KnightArt.RiseStood + 0.5f, up / KnightArt.RiseSeconds) / KnightArt.RiseFrames);
            }
            else if (KnightTakesPlace(body, since, ref pose, ref frame))
            {
                // Over to the middle of the hall for his judgement (WorldView.BlackKnight.Ultimates.cs).
            }
            else if (body.BossState == BossState.Charge)
            {
                pose = KnightPose.Charge;
                frame = Mathf.FloorToInt(m.Ran / KnightRunTiles) % KnightArt.FramesOf(pose);
                m.Free = Time.time;
            }
            else if (!(body.BossState == BossState.Telegraph && attack?.Shape == AttackShape.Charge) && body.BossState != BossState.Dormant && KnightBlowGoes(m, walks, ref sector, ref pose, ref frame))
            {
                // The hammer up and down again for every beat (WorldView.BlackKnight.cs).
            }
            else if (walks && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                // Slow, heavy, a stride as long as the floor it covers.
                bool on = m.Pose == (int)KnightPose.Walk || m.Pose == (int)KnightPose.SetOff;
                if (!on || m.Ran < m.SetOffAt) m.SetOffAt = m.Ran;
                float strode = (m.Ran - m.SetOffAt) / KnightArt.StrideTiles * KnightArt.FramesOf(KnightPose.Walk);
                // From a stand, or from his last blow, his weight goes onto one foot first and the other is brought up.
                if (m.Pose != (int)KnightPose.Walk && strode < KnightArt.SetOffTo) (pose, frame) = (KnightPose.SetOff, Mathf.FloorToInt(strode / KnightArt.SetOffTo * KnightArt.SetOffFrames));
                else (pose, frame) = (KnightPose.Walk, Mathf.FloorToInt(strode) % KnightArt.FramesOf(KnightPose.Walk));
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                // A late blow (boost hold) holds its wind-up until the host's cue (WorldView.Cues.cs).
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / TelegraphOf(body, attack));
                switch (attack.Shape)
                {
                    case AttackShape.Charge:
                        (pose, frame) = (KnightPose.Brace, Through(KnightPose.Brace, progress));
                        break;
                    case AttackShape.Leap:
                        // A deep crouch, then up and out of sight; it lands where the mark is.
                        if (progress < KnightSpring) (pose, frame) = (KnightPose.Crouch, Through(KnightPose.Crouch, progress / KnightSpring));
                        else
                        {
                            pose = KnightPose.Leap;
                            frame = Through(KnightPose.Leap, (progress - KnightSpring) / 0.3f);
                            body.Shape.color = new Color(1, 1, 1, Mathf.Clamp01(1 - (progress - KnightSpring - 0.3f) * 6));
                        }
                        break;
                    default:
                    {
                        // Hauled up overhead (or drawn back for a sweep), slowly; then the swing in its last moment.
                        var blow = BlowOf(attack);
                        var windUp = blow == KnightPose.Sweep ? KnightPose.Wind : KnightPose.Raise;
                        int strike = KnightArt.StrikeFrame(blow);
                        float swing = strike * KnightArt.FrameSeconds(blow, 0);
                        float wound = 1 - Mathf.Min(0.5f, swing / TelegraphOf(body, attack));
                        if (progress < wound) (pose, frame) = (windUp, Through(windUp, progress / wound));
                        else (pose, frame) = (blow, Mathf.Min(strike - 1, Mathf.FloorToInt((progress - wound) * TelegraphOf(body, attack) / KnightArt.FrameSeconds(blow, 0))));
                        break;
                    }
                }
            }
            else if (body.BossState == BossState.Recover && attack != null)
            {
                if (attack.Shape == AttackShape.Charge)
                {
                    // Out of the run: straightening up again.
                    int back = KnightArt.FramesOf(KnightPose.Brace) - 1 - Mathf.FloorToInt(since / 0.07f);
                    if (back >= 0) (pose, frame) = (KnightPose.Brace, back);
                }
                else if (!_knightStrokes.Exists(s => s.Lands <= Time.time))
                {
                    // From the strike on, each frame for its own time; a leap lands straight into the strike.
                    var blow = attack.Shape == AttackShape.Leap ? KnightPose.Pound : BlowOf(attack);
                    float left = since;
                    for (int f = KnightArt.StrikeFrame(blow); f < KnightArt.FramesOf(blow); f++)
                    {
                        left -= KnightArt.FrameSeconds(blow, f);
                        if (left >= 0) continue;
                        (pose, frame) = (blow, f);
                        break;
                    }
                }
            }

            if (pose == KnightPose.Idle && !dead) KnightGetsUp(m, ref pose, ref frame);
            else if (pose == KnightPose.Rise) m.Up = frame;

            // The body turns with the motion: away from the viewer as the hammer goes back, round toward the viewer as a
            // sweep comes across (KnightArt.TwistOf).
            int twist = KnightArt.TwistOf(pose, frame);
            // Seen from the front the hammer goes up over the shoulder it lay behind, so he turns to that side and it does
            // not change hands.
            sector = twist < 0 && sector == 6 && pose != KnightPose.Wind && pose != KnightPose.Sweep ? 7 : Twist(sector, twist);
            bool blows = pose == KnightPose.Smash || pose == KnightPose.Sweep || pose == KnightPose.Pound;
            bool struck = blows && frame >= KnightArt.StrikeFrame(pose);
            // In the swing he comes round as fast as the hammer does, and by the strike he faces where it lands.
            if (dead) sector = Mathf.Max(0, m.Shown);
            else if (pose == KnightPose.Enter || struck && m.Pose == (int)pose && m.Frame < KnightArt.StrikeFrame(pose)) m.Shown = sector;
            else if (pose == KnightPose.Rise) sector = m.Shown < 0 ? m.Shown = sector : m.Shown;
            else if (pose == KnightPose.Idle) sector = KnightStands(body, m, sector, ref pose, ref frame);
            else sector = TurnTo(m, sector, blows || pose == KnightPose.Charge || pose == KnightPose.Leap ? 0 : pose == KnightPose.Haul ? 0.1f : 1);

            if (pose != KnightPose.Turn) m.Turns = KnightTurn.Not;

            var (view, turned) = BossSectors[sector];
            // He looks another only in his last phase (KnightArt.Render).
            int phase = body.BossPhase >= 3 ? 3 : 1;
            m.Phase = phase;
            m.Feet = body.Feet;
            var last = (KnightPose)m.Pose;
            int step = dead ? 0 : KnightJoint(m, pose, frame, blows && !struck);
            var (fromPose, fromFrame, toPose, toFrame, joints) = ((KnightPose)m.From, m.FromFrame, (KnightPose)m.To, m.ToFrame, m.Joints);
            string key = step > 0 ? $"knight/{view}/J/{fromPose}/{fromFrame}/{toPose}/{toFrame}/{step}of{joints}/{phase}" : null;
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0)
                : 500000 + ((((int)pose * 8 + (int)view) * 128 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            // A foot coming down on a heavy step; his feet shuffling round on the spot are quiet.
            if (pose == KnightPose.Walk && walks && KnightArt.StepsDown(frame) && body.KnightStep != frame) Thud(body, 0.07f, 0.5f);
            body.KnightStep = pose == KnightPose.Walk ? frame : -1;
            // The swing begins: a heavy whoosh.
            if (blows && !struck && last != pose) HearSwing(body, 1);
            body.Frame = code;
            key ??= $"knight/{view}/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => step > 0 ? KnightArt.DrawJoint(view, fromPose, fromFrame, toPose, toFrame, step, joints, phase) : KnightArt.Draw(view, pose, frame, phase);
            // Stood on the row of its feet, above the room left under them for the hammer's head.
            var pivot = new Vector2(0.5f, KnightArt.Floor / (float)KnightArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Its white copy only when a blow lights it up: he has many frames, and a phone keeps them all.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + KnightArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // The floor a frame of his run covers; how long he breathes hard after a blow; how often a blow rocks him.
        const float KnightRunTiles = 0.7f, KnightPants = 3, KnightFlinchEvery = 0.7f;

        // What he remembers of his own.
        sealed class KnightMotion : BossMotion
        {
            // A wind-up starts no earlier than this (he is still turning, or still running), and when he last struck (he
            // pants after).
            public float Free, StruckAt = -99;
            // The view of the last blow of a row, and the latest of his blows he was posed for.
            public int Struck = -1;
            public KnightStroke Stroke;
            public int Phase = 1;
            // How far under his middle he stands: his fall is drawn there too.
            public float Feet;
            // The floor he had covered when he set off; how far up from his knee he is (frames of KnightPose.Rise).
            public float SetOffAt, Up;
            // Turning on his feet: what he is at, since when, and which way round the views (1 or -1).
            public KnightTurn Turns;
            public float TurnedAt;
            public int TurnWay;
        }

        enum KnightTurn
        {
            Not,
            Leaves,
            Passes,
            Settles,
        }

        // Let go with nothing else to do: on his feet with the hammer still before him, he hauls it back to where it lies.
        // Anything else he does goes before it.
        static void KnightGetsUp(KnightMotion m, ref KnightPose pose, ref int frame)
        {
            if (m.Pose == (int)KnightPose.Broken) m.Up = 0;
            else if (m.Pose != (int)KnightPose.Rise) return;
            m.Up += Time.deltaTime / (m.Up < KnightArt.RiseStood ? KnightArt.RiseSeconds * 0.7f : KnightArt.RiseTakesUp);
            if (m.Up < KnightArt.RiseFrames) (pose, frame) = (KnightPose.Rise, (int)m.Up);
        }

        // Stood still: a blow felt, turning on his feet, or breathing. Hands back the view he is seen in.
        int KnightStands(Body body, KnightMotion m, int goal, ref KnightPose pose, ref int frame)
        {
            if (m.Shown < 0) m.Shown = goal;
            m.TurningSince = -1;
            int by = ViewsBetween(m.Shown, goal);
            // Every blow that lights him rocks him, but not before he is up from the last; from there he may turn again.
            int felt = body.BossState == BossState.Dormant ? KnightArt.FlinchFrames : Mathf.FloorToInt(SinceFlinch(m, body, KnightFlinchEvery) / KnightArt.FlinchSeconds);
            if (felt < (by != 0 ? KnightArt.FlinchOver : KnightArt.FlinchFrames))
            {
                (pose, frame) = (KnightPose.Flinch, felt);
                return m.Shown;
            }
            float now = Time.time;
            // With a blow of his coming he hurries.
            float one = _knightStrokes.Count > 0 ? 0.022f : 0.035f;
            void Into(KnightTurn turns) => (m.Turns, m.TurnedAt) = (turns, now);
            void Next()
            {
                m.TurnWay = by > 0 ? 1 : -1;
                m.Shown = (m.Shown + m.TurnWay + 8) % 8;
                Into(m.Shown == goal ? KnightTurn.Settles : KnightTurn.Passes);
            }
            float since = now - m.TurnedAt;
            int at = 0;
            switch (m.Turns)
            {
                case KnightTurn.Not when by != 0:
                    m.TurnWay = by > 0 ? 1 : -1;
                    Into(KnightTurn.Leaves);
                    break;
                case KnightTurn.Leaves:
                    if (by == 0) Into(KnightTurn.Not);
                    else if (since >= one * KnightArt.TurnLeaves) Next();
                    else at = Mathf.FloorToInt(since / one);
                    break;
                case KnightTurn.Passes:
                    at = Mathf.FloorToInt(since / one);
                    if (at < KnightArt.TurnPasses) break;
                    at = 0;
                    if (by == 0) Into(KnightTurn.Settles);
                    else Next();
                    break;
                case KnightTurn.Settles:
                    at = Mathf.FloorToInt(since / KnightTurnSettles);
                    // Both feet down before he goes on round.
                    if (by != 0 && at >= 2)
                    {
                        m.TurnWay = by > 0 ? 1 : -1;
                        Into(KnightTurn.Leaves);
                        at = 0;
                    }
                    else if (at >= KnightArt.TurnSettles) Into(KnightTurn.Not);
                    break;
            }
            if (m.Turns != KnightTurn.Not)
            {
                at += m.Turns == KnightTurn.Settles ? KnightArt.TurnLeaves + KnightArt.TurnPasses : m.Turns == KnightTurn.Passes ? KnightArt.TurnLeaves : 0;
                // A mirrored picture goes round the other way.
                (pose, frame) = (KnightPose.Turn, KnightArt.TurnFrame(BossSectors[m.Shown].Item2 ? -m.TurnWay : m.TurnWay, at));
                return m.Shown;
            }
            // Breathing: hard after a blow, then slower. The first breath begins from where he comes to rest.
            frame = Mathf.FloorToInt(Breathes(m, m.Pose == (int)KnightPose.Idle, now - m.StruckAt < KnightPants ? 1.5f : 2.4f) * KnightArt.IdleFrames) % KnightArt.IdleFrames;
            return m.Shown;
        }

        // A frame of his coming to rest after a turn.
        const float KnightTurnSettles = 0.05f;

        // The frame between two poses to draw now (1 and up), or 0 for the pose itself. A blow on its way down is never
        // held up by one.
        static int KnightJoint(BossMotion m, KnightPose pose, int frame, bool swings)
        {
            var was = (KnightPose)m.Pose;
            bool held = swings || pose == KnightPose.Enter || pose == KnightPose.Leap || pose == KnightPose.Charge;
            if (held) m.Joints = 0;
            bool runsOn = held || (pose == was ? frame >= m.Frame || pose == KnightPose.Walk || pose == KnightPose.Idle || pose == KnightPose.Roar || pose == KnightPose.Turn : KnightGoesOn(was, pose))
                || pose == KnightPose.Haul && was != KnightPose.Idle && was != KnightPose.Walk || pose != KnightPose.Haul && was == KnightPose.Haul && (pose == KnightPose.Raise || pose == KnightPose.Wind);
            return JointStep(m, (int)pose, frame, runsOn, KnightLeaves(was, m.Frame), KnightLeaves(pose, frame), KnightJoints);
        }

        // The last frames of a blow, the hammer already on its way back to his side.
        const int KnightGathers = 6;

        // His blow as it goes (WorldView.BlackKnight.cs), until he walks on out of it: he takes the hammer back on the move,
        // the hind foot coming up under him, rather than slid along on planted feet.
        bool KnightBlowGoes(KnightMotion m, bool walks, ref int sector, ref KnightPose pose, ref int frame)
        {
            var (toward, blow, at) = (sector, pose, frame);
            if (!KnightStrokePose(m, ref toward, ref blow, ref at)) return false;
            bool gathers = m.Stroke.Lands <= Time.time && blow != KnightPose.Haul && KnightArt.FramesOf(blow) - at <= KnightGathers;
            if (gathers && (walks || (KnightPose)m.Pose is KnightPose.SetOff or KnightPose.Walk or KnightPose.Idle)) return false;
            (sector, pose, frame) = (toward, blow, at);
            return true;
        }

        // Poses whose frames follow on from another's by themselves.
        static bool KnightGoesOn(KnightPose was, KnightPose pose) => pose switch
        {
            KnightPose.Idle => was == KnightPose.Flinch || was == KnightPose.Turn || was == KnightPose.Rise,
            KnightPose.Flinch => was == KnightPose.Idle,
            KnightPose.Turn => was == KnightPose.Idle,
            KnightPose.SetOff => was == KnightPose.Idle,
            KnightPose.Walk => was == KnightPose.SetOff,
            _ => false,
        };

        static readonly System.Func<int, int, int, int, int> KnightJoints = (from, at, to, then) => KnightArt.JointsBetween((KnightPose)from, at, (KnightPose)to, then);

        // The frame a pose is left from and come to: a few of each, so there are not too many pictures to keep.
        static int KnightLeaves(KnightPose pose, int frame) => pose switch
        {
            KnightPose.Idle => 0,
            KnightPose.Walk => frame / 3 * 3,
            KnightPose.SetOff => frame / 3 * 3,
            KnightPose.Flinch => frame < 3 ? 0 : frame < 6 ? 4 : KnightArt.FlinchFrames - 1,
            KnightPose.Broken => frame < KnightArt.BrokenFall ? frame / 4 * 4 : KnightArt.BrokenFall,
            KnightPose.Rise => frame / 5 * 5,
            KnightPose.Turn => frame / KnightArt.TurnFrames * KnightArt.TurnFrames + (frame % KnightArt.TurnFrames < KnightArt.TurnLeaves + KnightArt.TurnPasses ? 3 : KnightArt.TurnFrames - 1),
            _ => frame,
        };

        // ---- His fall (Docs/BossMotion.md): staggered back by the last blow, he catches himself on the hammer and a knee comes
        // down with a thud; the other leg goes out from under him, his arm gives, and he goes over; the haft comes down after
        // him. The iron greys and fades. ----

        const float KnightFallLie = 1.3f - KnightArt.FallHaft, KnightFallFade = 1.0f;

        partial void KnightFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<KnightMotion>(id) ?? new KnightMotion();
            at.y -= m.Feet;
            // On the way to another pose when it came (his blow called off): from the one he was leaving.
            var (last, held) = m.Pose < 0 ? (KnightPose.Idle, 0) : m.Joints > 0 ? ((KnightPose)m.From, m.FromFrame) : ((KnightPose)m.Pose, m.Frame);
            held = KnightLeaves(last, held);
            var (view, turned) = BossSectors[m.Shown < 0 ? 6 : m.Shown];
            int phase = m.Phase;
            var renderer = Renderer(_root.transform, "Fallen knight", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            HearRoar(KnightId, at, 0.7f);
            Hear(Sound.Break, at, 0.6f);
            Bits(at + new Vector3(0, 1.4f, 0), Vector3.up, SparkColor, 6);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
            ScreenFlash(new Color(1, 0.95f, 0.9f, 0.3f), 0.15f);

            void Down(float wide, float shake, int bits)
            {
                Bits(at + new Vector3(wide, 0, 0), new Vector3(1, 0.2f, 0), DustColor, bits);
                Bits(at + new Vector3(-wide, 0, 0), new Vector3(-1, 0.2f, 0), DustColor, bits);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
                Hear(Sound.Thump, at, 1);
            }

            // From whatever he was doing into it.
            int joints = KnightArt.JointsBetween(last, held, KnightPose.Fall, 2), shown = int.MinValue;
            float age = 0;
            var pivot = new Vector2(0.5f, KnightArt.Floor / (float)KnightArt.Height);
            fall = new BossFall { Renderer = renderer, Goes = Goes };

            bool Goes()
            {
                // Counted frame by frame: while the last blow stops the picture, so does he.
                age += Mathf.Min(Time.deltaTime, 0.1f);
                float left = age;
                int frame = -joints;
                for (; frame < KnightArt.FallFrames - 1; frame++)
                {
                    float lasts = frame < 0 ? JointSeconds : KnightArt.FallSeconds(frame);
                    if (left < lasts) break;
                    left -= lasts;
                    if (frame == -1) frame = 1;
                }
                bool still = frame == KnightArt.FallFrames - 1;
                if (still && left > KnightFallLie + KnightFallFade) return false;
                if (frame != shown)
                {
                    bool Reached(int f) => shown < f && frame >= f;
                    int step = frame + joints + 1;
                    renderer.sprite = frame < 0
                        ? Sprites.Get($"knight/{view}/J/{last}/{held}/{KnightPose.Fall}/2/{step}of{joints}/{phase}", () => KnightArt.DrawJoint(view, last, held, KnightPose.Fall, 2, step, joints, phase), pivot)
                        : Sprites.Get($"knight/{view}/{KnightPose.Fall}/{frame}/{phase}", () => KnightArt.Draw(view, KnightPose.Fall, frame, phase), pivot);
                    if (Reached(KnightArt.FallKneels)) Down(0.6f, 0.2f, 3);
                    if (Reached(KnightArt.FallSlumps))
                    {
                        Down(0.9f, 0.3f, 5);
                        Hear(Sound.Break, at, 0.7f);
                        AddFlash(at, 2.4f, DustColor, FlashKind.Ring);
                    }
                    shown = frame;
                }
                float grey = still ? Mathf.Clamp01(left / 0.9f) : 0, gone = still ? Mathf.Clamp01((left - KnightFallLie) / KnightFallFade) : 0;
                renderer.color = new Color(1 - 0.35f * grey, 1 - 0.35f * grey, 1 - 0.35f * grey, 1 - gone);
                return true;
            }
        }

        // A heavy foot, or the knight landing: dust out from under it and the ground shaking a little.
        void Thud(Body body, float shake, float volume)
        {
            var feet = body.Position;
            Bits(feet + new Vector3(0.5f, 0, 0), new Vector3(1, 0.2f, 0), DustColor, 2);
            Bits(feet + new Vector3(-0.5f, 0, 0), new Vector3(-1, 0.2f, 0), DustColor, 2);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            Hear(Sound.Thump, feet, volume);
        }

        // Which way he was running last, till he stops.
        float? _knightRuns;

        // While it winds up the ground trembles under it more and more, and for the strongest blows grit falls from the
        // roof; charging, it tears up the floor behind it.
        void KnightExtras(Body body, EntityView view)
        {
            _knightSign = view.BossState == BossState.Telegraph && view.BossAttack?.Id == KnightLeapId && body.Sign != null && body.Sign.enabled ? body : null;
            (_readsBoss, _readsBossAt) = (body, Time.time);
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            if (view.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / TelegraphOf(body, attack));
                if (puff && attack.Shape == AttackShape.Charge) AddBossFx(BossFx.KnightShoulder, feet, new BossContext { Dir = view.Facing.Angle * Mathf.Rad2Deg, Progress = -1 });
                if (puff && progress > 0.5f)
                {
                    // Pebbles skipping on the floor round its feet.
                    if (Random.value < 0.4f) Kick(feet + (Vector3)(Random.insideUnitCircle * 1.6f), Vector3.up * 0.4f, IronDust, 1);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.05f * progress * (attack.Warning == AttackWarning.Strong ? 2 : 1));
                }
                if (puff && attack.Warning == AttackWarning.Strong && Random.value < progress)
                    Kick(feet + new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 5f), 0), Vector3.down, DustColor, 1);
            }
            if (puff && (view.BossState == BossState.Approach || view.BossState == BossState.Recover) && (body.Position - body.LastPosition).sqrMagnitude > 1e-6f)
            {
                // He never carries it: the head drags behind him, a furrow in the floor and a spark off a joint now and then.
                var walked = (body.Position - body.LastPosition).normalized;
                var head = feet - walked * 1.5f;
                float px = 1f / Sprites.PixelsPerUnit;
                var furrow = Renderer(_root.transform, "Furrow", Shapes.Square, CrackColor);
                furrow.transform.localPosition = head;
                furrow.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(walked.y, walked.x) * Mathf.Rad2Deg);
                furrow.transform.localScale = new Vector3(6 * px, 3 * px, 1);
                furrow.sortingOrder = 32;
                _bits.Add(new Bit { Renderer = furrow, Velocity = Vector3.zero, Color = CrackColor, Life = 2.4f, Drag = 0, LateFade = true });
                if (Random.value < 0.35f) Chips(head, -walked, FxRamp.Gold, 2, 12, 60);
            }
            if (view.BossState != BossState.Charge && _knightRuns is float ran)
            {
                // Stopped: what was bent round his shoulder goes off to both sides.
                AddBossFx(BossFx.KnightShoulder, feet, new BossContext { Dir = ran, Progress = 1 });
                _knightRuns = null;
            }
            if (view.BossState == BossState.Charge)
            {
                var moved = body.Position - body.LastPosition;
                if (moved.sqrMagnitude > 1e-6f) _knightRuns = Mathf.Atan2(moved.y, moved.x) * Mathf.Rad2Deg;
                SpeedLines(feet, moved);
                if (puff)
                {
                    // Gold bent round the shoulder he runs with.
                    if (moved.sqrMagnitude > 1e-6f) AddBossFx(BossFx.KnightShoulder, feet, new BossContext { Dir = Mathf.Atan2(moved.y, moved.x) * Mathf.Rad2Deg });
                    Bits(feet, -moved, DustColor, 3);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.08f);
                    Hear(Sound.Thump, feet, 0.6f);
                }
            }
            if (view.BossState != BossState.Telegraph) body.Shape.color = Color.white;
        }

        // The floor breaking where a blow lands: dark cracks running out from it, jagged, slow to fade.
        void Cracks(Vector3 at, float reach, int count)
        {
            float px = 1f / Sprites.PixelsPerUnit;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) * 360f / count;
                var from = at;
                float left = reach * Random.Range(0.6f, 1f);
                while (left > 0.1f)
                {
                    float step = Mathf.Min(left, Random.Range(0.4f, 0.9f));
                    angle += Random.Range(-35f, 35f);
                    var to = from + Quaternion.Euler(0, 0, angle) * Vector3.right * step;
                    var line = Renderer(_root.transform, "Crack", Shapes.Square, CrackColor);
                    line.transform.localPosition = (from + to) / 2;
                    line.transform.localRotation = Quaternion.Euler(0, 0, angle);
                    line.transform.localScale = new Vector3(step + px, (left > reach * 0.5f ? 2 : 1) * px, 1);
                    line.sortingOrder = 32;
                    _bits.Add(new Bit { Renderer = line, Velocity = Vector3.zero, Color = CrackColor, Life = 1.8f, Drag = 0, LateFade = true });
                    from = to;
                    left -= step;
                }
            }
        }

        // A blow landing: the picture stopped for a moment, the screen jolted, stone and dust thrown out, a ring of
        // dust rolling away, the floor cracked, sparks off the steel.
        void Impact(Vector3 at, float weight) => ImpactIn(at, weight, DustColor, FxRamp.Dust);

        void ImpactIn(Vector3 at, float weight, Color dust, FxRamp stones)
        {
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.1f + 0.06f * weight);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f + 0.25f * weight);
            AddFlash(at, 0.9f + 0.6f * weight, Color.white, FlashKind.Impact);
            AddFlash(at, 1.6f + 1.4f * weight, dust, FlashKind.Ring);
            AddFlash(at, 1.2f + 0.8f * weight, dust, FlashKind.Burst);
            // Stones thrown out all round and sparks off the steel (pieces, not square dots: E6).
            Chips(at, Vector3.up, stones, 8, 20 + 8 * weight, 360);
            Chips(at, Vector3.up, FxRamp.Gold, 3, 16, 120);
            Cracks(at, 1.2f + 0.8f * weight, 5 + Mathf.RoundToInt(weight * 2));
            Hear(Sound.Boom, at, 0.6f + 0.3f * weight);
            Hear(Sound.Thump, at, 1);
        }

        // The same for the black knight's own hammer: felt and heard just as heavily, but what is seen of it is the print of
        // its face across way and stone dust off to both sides, not discs over the middle of what it did.
        void HammerIn(Vector3 at, Vector3 way, float weight, FxRamp ramp = FxRamp.Smoke)
        {
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.1f + 0.06f * weight);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f + 0.25f * weight);
            AddBossFx(BossFx.KnightHammer, at, new BossContext { Ramp = ramp, Dir = way.sqrMagnitude > 0.01f ? Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg : 90, Big = weight >= 2 });
            Cracks(at, 0.9f + 0.4f * weight, 5);
            Hear(Sound.Boom, at, 0.6f + 0.3f * weight);
            Hear(Sound.Thump, at, 1);
        }

        // Where one of the knight's blows lands, a burst of its own; false for anyone else's.
        bool KnightLanded(HazardState hazard)
        {
            var attack = BlowAttack(hazard, "black_knight");
            if (attack == null) return false;
            if (BeatOf(hazard) is BossBeat beat) return KnightBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            bool strong = attack.Warning == AttackWarning.Strong;
            var slam = new BossContext { Ramp = FxRamp.Smoke, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width };
            switch (attack.Shape)
            {
                case AttackShape.Cone when Sweeps(attack):
                    // The sweep: the furrow its head scrapes and sparks along the way it goes, one heavy jolt.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, chunks: false, light: false, wave: false, strength: 0.35f);
                    AddBossFx(BossFx.KnightReap, at, slam);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.09f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
                    Hear(Sound.Thump, at, 1);
                    return true;
                case AttackShape.Cone:
                    // The hammer comes down where the wedge ends.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, chunks: false, light: false, strength: 0.5f);
                    HammerIn(at + along * hazard.Size * 0.65f, along, 1);
                    // The far rim of the wedge jumps up out of the floor.
                    for (int i = -2; i <= 2; i++)
                    {
                        var way = Vec2.FromAngle(hazard.Direction.Angle + i * hazard.Width * Mathf.Deg2Rad * 0.19f);
                        RaiseStone(hazard.Position + way * (hazard.Size - 0.9f), way, 1.7f, 1.7f, 12, KnightArt.StoneGap.Dark, 0.04f * Mathf.Abs(i));
                    }
                    return true;
                case AttackShape.Trail:
                    // Each burst of the shockwave: stone bursting up out of the floor.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, chunks: false, light: false, wave: false, strength: 0.5f);
                    AddBossFx(BossFx.Spike, at, slam);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.18f);
                    Hear(Sound.Thump, at, 0.7f);
                    return true;
                case AttackShape.Cross:
                    // The floor split along this arm: cracks and stones thrown up all along it.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, chunks: false, light: false, strength: 0.5f);
                    for (float d = 0.6f; d <= hazard.Size; d += 1.2f)
                    {
                        Chips(at + along * d, Vector3.up, FxRamp.Smoke, 1, 14, 120);
                        Cracks(at + along * d, 0.6f, 2);
                    }
                    HammerIn(at + along * hazard.Size * 0.5f, along, 1.2f);
                    return true;
                case AttackShape.Circle when attack.Target == AttackTarget.Each:
                    // Rock from the roof shattering: dust, the floor split, stones over their shadows, a wave.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, chunks: false, light: false, wave: false, strength: 0.5f);
                    AddBossFx(BossFx.Slam, at, slam);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.15f);
                    Hear(Sound.Break, at, 0.8f);
                    return true;
                case AttackShape.Circle:
                case AttackShape.Leap:
                {
                    // The hammer pounded into the floor at its feet (or the knight landing on its mark): the whole circle
                    // breaks, the heaviest blows whiten the screen.
                    float weight = strong ? 2.2f : 1.5f;
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, chunks: false, light: false, wave: false, strength: 0.5f);
                    HammerIn(at, Vector3.down, weight);
                    // From under the hammer out to the stones round it, the middle of it clear first.
                    slam.Count = attack.Id == "azure" ? BossEffects.KnightTideLook : attack.Id == "crimson" ? BossEffects.KnightIronLook : BossEffects.KnightPlainLook;
                    slam.Ramp = slam.Count == BossEffects.KnightTideLook ? FxRamp.Cold : FxRamp.Blood;
                    AddBossFx(BossFx.KnightPound, at, slam);
                    RaiseRing(hazard, slam.Count == BossEffects.KnightTideLook ? KnightArt.StoneGap.Cold : strong ? KnightArt.StoneGap.Red : KnightArt.StoneGap.Dark);
                    if (strong) ScreenFlash(new Color(1, 0.95f, 0.85f, 0.4f), 0.05f);
                    return true;
                }
            }
            return false;
        }
    }
}
