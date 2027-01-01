using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The lava titan of the caldera (2026-11-28, Docs/Bosses.md 용암 거인): a giant of black basalt with lava in its
    // seams and a molten heart. Every attack has its own wind-up of the whole body (both fists heaved overhead before the
    // slam, an arm drawn back ablaze before the fire wave, the arms raised in a V with the heart blazing before the
    // meteors, hunched over the swelling heart before the bursts, a fist raised from a crouch before the eruption, a hand
    // swung back low before the lava trail, the arms crossed tight before the heat ring, a foot lifted before the cross,
    // risen white hot before the fire rain), the blow lands as the mark fills, and after the slam, the eruption's punch
    // or the stomp it stays down a moment, the opening to hit back. Its blows are lava and fire: gobbets bursting out of
    // the floor and a pool left glowing, a wall of fire rolled across, the floor splitting with lava spurting up. ----
    sealed partial class WorldView
    {
        static readonly Color LavaColor = new Color(1f, 0.55f, 0.18f);

        // Which blow follows each of its attacks (by the attack's id, boss_attacks.csv; an attack it does not know by
        // name by its shape).
        static LavaTitanPose LavaTitanBlowOf(BossAttack attack) => attack.Id switch
        {
            "slam" => LavaTitanPose.Smash,
            "fire_wave" => LavaTitanPose.Sweep,
            "meteor" => LavaTitanPose.Hurl,
            "magma_ring" or "magma_storm" or "magma_spiral" => LavaTitanPose.Vent,
            "eruption" => LavaTitanPose.Punch,
            "lava_trail" => LavaTitanPose.Gouge,
            "heat_ring" or "aftershock" => LavaTitanPose.Flare,
            "lava_cross" => LavaTitanPose.Stomp,
            "fire_rain" => LavaTitanPose.Blaze,
            _ => attack.Shape switch
            {
                AttackShape.Cone => LavaTitanPose.Sweep,
                AttackShape.Burst or AttackShape.Spiral => LavaTitanPose.Vent,
                AttackShape.Trail or AttackShape.Line => LavaTitanPose.Gouge,
                AttackShape.Ring => LavaTitanPose.Flare,
                AttackShape.Cross => LavaTitanPose.Stomp,
                _ => LavaTitanPose.Smash,
            },
        };

        // The frame of a blow so many seconds after its first, each frame for its own time; -1 past its end.
        static int LavaTitanBlowFrame(LavaTitanPose blow, float seconds)
        {
            for (int f = 0; f < LavaTitanArt.FramesOf(blow); f++)
            {
                seconds -= LavaTitanArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        // What its drawing remembers (WorldView.BossMotion.cs), and more of its own.
        sealed class TitanMotion : BossMotion
        {
            public int Phase = 1;
            // When a blow of its own last landed: it breathes hard for a while after.
            public float StruckAt = -99;
            // How far under its middle it stands: its fall is drawn there too.
            public float Feet;
            // The way it last came round (1 to the picture's right, -1 to its left) and when it was there; the frame of what a
            // blow or its being spent has thrown; whether its brakes have split the floor.
            public int Way = 1, Threw = -1;
            public float TurnedAt = -99;
            public bool Split;
            public Vector3 RanFrom;
        }

        const float TitanPants = 3f, TitanFlinchEvery = 1.7f, TitanBrakes = 0.4f;

        // The frame of a pose it leaves from, and comes to: few of them, so there are not too many pictures to keep.
        static int TitanLeaves(int what, int frame)
        {
            var pose = LavaTitanArt.PoseIn(what);
            return pose switch
            {
                LavaTitanPose.Idle => frame / 6 * 6,
                LavaTitanPose.Walk => frame / 4 * 4,
                LavaTitanPose.Rush => frame / 2 * 2,
                LavaTitanPose.Flinch => 0,
                LavaTitanPose.Turn => frame / 3 * 3,
                LavaTitanPose.Rise => LavaTitanArt.RiseFrames - 1,
                LavaTitanPose.Roar => Mathf.Min(frame, LavaTitanArt.RoarRise),
                LavaTitanPose.Broken => frame < LavaTitanArt.BrokenFall ? frame : LavaTitanArt.BrokenFall,
                _ => TitanWindsUp(pose) ? Mathf.Min(frame, LavaTitanArt.FramesOf(pose) - 2) / 2 * 2 : frame,
            };
        }

        static bool TitanWindsUp(LavaTitanPose pose) => pose == LavaTitanPose.Heave || pose == LavaTitanPose.Wind || pose == LavaTitanPose.Call || pose == LavaTitanPose.Swell || pose == LavaTitanPose.Kneel
            || pose == LavaTitanPose.Stoop || pose == LavaTitanPose.Brace || pose == LavaTitanPose.Lift || pose == LavaTitanPose.Ignite || pose == LavaTitanPose.Crouch;

        // The frame between two of its poses to draw now, or 0. A swing and its entrance are never held up by them.
        static int TitanJoint(TitanMotion m, int what, int frame, bool held)
        {
            var (last, pose) = (LavaTitanArt.PoseIn(Mathf.Max(0, m.Pose)), LavaTitanArt.PoseIn(what));
            if (held) m.Joints = 0;
            bool loops = pose == LavaTitanPose.Idle || pose == LavaTitanPose.Walk || pose == LavaTitanPose.Rush;
            bool runsOn = held || last == pose && (loops || pose == LavaTitanPose.Roar || frame >= m.Frame || TitanWindsUp(pose) && frame >= LavaTitanArt.FramesOf(pose) - 2
                    || pose == LavaTitanPose.Broken && frame >= LavaTitanArt.BrokenFall)
                || pose == LavaTitanPose.Flinch && last == LavaTitanPose.Idle || pose == LavaTitanPose.Idle && (last == LavaTitanPose.Flinch || last == LavaTitanPose.Turn)
                || pose == LavaTitanPose.Turn && last == LavaTitanPose.Turn || pose == LavaTitanPose.Rise && last == LavaTitanPose.Broken
                // Up out of the blow it follows.
                || what >= 32 && (int)last == what >> 5;
            return JointStep(m, what, frame, runsOn, m.Pose < 0 ? 0 : TitanLeaves(m.Pose, m.Frame), loops ? TitanLeaves(what, frame) : frame, LavaTitanArt.JointsBetween);
        }

        // Its pose from what it is doing. A wind-up runs through its telegraph, and the blow's lunge frames fill the
        // moment before it lands; after it, each frame of the blow for its own time, then rest.
        void AnimateLavaTitan(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<TitanMotion>(body);
            (_readsBoss, _readsBossAt) = (body, Time.time);
            TrackTitanStrokes();
            // Its fall is drawn on its own (TitanFalls), from the pose it was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            bool walks = Walks(body, m, moving), beats = attack != null && attack.Shape == AttackShape.Beats;
            int sector = Steady(m, facing);
            int what = (int)LavaTitanPose.Idle, frame = 0;
            void Is(LavaTitanPose now, int at) => (what, frame) = ((int)now, at);
            body.Shape.color = Color.white;
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                // Under the lava of its caldera with only bubbles showing; woken, it heaves itself out.
                Is(LavaTitanPose.Enter, body.BossState == BossState.Dormant ? 0 : LavaTitanArt.EnterFrameAt((Time.time - body.BossSince) / body.EnterSeconds, body.EntersAgain));
                body.EnterFrame = body.BossState == BossState.Dormant ? -1 : frame;
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy)
            {
                var (tired, at) = BossTired.LavaTitan(TiredOf(body));
                Is(tired, at);
            }
            else if (body.BossState == BossState.Roar || body.BossState == BossState.Telegraph && attack != null && attack.Shape == AttackShape.Summon)
            {
                // The arms flung wide and the head back, the flames roaring, then shaking there.
                int rise = Mathf.FloorToInt(since / 0.06f);
                Is(LavaTitanPose.Roar, rise < LavaTitanArt.RoarRise ? rise : LavaTitanArt.RoarRise + Mathf.FloorToInt(Time.time * 10) % 4);
            }
            else if (body.BossState == BossState.Charge)
            {
                // Charging with its shoulders down, from foot to foot.
                Is(LavaTitanPose.Rush, Mathf.FloorToInt(m.Ran / LavaTitanArt.RunTiles * LavaTitanArt.FramesOf(LavaTitanPose.Rush)) % LavaTitanArt.FramesOf(LavaTitanPose.Rush));
            }
            else if (body.BossState == BossState.Stun)
            {
                // Spent: down on its fists, and there it stays till it is over, its back heaving.
                int fell = Mathf.FloorToInt(since / 0.05f);
                Is(LavaTitanPose.Broken, fell < LavaTitanArt.BrokenFall ? fell : LavaTitanArt.BrokenFall + Mathf.FloorToInt((since - LavaTitanArt.BrokenFall * 0.05f) * 6) % (LavaTitanArt.FramesOf(LavaTitanPose.Broken) - LavaTitanArt.BrokenFall));
                // The heart takes again before the rest of it: it is about to be up.
                float up = StaysDown(body, World.StunSeconds) ? -1 : since - (World.StunSeconds - LavaTitanArt.RiseSeconds);
                if (up >= 0) Is(LavaTitanPose.Rise, Mathf.Min(LavaTitanArt.RiseFrames - 1, Mathf.FloorToInt(up / LavaTitanArt.RiseSeconds * LavaTitanArt.RiseFrames)));
            }
            else if (body.BossState == BossState.Recover && attack != null && attack.Shape == AttackShape.Charge && since < TitanBrakes)
            {
                // All that weight stopped with both feet, before anything else it has a mind to.
                Is(LavaTitanPose.Skid, LavaTitanBlowFrame(LavaTitanPose.Skid, since));
            }
            else if ((body.BossState != BossState.Telegraph || beats) && body.BossState != BossState.Dormant && TitanStrokePose(ref sector, ref what, ref frame))
            {
                // Wound up again for every blow of its own (WorldView.LavaTitan.Rocks.cs).
            }
            else if (walks && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                // Lumbering, a stride as long as the floor it covers.
                Is(LavaTitanPose.Walk, Mathf.FloorToInt(m.Ran / LavaTitanArt.StrideTiles * LavaTitanArt.FramesOf(LavaTitanPose.Walk)) % LavaTitanArt.FramesOf(LavaTitanPose.Walk));
            }
            else if (beats)
            {
                // Between its blows it only stands: the one its attack is known by is one of them.
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                if (attack.Shape == AttackShape.Charge) Is(LavaTitanPose.Crouch, LavaTitanArt.WindFrame(LavaTitanPose.Crouch, progress, Time.time));
                else
                {
                    var blow = LavaTitanBlowOf(attack);
                    var windUp = LavaTitanArt.WindUpOf(blow);
                    int strike = LavaTitanArt.StrikeFrame(blow);
                    float swing = strike * LavaTitanArt.FrameSeconds(blow, 0);
                    float wound = 1 - Mathf.Min(0.5f, swing / TelegraphOf(body, attack));
                    if (progress < wound) Is(windUp, LavaTitanArt.WindFrame(windUp, progress / wound, Time.time));
                    else
                    {
                        int f = LavaTitanBlowFrame(blow, (progress - wound) * TelegraphOf(body, attack));
                        Is(blow, f < 0 ? strike - 1 : Mathf.Min(strike - 1, f));
                    }
                }
            }
            else if (body.BossState == BossState.Recover && attack != null && attack.Shape != AttackShape.Summon)
            {
                // From the strike on, each frame for its own time; a charge is braked with both feet, and all of it goes on over them.
                bool ran = attack.Shape == AttackShape.Charge;
                var blow = ran ? LavaTitanPose.Skid : LavaTitanBlowOf(attack);
                float left = since;
                for (int k = ran ? 0 : LavaTitanArt.StrikeFrame(blow); k < LavaTitanArt.FramesOf(blow); k++)
                {
                    left -= LavaTitanArt.FrameSeconds(blow, k);
                    if (left >= 0) continue;
                    Is(blow, k);
                    break;
                }
            }
            var pose = LavaTitanArt.PoseIn(what);

            // Spraying its lava in a spiral it turns round and round.
            if (attack != null && attack.Shape == AttackShape.Spiral && (pose == LavaTitanPose.Vent || pose == LavaTitanPose.Swell) && body.BossState != BossState.Telegraph)
                sector = (sector + Mathf.FloorToInt(Time.time * 12)) % 8;

            int strikes = pose == LavaTitanPose.Enter ? -1 : LavaTitanArt.StrikeFrame(pose);
            bool blows = strikes > 0, struck = blows && frame >= strikes;
            if (struck && (m.Pose != what || m.Frame < strikes)) m.StruckAt = Time.time;
            // In the swing it comes round as fast as the fist does, and by the strike it faces where that lands.
            if (dead) sector = Mathf.Max(0, m.Shown);
            else if (pose == LavaTitanPose.Enter || struck && m.Pose == what && m.Frame < strikes) m.Shown = sector;
            else sector = TurnTo(m, sector, blows || pose == LavaTitanPose.Rush ? 0 : 1);

            if (pose == LavaTitanPose.Idle && !dead)
            {
                if (m.TurningSince >= 0 || Time.time < m.TurnsOn)
                {
                    // Turning on the spot: the head there first, its feet going round under it, two frames to a view.
                    bool on = m.Pose == (int)LavaTitanPose.Turn && m.Frame % LavaTitanArt.TurnWay < LavaTitanArt.TurnSteps;
                    if (m.TurningSince >= 0)
                    {
                        int by = ViewsBetween(m.Shown, m.Meant < 0 ? m.Shown : m.Meant);
                        if (by != 0) m.Way = (Mathf.Cos((m.Shown + (by > 0 ? 1 : -1)) * Mathf.PI / 4) - Mathf.Cos(m.Shown * Mathf.PI / 4) >= 0) != BossSectors[sector].Item2 ? 1 : -1;
                    }
                    pose = LavaTitanPose.Turn;
                    int round = on ? m.Frame % LavaTitanArt.TurnWay : 0;
                    if (on && Time.time - m.JointSince >= TurnSeconds / 2) round = (round + 1) % LavaTitanArt.TurnSteps;
                    frame = round + (m.Way > 0 ? 0 : LavaTitanArt.TurnWay);
                    m.TurnedAt = Time.time;
                    if (frame != m.Frame || !on) m.JointSince = Time.time;
                    m.Joints = 0;
                }
                else if (m.Pose == (int)LavaTitanPose.Turn && Time.time - m.TurnedAt < 0.05f * (LavaTitanArt.TurnWay - LavaTitanArt.TurnSteps))
                {
                    // There: the outer foot set down again, the far fist the last to stop.
                    (pose, frame) = (LavaTitanPose.Turn, LavaTitanArt.TurnSteps + Mathf.FloorToInt((Time.time - m.TurnedAt) / 0.05f) + (m.Way > 0 ? 0 : LavaTitanArt.TurnWay));
                    m.Joints = 0;
                }
                else
                {
                    // Its breath, the longest of them all; shorter after a blow.
                    bool rests = m.Pose == (int)LavaTitanPose.Idle || m.Pose == (int)LavaTitanPose.Flinch;
                    frame = Mathf.FloorToInt(Breathes(m, rests, Time.time - m.StruckAt < TitanPants ? 2.7f : 4.8f) * LavaTitanArt.FramesOf(pose)) % LavaTitanArt.FramesOf(pose);
                    // A blow felt while it stands open, not at every one of them.
                    int felt = body.BossState == BossState.Dormant ? LavaTitanArt.FlinchFrames : Mathf.FloorToInt(SinceFlinch(m, body, TitanFlinchEvery) / 0.055f);
                    if (felt < LavaTitanArt.FlinchFrames)
                    {
                        (pose, frame) = (LavaTitanPose.Flinch, felt);
                        // Grey stone off it where it was struck, on the way down when the white is gone.
                        if (m.Pose != (int)LavaTitanPose.Flinch) TitanStoned(body, 7);
                    }
                }
                what = (int)pose;
            }

            var (view, turned) = BossSectors[sector];
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            m.Phase = phase;
            m.Feet = body.Feet;
            int last = m.Pose;
            int step = dead ? 0 : TitanJoint(m, what, frame, blows && !struck || pose == LavaTitanPose.Enter);
            var (from, fromFrame, to, toFrame, joints) = (m.From, m.FromFrame, m.To, m.ToFrame, m.Joints);
            string key = step > 0 ? $"titan/{view}/J/{from}/{fromFrame}/{to}/{toFrame}/{step}of{joints}/{phase}" : null;
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0) : 900000 + (((what * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            // The lunge begins: a heavy swing.
            if (blows && !struck && last != what) HearSwing(body, 0.9f);
            // A foot coming down; its feet shuffling round on the spot are quiet.
            if (pose == LavaTitanPose.Walk && walks && LavaTitanArt.StepsDown(frame) && body.KnightStep != frame) TitanTreads(body, facing, frame < LavaTitanArt.FramesOf(LavaTitanPose.Walk) / 2);
            body.KnightStep = pose == LavaTitanPose.Walk ? frame : -1;
            body.Frame = code;
            key ??= $"titan/{view}/{what}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => step > 0 ? LavaTitanArt.DrawJoint(view, from, fromFrame, to, toFrame, step, joints, phase) : LavaTitanArt.Draw(view, what, frame, phase);
            var pivot = new Vector2(0.5f, LavaTitanArt.Floor / (float)LavaTitanArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Its white copy only when a blow or its own heat lights it up: it has many frames, and a phone keeps them all.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + LavaTitanArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // ---- Its fall (Docs/BossMotion.md): the fire flares up in it at the last blow, it staggers a step, comes down on its
        // knees and then its fists, burns up once more, and goes out from the hands inward: a hill of black rock. ----

        const float TitanFallLie = 1.3f, TitanFallFade = 1.0f;

        partial void TitanFalls(int id, Vector3 at, ref BossFall fall)
        {
            var m = MotionLeft<TitanMotion>(id) ?? new TitanMotion();
            at.y -= m.Feet;
            // On the way to another pose when it came (a blow called off): from the one it was leaving.
            var (last, held) = m.Pose < 0 ? (0, 0) : m.Joints > 0 ? (m.From, m.FromFrame) : (m.Pose, m.Frame);
            held = TitanLeaves(last, held);
            var (view, turned) = BossSectors[m.Shown < 0 ? 6 : m.Shown];
            int phase = m.Phase;
            const int Fall = (int)LavaTitanPose.Fall;
            var renderer = Renderer(_root.transform, "Fallen titan", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            HearRoar(TitanId, at, 0.7f);
            Hear(Sound.Break, at, 0.7f);
            Chips(at + new Vector3(0, 1.4f, 0), Vector3.up, FxRamp.Fire, 10, 40, 80);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
            ScreenFlash(new Color(1, 0.95f, 0.9f, 0.22f), 0.12f);
            HoldLoot(at, LavaTitanArt.FallsFor() + 0.18f + 0.1f, 1.5f, TitanFallLie + TitanFallFade * 0.7f);

            void Down(float wide, float shake, int bits)
            {
                Bits(at + new Vector3(wide, 0, 0), new Vector3(1, 0.2f, 0), DustColor, bits);
                Bits(at + new Vector3(-wide, 0, 0), new Vector3(-1, 0.2f, 0), DustColor, bits);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
                AddFlash(at, 1.6f + wide, DustColor, FlashKind.Ring);
                Hear(Sound.Thump, at, 1);
            }

            // From whatever it was doing into it.
            int joints = LavaTitanArt.JointsBetween(last, held, Fall, 2), shown = int.MinValue;
            float age = 0;
            var pivot = new Vector2(0.5f, LavaTitanArt.Floor / (float)LavaTitanArt.Height);
            fall = new BossFall { Renderer = renderer, Goes = Goes };

            bool Goes()
            {
                // Counted frame by frame: while the last blow stops the picture, so does it.
                age += Mathf.Min(Time.deltaTime, 0.1f);
                float left = age;
                int frame = -joints;
                for (; frame < LavaTitanArt.FallFrames - 1; frame++)
                {
                    float lasts = frame < 0 ? JointSeconds : LavaTitanArt.FallSeconds(frame);
                    if (left < lasts) break;
                    left -= lasts;
                    if (frame == -1) frame = 1;
                }
                bool still = frame == LavaTitanArt.FallFrames - 1;
                if (still && left > TitanFallLie + TitanFallFade) return false;
                if (frame != shown)
                {
                    bool Reached(int f) => shown < f && frame >= f;
                    int step = frame + joints + 1;
                    renderer.sprite = frame < 0
                        ? Sprites.Get($"titan/{view}/J/{last}/{held}/{Fall}/2/{step}of{joints}/{phase}", () => LavaTitanArt.DrawJoint(view, last, held, Fall, 2, step, joints, phase), pivot)
                        : Sprites.Get($"titan/{view}/{Fall}/{frame}/{phase}", () => LavaTitanArt.Draw(view, Fall, frame, phase), pivot);
                    if (Reached(LavaTitanArt.FallKnees)) Down(0.7f, 0.18f, 3);
                    if (Reached(LavaTitanArt.FallFists)) Down(1.0f, 0.25f, 4);
                    // All of it at once: by far the heaviest.
                    if (Reached(LavaTitanArt.FallRibs))
                    {
                        Down(1.7f, 0.5f, 12);
                        Chips(at + new Vector3(0, 0.5f, 0), Vector3.up, FxRamp.Dust, 12, 40, 150);
                        AddBossFx(BossFx.Slam, at + new Vector3(0.3f, 0.1f, 0), new BossContext { Ramp = FxRamp.Dust, Size = 2.1f * Ppu, Count = 7, Big = true, Plain = true, Seed = 37 });
                        Hear(Sound.Boom, at, 0.6f);
                    }
                    // The heart burns up once more, and that is the last of its fire.
                    if (Reached(LavaTitanArt.FallLast)) Chips(at + new Vector3(0, 0.9f, 0), Vector3.up, FxRamp.Fire, 8, 24, 60);
                    shown = frame;
                }
                float grey = still ? Mathf.Clamp01(left / 0.9f) : 0, gone = still ? Mathf.Clamp01((left - TitanFallLie) / TitanFallFade) : 0;
                renderer.color = new Color(1 - 0.35f * grey, 1 - 0.35f * grey, 1 - 0.35f * grey, 1 - gone);
                return true;
            }
        }

        // Stone broken off it, small and grey, thrown away from whoever struck it.
        void TitanStoned(Body body, int count)
        {
            var away = body.Knock.sqrMagnitude > 1e-4f ? (Vector3)body.Knock : Vector3.up;
            Chips(body.Position + new Vector3(0, 1.1f, 0) - 0.55f * away, new Vector3(-0.6f * away.x, 1, 0), FxRamp.Dust, count, 20, 90);
        }

        // Gravel and embers streaming back off its heels as it runs; the floor split back along its way when it brakes; small
        // stones off it as it goes down spent, and stars over its head till it is about to be up.
        void TitanRunsOn(Body body, EntityView view, float since, bool puff, Vector3 feet, Vector3 ahead)
        {
            var m = MotionOf<TitanMotion>(body);
            bool runs = view.BossState == BossState.Charge;
            if (runs)
            {
                if (!m.Split) (m.Split, m.RanFrom) = (true, feet);
                if (puff)
                {
                    Chips(feet - 0.5f * ahead, new Vector3(-ahead.x, -ahead.y + 0.35f, 0), FxRamp.Dust, 3, 26, 40);
                    Chips(feet - 0.7f * ahead + new Vector3(0, 0.3f, 0), new Vector3(-ahead.x, -ahead.y + 0.5f, 0), FxRamp.Fire, 2, 22, 50);
                }
            }
            else if (m.Split)
            {
                m.Split = false;
                var way = m.RanFrom - feet;
                if (view.BossState == BossState.Recover && way.magnitude > 2)
                    AddBossFx(BossFx.TitanSplit, feet, new BossContext { Ramp = FxRamp.Fire, Size = Mathf.Min(9, way.magnitude) * Ppu, Width = 1.4f * Ppu, Dir = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Seed = body.EntityId & 0xFF });
            }
            if (view.BossState != BossState.Stun)
            {
                m.Threw = -1;
                return;
            }
            int fell = Mathf.FloorToInt(since / 0.05f);
            foreach (int at in new[] { LavaTitanArt.BrokenLands, LavaTitanArt.BrokenSags })
                if (m.Threw < at && fell >= at && fell < at + 4) Chips(feet + new Vector3(0, 1.3f, 0), Vector3.up, FxRamp.Dust, at == LavaTitanArt.BrokenLands ? 6 : 4, 20, 150);
            m.Threw = Mathf.Max(m.Threw, fell);
            if (since > LavaTitanArt.BrokenLands * 0.05f && since < World.StunSeconds - LavaTitanArt.RiseSeconds) QueueMob(MobFx.Stars, feet + ahead * 0.5f + new Vector3(0, 1.75f, 0), new MobContext(), Time.time);
        }

        // While it winds up: embers shaken off its raised fists, sparks streaming up off it as its heart swells, heat
        // gathering under the stooped hand, cinders drifting down off the raised foot; before the fire rain the hall
        // begins to shake.
        void LavaTitanExtras(Body body, EntityView view)
        {
            TitanWhitens(body);
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            var chest = feet + new Vector3(0, 1.3f, 0);
            // Always a few embers rising off its shoulders, more in its last phase.
            if (puff && Random.value < (view.Phase >= 3 ? 0.6f : 0.25f))
                Chips(feet + new Vector3(Random.Range(-0.7f, 0.7f), 1.9f, 0), Vector3.up, FxRamp.Fire, 1, 10, 30);
            TitanRunsOn(body, view, since, puff, feet, ahead);
            if (view.BossState != BossState.Telegraph || attack == null || attack.Shape == AttackShape.Summon) return;
            float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
            switch (LavaTitanArt.WindUpOf(LavaTitanBlowOf(attack)))
            {
                case LavaTitanPose.Heave:
                case LavaTitanPose.Kneel:
                    // Embers shaken off the fists raised over its head.
                    if (puff) Chips(feet + new Vector3(Random.Range(-0.8f, 0.8f), 3.2f, 0), Vector3.down, FxRamp.Fire, 1, 14, 60);
                    break;
                case LavaTitanPose.Wind:
                case LavaTitanPose.Stoop:
                    // The drawn-back hand burning, sparks off it.
                    if (puff) Chips(feet - ahead * 0.9f + new Vector3(0, 0.8f, 0), Vector3.up - ahead * 0.3f, FxRamp.Fire, 1, 12, 50);
                    break;
                case LavaTitanPose.Call:
                case LavaTitanPose.Ignite:
                {
                    // Sparks streaming up off it to the roof; before the fire rain the hall shakes harder and harder.
                    if (puff) Chips(chest + (Vector3)(Random.insideUnitCircle * 0.6f), Vector3.up, FxRamp.Fire, 2, 24, 30);
                    if (attack.Id == "fire_rain" && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.03f + 0.09f * progress);
                    break;
                }
                case LavaTitanPose.Swell:
                case LavaTitanPose.Brace:
                    // Heat pouring off the swelling heart.
                    if (puff) Chips(chest + ahead * 0.3f, Vector3.up + (Vector3)(Random.insideUnitCircle * 0.5f), FxRamp.Fire, 1, 12, 120);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.01f + 0.03f * progress);
                    break;
                case LavaTitanPose.Lift:
                    // Cinders falling off the raised foot.
                    if (puff) Chips(feet + ahead * 0.3f + new Vector3(0, 0.5f, 0), Vector3.down, FxRamp.Fire, 1, 8, 40);
                    break;
            }
        }

        // Where a line of its charge runs into rock, the rock bursts: cracks along its foot and stones thrown back.
        void RockGives(HazardState hazard)
        {
            if (hazard.Shape != HazardShape.Line) return;
            for (float far = 1; far <= hazard.Size; far += 0.25f)
            {
                var spot = hazard.Position + hazard.Direction * far;
                if (!InRock(spot.X, spot.Y)) continue;
                var at = At3(hazard.Position + hazard.Direction * (far - 0.2f));
                AddBossFx(BossFx.Slam, at, new BossContext { Ramp = FxRamp.Dust, Size = Mathf.Max(1.2f, hazard.Width * 0.7f) * Ppu, Plain = true });
                Cracks(at, 1.6f, 4);
                Chips(at, -At3(hazard.Direction), FxRamp.Dust, 9, 70, 90);
                Chips(at, Vector3.up - At3(hazard.Direction) * 0.4f, FxRamp.Fire, 3, 40, 50);
                Hear(Sound.Break, at, 0.6f);
                return;
            }
        }

        bool InRock(float x, float y)
        {
            int tx = Mathf.FloorToInt(x), ty = Mathf.FloorToInt(y);
            return !_client.Map.InBounds(tx, ty) || _client.Map.IsSolid(tx, ty);
        }

        // Where one of its blows lands, lava and fire of its own over the blow's shape; false for anyone else's.
        bool LavaTitanLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != "lava_titan") return false;
            if (BeatOf(hazard) is BossBeat beat) return TitanBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Fire, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            if (id == "charge") RockGives(hazard);
            switch (id)
            {
                case "slam":
                case "eruption":
                case "meteor":
                case "fire_rain":
                {
                    // Lava bursting out of the floor where its fists, a falling rock or its fire came down; the eruption
                    // throws a column of it up first.
                    bool heavy = id == "slam" || id == "fire_rain";
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, light: false, wave: id == "slam");
                    c.Big = heavy;
                    c.Count = id == "eruption" ? 2 : 0;
                    AddBossFx(BossFx.Magma, at, c);
                    if (id == "slam")
                    {
                        Cracks(at, hazard.Size * 1.1f, 5);
                        if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.07f);
                    }
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, heavy ? 0.24f : 0.16f);
                    Hear(Sound.Boom, at, heavy ? 1 : 0.75f);
                    if (id == "slam") Hear(Sound.Heavy, at, 0.9f);
                    return true;
                }
                case "lava_trail":
                    // Lava bursting up after its flung hand, one circle after another.
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.Magma, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.1f);
                    Hear(Sound.Boom, at, 0.55f);
                    return true;
                case "fire_wave":
                    // A wall of fire rolled out across the wedge.
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false);
                    c.Width = hazard.Width;
                    AddBossFx(BossFx.FlameWave, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.16f);
                    HearNova(at, 0.8f, SpellElement.Fire);
                    return true;
                case "lava_cross":
                    // The floor split along the arm, lava spurting out of it.
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.Fissure, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.18f);
                    Hear(Sound.Break, at, 0.7f);
                    return true;
                case "rift":
                {
                    // One rupture under it, and from that the cracks burn out to their ends; past the pillar the hall only
                    // glows along its rim.
                    bool once = KyleOnce(_titanStruck, hazard.Cause * 256 + 255, 0.2f);
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false, strength: 0.6f);
                    if (hazard.Shape == HazardShape.Line) AddBossFx(BossFx.TitanSplit, at, c);
                    else if (hazard.Shape == HazardShape.Ring)
                    {
                        c.Size = (hazard.Width + 2.4f) * Ppu;
                        c.Inner = hazard.Width * Ppu;
                        c.Dir = 90;
                        AddBossFx(BossFx.TitanRing, at, c);
                    }
                    if (once)
                    {
                        AddBossFx(BossFx.Magma, at, new BossContext { Ramp = FxRamp.Fire, Size = 2.6f * Ppu, Big = true, Behind = true });
                        Cracks(at, 3.4f, 5);
                        Hear(Sound.Boom, at);
                    }
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.24f);
                    return true;
                }
                case "heat_ring":
                case "aftershock":
                    // Fire running round the band.
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false);
                    c.Inner = hazard.Width * Ppu;
                    c.Dir = 90;
                    AddBossFx(BossFx.FireBand, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, id == "heat_ring" ? 0.16f : 0.1f);
                    HearNova(at, id == "heat_ring" ? 0.8f : 0.5f, SpellElement.Fire);
                    return true;
            }
            // Any other of its blows: the shared landing and what fire does over it.
            return false;
        }

        // Its entrance (BossEntrance.Erupt, LavaTitanArt.Enter): the lava of the caldera bubbling and heaving; a fist
        // breaking the surface with a hiss; the floor shaking as it climbs; it bursts up out of the pool in a spray of
        // lava; its seams light from the heart outward with a roar of flame; the roar.
        void LavaTitanEntrance(Body body, int frame, System.Func<int, bool> reached, bool puff)
        {
            var feet = body.Position;
            if (frame < LavaTitanArt.EnterBurst && puff)
            {
                body.DustAt = Time.time + 0.12f;
                Chips(feet + (Vector3)(Random.insideUnitCircle * 1.1f), Vector3.up, FxRamp.Fire, 1, 10, 40);
            }
            if (frame < LavaTitanArt.EnterBurst && frame > LavaTitanArt.EnterHand && Settings.ScreenShake)
                _shake = Mathf.Max(_shake, 0.03f + 0.06f * (frame - LavaTitanArt.EnterHand) / Mathf.Max(1, LavaTitanArt.EnterBurst - LavaTitanArt.EnterHand));
            // The whole pool heaves once, right over it.
            if (!body.EntersAgain && reached(4)) Shockwave(feet, 1.8f, new Color(1, 0.62f, 0.2f, 0.7f));
            if (reached(LavaTitanArt.EnterHand))
            {
                AddBossFx(BossFx.Magma, feet + new Vector3(-0.4f, 0.2f, 0), new BossContext { Ramp = FxRamp.Fire, Size = 0.6f * Ppu, Seed = 23 });
                Hear(Sound.Hiss, feet, 0.8f);
            }
            if (reached(LavaTitanArt.EnterBurst))
            {
                // To both sides of it and low: what comes up out of the middle is the titan.
                AddFlash(feet, 2.4f, LavaColor, FlashKind.Ring);
                for (int side = -1; side <= 1; side += 2) AddBossFx(BossFx.Magma, feet + new Vector3(1.15f * side, -0.1f, 0), new BossContext { Ramp = FxRamp.Fire, Size = 0.95f * Ppu, Seed = 29 + side });
                Thud(body, 0.12f, 0.8f);
                Hear(Sound.Boom, feet, 1);
                Hear(Sound.Splash, feet, 0.6f);
            }
            if (reached(LavaTitanArt.EnterKindle))
            {
                AddFlash(feet + new Vector3(0, 1.3f, 0), 1.4f, LavaColor, FlashKind.Ring);
                HearNova(feet, 0.6f, SpellElement.Fire);
            }
            if (!body.EntersAgain && reached(LavaTitanArt.EnterRoar))
            {
                // Round its feet and no higher than its knees.
                AddBossFx(BossFx.TitanRing, feet + new Vector3(0, -0.35f, 0), new BossContext { Ramp = FxRamp.Fire, Size = 2.4f * Ppu, Inner = 1.7f * Ppu, Dir = 90, Seed = 31, Plain = true });
                HearRoar(body.Id, feet, 1);
            }
        }
    }
}
