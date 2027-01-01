using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The apostle's light and dark (Docs/BossPersonality.md): the shade each stuck feather lies in at all times,
    // turning as the burning lamp moves; the rays a lamp throws, cut short where they meet a feather and going on past
    // the end of its shade; what is left of a shade the moment after, to show what it held off; the great feathers that
    // come down as the marks they fall on; and the faint light behind its back. The rules are World.FallenApostle.Quills.cs. ----
    sealed partial class WorldView
    {
        const int SoftShadeOrder = 34, GreatPlumeOrder = 38, HeldShadeOrder = 19010;
        const float ShadeTurns = 720, ShadeHolds = 0.25f, GreatFalls = 0.42f, GreatShows = 0.08f, GreatLies = 0.14f, GreatGoes = 0.16f;
        const int MostGreatPlumes = 40;

        // For the playtests: shades lying on the floor, rays a feather stopped, great feathers that came down.
        public int ApostleSoftShades { get; private set; }
        public int ApostleRaysStopped { get; private set; }
        public int ApostleGreatPlumes { get; private set; }

        // ---- The shade that is always there ----

        sealed class SoftShade
        {
            public SpriteRenderer Renderer;
            public float Angle, Since;
            public bool Kept;
        }

        readonly Dictionary<int, SoftShade> _softShades = new Dictionary<int, SoftShade>();
        // Feathers whose shade is marked just now: that one is drawn instead.
        readonly List<Vec2> _shadeMarked = new List<Vec2>();

        // One for each lamp that burns.
        void LayShade(ProjectileView quill)
        {
            for (int i = 0; i < _apostleLit.Count; i++) LayShade(quill, _apostleLit[i], quill.Id * 2 + i);
        }

        void LayShade(ProjectileView quill, Vector3 lamp, int key)
        {
            var at = At3(quill.Position);
            var way = at - lamp;
            if (way.magnitude < 0.1f) return;
            float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            if (!_softShades.TryGetValue(key, out var shade))
            {
                shade = _softShades[key] = new SoftShade { Renderer = Renderer(_root.transform, "The shade it stands in", Sprites.Centered("fx/apostlesoftshade", FallenApostleArt.SoftShade), Color.white), Angle = angle, Since = Time.time };
                shade.Renderer.sortingOrder = SoftShadeOrder;
            }
            shade.Kept = true;
            shade.Angle = Settings.ReduceMotion ? angle : Mathf.MoveTowardsAngle(shade.Angle, angle, ShadeTurns * Time.deltaTime);
            float grown = Mathf.Clamp01((Time.time - shade.Since) / 0.25f);
            var along = Quaternion.Euler(0, 0, shade.Angle) * Vector3.right;
            shade.Renderer.enabled = !_shadeMarked.Any(p => Vec2.Distance(p, quill.Position) < 0.3f);
            shade.Renderer.transform.localPosition = at + along * (World.ShadeFrom + World.ShadeLong * grown / 2);
            shade.Renderer.transform.localRotation = Quaternion.Euler(0, 0, shade.Angle);
            shade.Renderer.transform.localScale = new Vector3(World.ShadeLong * grown * Ppu / FallenApostleArt.ShadeLength, World.ShadeWide * Ppu / FallenApostleArt.ShadeTall, 1);
            ApostleSoftShades++;
        }

        void SweepShades()
        {
            foreach (int id in _softShades.Where(s => !s.Value.Kept).Select(s => s.Key).ToList())
            {
                Object.Destroy(_softShades[id].Renderer.gameObject);
                _softShades.Remove(id);
            }
            foreach (var shade in _softShades.Values) shade.Kept = false;
            ApostleSoftShades = 0;
        }

        // The shade the light has just broken on, over the glare of it a moment: here, and here only, it did not fall.
        void HoldShade(HazardState mark)
        {
            var held = Renderer(_root.transform, "A shade that held", Sprites.Centered("fx/apostlesoftshade", FallenApostleArt.SoftShade), Color.white);
            held.transform.localPosition = At3(mark.Position) + At3(mark.Direction) * mark.Size / 2;
            held.transform.localRotation = Quaternion.Euler(0, 0, mark.Direction.Angle * Mathf.Rad2Deg);
            var scale = new Vector3(mark.Size * Ppu / FallenApostleArt.ShadeLength, mark.Width * Ppu / FallenApostleArt.ShadeTall, 1);
            held.transform.localScale = scale;
            held.sortingOrder = HeldShadeOrder;
            _bits.Add(new Bit { Renderer = held, Color = Color.white, Life = ShadeHolds, LateFade = true, Scale = scale });
        }

        // ---- The light let go ----

        // The flame drawing itself in before it is thrown.
        void GatherLight(Vector3 lamp, float seconds)
        {
            var flame = lamp + new Vector3(0, 1.1f, 0);
            AddFlash(flame, 1.1f, Color.white, FlashKind.Vortex);
            Later(seconds * 0.45f, () => AddFlash(flame, 1.4f, GlareGold, FlashKind.Vortex));
            Later(seconds * 0.8f, () => AddFlash(flame, 1, Color.white, FlashKind.Sparkles));
        }

        static readonly Color GlareGold = new Color(1, 0.9f, 0.62f);
        // On a white floor light is told by its colour.
        static readonly Color JudgeGold = new Color(0.86f, 0.6f, 0.16f);

        // Rays over all it shines on, one at every feather in the way: that one breaks on it and goes on past its shade.
        void ThrowRays(Vector3 lamp, Vector3 along, float reach, float degrees, Color? tint = null)
        {
            float facing = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            var quills = new List<Vector3>();
            foreach (var shot in _client.Projectiles())
                if (shot.Look == ShotLook.Quill || shot.Look == ShotLook.WhiteQuill)
                {
                    var at = At3(shot.Position);
                    if ((at - lamp).magnitude > 0.8f && Mathf.Abs(Mathf.DeltaAngle(facing, Mathf.Atan2(at.y - lamp.y, at.x - lamp.x) * Mathf.Rad2Deg)) <= degrees / 2) quills.Add(at);
                }
            int many = Settings.ReduceMotion ? 5 : 9 + Mathf.RoundToInt(degrees / 90);
            var ways = new List<float>();
            for (int i = 0; i < many; i++) ways.Add(facing + degrees * ((i + 0.5f + UnityEngine.Random.Range(-0.25f, 0.25f)) / many - 0.5f));
            foreach (var quill in quills.Take(10)) ways.Add(Mathf.Atan2(quill.y - lamp.y, quill.x - lamp.x) * Mathf.Rad2Deg);
            foreach (float way in ways)
            {
                var toward = Quaternion.Euler(0, 0, way) * Vector3.right;
                var side = new Vector3(-toward.y, toward.x, 0);
                float from = 0.7f;
                foreach (float met in quills.Where(q => Mathf.Abs(Vector3.Dot(q - lamp, side)) < 0.4f).Select(q => Vector3.Dot(q - lamp, toward)).Where(d => d > from && d < reach).OrderBy(d => d))
                {
                    if (met > from + 0.5f) LayRay(lamp, toward, way, from, met - 0.1f, tint ?? Color.white);
                    from = Mathf.Max(from, met + World.ShadeFrom + World.ShadeLong);
                }
                if (reach > from + 0.5f) LayRay(lamp, toward, way, from, reach, tint ?? Color.white);
            }
            foreach (var quill in quills)
            {
                ApostleRaysStopped++;
                var back = (lamp - quill).normalized;
                AddFlash(quill + back * 0.3f + new Vector3(0, 0.4f, 0), 0.6f, Color.white, FlashKind.Impact);
                Chips(quill + back * 0.3f + new Vector3(0, 0.4f, 0), back, FxRamp.Holy, 3, 18, 110);
            }
        }

        const float RayNear = 4.2f;

        void LayRay(Vector3 lamp, Vector3 toward, float degrees, float from, float to, Color tint)
        {
            // Bright by the flame, and faint past it: the edges of the shades have to keep their dark.
            if (from < RayNear && to > RayNear + 0.5f)
            {
                LayRay(lamp, toward, degrees, from, RayNear, tint);
                from = RayNear;
            }
            bool near = to <= RayNear;
            tint = Faded(tint, near ? 0.85f : 0.2f);
            int pixels = Mathf.Clamp(Mathf.RoundToInt((to - from) * Ppu / 32) * 32, 32, 320);
            var ray = Renderer(_root.transform, "A ray of the lamp", Sprites.Centered($"fx/apostleray/{pixels}", () => FallenApostleArt.Ray(pixels)), tint);
            var scale = new Vector3((to - from) * Ppu / pixels, 1, 1);
            ray.transform.localPosition = lamp + toward * ((from + to) / 2);
            ray.transform.localRotation = Quaternion.Euler(0, 0, degrees);
            ray.transform.localScale = scale;
            ray.sortingOrder = 19500;
            _bits.Add(new Bit { Renderer = ray, Color = tint, Life = near ? 0.3f : 0.18f, Thin = true, LateFade = true, Scale = scale });
        }

        // ---- The great feathers ----

        sealed class GreatFeather
        {
            public SpriteRenderer Renderer, Under;
            public Vector3 From, Along;
            public float Length, Wide, Lands, Tilt;
            // Opened out from its root (its own wing), come straight down on its point, or laid from above.
            public bool Opens, Stoops, Broke;
        }

        readonly List<GreatFeather> _greatPlumes = new List<GreatFeather>();

        void DropGreatPlume(HazardState mark, bool opens)
        {
            if (_greatPlumes.Count >= MostGreatPlumes) return;
            bool stoops = mark.Shape != HazardShape.Line;
            float length = stoops ? Mathf.Clamp(mark.Size * 1.5f, 3, 7) : mark.Size, wide = stoops ? length * 0.36f : mark.Width;
            int pixels = Mathf.RoundToInt(length * Ppu / 8) * 8, across = Mathf.RoundToInt(wide * (stoops ? 1 : GreatNarrow) * Ppu) | 1;
            var sprite = Sprites.Centered($"fx/apostlegreatplume/{pixels}/{across}", () => FallenApostleArt.GreatPlume(pixels, across));
            var feather = new GreatFeather
            {
                Renderer = Renderer(_root.transform, "Great feather", sprite, Color.white), Under = Renderer(_root.transform, "Great feather's shadow", sprite, Color.clear),
                From = At3(mark.Position), Along = stoops ? Vector3.down : At3(mark.Direction), Length = length, Wide = wide, Opens = opens, Stoops = stoops,
                Lands = Time.time + mark.TicksLeft / (float)World.TicksPerSecond, Tilt = mark.Id % 2 == 0 ? 20 : -20,
            };
            feather.Renderer.enabled = false;
            feather.Under.sortingOrder = GreatPlumeOrder - 1;
            _greatPlumes.Add(feather);
            ApostleGreatPlumes++;
        }

        // Narrower than the road it falls on, so that the floor shows at both its sides.
        const float GreatNarrow = 0.7f;

        // Thinner where it comes down over the player.
        float OverSelf(GreatFeather one)
        {
            if (_self == null || one.Stoops) return 1;
            var off = _self.Position - one.From;
            float along = Mathf.Clamp(Vector3.Dot(off, one.Along), 0, one.Length);
            return Mathf.Lerp(0.5f, 1, Mathf.Clamp01(((off - one.Along * along).magnitude - 0.6f) / 1.2f));
        }

        void UpdateGreatPlumes()
        {
            for (int i = _greatPlumes.Count - 1; i >= 0; i--)
            {
                var one = _greatPlumes[i];
                float left = one.Lands - Time.time, u = Mathf.Clamp01(1 - left / GreatFalls);
                float turn = Mathf.Atan2(one.Along.y, one.Along.x) * Mathf.Rad2Deg;
                var middle = one.Stoops ? one.From : one.From + one.Along * one.Length / 2;
                one.Renderer.enabled = true;
                if (left > 0)
                {
                    float fallen = u * u;
                    one.Renderer.sortingOrder = 19400;
                    if (one.Opens)
                    {
                        // Out of the lamp it hangs over, longer and longer, still a little above the floor.
                        float open = 1 - (1 - u) * (1 - u);
                        one.Renderer.transform.localPosition = one.From + one.Along * (one.Length * open / 2) + new Vector3(0, 1.6f * (1 - fallen), 0);
                        one.Renderer.transform.localScale = new Vector3(Mathf.Max(0.05f, open), 0.45f + 0.55f * open, 1);
                        one.Renderer.transform.localRotation = Quaternion.Euler(0, 0, turn);
                    }
                    else
                    {
                        one.Renderer.transform.localPosition = middle + new Vector3(0, (one.Stoops ? one.Length * 0.45f : 0) + (one.Stoops ? 7 : 3.2f) * (1 - fallen), 0);
                        one.Renderer.transform.localRotation = Quaternion.Euler(0, 0, turn + (one.Stoops || Settings.ReduceMotion ? 0 : one.Tilt * (1 - u)));
                        one.Renderer.transform.localScale = Vector3.one;
                    }
                    one.Renderer.color = Faded(Color.white, Mathf.Clamp01(u * 4) * OverSelf(one));
                    // Its shadow, where it will lie, closing in under it.
                    one.Under.transform.localPosition = middle;
                    one.Under.transform.localRotation = Quaternion.Euler(0, 0, one.Stoops ? 0 : turn);
                    one.Under.transform.localScale = one.Stoops ? new Vector3(0.6f * u, 0.7f * u, 1) : new Vector3(0.5f + 0.5f * u, 0.4f + 0.6f * u, 1);
                    one.Under.color = new Color(0, 0, 0, 0.4f * u);
                    continue;
                }
                float lain = -left;
                if (!one.Broke)
                {
                    one.Broke = true;
                    one.Under.enabled = false;
                    one.Renderer.transform.localScale = Vector3.one;
                    one.Renderer.transform.localRotation = Quaternion.Euler(0, 0, turn);
                    one.Renderer.transform.localPosition = one.Stoops ? middle + new Vector3(0, one.Length * 0.3f, 0) : middle;
                    one.Renderer.sortingOrder = 19400;
                    // One on its point bursts at once: nothing of it may be left standing.
                    if (one.Stoops) Molt(middle + new Vector3(0, 0.8f, 0), 3, 2, false);
                    else
                        Later(GreatLies, () =>
                        {
                            // Its shaft is left in the floor a moment, and hardly a feather.
                            SpendQuill(one.From, one.From + one.Along * one.Length, 0.7f, 0.45f, 0.75f);
                            Molt(one.From + one.Along * one.Length * 0.7f, 1, 0.9f, false);
                        });
                }
                // Over the burst it lands in for a moment, so it is a feather that is seen to land; then under everyone's feet.
                if (!one.Stoops && lain > GreatShows) one.Renderer.sortingOrder = GreatPlumeOrder;
                float gone = one.Stoops ? lain / 0.1f : (lain - GreatLies) / GreatGoes;
                one.Renderer.color = Faded(Color.white, (1 - Mathf.Clamp01(gone)) * (lain < GreatShows ? OverSelf(one) : 1));
                if (gone < 1) continue;
                Object.Destroy(one.Renderer.gameObject);
                Object.Destroy(one.Under.gameObject);
                _greatPlumes.RemoveAt(i);
            }
        }

        // ---- The light behind its back ----

        SpriteRenderer _apostleNimbus;
        float _nimbusLit;
        int _nimbusDrawn;

        void DrawNimbus(Body body, bool on, bool aiming)
        {
            if (_apostleNimbus == null) _apostleNimbus = Renderer(_root.transform, "What is left of its light", null, Color.clear);
            _apostleNimbus.enabled = on;
            _nimbusDrawn = Time.frameCount;
            if (!on) return;
            _nimbusLit = Mathf.MoveTowards(_nimbusLit, aiming ? 0.95f : body.BossPhase >= 3 ? 0.55f : 0.4f, 3 * Time.deltaTime);
            int step = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * (aiming ? 9 : 3)) % 3;
            _apostleNimbus.sprite = Sprites.Centered($"fx/apostlenimbus/{step}", () => FallenApostleArt.Nimbus(step));
            _apostleNimbus.transform.localPosition = body.Position + _apostleHead;
            _apostleNimbus.transform.localScale = Vector3.one * (aiming ? 1.15f : 1);
            _apostleNimbus.sortingOrder = body.Shape.sortingOrder - 1;
            _apostleNimbus.color = Faded(Color.white, _nimbusLit * body.Shape.color.a);
        }
    }
}
