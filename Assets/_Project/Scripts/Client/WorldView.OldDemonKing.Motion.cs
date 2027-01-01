using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- How the old demon king moves (Docs/BossMotion.md): he never steps. A palm turned to the floor sends his shadow
    // ahead, then he slides along it and is still at once where it ends. What he orders in a finisher he orders again as
    // each of its beats comes down: the hand moves so that it is there with the blow. The rules decide when anything lands
    // (World.OldDemonKing.cs); the poses are OldDemonKingArt's. ----
    sealed partial class WorldView
    {
        sealed class DemonMotion : BossMotion
        {
            // How long each frame of the sign is shown now, and how long until its blow lands (0: neither).
            public float Pace, Left;
            // For his fall to go on from: where his feet are under his middle.
            public float Feet;
            // When the beat of a finisher he last swung for lands or landed, and when he was last in a finisher.
            public float Lands = -100, Orders = -100;
            // The side he was last drawn from, which way he last turned (to his right) and when; and when he was last stunned.
            public int Side = -1;
            public bool Right;
            public float TurnedAt = -100, Dazed = -100;
        }

        // Breaths of 2.4 seconds; after three of them, the fire in his palm.
        const int DemonBreaths = 3;
        // Still so long, a glide is over; the end of it is shown, and the palm that sends the next one (World.GlideOver
        // waits World.GlideShadow before each), and if he does not go after all he rests.
        const float DemonStopped = 0.05f, DemonStays = 0.12f;
        // Between two beats of a finisher that he gives a gesture of their own.
        const float DemonBeatGap = 0.7f;
        // How long his hands stay down after a beat, and stay up once a finisher is over.
        const float DemonBeatRests = 0.5f, DemonLetsGo = 0.3f;

        void AnimateDemonKing(Body body, Vec2 facing, bool dead, bool moving)
        {
            var m = MotionOf<DemonMotion>(body);
            // His fall is drawn on its own (DemonFalls), from the pose he was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            var attack = body.BossAttack;
            float now = Time.time, since = now - body.BossSince;
            int sector = Steady(m, facing);
            var pose = DemonKingPose.Idle;
            int frame = 0;
            (m.Pace, m.Left, m.Feet) = (0, 1, body.Feet);
            bool goes = body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant;
            if (moving)
            {
                if (now - m.MovedAt > DemonStopped) m.Ran = 0;
                m.Ran += Vector3.Distance(body.Position, body.LastPosition);
                m.MovedAt = now;
            }
            float stood = now - m.MovedAt;
            bool known = attack != null & OldDemonKingArt.PosesOf(attack?.Id, out var windUp, out var blow);
            bool rests = false, finisher = SceneNow?.Boss == DemonKingId;
            if (finisher) m.Orders = now;
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                if (body.BossState == BossState.Dormant)
                {
                    pose = DemonKingPose.Asleep;
                    frame = Mathf.FloorToInt(now * 4) % OldDemonKingArt.FramesOf(pose);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = DemonKingPose.Enter;
                    frame = OldDemonKingArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.OldDemonKing(TiredOf(body));
            else if (body.BossState == BossState.Roar)
            {
                pose = DemonKingPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f), from = OldDemonKingArt.RoarFrom;
                frame = rise < from ? rise : from + Mathf.FloorToInt((since - from * 0.06f) * 10) % (OldDemonKingArt.FramesOf(pose) - from);
            }
            else if (goes && stood < DemonStopped)
            {
                pose = DemonKingPose.Glide;
                frame = Mathf.FloorToInt(m.Ran * 6) % OldDemonKingArt.FramesOf(pose);
            }
            else if (finisher && known && (body.BossState == BossState.Telegraph || body.BossState == BossState.Recover) && DemonBeats(m, blow, out int beats))
            {
                (pose, frame) = (blow, beats);
            }
            else if (body.BossState == BossState.Telegraph && known)
            {
                // The sign over most of the warning; the swing itself starts so that its strike falls on the landing.
                float telegraph = TelegraphOf(body, attack);
                int strike = Mathf.Max(0, OldDemonKingArt.StrikeFrame(blow));
                // A finisher's first beat comes when it comes (DemonBeats): until then the sign is held.
                float wound = finisher ? 1.001f : 1 - Mathf.Min(0.5f, DemonSwing(blow, strike) / telegraph);
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / telegraph);
                m.Left = (1 - progress) * telegraph;
                if (progress < wound)
                {
                    pose = windUp;
                    frame = OldDemonKingArt.FrameAt(pose, progress / wound);
                    m.Pace = wound * telegraph / OldDemonKingArt.FramesOf(pose);
                }
                else
                {
                    pose = blow;
                    int f = DemonBlowFrame(blow, 0, (progress - wound) * telegraph);
                    frame = Mathf.Clamp(f < 0 ? strike - 1 : f, 0, Mathf.Max(0, strike - 1));
                }
            }
            else if (body.BossState == BossState.Recover && known)
            {
                // Through a finisher his hands stay up, and come down with each of its beats (DemonBeats).
                int f = DemonBlowFrame(blow, Mathf.Max(0, OldDemonKingArt.StrikeFrame(blow)), since);
                if (now - m.Orders < DemonLetsGo) (pose, frame) = (windUp, OldDemonKingArt.FramesOf(windUp) - 1 - Mathf.FloorToInt(now * 8) % 4);
                else if (f >= 0) (pose, frame) = (blow, f);
                else if (attack.Id == "dawn")
                {
                    // The morning in his eyes: as long as he is open.
                    pose = DemonKingPose.Dazzled;
                    frame = Mathf.FloorToInt(since * 5) % OldDemonKingArt.FramesOf(pose);
                }
                else rests = true;
            }
            else if (body.BossState == BossState.Stun && now - _demonBroke < 8)
            {
                // A finisher of his got through: down on his knees with the crown and both fires out.
                pose = DemonKingPose.Broken;
                int f = Mathf.FloorToInt(since / OldDemonKingArt.BrokenSeconds), rest = OldDemonKingArt.FramesOf(pose) - OldDemonKingArt.BrokenFall;
                frame = f < OldDemonKingArt.BrokenFall ? f : OldDemonKingArt.BrokenFall + (f - OldDemonKingArt.BrokenFall) / 2 % rest;
                m.Pace = f < OldDemonKingArt.BrokenFall ? OldDemonKingArt.BrokenSeconds : 0;
            }
            else if (body.BossState == BossState.Stun)
            {
                // The strength out of him: his hands hang and the crown leans, swaying so until it is over.
                pose = DemonKingPose.Stunned;
                int f = Mathf.FloorToInt(since / OldDemonKingArt.StunSeconds);
                frame = f < OldDemonKingArt.StunFall ? f : OldDemonKingArt.StunFall + Mathf.FloorToInt((since - OldDemonKingArt.StunFall * OldDemonKingArt.StunSeconds) / OldDemonKingArt.StunSways) % OldDemonKingArt.StunLoop;
                m.Dazed = now;
            }
            else if (goes && now - m.Dazed < OldDemonKingArt.StunSeconds * OldDemonKingArt.StunRise)
            {
                // The head up first, the hands off him, and the fire back in them last.
                pose = DemonKingPose.Stunned;
                frame = OldDemonKingArt.StunFall + OldDemonKingArt.StunLoop + Mathf.Min(OldDemonKingArt.StunRise - 1, Mathf.FloorToInt((now - m.Dazed) / OldDemonKingArt.StunSeconds));
            }
            // The end of a glide lasts until he sends his shadow ahead for the next.
            else if (body.BossState == BossState.Approach && DemonBeckons(Mathf.Min(stood, since), out int beckons))
            {
                (pose, frame) = (DemonKingPose.Beckon, beckons);
            }
            else if (goes && m.MovedAt >= 0 && stood - DemonStopped < OldDemonKingArt.HaltSeconds * OldDemonKingArt.FramesOf(DemonKingPose.Halt))
            {
                pose = DemonKingPose.Halt;
                frame = Mathf.Clamp(Mathf.FloorToInt((stood - DemonStopped) / OldDemonKingArt.HaltSeconds), 0, OldDemonKingArt.FramesOf(pose) - 1);
            }
            else rests = true;

            // At rest: his breaths, the fire in his palm now and then, a shudder when struck.
            float rested = Breathes(m, rests, 1);
            float hurt = SinceFlinch(m, body, 1.1f);
            if (rests && !dead)
            {
                int breath = OldDemonKingArt.FramesOf(DemonKingPose.Idle), tic = OldDemonKingArt.FramesOf(DemonKingPose.Tic);
                float breaths = OldDemonKingArt.IdleSeconds * breath * DemonBreaths, at = Mathf.Repeat(rested, breaths + OldDemonKingArt.TicSeconds * tic);
                (pose, frame) = at < breaths ? (DemonKingPose.Idle, Mathf.FloorToInt(at / OldDemonKingArt.IdleSeconds) % breath) : (DemonKingPose.Tic, Mathf.Min(tic - 1, Mathf.FloorToInt((at - breaths) / OldDemonKingArt.TicSeconds)));
                int flinch = Mathf.FloorToInt(hurt / OldDemonKingArt.HurtSeconds);
                if (pose == DemonKingPose.Idle && m.Joints == 0 && flinch < OldDemonKingArt.FramesOf(DemonKingPose.Hurt)) (pose, frame) = (DemonKingPose.Hurt, flinch);
            }

            int lands = OldDemonKingArt.StrikeFrame(pose);
            bool swings = lands >= 0 && frame <= lands;
            int goal = sector;
            sector = TurnTo(m, sector, swings ? 0 : m.Left);
            int by = m.Side < 0 ? 0 : ViewsBetween(m.Side, sector);
            if (by != 0) (m.Right, m.TurnedAt) = (by < 0, now);
            m.Side = sector;
            if (!dead) _demonFaced[body.EntityId] = sector;
            var (view, turned) = BossSectors[sector];
            int step = DemonJoint(m, pose, frame, dead || swings || pose == DemonKingPose.Enter || pose == DemonKingPose.Asleep || pose == DemonKingPose.Hurt);

            System.Func<PixelImage> draw;
            string key;
            int code;
            if (step > 0)
            {
                var (from, fromFrame, to, toFrame, joints) = ((DemonKingPose)m.From, m.FromFrame, (DemonKingPose)m.To, m.ToFrame, m.Joints);
                key = $"demonking/{view}/J/{from}/{fromFrame}/{to}/{toFrame}/{step}of{joints}";
                draw = () => OldDemonKingArt.DrawJoint(view, from, fromFrame, to, toFrame, step, joints);
                code = JointCode(key) + (turned ? 1 : 0);
            }
            else if ((pose == DemonKingPose.Idle || pose == DemonKingPose.Glide) && now - m.TurnedAt < OldDemonKingArt.TurnSteps * OldDemonKingArt.TurnStepSeconds)
            {
                // His face is round first; the shoulders, then the cloak and the hair, come after it. In a mirror his right is his left.
                int turns = Mathf.FloorToInt((now - m.TurnedAt) / OldDemonKingArt.TurnStepSeconds), basis = pose == DemonKingPose.Glide ? frame / 5 * 5 : 0;
                bool right = m.Right != turned, on = goal != sector;
                key = $"demonking/{view}/T/{pose}/{basis}/{(right ? "right" : "left")}{(on ? "on" : "")}/{turns}";
                draw = () => OldDemonKingArt.DrawTurn(view, pose, basis, right, on, turns);
                code = JointCode(key) + (turned ? 1 : 0);
            }
            else
            {
                key = $"demonking/{view}/{pose}/{frame}";
                draw = () => OldDemonKingArt.Draw(view, pose, frame);
                code = 1600000 + (((int)pose * 8 + (int)view) * 64 + frame) * 2 + (turned ? 1 : 0);
            }
            if (code == body.Frame) return;
            body.Frame = code;
            var pivot = new Vector2(0.5f, OldDemonKingArt.Floor / (float)OldDemonKingArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + OldDemonKingArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            var held = OldDemonKingArt.JointsOf(view, pose, frame);
            _demonHead = new Vector3((turned ? -held.HeadX : held.HeadX) / Ppu, held.HeadY / Ppu, 0);
            _demonHand = new Vector3((turned ? -held.RightX : held.RightX) / Ppu, held.RightY / Ppu, 0);
        }

        // How long a blow's swing takes before it strikes.
        static float DemonSwing(DemonKingPose blow, int strike)
        {
            float swing = 0;
            for (int f = 0; f < strike; f++) swing += OldDemonKingArt.FrameSeconds(blow, f);
            return swing;
        }

        // Whether his hands are coming down for a beat of his finisher or are down from it, and at which frame: they set
        // out so that they are there as it lands, and one beat is swung for once.
        bool DemonBeats(DemonMotion m, DemonKingPose blow, out int frame)
        {
            float now = Time.time;
            int strike = Mathf.Max(0, OldDemonKingArt.StrikeFrame(blow));
            float swing = DemonSwing(blow, strike);
            // One that was not seen coming (DemonStrikesAgain).
            if (_demonStruck - m.Lands > DemonBeatGap) m.Lands = _demonStruck;
            float next = now >= m.Lands ? DemonNextBeat(m.Lands + DemonBeatGap) : 99;
            if (next < swing) m.Lands = now + next;
            float past = now - m.Lands;
            frame = past < 0 ? Mathf.Clamp(DemonBlowFrame(blow, 0, swing + past), 0, Mathf.Max(0, strike - 1)) : past < DemonBeatRests ? DemonBlowFrame(blow, strike, past) : -1;
            return frame >= 0;
        }

        // How long until the next beat of his finisher after a time.
        float DemonNextBeat(float after)
        {
            float next = 99;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Warning == AttackWarning.Safe || BlowOf(hazard).Boss != DemonKingId) continue;
                float left = (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (left < next && Time.time + left > after) next = left;
            }
            return next;
        }

        // Whether he sends his shadow ahead now: the last of the time he stands before he goes after it.
        static bool DemonBeckons(float stood, out int frame)
        {
            int frames = OldDemonKingArt.FramesOf(DemonKingPose.Beckon);
            float into = stood - (World.GlideShadow - OldDemonKingArt.BeckonSeconds * frames);
            frame = Mathf.Clamp(Mathf.FloorToInt(into / OldDemonKingArt.BeckonSeconds), 0, frames - 1);
            return into >= 0 && stood < World.GlideShadow + DemonStays;
        }

        // The frame between two poses to draw, or 0 for the pose itself. free: nothing goes before this frame.
        static int DemonJoint(DemonMotion m, DemonKingPose pose, int frame, bool free)
        {
            var last = (DemonKingPose)m.Pose;
            bool follows = m.Pose < 0 || free || OldDemonKingArt.Follows(last, pose);
            if (free) m.Joints = 0;
            int to = pose == DemonKingPose.Glide ? 0 : frame;
            // A sign goes on while the frames between are drawn: they come to where it will be by then.
            if (m.Pace > 0) to = Mathf.Min((pose == DemonKingPose.Broken ? OldDemonKingArt.BrokenFall : OldDemonKingArt.FramesOf(pose)) - 1, (frame + Mathf.CeilToInt(4.5f * JointSeconds / m.Pace)) / 2 * 2);
            return JointStep(m, (int)pose, frame, follows, DemonLeaves(last, m.Frame), to, DemonJoints);
        }

        // Few of the frames he may leave are told apart, so there are not too many pictures to keep.
        static int DemonLeaves(DemonKingPose pose, int frame) => pose switch
        {
            DemonKingPose.Idle or DemonKingPose.Hurt or DemonKingPose.Dazzled => 0,
            DemonKingPose.Glide => frame / 5 * 5,
            DemonKingPose.Tic => frame / 4 * 4,
            DemonKingPose.Halt => frame / 2 * 2,
            _ => OldDemonKingArt.WindsUp(pose) ? frame / 2 * 2 : frame,
        };

        static readonly System.Func<int, int, int, int, int> DemonJoints = (from, fromFrame, to, toFrame) => OldDemonKingArt.JointsBetween((DemonKingPose)from, fromFrame, (DemonKingPose)to, toFrame);

        // ---- The end: the crown goes out, he kneels, and what he was comes apart in threads of dark light that go to the
        // scabbard. ----

        // How each fall began: the pose he was in and the frames drawn between that and the fall.
        sealed class DemonFell
        {
            public DemonKingPose From;
            public int Frame, Joints, Shown = -99;
            public Vector2 Pivot = new Vector2(0.5f, OldDemonKingArt.Floor / (float)OldDemonKingArt.Height);
        }

        // The frame of the fall the frames between come to: where it is by then.
        const int DemonFallMet = 1;

        readonly Dictionary<Fall, DemonFell> _demonFell = new Dictionary<Fall, DemonFell>();

        void DemonFalls(int id, Vector3 at)
        {
            var m = MotionLeft<DemonMotion>(id);
            var (view, turned) = BossSectors[_demonFaced.TryGetValue(id, out int s) ? s : 6];
            _demonFaced.Remove(id);
            _bossMotions.Remove(id);
            float feet = m?.Feet ?? 0;
            // It stands where he stood: on his feet, not on the spot the rules have him.
            var fell = new DemonFell { Pivot = new Vector2(0.5f, (OldDemonKingArt.Floor + feet * Ppu) / OldDemonKingArt.Height) };
            if (m != null && m.Pose >= 0)
            {
                (fell.From, fell.Frame) = ((DemonKingPose)m.Pose, DemonLeaves((DemonKingPose)m.Pose, m.Frame));
                fell.Joints = OldDemonKingArt.JointsBetween(fell.From, fell.Frame, DemonKingPose.Fall, DemonFallMet);
            }
            var renderer = Renderer(_root.transform, "The old king kneeling", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y - feet);
            renderer.flipX = turned;
            var fall = new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Demon = true };
            _falls.Add(fall);
            _demonFell[fall] = fell;
            // Drawn at once: the body is gone from this frame on.
            UpdateDemonFall(fall);
            Hear(Sound.DemonFall, at, 1);
            // What he drops is not seen while he sinks: it comes when his cloak has spread and he is on his way out, from the
            // sides of where he lay.
            HoldLoot(at, DemonLootComes, 1.9f);
            DemonFallen++;
        }

        const float DemonLootComes = 3.5f;

        bool UpdateDemonFall(Fall fall)
        {
            if (!_demonFell.TryGetValue(fall, out var fell)) _demonFell[fall] = fell = new DemonFell();
            float age = Time.time - fall.Since;
            if (age >= DemonFallSeconds)
            {
                Object.Destroy(fall.Renderer.gameObject);
                _demonFell.Remove(fall);
                return false;
            }
            int frame = OldDemonKingArt.FrameAt(DemonKingPose.Fall, age / DemonFallSeconds);
            int step = 1 + Mathf.FloorToInt(age / JointSeconds), shown = step <= fell.Joints ? -step : frame;
            if (shown != fell.Shown)
            {
                fell.Shown = shown;
                var (view, joints) = (fall.View, fell.Joints);
                fall.Renderer.sprite = shown >= 0 ? Sprites.Get($"demonking/{view}/Fall/{frame}", () => OldDemonKingArt.Draw(view, DemonKingPose.Fall, frame), fell.Pivot)
                    : Sprites.Get($"demonking/{view}/J/{fell.From}/{fell.Frame}/Fall/{DemonFallMet}/{step}of{joints}", () => OldDemonKingArt.DrawJoint(view, fell.From, fell.Frame, DemonKingPose.Fall, DemonFallMet, step, joints), fell.Pivot);
            }
            if (frame == fall.Frame) return true;
            int last = fall.Frame;
            fall.Frame = frame;
            var at = fall.Renderer.transform.localPosition;
            // His hand finds the floor; and the weight of him after it, the cloth spilling out on both sides.
            if (last < 12 && frame >= 12) Chips(at + new Vector3(fall.Turned ? -0.6f : 0.6f, 0.1f, 0), Vector3.up, FxRamp.Dust, 5, 50, 30);
            if (last < 18 && frame >= 18)
            {
                Chips(at + new Vector3(-0.9f, 0.05f, 0), new Vector3(-1, 0.35f, 0), FxRamp.Dust, 9, 40, 60);
                Chips(at + new Vector3(0.9f, 0.05f, 0), new Vector3(1, 0.35f, 0), FxRamp.Dust, 9, 40, 60);
                _shake = Mathf.Max(_shake, 0.12f);
            }
            if (last < 8 && frame >= 8) Chips(at + new Vector3(0, 3.6f, 0), Vector3.up, FxRamp.Smoke, 8, 16, 80);
            if (frame >= DemonUnravels)
            {
                Chips(at + new Vector3(0, 1.2f, 0), _self.Position - at, FxRamp.Blackfire, 3, 60, 24);
                if (last < DemonUnravels) _demonWhite = Time.time;
            }
            return true;
        }
    }
}
