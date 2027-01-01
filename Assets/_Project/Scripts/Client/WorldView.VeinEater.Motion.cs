using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- How the vein eater moves (Docs/BossMotion.md; Art/VeinEaterArt.Motion.cs draws it): the earth moves before he
    // does. He goes to nobody on foot but down into it, his back coming up out of it and going down again, and leaves it
    // heaved up behind him. ----
    sealed partial class WorldView
    {
        // What his drawing remembers (WorldView.BossMotion.cs): the picture meant last, and the one he is on his way from,
        // for so many frames drawn between, each shown for so long; since when he digs, and how far his drills have turned.
        sealed class VeinMotion : AfterMotion
        {
            // The view he stood in when his head began to turn, and the frame of the turn he is in since when (-1: in none).
            public int Led, Tread = -1;
            public float TreadSince;
            public VeinLook Look, Left;
            public bool Drawn, Ate;
            public float Each, DugSince = -1, DugLast = -9, Dug, Feet;
            public int Phase = 1;
            public VeinOre Ore;
            // Where the last heave of earth was left, and on which side of his way.
            public Vector3 HeavedAt;
            public bool HeavedLeft;
        }

        const float VeinBreath = 4.8f, VeinFlinchEvery = 0.9f, VeinStaysUnder = 0.6f;
        // A bite of ore: how long he tears at the vein once he has reached it, and how long before that he is up out of the
        // ground to do it.
        const float VeinGnaws = 1.1f, VeinBites = 0.62f;
        // How long he is down when his own finisher is broken: in the earth, and with the mine come down. The same as
        // DownSeconds of the two in Core (World.VeinEater.Ultimates.cs), which has no name for them.
        const float VeinEarthBroken = 3, VeinMineBroken = 5;

        static float VeinBroken(Body body) => body.BossTook?.Id == "burrow" ? VeinEarthBroken : body.BossTook?.Id == "cave_in" ? VeinMineBroken : 0;

        // Standing open: what he does there runs on from one to the other, each begun and ended at his rest.
        static bool VeinStands(VeinPose pose) => pose == VeinPose.Idle || pose == VeinPose.Flinch || pose == VeinPose.Turn || pose == VeinPose.Halt;

        // Whether this picture follows on from the last by itself.
        static bool VeinFollows(VeinLook last, VeinLook now)
        {
            if (VeinStands(now.Pose) && (VeinStands(last.Pose) || last.Pose == VeinPose.Walk && now.Pose != VeinPose.Idle)) return true;
            if (last.Pose == now.Pose)
                switch (now.Pose)
                {
                    case VeinPose.Idle:
                    case VeinPose.Walk:
                    case VeinPose.Dig:
                    case VeinPose.Pant:
                    case VeinPose.Gnaw:
                    case VeinPose.Rush:
                        return true;
                    case VeinPose.Roar:
                        return now.Frame >= last.Frame || now.Frame >= VeinEaterArt.RoarRise;
                    case VeinPose.Broken:
                        return now.Frame >= last.Frame || now.Frame >= VeinEaterArt.BrokenFall;
                    default:
                        return now.Frame >= last.Frame - 1;
                }
            int strike = VeinEaterArt.StrikeFrame(now.Pose);
            if (strike > 0 && now.Frame <= strike)
                switch (now.Pose)
                {
                    case VeinPose.Swipe: return last.Pose == VeinPose.Rear && last.Frame >= 8;
                    case VeinPose.Throw: return last.Pose == VeinPose.Lift && last.Frame >= 8;
                    case VeinPose.Pound: return last.Pose == VeinPose.Slam && last.Frame >= 8 || last.Pose == VeinPose.Leap && last.Frame >= VeinEaterArt.LeapGone;
                    case VeinPose.Rise: return last.Pose == VeinPose.Dig || last.Pose == VeinPose.Sink && last.Frame >= 10;
                }
            return now.Pose == VeinPose.Dig && last.Pose == VeinPose.Sink && last.Frame >= 10;
        }

        // His pose from what he is doing: a wind-up run through its telegraph and held at the end of it, the blow's swing in
        // the last moment before it lands, and after it each frame of the blow for its own time. Between two pictures that
        // do not follow on he is drawn on the way, and a blow lands on its own picture all the same.
        void AnimateVeinEater(Body body, Vec2 facing, bool dead, bool moving)
        {
            var m = MotionOf<VeinMotion>(body);
            (m.Feet, m.Phase) = (body.Feet, Mathf.Clamp(body.BossPhase, 1, 3));
            // What he had in him goes as he dies, before he is dead here; on his back it stays.
            bool ate = VeinLode(out var eaten);
            if (ate || !m.Ate) m.Ore = ate ? eaten : VeinOreNow(body.BossPhase);
            m.Ate = ate || m.Ate && body.BossState != BossState.Dormant;
            TrackVeinStrokes();
            var attack = body.BossAttack;
            var state = body.BossState;
            float now = Time.time, since = now - body.BossSince, lands = 99;
            int facingSector = Steady(m, facing), goal = facingSector;
            bool walks = Walks(body, m, moving), turning = false, rests = false, digs = false, rage = false;
            float halted = SinceHalt(m, walks);
            var look = new VeinLook(VeinPose.Idle, 0);
            VeinLook Through(VeinPose p, float progress) => new VeinLook(p, Mathf.Clamp(Mathf.FloorToInt(progress * VeinEaterArt.FramesOf(p)), 0, VeinEaterArt.FramesOf(p) - 1));
            VeinLook Roars()
            {
                int rise = Mathf.FloorToInt(since / 0.06f);
                return new VeinLook(VeinPose.Roar, rise < VeinEaterArt.RoarRise ? rise : VeinEaterArt.RoarRise + Mathf.FloorToInt(now * 14) % 4);
            }
            // A blow from where it strikes; false once it is over.
            bool After(VeinPose blow, float left)
            {
                for (int f = VeinEaterArt.StrikeFrame(blow); f < VeinEaterArt.FramesOf(blow); f++)
                {
                    left -= VeinEaterArt.FrameSeconds(blow, f);
                    if (left >= 0) continue;
                    look = new VeinLook(blow, f);
                    return true;
                }
                return false;
            }
            // A wind-up over so long, then the swing of its blow, to strike when lands is over.
            void Winds(VeinPose wind, VeinPose blow, float over)
            {
                int strike = VeinEaterArt.StrikeFrame(blow);
                float swing = Mathf.Min(strike * VeinEaterArt.FrameSeconds(blow, 0), 0.5f * over);
                look = lands > swing ? new VeinLook(wind, VeinEaterArt.WindFrame(wind, 1 - (lands - swing) / (over - swing), now))
                    : new VeinLook(blow, Mathf.Clamp(Mathf.FloorToInt((1 - lands / swing) * strike), 0, strike - 1));
            }

            if (dead)
            {
                // His end is drawn on its own (VeinFalls), from the picture he was in.
            }
            else if (Entering(body))
            {
                // Asleep under his mound; woken, up through the floor (VeinPose.Emerge, Docs/Bosses.md 입장 연출).
                int up = EnterFrame(body, VeinEaterArt.EnterFrames(body.EntersAgain));
                // The earth over him goes up and down with his breath.
                if (body.BossState == BossState.Dormant) up = Mathf.RoundToInt(1 - Mathf.Cos(now * Mathf.PI * 2 / VeinBreath));
                look = new VeinLook(VeinPose.Emerge, up);
            }
            // Worn out by his finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (state == BossState.Groggy)
            {
                var (tired, at) = BossTired.VeinEater(TiredOf(body));
                look = new VeinLook(tired, at);
            }
            else if (state == BossState.Stun)
            {
                // Broken: the knees, the drills, the neck; then low over them until the stun lets go, and up again at the end.
                int fell = Mathf.FloorToInt(since / VeinEaterArt.BrokenSeconds);
                float up = GetsUp(body, since, VeinEaterArt.RiseSeconds, VeinBroken(body));
                look = new VeinLook(VeinPose.Broken, up >= 0 ? VeinEaterArt.BrokenFall + VeinEaterArt.BrokenHold + Mathf.Min(VeinEaterArt.BrokenRise - 1, Mathf.FloorToInt(up * VeinEaterArt.BrokenRise))
                    : fell < VeinEaterArt.BrokenFall ? fell : VeinEaterArt.BrokenFall + Mathf.FloorToInt((since - VeinEaterArt.BrokenFall * VeinEaterArt.BrokenSeconds) / VeinEaterArt.BrokenBreath) % VeinEaterArt.BrokenHold);
            }
            else if ((state == BossState.Recover || state == BossState.Approach || state == BossState.Telegraph && attack?.Shape == AttackShape.Beats)
                     && VeinStrokePose(ref goal, ref look, ref lands))
            {
                // The drills up and down again for every beat (WorldView.VeinEater.cs).
                digs = look.Pose == VeinPose.Dig;
                // Already under it, he need not go down again.
                if (look.Pose == VeinPose.Sink && m.DugSince >= 0) digs = true;
                if (digs) m.DugLast = now;
            }
            else if (m.DugSince >= 0 && now - m.DugLast < VeinStaysUnder && (state == BossState.Recover || state == BossState.Telegraph) && attack?.Shape == AttackShape.Beats)
            {
                // Not up for a breath between two blows from below.
                digs = true;
            }
            else if (state == BossState.Approach && (walks || m.DugSince >= 0 && now - m.DugSince < 0.4f))
            {
                // He does not walk to anyone: down into the earth, and along with only his back out of it.
                digs = true;
            }
            else if (state == BossState.Roar) look = Roars();
            else if (state == BossState.Charge)
            {
                // Running flat out: legs at twice the walk.
                look = new VeinLook(VeinPose.Rush, Mathf.FloorToInt(m.Ran * 5) % VeinEaterArt.FramesOf(VeinPose.Rush));
                rage = attack != null && attack.Count > 1;
            }
            else if (state == BossState.Telegraph && attack != null)
            {
                float warned = TelegraphOf(body, attack), progress = Mathf.Clamp01(since / warned);
                lands = Mathf.Max(0, warned - since);
                switch (attack.Shape)
                {
                    case AttackShape.Cone:
                        Winds(VeinPose.Rear, VeinPose.Swipe, warned);
                        break;
                    case AttackShape.Burst:
                        Winds(VeinPose.Lift, VeinPose.Throw, warned);
                        break;
                    case AttackShape.Charge:
                        look = Through(VeinPose.Crouch, progress);
                        rage = attack.Count > 1;
                        break;
                    case AttackShape.Burrow:
                    case AttackShape.Orbit:
                    {
                        // Down into the floor or the wall and along in it, and up where it bursts.
                        float down = Mathf.Min(0.45f, 0.6f * warned);
                        int deeper = Mathf.FloorToInt((lands - 4 * 0.04f) / 0.04f);
                        if (since < down) look = Through(VeinPose.Sink, since / down);
                        else if (lands > 7 * 0.04f) digs = true;
                        else look = new VeinLook(VeinPose.Rise, attack.Shape == AttackShape.Orbit ? Mathf.Min(2, 6 - deeper - 4) : Mathf.Clamp(6 - Mathf.FloorToInt(lands / 0.04f), 0, 6));
                        break;
                    }
                    case AttackShape.Leap:
                        // Up out of the picture, and down out of it again as the floor under him is about to go.
                        look = lands < 3 * JointSeconds ? new VeinLook(VeinPose.Leap, VeinEaterArt.LeapGone + 2 - Mathf.Min(2, Mathf.FloorToInt(lands / JointSeconds)))
                            : new VeinLook(VeinPose.Leap, Mathf.Clamp(Mathf.FloorToInt(progress / 0.62f * VeinEaterArt.LeapGone), 0, VeinEaterArt.LeapGone - 1));
                        break;
                    case AttackShape.Trail:
                        look = new VeinLook(VeinPose.Plunge, VeinEaterArt.WindFrame(VeinPose.Plunge, progress, now));
                        break;
                    case AttackShape.Spiral:
                        look = Through(VeinPose.Curl, progress);
                        break;
                    case AttackShape.Summon:
                        look = Roars();
                        break;
                    case AttackShape.Eat:
                        // Along under the ground to the ore, and up in front of it to sink a drill in as he gets there.
                        if (lands > VeinBites) digs = true;
                        else Winds(VeinPose.Rear, VeinPose.Swipe, VeinBites);
                        break;
                    default:
                        Winds(VeinPose.Slam, VeinPose.Pound, warned);
                        break;
                }
            }
            else if (state == BossState.Recover && attack != null)
            {
                switch (attack.Shape)
                {
                    case AttackShape.Beats:
                        // Out of the ground and out of breath.
                        look = new VeinLook(VeinPose.Pant, Mathf.FloorToInt(since * 10) % VeinEaterArt.FramesOf(VeinPose.Pant));
                        break;
                    case AttackShape.Spiral:
                    {
                        // Spinning on the spot while the volleys fly, then uncurling.
                        int last = VeinEaterArt.FramesOf(VeinPose.Curl) - 1;
                        float spin = attack.Width * 0.3f + 0.2f;
                        if (since < spin)
                        {
                            look = new VeinLook(VeinPose.Curl, last);
                            m.Shown = goal = Mathf.FloorToInt(now * 18) % 8;
                        }
                        else rests = true;
                        break;
                    }
                    case AttackShape.Trail:
                        if (since < 0.3f) look = new VeinLook(VeinPose.Plunge, VeinEaterArt.FramesOf(VeinPose.Plunge) - 1);
                        else rests = true;
                        break;
                    case AttackShape.Eat:
                    {
                        // The drill in, and then the one and the other until he has it out.
                        float bit = 3 * VeinEaterArt.FrameSeconds(VeinPose.Swipe, VeinEaterArt.StrikeFrame(VeinPose.Swipe));
                        if (since < bit) rests = !After(VeinPose.Swipe, since);
                        else if (since < bit + VeinGnaws) look = new VeinLook(VeinPose.Gnaw, Mathf.FloorToInt((since - bit) * 18) % VeinEaterArt.FramesOf(VeinPose.Gnaw));
                        else rests = true;
                        break;
                    }
                    case AttackShape.Charge:
                    case AttackShape.Summon:
                        rests = true;
                        break;
                    default:
                        // From the strike on (out of the wall he bursts up, a quake lands).
                        rests = !After(attack.Shape == AttackShape.Cone ? VeinPose.Swipe : attack.Shape == AttackShape.Burst ? VeinPose.Throw
                            : attack.Shape == AttackShape.Burrow || attack.Shape == AttackShape.Orbit ? VeinPose.Rise : VeinPose.Pound, since);
                        break;
                }
            }
            else rests = true;

            if (rests && walks)
            {
                // The few steps he takes on foot.
                rests = false;
                int count = VeinEaterArt.FramesOf(VeinPose.Walk);
                look = new VeinLook(VeinPose.Walk, Mathf.FloorToInt(m.Ran / VeinEaterArt.Stride * count) % count);
            }
            if (digs)
            {
                if (m.DugSince < 0) (m.DugSince, m.Dug, m.HeavedAt) = (now, 0, body.Position);
                // By the ground he covers; on the spot he digs on.
                m.Dug += Mathf.Clamp(Vector3.Distance(body.Position, body.LastPosition) * 5, Time.deltaTime * 12, Time.deltaTime * 24);
                look = new VeinLook(VeinPose.Dig, Mathf.FloorToInt(m.Dug) % VeinEaterArt.FramesOf(VeinPose.Dig));
                Heaves(body, m);
            }
            else m.DugSince = -1;
            DrawHeaves(body);

            // Which way: round through the views between, there by the time he strikes.
            int struck = look.Pose == VeinPose.Plunge ? VeinEaterArt.FramesOf(VeinPose.Plunge) - 1 : VeinEaterArt.StrikeFrame(look.Pose);
            bool strikes = struck > 0 && look.Frame >= struck && look.Frame <= struck + 1, begins = !look.Equals(m.Look);
            if (strikes && begins && (goal != facingSector || look.Pose == VeinPose.Swipe)) m.Shown = goal;
            // Where he stands open his head goes round before the rest of him.
            if (rests) turning = TurnsHeadFirst(m, goal);
            int sector = TurnTo(m, goal, struck > 0 && look.Frame < struck ? 0 : lands > 1 ? 1 : lands);

            if (rests) look = VeinStanding(body, m, sector, turning, halted);
            else (m.Tread, m.Breath) = (-1, 0);
            begins = !look.Equals(m.Look);

            // The way from the last picture to this one, when it does not follow on; never past the moment he strikes.
            if (!m.Drawn || dead) (m.Drawn, m.Joints) = (true, 0);
            else if (begins && !VeinFollows(m.Look, look))
            {
                // Not halfway there yet, he starts from where he started from.
                bool early = m.Joints > 0 && (now - m.JointSince) / m.Each < m.Joints * 0.5f;
                if (!early) m.Left = VeinEaterArt.Kept(m.Look);
                m.JointSince = now;
                m.Joints = VeinEaterArt.JointsBetween(m.Left, look);
                m.Each = Mathf.Min(JointSeconds, lands / (m.Joints + 1));
            }
            // A blow throws him out of whatever he was settling into.
            if (strikes || look.Pose == VeinPose.Flinch) m.Joints = 0;
            m.Look = look;
            int step = m.Joints == 0 ? 0 : 1 + Mathf.FloorToInt((now - m.JointSince) / m.Each), joints = m.Joints;
            if (step > joints) (step, m.Joints) = (0, 0);

            var (view, turned) = BossSectors[sector];
            string key = VeinKey(view, m.Left, look, step, joints, m.Phase, rage, m.Ore, out var draw);
            int code = JointCode(key) + (turned ? 1 : 0);
            if (code == body.Frame) return;
            body.Frame = code;
            body.Shape.sprite = Sprites.Standing(key, draw);
            // The white of him only when he is struck.
            body.White = () => Sprites.Standing(key + "/white", () => draw().Silhouette());
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            // The name and the warning sign sit over the body, not over the room left above it for a leap.
            body.Top = -body.Feet + VeinEaterArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // Open to them: turning to where they are, feeling a blow, coming to a stop, or at his rest.
        VeinLook VeinStanding(Body body, VeinMotion m, int sector, bool turning, float halted)
        {
            float settled = SinceTurn(m, turning), felt = SinceBlow(m, body, VeinFlinchEvery, VeinEaterArt.FlinchBack, VeinEaterArt.FlinchSeconds);
            var (view, mirrored) = BossSectors[sector];
            // Which way his face goes in the picture as it is drawn: to the other side where his back is seen, and drawn in
            // where he starts from the side.
            bool led = settled <= 0 && m.Tread < 0 || m.Led == sector;
            int way = view == BossView.Side ? led && settled <= 0 ? -1 : 1 : (mirrored ? -m.Way : m.Way) * (view == BossView.Back || view == BossView.BackSide ? -1 : 1);
            if (settled <= 0)
            {
                // The head, and with every view he comes round to a foot carried over, the one and then the other.
                m.Breath = 0;
                if (m.Tread < 0) (m.Tread, m.Led, m.TreadSince) = (0, sector, Time.time);
                else if (m.Tread == 0 && sector != m.Led || m.Tread > 0 && Time.time - m.TreadSince >= TurnSeconds / 2)
                    (m.Tread, m.TreadSince) = (1 + m.Tread % VeinEaterArt.TurnSteps, Time.time);
                return new VeinLook(VeinPose.Turn, (way > 0 ? 0 : VeinEaterArt.TurnWays) + m.Tread);
            }
            m.Tread = -1;
            if (felt < VeinEaterArt.FlinchSeconds)
            {
                m.Breath = 0;
                return new VeinLook(VeinPose.Flinch, VeinEaterArt.FlinchAt(felt));
            }
            if (settled < VeinEaterArt.TurnSettles * VeinEaterArt.SettleSeconds)
                return new VeinLook(VeinPose.Turn, 2 * VeinEaterArt.TurnWays + (way > 0 ? 0 : VeinEaterArt.TurnSettles) + Mathf.FloorToInt(settled / VeinEaterArt.SettleSeconds));
            if (halted < VeinEaterArt.HaltFrames * VeinEaterArt.HaltSeconds)
                return new VeinLook(VeinPose.Halt, VeinEaterArt.HaltOf(m.HaltedRan / VeinEaterArt.Stride % 1) + Mathf.FloorToInt(halted / VeinEaterArt.HaltSeconds));
            return new VeinLook(VeinPose.Idle, Mathf.FloorToInt(Breathes(m, true, VeinBreath) * VeinEaterArt.RestFrames) % VeinEaterArt.RestFrames);
        }

        // The name of a picture of him, and what draws it. His phase shows in nothing but the ore.
        static string VeinKey(BossView view, VeinLook left, VeinLook look, int step, int joints, int phase, bool rage, VeinOre ore, out System.Func<PixelImage> draw)
        {
            string tail = ore == VeinOre.None ? $"{phase}{(rage ? "r" : "")}" : $"{ore}{(rage ? "r" : "")}";
            if (step == 0)
            {
                draw = () => VeinEaterArt.Draw(view, look.Pose, look.Frame, phase, rage, ore);
                return $"vein/{view}/{look}/{tail}";
            }
            var to = VeinEaterArt.Kept(look);
            draw = () => VeinEaterArt.DrawJoint(view, left, to, step, joints, phase, rage, ore);
            return $"vein/{view}/{to.Pose}<{left}/{to}/{step}of{joints}/{tail}";
        }

        // ---- the earth he leaves heaved up behind him ----

        readonly List<(SpriteRenderer Renderer, Vector3 At, float Since)> _heaves = new List<(SpriteRenderer, Vector3, float)>();
        const float HeaveEvery = 0.45f, HeaveSeconds = 0.075f;

        void Heaves(Body body, VeinMotion m)
        {
            var went = body.Position - m.HeavedAt;
            if (went.magnitude < HeaveEvery) return;
            // Not across a jump from one place to another.
            if (went.magnitude < 3 * HeaveEvery)
            {
                var side = new Vector3(-went.y, went.x, 0).normalized * (m.HeavedLeft ? 0.16f : -0.16f);
                var renderer = Renderer(body.Root.transform, "Heave", null, Color.white);
                renderer.sortingOrder = TrenchOrder + 1;
                _heaves.Add((renderer, m.HeavedAt - new Vector3(0, body.Feet, 0) + side, Time.time));
            }
            (m.HeavedAt, m.HeavedLeft) = (body.Position, !m.HeavedLeft);
        }

        void DrawHeaves(Body body)
        {
            for (int i = _heaves.Count - 1; i >= 0; i--)
            {
                var (renderer, at, since) = _heaves[i];
                int frame = Mathf.FloorToInt((Time.time - since) / HeaveSeconds);
                if (renderer != null && frame < VeinEaterArt.HeaveFrames)
                {
                    renderer.sprite = Sprites.Standing($"fx/heave/{frame}", () => VeinEaterArt.Heave(frame));
                    renderer.transform.position = at;
                    continue;
                }
                if (renderer != null) Object.Destroy(renderer.gameObject);
                _heaves.RemoveAt(i);
            }
        }

        // ---- his end ----

        // How long he lies before he is gone, and how long that takes.
        const float VeinFallLies = 0.7f, VeinFallFades = 0.6f;

        // His head drops and he falls after it, onto both drills; they hold him for a moment, and one gives. He is down on
        // that shoulder, and then the earth comes up round him and takes him in. His ore goes dark, and it closes over him.
        partial void VeinFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<VeinMotion>(id) ?? new VeinMotion();
            at.y -= m.Feet;
            var (view, turned) = BossSectors[m.Shown < 0 ? 6 : m.Shown];
            int phase = m.Phase, last = VeinEaterArt.FramesOf(VeinPose.Fall) - 1, shown = int.MinValue;
            var ore = m.Ore;
            var (from, to) = (VeinEaterArt.Kept(m.Look), new VeinLook(VeinPose.Fall, 0));
            int joints = m.Drawn ? VeinEaterArt.JointsBetween(from, to) : 0;
            var renderer = Renderer(_root.transform, "Fallen vein eater", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            HearRoar(VeinId, at, 0.7f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            float age = 0;
            fall = new BossFall { Renderer = renderer, Goes = Goes };

            bool Goes()
            {
                // Counted frame by frame: while the last blow stops the picture, so does he.
                age += Mathf.Min(Time.deltaTime, 0.1f);
                float left = age;
                int frame = -joints;
                for (; frame < last; frame++)
                {
                    float lasts = frame < 0 ? JointSeconds : VeinEaterArt.FallSeconds(frame);
                    if (left < lasts) break;
                    left -= lasts;
                }
                bool still = frame == last;
                if (still && left > VeinFallLies + VeinFallFades) return false;
                if (frame != shown)
                {
                    int step = frame < 0 ? frame + joints + 1 : 0;
                    string key = VeinKey(view, from, frame < 0 ? to : new VeinLook(VeinPose.Fall, frame), step, joints, phase, false, ore, out var draw);
                    renderer.sprite = Sprites.Standing(key, draw);
                    if (shown < VeinEaterArt.FallStabs && frame >= VeinEaterArt.FallStabs)
                    {
                        // The drills in the floor.
                        Bits(at + new Vector3(0, 0.2f, 0), Vector3.up, DirtColor, 6);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f);
                        Hear(Sound.Thump, at, 1);
                    }
                    // The one drill slides away from under him; then all of his weight, the shoulder first.
                    if (shown < VeinEaterArt.FallGives && frame >= VeinEaterArt.FallGives) Bits(at + new Vector3(turned ? 0.7f : -0.7f, 0.1f, 0), turned ? Vector3.right : Vector3.left, DirtColor, 4);
                    if (shown < VeinEaterArt.FallDrops && frame >= VeinEaterArt.FallDrops)
                    {
                        Impact(at, 0.9f);
                        Bits(at + new Vector3(0, 0.1f, 0), Vector3.up, DirtColor, 8);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
                        Hear(Sound.Thump, at, 1);
                        Hear(Sound.Heavy, at, 0.9f);
                    }
                    if (shown < VeinEaterArt.FallSinks && frame >= VeinEaterArt.FallSinks) Hear(Sound.Tunnel, at, 0.8f);
                    if (frame >= VeinEaterArt.FallSinks && frame < last)
                    {
                        Bits(at + new Vector3(0.8f, 0.2f, 0), Vector3.up + Vector3.right, DirtColor, 2);
                        Bits(at + new Vector3(-0.8f, 0.2f, 0), Vector3.up + Vector3.left, DirtColor, 2);
                    }
                    shown = frame;
                }
                float grey = still ? Mathf.Clamp01(left / 0.7f) : 0, gone = still ? Mathf.Clamp01((left - VeinFallLies) / VeinFallFades) : 0;
                renderer.color = new Color(1 - 0.35f * grey, 1 - 0.35f * grey, 1 - 0.35f * grey, 1 - gone);
                return true;
            }
        }
    }
}
