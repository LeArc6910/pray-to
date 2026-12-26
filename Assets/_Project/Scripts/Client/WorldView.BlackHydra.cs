using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // EB9, the black hydra (Docs/BlackHydra.md): a lizard with three heads on long necks, each cut off by itself, all three
    // of which have to be gone before the first grows again. As the red dragon it is no sheet of frames: its bones are posed
    // for the moment (Art/BlackHydraArt.Motion.cs) and drawn from the way it faces (Art/BlackHydraArt.cs). While it is down
    // in the water its heads stand out of holes of their own. Its beats are in WorldView.BlackHydra.Beats.cs, its two
    // finishers in WorldView.BlackHydra.Ultimates.cs, its lake in WorldView.BlackHydra.Lair.cs.
    sealed partial class WorldView
    {
        const string HydraId = "black_hydra";
        static readonly Color HydraGreen = new Color(0.55f, 0.92f, 0.78f), HydraWater = new Color(0.42f, 0.86f, 0.79f), HydraDeep = new Color(0.16f, 0.42f, 0.44f), HydraEye = new Color(1, 0.86f, 0.36f);
        static readonly Color HydraShade = new Color(0.01f, 0.03f, 0.04f, 0.46f);
        internal static readonly string[] HydraHeadNames = { "사나운 머리", "교활한 머리", "조는 머리" };
        const float HydraRoarSeconds = 1.8f, HydraFallSeconds = 5, HydraFades = 0.6f, HydraGrows = 1.1f;
        // From its last blow until the lake begins to clear, and how long that takes.
        const float HydraClearsAt = 3.4f, HydraClears = 4.2f;

        // ---- The pages it is drawn on ----

        // A picture made anew as it changes, with its white one if it can be struck.
        sealed class HydraPage
        {
            public readonly PixelImage Image;
            readonly Color32[] _pixels;
            readonly Texture2D _page;
            public readonly Sprite Sprite;

            public HydraPage(int wide, int high)
            {
                Image = new PixelImage(wide, high);
                _pixels = new Color32[wide * high];
                _page = Sprites.Page(wide, high);
                Sprite = Sprites.OfPage(_page);
            }

            public void Take(PixelImage from, bool white)
            {
                for (int y = 0; y < from.Height; y++)
                {
                    int row = (from.Height - 1 - y) * from.Width;
                    for (int x = 0; x < from.Width; x++)
                    {
                        var p = from[x, y];
                        _pixels[row + x] = p.A == 0 ? default : white ? new Color32(255, 255, 255, p.A) : new Color32(p.R, p.G, p.B, p.A);
                    }
                }
                _page.SetPixels32(_pixels);
                _page.Apply(false, false);
            }

            public void Dispose()
            {
                Object.Destroy(Sprite);
                Object.Destroy(_page);
            }
        }

        // A head by itself, out of a hole in the water.
        sealed class HydraNeck
        {
            public HydraPage Page;
            public SpriteRenderer Renderer;
            public Vector3 Hole;
            // When the hole opens; well past once it is shut.
            public float Opens = -99;
            public float Yaw, DrawnAt;
            public bool Up;
        }

        sealed class Hydra
        {
            readonly HydraPage _skin = new HydraPage(BlackHydraArt.Width, BlackHydraArt.Height), _white = new HydraPage(BlackHydraArt.Width, BlackHydraArt.Height);
            float _drawnAt = -1, _apart = 1 / 16f;

            public Sprite Skin => _skin.Sprite;
            public Sprite White => _white.Sprite;
            public readonly HydraMotion Motion = new HydraMotion();
            public readonly HydraNeck[] Necks = { new HydraNeck(), new HydraNeck(), new HydraNeck() };
            public SpriteRenderer Shade;
            // Which way its body lies (radians, on the flat ground and not on the screen), and whether that is known yet.
            public float Yaw, Turned;
            public bool Faces, Met;
            // What is left of each head, a share, and where it is; which are cut off, which are down where a sword reaches.
            public readonly float[] Left = { 1, 1, 1 };
            public readonly float[] Struck = { -10, -10, -10 };
            public readonly Vector3[] At = new Vector3[World.HydraHeads];
            public int Cut, Low, Shut = -1;
            // What its picture has been told is cut.
            public int Told;
            public bool Sunk;
            // How deep it was the frame before, and when the water next breaks over it.
            public float Was, FrothsAt, BoilsTill;
            // What is left of the time the necks have, a share (0: none cut), and how long all of it is.
            public float Window, WindowFor = World.HydraWindow, WindowFrom = -1;
            float _windowWas;
            public readonly Vector3[] Mouth = new Vector3[World.HydraHeads], Along = new Vector3[World.HydraHeads], Stump = new Vector3[World.HydraHeads], Feet = new Vector3[4];
            public Vector3 Chest, Tail;
            public (float Since, BossState State) Cued;
            public float GrowsTill = -1, SpeaksAt, SeenAt;
            public int Drawn;

            public Vector3 HeadOnScreen(int head) => Mouth[head] - Along[head] * 0.6f;

            // How long the necks have in all is not told: with others about it is shorter, and the way it runs out says which.
            public void ReadWindow(float share, int alive)
            {
                if (share <= 0) WindowFrom = -1;
                else if (WindowFrom < 0)
                {
                    WindowFrom = Time.time;
                    _windowWas = share;
                    WindowFor = alive > 1 ? World.HydraWindow : World.HydraWindowAlone;
                }
                else if (Time.time - WindowFrom > 1 && _windowWas - share > 0.02f)
                {
                    float all = (Time.time - WindowFrom) / (_windowWas - share);
                    if (all < 14) WindowFor = all < (World.HydraWindow + World.HydraWindowAlone) / 2 ? World.HydraWindow : World.HydraWindowAlone;
                }
                Window = share;
            }

            // As it is now, no oftener than the device can spare: sixteen times a second, or six on a slow one; at once where
            // a blow lands.
            public void Draw(bool now)
            {
                if (!now && _drawnAt >= 0 && Time.unscaledTime - _drawnAt < _apart) return;
                float began = Time.realtimeSinceStartup;
                BlackHydraArt.Draw(Motion.Pose, Yaw, Motion.Look, false, _skin.Image);
                _skin.Take(_skin.Image, false);
                _white.Take(_skin.Image, true);
                var joints = BlackHydraArt.Last;
                for (int i = 0; i < World.HydraHeads; i++)
                {
                    Mouth[i] = OnScreen(joints.Mouth[i]);
                    Along[i] = OnScreen(joints.Look[i]) - Mouth[i];
                    Stump[i] = OnScreen(joints.Stump[i]);
                }
                Chest = OnScreen(joints.Chest);
                Tail = OnScreen(joints.TailTip);
                for (int i = 0; i < 4; i++) Feet[i] = OnScreen(joints.Feet[i]);
                _drawnAt = Time.unscaledTime;
                _apart = Mathf.Clamp((Time.realtimeSinceStartup - began) * 7, 1 / 16f, 1 / 6f);
                Drawn++;
            }

            // A point of its own (ahead, to its left, up) as the picture shows it.
            public Vector3 OnScreen(Bone3 at)
            {
                float cos = Mathf.Cos(Yaw), sin = Mathf.Sin(Yaw);
                return new Vector3(at.X * cos - at.Y * sin, (at.X * sin + at.Y * cos) * World.DragonFlat + at.Z * World.DragonRise, 0);
            }

            // A spot off its middle on the screen's ground as one of its own.
            public Bone3 Own(Vector3 off)
            {
                float cos = Mathf.Cos(Yaw), sin = Mathf.Sin(Yaw), x = off.x, y = off.y / World.DragonFlat;
                return new Bone3(x * cos + y * sin, y * cos - x * sin, 0);
            }

            public void Dispose()
            {
                if (Shade != null) Object.Destroy(Shade.gameObject);
                foreach (var neck in Necks)
                {
                    if (neck.Renderer != null) Object.Destroy(neck.Renderer.gameObject);
                    neck.Page?.Dispose();
                }
                _skin.Dispose();
                _white.Dispose();
            }
        }

        readonly Dictionary<Body, Hydra> _hydras = new Dictionary<Body, Hydra>();

        Hydra HydraFought
        {
            get
            {
                if (_hydras.Count == 0 || _bossInView?.Id != HydraId) return null;
                foreach (var hydra in _hydras.Values) if (hydra.Met) return hydra;
                return null;
            }
        }

        // For the bars of its heads (GameRoot.HydraHeads.cs): what is left of each, null where none is fought.
        internal float[] HydraHeadsLeft => HydraFought?.Left;
        internal int HydraHeadsCut => HydraFought?.Cut ?? 0;
        // The head whose mouth is shut for the wave that comes next, or -1.
        internal int HydraHeadShut => HydraFought?.Shut ?? -1;
        // What is left of the time to cut the rest off, a share and in seconds.
        internal float HydraWindowShare => HydraFought?.Window ?? 0;
        internal float HydraWindowSeconds => HydraFought is Hydra hydra ? hydra.Window * hydra.WindowFor : 0;
        internal bool HydraHeadStruck(int head) => HydraFought is Hydra hydra && Time.time - hydra.Struck[head] < 0.16f;

        // For the playtests.
        public int HydraDrawn => _hydras.Count == 0 ? 0 : _hydras.Values.First().Drawn;
        public string HydraDoes => _hydras.Count == 0 ? "" : _hydras.Values.First().Motion.Doing.ToString();
        public string HydraHeadsShown => _hydras.Count == 0 ? "" : string.Concat(_hydras.Values.First().Left.Select(l => l > 0 ? '1' : '0'));
        public bool HydraUnder => _hydras.Count > 0 && _hydras.Values.First().Sunk;
        public float HydraLake => _hydraClear;
        public int HydraCuts { get; private set; }
        public int HydraRegrowths { get; private set; }

        Hydra HydraOf(Body body)
        {
            if (_hydras.TryGetValue(body, out var hydra)) return hydra;
            hydra = new Hydra { Yaw = body.Faced.Angle };
            hydra.Shade = Renderer(_root.transform, "Hydra shadow", hydra.White, Color.clear);
            return _hydras[body] = hydra;
        }

        (Body Body, Hydra Hydra) HydraNear()
        {
            foreach (var pair in _hydras)
                if (pair.Key.BossState != BossState.Dormant) return (pair.Key, pair.Value);
            return (null, null);
        }

        // ---- How it stands and moves ----

        void AnimateHydra(Body body, Vec2 facing, bool dead, bool moving)
        {
            var hydra = HydraOf(body);
            hydra.SeenAt = Time.time;
            body.White = null;
            body.Shape.flipX = body.Glow.flipX = false;
            body.Top = -body.Feet + BlackHydraArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            if (dead)
            {
                body.Shape.sprite = body.Glow.sprite = null;
                hydra.Shade.enabled = false;
                foreach (var neck in hydra.Necks) if (neck.Renderer != null) neck.Renderer.enabled = false;
                return;
            }
            float since = Time.time - body.BossSince;
            ReadHydraParts(body, hydra, facing);
            var motion = hydra.Motion;
            switch (body.BossState)
            {
                case BossState.Dormant:
                    motion.Begin(HydraMotion.Whole.Asleep, 1);
                    body.EnterFrame = -1;
                    break;
                case BossState.Enter:
                    // Met again, it is out of the water by the time it is looked at.
                    motion.Begin(body.EntersAgain ? HydraMotion.Whole.Roar : HydraMotion.Whole.Enter, body.EnterSeconds);
                    body.EnterFrame = Mathf.FloorToInt((body.EntersAgain ? 0.8f + 0.2f * Mathf.Clamp01(since / body.EnterSeconds) : Mathf.Clamp01(since / body.EnterSeconds)) * 100);
                    break;
                case BossState.Roar: motion.Begin(HydraMotion.Whole.Roar, HydraRoarSeconds); break;
                case BossState.Stun: motion.Begin(HydraMotion.Whole.Stun, HydraCutLately ? World.HydraReel : World.StunSeconds); break;
                // It bends over what grows out of it, if it has nothing else to do.
                case BossState.Approach when Time.time < hydra.GrowsTill: motion.Begin(HydraMotion.Whole.Regrow, HydraGrows); break;
                default: motion.Begin(HydraMotion.Whole.None, 1); break;
            }
            bool landed = motion.Doing == HydraMotion.Whole.None && TrackHydraStrokes(body, hydra);
            for (int i = 0; i < World.HydraHeads; i++)
                if ((hydra.Cut >> i & 1) != 0 && (hydra.Told >> i & 1) == 0)
                {
                    motion.Cut(i);
                    hydra.Told |= 1 << i;
                }
            if ((hydra.Told & ~hydra.Cut) != 0 && hydra.Met)
            {
                motion.Grow(HydraGrows);
                hydra.Told = hydra.Cut;
                hydra.GrowsTill = Time.time + HydraGrows;
            }
            int lit = 0;
            for (int i = 0; i < World.HydraHeads; i++) if (Time.time - hydra.Struck[i] < 0.1f) lit |= 1 << i;
            hydra.Shut = HydraShuts(body, hydra);
            motion.Heads(hydra.Shut < 0 ? 0 : 1 << hydra.Shut, lit, body.BossState == BossState.Dormant ? 0.15f : Mathf.Clamp01(0.3f + 0.35f * HydraPhase(body)));
            // It looks at whoever stands nearest before it, where nothing else has its eyes.
            var toward = At3(_client.Position) - body.Position;
            float look = _client.IsDead || toward.magnitude > 24 ? 0 : TurnFrom(hydra.Yaw, new Vec2(toward.x, toward.y / World.DragonFlat));
            float walked = Vector3.Distance(body.Position, body.LastPosition);
            // Carried along under the water it is not walking; nor is it when put somewhere else.
            if (hydra.Sunk || walked > 1.5f) walked = 0;
            motion.Step(Time.deltaTime, walked, hydra.Turned, look, moving && walked > 0);
            hydra.Draw(landed || body.Shape.sprite != hydra.Skin);
            body.Shape.sprite = hydra.Skin;
            body.Glow.sprite = hydra.White;
            if (motion.Stepped != 0 && !hydra.Sunk && Mathf.Abs(motion.High) < 0.1f) HydraTreads(body, hydra, motion.Stepped);
            HydraFroths(body.Position, hydra, 0.12f, body.BossState != BossState.Enter);
            DrawHydraNecks(body, hydra);
            DrawHydraWells(body, hydra);
        }

        // White water where it goes under and where it comes up: along its back from its tail to its breast, and over each
        // head as it meets the water. It hides the last of it (a spine's tip, a horn's) going down.
        void HydraFroths(Vector3 at, Hydra hydra, float apart, bool tail)
        {
            const float gone = -3.4f;
            float high = hydra.Motion.High, was = hydra.Was;
            hydra.Was = high;
            bool boils = Time.time < hydra.BoilsTill, up = boils || high > was + 0.001f;
            if (!boils && (Mathf.Abs(high - was) < 0.001f || Mathf.Abs(high - was) > 3.5f || high > -0.25f && was > -0.25f || high < gone && was < gone) || Time.time < hydra.FrothsAt) return;
            hydra.FrothsAt = Time.time + apart;
            var along = new Vector3(Mathf.Cos(hydra.Yaw), Mathf.Sin(hydra.Yaw) * World.DragonFlat, 0);
            void Froth(Vector3 where, float half, float wide) => AddBossFx(BossFx.HydraFroth, where + new Vector3(0, -0.4f, 0), new BossContext { Size = half * Ppu, Width = wide * Ppu, Dir = hydra.Yaw * Mathf.Rad2Deg, Big = up });
            if (tail) Froth(at - along * 4.6f + new Vector3(0, 0.6f, 0), 3.4f, 0.7f);
            Froth(at + along * 1.4f, 2.6f, 1.8f);
            if (boils) return;
            for (int i = 0; i < World.HydraHeads; i++)
            {
                if ((hydra.Cut >> i & 1) != 0) continue;
                var mouth = hydra.Mouth[i];
                // Only where it meets the water: not while it is still up in the air.
                float over = mouth.y - along.y * 5;
                if (Mathf.Abs(over) < 1.8f) Froth(at + mouth, 1, 0.8f);
            }
        }

        float _hydraCutAt = -10;
        bool HydraCutLately => Time.time - _hydraCutAt < 0.6f;

        static int HydraPhase(Body body) => Mathf.Clamp(body.BossPhase - 1, 0, 2);

        // Which way it lies and how each head does, off its parts (PropKind.Limb): three heads, its tail and its breast.
        void ReadHydraParts(Body body, Hydra hydra, Vec2 facing)
        {
            Vec2? tail = null, breast = null;
            int cut = 0, low = 0;
            float window = 0;
            bool any = false, sunk = false;
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Limb) continue;
                int part = (prop.Order & 15) - World.HydraFirst;
                if (part < 0) continue;
                any = true;
                sunk = (prop.Mark & 128) != 0;
                if (part == World.HydraTailMark - World.HydraFirst) (tail, window) = (prop.Position, prop.Health / 255f);
                if (part == World.HydraBreastMark - World.HydraFirst) breast = prop.Position;
                if (part >= World.HydraHeads) continue;
                bool gone = (prop.Mark & 32) != 0;
                if (gone) cut |= 1 << part;
                if ((prop.Mark & 64) != 0) low |= 1 << part;
                float left = gone ? 0 : prop.Health / 255f;
                if (hydra.Met && left < hydra.Left[part] - 0.001f) hydra.Struck[part] = Time.time;
                hydra.Left[part] = left;
                hydra.At[part] = At3(prop.Position);
            }
            if (!any)
            {
                hydra.Met = sunk = false;
                // Its parts go as it dies, before its fall is told: it falls with what was cut off it still off.
                if (body.BossState != BossState.Dormant) cut = hydra.Cut;
                else for (int i = 0; i < World.HydraHeads; i++) hydra.Left[i] = 1;
            }
            else hydra.Met = true;
            int alive = 0;
            if (window > 0 && hydra.WindowFrom < 0)
            {
                alive = _client.IsDead ? 0 : 1;
                foreach (var other in _client.Others()) if (other.Kind == EntityKind.Player && !other.IsDead) alive++;
            }
            hydra.ReadWindow(window, alive);
            (hydra.Cut, hydra.Low, hydra.Sunk) = (cut, low, sunk);
            var way = facing;
            if (tail is Vec2 behind && breast is Vec2 before)
            {
                var lies = new Vec2(before.X - behind.X, (before.Y - behind.Y) / World.DragonFlat);
                if (lies.Length > 1) way = lies;
            }
            float was = hydra.Yaw;
            // Down in the water it turns unseen.
            if (!hydra.Faces || sunk && hydra.Motion.High < -4)
            {
                hydra.Yaw = way.Angle;
                hydra.Faces = any;
                hydra.Turned = 0;
                return;
            }
            hydra.Yaw += TurnFrom(was, way) * Mathf.Deg2Rad * (1 - Mathf.Exp(-Time.deltaTime * 14));
            hydra.Turned = Mathf.DeltaAngle(was * Mathf.Rad2Deg, hydra.Yaw * Mathf.Rad2Deg);
        }

        // Where a blow from there met it: the head that is down on that side, else the near side of its body.
        Vector3 HydraMet(Body body, Vector2 way)
        {
            if (!_hydras.TryGetValue(body, out var hydra) || !hydra.Met) return body.Position;
            // A head hit is one whose health just went: that is where the number belongs.
            for (int i = 0; i < World.HydraHeads; i++)
                if (Time.time - hydra.Struck[i] < 0.12f && (hydra.Low >> i & 1) != 0) return hydra.At[i];
            if (way.sqrMagnitude < 0.01f) return body.Position;
            var place = body.Position + (Vector3)(way.normalized * 1.6f);
            float best = 0.8f;
            for (int i = 0; i < World.HydraHeads; i++)
            {
                if ((hydra.Low >> i & 1) == 0) continue;
                float like = Vector2.Dot(((Vector2)(hydra.At[i] - body.Position)).normalized, way.normalized);
                if (like > best) (best, place) = (like, hydra.At[i]);
            }
            return place;
        }

        const float HydraMiddle = (BlackHydraArt.Height / 2f - BlackHydraArt.Floor) / Sprites.PixelsPerUnit;

        // Its picture where it is: over the ground it stands on by the picture's own floor. What of it is under the water its
        // bones leave out by themselves, so the picture is never moved down.
        void HydraExtras(Body body, EntityView view)
        {
            var hydra = HydraOf(body);
            body.Shadow.enabled = false;
            if (view.IsDead) return;
            float high = Mathf.Max(0, hydra.Motion.High);
            var shaken = body.Shape.transform.localPosition + new Vector3(0, body.Feet, 0);
            // A blow does not push something this heavy about.
            shaken *= 0.35f;
            body.Shape.transform.localPosition = body.Glow.transform.localPosition = shaken + new Vector3(0, HydraMiddle + high, 0);
            body.Shape.transform.localScale = body.Glow.transform.localScale = Vector3.one;
            int order = FootOrder(body.Position.y + 0.4f);
            body.Shape.sortingOrder = order;
            body.Glow.sortingOrder = order + 1;
            var struck = body.Glow.color;
            struck.a *= 0.4f;
            body.Glow.color = struck;
            // Out of the light once it is in the water.
            float dry = hydra.Motion.Look.Sunk ? 0 : Mathf.Clamp01(1 + hydra.Motion.High * 0.6f);
            hydra.Shade.enabled = dry > 0;
            hydra.Shade.transform.localPosition = body.Position + new Vector3(0, HydraMiddle * 0.34f - 0.25f, 0);
            hydra.Shade.transform.localScale = new Vector3(1, 0.34f, 1);
            hydra.Shade.color = Faded(HydraShade, HydraShade.a * dry);
            hydra.Shade.sortingOrder = ScarOrder + 1;
            if (hydra.Cued != (body.BossSince, view.BossState))
            {
                hydra.Cued = (body.BossSince, view.BossState);
                HydraCue(body, hydra, view);
            }
            HydraGivesOff(body, hydra, view);
        }

        // ---- Its heads out of their holes while the rest of it is under ----

        void DrawHydraNecks(Body body, Hydra hydra)
        {
            for (int i = 0; i < World.HydraHeads; i++)
            {
                var neck = hydra.Necks[i];
                var riser = hydra.Motion.Riser(i);
                bool up = riser.Up > 0.01f && Time.time - neck.Opens < 12;
                if (neck.Renderer != null) neck.Renderer.enabled = up;
                if (up && !neck.Up) Chips(neck.Hole, Vector3.up, FxRamp.Lake, 10, 34, 150);
                if (!up && neck.Up) Chips(neck.Hole, Vector3.up, FxRamp.Lake, 6, 18, 120);
                neck.Up = up;
                if (!up) continue;
                if (neck.Renderer == null)
                {
                    neck.Page = new HydraPage(BlackHydraArt.RiserWidth, BlackHydraArt.RiserHeight);
                    neck.Renderer = Renderer(_root.transform, "Hydra's neck", neck.Page.Sprite, Color.white);
                }
                // Each looks where its next mark is, or else at me.
                var toward = HydraChased(i, neck.Hole) - neck.Hole;
                float way = Mathf.Atan2(toward.y / World.DragonFlat, toward.x);
                neck.Yaw += Mathf.DeltaAngle(neck.Yaw * Mathf.Rad2Deg, way * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-Time.deltaTime * 9));
                if (Time.unscaledTime - neck.DrawnAt >= 1 / 14f)
                {
                    neck.DrawnAt = Time.unscaledTime;
                    BlackHydraArt.DrawRiser(i, riser.Up, neck.Yaw + riser.Turn, riser.Jaw, riser.Water, neck.Page.Image);
                    neck.Page.Take(neck.Page.Image, false);
                }
                neck.Renderer.transform.localPosition = neck.Hole + new Vector3(0, (BlackHydraArt.RiserHeight / 2f - BlackHydraArt.RiserFloor) / Sprites.PixelsPerUnit, 0);
                neck.Renderer.sortingOrder = FootOrder(neck.Hole.y);
                neck.Renderer.color = Time.time - hydra.Struck[i] < 0.1f ? new Color(1, 1, 1) : new Color(0.96f, 0.98f, 1);
            }
        }

        // ---- What a state sounds like ----

        void HydraCue(Body body, Hydra hydra, EntityView view)
        {
            Vector3 Heads() => body.Position + (hydra.Mouth[0] + hydra.Mouth[1] + hydra.Mouth[2]) / 3;
            switch (view.BossState)
            {
                case BossState.Roar:
                    // The fierce one first, the drowsy one last (HydraMotion.Roars).
                    for (int i = 0; i < World.HydraHeads; i++)
                    {
                        int head = i;
                        if ((hydra.Cut >> head & 1) != 0) continue;
                        Later(HydraRoarSeconds * (0.27f + (head == 0 ? 0 : head == 1 ? 0.05f : 0.12f)), () =>
                        {
                            var mouth = body.Position + hydra.Mouth[head];
                            Shockwave(mouth, 4.5f, HydraWater, bold: head == 0);
                            Chips(mouth, hydra.Along[head], FxRamp.Lake, 8, 34, 60);
                        });
                    }
                    Later(HydraRoarSeconds * 0.27f, () =>
                    {
                        Hear(Sound.HydraRoar, Heads(), 1);
                        Shockwave(body.Position, 9, HydraGreen, bold: true);
                        AddBossFx(BossFx.HydraRings, body.Position, new BossContext { Size = 8 * Ppu });
                        if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.36f);
                    });
                    break;
                case BossState.Stun:
                    Hear(Sound.HydraHurt, Heads(), 1);
                    // Its belly and then its chins come down on the mud (HydraMotion.Reels).
                    Later(0.44f, () =>
                    {
                        Thud(body, 0.32f, 0.9f);
                        Chips(body.Position, Vector3.up, FxRamp.Blackwater, 10, 30, 220);
                        for (int i = 0; i < World.HydraHeads; i++)
                            if ((hydra.Cut >> i & 1) == 0) Chips(body.Position + hydra.Mouth[i], Vector3.up, FxRamp.Lake, 5, 20, 200);
                    });
                    break;
            }
        }

        void HydraTreads(Body body, Hydra hydra, int feet)
        {
            for (int i = 0; i < 4; i++)
            {
                if ((feet >> i & 1) == 0) continue;
                var at = body.Position + hydra.Feet[i];
                // It walks in what is left of the lake.
                Chips(at, Vector3.up, FxRamp.Lake, 3, 11, 150);
                Hear(Sound.HydraStep, at, i < 2 ? 0.5f : 0.38f);
                if (Settings.ScreenShake && Vector3.Distance(at, _self.Position) < 14) _shake = Mathf.Max(_shake, 0.03f);
            }
        }

        float _hydraDrip;

        // Water out of its jaws as its throats fill, out of the shut one between its teeth, and black out of a stump, faster
        // and faster as the necks are about to grow again.
        void HydraGivesOff(Body body, Hydra hydra, EntityView view)
        {
            if (view.BossState != BossState.Dormant && view.BossState != BossState.Enter && !hydra.Sunk && Time.time > hydra.SpeaksAt)
            {
                if (hydra.SpeaksAt > 0 && view.BossState == BossState.Approach)
                {
                    int head = Random.Range(0, 3);
                    if ((hydra.Cut >> head & 1) == 0) Hear(head == 2 ? Sound.HydraYawn : Sound.HydraHiss, body.Position + hydra.Mouth[head], head == 2 ? 0.6f : 0.5f);
                }
                hydra.SpeaksAt = Time.time + Random.Range(5f, 9f);
            }
            if (Time.time < _hydraDrip) return;
            _hydraDrip = Time.time + 0.09f;
            if (hydra.Motion.Look.Sunk) return;
            var from = body.Position + new Vector3(0, Mathf.Max(0, hydra.Motion.High), 0);
            var look = hydra.Motion.Look;
            for (int i = 0; i < World.HydraHeads; i++)
            {
                if ((hydra.Cut >> i & 1) != 0)
                {
                    float soon = 1 - hydra.Window;
                    if (Random.value < 0.25f + 0.65f * soon) Chips(from + hydra.Stump[i], Vector3.up, soon > 0.6f && Random.value < 0.5f ? FxRamp.Lake : FxRamp.Blackwater, 1, 12 + 14 * soon, 70);
                }
                else if (i == hydra.Shut) Chips(from + hydra.Mouth[i], Vector3.down, FxRamp.Lake, 1, 14, 50);
                else if (look.Water(i) > 0.35f && Random.value < look.Water(i)) Chips(from + hydra.Mouth[i], Vector3.down, FxRamp.Lake, 1, 12, 90);
            }
        }

        // ---- A head cut off, and grown again ----

        // Which head an Impact is about: the nearest to where it was told of.
        static int HydraNearest(IReadOnlyList<Vector3> spots, Vector3 at)
        {
            int head = 0;
            for (int i = 1; i < World.HydraHeads; i++) if (Vector3.Distance(spots[i], at) < Vector3.Distance(spots[head], at)) head = i;
            return head;
        }

        // World tells it where the head was (Impact, 4). The event comes before its parts say so.
        void HydraHeadCut(int id, Vector3 at)
        {
            int head = 0;
            foreach (var pair in _hydras)
            {
                if (pair.Key.EntityId != id) continue;
                var hydra = pair.Value;
                head = HydraNearest(hydra.At, at);
                // The neck whips back from where it was cut.
                var along = (at - pair.Key.Position - hydra.Stump[head]).normalized;
                AddBossFx(BossFx.HydraCut, at, new BossContext { Size = 3 * Ppu, Dir = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg, Seed = head });
                Chips(at, along, FxRamp.Blackwater, 16, 44, 90);
                Chips(at, Vector3.up, FxRamp.Lake, 8, 30, 260);
            }
            _hydraCutAt = Time.time;
            _floating.Add(new Floating { Position = at + new Vector3(0, 1.4f, 0), Text = HydraHeadNames[head] + " 벰!", Color = HydraEye, Big = true });
            HydraCuts++;
            Hear(Sound.HydraCut, at, 1);
            AddFlash(at, 3.4f, HydraGreen, FlashKind.Impact);
            Shockwave(at, 7, HydraWater, bold: true);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.13f);
            ScreenFlash(Faded(HydraGreen, 0.2f), 0.2f);
        }

        // World tells it where the neck leaves the body, one for each that has grown (Impact, 3).
        void HydraHeadGrows(int id, Vector3 at)
        {
            foreach (var pair in _hydras)
            {
                if (pair.Key.EntityId != id) continue;
                var hydra = pair.Value;
                int head = 0;
                float near = float.MaxValue;
                for (int i = 0; i < World.HydraHeads; i++)
                {
                    float far = Vector3.Distance(pair.Key.Position + hydra.Stump[i], at) + ((hydra.Told >> i & 1) == 0 ? 100 : 0);
                    if (far < near) (near, head) = (far, i);
                }
                _floating.Add(new Floating { Position = pair.Key.Position + hydra.Stump[head] + new Vector3((head - 1) * -1.2f, 1.6f + 0.7f * (head % 2), 0), Text = HydraHeadNames[head] + " 되살아남!", Color = HydraGreen, Big = true });
                AddBossFx(BossFx.HydraSprout, pair.Key.Position + hydra.Stump[head], new BossContext { Size = 2.6f * Ppu, Seed = head });
            }
            HydraRegrowths++;
            if (!KyleOnce(_hydraStruck, -7, 0.3f)) return;
            Hear(Sound.HydraRegrow, at, 1);
            Shockwave(at, 7, HydraGreen, bold: true);
            Chips(at, Vector3.up, FxRamp.Blackwater, 14, 40, 240);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
        }

        // ---- The way in: three pairs of eyes in the black water go under, a head comes up, another, the last with a yawn, and
        // then all that was under them ----

        void HydraEntrance(Body body, int frame, int last, bool puff)
        {
            bool Reached(int at) => last < at && frame >= at;
            var hydra = HydraOf(body);
            var at = body.Position;
            // Where each head breaks the water (HydraMotion.Enters).
            Vector3 Up(int head) => at + hydra.OnScreen(new Bone3(head == 1 ? 5.6f : 4.3f, head == 0 ? 1.8f : head == 1 ? 0.9f : -2.4f, 0));
            void Breaks(int head, float big)
            {
                var spot = Up(head);
                AddBossFx(BossFx.HydraRings, spot, new BossContext { Size = big * 2.4f * Ppu, Seed = head });
                Chips(spot, Vector3.up, FxRamp.Lake, 12, 24 + 14 * big, 150);
                Hear(Sound.HydraSurface, spot, 0.4f + 0.3f * big);
            }
            if (Reached(6)) AddBossFx(BossFx.HydraRings, Up(1), new BossContext { Size = 4 * Ppu, Count = 1 });
            if (frame >= 1 && frame < 60 && puff)
            {
                // What lies under there breathes out.
                body.DustAt = Time.time + 0.16f;
                Chips(at + new Vector3(Random.Range(-3f, 3f), Random.Range(-1.6f, 1.8f), 0), Vector3.up, FxRamp.Blackwater, 2, 12, 160);
            }
            if (Reached(15)) Breaks(0, 1.4f);
            if (Reached(18)) Hear(Sound.HydraHiss, Up(0), 0.9f);
            if (Reached(31)) Breaks(1, 0.5f);
            if (Reached(42)) Hear(Sound.HydraHiss, Up(1), 0.6f);
            if (Reached(48)) Breaks(2, 0.9f);
            if (Reached(55)) Hear(Sound.HydraYawn, Up(2), 1);
            if (Reached(61))
            {
                // The body, and all the water that lay on it.
                Hear(Sound.HydraSurface, at, 1);
                AddBossFx(BossFx.HydraColumn, at, new BossContext { Size = 5 * Ppu, Count = 1, Big = true });
                AddBossFx(BossFx.HydraPool, at, new BossContext { Size = 6 * Ppu });
                Shockwave(at, 10, HydraWater, bold: true);
                Chips(at, Vector3.up, FxRamp.Lake, 20, 46, 240);
                Thud(body, 0.4f, 1);
            }
            if (frame >= 65 && frame < 78 && puff)
            {
                // It shakes the water off.
                body.DustAt = Time.time + 0.06f;
                var way = (Vector3)Random.insideUnitCircle.normalized;
                Chips(at + new Vector3(0, 1.8f, 0) + way * 2, way + Vector3.up * 0.6f, FxRamp.Lake, 3, 34, 60);
            }
            if (Reached(86))
            {
                Hear(Sound.HydraRoar, at, 1);
                ScreenFlash(Faded(HydraDeep, 0.3f), 0.35f);
                for (int i = 0; i < World.HydraHeads; i++) Shockwave(at + hydra.Mouth[i], 5, HydraWater);
                Shockwave(at, 12, HydraGreen, bold: true);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
            }
            if (frame >= 87 && frame < 96 && puff)
            {
                body.DustAt = Time.time + 0.12f;
                for (int i = 0; i < World.HydraHeads; i++) Chips(at + hydra.Mouth[i], hydra.Along[i], FxRamp.Lake, 2, 34, 50);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.2f);
            }
        }

        // ---- Its fall: head after head has no strength left, the body goes down under the last, the water closes and clears ----

        float _hydraFellAt = -1;
        bool _hydraRang;
        Vector3 _hydraFellWhere;

        void HydraFalls(int id, Vector3 at)
        {
            Body fallen = null;
            foreach (var body in _hydras.Keys) if (body.EntityId == id || fallen == null) fallen = body;
            if (fallen == null) return;
            var hydra = _hydras[fallen];
            _hydras.Remove(fallen);
            foreach (var neck in hydra.Necks) if (neck.Renderer != null) neck.Renderer.enabled = false;
            var renderer = Renderer(_root.transform, "Fallen hydra", hydra.Skin, Color.white);
            renderer.transform.localPosition = at + new Vector3(0, HydraMiddle, 0);
            renderer.sortingOrder = FootOrder(at.y + 0.4f);
            hydra.Motion.Heads(0, 0, 0.2f);
            hydra.Motion.Begin(HydraMotion.Whole.Fall, HydraFallSeconds);
            hydra.Shade.enabled = true;
            hydra.Shade.transform.localPosition = at + new Vector3(0, HydraMiddle * 0.34f - 0.25f, 0);
            hydra.Shade.transform.localScale = new Vector3(1, 0.34f, 1);
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, Hydra = hydra, Frame = -1 });
            (_hydraFellAt, _hydraRang, _hydraFellWhere) = (Time.time, false, at);
            Hear(Sound.HydraFall, at, 1);
            AddFlash(at + new Vector3(0, 2, 0), 4, HydraGreen, FlashKind.Impact);
            Shockwave(at, 10, HydraWater, bold: true);
            Chips(at + new Vector3(0, 1.5f, 0), Vector3.up, FxRamp.Blackwater, 20, 46, 280);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.2f);
            ScreenFlash(Faded(HydraGreen, 0.32f), 0.25f);
        }

        // One frame of it; false once it is gone.
        bool UpdateHydraFall(Fall fall)
        {
            var hydra = fall.Hydra;
            float age = Time.time - fall.Since;
            if (age >= HydraFallSeconds + HydraFades)
            {
                Object.Destroy(fall.Renderer.gameObject);
                hydra.Dispose();
                return false;
            }
            hydra.Motion.Step(Time.deltaTime, 0, 0, 0, false);
            if (age < HydraFallSeconds) hydra.Draw(fall.Frame < 0);
            // It goes down slowly, and the lake closes over it without a sound.
            HydraFroths(_hydraFellWhere, hydra, 0.3f, true);
            fall.Renderer.color = Faded(Color.white, 1 - Mathf.Clamp01((age - HydraFallSeconds) / HydraFades));
            hydra.Shade.color = Faded(HydraShade, HydraShade.a * Mathf.Clamp01((0.57f - age / HydraFallSeconds) * 8));
            hydra.Shade.sortingOrder = ScarOrder + 1;
            int beat = Mathf.FloorToInt(age * 12), was = fall.Frame;
            if (beat == was) return true;
            fall.Frame = beat;
            var at = fall.Renderer.transform.localPosition - new Vector3(0, HydraMiddle, 0);
            bool Passed(float share) => was < share * HydraFallSeconds * 12 && beat >= share * HydraFallSeconds * 12;
            // Its belly, and the last of its heads (HydraMotion.Falls).
            if (Passed(0.27f) || Passed(0.44f))
            {
                Hear(Sound.HydraCrack, at, 0.8f);
                Chips(at + new Vector3(Random.Range(-3f, 3f), 0, 0), Vector3.up, FxRamp.Lake, 14, 34, 220);
                AddBossFx(BossFx.HydraRings, at, new BossContext { Size = 6 * Ppu });
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.3f);
            }
            if (Passed(0.57f))
            {
                // The bed gives, and the water takes it.
                Hear(Sound.HydraDive, at, 1);
                AddBossFx(BossFx.HydraPool, at, new BossContext { Size = 7 * Ppu });
                AddBossFx(BossFx.HydraRings, at, new BossContext { Size = 9 * Ppu, Count = 1, Big = true });
            }
            if (age > HydraFallSeconds * 0.57f)
                Chips(at + new Vector3(Random.Range(-4.5f, 4.5f), Random.Range(-1.8f, 1.8f), 0), Vector3.up, FxRamp.Lake, 2, 14, 60);
            return true;
        }

        // Those that are not about any more, for whoever went away from one alive.
        void LeaveHydras()
        {
            Body left = null;
            foreach (var pair in _hydras)
            {
                float since = Time.time - pair.Value.SeenAt;
                if (since < 0.3f) continue;
                pair.Value.Shade.enabled = false;
                foreach (var neck in pair.Value.Necks) if (neck.Renderer != null) neck.Renderer.enabled = false;
                // Not at once: its fall may be told of a moment after it is gone.
                if (since > 3) left = pair.Key;
            }
            if (left == null) return;
            _hydras[left].Dispose();
            _hydras.Remove(left);
        }

        // The lake after her: it clears as she goes down, for whoever saw it; for one who comes later, or back again, it is
        // clear already.
        void UpdateHydraLake()
        {
            LeaveHydras();
            var hall = _client.DungeonHere;
            if (hall?.Gate.Lair?.Id != HydraId)
            {
                _hydraFellAt = -1;
                return;
            }
            // Called again on the same bed: the water goes black round her once more.
            foreach (var again in _hydras.Values)
                if (_hydraClear > 0 && again.SeenAt > _hydraFellAt + 1 && Time.time - again.SeenAt < 0.3f)
                {
                    _hydraFellAt = -1;
                    HydraLakeClears(_hydraClear - Time.deltaTime / HydraClears);
                    return;
                }
            if (_hydraFellAt >= 0)
            {
                float since = Time.time - _hydraFellAt - HydraClearsAt;
                HydraLakeClears(since / HydraClears);
                if (since < 0 || _hydraRang) return;
                _hydraRang = true;
                Hear(Sound.HydraClear, _hydraFellWhere, 1);
                AddBossFx(BossFx.HydraClear, _hydraFellWhere, new BossContext { Size = 11 * Ppu });
            }
            else if (_hydras.Count == 0 && hall.Has(DungeonFlags.BossDown)) HydraLakeClears(1);
        }

        // The view stands back from something with necks this long while it fights.
        const float HydraDrawBack = 1.26f;
        float _hydraBack;

        float HydraFit(float deltaTime)
        {
            bool fights = false;
            foreach (var body in _hydras.Keys) fights |= body.BossState != BossState.Dormant && Vector3.Distance(body.Position, _self.Position) < 28;
            _hydraBack = Mathf.MoveTowards(_hydraBack, fights ? 1 : 0, Settings.ReduceMotion ? 1 : deltaTime * 0.8f);
            return Mathf.Lerp(1, HydraDrawBack, Mathf.SmoothStep(0, 1, _hydraBack));
        }
    }
}
