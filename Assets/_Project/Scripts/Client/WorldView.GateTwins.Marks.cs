using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What is the gate twins' alone (Docs/BossRework.md 4.2): the brand a player bears, seen over the head and round
    // the feet; its bursting; which colour each mark is; the lances that hang before they fly; and what stands up out of
    // the floor where a blow falls (ice in blades, fire in plumes, the leaves of the black door). The rimed and burning
    // floor is drawn with the marshal's rot (WorldView.PlagueMarshal.Rot.cs DrawRot), the pictures are
    // GateTwinsArt.Marks.cs. ----
    sealed partial class WorldView
    {
        sealed class BrandLook
        {
            public BrandKind Kind;
            public float Since, Seen;
            public SpriteRenderer Sign, Ring;
        }

        readonly Dictionary<int, BrandLook> _brands = new Dictionary<int, BrandLook>();
        static readonly List<int> _brandsGone = new List<int>();
        readonly HashSet<int> _twinTold = new HashSet<int>();
        readonly Dictionary<int, float> _twinSlides = new Dictionary<int, float>();
        int _brandTaught, _vowTaught;
        const int BrandTeachings = 2;

        // For the playtests: players shown bearing a brand and what the player bears, brands burst so far, tiles of the
        // two colours, and pieces of ice, fire and door stood up so far.
        public int BrandsShown { get; private set; }
        public BrandKind BrandWorn { get; private set; }
        public int BrandBursts { get; private set; }
        public int FrostTiles { get; private set; }
        public int EmberTiles { get; private set; }
        public int TwinPiecesStood { get; private set; }

        void WatchBrands()
        {
            int shown = 0;
            var mine = BrandKind.None;
            foreach (var (id, kind) in _client.Brands())
            {
                var body = Find(id);
                if (body == null) continue;
                shown++;
                if (body == _self) mine = kind;
                if (!_brands.TryGetValue(id, out var look)) _brands[id] = look = new BrandLook();
                look.Seen = Time.time;
                if (look.Kind != kind)
                {
                    look.Kind = kind;
                    look.Since = Time.time;
                    BrandTaken(body, kind);
                }
                DrawBrand(body, look, id);
            }
            BrandsShown = shown;
            BrandWorn = mine;
            _brandsGone.Clear();
            foreach (var pair in _brands)
            {
                var look = pair.Value;
                if (look.Seen >= Time.time) continue;
                // Gone: put out or burst. A last glint where the sign was.
                if (look.Sign != null)
                {
                    if (Find(pair.Key) is Body bore) AddFlash(bore.Position + new Vector3(0, 1.4f, 0), 0.5f, TwinBright(look.Kind == BrandKind.Fire), FlashKind.Sparkles);
                    Object.Destroy(look.Sign.gameObject);
                    Object.Destroy(look.Ring.gameObject);
                }
                _brandsGone.Add(pair.Key);
            }
            foreach (int id in _brandsGone) _brands.Remove(id);
        }

        void BrandTaken(Body body, BrandKind kind)
        {
            bool ember = kind == BrandKind.Fire;
            AddFlash(body.Position + new Vector3(0, 0.6f, 0), 1.1f, TwinColor(ember), FlashKind.Ring);
            Chips(body.Position + new Vector3(0, 0.8f, 0), Vector3.up, TwinRamp(ember), 6, 16, 360);
            if (body != _self) return;
            Hear(Sound.GateBrand, body.Position, 0.8f);
            if (_vowOn || _brandTaught >= BrandTeachings) return;
            _brandTaught++;
            ShowBanner(ember ? "불꽃 표식! 불에 또 맞으면 터진다. 서리 바닥을 밟아 꺼라" : "눈꽃 표식! 얼음에 또 맞으면 터진다. 잿불 바닥을 밟아 녹여라");
        }

        bool _vowOn;

        void DrawBrand(Body body, BrandLook look, int id)
        {
            bool ember = look.Kind == BrandKind.Fire;
            if (look.Sign == null)
            {
                look.Sign = Renderer(_root.transform, "Brand", null, Color.white);
                look.Ring = Renderer(_root.transform, "Brand ring", null, Color.white);
            }
            float age = Time.time - look.Since, left = _vowOn ? 1 : 1 - age / World.BrandSeconds;
            // It beats in its last two seconds; new, it drops onto the head.
            bool faint = left * World.BrandSeconds < 2 && Mathf.FloorToInt(Time.time * 8) % 2 == 0;
            int frame = Mathf.FloorToInt(Time.time * 6 + id) % GateTwinsArt.BrandFrames;
            float drop = Mathf.Clamp01(1 - age / 0.18f);
            var feet = body.Position;
            look.Sign.sprite = Sprites.Centered($"fx/brand/{ember}/{frame}", () => GateTwinsArt.BrandSign(ember, frame));
            look.Sign.transform.localPosition = feet + new Vector3(0, body.Top + body.Feet + 0.75f + 0.8f * drop + 0.06f * Mathf.Sin(Time.time * 5), 0);
            look.Sign.sortingOrder = 18980;
            look.Sign.color = new Color(1, 1, 1, faint ? 0.35f : 1);
            int step = Mathf.Clamp(Mathf.CeilToInt(left * GateTwinsArt.BrandRingSteps), 1, GateTwinsArt.BrandRingSteps);
            look.Ring.sprite = Sprites.Centered($"fx/brandring/{ember}/{step}/{frame}", () => GateTwinsArt.BrandRing(ember, step, frame));
            look.Ring.transform.localPosition = feet + new Vector3(0, 0.05f, 0);
            look.Ring.sortingOrder = 44;
            look.Ring.color = new Color(1, 1, 1, faint ? 0.4f : 0.9f);
        }

        // A brand bursting on the one who bore it: everything within its reach is caught.
        void BrandBursting(SimEvent e)
        {
            bool ember = e.Direction.X > 0;
            var at = new Vector3(e.Position.X, e.Position.Y, 0);
            BrandBursts++;
            Explode(at, World.BrandReach, TwinRamp(ember), big: true);
            Shockwave(at, World.BrandReach, TwinBright(ember), bold: true);
            const int round = 7;
            for (int i = 0; i < round; i++)
            {
                float angle = i * 2 * Mathf.PI / round;
                StandShard(at + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f, 0) * (World.BrandReach * 0.62f), ember, Time.time + 0.02f * i, i);
            }
            Chips(at + new Vector3(0, 0.8f, 0), Vector3.up, TwinRamp(ember), 14, 36, 360);
            Hear(Sound.GateBrandBurst, at, 1);
            bool own = e.Source == _client.PlayerId;
            _floating.Add(new Floating { Position = at + new Vector3(0, 2.2f, 0), Text = ember ? "불꽃 표식 폭발!" : "눈꽃 표식 폭발!", Color = TwinBright(ember), Big = own });
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, own ? 0.35f : 0.18f);
            if (own) ScreenFlash(Faded(TwinColor(ember), 0.28f), 0.2f);
        }

        // ---- What stands up ----

        const float StandSeconds = 0.62f, LeafSeconds = 1.1f, StandInSight = 17;

        // A blade of ice or a plume of fire at a place, from a moment on. (Out of sight, none.)
        void StandShard(Vector3 at, bool ember, float born, int variant)
        {
            if (Vector3.Distance(at, _self.Position) > StandInSight || Buried(at)) return;
            int kind = (variant & 0x7FFFFFFF) % GateTwinsArt.BladeVariants;
            var fx = Plague(born, StandSeconds, 0.12f, age =>
            {
                int step = Mathf.Min(GateTwinsArt.BladeSteps - 1, Mathf.FloorToInt(age / StandSeconds * GateTwinsArt.BladeSteps));
                return ember ? Sprites.Get($"fx/twinplume/{kind}/{step}", () => GateTwinsArt.Plume(kind, step), new Vector2(0.5f, 0.06f))
                    : Sprites.Get($"fx/twinblade/{kind}/{step}", () => GateTwinsArt.Blade(kind, step), new Vector2(0.5f, 0.06f));
            }, _ => at);
            if (fx != null) TwinPiecesStood++;
        }

        bool Buried(Vector3 at)
        {
            int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
            return !_client.Map.InBounds(x, y) || _client.Map.IsSolid(x, y);
        }

        // A leaf of the black door slamming up out of the floor, its sign alight.
        void StandLeaf(Vector3 at, bool ember, float born)
        {
            if (Vector3.Distance(at, _self.Position) > StandInSight || Buried(at)) return;
            var fx = Plague(born, LeafSeconds, 0.1f, age =>
            {
                int rise = Mathf.Min(GateTwinsArt.LeafSteps, Mathf.CeilToInt(age / 0.1f * GateTwinsArt.LeafSteps));
                int crack = Mathf.Clamp(Mathf.FloorToInt((age - 0.62f) / 0.4f * GateTwinsArt.LeafSteps), 0, GateTwinsArt.LeafSteps);
                return Sprites.Get($"fx/doorleaf/{ember}/{rise}/{crack}", () => GateTwinsArt.DoorLeaf(ember, rise, crack), new Vector2(0.5f, 0.04f));
            }, _ => at);
            if (fx != null) TwinPiecesStood++;
        }

        // Blades or plumes over the shape a blow took: a cone swept from one edge to the other the way the sword goes, a
        // line run along from where it starts, a ring all the way round, a circle round its edge.
        void StandOver(HazardState hazard, bool ember)
        {
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var way = hazard.Direction;
            var along = new Vector3(way.X, way.Y, 0);
            var side = new Vector3(-way.Y, way.X, 0);
            float now = Time.time;
            int seed = hazard.Id * 7;
            switch (hazard.Shape)
            {
                case HazardShape.Cone:
                {
                    float half = hazard.Width / 2 * Mathf.Deg2Rad, reach = Mathf.Min(hazard.Size, 11);
                    for (int ring = 0; ring < 3; ring++)
                    {
                        float far = reach * (0.3f + 0.28f * ring);
                        int count = Mathf.Clamp(Mathf.RoundToInt(2 * half * far / 2.6f), 2, 9);
                        for (int i = 0; i < count; i++)
                        {
                            float u = (i + 0.5f) / count, angle = Mathf.Lerp(-half, half, u);
                            StandShard(at + (along * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * far, ember, now + 0.16f * (ember ? 1 - u : u) + 0.03f * ring, seed + ring * 5 + i);
                        }
                    }
                    break;
                }
                case HazardShape.Line:
                {
                    int k = 0;
                    for (float d = 1.2f; d < hazard.Size; d += 2.1f, k++)
                        StandShard(at + along * d + side * ((k % 2 == 0 ? 0.28f : -0.28f) * hazard.Width), ember, now + 0.006f * d, seed + k);
                    break;
                }
                case HazardShape.Ring:
                {
                    float far = hazard.Size > 11 ? hazard.Width + 1.2f : (hazard.Size + hazard.Width) / 2;
                    int count = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * far / 2.4f), 6, 20);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = (i + 0.5f * (hazard.Id & 1)) * 2 * Mathf.PI / count;
                        StandShard(at + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * far, ember, now + 0.02f * (i % 3), seed + i);
                    }
                    break;
                }
                default:
                {
                    StandShard(at, ember, now, seed);
                    int count = Mathf.Clamp(Mathf.RoundToInt(hazard.Size * 2), 3, 9);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = (i + 0.3f) * 2 * Mathf.PI / count;
                        StandShard(at + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (hazard.Size * 0.62f), ember, now + 0.03f + 0.02f * (i % 2), seed + i + 1);
                    }
                    break;
                }
            }
        }

        // ---- The marks as they are laid ----

        void WatchTwinMarks()
        {
            _vowOn = false;
            if (_bossInView == null || !IsGateTwin(_bossInView.Id))
            {
                _twinTold.Clear();
                _glassMarks.Clear();
                return;
            }
            foreach (var body in _client.Others())
                if (body.Boss != null && IsGateTwin(body.Boss.Id) && body.BossAttack?.Id == World.DoorVow && (body.BossState == BossState.Telegraph || body.BossState == BossState.Recover)) _vowOn = true;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var beat = BeatOf(hazard);
                var (boss, attack) = BlowOf(hazard);
                if (!IsGateTwin(boss)) continue;
                _marshalMarks[hazard.Id] = hazard.Position;
                if (attack == World.DoorVow) _vowOn = true;
                if (beat == null || !_twinTold.Add(hazard.Id)) continue;
                float lands = Time.time + beat.Tell * (1 - view.Progress);
                SeekLikeness(hazard, IsEmber(boss), lands);
                if (_client.Others().Any(o => o.Boss?.Id == FrostId && o.BossAttack?.Id == "ice_shard")) GlintMirrors(hazard, IsEmber(boss));
                TwinWarned(hazard, attack, IsEmber(boss), lands);
            }
            if (!_vowOn) _vowBegun = false;
            else if (!_vowBegun)
            {
                _vowBegun = true;
                if (_vowTaught++ < BrandTeachings) ShowBanner("표식과 반대 색 빛줄기에 서라. 문이 닫힐 때마다 색이 바뀐다");
            }
            if (_twinTold.Count > 400) _twinTold.RemoveWhere(id => !_marshalMarks.ContainsKey(id));
        }

        bool _vowBegun;

        void TwinWarned(HazardState hazard, string attack, bool ember, float lands)
        {
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            float left = Mathf.Max(0.05f, lands - Time.time);
            if (attack == "ice_lance")
            {
                // It hangs over the sword's side, drawn back as its moment comes, then is gone down its line.
                float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                var from = at + new Vector3(0, 1.1f, 0) + along * 2.2f;
                const float flight = 0.16f;
                int phase = hazard.Id;
                var lance = Plague(Time.time, left + flight, 0.03f, age => Sprites.Centered($"fx/icelance/{Mathf.FloorToInt(age * 12 + phase) % 4}", () => GateTwinsArt.Lance(Mathf.FloorToInt(age * 12 + phase) % 4)),
                    age => age < left ? from - along * (0.9f * Mathf.Clamp01(age / left)) + new Vector3(0, 0.08f * Mathf.Sin(age * 9 + phase), 0) : from + along * ((age - left) / flight * hazard.Size * 0.8f));
                if (lance == null) return;
                lance.Order = 18970;
                lance.Mark = hazard.Id;
                lance.Lands = lands;
                lance.Renderer.transform.localRotation = Quaternion.Euler(0, 0, angle);
                return;
            }
            // The large ones bear their sign, so it is read which of the two each is: where to stand by it is the fight.
            bool halves = attack == World.TwinHalves || attack == World.DoorVow && hazard.Shape == HazardShape.Cone;
            if (!halves && hazard.Shape != HazardShape.Ring && hazard.Shape != HazardShape.Cone) return;
            if (hazard.Shape == HazardShape.Ring) return;
            foreach (float far in halves ? new[] { 5f, 9f } : new[] { 5f })
            {
                var spot = at + along * far;
                var sign = Plague(Time.time, left, 0.08f, age => Sprites.Centered($"fx/twinseal/{ember}/{Mathf.FloorToInt(age * 6) % 4}", () => GateTwinsArt.FloorSeal(ember, Mathf.FloorToInt(age * 6) % 4)), _ => spot);
                if (sign == null) return;
                sign.Order = 46;
                sign.Mark = hazard.Id;
                sign.Lands = lands;
            }
        }

        // ---- The slide: whatever it is doing, a body that goes this fast leaves its shape behind ----

        const float TwinSlideSpeed = 9;

        bool TwinSliding(Body body)
        {
            float speed = Time.deltaTime > 0 ? Vector3.Distance(body.Position, body.LastPosition) / Time.deltaTime : 0;
            if (speed > TwinSlideSpeed && speed < 200) _twinSlides[body.EntityId] = Time.time + 0.1f;
            return _twinSlides.TryGetValue(body.EntityId, out float until) && Time.time < until;
        }
    }
}
