using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- Kyle the hero (EB2, Docs/Bosses.md 용사 카일): a man with a sword at dawn, behind his own hut. He stands over
    // the planted sword until someone comes, draws it, and says to raise theirs. Every blow is his own body; the blows
    // of the bosses already felled (메아리) come on his sword in their colour with their name; from the last phase a
    // black Kyle does what he did a third of a second later. The straw dummies are this arena's pillars. He does not
    // die: he kneels and holds out the scabbard. The rules are World.HeroKyle.cs, the pictures HeroKyleArt. ----
    sealed partial class WorldView
    {
        const string KyleId = "hero_kyle";
        // How long the black Kyle comes behind (boss_attacks.csv follow).
        const float KyleShadeDelay = 0.35f;

        static readonly Color KyleWhite = new Color(1f, 0.98f, 0.94f);
        static readonly Color KyleBlack = new Color(0.16f, 0.1f, 0.2f);
        static readonly Color KyleRed = new Color(0.86f, 0.24f, 0.18f);

        static Color KyleColor(Rgba c, float alpha = 1) => new Color(c.R / 255f, c.G / 255f, c.B / 255f, alpha);

        readonly Dictionary<int, int> _kyleFaced = new Dictionary<int, int>();
        // The wind-up already announced (its BossSince), and how much of his last day's strokes have landed.
        float _kyleCued = -1;
        int _kyleCuts;
        SpriteRenderer _kyleRing;

        // For the playtests: the echoes named, the black blows struck, the strokes of the last casting landed, the
        // dummies cut in two and the times he has knelt.
        public int KyleEchoesNamed { get; private set; }
        public bool KyleNotoShown => _kyleRing != null && _kyleRing.enabled;
        public int KyleShadesStruck { get; private set; }
        public int KyleCutsLanded => _kyleCuts;
        public int KyleDummiesCut { get; private set; }
        public int KyleYielded { get; private set; }

        // The frame of a blow so many seconds after frame `from` began; -1 once it is over.
        static int KyleBlowFrame(KylePose blow, int from, float since)
        {
            int frames = HeroKyleArt.FramesOf(blow);
            for (int f = from; f < frames; f++)
            {
                since -= HeroKyleArt.FrameSeconds(blow, f);
                if (since < 0) return f;
            }
            return -1;
        }

        void AnimateKyle(Body body, Vec2 facing, bool dead, bool moving)
        {
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            int sector = SectorOf(facing);
            var pose = KylePose.Idle;
            int frame = Mathf.FloorToInt(Time.time * 6) % HeroKyleArt.FramesOf(KylePose.Idle);
            var windUp = KylePose.Idle;
            var blow = KylePose.Idle;
            bool known = attack != null && HeroKyleArt.PosesOf(attack.Id, out windUp, out blow);
            // The second of two cuts comes back the other way.
            if (known && attack.Id == "cuts" && body.BossAgain) (windUp, blow) = (KylePose.CutBackAim, KylePose.CutBack);
            if (dead)
            {
                frame = 0;
            }
            else if (Entering(body))
            {
                if (body.BossState == BossState.Dormant)
                {
                    pose = KylePose.Asleep;
                    frame = Mathf.FloorToInt(Time.time * 4) % HeroKyleArt.FramesOf(pose);
                    body.EnterFrame = -1;
                }
                else
                {
                    pose = KylePose.Enter;
                    frame = HeroKyleArt.FrameAt(pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = frame;
                }
            }
            else if (body.BossState == BossState.Roar)
            {
                pose = KylePose.Roar;
                int rise = Mathf.FloorToInt(since / 0.06f);
                frame = rise < HeroKyleArt.RoarFrom ? rise : HeroKyleArt.RoarFrom + Mathf.FloorToInt(Time.time * 10) % (HeroKyleArt.FramesOf(pose) - HeroKyleArt.RoarFrom);
            }
            else if (moving && (body.BossState == BossState.Approach || body.BossState == BossState.Recover || body.BossState == BossState.Dormant))
            {
                pose = KylePose.Walk;
                frame = Mathf.FloorToInt(body.Walked * 6) % HeroKyleArt.FramesOf(pose);
            }
            else if (body.BossState == BossState.Telegraph && known && attack.Shape == AttackShape.Counter)
            {
                // The sword home and still; struck, it is out at once for the answer (World.CounterSeconds).
                pose = body.Countered ? blow : windUp;
                float share = body.Countered ? (Time.time - body.CueAt) / World.CounterSeconds : since / TelegraphOf(body, attack);
                frame = HeroKyleArt.FrameAt(pose, Mathf.Clamp01(share));
                if (body.Countered) frame = Mathf.Min(frame, Mathf.Max(0, HeroKyleArt.StrikeFrame(blow) - 1));
            }
            else if (body.BossState == BossState.Telegraph && known)
            {
                // Wound up over most of the warning; the swing itself starts so that its strike falls on the landing.
                float telegraph = TelegraphOf(body, attack);
                int strike = Mathf.Max(0, HeroKyleArt.StrikeFrame(blow));
                float swing = 0;
                for (int f = 0; f < strike; f++) swing += HeroKyleArt.FrameSeconds(blow, f);
                float wound = 1 - Mathf.Min(0.5f, swing / telegraph);
                float progress = Mathf.Clamp01(WindSince(body, attack, since) / telegraph);
                if (progress < wound)
                {
                    pose = windUp;
                    frame = HeroKyleArt.FrameAt(pose, progress / wound);
                }
                else
                {
                    pose = blow;
                    int f = KyleBlowFrame(blow, 0, (progress - wound) * telegraph);
                    frame = Mathf.Clamp(f < 0 ? strike - 1 : f, 0, Mathf.Max(0, strike - 1));
                }
            }
            else if (body.BossState == BossState.Recover && known && (attack.Shape != AttackShape.Counter || body.Countered))
            {
                int f = KyleBlowFrame(blow, Mathf.Max(0, HeroKyleArt.StrikeFrame(blow)), since);
                if (f >= 0) (pose, frame) = (blow, f);
                else if (attack.Id == "last_day")
                {
                    // Spent: leaning on the sword as long as he is open.
                    pose = KylePose.Spent;
                    frame = Mathf.FloorToInt(Time.time * 5) % HeroKyleArt.FramesOf(pose);
                }
            }
            else if (body.BossState == BossState.Stun)
            {
                pose = KylePose.Spent;
                frame = Mathf.FloorToInt(Time.time * 5) % HeroKyleArt.FramesOf(pose);
            }

            if (!dead) _kyleFaced[body.EntityId] = sector;
            var (view, turned) = BossSectors[sector];
            int phase = Mathf.Clamp(body.BossPhase, 1, 3);
            int code = 1400000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            // The blade cutting the air as the blow begins.
            if (frame == 0 && blow == pose && pose != KylePose.Idle && HeroKyleArt.StrikeFrame(pose) > 0)
                Hear(pose == KylePose.KnightSmash || pose == KylePose.TitanPlant ? Sound.KyleCutHeavy : Sound.KyleCut, body.Position, 0.75f);
            body.Frame = code;
            string key = $"kyle/{view}/{pose}/{frame}/{phase}";
            System.Func<PixelImage> draw = () => HeroKyleArt.Draw(view, pose, frame, phase);
            var pivot = new Vector2(0.5f, HeroKyleArt.Floor / (float)HeroKyleArt.Height);
            body.Shape.sprite = Sprites.Get(key, draw, pivot);
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), pivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + HeroKyleArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            var joints = HeroKyleArt.JointsOf(view, pose, frame);
            body.Hip = new Vector3((turned ? -joints.SheathX : joints.SheathX) / Ppu, -body.Feet + joints.SheathY / Ppu, 0);
            _kyleHead = new Vector3((turned ? -joints.HeadX : joints.HeadX) / Ppu, joints.HeadY / Ppu, 0);
            _kyleTip = new Vector3((turned ? -joints.TipX : joints.TipX) / Ppu, joints.TipY / Ppu, 0);
        }

        // His head and the point of his sword, from his feet.
        Vector3 _kyleHead, _kyleTip;

        // ---- While he winds up ----

        static Sound? KyleEchoSound(string attack) => attack switch
        {
            "echo_general" => Sound.KyleEchoGeneral,
            "echo_samurai" => Sound.KyleEchoSamurai,
            "echo_knight" => Sound.KyleEchoKnight,
            "echo_titan" => Sound.KyleEchoTitan,
            "echo_void" => Sound.KyleEchoVoid,
            _ => (Sound?)null,
        };

        static KyleTint KyleTintOf(string attack) => HeroKyleArt.PosesOf(attack, out _, out var blow) ? HeroKyleArt.TintOf(blow) : KyleTint.Dawn;

        static FxRamp KyleRamp(KyleTint tint) => tint switch
        {
            KyleTint.General or KyleTint.Titan => FxRamp.Fire,
            KyleTint.Samurai => FxRamp.Blossom,
            KyleTint.Void => FxRamp.Violet,
            KyleTint.Black => FxRamp.Blood,
            _ => FxRamp.Steel,
        };

        void KyleExtras(Body body, EntityView view)
        {
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var attack = body.BossAttack;
            bool winding = body.BossState == BossState.Telegraph && attack != null && !view.IsDead;
            float progress = winding ? Mathf.Clamp01((Time.time - body.BossSince) / TelegraphOf(body, attack)) : 0;

            // The last phase: black smoke out of the scabbard's mouth.
            if (puff && !view.IsDead && body.BossPhase >= 3 && body.BossState != BossState.Dormant && body.BossState != BossState.Enter)
                Chips(feet + body.Hip, Vector3.up, FxRamp.Smoke, 1, 12, 50);

            KyleNotoRing(body, winding && attack.Shape == AttackShape.Counter && !body.Countered, progress);
            NameEchoes(feet);
            if (!winding) return;
            if (_kyleCued != body.BossSince)
            {
                _kyleCued = body.BossSince;
                KyleBegins(body, view, attack);
            }
            if (attack.Id == "flash" || attack.Id == "last_day")
            {
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.015f + 0.05f * progress * progress);
                if (puff && attack.Id == "last_day") Chips(feet + _kyleTip, Vector3.up, FxRamp.Smoke, 2, 18, 80);
            }
            else if (puff && attack.EchoOf != null)
            {
                // The colour gathering along the blade.
                Chips(feet + _kyleTip, Vector3.up, KyleRamp(KyleTintOf(attack.Id)), 1, 10, 120);
            }
        }

        // A wind-up beginning: what is heard and seen at once.
        void KyleBegins(Body body, EntityView view, BossAttack attack)
        {
            var feet = body.Position;
            switch (attack.Id)
            {
                case "noto":
                    Hear(Sound.KyleStance, feet, 0.9f);
                    return;
                case "read":
                    // His eye catches the light: he has seen where the roll will end.
                    Hear(Sound.KyleRead, feet, 1);
                    Later(0.05f, () =>
                    {
                        AddFlash(feet + _kyleHead, 0.75f, KyleWhite, FlashKind.Impact);
                        AddFlash(feet + _kyleHead, 0.6f, new Color(1f, 0.85f, 0.45f), FlashKind.Sparkles);
                    });
                    return;
                case "flash":
                    Hear(Sound.KyleMistCharge, feet, 1);
                    return;
                case "last_day":
                    Hear(Sound.KyleDuskCharge, feet, 1);
                    _kyleCuts = 0;
                    _kyleDusk = Time.time;
                    _kyleDawn = -1;
                    _kyleDuskFor = TelegraphOf(body, attack) + attack.Count / Mathf.Max(0.1f, attack.Speed) + 1;
                    ShowBossWords(view.Boss, "...그날도 이랬지.", 0.2f);
                    return;
            }
        }

        // Each echo on the floor named as it is laid (two may overlap in his last phase): its own sound, a ring in its
        // colour at his feet and the name of whose blow it was.
        readonly Dictionary<string, float> _kyleEchoes = new Dictionary<string, float>();

        void NameEchoes(Vector3 feet)
        {
            foreach (var hazard in _client.Hazards())
            {
                var attack = AttackOf(hazard.State);
                if (attack?.EchoOf == null) continue;
                bool named = _kyleEchoes.TryGetValue(attack.Id, out float seen) && Time.time - seen < 0.5f;
                _kyleEchoes[attack.Id] = Time.time;
                if (named) continue;
                var tint = KyleTintOf(attack.Id);
                int others = _kyleEchoes.Count(pair => pair.Key != attack.Id && Time.time - pair.Value < 0.5f);
                if (KyleEchoSound(attack.Id) is Sound sound) Hear(sound, feet, 0.95f);
                AddFlash(feet, 1.5f + 0.5f * others, KyleColor(HeroKyleArt.Plain(tint)), FlashKind.Ring);
                AddFlash(feet + _kyleTip, 0.7f, KyleColor(HeroKyleArt.Bright(tint)), FlashKind.Impact);
                _floating.Add(new Floating { Position = feet + new Vector3(0, 3.5f + 0.6f * others, 0), Text = attack.EchoOf.Name, Color = KyleColor(HeroKyleArt.Bright(tint)), Big = true });
                KyleEchoesNamed++;
            }
        }

        // The noto stance's warning: a ring on the floor round him, for as long as striking him is a mistake.
        void KyleNotoRing(Body body, bool on, float progress)
        {
            if (!on)
            {
                if (_kyleRing != null) _kyleRing.enabled = false;
                return;
            }
            if (_kyleRing == null)
            {
                _kyleRing = Renderer(_root.transform, "Noto ring", null, Color.white);
                _kyleRing.sortingOrder = 40;
            }
            int step = Mathf.FloorToInt(Time.time * 10) % 8;
            _kyleRing.enabled = true;
            _kyleRing.sprite = Sprites.Centered($"fx/kylenoto/{step}", () => HeroKyleArt.NotoRing(step));
            _kyleRing.transform.localPosition = body.Position;
            _kyleRing.color = new Color(1, 1, 1, Mathf.Clamp01(progress * 8) * (0.85f + 0.15f * Mathf.Sin(Time.time * 12)));
        }

        // The way in, each new frame: he looks up, the sword comes free, the first light on it, levelled.
        void KyleEntrance(Body body, int frame, int last, bool puff)
        {
            bool Reached(int at) => last < at && frame >= at;
            var feet = body.Position;
            if (Reached(HeroKyleArt.EnterDraw))
            {
                Hear(Sound.KyleDraw, feet, 1);
                Chips(feet + new Vector3(0.4f, 0.1f, 0), Vector3.up, FxRamp.Dust, 5, 12, 80);
            }
            if (Reached(HeroKyleArt.EnterRaised))
            {
                AddFlash(feet + _kyleTip, 1f, KyleWhite, FlashKind.Impact);
                AddFlash(feet + _kyleTip, 0.8f, new Color(1f, 0.86f, 0.6f), FlashKind.Sparkles);
            }
            if (Reached(HeroKyleArt.EnterLevel))
            {
                Hear(Sound.KyleCut, feet, 0.6f);
                AddFlash(feet, 1.6f, KyleWhite, FlashKind.Ring);
            }
            else if (puff && frame > HeroKyleArt.EnterDraw && frame < HeroKyleArt.EnterLevel)
            {
                body.DustAt = Time.time + 0.12f;
                Chips(feet, Vector3.up, FxRamp.Mist, 1, 12, 160);
            }
        }

        // ---- Where the blade went ----

        // A straight cut in a colour: a glow, the white line, and a beat later its two edges parting.
        void KyleLine(Vector3 from, Vector3 to, float heavy, Color color, float hold = 0)
        {
            var along = to - from;
            float length = along.magnitude;
            if (length < 0.05f) return;
            float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            var normal = new Vector3(-along.y, along.x, 0) / length;
            var middle = (from + to) / 2;
            void Line(float span, float weight, Color tone, float life, int order, Vector3 drift)
            {
                int pixels = Mathf.Clamp(Mathf.RoundToInt(span * Sprites.PixelsPerUnit / 8f) * 8, 16, 400);
                var line = Renderer(_root.transform, "Kyle's cut", Sprites.Centered("fx/slash/" + pixels, () => EffectArt.Slash(pixels)), tone);
                line.transform.localPosition = middle;
                line.transform.localRotation = Quaternion.Euler(0, 0, angle);
                var scale = new Vector3(span * Sprites.PixelsPerUnit / pixels, weight, 1);
                line.transform.localScale = scale;
                line.sortingOrder = order;
                _bits.Add(new Bit { Renderer = line, Velocity = drift, Color = tone, Life = life, Thin = true, LateFade = true, Scale = scale });
            }
            Line(length + 0.8f, 1.9f * heavy, Faded(color, 0.5f), CutLine * 1.3f + hold, 19499, Vector3.zero);
            Line(length + 0.5f, heavy, Color.Lerp(color, Color.white, 0.75f), CutLine + hold, 19500, Vector3.zero);
            Later(CutDelay + hold, () =>
            {
                Line(length + 0.3f, 0.45f, Color.white, 0.25f, 19502, normal * 1.6f);
                Line(length + 0.3f, 0.45f, color, 0.25f, 19502, -normal * 1.6f);
            });
        }

        // The blade bent round a point, so many degrees wide.
        void KyleArc(Vector3 at, Vector3 along, float radius, float degrees, float heavy, Color color)
        {
            float facing = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            int pixels = Mathf.Clamp(Mathf.RoundToInt(radius * Sprites.PixelsPerUnit / 4f) * 4, 12, 160);
            int wide = Mathf.Clamp(Mathf.RoundToInt(degrees / 10f) * 10, 30, 340);
            void Arc(float size, Color tone, float life, int order)
            {
                var arc = Renderer(_root.transform, "Kyle's cut", Sprites.Centered($"fx/slasharc/{pixels}/{wide}", () => EffectArt.SlashArc(pixels, wide)), tone);
                arc.transform.localPosition = at;
                arc.transform.localRotation = Quaternion.Euler(0, 0, facing);
                arc.transform.localScale = Vector3.one * (size * Sprites.PixelsPerUnit / pixels);
                arc.sortingOrder = order;
                _bits.Add(new Bit { Renderer = arc, Velocity = Vector3.zero, Color = tone, Life = life, LateFade = true });
            }
            Arc(radius * 1.06f, Faded(color, 0.5f), 0.26f * heavy, 19499);
            Arc(radius * 0.96f, Color.Lerp(color, Color.white, 0.75f), 0.2f * heavy, 19500);
        }

        // ---- The blows landing ----

        // One of his blows landed; false for anyone else's and for signs that strike no one.
        bool KyleLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != KyleId) return false;
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var tint = KyleTintOf(id);
            var color = KyleColor(HeroKyleArt.Plain(tint));
            var ramp = KyleRamp(tint);
            var c = new BossContext { Ramp = ramp, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            void Jolt(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            // The one spot his strokes leave, and the lee of a dummy, are not blows.
            if (hazard.Warning == AttackWarning.Safe) return true;
            var kyle = _others.Values.FirstOrDefault(b => b.Kind == BodyKind.Boss && b.Id == KyleId);
            bool shades = kyle != null && kyle.BossPhase >= 3;
            switch (id)
            {
                case "thrust":
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false);
                    KyleLine(at + along * 0.8f, at + along * hazard.Size, 1.1f, KyleWhite);
                    Chips(at + along * hazard.Size, along, FxRamp.Steel, 5, 18, 50);
                    Jolt(0.1f);
                    Hear(Sound.Hit, at + along * 2, 0.6f);
                    if (shades) SendShade(kyle, KylePose.Thrust);
                    return true;
                case "cuts":
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false);
                    KyleArc(at, along, hazard.Size * 0.95f, hazard.Width, 1, KyleWhite);
                    Jolt(0.1f);
                    Hear(Sound.Hit, at + along * 2, 0.6f);
                    if (shades) SendShade(kyle, KylePose.Cut);
                    return true;
                case "shade_thrust":
                    BlastLanded(hazard, FxRamp.Blood, sparks: false, chunks: false, light: false, wave: false);
                    KyleLine(at + along * 0.8f, at + along * hazard.Size, 1.2f, KyleBlack);
                    ShadeStruck(at + along * 2);
                    return true;
                case "shade_cut":
                    BlastLanded(hazard, FxRamp.Blood, sparks: false, chunks: false, light: false, wave: false);
                    KyleArc(at, along, hazard.Size * 0.95f, hazard.Width, 1.1f, KyleBlack);
                    ShadeStruck(at + along * 2);
                    return true;
                case "noto":
                    // The answers, one across the other.
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false);
                    if (hazard.Shape == HazardShape.Line) KyleLine(at, at + along * hazard.Size, 1.1f, KyleWhite);
                    else KyleArc(at, along, hazard.Size, Mathf.Clamp(hazard.Width, 60, 340), 1, KyleWhite);
                    Jolt(0.14f, 0.03f);
                    Hear(Sound.KyleCut, at, 0.8f);
                    return true;
                case "read":
                {
                    // Cut where the roll ends: two strokes crossing on the spot.
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false);
                    float reach = hazard.Size * 1.1f;
                    KyleLine(at + new Vector3(-reach, reach * 0.7f, 0), at + new Vector3(reach, -reach * 0.7f, 0), 1.1f, KyleWhite);
                    KyleLine(at + new Vector3(reach, reach * 0.7f, 0), at + new Vector3(-reach, -reach * 0.7f, 0), 1.1f, new Color(1f, 0.86f, 0.5f));
                    if (kyle != null) KyleGhost(kyle, at - new Vector3(0, 0.4f, 0), Faded(KyleWhite, 0.55f), 0.3f);
                    Jolt(0.12f, 0.03f);
                    Hear(Sound.Hit, at, 0.7f);
                    return true;
                }
                case "echo_general":
                    // Mad general Morg's volley: a band of the floor on fire.
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false);
                    c.Dir -= 90;
                    if (hazard.Shape == HazardShape.Line) c.Dir += 90;
                    AddBossFx(BossFx.FireBand, at, c);
                    Jolt(0.12f);
                    Hear(Sound.Hit, at, 0.5f);
                    return true;
                case "echo_samurai":
                    BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: false);
                    KyleArc(at, along, hazard.Size * 0.95f, hazard.Width, 1.2f, color);
                    Petals(at + along * 1.5f + new Vector3(0, 0.5f, 0), along, 10, 4.2f, 0.8f, 0.4f);
                    Jolt(0.13f, 0.04f);
                    Hear(Sound.Hit, at + along * 2, 0.8f);
                    return true;
                case "echo_knight":
                    BlastLanded(hazard, FxRamp.Dust, sparks: true, chunks: true, light: false);
                    c.Ramp = FxRamp.Smoke;
                    c.Size = 2.6f * Ppu;
                    AddBossFx(BossFx.Slam, at + along * (hazard.Size * 0.6f), c);
                    KyleArc(at, along, hazard.Size, hazard.Width, 1.2f, color);
                    Jolt(0.26f, 0.05f);
                    Hear(Sound.Thump, at, 1);
                    return true;
                case "echo_titan":
                    BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: true, light: false);
                    if (hazard.Shape == HazardShape.Line) AddBossFx(BossFx.Fissure, at, c);
                    else AddBossFx(BossFx.FireCall, at, c);
                    Jolt(0.2f);
                    Hear(Sound.Thump, at, 0.8f);
                    return true;
                case "echo_void":
                    BlastLanded(hazard, FxRamp.Violet, sparks: false, chunks: false, light: false, wave: false);
                    if (hazard.Shape == HazardShape.Line) KyleLine(at, at + along * hazard.Size, 1.2f, color);
                    else if (hazard.Shape == HazardShape.Cone) KyleArc(at, along, hazard.Size, hazard.Width, 1.1f, color);
                    else AddBossFx(BossFx.Horizon, at, new BossContext { Ramp = FxRamp.Violet, Size = hazard.Size * Ppu, Inner = hazard.Size * 0.4f * Ppu, Seed = hazard.Id });
                    Jolt(0.12f);
                    Hear(Sound.Hit, at, 0.6f);
                    return true;
                case "flash":
                    // One white line from end to end, the world stopped for a breath, then the mist in two.
                    BlastLanded(hazard, FxRamp.Steel, sparks: false, chunks: false, light: false, wave: false);
                    KyleLine(at, at + along * hazard.Size, 2.2f, KyleWhite, 0.12f);
                    Hear(Sound.KyleFlashRelease, _self.Position, 1);
                    ScreenFlash(new Color(1f, 1f, 1f, Settings.ReduceMotion ? 0.12f : 0.3f), 0.12f);
                    Jolt(0.4f, 0.15f);
                    return true;
                case "last_day":
                    BlastLanded(hazard, FxRamp.Blood, sparks: false, chunks: false, light: false, wave: false);
                    KyleLine(at, at + along * hazard.Size, 1.7f, KyleRed, 0.03f);
                    if (_kyleCuts == 0) Hear(Sound.KyleSevenRelease, _self.Position, 1);
                    Hear(Sound.KyleCutHeavy, _self.Position, 0.55f);
                    _kyleCuts++;
                    Jolt(0.2f, 0.03f);
                    if (_kyleCuts >= (_bossInView?.AttackOf(hazard.Cause).Attack?.Count ?? 7))
                        Later(0.35f, () =>
                        {
                            _kyleDawn = Time.time;
                            Hear(Sound.KyleDawnBreak, _self.Position, 1);
                        });
                    return true;
                default:
                    return false;
            }
        }

        // The picture of him as he is, left at a place and fading.
        void KyleGhost(Body body, Vector3 at, Color color, float life)
        {
            var ghost = Renderer(_root.transform, "Kyle's afterimage", WhiteOf(body), color);
            ghost.transform.localPosition = at;
            ghost.flipX = body.Shape.flipX;
            ghost.sortingOrder = body.Shape.sortingOrder - 1;
            _bits.Add(new Bit { Renderer = ghost, Velocity = Vector3.zero, Color = color, Life = life });
        }

        // ---- The black Kyle (his last phase): the same blow again from where he stood. ----

        sealed class Shade
        {
            public SpriteRenderer Renderer;
            public KylePose Blow;
            public BossView View;
            public float Since;
            public int Frame = -1;
        }

        readonly List<Shade> _kyleShades = new List<Shade>();
        const float KyleShadeLinger = 0.35f;

        void SendShade(Body body, KylePose blow)
        {
            var (view, turned) = BossSectors[_kyleFaced.TryGetValue(body.EntityId, out int sector) ? sector : 6];
            var renderer = Renderer(_root.transform, "Black Kyle", null, Color.clear);
            renderer.transform.localPosition = body.Position;
            renderer.flipX = turned;
            renderer.sortingOrder = FootOrder(body.Position.y) + 1;
            _kyleShades.Add(new Shade { Renderer = renderer, Blow = blow, View = view, Since = Time.time });
        }

        void UpdateShades()
        {
            for (int i = _kyleShades.Count - 1; i >= 0; i--)
            {
                var shade = _kyleShades[i];
                float age = Time.time - shade.Since;
                if (age > KyleShadeDelay + KyleShadeLinger)
                {
                    Object.Destroy(shade.Renderer.gameObject);
                    _kyleShades.RemoveAt(i);
                    continue;
                }
                var pose = shade.Blow;
                int frame;
                int strike = Mathf.Max(0, HeroKyleArt.StrikeFrame(pose));
                if (age < KyleShadeDelay * 0.6f)
                {
                    pose = HeroKyleArt.WindUpOf(shade.Blow);
                    frame = HeroKyleArt.FrameAt(pose, 0.4f + age / KyleShadeDelay);
                }
                else if (age < KyleShadeDelay) frame = Mathf.FloorToInt((age / KyleShadeDelay - 0.6f) / 0.4f * strike);
                else
                {
                    frame = KyleBlowFrame(pose, strike, age - KyleShadeDelay);
                    if (frame < 0) frame = HeroKyleArt.FramesOf(pose) - 1;
                }
                int code = (int)pose * 64 + frame;
                if (code != shade.Frame)
                {
                    shade.Frame = code;
                    var view = shade.View;
                    shade.Renderer.sprite = Sprites.Get($"kyle/shade/{view}/{pose}/{frame}", () => HeroKyleArt.DrawShade(view, pose, frame), new Vector2(0.5f, HeroKyleArt.Floor / (float)HeroKyleArt.Height));
                }
                float alpha = age < KyleShadeDelay ? Mathf.Clamp01(age / 0.1f) * 0.85f : 0.85f * (1 - (age - KyleShadeDelay) / KyleShadeLinger);
                shade.Renderer.color = new Color(1, 1, 1, alpha);
            }
        }

        void ShadeStruck(Vector3 at)
        {
            KyleShadesStruck++;
            Chips(at, Vector3.up, FxRamp.Smoke, 4, 16, 200);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.08f);
            Hear(Sound.KyleShade, at, 0.9f);
        }

        // ---- The straw dummies: this arena's pillars (World.HeroKyle.cs). ----

        // Whether the pillars in sight are his dummies.
        bool KylesGround => _bossInView?.Id == KyleId || _kyleHall != null;

        static int DummyLook(Vector3 at) => (Mathf.Abs(Mathf.FloorToInt(at.x)) * 7 + Mathf.Abs(Mathf.FloorToInt(at.y)) * 3) % 3;

        static Sprite DummySprite(int look, HeroKyleArt.DummyPart part) =>
            Sprites.Get($"fx/kyledummy/{look}/{part}", () => HeroKyleArt.Dummy(look, part), new Vector2(0.5f, part == HeroKyleArt.DummyPart.Upper ? DummyCut : 0));

        // How high up the picture it is cut, as a share of it: what slides off turns about there.
        const float DummyCut = 0.45f;
        const float DummySlide = 0.5f;
        // Its foot under the middle of the ground it takes.
        const float DummyFoot = 0.45f;
        const float DummyLie = 6;

        readonly List<(SpriteRenderer Upper, SpriteRenderer Lower, Vector3 At, float Since, float Side)> _kyleHalves =
            new List<(SpriteRenderer, SpriteRenderer, Vector3, float, float)>();

        // Cut in two by his stroke: the upper half slides off along the cut and falls, the lower stands.
        void DummyFelled(Vector3 at)
        {
            int look = DummyLook(at);
            float side = look == 1 ? -1 : 1;
            var foot = at - new Vector3(0, DummyFoot, 0);
            var lower = Renderer(_root.transform, "Dummy, lower half", DummySprite(look, HeroKyleArt.DummyPart.Lower), Color.white);
            lower.transform.localPosition = foot;
            lower.sortingOrder = FootOrder(foot.y);
            var upper = Renderer(_root.transform, "Dummy, upper half", DummySprite(look, HeroKyleArt.DummyPart.Upper), Color.white);
            upper.sortingOrder = FootOrder(foot.y) + 1;
            _kyleHalves.Add((upper, lower, foot, Time.time, side));
            KyleDummiesCut++;
            Hear(Sound.KyleStraw, at, 1);
            AddFlash(at + new Vector3(0, 0.8f, 0), 0.7f, KyleWhite, FlashKind.Impact);
            for (int i = 0; i < 3; i++) Kick(at + new Vector3(0, 0.6f + 0.3f * i, 0), new Vector3(side, 0.6f, 0), StrawColor, 3);
        }

        // Set up again on its post, in a little straw.
        void DummyRises(Vector3 at)
        {
            Hear(Sound.KyleStraw, at, 0.35f);
            Kick(at, Vector3.up, StrawColor, 4);
        }

        // Gone from the ground: its halves already tell of a stroke; else it is only carried off.
        void DummyGone(Vector3 at)
        {
            if (_kyleHalves.Any(half => Time.time - half.Since < 1 && Vector3.Distance(half.At, at) < 1)) return;
            Kick(at, Vector3.up, StrawColor, 5);
        }

        static readonly Color StrawColor = new Color(0.86f, 0.71f, 0.38f);

        void UpdateDummies()
        {
            for (int i = _kyleHalves.Count - 1; i >= 0; i--)
            {
                var (upper, lower, at, since, side) = _kyleHalves[i];
                float age = Time.time - since;
                if (age > DummyLie + 1)
                {
                    Object.Destroy(upper.gameObject);
                    Object.Destroy(lower.gameObject);
                    _kyleHalves.RemoveAt(i);
                    continue;
                }
                float t = Mathf.Clamp01((age - 0.15f) / DummySlide);
                float fall = t * t;
                float height = HeroKyleArt.DummyHeight * DummyCut / Ppu;
                upper.transform.localPosition = at + new Vector3(side * (0.15f * Mathf.Clamp01(age / 0.15f) + 0.75f * fall), Mathf.Lerp(height, 0.3f, fall), 0);
                upper.transform.localRotation = Quaternion.Euler(0, 0, -side * 82 * fall);
                var tone = new Color(1, 1, 1, 1 - Mathf.Clamp01(age - DummyLie));
                upper.color = tone;
                lower.color = tone;
            }
        }

        // ---- The end: he does not die. ----

        const float KyleKneels = 4.5f;
        const float KyleLeaves = 1.6f;

        void KyleYields(int id, Vector3 at)
        {
            var (view, turned) = BossSectors[_kyleFaced.TryGetValue(id, out int sector) ? sector : 6];
            _kyleFaced.Remove(id);
            var renderer = Renderer(_root.transform, "Kyle, yielding", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Kyle = true });
            _kyleBeaten = true;
            _kyleDawn = _kyleDusk > 0 && _kyleDawn < 0 ? Time.time : _kyleDawn;
            KyleYielded++;
            Hear(Sound.KyleYieldEnd, at, 1);
        }

        bool UpdateKyleFall(Fall fall)
        {
            float age = Time.time - fall.Since;
            float down = HeroKyleArt.Seconds(KylePose.Yield);
            if (age > down + KyleKneels + KyleLeaves)
            {
                Object.Destroy(fall.Renderer.gameObject);
                return false;
            }
            int frame = age >= down ? HeroKyleArt.FramesOf(KylePose.Yield) - 1 : HeroKyleArt.FrameAt(KylePose.Yield, age / down);
            if (frame != fall.Frame)
            {
                int last = fall.Frame;
                fall.Frame = frame;
                var view = fall.View;
                var at = fall.Renderer.transform.localPosition;
                fall.Renderer.sprite = Sprites.Get($"kyle/{view}/{KylePose.Yield}/{frame}/1", () => HeroKyleArt.Draw(view, KylePose.Yield, frame), new Vector2(0.5f, HeroKyleArt.Floor / (float)HeroKyleArt.Height));
                if (last < HeroKyleArt.YieldKneeling && frame >= HeroKyleArt.YieldKneeling)
                {
                    Hear(Sound.Thump, at, 0.6f);
                    Chips(at, Vector3.up, FxRamp.Dust, 5, 14, 160);
                }
                if (last < HeroKyleArt.YieldLends && frame >= HeroKyleArt.YieldLends)
                {
                    Hear(Sound.KyleSheathe, at, 0.7f);
                    AddFlash(at + new Vector3(0, 1.2f, 0), 0.9f, new Color(1f, 0.9f, 0.7f), FlashKind.Sparkles);
                }
            }
            fall.Renderer.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((age - down - KyleKneels) / KyleLeaves));
            return true;
        }

        // ---- The clearing behind the hut: the hut's back against the wall, the dawn mist, and over them the sky of
        // the castle's last day while his seven strokes last. ----

        DungeonInstance _kyleHall;
        SpriteRenderer _kyleHouse, _kyleCastle, _kyleSky;
        readonly List<(SpriteRenderer Renderer, float X, float Y, float Speed)> _kyleMists = new List<(SpriteRenderer, float, float, float)>();
        Vector3 _kyleMiddle;
        bool _kyleBeaten;
        // When his last day began (-1: not), how long at most it stands, and when the dawn broke through it.
        float _kyleDusk = -1, _kyleDawn = -1, _kyleDuskFor;
        float _kyleLit;
        const int KyleMists = 7;
        const float DawnBreaks = 1.4f;

        // For the playtests: the hut stands, and how strongly the red sky does (0 to 1).
        public bool KyleHouseStands => _kyleHouse != null && _kyleHouse.enabled;
        public float KyleDuskShown { get; private set; }

        // The clearing lies open to the sky, the only fight that does: lit all over, blue with the hour before the sun.
        const float KyleSkyGlow = 0.62f;
        static readonly Rgba KyleSkyTint = Rgba.Hex("#8FB4E8").Scale(0.5f);
        bool UnderKylesSky(int x, int y) => _kyleHall != null && _client.Map.InPocket(TileMap.Center(x, y));

        void DrawKyleClearing()
        {
            UpdateShades();
            UpdateDummies();
            var hall = _client.DungeonHere;
            if (hall?.Gate.Lair?.Id != KyleId) hall = null;
            if (hall != _kyleHall)
            {
                _kyleHall = hall;
                _kyleBeaten = false;
                if (_kyleHouse != null) _kyleHouse.enabled = false;
                foreach (var mist in _kyleMists) mist.Renderer.enabled = false;
                if (hall != null) StandHouse();
            }
            // He is back at the next dawn: its windows dark again.
            if (_kyleHall != null && ActiveBoss != null) _kyleBeaten = false;
            if (_kyleHall != null && _kyleHouse != null)
            {
                _kyleLit = Mathf.MoveTowards(_kyleLit, _kyleBeaten ? 1 : 0, Time.deltaTime * 0.5f);
                int step = Mathf.RoundToInt(_kyleLit * 4);
                _kyleHouse.sprite = Sprites.Get($"fx/kylehouse/{step}", () => HeroKyleArt.House(step / 4f), new Vector2(0.5f, 0));
                DrawMists();
            }
            DrawDusk();
        }

        // The hut on the first row that is wall straight above the arena's middle.
        void StandHouse()
        {
            var shape = _client.GroundAt(_client.Position);
            if (shape == null)
            {
                _kyleHall = null;
                return;
            }
            _kyleMiddle = new Vector3(shape.Middle.X, shape.Middle.Y, 0);
            int x = Mathf.FloorToInt(shape.Middle.X), y = Mathf.FloorToInt(shape.Middle.Y);
            for (int up = 0; up < 24 && !_client.Map.IsSolid(x, y); up++) y++;
            if (_kyleHouse == null) _kyleHouse = Renderer(_root.transform, "Kyle's hut", null, Color.white);
            _kyleHouse.enabled = true;
            _kyleHouse.transform.localPosition = new Vector3(x + 0.5f, y, 0);
            _kyleHouse.sortingOrder = FootOrder(y);
            _kyleLit = 0;
        }

        // Low mist drifting across the clearing, thinner the more of him has been beaten.
        void DrawMists()
        {
            if (_kyleMists.Count == 0)
                for (int i = 0; i < KyleMists; i++)
                {
                    int look = i % 3;
                    var renderer = Renderer(_root.transform, "Dawn mist", Sprites.Centered($"fx/kylemist/{look}", () => HeroKyleArt.Mist(look)), Color.clear);
                    renderer.sortingOrder = 14000;
                    _kyleMists.Add((renderer, i * 3.7f, -8 + i * 2.6f, 0.25f + 0.09f * (i * 5 % 4)));
                }
            bool flash = ActiveBoss is EntityView boss && boss.BossState == BossState.Telegraph && boss.BossAttack?.Id == "flash";
            foreach (var (renderer, x, y, speed) in _kyleMists)
            {
                float at = Mathf.Repeat(x + Time.time * speed, 22) - 11;
                renderer.enabled = true;
                renderer.transform.localPosition = _kyleMiddle + new Vector3(at, y, 0);
                float edge = Mathf.Clamp01((11 - Mathf.Abs(at)) / 4);
                // His stroke draws all of it in (BossFx.KyleMist).
                renderer.color = new Color(1, 1, 1, Mathf.MoveTowards(renderer.color.a, edge * (flash ? 0 : 0.3f), Time.deltaTime * 0.6f));
            }
        }

        // The last day: a red sky over everything, the castle standing in it and cracking with each stroke, until the
        // dawn it really is comes back.
        void DrawDusk()
        {
            float strength = 0;
            if (_kyleDusk > 0)
            {
                float age = Time.time - _kyleDusk;
                strength = Mathf.Clamp01(age / 1.2f);
                // Broken off (he was beaten, everyone fell): it goes as at the dawn.
                if (_kyleDawn < 0 && (age > _kyleDuskFor || ActiveBoss == null)) _kyleDawn = Time.time;
                if (_kyleDawn >= 0) strength *= 1 - Mathf.Clamp01((Time.time - _kyleDawn) / DawnBreaks);
                if (_kyleDawn >= 0 && strength <= 0) _kyleDusk = -1;
            }
            KyleDuskShown = strength;
            if (strength <= 0)
            {
                if (_kyleSky != null) _kyleSky.enabled = false;
                if (_kyleCastle != null) _kyleCastle.enabled = false;
                return;
            }
            if (_kyleSky == null)
            {
                _kyleSky = Renderer(_root.transform, "Red sky", Shapes.Square, Color.clear);
                _kyleSky.transform.localScale = new Vector3(60, 40, 1);
                _kyleSky.sortingOrder = DarkOrder + 6;
                _kyleCastle = Renderer(_root.transform, "The castle of that day", null, Color.clear);
                _kyleCastle.sortingOrder = DarkOrder + 7;
            }
            _kyleSky.enabled = true;
            var camera = _camera.transform.position;
            _kyleSky.transform.localPosition = new Vector3(camera.x, camera.y, 0) - _root.transform.position;
            _kyleSky.color = new Color(0.5f, 0.07f, 0.05f, 0.34f * strength);
            int cracks = Mathf.Clamp(_kyleCuts, 0, 7);
            _kyleCastle.enabled = true;
            _kyleCastle.sprite = Sprites.Get($"fx/kylecastle/{cracks}", () => HeroKyleArt.Castle(cracks), new Vector2(0.5f, 0));
            var foot = _kyleHall != null && _kyleHouse != null ? _kyleHouse.transform.localPosition + new Vector3(0, -1.5f, 0) : new Vector3(camera.x, camera.y + 2, 0) - _root.transform.position;
            float sway = Settings.ReduceMotion ? 0 : Mathf.Sin(Time.time * 1.7f) * 0.05f;
            _kyleCastle.transform.localPosition = foot + new Vector3(sway, 0, 0);
            _kyleCastle.color = new Color(1, 1, 1, 0.62f * strength);
        }
    }
}
