using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The black knight of the hero's hut (2026-11-12, Docs/Bosses.md 흑철 기사 발두인): the samurai's opposite.
    // Every blow is slow to come and plain to read, the great hammer hauled up or drawn back through a long wind-up
    // with the whole body turning into it; and when it lands it lands like a falling wall: the picture stops, the
    // screen jolts, the floor cracks and throws up stone and a ring of dust, and the hammer stays in the floor a moment
    // before it is hauled out. It walks heavily, each step a thud, the hammer's head dragging behind it. ----
    sealed partial class WorldView
    {
        // The black knight's own: iron grey, no sand in it.
        static readonly Color IronDust = new Color(0.56f, 0.53f, 0.59f);
        static readonly Color DustColor = new Color(0.62f, 0.56f, 0.5f);
        static readonly Color CrackColor = new Color(0.06f, 0.04f, 0.04f, 0.9f);
        static readonly Color SparkColor = new Color(1f, 0.82f, 0.5f);

        // How far through a leap's telegraph it springs up and away.
        const float KnightSpring = 0.55f;

        // A sweep is a wide cone; a narrower one is brought down from overhead.
        static bool Sweeps(BossAttack attack) => attack.Shape == AttackShape.Cone && attack.Angle >= 120;

        // The blow that follows a wind-up: a sweep, a smash ahead (and the shockwave, which starts from one), or the hammer
        // pounded at its feet (everything else).
        static KnightPose BlowOf(BossAttack attack) => attack.Shape switch
        {
            AttackShape.Cone when Sweeps(attack) => KnightPose.Sweep,
            AttackShape.Cone or AttackShape.Trail => KnightPose.Smash,
            _ => KnightPose.Pound,
        };

        // Its pose from what it is doing (2026-11-13, more frames: KnightArt.FramesOf). A wind-up runs through its
        // telegraph, and the blow's swing frames fill the telegraph's last moment so the hammer meets the floor as the
        // mark lands; after it, each frame of the blow for its own time (KnightArt.FrameSeconds), then rest.
        void AnimateKnight(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            int sector = SectorOf(facing);
            var pose = KnightPose.Idle;
            int frame = Mathf.FloorToInt(Time.time * 2.4f) % KnightArt.FramesOf(KnightPose.Idle);
            body.Shape.color = Color.white;
            TrackKnightStrokes();
            int Through(KnightPose p, float progress) => Mathf.Clamp(Mathf.FloorToInt(progress * KnightArt.FramesOf(p)), 0, KnightArt.FramesOf(p) - 1);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                // Down on one knee behind its hammer; woken, it gets up, strides out and brings the hammer down
                // (KnightPose.Enter, each frame for its own time).
                pose = KnightPose.Enter;
                frame = body.BossState == BossState.Dormant ? 0 : KnightArt.EnterFrameAt((Time.time - body.BossSince) / body.EnterSeconds, body.EntersAgain);
                body.EnterFrame = body.BossState == BossState.Dormant ? -1 : frame;
            }
            else if (body.BossState == BossState.Roar)
            {
                // The hammer lifted overhead, then shaking there.
                pose = KnightPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.08f);
                frame = rise < KnightArt.RoarRise ? rise : KnightArt.RoarRise + Mathf.FloorToInt(Time.time * 10) % 4;
            }
            else if (body.BossState == BossState.Stun)
            {
                // Down over the hammer stuck in the floor, and breathing there until he has it out.
                pose = KnightPose.Broken;
                float down = KnightArt.BrokenFall * KnightArt.FrameSeconds(pose, 0);
                frame = since < down ? Mathf.FloorToInt(since / KnightArt.FrameSeconds(pose, 0))
                    : KnightArt.BrokenFall + Mathf.FloorToInt((since - down) / KnightArt.FrameSeconds(pose, KnightArt.BrokenFall)) % (KnightArt.FramesOf(pose) - KnightArt.BrokenFall);
            }
            else if (KnightTakesPlace(body, since, ref pose, ref frame))
            {
                // Over to the middle of the hall for his judgement (WorldView.BlackKnight.Ultimates.cs).
            }
            else if (body.BossState == BossState.Charge)
            {
                pose = KnightPose.Charge;
                frame = Mathf.FloorToInt(Time.time * 20) % KnightArt.FramesOf(pose);
            }
            else if ((body.BossState != BossState.Telegraph || attack?.Shape == AttackShape.Beats) && body.BossState != BossState.Dormant && KnightStrokePose(ref sector, ref pose, ref frame))
            {
                // The hammer up and down again for every beat (WorldView.BlackKnight.cs).
            }
            else if (moving && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                // A stride each way about every tile: slow, heavy.
                pose = KnightPose.Walk;
                frame = Mathf.FloorToInt(body.Walked * 9) % KnightArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                // A late blow (boost hold) holds its wind-up until the host's cue (WorldView.Cues.cs).
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / TelegraphOf(body, attack));
                switch (attack.Shape)
                {
                    case AttackShape.Charge:
                        (pose, frame) = (KnightPose.Brace, Through(KnightPose.Brace, progress));
                        break;
                    case AttackShape.Leap:
                        // A deep crouch, then up and out of sight; it lands where the mark is.
                        if (progress < KnightSpring) (pose, frame) = (KnightPose.Crouch, Through(KnightPose.Crouch, progress / KnightSpring));
                        else
                        {
                            pose = KnightPose.Leap;
                            frame = Through(KnightPose.Leap, (progress - KnightSpring) / 0.3f);
                            body.Shape.color = new Color(1, 1, 1, Mathf.Clamp01(1 - (progress - KnightSpring - 0.3f) * 6));
                        }
                        break;
                    default:
                    {
                        // Hauled up overhead (or drawn back for a sweep), slowly; then the swing in its last moment.
                        var blow = BlowOf(attack);
                        var windUp = blow == KnightPose.Sweep ? KnightPose.Wind : KnightPose.Raise;
                        int strike = KnightArt.StrikeFrame(blow);
                        float swing = strike * KnightArt.FrameSeconds(blow, 0);
                        float wound = 1 - Mathf.Min(0.5f, swing / TelegraphOf(body, attack));
                        if (progress < wound) (pose, frame) = (windUp, Through(windUp, progress / wound));
                        else (pose, frame) = (blow, Mathf.Min(strike - 1, Mathf.FloorToInt((progress - wound) * TelegraphOf(body, attack) / KnightArt.FrameSeconds(blow, 0))));
                        break;
                    }
                }
            }
            else if (body.BossState == BossState.Recover && attack != null)
            {
                if (attack.Shape == AttackShape.Charge)
                {
                    // Out of the run: straightening up again.
                    int back = KnightArt.FramesOf(KnightPose.Brace) - 1 - Mathf.FloorToInt(since / 0.07f);
                    if (back >= 0) (pose, frame) = (KnightPose.Brace, back);
                }
                else
                {
                    // From the strike on, each frame for its own time; a leap lands straight into the strike.
                    var blow = attack.Shape == AttackShape.Leap ? KnightPose.Pound : BlowOf(attack);
                    float left = since;
                    for (int f = KnightArt.StrikeFrame(blow); f < KnightArt.FramesOf(blow); f++)
                    {
                        left -= KnightArt.FrameSeconds(blow, f);
                        if (left >= 0) continue;
                        (pose, frame) = (blow, f);
                        break;
                    }
                }
            }

            // The body turns with the motion: away from the viewer as the hammer goes back, round toward the viewer as a
            // sweep comes across (KnightArt.TwistOf).
            sector = Twist(sector, KnightArt.TwistOf(pose, frame));

            var (view, turned) = BossSectors[sector];
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            int code = 500000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            // A foot coming down on a heavy step (frames 2 and 6 of the stride).
            if (pose == KnightPose.Walk && (frame == 2 || frame == 6) && body.KnightStep != frame) Thud(body, 0.07f, 0.5f);
            body.KnightStep = pose == KnightPose.Walk ? frame : -1;
            // The swing begins: a heavy whoosh.
            if ((pose == KnightPose.Smash || pose == KnightPose.Sweep || pose == KnightPose.Pound) && frame == 0) Hear(Sound.Heavy, body.Position, 1);
            body.Frame = code;
            string key = $"knight/{view}/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => KnightArt.Draw(view, pose, frame, phase);
            // Stood on the row of its feet, above the room left under them for the hammer's head.
            var pivot = new Vector2(0.5f, KnightArt.Floor / (float)KnightArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            body.Glow.sprite = Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + KnightArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // A heavy foot, or the knight landing: dust out from under it and the ground shaking a little.
        void Thud(Body body, float shake, float volume)
        {
            var feet = body.Position;
            Bits(feet + new Vector3(0.5f, 0, 0), new Vector3(1, 0.2f, 0), DustColor, 2);
            Bits(feet + new Vector3(-0.5f, 0, 0), new Vector3(-1, 0.2f, 0), DustColor, 2);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            Hear(Sound.Thump, feet, volume);
        }

        // While it winds up the ground trembles under it more and more, and for the strongest blows grit falls from the
        // roof; charging, it tears up the floor behind it.
        void KnightExtras(Body body, EntityView view)
        {
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            if (view.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / TelegraphOf(body, attack));
                if (puff && progress > 0.5f)
                {
                    // Pebbles skipping on the floor round its feet.
                    Kick(feet + (Vector3)(Random.insideUnitCircle * 1.6f), Vector3.up * 0.4f, RockColor, 1);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.05f * progress * (attack.Warning == AttackWarning.Strong ? 2 : 1));
                }
                if (puff && attack.Warning == AttackWarning.Strong && Random.value < progress)
                    Kick(feet + new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 5f), 0), Vector3.down, DustColor, 1);
            }
            if (puff && (view.BossState == BossState.Approach || view.BossState == BossState.Recover) && (body.Position - body.LastPosition).sqrMagnitude > 1e-6f)
            {
                // He never carries it: the head drags behind him, a furrow in the floor and a spark off a joint now and then.
                var walked = (body.Position - body.LastPosition).normalized;
                var head = feet - walked * 1.5f;
                float px = 1f / Sprites.PixelsPerUnit;
                var furrow = Renderer(_root.transform, "Furrow", Shapes.Square, CrackColor);
                furrow.transform.localPosition = head;
                furrow.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(walked.y, walked.x) * Mathf.Rad2Deg);
                furrow.transform.localScale = new Vector3(6 * px, 3 * px, 1);
                furrow.sortingOrder = 32;
                _bits.Add(new Bit { Renderer = furrow, Velocity = Vector3.zero, Color = CrackColor, Life = 2.4f, Drag = 0, LateFade = true });
                if (Random.value < 0.35f) Chips(head, -walked, FxRamp.Gold, 2, 12, 60);
            }
            if (view.BossState == BossState.Charge)
            {
                var moved = body.Position - body.LastPosition;
                SpeedLines(feet, moved);
                if (puff)
                {
                    Bits(feet, -moved, DustColor, 3);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.08f);
                    Hear(Sound.Thump, feet, 0.6f);
                }
            }
            if (view.BossState != BossState.Telegraph) body.Shape.color = Color.white;
        }

        // The floor breaking where a blow lands: dark cracks running out from it, jagged, slow to fade.
        void Cracks(Vector3 at, float reach, int count)
        {
            float px = 1f / Sprites.PixelsPerUnit;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) * 360f / count;
                var from = at;
                float left = reach * Random.Range(0.6f, 1f);
                while (left > 0.1f)
                {
                    float step = Mathf.Min(left, Random.Range(0.4f, 0.9f));
                    angle += Random.Range(-35f, 35f);
                    var to = from + Quaternion.Euler(0, 0, angle) * Vector3.right * step;
                    var line = Renderer(_root.transform, "Crack", Shapes.Square, CrackColor);
                    line.transform.localPosition = (from + to) / 2;
                    line.transform.localRotation = Quaternion.Euler(0, 0, angle);
                    line.transform.localScale = new Vector3(step + px, (left > reach * 0.5f ? 2 : 1) * px, 1);
                    line.sortingOrder = 32;
                    _bits.Add(new Bit { Renderer = line, Velocity = Vector3.zero, Color = CrackColor, Life = 1.8f, Drag = 0, LateFade = true });
                    from = to;
                    left -= step;
                }
            }
        }

        // A blow landing: the picture stopped for a moment, the screen jolted, stone and dust thrown out, a ring of
        // dust rolling away, the floor cracked, sparks off the steel.
        void Impact(Vector3 at, float weight) => ImpactIn(at, weight, DustColor, FxRamp.Dust);

        void ImpactIn(Vector3 at, float weight, Color dust, FxRamp stones)
        {
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.1f + 0.06f * weight);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f + 0.25f * weight);
            AddFlash(at, 0.9f + 0.6f * weight, Color.white, FlashKind.Impact);
            AddFlash(at, 1.6f + 1.4f * weight, dust, FlashKind.Ring);
            AddFlash(at, 1.2f + 0.8f * weight, dust, FlashKind.Burst);
            // Stones thrown out all round and sparks off the steel (pieces, not square dots: E6).
            Chips(at, Vector3.up, stones, 8, 20 + 8 * weight, 360);
            Chips(at, Vector3.up, FxRamp.Gold, 3, 16, 120);
            Cracks(at, 1.2f + 0.8f * weight, 5 + Mathf.RoundToInt(weight * 2));
            Hear(Sound.Boom, at, 0.6f + 0.3f * weight);
            Hear(Sound.Thump, at, 1);
        }

        // Where one of the knight's blows lands, a burst of its own; false for anyone else's.
        bool KnightLanded(HazardState hazard)
        {
            var attack = BlowAttack(hazard, "black_knight");
            if (attack == null) return false;
            if (BeatOf(hazard) is BossBeat beat) return KnightBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            bool strong = attack.Warning == AttackWarning.Strong;
            var slam = new BossContext { Ramp = FxRamp.Smoke, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width };
            switch (attack.Shape)
            {
                case AttackShape.Cone when Sweeps(attack):
                    // The sweep: a smear of dust through the wedge, dust rolling off the arc, one heavy jolt.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, light: false, strength: 0.5f);
                    AddBossFx(BossFx.Sweep, at, slam);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.09f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
                    Hear(Sound.Thump, at, 1);
                    return true;
                case AttackShape.Cone:
                    // The hammer comes down where the wedge ends.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, light: false, strength: 0.5f);
                    ImpactIn(at + along * hazard.Size * 0.65f, 1, IronDust, FxRamp.Smoke);
                    // The far rim of the wedge jumps up out of the floor.
                    for (int i = -2; i <= 2; i++)
                    {
                        var way = Vec2.FromAngle(hazard.Direction.Angle + i * hazard.Width * Mathf.Deg2Rad * 0.19f);
                        RaiseStone(hazard.Position + way * (hazard.Size - 0.9f), way, 1.7f, 1.7f, 12, KnightArt.StoneGap.Dark, 0.04f * Mathf.Abs(i));
                    }
                    return true;
                case AttackShape.Trail:
                    // Each burst of the shockwave: stone bursting up out of the floor.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, light: false, wave: false, strength: 0.5f);
                    AddBossFx(BossFx.Spike, at, slam);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.18f);
                    Hear(Sound.Thump, at, 0.7f);
                    return true;
                case AttackShape.Cross:
                    // The floor split along this arm: cracks and stones thrown up all along it.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, light: false, strength: 0.5f);
                    for (float d = 0.6f; d <= hazard.Size; d += 1.2f)
                    {
                        Chips(at + along * d, Vector3.up, FxRamp.Smoke, 1, 14, 120);
                        Cracks(at + along * d, 0.6f, 2);
                    }
                    ImpactIn(at + along * hazard.Size * 0.5f, 1.2f, IronDust, FxRamp.Smoke);
                    return true;
                case AttackShape.Circle when attack.Target == AttackTarget.Each:
                    // Rock from the roof shattering: dust, the floor split, stones over their shadows, a wave.
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, light: false, wave: false, strength: 0.5f);
                    AddBossFx(BossFx.Slam, at, slam);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.15f);
                    Hear(Sound.Break, at, 0.8f);
                    return true;
                case AttackShape.Circle:
                case AttackShape.Leap:
                {
                    // The hammer pounded into the floor at its feet (or the knight landing on its mark): the whole circle
                    // breaks, the heaviest blows whiten the screen.
                    float weight = strong ? 2.2f : 1.5f;
                    BlastLanded(hazard, FxRamp.Smoke, sparks: false, light: false, wave: false, strength: 0.5f);
                    ImpactIn(at, weight, IronDust, FxRamp.Smoke);
                    Cracks(at, hazard.Size * 0.9f, strong ? 10 : 7);
                    // A cloud of dust and stones over the cracks (which stay as they were).
                    slam.Plain = true;
                    slam.Big = strong;
                    AddBossFx(BossFx.Slam, at, slam);
                    RaiseRing(hazard, strong ? KnightArt.StoneGap.Red : KnightArt.StoneGap.Dark);
                    if (strong) ScreenFlash(new Color(1, 0.95f, 0.85f, 0.4f), 0.05f);
                    return true;
                }
            }
            return false;
        }
    }
}
