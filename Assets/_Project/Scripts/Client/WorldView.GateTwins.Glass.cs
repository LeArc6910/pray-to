using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The mirror between the gate twins (Docs/BossPersonality.md): the hall half frozen and half burnt with the seam of
    // broken glass between; the likeness of whichever of them is striking, standing where the glass throws it, so what
    // comes from the far side is seen to come from someone; and how each of them goes: Frost slides, stops and breathes,
    // Ember sets down a foot at a time. The pictures are GateTwinsArt.Glass.cs, the rules World.BossTwin.Glass.cs.
    sealed partial class WorldView
    {
        // Under every shadow and mark, over the floor's own tiles.
        const int HallOrder = -41, SeamOrder = -40, HallReach = 26, HallPieceTiles = GateTwinsArt.HallPiecePx / TileArt.Size;
        const float LikenessRise = 0.16f, LikenessStays = 0.18f;

        sealed class Likeness
        {
            public bool Ember;
            public float Since, Until;
            public SpriteRenderer Picture;
            public Vector3 Feet;
        }

        readonly List<SpriteRenderer> _hallPieces = new List<SpriteRenderer>();
        readonly List<(SpriteRenderer Picture, int Y, int Kind)> _seam = new List<(SpriteRenderer, int, int)>();
        readonly Dictionary<int, Likeness> _likenesses = new Dictionary<int, Likeness>();
        static readonly List<int> _likenessesGone = new List<int>();
        // The marks of the two still to fall, to find which is which one's likeness.
        readonly List<(HazardState Mark, bool Ember, float Lands)> _glassMarks = new List<(HazardState, bool, float)>();
        readonly Dictionary<int, (BossView View, GateTwinsPose Pose, int Frame, int Phase)> _twinLooks = new Dictionary<int, (BossView, GateTwinsPose, int, int)>();
        readonly Dictionary<int, (bool Going, int Steps)> _twinTreads = new Dictionary<int, (bool, int)>();
        float _seamAt;

        // For the playtests: pieces of the two halves laid, likenesses stood up so far, and treads left so far.
        public int HallPiecesLaid => _hallPieces.Count;
        public int LikenessesStood { get; private set; }
        public int TwinTreads { get; private set; }

        // ---- The floor ----

        void LayHallHalves()
        {
            ClearHallHalves();
            var shape = _client.GroundAt(_client.Position);
            if (shape == null) return;
            _seamAt = shape.Middle.X;
            int middleX = Mathf.FloorToInt(shape.Middle.X), middleY = Mathf.FloorToInt(shape.Middle.Y);
            bool Floor(int x, int y) => _client.Map.InBounds(x, y) && !_client.Map.IsSolid(x, y) && shape.Holds(new Vec2(x + 0.5f, y + 0.5f), 0);
            int seamPx = Mathf.RoundToInt((_seamAt - middleX) * TileArt.Size);
            int most = HallReach / HallPieceTiles + 1;
            for (int row = -most; row < most; row++)
                for (int column = -most; column < most; column++)
                {
                    int left = middleX + column * HallPieceTiles, low = middleY + row * HallPieceTiles;
                    uint under = 0;
                    for (int y = 0; y < HallPieceTiles; y++)
                        for (int x = 0; x < HallPieceTiles; x++)
                            if (Floor(left + x, low + y)) under |= 1u << (y * HallPieceTiles + x);
                    if (under == 0) continue;
                    int c = column, r = row;
                    var piece = Renderer(_root.transform, "Gate hall half", Sprites.Get($"fx/gatehall/{c}/{r}/{under}/{seamPx}", () => GateTwinsArt.HallPiece(c, r, under, seamPx), Vector2.zero), Color.white);
                    piece.transform.localPosition = new Vector3(left, low, 0);
                    piece.sortingOrder = HallOrder;
                    _hallPieces.Add(piece);
                }
            for (int y = middleY - HallReach; y <= middleY + HallReach; y++)
            {
                if (!Floor(middleX, y)) continue;
                var tile = Renderer(_root.transform, "Gate hall seam", null, Color.white);
                tile.transform.localPosition = new Vector3(_seamAt, y + 0.5f, 0);
                tile.sortingOrder = SeamOrder;
                _seam.Add((tile, y, y & 3));
            }
        }

        void ClearHallHalves()
        {
            foreach (var piece in _hallPieces) Object.Destroy(piece.gameObject);
            _hallPieces.Clear();
            foreach (var (picture, _, _) in _seam) Object.Destroy(picture.gameObject);
            _seam.Clear();
        }

        void DrawSeam()
        {
            foreach (var (picture, y, kind) in _seam)
            {
                int light = 0;
                foreach (var likeness in _likenesses.Values)
                {
                    float off = Mathf.Abs(y + 0.5f - likeness.Feet.y);
                    light = Mathf.Max(light, off < 1.6f ? 2 : off < 3.6f ? 1 : 0);
                }
                picture.sprite = Sprites.Centered($"fx/gateseam/{kind}/{light}", () => GateTwinsArt.Seam(kind, light));
            }
        }

        // ---- The likeness ----

        // The blows of each that the glass throws back: one body's own, not what the two do together.
        static bool ThrownBack(string attack) => attack == "ice_lance" || attack == "frost_rush" || attack == "ember_spiral" || attack == "ember_sweep";

        // A mark just laid in one's colour: if it is another's across the seam, left for right, whoever laid that other
        // one stands up in the glass until it falls.
        void SeekLikeness(HazardState mark, bool ember, float lands)
        {
            _glassMarks.RemoveAll(m => m.Lands < Time.time - 0.7f);
            foreach (var (own, its, falls) in _glassMarks)
            {
                if (TryLikeness(own, its, falls, mark, ember, lands) || TryLikeness(mark, ember, lands, own, its, falls)) break;
            }
            _glassMarks.Add((mark, ember, lands));
        }

        bool TryLikeness(HazardState own, bool ownEmber, float ownLands, HazardState thrown, bool ember, float lands)
        {
            if (ownEmber == ember || own.Shape != thrown.Shape || lands < ownLands - 0.05f || lands > ownLands + 0.75f) return false;
            if (Mathf.Abs(own.Position.X + thrown.Position.X - 2 * _seamAt) > 0.5f || Mathf.Abs(own.Position.Y - thrown.Position.Y) > 0.5f) return false;
            if (own.Shape != HazardShape.Circle && (Mathf.Abs(own.Direction.X + thrown.Direction.X) > 0.08f || Mathf.Abs(own.Direction.Y - thrown.Direction.Y) > 0.08f)) return false;
            foreach (var view in _client.Others())
            {
                if (view.Boss == null || !IsGateTwin(view.Boss.Id) || IsEmber(view.Boss.Id) != ownEmber || !ThrownBack(view.BossAttack?.Id)) continue;
                if (view.BossState != BossState.Telegraph && view.BossState != BossState.Recover) continue;
                if (!_likenesses.TryGetValue(view.Id, out var likeness))
                {
                    _likenesses[view.Id] = likeness = new Likeness { Ember = ember, Since = Time.time, Picture = Renderer(_root.transform, "Gate likeness", null, Color.white) };
                    LikenessesStood++;
                    var feet = new Vector3(2 * _seamAt - view.Position.X, view.Position.Y, 0);
                    likeness.Feet = feet;
                    AddFlash(feet, 1.5f, TwinColor(ember), FlashKind.Ring);
                    AddFlash(feet + new Vector3(0, 1.2f, 0), 1.2f, TwinBright(ember), FlashKind.Sparkles);
                    AddFlash(new Vector3(_seamAt, feet.y + 0.5f, 0), 1f, Color.white, FlashKind.Sparkles);
                    Hear(Sound.GateLikeness, feet, 0.6f);
                }
                likeness.Until = Mathf.Max(likeness.Until, lands + LikenessStays);
                return true;
            }
            return false;
        }

        void DrawLikenesses()
        {
            _likenessesGone.Clear();
            foreach (var pair in _likenesses)
            {
                var likeness = pair.Value;
                var body = Find(pair.Key);
                bool stands = body != null && Time.time < likeness.Until && body.BossState != BossState.Down && _gateHall != null && _twinLooks.ContainsKey(pair.Key);
                if (!stands)
                {
                    // The glass breaks: splinters both ways, in the colour it was thrown in.
                    var chest = likeness.Feet + new Vector3(0, 1.1f, 0);
                    Chips(chest, Vector3.up, TwinRamp(likeness.Ember), 10, 22, 360);
                    AddFlash(chest, 0.9f, TwinBright(likeness.Ember), FlashKind.Sparkles);
                    Object.Destroy(likeness.Picture.gameObject);
                    _likenessesGone.Add(pair.Key);
                    continue;
                }
                var (view, pose, frame, phase) = _twinLooks[pair.Key];
                bool own = IsEmber(body.Id), thrown = likeness.Ember;
                var drawn = body.Shape.transform.position - _root.transform.position;
                likeness.Feet = new Vector3(2 * _seamAt - body.Position.x, body.Position.y, 0);
                var picture = likeness.Picture;
                picture.sprite = Sprites.Get($"gatetwin/likeness/{own}/{view}/{pose}/{frame}/{phase}", () => GateTwinsArt.Likeness(GateTwinsArt.Draw(view, pose, frame, own, phase), thrown),
                    new Vector2(0.5f, GateTwinsArt.Floor / (float)GateTwinsArt.Height));
                picture.flipX = !body.Shape.flipX;
                picture.transform.localPosition = new Vector3(2 * _seamAt - drawn.x, drawn.y, 0);
                picture.sortingOrder = body.Shape.sortingOrder - 1;
                float age = Time.time - likeness.Since;
                // It comes up as a glimmer, then stands, thinner than flesh.
                bool glimmer = !Settings.ReduceMotion && age < LikenessRise && Mathf.FloorToInt(age * 40) % 2 == 1;
                picture.color = new Color(1, 1, 1, glimmer ? 0.25f : 0.86f);
            }
            foreach (int id in _likenessesGone) _likenesses.Remove(id);
        }

        // A line of the other's that runs through one of Frost's standing mirrors: the mirror is what throws it.
        void GlintMirrors(HazardState mark, bool ember)
        {
            if (mark.Shape != HazardShape.Line) return;
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Crystal) continue;
                var off = prop.Position - mark.Position;
                float along = off.X * mark.Direction.X + off.Y * mark.Direction.Y, side = Mathf.Abs(off.X * mark.Direction.Y - off.Y * mark.Direction.X);
                if (along < -1 || along > mark.Size || side > 0.9f) continue;
                var at = new Vector3(prop.Position.X, prop.Position.Y + 1, 0);
                AddFlash(at, 1.3f, TwinBright(ember), FlashKind.Sparkles);
                AddFlash(at, 0.9f, TwinColor(ember), FlashKind.Burst);
                Chips(at, new Vector3(mark.Direction.X, mark.Direction.Y, 0), TwinRamp(ember), 5, 20, 60);
            }
        }

        // ---- How they go ----

        // Each time one of them comes to rest after a slide or a stride: rime and a breath, or a foot in the soot.
        void WatchTread(Body body, bool ember, BossState state)
        {
            float speed = Time.deltaTime > 0 ? Vector3.Distance(body.Position, body.LastPosition) / Time.deltaTime : 0;
            _twinTreads.TryGetValue(body.EntityId, out var tread);
            bool going = tread.Going ? speed > 0.4f : speed > 1.2f;
            if (tread.Going && !going && state != BossState.Dormant && state != BossState.Down)
            {
                tread.Steps++;
                Tread(body.Position, ember, tread.Steps, 1);
            }
            tread.Going = going;
            _twinTreads[body.EntityId] = tread;
        }

        int StridesOf(Body body) => _twinTreads.TryGetValue(body.EntityId, out var tread) ? tread.Steps : 0;

        void Tread(Vector3 at, bool ember, int variant, float loud)
        {
            const float lasts = 2.4f;
            int kind = variant & 3;
            var mark = Plague(Time.time, lasts, 0.4f, age =>
            {
                int step = Mathf.Min(GateTwinsArt.TreadSteps - 1, Mathf.FloorToInt(age / lasts * GateTwinsArt.TreadSteps));
                return Sprites.Centered($"fx/twintread/{ember}/{kind}/{step}", () => ember ? GateTwinsArt.SootStep(step, kind) : GateTwinsArt.RimeStep(step, kind));
            }, _ => at);
            if (mark != null)
            {
                mark.Order = 29;
                TwinTreads++;
            }
            if (ember)
            {
                Hear(Sound.GateStride, at, 0.55f * loud);
                Chips(at, Vector3.up, FxRamp.Fire, 3, 12, 160);
                Chips(at, Vector3.up, FxRamp.Smoke, 2, 9, 200);
                if (Settings.ScreenShake && loud > 0.9f) _shake = Mathf.Max(_shake, 0.035f);
                return;
            }
            const float breath = 0.55f;
            var puff = at + new Vector3(0, 0.5f, 0);
            Plague(Time.time, breath, 0.08f, age =>
            {
                int step = Mathf.Min(GateTwinsArt.BreathSteps - 1, Mathf.FloorToInt(age / breath * GateTwinsArt.BreathSteps));
                return Sprites.Centered($"fx/twinbreath/{kind}/{step}", () => GateTwinsArt.Breath(step, kind));
            }, age => puff + new Vector3(0, 0.7f * age, 0));
            Chips(at, Vector3.up, FxRamp.Cold, 3, 10, 200);
        }

        // Cinders that go on burning where they fell, for as long as the floor under them stays hot.
        void LeaveCinders(HazardState hazard)
        {
            float lasts = World.TintLasts(true, hazard.Position.X - _seamAt);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 2.1f + hazard.Id, far = i == 0 ? 0 : hazard.Size * (0.35f + 0.1f * i);
                var at = new Vector3(hazard.Position.X + Mathf.Cos(angle) * far, hazard.Position.Y + Mathf.Sin(angle) * far * 0.8f, 0);
                if (Buried(at)) continue;
                int kind = (hazard.Id + i) & 3;
                Plague(Time.time + 0.05f * i, lasts - 0.05f * i, 0.25f, age =>
                {
                    int heat = age < lasts * 0.4f ? 2 : age < lasts * 0.75f ? 1 : 0, frame = Mathf.FloorToInt(age * 9 + kind) % GateTwinsArt.CinderFrames;
                    return Sprites.Get($"fx/twincinder/{kind}/{heat}/{frame}", () => GateTwinsArt.Cinder(kind, heat, frame), new Vector2(0.5f, 0.25f));
                }, _ => at);
            }
        }
    }
}
