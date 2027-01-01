using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The mad general Morg of the demon nest (2026-11-27, Docs/Bosses.md 미쳐 버린 장군 모르그): a commander gone
    // mad, still giving orders to an army that is no longer there. Unlike the black knight's slow lone hammer, every
    // attack is an order: the sword thrust to the sky and swept down to point, and fire falls where it points (the war
    // drums beat as he raises it); the blade driven into the floor and ghostly spears cross there; the banner pulled
    // from his back and planted, and the fire rings out from the pole; the banner waved over his head and his soldiers
    // come. He himself hardly moves: he raises a hand, points and shouts, and the blows are his men's. In the last
    // phase his madness shows: red mist off him, the blade white-hot. The army that answers him, step by step to the
    // drum, is in WorldView.GhostCompany.cs. ----
    sealed partial class WorldView
    {
        static readonly Color WarFireColor = new Color(1f, 0.5f, 0.15f);
        static readonly Color WarGhostColor = new Color(1f, 0.42f, 0.4f, 0.75f);
        static readonly Color BannerColor = new Color(0.6f, 0.1f, 0.13f);

        // Which blow follows each of its attacks (by the attack's id, boss_attacks.csv; an attack it does not know by
        // name by its shape).
        static GeneralPose GeneralBlowOf(BossAttack attack) => attack.Id switch
        {
            "cleave" or "ember_spiral" or "war_charge" or "hellfire" or "meteors" or "marked_volley" => GeneralPose.Command,
            "dark_cross" => GeneralPose.Stab,
            "flame_ring" => GeneralPose.Plant,
            "ember_wake" => GeneralPose.Stamp,
            _ => attack.Shape switch
            {
                AttackShape.Cone => GeneralPose.Cleave,
                AttackShape.Circle => GeneralPose.Command,
                AttackShape.Cross => GeneralPose.Stab,
                AttackShape.Ring => GeneralPose.Plant,
                AttackShape.Spiral or AttackShape.Burst => GeneralPose.Spin,
                _ => GeneralPose.Cleave,
            },
        };

        // How far through the telegraph the blow lands: at the end for his own blade (it meets the floor as the mark
        // fills), early for an order (he points, and the fire he calls lands as the marks fill).
        static float GeneralStrikeAt(BossAttack attack) => attack.Id == "hellfire" || attack.Id == "meteors" ? 0.45f : 1;

        static int GeneralBlowFrame(GeneralPose blow, float seconds)
        {
            for (int f = 0; f < GeneralArt.FramesOf(blow); f++)
            {
                seconds -= GeneralArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        void AnimateGeneral(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<GeneralMotion>(body);
            // His fall is drawn on its own (GeneralFalls), from the pose he was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            bool walks = Walks(body, m, moving);
            float halted = SinceHalt(m, walks);
            int sector = Steady(m, facing);
            var pose = GeneralPose.Idle;
            int frame = 0;
            body.Shape.color = Color.white;
            int Through(GeneralPose p, float progress) => Mathf.Clamp(Mathf.FloorToInt(progress * GeneralArt.FramesOf(p)), 0, GeneralArt.FramesOf(p) - 1);
            // A wind-up over the time it has: up in most of it, then held at the top, straining.
            (GeneralPose, int) WoundUp(GeneralPose windUp, float progress, float seconds)
            {
                const float Up = 0.8f;
                if (progress < Up) return (windUp, Through(windUp, progress / Up));
                return (GeneralPose.Hold, GeneralHeld(windUp, (progress - Up) * seconds));
            }
            if (dead)
            {
                // His fall is drawn on its own (GeneralFalls).
            }
            else if (Entering(body))
            {
                // Kneeling before his sword planted in the floor; woken, he rises, pulls it free and roars.
                pose = GeneralPose.Enter;
                frame = body.BossState == BossState.Dormant ? 0 : GeneralArt.EnterFrameAt((Time.time - body.BossSince) / body.EnterSeconds, body.EntersAgain);
                body.EnterFrame = body.BossState == BossState.Dormant ? -1 : frame;
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.General(TiredOf(body));
            else if (body.BossState == BossState.Telegraph && attack != null && attack.Shape == AttackShape.Summon)
            {
                // The banner hauled up over his head and waved: the soldiers' call.
                pose = GeneralPose.Rally;
                int rise = Mathf.FloorToInt(since / 0.05f);
                frame = rise < GeneralArt.RallyRise ? rise : GeneralArt.RallyRise + Mathf.FloorToInt((since - 0.05f * GeneralArt.RallyRise) / 0.085f) % GeneralArt.RallyWave;
            }
            else if (body.BossState == BossState.Roar)
            {
                pose = GeneralPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < GeneralArt.RoarRise ? rise : GeneralArt.RoarRise + Mathf.FloorToInt((since - 0.06f * GeneralArt.RoarRise) / 0.055f) % GeneralArt.RoarShake;
            }
            else if (body.BossState == BossState.Stun)
            {
                // Down over his sword, the finisher broken (GeneralArt.Beats.cs); up on it again in the last of the stun.
                pose = GeneralPose.Broken;
                float up = GetsUp(body, since, GeneralArt.RiseSeconds, body.BossTook?.Id == "ghost_cavalry" ? World.CavalryBrokenSeconds : body.BossTook?.Id == "meteors" ? World.VolleyBrokenSeconds : 0);
                int fallen = Mathf.FloorToInt(since / 0.055f);
                frame = up >= 0 ? GeneralArt.BrokenFall + GeneralArt.BrokenHold + Mathf.Min(GeneralArt.BrokenRise - 1, Mathf.FloorToInt(up * GeneralArt.BrokenRise))
                    : fallen < GeneralArt.BrokenFall ? fallen : GeneralArt.BrokenFall + Mathf.FloorToInt((since - 0.055f * GeneralArt.BrokenFall) / 0.15f) % GeneralArt.BrokenHold;
            }
            else if (body.BossState == BossState.Charge)
            {
                pose = GeneralPose.Charge;
                frame = Mathf.FloorToInt(m.Ran / GeneralArt.RunTiles * GeneralArt.FramesOf(pose)) % GeneralArt.FramesOf(pose);
            }
            else if (body.BossState != BossState.Dormant && (body.BossState != BossState.Telegraph || attack?.Shape == AttackShape.Beats) && GeneralStrokePose(m, ref sector, ref pose, ref frame))
            {
                // An order of his company on its way, or just given (WorldView.GhostCompany.cs).
            }
            else if (walks && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                pose = GeneralPose.Walk;
                frame = Mathf.FloorToInt(m.Ran / GeneralArt.StrideTiles * GeneralArt.FramesOf(pose)) % GeneralArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Telegraph && attack != null && attack.Shape != AttackShape.Beats)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                if (attack.Shape == AttackShape.Charge)
                {
                    (pose, frame) = (GeneralPose.Brace, Through(GeneralPose.Brace, progress));
                }
                else
                {
                    var blow = GeneralBlowOf(attack);
                    var windUp = GeneralArt.WindUpOf(blow);
                    float strikeAt = GeneralStrikeAt(attack);
                    int strike = GeneralArt.StrikeFrame(blow);
                    float swing = strike * GeneralArt.FrameSeconds(blow, 0);
                    float wound = strikeAt - Mathf.Min(0.5f * strikeAt, swing / TelegraphOf(body, attack));
                    if (progress < wound) (pose, frame) = WoundUp(windUp, progress / wound, wound * TelegraphOf(body, attack));
                    else
                    {
                        int f = GeneralBlowFrame(blow, (progress - wound) * TelegraphOf(body, attack));
                        if (strikeAt >= 1) (pose, frame) = (blow, f < 0 ? strike - 1 : Mathf.Min(strike - 1, f));
                        else if (f >= 0) (pose, frame) = (blow, f);
                    }
                }
            }
            else if (body.BossState == BossState.Recover && attack != null && attack.Shape != AttackShape.Beats)
            {
                if (attack.Shape == AttackShape.Charge)
                {
                    int back = GeneralArt.FramesOf(GeneralPose.Brace) - 1 - Mathf.FloorToInt(since / 0.06f);
                    if (back >= 0) (pose, frame) = (GeneralPose.Brace, back);
                }
                else if (GeneralStrikeAt(attack) >= 1 && attack.Shape != AttackShape.Summon)
                {
                    var blow = GeneralBlowOf(attack);
                    int strike = GeneralArt.StrikeFrame(blow);
                    float left = since;
                    for (int k = strike; k < GeneralArt.FramesOf(blow); k++)
                    {
                        left -= GeneralArt.FrameSeconds(blow, k);
                        if (left >= 0) continue;
                        (pose, frame) = (blow, k);
                        break;
                    }
                }
            }

            // The body turns with the motion: away from the viewer as the sword is drawn back; all the way round, a
            // view a frame, in the spin.
            bool spins = GeneralArt.Spinning(pose, frame);
            sector = spins ? (sector + frame) % 8 : Twist(sector, GeneralArt.TwistOf(pose, frame));
            bool blows = pose == GeneralPose.Cleave || pose == GeneralPose.Command || pose == GeneralPose.Stab || pose == GeneralPose.Plant || pose == GeneralPose.Spin || pose == GeneralPose.Stamp || pose == GeneralPose.About;
            bool struck = blows && frame >= GeneralArt.StrikeFrame(pose);
            // Setting out another way than he faces, he goes round on his feet first.
            bool rounds = !dead && pose == GeneralPose.Walk && m.Shown >= 0 && (ViewsApart(m.Shown, sector) > 1
                || m.Pose == (int)GeneralPose.Turn && m.Frame % GeneralArt.TurnWays < 1 + GeneralArt.TurnSteps + GeneralPlants);
            bool turning = false;
            // In the swing he comes round as fast as the sword does, and by the strike he faces where he points.
            if (dead) sector = Mathf.Max(0, m.Shown);
            else if (pose == GeneralPose.Enter || spins || struck && m.Pose == (int)pose && m.Frame < GeneralArt.StrikeFrame(pose)) m.Shown = sector;
            else
            {
                if (pose == GeneralPose.Idle || rounds) turning = TurnsHeadFirst(m, sector);
                sector = TurnTo(m, sector, blows || pose == GeneralPose.Charge ? 0 : 1);
            }

            var (view, turned) = BossSectors[sector];
            if (rounds) GeneralRounds(m, sector, turned, SinceTurn(m, turning), ref pose, ref frame);
            else if (pose == GeneralPose.Idle && !dead) GeneralStands(m, body, sector, turned, SinceTurn(m, turning), halted, ref pose, ref frame);

            // He is drawn two ways: himself, and mad (from the third phase).
            int phase = body.BossPhase >= 3 ? 3 : 1;
            m.Phase = phase;
            m.Feet = body.Feet;
            var last = (GeneralPose)m.Pose;
            int lastFrame = m.Frame;
            int step = dead ? 0 : GeneralJoint(m, pose, frame, blows && !struck);
            var (fromPose, fromFrame, toPose, toFrame, joints) = ((GeneralPose)m.From, m.FromFrame, (GeneralPose)m.To, m.ToFrame, m.Joints);
            string key = step > 0 ? $"general/{view}/J/{fromPose}/{fromFrame}/{toPose}/{toFrame}/{step}of{joints}/{phase}" : null;
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0)
                : 700000 + ((((int)pose * 8 + (int)view) * 512 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            // A foot coming down as he goes; his feet shuffling round on the spot are quiet.
            if (pose == GeneralPose.Walk && walks && GeneralArt.StepsDown(frame) && body.KnightStep != frame) Hear(Sound.Step, body.Position, 0.6f);
            body.KnightStep = pose == GeneralPose.Walk ? frame : -1;
            if (blows && pose != GeneralPose.Stamp && pose != GeneralPose.About)
            {
                // The swing begins: a whoosh of flame; the spin roars round with each turn.
                if (!struck && last != pose) HearSwing(body, 1);
                if (spins && frame > 0 && frame % 4 == 0 && lastFrame != frame) HearSwing(body, 0.8f, 0.1f);
                // The order given: a horn-like roar as the sword comes down to point.
                if (pose == GeneralPose.Command && struck && last == pose && lastFrame < GeneralArt.StrikeFrame(pose))
                {
                    HearRoar(body.Id, body.Position, 0.5f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.08f);
                }
            }
            body.Frame = code;
            key ??= $"general/{view}/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => step > 0 ? GeneralArt.DrawJoint(view, fromPose, fromFrame, toPose, toFrame, step, joints, phase) : GeneralArt.Draw(view, pose, frame, phase);
            var pivot = new Vector2(0.5f, GeneralArt.Floor / (float)GeneralArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Its white copy only when a blow lights it up: he has many frames, and a phone keeps them all.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + GeneralArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // How long a breath of his lasts, and in his madness; how often a blow rocks him; how long he stands before he does
        // something of his own, and between one such thing and the next.
        const float GeneralBreath = 2.2f, GeneralPant = 1.3f, GeneralFlinchEvery = 1.6f, GeneralIdles = 1.6f, GeneralIdlesAgain = 4.5f, GeneralHabitFrame = 0.07f;

        // How many frames of his weight coming down the new way are seen before he walks on, and how far he must have walked
        // to have a stop to make.
        const int GeneralPlants = 2;
        const float GeneralHalts = 0.3f;

        // What he remembers of his own.
        sealed class GeneralMotion : AfterMotion
        {
            // The view he stood in when his head began to turn.
            public int Led;
            // The order he is winding up for, when he began to, and whether straight from the last one.
            public GeneralStroke Stroke;
            public float Began;
            public int Again = -1;
            // What he does standing about: which, since when (or -1), and the next no sooner than this.
            public int Habit;
            public float HabitSince = -1, HabitNext;
            public int Phase = 1;
            // How far under the middle of him his feet are, for his fall to be drawn on the same floor.
            public float Feet;
        }

        // Going round on his feet (GeneralArt.TurnPose), this long since he came round (under nothing: still on his way): his
        // head, his feet one after the other, and his weight down on the one set the new way. Which way is as his picture is
        // drawn.
        static void GeneralTreads(GeneralMotion m, int sector, bool turned, float settled, ref GeneralPose pose, ref int frame)
        {
            pose = GeneralPose.Turn;
            int from = (turned ? -m.Way : m.Way) > 0 ? 0 : GeneralArt.TurnWays;
            if (settled > 0)
            {
                frame = from + 1 + GeneralArt.TurnSteps + Mathf.Min(GeneralArt.TurnSettles - 1, Mathf.FloorToInt(settled / GeneralArt.SettleSeconds));
                return;
            }
            bool on = m.Pose == (int)GeneralPose.Turn && m.Frame % GeneralArt.TurnWays <= GeneralArt.TurnSteps;
            int tread = on ? m.Frame % GeneralArt.TurnWays : 0;
            if (!on) (m.Led, m.JointSince) = (sector, Time.time);
            else if (tread == 0 && sector != m.Led || tread > 0 && Time.time - m.JointSince >= TurnSeconds / 2)
                (tread, m.JointSince) = (1 + tread % GeneralArt.TurnSteps, Time.time);
            frame = from + tread;
            m.Joints = 0;
        }

        // Setting out another way: round on his feet, his weight on the foot set there, and then his first step.
        static void GeneralRounds(GeneralMotion m, int sector, bool turned, float settled, ref GeneralPose pose, ref int frame)
        {
            if (settled < GeneralPlants * GeneralArt.SettleSeconds) GeneralTreads(m, sector, turned, settled, ref pose, ref frame);
            else frame = 0;
            m.Ran = 0;
        }

        // Nothing to do: he turns where he stands, is rocked by a blow, comes to a stand out of his walk; or he breathes, and
        // now and then raps his sword on the floor, waves up men who are not there or glares at somebody.
        void GeneralStands(GeneralMotion m, Body body, int sector, bool turned, float settled, float halted, ref GeneralPose pose, ref int frame)
        {
            float now = Time.time;
            var was = (GeneralPose)m.Pose;
            // A blow felt while he stands open, not every one of them: one on top of it rocks him again from there.
            float felt = body.BossState == BossState.Dormant ? 99 : SinceBlow(m, body, GeneralFlinchEvery, GeneralArt.FlinchBack, GeneralArt.FlinchSeconds);
            if (settled <= 0)
            {
                GeneralTreads(m, sector, turned, settled, ref pose, ref frame);
                m.HabitSince = -1;
                return;
            }
            bool rests = was == GeneralPose.Idle || was == GeneralPose.Habit;
            if (!rests)
            {
                m.HabitSince = -1;
                m.HabitNext = Mathf.Max(m.HabitNext, now + GeneralIdles);
            }
            if (felt < GeneralArt.FlinchSeconds)
            {
                (pose, frame) = (GeneralPose.Flinch, GeneralArt.FlinchAt(felt));
                return;
            }
            if (settled < GeneralArt.TurnSettles * GeneralArt.SettleSeconds)
            {
                GeneralTreads(m, sector, turned, settled, ref pose, ref frame);
                return;
            }
            if (halted < GeneralArt.HaltFrames * GeneralArt.HaltSeconds && m.HaltedRan > GeneralHalts)
            {
                (pose, frame) = (GeneralPose.Halt, GeneralArt.HaltOf(m.HaltedRan / GeneralArt.StrideTiles % 1) + Mathf.FloorToInt(halted / GeneralArt.HaltSeconds));
                return;
            }
            float breath = Breathes(m, was == GeneralPose.Idle, body.BossPhase >= 3 ? GeneralPant : GeneralBreath);
            frame = Mathf.FloorToInt(breath * GeneralArt.FramesOf(pose)) % GeneralArt.FramesOf(pose);
            // From the bottom of a breath, so it begins where he stands at rest.
            if (m.HabitSince < 0 && rests && now > m.HabitNext && frame == 0)
            {
                m.HabitSince = now;
                m.Habit = (m.Habit + 1) % GeneralArt.HabitKinds;
            }
            if (m.HabitSince < 0) return;
            int does = Mathf.FloorToInt((now - m.HabitSince) / GeneralHabitFrame);
            if (does < GeneralArt.HabitFrames) (pose, frame) = (GeneralPose.Habit, m.Habit * GeneralArt.HabitFrames + does);
            else
            {
                m.HabitSince = -1;
                // Nobody came when he waved: a breath later he glares about for them.
                m.HabitNext = now + (m.Habit == 1 ? GeneralIdles : GeneralIdlesAgain);
            }
        }

        // The top of a wind-up held for this long: a breath held, the arm trembling.
        static int GeneralHeld(GeneralPose windUp, float seconds) => GeneralArt.HoldOf(windUp) + Mathf.FloorToInt(Mathf.Max(0, seconds) / 0.075f) % GeneralArt.HoldFrames;

        // The frame between two poses to draw now (1 and up), or 0 for the pose itself. A blow on its way down is never
        // held up by one.
        static int GeneralJoint(BossMotion m, GeneralPose pose, int frame, bool swings)
        {
            var was = (GeneralPose)m.Pose;
            bool held = swings || pose == GeneralPose.Enter || pose == GeneralPose.Charge;
            if (held) m.Joints = 0;
            bool rounds = pose == GeneralPose.Walk || pose == GeneralPose.Idle || pose == GeneralPose.Roar || pose == GeneralPose.Rally || pose == GeneralPose.Broken || pose == GeneralPose.Turn || pose == GeneralPose.Flinch;
            // One thing he does standing into another: each begins from about where the last left him.
            static bool Stands(GeneralPose p) => p == GeneralPose.Idle || p == GeneralPose.Flinch || p == GeneralPose.Turn || p == GeneralPose.Halt;
            bool runsOn = held || pose == was && (rounds || frame >= m.Frame || pose == GeneralPose.Hold && frame / GeneralArt.HoldFrames == m.Frame / GeneralArt.HoldFrames)
                || pose == GeneralPose.Idle && was == GeneralPose.Habit && m.Frame % GeneralArt.HabitFrames >= GeneralArt.HabitFrames - 2
                || pose == GeneralPose.Habit && was == GeneralPose.Idle || Stands(pose) && Stands(was) || pose == GeneralPose.Halt && was == GeneralPose.Walk;
            // Down from whatever he was doing, not by way of standing straight first.
            int to = pose == GeneralPose.Walk ? frame / 4 * 4 : pose == GeneralPose.Broken && frame < 2 ? 2 : frame;
            return JointStep(m, (int)pose, frame, runsOn, GeneralLeaves(was, m.Frame), to, GeneralJoints);
        }

        static readonly System.Func<int, int, int, int, int> GeneralJoints = (from, at, to, then) => GeneralArt.JointsBetween((GeneralPose)from, at, (GeneralPose)to, then);

        // The frame a pose is left from: a few of one that goes round and round, so there are not too many pictures to keep.
        static int GeneralLeaves(GeneralPose pose, int frame) => pose switch
        {
            GeneralPose.Idle => 0,
            GeneralPose.Walk => frame / 4 * 4,
            GeneralPose.Charge => frame / 3 * 3,
            GeneralPose.Hold => frame / GeneralArt.HoldFrames * GeneralArt.HoldFrames,
            GeneralPose.Broken when frame >= GeneralArt.BrokenFall && frame < GeneralArt.BrokenFall + GeneralArt.BrokenHold => GeneralArt.BrokenFall,
            GeneralPose.Rally when frame >= GeneralArt.RallyRise => GeneralArt.RallyRise + (frame - GeneralArt.RallyRise) / 2 * 2,
            GeneralPose.Roar when frame >= GeneralArt.RoarRise => GeneralArt.RoarRise,
            GeneralPose.Habit => frame / 3 * 3,
            _ => frame,
        };

        // ---- His end (Docs/BossMotion.md): knocked back, he catches himself and gives one last order, dragging the sword up
        // to point it. Nobody answers. The arm sinks, his knees go, and he falls on his face, the banner down over him. The
        // red of him greys and fades. ----

        const float GeneralFallLie = 0.9f, GeneralFallFade = 0.8f;

        partial void GeneralFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<GeneralMotion>(id) ?? new GeneralMotion();
            // On the way to another pose when it came: from the one he was leaving.
            var (last, held) = m.Pose < 0 ? (GeneralPose.Idle, 0) : m.Joints > 0 ? ((GeneralPose)m.From, m.FromFrame) : ((GeneralPose)m.Pose, m.Frame);
            held = GeneralLeaves(last, held);
            var (view, turned) = BossSectors[m.Shown < 0 ? 6 : m.Shown];
            int phase = m.Phase;
            // Where his middle was, with his feet as far under it as before (the pivot): the floor under him does not jump.
            var renderer = Renderer(_root.transform, "Fallen general", null, Color.white);
            renderer.transform.localPosition = at;
            at -= new Vector3(0, m.Feet, 0);
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            HearRoar(GeneralId, at, 0.7f);
            Hear(Sound.Break, at, 0.5f);
            Bits(at + new Vector3(0, 1.8f, 0), Vector3.up, WarFireColor, 6);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
            ScreenFlash(new Color(1, 0.9f, 0.85f, 0.3f), 0.15f);

            void Down(float wide, float shake, int bits)
            {
                Bits(at + new Vector3(wide, 0, 0), new Vector3(1, 0.2f, 0), DustColor, bits);
                Bits(at + new Vector3(-wide, 0, 0), new Vector3(-1, 0.2f, 0), DustColor, bits);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
                Hear(Sound.Thump, at, 0.9f);
            }

            // From whatever he was doing into it: the second frame of it, already on his heels.
            const int Into = 2;
            int joints = GeneralArt.JointsBetween(last, held, GeneralPose.Fall, Into), shown = int.MinValue;
            float age = 0;
            var pivot = new Vector2(0.5f, (GeneralArt.Floor + m.Feet * Sprites.PixelsPerUnit) / GeneralArt.Height);
            fall = new BossFall { Renderer = renderer, Goes = Goes };

            bool Goes()
            {
                // Counted frame by frame: while the last blow stops the picture, so does he.
                age += Mathf.Min(Time.deltaTime, 0.1f);
                float left = age;
                int frame = -joints;
                for (; frame < GeneralArt.FallFrames - 1; frame++)
                {
                    float lasts = frame < 0 ? JointSeconds : GeneralArt.FallSeconds(frame);
                    if (left < lasts) break;
                    left -= lasts;
                    if (frame == -1) frame = Into - 1;
                }
                bool still = frame == GeneralArt.FallFrames - 1;
                if (still && left > GeneralFallLie + GeneralFallFade) return false;
                if (frame != shown)
                {
                    bool Reached(int f) => shown < f && frame >= f;
                    int step = frame + joints + 1;
                    renderer.sprite = frame < 0
                        ? Sprites.Get($"general/{view}/J/{last}/{held}/{GeneralPose.Fall}/{Into}/{step}of{joints}/{phase}", () => GeneralArt.DrawJoint(view, last, held, GeneralPose.Fall, Into, step, joints, phase), pivot)
                        : Sprites.Get($"general/{view}/{GeneralPose.Fall}/{frame}/{phase}", () => GeneralArt.Draw(view, GeneralPose.Fall, frame, phase), pivot);
                    // The last order: a shout with nothing left in it.
                    if (Reached(GeneralArt.FallPoints)) HearRoar(GeneralId, at, 0.3f);
                    if (Reached(GeneralArt.FallKneels)) Down(0.5f, 0.15f, 3);
                    if (Reached(GeneralArt.FallSlumps))
                    {
                        Down(0.9f, 0.28f, 5);
                        Hear(Sound.Break, at, 0.6f);
                        AddFlash(at, 2.2f, DustColor, FlashKind.Ring);
                    }
                    shown = frame;
                }
                float grey = still ? Mathf.Clamp01(left / 0.7f) : 0, gone = still ? Mathf.Clamp01((left - GeneralFallLie) / GeneralFallFade) : 0;
                renderer.color = new Color(1 - 0.4f * grey, 1 - 0.4f * grey, 1 - 0.4f * grey, 1 - gone);
                return true;
            }
        }

        // While he winds up: the war drums beat faster and faster as the sword goes up for an order, embers stream
        // off the raised blade; the banner's cloth throws sparks as it is hoisted; dust is kicked up behind before a
        // run; in the last phase a red mist of madness comes off him.
        void GeneralExtras(Body body, EntityView view)
        {
            (_readsBoss, _readsBossAt) = (body, Time.time);
            var attack = view.BossAttack;
            _generalPhase = view.Phase;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var chest = feet + new Vector3(0, 1.4f, 0);
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            if (view.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                var blow = attack.Shape == AttackShape.Charge ? GeneralPose.Charge : attack.Shape == AttackShape.Summon ? GeneralPose.Rally : GeneralBlowOf(attack);
                switch (blow)
                {
                    case GeneralPose.Command:
                    case GeneralPose.Rally:
                    {
                        // The drums: a beat every so often, quickening toward the order. Not over an order to his
                        // company, whose own drum is what is read.
                        float beat = Mathf.Lerp(0.36f, 0.14f, progress);
                        if (Time.time >= body.DrumAt && attack.Beats.Count == 0)
                        {
                            body.DrumAt = Time.time + beat;
                            Hear(Sound.Thump, feet, 0.55f + 0.35f * progress);
                            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.04f * progress);
                        }
                        if (puff) Chips(feet + new Vector3(Random.Range(-0.3f, 0.3f), 3f, 0), Vector3.up, blow == GeneralPose.Rally ? FxRamp.Danger : FxRamp.Fire, 1);
                        break;
                    }
                    case GeneralPose.Plant:
                        if (puff && progress > 0.35f) Chips(feet + new Vector3(Random.Range(-0.4f, 0.4f), 2.8f, 0), Vector3.up, FxRamp.Fire, 1);
                        break;
                    case GeneralPose.Stab:
                        // Ghostly spearmen's breath gathering at his feet.
                        if (puff && progress > 0.4f) Chips(feet + (Vector3)(Random.insideUnitCircle * 1.6f), Vector3.up, FxRamp.Danger, 1);
                        break;
                    case GeneralPose.Spin:
                        if (puff) Bits(feet + (Vector3)(Random.insideUnitCircle.normalized * 1.8f), Vector3.zero - (Vector3)(Random.insideUnitCircle.normalized), DustColor, 1);
                        break;
                    case GeneralPose.Charge:
                        if (puff) Bits(feet - ahead * 0.8f, -ahead + Vector3.up * 0.3f, DirtColor, 2);
                        break;
                }
            }
            if (view.BossState == BossState.Charge)
            {
                var moved = body.Position - body.LastPosition;
                SpeedLines(feet, moved);
                if (puff) Chips(feet + new Vector3(0, 0.8f, 0), -moved, FxRamp.Fire, 3, 18);
            }
            // His madness in the last phase: red mist curling off him.
            if (view.Phase >= 3 && puff && Random.value < 0.5f) Bits(chest + (Vector3)(Random.insideUnitCircle * 0.6f), Vector3.up, RageColor, 1);
        }

        // Where one of his blows lands, fire of his own over the blow's shape burning; false for anyone else's.
        bool GeneralLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != "mad_general") return false;
            if (BeatOf(hazard) is BossBeat beat)
            {
                // Every beat is his company's.
                return GeneralBeatLanded(hazard, beat);
            }
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Fire, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            switch (id)
            {
                // The volley of bands (R4a) lands as plain fire along each band, not one call of fire the band's length.
                case "meteors" when hazard.Shape == HazardShape.Line:
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                    return true;
                case "hellfire":
                case "meteors":
                {
                    // Fire called down where he pointed: an explosion and flames left burning; the volley's arrows
                    // break and fly.
                    bool volley = id == "meteors";
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false);
                    c.Count = volley ? 2 : 1;
                    AddBossFx(BossFx.FireCall, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, volley ? 0.16f : 0.12f);
                    Hear(volley ? Sound.Shoot : Sound.Boom, at, 0.7f);
                    return true;
                }
                case "dark_cross":
                {
                    // Ghostly spears thrust up along the arm from its middle outward, their afterimages lifting off.
                    BlastLanded(hazard, null, sparks: false);
                    c.Ramp = FxRamp.Danger;
                    AddBossFx(BossFx.Spears, at, c);
                    Cracks(at + along * hazard.Size * 0.5f, 1.4f, 4);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
                    Hear(Sound.Hammer, at, 0.8f);
                    HearRoar("mad_general", at, 0.35f);
                    return true;
                }
                case "flame_ring":
                case "ember_wake":
                {
                    // Fire running round the band from the planted banner (or the struck floor): rows of flame, soot
                    // under them, sparks rising.
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false);
                    c.Inner = hazard.Width * Ppu;
                    c.Dir = 90;
                    AddBossFx(BossFx.FireBand, at, c);
                    if (id == "flame_ring")
                    {
                        Impact(at, 0.7f);
                        Hear(Sound.Boom, at, 0.8f);
                    }
                    else HearNova(at, 0.5f, SpellElement.Fire);
                    return true;
                }
            }
            // Any other of his blows: the shared landing, in fire. In his last phase a blow of the blade (a wedge)
            // shows the white-hot blade through it too, as the cleave does (F2).
            BlastLanded(hazard, FxRamp.Fire);
            if (hazard.Shape == HazardShape.Cone && _generalPhase >= 3 && hazard.Id < StagedIds)
            {
                c.Width = hazard.Width;
                c.Big = true;
                c.Plain = true;
                AddBossFx(BossFx.Cleave, at, c);
                WhiteBlades++;
            }
            return true;
        }

        // His phase, for the blade white-hot in the last.
        int _generalPhase = 1;
        // For the playtest: blows other than the cleave that showed the white-hot blade.
        public int WhiteBlades { get; private set; }

        // The banner's wooden pole, for the arrows' shafts.
        static readonly Color ArrowShaftColor = new Color(0.28f, 0.18f, 0.13f);
    }
}
