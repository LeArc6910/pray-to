using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- A boss's ground and arena (2026-11-28, R2, Docs/Bosses.md "지형·물체·분노"): lava that glows and slowly
    // darkens as it cools, the black rock it leaves, shallow water, cracks; the edge that closes in from phase 3 (a band
    // of lava with islands of rock, a wall of petals, a curtain of webs); the vents standing in the arena; a raging
    // boss's white-hot glow. The pictures come from GroundArt; this places them and makes them move. ----
    sealed partial class WorldView
    {
        static readonly Color GroundLavaColor = new Color(1f, 0.45f, 0.12f);
        static readonly Color GroundLavaBright = new Color(1f, 0.85f, 0.4f);
        static readonly Color GroundRockColor = new Color(0.16f, 0.14f, 0.15f);
        static readonly Color GroundWaterColor = new Color(0.35f, 0.6f, 0.9f);
        static readonly Color GroundCrackColor = new Color(0.85f, 0.22f, 0.08f);
        static readonly Color GroundPetalColor = new Color(1f, 0.72f, 0.82f);
        static readonly Color GroundRageColor = new Color(1f, 0.95f, 0.8f);

        static int Px(float tiles) => Mathf.Max(4, Mathf.RoundToInt(tiles * Sprites.PixelsPerUnit));

        static Sprite GroundSprite(HazardShape shape, bool strip, float width, float height, int id, int frame)
        {
            int w = Px(width), h = Px(height), variant = id % 3;
            return Sprites.Centered($"fx/ground/{shape}/{(strip ? 1 : 0)}/{w}x{h}/{variant}/{frame}", () => GroundArt.Ground(shape, strip, w, h, variant, frame));
        }

        static Sprite EdgeSprite(EdgeKind kind, float outer, float floor, int frame)
        {
            int o = Px(outer), f = Px(floor);
            return Sprites.Centered($"fx/edge/{kind}/{o}/{f}/{frame}", () => GroundArt.Edge(kind, o, f, frame));
        }

        // A standing thing stands on its foot row (GroundArt.PropPivot); a vein shows its cracks as it is broken (R2b).
        static Sprite PropSprite(PropKind kind, int frame, int cracks = 0, int lit = 0, GimmickLook look = GimmickLook.Plain) => cracks > 0 && kind == PropKind.Vein
            ? Sprites.Get($"fx/prop/{kind}/{frame}/{cracks}", () => GroundArt.VeinCracked(frame, cracks), new Vector2(0.5f, GroundArt.PropPivot(kind)))
            // R4a: an egg cracks as it is struck; a crystal lights in its turn (four steps of light).
            : cracks > 0 && kind == PropKind.Egg
            ? Sprites.Get($"fx/prop/{kind}/{frame}/{cracks}", () => GroundArt.Egg(frame, cracks), new Vector2(0.5f, GroundArt.PropPivot(kind)))
            // BE2: a gimmick's thing lit (a plate stepped on, a lamp kindled, a bell rung).
            : lit > 0 && (kind == PropKind.Plate || kind == PropKind.Lamp || kind == PropKind.Bell)
            ? Sprites.Get($"fx/prop/{kind}/{frame}/lit/{look}", () => GroundArt.Gimmick(kind, true, frame, look), new Vector2(0.5f, GroundArt.PropPivot(kind)))
            // BE7: unlit, each boss's own thing (a stone lantern, a candlestick over water, a crystal spire).
            : look != GimmickLook.Plain
            ? Sprites.Get($"fx/prop/{kind}/{frame}/{look}", () => GroundArt.Gimmick(kind, false, frame, look), new Vector2(0.5f, GroundArt.PropPivot(kind)))
            : lit > 0 && kind == PropKind.Crystal
            ? Sprites.Get($"fx/prop/{kind}/{frame}/lit{lit}", () => GroundArt.Crystal(frame, lit / 4f), new Vector2(0.5f, GroundArt.PropPivot(kind)))
            : Sprites.Get($"fx/prop/{kind}/{frame}", () => GroundArt.Prop(kind, frame), new Vector2(0.5f, GroundArt.PropPivot(kind)));

        static bool IsGround(HazardState hazard) => hazard.Shape == HazardShape.Lava || hazard.Shape == HazardShape.Water
            || hazard.Shape == HazardShape.Crack || hazard.Shape == HazardShape.Rock || hazard.Shape == HazardShape.Pit;

        // Ground on the floor now, for the playtests (each kind).
        public int GroundShown(HazardShape shape) => _marks.Values.Count(m => m.State.Shape == shape);

        // A pool is a circle of Size; a strip runs Size along Direction from Position and Width across.
        Mark MakeGround(HazardState hazard)
        {
            var root = new GameObject("Ground").transform;
            root.SetParent(_root.transform, false);
            bool strip = hazard.Width > 0;
            var middle = strip ? hazard.Position + hazard.Direction * (hazard.Size / 2) : hazard.Position;
            root.localPosition = new Vector3(middle.X, middle.Y, 0);
            if (strip) root.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(hazard.Direction.Y, hazard.Direction.X) * Mathf.Rad2Deg);
            var (w, h) = strip ? (hazard.Size, hazard.Width) : (hazard.Size * 2, hazard.Size * 2);
            var mark = new Mark
            {
                Root = root,
                Edge = Renderer(root, "Ground", GroundSprite(hazard.Shape, strip, w, h, hazard.Id, 0), Color.clear),
                Fill = Renderer(root, "Glow", strip ? Shapes.Square : Shapes.Circle, Color.clear),
                State = hazard,
            };
            mark.Fill.transform.localScale = new Vector3(w, h, 1);
            // Under every body, with webs and venom; rock over the lava it cools on.
            mark.Fill.sortingOrder = 31;
            mark.Edge.sortingOrder = hazard.Shape == HazardShape.Rock ? 33 : 32;
            TitanCrustSet(hazard);
            return mark;
        }

        // Lava seethes and darkens over its last seconds; rock fades in from the lava's colour; water ripples; a crack
        // glows at its heart. All fade as their time runs out. The first lava of a fight (harmless) is dimmer.
        void DrawGround(Mark mark, HazardView view)
        {
            if (DrawTitanGround(mark, view)) return;
            var hazard = view.State;
            bool strip = hazard.Width > 0;
            float age = view.Progress * hazard.Duration / World.TicksPerSecond;
            float left = (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
            float grown = Mathf.Clamp01(age / 0.25f);
            float fade = Mathf.Clamp01(left / 1.0f);
            var (w, h) = strip ? (hazard.Size, hazard.Width) : (hazard.Size * 2, hazard.Size * 2);
            int frame = Mathf.FloorToInt(Time.time * 4 + hazard.Id) % GroundArt.Frames;
            mark.Edge.sprite = GroundSprite(hazard.Shape, strip, w, h, hazard.Id, frame);
            float spread = 0.5f + 0.5f * (1 - (1 - grown) * (1 - grown));
            mark.Edge.transform.localScale = strip ? new Vector3(spread, 1, 1) : Vector3.one * spread;
            switch (hazard.Shape)
            {
                case HazardShape.Lava:
                    // Cooling: its last two seconds it goes from glowing to dark (then rock takes its place).
                    float cool = Mathf.Clamp01(left / 2f);
                    float dim = hazard.Harmful ? 1 : 0.7f;
                    mark.Edge.color = Color.Lerp(new Color(0.45f, 0.3f, 0.28f), Color.white, cool) * new Color(1, 1, 1, dim);
                    mark.Fill.color = new Color(GroundLavaColor.r, GroundLavaColor.g, GroundLavaColor.b, cool * dim * (0.12f + 0.06f * Mathf.Sin(Time.time * 5 + hazard.Id)));
                    if (Feel.Bits && hazard.Harmful && Random.value < 0.05f) Ember(hazard);
                    if (hazard.Harmful && cool > 0.5f) Bubble(hazard);
                    break;
                case HazardShape.Rock:
                    float set = Mathf.Clamp01(age / 0.6f);
                    mark.Edge.color = new Color(1, 1, 1, fade);
                    mark.Fill.color = new Color(GroundLavaColor.r, GroundLavaColor.g, GroundLavaColor.b, (1 - set) * 0.25f * fade);
                    break;
                case HazardShape.Pit:
                    // A sand pit (R3): its funnel runs in by itself (GroundArt); the first of a fight (harmless) is dimmer.
                    mark.Edge.color = new Color(1, 1, 1, fade * (hazard.Harmful ? 1 : 0.7f));
                    mark.Fill.color = new Color(SandDarkColor.r, SandDarkColor.g, SandDarkColor.b, fade * 0.15f);
                    break;
                case HazardShape.Water:
                    mark.Edge.color = new Color(1, 1, 1, fade * 0.9f);
                    mark.Fill.color = new Color(GroundWaterColor.r, GroundWaterColor.g, GroundWaterColor.b, fade * (0.1f + 0.04f * Mathf.Sin(Time.time * 3 + hazard.Id)));
                    break;
                default:
                    mark.Edge.color = new Color(1, 1, 1, fade * (hazard.Harmful ? 1 : 0.7f));
                    mark.Fill.color = new Color(GroundCrackColor.r, GroundCrackColor.g, GroundCrackColor.b, fade * (0.08f + 0.06f * Mathf.Sin(Time.time * 7 + hazard.Id)));
                    break;
            }
        }

        // Lava bubbling: a small burst now and then from one of the harmful pools near enough to be on the screen, never
        // two within BubbleGap of each other however much lava lies about.
        const float BubbleGap = 0.9f, BubbleNear = 9;
        float _bubbleAfter;
        public int BubblesHeard { get; private set; }

        void Bubble(HazardState hazard)
        {
            if (Time.time < _bubbleAfter || Random.value > 0.04f) return;
            var at = hazard.Width > 0 ? hazard.Position + hazard.Direction * (hazard.Size / 2) : hazard.Position;
            var place = new Vector3(at.X, at.Y, 0);
            if (Vector2.Distance(place, _self.Position) > BubbleNear + hazard.Size) return;
            _bubbleAfter = Time.time + BubbleGap + Random.value * 1.4f;
            BubblesHeard++;
            Hear(Sound.LavaBubble, place, 0.55f);
        }

        // A spark off lava, rising and going out.
        void Ember(HazardState hazard)
        {
            var at = hazard.Width > 0
                ? hazard.Position + hazard.Direction * (Random.value * hazard.Size) + new Vec2(-hazard.Direction.Y, hazard.Direction.X) * ((Random.value - 0.5f) * hazard.Width)
                : hazard.Position + new Vec2(Random.insideUnitCircle.x, Random.insideUnitCircle.y) * hazard.Size * 0.8f;
            var spark = Renderer(_root.transform, "Ember", Shapes.Square, GroundLavaBright);
            spark.transform.localPosition = new Vector3(at.X, at.Y, 0);
            spark.transform.localScale = Vector3.one * (1f / Sprites.PixelsPerUnit);
            spark.sortingOrder = 19000;
            _bits.Add(new Bit { Renderer = spark, Velocity = new Vector3(0, 1.1f, 0), Color = GroundLavaBright, Life = 0.6f, Drag = 0.4f, Sway = 0.3f, Phase = Random.value * 6 });
        }

        // ---- The edge, the vents and the rage, drawn each frame from the bosses in view ----

        SpriteRenderer _edgeBand;
        readonly List<SpriteRenderer> _islands = new List<SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _propSprites = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _rageGlows = new Dictionary<int, SpriteRenderer>();
        float _edgeSince = -1;

        // For the playtests: whether an edge is drawn, how many vents, and whether a boss glows with rage.
        public bool EdgeShown => _edgeBand != null && _edgeBand.enabled;
        public int PropsShown => _propSprites.Count;
        public bool RageShown => _rageGlows.Values.Any(g => g.enabled);

        void DrawArenaGround()
        {
            var bosses = _client.Others().Where(e => e.Kind == EntityKind.Boss && !e.IsDead).ToList();
            DrawEdge(bosses);
            DrawFunnel(bosses);
            ReadLights();
            DrawOrderFx();
            DrawProps(bosses);
            DrawKnightStones();
            DrawFogWalls(bosses);
            DrawMirror();
            DrawRage(bosses);
        }

        void DrawEdge(List<EntityView> bosses)
        {
            (Vec2 Home, float Arena, float Floor, BossEdge Edge)? shown = null;
            foreach (var boss in bosses)
            {
                shown = _client.EdgeOf(boss);
                if (shown != null) break;
            }
            if (shown == null)
            {
                if (_edgeBand != null) _edgeBand.enabled = false;
                foreach (var island in _islands) island.enabled = false;
                _edgeSince = -1;
                return;
            }
            var (home, arena, floor, edge) = shown.Value;
            if (_edgeSince < 0) _edgeSince = Time.time;
            float outer = arena + 1;
            if (_edgeBand == null)
            {
                _edgeBand = Renderer(_root.transform, "Edge", Shapes.Circle, Color.clear);
                _edgeBand.sortingOrder = 30;
            }
            _edgeBand.enabled = true;
            _edgeBand.sprite = EdgeSprite(edge.Kind, outer, floor, Mathf.FloorToInt(Time.time * 4) % GroundArt.Frames);
            _edgeBand.transform.localPosition = new Vector3(home.X, home.Y, 0);
            _edgeBand.transform.localScale = Vector3.one;
            // It rises over the grace (World.EdgeGraceSeconds): faint at first, then whole and biting.
            float rise = Mathf.Clamp01((Time.time - _edgeSince) / World.EdgeGraceSeconds);
            // In a finisher's own place (WorldView.Ultimate.cs) it is lit as the place is, as pale and as clear.
            var lit = Color.Lerp(Color.white, _sceneEdge, SceneShown);
            _edgeBand.color = new Color(lit.r, lit.g, lit.b, 0.35f + 0.65f * rise);
            var spots = World.IslandSpots(home, arena, edge).ToList();
            while (_islands.Count < spots.Count)
            {
                var island = Renderer(_root.transform, "Island", GroundSprite(HazardShape.Rock, false, World.IslandRadius * 2, World.IslandRadius * 2, 7 + _islands.Count, 0), Color.white);
                island.sortingOrder = 33;
                _islands.Add(island);
            }
            for (int i = 0; i < _islands.Count; i++)
            {
                _islands[i].enabled = i < spots.Count;
                if (i < spots.Count) _islands[i].transform.localPosition = new Vector3(spots[i].X, spots[i].Y, 0);
            }
        }

        readonly HashSet<int> _propsSeen = new HashSet<int>();
        // R2b: when each standing thing was first seen (a pillar rises), what each was (a pillar crumbles in dust as it
        // goes) and the health a vein had (struck, it shakes).
        readonly Dictionary<int, (float Born, PropKind Kind, Vec2 At, byte Health, float Struck)> _propsKnown = new Dictionary<int, (float, PropKind, Vec2, byte, float)>();

        // How long a pillar takes to rise out of the floor.
        const float PillarRiseSeconds = 0.25f;

        // Standing things seen now, for the playtests (each kind).
        public int PropsShownOf(PropKind kind) => _propsKnown.Values.Count(p => p.Kind == kind) + (kind == PropKind.Pillar ? _wardenColumns.Count : kind == PropKind.Fallen ? _wardenLying.Count : 0);

        // BE7: a gimmick's thing looks as its boss's arena does. A prop does not say whose it is, so it takes the look of
        // the boss it stands nearest (kept once found, a boss does not change).
        readonly Dictionary<int, GimmickLook> _propLooks = new Dictionary<int, GimmickLook>();

        // For the playtests: how many gimmick things wear a boss's own look.
        public int GimmickLooksShown => _propLooks.Count(l => l.Value != GimmickLook.Plain && _propSprites.ContainsKey(l.Key));

        // A gimmick's lamp catching; the colossus's are its chains' stakes, which break.
        void CatchLamp(Vector3 at, GimmickLook look)
        {
            if (look == GimmickLook.Apostle)
            {
                CatchCourtLamp(at);
                return;
            }
            if (look != GimmickLook.Colossus)
            {
                Hear(Sound.LampLight, at, LampVolume(at));
                return;
            }
            Hear(Sound.ColossusChain, at, 1);
            Chips(at + new Vector3(0, 0.6f, 0), Vector3.up, FxRamp.Steel, 8, 26, 160);
        }

        // By a boss whose waking is to be found out (boss_hints.csv) each lamp in its turn catches louder than the last, so
        // going the right way is heard.
        float LampVolume(Vector3 at)
        {
            foreach (var boss in _client.Others())
            {
                if (boss.Kind != EntityKind.Boss || Vec2.Distance(boss.Position, new Vec2(at.x, at.y)) > 30 || _client.HintsOf(boss.Boss?.Id) == null) continue;
                return boss.BossState == BossState.Dormant && _client.GimmickOf(boss.Id) is GimmickState gimmick ? Mathf.Min(1, 0.4f + 0.18f * gimmick.Done) : 1;
            }
            return 0.9f;
        }

        // Its lamps answering the hand on them, in place of the plain thud: a gold ring and a light that grow with each lit
        // in turn, and all of them going out in smoke when one was out of turn. False for any other boss or once it wakes.
        bool WakingAnswers(SimEvent e)
        {
            if (e.Target != 0 || e.Amount != 1 && e.Amount != 3) return false;
            var boss = _client.Others().FirstOrDefault(b => b.Id == e.Source && b.Kind == EntityKind.Boss);
            if (boss.Boss == null || boss.BossState != BossState.Dormant || _client.HintsOf(boss.Boss.Id) == null) return false;
            var at = new Vector3(e.Position.X, e.Position.Y, 0);
            if (e.Amount == 1)
            {
                int lit = Mathf.Max(1, _client.GimmickOf(boss.Id)?.Done ?? 1);
                AddFlash(at, 0.7f + 0.5f * lit, new Color(1, 0.82f, 0.42f, 0.9f), FlashKind.Ring);
                AddFlash(at + new Vector3(0, 0.5f, 0), 0.5f + 0.25f * lit, new Color(1, 0.9f, 0.6f), FlashKind.Sparkles);
                _blastLights.Add((e.Position, 2.5f + lit, Rgba.Hex("#FFC86A"), Time.time));
                WakingSigns = $"lit {lit}";
                return true;
            }
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Lamp || Vec2.Distance(prop.Position, boss.Position) > 30) continue;
                var top = new Vector3(prop.Position.X, prop.Position.Y + 0.7f, 0);
                for (int i = 0; i < 5; i++)
                    Puff(top + (Vector3)(Random.insideUnitCircle * 0.15f), new Color(0.62f, 0.64f, 0.72f, 0.75f), new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1.1f), 0), Random.Range(0.6f, 1.1f), Random.Range(2, 5));
            }
            Hear(Sound.ApostleSnuff, _self.Position, 0.8f);
            WakingSigns = "out";
            return true;
        }

        // What the lamps last answered, for the playtests.
        public string WakingSigns { get; private set; } = "";

        GimmickLook LookOf(PropState prop, List<EntityView> bosses)
        {
            if (prop.Kind != PropKind.Lamp && prop.Kind != PropKind.Bell) return GimmickLook.Plain;
            if (_propLooks.TryGetValue(prop.Id, out var look)) return look;
            string near = null;
            float nearest = 30;
            foreach (var boss in bosses)
            {
                float away = Vec2.Distance(boss.Position, prop.Position);
                if (away < nearest) (near, nearest) = (boss.Boss.Id, away);
            }
            if (near == null) return GimmickLook.Plain;
            return _propLooks[prop.Id] = GroundArt.LookOf(near);
        }

        // The gimmicks' things already lit when last looked at, so the moment one catches (or rings) is heard once.
        readonly HashSet<int> _propsLit = new HashSet<int>();
        int _lampSounds, _bellSounds, _wedgeSounds, _fogSounds;
        /// <summary>How many of the gimmicks' own sounds were asked for (lamp, bell, wedge, fog), for the playtest.</summary>
        public string GimmickSounds => $"lamp:{_lampSounds} bell:{_bellSounds} wedge:{_wedgeSounds} fog:{_fogSounds}";

        void DrawProps(List<EntityView> bosses)
        {
            _silkCocoon = null;
            _propsSeen.Clear();
            foreach (var prop in _client.Props())
            {
                // The images, puddles and gates of R4b are drawn by themselves (WorldView.Mirror.cs).
                if (IsMirrorProp(prop.Kind)) continue;
                // The void devourer's parts are drawn on it (WorldView.VoidDevourer.cs).
                if (DrawWhaleProp(prop)) continue;
                // The plague marshal's heaps, caps and banner (WorldView.PlagueMarshal.cs).
                if (DrawPlagueProp(prop)) continue;
                // The dream hall's memories and the fighters' shadows (WorldView.OldDemonKing.cs).
                if (DrawDreamProp(prop)) continue;
                // The black knight's standing flagstones (WorldView.BlackKnight.Stones.cs).
                if (DrawKnightSlab(prop)) continue;
                // The ore in the vein eater's belly goes round him (WorldView.VeinEater.cs).
                if (prop.Kind == PropKind.Lode) continue;
                // The red dragon's parts are drawn on it (WorldView.RedDragon.Beats.cs).
                if (DrawDragonProp(prop)) continue;
                // The lava titan's boulders (WorldView.LavaTitan.Rocks.cs).
                if (DrawTitanStone(prop)) continue;
                // The cave warden's pillars (WorldView.Warden.Pillars.cs).
                if (DrawWardenColumn(prop)) continue;
                _propsSeen.Add(prop.Id);
                // A sand pit (R3) lies in the floor as a pit of ground does, as wide as it is.
                if (prop.Kind == PropKind.Pit)
                {
                    DrawPitProp(prop);
                    continue;
                }
                // A player's trap or spring lies flat on the floor (2026-12-02: a trap laid was not seen till it went off).
                if (prop.Kind == PropKind.Snare || prop.Kind == PropKind.Spring)
                {
                    DrawGroundMark(prop);
                    continue;
                }
                if (!_propSprites.TryGetValue(prop.Id, out var sprite))
                {
                    sprite = Renderer(_root.transform, "Prop", PropSprite(prop.Kind, 0), Color.white);
                    // A vent is a hole in the floor, under everyone.
                    sprite.sortingOrder = 35;
                    _propSprites[prop.Id] = sprite;
                    _propsKnown[prop.Id] = (Time.time, prop.Kind, prop.Position, prop.Health, -1);
                    // One met already lit makes no sound.
                    if (prop.Lit) _propsLit.Add(prop.Id);
                    // A pillar grinds up out of the floor in a burst of dust (R2b).
                    if (prop.Kind == PropKind.Pillar && KylesGround) DummyRises(new Vector3(prop.Position.X, prop.Position.Y, 0));
                    else if (prop.Kind == PropKind.Pillar)
                    {
                        Impact(new Vector3(prop.Position.X, prop.Position.Y, 0), 0.6f);
                        Hear(Sound.PillarRise, new Vector3(prop.Position.X, prop.Position.Y, 0), 0.8f);
                    }
                    // A banner is driven into the floor (R4a).
                    if (prop.Kind == PropKind.Banner) Hear(Sound.BannerPlant, new Vector3(prop.Position.X, prop.Position.Y, 0), 0.8f);
                    if (prop.Kind == PropKind.Drummer) DrummerComes(new Vector3(prop.Position.X, prop.Position.Y, 0));
                }
                var known = _propsKnown[prop.Id];
                var propAt = new Vector3(prop.Position.X, prop.Position.Y, 0);
                bool caught = prop.Lit && _propsLit.Add(prop.Id);
                if (!prop.Lit) _propsLit.Remove(prop.Id);
                // BE7: a lamp catching; a bell tolling (the queen's spire chimes as her crystals do), knocked dully by
                // the blows before the one that rings it; a pick on the titan's wedge.
                if (caught && prop.Kind == PropKind.Lamp)
                {
                    CatchLamp(propAt, LookOf(prop, bosses));
                    _lampSounds++;
                }
                else if (prop.Kind == PropKind.Bell && (caught || prop.Health < known.Health))
                {
                    Hear(LookOf(prop, bosses) == GimmickLook.Queen ? Sound.CrystalChime : Sound.BellToll, propAt, caught ? 1 : 0.45f);
                    _bellSounds++;
                }
                else if (prop.Kind == PropKind.Wedge && prop.Health < known.Health)
                {
                    Hear(Sound.WedgeStrike, propAt, 0.8f);
                    _wedgeSounds++;
                }
                if (prop.Health < known.Health) known.Struck = Time.time;
                known.Health = prop.Health;
                _propsKnown[prop.Id] = known;
                // A pillar and a vein stand among the bodies (by their feet); a pillar rises, a struck vein shakes.
                bool stands = prop.Kind != PropKind.Vent && prop.Kind != PropKind.Plate;
                if (stands) sprite.sortingOrder = FootOrder(prop.Position.Y - prop.Radius * 0.5f);
                float rise = prop.Kind == PropKind.Pillar || prop.Kind == PropKind.Crystal || prop.Kind == PropKind.Banner || prop.Kind == PropKind.Drummer ? Mathf.Clamp01((Time.time - known.Born) / PillarRiseSeconds) : 1;
                float shake = known.Struck >= 0 && Time.time - known.Struck < 0.15f ? Mathf.Sin(Time.time * 80) * 0.05f : 0;
                sprite.transform.localPosition = new Vector3(prop.Position.X + shake, prop.Position.Y - (1 - rise) * prop.Radius, 0);
                sprite.transform.localScale = new Vector3(1, Mathf.Max(0.05f, rise), 1);
                bool mirror = prop.Kind == PropKind.Crystal && IsGateTwin(_bossInView?.Id);
                int cracks = prop.Kind != PropKind.Vein && prop.Kind != PropKind.Egg ? 0 : prop.Health < 85 ? 2 : prop.Health < 170 ? 1 : 0;
                int lit = prop.Kind == PropKind.Crystal ? Mathf.CeilToInt(Mathf.Max(CrystalLight(prop.Position), QueenLit(prop)) * 4) : prop.Lit && !AwaitsApostle(prop) ? 1 : 0;
                sprite.sprite = PropSprite(prop.Kind, Mathf.FloorToInt(Time.time * 6 + prop.Id) % GroundArt.Frames, cracks, lit, LookOf(prop, bosses));
                // The silk mother's that hangs at one of her pegs is no egg: somebody bound up in her web (WorldView.SilkMother.cs).
                if (prop.Kind == PropKind.Egg && _bossInView?.Id == SilkMotherId && (AtSilkPeg(prop.Position) || (SilkNetNow?.Hangs(prop.Position) ?? false)))
                {
                    int stir = Mathf.FloorToInt(Time.time * 4) % 4;
                    // (Those in the net of her finisher are cut open at a blow or two: they show no cracks.)
                    if (SilkNetNow != null) cracks = 0;
                    sprite.sprite = Sprites.Get($"fx/cocoon/{stir}/{cracks}", () => SpiderArt.CocoonTile(stir, cracks), new Vector2(0.5f, (SpiderArt.CocoonHeight - SpiderArt.CocoonFoot - 0.5f) / SpiderArt.CocoonHeight));
                    if (SilkNetNow == null) _silkCocoon = prop.Position;
                }
                // Which ore a vein is, told by its colour and its lumps before it is broken (WorldView.VeinEater.cs).
                if (prop.Kind == PropKind.Vein) sprite.sprite = OreVeinSprite(OreOfProp(prop), Mathf.FloorToInt(Time.time * 6 + prop.Id) % GroundArt.Frames, cracks);
                // The ghost company's drummer beats its steps (WorldView.GhostCompany.cs).
                if (prop.Kind == PropKind.Drummer) sprite.sprite = PropSprite(prop.Kind, DrummerFrame());
                // The clock's are its own hours' plates (DrawClockHall).
                if (prop.Kind == PropKind.Plate && _clockShown && _bossInView?.Id == ColossusId) sprite.sprite = null;
                // The twins' are Frost's standing mirrors, which grow out of the floor in their own picture.
                if (mirror)
                {
                    int glint = Mathf.FloorToInt(Time.time * 6 + prop.Id) % GroundArt.Frames;
                    int grown = Mathf.CeilToInt(rise * 4);
                    sprite.sprite = Sprites.Get($"fx/gatemirror/{lit > 0}/{glint}/{grown}", () => GateTwinsArt.Mirror(lit > 0, glint, grown / 4f), new Vector2(0.5f, GateTwinsArt.MirrorFloor / (float)GateTwinsArt.MirrorHeight));
                    sprite.transform.localPosition = new Vector3(prop.Position.X + shake, prop.Position.Y, 0);
                    sprite.transform.localScale = Vector3.one;
                }
                // The pillars of Kyle's clearing are his straw dummies (WorldView.HeroKyle.cs).
                if (prop.Kind == PropKind.Pillar && KylesGround)
                {
                    sprite.sprite = DummySprite(DummyLook(propAt), HeroKyleArt.DummyPart.Whole, DummyTint(prop, propAt));
                    sprite.transform.localPosition = new Vector3(prop.Position.X + shake, prop.Position.Y - DummyFoot, 0);
                }
                // A lit crystal's glow is see-through, so the mark round it shows (R4a web check, 2026-11-28: on a phone
                // the lit crystal's glow hid its own circle).
                sprite.color = lit > 0 && prop.Kind == PropKind.Crystal ? new Color(1, 1, 1, 1 - 0.09f * lit) : Color.white;
            }
            DrawWardenFallen();
            foreach (int id in _propSprites.Keys.Where(id => !_propsSeen.Contains(id)).ToList())
            {
                Object.Destroy(_propSprites[id].gameObject);
                _propSprites.Remove(id);
                bool goneQueen = _propLooks.TryGetValue(id, out var goneLook) && goneLook == GimmickLook.Queen;
                _propLooks.Remove(id);
                bool goneUnlit = !_propsLit.Remove(id);
                // Gone: a pillar crumbles, a vein shatters (or is eaten), in dust where it stood.
                if (_propsKnown.TryGetValue(id, out var gone) && gone.Kind == PropKind.Pillar && KylesGround) DummyGone(new Vector3(gone.At.X, gone.At.Y, 0));
                // The one the queen came down on is her seat now; one broken by a blow has told so itself (QueenCrystalBroken).
                else if (_propsKnown.ContainsKey(id) && gone.Kind == PropKind.Crystal && QueenTook(new Vector3(gone.At.X, gone.At.Y, 0)))
                {
                }
                else if (_propsKnown.ContainsKey(id) && gone.Kind != PropKind.Vent && gone.Kind != PropKind.Snare && gone.Kind != PropKind.Spring)
                {
                    var at = new Vector3(gone.At.X, gone.At.Y, 0);
                    Impact(at, gone.Kind == PropKind.Pillar ? 0.9f : 0.5f);
                    // A pillar a charge broke: the crash, and the boss's core laid bare (it stands stunned).
                    bool stunned = _client.Others().Any(e => e.Kind == EntityKind.Boss && !e.IsDead && e.BossState == BossState.Stun);
                    if (gone.Kind == PropKind.Vein) Hear(Sound.VeinCrunch, at, 0.9f);
                    else if (gone.Kind == PropKind.Crystal) Hear(Sound.CrystalShatter, at, 0.9f);
                    else if (gone.Kind == PropKind.Egg) Hear(Sound.EggCrack, at, 0.9f);
                    else if (gone.Kind == PropKind.Banner) Hear(Sound.BannerFall, at, 0.9f);
                    else if (gone.Kind == PropKind.Drummer) DrummerFalls(at);
                    else if (gone.Kind == PropKind.Wedge)
                    {
                        Hear(Sound.WedgeSnap, at, 0.9f);
                        _wedgeSounds++;
                    }
                    // A gimmick's lamps, plates and bells are cleared away when their step is done, without a crash.
                    // The last one of a step is cleared the moment it catches, never seen lit: it is heard here.
                    else if (gone.Kind == PropKind.Lamp)
                    {
                        if (goneUnlit)
                        {
                            CatchLamp(at, goneLook);
                            _lampSounds++;
                        }
                    }
                    else if (gone.Kind == PropKind.Bell)
                    {
                        if (goneUnlit)
                        {
                            Hear(goneQueen ? Sound.CrystalChime : Sound.BellToll, at);
                            _bellSounds++;
                        }
                    }
                    else if (gone.Kind == PropKind.Plate) { }
                    else Hear(Sound.PillarCrash, at, stunned ? 1 : 0.6f);
                    if (gone.Kind == PropKind.Pillar && stunned) Hear(Sound.CoreExposed, at, 0.9f);
                }
                _propsKnown.Remove(id);
                _markBy.Remove(id);
            }
            ClearTitanStones();
        }

        // Whose each trap and spring is (the snapshot does not say: the player nearest to it when first seen).
        readonly Dictionary<int, FxBy> _markBy = new Dictionary<int, FxBy>();

        // A trap or a spring a player laid: flat under everyone, a spring stretched to its reach, faded in.
        void DrawGroundMark(PropState prop)
        {
            bool snare = prop.Kind == PropKind.Snare;
            bool holy = prop.Mark == 1;
            if (!_propSprites.TryGetValue(prop.Id, out var sprite))
            {
                sprite = Renderer(_root.transform, snare ? "Snare" : "Spring", MarkSprite(snare, holy, 0), Color.white);
                sprite.sortingOrder = snare ? 33 : 32;
                _propSprites[prop.Id] = sprite;
                _propsKnown[prop.Id] = (Time.time, prop.Kind, prop.Position, prop.Health, -1);
                _markBy[prop.Id] = ByNearest(new Vector3(prop.Position.X, prop.Position.Y, 0));
            }
            // Thinned with the effects of whoever laid it, never away: one stands in a spring and keeps to a trap.
            sprite.color = new Color(1, 1, 1, InkOf(_markBy.TryGetValue(prop.Id, out var by) ? by : FxBy.Mine, StandingFloor));
            int frame = Mathf.FloorToInt(Time.time * (snare ? 3 : 5) + prop.Id) % GroundArt.Frames;
            sprite.sprite = MarkSprite(snare, holy, frame);
            sprite.transform.localPosition = new Vector3(prop.Position.X, prop.Position.Y, 0);
            float across = snare ? 1 : prop.Radius * 2 * Sprites.PixelsPerUnit / (float)GroundArt.SpringSize;
            float grown = Mathf.Clamp01((Time.time - _propsKnown[prop.Id].Born) / 0.3f);
            sprite.transform.localScale = new Vector3(across * grown, across * grown, 1);
        }

        static Sprite MarkSprite(bool snare, bool holy, int frame) => snare
            ? Sprites.Get($"fx/mark/snare/{frame}", () => GroundArt.Snare(frame), new Vector2(0.5f, 0.5f))
            : Sprites.Get($"fx/mark/spring/{(holy ? "holy" : "water")}/{frame}", () => GroundArt.Spring(frame, holy), new Vector2(0.5f, 0.5f));

        // A standing sand pit: the ground picture of a pit its size, under everyone.
        void DrawPitProp(PropState prop)
        {
            if (!_propSprites.TryGetValue(prop.Id, out var sprite))
            {
                sprite = Renderer(_root.transform, "Pit", GroundSprite(HazardShape.Pit, false, prop.Radius * 2, prop.Radius * 2, prop.Id, 0), Color.white);
                sprite.sortingOrder = 31;
                _propSprites[prop.Id] = sprite;
                _propsKnown[prop.Id] = (Time.time, prop.Kind, prop.Position, prop.Health, -1);
                Impact(new Vector3(prop.Position.X, prop.Position.Y, 0), 0.8f);
            }
            // The antlion's own, in the middle, is drawn whole as its pit (DrawFunnel).
            sprite.enabled = !(_pitAt is Vector2 pit && (pit - new Vector2(prop.Position.X, prop.Position.Y)).magnitude < 1);
            int frame = Mathf.FloorToInt(Time.time * 4 + prop.Id) % GroundArt.Frames;
            sprite.sprite = GroundSprite(HazardShape.Pit, false, prop.Radius * 2, prop.Radius * 2, prop.Id, frame);
            sprite.transform.localPosition = new Vector3(prop.Position.X, prop.Position.Y, 0);
            float grown = Mathf.Clamp01((Time.time - _propsKnown[prop.Id].Born) / 0.6f);
            sprite.transform.localScale = Vector3.one * (0.3f + 0.7f * grown);
        }

        // ---- The cave warden's core overload (AttackShape.Cover, R2b): the shadow behind each pillar is marked on the
        // ground in green, as a warning is, as the only safe ground (World.LayHazards lays it, AttackWarning.Safe).
        // 2026-11-28: shadows drawn by hand as sprites here stood in the right place, size and order and still never
        // showed in the web build; the person: "mark the safe room in green where the shadow is, like an attack's
        // warning". ----

        // Safe ground shown now, for the playtests.
        public int ShadesShown => _marks.Values.Count(m => m.State.Warning == AttackWarning.Safe);

        // A raging boss glows white-hot under itself, pulsing; the moment it starts it flares (SimEventType.Rage).
        void DrawRage(List<EntityView> bosses)
        {
            foreach (var boss in bosses)
            {
                if (!_rageGlows.TryGetValue(boss.Id, out var glow))
                {
                    glow = Renderer(_root.transform, "Rage", Shapes.Circle, Color.clear);
                    glow.sortingOrder = 36;
                    _rageGlows[boss.Id] = glow;
                }
                glow.enabled = boss.Raging;
                if (!boss.Raging) continue;
                glow.transform.localPosition = new Vector3(boss.Position.X, boss.Position.Y, 0);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9);
                glow.transform.localScale = Vector3.one * (boss.Radius * 2.6f + 0.3f * pulse);
                glow.color = new Color(GroundRageColor.r, GroundRageColor.g, GroundRageColor.b, 0.18f + 0.14f * pulse);
            }
            foreach (int id in _rageGlows.Keys.Where(id => bosses.All(b => b.Id != id)).ToList())
            {
                Object.Destroy(_rageGlows[id].gameObject);
                _rageGlows.Remove(id);
            }
        }

        // The rage starting or spent (SimEventType.Rage): words over the boss and a sound.
        void ShowRage(SimEvent e, Vector3 at)
        {
            bool on = e.Amount != 0;
            // The vein eater rages on what it ate (R2b); the lava titan overheats.
            bool eater = _bossInView?.Id == "vein_eater";
            string text = eater ? (on ? "분노!" : "가라앉는다") : on ? "과열!" : "식는다";
            _floating.Add(new Floating { Position = at + new Vector3(0, 1.4f, 0), Text = text, Color = on ? GroundRageColor : new Color(0.7f, 0.7f, 0.75f) });
            Hear(on ? eater ? Sound.Enrage : Sound.Overheat : Sound.Sizzle, at, on ? 0.9f : 0.6f);
            if (on && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
        }
    }
}
