using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The antlion's two finishers (Docs/BossUltimate.md 5). In the swallow everything runs down, the marks and whoever
    // walks among them, quicker act by act, and at the last the flow turns over: what it took it spits out again, up the
    // slope and back round the other way. Safe is always against the flow. Its beats besides those of World.Antlion.cs:
    //   slough  lumps that follow a tongue down from the rim, over where one climbs to out of its way: back into its bed
    //   gush    a wave spat out of the pit, all that is further out than its inner rim
    //   spout   three jets out of the pit, swept back round
    // In the maw the sand someone has walked on gives way under them: nobody stands anywhere a second, and nobody goes
    // back the way they came. In its middle is the mouth.
    //   trod    under everyone, and under the last of the ground they came over; more of it act by act
    //   jaw     the teeth shut from the rim inwards
    //   gulp    the mouth between them
    public sealed partial class World
    {
        public const float SwallowBrokenSeconds = 3, MawBrokenSeconds = 5;

        static partial void AntlionUltimates(UltimateBook book)
        {
            book.Add("antlion", "swallow", new UltimateRule { Last = "gush2", Anew = new[] { "tongue3", "gush" }, DownSeconds = SwallowBrokenSeconds });
            book.Add("antlion", "maw", new UltimateRule { Last = "gulp", Anew = new[] { "coil2", "ripple" }, DownSeconds = MawBrokenSeconds });
        }

        internal sealed partial class RunningSand
        {
            // How near the pit's middle a mark that comes up out of it begins.
            const float Least = 0.6f;
            // The three acts of the swallow: how fast its sand goes (of Speed) and how fast it drags a player; spat out,
            // the same away from the pit.
            static readonly float[] Quicker = { 1, 1.1f, 1.2f };
            static readonly float[] Drags = { FunnelDrag, 1.55f, 1.7f };
            const float SpatDrag = 1.4f;
            // The lumps that follow a tongue are slower than it.
            const float Lagging = 0.6f;
            // From one place of a trail to the next, and how many of them give way, all told, act by act.
            public const float TreadStep = 2.2f;
            static readonly int[] Treads = { 2, 3, 4 };
            const int TreadsKept = 8;

            // In a finisher what runs lies still for this long before it strikes: so much of it comes that where it ends has
            // to be seen.
            float SettlesFor => Boss.Attack?.Id == "swallow" ? 0.2f : Boss.Attack?.Id == "maw" ? 0.3f : 0;

            // Tiles a second that the funnel's floor drags whoever is on it: less than nothing is out of the pit.
            public float Drag { get; private set; } = FunnelDrag;

            // Where each has walked in this maw, the last of it last.
            readonly Dictionary<int, List<Vec2>> _trodden = new Dictionary<int, List<Vec2>>();

            void BeginsUltimate()
            {
                _trodden.Clear();
                Drag = FunnelDrag;
            }

            // Of its speed, how much this one has.
            static float PaceOf(BossBeat beat)
            {
                switch (Named(beat.Repeats ? beat.Of : beat.Id))
                {
                    case "tongue":
                        return Quicker[Math.Min(Again(beat.Id), Quicker.Length - 1)];
                    case "slough":
                        return Quicker[Math.Min(Again(beat.Id), Quicker.Length - 1)] * Lagging;
                    case "gush":
                    case "spout":
                        return -Quicker[Quicker.Length - 1];
                    default:
                        return 1;
                }
            }

            DeviceSpot[] UltimateSpots(BossBeat beat, Player target, Vec2 up, float far)
            {
                int act = Again(beat.Id);
                float bearing = up.Angle;
                switch (Named(beat.Id))
                {
                    // One tongue, then two over against each other, then three.
                    case "tongue":
                    {
                        Drag = Drags[Math.Min(act, Drags.Length - 1)];
                        var tongues = new DeviceSpot[act + 1];
                        for (int i = 0; i <= act; i++)
                        {
                            var way = Vec2.FromAngle(bearing + i * 2 * MathF.PI / (act + 1));
                            tongues[i] = new DeviceSpot((i == 0 ? target.Position : Boss.Home + way * far) + way * Over, way * -1);
                        }
                        return tongues;
                    }
                    case "slough":
                        return Slough(beat, act);
                    case "gush":
                        Drag = -SpatDrag;
                        return new[] { new DeviceSpot(Boss.Home, up) };
                    case "spout":
                    {
                        var jets = new DeviceSpot[3];
                        for (int i = 0; i < 3; i++) jets[i] = new DeviceSpot(Boss.Home, Vec2.FromAngle(bearing + i * 2 * MathF.PI / 3));
                        return jets;
                    }
                    case "trod":
                        return Trod(act);
                    case "jaw":
                    case "gulp":
                        return new[] { new DeviceSpot(Boss.Home, up, beat.Size, beat.Width) };
                    default:
                        return null;
                }
            }

            // Over the head of each tongue now falling, and a little to either side of it.
            DeviceSpot[] Slough(BossBeat beat, int act)
            {
                var spots = new List<DeviceSpot>();
                int each = act == 0 ? 5 : act == 1 ? 4 : 3;
                foreach (var tongue in Boss.Score.Laid.Where(l => l.Key.Item1 == (act == 0 ? "tongue" : "tongue" + (act + 1))).SelectMany(l => l.Value))
                {
                    var off = tongue.At - Boss.Home;
                    float out_ = Math.Min(off.Length + 0.8f, Boss.ArenaRadius - beat.Size * 0.5f);
                    for (int i = 0; i < each; i++)
                    {
                        float at = off.Angle + (i - (each - 1) / 2f) * beat.Size * 2.5f / out_;
                        spots.Add(new DeviceSpot(Spot(at, out_), Vec2.FromAngle(at) * -1));
                    }
                }
                return spots.ToArray();
            }

            // The ground given way under everyone and behind them; of many, less behind each.
            DeviceSpot[] Trod(int act)
            {
                var spots = new List<DeviceSpot>();
                var walkers = World.Fighters(Boss);
                int each = Math.Max(1, Treads[Math.Min(act, Treads.Length - 1)] / Math.Max(1, walkers.Count));
                foreach (var one in walkers)
                {
                    spots.Add(new DeviceSpot(one.Position, new Vec2(0, -1)));
                    if (!_trodden.TryGetValue(one.Id, out var trail)) continue;
                    int taken = 1;
                    for (int i = trail.Count - 1; i >= 0 && taken < each; i--)
                    {
                        if (spots.Any(s => Vec2.Distance(s.At, trail[i]) < TreadStep * 0.7f)) continue;
                        spots.Add(new DeviceSpot(trail[i], new Vec2(0, -1)));
                        taken++;
                    }
                }
                return spots.ToArray();
            }

            // Kept while the maw goes on: a place every so many tiles.
            void Tread(List<Player> fighters)
            {
                bool striking = Boss.Score != null && World.BeatsLeft(Boss) > 0;
                if (!striking) Drag = FunnelDrag;
                if (!striking || Boss.Attack?.Id != "maw") return;
                foreach (var one in fighters)
                {
                    if (!_trodden.TryGetValue(one.Id, out var trail)) _trodden[one.Id] = trail = new List<Vec2>();
                    if (trail.Count > 0 && Vec2.Distance(trail[trail.Count - 1], one.Position) < TreadStep) continue;
                    trail.Add(one.Position);
                    if (trail.Count > TreadsKept) trail.RemoveAt(0);
                }
            }
        }
    }
}
