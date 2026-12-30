using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The classes' marks the host sends (World.Shown.cs): the chronomancer's fields and stopped time for as long as
    // the host keeps them (a field ended early is gone with it), the clock over a slowed monster, the afterimage behind
    // a body, the eye of foresight and the path a rewind or a leap took, a sand light over the screen while time stands
    // still; notes over a bard with a song on, a flash on the beat and Z over a sleeping monster; a monk slipping a blow;
    // a smoke cloud for its whole time; corpses where they lie and souls flying to the necromancer. Each is drawn by the
    // skill effects' pieces (SkillFx.Mark), started once (a brief mark, by its number) or drawn again every MarkSeconds
    // while the host still sends it. ----
    sealed partial class WorldView
    {
        const float AfterimageGap = 0.15f;
        const int CorpseOrder = 31;
        static readonly Color VeilColor = new Color(0.85f, 0.68f, 0.38f);

        readonly Dictionary<string, float> _shownNext = new Dictionary<string, float>();
        readonly HashSet<string> _shownSeen = new HashSet<string>();
        readonly HashSet<int> _shownStarted = new HashSet<int>();
        readonly HashSet<int> _shownSerials = new HashSet<int>();
        readonly List<SpriteRenderer> _corpseViews = new List<SpriteRenderer>();
        SpriteRenderer _timeVeil;
        float _veil;
        FxBy _veilBy;

        // For the playtests: what is drawn now, and the brief marks seen since the start.
        public int StandingShown { get; private set; }
        public int SmokeShown { get; private set; }
        public int TimeSlowShown { get; private set; }
        public int AfterimagesShown { get; private set; }
        public int ForesightShown { get; private set; }
        public int NotesShown { get; private set; }
        public int ZzShown { get; private set; }
        public int CorpsesShown { get; private set; }
        public bool TimeVeilShown => _veil > 0.01f;
        public int TrailsShown { get; private set; }
        public int BeatsShown { get; private set; }
        public int DodgeGhostsShown { get; private set; }
        public int SoulsShown { get; private set; }

        void DrawStanding()
        {
            var marks = _client.Shown();
            _shownSeen.Clear();
            _shownSerials.Clear();
            int standing = 0, smoke = 0, slowed = 0, afterimages = 0, foresight = 0, notes = 0, asleep = 0, corpses = 0;
            bool stopped = false;
            float now = Time.time;
            HuntBegin();
            AlchemistBegin();
            ArtilleryBegin();
            foreach (var mark in marks)
            {
                if (mark.Serial != 0) _shownSerials.Add(mark.Serial);
                var at = new Vector3(mark.At.X, mark.At.Y, 0);
                bool mine = mark.Subject == _client.PlayerId;
                if (HuntShown(mark, at, mine)) continue;
                if (AlchemistShown(mark, at, mine)) continue;
                if (ArtilleryShown(mark, at, mine)) continue;
                switch (mark.Kind)
                {
                    case ShownKind.SlowField:
                    case ShownKind.HasteField:
                        standing++;
                        Again(mark, at, mark.Kind == ShownKind.SlowField ? SkillFx.MarkSlowField : SkillFx.MarkHasteField, FxRamp.Sand, mine);
                        break;
                    case ShownKind.TimeStop:
                        standing++;
                        stopped = true;
                        _veilBy = mine ? FxBy.Mine : FxBy.Ally;
                        Again(mark, at, SkillFx.MarkTimeStop, FxRamp.Sand, mine);
                        break;
                    case ShownKind.Smoke:
                        smoke++;
                        Again(mark, at, SkillFx.MarkSmoke, FxRamp.Smoke, mine);
                        break;
                    case ShownKind.TimeSlowed:
                        if (OverHead(mark, SkillFx.MarkTimeSlowed, FxRamp.Sand)) slowed++;
                        break;
                    case ShownKind.Foresight:
                        if (OverHead(mark, SkillFx.MarkForesight, FxRamp.Sand)) foresight++;
                        break;
                    case ShownKind.Song:
                        if (OverHead(mark, SkillFx.MarkSong, FxRamp.Violet)) notes++;
                        break;
                    case ShownKind.Asleep:
                        if (OverHead(mark, SkillFx.MarkAsleep, FxRamp.Violet)) asleep++;
                        break;
                    case ShownKind.Afterimage:
                    {
                        var body = Find(mark.Subject);
                        if (body?.Root == null || body.Shape == null) break;
                        afterimages++;
                        if (!Due("a" + mark.Subject, AfterimageGap) || !Feel.SkillFx) break;
                        var fx = AddFx(FxProgram.Cast, SkillFx.MarkAfterimage, body.Position - new Vector3(0, body.Feet, 0),
                            new FxContext { Main = FxRamp.Sand, Lift = body.Feet * Sprites.PixelsPerUnit }, mine);
                        if (fx != null) fx.Ghost = body.Shape.sprite;
                        break;
                    }
                    case ShownKind.Corpse:
                        Corpse(corpses++, at, mark);
                        break;
                    case ShownKind.TimeTrail:
                        if (!_shownStarted.Add(mark.Serial)) break;
                        TrailsShown++;
                        if (Feel.SkillFx)
                        {
                            var to = new Vector3(mark.To.X, mark.To.Y, 0);
                            var way = to - at;
                            AddFx(FxProgram.Cast, SkillFx.MarkTimeTrail, to,
                                new FxContext { Main = FxRamp.Sand, Dir = Mathf.Atan2(way.y, way.x), Length = way.magnitude * Sprites.PixelsPerUnit }, mine);
                        }
                        break;
                    case ShownKind.Beat:
                    {
                        if (!_shownStarted.Add(mark.Serial)) break;
                        BeatsShown++;
                        var body = Find(mark.Subject);
                        if (Feel.SkillFx && body?.Root != null)
                            AddFx(FxProgram.Cast, SkillFx.MarkBeat, body.Position - new Vector3(0, body.Feet, 0), new FxContext { Main = FxRamp.Violet }, mine, body);
                        break;
                    }
                    case ShownKind.Dodge:
                    {
                        if (!_shownStarted.Add(mark.Serial)) break;
                        DodgeGhostsShown++;
                        var body = Find(mark.Subject);
                        if (!Feel.SkillFx || body?.Root == null || body.Shape == null) break;
                        var fx = AddFx(FxProgram.Cast, SkillFx.MarkDodge, body.Position - new Vector3(0, body.Feet, 0),
                            new FxContext { Main = FxRamp.Gold, Lift = body.Feet * Sprites.PixelsPerUnit }, mine, body);
                        if (fx != null) fx.Ghost = body.Shape.sprite;
                        break;
                    }
                    case ShownKind.Soul:
                    {
                        if (!_shownStarted.Add(mark.Serial)) break;
                        SoulsShown++;
                        if (!Feel.SkillFx) break;
                        var body = Find(mark.Subject);
                        var to = body?.Root != null ? body.Position - new Vector3(0, body.Feet, 0) : new Vector3(mark.To.X, mark.To.Y, 0);
                        var way = to - at;
                        AddFx(FxProgram.Cast, SkillFx.MarkSoul, at,
                            new FxContext { Main = FxRamp.Soul, Dir = Mathf.Atan2(way.y, way.x), Length = way.magnitude * Sprites.PixelsPerUnit }, mine);
                        break;
                    }
                }
            }
            for (int i = corpses; i < _corpseViews.Count; i++) _corpseViews[i].enabled = false;
            ArtilleryEnd();
            HuntEnd();
            AlchemistEnd();
            _shownStarted.IntersectWith(_shownSerials);
            if (_shownNext.Count > _shownSeen.Count)
            {
                var gone = new List<string>();
                foreach (var key in _shownNext.Keys)
                    if (!_shownSeen.Contains(key)) gone.Add(key);
                foreach (var key in gone) _shownNext.Remove(key);
            }
            StandingShown = standing;
            SmokeShown = smoke;
            TimeSlowShown = slowed;
            AfterimagesShown = afterimages;
            ForesightShown = foresight;
            NotesShown = notes;
            ZzShown = asleep;
            CorpsesShown = corpses;
            DrawTimeVeil(stopped);
        }

        // Whether a lasting mark is due to be drawn again (and keeps its key while it is sent).
        bool Due(string key, float gap)
        {
            _shownSeen.Add(key);
            if (_shownNext.TryGetValue(key, out float next) && Time.time < next) return false;
            _shownNext[key] = Time.time + gap;
            return true;
        }

        // A mark on the floor where the host says, again every MarkSeconds while it stands.
        void Again(ShownState mark, Vector3 at, string skill, FxRamp ramp, bool mine)
        {
            // (A lasting one is known by where it is, give or take: WorldView.Shown.Hunt.cs, ThingOf.)
            if (mark.Serial == 0) Since(mark, 0);
            if (mark.Serial != 0 ? !Due("s" + mark.Serial, SkillFx.MarkSeconds) || !Feel.SkillFx : !Beat(mark, SkillFx.MarkSeconds)) return;
            var fx = AddFx(FxProgram.Cast, skill, at, new FxContext { Radius = mark.Radius * Sprites.PixelsPerUnit, Main = ramp }, mine);
            if (fx != null) fx.Floor = StandingFloor;
        }

        // A mark over a body's head, following it. False when the body is not in view.
        bool OverHead(ShownState mark, string skill, FxRamp ramp)
        {
            var body = Find(mark.Subject);
            if (body?.Root == null) return false;
            if (Due((int)mark.Kind + "/" + mark.Subject, SkillFx.MarkSeconds) && Feel.SkillFx)
            {
                var fx = AddFx(FxProgram.Cast, skill, body.Position - new Vector3(0, body.Feet, 0),
                    new FxContext { Main = ramp, Lift = (body.Feet + body.Top) * Sprites.PixelsPerUnit + 2 }, mark.Subject == _client.PlayerId, body);
                if (fx != null)
                {
                    fx.Floor = StandingFloor;
                    // Over a monster: whoever put it there is not named, so the nearest player's.
                    if (body.Kind != BodyKind.Player) fx.By = ByNearest(body.Position);
                }
            }
            return true;
        }

        // A corpse on the floor where it lies, one of the bone heaps, thinning out in its last second.
        void Corpse(int index, Vector3 at, ShownState mark)
        {
            if (index == _corpseViews.Count) _corpseViews.Add(Renderer(_root.transform, "Corpse", null, Color.white));
            var view = _corpseViews[index];
            int look = mark.Value % CreatureArt.CorpseLooks;
            view.sprite = Sprites.Centered("corpse_" + look, () => CreatureArt.Corpse(look));
            view.enabled = true;
            view.transform.localPosition = at;
            view.color = new Color(1, 1, 1, Mathf.Clamp01(mark.Left / (float)World.TicksPerSecond) * 0.9f);
            view.sortingOrder = CorpseOrder;
        }

        // While time stands still near the player, a faint sand light over the whole screen.
        void DrawTimeVeil(bool stopped)
        {
            _veil = Mathf.MoveTowards(_veil, stopped ? 0.14f : 0, Time.deltaTime * 0.5f);
            if (_timeVeil == null)
            {
                if (_veil <= 0) return;
                _timeVeil = Renderer(_root.transform, "Time veil", Shapes.Square, Color.clear);
                _timeVeil.transform.localScale = new Vector3(60, 40, 1);
                _timeVeil.sortingOrder = DarkOrder + 4;
            }
            _timeVeil.enabled = _veil > 0;
            var camera = _camera.transform.position;
            _timeVeil.transform.localPosition = new Vector3(camera.x, camera.y, 0) - _root.transform.position;
            _timeVeil.color = new Color(VeilColor.r, VeilColor.g, VeilColor.b, _veil * (0.85f + 0.15f * Mathf.Sin(Time.time * 2)) * InkOf(_veilBy));
        }
    }
}
