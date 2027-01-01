using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The void lord of the abyss (2026-11-28, Docs/Bosses.md 공허의 군주): a dark emperor hovering over the floor
    // under a crown of ice, a cape of night fraying into the void, a black orb in one hand. Every attack has its own
    // wind-up of the whole body (the empty hand drawn back before the grasp, the orb held out swelling before the beam
    // and the lance, both arms raised before the stars fall, arms and cape spread trembling before the rings of shots,
    // dissolving before he blinks across, the hand raised and clenching before the floor collapses, the orb raised
    // overhead before the cross and the horizon), the blow lands as the mark fills, and after a grasp, a crush or a
    // smite he stays stooped a moment, the opening to hit back. His blows are the void and the cold: claws closing,
    // stars come down, rifts torn open with ice standing in them, the floor drawn into a point and thrown back out. ----
    sealed partial class WorldView
    {
        static readonly Color VoidLordColor = new Color(0.72f, 0.55f, 1f);

        // Which blow follows each of his attacks (by the attack's id, boss_attacks.csv; an attack he does not know by
        // name by its shape).
        static VoidLordPose VoidLordBlowOf(BossAttack attack) => attack.Id switch
        {
            "grasp" => VoidLordPose.Grasp,
            "beam" or "void_lance" => VoidLordPose.Cast,
            "star_fall" => VoidLordPose.Starfall,
            "void_ring" or "void_storm" or "void_spiral" => VoidLordPose.Burst,
            "blink" => VoidLordPose.Blink,
            "collapse" or "black_holes" or "gravity_share" or "void_ripple" => VoidLordPose.Crush,
            "rewind" => VoidLordPose.Smite,
            "void_cross" or "event_horizon" => VoidLordPose.Smite,
            _ => attack.Shape switch
            {
                AttackShape.Cone => VoidLordPose.Grasp,
                AttackShape.Line => VoidLordPose.Cast,
                AttackShape.Burst or AttackShape.Spiral => VoidLordPose.Burst,
                AttackShape.Charge => VoidLordPose.Blink,
                AttackShape.Cross or AttackShape.Ring => VoidLordPose.Smite,
                AttackShape.Share => VoidLordPose.Crush,
                _ => VoidLordPose.Starfall,
            },
        };

        // The frame of a blow so many seconds after its first, each frame for its own time; -1 past its end.
        static int VoidLordBlowFrame(VoidLordPose blow, float seconds)
        {
            for (int f = 0; f < VoidLordArt.FramesOf(blow); f++)
            {
                seconds -= VoidLordArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        // How long one breath of his is; every third one is broken by his looking into the orb, this long. A blow felt while
        // he hangs there goes through him at most this often.
        const float LordBreath = 3f, LordGaze = 1.2f, LordFlinchEvery = 1.1f, LordFlinchFrame = 0.034f;
        // How long he is at each step of the way out of a door (hurried when his blow is landing), into one, and between
        // leaning out of it and being let go.
        const float LordComes = 0.05f, LordComesStriking = 0.034f, LordGoes = 0.04f, LordLetGo = 0.04f;

        sealed class LordMotion : BossMotion
        {
            // How long each frame of the pose is shown now, and how long until its blow lands (0: neither).
            public float Pace, Left;
            // How much of him the door has (VoidLordArt.DoorSteps: nothing), and since when.
            public int Door = VoidLordArt.DoorSteps;
            public float DoorAt;
            // When a door last had him: they may be on their way elsewhere, he with them.
            public float HeldAt = -9;
            // When he came out where he is, from how deep, and whether he has been drawn there yet.
            public float CameAt = -9;
            public int CameFrom;
            public bool Came;
            // For his fall to go on from.
            public int Phase = 1;
            public float Feet;
            // Coming round by more than a view, and when he was there; what blow he feels (VoidLordArt.Flinched).
            public bool Wraps;
            public float TurnedAt = -9;
            public int Felt;
        }

        // His pose from what he is doing. A wind-up runs through its telegraph, and the blow's lunge frames fill the
        // moment before it lands; after it, each frame of the blow for its own time, then rest.
        void AnimateVoidLord(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<LordMotion>(body);
            (_readsBoss, _readsBossAt) = (body, Time.time);
            // His fall is drawn on its own (VoidLordFalls), from the pose he was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            int sector = Steady(m, facing);
            var pose = VoidLordPose.Idle;
            int frame = 0;
            (m.Pace, m.Left, m.Feet) = (0, 1, body.Feet);
            body.Shape.color = Color.white;
            // Half of him, the rest still behind the door he leans out of (WorldView.VoidDoors.cs).
            bool half = VoidLordSlip(body, m, !dead && !Entering(body) && body.BossState != BossState.Dormant);
            TrackVoidStrokes(m.Shown < 0 ? facing : Vec2.FromAngle(m.Shown * Mathf.PI / 4));
            if (_voidLordSlips) return;
            int Through(VoidLordPose p, float progress) => Mathf.Clamp(Mathf.FloorToInt(progress * VoidLordArt.FramesOf(p)), 0, VoidLordArt.FramesOf(p) - 1);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                // Under the altar's floor; woken, a rift opens and he rises out of it.
                pose = VoidLordPose.Enter;
                frame = body.BossState == BossState.Dormant ? 0 : VoidLordArt.EnterFrameAt((Time.time - body.BossSince) / body.EnterSeconds, body.EntersAgain);
                body.EnterFrame = body.BossState == BossState.Dormant ? -1 : frame;
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.VoidLord(TiredOf(body));
            else if (body.BossState == BossState.Roar || body.BossState == BossState.Telegraph && attack != null && attack.Shape == AttackShape.Summon)
            {
                // Arms and cape spread, rising, then shaking there.
                pose = VoidLordPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < VoidLordArt.RoarRise ? rise : VoidLordArt.RoarRise + Mathf.FloorToInt(Time.time * 10) % 4;
            }
            else if (body.BossState == BossState.Charge)
            {
                // Gone into the void while he crosses; only motes of him go on ahead (VoidLordExtras).
                pose = VoidLordPose.Blink;
                frame = VoidLordArt.StrikeFrame(pose);
            }
            else if (body.BossState == BossState.Stun)
            {
                // What he had begun is broken: down on the floor.
                pose = VoidLordPose.Broken;
                float down = VoidLordArt.BrokenFall * VoidLordArt.BrokenSeconds, up = StaysDown(body, World.StunSeconds) ? -1 : since - (World.StunSeconds - VoidLordArt.BrokenRise * VoidLordArt.RiseSeconds);
                // On his feet again by the time it is over.
                frame = up >= 0 ? VoidLordArt.BrokenFall + VoidLordArt.BrokenBreath + Mathf.Min(VoidLordArt.BrokenRise - 1, Mathf.FloorToInt(up / VoidLordArt.RiseSeconds))
                    : since < down ? Mathf.FloorToInt(since / VoidLordArt.BrokenSeconds)
                    : VoidLordArt.BrokenFall + Mathf.FloorToInt((since - down) / VoidLordArt.BreathSeconds) % VoidLordArt.BrokenBreath;
            }
            else if ((body.BossState != BossState.Telegraph || attack?.Shape == AttackShape.Beats) && body.BossState != BossState.Dormant && VoidStrokePose(m, ref sector, ref pose, ref frame))
            {
                // A gesture for every beat (WorldView.VoidDoors.cs).
            }
            else if (body.BossState == BossState.Telegraph && attack?.Shape == AttackShape.Beats && since < 0.1f)
            {
                // The marks come a moment after the attack does: he waits for them.
            }
            else if (Walks(body, m, moving && Time.time - m.CameAt > 0.4f) && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                // Gliding, leaning into it.
                pose = VoidLordPose.Walk;
                frame = Mathf.FloorToInt(m.Ran * 8) % VoidLordArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                var blow = VoidLordBlowOf(attack);
                var windUp = VoidLordArt.WindUpOf(blow);
                int strike = VoidLordArt.StrikeFrame(blow);
                float swing = strike * VoidLordArt.FrameSeconds(blow, 0);
                float wound = 1 - Mathf.Min(0.5f, swing / TelegraphOf(body, attack));
                m.Left = (1 - progress) * TelegraphOf(body, attack);
                if (progress < wound) (pose, frame, m.Pace) = (windUp, Through(windUp, progress / wound), wound * TelegraphOf(body, attack) / VoidLordArt.FramesOf(windUp));
                else
                {
                    int f = VoidLordBlowFrame(blow, (progress - wound) * TelegraphOf(body, attack));
                    (pose, frame) = (blow, f < 0 ? strike - 1 : Mathf.Min(strike - 1, f));
                }
            }
            else if (body.BossState == BossState.Recover && attack != null && attack.Shape != AttackShape.Summon && attack.Shape != AttackShape.Beats)
            {
                // From the strike on, each frame for its own time.
                var blow = VoidLordBlowOf(attack);
                int strike = VoidLordArt.StrikeFrame(blow);
                float left = since;
                for (int k = strike; k < VoidLordArt.FramesOf(blow); k++)
                {
                    left -= VoidLordArt.FrameSeconds(blow, k);
                    if (left >= 0) continue;
                    (pose, frame) = (blow, k);
                    break;
                }
            }

            int strikes = VoidLordArt.StrikeFrame(pose);
            bool swings = strikes > 0 && frame < strikes, struckNow = strikes > 0 && frame >= strikes;
            // Out of another door he faces the way it does at once; else he comes round through the views between, and by the
            // blow he faces where it lands.
            if (pose == VoidLordPose.Enter || m.Came || struckNow && m.Pose == (int)pose && m.Frame < strikes) m.Shown = sector;
            else if (struckNow) sector = m.Shown < 0 ? sector : m.Shown;
            // Throwing his shots in a spiral he turns round and round.
            if (attack != null && attack.Shape == AttackShape.Spiral && (pose == VoidLordPose.Burst || pose == VoidLordPose.Spread) && body.BossState != BossState.Telegraph)
                m.Shown = sector = (sector + Mathf.FloorToInt(Time.time * 12)) % 8;
            m.Wraps = m.Shown >= 0 && (m.TurningSince >= 0 && m.Wraps || Mathf.Abs(ViewsBetween(m.Shown, sector)) > 1);
            int seen = m.Shown;
            sector = TurnTo(m, sector, swings ? 0 : m.Left);
            // The views from between are held a little longer, so the crown and the shoulders are read as going round.
            if (seen >= 0 && seen != sector && m.TurningSince >= 0 && !swings && m.Left > 0.5f && (sector & 1) == 1) m.TurnsOn += 0.05f;

            // Out of the door he has come to, hand first; let go of by it when he needs the whole of himself.
            if (m.Came) (m.CameAt, m.CameFrom) = (Time.time, struckNow ? 3 : VoidLordArt.DepthSteps);
            int depth = Mathf.Max(0, m.CameFrom - Mathf.FloorToInt((Time.time - m.CameAt) / (m.CameFrom == 3 ? LordComesStriking : LordComes)));
            if (half) m.HeldAt = Time.time;
            int door = (half || Time.time - m.HeldAt < 0.15f) && pose != VoidLordPose.Roar && pose != VoidLordPose.Broken ? 0 : VoidLordArt.DoorSteps;
            if (m.Came || pose == VoidLordPose.Enter) m.Door = door;
            else if (m.Door != door && Time.time - m.DoorAt >= LordLetGo) (m.Door, m.DoorAt) = (m.Door + (door > m.Door ? 1 : -1), Time.time);
            door = m.Door;

            if (m.TurningSince >= 0 && m.Wraps) m.TurnedAt = Time.time;
            // A blow felt while he hangs there or glides; not while he gathers one of his own, which is to be read.
            int felt = dead || body.BossState == BossState.Dormant || depth > 0 || pose != VoidLordPose.Idle && pose != VoidLordPose.Walk ? VoidLordArt.FlinchFrames : Mathf.FloorToInt(SinceFlinch(m, body, LordFlinchEvery) / LordFlinchFrame);
            float round = Time.time - m.TurnedAt;
            if (felt < VoidLordArt.FlinchFrames)
            {
                if (m.Pose != (int)VoidLordPose.Flinch)
                {
                    var from = _client.Position - new Vec2(body.Position.x, body.Position.y);
                    m.Felt = (Vec2.Dot(from, Vec2.FromAngle(sector * Mathf.PI / 4)) >= 0 ? 0 : 1) + (pose == VoidLordPose.Walk ? 2 : 0);
                }
                (pose, frame) = (VoidLordPose.Flinch, m.Felt * VoidLordArt.FlinchFrames + felt);
            }
            else if (pose == VoidLordPose.Idle && !dead && depth == 0 && round < (VoidLordArt.TurnFrames - VoidLordArt.TurnSteps) * VoidLordArt.TurnFrame)
            {
                // Coming round, his hand before him; there, the hem opens after him and the hand goes out to its place.
                pose = VoidLordPose.Turn;
                frame = m.TurningSince >= 0 ? Mathf.Min(VoidLordArt.TurnSteps - 1, Mathf.FloorToInt((Time.time - m.TurningSince) / VoidLordArt.TurnFrame)) : VoidLordArt.TurnSteps + Mathf.FloorToInt(round / VoidLordArt.TurnFrame);
            }
            else if (pose == VoidLordPose.Idle && !dead)
            {
                float breaths = Breathes(m, depth == 0 && m.Pose is (int)VoidLordPose.Idle or (int)VoidLordPose.Gaze or (int)VoidLordPose.Flinch, LordBreath);
                int breath = Mathf.FloorToInt(breaths);
                float through = breaths - breath, gazes = breath % 3 == 1 ? LordGaze / LordBreath : 0;
                if (through < gazes) (pose, frame) = (VoidLordPose.Gaze, Through(VoidLordPose.Gaze, through / gazes));
                else frame = Through(pose, (through - gazes) / (1 - gazes));
            }

            var (view, turned) = BossSectors[sector];
            int phase = m.Phase = Mathf.Clamp(body.BossPhase, 1, 3);
            int step = LordJoint(m, pose, frame, swings || dead || m.Came || depth > 2);
            m.Came = false;
            var (fromPose, fromFrame, toPose, toFrame, joints) = ((VoidLordPose)m.From, m.FromFrame, (VoidLordPose)m.To, m.ToFrame, m.Joints);
            string key = step > 0 ? $"voidlord/{view}/J/{fromPose}/{fromFrame}/{toPose}/{toFrame}/{step}of{joints}/{phase}/{door}/{depth}" : null;
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0)
                : 810000 + (((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0)) * 30 + door * 6 + depth;
            if (code == body.Frame) return;
            // The blow begins: a rush of the void.
            if (frame == 0 && strikes > 0) Hear(pose == VoidLordPose.Blink ? Sound.Dash : Sound.Cast, body.Position, 0.7f);
            body.Frame = code;
            key ??= $"voidlord/{view}/{pose}/{frame}/{phase}/{door}/{depth}";
            System.Func<PixelImage> draw = () => step > 0 ? VoidLordArt.DrawJoint(view, fromPose, fromFrame, toPose, toFrame, step, joints, phase, door, depth) : VoidLordArt.Draw(view, pose, frame, phase, door, depth);
            var pivot = new Vector2(0.5f, VoidLordArt.Floor / (float)VoidLordArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // His white copy only when a blow lights him up.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + VoidLordArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // The frame between the pose he was in and this one, if one is to be drawn now (JointStep). free: nothing may stand
        // in the way of this one (the swing of a blow, his coming out of a door).
        static int LordJoint(LordMotion m, VoidLordPose pose, int frame, bool free)
        {
            var last = (VoidLordPose)Mathf.Max(0, m.Pose);
            bool follows = m.Pose < 0 || free || pose == VoidLordPose.Enter || VoidLordArt.Follows(last, pose);
            if (free) m.Joints = 0;
            // Few frames to leave from and to come to, so there are not too many pictures to keep.
            int to = frame;
            if (VoidLordArt.WindsUp(pose) && m.Pace > 0) to = Mathf.Min(VoidLordArt.FramesOf(pose) - 1, (frame + Mathf.CeilToInt(3.5f * JointSeconds / m.Pace)) / 2 * 2);
            return JointStep(m, (int)pose, frame, follows, LordLeaves(last, m.Frame), to, LordJoints);
        }

        // The frame a pose is left from: a breath is much the same all through.
        static int LordLeaves(VoidLordPose pose, int frame) =>
            pose is VoidLordPose.Idle ? 0 : pose == VoidLordPose.Flinch ? frame / 3 * 3 : pose == VoidLordPose.Gaze ? frame / 4 * 4 : VoidLordArt.WindsUp(pose) || pose == VoidLordPose.Walk ? frame / 2 * 2 : frame;

        static readonly System.Func<int, int, int, int, int> LordJoints = (from, fromFrame, to, toFrame) => VoidLordArt.JointsBetween((VoidLordPose)from, fromFrame, (VoidLordPose)to, toFrame);

        // What he leaves behind at a door he has gone in at: the pose he was in, drawn back into it until it is gone.
        void LordGoesIn(Body body, LordMotion m)
        {
            if (m.Pose < 0 || m.Shown < 0) return;
            var (view, turned) = BossSectors[m.Shown];
            var pose = (VoidLordPose)m.Pose;
            int frame = LordLeaves(pose, m.Frame), phase = m.Phase, was = m.Door, shown = 0;
            var renderer = Renderer(_root.transform, "Void lord gone in", null, Color.white);
            renderer.transform.localPosition = body.LastPosition - new Vector3(0, body.Feet, 0);
            renderer.sortingOrder = FootOrder(body.LastPosition.y - body.Feet - 0.5f);
            renderer.flipX = turned;
            float age = 0;
            _bossFalls.Add(new BossFall { Renderer = renderer, Goes = Goes });

            bool Goes()
            {
                int depth = 1 + Mathf.FloorToInt(age / LordGoes);
                age += Mathf.Min(Time.deltaTime, 0.1f);
                if (depth > VoidLordArt.DepthSteps) return false;
                if (depth == shown) return true;
                shown = depth;
                int door = Mathf.Max(0, was - depth);
                renderer.sprite = Sprites.Get($"voidlord/{view}/{pose}/{frame}/{phase}/{door}/{depth}", () => VoidLordArt.Draw(view, pose, frame, phase, door, depth), new Vector2(0.5f, VoidLordArt.Floor / (float)VoidLordArt.Height));
                return true;
            }
        }

        // His end (VoidLordArt.DrawFall): from the pose he was in, where he was in it.
        partial void VoidLordFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<LordMotion>(id) ?? new LordMotion();
            var (last, held) = m.Pose < 0 ? (VoidLordPose.Idle, 0) : m.Joints > 0 ? ((VoidLordPose)m.From, m.FromFrame) : ((VoidLordPose)m.Pose, LordLeaves((VoidLordPose)m.Pose, m.Frame));
            var (view, turned) = BossSectors[m.Shown < 0 ? 6 : m.Shown];
            int phase = m.Phase, let = m.Door;
            var renderer = Renderer(_root.transform, "Fallen void lord", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y - m.Feet);
            renderer.flipX = turned;
            var chest = at + new Vector3(0, 2.4f - m.Feet, 0);
            Hear(Sound.Shatter, at);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            var pivot = new Vector2(0.5f, (VoidLordArt.Floor + m.Feet * Sprites.PixelsPerUnit) / VoidLordArt.Height);
            int joints = VoidLordArt.JointsBetween(last, held, VoidLordPose.Fall, 0), shown = -99;
            float age = 0;
            // What he leaves is there once the door has shut on him, not before.
            float shuts = joints * JointSeconds + 0.18f;
            for (int f = 0; f < VoidLordArt.FallShut; f++) shuts += VoidLordArt.FallSeconds(f);
            HoldLoot(at, shuts, 0);
            fall = new BossFall { Renderer = renderer, Goes = Goes };

            bool Goes()
            {
                float left = age;
                age += Mathf.Min(Time.deltaTime, 0.1f);
                int frame = -joints;
                for (; frame < VoidLordArt.FallFrames; frame++)
                {
                    float lasts = frame < 0 ? JointSeconds : VoidLordArt.FallSeconds(frame);
                    if (left < lasts) break;
                    left -= lasts;
                }
                if (frame >= VoidLordArt.FallFrames) return false;
                if (frame == shown) return true;
                bool Reached(int f) => shown < f && frame >= f;
                int step = frame + joints + 1, door = Mathf.Min(VoidLordArt.DoorSteps, let + Mathf.Max(0, frame + 1));
                renderer.sprite = frame < 0
                    ? Sprites.Get($"voidlord/{view}/J/{last}/{held}/Fall/0/{step}of{joints}/{phase}/{door}/0", () => VoidLordArt.DrawJoint(view, last, held, VoidLordPose.Fall, 0, step, joints, phase, door, 0), pivot)
                    : Sprites.Get($"voidlord/{view}/Fall/{frame}/{phase}/{door}", () => VoidLordArt.DrawFall(view, frame, phase, door), pivot);
                // The orb bursts, the door that is not his opens, and shuts on him.
                if (Reached(VoidLordArt.FallBursts))
                {
                    Hear(Sound.Nova, at, 0.8f);
                    Chips(chest, Vector3.up, FxRamp.Cold, 14, 40, 360);
                    Hear(Sound.VoidDoorIn, at);
                }
                if (Reached(VoidLordArt.FallFolding)) Chips(chest, Vector3.up, FxRamp.Violet, 8, 24, 360);
                if (Reached(VoidLordArt.FallShut))
                {
                    Hear(Sound.VoidDoorShift, at);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f);
                    Chips(chest, Vector3.up, FxRamp.Cold, 8, 30, 360);
                }
                shown = frame;
                return true;
            }
        }

        // While he winds up: the void drawn into his empty hand, frost drawn into the orb, stars rising off his raised
        // arms, motes thrown off his spread cape, the void swirling as he dissolves, the floor trembling as the hand
        // clenches; while he blinks across, motes of him streaming on.
        void VoidLordExtras(Body body, EntityView view)
        {
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            var chest = feet + new Vector3(0, 2.4f, 0);
            if (view.BossState == BossState.Charge)
            {
                if (puff) Chips(feet + new Vector3(0, 1.4f, 0) + (Vector3)(Random.insideUnitCircle * 0.8f), -ahead, FxRamp.Violet, 2, 14, 60);
                return;
            }
            if (view.BossState != BossState.Telegraph || attack == null || attack.Shape == AttackShape.Summon) return;
            float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
            switch (VoidLordArt.WindUpOf(VoidLordBlowOf(attack)))
            {
                case VoidLordPose.Reach:
                    // The void curling into his drawn-back hand.
                    if (puff) Chips(chest - ahead * 0.9f + (Vector3)(Random.insideUnitCircle * 0.5f), -ahead + Vector3.up * 0.3f, FxRamp.Violet, 1, 10, 60);
                    break;
                case VoidLordPose.Gather:
                {
                    // Frost drawn in from all round to the orb held out ahead.
                    if (puff)
                    {
                        var orb = chest + ahead * 0.8f;
                        var from = orb + (Vector3)(Random.insideUnitCircle.normalized * 1.4f);
                        Chips(from, orb - from, FxRamp.Cold, 1, 16, 20);
                    }
                    break;
                }
                case VoidLordPose.Exalt:
                case VoidLordPose.Raise:
                    // Stars and frost rising off the orb held high; the abyss begins to shake.
                    if (puff) Chips(chest + new Vector3(0, 1.4f, 0) + (Vector3)(Random.insideUnitCircle * 0.6f), Vector3.up, FxRamp.Cold, 1, 18, 50);
                    if ((attack.Id == "event_horizon" || attack.Id == "star_fall") && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.06f * progress);
                    break;
                case VoidLordPose.Spread:
                    // Motes of the void thrown off his spread cape all round.
                    if (puff)
                    {
                        float a = Random.value * 360;
                        var round = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad) * 0.6f, 0);
                        Chips(feet + new Vector3(0, 1f, 0) + round * 0.8f, round, FxRamp.Violet, 1, 14, 30);
                    }
                    break;
                case VoidLordPose.Fade:
                {
                    // The void swirling round him as he goes into it.
                    if (puff)
                    {
                        float a = Time.time * 9;
                        var from = feet + new Vector3(Mathf.Cos(a), 1.4f + Mathf.Sin(a) * 0.5f, 0) * 1.1f;
                        Chips(from, new Vector3(-Mathf.Sin(a), Mathf.Cos(a) * 0.5f, 0), FxRamp.Violet, 1, 12, 20);
                    }
                    break;
                }
                case VoidLordPose.Clench:
                {
                    // The floor drawn in towards him, trembling more as the hand shuts.
                    if (puff)
                    {
                        var from = feet + (Vector3)(Random.insideUnitCircle.normalized * 2.2f);
                        Chips(from, feet - from, FxRamp.Violet, 1, 18, 20);
                    }
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + (attack.Id == "gravity_share" || attack.Id == "black_holes" ? 0.07f : 0.03f) * progress);
                    break;
                }
            }
        }

        // Where one of his blows lands, the void and the cold of his own over the blow's shape; false for anyone else's.
        bool VoidLordLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != "void_lord") return false;
            if (BeatOf(hazard) is BossBeat beat) return VoidLordBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Violet, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            switch (id)
            {
                case "grasp":
                    // Claws of the void raked through the wedge and shut.
                    BlastLanded(hazard, FxRamp.Violet, sparks: false, chunks: false, light: false);
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.VoidClaw, at, c);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.06f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.18f);
                    Hear(Sound.Ice, at, 0.8f);
                    Hear(Sound.Heavy, at, 0.5f);
                    return true;
                case "star_fall":
                    // A star come down out of the dark, bursting into ice.
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.Comet, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                    Hear(Sound.Shatter, at, 0.6f);
                    return true;
                case "beam":
                case "void_lance":
                case "void_cross":
                    // A rift torn down the line (each arm of the cross its own); the lance a spear of ice thrown down it.
                    BlastLanded(hazard, FxRamp.Violet, sparks: false, chunks: false, light: false, wave: false);
                    c.Big = id == "void_lance";
                    AddBossFx(BossFx.Rift, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, id == "void_cross" ? 0.18f : 0.12f);
                    Hear(c.Big ? Sound.Ice : Sound.Zap, at, 0.8f);
                    return true;
                case "collapse":
                case "black_holes":
                    // The floor drawn into a point and thrown back out.
                    BlastLanded(hazard, FxRamp.Violet, sparks: false, chunks: false, light: false, wave: false);
                    c.Big = id == "black_holes";
                    AddBossFx(BossFx.Singularity, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, c.Big ? 0.2f : 0.14f);
                    Hear(Sound.Nova, at, c.Big ? 0.9f : 0.7f);
                    return true;
                case "event_horizon":
                case "void_ripple":
                    // Rings turning round the band, stars running round it.
                    BlastLanded(hazard, FxRamp.Violet, sparks: false, chunks: false, light: false);
                    c.Inner = hazard.Width * Ppu;
                    AddBossFx(BossFx.Horizon, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, id == "event_horizon" ? 0.22f : 0.1f);
                    Hear(Sound.Nova, at, id == "event_horizon" ? 1 : 0.6f);
                    return true;
            }
            // Any other of his blows: the shared landing and what the void does over it.
            return false;
        }
    }
}
