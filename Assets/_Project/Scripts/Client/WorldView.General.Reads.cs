using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What tells the mad general's orders apart (Docs/EffectReview/mad_general.md): the same ranks answer most of them,
    // so each has a sign of its own from its mark to what it leaves (GeneralOrder; the marks' patterns are
    // Art/WarnReadArt.General.cs, the pieces Art/BossFx.MadGeneral.Orders.cs). Pictures only. ----
    sealed partial class WorldView
    {
        // The edges of where to stand, over fire and mist and under whoever stands there.
        const int GeneralRims = FxOverOrder + 511;
        const float HoofEvery = 0.075f;

        static GeneralOrder GeneralOrderOf(string attack) => attack switch
        {
            "cleave" => GeneralOrder.Cleave,
            "dark_cross" => GeneralOrder.Cross,
            "ember_spiral" => GeneralOrder.Spiral,
            "ember_wake" => GeneralOrder.Wake,
            "flame_ring" => GeneralOrder.Ring,
            "ghost_cavalry" => GeneralOrder.Cavalry,
            "hellfire" => GeneralOrder.Hellfire,
            "marked_volley" => GeneralOrder.Volley,
            "meteors" => GeneralOrder.Meteors,
            "war_charge" => GeneralOrder.Charge,
            _ => GeneralOrder.None,
        };

        GeneralOrder GeneralOrderOf(HazardState hazard) => GeneralOrderOf(BlowOf(hazard).Attack);

        // What the ground goes up in: fire for the orders of fire, black for the cross, earth under the charge, and the
        // green of the dead for the rest.
        static FxRamp GeneralRampOf(GeneralOrder order) => order switch
        {
            GeneralOrder.Wake => FxRamp.Fire,
            GeneralOrder.Ring => FxRamp.Fire,
            GeneralOrder.Cross => FxRamp.Shade,
            GeneralOrder.Charge => FxRamp.Dust,
            _ => FxRamp.Soul,
        };

        // Both ends of a straight mark, four pixels thick, over what is drawn of it.
        static void BoldEnds(ShapeLayer layer)
        {
            var field = layer.Field;
            int w = field.Width, h = field.Height;
            float from = float.MaxValue, to = float.MinValue;
            float Along(int x, int y) => ((x + 0.5f - field.OriginX) * field.Cos + (field.OriginY - y - 0.5f) * field.Sin) * field.Scale;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (field.Depth[y * w + x] != 0) (from, to) = (Mathf.Min(from, Along(x, y)), Mathf.Max(to, Along(x, y)));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float along = Along(x, y);
                    if (field.Depth[y * w + x] == 0 || along > from + 4 && along < to - 4) continue;
                    int at = ((h - 1 - y) * w + x) * 4;
                    (layer.Buffer[at], layer.Buffer[at + 1], layer.Buffer[at + 2], layer.Buffer[at + 3]) = (255, 214, 170, 255);
                }
        }

        // ---- his call ----

        float _generalCalled = -99;
        Vector3 _generalCalledAt;

        // Two torn strands about him in place of a ring: it is no blow.
        void GeneralCalls(Body boss)
        {
            (_generalCalled, _generalCalledAt) = (Time.time, boss.Position + new Vector3(0, 0.6f, 0));
            AddBossFx(BossFx.GhostOrder, _generalCalledAt, new BossContext { Count = (int)GeneralOrder.Call, Size = boss.Diameter * 0.75f * Ppu, Dir = 90 });
        }

        // One of those who come: the strand runs to where he stands, his general's colours show there, and he comes up in
        // the middle of them.
        void GeneralCalled(Body body, EntityView view)
        {
            var at = At3(view.Position);
            float since = Time.time - _generalCalled;
            if (since < 0.3f || since > 1.6f || (at - _generalCalledAt).magnitude > 12) return;
            body.Plopped = Time.time + 0.1f;
            var gone = at - _generalCalledAt;
            foreach (int side in new[] { 1, -1 })
                AddBossFx(BossFx.GhostLeap, _generalCalledAt, new BossContext { Ramp = FxRamp.Violet, Size = gone.magnitude * Ppu, Dir = Mathf.Atan2(gone.y, gone.x) * Mathf.Rad2Deg, Width = 13 * side, Progress = 0.12f });
            AddBossFx(BossFx.GhostOrder, at + new Vector3(0, -0.2f, 0), new BossContext { Count = (int)GeneralOrder.Risen });
            _orderSigns.Add(new OrderSign { At = at + new Vector3(0, 0.1f, 0), Born = Time.time, Life = 0.75f, Kind = SignKind.Emblem });
        }

        // ---- while a mark fills ----

        readonly Dictionary<int, float> _ordersGiven = new Dictionary<int, float>();
        Vector3 _crossAt;
        readonly List<Vector3> _ringsAt = new List<Vector3>();
        float _ringBorn = -99, _ringTill = -99, _crossBorn = -99, _crossTill = -99;

        void GeneralWarns(HazardState hazard, float progress)
        {
            float now = Time.time;
            var at = At3(hazard.Position);
            var way = At3(hazard.Direction);
            var order = GeneralOrderOf(hazard);
            var beat = BeatOf(hazard);
            string kind = beat == null ? "" : GhostBeat(beat).Kind;
            var c = new BossContext { Count = (int)order, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Progress = progress, Seed = hazard.Id };
            switch (order)
            {
                case GeneralOrder.Cleave when beat != null && _readsBoss != null && KyleOnce(_ordersGiven, hazard.Cause * 256 + hazard.Beat, 1.2f):
                {
                    // Before his own feet, toward the rank that goes first.
                    var toward = at + way * (hazard.Size / 2) - _readsBoss.Position;
                    if (toward.magnitude < 0.5f) toward = way;
                    toward = toward.normalized;
                    AddBossFx(BossFx.GhostOrder, _readsBoss.Position + toward * 0.9f, new BossContext { Count = (int)order, Big = true, Size = 38, Dir = Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg });
                    break;
                }
                case GeneralOrder.Cross when beat != null:
                {
                    var ground = _client.GroundAt(hazard.Position);
                    if (ground == null) break;
                    if (now > _crossTill) _crossBorn = now;
                    _crossAt = At3(ground.Middle);
                    _crossTill = now + 0.7f;
                    break;
                }
                case GeneralOrder.Ring:
                    if (beat == null && hazard.Shape == HazardShape.Circle)
                    {
                        if (now > _ringTill) _ringBorn = now;
                        if (!_ringsAt.Contains(at)) _ringsAt.Add(at);
                    }
                    if (_ringBorn > 0) _ringTill = now + 0.5f;
                    break;
                case GeneralOrder.Hellfire when kind == "volley":
                    _bossDraws.Add((BossFx.GhostSign, c, at));
                    break;
                case GeneralOrder.Volley when hazard.Shape == HazardShape.Circle:
                {
                    _bossDraws.Add((BossFx.GhostSign, c, at));
                    // His colours by the mark, alight with the archers' points as they loose.
                    float lit = Mathf.Clamp01((progress - 0.7f) / 0.12f);
                    Sign(EmblemSprite, at + new Vector3(0, hazard.Size + 0.75f, 0), Color.Lerp(new Color(0.72f, 0.66f, 0.7f, 0.85f), Color.white, lit), GeneralRims);
                    break;
                }
                case GeneralOrder.Charge when beat != null:
                {
                    // At the riders' head, or before the middle of the spearmen.
                    c.Dir = hazard.Direction.Angle * Mathf.Rad2Deg;
                    if (kind == "shut") break;
                    _bossDraws.Add((BossFx.GhostSign, c, at + way * (Lances(kind) ? hazard.Size * 0.22f : hazard.Size * 0.4f)));
                    break;
                }
            }
        }

        // ---- where it lands ----

        void GeneralLeaves(HazardState hazard, string kind, Vector3 at, BossContext c, bool once)
        {
            var order = GeneralOrderOf(hazard);
            c.Count = (int)order;
            c.Big = order == GeneralOrder.Charge && Lances(kind) || order == GeneralOrder.Ring && kind == "apart";
            AddBossFx(BossFx.GhostOrder, at, c);
            if (order == GeneralOrder.Cross)
            {
                if (Meets(hazard) && KyleOnce(_ordersGiven, hazard.Cause * 256 + 255 - hazard.Beat, 0.4f)) Tears();
                return;
            }
            // The order runs on: a spark from this rank to the next one's, bent for the spiral, straight for the wake and
            // the fire from one landing to another.
            if (order != GeneralOrder.Spiral && order != GeneralOrder.Wake && order != GeneralOrder.Hellfire) return;
            if (!(NextOf(hazard) is Vector3 next)) return;
            var from = Middle(hazard);
            var gone = next - from;
            if (gone.magnitude < 1 || gone.magnitude > 16) return;
            AddBossFx(BossFx.GhostLeap, from, new BossContext
            {
                Ramp = order == GeneralOrder.Spiral ? FxRamp.Danger : FxRamp.Fire, Size = gone.magnitude * Ppu, Dir = Mathf.Atan2(gone.y, gone.x) * Mathf.Rad2Deg,
                Width = order == GeneralOrder.Spiral ? gone.magnitude * Ppu * 0.22f : 0, Progress = order == GeneralOrder.Wake ? 0.3f : 0.22f,
            });

            // Whether two ways of the cross meet as this one lands.
            bool Meets(HazardState one)
            {
                if (!Covers(one, _crossAt)) return false;
                foreach (var view in _client.Hazards())
                {
                    var other = view.State;
                    if (other.Id != one.Id && other.Cause == one.Cause && Mathf.Abs(Vec2.Dot(other.Direction, one.Direction)) < 0.3f && Covers(other, _crossAt)) return true;
                }
                return GhostBeat(BeatOf(one)).Kind == "trap";
            }
        }

        static bool Covers(HazardState hazard, Vector3 spot)
        {
            var off = spot - At3(hazard.Position);
            var way = At3(hazard.Direction);
            float along = off.x * way.x + off.y * way.y;
            return hazard.Shape == HazardShape.Line && along > -0.6f && along < hazard.Size + 0.6f && Mathf.Abs(off.y * way.x - off.x * way.y) < hazard.Width / 2 + 0.3f;
        }

        // Black colours over the crossing, torn in two from the middle.
        void Tears()
        {
            AddBossFx(BossFx.GhostOrder, _crossAt, new BossContext { Count = (int)GeneralOrder.Cross, Big = true });
            for (int half = 0; half < 2; half++)
                _orderSigns.Add(new OrderSign { At = _crossAt + new Vector3(0, 0.3f, 0), Born = Time.time, Life = 0.55f, Kind = half == 0 ? SignKind.TornLeft : SignKind.TornRight });
        }

        static Vector3 Middle(HazardState hazard) => At3(hazard.Position) + (hazard.Shape == HazardShape.Line ? At3(hazard.Direction) * (hazard.Size / 2) : Vector3.zero);

        // The middle of the nearest of the order's marks that lands soonest after this one.
        Vector3? NextOf(HazardState hazard)
        {
            Vector3? next = null;
            float soonest = float.MaxValue;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Id == hazard.Id || other.Cause != hazard.Cause || other.Beat == 0 || view.Progress >= 0.98f || !(BeatOf(other) is BossBeat beat)) continue;
                float left = beat.Tell * (1 - Mathf.Clamp01(view.Progress));
                var gone = Middle(other) - Middle(hazard);
                float score = Mathf.Round(left / 0.1f) * 100 + gone.magnitude;
                if (left < 0.06f || score >= soonest) continue;
                (soonest, next) = (score, Middle(other));
            }
            return next;
        }

        // ---- the signs laid by themselves ----

        enum SignKind { Emblem, TornLeft, TornRight }

        struct OrderSign
        {
            public Vector3 At;
            public float Born, Life;
            public SignKind Kind;
        }

        readonly List<OrderSign> _orderSigns = new List<OrderSign>();
        readonly List<SpriteRenderer> _signs = new List<SpriteRenderer>();
        int _signsUsed;

        static Sprite EmblemSprite => Sprites.Centered("fx/general/emblem", GeneralReadArt.Emblem);
        static Sprite TornSprite(int half) => Sprites.Centered($"fx/general/torn{half}", () => GeneralReadArt.Torn(half));
        static Sprite CrossedSprite => Sprites.Centered("fx/general/crossed", GeneralReadArt.Crossed);

        // One picture for this frame; what was asked for since the last DrawOrders is what shows.
        void Sign(Sprite sprite, Vector3 at, Color color, int order, float turn = 0, float scale = 1)
        {
            if (_signsUsed == _signs.Count) _signs.Add(Renderer(_root.transform, "Order", null, Color.white));
            var sign = _signs[_signsUsed++];
            sign.enabled = true;
            sign.sprite = sprite;
            sign.color = color;
            sign.sortingOrder = order;
            sign.transform.localPosition = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, 0);
            sign.transform.localRotation = Quaternion.Euler(0, 0, turn);
            sign.transform.localScale = new Vector3(scale, scale, 1);
        }

        void DrawOrders()
        {
            float now = Time.time;
            for (int i = _orderSigns.Count - 1; i >= 0; i--)
            {
                var sign = _orderSigns[i];
                float u = (now - sign.Born) / sign.Life;
                if (u >= 1 || u < 0)
                {
                    _orderSigns.RemoveAt(i);
                    continue;
                }
                float fade = 1 - Mathf.Clamp01((u - 0.55f) / 0.45f);
                if (sign.Kind == SignKind.Emblem) Sign(EmblemSprite, sign.At, new Color(1, 1, 1, Mathf.Clamp01(u / 0.08f) * fade), FxOverOrder - 1);
                else
                {
                    float side = sign.Kind == SignKind.TornLeft ? -1 : 1, apart = Smooth(Mathf.Clamp01((u - 0.2f) / 0.6f));
                    Sign(TornSprite(side < 0 ? 0 : 1), sign.At + new Vector3(side * 0.9f * apart, -0.4f * apart * apart, 0), new Color(1, 1, 1, fade), GeneralRims, -side * 28 * apart);
                }
            }
            // The two spears of the cross lie over its middle from the first mark to the last.
            if (now < _crossTill)
                Sign(CrossedSprite, _crossAt, new Color(1, 1, 1, 0.85f * Mathf.Clamp01((now - _crossBorn) / 0.15f) * Mathf.Clamp01((_crossTill - now) / 0.3f)), GeneralRims - 1);
            if (now < _ringTill)
            {
                // Marks whose one standard stands: one fire about it.
                var last = new Vector3(float.MaxValue, 0, 0);
                foreach (var ring in _ringsAt)
                {
                    var pole = PoleOf(ring);
                    if (pole == last) continue;
                    last = pole;
                    _bossDraws.Add((BossFx.GhostSign, new BossContext
                    {
                        Count = (int)GeneralOrder.Ring, Size = 1.7f * Ppu, Progress = Mathf.Clamp01((now - _ringBorn) / 2.4f), Inner = Mathf.Clamp01((now - _ringBorn) / 0.25f) * Mathf.Clamp01((_ringTill - now) / 0.35f),
                    }, pole));
                }
            }
            else
            {
                _ringBorn = -99;
                _ringsAt.Clear();
            }
            for (int i = _signsUsed; i < _signs.Count; i++) _signs[i].enabled = false;
            _signsUsed = 0;
        }

        // Where the standard called down at a mark stands: rock may have turned it aside.
        Vector3 PoleOf(Vector3 mark)
        {
            float near = 3;
            var pole = mark;
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Banner) continue;
                float far = (At3(prop.Position) - mark).magnitude;
                if (far < near) (near, pole) = (far, At3(prop.Position));
            }
            return pole;
        }

        // Before every column of horse a pale one with nobody on it goes over its mark, a moment ahead of the first riders.
        int DrawHerald(int men)
        {
            const float Ahead = 0.42f;
            float now = Time.time;
            foreach (var squad in _ghostSquads.Values)
            {
                float left = squad.Lands - now;
                if (!Rides(squad.Kind) || squad.LostAt >= 0 || left < 0.04f || left > Ahead) continue;
                float u = 1 - left / Ahead;
                men = DrawGhost(squad.Middle + squad.Way * ((u - 0.5f) * squad.Deep), SectorOf(new Vec2(squad.Way.x, squad.Way.y)), GhostSoldierArt.Pose.StepA, 0.6f * Mathf.Min(1, u / 0.2f) * Mathf.Min(1, (1 - u) / 0.15f + 0.3f), men, 0, (int)(now / 0.09f) % 2 == 0 ? 4 : 3);
            }
            return men;
        }
    }
}
