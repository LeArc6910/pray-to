using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- How the plague marshal moves (Docs/BossMotion.md): rats carry the armour, so its weight goes before the plates
    // do. It comes apart where it stood and what lies there runs off; where they come together it is built again from the
    // floor up. What it sends after a blow it still orders: the butt of its spear knocked on the floor. The rules decide when
    // anything lands (World.PlagueMarshal.cs); this only fills the way there. ----
    sealed partial class WorldView
    {
        // An order it gives after its blow: when what it calls for lands.
        readonly struct MarshalOrder
        {
            public readonly int Cause;
            public readonly float Lands;

            public MarshalOrder(int cause, float lands) => (Cause, Lands) = (cause, lands);
        }

        sealed class MarshalMotion : BossMotion
        {
            // How long each frame of the pose is shown now, and how long until its blow lands (0: neither).
            public float Pace, Left;
            // The view it was drawn in before this one, since when it is drawn in this, and which way round it came.
            public int Was = -1, Before = -1, Came;
            public float TurnedAt = -9;
            // For its fall to go on from: where its feet are under its middle, its phase, and whether it was in pieces.
            public float Feet;
            public int Phase = 1;
            public bool Apart;
            // Where it fell apart, or is being built again, and since when it has lain in pieces (BossSince).
            public Vector3 At;
            public float FellAt = -1;
            // Whether it only frays (runs a few steps and is one again).
            public bool Frays;
            // Being built on the spot they run to: when last drawn so. Getting up without that: since when.
            public float BuiltAt = -9, RoseAt = -9;
            // What it still has to order, and the one it is giving.
            public readonly List<MarshalOrder> Orders = new List<MarshalOrder>();
            public float Giving = -1;
        }

        const float MarshalWalkTiles = PlagueMarshalArt.WalkTiles;
        // Breaths of 2.4 seconds; after three of them, the rat on its shoulders.
        const int MarshalBreaths = 3;
        // How long it takes to run off when it frays; the rest of that time there is nothing there but rats.
        const float MarshalFrayed = 0.42f;
        // It gives no two orders closer than this.
        const float MarshalOrderGap = 0.8f;

        void AnimateMarshal(Body body, Vec2 facing, bool dead, bool moving)
        {
            var m = MotionOf<MarshalMotion>(body);
            // Its fall is drawn on its own (MarshalFalls), from the pose it was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            var attack = body.BossAttack;
            float now = Time.time, since = now - body.BossSince;
            int sector = Steady(m, facing);
            var pose = MarshalPose.Idle;
            int frame = 0;
            (m.Pace, m.Left, m.Feet) = (0, 1, body.Feet);
            bool walks = Walks(body, m, moving);
            bool known = attack != null & PlagueMarshalArt.PosesOf(attack?.Id, out var windUp, out var blow);
            bool seen = true, rests = false, elsewhere = false;
            float giving = -1;
            int met = MarshalBlowFrame(MarshalPose.Gather, PlagueMarshalArt.StrikeFrame(MarshalPose.Gather), now - _marshalGathered);
            int rose = MarshalBlowFrame(MarshalPose.Rise, 0, now - m.RoseAt);
            if (body.BossState != BossState.Scatter) m.FellAt = -1;
            TrackMarshalOrders(body, m, attack);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                if (body.BossState == BossState.Dormant)
                {
                    pose = MarshalPose.Asleep;
                    frame = Mathf.FloorToInt(now * 5) % PlagueMarshalArt.FramesOf(pose);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = MarshalPose.Enter;
                    frame = PlagueMarshalArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.PlagueMarshal(TiredOf(body));
            else if (body.BossState == BossState.Roar)
            {
                pose = MarshalPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < PlagueMarshalArt.RoarFrom ? rise : PlagueMarshalArt.RoarFrom + (rise - PlagueMarshalArt.RoarFrom) % (PlagueMarshalArt.FramesOf(pose) - PlagueMarshalArt.RoarFrom);
            }
            else if (body.BossState == BossState.Scatter)
            {
                if (m.FellAt != body.BossSince)
                {
                    (m.FellAt, m.At, m.Frays) = (body.BossSince, body.Position, !_client.Props().Any(p => p.Kind == PropKind.Rats));
                }
                elsewhere = true;
                pose = MarshalPose.Scatter;
                float melts = m.Frays ? since * PlagueMarshalArt.Seconds(pose) / MarshalFrayed : since;
                frame = MarshalBlowFrame(pose, 0, melts);
                if (!m.Frays && MarshalComesTogether(m, out float together, out float left))
                {
                    // The rats have their spot: up one another there, and the plates round them, in time to come down on it.
                    float drops = 0;
                    int strike = PlagueMarshalArt.StrikeFrame(MarshalPose.Gather);
                    for (int f = 0; f < strike; f++) drops += PlagueMarshalArt.FrameSeconds(MarshalPose.Gather, f);
                    m.BuiltAt = now;
                    if (left <= drops) (pose, frame) = (MarshalPose.Gather, Mathf.Clamp(MarshalBlowFrame(MarshalPose.Gather, 0, drops - left), 0, strike - 1));
                    else (pose, frame) = (MarshalPose.Build, PlagueMarshalArt.FrameAt(MarshalPose.Build, together / Mathf.Max(0.01f, together + left - drops)));
                }
                // It has come down before the rules have it up again.
                else if (!m.Frays && now - m.BuiltAt < 0.6f) (pose, frame) = (MarshalPose.Gather, met >= 0 ? met : Mathf.Max(0, PlagueMarshalArt.StrikeFrame(MarshalPose.Gather) - 1));
                // Then there is only what runs about (DrawPlagueHeap).
                seen = frame >= 0;
                if (!seen) frame = PlagueMarshalArt.FramesOf(pose) - 1;
            }
            else if (rose >= 0 && (body.BossState == BossState.Stun || body.BossState == BossState.Recover || body.BossState == BossState.Approach))
            {
                (pose, frame) = (MarshalPose.Rise, rose);
            }
            else if (met >= 0 && (body.BossState == BossState.Stun || body.BossState == BossState.Recover))
            {
                (pose, frame) = (MarshalPose.Gather, met);
            }
            else if (body.BossState == BossState.Charge)
            {
                pose = MarshalPose.Charge;
                frame = Mathf.FloorToInt(since / PlagueMarshalArt.FrameSeconds(pose, 0)) % PlagueMarshalArt.FramesOf(pose);
            }
            else if (walks && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                // From where its feet are side by side.
                pose = MarshalPose.Walk;
                int frames = PlagueMarshalArt.FramesOf(pose);
                frame = (Mathf.FloorToInt(m.Ran * frames / MarshalWalkTiles) + frames / 4) % frames;
            }
            else if (body.BossState == BossState.Telegraph && known)
            {
                float telegraph = TelegraphOf(body, attack);
                int strike = Mathf.Max(0, PlagueMarshalArt.StrikeFrame(blow));
                float swing = 0;
                for (int f = 0; f < strike; f++) swing += PlagueMarshalArt.FrameSeconds(blow, f);
                float wound = 1 - Mathf.Min(0.5f, swing / telegraph);
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / telegraph);
                m.Left = (1 - progress) * telegraph;
                if (progress < wound || strike == 0)
                {
                    pose = windUp;
                    frame = PlagueMarshalArt.FrameAt(pose, progress / wound);
                    m.Pace = wound * telegraph / PlagueMarshalArt.FramesOf(pose);
                }
                else
                {
                    pose = blow;
                    int f = MarshalBlowFrame(blow, 0, (progress - wound) * telegraph);
                    frame = Mathf.Clamp(f < 0 ? strike - 1 : f, 0, strike - 1);
                }
            }
            else if (body.BossState == BossState.Recover && known && attack.Id != "swarm")
            {
                int strike = Mathf.Max(0, PlagueMarshalArt.StrikeFrame(blow));
                int f = MarshalBlowFrame(blow, strike, since);
                bool flood = attack.Id == "rat_flood";
                if (MarshalOrders(m, flood ? MarshalPose.Drive : MarshalPose.Order, body.BossSince, f < 0 || PlagueMarshalArt.Rests(blow, f), out int ordered, out giving)) (pose, frame) = (flood ? MarshalPose.Drive : MarshalPose.Order, ordered);
                else if (f >= 0 && m.Giving < body.BossSince) (pose, frame) = (blow, f);
                // More of the flood to come: the spear stays up over it.
                else if (flood && m.Orders.Any(o => o.Lands > now)) (pose, frame) = (MarshalPose.Herd, Mathf.FloorToInt(since / PlagueMarshalArt.FrameSeconds(MarshalPose.Herd, 0)) % PlagueMarshalArt.FramesOf(MarshalPose.Herd));
                else rests = true;
            }
            else if (body.BossState == BossState.Stun)
            {
                pose = since < PlagueMarshalArt.BrokenSeconds && now - _marshalGathered > since ? MarshalPose.Broken : MarshalPose.Stun;
                frame = pose == MarshalPose.Broken ? Mathf.FloorToInt(since / PlagueMarshalArt.BrokenSeconds * PlagueMarshalArt.BrokenFrames)
                    : Mathf.FloorToInt(Mathf.Max(0, since - PlagueMarshalArt.BrokenSeconds) * 5) % PlagueMarshalArt.FramesOf(pose);
            }
            else rests = true;

            // At rest: its breaths, a rat over its shoulders now and then, a shudder when struck.
            float rested = Breathes(m, rests, 1);
            float hurt = SinceFlinch(m, body, 1.1f);
            if (rests && !dead)
            {
                int breath = PlagueMarshalArt.FramesOf(MarshalPose.Idle), tic = PlagueMarshalArt.FramesOf(MarshalPose.Tic);
                float each = PlagueMarshalArt.FrameSeconds(MarshalPose.Idle, 0), run = PlagueMarshalArt.FrameSeconds(MarshalPose.Tic, 0), breaths = each * breath * MarshalBreaths;
                float at = Mathf.Repeat(rested, breaths + run * tic);
                (pose, frame) = at < breaths ? (MarshalPose.Idle, Mathf.FloorToInt(at / each) % breath) : (MarshalPose.Tic, Mathf.Min(tic - 1, Mathf.FloorToInt((at - breaths) / run)));
                int flinch = Mathf.FloorToInt(hurt / PlagueMarshalArt.FrameSeconds(MarshalPose.Flinch, 0));
                // Once begun it goes through: the frames that led into it are not a reason to leave it.
                if (pose == MarshalPose.Idle && (m.Joints == 0 || m.Pose == (int)MarshalPose.Flinch) && flinch < PlagueMarshalArt.FramesOf(MarshalPose.Flinch)) (pose, frame) = (MarshalPose.Flinch, flinch);
            }

            // Its own swarm is out on a run: it stands there in plates with nobody in them, and does not feel a blow.
            int emptied = rests && !dead && seen ? MarshalEmptied() : 0;
            if (emptied > 0 && pose != MarshalPose.Idle) (pose, frame) = (MarshalPose.Idle, 0);

            m.Apart = elsewhere && !seen;
            _marshalApart = !seen;
            body.Shape.enabled = body.Glow.enabled = seen;
            // In pieces it has no way to face: built again, it is turned at once.
            if (!seen) m.Shown = -1;
            bool swings = PlagueMarshalArt.StrikeFrame(pose) >= 0 && frame <= PlagueMarshalArt.StrikeFrame(pose);
            int goal = sector;
            sector = TurnTo(m, sector, swings ? 0 : m.Left);
            var (thirds, halves) = MarshalTurns(m, sector, goal, !dead && seen && pose is MarshalPose.Idle or MarshalPose.Walk);
            if (!dead) _marshalFaced[body.EntityId] = sector;
            var (view, turned) = BossSectors[sector];
            int phase = m.Phase = Mathf.Clamp(body.BossPhase, 1, 3);
            int step = MarshalJoint(m, pose, frame, dead || !seen || swings && giving < 0 || pose == MarshalPose.Enter || pose == MarshalPose.Asleep, giving < 0 || giving == m.Giving);
            m.Giving = Mathf.Max(m.Giving, giving);

            System.Func<PixelImage> draw;
            string key;
            int code;
            if (emptied > 0)
            {
                // Going it is drawn at a few points of a breath only.
                int at = emptied < PlagueMarshalArt.Empties ? frame / 4 * 4 : frame / 2 * 2;
                key = $"marshal/{view}/H/{emptied}/{at}/{phase}";
                draw = () => PlagueMarshalArt.DrawEmptied(view, emptied, at, phase);
                code = JointCode(key) + (turned ? 1 : 0);
            }
            else if (step > 0)
            {
                var (from, fromFrame, to, toFrame, joints) = ((MarshalPose)m.From, m.FromFrame, (MarshalPose)m.To, m.ToFrame, m.Joints);
                key = $"marshal/{view}/J/{from}/{fromFrame}/{to}/{toFrame}/{step}of{joints}/{phase}";
                draw = () => PlagueMarshalArt.DrawJoint(view, from, fromFrame, to, toFrame, step, joints, phase);
                code = JointCode(key) + (turned ? 1 : 0);
            }
            else if (thirds != 0 || halves != 0)
            {
                // Turning it stands as at the start of a breath: few pictures to keep.
                int at = pose == MarshalPose.Walk ? frame : 0;
                if (turned) halves = -halves;
                key = $"marshal/{view}/T/{pose}/{at}/{thirds}/{halves}/{phase}";
                draw = () => PlagueMarshalArt.DrawTurn(view, pose, at, thirds, halves, phase);
                code = JointCode(key) + (turned ? 1 : 0);
            }
            else
            {
                key = $"marshal/{view}/{pose}/{frame}/{phase}";
                draw = () => PlagueMarshalArt.Draw(view, pose, frame, phase);
                code = 1500000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            }
            if (code == body.Frame) return;
            body.Frame = code;
            var pivot = new Vector2(0.5f, PlagueMarshalArt.Floor / (float)PlagueMarshalArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + PlagueMarshalArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            var held = PlagueMarshalArt.JointsOf(view, pose, frame);
            // From its middle: its feet are drawn that far under it.
            Vector3 At(float x, float y) => new Vector3((turned ? -x : x) / Ppu, y / Ppu - body.Feet, 0);
            _marshalHead = At(held.HeadX, held.HeadY);
            _marshalBeak = At(held.BeakX, held.BeakY);
            _marshalTip = At(held.TipX, held.TipY);
            _marshalButt = At(held.ButtX, held.ButtY);
        }

        // How long after a view is turned to the spear is still on its way over, and the cape comes to rest.
        const float MarshalCrosses = 0.13f, MarshalUnwinds = 0.34f;

        // Seen from the front or from behind the spear is on one side of it, and in the next view on the other: how far the
        // hand is over before its chest for that (thirds), and how far behind the turn the cape is (halves, by the way round).
        static (int, int) MarshalTurns(MarshalMotion m, int sector, int goal, bool free)
        {
            float now = Time.time;
            if (m.Was != sector)
            {
                if (m.Was >= 0) (m.TurnedAt, m.Came) = (now, ViewsBetween(m.Was, sector) > 0 ? 1 : -1);
                else (m.TurnedAt, m.Came) = (-9, 0);
                (m.Before, m.Was) = (m.Was, sector);
            }
            if (!free) return (0, 0);
            static bool Over(int a, int b) => a >= 0 && (a, b) is (5, 6) or (6, 5) or (2, 3) or (3, 2);
            float since = now - m.TurnedAt, cross = 0, wound = 0;
            if (Over(m.Before, sector)) cross = 1 - since / MarshalCrosses;
            int by = ViewsBetween(sector, goal);
            if (by != 0 && Over(sector, (sector + (by > 0 ? 1 : 7)) % 8)) cross = Mathf.Max(cross, 1 - Mathf.Max(0, m.TurnsOn - now) / TurnSeconds);
            if (m.Came != 0 && since < MarshalUnwinds)
            {
                // Dragged behind, past where it hangs, and back.
                float u = since / MarshalUnwinds;
                wound = by != 0 || u < 0.4f ? 1 : u < 0.65f ? 0.5f : u < 0.9f ? -0.5f : 0;
            }
            return (Mathf.Clamp(Mathf.CeilToInt(cross * 3), 0, 3), Mathf.RoundToInt(wound * 2) * m.Came);
        }

        // The frame between two poses to draw, or 0 for the pose itself. free: nothing goes before this frame. same: the
        // order it gives is the one it was giving.
        static int MarshalJoint(MarshalMotion m, MarshalPose pose, int frame, bool free, bool same)
        {
            var last = (MarshalPose)m.Pose;
            bool follows = m.Pose < 0 || free || PlagueMarshalArt.Follows(last, pose) && (same || last != pose);
            if (free) m.Joints = 0;
            int to = frame;
            // A wind-up goes on while the frames between are drawn: they come to where it will be by then.
            if (PlagueMarshalArt.WindsUp(pose) && m.Pace > 0) to = Mathf.Min(PlagueMarshalArt.FramesOf(pose) - 1, (frame + Mathf.CeilToInt(4.5f * JointSeconds / m.Pace)) / 2 * 2);
            // Few of the frames it may leave are told apart, so there are not too many pictures to keep.
            int from = last == MarshalPose.Flinch ? m.Frame / 3 * 3 : last is MarshalPose.Idle or MarshalPose.Stun or MarshalPose.Herd ? 0 : last == MarshalPose.Walk || PlagueMarshalArt.WindsUp(last) ? m.Frame / 2 * 2 : m.Frame;
            return JointStep(m, (int)pose, frame, follows, from, to, MarshalJoints);
        }

        static readonly System.Func<int, int, int, int, int> MarshalJoints = (from, fromFrame, to, toFrame) => PlagueMarshalArt.JointsBetween((MarshalPose)from, fromFrame, (MarshalPose)to, toFrame);

        // The mark on the spot the heaps run together on: since when it is there and how long until they are one.
        bool MarshalComesTogether(MarshalMotion m, out float together, out float left)
        {
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Beat != 0 || hazard.Shape != HazardShape.Circle || AttackOf(hazard)?.Id != "swarm" || BlowOf(hazard).Boss != MarshalId) continue;
                float lasts = hazard.Duration / (float)World.TicksPerSecond;
                (together, left) = (view.Progress * lasts, (1 - view.Progress) * lasts);
                m.At = At3(hazard.Position);
                return true;
            }
            (together, left) = (0, 0);
            return false;
        }

        // What its blow has called for and is still on its way.
        void TrackMarshalOrders(Body body, MarshalMotion m, BossAttack attack)
        {
            float now = Time.time;
            m.Orders.RemoveAll(o => now > o.Lands + 1.2f);
            if (attack == null || body.BossState != BossState.Recover && body.BossState != BossState.Telegraph) return;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Beat == 0 || BlowOf(hazard).Boss != MarshalId) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                if (lands < now + 0.02f || m.Orders.Any(o => o.Cause == hazard.Cause && Mathf.Abs(o.Lands - lands) < 0.05f)) continue;
                m.Orders.Add(new MarshalOrder(hazard.Cause, lands));
            }
            m.Orders.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // Whether it is giving an order now, at which frame, and when that lands: the spear comes down as it does. may:
        // its blow is over, so that a new one may be begun.
        static bool MarshalOrders(MarshalMotion m, MarshalPose order, float since, bool may, out int frame, out float lands)
        {
            float now = Time.time, lead = 0;
            int strike = PlagueMarshalArt.StrikeFrame(order);
            for (int f = 0; f < strike; f++) lead += PlagueMarshalArt.FrameSeconds(order, f);
            (frame, lands) = (-1, -1);
            // The next one, once it is time to lift the spear for it; until then the last goes on.
            if (may && now > since + 0.1f)
                foreach (var next in m.Orders)
                    if (now >= next.Lands - lead && now < next.Lands - lead * 0.6f && next.Lands > m.Giving + MarshalOrderGap)
                    {
                        lands = next.Lands;
                        break;
                    }
            if (lands < 0 && m.Giving > since) lands = m.Giving;
            if (lands >= 0) frame = MarshalBlowFrame(order, 0, now - (lands - lead));
            if (frame < 0) lands = -1;
            return frame >= 0;
        }

        // Where it is drawn: where it fell apart or is being built, not where the rules have it meanwhile (MarshalExtras).
        void MarshalStays(Body body)
        {
            if (body.BossState != BossState.Scatter || _marshalApart) return;
            var m = MotionOf<MarshalMotion>(body);
            var off = m.At - body.Position;
            body.Shape.transform.localPosition += off;
            body.Glow.transform.localPosition = body.Shape.transform.localPosition;
            body.Shape.sortingOrder = FootOrder(m.At.y - body.Feet);
            body.Glow.sortingOrder = body.Shape.sortingOrder + 1;
            body.Shadow.enabled = false;
        }

        // ---- The end: the plates go down, the rats leave, the helm stays. ----

        const float MarshalLies = 2.6f;
        const float MarshalGoes = 1.4f;

        // How each fall began: the pose it was in, the frames drawn between that and the first of the fall, its phase.
        sealed class MarshalFell
        {
            public MarshalPose From;
            public int Frame, Joints, Phase = 1;
            public Vector2 Pivot;
            public bool Apart;
            public int Shown = -1;
        }

        readonly Dictionary<Fall, MarshalFell> _marshalFell = new Dictionary<Fall, MarshalFell>();

        void MarshalFalls(int id, Vector3 at)
        {
            var m = MotionLeft<MarshalMotion>(id);
            var (view, turned) = BossSectors[_marshalFaced.TryGetValue(id, out int sector) ? sector : 6];
            _marshalFaced.Remove(id);
            _bossMotions.Remove(id);
            var fell = new MarshalFell { Phase = m?.Phase ?? 1, Apart = m != null && m.Apart, Pivot = new Vector2(0.5f, (PlagueMarshalArt.Floor + (m?.Feet ?? 0) * Ppu) / PlagueMarshalArt.Height) };
            if (m != null && m.Pose >= 0 && !fell.Apart)
            {
                (fell.From, fell.Frame) = ((MarshalPose)m.Pose, m.Frame);
                fell.Joints = Mathf.Min(3, PlagueMarshalArt.JointsBetween(fell.From, fell.Frame, MarshalPose.Fall, 0));
            }
            var renderer = Renderer(_root.transform, "The marshal, falling", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y - (m?.Feet ?? 0));
            renderer.flipX = turned;
            var fall = new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Marshal = true };
            _falls.Add(fall);
            _marshalFell[fall] = fell;
            // Drawn at once: the body is gone from this frame on.
            UpdateMarshalFall(fall);
            MarshalFallen++;
            Hear(Sound.MarshalEnds, at, 1);
            LooseRats(at, 5, 4, 0.8f, 1.4f);
            // What it leaves is not seen before the plates are down, and then at either side of them.
            _marshalLeft = at;
            _marshalLefts.Clear();
            HoldLoot(at, PlagueMarshalArt.Seconds(MarshalPose.Fall), 1.6f, MarshalLies + MarshalGoes * 0.7f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.15f);
        }

        // What he leaves lies at either side of the heap of plates while that is there (only its picture: where it is picked up stays).
        Vector3 _marshalLeft = new Vector3(0, -9999, 0);
        readonly Dictionary<Drop, int> _marshalLefts = new Dictionary<Drop, int>();

        bool MarshalLeaves(Drop drop) => _lootFrom == _marshalLeft && Time.time <= _lootLies + LootFlies && (drop.Position - _lootFrom).sqrMagnitude <= 9;

        Vector3 MarshalLeft(Drop drop, float shown)
        {
            // One to the left, the next to the right, and out of the heap's own shade (they lie lower than it does).
            if (!_marshalLefts.TryGetValue(drop, out int which)) _marshalLefts[drop] = which = _marshalLefts.Count;
            float side = which % 2 == 0 ? -1 : 1;
            var beside = _lootFrom + new Vector3(side * (1.5f + 0.75f * (which / 2)), -1.75f, 0);
            var inner = new Vector3(beside.x - side * 0.5f, beside.y, 0);
            var rests = Vector3.Lerp(beside, drop.Position, Mathf.Clamp01((Time.time - _lootLies) / LootFlies));
            return Vector3.Lerp(inner, rests, shown) + new Vector3(0, 1.2f * shown * (1 - shown), 0);
        }

        bool UpdateMarshalFall(Fall fall)
        {
            if (!_marshalFell.TryGetValue(fall, out var fell)) _marshalFell[fall] = fell = new MarshalFell { Pivot = new Vector2(0.5f, PlagueMarshalArt.Floor / (float)PlagueMarshalArt.Height) };
            float age = Time.time - fall.Since, down = PlagueMarshalArt.Seconds(MarshalPose.Fall);
            if (age > down + MarshalLies + MarshalGoes)
            {
                Object.Destroy(fall.Renderer.gameObject);
                _marshalFell.Remove(fall);
                return false;
            }
            int frame = age >= down ? PlagueMarshalArt.FramesOf(MarshalPose.Fall) - 1 : PlagueMarshalArt.FrameAt(MarshalPose.Fall, age / down);
            // Dead in pieces, there is nothing left to stand: the plates lie where it would have been one again.
            if (fell.Apart) frame = Mathf.Max(frame, PlagueMarshalArt.FallEmpty);
            int step = 1 + Mathf.FloorToInt(age / JointSeconds), shown = step <= fell.Joints ? -1 - step : frame;
            // The rings of the last blow go out behind it: what the hand does as it lets go is seen.
            if (age < 0.8f)
                foreach (var wave in _waves)
                    if ((wave.Renderer.transform.localPosition - fall.Renderer.transform.localPosition).sqrMagnitude < 0.01f) wave.Renderer.sortingOrder = fall.Renderer.sortingOrder - 1;
            if (shown != fell.Shown)
            {
                fell.Shown = shown;
                var (view, joints, phase) = (fall.View, fell.Joints, fell.Phase);
                fall.Renderer.sprite = shown >= 0 ? Sprites.Get($"marshal/{view}/{MarshalPose.Fall}/{frame}/{phase}", () => PlagueMarshalArt.Draw(view, MarshalPose.Fall, frame, phase), fell.Pivot)
                    : Sprites.Get($"marshal/{view}/J/{fell.From}/{fell.Frame}/{MarshalPose.Fall}/0/{step}of{joints}/{phase}", () => PlagueMarshalArt.DrawJoint(view, fell.From, fell.Frame, MarshalPose.Fall, 0, step, joints, phase), fell.Pivot);
            }
            if (frame != fall.Frame)
            {
                int last = fall.Frame;
                fall.Frame = frame;
                var at = fall.Renderer.transform.localPosition;
                if (last < PlagueMarshalArt.FallKneels && frame >= PlagueMarshalArt.FallKneels)
                {
                    Hear(Sound.Thump, at, 0.7f);
                    foreach (float side in new[] { -1f, 1f }) Chips(at + new Vector3(0.5f * side, 0, 0), new Vector3(side, 0.3f, 0), FxRamp.Dust, 3, 12, 40);
                }
                if (frame >= PlagueMarshalArt.FallLeaves && frame < PlagueMarshalArt.FallEmpty)
                {
                    // Outward only, to both sides; the plates are seen to come down between them.
                    float side = (frame & 1) == 0 ? 1 : -1;
                    LooseRats(at + new Vector3(0.7f * side, 0, 0), 3, 5, 1.1f, 0, new Vector3(side, -0.1f, 0));
                }
                // The shoulder plates strike the floor, and the helm.
                if (last < PlagueMarshalArt.FallPlates && frame >= PlagueMarshalArt.FallPlates || last < PlagueMarshalArt.FallEmpty - 1 && frame >= PlagueMarshalArt.FallEmpty - 1)
                {
                    bool helm = frame >= PlagueMarshalArt.FallEmpty - 1;
                    Hear(Sound.Thump, at, helm ? 0.35f : 0.5f);
                    foreach (float side in new[] { -1f, 1f }) Chips(at + new Vector3(helm ? 0.2f * side : 1.1f * side, 0, 0), new Vector3(side, 0.4f, 0), FxRamp.Dust, helm ? 1 : 3, 10, 50);
                }
                if (last < PlagueMarshalArt.FallEmpty && frame >= PlagueMarshalArt.FallEmpty) AddFlash(at + new Vector3(0, 0.5f, 0), 0.9f, MarshalBrass, FlashKind.Sparkles);
            }
            fall.Renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((age - down - MarshalLies) / MarshalGoes));
            return true;
        }
    }
}
