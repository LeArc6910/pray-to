using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The old demon king (EB5, Docs/Bosses.md 옛 마왕): the shadow the last demon king left on the throne, grown to
    // the man it was, in a dream of his hall. A shadow three times his length lies at his feet and moves by itself; he
    // glides and carries nothing. Black fire, a sweep of the hand, spears out of the shadows, and what the fighters did
    // themselves: their own shadow a second and a half behind them, their last ten seconds walked again. The hall falls
    // with him: a corridor over a sky without stars, then a ring of mirrors. The rules are World.OldDemonKing.cs, the
    // pictures OldDemonKingArt. ----
    sealed partial class WorldView
    {
        const string DemonKingId = "old_demon_king";
        // The entrance's frames where he begins to grow, where his colours come and where the crown takes fire.
        const int DemonGrows = 8, DemonColours = 24, DemonCrowned = 35;
        // How long his fall is shown, and from which frame he comes apart.
        const float DemonFallSeconds = 4.6f;
        const int DemonUnravels = 29;
        // A mark on the floor's own order: under the bodies, over the ground (DrawGroundMark).
        const int DemonFloorOrder = 31;

        static readonly Color DemonViolet = new Color(0.62f, 0.36f, 0.98f);
        static readonly Color DemonPale = new Color(0.90f, 0.82f, 1f);
        static readonly Color DemonLamp = new Color(1f, 0.86f, 0.46f);
        static readonly Color DemonShadeColor = new Color(0.10f, 0.05f, 0.16f, 0.9f);

        readonly Dictionary<int, int> _demonFaced = new Dictionary<int, int>();
        // Lights of the hall this frame (the braziers, a memory lit, the lantern), added to the light map.
        readonly List<LightSource> _demonLights = new List<LightSource>();
        float _demonCued = -1;
        int _demonLances;

        // For the playtests.
        public int DemonBlowsShown { get; private set; }
        public int DemonLancesStood { get; private set; }
        public int DemonShadesDrawn { get; private set; }
        public int DemonMemoriesLit { get; private set; }
        public int DemonLouHeals { get; private set; }
        public int DemonHallFalls { get; private set; }
        public int DemonFallen { get; private set; }
        public int DemonMirrorsBroken { get; private set; }
        public int DemonSkyTiles => Mathf.Max(0, _dreamTiles);
        public bool DemonLanternShown => _demonLantern != null && _demonLantern.enabled;
        public float DemonNightShown { get; private set; }

        static int DemonBlowFrame(DemonKingPose blow, int from, float since)
        {
            int frames = OldDemonKingArt.FramesOf(blow);
            for (int f = from; f < frames; f++)
            {
                since -= OldDemonKingArt.FrameSeconds(blow, f);
                if (since < 0) return f;
            }
            return -1;
        }

        static int DemonLoop(DemonKingPose pose, float rate) => Mathf.FloorToInt(Time.time * rate) % OldDemonKingArt.FramesOf(pose);

        void AnimateDemonKing(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            int sector = SectorOf(facing);
            var pose = DemonKingPose.Idle;
            int frame = DemonLoop(pose, 6);
            var windUp = DemonKingPose.Idle;
            var blow = DemonKingPose.Idle;
            bool known = attack != null && OldDemonKingArt.PosesOf(attack.Id, out windUp, out blow);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                if (body.BossState == BossState.Dormant)
                {
                    pose = DemonKingPose.Asleep;
                    frame = DemonLoop(pose, 4);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = DemonKingPose.Enter;
                    frame = OldDemonKingArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            else if (body.BossState == BossState.Roar)
            {
                pose = DemonKingPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < OldDemonKingArt.RoarFrom ? rise : OldDemonKingArt.RoarFrom + Mathf.FloorToInt(Time.time * 10) % (OldDemonKingArt.FramesOf(pose) - OldDemonKingArt.RoarFrom);
            }
            else if (moving && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                pose = DemonKingPose.Glide;
                frame = Mathf.FloorToInt(body.Walked * 6) % OldDemonKingArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Telegraph && known)
            {
                // The sign over most of the warning; the swing itself starts so that its strike falls on the landing.
                float telegraph = TelegraphOf(body, attack);
                int strike = Mathf.Max(0, OldDemonKingArt.StrikeFrame(blow));
                float swing = 0;
                for (int f = 0; f < strike; f++) swing += OldDemonKingArt.FrameSeconds(blow, f);
                float wound = 1 - Mathf.Min(0.5f, swing / telegraph);
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / telegraph);
                if (progress < wound)
                {
                    pose = windUp;
                    frame = OldDemonKingArt.FrameAt(pose, progress / wound);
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
                // Through a finisher his hands stay up, and come down again with each of its beats.
                bool finisher = SceneNow?.Boss == DemonKingId;
                float struck = finisher ? Mathf.Min(since, Time.time - _demonStruck) : since;
                int f = DemonBlowFrame(blow, Mathf.Max(0, OldDemonKingArt.StrikeFrame(blow)), struck);
                if (f >= 0 && (!finisher || struck < 0.5f)) (pose, frame) = (blow, f);
                else if (finisher) (pose, frame) = (windUp, OldDemonKingArt.FramesOf(windUp) - 1 - DemonLoop(DemonKingPose.Idle, 5) % 3);
                else if (attack.Id == "dawn")
                {
                    // The morning in his eyes: as long as he is open.
                    pose = DemonKingPose.Dazzled;
                    frame = DemonLoop(pose, 5);
                }
            }
            else if (body.BossState == BossState.Stun && Time.time - _demonBroke < 8)
            {
                // A finisher of his got through: down on his knees with the crown and both fires out.
                pose = DemonKingPose.Broken;
                int f = Mathf.FloorToInt(since / OldDemonKingArt.BrokenSeconds), rest = OldDemonKingArt.FramesOf(pose) - OldDemonKingArt.BrokenFall;
                frame = f < OldDemonKingArt.BrokenFall ? f : OldDemonKingArt.BrokenFall + (f - OldDemonKingArt.BrokenFall) / 2 % rest;
            }
            else if (body.BossState == BossState.Stun)
            {
                pose = DemonKingPose.Dazzled;
                frame = DemonLoop(pose, 5);
            }

            if (!dead) _demonFaced[body.EntityId] = sector;
            var (view, turned) = BossSectors[sector];
            int code = 1600000 + (((int)pose * 8 + (int)view) * 64 + frame) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            body.Frame = code;
            string key = $"demonking/{view}/{pose}/{frame}";
            System.Func<PixelImage> draw = () => OldDemonKingArt.Draw(view, pose, frame);
            var pivot = new Vector2(0.5f, OldDemonKingArt.Floor / (float)OldDemonKingArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + OldDemonKingArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            var joints = OldDemonKingArt.JointsOf(view, pose, frame);
            _demonHead = new Vector3((turned ? -joints.HeadX : joints.HeadX) / Ppu, joints.HeadY / Ppu, 0);
            _demonHand = new Vector3((turned ? -joints.RightX : joints.RightX) / Ppu, joints.RightY / Ppu, 0);
        }

        // His head and the hand he strikes with, from his feet.
        Vector3 _demonHead, _demonHand;

        Body DemonKingBody()
        {
            foreach (var body in _others.Values)
                if (body.Kind == BodyKind.Boss && body.Id == DemonKingId) return body;
            return null;
        }

        // ---- While he winds up ----

        void DemonExtras(Body body, EntityView view)
        {
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.12f;
            var feet = body.Position;
            var attack = body.BossAttack;
            bool awake = !view.IsDead && body.BossState != BossState.Dormant;
            bool winding = body.BossState == BossState.Telegraph && attack != null && !view.IsDead;
            float progress = winding ? Mathf.Clamp01((Time.time - body.BossSince) / TelegraphOf(body, attack)) : 0;
            DemonLongShadow(body, awake, view.Facing);
            // He comes apart into smoke where he is struck, and closes again.
            if (puff && awake && body.FlashTime > 0) Chips(feet + new Vector3(0, 2, 0), Vector3.up, FxRamp.Smoke, 3, 14, 200);
            if (puff && awake && body.BossPhase >= 3) Chips(feet + _demonHead + new Vector3(0, 0.5f, 0), Vector3.up, FxRamp.Blackfire, 1, 10, 60);
            if (body.BossState == BossState.Recover && attack?.Id == "spiral" && _demonCued != body.BossSince)
            {
                _demonCued = body.BossSince;
                Hear(Sound.DemonSpiral, feet, 1);
                AddFlash(feet + _demonHand, 0.8f, DemonViolet, FlashKind.Impact);
            }
            if (!winding) return;
            if (_demonCued != body.BossSince)
            {
                _demonCued = body.BossSince;
                DemonBegins(view, attack, feet);
            }
            bool finisher = attack.Id == "mirror_crown" || attack.Id == "dawn";
            if (finisher && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.015f + 0.05f * progress * progress);
            if (puff && !finisher && attack.Id != "lou_face") Chips(feet + _demonHand, Vector3.up, FxRamp.Blackfire, 1, 10, 120);
        }

        void DemonBegins(EntityView view, BossAttack attack, Vector3 feet)
        {
            switch (attack.Id)
            {
                case "black_fire":
                    Hear(Sound.DemonFireAim, feet, 0.9f);
                    return;
                case "gesture":
                    AddFlash(feet + _demonHand, 0.6f, DemonViolet, FlashKind.Impact);
                    return;
                case "echo_tide":
                    // The night draws in to his hand before it goes out over the hall.
                    AddFlash(feet + _demonHand, 1.4f, DemonViolet, FlashKind.Impact);
                    Hear(Sound.DemonSpiral, feet, 0.8f);
                    return;
                case "spear":
                    Hear(Sound.DemonSpearAim, feet, 0.9f);
                    return;
                case "my_shade":
                    Hear(Sound.DemonShadeRise, feet, 1);
                    return;
                case "mirror_crown":
                    _demonLances = 0;
                    Hear(Sound.DemonCrownCharge, feet, 1);
                    return;
                case "lou_face":
                    Hear(Sound.DemonLou, feet, 1);
                    return;
                case "past_steps":
                    Hear(Sound.DemonStepsAim, feet, 1);
                    return;
                case "dawn":
                    Hear(Sound.DemonNightCharge, feet, 1);
                    ShowBossWords(view.Boss, "새벽은 오지 않는다.", 0.1f);
                    _demonNight = Time.time;
                    _demonLampAt = null;
                    // Until the last of its beats has landed (World.OldDemonKing.Ultimates.cs), and a little over: the morning
                    // is its place's to begin (DemonDaybreak).
                    _demonNightFor = attack.Telegraph + Mathf.Max(0, attack.Count - 1) * (attack.Spread + (World.NightWaves - 1) * World.NightGap) + World.NightWaves * World.NightGap;
                    foreach (var beat in attack.Beats) _demonNightFor = Mathf.Max(_demonNightFor, beat.LastLands);
                    _demonNightFor += 0.8f;
                    _demonNightFell = -1;
                    _demonNightsFell = 0;
                    _demonMorning = -1;
                    _demonLouSaid = false;
                    return;
            }
        }

        // His shadow: three times his length, crowned, and never quite still. It lies away from the light behind him and
        // reaches out to where he will be before he goes there (World.GlideOver), and he is drawn along it.
        SpriteRenderer _demonLong;
        Vector3 _demonStood;
        float _demonStoodAt, _demonReach, _demonLongAngle = 24;

        void DemonLongShadow(Body body, bool awake, Vec2 facing)
        {
            if (_demonLong == null)
            {
                _demonLong = Renderer(_root.transform, "The old king's shadow", null, Color.clear);
                _demonLong.sortingOrder = DemonFloorOrder - 1;
            }
            _demonLongSeen = Time.time;
            int frame = Mathf.FloorToInt(Time.time * 7) % 8;
            _demonLong.enabled = true;
            _demonLong.sprite = Sprites.Get($"fx/demonlong/{frame}", () => OldDemonKingArt.LongShadow(frame), new Vector2(0.5f, 1));
            _demonLong.transform.localPosition = body.Position;
            float grown = !awake ? 0.25f : body.BossState == BossState.Enter ? Mathf.Lerp(0.25f, 1, Mathf.Clamp01((Time.time - body.BossSince) / Mathf.Max(0.1f, body.EnterSeconds) * 1.6f)) : 1;
            float sway = Settings.ReduceMotion ? 0 : Mathf.Sin(Time.time * 0.9f) * 9;
            bool slid = (body.Position - _demonStood).sqrMagnitude > 1e-5f;
            if (slid || body.BossState != BossState.Approach) _demonStoodAt = Time.time;
            _demonStood = body.Position;
            bool calls = awake && body.BossState == BossState.Approach;
            float reach = calls && !slid ? Mathf.Clamp01((Time.time - _demonStoodAt) / World.GlideShadow) : 0;
            _demonReach = calls && !slid ? Mathf.Max(_demonReach, reach) : Mathf.MoveTowards(_demonReach, 0, Time.deltaTime * (calls ? 1.6f : 4));
            float angle = _demonReach > 0.02f ? facing.Angle * Mathf.Rad2Deg + 90 : 24;
            _demonLongAngle = Mathf.LerpAngle(_demonLongAngle, angle, 1 - Mathf.Exp(-12 * Time.deltaTime));
            _demonLong.transform.localRotation = Quaternion.Euler(0, 0, _demonLongAngle + sway * (1 - _demonReach));
            _demonLong.transform.localScale = new Vector3(grown * (1 - 0.25f * _demonReach), grown * (1 + 0.8f * _demonReach), 1);
            _demonLong.color = new Color(1, 1, 1, awake ? 0.78f : 0.5f);
        }

        float _demonLongSeen;

        // ---- The way in and the way out ----

        void DemonEntrance(Body body, int frame, int last, bool puff)
        {
            bool Reached(int at) => last < at && frame >= at;
            var feet = body.Position;
            if (last < 0) Hear(Sound.DemonEntrance, feet, 1);
            if (Reached(DemonGrows)) AddFlash(feet, 1.4f, DemonViolet, FlashKind.Ring);
            if (Reached(DemonColours)) Chips(feet + new Vector3(0, 1.5f, 0), Vector3.up, FxRamp.Smoke, 12, 30, 200);
            if (Reached(DemonCrowned))
            {
                AddFlash(feet + _demonHead, 1.3f, DemonPale, FlashKind.Impact);
                Chips(feet + _demonHead, Vector3.up, FxRamp.Blackfire, 14, 26, 160);
                Shockwave(feet, 5, DemonViolet, bold: true);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            }
            else if (puff && frame >= DemonGrows && frame < DemonCrowned)
            {
                Chips(feet + new Vector3(Random.Range(-0.8f, 0.8f), 0.2f, 0), Vector3.up, FxRamp.Smoke, 2, 22, 40);
            }
        }

        // The crown goes out, he kneels, and what he was comes apart in threads of dark light that go to the scabbard.
        void DemonFalls(int id, Vector3 at)
        {
            var (view, turned) = BossSectors[_demonFaced.TryGetValue(id, out int s) ? s : 6];
            _demonFaced.Remove(id);
            var renderer = Renderer(_root.transform, "The old king kneeling", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Demon = true });
            Hear(Sound.DemonFall, at, 1);
            DemonFallen++;
        }

        bool UpdateDemonFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            if (age >= DemonFallSeconds)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            int frame = OldDemonKingArt.FrameAt(DemonKingPose.Fall, age / DemonFallSeconds);
            if (frame == fall.Frame) return true;
            int last = fall.Frame;
            fall.Frame = frame;
            var view = fall.View;
            fall.Renderer.sprite = Sprites.Get($"demonking/{view}/Fall/{frame}", () => OldDemonKingArt.Draw(view, DemonKingPose.Fall, frame), new Vector2(0.5f, OldDemonKingArt.Floor / (float)OldDemonKingArt.Height));
            var at = fall.Renderer.transform.localPosition;
            if (last < 8 && frame >= 8) Chips(at + new Vector3(0, 3.6f, 0), Vector3.up, FxRamp.Smoke, 8, 16, 80);
            if (frame >= DemonUnravels)
            {
                Chips(at + new Vector3(0, 1.2f, 0), _self.Position - at, FxRamp.Blackfire, 3, 60, 24);
                if (last < DemonUnravels) _demonWhite = Time.time;
            }
            return true;
        }

        // The child struck in his place: it does her no harm, and he takes the strength of it.
        void DemonLouStruck(Vector3 at)
        {
            DemonLouHeals++;
            AddFlash(at + new Vector3(0, 0.8f, 0), 0.8f, DemonPale, FlashKind.Ring);
            if (Time.time < _demonLouAt) return;
            _demonLouAt = Time.time + 0.4f;
            Hear(Sound.DemonLouHurt, at, 1);
            _floating.Add(new Floating { Position = at + new Vector3(0, 2.4f, 0), Text = "왕이 회복했다", Color = DemonViolet, Big = true });
        }

        float _demonLouAt;

        // ---- Where it landed ----

        bool DemonLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != DemonKingId) return false;
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Blackfire, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Jolt(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            // What comes again across the hall or where it fell is only the likeness of a blow: violet under his own
            // pictures (WorldView.Surge.cs lays what every beat has).
            bool echo = BeatOf(hazard)?.Repeats == true;
            void Blast(FxRamp ramp) => BlastLanded(hazard, echo ? FxRamp.Violet : ramp, sparks: false, chunks: false, light: false, wave: false);
            if (hazard.Warning == AttackWarning.Safe) return true;
            DemonBlowsShown++;
            switch (id)
            {
                case "black_fire":
                    Blast(FxRamp.Blackfire);
                    if (!echo) AddBossFx(BossFx.DemonFire, at, c);
                    Jolt(0.16f);
                    Hear(Sound.DemonFire, at, 0.9f);
                    return true;
                case "gesture":
                    Blast(FxRamp.Shade);
                    if (IsHand(hazard, BeatOf(hazard))) HandSlams(hazard);
                    else AddBossFx(BossFx.DemonTide, at, c);
                    ScarPrints(hazard);
                    Jolt(0.14f);
                    Hear(Sound.DemonGesture, at, 0.9f);
                    return true;
                case "spear":
                    Blast(FxRamp.Shade);
                    AddBossFx(BossFx.DemonSpear, at, c);
                    ScarPrints(hazard);
                    Jolt(0.16f, 0.02f);
                    Hear(Sound.DemonSpear, _self.Position, 0.9f);
                    return true;
                case "spiral":
                    Blast(FxRamp.Shade);
                    if (BeatOf(hazard)?.Id == "heart") AddBossFx(BossFx.DemonTide, at, c);
                    else
                    {
                        c.Count = CurlWay(hazard);
                        AddBossFx(BossFx.DemonCurl, at, c);
                        FireCurls(hazard, c.Count);
                    }
                    Jolt(0.12f);
                    Hear(Sound.DemonFire, at, 0.7f);
                    return true;
                case "echo_tide":
                    Blast(FxRamp.Shade);
                    c.Count = BeatOf(hazard)?.Id == "home" ? 1 : 0;
                    AddBossFx(BossFx.DemonTide, at, c);
                    ScarPrints(hazard);
                    Jolt(0.14f);
                    Hear(hazard.Shape == HazardShape.Line ? Sound.DemonSpear : Sound.DemonGesture, _self.Position, 0.8f);
                    return true;
                case "my_shade":
                    Blast(FxRamp.Smoke);
                    if (hazard.Shape == HazardShape.Line) AddBossFx(BossFx.DemonSpear, at, c);
                    else
                    {
                        c.Width = hazard.Width;
                        AddBossFx(BossFx.DemonShade, at, c);
                    }
                    Hear(Sound.DemonShade, at, 0.8f);
                    return true;
                case "mirror_crown":
                    DemonStrikesAgain();
                    // A half of the hall breaks like a mirror: a burst drawn that wide is only a smear.
                    if (BeatOf(hazard)?.Id is "split" or "other")
                    {
                        HalfBreaks(hazard);
                        Jolt(0.3f, 0.03f);
                        Hear(Sound.DemonLouBreak, at, 1);
                        return true;
                    }
                    Blast(FxRamp.Blackfire);
                    // Two waves fall on a spot: one lance stands for both.
                    if (StandLance(at))
                    {
                        if (_demonLances++ > 0) AddBossFx(BossFx.DemonLance, at, c);
                        Jolt(0.3f, 0.03f);
                        Hear(Sound.DemonLance, at, 1);
                    }
                    return true;
                case "lou_face":
                    Blast(FxRamp.Blackfire);
                    AddBossFx(BossFx.DemonGlass, at, c);
                    Jolt(0.25f);
                    Hear(Sound.DemonLouBreak, at, 1);
                    return true;
                case "past_steps":
                    Blast(FxRamp.Blackfire);
                    AddBossFx(BossFx.DemonFire, at, c);
                    Jolt(0.1f);
                    Hear(Sound.DemonStep, at, 0.8f);
                    return true;
                case "dawn":
                    DemonStrikesAgain();
                    // Black fire along the way someone leapt, and at their heels (boss_beats.csv dawn).
                    if (BeatOf(hazard) != null)
                    {
                        Blast(FxRamp.Blackfire);
                        AddBossFx(BossFx.DemonFire, hazard.Shape == HazardShape.Line ? at + along * hazard.Size * 0.5f : at, c);
                        ScarPrints(hazard);
                        Jolt(0.1f);
                        Hear(Sound.DemonStep, at, 0.8f);
                        return true;
                    }
                    // Their own shadow burns on the light.
                    if (hazard.Size <= World.DreamHalf)
                    {
                        Blast(FxRamp.Blackfire);
                        AddBossFx(BossFx.DemonFire, at, c);
                        Jolt(0.12f);
                        Hear(Sound.DemonStep, at, 0.9f);
                        return true;
                    }
                    // A night comes down over the whole hall in waves: seen and heard once, and a little less dark after it.
                    if (_demonNightFell >= 0 && Time.time - _demonNightFell < 0.9f) return true;
                    _demonNightFell = Time.time;
                    _demonNightsFell++;
                    AddBossFx(BossFx.DemonNight, at, new BossContext { Ramp = FxRamp.Blackfire, Size = World.DreamHalf * Ppu, Width = World.DreamHalf * Ppu, Seed = hazard.Id });
                    Jolt(0.3f, 0.05f);
                    Hear(Sound.DemonNight, at, 0.8f + 0.1f * _demonNightsFell);
                    return true;
            }
            return false;
        }

        // Glass flies up all over the half that broke, where there is floor to break.
        void HalfBreaks(HazardState hazard)
        {
            const int each = 5;
            var foot = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var into = new Vector2(hazard.Direction.X, hazard.Direction.Y);
            var middle = ArenaFocus(hazard.Position);
            float up = World.DreamHalf * 0.8f, wide = _dreamLook == 2 ? World.DreamCorridor * 0.8f : up;
            for (int i = 0; i < each * each; i++)
            {
                int row = i / each;
                var at = middle + new Vector3(((i % each) * 2f / (each - 1) - 1) * wide, (row * 2f / (each - 1) - 1) * up, 0);
                if (Vector2.Dot(at - foot, into) < 0.5f) continue;
                AddBossFx(BossFx.DemonGlass, at, new BossContext { Ramp = FxRamp.Violet, Size = 2.6f * Ppu });
            }
        }

        // ---- The lances of the mirror crown: they stand two seconds where they fell and go to ash. ----

        sealed class Lance
        {
            public SpriteRenderer Renderer;
            public float Since;
            public int Step = -1;
        }

        readonly List<Lance> _lances = new List<Lance>();
        const float LanceStands = 2, LanceAshes = 0.7f;

        bool StandLance(Vector3 at)
        {
            foreach (var standing in _lances)
                if (Time.time - standing.Since < 0.6f && Vector3.Distance(standing.Renderer.transform.localPosition, at) < 0.3f) return false;
            var renderer = Renderer(_root.transform, "Black lance", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            _lances.Add(new Lance { Renderer = renderer, Since = Time.time });
            DemonLancesStood++;
            return true;
        }

        void DrawLances()
        {
            for (int i = _lances.Count - 1; i >= 0; i--)
            {
                var lance = _lances[i];
                float age = Time.time - lance.Since;
                if (age >= LanceStands + LanceAshes)
                {
                    Object.Destroy(lance.Renderer.gameObject);
                    _lances.RemoveAt(i);
                    continue;
                }
                int step = Mathf.Clamp(Mathf.CeilToInt((age - LanceStands) / LanceAshes * 6), 0, 6);
                if (step != lance.Step)
                {
                    if (step == 1)
                    {
                        Hear(Sound.DemonAsh, lance.Renderer.transform.localPosition, 0.5f);
                        Chips(lance.Renderer.transform.localPosition + new Vector3(0, 2, 0), Vector3.up, FxRamp.Smoke, 6, 18, 160);
                    }
                    lance.Step = step;
                    lance.Renderer.sprite = Sprites.Get($"fx/demonlance/{step}", () => OldDemonKingArt.Lance(step / 6f), new Vector2(0.5f, 0));
                }
                // Out of the sky in its first moment.
                float drop = Mathf.Clamp01(1 - age / 0.06f) * 3;
                lance.Renderer.transform.localScale = new Vector3(1, 1 + drop * 0.2f, 1);
            }
        }

        // ---- The hall ----

        // A thing standing in it: on a tile of the floor, or on the wall.
        sealed class HallThing
        {
            public SpriteRenderer Renderer;
            public int Kind, Which, X, Y;
            public string Shown;
        }

        const int HallThrone = 0, HallBrazier = 1, HallGlass = 2, HallMirror = 3, HallCrayon = 4;

        readonly List<HallThing> _hallThings = new List<HallThing>();
        readonly Dictionary<int, (SpriteRenderer Body, SpriteRenderer Pool, SpriteRenderer Smoke, SpriteRenderer Eyes)> _dreamProps = new Dictionary<int, (SpriteRenderer, SpriteRenderer, SpriteRenderer, SpriteRenderer)>();
        readonly HashSet<int> _dreamPropsSeen = new HashSet<int>(), _memoriesLit = new HashSet<int>();
        readonly List<int> _dreamPropsGone = new List<int>();
        readonly List<SpriteRenderer> _crownMarks = new List<SpriteRenderer>(), _firePools = new List<SpriteRenderer>();
        SpriteRenderer _dreamSky, _demonLantern, _demonNightSheet, _demonWhiteSheet;
        Texture2D _dreamPage;
        DungeonInstance _dreamHall;
        Vec2 _dreamMiddle;
        int _dreamTiles = -1, _dreamLook = -1, _mirrorsBroken;
        float _dreamCheckAt;
        Vec2? _demonLampAt;
        // When its last night falls, counted from its start, and when one before that last fell.
        float _demonNightFell = -1, _demonLampLit = 3;
        float _demonNight = -1, _demonNightFor, _demonMorning = -1, _demonWhite = -1;
        bool _demonLouSaid, _demonLocked;

        // Once a frame, before the warnings are drawn.
        void DrawDreamHall()
        {
            _demonLights.Clear();
            DrawLances();
            ClearDreamProps();
            var hall = _client.DungeonHere;
            if (hall?.Gate.Lair?.Id != DemonKingId || hall.Arena == null || hall.Arena.Form != ArenaForm.Dream) hall = null;
            if (hall != _dreamHall)
            {
                _dreamHall = hall;
                _dreamTiles = _dreamLook = -1;
                _dreamCheckAt = 0;
                ClearHall();
                if (_dreamSky != null) _dreamSky.enabled = false;
            }
            if (_demonLong != null && Time.time - _demonLongSeen > 0.1f) _demonLong.enabled = false;
            if (hall != null)
            {
                _dreamMiddle = hall.Arena.Middle;
                if (Time.time >= _dreamCheckAt)
                {
                    _dreamCheckAt = Time.time + 0.25f;
                    LayDream(hall);
                }
                DrawHallThings();
            }
            DrawCrownMarks();
            DrawFirePools(hall != null);
            DrawPrints();
            DrawHands();
            DrawNight();
            DrawWhite();
        }

        void ClearHall()
        {
            foreach (var thing in _hallThings) Object.Destroy(thing.Renderer.gameObject);
            _hallThings.Clear();
        }

        // The sky where the floor has gone, and what still stands: laid again whenever the ground has changed.
        void LayDream(DungeonInstance hall)
        {
            const int reach = OldDemonKingArt.SkyReach, wide = reach * 2 + 1;
            int left = TileMap.Cell(_dreamMiddle.X) - reach, bottom = TileMap.Cell(_dreamMiddle.Y) - reach;
            var open = new bool[wide, wide];
            int tiles = 0;
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                    if (_client.Map.InBounds(left + x, bottom + y) && _client.Map[left + x, bottom + y] == TileType.BrokenPlate)
                    {
                        open[x, y] = true;
                        tiles++;
                    }
            int look = hall.Has(DungeonFlags.LairPhase3) ? 3 : hall.Has(DungeonFlags.LairPhase2) ? 2 : 1;
            if (tiles != _dreamTiles)
            {
                _dreamTiles = tiles;
                var image = OldDemonKingArt.Sky(open);
                if (_dreamSky == null)
                {
                    _dreamPage = Sprites.Page(image.Width, image.Height);
                    _dreamSky = Renderer(_root.transform, "Sky without stars", Sprites.OfPage(_dreamPage), Color.white);
                    _dreamSky.sortingOrder = -42;
                }
                _dreamPage.SetPixels32(Sprites.Pixels(image));
                _dreamPage.Apply(false, false);
                _dreamSky.enabled = true;
                _dreamSky.transform.localPosition = new Vector3(left + wide / 2f, bottom + wide / 2f, 0);
                _dreamLook = -1;
            }
            if (look == _dreamLook) return;
            _dreamLook = look;
            ClearHall();
            int midX = left + reach, midY = bottom + reach;
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                {
                    if (!_client.Map.InBounds(left + x, bottom + y)) continue;
                    var tile = _client.Map[left + x, bottom + y];
                    if (tile == TileType.Throne) StandHall(HallThrone, 0, left + x, bottom + y, new Vector3(left + x + 0.5f, bottom + y - 0.1f, 0));
                    else if (tile == TileType.Lantern) StandHall(HallBrazier, 0, left + x, bottom + y, new Vector3(left + x + 0.5f, bottom + y - 0.1f, 0));
                }
            // The broken windows, on the wall behind the throne: as long as there is a hall below them.
            for (int i = 0; i < 4 && look == 1; i++)
            {
                int x = midX + (i < 2 ? -8 + i * 4 : i * 4 - 4), y = midY;
                for (int up = 0; up < 24 && !_client.Map.IsSolid(x, y); up++) y++;
                StandHall(HallGlass, i % 3, x, y, new Vector3(x + 0.5f, y + 0.3f, 0));
            }
            // Over the void beside the corridor, a child's drawings.
            for (int i = 0; i < 6 && look == 2; i++)
            {
                int x = midX + (i % 2 == 0 ? -9 : 9) + (i % 3 - 1), y = midY - 8 + i * 3;
                StandHall(HallCrayon, i, x, y, new Vector3(x + 0.5f, y, 0));
            }
            // The mirrors round the ring: the hut, the village, Kyle.
            for (int i = 0; i < 3 && look == 3; i++)
            {
                var spot = _dreamMiddle + Vec2.FromAngle((90 + i * 120) * Mathf.Deg2Rad) * 11.6f;
                StandHall(HallMirror, i, TileMap.Cell(spot.X), TileMap.Cell(spot.Y), new Vector3(spot.X, spot.Y, 0));
            }
        }

        void StandHall(int kind, int which, int x, int y, Vector3 at)
        {
            var renderer = Renderer(_root.transform, "Dream hall", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = kind == HallCrayon ? -41 : FootOrder(at.y);
            _hallThings.Add(new HallThing { Renderer = renderer, Kind = kind, Which = which, X = x, Y = y });
        }

        void DrawHallThings()
        {
            int fire = Mathf.FloorToInt(Time.time * 8);
            bool fight = ActiveBoss is EntityView boss && boss.Boss?.Id == DemonKingId;
            // The night breaks the mirrors one by one; the morning mends them.
            int broken = 0;
            if (_demonNight >= 0 && Time.time - _demonNight < _demonNightFor + 2)
                broken = Mathf.Clamp(Mathf.FloorToInt((Time.time - _demonNight) / 0.22f), 0, 6);
            if (broken > _mirrorsBroken && _dreamLook == 3)
            {
                DemonMirrorsBroken++;
                foreach (var mirror in _hallThings)
                    if (mirror.Kind == HallMirror && mirror.Which == (broken - 1) / 2)
                    {
                        Hear(Sound.DemonMirror, mirror.Renderer.transform.localPosition, 0.8f);
                        Chips(mirror.Renderer.transform.localPosition + new Vector3(0, 2, 0), Vector3.up, FxRamp.Violet, 6, 20, 300);
                    }
            }
            _mirrorsBroken = broken;
            foreach (var thing in _hallThings)
            {
                var at = thing.Renderer.transform.localPosition;
                int which = thing.Which;
                int f = (fire + thing.X * 3 + thing.Y) % OldDemonKingArt.FireFrames;
                if (f < 0) f += OldDemonKingArt.FireFrames;
                string key;
                System.Func<PixelImage> draw;
                switch (thing.Kind)
                {
                    case HallThrone:
                        key = $"fx/dream/throne/{fight}";
                        draw = () => OldDemonKingArt.Throne(fight);
                        break;
                    case HallBrazier:
                        key = $"fx/dream/brazier/{f}";
                        draw = () => OldDemonKingArt.Brazier(f, true);
                        _demonLights.Add(new LightSource(new Vec2(at.x, at.y + 1.8f), 5 + 0.3f * Mathf.Sin(Time.time * 9 + thing.X), 0.85f, new Rgba(170, 110, 255), tints: true));
                        break;
                    case HallGlass:
                        key = $"fx/dream/glass/{which}";
                        draw = () => OldDemonKingArt.Glass(which);
                        break;
                    case HallMirror:
                        int state = Mathf.Clamp(broken - which * 2, 0, 2);
                        key = $"fx/dream/mirror/{which}/{state}";
                        draw = () => OldDemonKingArt.Mirror(which, state);
                        if (state == 0) _demonLights.Add(new LightSource(new Vec2(at.x, at.y + 1.5f), 4.5f, 0.7f, new Rgba(210, 200, 255), tints: true));
                        break;
                    default:
                        key = "fx/dream/crayon";
                        draw = () => OldDemonKingArt.Memory(2, true, 0);
                        float drift = Settings.ReduceMotion ? 0 : Mathf.Sin(Time.time * 0.7f + which) * 0.35f;
                        thing.Renderer.transform.localPosition = new Vector3(thing.X + 0.5f, thing.Y + drift, 0);
                        thing.Renderer.transform.localRotation = Quaternion.Euler(0, 0, (which % 3 - 1) * 14 + drift * 12);
                        thing.Renderer.color = new Color(0.8f, 0.76f, 0.95f, 0.75f);
                        break;
                }
                if (key == thing.Shown) continue;
                thing.Shown = key;
                thing.Renderer.sprite = Sprites.Get(key, draw, new Vector2(0.5f, 0));
            }
        }

        // The floor gives way under its marks (World.BreakDream).
        void DreamFalls(Vector3 at)
        {
            DemonHallFalls++;
            _dreamCheckAt = 0;
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
            Hear(Sound.DemonHallFalls, _self.Position, 1);
            for (int i = 0; i < 6; i++)
                AddBossFx(BossFx.Cinders, at + new Vector3((i % 2 == 0 ? -1 : 1) * 7.5f, -7.5f + i * 3, 0), new BossContext { Ramp = FxRamp.Dust, Count = 6, Size = 26, Width = 200, Dir = 90 });
        }

        // ---- The gimmicks' own: the memories in the throne hall and the fighters' shadows ----

        bool DrawDreamProp(PropState prop)
        {
            if (prop.Kind != PropKind.Shade && (prop.Kind != PropKind.Lamp || _dreamHall == null)) return false;
            _dreamPropsSeen.Add(prop.Id);
            var at = new Vector3(prop.Position.X, prop.Position.Y, 0);
            if (!_dreamProps.TryGetValue(prop.Id, out var look))
            {
                bool shade = prop.Kind == PropKind.Shade;
                look = (Renderer(_root.transform, shade ? "A fighter's shadow" : "Memory", null, Color.white), shade ? Renderer(_root.transform, "Shadow's pool", null, Color.white) : null,
                    shade ? Renderer(_root.transform, "Shadow's smoke", null, Color.white) : null, shade ? Renderer(_root.transform, "Shadow's eyes", null, Color.white) : null);
                if (look.Pool != null) look.Pool.sortingOrder = DemonFloorOrder;
                _dreamProps[prop.Id] = look;
                if (prop.Kind == PropKind.Shade)
                {
                    DemonShadesDrawn++;
                    Chips(at, Vector3.up, FxRamp.Smoke, 6, 18, 120);
                }
            }
            look.Body.transform.localPosition = at;
            look.Body.sortingOrder = FootOrder(at.y);
            if (prop.Kind == PropKind.Lamp)
            {
                int which = ((prop.Order % 3) + 3) % 3, frame = Mathf.FloorToInt(Time.time * 6) % OldDemonKingArt.FireFrames;
                bool lit = prop.Lit;
                look.Body.sprite = Sprites.Get($"fx/dream/memory/{which}/{lit}/{frame}", () => OldDemonKingArt.Memory(which, lit, frame), new Vector2(0.5f, 0));
                if (lit)
                {
                    _demonLights.Add(new LightSource(prop.Position, 4, 0.8f, new Rgba(255, 214, 130), tints: true));
                    if (_memoriesLit.Add(prop.Id)) MemoryLights(at);
                }
                else _memoriesLit.Remove(prop.Id);
                return true;
            }
            // Over the marks (their red would hide whose line it is), under safe ground.
            look.Body.sortingOrder = ShadeOrder;
            int pool = Mathf.FloorToInt(Time.time * 7) % 8;
            look.Pool.sprite = Sprites.Centered($"fx/dream/pool/{pool}", () => OldDemonKingArt.ShadePool(pool));
            look.Pool.transform.localPosition = at;
            // Whose it is: the place among the players by id (World.AddShade), as they look now but black.
            var owner = PlayerBody(prop.Order);
            look.Body.sprite = owner.Shape.sprite;
            look.Body.flipX = owner.Shape.flipX;
            look.Body.color = DemonShadeColor;
            look.Body.transform.localPosition = at + owner.Shape.transform.localPosition;
            // Dark on a dark floor it would be lost: a rim of violet smoke stands round it, and it looks back.
            look.Smoke.sprite = Sprites.Get($"fx/dream/shade/{pool}", () => OldDemonKingArt.ShadeSmoke(pool), new Vector2(0.5f, 0.06f));
            look.Smoke.transform.localPosition = at + new Vector3(0, -owner.Feet, 0);
            look.Smoke.sortingOrder = look.Body.sortingOrder - 1;
            look.Eyes.sprite = Sprites.Centered("fx/dream/shade/eyes", OldDemonKingArt.ShadeEyes);
            look.Eyes.transform.localPosition = at + new Vector3(0, -owner.Feet + 1.35f, 0);
            look.Eyes.sortingOrder = look.Body.sortingOrder + 1;
            _demonLights.Add(new LightSource(prop.Position, 2.4f, 0.5f, new Rgba(170, 96, 255), tints: true));
            _shadesWalking.Add((prop.Id, owner, at));
            return true;
        }

        void MemoryLights(Vector3 at)
        {
            DemonMemoriesLit++;
            Hear(Sound.DemonMemory, at, 1);
            AddFlash(at + new Vector3(0, 1, 0), 1.1f, DemonLamp, FlashKind.Sparkles);
        }

        Body PlayerBody(int order)
        {
            int place = 1;
            foreach (var body in _others.Values)
                if (body.Kind == BodyKind.Player && body.EntityId < _client.PlayerId) place++;
            if (place == order) return _self;
            var others = _others.Values.Where(b => b.Kind == BodyKind.Player).OrderBy(b => b.EntityId).ToList();
            int at = order < place ? order - 1 : order - 2;
            return at >= 0 && at < others.Count ? others[at] : _self;
        }

        void ClearDreamProps()
        {
            _dreamPropsGone.Clear();
            foreach (int id in _dreamProps.Keys)
                if (!_dreamPropsSeen.Contains(id)) _dreamPropsGone.Add(id);
            bool woken = _dreamPropsGone.Count > 0 && _client.NewestBossState(DemonKingId) is BossState now && now != BossState.Dormant;
            foreach (int id in _dreamPropsGone)
            {
                var (body, pool, smoke, eyes) = _dreamProps[id];
                if (pool != null) Chips(body.transform.localPosition, Vector3.up, FxRamp.Smoke, 4, 14, 160);
                // The last memory wakes him and is gone in the same tick, so it is never seen burning: it lights as it goes.
                else if (woken && !_memoriesLit.Contains(id)) MemoryLights(body.transform.localPosition);
                Object.Destroy(body.gameObject);
                if (pool != null)
                {
                    Object.Destroy(pool.gameObject);
                    Object.Destroy(smoke.gameObject);
                    Object.Destroy(eyes.gameObject);
                }
                _dreamProps.Remove(id);
                _memoriesLit.Remove(id);
            }
            _dreamPropsSeen.Clear();
        }

        // ---- The marks of the mirror crown: a small black crown over every fighter's head while it follows them. ----

        void DrawCrownMarks()
        {
            int shown = 0;
            bool locked = false;
            foreach (var view in _client.Hazards())
            {
                if (view.State.Warning == AttackWarning.Safe || BlowOf(view.State) != (DemonKingId, "mirror_crown")) continue;
                float left = view.State.Duration * (1 - view.Progress);
                locked |= left <= World.CrownLock * World.TicksPerSecond;
                if (shown > 0) continue;
                shown = 1;
            }
            if (locked && !_demonLocked) Hear(Sound.DemonCrownLock, _self.Position, 0.9f);
            _demonLocked = locked;
            int count = 0;
            if (shown > 0)
            {
                Crown(_self);
                foreach (var body in _others.Values)
                    if (body.Kind == BodyKind.Player) Crown(body);
            }
            for (int i = count; i < _crownMarks.Count; i++) _crownMarks[i].enabled = false;

            void Crown(Body body)
            {
                if (count == _crownMarks.Count)
                {
                    var made = Renderer(_root.transform, "Mirror crown", null, Color.white);
                    made.sortingOrder = DarkOrder + 12;
                    _crownMarks.Add(made);
                }
                var mark = _crownMarks[count++];
                int frame = Mathf.FloorToInt(Time.time * 6) % 2;
                mark.enabled = true;
                mark.sprite = Sprites.Centered($"fx/dream/crown/{frame}", () => OldDemonKingArt.CrownMark(frame));
                mark.transform.localPosition = body.Position + new Vector3(0, 2.1f + (locked ? 0 : 0.08f * Mathf.Sin(Time.time * 5)), 0);
                mark.color = locked ? new Color(1f, 0.55f, 0.6f) : Color.white;
            }
        }

        // Black fire left burning where it fell (the attack's crack in the sheet).
        void DrawFirePools(bool here)
        {
            int count = 0;
            if (here)
                foreach (var view in _client.Hazards())
                {
                    var hazard = view.State;
                    if (hazard.Shape != HazardShape.Crack) continue;
                    if (count == _firePools.Count)
                    {
                        var made = Renderer(_root.transform, "Black fire", null, Color.white);
                        made.sortingOrder = DemonFloorOrder + 1;
                        _firePools.Add(made);
                    }
                    var pool = _firePools[count++];
                    int size = Mathf.Clamp(Mathf.RoundToInt(hazard.Size * 2 * Ppu), 16, 96), frame = (Mathf.FloorToInt(Time.time * 8) + hazard.Id) % OldDemonKingArt.FireFrames, seed = hazard.Id % 3;
                    pool.enabled = true;
                    pool.sprite = Sprites.Get($"fx/dream/fire/{size}/{seed}/{frame}", () => OldDemonKingArt.FirePool(size, frame, seed), new Vector2(0.5f, size / 2f / (size + 12)));
                    pool.transform.localPosition = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                    pool.color = Color.white;
                    _demonLights.Add(new LightSource(hazard.Position, hazard.Size + 1.4f, 0.6f, new Rgba(255, 130, 80), tints: true));
                }
            for (int i = count; i < _firePools.Count; i++) _firePools[i].enabled = false;
        }

        // ---- "새벽은 오지 않는다": the screen all but black, one lantern in it, and then the morning. ----

        void DrawNight()
        {
            float strength = 0;
            if (_demonNight >= 0)
            {
                float age = Time.time - _demonNight;
                strength = Mathf.Clamp01(age / 0.6f);
                if (_demonMorning < 0 && (age > _demonNightFor || ActiveBoss == null)) _demonMorning = Time.time;
                if (_demonMorning >= 0) strength *= 1 - Mathf.Clamp01((Time.time - _demonMorning) / 0.9f);
                if (_demonMorning >= 0 && Time.time >= _demonMorning && strength <= 0) _demonNight = -1;
            }
            DemonNightShown = strength;
            if (_demonNightSheet == null && strength > 0)
            {
                _demonNightSheet = Renderer(_root.transform, "The night", Shapes.Square, Color.clear);
                _demonNightSheet.transform.localScale = new Vector3(60, 40, 1);
                _demonNightSheet.sortingOrder = DarkOrder + 6;
            }
            if (_demonNightSheet != null)
            {
                _demonNightSheet.enabled = strength > 0;
                Cover(_demonNightSheet);
                _demonNightSheet.color = new Color(0.02f, 0.01f, 0.05f, (0.5f - 0.13f * Mathf.Min(3, _demonNightsFell)) * strength);
            }

            // The night's own lantern, not the green under the child he plays; it burns on until the morning is up.
            if (_demonNight < 0) _demonLampAt = null;
            else
            {
                // Carried on after each night: the last one lit.
                int last = -1;
                float lit = 0;
                foreach (var view in _client.Hazards())
                    if (view.State.Id > last && view.State.Warning == AttackWarning.Safe && BlowOf(view.State) == (DemonKingId, "dawn")) (last, _demonLampAt, lit) = (view.State.Id, view.State.Position, view.State.Size);
                if (lit > 0) _demonLampLit = lit;
            }
            DrawNightfall(strength);
            var light = _demonLampAt;
            if (_demonLantern == null && light != null)
            {
                _demonLantern = Renderer(_root.transform, "Lou's lantern", null, Color.white);
                _demonLantern.sortingOrder = DarkOrder + 11;
            }
            if (_demonLantern != null) _demonLantern.enabled = light != null;
            if (!(light is Vec2 lamp)) return;
            int frame = Mathf.FloorToInt(Time.time * 7) % OldDemonKingArt.FireFrames;
            var at = new Vector3(lamp.X, lamp.Y, 0);
            _demonLantern.sprite = Sprites.Get($"fx/dream/lantern/{frame}", () => OldDemonKingArt.Lantern(frame), new Vector2(0.5f, 0));
            _demonLantern.transform.localPosition = at;
            _demonLights.Add(new LightSource(lamp, _demonLampLit + 2.6f, 1, new Rgba(255, 214, 120), tints: true));
            if (_demonLouSaid) return;
            _demonLouSaid = true;
            AddFlash(at + new Vector3(0, 0.9f, 0), 1.6f, DemonLamp, FlashKind.Ring);
            AddFlash(at + new Vector3(0, 0.9f, 0), 1.2f, DemonLamp, FlashKind.Sparkles);
            _floating.Add(new Floating { Position = at + new Vector3(0, 2.2f, 0), Text = "...새벽이 오면", Color = DemonLamp, Big = true });
        }

        // The dream over: white, and gone.
        void DrawWhite()
        {
            float strength = 0;
            if (_demonWhite >= 0)
            {
                float age = Time.time - _demonWhite;
                strength = Mathf.Clamp01(age / 1.4f) * (1 - Mathf.Clamp01((age - 1.8f) / 1.6f));
                if (age > 3.4f) _demonWhite = -1;
            }
            if (_demonWhiteSheet == null)
            {
                if (strength <= 0) return;
                _demonWhiteSheet = Renderer(_root.transform, "The dream ending", Shapes.Square, Color.clear);
                _demonWhiteSheet.transform.localScale = new Vector3(60, 40, 1);
                _demonWhiteSheet.sortingOrder = DarkOrder + 8;
            }
            _demonWhiteSheet.enabled = strength > 0;
            Cover(_demonWhiteSheet);
            _demonWhiteSheet.color = new Color(1, 0.98f, 0.94f, (Settings.ReduceMotion ? 0.35f : 0.6f) * strength);
        }

        void Cover(SpriteRenderer sheet)
        {
            var camera = _camera.transform.position;
            sheet.transform.localPosition = new Vector3(camera.x, camera.y, 0) - _root.transform.position;
        }
    }
}
