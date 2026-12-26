using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- R2 (2026-11-28, Docs/BossRedesign.md 7.1 T3·T9, Docs/Bosses.md "지형·물체·분노"): what bosses.csv says about the
    // ground and the things in the arena, and how a boss rages. ----

    // What closes in from the arena's edge (edge column): lava that bites and slows (with cooled islands in it), a wall
    // of petals that cuts, or webs that snare.
    public enum EdgeKind : byte
    {
        Lava,
        Petal,
        Web,
        // R3 (2026-11-28, the tide serpent's last phase): shallow water that only slows (World.PlayerWadeSpeed).
        Water,
    }

    // From Phase on, the outer Width tiles of the arena are Kind; Islands of cooled rock stand in lava's band.
    public sealed class BossEdge
    {
        public BossEdge(int phase, EdgeKind kind, float width, int islands)
        {
            Phase = phase;
            Kind = kind;
            Width = width;
            Islands = islands;
        }

        public int Phase { get; }
        public EdgeKind Kind { get; }
        public float Width { get; }
        public int Islands { get; }
    }

    // Something standing in a boss's arena (BossProp): a vent the boss bursts (AttackShape.Vent), a pillar that stops
    // the boss's shots and stuns it when it charges into it, a vein it eats to rage (R2b).
    public enum PropKind : byte
    {
        Vent,
        Pillar,
        Vein,
        // R3 (2026-11-28, the antlion): a sand pit that drags whoever is in it toward its middle (World.PitPull) and
        // bites there. A phase's first stands in the arena's middle, wide (World.BigPitRadius); the rest round it.
        Pit,
        // R4a (2026-11-28, Docs/BossRedesign.md 5.3·5.5): the queen's crystal (lit in order and bursting, AttackShape.Order;
        // a beam turns at it; a pounce breaks on it), her egg (broken in her interlude, or it hatches), Morg's banner
        // (broken, he staggers; in his interlude, it ends the interlude). All three can be broken.
        Crystal,
        Egg,
        Banner,
        // R4b (2026-11-28, Docs/BossRedesign.md 5.6·5.8): the crown wraith's mirror image (AttackShape.Clone: goes at one
        // blow, walks as the wraith walks), its puddle of sea water (a lightning blast that touches it flashes through
        // the whole puddle, World.Conduct; a sunken hand rises from it), and the void lord's gate (a beam that meets one
        // comes out of the other, World.LayBeam). Puddles and gates cannot be broken.
        Clone,
        Puddle,
        Gate,
        // A gimmick's (Docs/BossEncounters.md 3절, World.BossGimmick), standing while its boss sleeps: a plate lit by
        // stepping on it, a lamp lit by hand, a bell that rings when struck, a wedge mined with a pickaxe.
        Plate,
        Lamp,
        Bell,
        Wedge,
        // Not a boss's: marks a player laid on the ground (World.GroundMarks), drawn flat and walked over. The ranger's
        // trap, and a spring (the summoner's, the priest's 치유의 샘 and 천상의 은총; mark 1 for the priest's light).
        Snare,
        Spring,
        // The void devourer's own body (EB6, World.VoidDevourer.cs): its eyes, a fin (Order 1 left, 2 right), its tail,
        // and the scales over its throat while someone is inside it.
        Eye,
        Fin,
        Tail,
        Throat,
        // The plague marshal's (EB4, World.PlagueMarshal.cs): one of the heaps of rats it falls apart into (lit: the copy
        // in Morg's helm), and a glowing cap a wave's gap runs over (lit while its wall is to come, Order which wall).
        Rats,
        Cap,
        // EB5 (N14, World.OldDemonKing.cs): a fighter's own shadow, which walks; whose, its Order says.
        Shade,
        // The plague marshal's heap of rats that stays (World.PlagueMarshal.cs): broken, the rotten ground round it heals and
        // a sound cap (Cap) comes up where it stood.
        Nest,
        // A light in the void devourer's belly, one for each hole it has eaten (Order where along it, mark how many are out):
        // broken, that ground comes back (World.VoidDevourer.Holes.cs).
        Belly,
        // A flagstone the black knight has heaved up on end (World.BlackKnight.cs): it falls over at a later beat, and
        // broken before that it leaves a gap.
        Slab,
        // The ore in the vein eater's belly (Order which, VeinOre; a vein's Order says which it is of): goes where he goes,
        // only to be seen (World.VeinEater.cs).
        Lode,
        // The lava titan's stone, thrown or driven up, that its heat does not reach behind (World.LavaTitan.cs).
        Boulder,
        // The crown wraith's crown, off its head for the fight (World.CrownWraith.cs): lit while a blow comes of it.
        Crown,
        // Its court of ghosts, two and two (Order which pair), lit while the crown is by them or one is about a blow; and a
        // step of the crown's waltz on the floor (Order which way it points and whether it is a short one, World.StepWays):
        // lit while it is still to be taken.
        Dancer,
        Step,
        // The mad general's drummer (World.MadGeneral.cs): struck down, the company's next step comes a beat late.
        Drummer,
        // A pillar of the cave warden's that has fallen and lies there (World.CaveWarden.Lying.cs): round its middle, its
        // radius half its length, Order which way its head lies, Lit while it is in the air. Walked over; stood on, the
        // shaking of the floor does not reach one.
        Fallen,
        // One part of a body in parts (EB8, World.RedDragon.cs), by its order; it goes about with its boss, and is met through
        // the boss (Boss.Meet), not struck as a thing of the arena.
        Limb,
    }

    // What a boss's interlude asks (R4a, interlude column): its eggs broken before they hatch, or its legion's charges
    // outlasted (or its banner broken).
    public enum InterludeKind : byte
    {
        Eggs,
        Legion,
        // R4b: the crown wraith goes to mist (What, a circle attack of its own, falls now and then) and forms again with
        // Count mirror images; the void lord floats over the middle while Count rings of stars fall from the outside in,
        // each with one gap: walk the way through (World.Maze).
        Mist,
        Maze,
    }

    // From Phase's roar, for Seconds the boss cannot be hurt: Eggs lays Count eggs round the arena that hatch What (a
    // monster) unbroken at the end; Legion stands a banner before the boss and sends What (a wave attack of its own)
    // Count times. Breaking every egg, or the banner, ends it at once.
    public sealed class BossInterlude
    {
        public BossInterlude(int phase, InterludeKind kind, int count, float seconds, string what)
        {
            Phase = phase;
            Kind = kind;
            Count = count;
            Seconds = seconds;
            What = what;
        }

        public int Phase { get; }
        public InterludeKind Kind { get; }
        public int Count { get; }
        public float Seconds { get; }
        public string What { get; }
        public MonsterDefinition Hatch { get; internal set; }
        public BossAttack Charge { get; internal set; }
    }

    // How a boss rages in a phase (rage column, T9): it takes Hurt of its health (since the last) and then for Seconds
    // each attack comes once more (BossAttack.CanRepeat) and it walks Speed times as fast; then for Rest it cowers,
    // open (BossState.Spent).
    public sealed class BossRage
    {
        public BossRage(float hurt, float seconds, float rest, float speed)
        {
            Hurt = hurt;
            Seconds = seconds;
            Rest = rest;
            Speed = speed;
        }

        public float Hurt { get; }
        public float Seconds { get; }
        public float Rest { get; }
        public float Speed { get; }

        public const float DefaultSpeed = 1.2f;
    }

    public static class BossTerrainSheet
    {
        public static readonly IReadOnlyList<IReadOnlyList<(PropKind Kind, int Count)>> NoProps = new IReadOnlyList<(PropKind, int)>[0];
        public static readonly IReadOnlyList<BossRage> NoRage = new BossRage[0];

        // Most things standing for one boss at once (the snapshot carries them all, Docs/BossRedesign.md 7.1).
        public const int MaxProps = 6;

        // edge column: "3:lava:3:4" (from phase 3, the outer 3 tiles, four islands), "3:petal:2.5", "3:web:2".
        public static BossEdge Edge(string cell, int phaseCount)
        {
            if (cell.Length == 0) return null;
            var parts = cell.Split(':').Select(p => p.Trim()).ToArray();
            if (parts.Length < 3 || parts.Length > 4) throw new FormatException($"edge는 페이즈:종류:폭(:섬)으로 적습니다. 예: 3:lava:3:4('{cell}')");
            int phase = SheetValues.ParseNumber(parts[0], "edge");
            if (phase < 2 || phase > phaseCount) throw new FormatException($"edge의 페이즈는 2~{phaseCount}입니다.");
            var kind = parts[1] switch
            {
                "lava" => EdgeKind.Lava,
                "petal" => EdgeKind.Petal,
                "web" => EdgeKind.Web,
                "water" => EdgeKind.Water,
                _ => throw new FormatException($"edge의 종류는 lava, petal, web, water 가운데 하나입니다('{parts[1]}')."),
            };
            float width = SheetValues.ParseDecimal(parts[2], "edge");
            if (width < 1 || width > 4) throw new FormatException("edge의 폭은 1~4칸입니다(아레나 반지름 10칸).");
            int islands = parts.Length == 4 ? SheetValues.ParseNumber(parts[3], "edge") : 0;
            if (islands < 0 || islands > 6 || islands > 0 && kind != EdgeKind.Lava) throw new FormatException("edge의 섬은 용암에만 0~6개입니다.");
            return new BossEdge(phase, kind, width, islands);
        }

        // props column: "2:vent*3;3:vent*5" (from each phase, these replace what stood before).
        public static IReadOnlyList<IReadOnlyList<(PropKind Kind, int Count)>> Props(string cell, int phaseCount)
        {
            if (cell.Length == 0) return NoProps;
            var result = new IReadOnlyList<(PropKind, int)>[phaseCount + 1];
            foreach (var part in cell.Split(';'))
            {
                var halves = part.Split(new[] { ':' }, 2);
                if (halves.Length != 2) throw new FormatException($"props는 페이즈:종류*수로 적습니다. 예: 2:vent*3;3:vent*5('{part}')");
                int phase = SheetValues.ParseNumber(halves[0].Trim(), "props");
                if (phase < 1 || phase > phaseCount) throw new FormatException($"props의 페이즈는 1~{phaseCount}입니다.");
                if (result[phase] != null) throw new FormatException($"props에 {phase}페이즈가 두 번 있습니다.");
                var list = new List<(PropKind, int)>();
                foreach (var item in halves[1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var bits = item.Split('*');
                    var kind = bits[0] switch
                    {
                        "vent" => PropKind.Vent,
                        "pillar" => PropKind.Pillar,
                        "vein" => PropKind.Vein,
                        "pit" => PropKind.Pit,
                        "crystal" => PropKind.Crystal,
                        "banner" => PropKind.Banner,
                        "puddle" => PropKind.Puddle,
                        "gate" => PropKind.Gate,
                        "plate" => PropKind.Plate,
                        "cap" => PropKind.Cap,
                        "nest" => PropKind.Nest,
                        "lamp" => PropKind.Lamp,
                        _ => throw new FormatException($"props의 종류는 vent, pillar, vein, pit, crystal, banner, puddle, gate, plate, cap, nest, lamp 가운데 하나입니다('{bits[0]}')."),
                    };
                    int count = bits.Length == 2 ? SheetValues.ParseNumber(bits[1], "props") : 1;
                    if (bits.Length > 2 || count < 1) throw new FormatException($"props는 vent*3처럼 적습니다('{item}').");
                    list.Add((kind, count));
                }
                if (list.Sum(p => p.Item2) > MaxProps) throw new FormatException($"props는 한 페이즈에 {MaxProps}개까지입니다.");
                result[phase] = list;
            }
            return result;
        }

        // interlude column (R4a): "3:eggs:5:12:crystal_hatchling" (from phase 3's roar, five eggs, twelve seconds, what
        // they hatch), "3:legion:3:15:phantom_ranks" (three charges of that wave attack over fifteen seconds); R4b
        // "2:mist:2:6:lightning_fall" (six seconds of mist with that falling now and then, then two images),
        // "3:maze:4:12:-" (four rings of stars over twelve seconds).
        public static BossInterlude Interlude(string cell, int phaseCount)
        {
            if (cell.Length == 0) return null;
            var parts = cell.Split(':').Select(p => p.Trim()).ToArray();
            if (parts.Length != 5) throw new FormatException($"interlude는 페이즈:종류:수:초:무엇으로 적습니다. 예: 3:eggs:5:12:crystal_hatchling('{cell}')");
            int phase = SheetValues.ParseNumber(parts[0], "interlude");
            if (phase < 2 || phase > phaseCount) throw new FormatException($"interlude의 페이즈는 2~{phaseCount}입니다.");
            var kind = parts[1] switch
            {
                "eggs" => InterludeKind.Eggs,
                "legion" => InterludeKind.Legion,
                "mist" => InterludeKind.Mist,
                "maze" => InterludeKind.Maze,
                _ => throw new FormatException($"interlude의 종류는 eggs, legion, mist, maze 가운데 하나입니다('{parts[1]}')."),
            };
            int count = SheetValues.ParseNumber(parts[2], "interlude");
            float seconds = SheetValues.ParseDecimal(parts[3], "interlude");
            if (count < 1 || count > MaxProps - 1) throw new FormatException($"interlude의 수는 1~{MaxProps - 1}입니다.");
            if (seconds < 5 || seconds > 20) throw new FormatException("interlude는 5~20초입니다(Docs/BossRedesign.md 4.2: 10~15초).");
            return new BossInterlude(phase, kind, count, seconds, parts[4]);
        }

        // rage column: "2:hurt=0.1 seconds=20 rest=3;3:seconds=30". A later phase starts from the one before it.
        public static IReadOnlyList<BossRage> Rage(string cell, int phaseCount)
        {
            if (cell.Length == 0) return NoRage;
            var result = new BossRage[phaseCount + 1];
            var given = new Dictionary<int, string>();
            foreach (var part in cell.Split(';'))
            {
                var halves = part.Split(new[] { ':' }, 2);
                if (halves.Length != 2) throw new FormatException($"rage는 페이즈:hurt=몫 seconds=초 rest=초로 적습니다('{part}').");
                int phase = SheetValues.ParseNumber(halves[0].Trim(), "rage");
                if (phase < 1 || phase > phaseCount || given.ContainsKey(phase)) throw new FormatException($"rage의 페이즈는 1~{phaseCount}에서 한 번씩입니다.");
                given[phase] = halves[1];
            }
            BossRage last = null;
            for (int phase = 1; phase <= phaseCount; phase++)
            {
                if (given.TryGetValue(phase, out var text))
                {
                    float hurt = last?.Hurt ?? 0, seconds = last?.Seconds ?? 0, rest = last?.Rest ?? 0, speed = last?.Speed ?? BossRage.DefaultSpeed;
                    foreach (var change in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var kv = change.Split('=');
                        if (kv.Length != 2) throw new FormatException($"rage의 '{change}'는 seconds=20처럼 적습니다.");
                        float value = SheetValues.ParseDecimal(kv[1], "rage");
                        switch (kv[0])
                        {
                            case "hurt": hurt = value; break;
                            case "seconds": seconds = value; break;
                            case "rest": rest = value; break;
                            case "speed": speed = value; break;
                            default: throw new FormatException($"rage의 '{kv[0]}'는 hurt, seconds, rest, speed 가운데 하나입니다.");
                        }
                    }
                    if (seconds <= 0 || seconds > 60 || rest < 0 || rest > 10 || hurt < 0 || hurt > 1 || speed < 1 || speed > 2)
                        throw new FormatException("rage는 seconds 0~60초, rest 0~10초, hurt 0~1(받은 피해 몫, 0이면 먹어서만), speed 1~2입니다.");
                    last = new BossRage(hurt, seconds, rest, speed);
                }
                result[phase] = last;
            }
            return result;
        }
    }
}
