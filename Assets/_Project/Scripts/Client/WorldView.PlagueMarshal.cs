using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The plague marshal (EB4, Docs/Bosses.md 역병 군단장 모르비스): a hundred years dead, a suit of brass plates
    // full of rats. Struck, rats jump out of it; it falls apart into heaps that run and bite by themselves and comes
    // together again; what it strikes rots and creeps (WorldView.PlagueMarshal.Rot.cs) until a nest of rats is
    // broken there and a cap comes up; its banners turn the whole room the colour of old brass; its flood of rats parts
    // only over those caps. At the end the plates go down one by one, the rats leave, and the helm lies there. The rules
    // are World.PlagueMarshal.cs, the pictures PlagueMarshalArt. ----
    sealed partial class WorldView
    {
        const string MarshalId = "plague_marshal";

        static readonly Color MarshalRot = new Color(0.66f, 0.82f, 0.3f);
        static readonly Color MarshalBrass = new Color(0.86f, 0.68f, 0.34f);

        readonly Dictionary<int, int> _marshalFaced = new Dictionary<int, int>();
        // The wind-up already announced (its BossSince), when it last came together, its health when last looked at.
        float _marshalCued = -1, _marshalGathered = -10, _marshalHealth = -1, _marshalRatAt;
        float _marshalTrailAt;
        bool _marshalApart, _marshalCalled, _marshalFrays;
        Vector3 _marshalHead, _marshalBeak, _marshalTip, _marshalButt, _marshalStep, _marshalAt;

        // For the playtests: the heaps drawn now, the most at once, those broken, whether a copy in the helm was seen,
        // the times it came together, the banners up, the nests broken, the caps lit now, and its falls.
        public int MarshalHeapsDrawn { get; private set; }
        public int MarshalHeapsMost { get; private set; }
        public int MarshalHeapsBroken { get; private set; }
        public bool MarshalCopySeen { get; private set; }
        public int MarshalGatherings { get; private set; }
        public bool MarshalBannerUp { get; private set; }
        public int MarshalBanners { get; private set; }
        public int MarshalNestsBroken { get; private set; }
        public int MarshalCapsLit { get; private set; }
        public int MarshalFallen { get; private set; }
        public float MarshalMurkShown => _marshalMurk;
        public int MarshalRatsLoose => _marshalRats.Count;

        static int MarshalBlowFrame(MarshalPose blow, int from, float since)
        {
            int frames = PlagueMarshalArt.FramesOf(blow);
            for (int f = from; f < frames; f++)
            {
                since -= PlagueMarshalArt.FrameSeconds(blow, f);
                if (since < 0) return f;
            }
            return -1;
        }

        void AnimateMarshal(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            int sector = SectorOf(facing);
            var pose = MarshalPose.Idle;
            int frame = Mathf.FloorToInt(Time.time * 6) % PlagueMarshalArt.FramesOf(MarshalPose.Idle);
            var windUp = MarshalPose.Idle;
            var blow = MarshalPose.Idle;
            bool known = attack != null && PlagueMarshalArt.PosesOf(attack.Id, out windUp, out blow);
            bool seen = true;
            int met = MarshalBlowFrame(MarshalPose.Gather, 0, Time.time - _marshalGathered);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                if (body.BossState == BossState.Dormant)
                {
                    pose = MarshalPose.Asleep;
                    frame = Mathf.FloorToInt(Time.time * 5) % PlagueMarshalArt.FramesOf(pose);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = MarshalPose.Enter;
                    frame = PlagueMarshalArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            else if (body.BossState == BossState.Roar)
            {
                pose = MarshalPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < PlagueMarshalArt.RoarFrom ? rise : PlagueMarshalArt.RoarFrom + Mathf.FloorToInt(Time.time * 10) % (PlagueMarshalArt.FramesOf(pose) - PlagueMarshalArt.RoarFrom);
            }
            else if (body.BossState == BossState.Scatter)
            {
                // It comes apart where it stood, and then there is only what runs about (DrawPlagueHeap).
                pose = MarshalPose.Scatter;
                frame = MarshalBlowFrame(pose, 0, since);
                seen = frame >= 0;
                if (!seen) frame = PlagueMarshalArt.FramesOf(pose) - 1;
            }
            else if (met >= 0 && (body.BossState == BossState.Stun || body.BossState == BossState.Recover))
            {
                (pose, frame) = (MarshalPose.Gather, met);
            }
            else if (body.BossState == BossState.Charge)
            {
                pose = MarshalPose.Charge;
                frame = Mathf.FloorToInt(Time.time / 0.055f) % PlagueMarshalArt.FramesOf(pose);
            }
            else if (moving && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                pose = MarshalPose.Walk;
                frame = Mathf.FloorToInt(body.Walked * 6) % PlagueMarshalArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Telegraph && known)
            {
                float telegraph = TelegraphOf(body, attack);
                int strike = Mathf.Max(0, PlagueMarshalArt.StrikeFrame(blow));
                float swing = 0;
                for (int f = 0; f < strike; f++) swing += PlagueMarshalArt.FrameSeconds(blow, f);
                float wound = 1 - Mathf.Min(0.5f, swing / telegraph);
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / telegraph);
                if (progress < wound || strike == 0)
                {
                    pose = windUp;
                    frame = PlagueMarshalArt.FrameAt(pose, progress / wound);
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
                int f = MarshalBlowFrame(blow, Mathf.Max(0, PlagueMarshalArt.StrikeFrame(blow)), since);
                if (f >= 0) (pose, frame) = (blow, f);
            }
            else if (body.BossState == BossState.Stun)
            {
                pose = since < PlagueMarshalArt.BrokenSeconds ? MarshalPose.Broken : MarshalPose.Stun;
                frame = pose == MarshalPose.Broken ? Mathf.FloorToInt(since / PlagueMarshalArt.BrokenSeconds * PlagueMarshalArt.BrokenFrames)
                    : Mathf.FloorToInt(Time.time * 5) % PlagueMarshalArt.FramesOf(pose);
            }

            if (!dead) _marshalFaced[body.EntityId] = sector;
            _marshalApart = !seen;
            body.Shape.enabled = body.Glow.enabled = seen;
            var (view, turned) = BossSectors[sector];
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            int code = 1500000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            body.Frame = code;
            string key = $"marshal/{view}/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => PlagueMarshalArt.Draw(view, pose, frame, phase);
            var pivot = new Vector2(0.5f, PlagueMarshalArt.Floor / (float)PlagueMarshalArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + PlagueMarshalArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            var joints = PlagueMarshalArt.JointsOf(view, pose, frame);
            Vector3 At(float x, float y) => new Vector3((turned ? -x : x) / Ppu, y / Ppu, 0);
            _marshalHead = At(joints.HeadX, joints.HeadY);
            _marshalBeak = At(joints.BeakX, joints.BeakY);
            _marshalTip = At(joints.TipX, joints.TipY);
            _marshalButt = At(joints.ButtX, joints.ButtY);
        }

        // ---- Rats let loose: out of it when it is struck, when it comes apart, when a heap breaks, at its end. ----

        sealed class LooseRat
        {
            public SpriteRenderer Renderer;
            public Vector3 At, Way;
            public float Up, Rise, Age, Life;
        }

        readonly List<LooseRat> _marshalRats = new List<LooseRat>();
        const int LooseMost = 140;

        // up: how high off the ground it starts; toward: which way most of them run (zero: every way).
        void LooseRats(Vector3 at, int count, float pace, float life, float up = 0, Vector3 toward = default)
        {
            for (int i = 0; i < count && _marshalRats.Count < LooseMost; i++)
            {
                float turn = toward.sqrMagnitude > 1e-4f ? Mathf.Atan2(toward.y, toward.x) + Random.Range(-0.8f, 0.8f) : (i + Random.value) * 6.2832f / count;
                var renderer = Renderer(_root.transform, "Loose rat", null, Color.white);
                _marshalRats.Add(new LooseRat
                {
                    Renderer = renderer, At = at + (Vector3)(Random.insideUnitCircle * 0.25f), Up = up, Rise = up > 0 ? Random.Range(1.5f, 3f) : 0,
                    Way = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn) * 0.8f, 0) * (pace * Random.Range(0.75f, 1.25f)), Life = life * Random.Range(0.8f, 1.2f),
                });
            }
        }

        void UpdateLooseRats()
        {
            for (int i = _marshalRats.Count - 1; i >= 0; i--)
            {
                var rat = _marshalRats[i];
                rat.Age += Time.deltaTime;
                if (rat.Age >= rat.Life)
                {
                    Object.Destroy(rat.Renderer.gameObject);
                    _marshalRats.RemoveAt(i);
                    continue;
                }
                rat.At += rat.Way * Time.deltaTime;
                if (rat.Up > 0)
                {
                    rat.Rise -= 14 * Time.deltaTime;
                    rat.Up = Mathf.Max(0, rat.Up + rat.Rise * Time.deltaTime);
                }
                int frame = Mathf.FloorToInt(rat.Age * 14 + i) & 3;
                rat.Renderer.sprite = Sprites.Get($"fx/smallrat/{frame}", () => PlagueMarshalArt.SmallRat(frame), new Vector2(0.5f, 0));
                rat.Renderer.flipX = rat.Way.x < 0;
                rat.Renderer.transform.localPosition = rat.At + new Vector3(0, rat.Up, 0);
                rat.Renderer.sortingOrder = FootOrder(rat.At.y - rat.Up * 0.2f);
                rat.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01((rat.Life - rat.Age) / 0.25f));
            }
        }

        // ---- While it stands ----

        void MarshalExtras(Body body, EntityView view)
        {
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var attack = body.BossAttack;
            bool up = body.BossState != BossState.Dormant && body.BossState != BossState.Enter && !view.IsDead;
            if (_marshalApart) body.Shadow.enabled = false;

            // Struck: a rat or two shaken out of it, no more often than they can be told apart.
            if (up && !_marshalApart && _marshalHealth > view.Health && Time.time >= _marshalRatAt)
            {
                _marshalRatAt = Time.time + 0.18f;
                LooseRats(feet + new Vector3(0, 0, 0), view.Health < _marshalHealth - view.MaxHealth * 0.01f ? 3 : 1, 3.2f, 0.8f, 1.6f);
            }
            _marshalHealth = view.Health;

            // Asleep it is on its round (BossWake.Roam): the empty plates do not walk, the rats under them carry them.
            bool carried = body.BossState == BossState.Dormant && !view.IsDead;
            if (carried && Time.time >= _marshalRatAt)
            {
                _marshalRatAt = Time.time + 0.16f;
                LooseRats(feet + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(-0.25f, 0.2f), 0), 1, 1.3f, 0.7f, 0, feet - _marshalStep);
            }

            // The mushrooms wither where it has walked, or been carried.
            if ((up || carried) && !_marshalApart && (feet - _marshalStep).sqrMagnitude > 0.8f)
            {
                _marshalStep = feet;
                Wither(feet + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.5f, 0.3f), 0));
            }
            // Spores drip from the beak in its later phases; running, it throws up the floor and leaves rats behind.
            if (puff && up && !_marshalApart && body.BossPhase >= 2 && Random.value < 0.35f) Chips(feet + _marshalBeak, Vector3.down, FxRamp.Leaf, 1, 9, 60);
            if (puff && body.BossState == BossState.Charge)
            {
                var way = new Vector3(view.Facing.X, view.Facing.Y, 0);
                Chips(feet, -way + Vector3.up * 0.4f, FxRamp.Dust, 3, 18, 70);
                LooseRats(feet - way * 0.6f, 1, 4.5f, 0.6f, 0, way);
            }

            // Walking, the hem of its cape runs off as rats, slower than it goes: they fall behind and are gone.
            var moved = feet - _marshalAt;
            _marshalAt = feet;
            float pace = Time.deltaTime > 0 ? moved.magnitude / Time.deltaTime : 0;
            if (up && !_marshalApart && pace > 0.4f && pace < 12 && body.BossState != BossState.Charge && Time.time >= _marshalTrailAt)
            {
                _marshalTrailAt = Time.time + 0.11f;
                LooseRats(feet - moved.normalized * 0.5f + new Vector3(Random.Range(-0.7f, 0.7f), 0, 0), 1, pace * 0.55f, 0.75f, 0, moved);
            }

            bool scattered = body.BossState == BossState.Scatter;
            if (_marshalFrays && !scattered)
            {
                // Run together a few steps off (World.PlagueMarshal.cs WorkFray): the plates first, then the rest.
                _marshalFrays = false;
                if (up)
                {
                    _marshalGathered = Time.time;
                    Hear(Sound.MarshalRattle, feet, 0.7f);
                    LooseRats(feet, 5, 3, 0.4f);
                }
            }
            if (_marshalFrays)
            {
                // Between the two, only what runs: a file of rats over the floor.
                if (Time.time >= _marshalTrailAt)
                {
                    _marshalTrailAt = Time.time + 0.03f;
                    LooseRats(feet + (Vector3)(Random.insideUnitCircle * 0.8f), 2, Mathf.Clamp(pace, 3, 9), 0.4f, 0, moved.sqrMagnitude > 1e-6f ? moved : new Vector3(view.Facing.X, view.Facing.Y, 0));
                }
                return;
            }
            if (scattered && _marshalCued != body.BossSince && !_client.Props().Any(p => p.Kind == PropKind.Rats))
            {
                // Hit hard enough, it comes apart for a moment and is elsewhere.
                _marshalCued = body.BossSince;
                _marshalFrays = true;
                Hear(Sound.MarshalScatter, feet, 0.6f);
                LooseRats(feet, 10, 4.5f, 0.5f, 0.8f);
                Chips(feet + new Vector3(0, 0.6f, 0), Vector3.up, FxRamp.Leaf, 6, 16, 300);
                return;
            }
            if (scattered && _marshalCued != body.BossSince)
            {
                _marshalCued = body.BossSince;
                _marshalCalled = false;
                Hear(Sound.MarshalScatter, feet, 1);
                LooseRats(feet, 14, 6, 0.8f, 0.8f);
                Explode(feet + new Vector3(0, 0.6f, 0), 1.4f, FxRamp.Dust, air: true);
                AddFlash(feet, 2.2f, MarshalRot, FlashKind.Ring);
            }
            // The spot they will run together on has been laid.
            if (scattered && !_marshalCalled)
                foreach (var hazard in _client.Hazards())
                    if (AttackOf(hazard.State)?.Id == "swarm")
                    {
                        _marshalCalled = true;
                        Hear(Sound.MarshalGathers, new Vector3(hazard.State.Position.X, hazard.State.Position.Y, 0), 1);
                        break;
                    }

            if (body.BossState != BossState.Telegraph || attack == null || view.IsDead) return;
            float progress = Mathf.Clamp01((Time.time - body.BossSince) / TelegraphOf(body, attack));
            if (_marshalCued != body.BossSince)
            {
                _marshalCued = body.BossSince;
                MarshalBegins(body, view, attack);
            }
            switch (attack.Id)
            {
                case "spore_breath":
                    // Drawn in through the beak, then blown out as it lands.
                    if (puff) Chips(feet + _marshalBeak + new Vector3(0, 0.8f, 0), Vector3.down, FxRamp.Leaf, 2, 12, 120);
                    break;
                case "swarm":
                    if (puff) LooseRats(feet, 1, 2.4f, 0.5f, 1.2f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.05f * progress);
                    break;
                case "plague_banner":
                case "rat_flood":
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.015f + 0.06f * progress * progress);
                    if (puff) Chips(feet + _marshalTip, Vector3.up, FxRamp.Leaf, 2, 16, 120);
                    if (puff && attack.Id == "rat_flood") LooseRats(feet + (Vector3)(Random.insideUnitCircle * 5), 1, 5, 0.7f);
                    break;
            }
        }

        // A wind-up beginning: what is heard and seen at once.
        void MarshalBegins(Body body, EntityView view, BossAttack attack)
        {
            var feet = body.Position;
            switch (attack.Id)
            {
                case "rat_charge":
                    Hear(Sound.MarshalCharge, feet, 1);
                    return;
                case "call_rats":
                    Hear(Sound.MarshalCall, feet, 1);
                    AddFlash(feet, 1.8f, MarshalRot, FlashKind.Ring);
                    return;
                case "spore_breath":
                    Hear(Sound.MarshalInhale, feet, 1);
                    return;
                case "plague_banner":
                    Hear(Sound.MarshalBannerCharge, feet, 1);
                    ShowBossWords(view.Boss, "썩어라. 왕께서 돌아오실 땅이다.", 0.2f);
                    return;
                case "rat_flood":
                    Hear(Sound.MarshalFloodCharge, feet, 1);
                    ShowBossWords(view.Boss, "일어나라, 백 년을 기다린 군단이여.", 0.2f);
                    return;
                default:
                    Hear(Sound.MarshalRattle, feet, 0.8f);
                    return;
            }
        }

        // One body again (World.Gathered): the last of them up its legs, the plates shut, the ground jumps.
        void MarshalGathers(int id, Vector3 at)
        {
            _marshalGathered = Time.time;
            MarshalGatherings++;
            Hear(Sound.MarshalLands, at, 1);
            Explode(at + new Vector3(0, 0.3f, 0), 1.6f, FxRamp.Dust);
            LooseRats(at, 6, 4, 0.5f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
        }

        // The way in, each new frame: rats out of the walls, up one another, the plates, the helm, the spear's butt down.
        void MarshalEntrance(Body body, int frame, int last, bool puff)
        {
            bool Reached(int at) => last < at && frame >= at;
            var feet = body.Position;
            if (Reached(0)) Hear(Sound.MarshalArises, feet, 1);
            if (frame < PlagueMarshalArt.EnterRises) body.Shadow.enabled = false;
            if (puff && frame < PlagueMarshalArt.EnterStands)
            {
                body.DustAt = Time.time + 0.07f;
                // From all round toward it.
                float turn = Random.value * 6.2832f;
                var from = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0) * 4.2f;
                LooseRats(feet + from, 1, 6, 0.65f, 0, -from);
                Chips(feet, Vector3.up, FxRamp.Dust, 1, 12, 140);
            }
            if (Reached(PlagueMarshalArt.EnterStands))
            {
                AddFlash(feet + _marshalHead, 0.9f, MarshalRot, FlashKind.Impact);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
            }
            if (Reached(PlagueMarshalArt.EnterCalls)) AddFlash(feet + _marshalHead, 0.8f, MarshalBrass, FlashKind.Sparkles);
            if (Reached(PlagueMarshalArt.EnterStrikes))
            {
                Hear(Sound.BannerPlant, feet, 1);
                Shockwave(feet, 3.2f, MarshalRot, true);
                Explode(feet, 1.5f, FxRamp.Dust);
                LooseRats(feet, 12, 6.5f, 0.9f);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            }
        }

        // ---- The blows landing ----

        bool MarshalLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != MarshalId) return false;
            if (hazard.Warning == AttackWarning.Safe) return true;
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Leaf, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Jolt(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            string beat = BeatOf(hazard)?.Id;
            void Under(FxRamp ramp) => BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false);
            switch (id)
            {
                case "spear_thrust" when hazard.Shape == HazardShape.Line:
                {
                    // The spear itself, from hand to wall, and the furrow it leaves.
                    Under(FxRamp.Dust);
                    var tip = at + along * hazard.Size;
                    KyleLine(at + along * 0.8f, tip, beat == "thrust" ? 1.5f : 1.2f, MarshalBrass, 0, BossStroke.Spear);
                    Furrows(at, along, hazard.Size);
                    for (float d = 2; d < hazard.Size; d += 2) Chips(at + along * d, along, FxRamp.Dust, 2, 14, 100);
                    Chips(tip, along, FxRamp.Steel, 5, 18, 60);
                    Jolt(0.12f, 0.02f);
                    Hear(Sound.MarshalThrust, at + along * 2, 0.9f);
                    return true;
                }
                case "rat_charge":
                case "swarm_run":
                case "swarm" when hazard.Shape == HazardShape.Herd:
                case "plague_banner" when hazard.Shape == HazardShape.Herd:
                case "rat_flood" when hazard.Shape == HazardShape.Herd:
                    // Not a blow but rats: they pour down it, parting and meeting, and leave it clawed.
                    // Its flash is faint, so that it is the rats that are seen.
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, chunks: false, light: false, wave: false, strength: 0.25f);
                    Stampede(at, along, hazard.Size, hazard.Width);
                    HerdScars(at, along, hazard.Size, hazard.Width);
                    Jolt(0.1f);
                    HearOnce(ref _marshalRushHeard, Sound.MarshalBite, at + along * Mathf.Min(hazard.Size / 2, 17), 0.8f);
                    return true;
                case "swarm" when beat == null:
                    // All of them on one spot and it stands up out of them (MarshalGathers has the rest).
                    BlastLanded(hazard, FxRamp.Leaf);
                    AddBossFx(BossFx.Slam, at, c);
                    Jolt(0.35f, 0.05f);
                    return true;
                case "swarm":
                    Under(FxRamp.Dust);
                    LooseRats(at, 22, hazard.Size * 2.4f, 0.55f, 0.6f);
                    Jolt(0.2f);
                    return true;
                case "call_rats" when beat == "round":
                case "swarm_bite" when hazard.Shape == HazardShape.Blot:
                    // A heap of them boiling over, one of the ring of heaps round the bite.
                    BlastLanded(hazard, FxRamp.Dust, sparks: false, chunks: false, light: false, wave: false, strength: 0.25f);
                    RatWheel(at, 0.3f, (hazard.Size + hazard.Width) / 2, 0.55f, 9, 16);
                    LooseRats(at, 3, hazard.Size * 1.6f, 0.45f, 0.3f);
                    Jolt(0.1f);
                    HearOnce(ref _marshalRushHeard, Sound.MarshalBite, at, 0.7f);
                    return true;
                case "call_rats" when beat == "snout":
                case "swarm_bite":
                    // The jaws have shut over it (MarshalWarned): what they threw up.
                    Under(FxRamp.Dust);
                    LooseRats(at, 6, 4.5f, 0.45f, 0.3f);
                    Chips(at, Vector3.up, FxRamp.Dust, 6, 20, 200);
                    Jolt(0.14f, 0.02f);
                    Hear(Sound.MarshalBite, at, 1);
                    return true;
                case "plague_banner" when beat == "bloom":
                    // The whole camp at once: its picture is the scene's (WorldView.PlagueMarshal.Ultimates.cs).
                    CampScene.Burst(StandingBanners());
                    // Seen on this very frame: the hit-stop would hold an empty room.
                    UpdatePlagueFx();
                    Jolt(0.45f, 0.06f);
                    Hear(Sound.MarshalBannerRelease, at, 1);
                    Hear(Sound.MarshalSpores, at, 1);
                    return true;
                case "rat_flood" when PlagueSewerScene.Boils(BeatOf(hazard)):
                    // Up through the floor wherever no cap holds it.
                    SewerScene.Boil(SoundCaps());
                    UpdatePlagueFx();
                    Jolt(0.4f, 0.05f);
                    Hear(Sound.MarshalHeapBreaks, at, 1);
                    Hear(Sound.MarshalBite, at, 1);
                    return true;
                case "plague_banner":
                    CampScene.Stained();
                    Under(FxRamp.Leaf);
                    if (hazard.Shape == HazardShape.Blot) MouldOver(at, hazard.Direction.Angle, hazard.Size, hazard.Width);
                    Jolt(0.2f, 0.02f);
                    if (Time.time - _marshalBandHeard > 0.5f) Hear(Sound.MarshalBannerRelease, at, 1);
                    else Hear(Sound.MarshalSpores, at, 0.7f);
                    _marshalBandHeard = Time.time;
                    return true;
                case "spore_breath":
                case "call_rats":
                case "spear_thrust":
                    // The mushrooms that stood in it burst (MarshalWarned), all over it.
                    Under(FxRamp.Leaf);
                    if (hazard.Shape == HazardShape.Blot) MouldOver(at, hazard.Direction.Angle, hazard.Size, hazard.Width);
                    Chips(at, Vector3.up, FxRamp.Leaf, 8, Mathf.Min(50, hazard.Size * 12), 360);
                    Jolt(0.1f);
                    HearOnce(ref _marshalSporeHeard, Sound.MarshalSpores, at, 0.9f);
                    return true;
                default:
                    BlastLanded(hazard, FxRamp.Leaf);
                    Jolt(0.1f);
                    return true;
            }
        }

        float _marshalRushHeard = -10, _marshalSporeHeard = -10;

        // Several that land together are heard as one.
        void HearOnce(ref float heard, Sound sound, Vector3 at, float volume)
        {
            if (Time.time - heard < 0.12f) return;
            heard = Time.time;
            Hear(sound, at, volume);
        }

        float _marshalBandHeard = -10;

        // ---- What stands on its ground: heaps, dead rats, caps, its banner (World.PlagueMarshal.cs). ----

        sealed class PlagueThing
        {
            public SpriteRenderer Renderer, Bar, BarBack;
            public PropKind Kind;
            public Vector3 At;
            public float Born, Struck = -10, SpurtAt;
            public byte Health;
            public bool Lit, Seen;
        }

        readonly Dictionary<int, PlagueThing> _plagueThings = new Dictionary<int, PlagueThing>();
        static readonly List<int> _plagueGone = new List<int>();

        bool IsPlagueProp(PropState prop) => prop.Kind == PropKind.Rats || prop.Kind == PropKind.Nest || prop.Kind == PropKind.Cap
            || prop.Kind == PropKind.Banner && (_bossInView?.Id == MarshalId || _plagueHall);

        bool DrawPlagueProp(PropState prop)
        {
            if (!IsPlagueProp(prop)) return false;
            var goal = new Vector3(prop.Position.X, prop.Position.Y, 0);
            if (!_plagueThings.TryGetValue(prop.Id, out var thing))
            {
                thing = new PlagueThing { Renderer = Renderer(_root.transform, "Plague " + prop.Kind, null, Color.white), Kind = prop.Kind, At = goal, Born = Time.time, Health = prop.Health };
                _plagueThings[prop.Id] = thing;
                if (prop.Kind == PropKind.Nest && _marshalMarks.Count > 0) Hear(Sound.MarshalCarrion, goal, 0.8f);
                if (prop.Kind == PropKind.Banner)
                {
                    Hear(Sound.BannerPlant, goal, 0.9f);
                    Explode(goal, 0.8f, FxRamp.Dust);
                }
            }
            thing.Seen = true;
            if (prop.Health < thing.Health)
            {
                thing.Struck = Time.time;
                if ((prop.Kind == PropKind.Rats || prop.Kind == PropKind.Nest) && Time.time >= thing.SpurtAt)
                {
                    thing.SpurtAt = Time.time + 0.12f;
                    LooseRats(thing.At, 2, 3.4f, 0.6f, 0.8f);
                }
                else if (prop.Kind == PropKind.Banner) Chips(thing.At + new Vector3(0, 1, 0), Vector3.up, FxRamp.Leaf, 3, 12, 140);
            }
            thing.Health = prop.Health;
            thing.Lit = prop.Lit;
            float age = Time.time - thing.Born;
            float shake = Time.time - thing.Struck < 0.12f ? Mathf.Sin(Time.time * 90) * 0.05f : 0;
            var renderer = thing.Renderer;
            renderer.color = Color.white;
            switch (prop.Kind)
            {
                case PropKind.Rats:
                {
                    // Told twenty times a second; drawn on the way there.
                    thing.At = (goal - thing.At).sqrMagnitude > 9 ? goal : Vector3.Lerp(thing.At, goal, 1 - Mathf.Exp(-22 * Time.deltaTime));
                    bool aimed = MarkedFrom(prop.Position);
                    int number = Mathf.Max(0, prop.Order - 1), frame = Mathf.FloorToInt(Time.time * 11 + number) % PlagueMarshalArt.HeapFrames;
                    bool helm = prop.Lit;
                    renderer.sprite = Sprites.Get($"fx/ratheap/{number}/{helm}/{aimed}/{frame}", () => PlagueMarshalArt.Heap(number, helm, frame, aimed), new Vector2(0.5f, 5 / 46f));
                    float size = Mathf.Clamp01(0.4f + age * 3);
                    renderer.transform.localScale = new Vector3(size, size, 1);
                    HeapBar(thing, prop.Health < 255 ? prop.Health / 255f : -1, helm);
                    MarshalHeapsDrawn++;
                    if (helm) MarshalCopySeen = true;
                    break;
                }
                case PropKind.Nest:
                {
                    // Its mouth lights when something is about to come out of it.
                    bool aimed = MarkedFrom(prop.Position);
                    int number = prop.Id & 1, frame = Mathf.FloorToInt(Time.time * (aimed ? 12 : 5) + prop.Id) % 4;
                    renderer.sprite = Sprites.Get($"fx/plaguenest/{number}/{aimed}/{frame}", () => PlagueMarshalArt.Nest(number, frame, aimed), new Vector2(0.5f, 5f / PlagueMarshalArt.NestHeight));
                    float up = Mathf.Clamp01(0.3f + age * 2.5f);
                    renderer.transform.localScale = new Vector3(1, up, 1);
                    if (aimed) shake += Mathf.Sin(Time.time * 70) * 0.03f;
                    HeapBar(thing, prop.Health < 255 ? prop.Health / 255f : -1, false);
                    thing.At = goal;
                    break;
                }
                case PropKind.Cap:
                {
                    // In the flood one that is whole shines: it is what to stand by. One the rats are at (Lit) keeps no
                    // one: it droops, dull and red, and shakes with them going round it until they have it down.
                    bool gnawed = prop.Lit, shines = !gnawed && SewerScene.Shown > 0.2f;
                    int number = prop.Id % 3, frame = Mathf.FloorToInt(Time.time * (shines ? 9 : 4) + prop.Id) % 6;
                    renderer.sprite = Sprites.Get($"fx/plaguecap/{number}/{shines}/{frame}/{gnawed}", () => PlagueMarshalArt.Cap(number, shines, frame, gnawed), new Vector2(0.5f, 3 / 46f));
                    if (shines) MarshalCapsLit++;
                    if (shines && Random.value < Time.deltaTime * 6) Chips(goal + new Vector3(0, 2, 0), Vector3.up, FxRamp.Gold, 1, 12, 160);
                    if (gnawed)
                    {
                        renderer.color = new Color(1, 0.55f, 0.42f);
                        shake += Mathf.Sin(Time.time * 55 + prop.Id) * 0.04f;
                        if (Time.time >= thing.SpurtAt)
                        {
                            thing.SpurtAt = Time.time + 0.45f;
                            RatWheel(goal, 0.5f, 1, 0.55f, 5, 7);
                            Hear(Sound.MarshalCarrion, goal, 0.5f);
                        }
                    }
                    thing.At = goal;
                    break;
                }
                case PropKind.Banner:
                {
                    int frame = Mathf.FloorToInt(Time.time * 9) % PlagueMarshalArt.BannerFrames;
                    renderer.sprite = Sprites.Get($"fx/plaguebanner/{frame}", () => PlagueMarshalArt.BannerStand(frame), new Vector2(13.5f / 48, 4 / 84f));
                    float down = Mathf.Clamp01(age / 0.12f);
                    renderer.transform.localScale = new Vector3(1, Mathf.Lerp(1.3f, 1, down), 1);
                    if (Random.value < Time.deltaTime * 14) Chips(goal + new Vector3(0.8f, 3.5f, 0), Vector3.up, FxRamp.Leaf, 1, 20, 90);
                    HeapBar(thing, prop.Health < 255 ? prop.Health / 255f : -1, false);
                    MarshalBannerUp = true;
                    MarshalBanners++;
                    thing.At = goal;
                    break;
                }
            }
            renderer.transform.localPosition = thing.At + new Vector3(shake, 0, 0);
            renderer.sortingOrder = FootOrder(thing.At.y - (prop.Kind == PropKind.Cap ? 0.2f : 0));
            return true;
        }

        // How much of a heap is left, once it has been hurt; share below 0: none shown.
        void HeapBar(PlagueThing thing, float share, bool copy)
        {
            if (share < 0)
            {
                if (thing.Bar != null) thing.Bar.enabled = thing.BarBack.enabled = false;
                return;
            }
            if (thing.Bar == null)
            {
                thing.BarBack = Renderer(_root.transform, "Heap bar", Shapes.Square, new Color(0.08f, 0.07f, 0.06f, 0.85f));
                thing.Bar = Renderer(_root.transform, "Heap bar", Shapes.Square, MarshalRot);
                thing.BarBack.sortingOrder = DarkOrder + 16;
                thing.Bar.sortingOrder = DarkOrder + 17;
                thing.BarBack.transform.localScale = new Vector3(26f / Ppu, 4f / Ppu, 1);
            }
            thing.Bar.enabled = thing.BarBack.enabled = true;
            var at = thing.At + new Vector3(0, -0.45f, 0);
            thing.BarBack.transform.localPosition = at;
            thing.Bar.transform.localScale = new Vector3(24f / Ppu * share, 2f / Ppu, 1);
            thing.Bar.transform.localPosition = at - new Vector3(12f / Ppu * (1 - share), 0, 0);
            thing.Bar.color = copy ? MarshalBrass : MarshalRot;
        }

        // Those no longer told of: broken, got up, taken along as it came together.
        void ClearPlagueThings()
        {
            _plagueGone.Clear();
            foreach (var pair in _plagueThings)
            {
                var thing = pair.Value;
                if (thing.Seen)
                {
                    thing.Seen = false;
                    continue;
                }
                _plagueGone.Add(pair.Key);
                Object.Destroy(thing.Renderer.gameObject);
                if (thing.Bar != null)
                {
                    Object.Destroy(thing.Bar.gameObject);
                    Object.Destroy(thing.BarBack.gameObject);
                }
                var at = thing.At;
                switch (thing.Kind)
                {
                    case PropKind.Rats when ActiveBoss is EntityView whole && whole.Boss.Id == MarshalId && whole.BossState == BossState.Scatter && Vector3.Distance(at, _self.Position) < 30:
                        BreakHeap(at, thing.Lit);
                        break;
                    case PropKind.Rats when thing.Health < 40 && _plagueHall:
                        // The last of them: it stands there again at once.
                        BreakHeap(at, thing.Lit);
                        break;
                    case PropKind.Nest when _bossInView?.Id == MarshalId && ActiveBoss is EntityView standing && !standing.IsDead && standing.BossState != BossState.Dormant:
                        // Broken: the ground about it is clean again, and a sound cap stands there (World.PlagueMarshal.cs).
                        MarshalNestsBroken++;
                        Hear(Sound.MarshalHeapBreaks, at, 1);
                        LooseRats(at, 10, 5, 0.7f, 0.4f);
                        Explode(at + new Vector3(0, 0.4f, 0), 1.2f, FxRamp.Dust, air: true);
                        Shockwave(at, 5, new Color(0.72f, 1, 0.62f), true);
                        AddFlash(at, 3, new Color(0.72f, 1, 0.62f), FlashKind.Sparkles);
                        break;
                    case PropKind.Cap when thing.Lit && _bossInView?.Id == MarshalId:
                        // Gnawed through.
                        Hear(Sound.MarshalHeapBreaks, at, 0.7f);
                        LooseRats(at, 8, 4.5f, 0.6f, 0.4f);
                        Explode(at + new Vector3(0, 0.4f, 0), 0.8f, FxRamp.Dust, air: true);
                        break;
                    case PropKind.Banner:
                        CampScene.Cleaned(at);
                        Hear(Sound.BannerFall, at, 0.9f);
                        Explode(at + new Vector3(0, 0.6f, 0), 0.9f, FxRamp.Leaf, air: true);
                        break;
                }
            }
            foreach (int id in _plagueGone) _plagueThings.Remove(id);
        }

        void BreakHeap(Vector3 at, bool copy)
        {
            MarshalHeapsBroken++;
            Hear(copy ? Sound.MarshalHelmRings : Sound.MarshalHeapBreaks, at, 1);
            LooseRats(at, 9, 5.5f, 0.8f, 0.4f);
            Explode(at + new Vector3(0, 0.4f, 0), 1.1f, copy ? FxRamp.Gold : FxRamp.Leaf, air: true);
            Chips(at, Vector3.up, copy ? FxRamp.Gold : FxRamp.Dust, 6, 18, 160);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
        }

        // ---- Its room: the floor's small mushrooms withering behind it, the air going the colour of rot while its
        // banner stands or its flood runs. ----

        bool _plagueHall;
        SpriteRenderer _marshalAir;
        float _marshalMurk;
        readonly List<(SpriteRenderer Renderer, float Since)> _withers = new List<(SpriteRenderer, float)>();
        const float WitherSeconds = 3.2f;

        void Wither(Vector3 at)
        {
            if (_withers.Count >= 24 || _client.Map.IsSolid(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y))) return;
            var renderer = Renderer(_root.transform, "Withering", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = 36;
            _withers.Add((renderer, Time.time));
        }

        void DrawPlagueGround()
        {
            _plagueHall = _client.DungeonHere?.Gate.Lair?.Id == MarshalId;
            ClearPlagueThings();
            MarshalHeapsMost = Mathf.Max(MarshalHeapsMost, MarshalHeapsDrawn);
            MarshalHeapsDrawn = MarshalCapsLit = 0;
            MarshalBannerUp = false;
            MarshalBanners = 0;
            WatchMarshalMarks();
            WatchTwinMarks();
            WatchBrands();
            UpdatePlagueFx();
            DrawRot();
            DrawSilkThreads();
            DrawTrenches();
            DrawLoads();
            DrawShelters();
            UpdateLooseRats();
            for (int i = _withers.Count - 1; i >= 0; i--)
            {
                var (renderer, since) = _withers[i];
                float age = (Time.time - since) / WitherSeconds;
                if (age >= 1)
                {
                    Object.Destroy(renderer.gameObject);
                    _withers.RemoveAt(i);
                    continue;
                }
                int step = Mathf.Min(4, Mathf.FloorToInt(age * 7));
                renderer.sprite = Sprites.Get($"fx/wither/{step}", () => PlagueMarshalArt.Withering(step), new Vector2(0.5f, 0));
                renderer.color = new Color(1, 1, 1, Mathf.Clamp01((1 - age) * 3));
            }

            bool murky = ActiveBoss is EntityView boss && boss.Boss.Id == MarshalId && !boss.IsDead && (boss.BossAttack?.Id == "plague_banner" || boss.BossAttack?.Id == "rat_flood")
                && (boss.BossState == BossState.Telegraph || boss.BossState == BossState.Recover);
            _marshalMurk = Mathf.MoveTowards(_marshalMurk, murky ? 1 : 0, Time.deltaTime * (murky ? 1.1f : 0.5f));
            if (_marshalMurk <= 0)
            {
                if (_marshalAir != null) _marshalAir.enabled = false;
                return;
            }
            if (_marshalAir == null)
            {
                _marshalAir = Renderer(_root.transform, "Rotten air", Shapes.Square, Color.clear);
                _marshalAir.transform.localScale = new Vector3(60, 40, 1);
                _marshalAir.sortingOrder = DarkOrder + 6;
            }
            _marshalAir.enabled = true;
            var camera = _camera.transform.position;
            _marshalAir.transform.localPosition = new Vector3(camera.x, camera.y, 0) - _root.transform.position;
            float breath = Settings.ReduceMotion ? 0 : 0.03f * Mathf.Sin(Time.time * 1.9f);
            _marshalAir.color = new Color(0.5f, 0.56f, 0.12f, (0.2f + breath) * _marshalMurk * (1 - Mathf.Max(CampScene.Shown, SewerScene.Shown)));
        }

        // ---- The end: the plates go down, the rats leave, the helm stays. ----

        const float MarshalLies = 2.6f;
        const float MarshalGoes = 1.4f;

        void MarshalFalls(int id, Vector3 at)
        {
            var (view, turned) = BossSectors[_marshalFaced.TryGetValue(id, out int sector) ? sector : 6];
            _marshalFaced.Remove(id);
            var renderer = Renderer(_root.transform, "The marshal, falling", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Marshal = true });
            MarshalFallen++;
            Hear(Sound.MarshalEnds, at, 1);
            LooseRats(at, 5, 4, 0.8f, 1.4f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.15f);
        }

        bool UpdateMarshalFall(Fall fall)
        {
            float age = Time.time - fall.Since, down = PlagueMarshalArt.Seconds(MarshalPose.Fall);
            if (age > down + MarshalLies + MarshalGoes)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            int frame = age >= down ? PlagueMarshalArt.FramesOf(MarshalPose.Fall) - 1 : PlagueMarshalArt.FrameAt(MarshalPose.Fall, age / down);
            if (frame != fall.Frame)
            {
                int last = fall.Frame;
                fall.Frame = frame;
                var view = fall.View;
                var at = fall.Renderer.transform.localPosition;
                fall.Renderer.sprite = Sprites.Get($"marshal/{view}/{MarshalPose.Fall}/{frame}/1", () => PlagueMarshalArt.Draw(view, MarshalPose.Fall, frame, 1), new Vector2(0.5f, PlagueMarshalArt.Floor / (float)PlagueMarshalArt.Height));
                if (last < PlagueMarshalArt.FallKneels && frame >= PlagueMarshalArt.FallKneels)
                {
                    Hear(Sound.Thump, at, 0.7f);
                    Chips(at, Vector3.up, FxRamp.Dust, 6, 14, 160);
                }
                if (frame >= PlagueMarshalArt.FallLeaves && frame < PlagueMarshalArt.FallEmpty)
                {
                    LooseRats(at, 4, 5, 1.1f, 0.4f);
                    Chips(at, Vector3.up, FxRamp.Dust, 2, 12, 140);
                }
                if (last < PlagueMarshalArt.FallEmpty && frame >= PlagueMarshalArt.FallEmpty) AddFlash(at + new Vector3(0, 0.5f, 0), 0.9f, MarshalBrass, FlashKind.Sparkles);
            }
            fall.Renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((age - down - MarshalLies) / MarshalGoes));
            return true;
        }
    }
}
