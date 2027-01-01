using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The samurai's pose from what she is doing, and all that joins one to the next (Docs/BossMotion.md; the poses are
    // SamuraiArt's). Moved here out of WorldView.Bosses.cs with her motion redone. ----
    sealed partial class WorldView
    {
        void AnimateSamurai(Body body, Vec2 facing, bool dead, bool moving, float speed)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<SamuraiMotion>(body);
            // Her end is drawn on its own (SamuraiFalls), from the pose she was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            bool walks = Walks(body, m, moving);
            float halted = SinceHalt(m, walks);
            int sector = Steady(m, facing);
            var pose = SamuraiPose.Idle;
            int frame = 0;
            _samuraiWind = World.BlossomWind(Mathf.Clamp(body.BossPhase, 1, 3));
            if (!dead && body.BossState != BossState.Dormant) _samuraiThere = Time.time;
            TrackSamuraiBlows();
            // Asked also while it runs its lines: the sheathing clicks on the way (WorldView.ShrineSamurai.cs).
            bool stroke = !dead && body.BossState != BossState.Roar && body.BossState != BossState.Stun && body.BossState != BossState.Groggy && body.BossState != BossState.Charge && !Entering(body) && SamuraiStrokePose(body, facing, ref sector, ref pose, ref frame);
            int Through(SamuraiPose p, float progress) => Mathf.Clamp(Mathf.FloorToInt(progress * SamuraiArt.FramesOf(p)), 0, SamuraiArt.FramesOf(p) - 1);
            if (dead)
            {
                // Dead before she was ever drawn.
            }
            else if (Entering(body))
            {
                // Sat on its heels; woken, it rises and its hand goes to the hilt (SamuraiPose.Seiza).
                (pose, frame) = (SamuraiPose.Seiza, EnterFrame(body, SamuraiArt.EnterFrames(body.EntersAgain)));
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.ShrineSamurai(TiredOf(body));
            else if (body.BossState == BossState.Roar)
            {
                // The blade drawn and raised, then shaking with the shout (2026-11-13, more frames: SamuraiArt).
                pose = SamuraiPose.Kiai;
                int rise = Mathf.FloorToInt(since / 0.035f);
                frame = rise < SamuraiArt.KiaiRise ? rise : SamuraiArt.KiaiRise + Mathf.FloorToInt(Time.time * 8) % 4;
            }
            else if (body.BossState == BossState.Charge || moving && speed > DartSpeed)
            {
                // The dash of a cut: low, the blade out and trailing. Darting in between attacks it runs as low but
                // with the blade still home and the hand on the hilt (2026-11-13: the blade no longer comes and goes
                // with every dart).
                // Running the line it cuts, the blade is out as in a dash of its own.
                pose = body.BossState == BossState.Charge || SamuraiCutsAsItRuns() ? SamuraiPose.Dash : SamuraiPose.Rush;
                sector = SectorOf(facing);
                // Pushed off from both feet, every time.
                if (m.Pose != (int)pose) m.DartedAt = Time.time;
                frame = Mathf.FloorToInt((Time.time - m.DartedAt) * 32) % SamuraiArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Stun)
            {
                // Its own flower fell on it (World.SamuraiBrokenSeconds): down on a knee over its own blade.
                pose = SamuraiPose.Broken;
                float down = SamuraiArt.BrokenFall * SamuraiArt.FrameSeconds(pose, 0);
                // At the end of it she pushes herself up on the blade and takes it home.
                float up = GetsUp(body, since, SamuraiArt.RiseSeconds, body.BossTook?.Id == "ougi" ? World.SamuraiBrokenSeconds : body.BossTook?.Id == "renka" ? World.RenkaBrokenSeconds : 0);
                frame = up >= 0 ? SamuraiArt.BrokenFall + SamuraiArt.BrokenHold + Mathf.Min(SamuraiArt.BrokenRise - 1, Mathf.FloorToInt(up * SamuraiArt.BrokenRise)) : since < down ? Mathf.FloorToInt(since / SamuraiArt.FrameSeconds(pose, 0)) : SamuraiArt.BrokenFall
                    + Mathf.FloorToInt((since - down) / SamuraiArt.FrameSeconds(pose, SamuraiArt.BrokenFall)) % SamuraiArt.BrokenHold;
            }
            else if (stroke)
            {
                // The blade out for every beat, and home for the one that opens them (WorldView.ShrineSamurai.cs).
            }
            else if (walks && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                pose = SamuraiPose.Walk;
                // A stride as long as the floor it covers.
                frame = Mathf.FloorToInt(m.Ran / SamuraiArt.StrideTiles * SamuraiArt.FramesOf(pose)) % SamuraiArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Telegraph && attack != null && attack.Shape == AttackShape.Counter)
            {
                // The noto stance (R1b): the blade home, low, the hand on the hilt, still; struck, the blade comes out at
                // once for the answer (World.CounterSeconds).
                if (body.Countered) (pose, frame) = (SamuraiPose.Pull, Through(SamuraiPose.Pull, (Time.time - body.CueAt) / World.CounterSeconds));
                else (pose, frame) = (SamuraiPose.Sheathe, SheatheFrame(since));
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                float length = TelegraphOf(body, attack);
                // A late blow (boost hold) holds its wind-up until the host's cue (WorldView.Cues.cs).
                since = WindSince(body, attack, since);
                float progress = Mathf.Clamp01(since / length);
                // The draw starts slow: held still in the stance, then the blade eased out of the scabbard over the last
                // part of the telegraph. A cut from above takes the stance and eases the blade out quickly, then raises it.
                // Between the runs of a chain of dashes (2026-11-13) the trailing blade goes home in a flash and is
                // eased out again: draw, sheathe, draw (before, the shorter wind-up stopped half way through the
                // stance and the blade simply vanished).
                if (body.BossAgain)
                {
                    float home = SamuraiArt.AgainSeconds;
                    if (since < home) (pose, frame) = (SamuraiPose.Again, Mathf.Min(SamuraiArt.FramesOf(SamuraiPose.Again) - 1, Mathf.FloorToInt(since / SamuraiArt.FrameSeconds(SamuraiPose.Again, 0))));
                    else (pose, frame) = (SamuraiPose.Pull, Through(SamuraiPose.Pull, (since - home) / Mathf.Max(0.05f, length - home)));
                }
                else if (FromAbove(attack))
                {
                    if (progress < 0.2f) (pose, frame) = (SamuraiPose.Stance, Through(SamuraiPose.Stance, progress / 0.2f));
                    else if (progress < 0.35f) (pose, frame) = (SamuraiPose.Pull, Through(SamuraiPose.Pull, (progress - 0.2f) / 0.15f));
                    else (pose, frame) = (SamuraiPose.Jodan, Through(SamuraiPose.Jodan, (progress - 0.35f) / 0.65f));
                }
                else if (progress < PullFrom) (pose, frame) = (SamuraiPose.Stance, Through(SamuraiPose.Stance, progress / PullFrom));
                else (pose, frame) = (SamuraiPose.Pull, Through(SamuraiPose.Pull, (progress - PullFrom) / (1 - PullFrom)));
            }
            else if (body.BossState == BossState.Recover && attack != null)
            {
                // Then all at once, each frame for its own time (SamuraiArt.FrameSeconds, the person's beat): the smear,
                // the cut held a moment, carried on and recovered; the blood shaken off; the blade turned and slid home;
                // the hand left on the hilt (zanshin), then let go.
                // The cut itself: down from overhead, round from behind out of a dash, right round for the turn, or the
                // plain draw across the front.
                // Its noto stance left alone: it straightens, open (World.CounterOpening); struck, it cut right round.
                if (attack.Shape == AttackShape.Counter && !body.Countered) (pose, frame) = (SamuraiPose.Idle, 0);
                var cut = attack.Shape == AttackShape.Counter ? SamuraiPose.Whirl
                    : FromAbove(attack) ? SamuraiPose.Kiri
                    : attack.Shape == AttackShape.Charge ? SamuraiPose.Sweep
                    : attack.Shape == AttackShape.Circle && attack.Target == AttackTarget.Self ? SamuraiPose.Whirl
                    : SamuraiPose.Draw;
                float left = attack.Shape == AttackShape.Counter && !body.Countered ? -1 : since;
                foreach (var part in new[] { cut, SamuraiPose.Chiburi, SamuraiPose.Noto })
                {
                    for (int f = 0; f < SamuraiArt.FramesOf(part) && left >= 0; f++)
                    {
                        left -= SamuraiArt.FrameSeconds(part, f);
                        if (left < 0) (pose, frame) = (part, f);
                    }
                    if (left < 0) break;
                }
            }

            // Round to where she means to face through the views between: at her leisure, or as fast as the time left to the
            // cut asks; the cut itself is always where it lands.
            bool turning = false;
            bool cuts = pose == SamuraiPose.Draw || pose == SamuraiPose.Sweep || pose == SamuraiPose.Whirl || pose == SamuraiPose.Kiri;
            if (cuts || pose == SamuraiPose.Dash || pose == SamuraiPose.Seiza || dead)
            {
                m.Shown = sector;
                m.TurningSince = -1;
            }
            else
            {
                if (pose == SamuraiPose.Idle) turning = TurnsHeadFirst(m, sector);
                sector = TurnTo(m, sector, pose == SamuraiPose.Rush ? 0
                : body.BossState == BossState.Telegraph && attack != null ? TelegraphOf(body, attack) - WindSince(body, attack, Time.time - body.BossSince) - 0.1f : 1);
            }

            if (pose == SamuraiPose.Idle && !dead)
            {
                float settled = SinceTurn(m, turning);
                // A blow felt while she stands open, not every one of them: one on top of it rocks her again from there.
                float felt = body.BossState == BossState.Dormant ? 99 : SinceBlow(m, body, SamuraiFlinchEvery, SamuraiArt.FlinchBack, SamuraiArt.FlinchSeconds);
                if (settled <= 0)
                {
                    // Turning where she stands: the head, then the body with the one foot and the other carried round.
                    pose = SamuraiPose.Turn;
                    // Which way, as her picture is drawn.
                    int way = SamuraiArt.Facing(sector, pose, 0).Mirrored ? -m.Way : m.Way, from = way > 0 ? 0 : SamuraiArt.TurnWays;
                    bool on = m.Pose == (int)SamuraiPose.Turn && m.Frame < 2 * SamuraiArt.TurnWays;
                    int tread = on ? m.Frame % SamuraiArt.TurnWays : 0;
                    if (!on) (m.Led, m.JointSince) = (sector, Time.time);
                    else if (tread == 0 && sector != m.Led || tread > 0 && Time.time - m.JointSince >= TurnSeconds / 2)
                        (tread, m.JointSince) = (1 + tread % SamuraiArt.TurnSteps, Time.time);
                    frame = from + tread;
                    m.Joints = 0;
                }
                else if (felt < SamuraiArt.FlinchSeconds) (pose, frame) = (SamuraiPose.Flinch, SamuraiArt.FlinchAt(felt));
                else if (settled < SamuraiArt.TurnSettles * SamuraiArt.SettleSeconds)
                    (pose, frame) = (SamuraiPose.Turn, 2 * SamuraiArt.TurnWays + Mathf.FloorToInt(settled / SamuraiArt.SettleSeconds));
                else if (halted < SamuraiArt.HaltFrames * SamuraiArt.HaltSeconds)
                    (pose, frame) = (SamuraiPose.Halt, SamuraiArt.HaltOf(m.HaltedRan / SamuraiArt.StrideTiles % 1) + Mathf.FloorToInt(halted / SamuraiArt.HaltSeconds));
                else
                {
                    // Breathing; every third breath the hand goes to the hilt and off it again.
                    float breath = Breathes(m, m.Pose == (int)SamuraiPose.Idle || m.Pose == (int)SamuraiPose.Habit, SamuraiBreath);
                    if (Mathf.FloorToInt(breath) % 3 == 2) pose = SamuraiPose.Habit;
                    frame = Through(pose, breath % 1);
                }
            }

            // The trunk turns with the cut: wound away from the viewer while it gathers, unwound toward the viewer as the
            // blade comes through, square again as it sheathes (SamuraiArt.TwistOf). The hand and the blade keep to the
            // way it faces whichever way the trunk is turned (2026-11-13: the aim), so the cut goes where the attack
            // does in all eight ways.
            // The turning draw takes her right round with it, once, the way the blade goes.
            int spun = pose == SamuraiPose.Whirl ? SamuraiSpun(m, frame) : 0;
            var (view, turned, aim) = SamuraiArt.Facing((sector - spun + 8) % 8, pose, frame);
            // Where the mouth of its scabbard is, for the glint before a draw and the click of the guard after.
            var hip = SamuraiArt.HipOf(view);
            body.Hip = new Vector3((turned ? -hip.X : hip.X) / (float)Sprites.PixelsPerUnit, -body.Feet + hip.Y / (float)Sprites.PixelsPerUnit, 0);
            // Only the last phase looks different (darker armour), so the first two share their pictures.
            int phase = body.BossPhase >= 3 ? 3 : 1;
            m.Phase = phase;
            m.Feet = body.Feet;
            int step = dead ? 0 : SamuraiJoint(m, pose, frame, cuts);
            var (fromPose, fromFrame, toPose, toFrame, joints) = ((SamuraiPose)m.From, m.FromFrame, (SamuraiPose)m.To, m.ToFrame, m.Joints);
            string key = step > 0 ? $"samurai/{view}/J/{fromPose}/{fromFrame}/{toPose}/{toFrame}/{step}of{joints}/{phase}/{aim}" : null;
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0)
                : 400000 + (((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0)) * 3 + aim + 1;
            if (code == body.Frame) return;
            body.Frame = code;
            key ??= $"samurai/{view}/{pose}/{frame}/{phase}/{aim}";
            System.Func<PixelImage> draw = () => step > 0 ? SamuraiArt.DrawJoint(view, fromPose, fromFrame, toPose, toFrame, step, joints, phase, aim) : SamuraiArt.Draw(view, pose, frame, phase, aim);
            // It stands on its foot line, with rows of the canvas under it for a step or the blade toward the viewer.
            var pivot = new Vector2(0.5f, SamuraiArt.Foot / (float)SamuraiArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Its white picture waits until a flash or an afterimage shows it (WhiteOf): most of its many frames are
            // never seen white, and making them all would hold half again as much memory.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + SamuraiArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // A breath at rest, and how often at most a blow rocks her.
        const float SamuraiBreath = 2.6f, SamuraiFlinchEvery = 1.4f;

        // What her drawing remembers of its own: when her dash began, when the turning draw did, and her armour.
        sealed class SamuraiMotion : AfterMotion
        {
            // The view she stood in when her head began to turn.
            public int Led;
            public float DartedAt, SpunAt;
            public int Phase = 1;
            // How far under her middle she stands: her end is drawn there too.
            public float Feet;
        }

        // How many views round the turning draw has taken her: all eight in the time the arc takes to fade, two frames of
        // the game to a view, and so back to where she faced as the blade is carried on.
        static int SamuraiSpun(SamuraiMotion m, int frame)
        {
            if (m.Pose != (int)SamuraiPose.Whirl || frame < m.Frame) m.SpunAt = Time.time;
            return Mathf.Min(8, Mathf.FloorToInt((Time.time - m.SpunAt) / JointSeconds)) % 8;
        }

        // The frame between two poses to draw now (1 and up), or 0 for the pose itself. A cut is never held up by one, nor
        // a dash.
        static int SamuraiJoint(BossMotion m, SamuraiPose pose, int frame, bool cuts)
        {
            var was = (SamuraiPose)m.Pose;
            bool held = cuts || pose == SamuraiPose.Dash || pose == SamuraiPose.Seiza;
            if (held) m.Joints = 0;
            bool loops = pose == SamuraiPose.Walk || pose == SamuraiPose.Idle || pose == SamuraiPose.Habit || pose == SamuraiPose.Flinch || pose == SamuraiPose.Turn || pose == SamuraiPose.Rush
                || pose == SamuraiPose.Kiai || pose == SamuraiPose.Sheathe || pose == SamuraiPose.Broken;
            bool stands = was == SamuraiPose.Idle || was == SamuraiPose.Habit || was == SamuraiPose.Flinch || was == SamuraiPose.Turn || was == SamuraiPose.Halt;
            bool runsOn = held || pose == was && (loops || frame >= m.Frame) || (stands || was == SamuraiPose.Walk && pose == SamuraiPose.Halt) && (pose == SamuraiPose.Idle || pose == SamuraiPose.Habit || pose == SamuraiPose.Flinch || pose == SamuraiPose.Turn || pose == SamuraiPose.Halt);
            // Down from whatever she was doing, not by way of standing straight first.
            int to = pose == SamuraiPose.Walk ? frame / 4 * 4 : pose == SamuraiPose.Broken && frame < 2 ? 2 : pose == SamuraiPose.Sheathe ? Mathf.Clamp(frame, 3, SamuraiArt.SheatheSettle) : frame;
            return JointStep(m, (int)pose, frame, runsOn, SamuraiLeaves(was, m.Frame), to, SamuraiJoints);
        }

        static readonly System.Func<int, int, int, int, int> SamuraiJoints = (from, at, to, then) => SamuraiArt.JointsBetween((SamuraiPose)from, at, (SamuraiPose)to, then);

        // The frame a pose is left from: a few of a walk's and one of rest, so there are not too many pictures to keep.
        static int SamuraiLeaves(SamuraiPose pose, int frame) => pose switch
        {
            SamuraiPose.Idle => 0,
            SamuraiPose.Walk => frame / 4 * 4,
            SamuraiPose.Rush or SamuraiPose.Dash => frame / 2 * 2,
            _ => frame,
        };

        // ---- Her end (Docs/BossMotion.md): thrown back, she catches herself on the blade; then she draws it up and slides it
        // home as after every fight, the guard clicks, the hand comes away, one knee gives and the hat goes down, and she
        // comes apart into blossom from the hat down. ----

        const float SamuraiFallLie = 0.5f, SamuraiFallFade = 1.5f;

        partial void SamuraiFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<SamuraiMotion>(id) ?? new SamuraiMotion();
            at.y -= m.Feet;
            var (last, held) = m.Pose < 0 ? (SamuraiPose.Idle, 0) : m.Joints > 0 ? ((SamuraiPose)m.From, m.FromFrame) : ((SamuraiPose)m.Pose, m.Frame);
            held = SamuraiLeaves(last, held);
            var (view, turned, aim) = SamuraiArt.Facing(m.Shown < 0 ? 6 : m.Shown, SamuraiPose.Fall, 0);
            int phase = m.Phase;
            var renderer = Renderer(_root.transform, "Fallen samurai", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            HearRoar(SamuraiId, at, 0.6f);
            Petals(at + new Vector3(0, 1.1f, 0), Vector3.zero, 14, 4, 1.4f, 0.4f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            ScreenFlash(new Color(1, 0.9f, 0.95f, 0.3f), 0.15f);

            // From whatever she was doing into it: thrown back is its fourth frame.
            const int Thrown = 3;
            int joints = SamuraiArt.JointsBetween(last, held, SamuraiPose.Fall, Thrown), shown = int.MinValue;
            float age = 0, shed = 0;
            var pivot = new Vector2(0.5f, SamuraiArt.Foot / (float)SamuraiArt.Height);
            var hip = SamuraiArt.HipOf(view);
            var guard = at + new Vector3((turned ? -hip.X : hip.X) / (float)Sprites.PixelsPerUnit, (hip.Y - 10) / (float)Sprites.PixelsPerUnit, 0);
            fall = new BossFall { Renderer = renderer, Goes = Goes };

            bool Goes()
            {
                // Counted frame by frame: while the last blow stops the picture, so does she.
                age += Mathf.Min(Time.deltaTime, 0.1f);
                float left = age;
                int frame = -joints;
                for (; frame < SamuraiArt.FallFrames - 1; frame++)
                {
                    float lasts = frame < 0 ? JointSeconds : SamuraiArt.FallSeconds(frame);
                    if (left < lasts) break;
                    left -= lasts;
                    if (frame == -1) frame = Thrown - 1;
                }
                bool still = frame == SamuraiArt.FallFrames - 1;
                if (still && left > SamuraiFallLie + SamuraiFallFade) return false;
                if (frame != shown)
                {
                    bool Reached(int f) => shown < f && frame >= f;
                    int step = frame + joints + 1;
                    renderer.sprite = frame < 0
                        ? Sprites.Get($"samurai/{view}/J/{last}/{held}/{SamuraiPose.Fall}/{Thrown}/{step}of{joints}/{phase}/{aim}", () => SamuraiArt.DrawJoint(view, last, held, SamuraiPose.Fall, Thrown, step, joints, phase, aim), pivot)
                        : Sprites.Get($"samurai/{view}/{SamuraiPose.Fall}/{frame}/{phase}/{aim}", () => SamuraiArt.Draw(view, SamuraiPose.Fall, frame, phase, aim), pivot);
                    if (Reached(SamuraiArt.FallKneels))
                    {
                        Hear(Sound.Thump, at, 0.8f);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                        Petals(at + new Vector3(0, 0.1f, 0), Vector3.zero, 6, 2.4f, 1, 0.5f);
                    }
                    if (Reached(SamuraiArt.FallCatches + 9)) Hear(Sound.SamuraiSlide, at, 0.8f);
                    if (Reached(SamuraiArt.FallClicks))
                    {
                        AddFlash(guard, 0.45f, Color.white, FlashKind.Impact);
                        Hear(Sound.SamuraiClick, at, 1);
                    }
                    shown = frame;
                }
                float gone = still ? Mathf.Clamp01((left - SamuraiFallLie) / SamuraiFallFade) : 0;
                if (gone > 0 && age > shed)
                {
                    // From the hat down.
                    shed = age + 0.05f;
                    Petals(at + new Vector3(0, Mathf.Lerp(1.6f, 0.2f, gone), 0), Vector3.up, 2, 1.2f, 1.5f, 0.45f);
                }
                renderer.color = new Color(1, 1 - 0.15f * gone, 1 - 0.08f * gone, 1 - gone * gone);
                return true;
            }
        }
    }
}
