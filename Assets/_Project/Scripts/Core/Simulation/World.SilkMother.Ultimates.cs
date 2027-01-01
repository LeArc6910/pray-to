using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The silk mother's two finishers (Docs/BossUltimate.md).
    //
    // thread_drop: she hangs from the roof over the middle of the room and a thread runs from there to everyone. Four pegs
    // are driven (stake), the threads are drawn tight through whoever is at their ends (taut), and she comes down at the end
    // of the one's she is at (fall). Whoever has gone round behind a peg has wound the thread on it, and the end of it is
    // the peg. Where she lands every thread there is shakes: all the floor but close round her (quake), then along each
    // thread from her to the pegs that stand and back through everyone (strum), and later in the fight she drops once more
    // where she is (thud). Each time a peg is gone after it, and the ground close round her is less.
    //
    // web_burst: she sits in the middle of a net over the whole room, eight ways round. One of them she tears (tear), and
    // the net shakes from the far side round to it both ways, one after another (wave), and then all of it at once but
    // where it is torn (flood). Where a cocoon has been cut open the shaking goes no farther, and what lies between there
    // and the tear is spared as well. Three cocoons the first time, then two, then one.
    public sealed partial class World
    {
        const string ThreadDrop = "thread_drop", WebBurst = "web_burst";
        public const float DropBrokenSeconds = 3, WebBrokenSeconds = 5;
        // Of the three times she comes down, how many onto a peg break the first.
        public const int DropsOnPegs = 2;
        // Pegs of the hanging threads, and how near a peg a thread must run to be wound on it.
        public const int DropPegs = 4;
        public const float WindReach = 0.75f;
        // The net's ways round are its cells' (WebWays). How far out on one a cocoon hangs, and what it takes to cut open.
        public const float SacOut = 5.5f, SacRadius = 0.6f, SacShare = 0.01f / HealthGrown;
        // The web one is left standing in as the net is spun, and the one she leaves where she came down.
        const float FootWeb = 2f, FootWebSeconds = 2.4f, DropWeb = 2.4f;

        static partial void SilkMotherUltimates(UltimateBook book)
        {
            book.Add("silk_mother", ThreadDrop, new UltimateRule
            {
                Last = "quake3",
                Anew = new[] { "taut2", "taut3" },
                DownSeconds = DropBrokenSeconds,
                Broken = (world, boss, struck, party) =>
                {
                    if (!(boss.Device is SilkThreads threads) || threads.OnPegs < DropsOnPegs) return false;
                    // Hauled down with it: what was still marked of the drop does not come.
                    int cause = CauseOf(boss, ThreadDrop);
                    world._hazards.RemoveAll(h => h.Source == boss.Id && h.Cause == cause && !h.Lingers && h.ResolveTick >= world.Tick);
                    return true;
                },
            });
            book.Add("silk_mother", WebBurst, new UltimateRule { Last = "flood3", Anew = new[] { "tear2", "tear3" }, DownSeconds = WebBrokenSeconds });
        }

        // Whether a thread from up there to someone runs round this peg (the screen asks the same of what it is shown).
        public static bool Winds(Vec2 from, Vec2 person, Vec2 peg) =>
            Vec2.Distance(from, person) > Vec2.Distance(from, peg) + 0.2f && Vec2.Distance(OnStrand(from, person, peg), peg) < WindReach;

        // Which of the net's ways someone is on, counted from the torn one, both ways alike: 0 is the tear, 4 over against it.
        public static int WebWay(Vec2 tear, Vec2 way)
        {
            float turned = MathF.Atan2(tear.X * way.Y - tear.Y * way.X, Vec2.Dot(tear, way));
            return (int)MathF.Round(turned / (2 * MathF.PI / WebWays));
        }

        internal sealed partial class SilkThreads
        {
            // Whose thread is wound on which peg, till she has come down by it.
            readonly Dictionary<int, SilkPeg> _wound = new Dictionary<int, SilkPeg>();
            Vec2 _fell;
            SilkPeg _under;
            // The torn way, and the cocoons by the way they hang on.
            Vec2 _tear;
            readonly List<(BossProp Sac, int Way)> _sacs = new List<(BossProp, int)>();
            readonly List<int> _cut = new List<int>();

            // What a landing leaves to be done to the webs on the ground once all marks of the tick are through.
            Vec2? _webAt;
            readonly List<Vec2> _burst = new List<Vec2>();

            // Times she has come down on a peg in this one.
            public int OnPegs { get; private set; }
            public IReadOnlyDictionary<int, SilkPeg> Wound => _wound;
            public IEnumerable<BossProp> Sacs => _sacs.Select(s => s.Sac);

            bool Hangs => Boss.Attack?.Id == ThreadDrop;
            bool Nets => Boss.Attack?.Id == WebBurst;

            void BeginsUltimate(BossAttack attack)
            {
                PutAway();
                if (attack.Id != ThreadDrop && attack.Id != WebBurst) return;
                // All she had about is gathered in first.
                if (_cocoon != null) World._props.Remove(_cocoon);
                _cocoon = null;
                _held = null;
                _spins = World.Tick + Ticks(CocoonAgain);
                Pegs.Clear();
                _stale = true;
                _humUntil = 0;
                OnPegs = 0;
                _fell = Boss.Home;
                _tear = Boss.Facing;
                if (attack.Id == WebBurst) Go(Boss.Home, World.Tick + Ticks(attack.Telegraph * 0.6f), SwingSeconds);
            }

            void PutAway()
            {
                foreach (var (sac, _) in _sacs) World._props.Remove(sac);
                _sacs.Clear();
                _cut.Clear();
                _wound.Clear();
                _under = null;
                _webAt = null;
            }

            // Null when it is none of theirs.
            IReadOnlyList<DeviceSpot> UltimateSpots(BossBeat beat, int run, Player target)
            {
                if (Hangs)
                {
                    if (Is(beat, "stake"))
                    {
                        float first = Way(Boss.Home, target.Position).Angle + MathF.PI / DropPegs;
                        return Enumerable.Range(0, DropPegs).Select(i => new DeviceSpot(Boss.Home, Vec2.FromAngle(first + i * 2 * MathF.PI / DropPegs))).ToList();
                    }
                    if (Is(beat, "taut"))
                        return World.Fighters(Boss).Select(p =>
                        {
                            var from = _wound.TryGetValue(p.Id, out var peg) ? peg.At : Boss.Home;
                            var way = Way(from, p.Position);
                            return new DeviceSpot(from, way, Taut(from, way, beat.Size, p.Position));
                        }).ToList();
                    if (Is(beat, "fall"))
                    {
                        _under = _wound.TryGetValue(target.Id, out var peg) ? peg : null;
                        _fell = Boss.Arena.Keep(_under?.At ?? target.Position, Boss.Definition.Radius);
                        return new[] { new DeviceSpot(_fell, Way(Boss.Position, _fell)) };
                    }
                    // And back again, through whoever is about.
                    if (Is(beat, "strum") && run > 0)
                        return World.Fighters(Boss).Select(p =>
                        {
                            var way = Way(_fell, p.Position);
                            return new DeviceSpot(_fell, way, Taut(_fell, way, beat.Size, p.Position));
                        }).ToList();
                    if (Is(beat, "strum"))
                        return Pegs.Where(p => Vec2.Distance(p.At, _fell) > PegApart).Select(p =>
                        {
                            var way = Way(_fell, p.At);
                            return new DeviceSpot(_fell, way, Taut(_fell, way, beat.Size, p.At));
                        }).ToList();
                    if (Is(beat, "quake") || Is(beat, "thud")) return new[] { new DeviceSpot(_fell, Boss.Facing) };
                    return null;
                }
                if (!Nets) return null;
                float step = 2 * MathF.PI / WebWays;
                Vec2 On(float way) => Vec2.FromAngle(_tear.Angle + way * step);
                if (Is(beat, "tear")) return new[] { new DeviceSpot(Boss.Home, beat.Id == "tear1" ? Way(Boss.Home, target.Position) : _tear) };
                if (Is(beat, "wave"))
                {
                    var spots = new List<DeviceSpot>();
                    int way = WebWays / 2 - run;
                    if (way <= 0) return spots;
                    // From over against the tear, both ways, and on each side only as far as the first one cut open.
                    foreach (int side in way == WebWays / 2 ? new[] { 1 } : new[] { 1, -1 })
                        if (way > Spared(side)) spots.Add(new DeviceSpot(Boss.Home, On(way * side)));
                    return spots;
                }
                if (Is(beat, "flood"))
                {
                    // Round from the edge of what is spared on one side to the edge of it on the other.
                    float left = Spared(1) * 360f / WebWays, right = Spared(-1) * 360f / WebWays, wide = beat.Width - left - right;
                    return new[] { new DeviceSpot(Boss.Home, Vec2.FromAngle(_tear.Angle + MathF.PI + (left - right) / 2 * MathF.PI / 180), 0, Math.Max(10, wide)) };
                }
                if (Is(beat, "core")) return new[] { new DeviceSpot(Boss.Home, Boss.Facing) };
                if (Is(beat, "hunt"))
                    return World.Fighters(Boss).Select(p =>
                    {
                        var way = Way(Boss.Home, p.Position);
                        return new DeviceSpot(Boss.Home, way, Taut(Boss.Home, way, beat.Size, p.Position));
                    }).ToList();
                if (Is(beat, "webs")) return World._hazards.Where(h => h.Source == Boss.Id && h.Shape == HazardShape.Web).Select(h => new DeviceSpot(h.Position, h.Direction, h.Size + PluckReach)).ToList();
                return null;
            }

            // How far a thread is drawn from there: over whatever stands between to the one it is meant for, and on to the next
            // wall past them. It hangs from the roof, so the short walls about the room and the doorway hide nobody from it:
            // it goes wherever in the fight one can stand (ArenaMargin).
            float Taut(Vec2 from, Vec2 way, float most, Vec2 to)
            {
                float far = 0, meant = Vec2.Distance(from, to);
                for (float along = 0.5f; along <= most; along += 0.5f)
                {
                    var at = from + way * along;
                    if (Boss.Arena.Holds(at, 0) || Boss.Arena.Holds(at, ArenaMargin) && !World.Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y))) far = along;
                    else if (far > 0 && along > meant) break;
                }
                return Math.Max(2, far);
            }

            // How many ways from the tear are spared on that side: up to the farthest cut open.
            int Spared(int side) => _cut.Where(w => Math.Sign(w) == side).Select(Math.Abs).DefaultIfEmpty(0).Max();

            void UltimateLaid(Hazard hazard, BossBeat beat)
            {
                if (Hangs)
                {
                    if (Is(beat, "fall")) Go(_fell, hazard.ResolveTick, GlideSeconds);
                    return;
                }
                if (!Nets) return;
                if (Is(beat, "tear"))
                {
                    _tear = hazard.Direction;
                    Hang(4 - (beat.Id[beat.Id.Length - 1] - '0'));
                    if (beat.Id != "tear1") return;
                    int cause = CauseOf(Boss, WebBurst);
                    foreach (var player in World.Fighters(Boss)) World.LayGround(Boss, cause, PoolKind.Web, player.Position, Boss.Facing, FootWeb, 0, FootWebSeconds, 0);
                }
            }

            void UltimateLanded(Hazard hazard, BossBeat beat)
            {
                if (Hangs && Is(beat, "stake"))
                {
                    Drive(hazard.Position);
                    return;
                }
                if (Hangs && Is(beat, "fall"))
                {
                    if (_under != null) OnPegs++;
                    // The one she came down on, or the nearest to where she did, is gone.
                    var gone = _under ?? Pegs.OrderBy(p => Vec2.Distance(p.At, _fell)).FirstOrDefault();
                    if (gone != null) Pegs.Remove(gone);
                    _wound.Clear();
                    _under = null;
                    _stale = true;
                    _webAt = _fell;
                    return;
                }
                if (!Nets) return;
                if (Is(beat, "webs")) _burst.Add(hazard.Position);
                // The net is spun anew: cocoons are gone and what was cut open is whole.
                if (Is(beat, "flood")) PutAway();
            }

            void Hang(int count)
            {
                PutAway();
                foreach (int way in new[] { 2, -2, 3 }.Take(count))
                {
                    var at = Boss.Home + Vec2.FromAngle(_tear.Angle + way * 2 * MathF.PI / WebWays) * SacOut;
                    var sac = new BossProp(World._nextId++, Boss.Id, PropKind.Egg, at, SacRadius, Math.Max(1, Boss.MaxHealth * SacShare));
                    World._props.Add(sac);
                    _sacs.Add((sac, way));
                }
            }

            void WorkUltimate(List<Player> fighters)
            {
                if (_webAt is Vec2 at) World.LayGround(Boss, CauseOf(Boss, ThreadDrop), PoolKind.Web, at, Boss.Facing, DropWeb, 0, BossSheet.BurstWebSeconds, 0);
                _webAt = null;
                foreach (var burst in _burst) World._hazards.RemoveAll(h => h.Source == Boss.Id && h.Shape == HazardShape.Web && Vec2.Distance(h.Position, burst) < 0.05f);
                _burst.Clear();
                if (_sacs.Count > 0 && !Nets) PutAway();
                for (int i = _sacs.Count - 1; i >= 0; i--)
                {
                    if (World._props.Contains(_sacs[i].Sac)) continue;
                    _cut.Add(_sacs[i].Way);
                    _sacs.RemoveAt(i);
                }
                if (!Hangs)
                {
                    _wound.Clear();
                    return;
                }
                foreach (var player in fighters)
                {
                    if (_wound.ContainsKey(player.Id)) continue;
                    var peg = Pegs.FirstOrDefault(p => Winds(Boss.Home, player.Position, p.At));
                    if (peg != null) _wound[player.Id] = peg;
                }
            }
        }
    }
}
