using System.Collections.Generic;

namespace Game.Core
{
    // The one thing of its own a remade boss brings to a fight (Docs/BossRemake.md): what its blows leave behind and what
    // becomes of it at later ones. A beat with from=device is put wherever its boss's device says. A boss keeps its
    // device in a file of its own (World.<Boss>.cs) and is named once here, so that the twelve can be made side by side.
    public sealed partial class World
    {
        internal readonly struct DeviceSpot
        {
            public DeviceSpot(Vec2 at, Vec2 way, float size = 0, float width = 0, HazardShape? shape = null)
            {
                At = at;
                Way = way;
                Size = size;
                Width = width;
                Shape = shape;
            }

            // Where the mark is put and which way it runs; nothing for a size or a width is as the sheet has it.
            public readonly Vec2 At, Way;
            public readonly float Size, Width;
            // A mark of another shape than the sheet's.
            public readonly HazardShape? Shape;
        }

        internal abstract class BossDevice
        {
            readonly Dictionary<int, (BossBeat Beat, int Run)> _marks = new Dictionary<int, (BossBeat, int)>();

            protected World World { get; private set; }
            protected Boss Boss { get; private set; }

            // One boss a paragraph.
            internal static BossDevice Of(World world, Boss boss)
            {
                var device = Named(boss.Definition.Id);
                if (device == null) return null;
                device.World = world;
                device.Boss = boss;
                return device;
            }

            static BossDevice Named(string boss)
            {
                switch (boss)
                {
                    case "silk_mother":
                        return new SilkThreads();

                    case "black_knight":
                        return new KnightFloor();

                    case "void_lord":
                        return new VoidDoors();

                    case "shrine_samurai":
                        return new SamuraiSheath();

                    case "vein_eater":
                        return new VeinBelly();

                    case "lava_titan":
                        return new TitanRocks();

                    case "crown_wraith":
                        return new WanderingCrown();

                    case "tide_serpent":
                        return new SerpentTide();

                    case "mad_general":
                        return new GhostCompany();

                    case "crystal_queen":
                        return new QueenLight();

                    case "antlion":
                        return new RunningSand();

                    case "cave_warden":
                        return new WardenPillars();

                    default:
                        return null;
                }
            }

            // Before and after a tick of a dash of its own: what is struck and what stops it goes by the sheet's speed, and
            // between the ticks its body may be elsewhere along the way.
            public virtual void Dashes() { }
            public virtual void Dashed() { }
            public virtual Vec2? Struck => null;
            // On its way at a pace that has to be told every tick (WorldHost's snapshots).
            public virtual bool Rushing => false;

            // Whether it runs to where its next planned dash begins (PlanRecall) rather than coming out there.
            public virtual bool Runs(Vec2 to, bool again) => false;

            internal void Keep(Hazard hazard, BossBeat beat, int run)
            {
                _marks[hazard.Id] = (beat, run);
                Laid(hazard, beat, run);
            }

            internal void Land(Hazard hazard)
            {
                if (!_marks.TryGetValue(hazard.Id, out var of)) return;
                _marks.Remove(hazard.Id);
                Landed(hazard, of.Beat, of.Run);
            }

            internal void Drop()
            {
                _marks.Clear();
                Forget();
            }

            // Whether a mark told of it (Hazard.SparedOn at BossFloor.Shaded) spares someone standing there.
            public virtual bool Spares(Hazard hazard, Vec2 at) => false;

            // Whether beats laid over an attack with a pool leave that pool as well.
            public virtual bool Pools => true;

            // An attack with beats begins; where a beat of from=device goes; a mark of a beat is shown; it lands, before
            // it strikes; every tick of the fight; the fight is over.
            public virtual void Begins(BossAttack attack) { }
            public virtual IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target) => System.Array.Empty<DeviceSpot>();
            public virtual void Laid(Hazard hazard, BossBeat beat, int run) { }
            public virtual void Landed(Hazard hazard, BossBeat beat, int run) { }
            public virtual void Work(List<Player> fighters) { }
            public virtual void Forget() { }
            // Its things for the phase stand (World.PlaceProps): as it wakes and at each new phase.
            public virtual void Placed() { }
        }

        BossDevice DeviceOf(Boss boss)
        {
            if (boss.Device == null && !boss.Deviceless)
            {
                boss.Device = BossDevice.Of(this, boss);
                boss.Deviceless = boss.Device == null;
            }
            return boss.Device;
        }
    }
}
