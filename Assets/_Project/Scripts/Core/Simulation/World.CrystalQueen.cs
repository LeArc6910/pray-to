using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The crystal queen's bent light (Docs/Bosses.md, 수정 거미 여왕). Her crystals are cut: light that runs into one
    // leaves it another way, at an angle set as she plants it, so where a stroke goes next is read off the crystal it is
    // about to reach and not off whoever it is after. It runs one stroke at a time, crystal to crystal, and out to the
    // wall. A crystal broken bends nothing: the strokes that would have left it are gone, and what comes to it later
    // runs straight on. The beats that are hers (from=device) are told apart by name.
    public sealed partial class World
    {
        // How long a crystal she plants stands, and the least room one keeps to the wall and to her.
        public const float QueenCrystalSeconds = 9;
        const float QueenWallRoom = 1.6f, QueenBodyRoom = 1.1f;

        internal sealed class QueenLight : BossDevice
        {
            sealed class Facet
            {
                public Vec2 At;
                public BossProp Crystal;
                public bool Broken, Marked;
            }

            // The crystals of the attack under way, in the order the light reaches them, and how it runs over them.
            readonly List<Facet> _facets = new List<Facet>();
            readonly List<int> _path = new List<int>();
            // Which way it leaves the last.
            Vec2 _out;
            bool _fromCrown;
            // The marks that leave a crystal, by that crystal's place.
            readonly Dictionary<int, int> _leaving = new Dictionary<int, int>();
            // For each spot last given, the crystal its marks leave (-1 for none).
            readonly List<(Vec2 At, int Facet)> _given = new List<(Vec2, int)>();
            // Those she planted herself; the prison's are not hers to clear.
            readonly List<BossProp> _planted = new List<BossProp>();
            Vec2 _middle, _way, _began;
            int _side = 1;

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);

            Vec2 Turned(Vec2 way, float degrees) => Vec2.FromAngle(way.Angle + _side * degrees * MathF.PI / 180);

            // In from the wall, and clear of her.
            Vec2 Room(Vec2 at)
            {
                at = KeepOnFloor(Boss, at, QueenWallRoom);
                var off = at - Boss.Position;
                float least = Boss.Definition.Radius + PropRadius(PropKind.Crystal) + QueenBodyRoom;
                if (off.Length < least) at = Boss.Position + (off.Length > 0.05f ? off.Normalized : _way) * least;
                return at;
            }

            void Cut(params Vec2[] spots)
            {
                foreach (var at in spots) _facets.Add(new Facet { At = Room(at) });
            }

            public override void Begins(BossAttack attack)
            {
                var target = World.FindPlayer(Boss.TargetId);
                _middle = target?.Position ?? Boss.Home;
                _began = Boss.Position;
                _way = Vec2.Distance(_middle, _began) > 0.5f ? (_middle - _began).Normalized : Boss.Facing;
                _side = Boss.Score?.Side ?? 1;
                _facets.Clear();
                _path.Clear();
                _leaving.Clear();
                _fromCrown = true;
                var across = Turned(_way, 90);
                switch (attack.Id)
                {
                    case "web_quake":
                        // A zigzag: to one side of them, across them, across again behind them, and out.
                        Shatter();
                        Cut(_middle - across * 3.8f - _way * 0.8f, _middle + across * 3.8f + _way * 0.8f, _middle - across * 3.2f + _way * 4.4f);
                        _path.AddRange(new[] { 0, 1, 2 });
                        _out = Turned(_way, 100);
                        break;
                    case "resonance":
                        Shatter();
                        for (int i = 0; i < 4; i++) Cut(_middle + Turned(_way, 45 + 90 * i) * 4.2f);
                        break;
                    case "crystal_cross":
                        Shatter();
                        Cut(_middle - across * 3.4f, _middle + across * 3.4f + _way * 1.5f);
                        _path.AddRange(new[] { 0, 1 });
                        _out = _way;
                        break;
                    case "venom_share":
                        Shatter();
                        Cut(_middle - across * 5.4f, _middle + across * 5.4f);
                        break;
                    case "shard_hail":
                        Shatter();
                        Cage();
                        _fromCrown = false;
                        break;
                    case "prison":
                        // Out of the way of those the prison raises itself.
                        Shatter();
                        _fromCrown = false;
                        break;
                }
            }

            void Shatter()
            {
                foreach (var crystal in _planted) World._props.Remove(crystal);
                _planted.Clear();
            }

            // The prison's crystals as they stand, or as they are about to, round the middle one after another.
            void Cage()
            {
                if (_facets.Count > 0) return;
                var spots = World._hazards.Where(h => h.Source == Boss.Id && h.RaisesCrystal && h.ResolveTick >= World.Tick).Select(h => h.Position).ToList();
                if (spots.Count == 0) spots = World.PropsOf(Boss, PropKind.Crystal).Where(p => !_planted.Contains(p)).Select(p => p.Position).ToList();
                if (spots.Count == 0 && World._forcing)
                {
                    // The playtests' asked for without the prison before it: it raises its own.
                    float reach = FloorRadius(Boss) * CageShare;
                    for (int i = 0; i < CageCrystals; i++)
                    {
                        var crystal = World.RaiseProp(Boss, PropKind.Crystal, Boss.Arena.Out(Vec2.FromAngle(_way.Angle + (i + 0.5f) * 2 * MathF.PI / CageCrystals), reach), QueenCrystalSeconds);
                        if (crystal == null) continue;
                        _planted.Add(crystal);
                        spots.Add(crystal.Position);
                    }
                }
                foreach (var at in spots.OrderBy(s => (s - Boss.Home).Angle)) _facets.Add(new Facet { At = at });
            }

            DeviceSpot From(int facet, Vec2 at, Vec2 way, float size = 0)
            {
                _given.Add((at, facet));
                return new DeviceSpot(at, way, size);
            }

            // Stroke number of the light as it runs now: from the crown to the first crystal, from each to the next, and
            // from the last out to the wall. What would leave a broken one is not there; what comes to one runs on.
            DeviceSpot? Stroke(int number)
            {
                int from = number - (_fromCrown ? 1 : 0), to = from + 1;
                if (from >= _path.Count || from >= 0 && _facets[_path[from]].Broken) return null;
                var at = from < 0 ? Boss.Position : _facets[_path[from]].At;
                var goal = to < _path.Count ? _facets[_path[to]] : null;
                if (goal == null && !_fromCrown) return null;
                var way = goal == null ? _out : (goal.At - at).Normalized;
                bool ends = goal != null && !goal.Broken;
                return From(from < 0 ? -1 : _path[from], at, way, ends ? Vec2.Distance(goal.At, at) : ToWall(Boss, at, way, 26));
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var spots = new List<DeviceSpot>();
                _given.Clear();
                if (Is(beat, "plant")) foreach (var facet in _facets) spots.Add(new DeviceSpot(facet.At, _way));
                else if (Is(beat, "ray"))
                {
                    if (Stroke(run) is DeviceSpot stroke) spots.Add(stroke);
                }
                else if (Is(beat, "back"))
                {
                    // The whole of it at once.
                    for (int i = 0; i <= _path.Count; i++)
                        if (Stroke(i) is DeviceSpot stroke) spots.Add(stroke);
                }
                else if (Is(beat, "split"))
                {
                    int at = run % Math.Max(1, _facets.Count);
                    if (at < _facets.Count && !_facets[at].Broken) spots.Add(From(at, _facets[at].At, _way));
                }
                else if (Is(beat, "prism"))
                {
                    for (int i = 0; i < _facets.Count; i++)
                        if (!_facets[i].Broken) spots.Add(From(i, _facets[i].At, (_middle - _facets[i].At).Normalized));
                }
                else if (Is(beat, "tone") || Is(beat, "echo"))
                {
                    int at = Is(beat, "echo") ? _facets.Count - 1 - run : run;
                    if (at >= 0 && at < _facets.Count && !_facets[at].Broken) spots.Add(From(at, _facets[at].At, _way));
                }
                else if (Is(beat, "chord"))
                {
                    // All of them together: what they leave is the spot between them.
                    for (int i = 0; i < _facets.Count; i++)
                        if (!_facets[i].Broken) spots.Add(From(i, _facets[i].At, _way));
                }
                else if (Is(beat, "cut"))
                {
                    // Three cuts round the spot it began at, a triangle; turned over by the sheet's turn.
                    float room = beat.Out;
                    for (int i = 0; i < 3; i++)
                    {
                        var out_ = Turned(_way, beat.Angle + 120 * i + (Is(beat, "cutback") ? 60 : 0));
                        var along = new Vec2(-out_.Y, out_.X);
                        spots.Add(new DeviceSpot(_middle + out_ * CutRoom - along * (beat.Size / 2 + room), along));
                    }
                }
                else if (Is(beat, "heart")) spots.Add(new DeviceSpot(_middle, _way));
                else if (Is(beat, "glance")) spots.Add(Glance(run));
                else if (Is(beat, "part")) Part(run, spots);
                else if (Is(beat, "wall"))
                {
                    Cage();
                    int n = _facets.Count;
                    if (n > 1 && run < n && !_facets[run].Broken) spots.Add(Between(run, (run + 1) % n));
                }
                else if (Is(beat, "flash"))
                {
                    // All of the wall at once.
                    for (int i = 0; i < _facets.Count && _facets.Count > 1; i++)
                        if (!_facets[i].Broken) spots.Add(Between(i, (i + 1) % _facets.Count));
                }
                else if (Is(beat, "star"))
                {
                    // Over every other of the six: three strokes, then the other three.
                    int n = _facets.Count;
                    if (n > 2 && run < n)
                    {
                        int at = n % 2 == 1 ? run * 2 % n : (run % (n / 2) * 2 + run / (n / 2)) % n;
                        if (!_facets[at].Broken) spots.Add(Between(at, (at + 2) % n));
                    }
                }
                else if (Is(beat, "odd") || Is(beat, "even"))
                {
                    for (int i = Is(beat, "odd") ? 1 : 0; i < _facets.Count; i += 2)
                        if (!_facets[i].Broken) spots.Add(From(i, _facets[i].At, _way));
                }
                else if (Is(beat, "bloom"))
                {
                    // Out of the middle of each of the walls that still stand.
                    for (int i = 0; i < _facets.Count && _facets.Count > 1; i++)
                        if (!_facets[i].Broken)
                        {
                            var half = (_facets[i].At + _facets[(i + 1) % _facets.Count].At) * 0.5f;
                            spots.Add(From(i, half, (half - Boss.Home).Normalized));
                        }
                }
                else if (Is(beat, "flare"))
                {
                    for (int i = 0; i < _facets.Count; i++)
                        if (!_facets[i].Broken) spots.Add(From(i, _facets[i].At, (_facets[i].At - Boss.Home).Normalized));
                }
                return spots;
            }

            // How far aside light leaves the wall it ran into, from the way it came, and how near the wall it turns.
            const float GlanceTurn = 38, GlanceRoom = 0.4f;
            // It turns less far aside, by so much at a time, where it would only clip the wall: no stroke is shorter than
            // GlanceLeast while there is a longer one to be had.
            const float GlanceLess = 6, GlanceLeast = 12;

            // Stroke number of the light that follows her pounce: along where she ran, then aside off the wall it runs
            // into, always to the same hand, so that the other side of the room is the one it leaves alone longest.
            DeviceSpot Glance(int number)
            {
                var (at, way) = (_began, _way);
                float far = Far(at, way);
                for (int i = 0; i < number; i++)
                {
                    at += way * far;
                    var came = way;
                    far = 0;
                    for (float aside = GlanceTurn; aside >= 2 * GlanceLess && far < GlanceLeast; aside -= GlanceLess)
                    {
                        way = Turned(came, 180 - aside);
                        far = Far(at, way);
                    }
                }
                return new DeviceSpot(at, way, far);
            }

            // How far the floor reaches from there: to the wall itself, not a body short of it.
            float Far(Vec2 at, Vec2 way)
            {
                float far = 0;
                for (float along = 0.25f; along <= 40; along += 0.25f)
                    if (Boss.Arena.Holds(at + way * along, -GlanceRoom)) far = along;
                    else if (far > 0) break;
                return Math.Max(2, far);
            }

            // How far the two lights part from each other at each step once they have met, until they run into the crystals
            // they came from.
            const float PartTurn = 36;

            // The crown's two lights met in the middle: out of there, square to the way they came, one the one way and
            // one the other, and each opens in two that part further every time; at the last those of the one and of the
            // other are one again, over the crystals. A crystal broken takes its half along.
            void Part(int run, List<DeviceSpot> spots)
            {
                for (int i = 0; i < _facets.Count; i++)
                {
                    if (_facets[i].Broken) continue;
                    var way = i == 0 ? _way : _way * -1;
                    float apart = Math.Min(run * PartTurn, 90);
                    for (int hand = -1; hand <= (run == 0 || apart >= 90 ? -1 : 1); hand += 2)
                        spots.Add(From(i, _middle + way * 0.2f, Turned(way, hand * apart)));
                }
            }

            // How far off the middle each of the three cuts runs.
            const float CutRoom = 3.4f;

            DeviceSpot Between(int from, int to)
            {
                var at = _facets[from].At;
                var way = (_facets[to].At - at).Normalized;
                return From(from, at, way, _facets[to].Broken ? ToWall(Boss, at, way, 26) : Vec2.Distance(at, _facets[to].At));
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                foreach (var (at, facet) in _given)
                {
                    if (facet < 0 || Vec2.Distance(at, hazard.Position) > 0.05f) continue;
                    _leaving[hazard.Id] = facet;
                    hazard.OfProp = _facets[facet].Crystal?.Id ?? 0;
                    if (beat.Shape == HazardShape.Circle && (Is(beat, "tone") || Is(beat, "echo"))) hazard.Order = run + 1;
                    break;
                }
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                _leaving.Remove(hazard.Id);
                if (!Is(beat, "plant")) return;
                var crystal = World.RaiseProp(Boss, PropKind.Crystal, hazard.Position, QueenCrystalSeconds);
                if (crystal == null) return;
                _planted.Add(crystal);
                foreach (var facet in _facets)
                    if (facet.Crystal == null && Vec2.Distance(facet.At, crystal.Position) < 0.6f) facet.Crystal = crystal;
            }

            // What has risen where it was to, and what has been broken since.
            public override void Work(List<Player> fighters)
            {
                for (int i = 0; i < _facets.Count; i++)
                {
                    var facet = _facets[i];
                    if (facet.Broken) continue;
                    facet.Crystal ??= World.PropsOf(Boss, PropKind.Crystal).FirstOrDefault(p => Vec2.Distance(p.Position, facet.At) < 0.6f);
                    if (facet.Crystal == null) continue;
                    facet.Broken = !World._props.Contains(facet.Crystal);
                    // Marks shown before it had risen go with it as well.
                    if (!facet.Marked)
                        foreach (var hazard in World._hazards)
                            if (_leaving.TryGetValue(hazard.Id, out int of) && of == i) hazard.OfProp = facet.Crystal.Id;
                    facet.Marked = true;
                }
            }

            public override void Forget()
            {
                _facets.Clear();
                _path.Clear();
                _leaving.Clear();
                _planted.Clear();
            }
        }
    }
}
