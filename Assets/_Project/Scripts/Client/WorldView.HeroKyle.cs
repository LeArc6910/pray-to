using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- Kyle the hero (EB2, Docs/Bosses.md 용사 카일): a man with a sword at dawn, behind his own hut. He stands over
    // the planted sword until someone comes, draws it, and says to raise theirs. Every blow is his own body; the blows
    // of the bosses already felled (메아리) come on his sword in their colour with their name; from the last phase a
    // black Kyle takes every other blow. What the beats of his attacks do on the screen is WorldView.HeroKyle.Beats.cs. The straw dummies are this arena's pillars. He does not
    // die: he kneels and holds out the scabbard. The rules are World.HeroKyle.cs, the pictures HeroKyleArt. ----
    sealed partial class WorldView
    {
        const string KyleId = "hero_kyle";

        static readonly Color KyleWhite = new Color(1f, 0.98f, 0.94f);
        // The light of his own strokes: the hour before the sun is up.
        static readonly Color KyleNavy = new Color(0.33f, 0.47f, 0.88f);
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
            var m = MotionOf<KyleMotion>(body);
            _kyleFeet = body.Feet;
            // As he was, until he yields (KyleYields).
            if (dead && body.Frame >= 0 && m.Shown >= 0) return;
            bool walks = Walks(body, m, moving), waits = false;
            var act = new KyleAct { Goal = Steady(m, facing), Left = 9 };
            var state = body.BossState;
            var windUp = KylePose.Idle;
            var blow = KylePose.Idle;
            bool known = attack != null && HeroKyleArt.PosesOf(attack.Id, out windUp, out blow);
            bool stroke = false;
            // Round and round, so many frames a second.
            void Loop(KylePose pose, float rate) => (act.Pose, act.Frame, act.Loops) = (pose, Mathf.FloorToInt(Time.time * rate) % HeroKyleArt.FramesOf(pose), true);
            TrackKyleStrokes(body);
            if (dead) waits = true;
            else if (Entering(body))
            {
                if (state == BossState.Dormant)
                {
                    Loop(KylePose.Asleep, 4);
                    body.EnterFrame = -1;
                }
                else
                {
                    act.Pose = KylePose.Enter;
                    act.Frame = HeroKyleArt.FrameAt(act.Pose, Mathf.Clamp01(since / body.EnterSeconds));
                    body.EnterFrame = act.Frame;
                    // He looks to whoever came before the sword comes down to them.
                    if (act.Frame >= HeroKyleArt.EnterTurns && KyleComer(body.Position) is Vector3 comer) act.Goal = SectorOf(new Vec2(comer.x - body.Position.x, comer.y - body.Position.y));
                }
            }
            else if (state == BossState.Roar)
            {
                int rise = Mathf.FloorToInt(since / 0.06f), top = HeroKyleArt.RoarFrom;
                act.Pose = KylePose.Roar;
                act.Frame = rise < top ? rise : top + Mathf.FloorToInt(Time.time * 10) % (HeroKyleArt.FramesOf(KylePose.Roar) - top);
                act.Loops = rise >= top;
            }
            // Worn out by his finisher (BossTired): over his sword, fighting for breath.
            else if (state == BossState.Groggy)
            {
                (act.Pose, act.Frame) = BossTired.HeroKyle(TiredOf(body));
                act.Loops = true;
                KyleRallies(since - (body.TiredFor - HeroKyleArt.RallySeconds * HeroKyleArt.RallyFrames), ref act);
            }
            else if (state != BossState.Stun && KyleRollPose(body, m, ref act)) stroke = true;
            // Every stroke on its landing, whatever attack it is of.
            else if (state != BossState.Stun && KyleStrokePose(body, ref act)) stroke = true;
            // He cut the air: over his sword until he has his feet again.
            else if (_kyleOpen && state == BossState.Recover) Loop(KylePose.Spent, 5);
            else if (walks && (state == BossState.Approach || state == BossState.Recover || state == BossState.Dormant)) KyleWalks(body, m, ref act);
            else if (state == BossState.Telegraph && known && attack.Shape == AttackShape.Counter)
            {
                // The sword home and still; struck, it is out at once for the answer (World.CounterSeconds).
                act.Pose = body.Countered ? blow : windUp;
                float whole = TelegraphOf(body, attack), share = body.Countered ? (Time.time - body.CueAt) / World.CounterSeconds : since / whole;
                act.Frame = HeroKyleArt.FrameAt(act.Pose, Mathf.Clamp01(share));
                act.Left = Mathf.Max(0, whole - since);
                if (body.Countered)
                {
                    act.Frame = Mathf.Min(act.Frame, Mathf.Max(0, HeroKyleArt.StrikeFrame(blow) - 1));
                    act.Held = act.Snaps = true;
                }
            }
            // (Not once its strokes are over: then he stands at his guard.)
            else if (state == BossState.Telegraph && known && (attack.Beats.Count == 0 || _kyleStruckAt < body.BossSince))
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
                    act.Pose = windUp;
                    act.Frame = HeroKyleArt.FrameAt(windUp, progress / wound);
                    act.Left = (wound - progress) * telegraph;
                }
                else
                {
                    act.Pose = blow;
                    int f = KyleBlowFrame(blow, 0, (progress - wound) * telegraph);
                    act.Frame = Mathf.Clamp(f < 0 ? strike - 1 : f, 0, Mathf.Max(0, strike - 1));
                    act.Held = act.Snaps = true;
                }
            }
            else if (state == BossState.Recover && known && (attack.Shape != AttackShape.Counter || body.Countered))
            {
                int strike = Mathf.Max(0, HeroKyleArt.StrikeFrame(blow)), f = KyleBlowFrame(blow, strike, since);
                // The strokes above have told a beaten attack's own.
                if (f >= 0 && attack.Beats.Count == 0) (act.Pose, act.Frame, act.Held, act.Snaps) = (blow, f, true, f == strike);
                // Spent: leaning on the sword as long as he is open.
                else if (attack.Id == "last_day") Loop(KylePose.Spent, 5);
                else waits = true;
            }
            // Thrown over: the sword's point finds the floor and he folds over it; got through his finisher to its end, bent
            // double. The head comes up first, and he is on his feet as it ends.
            else if (state == BossState.Stun)
            {
                float lasts = KyleStunned(body);
                bool broken = _kyleBroke > body.BossSince - 0.6f;
                int reels = Mathf.FloorToInt(since / HeroKyleArt.ReelSeconds);
                if (since > lasts && !StaysDown(body, lasts)) waits = true;
                else
                {
                    if (!broken && reels < HeroKyleArt.ReelFrames) (act.Pose, act.Frame) = (KylePose.Reel, reels);
                    else Loop(broken ? KylePose.Broken : KylePose.Spent, 5);
                    if (!StaysDown(body, lasts)) KyleRallies(since - (lasts - HeroKyleArt.RallySeconds * HeroKyleArt.RallyFrames), ref act);
                }
            }
            else waits = true;

            if (waits) KyleWaits(body, m, !dead && state != BossState.Telegraph && state != BossState.Dormant, ref act);
            else m.Breath = 0;
            int sector = KyleTurns(m, ref act);
            bool begins = act.Pose != (KylePose)m.Pose;
            int step = KyleJoint(m, act);
            var (pose, frame) = (act.Pose, act.Frame);
            if (!dead) _kyleFaced[body.EntityId] = sector;
            var (view, turned) = BossSectors[sector];
            // (The last phase's smoke is all there is of it in his pictures.)
            int phase = body.BossPhase >= 3 ? 3 : 1;
            // The blade cutting the air as the blow begins.
            if (!stroke && begins && frame == 0 && blow == pose && pose != KylePose.Idle && HeroKyleArt.StrikeFrame(pose) > 0)
            {
                HeardSwing(body);
                Hear(pose == KylePose.KnightSmash || pose == KylePose.TitanPlant ? Sound.KyleCutHeavy : Sound.KyleCut, body.Position, 0.75f);
            }
            var (from, at, to, there, joints) = ((KylePose)m.From, m.FromFrame, (KylePose)m.To, m.ToFrame, m.Joints);
            string key = step > 0 ? $"kyle/{view}/J/{from}/{at}/{to}/{there}/{step}of{joints}/{phase}" : $"kyle/{view}/{pose}/{frame}/{phase}";
            int code = step > 0 ? JointCode(key) + (turned ? 1 : 0) : 1400000 + ((((int)pose * 8 + (int)view) * 64 + frame) * 4 + phase) * 2 + (turned ? 1 : 0);
            if (code == body.Frame) return;
            body.Frame = code;
            System.Func<PixelImage> draw = step > 0 ? () => HeroKyleArt.DrawBetween(view, from, at, to, there, step, joints, phase) : () => HeroKyleArt.Draw(view, pose, frame, phase);
            body.Shape.sprite = Sprites.Get(key, draw, KylePivot);
            body.White = () => Sprites.Get(key + "/white", () => draw().Silhouette(), KylePivot);
            body.Shape.flipX = turned;
            body.Glow.flipX = turned;
            body.Top = -body.Feet + HeroKyleArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            var places = step > 0 ? HeroKyleArt.PlacesBetween(view, from, at, to, there, step, joints) : HeroKyleArt.JointsOf(view, pose, frame);
            body.Hip = new Vector3((turned ? -places.SheathX : places.SheathX) / Ppu, -body.Feet + places.SheathY / Ppu, 0);
            _kyleHead = new Vector3((turned ? -places.HeadX : places.HeadX) / Ppu, places.HeadY / Ppu, 0);
            _kyleTip = new Vector3((turned ? -places.TipX : places.TipX) / Ppu, places.TipY / Ppu, 0);
        }

        // How long he is stunned for (seconds): longer when his finisher was broken.
        float KyleStunned(Body body) => !(_kyleBroke > body.BossSince - 0.6f) ? World.StunSeconds : body.BossTook?.Id == "flash" ? World.FlashBrokenSeconds : World.LastDayBrokenSeconds;

        // Up off his sword, so many seconds into it (below 0: not yet).
        static void KyleRallies(float since, ref KyleAct act)
        {
            if (since < 0) return;
            (act.Pose, act.Frame, act.Loops) = (KylePose.Rally, Mathf.Min(HeroKyleArt.RallyFrames - 1, Mathf.FloorToInt(since / HeroKyleArt.RallySeconds)), false);
        }

        // Whoever of the players is nearest to a spot.
        Vector3? KyleComer(Vector3 at)
        {
            Vector3? nearest = null;
            foreach (var body in _others.Values.Append(_self))
                if (body != null && body.Kind == BodyKind.Player && (nearest == null || Vector3.Distance(body.Position, at) < Vector3.Distance(nearest.Value, at))) nearest = body.Position;
            return nearest;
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
            KyleTint.Knight => FxRamp.Steel,
            _ => FxRamp.Dawn,
        };

        void KyleExtras(Body body, EntityView view)
        {
            (_readsBoss, _readsBossAt) = (body, Time.time);
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.1f;
            var feet = body.Position;
            var attack = body.BossAttack;
            bool winding = body.BossState == BossState.Telegraph && attack != null && !view.IsDead;
            float progress = winding ? Mathf.Clamp01((Time.time - body.BossSince) / TelegraphOf(body, attack)) : 0;

            // The last phase: black smoke out of the scabbard's mouth.
            if (puff && !view.IsDead && body.BossPhase >= 3 && body.BossState != BossState.Dormant && body.BossState != BossState.Enter)
                Chips(feet + body.Hip, Vector3.up, FxRamp.Smoke, 1, 12, 50);

            KyleHabitLight(body, view);
            // A blow felt: bits off the shoulder it fell on, and off nothing else of him.
            var moves = MotionOf<KyleMotion>(body);
            if (moves.FlinchAt > moves.SparkedAt && !view.IsDead && moves.Pose == (int)KylePose.Jolt)
            {
                moves.SparkedAt = moves.FlinchAt;
                var struck = ((KyleComer(feet) ?? feet + Vector3.down) - feet).normalized;
                var spot = feet + new Vector3(0, 1.45f, 0) + struck * 0.45f;
                Chips(spot, struck + Vector3.up * 0.5f, FxRamp.Steel, 4, 12, 60);
                Chips(spot, struck, FxRamp.Dawn, 2, 8, 40);
            }
            KyleNotoRing(body, winding && attack.Shape == AttackShape.Counter && !body.Countered, progress);
            NameEchoes(feet);
            // The colour of the next stroke gathering along the blade.
            if (puff && attack?.EchoOf != null && !view.IsDead && KyleNextTint() is KyleTint tint) Chips(feet + _kyleTip, Vector3.up, KyleRamp(tint), 1, 10, 120);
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
        }

        // A wind-up beginning: what is heard and seen at once.
        void KyleBegins(Body body, EntityView view, BossAttack attack)
        {
            var feet = body.Position;
            _kyleOpen = false;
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
            }
            if (Reached(HeroKyleArt.EnterLevel))
            {
                Hear(Sound.KyleCut, feet, 0.6f);
                // On the floor behind him, so that it does not lie over his waist as the blade comes level.
                AddFlash(feet, 1.6f, KyleWhite, FlashKind.Ring, behind: true);
            }
            else if (puff && frame > HeroKyleArt.EnterDraw && frame < HeroKyleArt.EnterLevel)
            {
                body.DustAt = Time.time + 0.12f;
                Chips(feet, Vector3.up, FxRamp.Mist, 1, 12, 160);
            }
        }

        // ---- Where the blade went ----

        // A straight cut in a colour: a glow, the white line, and a beat later its two edges parting. In the shape of whose
        // stroke it is (BossStroke; Kyle's own unless told).
        void KyleLine(Vector3 from, Vector3 to, float heavy, Color color, float hold = 0, BossStroke stroke = BossStroke.Echo)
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
                var line = Renderer(_root.transform, "Kyle's cut", Sprites.Centered($"fx/stroke/{stroke}/{pixels}", () => BossStrokeArt.Line(stroke, pixels)), tone);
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
        void KyleArc(Vector3 at, Vector3 along, float radius, float degrees, float heavy, Color color, BossStroke stroke = BossStroke.Echo)
        {
            float facing = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            int pixels = Mathf.Clamp(Mathf.RoundToInt(radius * Sprites.PixelsPerUnit / 4f) * 4, 12, 160);
            int wide = Mathf.Clamp(Mathf.RoundToInt(degrees / 10f) * 10, 30, 340);
            void Arc(float size, Color tone, float life, int order)
            {
                var arc = Renderer(_root.transform, "Kyle's cut", Sprites.Centered($"fx/strokearc/{stroke}/{pixels}/{wide}", () => BossStrokeArt.Arc(stroke, pixels, wide)), tone);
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

        // The picture of him as he is, left at a place and fading.
        void KyleGhost(Body body, Vector3 at, Color color, float life)
        {
            var ghost = Renderer(_root.transform, "Kyle's afterimage", WhiteOf(body), color);
            ghost.transform.localPosition = at;
            ghost.flipX = body.Shape.flipX;
            ghost.sortingOrder = body.Shape.sortingOrder - 1;
            _bits.Add(new Bit { Renderer = ghost, Velocity = Vector3.zero, Color = color, Life = life });
        }

        // ---- The straw dummies: this arena's pillars (World.HeroKyle.cs). ----

        // Whether the pillars in sight are his dummies.
        bool KylesGround => _bossInView?.Id == KyleId || _kyleHall != null;

        static int DummyLook(Vector3 at) => (Mathf.Abs(Mathf.FloorToInt(at.x)) * 7 + Mathf.Abs(Mathf.FloorToInt(at.y)) * 3) % 3;

        static Sprite DummySprite(int look, HeroKyleArt.DummyPart part, KyleTint tint = KyleTint.Dawn) =>
            Sprites.Get($"fx/kyledummy/{look}/{part}/{tint}", () => tint == KyleTint.Dawn ? HeroKyleArt.Dummy(look, part) : HeroKyleArt.Dummy(look, part, tint), new Vector2(0.5f, part == HeroKyleArt.DummyPart.Upper ? DummyCut : 0));

        // What each dummy last showed (BossProp.Order: which of his echoes comes next, from 1; 0 for plain straw).
        readonly Dictionary<int, int> _kyleShows = new Dictionary<int, int>();
        public int KyleDummiesLit { get; private set; }

        // The light a dummy stands in: that of the boss whose blow he will use next. It flares as his cut lights it, and
        // motes of it rise until the echo comes.
        KyleTint DummyTint(PropState prop, Vector3 at)
        {
            var echoes = prop.Order > 0 ? _bossInView?.Attacks.Where(a => a.EchoOf != null).ToList() : null;
            var tint = echoes != null && prop.Order <= echoes.Count ? KyleTintOf(echoes[prop.Order - 1].Id) : KyleTint.Dawn;
            _kyleShows.TryGetValue(prop.Id, out int shown);
            _kyleShows[prop.Id] = prop.Order;
            if (tint == KyleTint.Dawn) return tint;
            var middle = at + new Vector3(0, 0.7f, 0);
            if (shown != prop.Order)
            {
                KyleDummiesLit++;
                AddFlash(middle, 1.1f, KyleColor(HeroKyleArt.Bright(tint)), FlashKind.Impact);
                AddFlash(at, 1.3f, KyleColor(HeroKyleArt.Plain(tint)), FlashKind.Ring);
                Chips(middle, Vector3.up, KyleRamp(tint), 10, 26, 160);
                Hear(Sound.KyleStraw, at, 0.8f);
                Hear(Sound.KyleRead, at, 0.6f);
            }
            else if (Mathf.FloorToInt(Time.time * 5) != Mathf.FloorToInt((Time.time - Time.deltaTime) * 5)) Chips(middle, Vector3.up, KyleRamp(tint), 1, 14, 70);
            return tint;
        }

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
            KyleYieldsFrom(id);
            // Where he stood, and in his place at once: the last blow holds the picture still for a moment.
            if (Find(id) is Body body)
            {
                at += body.Shape.transform.localPosition;
                body.Shape.color = Color.clear;
            }
            else at.y -= _kyleFeet;
            var renderer = Renderer(_root.transform, "Kyle, yielding", null, Color.white);
            renderer.transform.localPosition = at;
            renderer.sortingOrder = FootOrder(at.y);
            renderer.flipX = turned;
            var fall = new Fall { Renderer = renderer, Since = Time.time, View = view, Turned = turned, Kyle = true };
            _falls.Add(fall);
            UpdateKyleFall(fall);
            _kyleBeaten = true;
            KyleYielded++;
            // He reads nobody any more. What he leaves comes once his knee is down, and lies to the sides of him while he is there.
            if (_kyleHabitLight != null) _kyleHabitLight.enabled = false;
            float kneels = _kyleFellJoints * JointSeconds + HeroKyleArt.YieldKneels();
            HoldLoot(at, kneels + 0.2f, 1.5f, HeroKyleArt.Seconds(KylePose.Yield) + KyleKneels - kneels);
            _lootApart = true;
            Hear(Sound.KyleYieldEnd, at, 1);
        }

        // The word that it is over, kept to the ground at his feet: a thin ring that is gone before it has gone far.
        void KyleBeatenRings(Vector3 at)
        {
            at.y -= _kyleFeet;
            Shockwave(at, 2.2f, new Color(1, 1, 1, 0.45f));
            Shockwave(at, 1.4f, new Color(1, 0.84f, 0.4f, 0.4f));
        }

        bool UpdateKyleFall(Fall fall)
        {
            if (fall.Frame < 0 && KyleFallJoint(fall)) return true;
            float age = Time.time - fall.Since - _kyleFellJoints * JointSeconds;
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
                if (last < HeroKyleArt.YieldDrops && frame >= HeroKyleArt.YieldDrops)
                {
                    // The sword on the ground.
                    Hear(Sound.Thump, at, 0.35f);
                    Chips(at + new Vector3(0, -0.2f, 0), Vector3.up, FxRamp.Dust, 3, 10, 160);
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
        SpriteRenderer _kyleHouse;
        readonly List<(SpriteRenderer Renderer, float X, float Y, float Speed)> _kyleMists = new List<(SpriteRenderer, float, float, float)>();
        Vector3 _kyleMiddle;
        bool _kyleBeaten;
        float _kyleLit;
        const int KyleMists = 7;

        // For the playtests: the hut stands, and how much of his last evening is there (0 to 1).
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
    }
}
