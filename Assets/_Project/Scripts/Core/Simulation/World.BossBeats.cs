using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Beaten attacks at work (AttackShape.Beats, BossBeats.cs, Docs/BossRework.md 3). As the boss winds up, the beats of
    // its phase are written out as a score; each tick those due are laid where things stand then, so a later one is aimed
    // at where its target has got to. The boss rests once the last has landed.
    public sealed partial class World
    {
        internal sealed class BeatScore
        {
            public BossAttack Attack;
            public readonly List<(long Tick, BossBeat Beat, int Run)> Due = new List<(long, BossBeat, int)>();
            // What each beat laid, by its id and run: for those that come again where it struck.
            public readonly Dictionary<(string, int), List<(Vec2 At, Vec2 Way, float Size, float Width)>> Laid = new Dictionary<(string, int), List<(Vec2, Vec2, float, float)>>();
            // The prints its beats of steps are laid on, by the beat that took them (World.OldDemonKing.Trail.cs).
            public readonly Dictionary<string, List<(Vec2 At, Vec2 Way)>> Trails = new Dictionary<string, List<(Vec2, Vec2)>>();
            public long Ends;
            public int Side;
            // Where the last of its lines ended (BeatFrom.End).
            public Vec2 End;
            // Where the stars of the void devourer's sky stand (StarOf).
            public Vec2[] Stars;
            public float Any;
            // Ticks later than written all of it lands (World.BellLate); what shows at the start is shown so much longer.
            public int Late;
            // A finisher's: one struck by any of it is spared the rest.
            public int Group;
            public readonly HashSet<int> Struck = new HashSet<int>();
            // The step under way, the cuts that read a habit still to land, and one that read wrong (World.HeroKyle.Feet.cs).
            public TwinRide Step;
            public readonly List<KyleRead> Reading = new List<KyleRead>();
            public bool Misread, Opens;
        }

        // Where each player is heading, in tiles a second (BeatFrom.Lead), kept while a boss with beats fights.
        readonly Dictionary<int, (Vec2 At, Vec2 Speed)> _strides = new Dictionary<int, (Vec2, Vec2)>();
        // The farthest ahead of someone a beat is aimed.
        const float MostLead = 3.2f;

        void BeginBeats(Boss boss, BossAttack attack)
        {
            boss.Score = null;
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 2000 + (ulong)boss.Id);
            var score = new BeatScore { Attack = attack, Side = roll.NextFloat() < 0.5f ? -1 : 1, Any = roll.NextFloat() * 360, Late = BellLate(boss, attack) };
            foreach (var beat in attack.Beats.Where(b => b.InPhase(boss.Phase) && Awake(boss, b) && Comes(boss, b)))
            {
                int runs = IsStill(beat) ? 1 : beat.Again, late = beat.At > 0 ? score.Late : 0;
                for (int run = 0; run < runs; run++) score.Due.Add((Tick + late + After(beat.At + beat.Every * run), beat, run));
                score.Ends = Math.Max(score.Ends, Tick + score.Late + After(beat.LastLands));
            }
            score.Due.Sort((a, b) => a.Tick != b.Tick ? a.Tick.CompareTo(b.Tick) : a.Beat.Index != b.Beat.Index ? a.Beat.Index.CompareTo(b.Beat.Index) : a.Run.CompareTo(b.Run));
            if (attack.Base.Joint && boss.IsSecond && boss.Lead.Score is BeatScore lead)
            {
                // One attack of the two: the same side and way, and one finisher's strike.
                score.Side = lead.Side;
                score.Any = lead.Any;
                score.Group = lead.Group;
            }
            // His spirals go round the way his target has been going.
            if (OnThrone(boss) && Circled(boss, boss.TargetId) is int circled && circled != 0) score.Side = circled;
            boss.Rides.Clear();
            score.End = boss.Position;
            TakeStand(boss, attack, score);
            ReadyPlumes(boss, attack, score);
            if (IsClock(boss)) SetOnFace(boss, attack, score, _players);
            boss.Score = score;
            DeviceOf(boss)?.Begins(attack);
        }

        // Ticks is never less than one; what comes at the very start is laid with the wind-up.
        static int After(float seconds) => (int)MathF.Round(seconds * TicksPerSecond);

        void WorkBeats(Boss boss, List<Player> fighters)
        {
            JudgeUltimate(boss, fighters);
            if (boss.Definition.Attacks.Any(a => a.Beats.Count > 0)) Stride(fighters);
            if (boss.Definition.ReadsHabits) boss.Habit = HabitOf(fighters.FirstOrDefault(p => p.Id == boss.TargetId));
            boss.Device?.Work(fighters);
            var score = boss.Score;
            if (score == null) return;
            // Felled, staggered, roaring or at something else: the rest of it does not come.
            if (boss.Attack != score.Attack || !(boss.State == BossState.Telegraph || boss.State == BossState.Recover || boss.State == BossState.Scatter || boss.State == BossState.Charge && (boss.Attack.Shape == AttackShape.Pass || boss.Attack.Shape == AttackShape.Charge)) || fighters.Count == 0)
            {
                boss.Score = null;
                return;
            }
            while (score.Due.Count > 0 && score.Due[0].Tick <= Tick)
            {
                var (_, beat, run) = score.Due[0];
                score.Due.RemoveAt(0);
                LayBeat(boss, score, beat, run, fighters);
            }
        }

        void Stride(List<Player> fighters)
        {
            foreach (var player in fighters)
            {
                _strides.TryGetValue(player.Id, out var was);
                var step = (player.Position - was.At) * TicksPerSecond;
                // A leap or a way through a door is no walk.
                if (step.Length > 14) step = Vec2.Zero;
                _strides[player.Id] = (player.Position, was.Speed * 0.75f + step * 0.25f);
            }
        }

        void LayBeat(Boss boss, BeatScore score, BossBeat beat, int run, List<Player> fighters)
        {
            // The other of a pair has fallen since: what the two make of it together does not come.
            if (!Comes(boss, beat)) return;
            if (IsClock(boss) && CogCaught(boss, score, beat, run)) return;
            var target = fighters.FirstOrDefault(p => p.Id == boss.TargetId) ?? fighters[0];
            long lands = Tick + Ticks(beat.Tell) + (beat.At > 0 ? 0 : score.Late);
            int group = 0, order = 0;
            UltimateBlow(boss, score, beat, run);
            UltimateBlow(boss, score, beat, run);
            if (boss.Definition.Swarms && FloodRuns(boss, score, beat, target, lands)) return;
            UltimateBlow(boss, score, beat, run);
            UltimateBlow(boss, score, beat, run);
            BeforePlume(boss, score, beat, run, fighters);
            var goal = boss.Plumes ? PlumeGoal(boss, score, beat, run) : null;
            Vec2? next = beat.Aim == BeatAim.Stars ? StarOf(boss, score, target, run + 1) : (Vec2?)null;
            void Lay(Vec2 at, Vec2 way, float size, float width, HazardShape? shape = null)
            {
                (size, width) = Slimmed(boss, score.Attack, beat, size, width);
                if (goal is Vec2 end) size = Math.Min(size, Vec2.Distance(at, end) + (beat.Aim == BeatAim.Lamp ? PastLamp : PastQuill));
                if (next is Vec2 star && beat.Out == 0) size = Vec2.Distance(at, star);
                if (score.Attack.Id == EmberWheel && beat.Shape == HazardShape.Line && Tints(boss) && beat.From != BeatFrom.Glass) size = WingUntilIce(boss, at, way, size);
                if (Strides(boss, beat)) Stride(boss, score, at, lands);
                if (beat.Shape == HazardShape.Line && Tints(boss) && Slides(score.Attack) && beat.From != BeatFrom.Glass)
                {
                    size = ToWall(boss, at, way, size);
                    score.End = at + way * size;
                    boss.Rides.Add(new TwinRide { From = at, To = score.End, Starts = lands - Ticks(RideSeconds), Lands = lands });
                }
                var (hand, cause, index) = LaidBy(boss, score.Attack, beat);
                var hazard = AddHazard(hand, cause, shape ?? beat.Shape, at, way, size, width, Math.Max(1, (int)MathF.Round(score.Attack.Damage * beat.Share)), lands);
                hazard.Beat = index;
                hazard.Shelters = hand != boss;
                if (Storms(boss, beat)) hazard.SparedOn = TintOf(boss.Twin);
                else if (Shuts(boss, score.Attack, beat)) ShutDoor(boss, hazard);
                hazard.Order = order;
                if (Reads(beat)) KeepRead(boss, score, beat, target, hazard);
                if (boss.Definition.Floats) MarkDevoured(boss, score, beat, run, hazard);
                if (boss.Plumes) MarkPlume(boss, score, beat, run, hazard);
                boss.Device?.Keep(hazard, beat, run);
                if (boss.Definition.Swarms) MarkPlague(boss, score, beat, hazard);
                if (score.Attack.Warning == AttackWarning.Strong)
                {
                    // One finisher strikes a player once.
                    if (score.Group == 0) score.Group = hazard.Id;
                    hazard.Group = score.Group;
                    hazard.Once = true;
                    foreach (int struck in score.Struck) hazard.Struck.Add(struck);
                    KeepUltimate(boss, score, beat, hazard);
                }
                else hazard.Group = group = group == 0 ? hazard.Id : group;
                if (!beat.Repeats)
                {
                    if (!score.Laid.TryGetValue((beat.Id, run), out var list)) score.Laid[(beat.Id, run)] = list = new List<(Vec2, Vec2, float, float)>();
                    list.Add((at, way, size, width));
                }
            }

            if (beat.Repeats)
            {
                var of = score.Attack.Beats.Last(b => b.Id == beat.Of && !b.Repeats && b.InPhase(boss.Phase));
                if (!score.Laid.TryGetValue((beat.Of, run % of.Again), out var was)) return;
                foreach (var (at, way, size, width) in was.ToList())
                    if (beat.From == BeatFrom.Glass) Lay(InGlass(boss, at), new Vec2(-way.X, way.Y), size, width);
                    else Lay(beat.From == BeatFrom.Same ? at : boss.Home * 2 - at, beat.From == BeatFrom.Same ? way : way * -1,
                        beat.Size > 0 ? beat.Size : size, beat.Width > 0 ? beat.Width : width);
                if (of.From == BeatFrom.Steps && run == 0) RetraceAgain(boss, score, beat, of, target, lands);
                return;
            }
            if (beat.From == BeatFrom.Steps)
            {
                LayTrail(boss, score, beat, run, target, lands, Lay);
                return;
            }
            if (beat.From == BeatFrom.Device)
            {
                foreach (var spot in boss.Device?.Spots(beat, run, target) ?? Array.Empty<DeviceSpot>())
                {
                    float angle = spot.Way.Angle + score.Side * (beat.Turn + beat.Spin * run) * MathF.PI / 180;
                    for (int i = 0; i < beat.Count; i++)
                    {
                        float place = i - (beat.Count - 1) / 2f;
                        var way = Vec2.FromAngle(angle + place * beat.Fan * MathF.PI / 180);
                        Lay(spot.At + way * (beat.Out + beat.Grow * run) + new Vec2(-way.Y, way.X) * beat.Gap * place, way,
                            spot.Size > 0 ? spot.Size : beat.Size, spot.Width > 0 ? spot.Width : beat.Width, spot.Shape);
                    }
                }
                return;
            }
            var spots = beat.From switch
            {
                BeatFrom.Boss => new[] { BeatsFrom(boss, score.Attack) },
                BeatFrom.Middle => new[] { Sweeps(boss, beat, target) ?? boss.Home },
                BeatFrom.Across => new[] { boss.Home * 2 - target.Position },
                BeatFrom.Lead => new[] { target.Position + Ahead(target, beat.Tell) },
                BeatFrom.Habit => new[] { HabitSpot(boss, target) },
                BeatFrom.Each => fighters.Select(p => p.Position).ToArray(),
                BeatFrom.Heaps => HeapSpots(boss, target),
                BeatFrom.Holes => HoleSpots(boss, target),
                BeatFrom.Floor => TintedSpots(boss, target),
                BeatFrom.End => new[] { score.End },
                BeatFrom.Feathers => QuillSpots(boss, beat),
                BeatFrom.Lamps => LampSpots(boss, beat, run),
                BeatFrom.Rim => new[] { RimSpot(boss, score) },
                BeatFrom.Stars => new[] { StarOf(boss, score, target, run) },
                BeatFrom.Step => new[] { StepTo(boss, score, target) },
                BeatFrom.Shade => new[] { StepSpot(boss, target) },
                _ => new[] { target.Position },
            };
            void LayRun(Vec2 spot, float aim, int turn, float across)
            {
                float angle = aim + score.Side * (beat.Turn + beat.Spin * turn) * MathF.PI / 180;
                bool ring = beat.Shape == HazardShape.Ring || beat.Shape == HazardShape.Maze || beat.Shape == HazardShape.Arc || beat.Shape == HazardShape.Blot;
                for (int i = 0; i < beat.Count; i++)
                {
                    float place = i - (beat.Count - 1) / 2f;
                    var way = Vec2.FromAngle(angle + place * beat.Fan * MathF.PI / 180);
                    var at = spot + way * (beat.Out + (ring ? 0 : beat.Grow * turn)) + new Vec2(-way.Y, way.X) * (beat.Gap * place + across);
                    float wider = ring ? beat.Grow * turn : 0;
                    Lay(at, way, beat.Size + wider, beat.Width + wider);
                }
            }
            foreach (var spot in spots)
            {
                float aim = next is Vec2 on ? (on - spot).Angle : goal is Vec2 to && Vec2.Distance(to, spot) > 0.1f ? (to - spot).Angle : beat.Aim == BeatAim.Habit ? HabitAim(boss, target, beat.From) : Facing(boss, score, beat, target, spot);
                if (!IsStill(beat))
                {
                    LayRun(spot, aim, run, 0);
                    continue;
                }
                // Shown together and let go one after another (World.RoyalColossus.cs); gap is then from one to the next.
                StopTime(boss, lands);
                long first = lands;
                foreach (int turn in StillOrder(boss, beat))
                {
                    lands = first + After(beat.Every * order);
                    order++;
                    group = 0;
                    LayRun(spot, aim, turn, beat.Count > 1 ? 0 : beat.Gap * (turn - (beat.Again - 1) / 2f));
                }
            }
        }

        Vec2 Ahead(Player player, float seconds)
        {
            var ahead = (_strides.TryGetValue(player.Id, out var stride) ? stride.Speed : Vec2.Zero) * seconds;
            return ahead.Length > MostLead ? ahead.Normalized * MostLead : ahead;
        }

        static float Facing(Boss boss, BeatScore score, BossBeat beat, Player target, Vec2 spot)
        {
            float Or(Vec2 way) => (way.LengthSquared > 0.01f ? way : boss.Facing).Angle;
            return beat.Aim switch
            {
                BeatAim.Facing => boss.Facing.Angle,
                BeatAim.Out => Or(spot - boss.Home),
                BeatAim.Any => score.Any * MathF.PI / 180,
                BeatAim.Angle => beat.Angle * MathF.PI / 180,
                _ => Or(Vec2.Distance(spot, target.Position) > 0.5f ? target.Position - spot : target.Position - boss.Position),
            };
        }

        // Ticks till the last of it has landed.
        long BeatsLeft(Boss boss) => boss.Score == null ? 0 : Math.Max(0, boss.Score.Ends - Tick);
    }
}
