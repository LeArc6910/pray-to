using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The void devourer (EB6, Docs/Bosses.md 큰 몸·삼키기·섬): a whale that swims the void round five isles. It is no
    // stack of pictures but one figure drawn afresh into a texture of its own as it turns (VoidDevourerArt), its head to
    // what it is after and its body swinging round behind; what its parts were is seen on it once they are broken. What
    // it swallowed looks out of its belly, and an isle it breaks shakes to pieces before it falls. ----
    sealed partial class WorldView
    {
        const string WhaleId = "void_devourer";

        static readonly Color WhaleGlow = new Color(0.5f, 0.9f, 1f);
        static readonly Color WhaleStar = new Color(0.96f, 0.98f, 1f);
        static readonly Color WhaleDeep = new Color(0.22f, 0.36f, 0.86f);
        static readonly Color WhaleRed = new Color(1f, 0.36f, 0.3f);
        static readonly Color WhaleShade = new Color(0.02f, 0.01f, 0.06f, 0.35f);

        // One whale's picture and what is known of it.
        sealed class Whale
        {
            readonly PixelImage _image = new PixelImage(VoidDevourerArt.Size, VoidDevourerArt.Size);
            readonly Color32[] _skin = new Color32[VoidDevourerArt.Size * VoidDevourerArt.Size];
            readonly Color32[] _white = new Color32[VoidDevourerArt.Size * VoidDevourerArt.Size];
            readonly Texture2D _skinPage = Sprites.Page(VoidDevourerArt.Size, VoidDevourerArt.Size);
            readonly Texture2D _whitePage = Sprites.Page(VoidDevourerArt.Size, VoidDevourerArt.Size);
            readonly Dictionary<PropKind, float> _struck = new Dictionary<PropKind, float>();
            float _drawnAt = -1, _apart = 1 / 12f;

            public readonly Sprite Skin, White;
            // Its shadow on whatever lies below it.
            public SpriteRenderer Shade;
            // The lane it is passing through, lit until it is through.
            public ShapeLayer Lane;
            public int LaneId;
            public WhalePose Pose;
            public WhaleMotion Motion;
            // Which way its body lies from the head back.
            public Vec2 Way;
            public int Awakening;
            // Which parts it was last seen with (its eyes, its left and its right fin, its tail), and whether any ever.
            public readonly bool[] Parts = { true, true, true, true };
            public bool PartsMet, Full;
            public float LostAt = -10;
            public (float Since, BossState State) Cued;
            // When its body was first missing from the view.
            public float LeftAt = -1;
            public int Drawn;
            // How it goes from one motion into the next (WhaleFlow), and when it was last moved on.
            public readonly WhaleFlow Flow = new WhaleFlow();
            public float MovedAt = -1;
            // Which way its head is shown to point (radians) and how fast that turns; how far it leans for it; how fast
            // it swims (1: as fast as it goes about the isles) and how much further that has brought its slow beat.
            public float Faces, FacesTurn, Leans, Pace, Swum;
            public bool FacesMet;
            // How it lay when it died.
            public float FallsFacing, FallsBody;
            // How long it has been left alone, or worn out (seconds).
            public float RestFor;
            // Where it was last drawn from, before what lifts and thrusts it.
            public Vector3 Spot;
            // Worth drawing more often: it is doing something.
            public bool Lively;

            public Whale()
            {
                Skin = Sprites.OfPage(_skinPage);
                White = Sprites.OfPage(_whitePage);
            }

            // Draws the pose, no oftener than the device can spare: a twelfth of a second apart at rest and half that while
            // it is doing something, or a sixth on a slow one.
            public void Draw(in WhalePose pose, bool now, System.Func<int, int, bool> covered)
            {
                if (!now && Time.unscaledTime - _drawnAt < _apart && _drawnAt >= 0) return;
                float began = Time.realtimeSinceStartup;
                VoidDevourerArt.Draw(pose, _image);
                const int size = VoidDevourerArt.Size;
                for (int y = 0; y < size; y++)
                {
                    int row = (size - 1 - y) * size;
                    for (int x = 0; x < size; x++)
                    {
                        var p = _image[x, y];
                        bool shown = p.A > 0 && (covered == null || !covered(x - size / 2, size / 2 - y));
                        _skin[row + x] = shown ? new Color32(p.R, p.G, p.B, p.A) : default;
                        _white[row + x] = shown ? new Color32(255, 255, 255, p.A) : default;
                    }
                }
                _skinPage.SetPixels32(_skin);
                _skinPage.Apply(false, false);
                _whitePage.SetPixels32(_white);
                _whitePage.Apply(false, false);
                _drawnAt = Time.unscaledTime;
                _apart = Mathf.Clamp((Time.realtimeSinceStartup - began) * 8, Lively ? 1 / 40f : 1 / 12f, 1 / 6f);
                Drawn++;
            }

            public void DropLane()
            {
                Free(Lane);
                Lane = null;
            }

            public bool StruckSince(PropKind kind, float health)
            {
                bool struck = _struck.TryGetValue(kind, out float was) && health < was;
                _struck[kind] = health;
                return struck;
            }

            public void Dispose()
            {
                if (Shade != null) Object.Destroy(Shade.gameObject);
                DropLane();
                Object.Destroy(Skin);
                Object.Destroy(White);
                Object.Destroy(_skinPage);
                Object.Destroy(_whitePage);
            }
        }

        readonly Dictionary<Body, Whale> _whales = new Dictionary<Body, Whale>();
        readonly List<Body> _whalesGone = new List<Body>();

        // For the playtests.
        public string WhaleMotionShown => _whales.Count == 0 ? "" : _whales.Values.First().Motion.ToString();
        public int WhaleDrawn => _whales.Count == 0 ? 0 : _whales.Values.First().Drawn;
        public string WhalePartsShown => _whales.Count == 0 ? "" : string.Concat(_whales.Values.First().Parts.Select(p => p ? '1' : '0'));
        public bool BellyShown => _bellyIn > 0;
        public bool VoidSeaShown => _sea != null && _sea.enabled;
        public int IslesFallen { get; private set; }

        Whale WhaleOf(Body body)
        {
            if (_whales.TryGetValue(body, out var whale)) return whale;
            whale = new Whale { Way = body.Faced * -1 };
            whale.Shade = Renderer(_root.transform, "Whale shadow", whale.White, Color.clear);
            return _whales[body] = whale;
        }

        // Its warning is over when it sets out from the edge of the void, a second before it is on anyone: the lane stays
        // lit, whole and unblinking, until it has passed.
        void LightLane(Whale whale, BossState state)
        {
            HazardState? lane = null;
            float gone = -1;
            foreach (var old in _landed.Values)
                if (old.Time > gone && BlowOf(old.State).Attack == "star_passage" && BeatOf(old.State)?.Id.StartsWith("cross") == true) (lane, gone) = (old.State, old.Time);
            // The word that it is off may come a little after its warning is taken up.
            bool passing = state == BossState.Charge || state == BossState.Telegraph && Time.time - gone < 0.6f;
            if (!passing)
            {
                whale.DropLane();
                return;
            }
            if (!(lane is HazardState hazard) || whale.Lane != null && whale.LaneId == hazard.Id) return;
            // The next lane of the same attack: the last one is behind it.
            whale.DropLane();
            if (Time.time - gone > 1.2f) return;
            whale.LaneId = hazard.Id;
            whale.Lane = MakeLayer(_root.transform, "Lane", FieldOf(hazard), ScarOrder + 2);
            whale.Lane.Renderer.transform.localPosition = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            HazardArt.Warn(whale.Lane.Field, ToneOf(hazard), 1, false, false, whale.Lane.Buffer, true);
            Upload(whale.Lane);
        }

        void AnimateVoidDevourer(Body body, Vec2 facing, bool dead)
        {
            var whale = WhaleOf(body);
            body.White = null;
            body.Shape.flipX = body.Glow.flipX = false;
            body.Top = -body.Feet + VoidDevourerArt.BodyHeight / (float)Sprites.PixelsPerUnit;
            if (dead)
            {
                body.Shape.sprite = body.Glow.sprite = null;
                whale.Shade.enabled = false;
                whale.DropLane();
                return;
            }
            var attack = body.BossAttack;
            float since = Time.time - body.BossSince;
            LightLane(whale, body.BossState);
            var (motion, at) = (WhaleMotion.Idle, 0f);
            var wind = WhaleMotion.Idle;
            var blow = WhaleMotion.Idle;
            if (attack != null) VoidDevourerArt.MotionsOf(attack.Id, out wind, out blow);
            switch (body.BossState)
            {
                case BossState.Dormant: motion = WhaleMotion.Asleep; break;
                case BossState.Enter:
                    motion = WhaleMotion.Enter;
                    at = Mathf.Clamp01(since / body.EnterSeconds);
                    if (body.EntersAgain) at = 0.15f + 0.85f * at;
                    body.EnterFrame = Mathf.FloorToInt(at * 100);
                    break;
                case BossState.Roar: (motion, at) = (WhaleMotion.Roar, Mathf.Clamp01(since / 1.6f)); break;
                case BossState.Stun: motion = WhaleMotion.Stun; break;
                case BossState.Charge: (motion, at) = (WhaleMotion.Pass, since); break;
                // What it does beat by beat, in the attacks its body goes on fighting through.
                case BossState.Telegraph when attack != null && WhaleStrokePose(out var stroke, out float struck): (motion, at) = (stroke, struck); break;
                case BossState.Recover when attack != null && WhaleStrokePose(out var stroke, out float struck): (motion, at) = (stroke, struck); break;
                case BossState.Approach when WhaleStrokePose(out var stroke, out float struck): (motion, at) = (stroke, struck); break;
                case BossState.Telegraph when attack != null: (motion, at) = (wind, Mathf.Clamp01(since / TelegraphOf(body, attack))); break;
                // Struck beat by beat, the blow is over already and is not to be seen again.
                case BossState.Recover when attack != null && blow != WhaleMotion.Pass && since < VoidDevourerArt.BlowSeconds(blow) && !_whaleStrokes.Any(s => s.Blow == blow): (motion, at) = (blow, since); break;
                case BossState.Recover: motion = WhaleMotion.Spent; break;
            }
            if (body.BossState == BossState.Dormant) body.EnterFrame = -1;
            if ((motion == WhaleMotion.Idle || motion == WhaleMotion.Spent || motion == WhaleMotion.Stun) && Time.time - whale.LostAt < 0.6f) (motion, at) = (WhaleMotion.PartLost, (Time.time - whale.LostAt) / 0.6f);

            bool fresh = motion != whale.Motion || body.Shape.sprite != whale.Skin;
            // The picture stands still for a moment at a heavy blow: it goes on from where it was.
            float passed = whale.MovedAt < 0 ? 0 : Mathf.Min(Time.time - whale.MovedAt, 0.05f);
            whale.MovedAt = Time.time;
            WhaleSwims(body, whale, facing, motion, passed);
            if (motion == WhaleMotion.Idle || motion == WhaleMotion.Spent) at = whale.RestFor;
            whale.Motion = motion;
            whale.Way = World.SwingBody(whale.Way, facing, body.BossState == BossState.Charge || body.BossState == BossState.Dormant ? 100 : World.BodyTurn * Time.deltaTime);
            var pose = VoidDevourerArt.Pose(motion, at, Time.time, whale.Faces, whale.Way.Angle, Mathf.Clamp(body.BossPhase, 1, 3), whale.Awakening);
            if (motion != WhaleMotion.Asleep)
            {
                pose.Swim += whale.Swum;
                if (!WhaleFlow.Strikes(motion))
                {
                    // Under way it lays its fins back and beats them; the more it turns the more all of it leans.
                    pose.Beat *= 1 + 0.35f * whale.Pace;
                    pose.FinSweep = Mathf.Min(1, pose.FinSweep + 0.25f * whale.Pace);
                    pose.FinRaise += 0.2f * whale.Pace * Mathf.Sin(pose.Swim);
                    pose.HeadLift -= 0.12f * whale.Pace;
                }
                pose.Roll += whale.Leans;
            }
            pose = whale.Flow.Next(motion, at, pose, passed);
            whale.Lively = WhaleFlow.Strikes(motion) || whale.Flow.Flowing || Mathf.Abs(whale.Leans) > 0.12f || motion is WhaleMotion.Enter or WhaleMotion.Roar or WhaleMotion.PartLost;
            if (whale.PartsMet)
            {
                pose.Blind |= !whale.Parts[0];
                pose.NoLeftFin |= !whale.Parts[1];
                pose.NoRightFin |= !whale.Parts[2];
                pose.NoTail |= !whale.Parts[3];
            }
            pose.Full |= whale.Full;
            whale.Pose = pose;
            if (pose.Sunk < 0.98f) whale.Draw(pose, fresh, pose.Sunk > 0.3f ? CoveredBelow(WhaleSpot(body, pose), 1 - VoidDevourerArt.SunkShrink * pose.Sunk) : null);
            body.Shape.sprite = whale.Skin;
            body.Glow.sprite = whale.White;
        }

        // How it goes about: its head comes round with its weight behind it instead of all at once, all of its body leans
        // over into the turn together, and the way it covers drives its beat. A crossing is one straight line from the start.
        void WhaleSwims(Body body, Whale whale, Vec2 facing, WhaleMotion motion, float passed)
        {
            if (!whale.FacesMet || body.BossState == BossState.Charge || body.BossState == BossState.Dormant || whale.Pose.Sunk > 0.97f)
            {
                (whale.Faces, whale.FacesTurn, whale.FacesMet) = (facing.Angle, 0, true);
                whale.Leans = Mathf.MoveTowards(whale.Leans, 0, passed * 4);
            }
            else if (passed > 0)
            {
                whale.Faces = WhaleFlow.Turned(whale.Faces, facing.Angle, ref whale.FacesTurn, 16, 7, passed);
                float lean = Mathf.Clamp(whale.FacesTurn * 0.16f, -0.6f, 0.6f);
                // The body comes round for a while after the head.
                float behind = Mathf.DeltaAngle((whale.Way.Angle + Mathf.PI) * Mathf.Rad2Deg, whale.Faces * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                lean = Mathf.Clamp(lean + 0.2f * Mathf.Clamp(behind, -1.4f, 1.4f), -0.7f, 0.7f);
                whale.Leans = Mathf.Lerp(whale.Leans, lean, 1 - Mathf.Exp(-6 * passed));
            }
            float speed = passed > 0 ? Vector3.Distance(body.Position, body.LastPosition) / passed / 3.6f : 0;
            bool charges = body.BossState == BossState.Charge;
            whale.Pace = Mathf.MoveTowards(whale.Pace, charges ? 0 : Mathf.Min(speed, 1.2f), passed * 3);
            whale.Swum += passed * 2.6f * whale.Pace;
            whale.RestFor = motion == whale.Motion && (motion == WhaleMotion.Spent || whale.Pace < 0.1f) ? whale.RestFor + passed : 0;
        }

        // What of it lies under an isle while it is down in the void: a pixel of the picture, over the map.
        System.Func<int, int, bool> CoveredBelow(Vector3 at, float scale)
        {
            var map = _client.Map;
            if (map == null || !_seaShown) return null;
            float step = scale / Sprites.PixelsPerUnit;
            return (x, y) =>
            {
                int tx = TileMap.Cell(at.x + x * step), ty = TileMap.Cell(at.y + y * step);
                return !map.InBounds(tx, ty) || map[tx, ty] != TileType.BrokenPlate;
            };
        }

        // Where it is drawn: its spot, or where it will come up while it is out of sight.
        Vector3 WhaleSpot(Body body, in WhalePose pose)
        {
            var at = body.Position;
            if (body.BossState == BossState.Telegraph && body.BossAttack != null && Time.time - body.BossSince > VoidDevourerArt.AwaySeen * TelegraphOf(body, body.BossAttack))
            {
                if (body.BossAttack.Id == "world_swallow") at = new Vector3(_seaMiddle.X, _seaMiddle.Y, 0);
                else if (body.BossAttack.Id == "isle_crash" && _whaleLands is Vec2 lands) at = new Vector3(lands.X, lands.Y, 0);
            }
            return at + WhaleThrust(pose);
        }

        static Vector3 WhaleThrust(in WhalePose pose) => new Vector3(Mathf.Cos(pose.Facing), Mathf.Sin(pose.Facing), 0) * pose.Surge + new Vector3(0, pose.Lift, 0);

        Vec2? _whaleLands;

        // After it is placed (Place): put where it floats, as deep as it is, over its shadow; then what it gives off.
        void VoidDevourerExtras(Body body, EntityView view)
        {
            var whale = WhaleOf(body);
            whale.Awakening = view.Awakening;
            _whaleLands = _client.ComesDownAt(view);
            body.Shadow.enabled = false;
            if (view.IsDead) return;
            WatchWhaleParts(body, whale, view);
            var pose = whale.Pose;
            float scale = 1 - VoidDevourerArt.SunkShrink * pose.Sunk;
            var at = WhaleSpot(body, pose);
            whale.Spot = at - WhaleThrust(pose);
            bool seen = pose.Sunk < 0.98f;
            // A blow is felt when it is not busy with one of its own.
            float felt = SinceFlinch(MotionOf<BossMotion>(body), body, 0.45f);
            if (felt < 0.12f && !WhaleFlow.Strikes(whale.Motion) && whale.Motion != WhaleMotion.Enter) at += new Vector3(0, -2 * (1 - felt / 0.12f) / Sprites.PixelsPerUnit, 0);
            body.Shape.enabled = body.Glow.enabled = seen;
            body.Shape.transform.localPosition = body.Glow.transform.localPosition = at - body.Position;
            body.Shape.transform.localScale = body.Glow.transform.localScale = new Vector3(scale, scale, 1);
            var tint = Color.Lerp(body.Shape.color, body.Shape.color * new Color(0.45f, 0.4f, 0.85f, 1), pose.Sunk);
            tint.a = 1 - pose.Sunk;
            body.Shape.color = tint;
            var glow = body.Glow.color;
            glow.a *= 0.7f * (1 - pose.Sunk);
            body.Glow.color = glow;
            // It is so big that whoever fights beside it stands in front of it, but not when it leaps out of the void.
            int order = pose.Lift > 0.5f ? 18500 : FootOrder(body.Position.y + 9);
            body.Shape.sortingOrder = order;
            body.Glow.sortingOrder = order + 1;
            whale.Shade.enabled = seen && pose.Sunk < 0.5f;
            whale.Shade.transform.localPosition = at - new Vector3(0, 0.9f + pose.Lift, 0);
            whale.Shade.transform.localScale = new Vector3(scale, scale, 1);
            whale.Shade.color = Faded(WhaleShade, WhaleShade.a * (1 - pose.Sunk * 2) * (pose.Lift > 0.5f ? 0.7f : 1));
            whale.Shade.sortingOrder = FootOrder(body.Position.y + 9) - 1;
            if (whale.Cued != (body.BossSince, view.BossState))
            {
                whale.Cued = (body.BossSince, view.BossState);
                WhaleCue(view, at);
            }
            WhaleGivesOff(body, whale, view, at);
        }

        // Which of its parts still stand (their props follow it), and one just broken.
        void WatchWhaleParts(Body body, Whale whale, EntityView view)
        {
            if (view.BossState == BossState.Dormant || view.BossState == BossState.Enter)
            {
                whale.PartsMet = whale.Full = false;
                return;
            }
            bool eye = false, left = false, right = false, tail = false, full = false;
            var head = new Vec2(body.Position.x, body.Position.y);
            foreach (var prop in _client.Props())
            {
                if (prop.Kind == PropKind.Throat) full = true;
                if (!World.IsPart(prop.Kind) && prop.Kind != PropKind.Throat) continue;
                if (prop.Kind == PropKind.Eye) eye = true;
                else if (prop.Kind == PropKind.Tail) tail = true;
                else if (prop.Kind == PropKind.Fin)
                {
                    bool first = Vec2.Distance(prop.Position, World.PartAt(head, view.Facing, whale.Way, PropKind.Fin, 1)) < Vec2.Distance(prop.Position, World.PartAt(head, view.Facing, whale.Way, PropKind.Fin, 2));
                    if (first && !left || right) left = true;
                    else right = true;
                }
            }
            var now = new[] { eye, left, right, tail };
            whale.Full = full;
            // Out of sight they are not to be told apart, and before the first is met there is nothing to lose.
            bool away = view.BossState == BossState.Charge || whale.Pose.Sunk > 0.2f;
            if (!whale.PartsMet)
            {
                if (!now.Any(p => p)) return;
                whale.PartsMet = true;
                now.CopyTo(whale.Parts, 0);
                return;
            }
            if (away) return;
            for (int i = 0; i < 4; i++)
            {
                if (whale.Parts[i] == now[i]) continue;
                bool lost = whale.Parts[i];
                whale.Parts[i] = now[i];
                var part = World.PartAt(head, view.Facing, whale.Way, i == 0 ? PropKind.Eye : i == 3 ? PropKind.Tail : PropKind.Fin, i);
                var at = new Vector3(part.X, part.Y, 0);
                if (lost)
                {
                    whale.LostAt = Time.time;
                    AddFlash(at, 2.2f, WhaleStar, FlashKind.Impact);
                    Shockwave(at, 2.6f, WhaleGlow, bold: true);
                    Chips(at, Vector3.up, FxRamp.Cold, 14, 34, 360);
                    Chips(at, Vector3.up, FxRamp.Night, 8, 26, 360);
                    Hear(Sound.WhalePartBreak, at, 1);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.08f);
                    _floating.Add(new Floating { Position = at, Text = (i == 0 ? "눈" : i == 3 ? "꼬리" : "지느러미") + " 부서짐!", Color = WhaleGlow });
                }
                else
                {
                    // Grown back out of starlight (from the sixth awakening).
                    AddFlash(at, 1.8f, WhaleRed, FlashKind.Vortex);
                    Chips(at, Vector3.up, FxRamp.Cold, 10, 20, 360);
                    Hear(Sound.WhaleRegrow, at, 0.8f);
                }
            }
        }

        Vector3 WhaleMouth(Body body, EntityView view, float ahead = 2.6f) => body.Position + new Vector3(view.Facing.X, view.Facing.Y, 0) * ahead;

        // The sound (and burst) an act begins with.
        void WhaleCue(EntityView view, Vector3 at)
        {
            var attack = view.BossAttack;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            if (view.BossState == BossState.Roar)
            {
                Hear(Sound.WhaleCall, at, 1);
                Shockwave(at, 7, WhaleGlow, bold: true);
                return;
            }
            if (view.BossState == BossState.Charge)
            {
                Hear(Sound.WhalePass, at, 1);
                Shockwave(at, 4, WhaleGlow);
                return;
            }
            if (attack == null) return;
            if (view.BossState == BossState.Telegraph)
            {
                switch (attack.Id)
                {
                    case "star_passage":
                    case "isle_crash":
                        Hear(Sound.WhaleDive, at, 0.9f);
                        AddFlash(at, 3.2f, WhaleDeep, FlashKind.Vortex);
                        break;
                    case "star_scatter":
                    case "star_ring": Hear(Sound.WhaleGather, at, 0.8f); break;
                    case "tail_lash": Hear(Sound.WhaleCreak, at, 0.8f); break;
                    case "swallow": Hear(Sound.WhaleInhale, at, 1); break;
                    case "star_breath": Hear(Sound.WhaleBreathCharge, at, 1); break;
                    case "world_swallow": Hear(Sound.WhaleWorldCharge, at, 1); break;
                }
            }
            else if (view.BossState == BossState.Recover && attack.Id == "star_scatter")
            {
                Hear(Sound.WhaleScatter, at, 1);
                AddFlash(at + ahead * 2.6f, 1.6f, WhaleStar, FlashKind.Impact);
                Chips(at + ahead * 2.6f, ahead, FxRamp.Cold, 12, 30, 80);
            }
        }

        // Stars trailing off it as it swims, and what each wind-up draws in.
        void WhaleGivesOff(Body body, Whale whale, EntityView view, Vector3 at)
        {
            if (Time.time < body.DustAt) return;
            body.DustAt = Time.time + 0.1f;
            if (view.BossState == BossState.Dormant || view.BossState == BossState.Enter) return;
            var back = new Vector3(whale.Way.X, whale.Way.Y, 0);
            bool red = whale.Awakening > 0 && Random.value < whale.Awakening / 10f;
            if (whale.Pose.Sunk < 0.5f && Random.value < 0.35f) Chips(at + back * Random.Range(1f, 8.5f) + (Vector3)(Random.insideUnitCircle * 1.2f), back, red ? FxRamp.Fire : FxRamp.Cold, 1, 10, 40);
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            // Once it is half through it pants light out of where its parts were.
            if (whale.PartsMet && whale.Pose.Sunk < 0.2f)
                for (int i = 0; i < 4; i++)
                {
                    if (whale.Parts[i] || Random.value > 0.2f) continue;
                    var stump = World.PartAt(new Vec2(at.x, at.y), view.Facing, whale.Way, i == 0 ? PropKind.Eye : i == 3 ? PropKind.Tail : PropKind.Fin, i);
                    Chips(new Vector3(stump.X, stump.Y, 0), Vector3.up, FxRamp.Night, 1, 12, 120);
                }
            if (view.BossState == BossState.Charge)
            {
                for (int side = -1; side <= 1; side += 2) Chips(at + back * 2 + new Vector3(-back.y, back.x, 0) * side * 2.2f, back, FxRamp.Cold, 2, 24, 40);
                Bits(at + ahead * 2, ahead + Vector3.up * 0.4f, WhaleGlow, 1);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.08f);
                return;
            }
            var attack = view.BossAttack;
            if (view.BossState != BossState.Telegraph || attack == null) return;
            float progress = Mathf.Clamp01((Time.time - body.BossSince) / TelegraphOf(body, attack));
            var mouth = at + ahead * 2.4f;
            switch (attack.Id)
            {
                case "swallow":
                    // Everything round it streams into its mouth.
                    for (int i = 0; i < 5; i++)
                    {
                        var from = at + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(5f, 13f));
                        Chips(from, mouth - from, i % 2 == 0 ? FxRamp.Mist : FxRamp.Night, 1, 48, 10);
                    }
                    break;
                case "star_scatter":
                case "star_ring":
                    var spread = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.6f, 2.8f));
                    Chips((attack.Id == "star_ring" ? at : mouth) + spread, -spread, FxRamp.Cold, 2, 24, 10);
                    break;
                case "star_breath":
                    // The stars run up its body from the tail into its throat.
                    for (int i = 0; i < 2; i++) Chips(at + back * Random.Range(2f, 9f) + (Vector3)(Random.insideUnitCircle * 0.9f), -back, FxRamp.Cold, 1, 34, 10);
                    if (progress > 0.5f) AddFlash(mouth, 0.5f + progress, WhaleStar, FlashKind.Vortex);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.02f + 0.05f * progress);
                    break;
                case "world_swallow":
                case "isle_crash":
                    if (progress < VoidDevourerArt.AwaySeen) break;
                    // What stands over it trembles.
                    var rim = (Vector3)(Random.insideUnitCircle.normalized * (attack.Id == "world_swallow" ? Random.Range(6f, 14f) : Random.Range(2f, 4.3f)));
                    Chips(at + rim, attack.Id == "world_swallow" ? -rim : Vector3.up, attack.Id == "world_swallow" ? FxRamp.Night : FxRamp.Steel, 2, attack.Id == "world_swallow" ? 34 : 12, 20);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.03f + 0.06f * progress);
                    break;
            }
        }

        // Its way in, by how far it is (hundredths): the void stirs, it breaks through, falls back, and calls.
        void VoidDevourerEntrance(Body body, int frame, int last, bool puff)
        {
            bool Reached(float at) => last < Mathf.RoundToInt(at * 100) && frame >= Mathf.RoundToInt(at * 100);
            var at = body.Position;
            if (last < 0)
            {
                Hear(Sound.WhaleDeep, at, 1);
                AddFlash(at, 3, WhaleDeep, FlashKind.Vortex);
            }
            if (frame < Mathf.RoundToInt(VoidDevourerArt.EnterBreach * 100))
            {
                if (puff)
                {
                    body.DustAt = Time.time + 0.1f;
                    var from = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(2f, 6f));
                    Chips(at + from, -from, FxRamp.Night, 2, 20, 16);
                }
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.01f + 0.05f * frame / 32f);
            }
            if (Reached(VoidDevourerArt.EnterBreach))
            {
                Hear(Sound.WhaleBreach, at, 1);
                AddFlash(at, 3.4f, WhaleStar, FlashKind.Impact);
                Shockwave(at, 7, WhaleGlow, bold: true);
                Explode(at, 3, FxRamp.Night, air: true, big: true);
                Chips(at, Vector3.up, FxRamp.Cold, 20, 44, 120);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.35f);
            }
            if (Reached(VoidDevourerArt.EnterFall))
            {
                Hear(Sound.WhaleCrash, at, 1);
                Shockwave(at, 9, WhaleGlow, bold: true);
                Chips(at, Vector3.up, FxRamp.Mist, 18, 40, 200);
                Thud(body, 0.45f, 1);
            }
            if (Reached(VoidDevourerArt.EnterCall))
            {
                Hear(Sound.WhaleCall, at, 1);
                Shockwave(at, 10, WhaleGlow);
                ScreenFlash(Faded(WhaleDeep, 0.2f), 0.4f);
            }
        }

        // ---- Where its blows land; false for anyone else's. ----

        bool VoidDevourerLanded(HazardState hazard)
        {
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            void Shake(float most, float stop = 0)
            {
                if (!Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            var (boss, id) = BlowOf(hazard);
            if (boss != WhaleId) return false;
            var way = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var c = new BossContext { Ramp = FxRamp.Cold, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Seed = hazard.Id };
            var beat = BeatOf(hazard);
            // Many marks of one beat come down together: it is heard and felt once.
            bool once = KyleOnce(_whaleStruck, hazard.Cause * 32 + hazard.Beat, 0.3f);
            if (beat == null)
            {
                switch (id)
                {
                    case "isle_crash":
                        // Burnt faint: it is as wide as an isle, and full it hid the whale coming down in it.
                        BlastLanded(hazard, FxRamp.Night, light: false, strength: 0.4f);
                        c.Ramp = FxRamp.Night;
                        c.Big = true;
                        AddBossFx(BossFx.Slam, at, c);
                        Cracks(at, hazard.Size, 8);
                        Chips(at, Vector3.up, FxRamp.Cold, 14, 40, 200);
                        Shake(0.4f, 0.1f);
                        Hear(Sound.WhaleCrash, at, 1);
                        return true;
                }
                return false;
            }
            if (id == "star_breath" && GalaxyLanded(hazard, beat, at, once)) return true;
            switch (BeatKind(beat))
            {
                case "point":
                case "heart":
                case "core":
                case "shed":
                case "raina":
                case "rainb":
                case "star":
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, wave: false, strength: 0.5f);
                    AddFlash(at, hazard.Size * 0.8f, WhaleStar, FlashKind.Impact);
                    Chips(at, Vector3.up, FxRamp.Cold, 5, 28, 200);
                    if (!once) return true;
                    Shake(0.14f, 0.03f);
                    Hear(id == "star_ring" ? Sound.WhaleStars : Sound.WhaleScatter, at, id == "star_breath" ? 0.6f : 0.9f);
                    return true;
                case "spout":
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, strength: 0.5f);
                    Chips(at, Vector3.up, FxRamp.Cold, 16, 60, 60);
                    AddFlash(at + Vector3.up, 2.6f, WhaleStar, FlashKind.Burst);
                    Shake(0.26f, 0.05f);
                    Hear(Sound.WhaleSpit, at, 1);
                    return true;
                case "fin":
                    BlastLanded(hazard, FxRamp.Spirit, sparks: false, chunks: false, wave: false, strength: 0.35f);
                    if (!once) return true;
                    Hear(Sound.WhaleRing, at + way * (hazard.Size / 2), 0.6f);
                    return true;
                case "dark":
                    // A line of its sky is out: what was light there falls in on itself.
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, wave: false, light: false, strength: 0.35f);
                    for (int i = -3; i <= 3; i++) Chips(at + way * (hazard.Size / 2 + i * 2.5f), Vector3.up, FxRamp.Night, 3, 22, 200);
                    Shake(0.14f, 0.02f);
                    Hear(Sound.WhaleGulp, at + way * (hazard.Size / 2), 0.7f);
                    return true;
                case "jaw":
                    FaintBlast(hazard, FxRamp.Night, 0.3f, light: true);
                    if (!once) return true;
                    ScreenFlash(new Color(0.02f, 0.05f, 0.2f, 0.4f), 0.25f);
                    Shake(0.45f, 0.1f);
                    Hear(Sound.WhaleSnap, new Vector3(_seaMiddle.X, _seaMiddle.Y, 0), 1);
                    return true;
                case "gulp":
                    FaintBlast(hazard, FxRamp.Night, 0.3f);
                    AddFlash(at + way * (hazard.Size / 2), 4, WhaleStar, FlashKind.Vortex);
                    Shake(0.3f, 0.06f);
                    Hear(Sound.WhaleGulp, at + way * (hazard.Size / 2), 1);
                    return true;
                case "eat":
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, wave: false, strength: 0.5f);
                    Shockwave(at, 14, WhaleGlow, bold: true);
                    c.Ramp = FxRamp.Night;
                    c.Big = true;
                    AddBossFx(BossFx.Singularity, at, c);
                    ScreenFlash(new Color(0.02f, 0.05f, 0.2f, 0.5f), 0.35f);
                    Shake(0.5f, 0.12f);
                    Hear(Sound.WhaleWorld, at, 1);
                    return true;
                case "sink":
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, strength: 0.5f);
                    Chips(at, Vector3.up, FxRamp.Steel, 14, 30, 200);
                    AddFlash(at, 2.4f, WhaleDeep, FlashKind.Vortex);
                    Shake(0.3f, 0.06f);
                    Hear(Sound.WhaleGape, at, 0.9f);
                    return true;
                case "thread":
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, wave: false, strength: 0.4f);
                    if (!once) return true;
                    Shake(0.12f, 0.02f);
                    Hear(Sound.WhaleStars, at, 0.8f);
                    return true;
                case "cross":
                    // It is still on its way: what it does going by is WhaleGivesOff's.
                    return true;
                case "wake":
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, wave: false, strength: 0.45f);
                    for (int i = -3; i <= 3; i++) Chips(at + way * (hazard.Size / 2 + i * 3), Vector3.up, FxRamp.Cold, 3, 34, 60);
                    if (!once) return true;
                    Shake(0.18f, 0.03f);
                    Hear(Sound.WhaleRing, at + way * (hazard.Size / 2), 0.9f);
                    return true;
                case "stream":
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, wave: false, strength: 0.35f);
                    if (!once) return true;
                    AddFlash(at, 2.4f, WhaleDeep, FlashKind.Vortex);
                    Shake(0.1f);
                    Hear(Sound.WhaleGape, at, 1);
                    return true;
                case "snap":
                    // Its jaws meet, and the ground between them is gone.
                    var bite = at + way * (hazard.Size * 0.6f);
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, wave: false, strength: 0.5f);
                    AddFlash(bite, 2.6f, WhaleStar, FlashKind.Impact);
                    AddFlash(bite, 2.2f, WhaleDeep, FlashKind.Vortex);
                    Chips(bite, Vector3.up, FxRamp.Steel, 14, 34, 200);
                    Shake(0.38f, 0.1f);
                    Hear(Sound.WhaleSnap, at, 1);
                    return true;
                case "fall":
                    BlastLanded(hazard, FxRamp.Steel, sparks: false, chunks: false, strength: 0.5f);
                    Cracks(at, hazard.Size, 6);
                    Explode(at, hazard.Size * 0.5f, FxRamp.Steel);
                    Chips(at, Vector3.up, FxRamp.Steel, 12, 36, 200);
                    if (!once) return true;
                    Shake(0.24f, 0.05f);
                    Hear(Sound.WhaleIsleFall, at, 0.8f);
                    return true;
                case "sweep":
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, wave: false, strength: 0.4f);
                    for (int i = 0; i < 9; i++)
                    {
                        float turn = c.Dir + (i / 8f - 0.5f) * hazard.Width;
                        Chips(at + WayOf(turn) * (hazard.Size * (0.55f + 0.4f * (i % 2))), WayOf(turn + 90), i % 2 == 0 ? FxRamp.Cold : FxRamp.Steel, 3, 34, 60);
                    }
                    Shake(0.16f, 0.03f);
                    Hear(Sound.WhaleTail, at + way * 6, 0.75f);
                    return true;
                case "slam":
                    BlastLanded(hazard, FxRamp.Night, sparks: false, chunks: false, strength: 0.5f);
                    // Its tail lies on it: nothing brighter over that.
                    for (int i = 1; i <= 6; i++) Chips(at + way * (hazard.Size * i / 6.5f), Vector3.up, i % 2 == 0 ? FxRamp.Cold : FxRamp.Steel, 4, 30, 160);
                    Shake(0.36f, 0.09f);
                    Hear(Sound.WhaleSnap, at, 0.9f);
                    Hear(Sound.WhaleTail, at, 0.7f);
                    return true;
                case "burp":
                case "wash":
                    BlastLanded(hazard, id == "isle_crash" ? FxRamp.Night : FxRamp.Cold, sparks: false, chunks: false, wave: false, strength: 0.45f);
                    Shockwave(at, hazard.Size, WhaleGlow, bold: beat.Id == "burp");
                    if (!once) return true;
                    if (beat.Id == "burp") Hear(Sound.WhaleSpit, at, 1);
                    else Hear(Sound.WhaleRing, at, 0.6f);
                    Shake(0.22f, 0.03f);
                    return true;
                case "pillar":
                    BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, wave: false, strength: 0.6f);
                    Chips(at, Vector3.up, FxRamp.Cold, 12, 60, 40);
                    AddFlash(at, hazard.Size, WhaleStar, FlashKind.Burst);
                    if (!once) return true;
                    Shake(0.22f, 0.04f);
                    Hear(Sound.WhaleStars, at, 1);
                    return true;
            }
            return false;
        }

        readonly Dictionary<int, float> _whaleStruck = new Dictionary<int, float>();
        // For the playtests: holes filled and times its belly was emptied.
        public int HolesFilled { get; private set; }
        public int WhaleSpewed { get; private set; }

        // What the host tells of it with an impact of its own: a crossing over, someone spat out, an isle gone.
        void WhaleImpact(SimEvent e)
        {
            var source = Find(e.Source);
            if (source == null || source.Kind != BodyKind.Boss || source.Id != WhaleId || e.Target != 0) return;
            var at = new Vector3(e.Position.X, e.Position.Y, 0);
            if (e.Amount == 3)
            {
                Hear(Sound.WhaleSpit, at, 1);
                AddFlash(at, 1.4f, WhaleDeep, FlashKind.Burst);
                Chips(at, Vector3.up, FxRamp.Night, 10, 26, 200);
            }
            else if (e.Amount == 2)
            {
                // What it bit off comes back up: the hole is filled.
                HolesFilled++;
                Hear(Sound.WhaleRegrow, at, 1);
                AddFlash(at, 2, WhaleGlow, FlashKind.Burst);
                Shockwave(at, 3, WhaleGlow);
                Chips(at, Vector3.up, FxRamp.Steel, 12, 34, 160);
                _floating.Add(new Floating { Position = at, Text = "구멍이 메워졌다", Color = WhaleGlow });
            }
            else if (e.Amount == 5)
            {
                // It has gone by and is up in its place again.
                Shockwave(at, 4, WhaleGlow);
                Chips(at, Vector3.up, FxRamp.Cold, 8, 28, 200);
            }
            else if (e.Amount == 8)
            {
                // Every light in its belly is out: it throws up all it swallowed and lies there.
                WhaleSpewed++;
                Hear(Sound.WhaleSpit, at, 1);
                Hear(Sound.WhalePartBreak, at, 1);
                AddFlash(at, 3.4f, WhaleStar, FlashKind.Burst);
                Shockwave(at, 8, WhaleStar, bold: true);
                ScreenFlash(Faded(WhaleStar, 0.3f), 0.2f);
                for (int i = 0; i < 10; i++) Chips(at, WayOf(i * 36), i % 2 == 0 ? FxRamp.Cold : FxRamp.Steel, 4, 46, 40);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.4f);
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.12f);
                ShowBanner("삼킨 것을 다 토했다! 지금 공격하세요");
            }
            else if (e.Amount == 10)
            {
                // The isle comes apart and goes down.
                IslesFallen++;
                Hear(Sound.WhaleIsleFall, at, 1);
                for (int i = 0; i < 16; i++)
                {
                    var spot = at + (Vector3)(Random.insideUnitCircle * World.OuterIsle);
                    AddMobFx(MobFx.Crumble, spot, new MobContext());
                    Chips(spot, Vector3.down, FxRamp.Steel, 3, 26, 60);
                    if (i % 4 == 0) Explode(spot, 1.2f, FxRamp.Steel);
                }
                Shockwave(at, World.OuterIsle + 1, WhaleDeep, bold: true);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
                ShowBanner("섬이 공허로 떨어졌다");
            }
        }

        // ---- Its fall: it rears, comes apart into the stars it ate, and they go up. ----

        void WhaleFalls(int id, Vector3 at)
        {
            Whale whale = null;
            foreach (var pair in _whales)
                if (pair.Key.EntityId == id || whale == null)
                {
                    whale = pair.Value;
                    _whalesGone.Clear();
                    _whalesGone.Add(pair.Key);
                }
            if (whale == null) return;
            foreach (var body in _whalesGone) _whales.Remove(body);
            whale.DropLane();
            var renderer = Renderer(_root.transform, "Fallen devourer", whale.Skin, Color.white);
            // It falls from where it was seen last: mid-leap, thrust ahead or half down in the void.
            if (whale.MovedAt < 0) whale.Spot = at;
            renderer.transform.localPosition = whale.Spot + WhaleThrust(whale.Pose);
            renderer.sortingOrder = whale.Pose.Lift > 0.5f ? 18500 : FootOrder(whale.Spot.y + 9);
            renderer.color = new Color(1, 1, 1, 1 - whale.Pose.Sunk);
            whale.Shade.enabled = false;
            (whale.FallsFacing, whale.FallsBody, whale.MovedAt, whale.Lively) = (whale.Pose.Facing, whale.Pose.Body, Time.time, true);
            _falls.Add(new Fall { Renderer = renderer, Since = Time.time, Whale = whale });
            Hear(Sound.WhaleFall, at, 1);
            AddFlash(at, 3.4f, WhaleStar, FlashKind.Impact);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.45f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.18f);
            ScreenFlash(Faded(WhaleStar, 0.35f), 0.2f);
        }

        // One frame of its fall; false once gone.
        bool UpdateWhaleFall(Fall fall)
        {
            var whale = fall.Whale;
            float age = Time.time - fall.Since, t = age / VoidDevourerArt.DieSeconds;
            if (t >= 1)
            {
                Object.Destroy(fall.Renderer.gameObject);
                whale.Dispose();
                return false;
            }
            var pose = VoidDevourerArt.Pose(WhaleMotion.Die, t, Time.time, whale.FallsFacing, whale.FallsBody, 3, whale.Awakening);
            pose.Swim += whale.Swum;
            // Out of the pose the last blow found it in, by what is seen of it: the picture stands still a moment then.
            pose = whale.Flow.Next(WhaleMotion.Die, t, pose, Mathf.Min(Time.time - whale.MovedAt, 0.05f));
            whale.MovedAt = Time.time;
            (pose.Blind, pose.NoLeftFin, pose.NoRightFin, pose.NoTail) = (whale.Pose.Blind, whale.Pose.NoLeftFin, whale.Pose.NoRightFin, whale.Pose.NoTail);
            whale.Draw(pose, fall.Frame < 0, null);
            fall.Renderer.sprite = whale.Skin;
            fall.Renderer.transform.localPosition = whale.Spot + WhaleThrust(pose);
            fall.Renderer.transform.localScale = Vector3.one * (1 - VoidDevourerArt.SunkShrink * pose.Sunk);
            // What is left of its outline fades with the last of the stars.
            fall.Renderer.color = new Color(1, 1, 1, (1 - pose.Sunk) * Mathf.Clamp01((1 - t) * 5));
            int beat = Mathf.FloorToInt(age * 14);
            if (beat == fall.Frame) return true;
            bool parting = t >= VoidDevourerArt.FallApart;
            if (parting && fall.Frame < VoidDevourerArt.FallApart * VoidDevourerArt.DieSeconds * 14)
            {
                Hear(Sound.WhaleStars, fall.Renderer.transform.localPosition, 1);
                Shockwave(fall.Renderer.transform.localPosition, 9, WhaleGlow, bold: true);
            }
            fall.Frame = beat;
            // The stars go free, fewer of them the more of them it has made its own (Docs/EndgameBossConcepts.md 각성).
            var back = new Vector3(Mathf.Cos(pose.Body), Mathf.Sin(pose.Body), 0);
            var spot = whale.Spot + back * Random.Range(-2f, 9f) + (Vector3)(Random.insideUnitCircle * 1.3f);
            if (parting && Random.value > whale.Awakening * 0.06f)
            {
                Chips(spot, Vector3.up, FxRamp.Cold, 4, 46, 30);
                AddFlash(spot, 0.6f, WhaleStar, FlashKind.Sparkles);
            }
            else Chips(spot, Vector3.up, whale.Awakening > 0 && parting ? FxRamp.Fire : FxRamp.Night, 2, 20, 200);
            return true;
        }

        // ---- The void between the isles, an isle about to fall, and the inside of its belly. ----

        SpriteRenderer _sea;
        Texture2D _seaPage;
        bool _seaShown;
        Vec2 _seaMiddle;
        int _seaTiles;
        float _seaCheckAt, _isleShookAt, _twinkleAt;

        void DrawVoidSea()
        {
            HideThroat();
            WatchWhaleMarks();
            UpdateWhaleFx();
            DrawHoles();
            HideBellyLights();
            // The pictures of whales no longer here: kept a second, since one that falls leaves the view before its death is
            // told in the same frame, and its fall is drawn with its picture (WhaleFalls).
            _whalesGone.Clear();
            foreach (var pair in _whales)
            {
                if (_others.ContainsValue(pair.Key)) continue;
                if (pair.Value.LeftAt < 0)
                {
                    pair.Value.LeftAt = Time.time;
                    pair.Value.Shade.enabled = false;
                    pair.Value.DropLane();
                }
                else if (Time.time - pair.Value.LeftAt > 1) _whalesGone.Add(pair.Key);
            }
            foreach (var body in _whalesGone)
            {
                _whales[body].Dispose();
                _whales.Remove(body);
            }

            var shape = _client.DungeonHere?.Gate.Lair?.Id == WhaleId ? _client.DungeonHere.Arena : null;
            bool here = shape != null && shape.Form == ArenaForm.Isles;
            if (here != _seaShown)
            {
                _seaShown = here;
                _seaTiles = -1;
                _seaCheckAt = 0;
                IslesFallen = 0;
                if (!here && _sea != null) _sea.enabled = false;
            }
            if (!here) return;
            _seaMiddle = shape.Middle;
            if (Time.time >= _seaCheckAt)
            {
                // Laid again when an isle has gone.
                _seaCheckAt = Time.time + 0.25f;
                int left = TileMap.Cell(_seaMiddle.X) - VoidDevourerArt.SeaReach, bottom = TileMap.Cell(_seaMiddle.Y) - VoidDevourerArt.SeaReach;
                const int wide = VoidDevourerArt.SeaReach * 2 + 1;
                var open = new bool[wide, wide];
                int tiles = 0;
                for (int y = 0; y < wide; y++)
                    for (int x = 0; x < wide; x++)
                        if (_client.Map.InBounds(left + x, bottom + y) && _client.Map[left + x, bottom + y] == TileType.BrokenPlate)
                        {
                            open[x, y] = true;
                            tiles++;
                        }
                if (tiles != _seaTiles)
                {
                    _seaTiles = tiles;
                    var image = VoidDevourerArt.Sea(open);
                    if (_sea == null)
                    {
                        _seaPage = Sprites.Page(image.Width, image.Height);
                        _sea = Renderer(_root.transform, "Void sea", Sprites.OfPage(_seaPage), Color.white);
                        _sea.sortingOrder = -42;
                    }
                    _seaPage.SetPixels32(Sprites.Pixels(image));
                    _seaPage.Apply(false, false);
                    _sea.enabled = true;
                    _sea.transform.localPosition = new Vector3(left + wide / 2f, bottom + wide / 2f, 0);
                }
            }
            if (Time.time >= _twinkleAt)
            {
                _twinkleAt = Time.time + 0.35f;
                var star = _seaMiddle + Vec2.FromAngle(Random.value * 2 * Mathf.PI) * Random.Range(4f, 17f);
                if (_client.Map.InBounds(TileMap.Cell(star.X), TileMap.Cell(star.Y)) && _client.Map[TileMap.Cell(star.X), TileMap.Cell(star.Y)] == TileType.BrokenPlate)
                    AddFlash(new Vector3(star.X, star.Y, 0), 0.4f, Random.value < 0.5f ? WhaleStar : WhaleDeep, FlashKind.Impact);
            }
            ShakeIsle();
        }

        // An isle about to break off, under its mark: crumbs off its rim and the ground jarring.
        void ShakeIsle()
        {
            if (Time.time < _isleShookAt) return;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Shape != HazardShape.Circle || Mathf.Abs(hazard.Size - World.OuterIsle) > 0.07f || BlowOf(hazard).Attack == "isle_crash") continue;
                if (!Enumerable.Range(0, 4).Any(i => Vec2.Distance(_seaMiddle + World.IsleOffset(i), hazard.Position) < 0.5f)) continue;
                _isleShookAt = Time.time + 0.08f;
                var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                if (view.Progress < 0.1f && _isleHeard != hazard.Id)
                {
                    _isleHeard = hazard.Id;
                    Hear(Sound.WhaleIsleShake, at, 1);
                }
                var rim = (Vector3)(Random.insideUnitCircle.normalized * World.OuterIsle * Random.Range(0.7f, 1f));
                Chips(at + rim, Vector3.down, FxRamp.Steel, 2, 20, 40);
                Bits(at + rim, Vector3.up * 0.4f, DustColor, 1);
                if (Settings.ScreenShake && Vector3.Distance(at, _self.Position) < 9) _shake = Mathf.Max(_shake, 0.04f + 0.1f * view.Progress);
                return;
            }
        }

        int _isleHeard;

        // How far the inside has closed round the player (0 to 1), since when, and how many times they have struck it.
        float _bellyIn, _bellySince, _bellyHeartAt;
        int _bellyBeats;
        GUIStyle _bellyText;

        void UpdateBelly(float deltaTime)
        {
            bool inside = _client.Swallowed && !_client.IsDead;
            if (inside && _bellyIn <= 0)
            {
                _bellySince = Time.time;
                _bellyBeats = 0;
                _bellyHeartAt = 0;
                Hear(Sound.WhaleGulp, _self.Position, 1);
            }
            _bellyIn = Mathf.MoveTowards(_bellyIn, inside ? 1 : 0, deltaTime * (inside ? 5 : 8));
            if (!inside || Time.time < _bellyHeartAt) return;
            _bellyHeartAt = Time.time + 0.85f;
            Hear(Sound.WhaleHeart, _self.Position, 0.8f);
        }

        // A blow struck from inside (each is one of the World.SwallowBeats that have it cough).
        void BeatBelly()
        {
            if (!_client.Swallowed) return;
            _bellyBeats++;
            Hear(Sound.WhaleBeat, _self.Position, 0.8f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.1f);
        }

        // Where the words of being swallowed stand (none otherwise), for the playtests too.
        internal Rect BellyWords { get; private set; }

        // Under the HUD: walls of flesh with ribs and swallowed stars in them, what to do about it and for how long.
        void DrawBelly()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_bellyIn <= 0)
            {
                BellyWords = default;
                return;
            }
            bool tall = Ui.Height > Ui.Width;
            int frame = Mathf.FloorToInt(Time.time * 4) % VoidDevourerArt.BellyFrames;
            var picture = Sprites.Centered($"whale/belly/{tall}/{frame}", () => VoidDevourerArt.Belly(tall ? 90 : 160, tall ? 160 : 90, frame));
            var before = GUI.color;
            GUI.color = new Color(1, 1, 1, _bellyIn);
            // It closes in from outside the screen.
            float grown = 1 + 0.5f * (1 - _bellyIn) + 0.02f * Mathf.Sin(Time.time * 7.4f);
            GUI.DrawTexture(new Rect(Ui.Width * (1 - grown) / 2, Ui.Height * (1 - grown) / 2, Ui.Width * grown, Ui.Height * grown), picture.texture);
            _bellyText ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            float left = Mathf.Max(0, World.SwallowSeconds - (Time.time - _bellySince));
            float bar = Mathf.Min(220, Ui.Width - 60);
            // In the middle, or beside the goal list and the buttons where they reach it (a phone held sideways, 2026-12-29).
            var wanted = new Rect((Ui.Width - bar) / 2 - 4, Ui.Height * 0.3f, bar + 8, 84);
            var covering = Covering;
            bool stands = BellyWords.width == wanted.width && !covering.Any(o => o.Overlaps(BellyWords)) && Ui.WordsRoom.Contains(BellyWords.min) && Ui.WordsRoom.Contains(BellyWords.max);
            if (!stands) BellyWords = Ui.NearestClear(wanted, covering, Ui.WordsRoom) ?? wanted;
            var words = BellyWords;
            float top = words.y;
            // On a dark band as a boss's words are: the names of the boss and the players run behind it.
            GUI.color = new Color(0.05f, 0.03f, 0.08f, 0.72f * _bellyIn);
            GUI.DrawTexture(new Rect(words.x - 6, top - 4, words.width + 12, words.height + 8), Texture2D.whiteTexture);
            GUI.color = before;
            Ui.Text(_bellyText, 20, bold: true);
            Shadowed(new Rect(words.x, top, words.width, 28), "삼켜졌다!", new Color(1, 0.62f, 0.55f, _bellyIn), _bellyText);
            Ui.Text(_bellyText, 14, bold: false);
            Shadowed(new Rect(words.x, top + 28, words.width, 20), "공격을 눌러 안에서 두드리세요", new Color(0.92f, 0.95f, 1, _bellyIn), _bellyText);
            var back = new Rect(words.x + 4, top + 54, bar, 8);
            void Bar(Rect box, float share, Color color)
            {
                GUI.color = new Color(0, 0, 0, 0.7f * _bellyIn);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = Faded(color, _bellyIn);
                GUI.DrawTexture(new Rect(box.x + 1, box.y + 1, (box.width - 2) * Mathf.Clamp01(share), box.height - 2), Texture2D.whiteTexture);
            }
            Bar(back, _bellyBeats / (float)World.SwallowBeats, WhaleGlow);
            GUI.color = before;
            Shadowed(new Rect(words.x, top + 64, words.width, 20), $"{left:0.0}초", new Color(1, 0.8f, 0.6f, _bellyIn), _bellyText);
            GUI.color = before;
        }

        // The scales over its throat while someone is inside (N17): a mark on them for the others, and how much they have left.
        SpriteRenderer _throatMark, _throatBack, _throatFill;

        // The parts of it and its throat are drawn on it, not as things of their own; false for anything else.
        bool DrawWhaleProp(PropState prop)
        {
            if (prop.Kind == PropKind.Belly)
            {
                DrawBellyLight(prop);
                return true;
            }
            if (!World.IsPart(prop.Kind) && prop.Kind != PropKind.Throat) return false;
            var at = new Vector3(prop.Position.X, prop.Position.Y, 0);
            foreach (var whale in _whales.Values)
            {
                if (!whale.StruckSince(prop.Kind, prop.Health)) continue;
                Chips(at, Vector3.up, prop.Kind == PropKind.Throat ? FxRamp.Night : FxRamp.Cold, 3, 18, 200);
                AddFlash(at, 0.6f, WhaleStar, FlashKind.Impact);
                Hear(Sound.WhaleScale, at, 0.6f);
            }
            if (prop.Kind != PropKind.Throat) return true;
            if (_throatMark == null)
            {
                _throatMark = Renderer(_root.transform, "Throat mark", null, Color.white);
                _throatBack = Renderer(_root.transform, "Throat back", Shapes.Square, new Color(0, 0, 0, 0.75f));
                _throatFill = Renderer(_root.transform, "Throat fill", Shapes.Square, WhaleGlow);
                _throatMark.sortingOrder = 18600;
                _throatBack.sortingOrder = 18601;
                _throatFill.sortingOrder = 18602;
            }
            _throatSeen = Time.frameCount;
            _throatMark.enabled = _throatBack.enabled = _throatFill.enabled = true;
            int frame = Mathf.FloorToInt(Time.time * 8) % 4;
            _throatMark.sprite = Sprites.Centered($"whale/throat/{frame}", () => VoidDevourerArt.ThroatMark(frame));
            _throatMark.transform.localPosition = at;
            float share = prop.Health / 255f;
            _throatBack.transform.localPosition = at + new Vector3(0, 1.5f, 0);
            _throatBack.transform.localScale = new Vector3(1.9f, 0.18f, 1);
            _throatFill.transform.localPosition = at + new Vector3(-0.9f * (1 - share), 1.5f, 0);
            _throatFill.transform.localScale = new Vector3(1.8f * share, 0.1f, 1);
            return true;
        }

        int _throatSeen;

        void HideThroat()
        {
            if (_throatMark == null || _throatSeen == Time.frameCount) return;
            _throatMark.enabled = _throatBack.enabled = _throatFill.enabled = false;
        }

        // The view stands back from something this big while it fights (ViewScale), less where the player asked for no
        // moving of the view.
        const float WhaleDrawBack = 1.28f;
        float _whaleBack;

        float WhaleFit(float deltaTime)
        {
            bool fights = false;
            foreach (var body in _whales.Keys) fights |= body.BossState != BossState.Dormant && Vector3.Distance(body.Position, _self.Position) < 26;
            _whaleBack = Mathf.MoveTowards(_whaleBack, fights ? 1 : 0, Settings.ReduceMotion ? 1 : deltaTime * 0.8f);
            return Mathf.Lerp(1, WhaleDrawBack, Mathf.SmoothStep(0, 1, _whaleBack));
        }
    }
}
