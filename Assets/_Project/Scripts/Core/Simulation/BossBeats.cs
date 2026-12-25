using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Core
{
    // Where a beat's mark is measured from, as it is shown.
    public enum BeatFrom : byte
    {
        // The boss; the one it is aimed at; where that one is walking to by the time it lands; each fighter.
        Boss,
        Target,
        Lead,
        Each,
        // The arena's middle; across it from the one it is aimed at.
        Middle,
        Across,
        // Where another beat of the same attack was laid, or across the middle from there (BossBeat.Of).
        Same,
        Mirror,
        // Each heap of rats that stands (the plague marshal's, World.HeapSpots).
        Heaps,
        // Where the one it is aimed at would be after rolling the way they mostly roll (World.HabitOf, World.HeroKyle.cs).
        Habit,
        // Each hole it has eaten in the ground (the void devourer's, World.HoleSpots).
        Holes,
        // Where the last blows of its own colour left the ground so, the newest few (World.TintedSpots); where the last line of
        // the same attack ended (World.BossTwin.Marks.cs).
        Floor,
        End,
        // Each feather stuck in the ground; each lamp of the fight in turn (the black-winged apostle's,
        // World.FallenApostle.Quills.cs).
        Feathers,
        Lamps,
        // Wherever its boss's own device says, and that way unless the beat aims (World.BossDevice.cs).
        Device,
        // Another beat of the same attack seen in the mirror between the gate twins: across the line that parts their halves
        // of the hall, left for right (World.BossTwin.Glass.cs).
        Glass,
        // Out over the void where its tail comes from; each star of its sky in turn, one a run (the void devourer's,
        // World.VoidDevourer.Stars.cs).
        Rim,
        Stars,
        // Where he steps to shut the way the one he is aimed at mostly rolls, stepping there as it shows; the same with
        // his black shade standing there in his stead (World.HeroKyle.Feet.cs).
        Step,
        Shade,
        // The prints of the way the one it is aimed at walked, gap tiles apart, the oldest first; or the prints another beat
        // took (BossBeat.Of). The old demon king's, World.OldDemonKing.Trail.cs.
        Steps,
    }

    // Which way a beat faces before turn, spin and fan.
    public enum BeatAim : byte
    {
        // Toward the one it is aimed at (from the boss when it is laid on them); the way the boss faced as it began; out
        // from the arena's middle; a way rolled once for the whole attack; the angle given (BossBeat.Angle).
        Target,
        Facing,
        Out,
        Any,
        Angle,
        // The way the one it is aimed at mostly rolls; from the boss, toward where that would take them.
        Habit,
        // The lamp that burns, no farther than it; the next stuck feather (World.PlumeGoal).
        Lamp,
        Feathers,
        // The next star of its sky, and as far as that where it starts at one.
        Stars,
        // The way the walk went at that print (BeatFrom.Steps).
        Stride,
    }

    // Beats may be laid over an attack of any other shape too, landing beside what that does by itself.
    // One beat of a beaten attack (AttackShape.Beats, boss_beats.csv, Docs/BossRework.md 3): marks shown together some
    // time into the attack, landing together their tell later. An attack is a list of these, so what a boss does one
    // after another, all at once, or again where it struck before is written in the sheet, not in code.
    public sealed class BossBeat
    {
        public string Id { get; internal set; }
        public IReadOnlyList<int> Phases { get; internal set; }
        // Seconds into the attack its marks show, and how long after that they land.
        public float At { get; internal set; }
        public float Tell { get; internal set; }
        // Circle, Cone, Line, Ring, Maze (a ring with a gap of World.MazeGap round its direction) or Arc (only
        // World.ArcSpan of a ring round its direction).
        public HazardShape Shape { get; internal set; }
        public BeatFrom From { get; internal set; }
        public string Of { get; internal set; }
        public BeatAim Aim { get; internal set; }
        public float Angle { get; internal set; }
        // Degrees on from the aim; which side is rolled once an attack, so a pattern is read and not learnt by heart.
        public float Turn { get; internal set; }
        // How far along its direction it is put (a line through the middle: minus half its length).
        public float Out { get; internal set; }
        // A circle's radius, a cone's or line's length, a ring's outer radius; a cone's angle, a line's width, a ring's safe
        // inner radius. For Same and Mirror nothing means as it was.
        public float Size { get; internal set; }
        public float Width { get; internal set; }
        // Copies of it at once: fan degrees and gap tiles (sideways) between one and the next.
        public int Count { get; internal set; } = 1;
        public float Fan { get; internal set; }
        public float Gap { get; internal set; }
        // How many times it comes, every so many seconds; each time turned by spin, and grown (a circle, cone or line put
        // farther out, a ring wider).
        public int Again { get; internal set; } = 1;
        public float Every { get; internal set; }
        public float Spin { get; internal set; }
        public float Grow { get; internal set; }
        // Its share of the attack's damage.
        public float Share { get; internal set; } = 1;
        // Its place among its attack's beats, from 1: what the wire carries (HazardState.Beat).
        public int Index { get; internal set; }

        public bool Repeats => From == BeatFrom.Same || From == BeatFrom.Mirror || From == BeatFrom.Glass;
        public bool InPhase(int phase) => Phases.Count == 0 || Phases.Contains(phase);
        public float FirstLands => At + Tell;
        public float LastLands => At + Every * (Again - 1) + Tell;
    }

    // Reads boss_beats.csv onto the bosses' beaten attacks.
    public static class BossBeatSheet
    {
        public const string BeatsFile = "boss_beats.csv";
        // The least a mark is shown for, the most marks one beat lays at once, and the most beats one attack may name (what
        // the wire has room for).
        public const float LeastTell = 0.55f;
        public const int MostCopies = 12, MostBeats = 31;

        static readonly string[] Columns =
            { "boss", "attack", "phases", "id", "at", "tell", "shape", "from", "aim", "turn", "out", "size", "width", "count", "fan", "gap", "again", "every", "spin", "grow", "share" };

        internal static void Parse(string csv, List<BossDefinition> bosses, List<string> errors)
        {
            if (!string.IsNullOrEmpty(csv))
            {
                var table = CsvTable.Read(csv);
                var missing = table.MissingColumns(Columns);
                if (missing.Count > 0)
                {
                    errors.Add($"{BeatsFile}: 열이 없습니다: {string.Join(", ", missing)}");
                    return;
                }
                foreach (var row in table.Rows)
                {
                    try
                    {
                        var boss = bosses.FirstOrDefault(b => b.Id == row["boss"]) ?? throw new FormatException($"보스 '{row["boss"]}'가 없습니다.");
                        var attack = boss.Attacks.FirstOrDefault(a => a.Id == row["attack"]) ?? throw new FormatException($"'{boss.Id}'에 공격 '{row["attack"]}'가 없습니다.");
                        if (attack.Damage <= 0) throw new FormatException($"'{attack.Id}'에는 damage가 없습니다.");
                        attack.AddBeat(Read(row, attack, boss));
                    }
                    catch (FormatException e)
                    {
                        errors.Add($"{BeatsFile} {row.Line}행: {e.Message}");
                    }
                }
            }
            foreach (var boss in bosses)
                foreach (var attack in boss.Attacks.Where(a => a.Shape == AttackShape.Beats))
                    for (int phase = 1; phase <= boss.PhaseCount; phase++)
                    {
                        if (!attack.InPhase(phase)) continue;
                        var beats = attack.Beats.Where(b => b.InPhase(phase)).ToList();
                        if (beats.Count == 0) errors.Add($"{BeatsFile}: '{boss.Id}'의 '{attack.Id}'에 {phase}페이즈 박자가 없습니다.");
                        // The boss swings as the first of them lands.
                        // The other of a pair may come in later with its share of what they lay together.
                        else if (attack.Weight <= 0 && boss.IsSecond ? beats.Min(b => b.FirstLands) < attack.Telegraph - 0.04f : Math.Abs(beats.Min(b => b.FirstLands) - attack.Telegraph) > 0.04f)
                            errors.Add($"{BeatsFile}: '{boss.Id}'의 '{attack.Id}'는 {phase}페이즈 첫 박자가 떨어지는 때({beats.Min(b => b.FirstLands).ToString(CultureInfo.InvariantCulture)}초)와 telegraph가 같아야 합니다.");
                    }
        }

        static BossBeat Read(CsvRow row, BossAttack attack, BossDefinition boss)
        {
            float Num(string column, float none = 0) => row[column].Length == 0 ? none : SheetValues.ParseSignedDecimal(row[column], column);
            string id = row["id"];
            if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
            if (attack.Beats.Count >= MostBeats) throw new FormatException($"박자는 공격 하나에 {MostBeats}개까지입니다.");
            var phases = row["phases"].Split('|').Where(p => p.Trim().Length > 0).Select(p => SheetValues.ParseNumber(p.Trim(), "phases")).ToList();
            if (phases.Any(p => p < 1 || p > boss.PhaseCount)) throw new FormatException($"phases는 1~{boss.PhaseCount} 사이여야 합니다.");
            var from = row["from"].Split(':');
            string aim = row["aim"];
            var beat = new BossBeat
            {
                Id = id,
                Phases = phases,
                At = Num("at"),
                Tell = Num("tell"),
                Shape = row["shape"].Length == 0 ? HazardShape.Circle : SheetValues.ParseEnum<HazardShape>(row["shape"], "shape"),
                From = SheetValues.ParseEnum<BeatFrom>(from[0], "from"),
                Of = from.Length > 1 ? from[1].Trim() : null,
                Turn = Num("turn"),
                Out = Num("out"),
                Size = Num("size"),
                Width = Num("width"),
                Count = (int)Num("count", 1),
                Fan = Num("fan"),
                Gap = Num("gap"),
                Again = (int)Num("again", 1),
                Every = Num("every"),
                Spin = Num("spin"),
                Grow = Num("grow"),
                Share = Num("share", 1),
                Index = attack.Beats.Count + 1,
            };
            if (aim.Length > 0 && (char.IsDigit(aim[0]) || aim[0] == '-'))
            {
                beat.Aim = BeatAim.Angle;
                beat.Angle = SheetValues.ParseSignedDecimal(aim, "aim");
            }
            else if (aim.Length > 0) beat.Aim = SheetValues.ParseEnum<BeatAim>(aim, "aim");

            if (beat.At < 0) throw new FormatException("at은 0초부터입니다.");
            if (beat.Tell < LeastTell) throw new FormatException($"tell은 {LeastTell.ToString(CultureInfo.InvariantCulture)}초부터입니다.");
            if (beat.Count < 1 || beat.Count > MostCopies) throw new FormatException($"count는 1~{MostCopies}입니다.");
            if (beat.Again < 1 || beat.Again > 1 && beat.Every <= 0) throw new FormatException("again을 쓰면 every(사이 초)가 필요합니다.");
            if (beat.Share <= 0 || beat.Share > 1) throw new FormatException("share는 0보다 크고 1까지입니다.");
            if (beat.Repeats)
            {
                var of = attack.Beats.LastOrDefault(b => b.Id == beat.Of) ?? throw new FormatException($"from은 앞에 적은 박자의 id를 :로 적습니다. 예: same:cut('{row["from"]}')");
                if (of.Repeats) throw new FormatException("되풀이하는 박자를 다시 되풀이할 수는 없습니다.");
                if (beat.At < of.At) throw new FormatException("되풀이는 원래 박자가 나온 뒤에 옵니다.");
                beat.Shape = of.Shape;
                if (row["again"].Length == 0)
                {
                    beat.Again = of.Again;
                    beat.Every = of.Every;
                }
                return beat;
            }
            if (beat.From == BeatFrom.Steps)
            {
                if (beat.Gap <= 0) throw new FormatException("from이 steps면 gap(발자국 사이 칸)이 필요합니다.");
                if (beat.Of != null && !attack.Beats.Any(b => b.Id == beat.Of && b.From == BeatFrom.Steps && b.At <= beat.At)) throw new FormatException($"steps:는 앞에 적은 steps 박자의 id를 적습니다('{row["from"]}').");
            }
            else if (beat.Aim == BeatAim.Stride) throw new FormatException("aim stride는 from이 steps일 때만 씁니다.");
            bool wide = beat.Shape == HazardShape.Cone || beat.Shape == HazardShape.Line || beat.Shape == HazardShape.Maze || beat.Shape == HazardShape.Arc || beat.Shape == HazardShape.Herd || beat.Shape == HazardShape.Blot;
            // A wall is laid by the boss it is of (World.PlagueMarshal.Ultimates.cs).
            if (beat.Shape == HazardShape.Wave && !boss.Swarms) throw new FormatException("wave는 역병 원수의 박자에만 씁니다.");
            if (beat.Shape != HazardShape.Circle && beat.Shape != HazardShape.Ring && beat.Shape != HazardShape.Wave && !wide) throw new FormatException("shape는 circle, cone, line, ring, maze, arc, herd, blot입니다.");
            if (beat.Size <= 0 || wide && beat.Width <= 0) throw new FormatException("size(와 cone·line·maze·arc·herd·blot의 width)가 필요합니다.");
            return beat;
        }
    }
}
