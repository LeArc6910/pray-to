using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The player of a film: sees the warning, picks the nearest spot that none of the marks take, walks there, and rolls
    // when something is about to land on them anyway. It reads the same marks the game strikes by (Hazard.Contains), so
    // the spot shown is one the attack really leaves.
    sealed class Dodger
    {
        const float Spare = 0.45f;
        const float Reach = 11;
        readonly World _world;
        readonly Player _player;
        readonly Boss _boss;
        long _seen = -1;

        // How much less each landing counts than the one before it: at 1 a far one weighs as much as the next, at 0 when they
        // land is not looked at, only where the marks are.
        readonly float _fade;

        public Dodger(World world, Player player, Boss boss, float fade = 0.5f)
        {
            _fade = fade;
            _world = world;
            _player = player;
            _boss = boss;
        }

        public Vec2? Goal { get; private set; }

        // A spot to walk to and stay at, whatever is marked (a plate, a moving ring).
        public Vec2? Bound { get; set; }

        // Whether lines turn over this floor for good (a clock's hands): then where to go is looked at ahead of time, turning lines and all.
        bool Turning => _boss.Arena.Form == ArenaForm.Dial;

        // The banner to bring down for the clean ground under it (the plague marshal's), the nearest as they went up: one,
        // and no more once it is down.
        BossProp _banner;
        public BossProp Banner => _banner;
        bool _downed;

        // Where to strike, at the banner within a blade's reach.
        public Vec2? Strike => _banner is BossProp banner && Vec2.Distance(banner.Position, _player.Position) < banner.Radius + 1.5f ? banner.Position - _player.Position : (Vec2?)null;

        void PickBanner()
        {
            if (!_boss.Definition.Swarms) return;
            var standing = _world.Props.Where(p => p.Kind == PropKind.Banner && p.Owner == _boss.Id).ToList();
            if (_banner != null && !standing.Contains(_banner)) (_banner, _downed) = (null, true);
            if (_banner == null && !_downed && standing.Count > 0) _banner = standing.OrderBy(b => Vec2.Distance(b.Position, _player.Position)).First();
        }

        // Where to walk this tick, and whether to roll that way.
        public (Vec2 Move, bool Roll) Step(int reactionTicks)
        {
            if (Turning) return (AmongHands(reactionTicks), false);
            PickBanner();
            var marks = Marks();
            if (marks.Count > 0 && _seen < 0) _seen = _world.Tick;
            if (_seen >= 0 && _world.Tick - _seen >= reactionTicks)
            {
                if (Goal == null ? marks.Count > 0 : marks.Any(h => Strikes(h, Goal.Value, World.PlayerRadius + 0.1f)))
                    Goal = Pick(marks) ?? Goal;
            }
            // A beaten attack: no spot is out of all its marks, so by when each lands (Docs/BossRework.md 3).
            if (ByBeats(reactionTicks) is Vec2 between) Goal = between;
            // Under the night of the dawn (EB5): to the lantern, and beside it while a shadow burns there.
            var lit = _seen >= 0 && _world.Tick - _seen >= reactionTicks ? _world.StandInLight(_player.Position) : null;
            if (lit != null) Goal = lit;
            // Rows of rats one after another: into the gap of the next that has not gone by (its caps are lit from the start).
            if (_boss.Definition.Swarms && !Caps().Any() && _seen >= 0 && _world.Tick - _seen >= reactionTicks && NextGap() is Vec2 gap) Goal = gap;
            var move = Vec2.Zero;
            if (Goal is Vec2 goal && Vec2.Distance(goal, _player.Position) > 0.12f) move = (goal - _player.Position).Normalized;
            if (ShotsNear()) move = AmongShots(move);
            bool roll = _player.RollCooldown == 0 && !_player.Rolling && _seen >= 0 && !Spared() && BotRoll.Threatened(_world, _player, out var away) && Way((lit != null ? null : RollWay(reactionTicks, move)) ?? move, away, out move);
            return (move, roll);
        }

        // Whether all that lands here now passes over the ground stood on (a colour or a dug run it spares): no roll out of it.
        bool Spared()
        {
            var now = _world.Hazards.Where(h => !h.Lingers && h.Damage > 0 && h.ResolveTick - _world.Tick <= BotRoll.Ahead && h.Contains(_player.Position, World.PlayerRadius)).ToList();
            return now.Count > 0 && now.All(h => _world.TintSpares(h, _player.Position));
        }

        // Where the walk to it, and standing there after, is struck by the fewest of the landings to come, the next above
        // all. One landing the roll is ready for may be rolled through.
        Vec2? ByBeats(int reactionTicks)
        {
            var landings = Landings(reactionTicks, _world.Tick);
            return landings.Count == 0 && _banner == null ? null : Least(_player.Position, _world.Tick, landings, _world.Tick + _player.RollCooldown, Goal).To;
        }

        // Which way to roll through what lands now: to where the landings after it can best be walked out of. With none after
        // it, on the way already walked, or any open way for one who stands (without a way there is no roll at all).
        Vec2? RollWay(int reactionTicks, Vec2 move)
        {
            long up = _world.Tick + World.RollTicks;
            var landings = Landings(reactionTicks, _world.Tick + BotRoll.Ahead);
            if (landings.Count == 0 && move.LengthSquared > 0) return null;
            Vec2? best = null;
            float least = float.MaxValue;
            var after = _player.RollCharges;
            after.Spend();
            for (int i = 0; i < 16; i++)
            {
                var way = Vec2.FromAngle(i * MathF.PI / 8);
                var to = _player.Position + way * World.RollDistance;
                if (!Open(_player.Position, to)) continue;
                float cost = Least(to, up, landings, _world.Tick + after.Wait, null).Cost;
                if (cost < least - 0.01f) (best, least) = (way, cost);
            }
            return best;
        }

        // The caps still whole, which keep whoever stands by them from the walls of rats and the floor (the plague marshal's).
        IEnumerable<BossProp> Caps() => _boss.Definition.Swarms ? _world.Props.Where(p => p.Kind == PropKind.Cap && p.Owner == _boss.Id && !p.Lit) : Enumerable.Empty<BossProp>();

        List<IGrouping<long, Hazard>> Landings(int reactionTicks, long after) => _world.Hazards
            .Where(h => _fade > 0 && !(h.Shape == HazardShape.Wave && Caps().Any()) && h.Beat != 0 && !h.Safe && h.Damage > 0 && h.ResolveTick > after && _world.Tick - h.StartTick >= reactionTicks)
            .GroupBy(h => h.ResolveTick).OrderBy(g => g.Key).Take(4).ToList();

        bool Open(Vec2 from, Vec2 to) => _boss.Arena.Holds(to, -0.6f) && Clear(from, to)
            && !_world.Props.Any(p => (p.Kind == PropKind.Nest || p.Kind == PropKind.Cap) && Vec2.Distance(p.Position, to) < p.Radius + World.PlayerRadius + 0.1f);

        (Vec2 To, float Cost) Least(Vec2 from, long tick, List<IGrouping<long, Hazard>> landings, long rollReady, Vec2? kept)
        {
            float speed = _player.MoveSpeed * World.TickSeconds;
            var caps = Caps().ToList();
            float Cost(Vec2 to)
            {
                float far = Vec2.Distance(to, from), weight = 40, cost = far * 0.1f + (kept is Vec2 old && Vec2.Distance(old, to) < 0.3f ? -0.5f : 0) + (_world.BadGround(to) ? 1 : 0);
                bool rolled = false;
                // By a cap while there are any: a wall of rats is by before one gets there.
                if (caps.Count > 0) cost += Math.Max(0, caps.Min(c => Vec2.Distance(c.Position, to)) - World.CapKeeps + 0.2f) * 6;
                if (_banner != null) cost += Math.Max(0, Vec2.Distance(to, _banner.Position) - _banner.Radius - 1) * 1.5f;
                foreach (var landing in landings)
                {
                    var at = far < 1e-3f ? to : Vec2.Lerp(from, to, Math.Clamp(speed * (landing.Key - tick) / far, 0, 1));
                    float over = landing.Max(h => h.Contains(at, World.PlayerRadius + Spare) && !_world.TintSpares(h, at, _player) && !_world.CapSpares(h, at) ? h.Contains(at, World.PlayerRadius + 0.1f) ? 1 : 0.3f : 0);
                    if (over == 1 && !rolled && landing.Key - BotRoll.Ahead >= rollReady) (rolled, over) = (true, 0.15f);
                    cost += over * weight;
                    weight *= _fade;
                }
                return cost;
            }
            var best = kept ?? from;
            float least = Cost(best);
            for (int ring = 0; ring <= 20; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : 32); i++)
                {
                    var to = from + Vec2.FromAngle(i * MathF.PI / 16) * (ring * 0.45f);
                    if (!Open(from, to)) continue;
                    float cost = Cost(to);
                    if (cost < least - 0.01f) (best, least) = (to, cost);
                }
            return (best, least);
        }

        Vec2? NextGap()
        {
            var next = _world.Hazards.Where(h => h.Shape == HazardShape.Wave && !Passed(h)).OrderBy(h => h.ResolveTick).FirstOrDefault();
            if (next == null) return null;
            var spot = next.Position + next.Direction * Vec2.Dot(_player.Position - next.Position, next.Direction);
            Vec2? best = null;
            for (float along = 0; along <= 5 && best == null; along += 0.5f)
                foreach (int side in new[] { 1, -1 })
                {
                    var at = spot + next.Direction * (along * side);
                    if (!_boss.Arena.Holds(at, -0.8f) || Collision.Overlaps(_world.Map, at, World.PlayerRadius) || _world.Props.Any(p => p.Kind == PropKind.Cap && Vec2.Distance(p.Position, at) < p.Radius + World.PlayerRadius + 0.1f)) continue;
                    best = at;
                    break;
                }
            return best;
        }

        // Whether a wall has already gone over where the player is.
        bool Passed(Hazard wave) => Vec2.Dot(_player.Position - World.WaveFront(wave.Position, wave.Direction, wave.Size, wave.StartTick, wave.ResolveTick, _world.Tick), wave.Direction) < -(World.WaveThick / 2 + World.PlayerRadius);

        static bool Way(Vec2 move, Vec2 away, out Vec2 way)
        {
            way = move.LengthSquared > 0 ? move : away;
            return way.LengthSquared > 0;
        }

        // The marks that will hurt whoever stands in them.
        List<Hazard> Marks() => _world.Hazards.Where(h => !h.Safe && h.Shape != HazardShape.Balm && h.Shape != HazardShape.Water && h.Shape != HazardShape.Rock
            && h.Shape != HazardShape.Pull && h.Shape != HazardShape.Push && h.Shape != HazardShape.Belt && h.Shape != HazardShape.Share && h.Shape != HazardShape.Tether
            && (h.Damage > 0 || h.Lingers || _boss.Attack?.Shape is AttackShape.Charge or AttackShape.Pass)).ToList();

        bool Strikes(Hazard mark, Vec2 at, float radius)
        {
            // By a sound cap, on the ground of a broken banner.
            if (_world.CapSpares(mark, at)) return false;
            switch (mark.Shape)
            {
                case HazardShape.Wave: return _world.WaveStrikes(mark, at);
                case HazardShape.Sweep: return _world.SweepStrikes(mark, at, radius - World.PlayerRadius);
                case HazardShape.Cord:
                    float along = Math.Clamp(Vec2.Dot(at - mark.Position, mark.Direction), 0, mark.Size);
                    return Vec2.Distance(at, mark.Position + mark.Direction * along) < mark.Width / 2 + radius;
            }
            // In the shade it goes over: behind a pillar, or in the green the attack itself leaves.
            if (mark.Shades && (_world.Hazards.Any(h => h.Safe && h.Contains(at, -0.5f)) || _world.Shaded(mark.Source, mark.Position, at))) return false;
            if (mark.Spares && _world.OnRock(mark.Source, at)) return false;
            // By a lamp still lit (EB10): well inside its light, a step short of its edge.
            if (_world.LampSpares(mark, at)) return false;
            // On the other twin's colour, which its storm spares.
            if (_world.TintSpares(mark, at, _player)) return false;
            // In the light of the child's lantern (EB5), the same step short.
            if (mark.LightRadius > 0 && Vec2.Distance(at, mark.LightAt) < mark.LightRadius - 0.5f) return false;
            return mark.Contains(at, radius);
        }

        // The nearest spot out of every mark; when they leave none, out of those that land first.
        Vec2? Pick(List<Hazard> marks)
        {
            long first = marks.Where(h => !h.Lingers).Select(h => h.ResolveTick).DefaultIfEmpty(0).Min();
            return Nearest(marks) ?? Nearest(marks.Where(h => h.Lingers || h.ResolveTick <= first + World.Ticks(0.25f)).ToList());
        }

        Vec2? Nearest(List<Hazard> marks)
        {
            Vec2? best = null;
            float least = float.MaxValue;
            for (float dy = -Reach; dy <= Reach; dy += 0.5f)
                for (float dx = -Reach; dx <= Reach; dx += 0.5f)
                {
                    var at = _player.Position + new Vec2(dx, dy);
                    float cost = MathF.Sqrt(dx * dx + dy * dy);
                    if (cost >= least || cost > Reach || !_boss.Arena.Holds(at, -0.8f)) continue;
                    // Not on top of a body, where it would hide.
                    if (_world.Bosses.Any(b => !b.IsDead && b.State != BossState.Dormant && Vec2.Distance(b.Position, at) < b.Definition.Radius + 1.2f)) continue;
                    if (marks.Any(h => Strikes(h, at, World.PlayerRadius + Spare)) || !Clear(_player.Position, at) || _world.BadGround(at)) continue;
                    least = cost;
                    best = at;
                }
            return best;
        }

        // Whether one can walk straight from one spot to the other.
        public bool Clear(Vec2 from, Vec2 to)
        {
            float length = Vec2.Distance(from, to);
            for (float t = 0; t <= length + 0.01f; t += 0.25f)
                if (Collision.Overlaps(_world.Map, length < 1e-3f ? to : Vec2.Lerp(from, to, Math.Min(1, t / length)), World.PlayerRadius)) return false;
            return true;
        }

        bool ShotsNear() => _world.Projectiles.Any(p => !p.Friendly && Vec2.Distance(p.Position, _player.Position) < 6);

        // Between shots in flight: the way in which the nearest of them passes widest in the next moment.
        Vec2 AmongShots(Vec2 wish)
        {
            var best = wish;
            float most = float.MinValue;
            for (int i = -1; i < 16; i++)
            {
                var way = i < 0 ? Vec2.Zero : Vec2.FromAngle(i * MathF.PI / 8);
                float gap = 1.2f;
                for (float t = 0.05f; t <= 0.7f; t += 0.05f)
                {
                    var me = _player.Position + way * (_player.MoveSpeed * t);
                    if (Collision.Overlaps(_world.Map, me, World.PlayerRadius)) gap = Math.Min(gap, -1);
                    foreach (var shot in _world.Projectiles)
                        if (!shot.Friendly) gap = Math.Min(gap, Vec2.Distance(shot.Position + shot.Velocity * t, me) - shot.Radius - World.PlayerRadius);
                }
                float score = gap * 3 + (wish.LengthSquared > 0 ? Vec2.Dot(way, wish) * 0.5f : i < 0 ? 0.3f : 0);
                if (score <= most) continue;
                most = score;
                best = way;
            }
            return best;
        }

        // ---- A floor with lines that turn (a clock's hands) ----

        Vec2 _last;

        // Of eight ways, each for a while and then standing or going round with the hands, the one struck least and latest over
        // what is coming.
        Vec2 AmongHands(int reactionTicks)
        {
            var marks = Marks().Where(h => h.Shape != HazardShape.Sweep).ToList();
            var lines = _world.Hazards.Where(h => h.Shape == HazardShape.Sweep).Select(h => (Line: h, State: _world.SweepOf(h), Live: Math.Max(0, h.LiveTick - _world.Tick))).ToList();
            var green = _world.Hazards.FirstOrDefault(h => h.Safe && h.Shape == HazardShape.Line);
            if (marks.Count > 0 || green != null) { if (_seen < 0) _seen = _world.Tick; }
            else _seen = -1;
            bool seen = _seen >= 0 && _world.Tick - _seen >= reactionTicks;
            if (Bound != null) Goal = Bound;
            else if (green != null && seen) Goal = green.Position + green.Direction * Math.Clamp(Vec2.Dot(_player.Position - green.Position, green.Direction), 4, 8);
            else if (marks.Count == 0 && green == null && Goal is Vec2 at && Vec2.Distance(at, _player.Position) < 0.6f) Goal = null;
            else if (marks.Count > 0 && seen && (Goal == null || marks.Any(h => Strikes(h, Goal.Value, World.PlayerRadius + 0.1f)))) Goal = Pick(marks) ?? Goal;
            if (!seen) marks.Clear();
            // Green ground is spared by the hands of the stroke it comes with.
            if (green != null) lines.Clear();

            const float ahead = 2.4f, step = 0.06f;
            float speed = _player.MoveSpeed;
            var middle = _boss.Position;
            var best = Vec2.Zero;
            float least = float.MaxValue;
            for (int i = -1; i < 16; i++)
            {
                var way = i < 0 ? Vec2.Zero : Vec2.FromAngle(i * MathF.PI / 8);
                foreach (float length in i < 0 ? new[] { 0f } : new[] { 0.2f, 0.5f, 0.9f, 1.4f, 2f })
                    for (int then = 0; then < 2; then++)
                    {
                        float cost = length * 0.1f + (Vec2.Distance(way, _last) < 0.1f ? 0 : 0.15f);
                        var spot = _player.Position;
                        for (float t = 0; t < ahead; t += step)
                        {
                            var from = spot - middle;
                            if (t < length) spot += way * (speed * step);
                            else if (then > 0 && Bound == null && green == null) spot += new Vec2(from.Y, -from.X).Normalized * (speed * 0.6f * step);
                            float far = (spot - middle).Length;
                            if (far < _boss.Definition.Radius + 0.9f || far > (Bound == null ? World.BeltInner - 0.5f : World.BeltOuter - 0.6f)) cost += 0.8f;
                            if (Struck(spot, t, marks, lines)) cost += 6 / (1 + t);
                        }
                        float end = (spot - middle).Length;
                        if (Goal is Vec2 goal) cost += Vec2.Distance(spot, goal) * (green != null || Bound != null ? 1.5f : 0.4f);
                        else cost += Math.Max(0, Math.Max(3.8f - end, end - 7)) * 0.5f;
                        if (cost >= least) continue;
                        least = cost;
                        best = way;
                    }
            }
            _last = best;
            return Goal is Vec2 there && Vec2.Distance(there, _player.Position) < 0.15f && (Bound != null || green != null) ? Vec2.Zero : best;
        }

        // Whether whoever is there t seconds on is struck.
        bool Struck(Vec2 at, float t, List<Hazard> marks, List<(Hazard Line, SweepState State, long Live)> lines)
        {
            foreach (var (line, state, live) in lines)
            {
                float ticks = t * World.TicksPerSecond;
                if (ticks < live) continue;
                var way = Vec2.FromAngle(state.AngleAfter(ticks) * MathF.PI / 180);
                var off = at - line.Position;
                float along = Vec2.Dot(off, way), across = MathF.Abs(off.X * way.Y - off.Y * way.X), reach = World.PlayerRadius + 0.3f;
                if (along >= -reach && along <= line.Size + reach && across <= line.Width / 2 + reach) return true;
            }
            foreach (var mark in marks)
            {
                float left = (mark.ResolveTick - _world.Tick) / (float)World.TicksPerSecond;
                if (t > left - 0.1f && t < left + 0.12f && mark.Contains(at, World.PlayerRadius + 0.2f)) return true;
            }
            foreach (var shot in _world.Projectiles)
                if (!shot.Friendly && Vec2.Distance(shot.Position + shot.Velocity * t, at) < shot.Radius + World.PlayerRadius + 0.15f) return true;
            return false;
        }
    }
}
