using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The tide serpent's two finishers (Docs/BossUltimate.md). Both bring water of their own, however the attack before
    // left it, and both reach past the hall, through its door and over the room before it.
    //
    // tsunami: a wave after another comes in from another wall, and none of them leaves again (sea). Whenever one breaks,
    // all that is under water already is struck with it: half the room is dry, then a third, then one spot. Spouts stand
    // up round it (spire), it goes under as well (well), and then all of the water runs out at once over everything but
    // it (drain).
    //
    // abyss_roar: what is under water and what is not burst in turn (wet, dry) and then the edge between them (brim); the
    // sea comes in from another wall and both come again, nearer together (sea, dry2). A mouth opens on the land and what
    // comes out of it runs over all of the room: there is only the way through it (maw, gape). Then its body swims
    // through the hall in an S (body), and all is struck but the insides of its bends (roar), and once more bent the
    // other way.
    public sealed partial class World
    {
        const string SerpentTsunami = "tsunami", SerpentRoar = "abyss_roar";
        public const float RoarBrokenSeconds = 3, TsunamiBrokenSeconds = 5;
        // How far what it floods reaches: past its hall, through the door and over the room before it.
        public const float SerpentFar = 34;

        static partial void TideSerpentUltimates(UltimateBook book)
        {
            book.Add("tide_serpent", SerpentRoar, new UltimateRule { Last = "roar2", Anew = new[] { "sea", "body" }, DownSeconds = RoarBrokenSeconds });
            book.Add("tide_serpent", SerpentTsunami, new UltimateRule { Last = "drain", Anew = new[] { "sea2", "sea3" }, DownSeconds = TsunamiBrokenSeconds });
        }

        internal sealed partial class SerpentTide
        {
            // How far from the middle of the last dry spot each wave comes to a stand, one after another, how far that
            // middle is from the hall's, and how much of it has to be clear of walls.
            static readonly float[] Stands = { 1.8f, 2.4f, 2.6f, 2.2f, 1.8f };
            const float Astray = 2.8f, Clear = 2.5f;
            // The bends of its great S: how far out, how long there and back, and how much of the inside of one is safe,
            // along it and out from the line it winds about.
            public const float GreatBend = 5, GreatWave = 16, PocketAlong = 4, PocketOut = 3.6f;
            const int GreatLengths = 1, Pockets = 3;
            // How far out from the land that is left it lies in a wave of its tsunami: its head over the brim, in reach from there.
            const float Afloat = 1.3f;

            // The waves that have come in so far and the ones that will have: from which side, how far.
            readonly List<(Vec2 Way, float Level)> _piled = new List<(Vec2, float)>(), _piling = new List<(Vec2, float)>();
            readonly Dictionary<int, int> _piles = new Dictionary<int, int>();
            Vec2 _spot;
            // When the last mark laid so far strikes.
            long _finished;
            (Vec2 At, Vec2 Way, int Sense) _great;

            // Where the last dry spot of a tsunami is, and how many waves stand in the room.
            public Vec2 LastSpot => _spot;
            public int Waves => _piled.Count;

            bool Finishing => Boss.Attack?.Id == SerpentTsunami || Boss.Attack?.Id == SerpentRoar;

            void BeginsUltimate(string attack)
            {
                if (_piled.Count > 0) _stale = true;
                _piled.Clear();
                _piling.Clear();
                _piles.Clear();
                _finished = 0;
                if (attack != SerpentTsunami && attack != SerpentRoar) return;
                // Nothing of what stood here before: a tsunami finds all of it dry, the roar half of it under water.
                float level = attack == SerpentTsunami ? -SerpentFar : 0;
                Array.Fill(_levels, level);
                Array.Fill(_coming, level);
                _stale = true;
                var roll = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 10200 + (ulong)Boss.Id);
                _spot = Boss.Home;
                for (int i = 0; i < 24; i++)
                {
                    var at = Boss.Home + Vec2.FromAngle(roll.NextFloat() * 2 * MathF.PI) * (Astray * MathF.Sqrt(roll.NextFloat()));
                    if (!Boss.Arena.Holds(at, 0) || Collision.Overlaps(World.Map, at, Clear)) continue;
                    _spot = at;
                    break;
                }
            }

            // All that lies nearer to the side it comes from than that.
            DeviceSpot Side(Vec2 way, float level) => Between(way, -SerpentFar, level);

            DeviceSpot Between(Vec2 way, float from, float to)
            {
                var along = new Vec2(-way.Y, way.X);
                return new DeviceSpot(Boss.Home + way * ((from + to) / 2) - along * SerpentFar, along, SerpentFar * 2, to - from);
            }

            // Null when it is none of theirs.
            List<DeviceSpot> UltimateSpots(BossBeat beat, int run, Player target)
            {
                if (!Finishing) return null;
                var spots = new List<DeviceSpot>();
                bool tsunami = Boss.Attack.Id == SerpentTsunami;
                switch (NameOf(beat))
                {
                    case "sea" when tsunami:
                    {
                        // The first from beside the player, as the sea lay; the others on round the hall.
                        if (_piling.Count > 0) _way = Vec2.FromAngle(_way.Angle + _side * Round * MathF.PI / 180);
                        _piling.Add((_way, Vec2.Dot(_spot - Boss.Home, _way) - Stands[Math.Min(_piling.Count, Stands.Length - 1)]));
                        // The new one first: it is what its head comes in with.
                        for (int i = _piling.Count - 1; i >= 0; i--) spots.Add(Side(_piling[i].Way, _piling[i].Level));
                        break;
                    }
                    case "spire":
                        // Round it one after another, each across from the last but one step on.
                        spots.Add(new DeviceSpot(_spot, Vec2.FromAngle(_way.Angle + run * 2 * MathF.PI / Math.Max(1, beat.Again))));
                        break;
                    case "well":
                    case "drain":
                        spots.Add(new DeviceSpot(_spot, _way));
                        break;
                    case "sea":
                        _way = Vec2.FromAngle(_way.Angle + _side * Round * MathF.PI / 180);
                        Array.Fill(_coming, beat.Width);
                        spots.Add(Side(_way, _coming[1]));
                        break;
                    case "wet":
                        spots.Add(Side(_way, _coming[1]));
                        break;
                    case "dry":
                        spots.Add(Between(_way, _coming[1], SerpentFar));
                        break;
                    case "brim":
                        spots.Add(Between(_way, _coming[1] - beat.Width / 2, _coming[1] + beat.Width / 2));
                        break;
                    case "maw":
                    case "gape":
                        // Out on the land, away from those the land has just driven into the water.
                        spots.Add(new DeviceSpot(At(_coming[1]), _way * -1));
                        break;
                    case "body":
                    {
                        if (run == 0) Wind(target, beat.Id.EndsWith("2"));
                        float each = Swims * 2 / (beat.Again * GreatLengths);
                        for (int i = 0; i < GreatLengths; i++)
                        {
                            float on = -Swims + (run * GreatLengths + i) * each;
                            spots.Add(Length(GreatAt(on), GreatAt(on + each)));
                        }
                        break;
                    }
                    case "roar":
                        Roar(spots);
                        break;
                    default:
                        return null;
                }
                return spots;
            }

            // Through the hall by where the player is, near enough to its middle that the bends are in it; the second time
            // back again and bent the other way, so that inside is outside.
            void Wind(Player target, bool back)
            {
                if (back)
                {
                    _great = (_great.At, _great.Way * -1, -_great.Sense);
                    return;
                }
                var off = target.Position - Boss.Home;
                if (off.Length > 4) off = off.Normalized * 4;
                _great = (Boss.Home + off, _way, _side);
            }

            Vec2 GreatAt(float on, float share = 1) => _great.At + _great.Way * on + new Vec2(-_great.Way.Y, _great.Way.X) * (_great.Sense * GreatBend * share * MathF.Sin(on * 2 * MathF.PI / GreatWave));

            // The inside of a bend, counted along it: the three nearest the middle of the hall.
            (Vec2 At, int Out) Pocket(int number)
            {
                if (Vec2.Dot(Boss.Home - _great.At, _great.Way) < 0) number--;
                float on = GreatWave * (number * 2 - 1) / 4;
                int to = _great.Sense * (number % 2 == 0 ? -1 : 1);
                return (_great.At + _great.Way * on, to);
            }

            // Whether that is inside one of the bends of its body, where its roar does not reach.
            public bool InBend(Vec2 at)
            {
                for (int i = 0; i < Pockets; i++)
                {
                    var (middle, to) = Pocket(i);
                    var off = at - middle;
                    float outward = Vec2.Dot(off, new Vec2(-_great.Way.Y, _great.Way.X)) * to;
                    if (MathF.Abs(Vec2.Dot(off, _great.Way)) < PocketAlong / 2 && outward > 0 && outward < PocketOut) return true;
                }
                return false;
            }

            // All but the insides of its bends: what lies further out to both sides, what lies between one and the next, and
            // the outside of each.
            void Roar(List<DeviceSpot> spots)
            {
                var way = _great.Way;
                var left = new Vec2(-way.Y, way.X);
                void Block(float from, float to, float right, float leftmost) =>
                    spots.Add(new DeviceSpot(_great.At + way * from + left * ((right + leftmost) / 2), way, to - from, leftmost - right));
                Block(-SerpentFar, SerpentFar, PocketOut, SerpentFar);
                Block(-SerpentFar, SerpentFar, -SerpentFar, -PocketOut);
                float past = -SerpentFar;
                for (int i = 0; i < Pockets; i++)
                {
                    var (middle, to) = Pocket(i);
                    float on = Vec2.Dot(middle - _great.At, way), near = on - PocketAlong / 2, far = on + PocketAlong / 2;
                    Block(past, near, -PocketOut, PocketOut);
                    if (to > 0) Block(near, far, -PocketOut, 0);
                    else Block(near, far, 0, PocketOut);
                    past = far;
                }
                Block(past, SerpentFar, -PocketOut, PocketOut);
            }

            // Whether the beat was one of theirs.
            bool LaidUltimate(Hazard hazard, BossBeat beat, int run)
            {
                if (!Finishing) return false;
                _finished = Math.Max(_finished, hazard.ResolveTick);
                switch (NameOf(beat))
                {
                    case "sea" when Boss.Attack.Id == SerpentTsunami:
                        // It comes in with the wave, and stays in the water it brought.
                        if (_laying.Marks > 1) return true;
                        _piles[hazard.Id] = _piling.Count;
                        Swim(hazard.ResolveTick, _spot - _way * (Stands[Math.Min(_piling.Count, Stands.Length) - 1] + Afloat));
                        return true;
                    case "drain":
                        _piles[hazard.Id] = 0;
                        return true;
                    case "sea":
                        _moves[hazard.Id] = (_way, (float[])_coming.Clone());
                        Swim(hazard.ResolveTick, At(_coming[1] - 3));
                        return true;
                    case "body":
                    {
                        float each = beat.Every / GreatLengths;
                        long there = hazard.ResolveTick - Ticks(each * (GreatLengths - _laying.Marks));
                        if (run == 0 && _laying.Marks == 1) Swim(there - Ticks(each), hazard.Position);
                        Swim(there, hazard.Position + hazard.Direction * hazard.Size);
                        return true;
                    }
                    case "roar" when beat.Id == "roar2":
                        // The last time it comes up amid its own bends, and lies there within reach if it has been in vain.
                        if (_laying.Marks == 1) Swim(hazard.ResolveTick, _great.At);
                        return true;
                    default:
                        return false;
                }
            }

            bool LandedUltimate(Hazard hazard)
            {
                if (!_piles.TryGetValue(hazard.Id, out int waves)) return false;
                _piles.Remove(hazard.Id);
                _piled.Clear();
                _piled.AddRange(_piling.GetRange(0, waves));
                // It runs out all at once, to where the sea always was.
                if (waves == 0)
                {
                    _piling.Clear();
                    _shownWay = _way;
                    Array.Fill(_levels, Ebb);
                    Array.Fill(_coming, Ebb);
                }
                Show();
                return true;
            }

            // While one of its finishers goes on its crabs keep hold of the ground, or the water would take them along: then
            // there is nothing to look at but the finisher.
            void HoldCrabs()
            {
                if (!Finishing || Boss.State != BossState.Announce && Boss.State != BossState.Telegraph && World.Tick > _finished) return;
                foreach (var one in World._enemies)
                {
                    if (!one.FromBoss || one.Definition.Id != "lake_crab" || one.Health <= 0) continue;
                    one.Afflictions.StunTicks = Math.Max(one.Afflictions.StunTicks, 2);
                    World._hazards.RemoveAll(h => h.Source == one.Id && !h.Lingers);
                }
            }

            bool Piled(Vec2 at)
            {
                foreach (var (way, level) in _piled)
                    if (Vec2.Dot(at - Boss.Home, way) < level) return true;
                return false;
            }
        }
    }
}
