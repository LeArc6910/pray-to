using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The crystal spider queen (2026-11-27, Docs/Bosses.md 수정 거미 여왕): the third boss met, a spider grown of pink
    // and sky-blue crystal with a crown of gems. Where the silk mother takes the floor with silk and venom, the queen
    // fights with light and crystal: the crown gathers light and lets it go in beams and falling shards, the crystal
    // of her body bristles and bursts, her legs ring the floor, and she lays eggs of crystal that hatch her brood.
    // Every attack has a wind-up of the whole body, told apart by the crown and the abdomen as much as the legs. ----
    sealed partial class WorldView
    {
        static readonly Color CrystalPink = new Color(1f, 0.66f, 0.85f);
        static readonly Color CrystalBlue = new Color(0.62f, 0.9f, 1f);
        static readonly Color PrismWhite = new Color(1f, 0.97f, 1f);

        // Which blow follows each of its attacks (by the attack's id, boss_attacks.csv; one it does not know by name by
        // its shape).
        static CrystalQueenPose QueenBlowOf(BossAttack attack) => attack.Id switch
        {
            "bite" => CrystalQueenPose.Bite,
            "crystal_rain" or "shard_hail" or "crystal_cross" or "crystal_lattice" or "venom_share" or "resonance" => CrystalQueenPose.Flash,
            "shard_ring" or "shard_storm" or "crystal_spiral" => CrystalQueenPose.Burst,
            "web_quake" or "crystal_ripple" => CrystalQueenPose.Stomp,
            _ => attack.Shape switch
            {
                AttackShape.Cone => CrystalQueenPose.Bite,
                AttackShape.Burst or AttackShape.Spiral => CrystalQueenPose.Burst,
                AttackShape.Summon => CrystalQueenPose.Lay,
                AttackShape.Ring => CrystalQueenPose.Stomp,
                _ => CrystalQueenPose.Flash,
            },
        };

        // How far through the telegraph the blow lands: at the end, but for the crystal thrown up into the roof (rain),
        // which the crown flings up early so the shards fall as the marks fill.
        static float QueenStrikeAt(BossAttack attack) => attack.Id == "crystal_rain" ? 0.4f : 1;

        static int QueenBlowFrame(CrystalQueenPose blow, float seconds)
        {
            for (int f = 0; f < CrystalQueenArt.FramesOf(blow); f++)
            {
                seconds -= CrystalQueenArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        int _queenSector = 6;
        // The last picture of her while she lives, for her fall to go on from.
        CrystalQueenPose _queenLast;
        int _queenLastFrame, _queenLastPhase = 1;

        // How long one breath of hers is; every third one is broken by her rapping on the crystal, this long. A blow felt
        // while she sits still rings through her at most this often.
        const float QueenBreath = 2.6f, QueenRap = 0.9f, QueenFlinchEvery = 1.1f, QueenFlinchFrame = 0.036f;
        // Coming round on the spot: how long a frame of the settling is. Broken: how long getting up again takes, and how long
        // before that the crystals going round over her are drawn in.
        const float QueenSettleFrame = 0.045f, QueenRises = 0.5f, QueenClears = 0.3f;

        sealed class QueenMotion : BossMotion
        {
            // How long each frame of the pose is shown now, and how long until its blow lands or she is off (0: neither).
            public float Pace, Left;
            // The way she springs.
            public int Leaps = -1;
            // Coming round: which way (0: she is not), since when, and when she faced it.
            public int Way;
            public float TurnedSince, Faced;
            // How long she hangs broken, by the finisher that was spent on nobody.
            public float StunFor = World.StunSeconds;
        }

        // How long her crystals go on round her head yet (0 to 1 as they are drawn in; nothing when she is not broken).
        float QueenDazedLeft(Body body) => body.BossState != BossState.Stun ? 0 : Mathf.Clamp01((MotionOf<QueenMotion>(body).StunFor - QueenRises - (Time.time - body.BossSince)) / QueenClears);

        void AnimateCrystalQueen(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            var m = MotionOf<QueenMotion>(body);
            // Her fall is drawn on its own (CrystalQueenFalls), from the pose she was in.
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            int sector = Steady(m, facing);
            TrackQueenStrokes();
            var pose = CrystalQueenPose.Idle;
            int frame = 0;
            (m.Pace, m.Left) = (0, 1);
            if (body.BossState != BossState.Stun) m.StunFor = attack?.Id == "prison" ? World.PrisonBrokenSeconds : attack?.Id == "shard_hail" ? World.CrownBrokenSeconds : World.StunSeconds;
            body.Shape.color = Color.white;
            int Through(CrystalQueenPose p, float progress) => Mathf.Clamp(Mathf.FloorToInt(progress * CrystalQueenArt.FramesOf(p)), 0, CrystalQueenArt.FramesOf(p) - 1);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                // Asleep in its cocoon of crystal; woken, the cocoon cracks with light and bursts (CrystalQueenPose.Enter).
                (pose, frame) = (CrystalQueenPose.Enter, EnterFrame(body, CrystalQueenArt.EnterFrames(body.EntersAgain)));
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.CrystalQueen(TiredOf(body));
            else if (body.BossState == BossState.Roar)
            {
                pose = CrystalQueenPose.Screech;
                int rise = Mathf.FloorToInt(since / 0.07f);
                frame = rise < CrystalQueenArt.ScreechRise ? rise : CrystalQueenArt.ScreechRise + Mathf.FloorToInt(Time.time * 10) % 4;
            }
            // Her finisher spent on nobody (UltimateRule): she comes down on her own crystal and hangs there, shaking.
            else if (body.BossState == BossState.Stun)
            {
                pose = CrystalQueenPose.Broken;
                int fell = Mathf.FloorToInt(since / 0.055f);
                float up = StaysDown(body, m.StunFor) ? -1 : since - (m.StunFor - QueenRises);
                if (up >= 0) (pose, frame) = (CrystalQueenPose.Rise, Through(CrystalQueenPose.Rise, Mathf.Min(0.99f, up / QueenRises)));
                else frame = fell < CrystalQueenArt.BrokenFall ? fell : CrystalQueenArt.BrokenFall + Mathf.FloorToInt((since - CrystalQueenArt.BrokenFall * 0.055f) * 7) % (CrystalQueenArt.FramesOf(pose) - CrystalQueenArt.BrokenFall);
            }
            else if (body.BossState == BossState.Charge)
            {
                pose = CrystalQueenPose.Rush;
                frame = Mathf.FloorToInt(Time.time * 20) % CrystalQueenArt.FramesOf(pose);
            }
            // She never walks: from seat to seat she leaps.
            else if (QueenLeapPose(body, m, ref sector, ref pose, ref frame))
            {
            }
            // On the beats of an attack: wound up anew for each blow, landing as its mark does.
            else if ((body.BossState != BossState.Telegraph || attack?.Shape == AttackShape.Beats) && body.BossState != BossState.Dormant && QueenStrokePose(m, ref sector, ref pose, ref frame))
            {
            }
            // The marks of an attack on beats come a moment after it, and a leap on it comes before any blow: she waits for them.
            else if (body.BossState == BossState.Telegraph && attack?.Shape == AttackShape.Beats && (since < 0.1f || _queenLeaps.Exists(l => l.Lands > Time.time)))
            {
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                if (attack.Shape == AttackShape.Charge)
                {
                    (pose, frame) = (CrystalQueenPose.Crouch, Through(CrystalQueenPose.Crouch, progress));
                    m.Pace = TelegraphOf(body, attack) / CrystalQueenArt.FramesOf(pose);
                }
                else
                {
                    var blow = QueenBlowOf(attack);
                    var windUp = CrystalQueenArt.WindUpOf(blow);
                    float strikeAt = QueenStrikeAt(attack);
                    int strike = CrystalQueenArt.StrikeFrame(blow);
                    float swing = strike * CrystalQueenArt.FrameSeconds(blow, 0);
                    float wound = strikeAt - Mathf.Min(0.5f * strikeAt, swing / TelegraphOf(body, attack));
                    m.Left = Mathf.Max(0, strikeAt - progress) * TelegraphOf(body, attack);
                    if (progress < wound) (pose, frame, m.Pace) = (windUp, Through(windUp, progress / wound), wound * TelegraphOf(body, attack) / CrystalQueenArt.FramesOf(windUp));
                    else
                    {
                        int f = QueenBlowFrame(blow, (progress - wound) * TelegraphOf(body, attack));
                        if (strikeAt >= 1) (pose, frame) = (blow, f < 0 ? strike - 1 : Mathf.Min(strike - 1, f));
                        else if (f >= 0) (pose, frame) = (blow, f);
                    }
                }
            }
            else if (body.BossState == BossState.Recover && attack != null)
            {
                if (attack.Shape == AttackShape.Charge)
                {
                    int f = Mathf.FloorToInt(since / 0.06f);
                    if (f < CrystalQueenArt.FramesOf(CrystalQueenPose.Skid)) (pose, frame) = (CrystalQueenPose.Skid, f);
                }
                else if (QueenStrikeAt(attack) >= 1)
                {
                    var blow = QueenBlowOf(attack);
                    int strike = CrystalQueenArt.StrikeFrame(blow);
                    float left = since;
                    for (int k = strike; k < CrystalQueenArt.FramesOf(blow); k++)
                    {
                        left -= CrystalQueenArt.FrameSeconds(blow, k);
                        if (left >= 0) continue;
                        (pose, frame) = (blow, k);
                        break;
                    }
                }
            }
            int strikes = CrystalQueenArt.StrikeFrame(pose);
            bool swings = strikes > 0 && frame < strikes, struckNow = strikes > 0 && frame >= strikes;
            // She comes round to it through the views between, and by the blow she faces where it lands.
            if (pose == CrystalQueenPose.Enter || struckNow && m.Pose == (int)pose && m.Frame < strikes) m.Shown = sector;
            else if (struckNow || pose == CrystalQueenPose.Perch) sector = m.Shown < 0 ? sector : m.Shown;
            int faced = m.Shown;
            sector = TurnTo(m, sector, swings || pose == CrystalQueenPose.Aloft || pose == CrystalQueenPose.Rush ? 0 : m.Left);
            _queenSector = sector;

            // Round on the spot: her legs step round with her, and she settles after.
            if (sector != faced && faced >= 0)
            {
                if (m.Way == 0) m.TurnedSince = Time.time;
                (m.Way, m.Faced) = (ViewsBetween(faced, sector) > 0 ? 1 : -1, Time.time);
            }
            else if (m.Way != 0 && (pose != CrystalQueenPose.Idle || Time.time - m.Faced > TurnSeconds + (CrystalQueenArt.TurnFrames - CrystalQueenArt.TurnSteps) * QueenSettleFrame)) m.Way = 0;
            if (pose == CrystalQueenPose.Idle && !dead && m.Way != 0)
            {
                float settled = Time.time - m.Faced - TurnSeconds;
                pose = CrystalQueenPose.Turn;
                frame = settled < 0 ? Mathf.FloorToInt((Time.time - m.TurnedSince) / TurnSeconds) % CrystalQueenArt.TurnSteps : Mathf.Min(CrystalQueenArt.TurnFrames - 1, CrystalQueenArt.TurnSteps + Mathf.FloorToInt(settled / QueenSettleFrame));
                // Seen from the other side her left is her right.
                if (m.Way > 0 == BossSectors[sector].Left) frame += CrystalQueenArt.TurnFrames;
            }
            else if (pose == CrystalQueenPose.Idle && !dead)
            {
                float breaths = Breathes(m, m.Pose is (int)CrystalQueenPose.Idle or (int)CrystalQueenPose.Tap or (int)CrystalQueenPose.Flinch, QueenBreath);
                int breath = Mathf.FloorToInt(breaths);
                float through = breaths - breath, raps = breath % 3 == 1 ? QueenRap / QueenBreath : 0;
                int felt = body.BossState == BossState.Dormant ? CrystalQueenArt.FramesOf(CrystalQueenPose.Flinch) : Mathf.FloorToInt(SinceFlinch(m, body, QueenFlinchEvery) / QueenFlinchFrame);
                // Out of the crown: a few small ones, once for each time she is rocked.
                if (felt == 0 && m.Pose != (int)CrystalQueenPose.Flinch) QueenFx(BossFx.QueenCrumbs, body.Position + new Vector3(0, 0.8f, 0), new BossContext { Size = 13, Count = 3, Dir = 90, Width = 150 });
                if (felt < CrystalQueenArt.FramesOf(CrystalQueenPose.Flinch)) (pose, frame) = (CrystalQueenPose.Flinch, felt);
                else if (through < raps) (pose, frame) = (CrystalQueenPose.Tap, Through(CrystalQueenPose.Tap, through / raps));
                else frame = Through(pose, (through - raps) / (1 - raps));
            }

            var (view, turned) = BossSectors[sector];
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            int step = QueenJoint(m, pose, frame, swings || dead);
            var (fromPose, fromFrame, toPose, toFrame, joints) = ((CrystalQueenPose)m.From, m.FromFrame, (CrystalQueenPose)m.To, m.ToFrame, m.Joints);
            if (!dead) (_queenLast, _queenLastFrame, _queenLastPhase) = (pose, frame, phase);
            string key = step > 0 ? $"queen/{view}/J/{fromPose}/{fromFrame}/{toPose}/{toFrame}/{step}of{joints}/{phase}" : null;
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0) : 700000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            if (frame == 0 && CrystalQueenArt.StrikeFrame(pose) > 0)
            {
                if (pose == CrystalQueenPose.Flash) Hear(Sound.Cast, body.Position, 0.8f);
                else HearSwing(body, 0.8f);
            }
            if (pose == CrystalQueenPose.Flash && frame == CrystalQueenArt.StrikeFrame(pose)) CrownFlares(body, attack);
            if (pose == CrystalQueenPose.Lay && frame == CrystalQueenArt.StrikeFrame(pose)) EggsLaid(body);
            body.Frame = code;
            key ??= $"queen/{view}/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => step > 0 ? CrystalQueenArt.DrawJoint(view, fromPose, fromFrame, toPose, toFrame, step, joints, phase) : CrystalQueenArt.Draw(view, pose, frame, phase);
            var pivot = new Vector2(0.5f, CrystalQueenArt.Floor / (float)CrystalQueenArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Its white copy only when a blow lights it up.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + CrystalQueenArt.BodyTall / (float)Sprites.PixelsPerUnit;
        }

        // The frame between the pose she was in and this one, if one is to be drawn now (JointStep). free: nothing may stand in
        // the way of this one (the swing of a blow).
        static int QueenJoint(QueenMotion m, CrystalQueenPose pose, int frame, bool free)
        {
            var last = (CrystalQueenPose)Mathf.Max(0, m.Pose);
            bool follows = m.Pose < 0 || free || pose == CrystalQueenPose.Enter || CrystalQueenArt.Follows(last, pose);
            if (free) m.Joints = 0;
            // Few frames to leave from and to come to, so there are not too many pictures to keep: a breath is left from where
            // it is much the same, and a wind-up is met where it will be by then.
            int at = last is CrystalQueenPose.Idle or CrystalQueenPose.Flinch ? 0 : last == CrystalQueenPose.Tap ? m.Frame / 4 * 4 : last == CrystalQueenPose.Perch || CrystalQueenArt.WindsUp(last) ? m.Frame / 2 * 2 : m.Frame;
            int to = frame;
            if (CrystalQueenArt.WindsUp(pose) && m.Pace > 0) to = Mathf.Min(CrystalQueenArt.FramesOf(pose) - 1, (frame + Mathf.CeilToInt(3.5f * JointSeconds / m.Pace)) / 2 * 2);
            return JointStep(m, (int)pose, frame, follows, at, to, QueenJoints);
        }

        static readonly System.Func<int, int, int, int, int> QueenJoints = (from, fromFrame, to, toFrame) => CrystalQueenArt.JointsBetween((CrystalQueenPose)from, fromFrame, (CrystalQueenPose)to, toFrame);

        // The crown letting its light go: a flash over its head and splinters of light; thrown up into the roof for the
        // rain.
        void CrownFlares(Body body, BossAttack attack)
        {
            var crown = _queenCrown;
            bool up = attack != null && QueenStrikeAt(attack) < 1;
            AddFlash(crown, 1.4f, PrismWhite, FlashKind.Impact);
            AddBossFx(BossFx.Spray, crown, new BossContext { Ramp = FxRamp.Crystal, Size = up ? 46 : 22, Count = up ? 8 : 6, Width = up ? 60 : 360, Dir = 90 });
            Hear(Sound.Zap, crown, 0.7f);
        }

        // Eggs of crystal pressed out under the abdomen, glowing as they break.
        void EggsLaid(Body body)
        {
            var under = body.Position + new Vector3(0, 0.3f, 0);
            for (int i = 0; i < 3; i++)
            {
                var at = under + Quaternion.Euler(0, 0, 90 + i * 120) * Vector3.right * 1.6f;
                AddFlash(at, 0.7f, CrystalPink, FlashKind.Burst);
                AddBossFx(BossFx.Spray, at, new BossContext { Ramp = i % 2 == 0 ? FxRamp.Crystal : FxRamp.Cold, Size = 14, Count = 4, Width = 120, Dir = 90 });
            }
            Hear(Sound.Break, under, 0.6f);
            Hear(Sound.Squelch, under, 0.5f);
        }

        // ---- Her call (call_bats): wings opening over the hall, and from her crown a thread to each that comes. ----

        const string QueenBatId = "crystal_bat";
        readonly HashSet<int> _queenBats = new HashSet<int>();
        float _queenCalledAt = -9;

        void QueenCalls()
        {
            _queenCalledAt = Time.time;
            _queenBats.Clear();
            QueenFx(BossFx.QueenCall, _queenCrown, new BossContext { Size = 5.2f * Ppu });
        }

        // Those that hear: the ones already here as her wave gets to them, and the new ones as they come.
        void TellQueenBats()
        {
            float since = Time.time - _queenCalledAt;
            if (since is < 0.3f or > 3) return;
            foreach (var body in _others.Values)
            {
                if (body.Id != QueenBatId || _queenBats.Contains(body.EntityId)) continue;
                var over = body.Position - _queenCrown;
                over.z = 0;
                if (over.magnitude > Mathf.Min(14, since * 12)) continue;
                _queenBats.Add(body.EntityId);
                QueenFx(BossFx.QueenCallThread, _queenCrown, new BossContext { Dir = Mathf.Atan2(over.y, over.x) * Mathf.Rad2Deg, Size = over.magnitude * Ppu });
            }
        }

        // About to dash it leans back from where it will go, further and further.
        void QueenBatLeans(Body body)
        {
            float back = 0;
            if (body.MobWinding && _bossInView?.Id == CrystalQueenId && !Settings.ReduceMotion) back = Mathf.Clamp01(1.6f * body.MobElapsed / Mathf.Max(0.05f, body.MobTelegraph));
            body.Shape.transform.localRotation = body.Glow.transform.localRotation = Quaternion.Euler(0, 0, (body.Faced.X < 0 ? -26 : 26) * back);
        }

        // While it winds up: motes of light drawn into the crown, glints over the bristling crystal, the floor
        // trembling under the lifted legs, the eggs glowing under the abdomen, grit pawed up before the pounce; in the
        // last phase shards of light drift off the crown.
        void CrystalQueenExtras(Body body, EntityView view)
        {
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            HangQueen(body, view.BossState != BossState.Dormant && !Entering(body) && !view.IsDead);
            DrawQueenShards();
            TellQueenBats();
            var crown = _queenCrown;
            // Broken, three splinters of her crown go slowly round over it, and are drawn in before she gets up.
            float dazed = QueenDazedLeft(body);
            if (dazed > 0 && since > 0.3f) _bossDraws.Add((BossFx.QueenDazed, new BossContext { Seed = body.EntityId, Progress = dazed * Mathf.Clamp01((since - 0.3f) / 0.25f) }, crown + new Vector3(0, -1.3f, 0)));
            var middle = crown - new Vector3(0, 1.1f, 0);
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            if (view.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                var windUp = attack.Shape == AttackShape.Charge ? CrystalQueenPose.Crouch : CrystalQueenArt.WindUpOf(QueenBlowOf(attack));
                switch (windUp)
                {
                    case CrystalQueenPose.Prism:
                        if (puff)
                        {
                            var from = crown + (Vector3)(Random.insideUnitCircle.normalized * (1.6f - 0.8f * progress));
                            Bits(from, crown - from, Random.value < 0.5f ? CrystalPink : PrismWhite, 1);
                        }
                        break;
                    case CrystalQueenPose.Bristle:
                        if (puff) Bits(middle + (Vector3)(Random.insideUnitCircle * 1.1f), Vector3.up * 0.3f, Random.value < 0.5f ? CrystalBlue : PrismWhite, 1);
                        break;
                    case CrystalQueenPose.Lift:
                        if (Settings.ScreenShake && progress > 0.6f) _shake = Mathf.Max(_shake, 0.03f);
                        break;
                    case CrystalQueenPose.Brood:
                        if (puff) Bits(feet + (Vector3)(Random.insideUnitCircle * 1.2f), Vector3.up * 0.4f, CrystalPink, 1);
                        break;
                    case CrystalQueenPose.Crouch:
                        if (puff) Bits(feet - ahead * 0.8f, -ahead + Vector3.up * 0.3f, DustColor, 2);
                        break;
                }
            }
            if (view.BossState == BossState.Charge)
            {
                var moved = body.Position - body.LastPosition;
                SpeedLines(feet, moved);
                if (puff) Bits(feet, -moved, CrystalBlue, 2);
            }
            if (view.Phase >= 3 && puff && Random.value < 0.3f) Bits(crown, Vector3.up, CrystalPink, 1);
            // Its heaviest (the rain, the hail, the crown's light): the room dims as the crown gathers, so the light
            // that falls is the brightest thing on the screen, and comes back after.
            bool gathers = view.BossState == BossState.Telegraph && attack != null && (attack.Id == "crystal_rain" || attack.Id == "venom_share");
            if (gathers) Dim(0.25f * Mathf.Clamp01(since / 0.3f));
            else if (_dim != null && _dim.color.a > 0) Dim(Mathf.Max(0, _dim.color.a - Time.deltaTime * 0.5f));
        }

        // Where one of its blows lands, crystal of its own over the blow's shape burning pink; false for anyone else's.
        bool CrystalQueenLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != CrystalQueenId) return false;
            if (BeatOf(hazard) is BossBeat beat && QueenBeatLanded(hazard, beat)) return true;
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Crystal, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            switch (id)
            {
                case "bite":
                {
                    // The fangs closing: a white star, two cuts and a spray of pink shards on past them.
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, light: false);
                    AddBossFx(BossFx.Fangs, at, c);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.06f);
                    Hear(Sound.Bite, at, 0.9f);
                    return true;
                }
                case "prison":
                {
                    // The prison's crystals coming up out of the floor, as any she plants.
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, light: false, wave: false);
                    QueenFx(BossFx.QueenPlant, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.16f);
                    Hear(Sound.QueenPlant, at, 0.8f);
                    return true;
                }
                case "crystal_rain":
                case "shard_hail":
                {
                    // A crystal out of the roof: it stands in the floor a moment, splinters round it, and shatters.
                    bool hard = id == "shard_hail";
                    c.Big = hard;
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, chunks: false, light: false, wave: false);
                    AddBossFx(BossFx.ShardFall, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, hard ? 0.22f : 0.12f);
                    Hear(Sound.Ice, at, 0.8f);
                    if (hard) ScreenFlash(new Color(1, 0.85f, 0.95f, 0.2f), 0.05f);
                    return true;
                }
                case "web_quake":
                case "crystal_ripple":
                // A crystal of the order bursting (R4a).
                case "resonance":
                {
                    // The floor ringing: crystals stand up round it and break. The ripple's stand near its inner edge
                    // and its wave runs on out.
                    bool ring = hazard.Shape == HazardShape.Ring;
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, light: false, wave: ring);
                    if (ring) c.Inner = Mathf.Lerp(hazard.Width, hazard.Size, 0.3f) * Ppu;
                    else c.Size *= 0.86f;
                    AddBossFx(BossFx.CrystalRing, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.18f);
                    Hear(Sound.Ice, at, 0.7f);
                    return true;
                }
                case "crystal_cross":
                case "crystal_lattice":
                // The crown's light is a beam now, turning at crystals (R4a): each leg a beam of light.
                case "venom_share":
                {
                    // A beam of light split through crystal along each arm.
                    BlastLanded(hazard, FxRamp.Crystal, sparks: false, chunks: false);
                    AddBossFx(BossFx.Beam, at, c);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.15f);
                    Hear(Sound.Zap, at, 0.9f);
                    return true;
                }
            }
            // Any other of its blows: the shared landing, in crystal.
            BlastLanded(hazard, FxRamp.Crystal);
            return true;
        }

        // ---- Its fall: the legs give way and fold over it like the silk mother's, but the crystal does not grey and
        // fade: it shatters with a flash, its crown last, and the shards are thrown out over the floor. ----

        void CrystalQueenFalls(Vector3 at)
        {
            // From where she sat or flew: the crystal under her goes first, and she drops with it.
            // Its two ends break off first and the middle a moment after; only then does she drop.
            _queenSeatBreaks = _queenGrown > 0.5f;
            if (_queenSeatBreaks)
                foreach (int side in new[] { -1, 1 })
                    QueenFx(BossFx.QueenCrumbs, _queenSeatAt + new Vector3(side * 1.6f, 0.4f, 0), new BossContext { Size = 22, Count = 7, Dir = side < 0 ? 180 : 0, Width = 160 });
            ClearQueenSeat();
            var (view, turned) = BossSectors[_queenSector];
            var renderer = Renderer(_root.transform, "Fallen queen", null, Color.white);
            at += _queenStands;
            _queenFallsAt = at;
            _queenFallJoints = CrystalQueenArt.JointsBetween(_queenLast, _queenLastFrame, CrystalQueenPose.Die, 2);
            renderer.transform.localPosition = at + new Vector3(0, _queenOver, 0);
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Queen = true, BaresAt = Time.time + CrystalQueenArt.FramesOf(CrystalQueenPose.Die) * QueenFallFrameSeconds + QueenFallLie + QueenFallFade });
            Hear(Sound.Hiss, at, 0.8f);
            AddFlash(at + new Vector3(0, 2.1f, 0), 1.2f, PrismWhite, FlashKind.Impact);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            ScreenFlash(new Color(1, 0.92f, 0.98f, 0.3f), 0.15f);
        }

        // The floor she falls to, and how many frames there are from her last pose into the fall.
        Vector3 _queenFallsAt;
        int _queenFallJoints;
        // The middle of her seat, still under her as she is thrown up.
        bool _queenSeatBreaks;
        SpriteRenderer _queenRuinBack, _queenRuinFront;
        // She is thrown up by the blow a moment before she drops, so fast (tiles a second, and a second again).
        const float QueenFallHangs = 0.2f, QueenFallPull = 34;
        const float QueenFallFrameSeconds = 1.6f / 27;
        const float QueenFallLie = 0.6f;
        const float QueenFallFade = 0.35f;

        bool UpdateQueenFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            int frames = CrystalQueenArt.FramesOf(CrystalQueenPose.Die);
            float down = frames * QueenFallFrameSeconds;
            var at = _queenFallsAt;
            float drops = Mathf.Max(0, age - QueenFallHangs);
            fall.Renderer.transform.localPosition = at + new Vector3(0, Mathf.Max(0, _queenOver - QueenFallPull / 2 * drops * drops), 0);
            if (age > down + QueenFallLie + QueenFallFade)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            ShowQueenRuin(at.y, _queenSeatBreaks && age < QueenFallHangs);
            if (_queenSeatBreaks && age >= QueenFallHangs)
            {
                _queenSeatBreaks = false;
                QueenFx(BossFx.QueenShatter, _queenSeatAt, new BossContext { Ramp = FxRamp.Cold });
                Hear(Sound.QueenShatter, at, 0.8f);
            }
            int frame = Mathf.Min(frames - 1, Mathf.FloorToInt(age / QueenFallFrameSeconds));
            // Out of whatever she was doing first.
            int step = 1 + Mathf.FloorToInt(age / JointSeconds);
            if (step > _queenFallJoints) step = 0;
            if (frame + step * 100 != fall.Frame && fall.Frame < 9000)
            {
                fall.Frame = frame + step * 100;
                var view = fall.View;
                var (pose, from, joints, phase) = (_queenLast, _queenLastFrame, _queenFallJoints, _queenLastPhase);
                fall.Renderer.sprite = Sprites.Get(step > 0 ? $"queen/{view}/J/{pose}/{from}/Die/2/{step}of{joints}/{phase}" : $"queen/{view}/{CrystalQueenPose.Die}/{frame}/{phase}",
                    () => step > 0 ? CrystalQueenArt.DrawJoint(view, pose, from, CrystalQueenPose.Die, 2, step, joints, phase) : CrystalQueenArt.Draw(view, CrystalQueenPose.Die, frame, phase),
                    new Vector2(0.5f, CrystalQueenArt.Floor / (float)CrystalQueenArt.Height));
                if (fall.Frame < 9000 && step == 0 && frame % 4 == 3) Bits(at + new Vector3(Random.Range(-0.8f, 0.8f), 0.8f, 0), Vector3.up * 0.4f, CrystalBlue, 1);
            }
            // Lying still a moment, then she comes apart from her edge inwards: a thin ring over the floor, and splinters off her.
            if (age >= down + QueenFallLie && !fall.Shattered)
            {
                fall.Shattered = true;
                QueenFx(BossFx.QueenUndone, at + new Vector3(0, 0.55f, 0), new BossContext { Size = 40 });
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
                Hear(Sound.Ice, at, 1);
                Hear(Sound.Break, at, 0.9f);
            }
            float gone = Mathf.Clamp01((age - down - QueenFallLie) / QueenFallFade);
            int gone6 = Mathf.CeilToInt(gone * CrystalQueenArt.GoneSteps);
            if (gone6 > 0 && fall.Frame != 9000 + gone6)
            {
                fall.Frame = 9000 + gone6;
                var (view, phase) = (fall.View, _queenLastPhase);
                fall.Renderer.enabled = gone6 < CrystalQueenArt.GoneSteps;
                if (fall.Renderer.enabled) fall.Renderer.sprite = Sprites.Get($"queen/{view}/Gone/{gone6}/{phase}", () => CrystalQueenArt.DrawGone(view, phase, gone6), new Vector2(0.5f, CrystalQueenArt.Floor / (float)CrystalQueenArt.Height));
            }
            return true;
        }

        void ShowQueenRuin(float feet, bool shows)
        {
            if (!shows)
            {
                if (_queenRuinBack != null) (_queenRuinBack.enabled, _queenRuinFront.enabled) = (false, false);
                return;
            }
            if (_queenRuinBack == null)
            {
                _queenRuinBack = Renderer(_root.transform, "Queen's seat, breaking", null, Color.white);
                _queenRuinFront = Renderer(_root.transform, "Queen's seat, breaking, front", null, Color.white);
            }
            foreach (bool front in new[] { false, true })
            {
                var seat = front ? _queenRuinFront : _queenRuinBack;
                seat.enabled = true;
                seat.sprite = Sprites.Get($"queen/seat/{front}/ends", () => GroundArt.QueenSeat(front, 0, 1, 0.34f, false), new Vector2(0.5f, GroundArt.QueenSeatPivot));
                seat.transform.localPosition = _queenSeatAt;
                seat.sortingOrder = FootOrder(feet) + (front ? 2 : -2);
            }
        }
    }
}
