using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The apostle of the black wings (EB10, Docs/Bosses.md 검은 날개의 사도): a fencer with two black wings in the
    // temple's court at night. The six lanterns flare one after another and it comes down before the last. Its feathers
    // stick in the floor and its sword runs along them; shut in its wings nothing reaches it from ahead; it comes down
    // by a lantern that blazed just before; the sky falls in walls of feathers; and its judgment writes the erased name
    // over the whole court. The rules are World.FallenApostle.cs, the pictures FallenApostleArt. ----
    sealed partial class WorldView
    {
        const string ApostleId = "fallen_apostle";
        // How much of the first entrance the lanterns take before it is seen.
        const float LanternsFirst = 0.36f;
        // How much of the leap is the spring before it is gone upward.
        const float ApostleSpring = 0.4f;
        const float LampAhead = 0.6f;
        const int MostPlumes = 90;
        const float PlumeFalls = 0.38f, PlumeHigh = 7, PlumeStands = 0.75f;

        static readonly Color ApostleViolet = KyleColor(FallenApostleArt.Violet);
        static readonly Color ApostleLilac = KyleColor(FallenApostleArt.Lilac);
        static readonly Color ApostleInk = new Color(0.16f, 0.12f, 0.26f);

        Vector3 _apostleHead, _apostleTip, _apostleWingRight, _apostleWingLeft;
        float _apostleCued = -1, _apostleCutSince = -1, _apostleGhostAt, _apostleMoltAt;
        int _apostleCut;
        bool _apostleLampLit, _apostleWallHeard;
        (BossState State, string Attack) _apostleWas;
        // Where its landing is marked, while it is out of sight above it.
        Vector3? _apostleLanding;
        SpriteRenderer _apostleDiver, _apostleGuard, _apostleGuardRim;
        readonly Dictionary<int, int> _apostleFaced = new Dictionary<int, int>();

        // For the playtest: blows its shut wings turned aside, walls of feathers that came down, lanterns it put out,
        // stuck feathers drawn, whether the name is on the floor, and how often it fell.
        public int ApostleParries { get; private set; }
        public int ApostleWalls { get; private set; }
        public int ApostleSnuffed { get; private set; }
        public int ApostleQuills { get; private set; }
        public int ApostlePointers { get; private set; }
        public int ApostleLampsLit => _client.Props().Count(p => p.Kind == PropKind.Lamp && p.Lit);
        public bool ApostleNameShown => _apostleName != null && _apostleName.enabled;
        public bool ApostleGuardShown => _apostleGuard != null && _apostleGuard.enabled;
        public bool ApostleCourtStands => _apostleSeal != null && _apostleSeal.enabled;
        public int ApostleFell { get; private set; }

        static Color ApostleTint(string attack) => attack == "white_feathers" || attack == "white_feathers_early" ? ApostleLilac : ApostleViolet;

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

        static float ApostleSwing(ApostlePose blow)
        {
            float swing = 0;
            for (int f = 0; f < FallenApostleArt.StrikeFrame(blow); f++) swing += FallenApostleArt.FrameSeconds(blow, f);
            return swing;
        }

        void AnimateApostle(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            int sector = SectorOf(facing);
            var pose = ApostlePose.Idle;
            int frame = Mathf.FloorToInt(Time.time * 6) % FallenApostleArt.FramesOf(ApostlePose.Idle);
            var windUp = ApostlePose.Idle;
            var blow = ApostlePose.Idle;
            bool known = attack != null && FallenApostleArt.PosesOf(attack.Id, out windUp, out blow);
            float seen = 1;
            var diving = (Pose: ApostlePose.Idle, Frame: -1);
            // Its cuts: from the right, back from the left, down from overhead, and back again (awakened).
            if (known && attack.Id == "triple_slash")
            {
                if (body.BossState == BossState.Telegraph && _apostleCutSince != body.BossSince)
                {
                    _apostleCut = body.BossAgain ? _apostleCut + 1 : 0;
                    _apostleCutSince = body.BossSince;
                }
                if (_apostleCut == 1 || _apostleCut == 3) (windUp, blow) = (ApostlePose.SlashBackAim, ApostlePose.SlashBack);
                else if (_apostleCut == 2) (windUp, blow) = (ApostlePose.SlashDownAim, ApostlePose.SlashDown);
            }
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
                frame = there ? FallenApostleArt.FrameAt(pose, share) : 0;
                body.EnterFrame = there ? frame : -1;
                seen = there ? Mathf.Clamp01(share * 12) : 0;
            }
            else if (body.BossState == BossState.Roar)
            {
                pose = ApostlePose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < FallenApostleArt.RoarFrom ? rise : FallenApostleArt.RoarFrom + Mathf.FloorToInt(Time.time * 10) % (FallenApostleArt.FramesOf(pose) - FallenApostleArt.RoarFrom);
            }
            else if (body.BossState == BossState.Charge && known)
            {
                pose = blow;
                frame = Mathf.Max(0, FallenApostleArt.StrikeFrame(blow));
            }
            else if (moving && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                pose = ApostlePose.Walk;
                frame = Mathf.FloorToInt(body.Walked * 6) % FallenApostleArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Announce && known)
            {
                // Its finisher named: it gathers itself, and holds there.
                pose = windUp;
                frame = FallenApostleArt.FrameAt(pose, Mathf.Clamp01(since / World.AnnounceSeconds));
            }
            else if (body.BossState == BossState.Telegraph && known && attack.Shape == AttackShape.Guard)
            {
                pose = ApostlePose.GuardStance;
                frame = FallenApostleArt.FrameAt(pose, Mathf.Clamp01(since / TelegraphOf(body, attack)));
            }
            else if (body.BossState == BossState.Telegraph && known && attack.Shape == AttackShape.Skyfall)
            {
                // Up into the night at once; down again with the last of the feathers, onto its mark.
                pose = ApostlePose.SkyUp;
                int f = ApostleFrameFrom(pose, 0, since);
                frame = f < 0 ? FallenApostleArt.FramesOf(pose) - 1 : f;
                if (f < 0) seen = 0;
                float left = TelegraphOf(body, attack) - since, swing = ApostleSwing(ApostlePose.SkyDive);
                if (_apostleLanding.HasValue && left < swing) diving = (ApostlePose.SkyDive, Mathf.Clamp(ApostleFrameFrom(ApostlePose.SkyDive, 0, swing - left), 0, Mathf.Max(0, FallenApostleArt.StrikeFrame(ApostlePose.SkyDive) - 1)));
            }
            else if (body.BossState == BossState.Telegraph && known && attack.Shape == AttackShape.Leap)
            {
                float telegraph = TelegraphOf(body, attack), progress = Mathf.Clamp01(since / telegraph);
                if (progress < ApostleSpring)
                {
                    pose = windUp;
                    frame = FallenApostleArt.FrameAt(pose, progress / ApostleSpring);
                }
                else
                {
                    pose = ApostlePose.LeapAir;
                    frame = Mathf.FloorToInt(Time.time * 14) % FallenApostleArt.FramesOf(pose);
                    seen = Mathf.Clamp01(1 - (progress - ApostleSpring - 0.12f) * 7);
                }
                float left = telegraph - since, swing = ApostleSwing(blow);
                if (_apostleLanding.HasValue && left < swing) diving = (blow, Mathf.Clamp(ApostleFrameFrom(blow, 0, swing - left), 0, Mathf.Max(0, FallenApostleArt.StrikeFrame(blow) - 1)));
            }
            else if (body.BossState == BossState.Telegraph && known)
            {
                // Wound up over most of the warning; the swing itself starts so that its strike falls on the landing.
                float telegraph = TelegraphOf(body, attack);
                int strike = Mathf.Max(0, FallenApostleArt.StrikeFrame(blow));
                float wound = 1 - Mathf.Min(0.5f, ApostleSwing(blow) / telegraph);
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / telegraph);
                if (progress < wound)
                {
                    pose = windUp;
                    frame = FallenApostleArt.FrameAt(pose, progress / wound);
                }
                else
                {
                    pose = blow;
                    int f = ApostleFrameFrom(blow, 0, (progress - wound) * telegraph);
                    frame = Mathf.Clamp(f < 0 ? strike - 1 : f, 0, Mathf.Max(0, strike - 1));
                }
            }
            else if (body.BossState == BossState.Recover && known)
            {
                // Struck from the front it opens with the answer; left alone it stands spent.
                bool open = attack.Shape == AttackShape.Guard && !body.Countered;
                var after = attack.Shape == AttackShape.Guard ? ApostlePose.GuardParry : attack.Shape == AttackShape.Skyfall ? ApostlePose.SkyDive : blow;
                int f = open ? -1 : ApostleFrameFrom(after, Mathf.Max(0, FallenApostleArt.StrikeFrame(after)), since);
                if (f >= 0) (pose, frame) = (after, f);
                else if (open || attack.Warning == AttackWarning.Strong)
                {
                    pose = ApostlePose.Spent;
                    frame = Mathf.FloorToInt(Time.time * 5) % FallenApostleArt.FramesOf(pose);
                }
                // The snapshot that says it has landed may still draw it on its way there.
                if (_apostleLanding is Vector3 mark && since < 0.35f && (body.Position - mark).sqrMagnitude > 0.1f)
                {
                    diving = (pose, frame);
                    seen = 0;
                }
            }
            else if (body.BossState == BossState.Stun || body.BossState == BossState.Spent)
            {
                pose = ApostlePose.Spent;
                frame = Mathf.FloorToInt(Time.time * 5) % FallenApostleArt.FramesOf(pose);
            }

            if (!dead) _apostleFaced[body.EntityId] = sector;
            var (view, turned) = BossSectors[sector];
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            ShowDiver(diving.Pose, diving.Frame, view, turned, phase);
            if (seen < 1 && !dead)
            {
                body.Shape.color = Faded(body.Shape.color, seen);
                body.Glow.color = Faded(body.Glow.color, body.Glow.color.a * seen);
                if (seen <= 0) body.Shadow.enabled = false;
            }
            int code = 1800000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            // The blade cutting the air as the blow begins.
            if (frame == 0 && pose == blow && pose >= ApostlePose.Slash && pose <= ApostlePose.SlashDown)
                Hear(pose == ApostlePose.SlashDown ? Sound.ApostleBladeHeavy : Sound.ApostleBlade, body.Position, 0.85f);
            body.Frame = code;
            var pivot = new Vector2(0.5f, FallenApostleArt.Floor / (float)FallenApostleArt.Height);
            body.Shape.sprite = ApostleSprite(view, pose, frame, phase);
            body.White = () => Sprites.Get($"apostle/{view}/{pose}/{frame}/{phase}/white", () => FallenApostleArt.Draw(view, pose, frame, phase).Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + FallenApostleArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            var joints = FallenApostleArt.JointsOf(view, pose, frame);
            Vector3 At(float x, float y) => new Vector3((turned ? -x : x) / Ppu, y / Ppu, 0);
            _apostleHead = At(joints.HeadX, joints.HeadY);
            _apostleTip = At(joints.TipX, joints.TipY);
            _apostleWingRight = At(joints.WingRightX, joints.WingRightY);
            _apostleWingLeft = At(joints.WingLeftX, joints.WingLeftY);
        }

        static Sprite ApostleSprite(BossView view, ApostlePose pose, int frame, int phase) =>
            Sprites.Get($"apostle/{view}/{pose}/{frame}/{phase}", () => FallenApostleArt.Draw(view, pose, frame, phase), new Vector2(0.5f, FallenApostleArt.Floor / (float)FallenApostleArt.Height));

        // It coming down over its mark, before its body is there.
        void ShowDiver(ApostlePose pose, int frame, BossView view, bool turned, int phase)
        {
            if (frame < 0 || !(_apostleLanding is Vector3 at))
            {
                if (_apostleDiver != null) _apostleDiver.enabled = false;
                return;
            }
            if (_apostleDiver == null) _apostleDiver = Renderer(_root.transform, "Apostle coming down", null, Color.white);
            _apostleDiver.enabled = true;
            _apostleDiver.sprite = ApostleSprite(view, pose, frame, phase);
            _apostleDiver.flipX = turned;
            _apostleDiver.transform.localPosition = at;
            _apostleDiver.sortingOrder = FootOrder(at.y);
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

            // Where it will land: the mark of its leap, or the sky's last.
            if (winding && (attack.Shape == AttackShape.Leap || attack.Shape == AttackShape.Skyfall))
            {
                _apostleLanding = null;
                foreach (var hazard in _client.Hazards())
                    if (hazard.State.Shape == HazardShape.Circle && hazard.State.Warning != AttackWarning.Safe && BlowOf(hazard.State).Boss == ApostleId)
                        _apostleLanding = new Vector3(hazard.State.Position.X, hazard.State.Position.Y, 0);
            }
            else if (body.BossState != BossState.Recover || since > 0.5f) _apostleLanding = null;

            // A feather lets go of its wings now and then; from the last phase white ones too.
            if (awake && body.Shape.color.a > 0.5f && Time.time >= _apostleMoltAt)
            {
                _apostleMoltAt = Time.time + (body.BossPhase >= 3 ? 0.28f : 0.5f);
                var wing = UnityEngine.Random.value < 0.5f ? _apostleWingRight : _apostleWingLeft;
                Molt(feet + wing, 1, 0.5f, body.BossPhase >= 3 && UnityEngine.Random.value < 0.4f);
            }

            GuardWings(body, view, winding && attack.Shape == AttackShape.Guard ? since : -1);

            var now = (body.BossState, attack?.Id);
            if (now != _apostleWas)
            {
                var was = _apostleWas;
                _apostleWas = now;
                if (awake && attack != null && was.Attack == attack.Id && was.State == BossState.Telegraph) ApostleLooses(body, attack);
            }

            // Running along its feathers: itself left behind at every stride.
            if (body.BossState == BossState.Charge && Time.time >= _apostleGhostAt)
            {
                _apostleGhostAt = Time.time + 0.045f;
                KyleGhost(body, body.Shape.transform.position - _root.transform.position, Faded(attack?.Id == "wing_charge" ? ApostleInk : ApostleViolet, 0.6f), 0.28f);
                if (puff) Chips(feet, Vector3.up, FxRamp.Dust, 2, 12, 140);
            }

            if (!winding) return;
            if (_apostleCued != body.BossSince)
            {
                _apostleCued = body.BossSince;
                ApostleBegins(body, view, attack);
            }
            switch (attack.Shape)
            {
                case AttackShape.Leap:
                    // The lantern it comes down by blazes up a moment before.
                    if (!_apostleLampLit && (1 - progress) * TelegraphOf(body, attack) <= LampAhead && _apostleLanding is Vector3 mark)
                    {
                        _apostleLampLit = true;
                        PropState? near = null;
                        foreach (var prop in _client.Props())
                            if (prop.Kind == PropKind.Lamp && prop.Lit && (near == null || (At3(prop.Position) - mark).sqrMagnitude < (At3(near.Value.Position) - mark).sqrMagnitude)) near = prop;
                        if (near.HasValue && (At3(near.Value.Position) - mark).magnitude < 3) CatchCourtLamp(At3(near.Value.Position));
                    }
                    break;
                case AttackShape.Judge:
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.012f + 0.045f * progress * progress);
                    if (puff) Chips(feet + _apostleTip, Vector3.up, FxRamp.Violet, 2, 16, 90);
                    break;
                case AttackShape.Skyfall:
                    if (puff && since < 0.4f) Molt(feet + new Vector3(0, 1.4f, 0), 3, 1.6f, false);
                    break;
                default:
                    if (puff && attack.Id == "chase_dash") Chips(feet + _apostleTip, Vector3.up, FxRamp.Violet, 1, 10, 120);
                    break;
            }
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
                    _apostleLampLit = false;
                    Later(ApostleSpring * TelegraphOf(body, attack), () =>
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
                    return;
                case "fallen_rain":
                    Hear(Sound.ApostleRainCharge, feet, 1);
                    _apostleWallHeard = false;
                    _apostleNight = Time.time;
                    _apostleNightFor = TelegraphOf(body, attack) + 0.6f;
                    return;
                case "nameless_judgment":
                    Hear(Sound.ApostleNameCharge, feet, 1);
                    Hear(Sound.ApostleSpeak, feet, 0.8f);
                    _apostleNight = Time.time;
                    _apostleNightFor = TelegraphOf(body, attack) + 0.6f;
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
                case "feather_fan":
                    Hear(Sound.ApostleFeathers, feet, 1);
                    AddFlash(middle, 1.1f, ApostleViolet, FlashKind.Burst);
                    Molt(middle, 4, 1.4f, false);
                    Later(attack.Length / Mathf.Max(1, attack.Speed) * 0.8f, () => Hear(Sound.ApostleQuills, body.Position, 0.8f));
                    return;
                case "feather_ring":
                    Hear(Sound.ApostleFeathers, feet, 1);
                    AddFlash(feet, 2.2f, ApostleViolet, FlashKind.Ring);
                    Molt(middle, 6, 1.8f, false);
                    return;
                case "white_feathers":
                case "white_feathers_early":
                    Hear(Sound.ApostleFeathers, feet, 0.8f);
                    AddFlash(middle, 1.3f, ApostleLilac, FlashKind.Sparkles);
                    Molt(middle, 6, 1.6f, true);
                    return;
                case "chase_dash":
                case "wing_charge":
                    Hear(Sound.ApostleRush, feet, 1);
                    AddFlash(feet, 1.3f, ApostleViolet, FlashKind.Ring);
                    Chips(feet, Vector3.up, FxRamp.Dust, 7, 22, 160);
                    return;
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

        static Sprite PlumeSprite(int length, bool pale) => Sprites.Centered($"fx/apostleplume/{length}/{pale}", () => FallenApostleArt.Plume(length, pale));

        // ---- The guard: the arc its shut wings hold, faint as they close and bright once nothing passes ----

        void GuardWings(Body body, EntityView view, float since)
        {
            bool on = since >= 0;
            if (!on)
            {
                if (_apostleGuard != null) _apostleGuard.enabled = _apostleGuardRim.enabled = false;
                return;
            }
            if (_apostleGuard == null)
            {
                _apostleGuard = Renderer(_root.transform, "Apostle's guard", null, Color.clear);
                _apostleGuardRim = Renderer(_root.transform, "Apostle's guard", null, Color.clear);
                _apostleGuard.sortingOrder = 19498;
                _apostleGuardRim.sortingOrder = 19499;
            }
            int degrees = Mathf.Clamp(Mathf.RoundToInt(body.BossAttack.Angle / 10f) * 10, 30, 340);
            int near = Mathf.RoundToInt(1.35f * Ppu), far = near + 4;
            float shut = Mathf.Clamp01(since / World.GuardRaise);
            float struck = body.Countered ? Mathf.Clamp01(1 - (Time.time - body.CueAt) / 0.25f) : 0;
            void Lay(SpriteRenderer arc, int radius, Color color)
            {
                arc.enabled = true;
                arc.sprite = Sprites.Centered($"fx/slasharc/{radius}/{degrees}", () => EffectArt.SlashArc(radius, degrees));
                arc.transform.localPosition = body.Position + new Vector3(0, 0.5f, 0);
                arc.transform.localRotation = Quaternion.Euler(0, 0, view.Facing.Angle * Mathf.Rad2Deg);
                arc.transform.localScale = Vector3.one * (1 + 0.12f * struck);
                arc.color = color;
            }
            bool closed = shut >= 1;
            float pulse = Settings.ReduceMotion ? 0 : 0.12f * Mathf.Sin(Time.time * 9);
            Lay(_apostleGuard, near, Faded(Color.Lerp(ApostleViolet, Color.white, struck), closed ? 0.8f + pulse : 0.3f * shut));
            Lay(_apostleGuardRim, far, Faded(ApostleLilac, closed ? 0.45f - pulse + 0.5f * struck : 0.15f * shut));
        }

        // ---- What the host tells of it: a cut made elsewhere, a blow turned aside, a lantern put out ----

        bool ShowApostleCue(SimEvent e, Body body)
        {
            if (e.Amount != World.CueHop && e.Amount != World.CueParry && e.Amount != World.CueSnuff) return false;
            CuesSeen++;
            var at = At3(e.Position);
            if (e.Amount == World.CueSnuff)
            {
                ApostleSnuffed++;
                Hear(Sound.ApostleSnuff, at, 1);
                Chips(at + new Vector3(0, 0.9f, 0), Vector3.up, FxRamp.Smoke, 9, 24, 70);
                AddFlash(at + new Vector3(0, 0.8f, 0), 1.1f, ApostleViolet, FlashKind.Vortex);
                return true;
            }
            if (body == null) return true;
            if (e.Amount == World.CueHop)
            {
                KyleGhost(body, at + new Vector3(0, -body.Feet, 0), Faded(ApostleViolet, 0.75f), 0.4f);
                KyleLine(at + new Vector3(0, 0.6f, 0), body.Position + new Vector3(0, 0.6f, 0), 0.7f, ApostleViolet);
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
                _floating.Add(new Floating { Position = body.Position + new Vector3(0, 3.4f, 0), Text = "막음! 뒤로 돌아가세요", Color = ApostleLilac, Big = true });
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.05f);
            }
            return true;
        }

        // A lantern of the court catching: its flame leaps up.
        void CatchCourtLamp(Vector3 at)
        {
            Hear(Sound.ApostleLamp, at, 0.9f);
            var flame = at + new Vector3(0, 1.1f, 0);
            AddFlash(flame, 1.3f, ApostleLilac, FlashKind.Burst);
            AddFlash(at, 1.9f, ApostleViolet, FlashKind.Ring);
            Chips(flame, Vector3.up, FxRamp.Violet, 7, 28, 60);
            _blastLights.Add((new Vec2(at.x, at.y), 5, FallenApostleArt.Lilac, Time.time));
        }

        // Dark still while it comes in: each lantern waits for its turn.
        readonly HashSet<int> _apostleUnlit = new HashSet<int>();
        bool AwaitsApostle(PropState prop) => _apostleUnlit.Contains(prop.Id);

        // ---- Its blows landing ----

        bool ApostleLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != ApostleId) return false;
            // The lane between the walls and the light of a lantern are not blows, nor is a lantern somebody kept.
            if (hazard.Warning == AttackWarning.Safe || id == "snuff_lamp") return true;
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction);
            void Jolt(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            void Plain(FxRamp ramp, float strength = 1) => BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false, strength: strength);
            switch (id)
            {
                // The feathers hurt, not the way they go; and the run is itself (ApostleLooses).
                case "feather_fan":
                case "feather_ring":
                case "white_feathers":
                case "white_feathers_early":
                case "chase_dash":
                case "wing_charge":
                case "wing_guard":
                    return true;
                case "triple_slash":
                {
                    bool heavy = _apostleCut >= 2;
                    Plain(FxRamp.Violet);
                    KyleArc(at, along, hazard.Size * 0.95f, hazard.Width, heavy ? 1.3f : 1, heavy ? ApostleLilac : ApostleViolet);
                    Molt(at + along * 2, 2, 1, false);
                    Hear(Sound.Hit, at + along * 2, 0.5f);
                    Jolt(heavy ? 0.16f : 0.1f);
                    return true;
                }
                case "lamp_descend":
                    BlastLanded(hazard, FxRamp.Violet, chunks: true);
                    Shockwave(at, hazard.Size * 1.2f, ApostleLilac, bold: true);
                    AddFlash(at, hazard.Size, ApostleViolet, FlashKind.Burst);
                    Molt(at + new Vector3(0, 0.8f, 0), 7, 2, false);
                    Hear(Sound.ApostleLand, at, 1);
                    Jolt(0.26f, 0.05f);
                    return true;
                case "feather_rain":
                {
                    float far = Mathf.Min(hazard.Size, 60);
                    Plain(FxRamp.Violet);
                    KyleLine(at, at + along * far, 1.1f, ApostleViolet);
                    Hear(Sound.ApostleWall, NearestOn(at, along, far), 0.9f);
                    Jolt(0.14f);
                    return true;
                }
                case "fallen_rain" when hazard.Shape == HazardShape.Line:
                    // Two halves with the lane between them: one wall, one sound.
                    Plain(FxRamp.Violet, 0.8f);
                    if (_apostleWallHeard)
                    {
                        _apostleWallHeard = false;
                        return true;
                    }
                    _apostleWallHeard = true;
                    Later(0.1f, () => _apostleWallHeard = false);
                    ApostleWalls++;
                    Hear(Sound.ApostleWall, new Vector3(_client.Position.X, _client.Position.Y, 0), 1);
                    Jolt(0.2f, 0.03f);
                    return true;
                case "fallen_rain":
                    BlastLanded(hazard, FxRamp.Violet, chunks: true);
                    Shockwave(at, hazard.Size * 1.6f, ApostleLilac, bold: true);
                    Hear(Sound.ApostleRainRelease, at, 1);
                    Hear(Sound.ApostleLand, at, 0.9f);
                    Molt(at + new Vector3(0, 1, 0), 12, 2.6f, false);
                    Jolt(0.5f, 0.1f);
                    return true;
                case "nameless_judgment":
                    Plain(FxRamp.Violet, 0.7f);
                    ScreenFlash(new Color(0.86f, 0.76f, 1f, 0.42f), 0.3f);
                    Hear(Sound.ApostleNameRelease, at, 1);
                    Jolt(0.6f, 0.12f);
                    _apostleNameGone = Time.time;
                    return true;
            }
            return false;
        }

        // The spot of a line nearest the player, for its sound.
        Vector3 NearestOn(Vector3 from, Vector3 along, float length)
        {
            var player = new Vector3(_client.Position.X, _client.Position.Y, 0);
            return from + along * Mathf.Clamp(Vector3.Dot(player - from, along), 0, length);
        }

        // ---- Feathers in the floor: the fan's (what its sword runs along), and those the sky drops ----

        // One of its own, stuck where its flight ended: upright, leaning the way it flew, lit while its sword aims.
        bool StandQuill(ProjectileView projectile, SpriteRenderer renderer)
        {
            if (projectile.Look != ShotLook.Quill) return false;
            if (_enemyShots.TryGetValue(projectile.Id, out var shot)) shot.Quill = true;
            float across = projectile.Velocity.LengthSquared > 1e-9f ? projectile.Velocity.Normalized.X : 0;
            int lean = Mathf.Clamp(Mathf.RoundToInt(across * 2), -2, 2);
            var boss = ActiveBoss;
            bool lit = boss is EntityView view && view.BossAttack?.Id == "chase_dash" && (view.BossState == BossState.Telegraph || view.BossState == BossState.Charge);
            renderer.sprite = StandingSprite(lean, false, lit);
            renderer.transform.localRotation = Quaternion.identity;
            renderer.transform.localScale = Vector3.one;
            renderer.color = Color.white;
            renderer.sortingOrder = FootOrder(projectile.Position.Y);
            ApostleQuills++;
            return true;
        }

        static Sprite StandingSprite(int lean, bool pale, bool lit) => Sprites.Get($"fx/apostlequill/{lean}/{pale}/{lit}", () => FallenApostleArt.Standing(lean, pale, lit), new Vector2(0.5f, 2.5f / FallenApostleArt.StandingHeight));

        sealed class SkyPlume
        {
            public SpriteRenderer Renderer;
            public Vector3 At;
            public float Since;
            public int Lean;
            public bool Down;
        }

        readonly List<SkyPlume> _skyPlumes = new List<SkyPlume>();
        readonly HashSet<int> _skyWalls = new HashSet<int>();

        // A wall about to come down: its feathers already on their way, to be in the floor as it lands.
        void DropPlumes()
        {
            var seen = new HashSet<int>();
            foreach (var hazard in _client.Hazards())
            {
                var line = hazard.State;
                if (line.Shape != HazardShape.Line || line.Warning == AttackWarning.Safe) continue;
                var (boss, id) = BlowOf(line);
                if (boss != ApostleId || id != "feather_rain" && id != "fallen_rain") continue;
                seen.Add(line.Id);
                if (line.TicksLeft / (float)World.TicksPerSecond > PlumeFalls || !_skyWalls.Add(line.Id)) continue;
                var from = At3(line.Position);
                var along = At3(line.Direction);
                var across = new Vector3(-along.y, along.x, 0);
                var player = new Vector3(_client.Position.X, _client.Position.Y, 0);
                float middle = Vector3.Dot(player - from, along);
                // A band as wide as half the court gets rows; the narrow ones a single row. Only what may be on the screen.
                float step = line.Width > 3 ? 1.7f : 0.95f;
                int rows = Mathf.Clamp(Mathf.RoundToInt(line.Width / 1.7f), 1, 5);
                float side = Vector3.Dot(player - from, across);
                for (float d = Mathf.Max(0, middle - 9); d < Mathf.Min(line.Size, middle + 9); d += step)
                    for (int r = 0; r < rows; r++)
                    {
                        if (_skyPlumes.Count >= MostPlumes) return;
                        // The nearest rows of a wide band, counted from its edge toward the player.
                        float edge = side > 0 ? line.Width / 2 : -line.Width / 2;
                        float off = rows == 1 ? UnityEngine.Random.Range(-0.3f, 0.3f) * line.Width : edge - Mathf.Sign(edge) * (0.6f + r * 1.7f + UnityEngine.Random.Range(-0.4f, 0.4f));
                        var at = from + along * (d + UnityEngine.Random.Range(-0.35f, 0.35f)) + across * off;
                        if (_client.Map.IsSolid(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y))) continue;
                        var plume = Renderer(_root.transform, "Falling feather", PlumeSprite(15, false), Color.white);
                        plume.transform.localRotation = Quaternion.Euler(0, 0, -90);
                        plume.sortingOrder = 19400;
                        _skyPlumes.Add(new SkyPlume { Renderer = plume, At = at, Since = Time.time + UnityEngine.Random.Range(-0.04f, 0.04f), Lean = UnityEngine.Random.Range(-1, 2) });
                    }
            }
            _skyWalls.RemoveWhere(id => !seen.Contains(id));
        }

        void UpdatePlumes()
        {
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
                    plume.Renderer.sprite = StandingSprite(plume.Lean, false, false);
                    plume.Renderer.transform.localRotation = Quaternion.identity;
                    plume.Renderer.transform.localPosition = plume.At;
                    plume.Renderer.sortingOrder = FootOrder(plume.At.y);
                }
                float gone = (age - PlumeFalls - PlumeStands) / 0.3f;
                plume.Renderer.color = Faded(Color.white, 1 - Mathf.Clamp01(gone));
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

        // ---- The end: down on its knees, its wings about it, and gone in white feathers ----

        const float ApostleLies = 0.9f;

        void ApostleFalls(int id, Vector3 at)
        {
            var (view, turned) = BossSectors[_apostleFaced.TryGetValue(id, out int sector) ? sector : 6];
            _apostleFaced.Remove(id);
            if (_apostleDiver != null) _apostleDiver.enabled = false;
            GuardWings(null, default, -1);
            var renderer = Renderer(_root.transform, "Apostle, falling", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Apostle = true });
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
            if (frame == fall.Frame) return true;
            bool Reached(int f) => fall.Frame < f && frame >= f;
            // On its knees; then it goes to white, and the white to feathers.
            if (Reached(FallenApostleArt.DeathKneels))
            {
                Hear(Sound.Thump, at, 0.6f);
                Chips(at, Vector3.up, FxRamp.Dust, 6, 16, 160);
            }
            if (Reached(FallenApostleArt.DeathWhitens)) AddFlash(at + new Vector3(0, 1, 0), 1.8f, ApostleLilac, FlashKind.Sparkles);
            if (Reached(FallenApostleArt.DeathGone))
            {
                AddFlash(at + new Vector3(0, 1, 0), 2.6f, Color.white, FlashKind.Burst);
                Molt(at + new Vector3(0, 1.1f, 0), 16, 2.4f, true);
                Molt(at + new Vector3(0, 1.1f, 0), 6, 2, false);
            }
            fall.Frame = frame;
            fall.Renderer.sprite = ApostleSprite(fall.View, ApostlePose.Death, frame, 1);
            return true;
        }

        // ---- The court: the temple's seal in the floor, the door it keeps, a violet night over it, and the name ----

        const float ApostleSkyGlow = 0.4f;
        static readonly Rgba ApostleSkyTint = Rgba.Hex("#8C78D8").Scale(0.55f);
        DungeonInstance _apostleCourt;
        SpriteRenderer _apostleSeal, _apostleDoor, _apostleName, _apostleSky;
        Vector3 _apostleMiddle;
        float _apostleNight = -1, _apostleNightFor, _apostleNameGone = -10, _apostleDark;
        int _apostleNameFrame;

        bool UnderApostleSky(int x, int y) => _apostleCourt != null && _client.Map.InPocket(TileMap.Center(x, y));

        void DrawApostleCourt()
        {
            ApostleQuills = 0;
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
            DrawApostleNight();
            DrawApostleName();
        }

        // The way to a lantern being put out, beside the player: the yard is wider than the screen, so the lantern may be
        // out of sight or under a panel. Gone once the player stands in its circle, where they keep it.
        readonly List<SpriteRenderer> _lampPointers = new List<SpriteRenderer>();
        void PointToLamps()
        {
            ApostlePointers = 0;
            foreach (var hazard in _client.Hazards())
            {
                var mark = hazard.State;
                if (_client.IsDead || mark.Shape != HazardShape.Share || BlowOf(mark) != (ApostleId, "snuff_lamp")) continue;
                var way = At3(mark.Position) - At3(_client.Position);
                if (way.magnitude <= mark.Size) continue;
                if (ApostlePointers == _lampPointers.Count)
                {
                    var made = Renderer(_root.transform, "The way to the lantern", null, Color.white);
                    made.sortingOrder = DarkOrder + 7;
                    _lampPointers.Add(made);
                }
                var pointer = _lampPointers[ApostlePointers++];
                int turn = (Mathf.RoundToInt(Mathf.Atan2(way.y, way.x) / (2 * Mathf.PI) * FallenApostleArt.PointerTurns) + FallenApostleArt.PointerTurns) % FallenApostleArt.PointerTurns;
                pointer.enabled = true;
                pointer.sprite = Sprites.Centered($"fx/lamppointer/{turn}", () => FallenApostleArt.LampPointer(turn));
                float beat = Mathf.Repeat(Time.time * 2.5f, 1);
                pointer.transform.localPosition = _self.Position + new Vector3(0, 0.4f, 0) + way.normalized * (1.7f + 0.3f * beat);
            }
            for (int i = ApostlePointers; i < _lampPointers.Count; i++) _lampPointers[i].enabled = false;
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

        // The night closing in while a finisher gathers.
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

        // The erased name: written over the court stroke by stroke as the judgment gathers, then broken and gone.
        void DrawApostleName()
        {
            float progress = -1;
            var at = _apostleMiddle;
            foreach (var hazard in _client.Hazards())
            {
                var mark = hazard.State;
                if (mark.Shape != HazardShape.Circle || mark.Warning == AttackWarning.Safe || BlowOf(mark) != (ApostleId, "nameless_judgment")) continue;
                progress = 1 - mark.TicksLeft / (float)Mathf.Max(1, mark.Duration);
                at = At3(mark.Position);
            }
            float gone = Mathf.Clamp01((Time.time - _apostleNameGone) / 0.7f);
            if (progress < 0 && gone >= 1)
            {
                if (_apostleName != null) _apostleName.enabled = false;
                return;
            }
            if (_apostleName == null)
            {
                _apostleName = Renderer(_root.transform, "The erased name", null, Color.white);
                _apostleName.sortingOrder = 40;
            }
            if (progress >= 0)
            {
                _apostleNameFrame = Mathf.Clamp(Mathf.FloorToInt(progress * 1.12f * FallenApostleArt.NameFrames), 0, FallenApostleArt.NameFrames - 1);
                _apostleName.transform.localPosition = at;
            }
            int frame = _apostleNameFrame;
            _apostleName.enabled = true;
            _apostleName.sprite = Sprites.Centered($"fx/apostlename/{frame}", () => FallenApostleArt.Name(frame));
            _apostleName.color = Faded(Color.white, progress >= 0 ? 0.95f : 1 - gone);
        }
    }
}
