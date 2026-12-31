using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The black knight's two finishers (Docs/Bosses.md, Docs/BossUltimate.md 5; what every finisher's place does alike
    // is WorldView.Ultimate.cs, the rules World.BlackKnight.Ultimates.cs). Both are the floor itself: in the leap it is
    // broken stone over a red deep that he splits further with each landing until it falls; in the judgement it is six
    // plates of iron that turn over. ----
    sealed partial class WorldView
    {
        const string KnightLeapId = "leap", KnightDoomId = "judgement";
        // Half his hall across and along (its long way is up the picture).
        const float KnightHalfWide = 6, KnightHalfLong = 14;

        KnightDeep _knightDeep;
        KnightIron _knightIron;

        partial void BlackKnightUltimates(UltimateBook book)
        {
            book.Add(_knightDeep = new KnightDeep(this));
            book.Add(_knightIron = new KnightIron(this));
        }

        // How his judgement starts: he crouches, and is over in the middle of the hall when Core has him there.
        bool KnightTakesPlace(Body body, float since, ref KnightPose pose, ref int frame)
        {
            if (body.BossAttack?.Id != KnightDoomId || body.BossState != BossState.Telegraph || since > World.KnightTakesPlace) return false;
            float leaves = World.KnightTakesPlace - World.KnightAloft;
            if (since < leaves)
            {
                pose = KnightPose.Crouch;
                frame = Mathf.Clamp(Mathf.FloorToInt(since / leaves * KnightArt.FramesOf(pose)), 0, KnightArt.FramesOf(pose) - 1);
                return true;
            }
            // He comes down hammer first, so the hammer is in the floor a moment before it goes up for the first of the row.
            float down = body.BossSince + World.KnightTakesPlace;
            if (!_knightStrokes.Exists(s => s.Cause < 0 && Mathf.Abs(s.Lands - down) < 0.5f))
            {
                _knightStrokes.Add(new KnightStroke(-1, 0, Time.time, down, KnightPose.Pound, Vec2.Zero));
                _knightStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
            }
            KnightArt.AloftFrame((since - leaves) / World.KnightAloft, out pose, out frame);
            return true;
        }

        bool KnightUltimateLanded(HazardState hazard, BossBeat beat, bool once, BossContext context)
        {
            switch (SceneOf(hazard))
            {
                case KnightDeep deep:
                    deep.Falls(hazard, beat, once, context);
                    return true;
                case KnightIron iron:
                    iron.Falls(hazard, beat, once, context);
                    return true;
                default:
                    return false;
            }
        }

        // A blow of one of them, felt: held an instant and shaken.
        void KnightJolt(float stop, float shake)
        {
            if (!Settings.ScreenShake) return;
            if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            _shake = Mathf.Max(_shake, shake);
        }

        // The burst of one of their blows. The mark a blow leaves is of his hall's stone, and lies over the floor these two
        // lay down: here the floor itself keeps what was done to it, so there is none.
        void KnightBurst(HazardState hazard, FxRamp ramp, float strength, bool chunks = true)
        {
            BlastLanded(hazard, ramp, sparks: false, chunks: chunks, light: false, wave: false);
            _blasts[_blasts.Count - 1].Strength = strength;
            Free(_scars[_scars.Count - 1].Layer);
            _scars.RemoveAt(_scars.Count - 1);
        }

        UltimateScene _knightPlace;

        // Once a frame. Beaten in the middle of one, it goes at once: left to itself the place is put out, and a moment
        // later comes back to fade.
        void KnightPlacesGo()
        {
            if (_bossInView == null)
            {
                _knightPlace?.End(false);
                _knightPlace = null;
                return;
            }
            _knightPlace = null;
            foreach (var scene in Ultimates) if (scene.Boss == KnightId && scene.Shown > 0) _knightPlace = scene;
        }

        abstract class KnightPlace : UltimateScene
        {
            protected static readonly float Px = 1f / Sprites.PixelsPerUnit;
            protected KnightPlace(WorldView view, string attack) : base(view, KnightId, attack) { }

            // What was left on his hall's floor goes as this one comes over it.
            protected void Sweep()
            {
                foreach (var scar in View._scars) scar.Life = Mathf.Min(scar.Life, scar.Age + 0.35f);
            }

            // All that is beyond his long hall, over whatever stands there.
            protected void Beyond(string name, Color color, float wide, float high)
            {
                foreach (int way in new[] { 1, -1 })
                {
                    Piece(name, () => Shapes.Square, new Vector3(way * (wide + 25), 0, 0), RoundOrder, tint: color, scale: new Vector3(50, 90, 1));
                    Piece(name, () => Shapes.Square, new Vector3(0, way * (high + 20), 0), RoundOrder, tint: color, scale: new Vector3(2 * wide, 40, 1));
                }
            }

            protected SpriteRenderer Sheet(string name, Sprite sprite, int order)
            {
                var renderer = Renderer(View._root.transform, name, sprite, Color.clear);
                renderer.sortingOrder = order;
                return renderer;
            }

            // With him gone Moves is not called again once the place is out: what it draws is out a little before that.
            protected bool Alone => View._bossInView == null;
            protected float Left(float strength) => Alone ? Mathf.Clamp01((strength - 0.15f) / 0.85f) : strength;

            // How much there still is of what the end leaves: it outlasts the place by a moment, so that the end is seen.
            protected float Stays(float strength, float fell, float whole, float goes) =>
                fell < 0 || Alone ? strength : 1 - Mathf.Clamp01((Time.time - fell - whole) / goes);

            protected static bool Named(BossBeat beat, string name) => beat.Id.StartsWith(name, System.StringComparison.Ordinal);
            protected static float Eased(float u) => 1 - (1 - Mathf.Clamp01(u)) * (1 - Mathf.Clamp01(u));
            protected static float Seconds(HazardState hazard) => hazard.Duration / (float)World.TicksPerSecond;
        }

        // The leap: his hall broken open to the deep under it. Five knots where the splits meet: the one nearest to me
        // wakes, for that is the one he will come down on. Each knot he strikes stays burning and so does every split that
        // ran from it, and at the end the floor round each of them drops out of the picture.
        sealed class KnightDeep : KnightPlace
        {
            const float KnotApart = 0.36f, KnotAside = 0.4f, RiftTiles = KnightDeepArt.RiftLong / 16f, PitStays = 0.9f, PitGoes = 0.6f;

            sealed class Rift
            {
                public SpriteRenderer Renderer;
                public float Comes;
            }

            readonly List<Rift> _rifts = new List<Rift>();
            readonly List<int> _led = new List<int>();
            readonly HashSet<int> _marks = new HashSet<int>();
            readonly float[] _struck = new float[World.KnightKnots];
            SpriteRenderer[] _knots, _pits;
            float _fell = -100, _torn = -100;
            int _next = -1;

            public KnightDeep(WorldView view) : base(view, KnightLeapId) { }

            public override Color Edge => new Color(0.9f, 0.3f, 0.22f);
            public override bool Last(BossBeat beat) => Named(beat, "fall");
            public override bool Own(BossBeat beat) => true;

            // Its letters fall one after another into the slab.
            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "knightdeep", Style = LetterStyle.Heavy, MarginX = 22, MarginY = 20, Picture = KnightDeepArt.Name, Comes = new[] { 0, 0.08f, 0.16f, 0.24f, 0.32f, 0.4f, 0.5f },
                Back = new Color(0.11f, 0.09f, 0.11f, 0.95f), Line = new Color(0.86f, 0.22f, 0.14f), Streak = new Color(1f, 0.4f, 0.2f, 0.16f), StreakToo = new Color(0.6f, 0.56f, 0.62f, 0.12f),
                High = 0.34f, Drift = 0, Sounds = Sound.KnightCrack, SoundsAt = 1,
            };

            Vector3 Knot(int k) => new Vector3(k % 2 == 0 ? -KnightHalfWide * KnotAside : KnightHalfWide * KnotAside, (k - World.KnightKnots / 2) * KnightHalfLong * KnotApart, 0);

            int KnotAt(Vector3 at)
            {
                int best = 0;
                for (int k = 1; k < World.KnightKnots; k++) if ((Middle + Knot(k) - at).sqrMagnitude < (Middle + Knot(best) - at).sqrMagnitude) best = k;
                return best;
            }

            static Sprite KnotOf(int struck) => Sprites.Centered($"fx/knightdeep/knot{struck}", () => KnightDeepArt.Knot(struck));
            static Sprite RiftOf(int which) => Sprites.Centered($"fx/knightdeep/rift{which}", () => KnightDeepArt.Rift(which));
            static Sprite SlabOf(int which) => Sprites.Centered($"fx/knightdeep/slab{which}", () => KnightDeepArt.Slab(which));
            Sprite PitOf(int k) => Sprites.Centered($"fx/knightdeep/pit{k}", () => KnightDeepArt.Pit(Knot(k).x * 16, -Knot(k).y * 16, 7 * 16));

            protected override void Plan()
            {
                for (int y = 0; y < KnightDeepArt.Along; y++)
                    for (int x = 0; x < KnightDeepArt.Across; x++)
                    {
                        int cx = x, cy = y;
                        Piece("Deep ground", () => Sprites.Centered($"fx/knightdeep/{cx}{cy}", () => KnightDeepArt.Chunk(cx, cy)),
                            new Vector3((cx - 0.5f) * ChunkTiles, (1.5f - cy) * ChunkTiles, 0), GroundOrder);
                    }
                Beyond("Deep dark", Tint(KnightDeepArt.VoidColor, 1), ChunkTiles, 2 * ChunkTiles);
                for (int s = 0; s < 2; s++) { int struck = s; Ready(() => KnotOf(struck)); }
                for (int r = 0; r < 4; r++) { int which = r; Ready(() => RiftOf(which)); }
                for (int r = 0; r < KnightDeepArt.Slabs; r++) { int which = r; Ready(() => SlabOf(which)); }
                for (int k = 0; k < World.KnightKnots; k++) { int which = k; Ready(() => PitOf(which)); }
            }

            protected override void Begins()
            {
                Sweep();
                Clear();
            }

            void Clear()
            {
                foreach (var rift in _rifts) Object.Destroy(rift.Renderer.gameObject);
                _rifts.Clear();
                _led.Clear();
                _marks.Clear();
                _fell = -100;
                for (int k = 0; k < _struck.Length; k++) _struck[k] = -1;
                if (_pits != null) foreach (var pit in _pits) pit.enabled = false;
            }

            // A split torn open from one end of the hall to the other, running out from its middle.
            void Tear(HazardState hazard)
            {
                var from = At3(hazard.Position);
                var along = At3(hazard.Direction);
                float middle = hazard.Size / 2;
                for (float d = RiftTiles / 2; d < hazard.Size; d += RiftTiles)
                {
                    var at = from + along * d;
                    var off = at - Middle;
                    if (Mathf.Abs(off.x) > KnightHalfWide + 0.4f || Mathf.Abs(off.y) > KnightHalfLong + 0.4f) continue;
                    var sheet = Sheet("Rift", RiftOf(UnityEngine.Random.Range(0, 4)), 31);
                    sheet.transform.localPosition = at;
                    sheet.transform.localRotation = Quaternion.Euler(0, 0, hazard.Direction.Angle * Mathf.Rad2Deg);
                    sheet.flipX = UnityEngine.Random.value < 0.5f;
                    _rifts.Add(new Rift { Renderer = sheet, Comes = Time.time + 0.012f * Mathf.Abs(d - middle) });
                }
            }

            public void Falls(HazardState hazard, BossBeat beat, bool once, BossContext c)
            {
                var at = At3(hazard.Position);
                var along = At3(hazard.Direction);
                if (Named(beat, "knot"))
                {
                    // Down with all his weight: the whole of the mark breaks.
                    View.KnightBurst(hazard, FxRamp.Blood, 0.4f, chunks: false);
                    View.HammerIn(at, Vector3.down, 1.7f);
                    View.Cracks(at, hazard.Size, 9);
                    c.Count = BossEffects.KnightKnotLook;
                    c.Ramp = FxRamp.Blood;
                    View.AddBossFx(BossFx.KnightPound, at, c);
                    View.RaiseRing(hazard, KnightArt.StoneGap.Red);
                    View._knightRims.Add((hazard, Time.time));
                    _struck[KnotAt(at)] = Time.time;
                    View.Shockwave(at, hazard.Size, new Color(1f, 0.45f, 0.28f, 0.7f), true);
                    View.KnightJolt(0.1f, Named(beat, "knot3") ? 0.62f : 0.5f);
                    return;
                }
                if (Named(beat, "seam"))
                {
                    View.KnightBurst(hazard, FxRamp.Blood, 0.4f, chunks: false);
                    View.AddBossFx(BossFx.KnightRide, at, c);
                    _torn = Time.time;
                    Tear(hazard);
                    for (float d = 1.5f; d < hazard.Size; d += 3) if (Inside(at + along * d)) View.Chips(at + along * d, Vector3.up, FxRamp.Smoke, 2, 16, 110);
                    if (!once) return;
                    View.KnightJolt(0.06f, Named(beat, "seam3") ? 0.45f : 0.36f);
                    View.Hear(Sound.KnightCrack, Middle);
                    return;
                }
                if (Named(beat, "shard"))
                {
                    View.KnightBurst(hazard, FxRamp.Smoke, 0.35f, chunks: false);
                    c.Count = BossEffects.KnightNailLook;
                    c.Ramp = FxRamp.Smoke;
                    View.AddBossFx(BossFx.KnightPound, at, c);
                    View.Chips(at, Vector3.up, FxRamp.Smoke, 7, 22, 150);
                    if (once) View.KnightJolt(0.03f, 0.2f);
                    if (once) View.Hear(Sound.Thump, at, 0.8f);
                    return;
                }
                if (!Inside(at))
                {
                    // Outside the way in: the same blow, but the pits are the hall's.
                    View.KnightBurst(hazard, FxRamp.Blood, 0.4f);
                    View.Cracks(at, hazard.Size, 7);
                    return;
                }
                // The floor gone round one of the knots he was led to.
                int knot = KnotAt(at);
                Pits();
                _pits[knot].enabled = true;
                _fell = Time.time;
                if (!Settings.ReduceMotion)
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i * 2.4f, r = hazard.Size * Mathf.Sqrt((i + 1.5f) / 12);
                        var from = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * r;
                        if (Inside(from)) _drops.Add(new Drop { Renderer = Sheet("Slab", SlabOf(i % KnightDeepArt.Slabs), 38), At = from, Comes = Time.time + UnityEngine.Random.Range(0, 0.22f), Spin = UnityEngine.Random.Range(-70f, 70f) });
                    }
                View.Chips(at, Vector3.up, FxRamp.Blood, 8, 30, 170);
                if (!once) return;
                View.Shockwave(at, hazard.Size, new Color(1f, 0.5f, 0.3f, 0.9f), true);
                View.KnightJolt(0.16f, 0.9f);
                View.Hear(Sound.KnightFault, at);
                View.Hear(Sound.Boom, at);
            }

            // The knot that is awake now, and which of his landings it would be.
            public bool Nears(out Vector3 at, out int number)
            {
                bool any = Shown > 0 && Runs && _next >= 0;
                (at, number) = (any ? Middle + Knot(_next) : Vector3.zero, _led.Count + 1);
                return any;
            }

            public bool Inside(Vector3 at) => Mathf.Abs(at.x - Middle.x) < KnightHalfWide && Mathf.Abs(at.y - Middle.y) < KnightHalfLong;

            sealed class Drop
            {
                public SpriteRenderer Renderer;
                public Vector3 At;
                public float Comes, Spin;
            }

            readonly List<Drop> _drops = new List<Drop>();

            void Pits()
            {
                if (_pits != null) return;
                _pits = new SpriteRenderer[World.KnightKnots];
                for (int k = 0; k < _pits.Length; k++)
                {
                    _pits[k] = Sheet("Pit", PitOf(k), 36);
                    _pits[k].enabled = false;
                }
            }

            protected override void Moves(float strength)
            {
                strength = Left(strength);
                float now = Time.time;
                // The pits are there a little longer than the place itself.
                float pits = _fell < 0 ? 0 : Stays(strength, _fell, PitStays, PitGoes);
                if (_pits != null)
                    for (int k = 0; k < _pits.Length; k++)
                    {
                        if (!_pits[k].enabled) continue;
                        if (pits <= 0) _pits[k].enabled = false;
                        _pits[k].transform.localPosition = Middle + new Vector3(0, Knot(k).y, 0);
                        _pits[k].color = new Color(1, 1, 1, pits);
                    }
                for (int i = _drops.Count - 1; i >= 0; i--)
                {
                    var drop = _drops[i];
                    float u = (now - drop.Comes) / 0.85f;
                    if (u >= 1 || Alone && strength <= 0)
                    {
                        Object.Destroy(drop.Renderer.gameObject);
                        _drops.RemoveAt(i);
                        continue;
                    }
                    u = Mathf.Max(0, u);
                    drop.Renderer.transform.localPosition = drop.At + new Vector3(0, -2.6f * u * u, 0);
                    drop.Renderer.transform.localScale = Vector3.one * (1.15f - 0.8f * u);
                    drop.Renderer.transform.localRotation = Quaternion.Euler(0, 0, drop.Spin * u);
                    float dark = 1 - 0.75f * u;
                    drop.Renderer.color = new Color(dark, dark * 0.86f, dark * 0.86f, Mathf.Clamp01((1 - u) * 3) * (Alone ? strength : 1));
                }
                if (_knots == null)
                {
                    if (strength <= 0) return;
                    _knots = new SpriteRenderer[World.KnightKnots];
                    for (int k = 0; k < _knots.Length; k++) _knots[k] = Sheet("Knot", KnotOf(0), 33);
                }
                // Whichever he was led to last, he does not come down on again.
                bool aimed = false;
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    if (!Named(beat, "knot")) continue;
                    aimed = true;
                    if (_marks.Add(view.State.Cause * 256 + view.State.Beat)) _led.Add(KnotAt(At3(view.State.Position)));
                }
                int last = _led.Count == 0 ? -1 : _led[_led.Count - 1], next = -1;
                if (!aimed && _led.Count < 3 && Runs)
                {
                    var self = View._self.Position;
                    for (int k = 0; k < World.KnightKnots; k++)
                        if (k != last && (next < 0 || (Middle + Knot(k) - self).sqrMagnitude < (Middle + Knot(next) - self).sqrMagnitude)) next = k;
                }
                _next = next;
                for (int k = 0; k < _knots.Length; k++)
                {
                    var knot = _knots[k];
                    knot.enabled = strength > 0;
                    if (strength <= 0) continue;
                    bool struck = _struck[k] >= 0, wakes = k == next;
                    float age = struck ? now - _struck[k] : 0, beats = Settings.ReduceMotion ? 0 : Mathf.Sin(now * (wakes ? 11 : 3) + k);
                    knot.sprite = KnotOf(struck ? 1 : 0);
                    knot.transform.localPosition = Middle + Knot(k);
                    knot.transform.localScale = Vector3.one * (struck ? 1 + 0.35f * Mathf.Clamp01(1 - age / 0.2f) : wakes ? 1.15f + 0.05f * beats : 0.8f);
                    float light = struck ? 0.86f + 0.1f * beats : wakes ? 0.95f : 0.5f + 0.06f * beats;
                    knot.color = new Color(1, wakes && !struck ? 0.95f : 0.9f * light, wakes && !struck ? 0.85f : 0.9f * light, light * strength);
                }
                for (int i = _rifts.Count - 1; i >= 0; i--)
                {
                    var rift = _rifts[i];
                    if (strength <= 0)
                    {
                        Object.Destroy(rift.Renderer.gameObject);
                        _rifts.RemoveAt(i);
                        continue;
                    }
                    float age = now - rift.Comes;
                    rift.Renderer.enabled = age >= 0;
                    // White hot as it opens, then out: what can no longer hurt lies there black, and the next marks are read
                    // over it. While others are torn the old ones give way to them.
                    float hot = 1 - Eased(age / 1.1f);
                    if (now - _torn < 0.45f && _torn > rift.Comes + 0.1f) hot *= 0.35f;
                    rift.Renderer.transform.localScale = new Vector3(1, 1 + 0.7f * Mathf.Clamp01(1 - age / 0.25f), 1);
                    rift.Renderer.color = new Color(Mathf.Lerp(0.24f, 1, hot), Mathf.Lerp(0.13f, 1, hot * hot), Mathf.Lerp(0.14f, 1, hot * hot), Mathf.Lerp(0.85f, 1, hot) * strength);
                }
                // Embers up out of the splits.
                if (strength > 0.9f && Runs && Feel.Bits && !Settings.ReduceMotion && UnityEngine.Random.value < Time.deltaTime * 9) Ember(View, Middle + new Vector3(UnityEngine.Random.Range(-5.5f, 5.5f), UnityEngine.Random.Range(-9f, 9f), 0));
            }
        }

        static void Ember(WorldView view, Vector3 at)
        {
            var color = UnityEngine.Random.value < 0.4f ? new Color(1f, 0.72f, 0.36f) : new Color(0.95f, 0.3f, 0.16f);
            var bit = Renderer(view._root.transform, "Ember", Shapes.Square, color);
            bit.transform.localPosition = at;
            bit.transform.localScale = Vector3.one * (UnityEngine.Random.value < 0.3f ? 2f : 1f) / Sprites.PixelsPerUnit;
            bit.sortingOrder = FxOverOrder;
            view._bits.Add(new Bit { Renderer = bit, Velocity = new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), UnityEngine.Random.Range(0.8f, 1.8f), 0), Color = color, Life = 1.3f, Drag = 0.4f, LateFade = true, Sway = 0.5f, Phase = UnityEngine.Random.value * 6 });
        }

        // The judgement: six plates of black iron over a fire. Those about to turn shake and lift, go over, and lie there
        // hot side up, cooling; over it all the shadow of a hammer as wide as a plate, wandering until one plate is left
        // and then growing on that one. At the end the iron goes black.
        sealed class KnightIron : KnightPlace
        {
            const int Plates = 6;
            const float Turns = 0.36f, Lifts = 0.4f, Comes = 0.16f, Stands = 0.75f;
            const float PlateLong = 2 * KnightHalfLong / 3;

            SpriteRenderer[] _plates, _heats, _seams;
            SpriteRenderer _shadow, _hammer, _dim;
            SpriteRenderer[] _marksLeft;
            readonly float[] _turned = new float[Plates], _lift = new float[Plates];
            readonly List<(SpriteRenderer Renderer, Vector3 At, float Since)> _nails = new List<(SpriteRenderer, Vector3, float)>();
            float _split = -1, _fell = -100;
            bool _drops;
            int _under = -1;
            Vector3 _over;

            public KnightIron(WorldView view) : base(view, KnightDoomId) { }

            public override Color Edge => new Color(1f, 0.55f, 0.3f);
            public override bool Last(BossBeat beat) => Named(beat, "hammer");
            public override bool Own(BossBeat beat) => true;

            // Its name struck into a bar of the same iron, white hot, and cooling.
            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "knightiron", Style = LetterStyle.Serif, MarginX = 40, MarginY = 13, Picture = KnightIronArt.Name, Comes = new[] { 0, 0.09f, 0.22f, 0.36f, 0.5f },
                Back = new Color(0.05f, 0.05f, 0.07f, 0.96f), Line = new Color(1f, 0.5f, 0.2f), Streak = new Color(1f, 0.55f, 0.25f, 0.14f), StreakToo = new Color(0.5f, 0.55f, 0.65f, 0.14f),
                High = 0.24f, Drift = 0, Sounds = Sound.Heavy, SoundsAt = 0,
            };

            static Sprite PlateSprite => Sprites.Centered("fx/knightiron/plate", KnightIronArt.Plate);
            static Sprite HeatSprite => Sprites.Centered("fx/knightiron/heat", KnightIronArt.Heat);
            static Sprite SeamSprite => Sprites.Centered("fx/knightiron/seam", KnightIronArt.Seam);
            static Sprite HammerSprite => Sprites.Centered("fx/knightiron/hammer", KnightIronArt.Hammer);
            static Sprite ShadowSprite => Sprites.Centered("fx/knightiron/shadow", KnightIronArt.Shadow);
            static Sprite NailSprite => Sprites.Centered("fx/knightiron/nail", KnightIronArt.Nail);
            static Sprite MarkSprite => Sprites.Centered("fx/knightiron/mark", KnightIronArt.Mark);
            static Sprite DimSprite => Sprites.Centered("fx/knightiron/dim", KnightIronArt.Dim);
            static Sprite RailSprite => Sprites.Centered("fx/knightiron/rail", KnightIronArt.Rail);

            // Two across and three along, from the lower left.
            static Vector3 Plate(int p) => new Vector3(p % 2 == 0 ? -KnightHalfWide / 2 : KnightHalfWide / 2, (p / 2 - 1) * PlateLong, 0);

            int PlateAt(HazardState hazard)
            {
                var heart = At3(hazard.Position + hazard.Direction * (hazard.Size / 2)) - Middle;
                return (heart.x < 0 ? 0 : 1) + 2 * Mathf.Clamp(Mathf.RoundToInt(heart.y / PlateLong) + 1, 0, 2);
            }

            protected override void Plan()
            {
                Piece("Iron pit", () => Shapes.Square, Vector3.zero, GroundOrder, tint: Tint(KnightIronArt.PitColor, 1), scale: new Vector3(2 * KnightHalfWide + 4, 2 * KnightHalfLong + 4, 1));
                Beyond("Iron beyond", Tint(KnightIronArt.BeyondColor, 1), KnightHalfWide + 2, KnightHalfLong + 2);
                for (int k = 0; k < 16; k++)
                    foreach (int way in new[] { 1, -1 })
                        Piece("Iron rail", () => RailSprite, new Vector3(way * (KnightHalfWide + 1), -KnightHalfLong - 1 + 2 * k, 0), RoundOrder + 1, turn: way * 90 + 180);
                for (int k = 0; k < 6; k++)
                    foreach (int way in new[] { 1, -1 })
                        Piece("Iron rail", () => RailSprite, new Vector3(-KnightHalfWide + 1 + 2 * k, way * (KnightHalfLong + 1), 0), RoundOrder + 1, turn: way > 0 ? 0 : 180);
                Ready(() => PlateSprite);
                Ready(() => HeatSprite);
                Ready(() => SeamSprite);
                Ready(() => HammerSprite);
                Ready(() => ShadowSprite);
                Ready(() => NailSprite);
                Ready(() => MarkSprite);
            }

            protected override void Begins()
            {
                Sweep();
                _drops = false;
                for (int p = 0; p < Plates; p++) (_turned[p], _lift[p]) = (-100, 0);
                (_split, _fell, _under, _over) = (-1, -100, -1, Vector3.zero);
                foreach (var nail in _nails) Object.Destroy(nail.Renderer.gameObject);
                _nails.Clear();
            }

            // As a split lights up, how wide it is: a bright line down each side of it.
            void Edges(Vector3 at, Vector3 along, HazardState hazard)
            {
                var across = new Vector3(-along.y, along.x, 0);
                foreach (int side in new[] { 1, -1 })
                {
                    var color = new Color(1f, 0.88f, 0.58f);
                    var line = Renderer(View._root.transform, "Iron edge", Shapes.Square, color);
                    line.transform.localPosition = at + along * hazard.Size / 2 + across * (side * (hazard.Width / 2 - Px));
                    line.transform.localRotation = Quaternion.Euler(0, 0, hazard.Direction.Angle * Mathf.Rad2Deg);
                    line.transform.localScale = new Vector3(hazard.Size, 2 * Px, 1);
                    line.sortingOrder = FxOverOrder - 1;
                    View._bits.Add(new Bit { Renderer = line, Velocity = Vector3.zero, Color = color, Life = 0.5f, Drag = 0, LateFade = true });
                }
            }

            // His hammer's mark, small where the first splits cross and whole where it came down: hot, then going out.
            void Mark(int which, Vector3 at, float age, float lasts, float scale, float kept)
            {
                var mark = _marksLeft[which];
                mark.enabled = kept > 0 && age >= 0 && age < lasts;
                if (!mark.enabled) return;
                float cool = Mathf.Clamp01(age / lasts);
                mark.transform.localPosition = at;
                mark.transform.localScale = Vector3.one * scale;
                mark.color = new Color(Mathf.Lerp(1, 0.6f, cool), Mathf.Lerp(1, 0.24f, cool), Mathf.Lerp(1, 0.24f, cool), Mathf.Clamp01((1 - cool) * 3) * kept);
            }

            public void Falls(HazardState hazard, BossBeat beat, bool once, BossContext c)
            {
                var at = At3(hazard.Position);
                var along = At3(hazard.Direction);
                var heart = at + along * hazard.Size / 2;
                if (Named(beat, "leg"))
                {
                    // The floor let go along its joints: from now on the fire shows between the plates.
                    View.KnightBurst(hazard, FxRamp.Fire, 0.4f, chunks: false);
                    View.AddBossFx(BossFx.KnightRide, at, c);
                    Edges(at, along, hazard);
                    if (!once) return;
                    _split = Time.time;
                    View.KnightJolt(0.06f, 0.4f);
                    View.Hear(Sound.KnightCrack, Middle);
                    return;
                }
                if (Named(beat, "nail"))
                {
                    View.KnightBurst(hazard, FxRamp.Smoke, 0.35f, chunks: false);
                    c.Count = BossEffects.KnightNailLook;
                    c.Ramp = FxRamp.Smoke;
                    View.AddBossFx(BossFx.KnightPound, at, c);
                    View.Chips(at, Vector3.up, FxRamp.Fire, 6, 20, 140);
                    var nail = Sheet("Iron nail", NailSprite, View.FootOrder(at.y));
                    nail.transform.localPosition = at + new Vector3(0, NailSprite.rect.height / 2 * Px - 0.35f, 0);
                    nail.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-9f, 9f));
                    _nails.Add((nail, at, Time.time));
                    if (once) View.KnightJolt(0.03f, 0.22f);
                    if (once) View.Hear(Sound.Thump, at);
                    return;
                }
                int plate = PlateAt(hazard);
                bool hammer = Last(beat), whole = hazard.Size > PlateLong * 0.8f && hazard.Width > KnightHalfWide * 0.8f;
                View.KnightBurst(hazard, FxRamp.Fire, hammer ? 0.55f : 0.35f, chunks: false);
                if (whole) _turned[plate] = Time.time;
                for (int i = 0; i < 6; i++) View.Chips(heart + new Vector3((i % 2 * 2 - 1) * hazard.Width * 0.45f, (i / 2 - 1) * hazard.Size * 0.4f, 0), Vector3.up, FxRamp.Fire, 2, 20, 120);
                if (!once) return;
                if (!hammer)
                {
                    View.KnightJolt(0.09f, Named(beat, "turn3") ? 0.6f : 0.5f);
                    View.Hear(Sound.KnightSlab, heart);
                    View.Hear(Sound.Heavy, heart, 0.8f);
                    return;
                }
                _fell = Time.time;
                var blow = Middle + _over;
                View.HammerIn(blow, Vector3.down, 2.4f, FxRamp.Fire);
                View.Chips(blow, Vector3.up, FxRamp.Fire, 18, 46, 170);
                View.Shockwave(blow, 8, new Color(1f, 0.7f, 0.4f, 0.85f), true);
                View.KnightJolt(0.2f, 1);
                View.Hear(Sound.Break, blow);
            }

            protected override void Moves(float strength)
            {
                strength = Left(strength);
                float now = Time.time;
                if (_plates == null)
                {
                    if (strength <= 0) return;
                    (_plates, _heats, _seams) = (new SpriteRenderer[Plates], new SpriteRenderer[Plates], new SpriteRenderer[16]);
                    for (int p = 0; p < Plates; p++) (_plates[p], _heats[p]) = (Sheet("Iron plate", PlateSprite, GroundOrder + 1), Sheet("Iron heat", HeatSprite, GroundOrder + 2));
                    for (int s = 0; s < _seams.Length; s++) _seams[s] = Sheet("Iron seam", SeamSprite, GroundOrder + 3);
                    _shadow = Sheet("Hammer shadow", ShadowSprite, 34);
                    _hammer = Sheet("Great hammer", HammerSprite, 0);
                    _dim = Sheet("Iron dim", DimSprite, GroundOrder + 4);
                    _marksLeft = new[] { Sheet("Iron mark", MarkSprite, NearOrder), Sheet("Iron mark", MarkSprite, NearOrder), Sheet("Iron mark", MarkSprite, 36) };
                }
                // The plates outlast the place by a moment, long enough to be seen cooling black.
                float kept = Stays(strength, _fell, 0.8f, 0.4f);
                bool on = kept > 0;
                // What the marks say of the plates: which are about to go, and which one is left.
                int gone = 0, marks = 0;
                float third = 0, falls = -1;
                for (int p = 0; p < Plates; p++) _lift[p] = 0;
                foreach (var view in View._client.Hazards())
                {
                    if (!on || View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    var hazard = view.State;
                    float left = (1 - view.Progress) * Seconds(hazard);
                    if (Named(beat, "turn"))
                    {
                        int p = PlateAt(hazard);
                        _lift[p] = Mathf.Clamp01(1 - left / Lifts);
                        if (!Named(beat, "turn3")) continue;
                        (gone, marks, third) = (gone | 1 << p, marks + 1, view.Progress);
                    }
                    else if (Last(beat)) falls = left;
                }
                if (_under < 0 && marks == Plates - 1)
                    for (int p = 0; p < Plates; p++) if ((gone & 1 << p) == 0) _under = p;
                for (int p = 0; p < Plates; p++)
                {
                    var (plate, heat) = (_plates[p], _heats[p]);
                    plate.enabled = heat.enabled = on;
                    if (!on) continue;
                    float age = now - _turned[p], turn = Mathf.Clamp01(age / Turns), thin = 1, glow = 0;
                    var at = Middle + Plate(p);
                    if (age < Turns && !Settings.ReduceMotion)
                    {
                        // Over about its long middle: thin on edge halfway, and off the ground.
                        thin = Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(turn * Mathf.PI)));
                        at.y += 0.55f * Mathf.Sin(turn * Mathf.PI);
                    }
                    else if (_lift[p] > 0)
                    {
                        if (!Settings.ReduceMotion && _lift[p] < 1) at += new Vector3(Mathf.Round(Mathf.Sin(now * 71 + p * 2)) * Px, Mathf.Round(Mathf.Cos(now * 63 + p)) * Px, 0);
                        at.y += 0.18f * _lift[p];
                    }
                    // Hot side up, and cooling; the plate left over from the last turn is told apart by being cold.
                    if (age < 30) glow = turn < 0.5f ? 0 : Mathf.Lerp(0.72f, 0.12f, Eased((age - Turns) / 1.2f));
                    if (_fell > 0) glow = Mathf.Lerp(1, 0, Eased((now - _fell) / 0.6f));
                    plate.transform.localPosition = heat.transform.localPosition = at;
                    plate.transform.localScale = heat.transform.localScale = new Vector3(thin, 1, 1);
                    float light = 1 + 0.25f * _lift[p];
                    plate.color = new Color(Mathf.Min(1, 0.92f * light), 0.92f, 0.92f, kept);
                    heat.color = new Color(1, 1, 1, Mathf.Max(glow, 0.3f * _lift[p]) * kept);
                }
                float open = _split < 0 ? 0 : Mathf.Clamp01((now - _split) / 0.2f);
                float fire = open * (_fell > 0 ? 1 - 0.8f * Mathf.Clamp01((now - _fell) / 0.7f) : 0.62f + (Settings.ReduceMotion ? 0 : 0.08f * Mathf.Sin(now * 6)));
                for (int s = 0; s < _seams.Length; s++)
                {
                    // Eight down the middle, and two each side of it across.
                    bool down = s < 8;
                    int k = s - 8;
                    _seams[s].enabled = on && open > 0;
                    if (!_seams[s].enabled) continue;
                    _seams[s].transform.localPosition = Middle + (down ? new Vector3(0, (s - 3.5f) * 3.5f, 0) : new Vector3((k % 4 - 1.5f) * 3, (k / 4 == 0 ? 0.5f : -0.5f) * PlateLong, 0));
                    _seams[s].transform.localRotation = Quaternion.Euler(0, 0, down ? 90 : 0);
                    _seams[s].transform.localScale = new Vector3(down ? 0.9f : 0.78f, 0.75f, 1);
                    _seams[s].color = new Color(1, 1, 1, fire * kept);
                }
                for (int m = 0; m < 2; m++) Mark(m, Middle + new Vector3(0, (m - 0.5f) * PlateLong, 0), _split < 0 || _fell > 0 ? -1 : now - _split, 1, 0.75f, kept);
                Mark(2, Middle + _over, _fell > 0 ? now - _fell - Stands + 0.2f : -1, 1.2f, 1, 1);
                // The glow of the plates kept down round one's own feet.
                _dim.enabled = on && View._self != null && View._self.Shape.enabled;
                if (_dim.enabled)
                {
                    _dim.transform.localPosition = View._self.Position - new Vector3(0, View._self.Feet - 0.1f, 0);
                    _dim.color = new Color(0.03f, 0.03f, 0.05f, 0.6f * open * kept);
                }
                // The shadow: thin and small while it looks for its place, then dark and whole on the plate it has.
                bool done = _fell > 0;
                float grown = Runs ? Mathf.Clamp01(Since / 7.5f) : 0;
                var goal = _under >= 0 ? Plate(_under) : new Vector3(2.6f * Mathf.Sin(Since * 0.9f), 5 * Mathf.Cos(Since * 0.7f), 0);
                _over = _under >= 0 && third <= 0 ? goal : Vector3.Lerp(_over, goal, 1 - Mathf.Exp(-(_under >= 0 ? 7 : 3) * Time.deltaTime));
                _shadow.enabled = on && !done;
                if (_shadow.enabled)
                {
                    float near = falls >= 0 ? Mathf.Clamp01(1 - falls / 1.55f) : 0, size = Mathf.Lerp(0.42f, _under >= 0 ? 0.8f : 0.62f, grown);
                    _shadow.transform.localPosition = Middle + _over;
                    _shadow.transform.localScale = Vector3.one * Mathf.Lerp(size, 1, near);
                    _shadow.color = new Color(0, 0, 0, Mathf.Lerp(0.3f, 0.45f, grown) * strength + 0.25f * near);
                }
                // And the hammer.
                bool drops = falls >= 0 && falls < Comes;
                // Its mark is gone a moment before the blow is told: it is down by then.
                bool lands = _drops && !drops && !done, stands = lands || done && now - _fell < Stands;
                float since = lands ? 0 : now - _fell;
                _drops = drops || lands;
                _hammer.enabled = on && (drops || stands);
                if (_hammer.enabled)
                {
                    float up = drops ? 15 * falls / Comes : Settings.ReduceMotion ? 0 : 0.35f * Mathf.Abs(Mathf.Sin(Mathf.Clamp01(since / 0.2f) * Mathf.PI));
                    var foot = Middle + _over + new Vector3(0, -1.6f, 0);
                    _hammer.transform.localPosition = foot + new Vector3(0, KnightIronArt.HammerHigh * Px / 2 + up, 0);
                    // Over the flash of its own blow, so that it is the hammer that is seen while all holds still.
                    _hammer.sortingOrder = stands && since < 0.25f ? 19500 : View.FootOrder(foot.y);
                    _hammer.color = new Color(1, 1, 1, stands ? Mathf.Clamp01((Stands - since) / 0.25f) : 1);
                }
                for (int i = _nails.Count - 1; i >= 0; i--)
                {
                    var (nail, _, born) = _nails[i];
                    float age = now - born;
                    if (age > 0.9f || !on)
                    {
                        Object.Destroy(nail.gameObject);
                        _nails.RemoveAt(i);
                        continue;
                    }
                    nail.color = new Color(1, 1, 1, Mathf.Clamp01((0.9f - age) / 0.25f));
                }
                if (strength > 0.9f && open > 0 && Runs && Feel.Bits && !Settings.ReduceMotion && UnityEngine.Random.value < Time.deltaTime * 10)
                    Ember(View, Middle + new Vector3(UnityEngine.Random.value < 0.6f ? 0 : UnityEngine.Random.Range(-5.5f, 5.5f), UnityEngine.Random.value < 0.5f ? 4.67f : UnityEngine.Random.Range(-13f, 13f), 0));
            }
        }
    }
}
