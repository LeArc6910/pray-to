using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The crown wraith of the misty harbour (2026-11-28, Docs/Bosses.md 왕관의 망령): a drowned king of the demon
    // army's sunken fleet under a rusted crown, floating on a ghostly tail. Every attack has its own wind-up of the whole
    // body (the clawed hand drawn up and back before the rake, both arms raised to the dark before the bolts fall, a
    // spear of lightning forming in the drawn-back hand, hunched and going thin before the rush, the crown lifting off
    // its head before the ring, rising with the crown storming before the brands, a ball of lightning held overhead
    // before the shared blow, the fists pulled in before the pulse), the blow lands as the mark fills, and after the
    // rake, the rush and the shared blow it stays low a moment, the opening to hit back. Its blows are lightning and
    // drowned souls, never water: bolts out of the dark, a thrown spear, claws raking, lightning round the ring. ----
    sealed partial class WorldView
    {
        static readonly Color WraithBolt = new Color(1f, 0.9f, 0.45f);
        static readonly Color WraithSoul = new Color(0.6f, 0.95f, 0.85f);

        // Which blow follows each of its attacks (by the attack's id, boss_attacks.csv; an attack it does not know by
        // name by its shape).
        static CrownWraithPose WraithBlowOf(BossAttack attack) => attack.Id switch
        {
            "grasp" => CrownWraithPose.Rake,
            "lightning_fall" => CrownWraithPose.Call,
            "soul_lance" => CrownWraithPose.Hurl,
            "phantom_rush" => CrownWraithPose.Rush,
            "crown_ring" => CrownWraithPose.Flare,
            "storm_brand" => CrownWraithPose.Brand,
            "sunken_hands" => CrownWraithPose.Smite,
            "mirror" => CrownWraithPose.Call,
            _ => attack.Shape switch
            {
                AttackShape.Cone => CrownWraithPose.Rake,
                AttackShape.Line or AttackShape.Cross => CrownWraithPose.Hurl,
                AttackShape.Charge or AttackShape.Trail => CrownWraithPose.Rush,
                AttackShape.Ring or AttackShape.Burst => CrownWraithPose.Flare,
                AttackShape.Share => CrownWraithPose.Smite,
                _ => CrownWraithPose.Call,
            },
        };

        // The frame of a blow so many seconds after its first, each frame for its own time; -1 past its end.
        static int WraithBlowFrame(CrownWraithPose blow, float seconds)
        {
            for (int f = 0; f < CrownWraithArt.FramesOf(blow); f++)
            {
                seconds -= CrownWraithArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        // The way it faced last and the pose it was in, for its fall.
        int _wraithSector = 6;
        (CrownWraithPose Pose, int Frame) _wraithLast;
        // How far under its middle its picture stands.
        float _wraithFeet;

        // What it remembers of its own: how solid it is, and when it last struck (it breathes fast after).
        sealed class WraithMotion : BossMotion
        {
            public float Solid = 1, StruckAt = -99;
            // The frame drawn last, one between two poses too.
            public int Drawn;
            // The view its trunk keeps to, the one it looks to and since when.
            public int Trunk = -1, Wants = -1;
            public float WantsAt;
            // A turn of more than one view: since when (below 0: none), since when it is round, over how many views, and
            // whether its front goes to the right of the screen.
            public float WheelAt = -1, WheelStill;
            public int WheelViews;
            public bool WheelRight;
        }

        // How long it breathes fast after a blow, how often a blow rocks it, and how long it takes to go to mist or back.
        const float WraithPants = 2.5f, WraithFlinchEvery = 1.6f, WraithMisting = 0.15f;

        // How long its feet keep their way after it has begun to look another (gliding), and how long the head looks before the
        // body comes after it when it has far to turn.
        const float WraithKeeps = 0.2f, WraithLooks = 0.1f, WraithSettles = 0.05f;

        // The view its trunk is to face: where it goes wavers as it glides, and the trunk only comes after once it has settled.
        static int WraithTrunk(WraithMotion m, int toward, bool waits)
        {
            if (toward != m.Wants) (m.Wants, m.WantsAt) = (toward, Time.time);
            if (!waits || m.Trunk < 0 || Time.time - m.WantsAt >= WraithKeeps) m.Trunk = toward;
            return m.Trunk;
        }

        // A turn of more than one view, standing or gliding (CrownWraithArt.Wheels): the head first, the body through the
        // views between, the cape and the far hand after it. False once it is round; sector becomes the view to draw.
        bool WraithWheels(WraithMotion m, ref int sector, bool glides, out int frame)
        {
            frame = 0;
            if (m.WheelAt < 0)
            {
                if (m.Shown < 0 || ViewsApart(m.Shown, sector) < 2) return false;
                int from = m.Shown, by = ViewsBetween(from, sector);
                float across = Mathf.Cos(sector * Mathf.PI / 4) - Mathf.Cos(from * Mathf.PI / 4);
                // Which way its front goes over the screen.
                if (Mathf.Abs(across) < 0.1f) across = -Mathf.Sign(by) * Mathf.Sin(from * Mathf.PI / 4);
                (m.WheelAt, m.WheelStill, m.WheelRight, m.WheelViews) = (Time.time, -1, across > 0, Mathf.Abs(by));
            }
            float since = Time.time - m.WheelAt;
            if (since < WraithLooks)
            {
                sector = m.Shown;
                frame = Mathf.Min(CrownWraithArt.WheelLooks - 1, Mathf.FloorToInt(since / WraithLooks * CrownWraithArt.WheelLooks));
            }
            else
            {
                int goal = sector;
                sector = TurnTo(m, goal, 1);
                int left = ViewsApart(sector, goal);
                if (left > 0 && m.WheelStill < 0)
                    frame = CrownWraithArt.WheelLooks + Mathf.Clamp((m.WheelViews - left) * CrownWraithArt.WheelGoes / Mathf.Max(1, m.WheelViews), 0, CrownWraithArt.WheelGoes - 1);
                else
                {
                    if (m.WheelStill < 0) m.WheelStill = Time.time;
                    int settled = Mathf.FloorToInt((Time.time - m.WheelStill) / WraithSettles);
                    if (settled >= CrownWraithArt.WheelSettles)
                    {
                        m.WheelAt = -1;
                        return false;
                    }
                    frame = CrownWraithArt.WheelLooks + CrownWraithArt.WheelGoes + settled;
                }
            }
            // The picture is drawn the other way round in the views from the other side.
            if (m.WheelRight == BossSectors[sector].Left) frame += CrownWraithArt.WheelFrames;
            if (glides) frame += 2 * CrownWraithArt.WheelFrames;
            return true;
        }

        // The frame between two poses it is on its way through, or the pose's own. winds: seconds left of a wind-up.
        int WraithJoint(WraithMotion m, CrownWraithPose pose, int frame, float winds)
        {
            var last = (CrownWraithPose)Mathf.Max(0, m.Pose);
            int count = CrownWraithArt.FramesOf(pose), strike = CrownWraithArt.StrikeFrame(pose);
            bool loops = pose == CrownWraithPose.Walk || pose == CrownWraithPose.Idle || pose == CrownWraithPose.Stun || pose == CrownWraithPose.Wheel || pose == CrownWraithPose.Roar || pose == CrownWraithPose.Enter;
            bool swings = strike > 0 && frame <= strike;
            bool runsOn = m.Pose < 0 || pose == CrownWraithPose.Enter
                || last == pose && (loops || frame >= m.Frame)
                || last == CrownWraithPose.Sink && pose == CrownWraithPose.Stun || last == CrownWraithPose.Stun && pose == CrownWraithPose.Wake
                // From the wind-up into its blow, and anything that has to be there at once.
                || swings;
            // What it leaves and comes to is told in a few frames only, so there are not too many pictures to keep.
            int Near(CrownWraithPose p, int f) => p switch
            {
                CrownWraithPose.Walk => f / 6 * 6,
                CrownWraithPose.Idle => f / 9 * 9,
                CrownWraithPose.Stun => 0,
                CrownWraithPose.Wheel => f % CrownWraithArt.WheelFrames == CrownWraithArt.WheelFrames - 1 ? f : f / CrownWraithArt.WheelFrames * CrownWraithArt.WheelFrames + (f % CrownWraithArt.WheelFrames < CrownWraithArt.WheelLooks + CrownWraithArt.WheelGoes ? CrownWraithArt.WheelLooks : CrownWraithArt.WheelFrames - 3),
                CrownWraithPose.Roar => f < CrownWraithArt.RoarRise ? f / 3 * 3 : CrownWraithArt.RoarRise,
                _ => f,
            };
            int at = m.Joints > 0 ? m.Drawn : Near(last, m.Frame), to = frame;
            if (!runsOn)
            {
                // By the time it is through it is a little further on.
                if (loops)
                {
                    float each = pose == CrownWraithPose.Walk ? 0.08f : pose == CrownWraithPose.Idle ? 0.1f : 1;
                    to = Near(pose, (frame + Mathf.RoundToInt(0.12f / each)) % count);
                }
                else if (winds > 0)
                {
                    // A wind-up goes on meanwhile: to where that will be when the last of the frames between is over.
                    int half = frame + (count - frame) / 2;
                    float takes = Mathf.Min(CrownWraithArt.JointsBetween(last, at, pose, half) * JointSeconds, winds * 0.6f);
                    to = Mathf.Min(count - 1, (frame + Mathf.RoundToInt((count - frame) * takes / winds)) / 2 * 2);
                }
            }
            int step = JointStep(m, (int)pose, frame, runsOn, at, to, (a, b, c, d) => CrownWraithArt.JointsBetween((CrownWraithPose)a, b, (CrownWraithPose)c, d));
            if (!runsOn && m.Joints > 0)
            {
                // Struck open it is thrown at once; and a blow never waits for it.
                if (pose == CrownWraithPose.Sink || pose == CrownWraithPose.Flinch) m.Joints = Mathf.Min(m.Joints, 1);
                // The head is to have looked before the body goes.
                if (pose == CrownWraithPose.Wheel) m.Joints = Mathf.Min(m.Joints, 2);
                if (winds > 0) m.Joints = Mathf.Min(m.Joints, Mathf.FloorToInt(winds * 0.6f / JointSeconds));
                if (m.Joints == 0) step = 0;
            }
            if (swings) m.Joints = step = 0;
            return m.Drawn = step == 0 ? frame : CrownWraithArt.JointFrame((CrownWraithPose)m.From, m.FromFrame, (CrownWraithPose)m.To, m.ToFrame, step, m.Joints);
        }

        // Its pose from what it is doing. A wind-up runs through its telegraph, and the blow's lunge frames fill the
        // moment before it lands; after it, each frame of the blow for its own time, then rest.
        void AnimateCrownWraith(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<WraithMotion>(body);
            bool walks = Walks(body, m, moving);
            int sector = Steady(m, facing);
            var pose = CrownWraithPose.Idle;
            int frame = 0;
            float winds = 0;
            // Gone to mist (R4b: its interlude, and the wind-up before its images form): barely there.
            bool misty = body.BossState == BossState.Interlude || body.BossState == BossState.Telegraph && attack?.Shape == AttackShape.Clone;
            m.Solid = Mathf.MoveTowards(m.Solid, misty ? 0.2f : 1, Time.deltaTime * 0.8f / WraithMisting);
            body.Shape.color = new Color(1, 1, 1, m.Solid);
            TrackWraithStrokes(body);
            // Its crown is off its head from its first blow on (Docs/BossRemake.md 4).
            _wraithDown = !dead && body.BossState == BossState.Stun;
            bool bare = _client.Props().Any(p => p.Kind == PropKind.Crown);
            int Through(CrownWraithPose p, float progress) => Mathf.Clamp(Mathf.FloorToInt(progress * CrownWraithArt.FramesOf(p)), 0, CrownWraithArt.FramesOf(p) - 1);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                // Only its crown on the chapel floor; woken, the crown rises and the body gathers under it.
                pose = CrownWraithPose.Enter;
                frame = body.BossState == BossState.Dormant ? 0 : CrownWraithArt.EnterFrameAt((Time.time - body.BossSince) / body.EnterSeconds, body.EntersAgain);
                body.EnterFrame = body.BossState == BossState.Dormant ? -1 : frame;
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.CrownWraith(TiredOf(body));
            else if (body.BossState == BossState.Roar || body.BossState == BossState.Telegraph && attack != null && attack.Shape == AttackShape.Summon)
            {
                // The arms spread and the crown sparking, then shaking there.
                pose = CrownWraithPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < CrownWraithArt.RoarRise ? rise : CrownWraithArt.RoarRise + Mathf.FloorToInt(Time.time * 10) % 4;
            }
            else if (body.BossState == BossState.Stun)
            {
                // Its finisher spent, all of it is let go at once, and it is down as long as it lies open; it gathers itself
                // again before the end of it.
                int sunk = Mathf.FloorToInt(since / CrownWraithArt.SinkSeconds);
                pose = sunk < CrownWraithArt.SinkFrames ? CrownWraithPose.Sink : CrownWraithPose.Stun;
                frame = sunk < CrownWraithArt.SinkFrames ? sunk : Mathf.FloorToInt((since - CrownWraithArt.SinkFrames * CrownWraithArt.SinkSeconds) * 6) % CrownWraithArt.FramesOf(pose);
                // The storm broken keeps it down longer than being worn out by it would (World.CrownWraith.Ultimates.cs).
                float down = body.BossTook?.Id == "storm_brand" ? World.StormBrokenSeconds : World.StunSeconds;
                int woken = StaysDown(body, down) ? -1 : Mathf.FloorToInt((since - down) / CrownWraithArt.WakeSeconds + CrownWraithArt.WakeFrames);
                if (woken >= 0) (pose, frame) = woken < CrownWraithArt.WakeFrames ? (CrownWraithPose.Wake, woken) : (CrownWraithPose.Idle, 0);
            }
            else if (body.BossState == BossState.Charge)
            {
                // The rush itself: thrown far ahead, thin as a ghost.
                pose = CrownWraithPose.Rush;
                frame = CrownWraithArt.StrikeFrame(pose);
            }
            else if ((body.BossState != BossState.Telegraph || attack?.Shape == AttackShape.Beats) && body.BossState != BossState.Dormant && WraithStrokePose(m, ref sector, ref pose, ref frame, ref winds))
            {
                // A gesture for each thing it has its crown do (WorldView.WanderingCrown.cs).
            }
            else if (walks && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                // Waltzing over the floor, a bar as long as the floor it covers: its feet sway, its trunk keeps its way.
                pose = CrownWraithPose.Walk;
                float bars = m.Ran / CrownWraithArt.BarTiles;
                frame = Mathf.FloorToInt(bars * CrownWraithArt.BarFrames) % CrownWraithArt.WalkFrames;
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                var blow = WraithBlowOf(attack);
                var windUp = CrownWraithArt.WindUpOf(blow);
                int strike = CrownWraithArt.StrikeFrame(blow);
                float swing = strike * CrownWraithArt.FrameSeconds(blow, 0);
                float wound = 1 - Mathf.Min(0.5f, swing / TelegraphOf(body, attack));
                if (progress < wound)
                {
                    (pose, frame) = (windUp, Through(windUp, progress / wound));
                    winds = (wound - progress) * TelegraphOf(body, attack);
                }
                else
                {
                    int f = WraithBlowFrame(blow, (progress - wound) * TelegraphOf(body, attack));
                    (pose, frame) = (blow, f < 0 ? strike - 1 : Mathf.Min(strike - 1, f));
                }
            }
            else if (body.BossState == BossState.Recover && attack != null && attack.Shape != AttackShape.Summon)
            {
                // From the strike on, each frame for its own time.
                var blow = WraithBlowOf(attack);
                int strike = CrownWraithArt.StrikeFrame(blow);
                float left = since;
                for (int k = strike; k < CrownWraithArt.FramesOf(blow); k++)
                {
                    left -= CrownWraithArt.FrameSeconds(blow, k);
                    if (left >= 0) continue;
                    (pose, frame) = (blow, k);
                    break;
                }
            }

            int struckAt = CrownWraithArt.StrikeFrame(pose);
            bool blows = struckAt > 0 && pose != CrownWraithPose.Enter, struck = blows && frame >= struckAt;
            if (struck && frame == struckAt) m.StruckAt = Time.time;
            bool free = !dead && winds <= 0 && (pose == CrownWraithPose.Idle || pose == CrownWraithPose.Walk), glides = pose == CrownWraithPose.Walk;
            if (!free) m.WheelAt = -1;
            // A turn of one view waits until its way has settled; a wider one begins at once, with the head.
            if (!dead && (m.WheelAt >= 0 || !free || m.Shown < 0 || ViewsApart(m.Shown, sector) < 2)) sector = WraithTrunk(m, sector, free && glides && m.WheelAt < 0);
            // It glides round one view after another; by the strike it faces where that lands.
            if (dead) sector = Mathf.Max(0, m.Shown < 0 ? sector : m.Shown);
            else if (pose == CrownWraithPose.Enter || struck && (m.Pose != (int)pose || m.Frame < struckAt)) m.Shown = sector;
            else if (free && WraithWheels(m, ref sector, glides, out int wheels)) (pose, frame) = (CrownWraithPose.Wheel, wheels);
            else sector = TurnTo(m, sector, blows && !struck ? 0 : winds > 0 ? Mathf.Min(1, winds) : 1);

            if (pose == CrownWraithPose.Idle && !dead)
            {
                // One breath and one bar beaten for its crown; fast after a blow, then slower.
                frame = Mathf.FloorToInt(Breathes(m, m.Pose == (int)CrownWraithPose.Idle, Time.time - m.StruckAt < WraithPants ? 1.3f : 1.9f) * CrownWraithArt.IdleFrames) % CrownWraithArt.IdleFrames;
                int felt = body.BossState == BossState.Dormant ? CrownWraithArt.FlinchFrames : CrownWraithArt.FlinchFrameAt(SinceFlinch(m, body, WraithFlinchEvery));
                if (felt < CrownWraithArt.FlinchFrames) (pose, frame) = (CrownWraithPose.Flinch, felt);
            }

            bool begins = pose != (CrownWraithPose)m.Pose;
            if (!dead) frame = WraithJoint(m, pose, frame, winds);
            var (view, turned) = BossSectors[sector];
            // Seen from the other side, its sway goes on the same way across the screen.
            if (pose == CrownWraithPose.Walk && turned && frame < CrownWraithArt.JointBase) frame = (frame + CrownWraithArt.BarFrames) % CrownWraithArt.WalkFrames;
            if (!dead) (_wraithSector, _wraithLast, _wraithFeet) = (sector, (pose, frame), body.Feet);
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            int code = 900000 + ((((int)pose * 8 + (int)view) * 4096 + frame) * 4 + phase) * 2 + (turned ? 1 : 0) + (bare ? 50000000 : 0);
            if (code == body.Frame) return;
            // The lunge begins: a crack of lightning.
            if (begins && blows) Hear(Sound.Zap, body.Position, 0.6f);
            body.Frame = code;
            string key = $"wraith/{view}/{(frame < CrownWraithArt.JointBase ? pose.ToString() : "J")}/{frame}/{phase}{(bare ? "/bare" : "")}";
            System.Func<PixelImage> draw = () => CrownWraithArt.Draw(view, pose, frame, phase, bare);
            var pivot = new Vector2(0.5f, CrownWraithArt.Floor / (float)CrownWraithArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Its white copy only when a blow lights it up: it has many frames, and a phone keeps them all.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + CrownWraithArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            // Its images wear the same pose (R4b, WorldView.Mirror.cs).
            KeepWraithLook(view, pose, frame, phase, turned);
        }

        // While it winds up: sparks gathering in the clawed hand, the air crackling round it as it calls the bolts,
        // mist streaming off it as it goes thin, sparks rising off the lifted crown, the hall shaking as it storms; and
        // on the rush, pale afterimages of itself left behind it.
        void CrownWraithExtras(Body body, EntityView view)
        {
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            var head = feet + new Vector3(0, 2.6f, 0);
            if (view.BossState == BossState.Charge)
            {
                WraithEcho(body);
                return;
            }
            body.Echoing = false;
            if (view.BossState != BossState.Telegraph || attack == null || attack.Shape == AttackShape.Summon) return;
            float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
            switch (CrownWraithArt.WindUpOf(WraithBlowOf(attack)))
            {
                case CrownWraithPose.Clutch:
                case CrownWraithPose.Draw:
                case CrownWraithPose.Clench:
                    // Sparks drawn into the hand.
                    if (puff) Chips(feet + new Vector3(0, 1.6f, 0) - ahead * 0.5f + (Vector3)(Random.insideUnitCircle * 0.6f), Vector3.up * 0.4f, FxRamp.Bolt, 1, 8, 120);
                    break;
                case CrownWraithPose.Beckon:
                case CrownWraithPose.Lift:
                    // The air crackling over it, sparks going up off the crown.
                    if (puff) Chips(head + (Vector3)(Random.insideUnitCircle * 0.5f), Vector3.up, FxRamp.Bolt, 1, 14, 60);
                    break;
                case CrownWraithPose.Hunch:
                    // Mist streaming off it as it goes thin.
                    if (puff) Chips(feet + new Vector3(0, 1.2f, 0) + (Vector3)(Random.insideUnitCircle * 0.7f), -ahead + Vector3.up * 0.3f, FxRamp.Spirit, 2, 14, 50);
                    break;
                case CrownWraithPose.Storm:
                case CrownWraithPose.Loom:
                    // The storm gathering: sparks and souls drawn up to it, the hall shaking more and more.
                    if (puff)
                    {
                        Chips(head + (Vector3)(Random.insideUnitCircle * 0.8f), Vector3.up, FxRamp.Bolt, 1, 16, 90);
                        Chips(feet + (Vector3)(Random.insideUnitCircle * 1.6f), Vector3.up, FxRamp.Spirit, 1, 18, 30);
                    }
                    if (attack.Id == "storm_brand" && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.03f + 0.08f * progress);
                    break;
            }
        }

        // Afterimages of its rush: its silhouette left behind, pale sea green and white in turn, each fading where it
        // stands, spaced by distance as the samurai's are.
        void WraithEcho(Body body)
        {
            if (WhiteOf(body) == null) return;
            var now = body.Shape.transform.position - _root.transform.position;
            if (!body.Echoing)
            {
                body.Echoing = true;
                body.EchoFrom = now;
                return;
            }
            var step = now - body.EchoFrom;
            float distance = step.magnitude;
            int count = Mathf.Min(10, Mathf.FloorToInt(distance / 0.7f));
            for (int k = 1; k <= count; k++)
            {
                body.Echoes++;
                var color = body.Echoes % 2 == 0 ? new Color(0.75f, 1f, 0.92f, 0.5f) : new Color(0.95f, 1f, 1f, 0.42f);
                var ghost = Renderer(_root.transform, "Wraith afterimage", body.Glow.sprite, color);
                ghost.transform.localPosition = body.EchoFrom + step * (k * 0.7f / distance);
                ghost.flipX = body.Shape.flipX;
                ghost.sortingOrder = body.Shape.sortingOrder - 1;
                _bits.Add(new Bit { Renderer = ghost, Velocity = Vector3.up * 0.4f, Color = color, Life = 0.4f });
            }
            if (count > 0) body.EchoFrom = distance > 10 * 0.7f ? now : body.EchoFrom + step * (count * 0.7f / distance);
            if (Time.time < body.EchoAt) return;
            body.EchoAt = Time.time + 0.06f;
            Chips(body.Position + new Vector3(0, 1f, 0), body.LastPosition - body.Position, FxRamp.Bolt, 1, 10, 50);
        }

        // Where one of its blows lands, lightning and souls of its own over the blow's shape; false for anyone else's.
        bool CrownWraithLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != "crown_wraith") return false;
            if (BeatOf(hazard) is BossBeat beat) return WraithBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Bolt, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            switch (id)
            {
                case "grasp":
                    // The claws of its hand raked through the wedge, crackling.
                    BlastLanded(hazard, FxRamp.Spirit, sparks: false, chunks: false, light: false);
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.Talons, at, c);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.06f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.16f);
                    Hear(Sound.Hit, at, 0.8f);
                    Hear(Sound.Zap, at, 0.7f);
                    return true;
                case "lightning_fall":
                case "storm_brand":
                    // A bolt out of the dark onto each circle (the brands the heavier, struck twice).
                    BlastLanded(hazard, FxRamp.Bolt, sparks: false, chunks: false, light: false, wave: false);
                    c.Big = id == "storm_brand";
                    AddBossFx(BossFx.Thunder, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, c.Big ? 0.22f : 0.14f);
                    Hear(Sound.Thunder, at, c.Big ? 1 : 0.7f);
                    return true;
                case "soul_lance":
                    // A spear of lightning thrown down the line.
                    BlastLanded(hazard, FxRamp.Bolt, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.Lance, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.14f);
                    Hear(Sound.Zap, at, 1);
                    return true;
                case "phantom_rush":
                    // An image's run across the wraith's own (boost cross): a streak of spirit down the line.
                    if (!hazard.Harmful) return false;
                    BlastLanded(hazard, FxRamp.Spirit, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.Rift, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.1f);
                    Hear(Sound.CloneBreak, at, 0.6f);
                    return true;
                case "crown_ring":
                case "soul_ripple":
                    // Lightning running round the band (the ripple the smaller, of souls).
                    BlastLanded(hazard, id == "soul_ripple" ? FxRamp.Spirit : FxRamp.Bolt, sparks: false, chunks: false, light: false);
                    c.Inner = hazard.Width * Ppu;
                    c.Plain = id == "soul_ripple";
                    AddBossFx(BossFx.ArcRing, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, c.Plain ? 0.08f : 0.18f);
                    Hear(c.Plain ? Sound.Nova : Sound.Zap, at, c.Plain ? 0.6f : 0.9f);
                    return true;
                case "mirror":
                    // Nothing strikes there: the round of the mark opens to both sides and runs out in the water.
                    PartWater(at);
                    return true;
                case "deep_share":
                    // The ball brought down where it is shared (the gold circle burns gold): the heaviest bolt.
                    BlastLanded(hazard, null, sparks: false, chunks: false, light: false);
                    Impact(at, 0.9f);
                    c.Big = true;
                    AddBossFx(BossFx.Thunder, at, c);
                    Hear(Sound.Thunder, at, 1);
                    return true;
            }
            // Any other of its blows: the shared landing and what lightning does over it.
            return false;
        }

        // ---- Its fall: thrown back, the lightning flickering out, the body coming apart into mist from the tail up, and
        // the crown dropping to the floor, where it lies a moment and fades. ----

        // The way it faced as it fell, and the pose it was thrown out of.
        (int Sector, CrownWraithPose Pose, int Frame) _wraithFell;

        void CrownWraithFalls(Vector3 at)
        {
            // Where its picture stood, under its middle: it does not jump up as it dies.
            at.y -= _wraithFeet;
            var (view, turned) = BossSectors[_wraithSector];
            var renderer = Renderer(_root.transform, "Fallen wraith", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            _wraithFell = (_wraithSector, _wraithLast.Pose, _wraithLast.Frame);
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Wraith = true, Bare = CrownFalls() });
            HearRoar("crown_wraith", at, 0.8f);
            Hear(Sound.Thunder, at, 0.7f);
            AddFlash(at + new Vector3(0, 1.8f, 0), 1.4f, WraithBolt, FlashKind.Impact);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            ScreenFlash(new Color(1, 0.97f, 0.85f, 0.32f), 0.15f);
        }

        const float WraithFallFrameSeconds = 0.0425f;
        // The frames that throw it out of the pose it was in, and between which its body goes to mist.
        const int WraithFallFrom = 2, WraithFallMists = 42, WraithFallGone = 57;
        const float WraithFallLie = 1.2f;
        const float WraithFallFade = 1.0f;

        // One frame of its fall: its pose, mist coming off it as it comes apart, the crown's clang, fading once the
        // crown lies still. False once gone.
        bool UpdateWraithFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            int frames = CrownWraithArt.FramesOf(CrownWraithPose.Die);
            float down = frames * WraithFallFrameSeconds;
            if (age > down + WraithFallLie + WraithFallFade)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            int frame = Mathf.Min(frames - 1, Mathf.FloorToInt(age / WraithFallFrameSeconds));
            var at = fall.Renderer.transform.localPosition;
            if (frame != fall.Frame)
            {
                int last = fall.Frame;
                fall.Frame = frame;
                // Thrown out of the pose it was in, and down the way it faced.
                int drawn = frame < WraithFallFrom ? CrownWraithArt.JointFrame(_wraithFell.Pose, _wraithFell.Frame, CrownWraithPose.Die, WraithFallFrom, frame + 1, WraithFallFrom) : frame;
                var (view, turned) = BossSectors[_wraithFell.Sector];
                bool bare = fall.Bare;
                fall.Renderer.flipX = turned;
                fall.Renderer.sprite = Sprites.Get($"wraith/{view}/{CrownWraithPose.Die}/{drawn}/1{(bare ? "/bare" : "")}", () => CrownWraithArt.Draw(view, CrownWraithPose.Die, drawn, 1, bare),
                    new Vector2(0.5f, CrownWraithArt.Floor / (float)CrownWraithArt.Height));
                // Its body comes down in a heap: mist pushed out along the floor.
                if (last < CrownWraithArt.FallBodyDown && frame >= CrownWraithArt.FallBodyDown)
                {
                    Chips(at + new Vector3(-0.5f, 0.15f, 0), Vector3.left, FxRamp.Spirit, 3, 12, 40);
                    Chips(at + new Vector3(0.5f, 0.15f, 0), Vector3.right, FxRamp.Spirit, 3, 12, 40);
                }
                // Coming apart where it lies: mist and souls lifting off it.
                if (frame >= WraithFallMists && frame < WraithFallGone && frame % 4 == 0)
                    Chips(at + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 1f), 0), Vector3.up, FxRamp.Spirit, 2, 16, 60);
                // The crown hits the floor, before the body does.
                if (last < CrownWraithArt.FallCrownDown && frame >= CrownWraithArt.FallCrownDown)
                {
                    Hear(Sound.Hammer, at, 0.6f);
                    if (!bare) Bits(at, Vector3.up, WraithBolt, 3);
                    AddFlash(at, 1.4f, WraithSoul, FlashKind.Ring);
                }
            }
            float gone = Mathf.Clamp01((age - down - WraithFallLie) / WraithFallFade);
            fall.Renderer.color = new Color(1, 1, 1, 1 - gone);
            return true;
        }
    }
}
