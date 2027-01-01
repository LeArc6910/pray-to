using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The tide serpent of the underground lake (2026-11-28, Docs/Bosses.md 물살 뱀): a sea serpent coiled in three
    // loops, its head high on a tall neck. Every attack has its own wind-up of the whole body (the head drawn back low
    // and the coils wound tight before the lash, the head reared and the throat swelling before the jet, swelling all
    // over before the bubbles burst, the head dipped to the floor before the surge, the coils winding down into the
    // water before the whirlpool, towering before the crash, the frills flared before the cross, rearing as high as it
    // goes before the spout), the blow lands as the mark fills, and after a crash or a slam its head lies on the floor a
    // moment, the opening to hit back. Its blows are water: a wave swept across, a jet, a whirl, columns bursting up. ----
    sealed partial class WorldView
    {
        static readonly Color TideColor = new Color(0.55f, 0.85f, 0.95f);

        // Which blow follows each of its attacks (by the attack's id, boss_attacks.csv; an attack it does not know by
        // name by its shape).
        static SerpentPose SerpentBlowOf(BossAttack attack) => attack.Id switch
        {
            "tail_sweep" => SerpentPose.Lash,
            "water_jet" => SerpentPose.Spit,
            "bubble_burst" or "bubble_spiral" => SerpentPose.Burst,
            "tidal_trail" => SerpentPose.Surge,
            "whirlpool" or "undertow" => SerpentPose.Whirl,
            "deep_share" => SerpentPose.Crash,
            "tidal_cross" => SerpentPose.Slam,
            "spray_rain" or "tsunami" => SerpentPose.Spout,
            "dive" => SerpentPose.Crash,
            "wave" => SerpentPose.Surge,
            "squeeze" => SerpentPose.Whirl,
            _ => attack.Shape switch
            {
                AttackShape.Cone => SerpentPose.Lash,
                AttackShape.Line => SerpentPose.Spit,
                AttackShape.Burst or AttackShape.Spiral => SerpentPose.Burst,
                AttackShape.Trail => SerpentPose.Surge,
                AttackShape.Ring => SerpentPose.Whirl,
                AttackShape.Cross => SerpentPose.Slam,
                AttackShape.Share => SerpentPose.Crash,
                _ => SerpentPose.Spout,
            },
        };

        // The frame of a blow so many seconds after its first, each frame for its own time; -1 past its end.
        static int SerpentBlowFrame(SerpentPose blow, float seconds)
        {
            for (int f = 0; f < SerpentArt.FramesOf(blow); f++)
            {
                seconds -= SerpentArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        // What its drawing remembers (WorldView.BossMotion.cs): the picture meant last, and the frames drawn between two that
        // do not follow on, each for so long; since when it swims; how far under its place it is drawn, and its phase.
        sealed class SerpentMotion : AfterMotion
        {
            public SerpentLook Look, Left, Next;
            public bool Drawn;
            public float Each, SwamSince = -1, Feet;
            // Where it was drawn last, and when it last truly went somewhere (a body settling on its spot does not).
            public Vector3 At;
            public float WentAt = -1;
            // Whether it was crawling, and the floor it had covered when it set off.
            public bool Crawled;
            public float CrawledFrom;
            // The view it lay in when its head began to turn; since when, and when it last came into another.
            public int Led;
            public float LedAt, PassedAt;
            public int Phase = 1;
        }

        // How long before a blow it has to come up out of the water it swims in, and how long it stays up after.
        const float SerpentRises = 0.24f;
        const int SerpentStaysUp = 6;
        // Going under and coming up again takes this long: with less of it before the next blow it stays up.
        const float SerpentDives = 0.7f, SerpentGoes = 1.2f, SerpentStaysDown = 0.5f;
        const float SerpentBreath = 3.4f, SerpentFlinchEvery = 1.3f, SerpentSlumped = 1.7f;
        // How far it has to go before it counts as crawling.
        const float SerpentSetsOff = 0.12f;

        // What it does where it lies: at rest, stopping, turning, feeling a blow. Each is made to go on from the others.
        static bool SerpentLies(SerpentPose pose) => pose == SerpentPose.Idle || pose == SerpentPose.Halt || pose == SerpentPose.Turn || pose == SerpentPose.Flinch;
        static bool SerpentCrawls(SerpentPose pose) => pose == SerpentPose.Walk || pose == SerpentPose.Start;

        // Whether this picture follows on from the last by itself.
        static bool SerpentFollows(SerpentLook last, SerpentLook now)
        {
            int strike = SerpentArt.StrikeFrame(now.Pose);
            bool blow = strike > 0 && now.Pose != SerpentPose.Enter;
            if (SerpentLies(last.Pose) && (SerpentLies(now.Pose) || now.Pose == SerpentPose.Start)) return true;
            if (SerpentCrawls(last.Pose) && (SerpentCrawls(now.Pose) || now.Pose == SerpentPose.Halt)) return true;
            if (last.Pose == now.Pose)
            {
                if (last.After != now.After) return false;
                if (!blow) return now.Frame >= last.Frame || SerpentArt.WindUpOf(SerpentPose.Lash) != now.Pose && now.Frame == 0 && last.Frame >= SerpentArt.FramesOf(last.Pose) - 2 || now.Pose == SerpentPose.Roar || now.Pose == SerpentPose.Broken;
                return now.Frame >= last.Frame && last.Frame < SerpentArt.FramesOf(now.Pose) || last.Frame >= SerpentArt.FramesOf(now.Pose) && now.Frame >= SerpentArt.FramesOf(now.Pose);
            }
            return blow && now.Frame <= strike && last.Pose == SerpentArt.WindUpOf(now.Pose) && last.Frame >= SerpentArt.FramesOf(last.Pose) - 4;
        }

        // Its pose from what it is doing. A wind-up runs through its telegraph, and the blow's lunge frames fill the
        // moment before it lands; after it, each frame of the blow for its own time, then rest. Between two pictures that do
        // not follow on it is drawn on the way (SerpentArt.Motion.cs), and the blow lands on its own picture all the same.
        void AnimateSerpent(Body body, Vec2 facing, bool dead, bool moving)
        {
            var m = MotionOf<SerpentMotion>(body);
            (m.Feet, m.Phase) = (body.Feet, Mathf.Clamp(body.BossPhase, 1, 3));
            TrackSerpentStrokes();
            _serpentAt = body.Position;
            float now = Time.time, since = now - body.BossSince, lands = 99;
            var feet = new Vec2(body.Position.x, body.Position.y);
            var attack = body.BossAttack;
            var look = new SerpentLook(SerpentPose.Idle, 0);
            bool crawls = Walks(body, m, moving), rests = false;
            if (Time.deltaTime > 0 && (body.Position - m.At).magnitude > SerpentGoes * Time.deltaTime && m.Ran > SerpentSetsOff) m.WentAt = now;
            m.At = body.Position;
            crawls &= now - m.WentAt < WalkGrace;
            // It sets off from where it lay, however far it was shifted before that.
            if (crawls && !m.Crawled) m.CrawledFrom = m.Ran;
            m.Crawled = crawls;
            float crawled = m.Ran - m.CrawledFrom, halted = SinceHalt(m, crawls);
            if (crawls) m.HaltedRan = crawled;
            body.Shape.color = Color.white;
            SerpentLook Through(SerpentPose p, float progress, SerpentPose after = SerpentPose.Idle) =>
                new SerpentLook(p, Mathf.Clamp(Mathf.FloorToInt(progress * SerpentArt.FramesOf(p)), 0, SerpentArt.FramesOf(p) - 1), after);
            if (dead)
            {
                // Its fall is drawn on its own (SerpentFalls), from the picture it was in.
            }
            else if (Entering(body))
            {
                // Under the water of its hall with only ripples showing; woken, it rises out of it.
                bool sleeps = body.BossState == BossState.Dormant;
                int frame = sleeps ? 0 : SerpentArt.EnterFrameAt(since / body.EnterSeconds, body.EntersAgain);
                look = new SerpentLook(SerpentPose.Enter, frame);
                body.EnterFrame = sleeps ? -1 : frame;
            }
            else if (body.BossState == BossState.Roar || body.BossState == BossState.Telegraph && attack != null && attack.Shape == AttackShape.Summon)
            {
                // The frills spread and the head high, then shaking there.
                int rise = Mathf.FloorToInt(since / 0.06f);
                look = new SerpentLook(SerpentPose.Roar, rise < SerpentArt.RoarRise ? rise : SerpentArt.RoarRise + Mathf.FloorToInt(now * 10) % 4);
            }
            // Worn out by its finisher (BossTired), to a side as when it is stunned.
            else if (body.BossState == BossState.Groggy)
            {
                int away = SectorOf(facing);
                if (away >= 1 && away <= 3) facing = new Vec2(away < 3 ? 1 : -1, 0);
                var (tired, at) = BossTired.Serpent(TiredOf(body));
                look = new SerpentLook(tired, at);
            }
            else if (body.BossState == BossState.Stun)
            {
                // Its finisher spent on nobody (UltimateRule): it lies where its head came down, and breathes.
                // Facing away it falls over to a side: from behind, its own coils would hide the head on the floor.
                int away = SectorOf(facing);
                if (away >= 1 && away <= 3) facing = new Vec2(away < 3 ? 1 : -1, 0);
                // At the end of it the chin comes up, then the neck, then the head to where it was.
                float falls = SerpentArt.BrokenFall * SerpentArt.BrokenSeconds;
                float up = GetsUp(body, since, SerpentArt.RiseSeconds, body.BossTook?.Id == "abyss_roar" ? World.RoarBrokenSeconds : body.BossTook?.Id == "tsunami" ? World.TsunamiBrokenSeconds : 0);
                int lies = SerpentArt.BrokenFall + SerpentArt.BrokenBreath;
                look = new SerpentLook(SerpentPose.Broken, up >= 0 ? lies + Mathf.Min(SerpentArt.BrokenRise - 1, Mathf.FloorToInt(up * SerpentArt.BrokenRise))
                    : since < falls ? Mathf.FloorToInt(since / SerpentArt.BrokenSeconds)
                    : SerpentArt.BrokenFall + Mathf.FloorToInt((since - falls) / SerpentSlumped * SerpentArt.BrokenBreath) % SerpentArt.BrokenBreath);
            }
            else if ((body.BossState != BossState.Telegraph || attack?.Shape == AttackShape.Beats) && SerpentStrokePose(ref facing, ref look, ref lands))
            {
                // On the beats of an attack of many blows (WorldView.TideSerpent.cs).
            }
            else if (body.BossState == BossState.Charge)
            {
                // It has no charge of its own; any rush is a surge low along the floor.
                look = new SerpentLook(SerpentPose.Surge, SerpentArt.FramesOf(SerpentPose.Surge) + Mathf.FloorToInt(now * 11) % SerpentArt.HoldFrames);
            }
            else if (crawls && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                // Crawling, by the floor it covers: the head goes out first, then the front of the coil is drawn out ahead
                // and the back of it up after it, over and over.
                look = crawled < SerpentArt.StartTiles ? new SerpentLook(SerpentPose.Start, Mathf.FloorToInt(crawled / SerpentArt.StartTiles * SerpentArt.StartFrames))
                    : new SerpentLook(SerpentPose.Walk, Mathf.FloorToInt(crawled / SerpentArt.Crawl * SerpentArt.FramesOf(SerpentPose.Walk)) % SerpentArt.FramesOf(SerpentPose.Walk));
            }
            else if (body.BossState == BossState.Telegraph && attack != null && attack.Chases)
            {
                // R3, the dive: down into the water, then only its ripples (a V across the floor) run after its target.
                bool deep = UnderTide(feet);
                lands = TelegraphOf(body, attack) - since;
                if (since < MoundDive) look = Through(SerpentPose.Plunge, since / MoundDive, deep ? SerpentPose.Idle : SerpentPose.Enter);
                else if (lands < SerpentRises) look = new SerpentLook(SerpentBlowOf(attack), SerpentArt.StrikeFrame(SerpentBlowOf(attack)) - 1);
                else if (deep) look = Swimming();
                else look = new SerpentLook(SerpentPose.Enter, 0);
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                float warned = TelegraphOf(body, attack), progress = Mathf.Clamp01(since / warned);
                var blow = SerpentBlowOf(attack);
                int strike = SerpentArt.StrikeFrame(blow);
                float swing = strike * SerpentArt.FrameSeconds(blow, 0);
                float wound = 1 - Mathf.Min(0.5f, swing / warned);
                lands = warned - since;
                if (progress < wound) look = Through(SerpentArt.WindUpOf(blow), progress / wound);
                else
                {
                    int f = SerpentBlowFrame(blow, (progress - wound) * warned);
                    look = new SerpentLook(blow, f < 0 ? strike - 1 : Mathf.Min(strike - 1, f));
                }
            }
            else
            {
                rests = true;
                if (body.BossState == BossState.Recover && attack != null && attack.Shape != AttackShape.Summon && attack.Shape != AttackShape.Beats)
                {
                    // From the strike on, each frame for its own time.
                    var blow = SerpentBlowOf(attack);
                    float left = since;
                    for (int k = SerpentArt.StrikeFrame(blow); k < SerpentArt.FramesOf(blow); k++)
                    {
                        left -= SerpentArt.FrameSeconds(blow, k);
                        if (left >= 0) continue;
                        (look, rests) = (new SerpentLook(blow, k), false);
                        break;
                    }
                }
            }

            // Under water it swims with nothing but its fin to be seen, until it comes up to strike.
            int struck = SerpentArt.StrikeFrame(look.Pose);
            bool strikes = struck > 0 && look.Pose != SerpentPose.Enter && look.Frame >= struck && look.Frame < struck + SerpentStaysUp;
            bool swims = m.SwamSince >= 0 ? lands > SerpentRises && (crawls || now - m.SwamSince < SerpentStaysDown) : crawls && lands > SerpentDives;
            // A surge is the swim itself, its head and back above the water.
            if (swims && !dead && look.Pose != SerpentPose.Surge && look.Pose != SerpentPose.Enter && look.Pose != SerpentPose.Roar && look.Pose != SerpentPose.Plunge && !strikes && UnderTide(feet))
                (look, rests) = (Swimming(), false);
            if (look.Pose == SerpentPose.Fin && !_serpentSwims) SerpentFins++;
            _serpentSwims = look.Pose == SerpentPose.Fin;
            if (!_serpentSwims) m.SwamSince = -1;
            SerpentLook Swimming()
            {
                if (m.SwamSince < 0) m.SwamSince = now;
                return new SerpentLook(SerpentPose.Fin, Mathf.FloorToInt((now - m.SwamSince) * 24) % SerpentArt.FramesOf(SerpentPose.Fin));
            }
            float breath = Breathes(m, rests && m.Look.Pose == SerpentPose.Idle, SerpentBreath);
            if (rests) look = new SerpentLook(SerpentPose.Idle, Mathf.FloorToInt(breath * SerpentArt.FramesOf(SerpentPose.Idle)) % SerpentArt.FramesOf(SerpentPose.Idle));

            // Which way: round through the views between, there by the time it strikes.
            int goal = Steady(m, facing);
            bool swings = struck > 0 && look.Pose != SerpentPose.Enter && look.Frame < struck;
            // Spraying its bubbles in a spiral it turns round and round.
            if (attack != null && attack.Shape == AttackShape.Spiral && (look.Pose == SerpentPose.Burst || look.Pose == SerpentPose.Puff) && body.BossState != BossState.Telegraph)
                m.Shown = (goal + Mathf.FloorToInt(now * 12)) % 8;
            else if (strikes && look.Frame <= struck + 1 && m.Look.Frame != look.Frame) m.Shown = goal;
            bool turning = rests && !dead && TurnsHeadFirst(m, goal);
            int sector = TurnTo(m, goal, swings ? 0 : lands > 1 ? 1 : lands);
            if (rests && !dead) look = SerpentLying(m, body, look, turning, sector, halted);

            // The way from the last picture to this one, when it does not follow on; never past the moment it strikes.
            if (!m.Drawn || dead) (m.Drawn, m.Joints) = (true, 0);
            else if (!look.Equals(m.Look) && !SerpentFollows(m.Look, look))
            {
                (m.Left, m.Next, m.JointSince) = (SerpentArt.Kept(m.Look), SerpentArt.Kept(look), now);
                m.Joints = Mathf.Max(0, SerpentArt.JointsBetween(m.Left, m.Next));
                m.Each = Mathf.Min(JointSeconds, lands / (m.Joints + 1));
            }
            if (strikes && look.Frame <= struck + 1) m.Joints = 0;
            bool lunges = !look.Equals(m.Look) && look.Frame == 0 && struck > 0 && look.Pose != SerpentPose.Enter;
            m.Look = look;
            int step = m.Joints == 0 ? 0 : 1 + Mathf.FloorToInt((now - m.JointSince) / m.Each), joints = m.Joints;
            if (step > joints) (step, m.Joints) = (0, 0);

            // The lunge begins: a rush of water.
            if (lunges) Hear(Sound.Water, body.Position, 0.7f);
            var (view, turned) = BossSectors[sector];
            // Drawn the same until the last phase: one set of pictures for the first two.
            int phase = m.Phase >= 3 ? 3 : 1;
            var (from, to) = (m.Left, m.Next);
            string key = step > 0 ? $"serpent/{view}/{to.Pose}<{from}/{to}/{step}of{joints}/{phase}" : $"serpent/{view}/{look}/{phase}";
            int code = JointCode(key) + (turned ? 1 : 0);
            if (code == body.Frame) return;
            body.Frame = code;
            System.Func<PixelImage> draw = step > 0 ? () => SerpentArt.DrawJoint(view, from, to, step, joints, phase) : (System.Func<PixelImage>)(() => SerpentArt.Draw(view, look, phase));
            var pivot = new Vector2(0.5f, SerpentArt.Floor / (float)SerpentArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // The white of it only when it is struck.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + SerpentArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // At rest, and what that gives way to for a moment: the turn to another side, a blow felt, the end of a turn, the end
        // of a crawl.
        static SerpentLook SerpentLying(SerpentMotion m, Body body, SerpentLook rest, bool turning, int sector, float halted)
        {
            float now = Time.time, settled = SinceTurn(m, turning);
            // A blow is felt only while it lies open, and not every one: one on top of it throws the head back again.
            float felt = body.BossState == BossState.Dormant ? 99 : SinceBlow(m, body, SerpentFlinchEvery, SerpentArt.FlinchBack, SerpentArt.FlinchSeconds);
            // Which way round, as its picture is drawn.
            int first = (BossSectors[sector].Left ? -m.Way : m.Way) > 0 ? 0 : SerpentArt.TurnWays;
            if (settled <= 0)
            {
                const int passes = SerpentArt.TurnLeads + SerpentArt.TurnPasses;
                // The head first, before the first view; in each view after it, the foot of the neck coming after.
                if (m.Look.Pose != SerpentPose.Turn || m.Look.Frame % SerpentArt.TurnWays >= passes) (m.Led, m.LedAt, m.PassedAt) = (sector, now, -1);
                else if (sector != m.Led) (m.Led, m.PassedAt) = (sector, now);
                int f = m.PassedAt < 0 ? Mathf.Min(SerpentArt.TurnLeads - 1, Mathf.FloorToInt((now - m.LedAt) / HeadFirst * SerpentArt.TurnLeads))
                    : SerpentArt.TurnLeads + Mathf.Min(SerpentArt.TurnPasses - 1, Mathf.FloorToInt((now - m.PassedAt) / TurnSeconds * SerpentArt.TurnPasses));
                return new SerpentLook(SerpentPose.Turn, first + f);
            }
            if (felt < SerpentArt.FlinchSeconds) return new SerpentLook(SerpentPose.Flinch, SerpentArt.FlinchAt(felt));
            if (settled < SerpentArt.TurnSettles * SerpentArt.SettleSeconds)
                return new SerpentLook(SerpentPose.Turn, first + SerpentArt.TurnLeads + SerpentArt.TurnPasses + Mathf.FloorToInt(settled / SerpentArt.SettleSeconds));
            if (halted < SerpentArt.HaltFrames * SerpentArt.HaltSeconds)
                return new SerpentLook(SerpentPose.Halt, SerpentArt.HaltOf(m.HaltedRan / SerpentArt.Crawl % 1) + Mathf.FloorToInt(halted / SerpentArt.HaltSeconds));
            return rest;
        }

        // How long it lies before it is gone, and how long that takes.
        const float SerpentFallLie = 0.7f, SerpentFallFade = 0.6f;

        // Its end: thrown up with its frills spread, it sways, the head comes down and the coils go after it, loop after loop.
        // Facing away it comes round to a side on its way up, or its own coils would hide the head on the floor.
        partial void SerpentFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<SerpentMotion>(id) ?? new SerpentMotion();
            at.y -= m.Feet;
            int stood = m.Shown < 0 ? 6 : m.Shown;
            var (view, turned) = BossSectors[stood];
            int phase = m.Phase >= 3 ? 3 : 1, last = SerpentArt.FramesOf(SerpentPose.Fall) - 1;
            var (from, to) = (SerpentArt.Kept(m.Joints > 0 ? m.Left : m.Look), new SerpentLook(SerpentPose.Fall, 0));
            int joints = m.Drawn ? Mathf.Max(0, SerpentArt.JointsBetween(from, to)) : 0, shown = int.MinValue;
            var renderer = Renderer(_root.transform, "Fallen serpent", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            HearRoar(SerpentId, at, 0.7f);
            Hear(Sound.Splash, at, 0.8f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            var pivot = new Vector2(0.5f, SerpentArt.Floor / (float)SerpentArt.Height);
            float age = 0;
            fall = new BossFall { Renderer = renderer, Goes = Goes };

            bool Goes()
            {
                // Counted frame by frame: while the last blow stops the picture, so does it.
                age += Mathf.Min(Time.deltaTime, 0.1f);
                float left = age;
                int frame = -joints;
                for (; frame < last; frame++)
                {
                    float lasts = frame < 0 ? JointSeconds : SerpentArt.FallSeconds(frame);
                    if (left < lasts) break;
                    left -= lasts;
                }
                bool still = frame == last;
                if (still && left > SerpentFallLie + SerpentFallFade) return false;
                if (frame != shown)
                {
                    if (stood >= 1 && stood <= 3 && frame > 0)
                    {
                        int by = Mathf.Min(frame / 2, stood == 2 ? 2 : 1);
                        (view, turned) = BossSectors[stood < 3 ? stood - by : stood + by];
                        renderer.flipX = turned;
                    }
                    int step = frame + joints + 1;
                    renderer.sprite = frame < 0
                        ? Sprites.Get($"serpent/{view}/{to.Pose}<{from}/{to}/{step}of{joints}/{phase}", () => SerpentArt.DrawJoint(view, from, to, step, joints, phase), pivot)
                        : Sprites.Get($"serpent/{view}/Fall/{frame}/{phase}", () => SerpentArt.Draw(view, SerpentPose.Fall, frame, phase), pivot);
                    if (shown < SerpentArt.FallHead && frame >= SerpentArt.FallHead)
                    {
                        // Its head on the floor.
                        var way = view == BossView.Front ? Vector3.down : view == BossView.Back ? Vector3.up : turned ? Vector3.left : Vector3.right;
                        Chips(at + way * 1.2f, Vector3.up, FxRamp.Cold, 8, 30, 60);
                        AddFlash(at + way * 0.8f, 1.8f, TideColor, FlashKind.Ring);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
                        Hear(Sound.Thump, at, 1);
                        Hear(Sound.Splash, at, 0.7f);
                    }
                    shown = frame;
                }
                float grey = still ? Mathf.Clamp01(left / 0.7f) : 0, gone = still ? Mathf.Clamp01((left - SerpentFallLie) / SerpentFallFade) : 0;
                renderer.color = new Color(1 - 0.35f * grey, 1 - 0.35f * grey, 1 - 0.35f * grey, 1 - gone);
                return true;
            }
        }

        // While it winds up: water dripping off it and drops flicked up as it coils, mist breathed from its jaws as the
        // throat fills, water drawn round and down into the floor as it winds, spray streaming off it as it rears.
        void SerpentExtras(Body body, EntityView view)
        {
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            var head = feet + new Vector3(0, 2.2f, 0);
            if (view.BossState != BossState.Telegraph || attack == null || attack.Shape == AttackShape.Summon) return;
            // R3, the dive: a V of ripples spreading back from where it swims under (placeholder until its own picture).
            if (attack.Chases)
            {
                if (since < Time.deltaTime * 1.5f) Hear(Sound.Tunnel, feet, 0.7f);
                if (puff && since >= MoundDive) Wake(feet, view.Facing);
                return;
            }
            float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
            switch (SerpentArt.WindUpOf(SerpentBlowOf(attack)))
            {
                case SerpentPose.Coil:
                case SerpentPose.Dive:
                    // Water flicked up off the coils as they tighten.
                    if (puff) Chips(feet + (Vector3)(Random.insideUnitCircle * 1.2f), Vector3.up + ahead * 0.3f, FxRamp.Cold, 1, 12, 40);
                    break;
                case SerpentPose.Draw:
                case SerpentPose.Puff:
                    // Mist breathed out of its jaws as the throat fills.
                    if (puff) Chips(head + ahead * 0.4f, ahead + Vector3.up * 0.3f, FxRamp.Mist, 1, 10, 50);
                    break;
                case SerpentPose.Wind:
                {
                    // Water drawn round it and down; the floor trembling.
                    if (puff)
                    {
                        float a = Time.time * 8;
                        var from = feet + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.5f, 0) * 2f;
                        Chips(from, new Vector3(-Mathf.Sin(a), Mathf.Cos(a) * 0.5f, 0) + (feet - from) * 0.4f, FxRamp.Cold, 1, 16, 20);
                    }
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.05f * progress);
                    break;
                }
                case SerpentPose.Loom:
                case SerpentPose.Rise:
                    // Spray streaming off it as it rears; before the spout the hall begins to shake.
                    if (puff) Chips(head + (Vector3)(Random.insideUnitCircle * 0.6f), Vector3.down + ahead * 0.2f, FxRamp.Cold, 2, 18, 40);
                    if ((attack.Id == "spray_rain" || attack.Id == "tsunami") && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.03f + 0.08f * progress);
                    break;
                case SerpentPose.Flare:
                    // A shimmer over its spread frills.
                    if (puff) Chips(head, Vector3.up, FxRamp.Mist, 1, 8, 120);
                    break;
            }
        }

        // Where one of its blows lands, water of its own over the blow's shape; false for anyone else's.
        bool SerpentLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != "tide_serpent") return false;
            if (BeatOf(hazard) is BossBeat beat) return SerpentBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Cold, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            switch (id)
            {
                case "tail_sweep":
                    // Its body lashed across the wedge: a wave swept over it and a heavy splash.
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false);
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.Wave, at, c);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.06f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
                    Hear(Sound.Splash, at, 1);
                    Hear(Sound.Heavy, at, 0.6f);
                    return true;
                case "water_jet":
                case "tidal_cross":
                    // A jet of water down the line (each arm of the cross its own).
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.Torrent, at, c);
                    if (id == "tidal_cross" && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.18f);
                    Hear(Sound.Splash, at, 0.8f);
                    return true;
                case "whirlpool":
                case "undertow":
                    // The water churning round the band.
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false);
                    c.Inner = hazard.Width * Ppu;
                    AddBossFx(BossFx.Maelstrom, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, id == "whirlpool" ? 0.2f : 0.12f);
                    Hear(Sound.Water, at, 0.9f);
                    return true;
                case "tidal_trail":
                case "spray_rain":
                    // A column of water bursting up out of the floor and raining back.
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false, wave: false);
                    c.Big = id == "spray_rain";
                    AddBossFx(BossFx.Geyser, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, id == "spray_rain" ? 0.22f : 0.12f);
                    Hear(Sound.Splash, at, id == "spray_rain" ? 1 : 0.7f);
                    return true;
                case "deep_share":
                    // Its head crashing down where it is shared (the gold circle burns gold): the floor heaves water up.
                    BlastLanded(hazard, null, sparks: false, chunks: false, light: false);
                    Impact(at, 0.9f);
                    c.Big = true;
                    AddBossFx(BossFx.Geyser, at, c);
                    Hear(Sound.Splash, at, 1);
                    return true;
            }
            // Any other of its blows: the shared landing and what water does over it.
            return false;
        }
    }
}
