using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The apostle of the black wings (EB10, Docs/Bosses.md 검은 날개의 사도): a fencer with two black wings in the
    // temple's court at night. The six lanterns flare one after another and it comes down before the last. In the fight
    // one of them burns at a time, and its feathers, stuck in the floor, fly back to that one; shut in its wings nothing
    // reaches it from ahead; the sky falls in walls of feathers; and its judgment writes the erased name over the whole
    // court. The rules are World.FallenApostle.cs and .Quills.cs, its beats WorldView.FallenApostle.Beats.cs, the
    // pictures FallenApostleArt. ----
    sealed partial class WorldView
    {
        const string ApostleId = "fallen_apostle";
        // How much of the first entrance the lanterns take before it is seen.
        const float LanternsFirst = 0.36f;
        const int MostPlumes = 90;
        const float PlumeFalls = 0.38f, PlumeHigh = 7, PlumeStands = 0.4f;

        static readonly Color ApostleViolet = KyleColor(FallenApostleArt.Violet);
        static readonly Color ApostleLilac = KyleColor(FallenApostleArt.Lilac);
        static readonly Color ApostleInk = new Color(0.16f, 0.12f, 0.26f);

        Vector3 _apostleHead, _apostleTip, _apostleWingRight, _apostleWingLeft;
        float _apostleCued = -1, _apostleGhostAt, _apostleMoltAt, _apostleShedAt;
        (BossState State, string Attack) _apostleWas;
        Vector3 _apostleStood;
        SpriteRenderer _apostleGuard, _apostleGuardRim;
        readonly Dictionary<int, FallenApostleArt.Joints> _apostleJoints = new Dictionary<int, FallenApostleArt.Joints>();
        // How it was drawn last when it fell.
        (ApostlePose Pose, int Frame) _apostleLeft;
        float _apostleLeaves, _apostleLeftAt;

        // What it remembers of its own: how far its wings are tilted into a turn (-2 to its right, 2 to its left) and since
        // how long, how far through a beat they are, the frame drawn last (one between two poses too), and where.
        sealed class ApostleMotion : BossMotion
        {
            public float Bank, Banking, Beats, Feet;
            public int Drawn, Sector = 6;
            // When a turn of it came to rest and which way it went; the breath up to which it lets its feathers be.
            public float SettledAt = -9;
            public int Settles, Plain;
            public bool Turning, Jumps;
        }

        // How long its wings tilt before it turns, the fastest they beat (a second), a breath, how often a blow rocks it.
        const float ApostleBanks = 0.09f, ApostleBeats = 2.4f, ApostleBreath = 2.2f, ApostleFlinchEvery = 1.5f, ApostleSettles = 0.22f;

        // For the playtest: blows its shut wings turned aside, walls of feathers that came down, stuck feathers drawn, whether the judgment's name is up, and how often it fell.
        public int ApostleParries { get; private set; }
        public int ApostleWalls { get; private set; }
        public int ApostleQuills { get; private set; }
        public int ApostlePointers { get; private set; }
        public int ApostleLampsLit => _client.Props().Count(p => p.Kind == PropKind.Lamp && p.Lit);
        public bool ApostleNameShown => NameShown && SceneName == "nameless_judgment";
        public bool ApostleGuardShown => _apostleGuard != null && _apostleGuard.enabled;
        public bool ApostleCourtStands => _apostleSeal != null && _apostleSeal.enabled;
        public int ApostleFell { get; private set; }
        public int ApostleBurns { get; private set; }

        // The frame of a pose this far into it from a frame on, each for its own time; -1 once it is over.
        static int ApostleFrameFrom(ApostlePose pose, int from, float since)
        {
            for (int f = from; f < FallenApostleArt.FramesOf(pose); f++)
            {
                since -= FallenApostleArt.FrameSeconds(pose, f);
                if (since < 0) return f;
            }
            return -1;
        }

        // The frame between two poses it is on its way through, or the pose's own. winds: seconds left of a wind-up.
        int ApostleJoint(ApostleMotion m, ApostlePose pose, int frame, float winds)
        {
            var last = (ApostlePose)Mathf.Max(0, m.Pose);
            int count = FallenApostleArt.FramesOf(pose);
            bool loops = pose == ApostlePose.Idle || pose == ApostlePose.Walk || pose == ApostlePose.Spent || pose == ApostlePose.Roar || pose == ApostlePose.Broken;
            // A blow is never waited for.
            bool blows = FallenApostleArt.StrikeFrame(pose) > 0;
            bool runsOn = m.Pose < 0 || pose == ApostlePose.Enter || blows || last == pose && !m.Jumps && (loops || frame >= m.Frame);
            // What it leaves and comes to is told in a few frames only, so there are not too many pictures to keep.
            int Near(ApostlePose p, int f)
            {
                int level = FallenApostleArt.Level(f), tilt = f - level;
                return p switch
                {
                    ApostlePose.Idle => tilt + level / 8 * 8,
                    ApostlePose.Walk => tilt + level / 3 * 3,
                    ApostlePose.Spent => level / 4 * 4,
                    ApostlePose.Roar => level < FallenApostleArt.RoarFrom ? level / 3 * 3 : FallenApostleArt.RoarFrom,
                    _ => FallenApostleArt.FrameSeconds(p, 0) > 0 ? f : f / 2 * 2,
                };
            }
            int at = m.Joints > 0 ? m.Drawn : Near(last, m.Frame), to = frame;
            if (!runsOn)
            {
                // By the time it is through it is a little further on.
                if (pose == ApostlePose.Walk)
                {
                    int level = FallenApostleArt.Level(frame), beat = level / FallenApostleArt.BeatFrames * FallenApostleArt.BeatFrames;
                    to = Near(pose, beat + (level + 6) % FallenApostleArt.BeatFrames);
                }
                else if (loops) to = Near(pose, frame);
                else if (winds > 0)
                {
                    int half = frame + (count - frame) / 2;
                    float takes = Mathf.Min(FallenApostleArt.JointsBetween(last, at, pose, half) * JointSeconds, winds * 0.6f);
                    to = Mathf.Min(count - 1, (frame + Mathf.RoundToInt((count - frame) * takes / winds)) / 2 * 2);
                }
            }
            int step = JointStep(m, (int)pose, frame, runsOn, at, to, (a, b, c, d) => FallenApostleArt.JointsBetween((ApostlePose)a, b, (ApostlePose)c, d));
            if (!runsOn && m.Joints > 0)
            {
                // Broken it is thrown at once.
                if (pose == ApostlePose.Broken || pose == ApostlePose.Start) m.Joints = Mathf.Min(m.Joints, 1);
                if (winds > 0) m.Joints = Mathf.Min(m.Joints, Mathf.FloorToInt(winds * 0.6f / JointSeconds));
                if (m.Joints == 0) step = 0;
            }
            if (blows) m.Joints = step = 0;
            return m.Drawn = step == 0 ? frame : FallenApostleArt.JointFrame((ApostlePose)m.From, m.FromFrame, (ApostlePose)m.To, m.ToFrame, step, m.Joints);
        }

        void AnimateApostle(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<ApostleMotion>(body);
            bool flies = Walks(body, m, moving);
            int sector = Steady(m, facing);
            var pose = ApostlePose.Idle;
            int frame = 0;
            float winds = 0;
            var windUp = ApostlePose.Idle;
            var blow = ApostlePose.Idle;
            bool known = attack != null && FallenApostleArt.PosesOf(attack.Id, out windUp, out blow);
            float seen = 1;
            TrackApostleStrokes(body);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                pose = ApostlePose.Enter;
                float share = Mathf.Clamp01(since / body.EnterSeconds);
                if (body.BossState == BossState.Enter && !body.EntersAgain) share = (share - LanternsFirst) / (1 - LanternsFirst);
                bool there = body.BossState == BossState.Enter && share > 0;
                frame = there ? FallenApostleArt.FrameAt(pose, share) : ApostleWaits(body, since);
                body.EnterFrame = there ? frame : -1;
                seen = there ? Mathf.Clamp01(share * 12) : 0;
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.FallenApostle(TiredOf(body));
            else if (body.BossState == BossState.Roar)
            {
                pose = ApostlePose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < FallenApostleArt.RoarFrom ? rise : FallenApostleArt.RoarFrom + Mathf.FloorToInt(Time.time * 10) % (FallenApostleArt.FramesOf(pose) - FallenApostleArt.RoarFrom);
            }
            else if (body.BossState == BossState.Telegraph && known && attack.Shape == AttackShape.Guard)
            {
                // Shut in its wings while its feathers come and go.
                pose = ApostlePose.GuardStance;
                frame = FallenApostleArt.FrameAt(pose, Mathf.Clamp01(since / TelegraphOf(body, attack)));
                winds = Mathf.Max(0.01f, TelegraphOf(body, attack) - since);
            }
            else if (body.BossState != BossState.Stun && body.BossState != BossState.Spent && ApostleStrokePose(body, ref sector, out var struck, out int at, out winds))
            {
                pose = struck;
                frame = at;
            }
            else if (flies && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                pose = ApostlePose.Walk;
                // A beat for so much floor, but never faster than such wings can beat.
                if (m.Pose != (int)pose) m.Beats = FallenApostleArt.StartsAt / (float)FallenApostleArt.BeatFrames + 0.01f;
                m.Beats += Mathf.Min(Vector3.Distance(body.Position, body.LastPosition) / FallenApostleArt.BeatTiles, Time.deltaTime * ApostleBeats);
                // The first beat is the one it sets off on.
                int beaten = Mathf.FloorToInt(m.Beats * FallenApostleArt.BeatFrames);
                frame = beaten % FallenApostleArt.BeatFrames + (beaten < FallenApostleArt.StartsAt + FallenApostleArt.BeatFrames ? 0 : FallenApostleArt.BeatFrames);
            }
            else if (body.BossState == BossState.Announce && known)
            {
                // Its finisher named: it gathers itself, and holds there.
                pose = windUp;
                frame = FallenApostleArt.FrameAt(pose, Mathf.Clamp01(since / World.AnnounceSeconds));
                winds = Mathf.Max(0.01f, World.AnnounceSeconds - since);
            }
            else if (body.BossState == BossState.Telegraph && known)
            {
                pose = windUp;
                frame = FallenApostleArt.FrameAt(pose, Mathf.Clamp01(since / TelegraphOf(body, attack)));
                winds = Mathf.Max(0.01f, TelegraphOf(body, attack) - since);
            }
            else if (body.BossState == BossState.Recover && known && (attack.Warning == AttackWarning.Strong || attack.Shape == AttackShape.Guard))
            {
                // Spent by its finisher; and it stands open once the last of its guard's feathers is back.
                pose = ApostlePose.Spent;
                frame = Mathf.FloorToInt(Breathes(m, m.Pose == (int)pose, 1.6f) * FallenApostleArt.SpentFrames) % FallenApostleArt.SpentFrames;
            }
            else if (body.BossState == BossState.Stun)
            {
                // Broken by its own finisher: down on its face among its wings, breathing, until it may get up.
                pose = ApostlePose.Broken;
                frame = Mathf.FloorToInt(since / FallenApostleArt.BrokenStep);
                if (frame >= FallenApostleArt.BrokenFall) frame = FallenApostleArt.BrokenFall + (frame - FallenApostleArt.BrokenFall) % (FallenApostleArt.FramesOf(pose) - FallenApostleArt.BrokenFall);
            }
            else if (body.BossState == BossState.Spent)
            {
                pose = ApostlePose.Spent;
                frame = Mathf.FloorToInt(Breathes(m, m.Pose == (int)pose, 1.6f) * FallenApostleArt.SpentFrames) % FallenApostleArt.SpentFrames;
            }

            // Its wings go first: they tilt the way it will turn, and it turns after them, one view after another. By the time
            // a blow lands it faces where that lands.
            int strike = FallenApostleArt.StrikeFrame(pose);
            bool free = pose == ApostlePose.Idle || pose == ApostlePose.Walk;
            int apart = m.Shown < 0 ? 0 : ViewsBetween(m.Shown, sector);
            m.Banking = apart == 0 || !free ? 0 : m.Banking + Time.deltaTime;
            float tilts = free && apart != 0 ? 2 * Mathf.Sign(apart) : 0;
            m.Bank = Mathf.MoveTowards(m.Bank, tilts, Time.deltaTime * (tilts != 0 ? 24 : 10));
            if (dead) sector = m.Shown < 0 ? sector : m.Shown;
            else if (pose == ApostlePose.Enter || strike > 0 && frame >= strike && (m.Pose != (int)pose || m.Frame < strike)) m.Shown = sector;
            else if (free && apart != 0 && m.Banking < ApostleBanks) sector = m.Shown;
            else sector = TurnTo(m, sector, strike > 0 && frame < strike ? 0 : winds > 0 ? Mathf.Min(1, winds) : 1);

            m.Jumps = false;
            if (pose == ApostlePose.Idle && !dead)
            {
                float breath = Breathes(m, m.Pose == (int)ApostlePose.Idle, ApostleBreath);
                // Turning, it has someone to look at: the hand comes down from the wing, and for the next breaths it stays down.
                if (apart != 0 || m.Breath == 0) m.Plain = Mathf.FloorToInt(breath) / 2 * 2 + (m.Breath == 0 ? 0 : 3);
                frame = Mathf.FloorToInt(breath * FallenApostleArt.BreathFrames) % FallenApostleArt.IdleFrames;
                if (frame >= FallenApostleArt.BreathFrames && breath < m.Plain)
                {
                    frame -= FallenApostleArt.BreathFrames;
                    // (From the middle of it: on its way through frames between.)
                    m.Jumps = m.Pose == (int)ApostlePose.Idle && FallenApostleArt.Level(m.Frame) > FallenApostleArt.BreathFrames + 1 && FallenApostleArt.Level(m.Frame) < FallenApostleArt.IdleFrames - 4;
                }
                int felt = body.BossState == BossState.Dormant ? FallenApostleArt.FlinchFrames : Mathf.FloorToInt(SinceFlinch(m, body, ApostleFlinchEvery) / FallenApostleArt.FlinchStep);
                if (felt < FallenApostleArt.FlinchFrames) (pose, frame, free) = (ApostlePose.Start, felt, false);
            }
            var (view, turned) = BossSectors[sector];
            // Come round, it stops, and the ends of its outer wing do not yet: on a little, and then down.
            if (free && m.Turning && apart == 0) (m.SettledAt, m.Bank) = (Time.time, 0);
            if (apart != 0) m.Settles = (int)Mathf.Sign(apart);
            m.Turning = free && apart != 0;
            float settled = Time.time - m.SettledAt;
            int leans = free && apart == 0 && settled < ApostleSettles ? m.Settles * (settled < ApostleSettles * 0.55f ? 3 : 4) : Mathf.RoundToInt(m.Bank);
            int bank = free && !dead ? leans * (turned ? -1 : 1) : 0;
            if (bank != 0) frame = FallenApostleArt.Bank(pose == ApostlePose.Idle ? frame / 8 * 8 : frame / 2 * 2, bank);
            if (!dead)
            {
                frame = ApostleJoint(m, pose, frame, winds);
                (m.Sector, m.Feet) = (sector, body.Feet);
            }
            if (seen < 1 && !dead)
            {
                body.Shape.color = Faded(body.Shape.color, seen);
                body.Glow.color = Faded(body.Glow.color, body.Glow.color.a * seen);
                if (seen <= 0) body.Shadow.enabled = false;
            }
            int picture = ((int)pose * 8 + (int)view) * 16384 + frame, code = 1800000 + picture * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            body.Frame = code;
            body.Shape.sprite = ApostleSprite(view, pose, frame, out var joints);
            // Its white copy only when a blow lights it up: it has many frames, and a phone keeps them all.
            // And not the whole of it: the ends of its wing and its arm on the side the blow came from, so what it does shows.
            body.White = () =>
            {
                int side = (_self.Position.x >= body.Position.x ? 1 : -1) * (turned ? -1 : 1);
                return Sprites.Get(ApostleKey(view, pose, frame) + (side > 0 ? "/struck" : "/struckback"), () => FallenApostleArt.Struck(view, pose, frame, side), ApostlePivot);
            };
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + FallenApostleArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            Vector3 At(float x, float y) => new Vector3((turned ? -x : x) / Ppu, y / Ppu, 0);
            _apostleHead = At(joints.HeadX, joints.HeadY);
            _apostleTip = At(joints.TipX, joints.TipY);
            _apostleHand = At(joints.HandX, joints.HandY);
            _apostleFeet = body.Position;
            _apostleWingRight = At(joints.WingRightX, joints.WingRightY);
            _apostleWingLeft = At(joints.WingLeftX, joints.WingLeftY);
        }

        // Hung in the night before it comes in: it sinks a little as each lantern bursts under it, and gathers itself for the
        // first beat of its wings as the last of them does.
        int ApostleWaits(Body body, float since)
        {
            if (body.BossState != BossState.Enter || body.EntersAgain) return 0;
            float comes = body.EnterSeconds * LanternsFirst - since;
            float sinks = 0.5f * Mathf.Clamp01((Time.time - _lanternBurstAt) / 0.1f) * Mathf.Clamp01(1 - (Time.time - _lanternBurstAt - 0.1f) / 0.4f);
            sinks = Mathf.Max(sinks, Mathf.SmoothStep(0, 1, 1 - comes / 0.42f));
            return FallenApostleArt.EnterWaits + Mathf.RoundToInt(FallenApostleArt.EnterGathers * sinks);
        }

        float _lanternBurstAt = -9;

        static readonly Vector2 ApostlePivot = new Vector2(0.5f, FallenApostleArt.Floor / (float)FallenApostleArt.Height);

        static string ApostleKey(BossView view, ApostlePose pose, int frame) => $"apostle/{view}/{(frame < FallenApostleArt.JointBase ? pose.ToString() : "between")}/{frame}";

        // Its picture, and where its head, its point and its wings are in it: both told by the one drawing.
        Sprite ApostleSprite(BossView view, ApostlePose pose, int frame, out FallenApostleArt.Joints joints)
        {
            int picture = ((int)pose * 8 + (int)view) * 16384 + frame;
            PixelImage drawn = null;
            if (!_apostleJoints.TryGetValue(picture, out joints))
            {
                drawn = FallenApostleArt.Draw(view, pose, frame, out joints);
                _apostleJoints[picture] = joints;
            }
            return Sprites.Get(ApostleKey(view, pose, frame), () => drawn ?? FallenApostleArt.Draw(view, pose, frame), ApostlePivot);
        }

        void ApostleExtras(Body body, EntityView view)
        {
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var attack = body.BossAttack;
            bool winding = body.BossState == BossState.Telegraph && attack != null && !view.IsDead;
            float since = Time.time - body.BossSince;
            float progress = winding ? Mathf.Clamp01(since / TelegraphOf(body, attack)) : 0;
            bool awake = !view.IsDead && body.BossState != BossState.Dormant && body.BossState != BossState.Enter;

            // A feather lets go of its wings now and then. Only dark ones: white is kept for the feather that stills a line.
            if (awake && body.Shape.color.a > 0.5f && Time.time >= _apostleMoltAt)
            {
                _apostleMoltAt = Time.time + (body.BossPhase >= 3 ? 0.28f : 0.5f);
                var wing = UnityEngine.Random.value < 0.5f ? _apostleWingRight : _apostleWingLeft;
                Molt(feet + wing, 1, 0.5f, false);
            }
            // In the last phase flecks of white come loose among them.
            if (awake && body.BossPhase >= 3 && body.Shape.color.a > 0.5f && Time.time >= _apostleShedAt)
            {
                _apostleShedAt = Time.time + (Settings.ReduceMotion ? 0.9f : 0.26f);
                Sheds(feet + (UnityEngine.Random.value < 0.5f ? _apostleWingRight : _apostleWingLeft));
            }

            DrawNimbus(body, awake && body.Shape.color.a > 0.5f, _apostleStrokes.Any(s => s.Blow == ApostlePose.Glare && s.Lands > Time.time));
            GuardWings(body, view, winding && attack.Shape == AttackShape.Guard ? since : -1);

            var now = (body.BossState, attack?.Id);
            if (now != _apostleWas)
            {
                var was = _apostleWas;
                _apostleWas = now;
                if (awake && attack != null && was.Attack == attack.Id && was.State == BossState.Telegraph) ApostleLooses(body, attack);
            }

            // Going from feather to feather or lamp to lamp: itself left behind at every stride.
            var stands = body.Shape.transform.position - _root.transform.position;
            float went = (stands - _apostleStood).magnitude / Mathf.Max(0.001f, Time.deltaTime);
            _apostleStood = stands;
            if (awake && went > 11 && went < 400 && Time.time >= _apostleGhostAt)
            {
                _apostleGhostAt = Time.time + 0.03f;
                KyleGhost(body, stands, Faded(attack?.Id == "wing_charge" ? ApostleInk : ApostleViolet, 0.6f), 0.28f);
                if (puff) Chips(feet, Vector3.up, FxRamp.Dust, 2, 12, 140);
            }

            if (!winding) return;
            if (_apostleCued != body.BossSince)
            {
                _apostleCued = body.BossSince;
                ApostleBegins(body, view, attack);
            }
            if (attack.Id == "nameless_judgment" && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.012f + 0.03f * progress * progress);
            if (puff && attack.Warning == AttackWarning.Strong) Chips(feet + _apostleTip, Vector3.up, FxRamp.Violet, 2, 16, 90);
        }

        static Vector3 At3(Vec2 at) => new Vector3(at.X, at.Y, 0);

        void ApostleBegins(Body body, EntityView view, BossAttack attack)
        {
            var feet = body.Position;
            switch (attack.Id)
            {
                case "feather_fan":
                case "feather_ring":
                    Hear(Sound.ApostleWing, feet, 0.7f);
                    return;
                case "chase_dash":
                case "wing_charge":
                    // The point levelled: a glint along it.
                    Later(0.15f, () => AddFlash(body.Position + _apostleTip, 0.6f, ApostleLilac, FlashKind.Impact));
                    return;
                case "lamp_descend":
                    Later(TelegraphOf(body, attack) * 0.7f, () =>
                    {
                        Hear(Sound.ApostleWing, feet, 1);
                        Chips(feet, Vector3.up, FxRamp.Dust, 8, 20, 160);
                        Molt(feet + new Vector3(0, 1.2f, 0), 5, 1.4f, false);
                    });
                    return;
                case "wing_guard":
                    Later(World.GuardRaise * 0.6f, () => Hear(Sound.ApostleGuard, body.Position, 0.9f));
                    return;
                case "feather_rain":
                    Hear(Sound.ApostleWing, feet, 0.8f);
                    return;
                case "snuff_lamp":
                    Hear(Sound.ApostleSpeak, feet, 0.8f);
                    ShowBossWords(view.Boss, "이 불은 이제 필요 없소.");
                    _apostleNight = Time.time;
                    _apostleNightFor = ApostleRuns(attack);
                    return;
                case "fallen_rain":
                    Hear(Sound.ApostleRainCharge, feet, 1);
                    return;
                case "nameless_judgment":
                    Hear(Sound.ApostleNameCharge, feet, 1);
                    Hear(Sound.ApostleSpeak, feet, 0.8f);
                    ShowBossWords(view.Boss, "그대의 이름을 지우겠소.", 0.1f);
                    return;
            }
        }

        // The moment a wind-up lets go.
        void ApostleLooses(Body body, BossAttack attack)
        {
            var feet = body.Position;
            var middle = feet + new Vector3(0, 1.2f, 0);
            switch (attack.Id)
            {
                case "wing_guard" when body.Countered:
                    Hear(Sound.ApostleFeathers, feet, 1);
                    AddFlash(middle, 2.4f, ApostleLilac, FlashKind.Ring);
                    AddFlash(middle, 1.4f, Color.white, FlashKind.Impact);
                    Molt(middle, 10, 2, false);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.16f);
                    return;
            }
        }

        // Feathers let go: drifting down, turning over.
        void Molt(Vector3 at, int count, float reach, bool pale)
        {
            if (Settings.ReduceMotion) count = Mathf.Min(count, 1);
            for (int i = 0; i < count && _bits.Count < 260; i++)
            {
                int length = 7 + 2 * UnityEngine.Random.Range(0, 3);
                var bit = Renderer(_root.transform, "Feather", PlumeSprite(length, pale), Color.white);
                var off = (Vector3)(UnityEngine.Random.insideUnitCircle * 0.4f);
                bit.transform.localPosition = at + off;
                bit.sortingOrder = 19300;
                _bits.Add(new Bit
                {
                    Renderer = bit, Velocity = new Vector3(UnityEngine.Random.Range(-reach, reach), UnityEngine.Random.Range(0.2f, reach), 0) * 2, Color = Color.white, Life = UnityEngine.Random.Range(1f, 1.7f),
                    Drag = 2.5f, Fall = new Vector3(0, -2.2f, 0), Sway = 0.8f, Spin = UnityEngine.Random.Range(-120f, 120f), Phase = UnityEngine.Random.Range(0f, 6f), LateFade = true,
                });
            }
        }

        // A fleck of white off a wing, swaying as it sinks.
        void Sheds(Vector3 at)
        {
            if (_bits.Count >= 260) return;
            var bit = Renderer(_root.transform, "Fleck", Sprites.Centered("fx/apostlefleck", FallenApostleArt.Fleck), Color.white);
            bit.transform.localPosition = at + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.3f);
            bit.sortingOrder = 19300;
            _bits.Add(new Bit { Renderer = bit, Velocity = new Vector3(0, -0.4f, 0), Color = Color.white, Life = 1.3f, Drag = 2, Fall = new Vector3(0, -2.4f, 0), Sway = 0.6f, Phase = UnityEngine.Random.Range(0f, 6f), LateFade = true });
        }

        static Sprite PlumeSprite(int length, bool pale) => Sprites.Centered($"fx/apostleplume/{length}/{pale}", () => FallenApostleArt.Plume(length, pale));

        // ---- The guard: the arc its shut wings hold, faint as they close and bright once nothing passes ----

        readonly List<SpriteRenderer> _guardPlumes = new List<SpriteRenderer>();
        float _guardShut;
        int _guardDrawn;

        void GuardWings(Body body, EntityView view, float since)
        {
            bool on = since >= 0;
            // Shut exactly while nothing passes: drawn over the breast as it raises them, thrown open as soon as it ends.
            _guardShut = on ? Mathf.Clamp01(since / World.GuardRaise) : Mathf.MoveTowards(_guardShut, 0, Time.deltaTime / 0.14f);
            if (_guardDrawn != Time.frameCount)
            {
                _guardDrawn = Time.frameCount;
                ShutPlumes(body, view);
            }
            if (!on)
            {
                if (_apostleGuard != null) _apostleGuard.enabled = _apostleGuardRim.enabled = false;
                return;
            }
            if (_apostleGuard == null)
            {
                _apostleGuard = Renderer(_root.transform, "Apostle's guard", null, Color.clear);
                _apostleGuardRim = Renderer(_root.transform, "Apostle's guard", null, Color.clear);
                // Over the lines on the floor, the next one's too.
                _apostleGuard.sortingOrder = OverSignOrder - 3;
                _apostleGuardRim.sortingOrder = OverSignOrder - 2;
            }
            int degrees = Mathf.Clamp(Mathf.RoundToInt(body.BossAttack.Angle / 10f) * 10, 30, 340);
            int near = Mathf.RoundToInt(1.35f * Ppu);
            float struck = body.Countered ? Mathf.Clamp01(1 - (Time.time - body.CueAt) / 0.25f) : 0;
            void Lay(SpriteRenderer arc, int radius, Color color)
            {
                arc.enabled = true;
                arc.sprite = Sprites.Centered($"fx/strokearc/{BossStroke.Quill}/{radius}/{degrees}", () => BossStrokeArt.Arc(BossStroke.Quill, radius, degrees));
                arc.transform.localPosition = body.Position + new Vector3(0, 0.5f, 0);
                arc.transform.localRotation = Quaternion.Euler(0, 0, view.Facing.Angle * Mathf.Rad2Deg);
                arc.transform.localScale = Vector3.one * (1 + 0.12f * struck);
                arc.color = color;
            }
            bool closed = _guardShut >= 1;
            float pulse = Settings.ReduceMotion ? 0 : 0.14f * Mathf.Sin(Time.time * 9);
            // Two lines against each other, the inner one the lighter: thick where it holds.
            Lay(_apostleGuard, near + 2, Faded(Color.Lerp(ApostleViolet, Color.white, struck), closed ? 1 : 0.35f * _guardShut));
            Lay(_apostleGuardRim, near, Faded(Color.Lerp(ApostleLilac, Color.white, 0.5f + 0.5f * struck), closed ? 0.85f + pulse : 0.2f * _guardShut));
        }

        // Two rows of long feathers before the pale body, crossed on its breast while shut and swung out to both sides as they open.
        void ShutPlumes(Body body, EntityView view)
        {
            const int rows = 2, each = 4;
            bool shows = body != null && _guardShut > 0.02f;
            for (int i = 0; i < rows * each; i++)
            {
                if (!shows)
                {
                    if (i < _guardPlumes.Count) _guardPlumes[i].enabled = false;
                    continue;
                }
                int side = i % rows == 0 ? 1 : -1, one = i / rows;
                var plume = Part(_guardPlumes, i, body.Shape.sortingOrder + 1);
                float shut = Mathf.SmoothStep(0, 1, _guardShut), droop = Mathf.Lerp(-4 - 14 * one, -112 - 9 * one, shut);
                plume.sortingOrder = body.Shape.sortingOrder + 1 + (each - one);
                plume.sprite = Sprites.Centered("fx/apostleplume/33/False", () => FallenApostleArt.Plume(33, false));
                float degrees = side > 0 ? droop : 180 - droop;
                var way = Quaternion.Euler(0, 0, degrees) * Vector3.right;
                var root = body.Position + new Vector3(side * (0.62f - 0.1f * one), 1.75f - 0.24f * one, 0);
                plume.transform.localPosition = root + way * 0.95f;
                plume.transform.localRotation = Quaternion.Euler(0, 0, degrees);
                plume.transform.localScale = new Vector3(1, side > 0 ? 1.25f : -1.25f, 1);
                plume.color = Faded(Color.white, Mathf.Clamp01(_guardShut * 3) * body.Shape.color.a);
            }
        }

        // His strokes are feathers, straight or swept round (BossStrokeArt).
        void ApostleLine(Vector3 from, Vector3 to, float heavy, Color color, float hold = 0) => KyleLine(from, to, heavy, color, hold, BossStroke.Quill);

        void ApostleArc(Vector3 at, Vector3 along, float radius, float degrees, float heavy, Color color) => KyleArc(at, along, radius, degrees, heavy, color, BossStroke.Quill);

        // ---- What the host tells of it: a cut made elsewhere, a blow turned aside, the light moved, a white feather touched ----

        bool ShowApostleCue(SimEvent e, Body body)
        {
            if (e.Amount != World.CueHop && e.Amount != World.CueParry && e.Amount != World.CueLight && e.Amount != World.CueStill && e.Amount != World.CueBurnt) return false;
            CuesSeen++;
            var at = At3(e.Position);
            if (e.Amount == World.CueLight)
            {
                ApostleLightGoes(at);
                return true;
            }
            if (e.Amount == World.CueStill)
            {
                ApostleStilled(at);
                return true;
            }
            if (e.Amount == World.CueBurnt)
            {
                ApostleBurnt(at);
                return true;
            }
            if (body == null) return true;
            if (e.Amount == World.CueHop)
            {
                KyleGhost(body, at + new Vector3(0, -body.Feet, 0), Faded(ApostleViolet, 0.75f), 0.4f);
                ApostleLine(at + new Vector3(0, 0.6f, 0), body.Position + new Vector3(0, 0.6f, 0), 0.7f, ApostleViolet);
                Molt(at + new Vector3(0, 1, 0), 4, 1.2f, false);
                Hear(Sound.ApostleWing, at, 0.6f);
                return true;
            }
            if (!body.Countered) ApostleParries++;
            bool first = !body.Countered;
            body.Countered = true;
            body.CueAt = Time.time;
            var way = new Vector3(e.Direction.X, e.Direction.Y, 0);
            var met = body.Position + new Vector3(0, 0.6f, 0) + way * 1.2f;
            Hear(Sound.ApostleParry, met, first ? 1 : 0.6f);
            AddFlash(met, first ? 1.2f : 0.7f, Color.white, FlashKind.Impact);
            Chips(met, way, FxRamp.Steel, first ? 7 : 3, 24, 110);
            if (first)
            {
                _floating.Add(new Floating { Position = body.Position + new Vector3(0, 3.4f, 0), Text = "막음! 깃털이 박힌다", Color = ApostleLilac, Big = true });
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.05f);
            }
            return true;
        }

        // The feather that kept someone from the light goes up in it: white, then ash.
        void ApostleBurnt(Vector3 at)
        {
            ApostleBurns++;
            Hear(Sound.ApostleSnuff, at, 0.8f);
            var over = at + new Vector3(0, 0.6f, 0);
            AddFlash(over, 1.5f, GlareGold, FlashKind.Impact);
            AddFlash(over, 1.1f, Color.white, FlashKind.Sparkles);
            Chips(over, Vector3.up, FxRamp.Holy, 5, 26, 70);
            Chips(at, Vector3.up, FxRamp.Smoke, 6, 14, 90);
        }

        // A lantern of the court catching: its flame leaps up.
        void CatchCourtLamp(Vector3 at)
        {
            Hear(Sound.ApostleLamp, at, 0.9f);
            _lanternBurstAt = Time.time;
            var flame = at + new Vector3(0, 1.1f, 0);
            AddFlash(flame, 1.3f, ApostleLilac, FlashKind.Burst);
            AddFlash(at, 1.9f, ApostleViolet, FlashKind.Ring);
            Chips(flame, Vector3.up, FxRamp.Violet, 7, 28, 60);
            _blastLights.Add((new Vec2(at.x, at.y), 5, FallenApostleArt.Lilac, Time.time));
        }

        // Dark still while it comes in: each lantern waits for its turn.
        readonly HashSet<int> _apostleUnlit = new HashSet<int>();
        bool AwaitsApostle(PropState prop) => _apostleUnlit.Contains(prop.Id);

        // The spot of a line nearest the player, for its sound.
        Vector3 NearestOn(Vector3 from, Vector3 along, float length)
        {
            var player = new Vector3(_client.Position.X, _client.Position.Y, 0);
            return from + along * Mathf.Clamp(Vector3.Dot(player - from, along), 0, length);
        }

        // ---- Feathers in the floor: the fan's (what its sword runs along), and those the sky drops ----

        // One of its own, stuck where it struck: upright, leaning the way it came, lit while a line is marked from it.
        bool StandQuill(ProjectileView projectile, SpriteRenderer renderer)
        {
            if (projectile.Look != ShotLook.Quill && projectile.Look != ShotLook.WhiteQuill) return false;
            if (_enemyShots.TryGetValue(projectile.Id, out var shot)) shot.Quill = true;
            float across = projectile.Velocity.LengthSquared > 1e-9f ? projectile.Velocity.Normalized.X : 0;
            int lean = Mathf.Clamp(Mathf.RoundToInt(across * 2), -2, 2);
            bool pale = projectile.Look == ShotLook.WhiteQuill;
            bool lit = false;
            foreach (var called in _apostleCalled) lit |= Vec2.Distance(called, projectile.Position) < 0.4f;
            renderer.sprite = StandingSprite(lean, pale, lit);
            renderer.transform.localRotation = Quaternion.identity;
            renderer.transform.localScale = Vector3.one * (pale ? 1.5f : 1.2f);
            renderer.color = Color.white;
            renderer.sortingOrder = FootOrder(projectile.Position.Y);
            LampDart(projectile, lit);
            LayShade(projectile);
            ApostleQuills++;
            return true;
        }

        static Sprite StandingSprite(int lean, bool pale, bool lit) => Sprites.Get($"fx/apostlequill/{lean}/{pale}/{lit}", () => FallenApostleArt.Standing(lean, pale, lit), new Vector2(0.5f, (FallenApostleArt.StandingFoot - 0.5f) / FallenApostleArt.StandingHeight));

        sealed class SkyPlume
        {
            public SpriteRenderer Renderer;
            public Vector3 At;
            public float Since;
            public int Lean;
            public bool Down, Pale;
            public float Stands = PlumeStands;
        }

        readonly List<SkyPlume> _skyPlumes = new List<SkyPlume>();
        readonly HashSet<int> _skyWalls = new HashSet<int>();

        // A feather's length of floor about to be struck: the feather itself already on its way, to lie there as it lands.
        void DropPlumes()
        {
            var seen = new HashSet<int>();
            foreach (var hazard in _client.Hazards())
            {
                var line = hazard.State;
                if (line.Warning == AttackWarning.Safe) continue;
                var (boss, id) = BlowOf(line);
                if (boss != ApostleId || !(BeatOf(line) is BossBeat beat)) continue;
                seen.Add(line.Id);
                if (line.Shape != HazardShape.Line || id != "feather_rain" && id != "fallen_rain" || FallenApostleArt.Returns(beat.Id))
                {
                    SendPlumes(line, id, beat);
                    continue;
                }
                if (line.TicksLeft / (float)World.TicksPerSecond > GreatFalls || !_skyWalls.Add(line.Id)) continue;
                DropGreatPlume(line, id == "fallen_rain");
            }
            _skyWalls.RemoveWhere(id => !seen.Contains(id));
        }

        // One coming down out of the night, to stand there this long.
        void FallPlume(Vector3 at, bool pale, float stands, float spread)
        {
            if (_skyPlumes.Count >= MostPlumes) return;
            var plume = Renderer(_root.transform, "Falling feather", PlumeSprite(15, pale), Color.white);
            plume.transform.localRotation = Quaternion.Euler(0, 0, -90);
            plume.sortingOrder = 19400;
            _skyPlumes.Add(new SkyPlume { Renderer = plume, At = at, Since = Time.time + UnityEngine.Random.Range(-spread, spread), Lean = UnityEngine.Random.Range(-1, 2), Pale = pale, Stands = stands });
        }

        void UpdatePlumes()
        {
            UpdateThrown();
            UpdateGreatPlumes();
            for (int i = _skyPlumes.Count - 1; i >= 0; i--)
            {
                var plume = _skyPlumes[i];
                float age = Time.time - plume.Since;
                if (age < PlumeFalls)
                {
                    float u = Mathf.Clamp01(age / PlumeFalls);
                    plume.Renderer.transform.localPosition = plume.At + new Vector3(0, 0.5f + PlumeHigh * (1 - u), 0);
                    plume.Renderer.color = Faded(Color.white, Mathf.Clamp01(u * 4));
                    continue;
                }
                if (!plume.Down)
                {
                    plume.Down = true;
                    // Laid flat and dull: only its own feathers, those a line may come back from, stand in the floor.
                    plume.Renderer.sprite = PlumeSprite(11, plume.Pale);
                    plume.Renderer.transform.localRotation = Quaternion.Euler(0, 0, 28 * plume.Lean + UnityEngine.Random.Range(-10f, 10f));
                    plume.Renderer.transform.localPosition = plume.At;
                    plume.Renderer.sortingOrder = FootOrder(plume.At.y);
                }
                float gone = (age - PlumeFalls - plume.Stands) / 0.3f;
                plume.Renderer.color = Faded(Color.white, 0.6f * (1 - Mathf.Clamp01(gone)));
                if (gone < 1) continue;
                Object.Destroy(plume.Renderer.gameObject);
                _skyPlumes.RemoveAt(i);
            }
        }

        // ---- How it comes in: the lanterns flare in turn, then it comes down out of the night before the last ----

        int _apostleLantern;

        void ApostleEntrance(Body body, int frame, int last, bool puff)
        {
            bool Reached(int at) => last < at && frame >= at;
            var feet = body.Position;
            float share = Mathf.Clamp01((Time.time - body.BossSince) / body.EnterSeconds);
            if (!body.EntersAgain && share < LanternsFirst)
            {
                var lamps = _client.Props().Where(p => p.Kind == PropKind.Lamp && p.Lit).OrderBy(p => p.Id).ToList();
                int turn = Mathf.FloorToInt(share / LanternsFirst * (lamps.Count + 0.5f));
                if (share < 0.03f) _apostleLantern = 0;
                while (_apostleLantern < turn && _apostleLantern < lamps.Count) CatchCourtLamp(At3(lamps[_apostleLantern++].Position));
                _apostleUnlit.Clear();
                foreach (var lamp in lamps.Skip(_apostleLantern)) _apostleUnlit.Add(lamp.Id);
            }
            if (Reached(0))
            {
                Hear(Sound.ApostleEntrance, feet, 1);
                Molt(feet + new Vector3(0, 3.5f, 0), 8, 2, false);
            }
            if (Reached(FallenApostleArt.EnterLand))
            {
                Hear(Sound.ApostleLand, feet, 0.9f);
                Shockwave(feet, 2.6f, ApostleViolet, bold: true);
                Chips(feet, Vector3.up, FxRamp.Dust, 9, 24, 160);
                Molt(feet + new Vector3(0, 1, 0), 8, 2.2f, false);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.22f);
            }
            if (Reached(FallenApostleArt.EnterRise)) Hear(Sound.ApostleSpeak, feet, 0.8f);
            // It is off the floor before its hem is: the feathers lying about it are blown down and out.
            if (Reached(FallenApostleArt.EnterRise + 1)) PressDown(feet);
            if (Reached(FallenApostleArt.EnterHalo))
            {
                AddFlash(feet + _apostleHead, 1.1f, ApostleLilac, FlashKind.Sparkles);
                AddFlash(feet + _apostleHead, 0.8f, ApostleViolet, FlashKind.Impact);
            }
            if (puff && frame >= 0 && frame < FallenApostleArt.EnterLand)
            {
                body.DustAt = Time.time + 0.08f;
                Molt(feet + new Vector3(0, 2.4f, 0), 1, 1, false);
            }
        }

        // Loose feathers driven down at the floor from under it, and out along it.
        void PressDown(Vector3 feet)
        {
            int count = Settings.ReduceMotion ? 2 : 7;
            for (int i = 0; i < count && _bits.Count < 260; i++)
            {
                float way = (i + 0.5f) / count * 2 - 1;
                var bit = Renderer(_root.transform, "Feather", PlumeSprite(7 + 2 * (i % 3), false), Color.white);
                bit.transform.localPosition = feet + new Vector3(way * 0.9f, 1.1f - 0.5f * Mathf.Abs(way), 0);
                bit.transform.localRotation = Quaternion.Euler(0, 0, -90 + 50 * way);
                bit.sortingOrder = 19300;
                _bits.Add(new Bit
                {
                    Renderer = bit, Velocity = new Vector3(way * 4.2f, -2.6f, 0), Color = Color.white, Life = UnityEngine.Random.Range(0.8f, 1.2f), Drag = 3.5f, Fall = new Vector3(0, -0.5f, 0), Sway = 0.4f,
                    Spin = UnityEngine.Random.Range(-60f, 60f), Phase = UnityEngine.Random.Range(0f, 6f), LateFade = true,
                });
            }
        }

        // ---- The end: down on its knees, its wings about it, and gone in white feathers ----

        const float ApostleLies = 0.9f;

        void ApostleFalls(int id, Vector3 at)
        {
            var m = MotionLeft<ApostleMotion>(id);
            var (view, turned) = BossSectors[m?.Sector ?? 6];
            // From where it hung and as it was: under its middle, as it is drawn alive.
            _apostleLeft = m == null || m.Pose < 0 ? (ApostlePose.Idle, 0) : ((ApostlePose)m.Pose, m.Drawn);
            (_apostleLeaves, _apostleLeftAt) = (0, Time.time);
            int order = FootOrder(at.y);
            at.y -= m?.Feet ?? 0;
            _bossMotions.Remove(id);
            _apostleStrokes.Clear();
            GuardWings(null, default, -1);
            var renderer = Renderer(_root.transform, "Apostle, falling", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = order;
            renderer.flipX = turned;
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Apostle = true });
            // What it leaves waits until it lies still, and then out from under it: not before its knees are down.
            float rests = 0;
            for (int f = 0; f < FallenApostleArt.DeathWhitens; f++) rests += FallenApostleArt.FrameSeconds(ApostlePose.Death, f);
            HoldLoot(at, rests, 1.2f, FallenApostleArt.Seconds(ApostlePose.Death) - rests);
            ApostleFell++;
            _apostleNightFor = 0;
            Hear(Sound.ApostleEnd, at, 1);
            if (Settings.ScreenShake)
            {
                _shake = Mathf.Max(_shake, 0.35f);
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.16f);
            }
        }

        bool UpdateApostleFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            float down = FallenApostleArt.Seconds(ApostlePose.Death);
            var at = fall.Renderer.transform.localPosition;
            if (age > down + ApostleLies)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            int frame = ApostleFrameFrom(ApostlePose.Death, 0, age);
            int last = FallenApostleArt.FramesOf(ApostlePose.Death) - 1;
            if (frame < 0) frame = last;
            bool Reached(int f) => fall.Frame < f && frame >= f;
            // On its knees; then it goes to white, and the white to feathers.
            if (Reached(FallenApostleArt.DeathKneels))
            {
                Hear(Sound.Thump, at, 0.6f);
                Chips(at, Vector3.up, FxRamp.Dust, 6, 16, 160);
            }
            // Its ring breaks over it, and its wings come apart from their ends, feather by feather.
            if (Reached(FallenApostleArt.DeathKneels - 2)) Chips(at + _apostleHead + new Vector3(0, 0.6f, 0), Vector3.up, FxRamp.Violet, 7, 20, 150);
            if (frame >= FallenApostleArt.DeathKneels + 1 && frame < FallenApostleArt.DeathGone && Time.time >= _apostleMoltAt)
            {
                _apostleMoltAt = Time.time + 0.07f;
                float side = UnityEngine.Random.value < 0.5f ? -1 : 1;
                Molt(at + new Vector3(side * UnityEngine.Random.Range(0.4f, 1.5f), UnityEngine.Random.Range(0.3f, 1.5f), 0), 1, 0.9f, false);
            }
            if (Reached(FallenApostleArt.DeathWhitens)) AddFlash(at + new Vector3(0, 1, 0), 1.8f, ApostleLilac, FlashKind.Sparkles);
            if (Reached(FallenApostleArt.DeathGone))
            {
                AddFlash(at + new Vector3(0, 1, 0), 2.6f, Color.white, FlashKind.Burst);
                Molt(at + new Vector3(0, 1.1f, 0), 16, 2.4f, true);
                Molt(at + new Vector3(0, 1.1f, 0), 6, 2, false);
            }
            // Out of whatever it was in, a picture at a time: the last blow's stop holds the first of them, and the rest wait for it.
            const int Leaves = 6;
            _apostleLeaves += Mathf.Min(Time.time - _apostleLeftAt, JointSeconds);
            _apostleLeftAt = Time.time;
            int step = 1 + Mathf.FloorToInt(_apostleLeaves / JointSeconds);
            if (step <= Leaves)
            {
                int to = ApostleFrameFrom(ApostlePose.Death, 0, age + (Leaves + 1 - step) * JointSeconds);
                fall.Renderer.sprite = ApostleSprite(fall.View, ApostlePose.Death, FallenApostleArt.JointFrame(_apostleLeft.Pose, _apostleLeft.Frame, ApostlePose.Death, to < 0 ? last : to, step, Leaves), out _);
            }
            else fall.Renderer.sprite = ApostleSprite(fall.View, ApostlePose.Death, frame, out _);
            fall.Frame = frame;
            return true;
        }

        // ---- The court: the temple's seal in the floor, the door it keeps, and a violet night over it ----

        const float ApostleSkyGlow = 0.4f;
        static readonly Rgba ApostleSkyTint = Rgba.Hex("#8C78D8").Scale(0.55f);
        DungeonInstance _apostleCourt;
        SpriteRenderer _apostleSeal, _apostleDoor, _apostleSky;
        Vector3 _apostleMiddle;
        float _apostleNight = -1, _apostleNightFor, _apostleDark;

        bool UnderApostleSky(int x, int y) => _apostleCourt != null && _client.Map.InPocket(TileMap.Center(x, y));

        void DrawApostleCourt()
        {
            ApostleQuills = 0;
            SweepDarts();
            SweepShades();
            if (_apostleNimbus != null && Time.frameCount > _nimbusDrawn + 1) _apostleNimbus.enabled = false;
            ReadApostleMarks();
            DrawApostleShades();
            if (_bossInView?.Id == ApostleId) DropPlumes();
            UpdatePlumes();
            if (_apostleUnlit.Count > 0 && !(ActiveBoss is EntityView entering && entering.BossState == BossState.Enter)) _apostleUnlit.Clear();
            var hall = _client.DungeonHere;
            if (hall?.Gate.Lair?.Id != ApostleId) hall = null;
            if (hall != _apostleCourt)
            {
                _apostleCourt = hall;
                if (_apostleSeal != null) _apostleSeal.enabled = _apostleDoor.enabled = false;
                if (hall != null) LayCourt();
            }
            if (_apostleCourt != null && _apostleDoor != null)
            {
                int open = ActiveBoss is EntityView boss && boss.BossState != BossState.Dormant ? Mathf.Clamp(boss.Phase, 0, 3) : 0;
                _apostleDoor.sprite = Sprites.Get($"fx/apostledoor/{open}", () => FallenApostleArt.Door(open), new Vector2(0.5f, 0));
            }
            PointToLamps();
            DrawApostleReads();
            DrawApostleNight();
        }

        // The way to the lamp that burns, beside the player while any feather stands and the lamp is out of sight or nearly:
        // the yard is wider than the screen, and it is where they will all fly.
        SpriteRenderer _lampPointer;
        const float LampFar = 6.5f;
        void PointToLamps()
        {
            ApostlePointers = 0;
            var way = _apostleLampAt is Vector3 lamp ? lamp - At3(_client.Position) : Vector3.zero;
            if (_client.IsDead || way.magnitude < LampFar || _apostleDarts.Count == 0)
            {
                if (_lampPointer != null) _lampPointer.enabled = false;
                return;
            }
            if (_lampPointer == null)
            {
                _lampPointer = Renderer(_root.transform, "The way to the light", null, Color.white);
                _lampPointer.sortingOrder = DarkOrder + 7;
            }
            ApostlePointers = 1;
            int turn = (Mathf.RoundToInt(Mathf.Atan2(way.y, way.x) / (2 * Mathf.PI) * FallenApostleArt.PointerTurns) + FallenApostleArt.PointerTurns) % FallenApostleArt.PointerTurns;
            _lampPointer.enabled = true;
            _lampPointer.sprite = Sprites.Centered($"fx/lamppointer/{turn}", () => FallenApostleArt.LampPointer(turn));
            float beat = Settings.ReduceMotion ? 0 : Mathf.Repeat(Time.time * 2.5f, 1);
            _lampPointer.transform.localPosition = _self.Position + new Vector3(0, 0.4f, 0) + way.normalized * (1.7f + 0.3f * beat);
        }

        void LayCourt()
        {
            var shape = _client.GroundAt(_client.Position);
            if (shape == null)
            {
                _apostleCourt = null;
                return;
            }
            _apostleMiddle = At3(shape.Middle);
            if (_apostleSeal == null)
            {
                _apostleSeal = Renderer(_root.transform, "The temple's seal", Sprites.Centered("fx/apostleseal", FallenApostleArt.Seal), Color.white);
                _apostleSeal.sortingOrder = 6;
                _apostleDoor = Renderer(_root.transform, "The locked door", null, Color.white);
            }
            _apostleSeal.enabled = _apostleDoor.enabled = true;
            _apostleSeal.transform.localPosition = _apostleMiddle;
            int x = Mathf.FloorToInt(shape.Middle.X), y = Mathf.FloorToInt(shape.Middle.Y);
            for (int up = 0; up < 24 && !_client.Map.IsSolid(x, y); up++) y++;
            _apostleDoor.transform.localPosition = new Vector3(x + 0.5f, y, 0);
            _apostleDoor.sortingOrder = FootOrder(y);
        }

        // The night closing in while it puts a lantern out.
        void DrawApostleNight()
        {
            bool on = _apostleNight > 0 && Time.time - _apostleNight < _apostleNightFor && ActiveBoss != null;
            if (!on) _apostleNight = -1;
            _apostleDark = Mathf.MoveTowards(_apostleDark, on ? 1 : 0, Time.deltaTime * 2);
            if (_apostleDark <= 0)
            {
                if (_apostleSky != null) _apostleSky.enabled = false;
                return;
            }
            if (_apostleSky == null)
            {
                _apostleSky = Renderer(_root.transform, "Violet night", Shapes.Square, Color.clear);
                _apostleSky.transform.localScale = new Vector3(60, 40, 1);
                _apostleSky.sortingOrder = DarkOrder + 6;
            }
            _apostleSky.enabled = true;
            var camera = _camera.transform.position;
            _apostleSky.transform.localPosition = new Vector3(camera.x, camera.y, 0) - _root.transform.position;
            _apostleSky.color = new Color(0.07f, 0.03f, 0.18f, 0.26f * _apostleDark);
        }
    }
}
