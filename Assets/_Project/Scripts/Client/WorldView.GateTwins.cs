using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The gatekeepers of the black castle, Frost and Ember (EB1, Docs/Bosses.md 쌍둥이): two bodies, one fight.
    // They stand frozen back to back before the black gate until someone comes, and burst out of the ice and the ash
    // together. Frost is left-handed and all glass; Ember right-handed and all coals. What each does alone has its own
    // wind-up; what they do together they wind up together. A body whose health runs out goes down on one knee, its
    // light out and then beating faster and faster, and rises if the other has not gone down by then. ----
    sealed partial class WorldView
    {
        const string FrostId = "gate_twins";
        const string EmberId = "gate_twins_ember";
        const float TwinReviveSeconds = 1f;

        static readonly Color TwinFrostBright = new Color(0.89f, 0.97f, 1f);
        static readonly Color TwinFrost = new Color(0.43f, 0.77f, 0.94f);
        static readonly Color TwinEmberBright = new Color(1f, 0.93f, 0.61f);
        static readonly Color TwinEmber = new Color(1f, 0.54f, 0.13f);

        // By body: the way it faced last and which it is (for its fall), how long it lies down in all, when it rose, and
        // when the beat of its light sounds next.
        readonly Dictionary<int, (int Sector, bool Ember, GateTwinsPose Pose, int Frame, float Feet)> _twinFaced = new Dictionary<int, (int, bool, GateTwinsPose, int, float)>();
        // The pose each of the fallen was thrown out of.
        readonly Dictionary<Fall, (GateTwinsPose Pose, int Frame)> _twinFell = new Dictionary<Fall, (GateTwinsPose, int)>();
        readonly Dictionary<int, float> _twinDown = new Dictionary<int, float>();
        readonly Dictionary<int, float> _twinRise = new Dictionary<int, float>();
        readonly Dictionary<int, float> _twinPulseAt = new Dictionary<int, float>();

        float _twinCharged = -1;

        static bool IsGateTwin(string id) => id == FrostId || id == EmberId;
        static bool IsEmber(string id) => id == EmberId;
        static FxRamp TwinRamp(bool ember) => ember ? FxRamp.Fire : FxRamp.Cold;
        static Color TwinColor(bool ember) => ember ? TwinEmber : TwinFrost;
        static Color TwinBright(bool ember) => ember ? TwinEmberBright : TwinFrostBright;

        // The wind-up and blow of an attack; one it does not know by name by its shape.
        static void TwinPoses(BossAttack attack, out GateTwinsPose windUp, out GateTwinsPose blow)
        {
            if (GateTwinsArt.PosesOf(attack.Id, out windUp, out blow)) return;
            blow = attack.Shape switch
            {
                AttackShape.Line or AttackShape.Cross => GateTwinsPose.LanceThrust,
                AttackShape.Charge or AttackShape.Trail => GateTwinsPose.RushSlide,
                AttackShape.Cone => GateTwinsPose.SweepCut,
                _ => GateTwinsPose.ShardPlant,
            };
            windUp = GateTwinsArt.WindUpOf(blow);
        }

        // The frame of a blow so many seconds after the given one of its frames, each for its own time; -1 past its end.
        static int TwinBlowFrame(GateTwinsPose blow, int from, float seconds)
        {
            for (int f = from; f < GateTwinsArt.FramesOf(blow); f++)
            {
                seconds -= GateTwinsArt.FrameSeconds(blow, f);
                if (seconds < 0) return f;
            }
            return -1;
        }

        // Whether its blow is still coming down: it lets that finish before it goes on.
        static bool TwinLands(Body body, BossAttack attack, float since)
        {
            if (body.BossState != BossState.Recover || attack == null) return false;
            TwinPoses(attack, out _, out var blow);
            int f = TwinBlowFrame(blow, Mathf.Max(0, GateTwinsArt.StrikeFrame(blow)), since);
            return f >= 0 && GateTwinsArt.Landing(blow, f);
        }

        void AnimateGateTwin(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            bool ember = IsEmber(body.Id);
            int id = body.EntityId;
            float since = Time.time - body.BossSince;
            var m = MotionOf<TwinMotion>(body);
            int sector = Steady(m, facing);
            int walk = TwinWalks(body, m, ember, body.BossState == BossState.Approach);
            var pose = GateTwinsPose.Idle;
            _twinLooks.Remove(id);
            int frame = 0;
            float winds = 0;
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                // Frozen, only the glint on its shell moving; woken, the shell cracks, bursts, and the sword comes up.
                if (body.BossState == BossState.Dormant)
                {
                    pose = GateTwinsPose.Asleep;
                    frame = Mathf.FloorToInt(Time.time * 4 + (ember ? 3 : 0)) % GateTwinsArt.FramesOf(pose);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = GateTwinsPose.Enter;
                    frame = GateTwinsArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            // Worn out by its finisher (BossTired): down, fighting for breath, and up again at the end of it.
            else if (body.BossState == BossState.Groggy) (pose, frame) = BossTired.GateTwins(TiredOf(body));
            else if (body.BossState == BossState.Down)
            {
                pose = GateTwinsPose.Downed;
                frame = GateTwinsArt.FrameAt(pose, Mathf.Clamp01(since / (_twinDown.TryGetValue(id, out float whole) ? Mathf.Max(0.1f, whole) : World.TwinDownSeconds)));
            }
            else if (body.BossState == BossState.Stun)
            {
                // Its finisher broken on them: both go down, and only breathe.
                pose = GateTwinsPose.Broken;
                float down = GateTwinsArt.BrokenFall * 0.06f;
                frame = since < down ? Mathf.FloorToInt(since / 0.06f) : GateTwinsArt.BrokenFall + Mathf.FloorToInt((since - down) / 0.16f) % GateTwinsArt.BrokenBreath;
                // The helm up first, and on its feet again as it is over, unless it is worn out besides.
                float up = StaysDown(body, World.StunSeconds) ? -1 : since - (World.StunSeconds - GateTwinsArt.BrokenRise * GateTwinsArt.BrokenRiseSeconds);
                if (up >= 0) frame = GateTwinsArt.BrokenFall + GateTwinsArt.BrokenBreath + Mathf.Min(GateTwinsArt.BrokenRise - 1, Mathf.FloorToInt(up / GateTwinsArt.BrokenRiseSeconds));
            }
            else if (_twinRise.TryGetValue(id, out float rose) && Time.time - rose < TwinReviveSeconds)
            {
                pose = GateTwinsPose.Revive;
                frame = GateTwinsArt.FrameAt(pose, (Time.time - rose) / TwinReviveSeconds);
            }
            else if (body.BossState == BossState.Roar)
            {
                pose = GateTwinsPose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < GateTwinsArt.RoarRise ? rise : GateTwinsArt.RoarRise + Mathf.FloorToInt(Time.time * 10) % (GateTwinsArt.FramesOf(pose) - GateTwinsArt.RoarRise);
            }
            else if (body.BossState == BossState.Recover && attack != null && SceneOf("gate_twins", attack.Id) is TwinScene scene && scene.Runs)
            {
                // Through all of a finisher the swords stay up as they were for it, and come down as each part of it falls.
                TwinPoses(attack, out var held, out var blow);
                int f = TwinBlowFrame(blow, Mathf.Max(0, GateTwinsArt.StrikeFrame(blow)), Time.time - scene.StruckAt);
                int last = GateTwinsArt.FramesOf(held);
                if (f >= 0 && Time.time - scene.StruckAt < 0.45f) (pose, frame) = (blow, f);
                else if (held == GateTwinsPose.VowCross)
                {
                    // Back to back and round: its feet go as far as the floor under them does.
                    Walks(body, m, moving);
                    (pose, frame) = (GateTwinsPose.VowTurn, (Mathf.FloorToInt(m.Ran / (ember ? 1.5f : 1.1f) * 8) + Mathf.FloorToInt(Time.time * 10) % 2) % 8);
                }
                else (pose, frame) = (held, last - 1 - Mathf.FloorToInt(Time.time * 10) % 4);
            }
            else if (body.BossState == BossState.Charge || TwinSliding(body) && body.BossState == BossState.Telegraph)
            {
                // Sliding low over the ice behind the point of its sword.
                pose = GateTwinsPose.Slide;
                frame = Mathf.FloorToInt(Time.time * 12) % GateTwinsArt.FramesOf(pose);
            }
            else if (walk >= 0 && body.BossState != BossState.Telegraph && !TwinLands(body, attack, since))
            {
                // Frost goes in short slides, low before its sword, and checks itself on its toes; Ember leaps from one
                // foot to the other and comes down on its heel.
                (pose, frame) = (GateTwinsPose.Walk, walk);
            }
            else if (body.BossState == BossState.Telegraph && attack != null)
            {
                TwinPoses(attack, out var windUp, out var blow);
                float telegraph = TelegraphOf(body, attack);
                float progress = Mathf.Clamp01(since / telegraph);
                int strike = GateTwinsArt.StrikeFrame(blow);
                float swing = strike * GateTwinsArt.FrameSeconds(blow, 0);
                float wound = 1 - Mathf.Min(0.5f, swing / telegraph);
                if (progress < wound)
                {
                    (pose, frame) = (windUp, GateTwinsArt.FrameAt(windUp, progress / wound));
                    winds = (wound - progress) * telegraph;
                }
                else
                {
                    int f = TwinBlowFrame(blow, 0, (progress - wound) * telegraph);
                    (pose, frame) = (blow, f < 0 ? Mathf.Max(0, strike - 1) : Mathf.Min(Mathf.Max(0, strike - 1), f));
                }
            }
            else if (body.BossState == BossState.Recover && attack != null)
            {
                TwinPoses(attack, out _, out var blow);
                int f = TwinBlowFrame(blow, Mathf.Max(0, GateTwinsArt.StrikeFrame(blow)), since);
                if (f >= 0) (pose, frame) = (blow, f);
            }

            int strikes = GateTwinsArt.StrikeFrame(pose);
            bool blows = strikes > 0 && pose != GateTwinsPose.Enter && pose != GateTwinsPose.Revive, struck = blows && frame >= strikes;
            if (struck && frame == strikes) m.StruckAt = Time.time;
            // It turns through one view after another; by the strike it faces where that lands.
            int aside = 0;
            bool strides = pose == GateTwinsPose.Walk && walk % GateTwinsArt.StepFrames < GateTwinsArt.StepGoes, stands = !dead && !strides && (pose == GateTwinsPose.Idle || pose == GateTwinsPose.Walk);
            bool hurts = stands && pose == GateTwinsPose.Idle && body.BossState != BossState.Dormant && SinceFlinch(m, body, TwinFlinchEvery) < GateTwinsArt.WinceFrames * GateTwinsArt.WinceSeconds;
            if (!stands || hurts) m.Stage = -1;
            if (dead) sector = m.Shown < 0 ? sector : m.Shown;
            else if (hurts) sector = m.Shown < 0 ? m.Shown = sector : m.Shown;
            else if (stands)
            {
                int turn = TwinTurns(m, sector, ember);
                if (turn >= 0) (pose, frame) = (GateTwinsPose.Turn, turn);
                sector = m.Shown;
            }
            else if (strides)
            {
                int goal = sector, k = walk % GateTwinsArt.StepFrames;
                sector = TwinStrides(m, goal, walk, ember);
                if (k > 3) aside = TwinLooksAside(m, goal);
            }
            else if (pose == GateTwinsPose.Enter || pose == GateTwinsPose.Asleep || struck && (m.Pose != (int)pose || m.Frame < strikes)) m.Shown = sector;
            else sector = TurnTo(m, sector, blows && !struck || pose == GateTwinsPose.Slide ? 0 : winds > 0 ? Mathf.Min(1, winds) : 1);

            if (pose == GateTwinsPose.Idle && !dead)
            {
                // Two slow breaths and its habit; both faster after a blow, and Ember always faster than Frost.
                bool spent = Time.time - m.StruckAt < TwinPants;
                frame = GateTwinsArt.IdleAt(Breathes(m, m.Pose == (int)GateTwinsPose.Idle, ember ? spent ? 3.2f : 4.4f : spent ? 4 : 5.3f), ember);
                if (hurts) (pose, frame) = (GateTwinsPose.Wince, Mathf.Min(GateTwinsArt.WinceFrames - 1, Mathf.FloorToInt((Time.time - m.FlinchAt) / GateTwinsArt.WinceSeconds)));
            }

            bool begins = pose != (GateTwinsPose)m.Pose;
            if (!dead) frame = TwinJoint(m, pose, frame, winds, ember);
            // The same step with the helm turned aside (GateTwinsArt.PoseOf).
            if (aside != 0 && frame < GateTwinsArt.JointBase) frame += (aside > 0 ? 1 : 2) * GateTwinsArt.WalkFrames;
            if (!dead) _twinFaced[id] = (sector, ember, pose, frame, body.Feet);
            var (view, turned) = BossSectors[sector];
            int phase = TwinPhase(pose, frame, Mathf.Clamp(body.BossPhase, 1, 3));
            if (!dead) _twinLooks[id] = (view, pose, frame, phase);
            int code = 1200000 + ((((((int)pose * 8 + (int)view) * 4096 + frame) * 4 + phase) * 2 + (turned ? 1 : 0)) * 2 + (ember ? 1 : 0));
            if (code == body.Frame) return;
            // The blade cutting the air as the blow begins.
            if (begins && blows && !struck) HearSwing(body, 0.8f);
            body.Frame = code;
            string key = $"gatetwin/{(ember ? "e" : "f")}/{view}/{(frame < GateTwinsArt.JointBase ? pose.ToString() : "J")}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => GateTwinsArt.Draw(view, pose, frame, ember, phase);
            var pivot = new Vector2(0.5f, GateTwinsArt.Floor / (float)GateTwinsArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            // Its white copy only when a blow lights it up or it leaves its shape behind.
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + GateTwinsArt.BodyHeight / (float)Sprites.PixelsPerUnit;
        }

        // While it winds up: frost or sparks drawn to the blade; sliding, shapes of itself left behind; down, its light
        // beating quicker and quicker as its time to rise comes near.
        void GateTwinsExtras(Body body, EntityView view)
        {
            bool ember = IsEmber(body.Id);
            var ramp = TwinRamp(ember);
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            WatchTread(body, ember, view.BossState);
            TwinsOverlap(body, ember);
            if (view.BossState == BossState.Charge || TwinSliding(body))
            {
                TwinEcho(body, ember);
                return;
            }
            body.Echoing = false;
            if (view.BossState == BossState.Down)
            {
                float whole = since + view.DownSeconds;
                _twinDown[view.Id] = whole;
                float near = Mathf.Clamp01(since / Mathf.Max(0.1f, whole));
                if (puff && Random.value < 0.15f + 0.85f * near)
                    Chips(feet + (Vector3)(Random.insideUnitCircle * (1.4f - 0.6f * near)), Vector3.up, ramp, 1, 10 + 10 * near, 40);
                if (!_twinPulseAt.TryGetValue(view.Id, out float at) || Time.time >= at)
                {
                    _twinPulseAt[view.Id] = Time.time + Mathf.Lerp(1.4f, 0.3f, near);
                    Hear(Sound.GateRevivePulse, feet, 0.45f + 0.5f * near);
                    AddFlash(feet + new Vector3(0, 0.8f, 0), 0.9f + near, TwinColor(ember), FlashKind.Ring);
                }
                return;
            }
            // Its light over the floor as it goes: a flake or a spark now and then.
            if (puff && view.BossState != BossState.Dormant && Random.value < 0.12f)
                Chips(feet + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.4f, 2f), 0), ember ? Vector3.up : Vector3.down, ramp, 1, 8, 40);
            var attack = view.BossAttack;
            if (view.BossState != BossState.Telegraph || attack == null) return;
            // The finishers gather with a sound of their own, once for the two.
            if (!ember && _twinCharged != body.BossSince)
            {
                _twinCharged = body.BossSince;
                if (attack.Id == "frost_mirror") Hear(Sound.GateMirrorCharge, feet, 1);
                else if (attack.Id == "door_vow") Hear(Sound.GateVowCharge, feet, 1);
            }
            if (!puff) return;
            float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
            var hand = feet + new Vector3(0, 1.5f, 0) - ahead * 0.5f;
            Chips(hand + (Vector3)(Random.insideUnitCircle * 0.6f), Vector3.up * 0.4f, ramp, 1, 8, 120);
            // The heaviest: the light drawn in from all round, the hall shaking more and more.
            if (attack.Warning == AttackWarning.Strong || attack.Id == "ice_and_ash")
            {
                var from = (Vector3)(Random.insideUnitCircle.normalized * 2.4f);
                Chips(feet + new Vector3(0, 1.2f, 0) + from, -from, ramp, 2, 26, 20);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.07f * progress);
            }
        }

        // Shapes of itself left along its slide, each fading where it stands, spaced by distance.
        void TwinEcho(Body body, bool ember)
        {
            if (WhiteOf(body) == null) return;
            var now = body.Shape.transform.position - _root.transform.position;
            if (!body.Echoing)
            {
                body.Echoing = true;
                body.EchoFrom = now;
                Hear(ember ? Sound.GateEmbers : Sound.GateIceCrack, body.Position, 0.7f);
                return;
            }
            const float apart = 0.8f;
            var step = now - body.EchoFrom;
            float distance = step.magnitude;
            int count = Mathf.Min(10, Mathf.FloorToInt(distance / apart));
            for (int k = 1; k <= count; k++)
            {
                body.Echoes++;
                var color = Faded(body.Echoes % 2 == 0 ? TwinColor(ember) : TwinBright(ember), 0.45f);
                TwinGhost(body, body.EchoFrom + step * (k * apart / distance), color, 0.4f);
            }
            if (count > 0) body.EchoFrom = distance > 10 * apart ? now : body.EchoFrom + step * (count * apart / distance);
            if (Time.time < body.EchoAt) return;
            body.EchoAt = Time.time + 0.06f;
            Chips(body.Position, body.LastPosition - body.Position, TwinRamp(ember), 2, 14, 60);
        }

        void TwinGhost(Body body, Vector3 at, Color color, float life)
        {
            if (WhiteOf(body) == null) return;
            var ghost = Renderer(_root.transform, "Gate twin afterimage", body.Glow.sprite, color);
            ghost.transform.localPosition = at;
            ghost.flipX = body.Shape.flipX;
            ghost.sortingOrder = body.Shape.sortingOrder - 1;
            _bits.Add(new Bit { Renderer = ghost, Velocity = Vector3.zero, Color = color, Life = life });
        }

        // Its way in, each new frame: the shell cracking, then bursting (both at once: one sound for the two), and the
        // sword held up with a roar.
        void GateTwinEntrance(Body body, int frame, int last, bool puff)
        {
            bool ember = IsEmber(body.Id);
            var middle = body.Position + new Vector3(0, 1.3f, 0);
            if (last < 0 && !ember) Hear(Sound.GateEntrance, body.Position, 1);
            if (frame < GateTwinsArt.EnterBurst)
            {
                if (puff) Chips(middle + (Vector3)(Random.insideUnitCircle * 0.7f), Vector3.down, TwinRamp(ember), 1, 10, 60);
                return;
            }
            if (last < GateTwinsArt.EnterBurst)
            {
                Chips(middle, Vector3.up, TwinRamp(ember), 14, 30, 360);
                Chips(middle, Vector3.up, ember ? FxRamp.Smoke : FxRamp.Mist, 6, 22, 360);
                AddFlash(middle, 1.6f, TwinBright(ember), FlashKind.Impact);
                AddFlash(body.Position, 2.4f, TwinColor(ember), FlashKind.Ring);
                Thud(body, 0.25f, 0.8f);
            }
            if (last < GateTwinsArt.EnterRaised && frame >= GateTwinsArt.EnterRaised)
            {
                AddFlash(middle + new Vector3(0, 1.4f, 0), 1.1f, TwinBright(ember), FlashKind.Sparkles);
                if (!ember) HearRoar(FrostId, body.Position, 0.9f);
            }
        }

        // One of the two going down, rising, or the two changing places; false for any other sign.
        bool ShowTwinCue(SimEvent e, Body body)
        {
            if (e.Amount == World.CueBrandBurst)
            {
                BrandBursting(e);
                return true;
            }
            if (e.Amount != World.CueFall && e.Amount != World.CueRise && e.Amount != World.CueSwap) return false;
            if (body == null || !IsGateTwin(body.Id)) return true;
            bool ember = IsEmber(body.Id);
            var at = new Vector3(e.Position.X, e.Position.Y, 0);
            var middle = at + new Vector3(0, 1.2f, 0);
            if (e.Amount == World.CueSwap)
            {
                // Its shape left where it stood, and a flash where it steps out.
                TwinGhost(body, body.Shape.transform.position - _root.transform.position, Faded(TwinBright(ember), 0.8f), 0.6f);
                LeaveHalves(body.Position + new Vector3(0, -body.Feet, 0), at, ember);
                Chips(body.Position + new Vector3(0, 1.2f, 0), Vector3.up, TwinRamp(ember), 8, 20, 360);
                AddFlash(middle, 1.5f, TwinBright(ember), FlashKind.Burst);
                AddFlash(at, 2f, TwinColor(ember), FlashKind.Ring);
                Hear(ember ? Sound.GateEmbers : Sound.GateIceCrack, at, 0.9f);
                return true;
            }
            if (e.Amount == World.CueFall)
            {
                _twinDown.Remove(e.Source);
                _twinPulseAt[e.Source] = Time.time + 1f;
                ShowBanner(ember ? "잿불이 쓰러졌다! 다시 일어서기 전에 서리도 쓰러뜨려라" : "서리가 쓰러졌다! 다시 일어서기 전에 잿불도 쓰러뜨려라");
                Hear(ember ? Sound.GateEmbers : Sound.GateIceCrack, at, 1);
                Hear(Sound.Thump, at, 1);
                Chips(middle, Vector3.up, TwinRamp(ember), 12, 24, 360);
                AddFlash(middle, 1.6f, TwinBright(ember), FlashKind.Impact);
                Shockwave(at, 3, TwinColor(ember), bold: true);
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.12f);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f);
                return true;
            }
            _twinRise[e.Source] = Time.time;
            _twinDown.Remove(e.Source);
            _twinPulseAt.Remove(e.Source);
            ShowBanner(ember ? "잿불이 다시 일어섰다!" : "서리가 다시 일어섰다!");
            Hear(Sound.GateRevived, at, 1);
            Chips(at, Vector3.up, TwinRamp(ember), 14, 30, 120);
            AddFlash(middle, 1.8f, TwinBright(ember), FlashKind.Burst);
            Shockwave(at, 3.5f, TwinColor(ember), bold: true);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f);
            return true;
        }

        // Where one of their blows lands; false for anyone else's.
        bool GateTwinsLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (!IsGateTwin(boss)) return false;
            bool ember = IsEmber(boss);
            var ramp = TwinRamp(ember);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = new BossContext { Ramp = ramp, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Shake(float most)
            {
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, most);
            }
            // Its own colour over the shape, and nothing else of the shared landing: the rest is what stands up.
            void Lay(bool wave = false) => BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: wave);
            void Crack(float volume) => HearOnce(ref ember ? ref _twinHeardFire : ref _twinHeardIce, ember ? Sound.GateEmbers : Sound.GateIceCrack, at, volume);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            string beat = BeatOf(hazard)?.Id;
            string own = EmberBlow(hazard);
            id = own ?? AsLaid(hazard, id);
            if (IsStorm(BeatOf(hazard)))
            {
                StormLands(hazard, ember);
                return true;
            }
            if (beat == null && hazard.Shape != HazardShape.Circle && hazard.Shape != HazardShape.Cone && hazard.Shape != HazardShape.Line) return false;
            if (own != null) EmberLands(hazard, own, ember, at, along);
            switch (id)
            {
                case "ice_lance":
                    // A lance of ice down the line, blades breaking up through the floor behind it.
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false, strength: ember ? 0.28f : 0.4f);
                    if (hazard.Shape == HazardShape.Line) LanceFlies(at, along, hazard, ember);
                    else StandOver(hazard, ember);
                    Shake(0.14f);
                    Crack(0.8f);
                    return true;
                case "frost_rush":
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false, strength: hazard.Shape == HazardShape.Line ? 0.35f : (float?)null);
                    if (hazard.Shape == HazardShape.Line) RushPasses(at, along, hazard, ember);
                    else StandOver(hazard, ember);
                    Shake(0.16f);
                    Crack(0.8f);
                    return true;
                case "frost_sweep":
                case "ember_sweep":
                    // The blade through the wedge: ice standing up behind it, or fire (Ember's own is laid by EmberLands).
                    if (own == null) Lay();
                    if (hazard.Shape == HazardShape.Cone)
                    {
                        if (own == null) TwinSweep(at, along, hazard, ember);
                        Hear(Sound.Hit, at, 0.7f);
                    }
                    else if (own == null)
                    {
                        if (hazard.Shape == HazardShape.Circle) Tread(at, ember, hazard.Id, 1);
                        StandOver(hazard, ember);
                    }
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.05f);
                    Shake(0.18f);
                    Crack(0.8f);
                    return true;
                case "ember_spiral":
                    if (own == null)
                    {
                        Lay();
                        StandOver(hazard, ember);
                    }
                    Shake(0.08f);
                    Crack(0.55f);
                    return true;
                case "cinder_fall":
                case "fire_wall":
                    if (own == null)
                    {
                        Lay();
                        StandOver(hazard, ember);
                    }
                    Shake(0.15f);
                    Crack(0.85f);
                    return true;
                case "ice_shard":
                case "bound_cord":
                    Lay(wave: hazard.Shape == HazardShape.Circle);
                    if (hazard.Shape == HazardShape.Circle) AddBossFx(ember ? BossFx.FireCall : BossFx.CrystalRing, at, c);
                    StandOver(hazard, ember);
                    if (id == "ice_shard") _shardTill = Time.time + 0.7f;
                    Shake(0.15f);
                    Crack(0.85f);
                    return true;
                case "mirror_step":
                    Lay(wave: hazard.Shape == HazardShape.Circle && !TwinWaits);
                    if (hazard.Shape == HazardShape.Circle)
                    {
                        StepPieces(at, hazard.Size, ember, hazard.Id);
                        LowSmoke(at, hazard.Size, ember);
                        Tread(at, ember, hazard.Id, 0.8f);
                    }
                    else StandOver(hazard, ember);
                    Shake(0.15f);
                    Crack(0.85f);
                    return true;
                case "ice_and_ash":
                    // Half the hall: its own light over all of it, blades of it standing up out of the floor.
                    BlastLanded(hazard, ramp, chunks: false, light: false, wave: false);
                    StandOver(hazard, ember);
                    if (ember && hazard.Shape == HazardShape.Cone) AshAlong(at, along, hazard.Width);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.1f);
                    Shake(0.35f);
                    Crack(1);
                    Hear(Sound.Boom, at, 0.8f);
                    return true;
                case World.FrostMirror:
                {
                    // Shafts out of the two nights: the light down each and a few blades along it. What the glass itself
                    // does as its crack is struck is its place's (WorldView.GateTwins.Ultimates.cs).
                    Lay();
                    if (IsGlassCrack(beat))
                    {
                        (SceneOf(hazard) as MirrorScene)?.Strike();
                        Shake(beat == "break" ? 0.45f : 0.2f);
                        HearOnce(ref _twinHeardFire, Sound.GateMirrorFire, at, 0.8f);
                        return true;
                    }
                    if (hazard.Shape == HazardShape.Line)
                    {
                        int k = 0;
                        for (float d = 2; d < hazard.Size; d += 4.2f, k++) StandShard(at + along * d + new Vector3(-along.y, along.x, 0) * ((k % 2 == 0 ? 0.24f : -0.24f) * hazard.Width), ember, Time.time + 0.004f * d, hazard.Id * 7 + k);
                    }
                    else if (hazard.Shape == HazardShape.Circle) StandOver(hazard, ember);
                    Shake(0.22f);
                    Crack(0.8f);
                    return true;
                }
                case World.DoorVow:
                    if (IsVowSill(beat)) return true;
                    if (hazard.Shape == HazardShape.Ring)
                    {
                        // The whole hall, all but the light through the cracks: drawn by its place, for the shared fire
                        // would burn over the light too.
                        (SceneOf(hazard) as VowScene)?.Shut(hazard, beat);
                        ScreenFlash(new Color(1, 1, 1, 0.16f), 0.1f);
                        if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.1f);
                        Shake(0.4f);
                        HearOnce(ref _twinHeardDoor, Sound.GateDoorSlam, at, 1);
                        return true;
                    }
                    Lay();
                    StandOver(hazard, ember);
                    Shake(0.15f);
                    Crack(0.8f);
                    return true;
            }
            // The roar's circle and anything else: the shared landing.
            return false;
        }

        float _twinHeardIce = -1, _twinHeardFire = -1, _twinHeardDoor = -1;

        // ---- Their fall, the two together: back, down on one knee with the points of the swords held out to each other,
        // the light going out, and the body gone to ice or to ash. ----

        const float TwinFallLie = 1.2f;
        const float TwinFallFade = 1f;
        // The first frame of the fall drawn as it is; those before it come out of the pose it was in.
        const int TwinFallFrom = 2;
        // Fallen where it knelt already: on from the frame of the fall it is as low in, over so many.
        const int TwinFallKnelt = 7;

        void GateTwinFalls(int id, Vector3 at)
        {
            var (sector, ember) = _twinFaced.TryGetValue(id, out var faced) ? (faced.Sector, faced.Ember) : (6, false);
            // Where its picture stood, under its middle: it does not jump up as it dies.
            at.y -= faced.Feet;
            _twinDown.Remove(id);
            _twinRise.Remove(id);
            _twinPulseAt.Remove(id);
            _twinFaced.Remove(id);
            var (view, turned) = BossSectors[sector];
            var renderer = Renderer(_root.transform, "Fallen gate twin", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            var fall = new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Twin = true, Ember = ember };
            _falls.Add(fall);
            _twinFell[fall] = (faced.Pose, faced.Frame);
            Hear(ember ? Sound.GateEmbers : Sound.GateIceCrack, at, 1);
            if (!ember) HearRoar(FrostId, at, 0.8f);
            AddFlash(at + new Vector3(0, 1.4f, 0), 1.5f, TwinBright(ember), FlashKind.Impact);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            ScreenFlash(Faded(TwinBright(ember), 0.25f), 0.15f);
        }

        // One frame of a fall; false once gone.
        bool UpdateTwinFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            float down = GateTwinsArt.Seconds(GateTwinsPose.Die);
            if (age > down + TwinFallLie + TwinFallFade)
            {
                Object.Destroy(fall.Renderer.gameObject);
                _twinFell.Remove(fall);
                return false;
            }
            int frames = GateTwinsArt.FramesOf(GateTwinsPose.Die);
            int frame = age >= down ? frames - 1 : GateTwinsArt.FrameAt(GateTwinsPose.Die, age / down);
            var at = fall.Renderer.transform.localPosition;
            bool ember = fall.Ember;
            if (frame != fall.Frame)
            {
                int last = fall.Frame;
                fall.Frame = frame;
                var view = fall.View;
                // Thrown out of the pose it was in.
                bool known = _twinFell.TryGetValue(fall, out var was);
                int from = known && was.Pose == GateTwinsPose.Downed ? TwinFallKnelt : TwinFallFrom;
                int drawn = frame < from && known ? GateTwinsArt.JointFrame(was.Pose, was.Frame, GateTwinsPose.Die, from, frame + 1, from) : frame;
                fall.Renderer.sprite = Sprites.Get($"gatetwin/{(ember ? "e" : "f")}/{view}/{GateTwinsPose.Die}/{drawn}/1", () => GateTwinsArt.Draw(view, GateTwinsPose.Die, drawn, ember, 1),
                    new Vector2(0.5f, GateTwinsArt.Floor / (float)GateTwinsArt.Height));
                if (last < GateTwinsArt.FallKnelt && frame >= GateTwinsArt.FallKnelt)
                {
                    Hear(Sound.Thump, at, 1);
                    Bits(at, Vector3.up, TwinColor(ember), 4);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.15f);
                }
                if (last < GateTwinsArt.FallDark && frame >= GateTwinsArt.FallDark)
                {
                    Hear(ember ? Sound.GateEmbers : Sound.GateIceCrack, at, 0.8f);
                    AddFlash(at + new Vector3(0, 1, 0), 1.4f, TwinColor(ember), FlashKind.Ring);
                }
                // Coming apart: flakes falling off it, or sparks and smoke going up.
                if (frame >= GateTwinsArt.FallDark)
                    Chips(at + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 1.6f), 0), ember ? Vector3.up : Vector3.down, ember ? FxRamp.Smoke : FxRamp.Cold, 1, 14, 60);
            }
            fall.Renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((age - down - TwinFallLie) / TwinFallFade));
            return true;
        }

        // ---- The cord that binds the two (HazardShape.Cord): half ice, half fire, laid from one to the other in pieces of
        // two tiles, trembling the more the further apart they are. ----

        // For the playtests.
        public int CordsShown { get; private set; }

        void DrawCord(List<SpriteRenderer> parts, HazardState cord)
        {
            foreach (var p in parts) p.enabled = false;
            const float piece = GateTwinsArt.CordWidth / 16f;
            float strain = Mathf.Clamp01(cord.Size / 14);
            int step = Mathf.RoundToInt(strain * 3);
            int frame = Mathf.FloorToInt(Time.time * 10) % GateTwinsArt.CordFrames;
            var turn = Quaternion.Euler(0, 0, Mathf.Atan2(cord.Direction.Y, cord.Direction.X) * Mathf.Rad2Deg);
            int count = Mathf.Max(1, Mathf.CeilToInt(cord.Size / piece));
            float each = cord.Size / count;
            for (int i = 0; i < count; i++)
            {
                var part = Part(parts, i, DarkOrder + 14);
                var at = cord.Position + cord.Direction * ((i + 0.5f) * each) + new Vec2(0, 0.7f);
                // One twist all along it.
                int shown = frame;
                part.sprite = Sprites.Centered($"fx/gatecord/{shown}/{step}", () => GateTwinsArt.Cord(shown, step / 3f));
                part.transform.localPosition = new Vector3(at.X, at.Y, 0);
                part.transform.localRotation = turn;
                part.transform.localScale = new Vector3(Mathf.Max(0.01f, each / piece), 1, 1);
                part.color = Color.white;
            }
        }

        // ---- Their hall: the black castle's gate standing in its upper wall, its marks blazing while the two make their
        // vow, and the wall of ice between them coming down at the second phase. ----

        SpriteRenderer _blackGate;
        DungeonInstance _gateHall;
        float _gateGlow;
        readonly List<(SpriteRenderer Renderer, float Since, int Variant)> _iceBreaks = new List<(SpriteRenderer, float, int)>();
        bool _iceStood;
        const float IceBreakSeconds = 0.7f;

        // For the playtests: the gate is drawn, and the pieces of the wall coming down now.
        public bool BlackGateShown => _blackGate != null && _blackGate.enabled;
        public int IceBreaksShown => _iceBreaks.Count;

        // How long the fallen one lies in all (12 seconds when the player fights alone, 8 with others).
        public float TwinDownWhole(int id) => _twinDown.TryGetValue(id, out float whole) ? Mathf.Max(0.1f, whole) : World.TwinDownSeconds;

        void DrawGateHall()
        {
            var hall = _client.DungeonHere;
            if (hall?.Gate.Lair == null || !IsGateTwin(hall.Gate.Lair.Id)) hall = null;
            if (hall != _gateHall)
            {
                _gateHall = hall;
                _iceStood = false;
                ClearHallHalves();
                if (_blackGate != null) _blackGate.enabled = false;
                if (hall != null)
                {
                    StandBlackGate();
                    LayHallHalves();
                }
            }
            if (hall != null)
            {
                bool vow = SceneNow is VowScene;
                _gateGlow = Mathf.MoveTowards(_gateGlow, vow ? 1 : 0.25f, Time.deltaTime * (vow ? 0.6f : 1.5f));
                if (_blackGate != null)
                {
                    int step = Mathf.RoundToInt(_gateGlow * 6);
                    _blackGate.sprite = Sprites.Get($"fx/blackgate/{step}", () => GateTwinsArt.BlackGate(step / 6f), new Vector2(0.5f, 0));
                }
                WatchIceWall(hall);
            }
            DrawLikenesses();
            DrawSeam();
            for (int i = _iceBreaks.Count - 1; i >= 0; i--)
            {
                var (piece, since, variant) = _iceBreaks[i];
                float t = (Time.time - since) / IceBreakSeconds;
                if (t >= 1)
                {
                    Object.Destroy(piece.gameObject);
                    _iceBreaks.RemoveAt(i);
                    continue;
                }
                int step = Mathf.Clamp(Mathf.FloorToInt(t * 8), 0, 7);
                piece.sprite = Sprites.Get($"fx/icewallbreak/{variant}/{step}", () => GateTwinsArt.IceWallBreak(step / 8f, variant), new Vector2(0.5f, 0.25f));
            }
        }

        // The gate in the wall straight above the hall's middle: its foot on the first row that is wall (the wall of ice
        // is none of that).
        void StandBlackGate()
        {
            var shape = _client.GroundAt(_client.Position);
            if (shape == null)
            {
                _gateHall = null;
                return;
            }
            int x = Mathf.FloorToInt(shape.Middle.X), y = Mathf.FloorToInt(shape.Middle.Y);
            for (int up = 0; up < 24 && (_client.Map[x, y] == TileType.IceColumn || !_client.Map.IsSolid(x, y)); up++) y++;
            if (_blackGate == null) _blackGate = Renderer(_root.transform, "Black gate", null, Color.white);
            _blackGate.enabled = true;
            _blackGate.transform.localPosition = new Vector3(x + 0.5f, y, 0);
            _blackGate.sortingOrder = FootOrder(y);
        }

        void WatchIceWall(DungeonInstance hall)
        {
            bool stands = false;
            foreach (var (_, x, y, _, from) in hall.Layout.Shifts)
                if (from == TileType.IceColumn && _client.Map[x, y] == TileType.IceColumn) stands = true;
            if (_iceStood && !stands)
            {
                foreach (var (_, x, y, _, from) in hall.Layout.Shifts)
                {
                    if (from != TileType.IceColumn) continue;
                    var at = new Vector3(x + 0.5f, y, 0);
                    var piece = Renderer(_root.transform, "Ice wall breaking", null, Color.white);
                    piece.transform.localPosition = at;
                    piece.sortingOrder = FootOrder(y);
                    _iceBreaks.Add((piece, Time.time, (x + y) & 1));
                    Chips(at + new Vector3(0, 0.6f, 0), Vector3.up, FxRamp.Cold, 3, 20, 360);
                }
                var middle = ActiveBoss is EntityView boss ? new Vector3(boss.Position.X, boss.Position.Y, 0) : _self.Position;
                Hear(Sound.IceBreak, middle, 1);
                Hear(Sound.GateIceCrack, middle, 1);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
            }
            // The floor the wall stood on is bare: the seam runs all the way.
            if (_iceStood != stands) LayHallHalves();
            _iceStood = stands;
        }
    }
}
