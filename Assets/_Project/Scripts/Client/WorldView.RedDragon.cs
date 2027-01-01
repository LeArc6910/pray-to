using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // EB8, the dragon of the red star (Docs/EndgameBosses/RedDragon.md): a red dragon on its four feet, bigger than the
    // screen likes, whose parts are struck and broken one by one. It is not a sheet of frames: its bones are posed for the
    // moment (Art/RedDragonArt.Motion.cs) and drawn from the way it faces (Art/RedDragonArt.cs), so it turns through
    // every angle and its foot is on the ground on the tick its blow lands. Its beats' own effects are in
    // WorldView.RedDragon.Beats.cs, its two finishers in WorldView.RedDragon.Ultimates.cs.
    sealed partial class WorldView
    {
        const string DragonId = "red_dragon";
        static readonly Color DragonFire = new Color(1, 0.55f, 0.18f), DragonStar = new Color(1, 0.3f, 0.2f), DragonGold = new Color(1, 0.82f, 0.42f), DragonDark = new Color(0.42f, 0.06f, 0.05f);
        static readonly Color DragonShade = new Color(0.03f, 0.01f, 0.03f, 0.42f);
        static readonly string[] DragonPartNames = { "머리", "왼 앞발", "오른 앞발", "왼 날개", "오른 날개", "목의 가시", "등의 가시", "허리의 가시", "꼬리", "가슴" };
        const float DragonFallSeconds = 4f, DragonFades = 1.4f;

        // ---- The page it is drawn on ----

        sealed class Dragon
        {
            readonly PixelImage _image = new PixelImage(RedDragonArt.Width, RedDragonArt.Height);
            readonly Color32[] _skin = new Color32[RedDragonArt.Width * RedDragonArt.Height];
            readonly Color32[] _white = new Color32[RedDragonArt.Width * RedDragonArt.Height];
            readonly Texture2D _skinPage = Sprites.Page(RedDragonArt.Width, RedDragonArt.Height);
            readonly Texture2D _whitePage = Sprites.Page(RedDragonArt.Width, RedDragonArt.Height);
            float _drawnAt = -1, _apart = 1 / 16f;

            public readonly Sprite Skin, White;
            public readonly DragonMotion Motion = new DragonMotion();
            public SpriteRenderer Shade;
            // Which way its body lies (radians, on the flat ground and not on the screen), and whether that is known yet.
            public float Yaw;
            public bool Faces;
            // How far it turned in this frame, in degrees to its left.
            public float Turned;
            public DragonLook Look = DragonLook.Whole;
            // What is left of each part, a share; when each was last struck, and broken.
            public readonly float[] Left = Enumerable.Repeat(1f, World.DragonParts).ToArray();
            public readonly float[] Struck = Enumerable.Repeat(-10f, World.DragonParts).ToArray();
            public readonly Vector3[] At = new Vector3[World.DragonParts];
            public bool Met, Flying;
            // Where its mouth, its breast, its feet and its tail's end are on the screen, from where it stands.
            public Vector3 Mouth, Chest, Tail, Along;
            public readonly Vector3[] Feet = new Vector3[4];
            public (float Since, BossState State) Cued;
            public float StunFor = 2, StunTold = -10;
            public int Drawn;

            public Dragon()
            {
                Skin = Sprites.OfPage(_skinPage);
                White = Sprites.OfPage(_whitePage);
            }

            // Draws it as it is now, no oftener than the device can spare: thirty times a second while a blow lands, sixteen otherwise, or six on a slow one;
            // at once where a blow lands.
            public void Draw(bool now)
            {
                if (!now && _drawnAt >= 0 && Time.unscaledTime - _drawnAt < _apart) return;
                float began = Time.realtimeSinceStartup;
                RedDragonArt.Draw(Motion.Pose, Yaw, Look, false, _image);
                Copy();
                _skinPage.SetPixels32(_skin);
                _skinPage.Apply(false, false);
                _whitePage.SetPixels32(_white);
                _whitePage.Apply(false, false);
                var joints = RedDragonArt.Last;
                Mouth = OnScreen(joints.Mouth);
                Along = OnScreen(joints.Look) - Mouth;
                Chest = OnScreen(joints.Chest);
                Tail = OnScreen(joints.TailTip);
                for (int i = 0; i < 4; i++) Feet[i] = OnScreen(joints.Feet[i]);
                _drawnAt = Time.unscaledTime;
                _apart = Motion.Apart(Time.realtimeSinceStartup - began);
                Drawn++;
            }

            // The picture as Unity has its pages, bottom row first, and all of it white beside it. A colour is four bytes in both,
            // so that whole rows are copied at once: dot by dot this took a fifth of the drawing's time.
            void Copy()
            {
                const int wide = RedDragonArt.Width, high = RedDragonArt.Height;
                var from = MemoryMarshal.Cast<Rgba, Color32>(_image.Pixels);
                for (int y = 0; y < high; y++) from.Slice(y * wide, wide).CopyTo(new System.Span<Color32>(_skin, (high - 1 - y) * wide, wide));
                var skin = MemoryMarshal.Cast<Color32, uint>(_skin);
                var white = MemoryMarshal.Cast<Color32, uint>(_white);
                for (int i = 0; i < skin.Length && i < white.Length; i++)
                {
                    uint dot = skin[i];
                    white[i] = dot == 0 ? 0 : dot | 0x00FFFFFFu;
                }
            }

            // A point of its own (ahead, to its left, up) as the picture shows it.
            public Vector3 OnScreen(Bone3 at)
            {
                float cos = Mathf.Cos(Yaw), sin = Mathf.Sin(Yaw);
                return new Vector3(at.X * cos - at.Y * sin, (at.X * sin + at.Y * cos) * World.DragonFlat + at.Z * World.DragonRise, 0);
            }

            public void Dispose()
            {
                if (Shade != null) Object.Destroy(Shade.gameObject);
                Object.Destroy(Skin);
                Object.Destroy(White);
                Object.Destroy(_skinPage);
                Object.Destroy(_whitePage);
            }
        }

        readonly Dictionary<Body, Dragon> _dragons = new Dictionary<Body, Dragon>();
        readonly List<Body> _dragonsGone = new List<Body>();

        // What is left of each part of the one that is fought, and which it draws light into (-1: none); null where none is.
        public float[] DragonPartsLeft
        {
            get
            {
                if (_dragons.Count == 0 || _bossInView?.Id != DragonId) return null;
                foreach (var dragon in _dragons.Values) if (dragon.Met) return dragon.Left;
                return null;
            }
        }
        public int DragonPartLit
        {
            get
            {
                foreach (var dragon in _dragons.Values) if (dragon.Met) return dragon.Look.Lit;
                return -1;
            }
        }

        // For the playtests.
        public int DragonDrawn => _dragons.Count == 0 ? 0 : _dragons.Values.First().Drawn;
        public string DragonDoes => _dragons.Count == 0 ? "" : _dragons.Values.First().Motion.Doing.ToString();
        public string DragonPartsShown => _dragons.Count == 0 ? "" : string.Concat(_dragons.Values.First().Left.Select(l => l > 0 ? '1' : '0'));
        public int DragonBreaks { get; private set; }

        Dragon DragonOf(Body body)
        {
            if (_dragons.TryGetValue(body, out var dragon)) return dragon;
            dragon = new Dragon { Yaw = body.Faced.Angle };
            dragon.Shade = Renderer(_root.transform, "Dragon shadow", dragon.White, Color.clear);
            return _dragons[body] = dragon;
        }

        // The one in view, for what is drawn from where its mouth or its breast is.
        (Body Body, Dragon Dragon) DragonNear()
        {
            foreach (var pair in _dragons)
                if (pair.Key.BossState != BossState.Dormant) return (pair.Key, pair.Value);
            return (null, null);
        }

        // ---- How it stands and moves ----

        void AnimateDragon(Body body, Vec2 facing, bool dead, bool moving)
        {
            var dragon = DragonOf(body);
            body.White = null;
            body.Shape.flipX = body.Glow.flipX = false;
            body.Top = -body.Feet + RedDragonArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            if (dead)
            {
                body.Shape.sprite = body.Glow.sprite = null;
                dragon.Shade.enabled = false;
                return;
            }
            float delta = Time.deltaTime, since = Time.time - body.BossSince;
            ReadDragonParts(body, dragon, facing);
            var motion = dragon.Motion;
            // (Stunned out of its finisher it gets its head up only once it is worn out no more: BossState.Groggy.)
            float stunned = Time.time - dragon.StunTold < 0.6f ? dragon.StunFor : World.StunSeconds;
            motion.Do(body.BossState, body.EntersAgain, body.EnterSeconds, StaysDown(body, stunned) ? stunned / 0.62f : stunned, body.TiredFor);
            if (body.BossState == BossState.Dormant) body.EnterFrame = -1;
            // Met again, it is on its feet by the time it is looked at.
            if (body.BossState == BossState.Enter)
                body.EnterFrame = Mathf.FloorToInt((body.EntersAgain ? 0.62f + 0.38f * Mathf.Clamp01(since / body.EnterSeconds) : Mathf.Clamp01(since / body.EnterSeconds)) * 100);
            bool landed = motion.Doing == DragonMotion.Whole.None && TrackDragonStrokes(body, dragon);
            // It looks at whoever stands nearest before it, where nothing else has its eyes.
            var toward = At3(_client.Position) - body.Position;
            float look = _client.IsDead || toward.magnitude > 24 ? 0 : TurnFrom(dragon.Yaw, new Vec2(toward.x, toward.y / World.DragonFlat));
            float walked = Vector3.Distance(body.Position, body.LastPosition);
            // Carried over the ground in one leap, it is not walking; nor is one put somewhere else.
            if (dragon.Flying || walked > 1.5f) walked = 0;
            motion.Step(delta, walked, dragon.Turned, look, moving && walked > 0);
            var glow = dragon.Look;
            glow.Heat = motion.Heat;
            glow.Fire = motion.Fire;
            dragon.Look = glow;
            dragon.Draw(landed || body.Shape.sprite != dragon.Skin);
            body.Shape.sprite = dragon.Skin;
            body.Glow.sprite = dragon.White;
            if (motion.Stepped != 0 && motion.High < 0.1f) DragonTreads(body, dragon, motion.Stepped);
        }

        // Degrees off to its left something that way is, from where it faces.
        static float TurnFrom(float yaw, Vec2 way) => way.Length < 0.01f ? 0 : Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, way.Angle * Mathf.Rad2Deg);

        // Which way it lies and what is left of each part, off the parts themselves (PropKind.Limb).
        void ReadDragonParts(Body body, Dragon dragon, Vec2 facing)
        {
            Vec2? tail = null, breast = null;
            int broken = 0, bared = 0, lit = -1;
            bool any = false;
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Limb) continue;
                int part = prop.Order & 15;
                if (part >= World.DragonParts) continue;
                any = true;
                if (part == (int)World.DragonPart.Tail) tail = prop.Position;
                if (part == (int)World.DragonPart.Chest) breast = prop.Position;
                if ((prop.Mark & 32) != 0) broken |= 1 << part;
                if ((prop.Mark & 64) != 0) bared |= 1 << part;
                if (prop.Lit) lit = part;
                float left = (prop.Mark & 32) != 0 ? 0 : prop.Health / 255f;
                if (dragon.Met && left < dragon.Left[part] - 0.001f) dragon.Struck[part] = Time.time;
                dragon.Left[part] = left;
                dragon.At[part] = At3(prop.Position);
                dragon.Flying = (prop.Mark & 128) != 0;
            }
            if (!any)
            {
                dragon.Met = dragon.Flying = false;
                // Its parts go as it dies, before its fall is told: it falls with what was broken off it still broken.
                if (body.BossState != BossState.Dormant) broken = dragon.Look.Broken;
                else for (int i = 0; i < World.DragonParts; i++) dragon.Left[i] = 1;
            }
            else dragon.Met = true;
            var way = facing;
            if (tail is Vec2 behind && breast is Vec2 before)
            {
                // Told from what is before and what is behind it, each brought down to the ground it is over.
                var lies = new Vec2(before.X - behind.X, (before.Y - behind.Y - 0.6f * World.DragonRise) / World.DragonFlat);
                if (lies.Length > 1) way = lies;
            }
            float was = dragon.Yaw;
            if (!dragon.Faces)
            {
                dragon.Yaw = way.Angle;
                dragon.Faces = any;
                dragon.Turned = 0;
            }
            else
            {
                dragon.Yaw += TurnFrom(was, way) * Mathf.Deg2Rad * (1 - Mathf.Exp(-Time.deltaTime * 14));
                dragon.Turned = Mathf.DeltaAngle(was * Mathf.Rad2Deg, dragon.Yaw * Mathf.Rad2Deg);
            }
            var look = dragon.Look;
            (look.Broken, look.Bared, look.Lit) = (broken, bared, lit);
            dragon.Look = look;
        }

        // Its picture where it is: over the ground it stands on by the picture's own floor, higher as it flies.
        void DragonExtras(Body body, EntityView view)
        {
            var dragon = DragonOf(body);
            body.Shadow.enabled = false;
            if (view.IsDead) return;
            const float middle = (RedDragonArt.Height / 2f - RedDragonArt.Floor) / Sprites.PixelsPerUnit;
            float high = dragon.Motion.High;
            var shaken = body.Shape.transform.localPosition + new Vector3(0, body.Feet, 0);
            // A blow does not push something this heavy about.
            shaken *= 0.35f;
            body.Shape.transform.localPosition = body.Glow.transform.localPosition = shaken + new Vector3(0, middle + high, 0);
            body.Shape.transform.localScale = body.Glow.transform.localScale = Vector3.one;
            int order = high > 0.6f ? 18500 : FootOrder(body.Position.y + 0.4f);
            body.Shape.sortingOrder = order;
            body.Glow.sortingOrder = order + 1;
            var struck = body.Glow.color;
            struck.a *= 0.4f;
            body.Glow.color = struck;
            dragon.Shade.enabled = true;
            // Smaller and paler the higher it is.
            float up = Mathf.Clamp01(high / 5), flat = Mathf.Lerp(0.34f, 0.5f, up), size = 1 - 0.18f * up;
            dragon.Shade.transform.localPosition = body.Position + new Vector3(0, middle * flat - 0.25f, 0);
            dragon.Shade.transform.localScale = new Vector3(size, flat * size, 1);
            dragon.Shade.color = Faded(DragonShade, DragonShade.a * (1 - 0.35f * up));
            dragon.Shade.sortingOrder = ScarOrder + 1;
            if (dragon.Cued != (body.BossSince, view.BossState))
            {
                dragon.Cued = (body.BossSince, view.BossState);
                DragonCue(body, dragon, view);
            }
            DragonGivesOff(body, dragon, view);
        }

        // The sound and the stir of a state just come to.
        void DragonCue(Body body, Dragon dragon, EntityView view)
        {
            var mouth = body.Position + dragon.Mouth;
            switch (view.BossState)
            {
                case BossState.Roar:
                    Later(DragonMotion.RoarSeconds * 0.26f, () =>
                    {
                        Hear(Sound.DragonRoar, mouth, 1);
                        Shockwave(body.Position + dragon.Mouth, 8, DragonFire, bold: true);
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.32f);
                    });
                    break;
                case BossState.Stun:
                    Hear(Sound.DragonHurt, mouth, 1);
                    Later(0.44f, () =>
                    {
                        Thud(body, 0.35f, 1);
                        Chips(body.Position + dragon.Mouth, Vector3.up, FxRamp.Dust, 12, 26, 220);
                    });
                    break;
            }
        }

        // A foot set down: the ground gives a little under every one of them.
        void DragonTreads(Body body, Dragon dragon, int feet)
        {
            for (int i = 0; i < 4; i++)
            {
                if ((feet >> i & 1) == 0) continue;
                var at = body.Position + dragon.Feet[i];
                Chips(at, Vector3.up, FxRamp.Dust, 3, 10, 150);
                Hear(Sound.DragonStep, at, i < 2 ? 0.55f : 0.4f);
                if (Settings.ScreenShake && Vector3.Distance(at, _self.Position) < 14) _shake = Mathf.Max(_shake, 0.035f);
            }
        }

        float _dragonSpark;

        // Sparks off its mouth while it holds fire, off its breast while that lies open, and off the part a star is lit in.
        void DragonGivesOff(Body body, Dragon dragon, EntityView view)
        {
            if (Time.time < _dragonSpark) return;
            _dragonSpark = Time.time + 0.09f;
            var from = body.Position + new Vector3(0, dragon.Motion.High, 0);
            if (dragon.Look.Heat > 0.3f) Chips(from + dragon.Mouth, Vector3.up, FxRamp.Fire, 1, 10, 80);
            if (dragon.Look.Bare((int)World.DragonPart.Chest)) Chips(from + dragon.Chest, Vector3.up, FxRamp.Fire, 1, 14, 120);
            if (dragon.Look.Lit >= 0 && Random.value < 0.7f)
            {
                var at = dragon.At[dragon.Look.Lit];
                var off = (Vector3)(Random.insideUnitCircle.normalized * 2.2f);
                Chips(at + off, -off, FxRamp.Danger, 1, 26, 14);
            }
        }

        // ---- A part broken ----

        // World tells it where the part was (Impact, 3), or that the star in it was put out (Impact, 5).
        void DragonPartBreaks(int id, Vector3 at, bool star)
        {
            foreach (var pair in _dragons)
            {
                if (pair.Key.EntityId != id) continue;
                pair.Value.StunFor = star ? World.NovaStun : World.PartStun;
                pair.Value.StunTold = Time.time;
                if (star) at = pair.Key.Position + pair.Value.Chest;
                else
                {
                    int part = 0;
                    float near = float.MaxValue;
                    for (int i = 0; i < World.DragonParts; i++)
                    {
                        float far = Vector3.Distance(pair.Value.At[i], at);
                        if (far < near) (near, part) = (far, i);
                    }
                    _floating.Add(new Floating { Position = at + new Vector3(0, 1.2f, 0), Text = DragonPartNames[part] + " 부서짐!", Color = DragonGold, Big = true });
                }
            }
            DragonBreaks++;
            Hear(star ? Sound.DragonStarBreak : Sound.DragonBreak, at, 1);
            AddFlash(at, star ? 4.5f : 2.8f, DragonGold, FlashKind.Impact);
            Shockwave(at, star ? 11 : 6, DragonFire, bold: true);
            // Scales and spines off it, and what burned under them.
            Chips(at, Vector3.up, FxRamp.Blood, 14, 40, 260);
            Chips(at, Vector3.up, FxRamp.Fire, 14, 32, 300);
            Explode(at, star ? 3.4f : 2, FxRamp.Fire, air: true, big: star);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, star ? 0.5f : 0.36f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, star ? 0.16f : 0.11f);
            if (star) ScreenFlash(Faded(DragonGold, 0.3f), 0.3f);
        }

        // ---- The way in: it lies curled in its own ash, lifts its head, gets up, shakes and roars ----

        void DragonEntrance(Body body, int frame, int last, bool puff)
        {
            bool Reached(int at) => last < at && frame >= at;
            var dragon = DragonOf(body);
            var at = body.Position;
            if (Reached(14)) Hear(Sound.DragonBreathe, at, 1);
            if (frame >= 33 && frame < 66 && puff)
            {
                body.DustAt = Time.time + 0.07f;
                Chips(at + new Vector3(Random.Range(-3f, 3f), Random.Range(0.2f, 1.8f), 0), Vector3.up, FxRamp.Dust, 2, 18, 160);
            }
            if (Reached(40)) Thud(body, 0.18f, 0.6f);
            if (Reached(54)) Thud(body, 0.24f, 0.8f);
            if (Reached(62))
            {
                Hear(Sound.DragonShake, at, 0.9f);
                Chips(at + new Vector3(0, 1.6f, 0), Vector3.up, FxRamp.Dust, 16, 34, 260);
            }
            if (Reached(78))
            {
                Hear(Sound.DragonRoar, at, 1);
                ScreenFlash(Faded(DragonFire, 0.22f), 0.35f);
                Shockwave(at + dragon.Mouth, 12, DragonFire, bold: true);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
            }
            if (frame >= 80 && frame < 94 && puff)
            {
                body.DustAt = Time.time + 0.16f;
                Shockwave(at + dragon.Mouth, 6, DragonFire);
                Chips(at + dragon.Mouth, dragon.Along, FxRamp.Fire, 3, 30, 50);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
            }
        }

        // ---- Its fall: its legs give one after another, its head comes down last, and the fire goes out of it ----

        void DragonFalls(int id, Vector3 at)
        {
            Dragon dragon = null;
            foreach (var pair in _dragons)
                if (pair.Key.EntityId == id || dragon == null)
                {
                    dragon = pair.Value;
                    _dragonsGone.Clear();
                    _dragonsGone.Add(pair.Key);
                }
            if (dragon == null) return;
            foreach (var body in _dragonsGone) _dragons.Remove(body);
            const float middle = (RedDragonArt.Height / 2f - RedDragonArt.Floor) / Sprites.PixelsPerUnit;
            var renderer = Renderer(_root.transform, "Fallen dragon", dragon.Skin, Color.white);
            renderer.transform.localPosition = at + new Vector3(0, middle, 0);
            renderer.sortingOrder = FootOrder(at.y + 0.4f);
            dragon.Shade.enabled = true;
            dragon.Shade.transform.localPosition = at + new Vector3(0, middle * 0.34f - 0.25f, 0);
            dragon.Shade.transform.localScale = new Vector3(1, 0.34f, 1);
            dragon.Motion.Begin(DragonMotion.Whole.Fall, DragonFallSeconds);
            var look = dragon.Look;
            look.Lit = -1;
            dragon.Look = look;
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, Dragon = dragon, Frame = -1 });
            Hear(Sound.DragonFall, at, 1);
            AddFlash(at + new Vector3(0, 2, 0), 4, DragonGold, FlashKind.Impact);
            Shockwave(at, 10, DragonFire, bold: true);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.2f);
            ScreenFlash(Faded(DragonGold, 0.35f), 0.25f);
        }

        // One frame of it; false once it is gone.
        bool UpdateDragonFall(Fall fall)
        {
            var dragon = fall.Dragon;
            float age = Time.time - fall.Since;
            if (age >= DragonFallSeconds + DragonFades)
            {
                Object.Destroy(fall.Renderer.gameObject);
                dragon.Dispose();
                return false;
            }
            dragon.Motion.Step(Time.deltaTime, 0, 0, 0, false);
            var look = dragon.Look;
            look.Heat = dragon.Motion.Heat;
            look.Fire = 0;
            dragon.Look = look;
            if (age < DragonFallSeconds) dragon.Draw(fall.Frame < 0);
            float gone = Mathf.Clamp01((age - DragonFallSeconds) / DragonFades);
            // It cools to ash from the outside in, and the ash blows off.
            fall.Renderer.color = Color.Lerp(Color.white, new Color(0.34f, 0.3f, 0.32f, 0), gone);
            dragon.Shade.color = Faded(DragonShade, DragonShade.a * (1 - gone));
            dragon.Shade.sortingOrder = ScarOrder + 1;
            int beat = Mathf.FloorToInt(age * 12), was = fall.Frame;
            if (beat == was) return true;
            fall.Frame = beat;
            var at = fall.Renderer.transform.localPosition;
            bool Passed(float share) => was < share * DragonFallSeconds * 12 && beat >= share * DragonFallSeconds * 12;
            if (Passed(0.3f) || Passed(0.46f) || Passed(0.6f))
            {
                Hear(Sound.DragonCrash, at, 0.9f);
                Chips(at + new Vector3(Random.Range(-3f, 3f), -1.8f, 0), Vector3.up, FxRamp.Dust, 14, 30, 220);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            }
            if (age > DragonFallSeconds * 0.55f)
                Chips(at + new Vector3(Random.Range(-7f, 7f) * (1 - 0.4f * gone), Random.Range(-2.2f, 0.6f), 0), Vector3.up, gone > 0 ? FxRamp.Dust : FxRamp.Fire, 2, 24, 50);
            return true;
        }

        // The view stands back from something this big while it fights, a little less than from the whale.
        const float DragonDrawBack = 1.26f;
        float _dragonBack;

        float DragonFit(float deltaTime)
        {
            bool fights = false;
            foreach (var body in _dragons.Keys) fights |= body.BossState != BossState.Dormant && Vector3.Distance(body.Position, _self.Position) < 28;
            _dragonBack = Mathf.MoveTowards(_dragonBack, fights ? 1 : 0, Settings.ReduceMotion ? 1 : deltaTime * 0.8f);
            return Mathf.Lerp(1, DragonDrawBack, Mathf.SmoothStep(0, 1, _dragonBack));
        }
    }
}
