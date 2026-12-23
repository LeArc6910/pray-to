using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What is in the vein eater's belly (Docs/Bosses.md, 그룸).
    public enum VeinOre : byte
    {
        None,
        Iron,
        Crystal,
        Coal,
    }

    // The vein eater's belly (Docs/BossRemake.md 3): every blow of his ends in the ore he ate last. Iron comes down slow,
    // wide and heavy; crystal runs, one shard close after another; coal lies smouldering from the start of the blow and
    // goes up all at once, late. A beat whose id begins with iron, crys or coal comes only while that ore is in him. Each
    // phase he starts with an ore of his own, and the two he does not have stand as veins: he eats the nearest, so which
    // one is broken first is which one he will not have.
    public sealed partial class World
    {
        // Every vein eaten or broken, how long until two more come up.
        public const float VeinsAgain = 18;

        static readonly VeinOre[] Ores = { VeinOre.Iron, VeinOre.Crystal, VeinOre.Coal };

        // What he has eaten this phase, or what he comes into it with.
        public static VeinOre OreIn(Boss boss) =>
            boss.Definition.Id != "vein_eater" ? VeinOre.None : boss.Device is VeinBelly belly && belly.Eaten != VeinOre.None ? belly.Eaten : Ores[Math.Clamp(boss.Phase, 1, 3) - 1];

        // Which ore a beat waits for by how its id begins; none for one that always comes.
        public static VeinOre OreOf(BossBeat beat) =>
            Is(beat, "iron") ? VeinOre.Iron : Is(beat, "crys") ? VeinOre.Crystal : Is(beat, "coal") ? VeinOre.Coal : VeinOre.None;

        static bool OreAllows(Boss boss, BossBeat beat)
        {
            var ore = OreIn(boss);
            return ore == VeinOre.None || OreOf(beat) == VeinOre.None || OreOf(beat) == ore;
        }

        // For the playtests, the pictures and the tests: he has eaten this one.
        public void ForceOre(Boss boss, VeinOre ore) => (DeviceOf(boss) as VeinBelly)?.Swallow(ore);

        internal sealed class VeinBelly : BossDevice
        {
            // How far apart the strips of a run lie is their width; the floor is this far across from its middle at most.
            const float Across = 9.5f, Through = 26;
            const int MostDust = 8;

            readonly List<Vec2> _dust = new List<Vec2>();
            Vec2 _from, _way, _target;
            string _last;
            long _began;
            Vec2 _march;
            long _bare = -1;

            public VeinOre Eaten { get; private set; }

            public void Swallow(VeinOre ore)
            {
                Eaten = ore;
                Show();
            }

            // A new phase: what he had is spent, and the veins that came up are the ores he does not have.
            public override void Placed()
            {
                Eaten = VeinOre.None;
                _bare = -1;
                Name();
                Show();
            }

            void Name()
            {
                var others = Ores.Where(o => o != OreIn(Boss)).ToList();
                int i = 0;
                foreach (var vein in World.PropsOf(Boss, PropKind.Vein)) vein.Order = (int)others[i++ % others.Count];
            }

            // The lode glowing in him, for the screen: it goes where he goes and no one can touch it.
            void Show()
            {
                if (Boss.IsDead) return;
                var lode = World.PropsOf(Boss, PropKind.Lode).FirstOrDefault();
                if (lode == null) World._props.Add(lode = new BossProp(World._nextId++, Boss.Id, PropKind.Lode, Boss.Position, PropRadius(PropKind.Lode), 0));
                lode.Position = Boss.Position;
                lode.Order = (int)OreIn(Boss);
            }

            public override void Begins(BossAttack attack)
            {
                // Run after run of one charge: the dust of the places it set out from stays (frenzy).
                bool again = attack.Shape == AttackShape.Charge && attack.Count > 1;
                if (!again || attack.Id != _last || World.Tick - _began > Ticks(2)) _dust.Clear();
                if (again && _dust.Count < MostDust) _dust.Add(Boss.Position);
                (_last, _began) = (attack.Id, World.Tick);
                _from = Boss.Position;
                _way = Boss.Facing;
                _target = World.FindPlayer(Boss.TargetId) is Player target ? target.Position : Boss.Position + Boss.Facing * 4;
                _march = Vec2.Zero;
            }

            // Coal dust lies wherever a blow of his has landed.
            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (OreOf(beat) != VeinOre.None || hazard.Shape != HazardShape.Circle) return;
                if (_dust.Count < MostDust && _dust.All(d => Vec2.Distance(d, hazard.Position) > 1.6f)) _dust.Add(hazard.Position);
            }

            // Where a beat of from=device goes, by what its id ends in.
            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                bool Ends(string with) => beat.Id.EndsWith(with, StringComparison.Ordinal);
                // The gallery he dug: the whole length of it.
                if (Ends("roof")) return new[] { Strip(_from, _way, 0) };
                // Both sides of it, farther out each time.
                if (Ends("sides"))
                {
                    float out1 = beat.Out + beat.Grow * run;
                    return new[] { Strip(_from, _way, out1), Strip(_from, _way, -out1) };
                }
                // From the wall he is after someone at to the wall across, a strip at a time.
                if (Ends("march"))
                {
                    if (_march.LengthSquared < 0.5f)
                    {
                        var to = target.Position - Boss.Home;
                        _march = to.LengthSquared > 1 ? to.Normalized * -1 : _way;
                    }
                    return new[] { Strip(Boss.Home, new Vec2(-_march.Y, _march.X), -(-Across + beat.Width * (run + 0.5f))) };
                }
                // The two ends of the gallery, then nearer the middle, then the middle; cross: athwart it.
                if (Ends("close"))
                {
                    float left = (beat.Again - 1 - run) * beat.Width;
                    var way = beat.Id.Contains("cross") ? new Vec2(-_way.Y, _way.X) : _way;
                    return left < 0.1f ? new[] { Strip(Boss.Home, way, 0) } : new[] { Strip(Boss.Home, way, left), Strip(Boss.Home, way, -left) };
                }
                // Round where someone stood as it began.
                if (Ends("cage")) return new[] { new DeviceSpot(_target, (_target - _from).LengthSquared > 0.01f ? (_target - _from).Normalized : _way) };
                if (Ends("dust")) return _dust.Select(d => new DeviceSpot(d, _way)).ToList();
                return Array.Empty<DeviceSpot>();
            }

            static DeviceSpot Strip(Vec2 through, Vec2 way, float aside) =>
                new DeviceSpot(through + new Vec2(-way.Y, way.X) * aside - way * (Through / 2), way, Through);

            public override void Work(List<Player> fighters)
            {
                Show();
                if (Boss.Phase < 2) return;
                if (World.PropsOf(Boss, PropKind.Vein).Any()) _bare = -1;
                else if (_bare < 0) _bare = World.Tick;
                else if (World.Tick - _bare > Ticks(VeinsAgain))
                {
                    World.RaiseVeins(Boss);
                    Name();
                    _bare = -1;
                }
            }

            public override void Forget()
            {
                Eaten = VeinOre.None;
                World._props.RemoveAll(p => p.Owner == Boss.Id && p.Kind == PropKind.Lode);
            }
        }

        // Two more veins, across the middle from each other.
        void RaiseVeins(Boss boss)
        {
            float turn = new GameRandom(_forageSeed + (ulong)Tick, stream: 2000 + (ulong)boss.Id).NextFloat() * 2 * MathF.PI, radius = PropRadius(PropKind.Vein);
            for (int i = 0; i < 2; i++)
            {
                var at = Collision.Resolve(Map, boss.Arena.Out(Vec2.FromAngle(turn + i * MathF.PI), FloorRadius(boss) * 0.6f), radius);
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Vein, at, radius, PropHealthFor(boss, PropKind.Vein)));
                _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 1, position: at));
            }
        }
    }
}
