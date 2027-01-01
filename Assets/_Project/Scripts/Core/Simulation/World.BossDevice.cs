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

                    case "red_dragon":
                        return new DragonBody();

                    case "black_hydra":
                        return new HydraBody();

                    default:
                        return null;
                }
            }

            // Before and after a tick of a dash of its own: what is struck and what stops it goes by the sheet's speed, and
            // between the ticks its body may be elsewhere along the way.
            public virtual void Dashes() { }
            public virtual void Dashed() { }
            public virtual Vec2? Strikes => null;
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

            // Where it goes to roar as a phase begins, its blast with it, or nothing to roar where it stands.
            public virtual Vec2? RoarsAt => null;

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

            // ---- A body too big for one round (EB8 N22, N24; the hydra's necks are the same) ----

            // Its rounds, or nothing for a boss that is one; where a blow meets them (Boss.Meet).
            public virtual IReadOnlyList<(Vec2 At, float Radius)> Bodies => null;
            public virtual Vec2? Meet(Vec2 from, Vec2 facing) => null;
            public virtual Vec2? MeetLine(Vec2 from, Vec2 to) => null;
            // Up in the air, out of everyone's reach.
            public virtual bool Flown => false;
            // Takes a blow itself, parting it among its parts, and sets the boss's health by what is left of them; the
            // blow as it is to be told. The phase its parts have it in. Then, the blow told, what came of it.
            public virtual bool Takes(ref int amount) => false;
            public virtual int? PhaseNow => null;
            public virtual void Struck(int source) { }
            // Where that blow is told to have fallen.
            public virtual Vec2? Told => null;
            // Whether a beat still comes with what it has lost.
            public virtual bool Comes(BossBeat beat) => true;
            // Whether it can still make that attack, and how big a mark of it is with what it has lost.
            public virtual bool Can(BossAttack attack) => true;
            public virtual (float Size, float Width) Shaped(BossAttack attack, BossBeat beat, float size, float width) => (size, width);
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
