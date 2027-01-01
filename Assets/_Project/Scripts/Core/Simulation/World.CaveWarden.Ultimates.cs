using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The cave warden's two finishers (Docs/BossUltimate.md), both with nothing but the pillars they set up themselves.
    //
    // rockfall: three pillars are laid side by side through its temple, and three times the floor is shaken from wall to
    // wall (shatter_1 to shatter_3): only up on one of them it is not felt. Each time the one that was stood on breaks, so
    // it is three, two, one; and in between small ones come down from the roof where one is about to be (stub) and across
    // the way to the next (tip).
    //
    // core_burst: three times its core bursts over the whole of its hall (shatter_a to shatter_c), and there is a fence of
    // laid pillars to stand on: a triangle, a square, and then one line. Each time one more pillar comes up outside the
    // fence, cracked with the gold of its core, that can be broken by blows: it goes over onto the core (fall_key), which
    // is cooled by it, and that burst gets no further than about the warden's own feet.
    public sealed partial class World
    {
        const string WardenTemple = "rockfall", WardenCore = "core_burst";
        public const float TempleBrokenSeconds = 3, CoreBrokenSeconds = 5;
        // What a cooled core's burst still reaches, and how much of its life the pillar that cools it takes to break.
        public const float CooledReach = 3.2f, WardenKeyShare = 0.028f / HealthGrown;
        // Where the pillars that can be broken stand, from the middle.
        const float KeyOut = 7.2f, KeyLineOut = 5.5f;
        // How far from the middle the last line lies, and how far apart the feet of its two are.
        const float LineOut = 4.2f, LineFeet = 2.6f;
        // How far apart the three of the temple lie, and how far on the outer two are, for the middle one starts clear of it.
        const float RowsApart = 3.5f, RowsOn = 4;
        // A small pillar that falls: how long, and how far ahead across the way.
        const float TipLength = 5.5f, TipAhead = 2.4f;

        static partial void CaveWardenUltimates(UltimateBook book)
        {
            book.Add("cave_warden", WardenTemple, new UltimateRule { Last = "shatter_3", Anew = new[] { "shatter_2", "shatter_3" }, DownSeconds = TempleBrokenSeconds });
            book.Add("cave_warden", WardenCore, new UltimateRule { Last = "shatter_c", Anew = new[] { "rise_b", "rise_c" }, DownSeconds = CoreBrokenSeconds });
        }

        internal sealed partial class WardenPillars
        {
            // The pillar that cools the core this time, once it stands; and whether it has been broken, and has fallen on it.
            BossProp _key;
            bool _keyGoes, _cooled;
            Vec2 _keyFrom;
            // The one that breaks under who stands on it, once the shaking has been felt.
            Log _under;
            // The marks that cover all the floor but where one lies up on a pillar.
            readonly HashSet<int> _shatters = new HashSet<int>();
            List<Player> _fighters = new List<Player>();

            // How many times the core has been cooled in this one, and whether it is now; for the tests and the bots.
            internal int Cooled { get; private set; }
            internal bool CoreCooled => _cooled;

            bool Temple => Boss.Attack?.Id == WardenTemple;
            bool Core => Boss.Attack?.Id == WardenCore;

            void BeginsUltimate()
            {
                DropKey();
                (_cooled, _under, Cooled) = (false, null, 0);
            }

            void DropKey()
            {
                if (_key != null) World._props.RemoveAll(p => p.Id == _key.Id);
                (_key, _keyGoes) = (null, false);
            }

            // Null when it is none of theirs.
            List<DeviceSpot> UltimateSpots(BossBeat beat, int run, Player target)
            {
                if (!Temple && !Core) return null;
                var spots = new List<DeviceSpot>();
                if (Is(beat, "tip")) Tip(spots, target);
                else if (Is(beat, "shatter")) spots.Add(new DeviceSpot(Boss.Home, Boss.Facing, _cooled ? CooledReach : 0));
                else if (Is(beat, "key"))
                {
                    _cooled = false;
                    spots.Add(new DeviceSpot(KeySpot(SetOf(beat), target), target.Position - Boss.Home));
                }
                else if (Is(beat, "fall_key"))
                {
                    if (!_keyGoes) return spots;
                    _keyGoes = false;
                    var way = (Boss.Home - _keyFrom).Normalized;
                    spots.Add(new DeviceSpot(_keyFrom, way, Math.Min(FallenLength, Vec2.Distance(_keyFrom, Boss.Home))));
                    var column = new Column { At = _keyFrom, Way = way, Pillar = _key.Id, Stands = true };
                    _asked.Enqueue(hazard => Topple(column, hazard, false));
                }
                else if (Temple && Is(beat, "rise"))
                {
                    // A colonnade: three side by side, the middle one clear of the warden itself.
                    var along = Vec2.FromAngle((Boss.Score?.Any ?? 0) * MathF.PI / 180);
                    foreach (int row in run == 0 ? new[] { -1, 0, 1 } : new int[0])
                        spots.Add(new DeviceSpot(Boss.Home + Left(along) * (row * RowsApart) + along * (row == 0 ? 2.6f : RowsOn - row * FallenLength / 2), along * (row < 0 ? -1 : 1)));
                }
                else if (Core && Is(beat, "rise_c"))
                {
                    // Back to back on a line across the hall, off to one side of whoever it is after.
                    var aside = Vec2.FromAngle((target.Position - Boss.Home).Angle + (Boss.Score?.Side ?? 1) * MathF.PI / 2);
                    var along = Left(aside);
                    if (run == 0)
                        foreach (int end in new[] { -1, 1 }) spots.Add(new DeviceSpot(Boss.Home + aside * LineOut + along * (end * LineFeet / 2), along * end));
                }
                else return null;
                return spots;
            }

            // Down across the way from whoever it is after to the next pillar there is to stand on.
            void Tip(List<DeviceSpot> spots, Player target)
            {
                var next = _logs.Where(l => l.Prop != null && !Lies(l, target.Position)).OrderBy(l => Vec2.Distance(l.At, target.Position)).FirstOrDefault();
                var way = (next?.At ?? Boss.Home) - target.Position;
                way = way.LengthSquared > 0.01f ? way.Normalized : Boss.Facing;
                var over = Left(way) * (Boss.Score?.Side ?? 1);
                spots.Add(new DeviceSpot(target.Position + way * TipAhead - over * (TipLength / 2), over, TipLength));
            }

            static bool Lies(Log log, Vec2 at)
            {
                var off = at - log.At;
                return MathF.Abs(Vec2.Dot(off, log.Way)) <= log.Length / 2 && MathF.Abs(off.X * log.Way.Y - off.Y * log.Way.X) <= FallenHalf;
            }

            // Outside the fence, halfway between two of its feet, the nearest there is to whoever it is after; past the
            // middle from the last line.
            Vec2 KeySpot(string set, Player target)
            {
                var feet = _columns.Where(c => c.Set == set).ToList();
                if (feet.Count < 3)
                {
                    var line = feet.Count == 2 ? (feet[0].At + feet[1].At) / 2 - Boss.Home : target.Position - Boss.Home;
                    return Boss.Home - line.Normalized * KeyLineOut;
                }
                Vec2 best = Boss.Home;
                float near = float.MaxValue;
                foreach (var foot in feet)
                {
                    float angle = (foot.At - Boss.Home).Angle + MathF.PI / feet.Count, reach = KeyOut;
                    while (reach > 4 && !Boss.Arena.Holds(Boss.Home + Vec2.FromAngle(angle) * reach, -1)) reach -= 0.25f;
                    var at = Boss.Home + Vec2.FromAngle(angle) * reach;
                    float far = Vec2.Distance(at, target.Position);
                    if (far < near) (best, near) = (at, far);
                }
                return best;
            }

            // It lands; false when that is not the ultimate's own to say.
            bool UltimateLanded(Hazard hazard, BossBeat beat)
            {
                if (!Temple && !Core) return false;
                if (Is(beat, "key"))
                {
                    DropKey();
                    _keyFrom = hazard.Position;
                    _key = new BossProp(World._nextId++, Boss.Id, PropKind.Pillar, _keyFrom, PropRadius(PropKind.Pillar), Math.Max(1, Boss.MaxHealth * WardenKeyShare), World.Tick + Ticks(WardenPillarSeconds)) { Lit = true };
                    World._props.Add(_key);
                    return true;
                }
                if (Is(beat, "shatter"))
                {
                    DropKey();
                    if (Temple && !Is(beat, "shatter_3")) _under = Trodden();
                    else _breaks = true;
                    _cooled = false;
                    return true;
                }
                if (Is(beat, "fall_key"))
                {
                    _key = null;
                    _cooled = true;
                    Cooled++;
                    // The burst already on its way shrinks to what is left of it.
                    foreach (var burst in World._hazards.Where(h => h.Source == Boss.Id && h.SparesLying && h.ResolveTick > World.Tick)) burst.Size = Math.Min(burst.Size, CooledReach);
                }
                return false;
            }

            // The one most of them stand on; with nobody up on any, the nearest to whoever it is after.
            Log Trodden()
            {
                var down = _logs.Where(l => l.Prop != null).ToList();
                if (down.Count == 0) return null;
                var most = down.OrderByDescending(l => _fighters.Count(p => !p.IsDead && Lies(l, p.Position))).First();
                if (_fighters.Any(p => !p.IsDead && Lies(most, p.Position))) return most;
                var after = _fighters.FirstOrDefault(p => p.Id == Boss.TargetId) ?? _fighters.FirstOrDefault();
                return after == null ? down[0] : down.OrderBy(l => Vec2.Distance(l.At, after.Position)).First();
            }

            void WorkUltimate(List<Player> fighters)
            {
                _fighters = fighters;
                if (_under != null)
                {
                    Remove(_under);
                    _under = null;
                }
                // A phase that breaks into it takes its pillars away, and so what only they keep one from.
                if (!Temple && !Core && _shatters.Count > 0)
                {
                    World._hazards.RemoveAll(h => _shatters.Contains(h.Id) && h.ResolveTick > World.Tick);
                    _shatters.Clear();
                }
                if (_key == null) return;
                if (!Core || Boss.Score == null) DropKey();
                else if (_key.Health <= 0 && _key.MaxHealth > 0)
                {
                    // Broken through: it stands a moment longer, and can no longer be struck.
                    _key = new BossProp(_key.Id, Boss.Id, PropKind.Pillar, _keyFrom, _key.Radius, 0, World.Tick + Ticks(WardenPillarSeconds)) { Lit = true };
                    World._props.Add(_key);
                    _keyGoes = true;
                }
                else if (World._props.All(p => p.Id != _key.Id)) (_key, _keyGoes) = (null, false);
            }
        }
    }
}
