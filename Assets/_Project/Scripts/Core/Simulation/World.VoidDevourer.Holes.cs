using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What the void devourer eats and gives back (Docs/BossRework.md 4.6절). A beat of its named eat or snap takes the
    // ground it lands on and leaves a hole over the void: whoever walks in is thrown out hurt, though a roll carries them
    // across. For every hole a light burns in its belly; put one out and that ground comes back, put out three and it
    // brings up everything and lies open. A beat named fall is an isle's piece coming down: it fills the hole it lands on.
    // A beat named cross is its own body going by.
    public sealed partial class World
    {
        public const float HoleRadius = 1.6f;
        // A hole is kept this far in from an isle's rim, so the way round it and onto the bridges stays open.
        const float HoleRim = 0.8f;
        const float HoleApart = 1.1f;
        // What falling in does of its first attack's damage.
        const float HoleShare = 0.3f;
        // A light's share of its health, how many put out bring it down, and for how long.
        public const float BellyShare = 0.012f / (LongHealthGrown * EndHealthGrown);
        public const int LightsToFell = 3;
        public const float FelledSeconds = 6;
        // Where the lights are along the body from the head.
        static readonly float[] BellyBack = { 4.2f, 5.6f, 7.0f, 2.8f };

        // Holes at once: one more with each phase.
        public static int MostHoles(int phase) => Math.Clamp(phase + 1, 2, 4);

        internal sealed class DevouredGround
        {
            public Vec2 At;
            public float Radius;
            public long Opened;
            // Till when a star lies in it (World.VoidDevourer.Stars.cs).
            public long Footing;
            public BossProp Light;
        }

        internal readonly struct Crossing
        {
            public Crossing(long lands, Vec2 from, Vec2 way)
            {
                Lands = lands;
                From = from;
                Way = way;
            }

            public readonly long Lands;
            public readonly Vec2 From, Way;
        }

        internal const byte Eaten = 1, Given = 2, Plugged = 3;

        static bool IsCrossing(BossBeat beat) => beat.Id.StartsWith("cross", StringComparison.Ordinal);

        // As a beat of its is laid (LayBeat): what the mark will do to the ground, whom it takes, and its body's way.
        void MarkDevoured(Boss boss, BeatScore score, BossBeat beat, int run, Hazard hazard)
        {
            if (IsCrossing(beat)) boss.Crossings.Add(new Crossing(hazard.ResolveTick, hazard.Position, hazard.Direction));
            bool snaps = beat.Id.StartsWith("snap", StringComparison.Ordinal);
            if (snaps || beat.Id.StartsWith("eat", StringComparison.Ordinal)) hazard.Ground = Eaten;
            else if (beat.Id.StartsWith("fall", StringComparison.Ordinal))
            {
                hazard.Ground = Given;
                // What falls last of an isle is the one place to be a moment after (BeatFrom.End).
                score.End = hazard.Position;
            }
            else if (IsSpatStar(beat)) hazard.Ground = Plugged;
            // The last star of its sky to go out leaves nothing where it was.
            else if (beat.From == BeatFrom.Stars && beat.Shape == HazardShape.Circle && run == beat.Again - 1) hazard.Ground = Eaten;
            if (snaps) hazard.Swallows = boss.Awakening >= TwoMouthsAwakening ? 2 : 1;
        }

        // A beat as the parts it has left can make it: its stars smaller without its eyes, its sweeps shorter and slimmer
        // without its tail, its body slimmer with each fin lost.
        (float Size, float Width) Slimmed(Boss boss, BossAttack attack, BossBeat beat, float size, float width)
        {
            if (boss.Device != null) return boss.Device.Shaped(attack, beat, size, width);
            if (!boss.Definition.Floats || attack.Warning == AttackWarning.Strong) return (size, width);
            if (attack.Id == TailLash && PartGone(boss, PropKind.Tail)) return (size * 0.85f, width * 0.75f);
            if (IsCrossing(beat) || beat.Id.StartsWith("fin", StringComparison.Ordinal)) return (size, width * (1 - 0.2f * ((PartGone(boss, PropKind.Fin, 1) ? 1 : 0) + (PartGone(boss, PropKind.Fin, 2) ? 1 : 0))));
            if (attack.Id == "star_scatter" && PartGone(boss, PropKind.Eye)) return beat.Shape == HazardShape.Circle ? (size * 0.75f, width) : (size, width * 0.75f);
            return (size, width);
        }

        // Where a mark of its has landed (UpdateHazards).
        void EatUnder(Hazard hazard)
        {
            if (hazard.Ground == 0 || FindBoss(hazard.Source) is not Boss boss || boss.IsDead || !boss.Definition.Floats) return;
            if (hazard.Ground == Plugged)
            {
                PlugUnder(boss, hazard);
                return;
            }
            if (hazard.Ground == Given)
            {
                foreach (var hole in boss.Holes.Where(h => Vec2.Distance(h.At, hazard.Position) < h.Radius + hazard.Size * 0.5f).ToList()) CloseHole(boss, hole);
                return;
            }
            // Of a bite the middle of it: a cone's half way out.
            OpenHole(boss, hazard.Shape == HazardShape.Cone ? hazard.Position + hazard.Direction * (hazard.Size * 0.6f) : hazard.Position);
        }

        // A hole where the ground was, drawn in from the isle's rim and off the others; the oldest closes when there are
        // too many, and one that would lie over another takes its place.
        void OpenHole(Boss boss, Vec2 at)
        {
            var isle = IsleOf(boss, at);
            if (isle.Radius <= 0) isle = (boss.Home, boss.ArenaRadius);
            var off = at - isle.At;
            float most = isle.Radius - HoleRadius - HoleRim;
            if (off.Length > most) at = isle.At + off.Normalized * most;
            foreach (var near in boss.Holes.Where(h => Vec2.Distance(h.At, at) < h.Radius + HoleRadius + HoleApart).ToList()) CloseHole(boss, near);
            while (boss.Holes.Count >= MostHoles(boss.Phase)) CloseHole(boss, boss.Holes[0]);
            var hole = new DevouredGround { At = at, Radius = HoleRadius, Opened = Tick };
            int place = Enumerable.Range(0, BellyBack.Length).First(i => boss.Holes.All(h => h.Light == null || h.Light.Order != i));
            hole.Light = new BossProp(_nextId++, boss.Id, PropKind.Belly, BellyAt(boss.Position, boss.BodyWay, place), PropRadius(PropKind.Belly), Math.Max(1, boss.MaxHealth * BellyShare * DeviceShare(boss))) { Order = place };
            _props.Add(hole.Light);
            boss.Holes.Add(hole);
            PaintHoles(boss);
        }

        public static Vec2 BellyAt(Vec2 head, Vec2 body, int order) => head + body * BellyBack[Math.Clamp(order, 0, BellyBack.Length - 1)];

        void CloseHole(Boss boss, DevouredGround hole)
        {
            boss.Holes.Remove(hole);
            _props.Remove(hole.Light);
            PaintHoles(boss);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 2, position: hole.At));
        }

        void PaintHoles(Boss boss)
        {
            var floor = FloorOf(boss);
            foreach (var (x, y) in floor.Within(_ => true))
            {
                var at = TileMap.Center(x, y);
                floor.Set(x, y, boss.Holes.FirstOrDefault(h => Vec2.Distance(h.At, at) <= h.Radius) is DevouredGround hole ? GroundIn(hole) : BossFloor.Clean);
            }
        }

        void ForgetHoles(Boss boss)
        {
            foreach (var hole in boss.Holes) _props.Remove(hole.Light);
            boss.Holes.Clear();
            boss.Crossings.Clear();
            boss.LightsOut = 0;
            boss.HasEaten = false;
        }

        bool InHole(Vec2 at) => _bosses.Any(b => !b.IsDead && b.Holes.Count > 0 && b.Floor != null && b.Floor.At(at) == BossFloor.Swallowed);

        // The holes, the nearest to the one it is after first (BeatFrom.Holes).
        Vec2[] HoleSpots(Boss boss, Player target) => boss.Holes.OrderBy(h => Vec2.Distance(h.At, target.Position)).ThenBy(h => h.Opened).Select(h => h.At).ToArray();

        // Every tick: the first two holes as the fight begins, its lights along its body, and whoever is in a hole thrown out.
        void WorkHoles(Boss boss)
        {
            if (boss.State == BossState.Roar || boss.State == BossState.Enter || boss.State == BossState.Dormant) return;
            // It has always eaten something before anyone came: every ring of stars has a hole to start from.
            if (!boss.HasEaten)
            {
                boss.HasEaten = true;
                for (int i = 0; i < 2; i++) OpenHole(boss, boss.Home + Vec2.FromAngle(MathF.PI / 4 + i * MathF.PI) * 3.7f);
            }
            foreach (var hole in boss.Holes)
            {
                hole.Light.Position = BellyAt(boss.Position, boss.BodyWay, hole.Light.Order);
                hole.Light.Hidden = boss.Away;
            }
            if (boss.Holes.Count == 0) return;
            foreach (var player in _players)
            {
                if (player.IsDead || player.Held || player.Rolling || boss.Floor.At(player.Position) != BossFloor.Swallowed) continue;
                var hole = boss.Holes.OrderBy(h => Vec2.Distance(h.At, player.Position)).First();
                var from = player.Position;
                player.Position = OutOf(boss, hole, from);
                player.Corrections++;
                _events.Add(new SimEvent(SimEventType.MonsterFx, player.Id, TileMap.Cell(from.Y) * Map.Width + TileMap.Cell(from.X), MonsterFxFall, position: player.Position));
                // Whoever stood there as it was bitten away has been struck by that already.
                if (Tick - hole.Opened > 2) HurtPlayer(player, boss.Id, Math.Max(1, (int)MathF.Round(boss.Definition.Attacks[0].Damage * HoleShare)), Cause(boss, boss.Definition.Attacks[0]), ground: true);
            }
        }

        // The nearest sound ground beside a hole, the way they were leaning.
        Vec2 OutOf(Boss boss, DevouredGround hole, Vec2 at)
        {
            var way = at - hole.At;
            float angle = way.LengthSquared > 0.01f ? way.Angle : -MathF.PI / 2;
            for (int i = 0; i < 16; i++)
            {
                var spot = hole.At + Vec2.FromAngle(angle + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * MathF.PI / 8) * (hole.Radius + 0.9f);
                if (Stands(spot) && !Collision.Overlaps(Map, spot, PlayerRadius) && boss.Floor.At(spot) == BossFloor.Clean) return spot;
            }
            return GroundNear(boss, boss.Home);
        }

        // A light in its belly put out: that ground comes back; at the third it brings up all of it and lies open.
        void LightOut(Boss boss, BossProp light)
        {
            if (boss.Holes.FirstOrDefault(h => h.Light == light) is DevouredGround hole) CloseHole(boss, hole);
            if (++boss.LightsOut < LightsToFell) return;
            SpitOutAll(boss);
            foreach (var one in boss.Holes.ToList()) CloseHole(boss, one);
            boss.LightsOut = 0;
            boss.Crossings.Clear();
            boss.Score = null;
            _hazards.RemoveAll(h => h.Source == boss.Id && Tick < h.ResolveTick);
            if (boss.State == BossState.Roar) return;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.State = BossState.Stun;
            boss.StateTicks = Ticks(FelledSeconds);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 8, position: boss.Position));
        }

        // ---- Its body going by, as its beats say (star_passage) ----

        // The tick its next crossing lands, or -1 when no more come.
        long NextCrossing(Boss boss)
        {
            if (boss.Crossings.Count > 0) return boss.Crossings[0].Lands;
            if (boss.Score == null) return -1;
            foreach (var (tick, beat, _) in boss.Score.Due)
                if (IsCrossing(beat)) return tick + Ticks(beat.Tell);
            return -1;
        }

        // Out of the void at one rim and off to the other as the mark lands, or over the farthest ground after its last.
        void BeginCrossing(Boss boss, BossAttack attack)
        {
            if (boss.Crossings.Count == 0)
            {
                EndCrossing(boss, attack);
                return;
            }
            var crossing = boss.Crossings[0];
            boss.Crossings.RemoveAt(0);
            float reach = Math.Max(boss.ArenaRadius, IsleReach + OuterIsle) + PassRim;
            var off = boss.Home - crossing.From;
            float middle = Vec2.Dot(off, crossing.Way);
            float aside = (off - crossing.Way * middle).Length;
            float half = MathF.Sqrt(Math.Max(1, reach * reach - aside * aside));
            var from = crossing.From + crossing.Way * (middle - half);
            var to = crossing.From + crossing.Way * (middle + half);
            if (NextCrossing(boss) < 0)
            {
                for (float back = 0; back < half * 2; back += 0.5f)
                    if (Stands(to - crossing.Way * back) && boss.Arena.Holds(to - crossing.Way * back, 0))
                    {
                        to -= crossing.Way * back;
                        break;
                    }
            }
            boss.PassFrom = boss.ChargeFrom = boss.Position = from;
            boss.LandAt = to;
            boss.Facing = boss.ChargeDirection = crossing.Way;
            boss.State = BossState.Charge;
            boss.StateTicks = Ticks(Vec2.Distance(from, to) / attack.Speed) + 1;
        }

        void Cross(Boss boss)
        {
            var attack = boss.Attack;
            float step = attack.Speed * TickSeconds;
            boss.Position = Vec2.Distance(boss.Position, boss.LandAt) <= step ? boss.LandAt : boss.Position + boss.ChargeDirection * step;
            if (--boss.StateTicks > 0) return;
            boss.Position = boss.LandAt;
            EndCrossing(boss, attack);
        }

        void EndCrossing(Boss boss, BossAttack attack)
        {
            long next = NextCrossing(boss);
            if (next >= 0)
            {
                boss.State = BossState.Telegraph;
                boss.StateTicks = (int)Math.Max(1, next - Tick - CrossingLead);
                return;
            }
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 5));
            boss.State = BossState.Recover;
            boss.StateTicks = (int)BeatsLeft(boss) + Ticks(attack.Cooldown * Tempo(boss.Phase));
        }

        // How many ticks before its mark lands the body sets off.
        const int CrossingLead = 5;
    }
}
