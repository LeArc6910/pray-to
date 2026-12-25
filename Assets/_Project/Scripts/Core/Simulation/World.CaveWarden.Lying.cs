using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What becomes of the cave warden's pillars once they are down (World.CaveWarden.cs). They lie where they fell for a
    // while. Up on one, the floor shaking under the warden's fists is not felt; and the warden moves them, every blow in a
    // way of its own, walking up to them and putting its weight behind them. Whatever small thing of its own is in the way
    // is flattened.
    public sealed partial class World
    {
        // How long one lies there, how many at once, and how long one is at the most (as long as it stood tall).
        public const float FallenSeconds = 14;
        public const int MostFallen = 6;
        public const float FallenLength = 7.5f;
        // From the middle of its back to its edge, for who stands on it.
        public const float FallenHalf = 1.2f;
        // How far one rolls at a time.
        public const float PillarRoll = 3f;
        // The ways its Order tells apart.
        public const int FallenWays = 128;

        // Up on a fallen pillar of this boss's that is not in the air.
        public bool OnFallen(int bossId, Vec2 at)
        {
            foreach (var prop in _props)
            {
                if (prop.Kind != PropKind.Fallen || prop.Owner != bossId || prop.Lit) continue;
                var way = FallenWay(prop.Order);
                var off = at - prop.Position;
                if (MathF.Abs(Vec2.Dot(off, way)) <= prop.Radius && MathF.Abs(off.X * way.Y - off.Y * way.X) <= FallenHalf) return true;
            }
            return false;
        }

        public static Vec2 FallenWay(int order) => Vec2.FromAngle(order * 2 * MathF.PI / FallenWays);

        static int FallenOrder(Vec2 way) => (((int)MathF.Round(way.Angle / (2 * MathF.PI) * FallenWays)) % FallenWays + FallenWays) % FallenWays;

        internal sealed partial class WardenPillars
        {
            const float DragGap = 0.5f, DragApart = 40;
            // How long a move of each kind is under way before it lands, in seconds; the rest of its mark it only shakes.
            const float RollFor = 0.6f, DragFor = 0.4f, FlipFor = 0.7f, SwingFor = 0.4f;
            // Tiles a second, to where it is to push from and along with what it pushes.
            const float ToHug = 5.5f;

            sealed class Move
            {
                public int Mark;
                public long Starts, Lands;
                public Vec2 At, Way;
                public bool Vaults;
            }

            // A pillar down, or on its way down (Falls: under which mark). At and Way are where it will be once every move
            // marked for it is over; the prop itself is where it is now.
            sealed class Log
            {
                public BossProp Prop;
                public Vec2 At, Way;
                public float Length;
                public string Set = "";
                public int Falls;
                // Which side it is moved to: 1 to the left of how it lies, -1 to the right, 0 not said yet this blow.
                public int Hand;
                public readonly List<Move> Moves = new List<Move>();
                // Where it lies now, or last lay.
                public Vec2 FromAt, FromWay;
            }

            readonly List<Log> _logs = new List<Log>();
            bool _breaks;
            // What it is to do with its body, the last of these first: where it stands for it, what way it faces, and until when. And until
            // when its feet are planted (a mark of its own body is out).
            readonly List<(Func<Vec2> At, Vec2 Way, long Until)> _hugs = new List<(Func<Vec2>, Vec2, long)>();
            long _rooted;

            // How far a pillar standing there can fall that way before the wall holds it up.
            float Room(Vec2 at, Vec2 way)
            {
                float far = 3;
                while (far < FallenLength && Boss.Arena.Holds(at + way * (far + 0.5f), 0)) far += 0.5f;
                return far;
            }

            static Vec2 Left(Vec2 way) => new Vec2(-way.Y, way.X);

            // The marks of a beat that moves what lies there; false for any other beat.
            bool Lies(BossBeat beat, int run, string set, Player target, List<DeviceSpot> spots)
            {
                bool roll = Is(beat, "roll"), drag = Is(beat, "drag"), flip = Is(beat, "flip"), swing = Is(beat, "swing");
                if (!roll && !drag && !flip && !swing) return false;
                var hauled = new List<float>();
                var those = _logs.Where(l => set == "" || l.Set == set).ToList();
                if (swing && those.Count > 1) those = new List<Log> { those[run % those.Count] };
                foreach (var log in those.OrderBy(l => Vec2.Distance(l.At, Boss.Position)).ToList())
                {
                    Vec2 at = log.At, way = log.Way;
                    float half = log.Length / 2;
                    if (roll)
                    {
                        var side = Left(way);
                        if (Is(beat, "rollin")) log.Hand = Vec2.Dot(side, Boss.Home - at) >= 0 ? 1 : -1;
                        else if (log.Hand == 0) log.Hand = Vec2.Dot(side, target.Position - at) >= 0 ? 1 : -1;
                        int hand = Is(beat, "rollback") ? -log.Hand : log.Hand;
                        float far = Rolls(at, side * hand);
                        // Against the wall already: it can only go the other way.
                        if (far < 1 && !Is(beat, "rollback")) (log.Hand, hand, far) = (-log.Hand, -hand, Rolls(at, side * -hand));
                        if (far < 1) continue;
                        var to = at + side * (hand * far);
                        spots.Add(new DeviceSpot((at + to) / 2 - way * ((beat.Size > 0 ? beat.Size : log.Length) / 2), way));
                        Plan(log, to, way, RollFor, spots.Count == 1 ? side * hand : (Vec2?)null);
                    }
                    else if (drag)
                    {
                        var off = at - Boss.Position;
                        float angle = off.LengthSquared > 0.01f ? off.Angle : Boss.Facing.Angle, apart = DragApart * MathF.PI / 180;
                        // Side by side about its feet, and none through the wall.
                        bool Free(float a) => Boss.Arena.Holds(Boss.Position + Vec2.FromAngle(a) * (Boss.Definition.Radius + DragGap + half), 0)
                            && hauled.All(o => MathF.Abs(MathF.IEEERemainder(o - a, 2 * MathF.PI)) >= apart * 0.95f);
                        for (int tries = 0; tries < 8 && !Free(angle); tries++) angle += apart;
                        hauled.Add(angle);
                        var outward = Vec2.FromAngle(angle);
                        float near = Boss.Definition.Radius + DragGap, far = Math.Max(off.Length + half, near + log.Length);
                        spots.Add(new DeviceSpot(Boss.Position + outward * near, outward, far - near));
                        Plan(log, Boss.Position + outward * (near + half), Vec2.Dot(outward, way) >= 0 ? outward : outward * -1, DragFor, null);
                    }
                    else if (flip)
                    {
                        // Over its head; with the wall there, back over its foot.
                        var over = Boss.Arena.Holds(at + way * (half + log.Length * 0.6f), 0) ? way : way * -1;
                        var hinge = at + over * half;
                        spots.Add(new DeviceSpot(hinge, over));
                        // Under its far end, to heave it up and over.
                        if (spots.Count == 1) _hugs.Add((() => at - over * (half + Boss.Definition.Radius), over, World.Tick + Ticks(beat.Tell)));
                        Plan(log, hinge + over * half, over, FlipFor, null, true);
                    }
                    else
                    {
                        var foot = at - way * half;
                        var to = target.Position - foot;
                        // Toward whoever it is after, and round the same way for as long as it goes on.
                        if (log.Hand == 0) log.Hand = way.X * to.Y - way.Y * to.X >= 0 ? 1 : -1;
                        int turn = log.Hand;
                        if (!Boss.Arena.Holds(foot + Left(way) * (turn * half), 0)) log.Hand = turn = -turn;
                        spots.Add(new DeviceSpot(foot, Vec2.FromAngle(way.Angle + turn * MathF.PI / 4)));
                        var round = Left(way) * turn;
                        Plan(log, foot + round * half, round, SwingFor, round);
                    }
                }
                return true;
            }

            // How far it can be rolled that way and still lie on the ground. A nick in the ruin's rim on the way does not stop
            // it: it is its place at the end that counts.
            float Rolls(Vec2 at, Vec2 side)
            {
                float far = PillarRoll;
                while (far > 0 && !Boss.Arena.Holds(at + side * far, -1)) far -= 0.5f;
                return far;
            }

            void Plan(Log log, Vec2 at, Vec2 way, float seconds, Vec2? pushed, bool vaults = false)
            {
                _asked.Enqueue(hazard =>
                {
                    var from = log.At;
                    (log.At, log.Way) = (at, way);
                    log.Moves.Add(new Move { Mark = hazard.Id, Starts = hazard.ResolveTick - Ticks(seconds), Lands = hazard.ResolveTick, At = at, Way = way, Vaults = vaults });
                    if (pushed is Vec2 side) Hug(() => log.Prop?.Position ?? from, side, hazard.ResolveTick);
                });
            }

            // Down: from now on it is there.
            void LieDown(int mark)
            {
                var log = _logs.FirstOrDefault(l => l.Falls == mark);
                if (log == null) return;
                log.Falls = 0;
                var landed = _logs.Where(l => l.Prop != null).ToList();
                if (landed.Count >= MostFallen) Remove(landed.FirstOrDefault(l => l.Moves.Count == 0) ?? landed[0]);
                log.Prop = new BossProp(World._nextId++, Boss.Id, PropKind.Fallen, log.FromAt, log.Length / 2, 0, World.Tick + Ticks(FallenSeconds)) { Order = FallenOrder(log.FromWay) };
                World._props.Add(log.Prop);
            }

            void Arrive(int mark)
            {
                foreach (var log in _logs)
                {
                    int at = log.Moves.FindIndex(m => m.Mark == mark);
                    if (at < 0) continue;
                    Put(log, log.Moves[at].At, log.Moves[at].Way);
                    log.Moves.RemoveRange(0, at + 1);
                    return;
                }
            }

            static void Put(Log log, Vec2 at, Vec2 way)
            {
                (log.FromAt, log.FromWay) = (at, way);
                if (log.Prop == null) return;
                log.Prop.Position = at;
                log.Prop.Order = FallenOrder(way);
                log.Prop.Lit = false;
            }

            void Remove(Log log)
            {
                _logs.Remove(log);
                if (log.Prop != null) World._props.Remove(log.Prop);
            }

            void WorkLying()
            {
                if (_breaks)
                {
                    _breaks = false;
                    foreach (var log in _logs.Where(l => l.Prop != null).ToList()) Remove(log);
                }
                foreach (var log in _logs.ToList())
                {
                    // Its time was up, or the blow that was to bring it down never came.
                    if (log.Prop != null ? !World._props.Contains(log.Prop) : log.Falls == 0 || World._hazards.All(h => h.Id != log.Falls))
                    {
                        Remove(log);
                        continue;
                    }
                    if (log.Moves.Count == 0) continue;
                    // The rest of the blow does not come: it stays as it is.
                    if (World._hazards.All(h => h.Id != log.Moves[0].Mark))
                    {
                        log.Moves.Clear();
                        if (log.Prop != null) Put(log, log.Prop.Position, FallenWay(log.Prop.Order));
                        (log.At, log.Way) = (log.FromAt, log.FromWay);
                        continue;
                    }
                    var move = log.Moves[0];
                    if (log.Prop == null || World.Tick < move.Starts) continue;
                    float t = Math.Clamp((World.Tick - move.Starts) / (float)Math.Max(1, move.Lands - move.Starts), 0, 1);
                    // Slow to start, and then its weight carries it.
                    t *= t;
                    float turn = MathF.IEEERemainder(move.Way.Angle - log.FromWay.Angle, 2 * MathF.PI);
                    log.Prop.Lit = move.Vaults;
                    log.Prop.Position = log.FromAt + (move.At - log.FromAt) * t;
                    if (!move.Vaults && MathF.Abs(turn) < MathF.PI * 0.75f) log.Prop.Order = FallenOrder(Vec2.FromAngle(log.FromWay.Angle + turn * t));
                }
            }

            // What it called up and has in the way is flattened.
            void Crush(Hazard hazard)
            {
                if (hazard.Shape != HazardShape.Line) return;
                foreach (var enemy in World._enemies)
                {
                    if (!enemy.FromBoss || enemy.IsDead || !hazard.Contains(enemy.Position, 0)) continue;
                    enemy.Health = 0;
                    enemy.BlewUp = true;
                    World._events.Add(new SimEvent(SimEventType.Died, enemy.Id));
                }
            }

            // Up behind it, its arms round it, to push it that way.
            void Hug(Func<Vec2> of, Vec2 way, long until) =>
                _hugs.Add((() => of() - way * (Boss.Definition.Radius + FallenHalf + 0.1f), way, until));

            // Up to what it has in hand, and on with it as it goes.
            void Push()
            {
                _hugs.RemoveAll(h => World.Tick >= h.Until);
                if (_hugs.Count == 0) return;
                if (Boss.Score == null || Boss.State != BossState.Telegraph && Boss.State != BossState.Recover)
                {
                    _hugs.Clear();
                    return;
                }
                if (World.Tick < _rooted) return;
                var (at, way, _) = _hugs[_hugs.Count - 1];
                var to = at() - Boss.Position;
                float step = ToHug * TickSeconds;
                if (to.Length > 0.05f) World.MoveBoss(Boss, to.Length > step ? to.Normalized * step : to);
                if (to.Length < 0.5f && way.LengthSquared > 0.01f) Boss.Facing = way;
            }

            void ForgetLying()
            {
                foreach (var log in _logs.ToList()) Remove(log);
                _breaks = false;
                _hugs.Clear();
                _rooted = 0;
            }
        }
    }
}
