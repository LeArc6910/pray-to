using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- An alchemist's things from the snapshot (World.Shown.cs, Docs/ClassW3/alchemist.md): bottles turning through the
    // air, the pools they leave (FlaskArt, one picture each from a small set made once), two pools running together, and
    // the drops at the feet of whoever has stood in one. ----
    sealed partial class WorldView
    {
        // Under every warning an enemy lays on the floor (28 and up), over the floor itself; the great circle under the rest.
        const int PoolOrder = 26, GrandPoolOrder = 25, FlaskOrder = 19200;
        // How long each picture of a pool spreading and drying is held, and how fast it stirs while it lies.
        const float SpreadLook = 0.065f, DryLook = 0.17f, StirLooks = 7, BoilLooks = 14;
        const int PoolSmall = 1, PoolBoiling = 2, PoolMixing = 4;
        // With this many effects about, pools keep to their pictures and shed no beads or steam.
        const int PoolFxRoom = 30, MostMixes = 6;

        sealed class PoolView
        {
            public ShownKind Kind;
            public Vec2 At;
            public float Radius, Since, NextFx, NextMix, Stir, DriedFrom;
            public int Value, Dry;
            public bool Seen, Mine;
        }

        static readonly string[] PoolSkills = { "acid_flask", "healing_flask", "power_flask", "haste_flask", "guard_flask", "grand_transmutation" };

        readonly List<PoolView> _pools = new List<PoolView>();
        readonly List<SpriteRenderer> _flaskViews = new List<SpriteRenderer>();
        readonly Dictionary<int, float> _flights = new Dictionary<int, float>();
        readonly List<int> _flaskLanded = new List<int>();
        // Where a bottle or a brew has just mended people: the heals told in the same moment are its doing, not a potion's.
        readonly List<(Vec2 At, float Radius, float Until)> _brews = new List<(Vec2 At, float Radius, float Until)>();
        readonly HashSet<int> _mending = new HashSet<int>();
        const float BrewSeconds = 0.25f, BrewSlack = 0.6f;
        const int SoakedHeal = 8;
        readonly List<(int Kind, Vec2 To)> _flying = new List<(int Kind, Vec2 To)>();
        int _flaskUsed;
        // Bursts in one place in one moment (pools gathered to a spot) go off one after another, not all on top of each other.
        readonly List<(Vec2 At, bool Mix, bool Mine, int Turn, int Value, float Radius, float When)> _turns = new List<(Vec2 At, bool Mix, bool Mine, int Turn, int Value, float Radius, float When)>();
        const float TurnGap = 0.16f, TurnMemory = 0.4f, SameSpot = 0.6f;

        // For the playtests: pools lying now (the great circle too), allies with a pool's boon on them now, and the bottles
        // and mixings seen since the start.
        public int FlaskPoolsShown { get; private set; }
        public int SoakedShown { get; private set; }
        public int FlasksShown { get; private set; }
        public int MixesShown { get; private set; }

        void AlchemistBegin()
        {
            _flaskUsed = 0;
            foreach (var pool in _pools) pool.Seen = false;
            FlaskPoolsShown = SoakedShown = 0;
            _mending.Clear();
            _flying.Clear();
            for (int i = _brews.Count - 1; i >= 0; i--)
                if (Time.time > _brews[i].Until) _brews.RemoveAt(i);
        }

        // A pool a catalyst has just drawn here: one of its kind is gone from where it lay, and its bottle is still on the way
        // (a pool thrown down comes when the bottle lands).
        bool Gathered(ShownState mark)
        {
            foreach (var pool in _pools)
            {
                if (pool.Kind != mark.Kind || pool.Seen) continue;
                foreach (var (kind, to) in _flying)
                    if (kind == mark.Kind - ShownKind.AcidPool && (to - mark.At).Length < 0.15f) return true;
            }
            return false;
        }

        void InTurn(Vec2 at, bool mix, bool mine, int value, float radius)
        {
            int turn = 0;
            float when = Time.time;
            foreach (var other in _turns)
            {
                if (other.Mix != mix || (other.At - at).Length > SameSpot) continue;
                turn = Mathf.Max(turn, other.Turn + 1);
                when = Mathf.Max(when, other.When + TurnGap);
            }
            _turns.Add((at, mix, mine, turn, value, radius, when));
            if (turn == 0) GoOff(_turns[_turns.Count - 1]);
        }

        void TakeTurns()
        {
            for (int i = _turns.Count - 1; i >= 0; i--)
            {
                var turn = _turns[i];
                // The first of a place went off as it came; the rest wait until this frame passes their moment.
                if (turn.Turn > 0 && Time.time >= turn.When && Time.time - Time.deltaTime < turn.When) GoOff(turn);
                if (Time.time > turn.When + TurnMemory) _turns.RemoveAt(i);
            }
        }

        void GoOff((Vec2 At, bool Mix, bool Mine, int Turn, int Value, float Radius, float When) turn)
        {
            var at = new Vector3(turn.At.X, turn.At.Y, 0);
            if (turn.Mix)
            {
                if (Feel.SkillFx)
                    AddFx(FxProgram.Cast, SkillFx.MarkMixed, at, new FxContext { Radius = turn.Radius * Sprites.PixelsPerUnit, Main = FlaskArt.RampOf(turn.Value / 8), Mark = turn.Value, Length = turn.Turn }, turn.Mine, light: turn.Radius + 1);
                Hear(Sound.FlaskMix, at, turn.Radius > 1.5f ? 0.8f : 0.45f);
                return;
            }
            // A catalyst: every pool it reaches boils over in its own colour, as wide as it lies; several in one place by turns.
            float radius = turn.Radius;
            int mark = FlaskArt.Grand, skip = turn.Turn;
            foreach (var pool in _pools)
            {
                if (pool.DriedFrom >= 0 || (pool.At - turn.At).Length >= SameSpot) continue;
                radius = pool.Radius;
                mark = pool.Kind - ShownKind.AcidPool;
                if (skip-- == 0) break;
            }
            if (Feel.SkillFx)
                AddFx(FxProgram.Hit, "catalyst", at, new FxContext { Radius = radius * Sprites.PixelsPerUnit, Main = FxRamp.Elixir, Mark = mark }, turn.Mine, light: radius + 2);
            Hear(Sound.FlaskBoil, at, 0.6f);
        }

        // Someone mended by an alchemist's pool or bottle (a beat every half second): a number when there was anything to
        // mend, without the sparkles of a whole heal every beat. False for anyone else's healing.
        bool Brewed(int id, Body body, int amount)
        {
            var at = new Vec2(body.Position.x, body.Position.y);
            bool brewed = _mending.Contains(id);
            foreach (var pool in _pools)
                brewed |= pool.DriedFrom < 0 && (pool.Kind == ShownKind.HealPool || pool.Kind == ShownKind.GrandPool) && (pool.At - at).Length <= pool.Radius + BrewSlack;
            foreach (var brew in _brews) brewed |= Time.time <= brew.Until && (brew.At - at).Length <= brew.Radius + BrewSlack;
            if (!brewed) return false;
            if (amount > 0) _floating.Add(new Floating { Position = body.Position + new Vector3(0, body.Diameter * 0.4f, 0), Text = "+" + amount, Color = Palette.Heal });
            return true;
        }

        // One of these marks; false for any other kind.
        bool AlchemistShown(ShownState mark, Vector3 at, bool mine)
        {
            switch (mark.Kind)
            {
                case ShownKind.Flask:
                    Flask(mark, at, new Vector3(mark.To.X, mark.To.Y, 0), mine);
                    return true;
                case ShownKind.AcidPool:
                case ShownKind.HealPool:
                case ShownKind.PowerPool:
                case ShownKind.HastePool:
                case ShownKind.GuardPool:
                case ShownKind.GrandPool:
                    FlaskPoolsShown++;
                    Pool(mark, at, mine);
                    return true;
                case ShownKind.Mixed:
                    if (!_shownStarted.Add(mark.Serial)) return true;
                    MixesShown++;
                    _brews.Add((mark.At, mark.Radius, Time.time + BrewSeconds));
                    InTurn(mark.At, true, mine, mark.Value, mark.Radius);
                    return true;
                case ShownKind.Soaked:
                {
                    var body = Find(mark.Subject);
                    if (body?.Root == null) return true;
                    SoakedShown++;
                    if ((mark.Value & SoakedHeal) != 0) _mending.Add(mark.Subject);
                    if (Due("soaked" + mark.Subject, SkillFx.MarkSeconds) && Feel.SkillFx)
                    {
                        var fx = AddFx(FxProgram.Cast, SkillFx.MarkSoaked, body.Position - new Vector3(0, body.Feet, 0), new FxContext { Main = FxRamp.Elixir, Mark = mark.Value }, mine, body);
                        if (fx != null) fx.Floor = StandingFloor;
                    }
                    return true;
                }
            }
            return false;
        }

        void AlchemistEnd()
        {
            for (int i = _pools.Count - 1; i >= 0; i--)
            {
                var pool = _pools[i];
                if (pool.Seen) continue;
                // One taken away before its time (a third of its kind laid, the floor left) still dries where it lay.
                if (pool.DriedFrom < 0) pool.DriedFrom = Time.time;
                int dry = pool.Dry + (int)((Time.time - pool.DriedFrom) / (DryLook * 0.6f));
                if (dry >= FlaskArt.Dries) _pools.RemoveAt(i);
                else Lay(pool, FlaskArt.Spreads + FlaskArt.Lies + dry);
            }
            TakeTurns();
            Seams();
            for (int i = _flaskUsed; i < _flaskViews.Count; i++) _flaskViews[i].enabled = false;
            _flaskLanded.Clear();
            foreach (var flight in _flights)
                if (Time.time - flight.Value > 3) _flaskLanded.Add(flight.Key);
            foreach (int gone in _flaskLanded) _flights.Remove(gone);
        }

        SpriteRenderer FlaskView(Sprite sprite, Vector3 at, int order, float alpha = 1)
        {
            if (_flaskUsed == _flaskViews.Count) _flaskViews.Add(Renderer(_root.transform, "Flask", null, Color.white));
            var view = _flaskViews[_flaskUsed++];
            view.enabled = true;
            view.sprite = sprite;
            view.transform.localPosition = at;
            view.color = new Color(1, 1, 1, alpha);
            view.sortingOrder = order;
            return view;
        }

        // A bottle from hand to floor: it turns as it goes, over a bow the higher the farther it is thrown, its shadow
        // running along under it. The host says how long it has been going; from then on it runs on the client's clock.
        void Flask(ShownState mark, Vector3 from, Vector3 to, bool mine)
        {
            float span = Mathf.Max(1, mark.Span) / (float)World.TicksPerSecond, reach = Vector3.Distance(from, to), high = Mathf.Clamp(0.4f + reach * 0.28f, 0.6f, 2.2f);
            int kind = Mathf.Min(mark.Value, FlaskArt.Bottles - 1);
            if (mark.Left > World.TicksPerSecond / 10) _flying.Add((kind, mark.To));
            if (!_flights.TryGetValue(mark.Serial, out float start))
            {
                start = _flights[mark.Serial] = Time.time - (mark.Span - mark.Left) / (float)World.TicksPerSecond;
                FlasksShown++;
                var way = to - from;
                if (Feel.SkillFx)
                    AddFx(FxProgram.Cast, SkillFx.MarkFlight, from, new FxContext
                    {
                        Main = FlaskArt.RampOf(kind), Dir = Mathf.Atan2(way.y, way.x), Length = reach * Sprites.PixelsPerUnit, Span = span, Lift = high * Sprites.PixelsPerUnit, Mark = kind,
                    }, mine);
                Hear(Sound.FlaskThrow, from, kind == FlaskArt.Bounce ? 0.4f : 0.7f);
            }
            float u = (Time.time - start) / span;
            if (u >= 1) return;
            float up = SkillFx.FlightHeight(u, high);
            var floor = Vector3.Lerp(from, to, u);
            int turn = (int)(u * (1.2f + reach * 0.22f) * FlaskArt.Turns);
            if (to.x > from.x) turn = -turn;
            turn = (turn % FlaskArt.Turns + FlaskArt.Turns) % FlaskArt.Turns;
            int near = up > 1.2f ? 0 : up > 0.6f ? 1 : 2;
            FlaskView(Sprites.Centered("flask/shadow/" + near, () => FlaskArt.Shadow(near)), floor, CorpseOrder);
            FlaskView(Sprites.Centered($"flask/{kind}/{turn}", () => FlaskArt.Bottle(kind, turn)), floor + new Vector3(0, up, 0), FlaskOrder);
        }

        PoolView PoolOf(ShownState mark)
        {
            PoolView best = null;
            float near = SameThing;
            foreach (var pool in _pools)
            {
                float far = (pool.At - mark.At).Length;
                if (pool.Kind != mark.Kind || pool.Seen || pool.DriedFrom >= 0 || far >= near) continue;
                best = pool;
                near = far;
            }
            return best;
        }

        void Pool(ShownState mark, Vector3 at, bool mine)
        {
            int kind = mark.Kind - ShownKind.AcidPool;
            var pool = PoolOf(mark);
            if (pool == null)
            {
                // One come upon later, or drawn here by a catalyst, was not thrown down now.
                bool old = mark.Span - mark.Left > World.TicksPerSecond / 2 || Gathered(mark);
                pool = new PoolView { Kind = mark.Kind, At = mark.At, Since = Time.time, Stir = Mathf.Repeat(mark.At.X * 3.7f + mark.At.Y * 5.3f, FlaskArt.Lies), DriedFrom = -1, NextFx = Time.time + (old ? 0 : 0.3f) };
                _pools.Add(pool);
                // The splash is as wide as the pool really is (a wide bottle, a passive); a small one was spilt, not thrown.
                if (!old)
                {
                    bool small = (mark.Value & PoolSmall) != 0;
                    if (Feel.SkillFx)
                        AddFx(small ? FxProgram.Later : FxProgram.Hit, small ? "spill_step" : PoolSkills[kind], at, new FxContext { Radius = mark.Radius * Sprites.PixelsPerUnit, Main = FlaskArt.RampOf(kind), Mark = kind }, mine, light: mark.Radius + 2);
                    if (small) Hear(Sound.FlaskSpill, at, 0.7f);
                }
            }
            pool.Seen = true;
            pool.Mine = mine;
            pool.Radius = mark.Radius;
            pool.Value = mark.Value;
            bool boiling = (mark.Value & PoolBoiling) != 0;
            pool.Stir = Mathf.Repeat(pool.Stir + Time.deltaTime * (boiling ? BoilLooks : kind == FlaskArt.Grand ? StirLooks * 0.7f : StirLooks), FlaskArt.Lies);
            float since = Time.time - pool.Since, left = mark.Left / (float)World.TicksPerSecond;
            int look;
            pool.Dry = 0;
            if (since < SpreadLook * FlaskArt.Spreads) look = (int)(since / SpreadLook);
            else if (left < DryLook * FlaskArt.Dries)
            {
                pool.Dry = Mathf.Clamp(FlaskArt.Dries - 1 - (int)(left / DryLook), 0, FlaskArt.Dries - 1);
                look = FlaskArt.Spreads + FlaskArt.Lies + pool.Dry;
            }
            else look = FlaskArt.Spreads + (int)pool.Stir;
            Lay(pool, look);

            if (Time.time < pool.NextFx || !Feel.SkillFx) return;
            pool.NextFx = Time.time + SkillFx.MarkSeconds;
            if (_fx.Count > PoolFxRoom || left < 0.6f) return;
            var fx = AddFx(FxProgram.Cast, SkillFx.MarkPool, at, new FxContext { Radius = mark.Radius * Sprites.PixelsPerUnit, Main = FlaskArt.RampOf(kind), Mark = kind, Length = mark.Value }, mine, light: mark.Radius * 0.9f);
            if (fx != null) fx.Floor = StandingFloor;
        }

        void Lay(PoolView pool, int look)
        {
            int kind = pool.Kind - ShownKind.AcidPool;
            // In steps of two pixels, so a pool a little wider makes no pictures of its own.
            int half = 2 * Mathf.RoundToInt(pool.Radius * Sprites.PixelsPerUnit / 2);
            bool grand = kind == FlaskArt.Grand;
            // Other people's a little fainter, so a floor full of them stays a floor.
            FlaskView(Sprites.Centered($"pool/{kind}/{half}/{look}", () => FlaskArt.Pool(kind, half, look)), new Vector3(pool.At.X, pool.At.Y, kind * 0.001f), grand ? GrandPoolOrder : PoolOrder, pool.Mine ? 1 : 0.8f);
        }

        // Where two pools of different kinds lie over one another their colours turn about each other.
        void Seams()
        {
            if (!Feel.SkillFx) return;
            int mixes = 0;
            for (int i = 0; i < _pools.Count && mixes < MostMixes; i++)
            {
                var one = _pools[i];
                if (!one.Seen || (one.Value & PoolMixing) == 0 || one.Kind == ShownKind.GrandPool || Time.time < one.NextMix) continue;
                one.NextMix = Time.time + SkillFx.MarkSeconds;
                if (_fx.Count > PoolFxRoom) return;
                for (int j = i + 1; j < _pools.Count && mixes < MostMixes; j++)
                {
                    var other = _pools[j];
                    if (!other.Seen || other.Kind == one.Kind || other.Kind == ShownKind.GrandPool) continue;
                    var way = other.At - one.At;
                    float far = way.Length, across = one.Radius + other.Radius - far;
                    if (across < 0.25f) continue;
                    // The middle of the part both cover, and how wide that is.
                    float along = far < 0.01f ? 0 : (one.Radius - across / 2) / far;
                    var at = one.At + way * Mathf.Clamp(along, 0, 1);
                    mixes++;
                    var fx = AddFx(FxProgram.Cast, SkillFx.MarkSeam, new Vector3(at.X, at.Y, 0), new FxContext
                    {
                        Radius = Mathf.Min(across / 2, 1.4f) * Sprites.PixelsPerUnit, Dir = way.Angle, Main = FlaskArt.RampOf(one.Kind - ShownKind.AcidPool), Mark = other.Kind - ShownKind.AcidPool,
                    }, one.Mine);
                    if (fx != null) fx.Floor = StandingFloor;
                }
            }
        }

        // An alchemist's bottle breaking, or what one of their skills does somewhere (SimEventType.Burst): glass and liquid
        // in the place of the boom everyone else's bursts have. False for another class's skill.
        bool AlchemistBurst(SkillDefinition skill, SimEvent e, Vector3 at)
        {
            if (skill.Class?.Id != World.AlchemistId) return false;
            bool mine = e.Source == _client.PlayerId;
            float radius = skill.Radius;
            int mark = e.Critical ? 1 : 0;
            switch (skill.Id)
            {
                case "acid_flask":
                case "healing_flask":
                case "power_flask":
                case "haste_flask":
                case "guard_flask":
                    // The splash comes with the pool (Pool).
                    Hear(Sound.FlaskBreak, at, 0.8f);
                    return true;
                case "blast_vial":
                    // A pool it set off answers with a burst of its own.
                    if (e.Critical) radius *= 0.8f;
                    Hear(Sound.FlaskBlast, at, e.Critical ? 0.6f : 0.9f);
                    ShakeNear(at, mine, 0.14f);
                    break;
                case "first_aid":
                    radius = 1;
                    // As far as a shared dose goes.
                    _brews.Add((e.Position, World.SharedReach, Time.time + BrewSeconds));
                    Hear(Sound.FlaskAid, at, 0.8f);
                    break;
                case "catalyst":
                    InTurn(e.Position, false, mine, 0, 2.2f);
                    return true;
                case "bouncing_vial":
                    radius = 1;
                    if (e.Critical) _brews.Add((e.Position, 1, Time.time + BrewSeconds));
                    Hear(e.Critical ? Sound.FlaskAid : Sound.FlaskBreak, at, 0.55f);
                    break;
                case "grand_transmutation":
                    Hear(Sound.GrandCircle, at);
                    ShakeNear(at, mine, 0.4f);
                    return true;
                case "sages_elixir":
                    // The scene began with the drinking of it.
                    _brews.Add((e.Position, skill.Radius * 1.5f, Time.time + BrewSeconds));
                    return true;
            }
            if (Feel.SkillFx)
                AddFx(FxProgram.Hit, skill.Id, at, new FxContext { Radius = radius * Sprites.PixelsPerUnit, Main = FxRamp.Elixir, Mark = mark }, mine, light: radius + 2);
            return true;
        }
    }
}
