using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // A party of bots against a boss in its arena (the first unless --boss-id names another). Each bot walks in, hits the boss, uses its class skills
    // when ready, and steps out of a telegraph once it has had `reaction` seconds to notice it, the way a person
    // would; a blow about to land on it anyway it rolls through (RollBot, --no-roll to compare). Prints how long the kill took, how often the party wiped, which attacks did the damage, and how the
    // bots' own damage splits between the basic attack and each skill.
    static class BossSim
    {
        sealed class Bot
        {
            public Player Player;
            public SkillBot Skills;
            public int Deaths;
            public int Taken;
        }

        // --arena round|form: the fight in the boss's own arena alone, round or in its form; null for the world's.
        public static string Arena;

        public static void Run(
            LootData loot, MonsterData monsters, BossData bosses, int seconds, ulong seed, int players, string[] gear, ClassDefinition[] classes, float reaction, bool dodge,
            string bossId = null)
        {
            var overlaps = new Dictionary<int, int>();
            var breaths = new Dictionary<int, List<float>>();
            var leads = new Dictionary<int, (List<float> Name, List<float> Telegraph)>();
            int index = bossId == null ? 0 : bosses.Bosses.ToList().FindIndex(b => b.Id == bossId);
            if (index < 0) throw new ArgumentException($"No boss '{bossId}' in bosses.csv.");
            var definition = bosses.Bosses[index];
            World world;
            Vec2 arena;
            if (Arena == null)
            {
                var generated = WorldGenerator.Generate(seed);
                world = new World(generated.Map, generated.Spawn, monsters, seed, new WorldConfig { EnemyTarget = 0 }, loot) { KeepClear = !NoClear, Breathe = !NoBreath, BreatheBefore = !NoLead };
                arena = generated.Arenas[Math.Min(index, generated.Arenas.Count - 1)];
                world.ForceAwakening(world.PlaceBoss(definition, arena, generated.ArenaRadius), Awaken);
            }
            else
            {
                // The boss's own arena alone (arenas.csv), round or carved into its form (Docs/BossArenas.md A2), the
                // party coming in from below: the same walk in either way, so the two fights compare.
                if (definition.Arena == null)
                {
                    string folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "_Project", "Data", "Bosses", ArenaSheet.File);
                    ArenaSheet.Parse(File.ReadAllText(Path.GetFullPath(folder)), bosses);
                }
                var kind = definition.Arena?.Kind ?? ArenaKind.Plain;
                var form = Arena == "form" ? definition.Arena?.Shape ?? ArenaForm.Round : ArenaForm.Round;
                TileMap map;
                ArenaShape shape;
                Vec2 spawn;
                if (Arena == "form" && definition.Arena?.Lair == true)
                {
                    // Its lair (A4) as the door lays it, the party coming in at its way in.
                    map = new TileMap(160, 24, TileType.Wall);
                    map.AddPocket(DungeonPocket.Rows);
                    DungeonLayout layout;
                    (layout, shape) = LairGenerator.Lay(map, 0, seed, definition);
                    spawn = layout.Entrance;
                }
                else
                {
                    map = WorldGenerator.ArenaSample(kind, form, seed, out shape);
                    spawn = TileMap.Center(map.Width / 2, 2);
                }
                world = new World(map, spawn, monsters, seed, new WorldConfig { EnemyTarget = 0 }, loot) { KeepClear = !NoClear, Breathe = !NoBreath, BreatheBefore = !NoLead };
                world.ForceAwakening(world.PlaceBoss(definition, shape), Awaken);
                arena = shape.Middle;
                Console.WriteLine($"아레나: {kind} {shape.Form} (넓이 {shape.Span:0.0}칸)");
            }

            // Echoes come only of bosses beaten (EB2): the fullest fight, with all of them.
            world.ForceEchoes(definition);
            var random = new GameRandom(seed, 99);
            var generator = new LootGenerator(loot);
            var bots = new List<Bot>();
            for (int i = 0; i < players; i++)
            {
                var equipment = new Equipment();
                foreach (string id in gear)
                {
                    // "--gear stardust_armor+core_hero_kyle": the piece with that gear core in it.
                    var cored = id.Split('+');
                    var itemBase = loot.FindBase(cored[0]);
                    var item = generator.RollItem(itemBase, itemBase.Level, Rarity.Common, random);
                    if (cored.Length > 1) item.Core = loot.CoreOf(cored[1]) ?? throw new ArgumentException($"No core '{cored[1]}' in cores.csv.");
                    // A second weapon goes to the spare slot (Docs/Weapons.md): "--gear iron_bow,iron_sword" holds the bow.
                    if (itemBase.Slot == ItemSlot.Weapon && equipment[ItemSlot.Weapon] != null) equipment.EquipSpare(item);
                    else equipment.Equip(item);
                }
                var player = world.AddPlayer("bot" + (i + 1), equipment, classes);
                bots.Add(new Bot { Player = player, Skills = new SkillBot(player, loot) });
            }

            var toArena = new FlowField(world.Map);
            // The middle may be a wall (ArenaForm.Split): the open ground nearest to it.
            for (int off = 0; off < 6 && Collision.Overlaps(world.Map, arena, World.PlayerRadius); off++) arena += new Vec2(1, 0);
            toArena.Build(new[] { arena }, 200);
            int reactionTicks = World.Ticks(reaction);
            var takenByAttack = new Dictionary<string, int>();
            var phaseStarts = new List<(int Phase, double Seconds)>();
            var diedIn = new List<string>();
            int wakes = 0;
            double? killedAt = null;
            // Each finisher named in the last attempt (the one that killed it), by the phase it came in (2026-11-29).
            var finishers = new Dictionary<(string Name, int Phase), int>();
            bool announcing = false;
            // What each finisher found standing and what it marked as it was laid (every attempt): one that leans on what an
            // earlier attack left shows here whether anything was left (2026-12-25, the queen's constellation).
            var laid = new List<(string Name, string Standing, int Marks)>();
            int dealt = 0;
            var pace = new PaceWatch();

            for (int tick = 0; tick < seconds * World.TicksPerSecond && killedAt == null; tick++)
            {
                foreach (var bot in bots)
                {
                    Drive(world, bot.Player, toArena, arena, reactionTicks, dodge);
                    var boss = Prey(world);
                    bool fighting = boss != null && boss.Arena.Holds(bot.Player.Position, 2);
                    bot.Skills.Use(world, boss?.Position ?? arena, fighting);
                }
                // A gimmick's puzzle is not what this measures (BE3): it wakes once the party stands on its ground.
                foreach (var sleeping in world.Bosses.Where(b => b.State == BossState.Dormant && b.Definition.Arena?.Wake == BossWake.Gimmick).ToList())
                    if (bots.Any(b => !b.Player.IsDead && sleeping.Arena.Holds(b.Player.Position, 0))) Solve(world, sleeping);
                world.Step();
                foreach (var b in world.Bosses)
                {
                    pace.Watch(world, b);
                    overlaps[b.Id] = b.MarkOverlaps;
                    breaths[b.Id] = b.Breaths;
                    leads[b.Id] = (b.NameLeads, b.Leads);
                }
                var named = world.Bosses.FirstOrDefault();
                bool nowAnnouncing = named != null && named.State == BossState.Announce;
                if (nowAnnouncing && !announcing && named.Attack != null)
                {
                    var key = (named.Attack.Base.Name, named.Phase);
                    finishers[key] = finishers.GetValueOrDefault(key) + 1;
                }
                if (announcing && !nowAnnouncing && named != null && named.State == BossState.Telegraph && named.Attack != null)
                {
                    var standing = world.Props.Where(p => p.Owner == named.Id).GroupBy(p => p.Kind + (p.Kind == PropKind.Crystal && p.MaxHealth > named.MaxHealth * (World.CageCrystalShare + World.CrystalShare) / 2 ? "(고리)" : "")).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}").ToList();
                    int webs = world.Hazards.Count(h => h.Source == named.Id && h.Shape == HazardShape.Web);
                    if (webs > 0) standing.Add($"Web {webs}");
                    laid.Add((named.Attack.Base.Name, standing.Count == 0 ? "없음" : string.Join("·", standing), named.Attack.Shape == AttackShape.Order ? world.Hazards.Count(h => h.Source == named.Id && h.Order > 0)
                        : world.Hazards.Count(h => h.Source == named.Id && h.Damage > 0 && !h.Lingers && h.StartTick >= world.Tick - 1)));
                }
                announcing = nowAnnouncing;
                foreach (var e in world.TakeEvents())
                {
                    foreach (var counting in bots) counting.Skills.Count(e);
                    var bot = bots.FirstOrDefault(b => b.Player.Id == e.Target);
                    if (e.Type == SimEventType.Hit && bot != null)
                    {
                        bot.Taken += e.Amount;
                        string cause = world.FindBoss(e.Source) == null && e.Cause == 0 ? "슬라임"
                            : e.Cause == 0 ? "포효" : (world.FindBoss(e.Source)?.Definition ?? definition).Attacks[e.Cause - 1].Name;
                        takenByAttack[cause] = takenByAttack.GetValueOrDefault(cause) + e.Amount;
                    }
                    if (e.Type == SimEventType.Hit && bots.Any(b => b.Player.Id == e.Source) && world.Bosses.Any(b => b.Id == e.Target)) dealt += e.Amount;
                    if (e.Type == SimEventType.Died && bots.Any(b => b.Player.Id == e.Source))
                    {
                        bots.First(b => b.Player.Id == e.Source).Deaths++;
                        var fallen = world.Bosses.FirstOrDefault();
                        diedIn.Add(fallen == null ? "-" : fallen.State == BossState.Interlude ? "막간" : fallen.Phase.ToString());
                    }
                    if (e.Type == SimEventType.BossAwake)
                    {
                        wakes++;
                        finishers.Clear();
                        phaseStarts.Add((1, world.Tick / (double)World.TicksPerSecond));
                    }
                    if (e.Type == SimEventType.PhaseChanged) phaseStarts.Add((e.Amount, world.Tick / (double)World.TicksPerSecond));
                    if (e.Type == SimEventType.BossDefeated) killedAt = world.Tick / (double)World.TicksPerSecond;
                }
            }

            Console.WriteLine($"{definition.Name}: seed = {seed}, 봇 {players}명, 장비 {string.Join(", ", gear)}, 클래스 {FightSim.ClassNames(classes)}, 반응 {reaction}초, 피하기 {(dodge ? "켬" : "끔")}, 구르기 {(dodge && RollBot.Enabled ? "켬" : "끔")}");
            var first = bots[0].Player.Stats;
            Console.WriteLine($"  봇 능력치: 생명력 {first.MaxHealth:0}, 피해 {first.Damage:0.#}, 초당 공격 {first.AverageAttacksPerSecond:0.##}, 방어도 {first.Armor:0}");
            Console.WriteLine(killedAt.HasValue
                ? $"처치: {killedAt:0.0}초 (보스를 깨운 횟수 {wakes}, 전멸 후 초기화 {wakes - 1}번)"
                : $"처치 못 함 ({seconds}초, 보스를 깨운 횟수 {wakes})");
            Console.WriteLine("  페이즈 시작: " + string.Join(", ", phaseStarts.Select(p => $"{p.Phase}페이즈 {p.Seconds:0.0}초")));
            Console.WriteLine($"  보스에게 준 피해 {dealt}");
            Console.WriteLine("  필살기(마지막 도전): " + (finishers.Count == 0 ? "없음"
                : string.Join(", ", finishers.OrderBy(f => f.Key.Phase).Select(f => $"{f.Key.Name} {f.Key.Phase}페이즈 {f.Value}번"))));
            foreach (var finisher in laid.GroupBy(l => l.Name))
                Console.WriteLine($"  필살기가 놓일 때 {finisher.Key} {finisher.Count()}번: " + string.Join(", ", finisher.GroupBy(l => (l.Standing, l.Marks)).OrderByDescending(g => g.Count()).Select(g => $"[선 것 {g.Key.Standing} / 표시 {g.Key.Marks}] {g.Count()}번")));
            Console.WriteLine($"  필살기·일반 공격 표시 겹침: {overlaps.Values.Sum()}번" + (NoClear ? " (--no-clear)" : ""));
            var waits = breaths.Values.SelectMany(b => b).ToList();
            Console.WriteLine("  필살기 뒤 첫 일반 공격 예고까지: " + (waits.Count == 0 ? "없음"
                : $"평균 {waits.Average():0.00}초, 가장 짧은 {waits.Min():0.00}초, {waits.Count}번") + (NoBreath ? " (--no-breath)" : ""));
            string Spread(List<float> list) => list.Count == 0 ? "없음" : $"평균 {list.Average():0.00}초, 가장 짧은 {list.Min():0.00}초, {list.Count}번";
            Console.WriteLine("  일반 공격 뒤 필살기 이름까지: " + Spread(leads.Values.SelectMany(l => l.Name).ToList())
                + " / 예고까지: " + Spread(leads.Values.SelectMany(l => l.Telegraph).ToList()) + (NoLead ? " (--no-lead)" : ""));
            pace.Print();
            if (diedIn.Count > 0) Console.WriteLine("  쓰러진 페이즈: " + string.Join(", ", diedIn.GroupBy(d => d).Select(g => $"{g.Key} {g.Count()}번")));
            foreach (var bot in bots) Console.WriteLine($"  {bot.Player.Name}: 사망 {bot.Deaths}, 받은 피해 {bot.Taken}, 마신 물약 {bot.Skills.Drunk}개, 구르기 {bot.Player.Rolls}번(흘린 타격 {bot.Player.Dodges}), 준 피해 {bot.Skills.Summary()}");
            Console.WriteLine("  받은 피해 출처:");
            foreach (var pair in takenByAttack.OrderByDescending(p => p.Value)) Console.WriteLine($"    {pair.Key,-8} {pair.Value}");

            if (killedAt == null) return;
            Console.WriteLine($"  보상 (이후 드랍 레벨 {world.ProgressLevel}):");
            var rewards = world.GroundLoot.Select(l => l.Item).Where(i => i != null)
                .Concat(bots.SelectMany(b => b.Player.Inventory.Items))
                .Where(i => i.Level == definition.DropLevel);
            foreach (var item in rewards) Console.WriteLine("    " + ItemText.Describe(item)[0]);
            foreach (var rune in world.GroundLoot.Where(l => l.Rune != null).Select(l => l.Rune)) Console.WriteLine("    " + rune.Name);
        }

        // Its gimmick solved: what is struck or broken for it is, so nothing of it is left in the fight (woken over its
        // bells, they stood on and took the place of a crystal or two, 2026-12-25); anything else, woken as it is.
        static void Solve(World world, Boss boss)
        {
            var things = World.StepNow(boss)?.Kind is GimmickKind.Strike or GimmickKind.Props
                ? world.Props.Where(p => p.Owner == boss.Id && p.Wakes && p.Breakable && !p.Lit).ToList() : new List<BossProp>();
            if (things.Count == 0 && World.StepNow(boss)?.Kind is not (GimmickKind.Strike or GimmickKind.Props)) world.WakeNow(boss);
            foreach (var thing in things) world.ForceBreak(thing);
        }

        internal static void Drive(World world, Player player, FlowField toArena, Vec2 arena, int reactionTicks, bool dodge)
        {
            if (player.IsDead) return;
            var boss = Prey(world);
            var target = boss?.Position ?? arena;
            float targetRadius = boss?.Definition.Radius ?? 0;
            // A vein the boss would eat to rage is broken first (R2b, the vein eater), and an interlude's eggs or a banner
            // (R4a: the queen's eggs hatch unbroken; Morg's banner staggers him, or ends his interlude). A heap of the plague
            // marshal's rats once enough of the ground has rotted (Docs/BossRework.md 4.5).
            bool rotten = boss?.Floor != null && boss.Floor.Spoilt > boss.Floor.Ground * 0.18f;
            var vein = boss == null ? null : world.Props.Where(p => p.Owner == boss.Id && (p.Kind == PropKind.Vein || p.Kind == PropKind.Egg || p.Kind == PropKind.Banner || p.Kind == PropKind.Rats || p.Kind == PropKind.Nest && rotten))
                .OrderBy(p => Vec2.Distance(p.Position, player.Position)).FirstOrDefault();
            if (vein != null)
            {
                target = vein.Position;
                targetRadius = vein.Radius;
            }
            // The scales over the devourer's throat while it holds a companion (EB6), before it itself.
            var throat = boss == null || player.SwallowedBy != 0 ? null : world.Props.FirstOrDefault(p => p.Owner == boss.Id && p.Kind == PropKind.Throat && !p.Hidden);
            if (throat != null)
            {
                target = throat.Position;
                targetRadius = throat.Radius;
            }
            // The dragon's body (EB8): what burns with the star's light first, or else whatever of it is nearest.
            var limb = boss == null ? null : world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Limb && !p.Hidden && !p.Broken)
                .OrderBy(p => p.Lit ? 0 : 1).ThenBy(p => Vec2.Distance(p.Position, player.Position) - p.Radius).FirstOrDefault();
            // Under the water with no head down: nothing of it to strike.
            bool sunk = false;
            if (limb != null && limb.Order >= World.HydraFirst) (target, targetRadius, sunk) = OfHydra(world, boss, player.Position);
            else if (limb != null)
            {
                target = limb.Position;
                targetRadius = limb.Radius;
            }
            var toTarget = target - player.Position;
            if (player.SwallowedBy != 0)
            {
                world.SetAttacking(player.Id, true);
                return;
            }

            // A slime in the way gets hit first.
            var slime = world.Enemies.Where(e => Vec2.Distance(e.Position, player.Position) < 1.6f).OrderBy(e => Vec2.Distance(e.Position, player.Position)).FirstOrDefault();
            var facing = slime != null ? slime.Position - player.Position : toTarget;

            var input = Vec2.Zero;
            var escape = dodge ? Escape(world, player, reactionTicks) : Vec2.Zero;
            // A beaten attack (Docs/BossRework.md): where its next landings leave room, and there till they have come.
            var beaten = dodge && escape.LengthSquared == 0 ? BeatBot.Way(world, player, reactionTicks) : null;
            float gap = toTarget.Length - targetRadius - World.PlayerRadius;
            if (escape.LengthSquared > 0)
            {
                input = escape;
            }
            else if (beaten != null) input = escape = beaten.Value;
            else if (boss != null ? !boss.Arena.Holds(player.Position, 0) : Vec2.Distance(player.Position, arena) > WorldGenerator.ArenaRadius)
            {
                input = toArena.DirectionFrom(player.Position);
            }
            else if (player.Stats.Attack.Shoots && gap < FightSim.Reach(player) * 0.5f)
            {
                // A bow or staff backs off from a boss that comes close.
                input = -toTarget.Normalized;
            }
            else if (gap > FightSim.Reach(player) * 0.7f)
            {
                input = toTarget.Normalized;
                // A pillar or a wall of the arena's form between (A2): round it by the floor, as a player would.
                if (Blocked(world.Map, player.Position, target) || boss != null && World.GroundGone(boss))
                {
                    if (_chase == null || world.Tick - _chaseTick > 15 || _chaseMap != world.Map)
                    {
                        _chase = new FlowField(world.Map);
                        // One that swims over the void is gone after along the ground nearest it.
                        _chase.Build(new[] { boss != null && World.GroundGone(boss) ? GroundBy(world, target) : target }, 80);
                        _chaseTick = world.Tick;
                        _chaseMap = world.Map;
                    }
                    var way = _chase.DirectionFrom(player.Position);
                    if (way.LengthSquared > 0) input = way;
                }
            }

            // Walking (not escaping), it goes round a boss's lava, cracks and biting edge rather than through (R2).
            if (dodge && escape.LengthSquared == 0 && input.LengthSquared > 0) input = RoundGround(world, player, input);
            RollBot.Move(world, player, input, facing, escape, dodge);
            bool inReach = slime != null || ((boss != null || vein != null) && !sunk && gap <= FightSim.Reach(player));
            // The apostle's folded wings (EB10), once seen: hands off from the front.
            if (dodge && boss != null && World.GuardMeets(boss, player.Position)
                && World.Ticks(boss.Attack.Telegraph) - boss.StateTicks >= Math.Max(reactionTicks, World.Ticks(World.GuardRaise))) inReach = slime != null;
            // The child the old king was is not to be struck (EB5 N15), once seen: a bot that misses marks misses this too.
            if (dodge && boss != null && world.LouShown(boss) && world.Tick - boss.WindUpTick >= reactionTicks) inReach = false;
            world.SetAttacking(player.Id, inReach);
        }

        // Of the hydra (EB9) what a blade can strike and is near: a head that is down, sooner one with more left, as they have
        // to fall together, or else a neck or the trunk. Till 2027-01 it went for the head with the most left wherever that
        // was, and hewed at the air below it while it was up on its neck, or walked against the trunk to one beyond it.
        static (Vec2 At, float Radius, bool None) OfHydra(World world, Boss boss, Vec2 from)
        {
            var best = (At: boss.Position, Radius: boss.Definition.Radius);
            float least = float.MaxValue;
            void See(Vec2 at, float radius, float less)
            {
                float far = Vec2.Distance(at, from) - radius - less;
                if (far < least) (least, best) = (far, (at, radius));
            }
            foreach (var head in world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Limb && p.Order < World.HydraTailMark && p.Bared && !p.Broken)) See(head.Position, head.Radius, 1 + head.Health);
            foreach (var (at, radius) in boss.Device.Bodies.Skip(World.HydraHeads)) See(at, radius, 0);
            return (best.At, best.Radius, least == float.MaxValue);
        }

        // The boss the bots are at. Of a pair (EB1) the one with more health left, kept until the other has a good deal
        // more, so both go down together; never one that is down while the other stands.
        static Boss Prey(World world)
        {
            var bodies = world.Bosses.Where(b => b.State != BossState.Down).ToList();
            var most = bodies.OrderByDescending(b => b.Health).FirstOrDefault() ?? world.Bosses.FirstOrDefault();
            var last = bodies.FirstOrDefault(b => b.Id == _prey);
            if (last != null && most.Health - last.Health < most.MaxHealth * 0.08f && last.Health > last.MaxHealth * 0.08f) return last;
            _prey = most?.Id ?? 0;
            return most;
        }

        static int _prey;
        static FlowField _chase;
        static long _chaseTick;
        static TileMap _chaseMap;

        static bool Blocked(TileMap map, Vec2 from, Vec2 to)
        {
            var way = to - from;
            int steps = (int)(way.Length / 0.3f);
            for (int i = 1; i < steps; i++)
            {
                var at = from + way * (i / (float)steps);
                if (map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y))) return true;
            }
            return false;
        }

        // Where to step to get out of every noticed telegraph and the path of nearby projectiles.
        // How much later than the floor's marks the bot reads a blow off the boss's body alone (--tell-delay, 2026-11-28,
        // Docs/BossRedesign.md 9: a person needs a moment more for a wind-up than for a red mark).
        public static int TellDelayTicks;
        // --no-clear: finishers may be laid over a plain blow's marks as before finisher review 3 (World.KeepClear).
        public static bool NoClear;
        // --no-breath: plain blows may come right after a finisher has landed, as before finisher review 4 (World.Breathe).
        // --awaken N: at which awakening it fights (World.BossAwaken).
        public static int Awaken;
        public static bool NoBreath;
        // --no-lead: a finisher's telegraph may come as soon as the plain blows before it have landed (World.BreatheBefore).
        public static bool NoLead;

        static bool Unmarked(World world, Hazard hazard)
        {
            var boss = world.FindBoss(hazard.Source);
            return boss != null && hazard.Cause > 0 && hazard.Cause <= boss.Definition.Attacks.Count
                && boss.Definition.Attacks[hazard.Cause - 1].Warning == AttackWarning.Hidden;
        }

        // The clock's finishers (EB3): in noon's bell to the edge of the slice that bursts first, and into it once it has;
        // in time's stop to the green line. Round the middle, never through it.
        static Vec2 Clockwork(World world, Player player, int reactionTicks)
        {
            var slices = world.Hazards.Where(h => h.Order > 0 && h.Shape == HazardShape.Cone && world.Tick - h.StartTick >= reactionTicks).OrderBy(h => h.Order).ToList();
            var green = world.Hazards.FirstOrDefault(h => h.Safe && h.Shape == HazardShape.Line && world.Tick - h.StartTick >= reactionTicks);
            Vec2 middle;
            float aim, slack;
            if (slices.Count > 0)
            {
                middle = slices[0].Position;
                float mine = (player.Position - middle).Angle, half = slices[0].Width / 2;
                // The burst ones: the ways no slice left covers. Before the first bursts, its own way.
                var open = new List<float>();
                if (slices[0].Order == 1) open.Add(slices[0].Direction.Angle);
                else
                    for (float a = 0; a < 360; a += slices[0].Width)
                    {
                        float way = slices[0].Direction.Angle + a * MathF.PI / 180;
                        if (slices.All(s => MathF.Abs(Turn(s.Direction.Angle, way)) > half * MathF.PI / 180 * 0.5f)) open.Add(way);
                    }
                aim = open.OrderBy(a => MathF.Abs(Turn(mine, a))).First();
                // Outside its edge until it bursts, well inside after.
                float off = Turn(aim, mine);
                if (slices[0].Order == 1)
                {
                    float wait = (half + 9) * MathF.PI / 180;
                    // Whichever side of it bursts later, when both are near.
                    float Late(float side) => slices.OrderBy(s => MathF.Abs(Turn(s.Direction.Angle, aim + side * 2 * half * MathF.PI / 180))).First().Order;
                    aim += wait * (Late(1) == 2 ? -1 : Late(-1) == 2 ? 1 : off >= 0 ? 1 : -1);
                    slack = 0.06f;
                }
                else slack = (half - 14) * MathF.PI / 180;
            }
            else if (green != null)
            {
                middle = green.Position;
                aim = green.Direction.Angle;
                slack = 0.12f;
            }
            else return Vec2.Zero;
            var from = player.Position - middle;
            float turn = Turn(from.Angle, aim);
            if (MathF.Abs(turn) <= slack) return Vec2.Zero;
            return new Vec2(-from.Y, from.X).Normalized * (turn > 0 ? 3 : -3);
        }

        // The short way round from one angle to another, in radians.
        static float Turn(float from, float to) => (float)Math.IEEERemainder(to - from, 2 * Math.PI);

        // How long before a flood's wall sets off its mark is on the floor (rat_flood in boss_beats.csv).
        const float FloodSeen = 1.7f;

        internal static Vec2 Escape(World world, Player player, int reactionTicks)
        {
            // Hero Kyle's cuts (EB2): straight to the one spot they leave, and still there till the last has fallen.
            if (world.EyeOfCuts() is Vec2 eye && world.Hazards.Any(h => h.Safe && h.Group != 0 && world.Tick - h.StartTick >= reactionTicks))
            {
                // Beside the lantern while a shadow burns on it (EB5).
                if (world.StandInLight(player.Position) is Vec2 stand && Vec2.Distance(stand, player.Position) < 3)
                    return Vec2.Distance(stand, player.Position) < 0.12f ? Vec2.Zero : (stand - player.Position).Normalized;
                // Over a broken hall's holes the lantern (EB5) is reached along the ground.
                if (Vec2.Distance(eye, player.Position) <= 0.4f) return Vec2.Zero;
                return world.Bosses.Any(b => !b.IsDead && World.GroundGone(b)) && WayOver(world, player, at => Vec2.Distance(at, eye) < 0.8f, 40) is Vec2 round ? round : (eye - player.Position).Normalized;
            }
            // The apostle's judgment and falling sky (EB10): a lit lamp of one's own, the open lane.
            if (world.Hazards.Any(h => (h.Safe && h.Group == 0 || h.CapsSpare) && world.Tick - (h.Shape == HazardShape.Wave ? h.StartTick - World.Ticks(FloodSeen) : h.StartTick) >= reactionTicks) && world.HavenFor(player) is Vec2 haven)
                return Vec2.Distance(haven, player.Position) > 0.2f ? (haven - player.Position).Normalized : Vec2.Zero;
            var away = Vec2.Zero;
            // Beams that cross where the bot stands (a star of them, 2026-11-13): their sideways pushes cancel, so it
            // heads out from the crossing and toward the edge of the beam it is nearest to leaving.
            int beams = 0;
            var outOfStar = Vec2.Zero;
            float widest = -1;
            foreach (var hazard in world.Hazards)
            {
                // A blow with no mark on the floor (warn none) is read off the boss's body, later (--tell-delay).
                if (world.Tick - hazard.StartTick < reactionTicks + (TellDelayTicks > 0 && Unmarked(world, hazard) ? TellDelayTicks : 0)) continue;
                // A cloud that only fills monsters and the mark of where one will come out harm no one.
                if (hazard.Shape == HazardShape.Balm || hazard.Damage == 0 && hazard.Mark == (byte)MonsterAttackShape.Blink + 1) continue;
                // A boss's ground (R2): water and cooled rock harm no one; a blast that spares rock is no danger on it,
                // and off it the bot heads for the nearest rock.
                if (hazard.Shape == HazardShape.Water || hazard.Shape == HazardShape.Rock) continue;
                // The beats of a beaten attack are read together (BeatBot).
                if (hazard.Beat != 0) continue;
                // Green ground is where to be; a pull or push is walked against by getting out of what it is for (R3);
                // a wall of water is read apart (below).
                // One's own shadow's swing spares its owner beside others (EB5).
                if (hazard.Sparing == player.Id) continue;
                if (hazard.Safe || hazard.Shape == HazardShape.Pull || hazard.Shape == HazardShape.Push || hazard.Shape == HazardShape.Belt || hazard.Shape == HazardShape.Wave) continue;
                // Bands that land one after another (R4a) are read together below, and so is the star maze (R4b).
                if (hazard.Order > 0 && hazard.Shape == HazardShape.Line || hazard.Shape == HazardShape.Maze) continue;
                // The clock's slices (EB3) burst one after another too: read together below.
                if (hazard.Order > 0 && hazard.Shape == HazardShape.Cone) continue;
                // A line that turns is read by where it is about to be (N4).
                if (!(hazard.Shape == HazardShape.Sweep ? world.SweepStrikes(hazard, player.Position, 0.3f) : hazard.Contains(player.Position, World.PlayerRadius + 0.3f))) continue;
                // A blast that spares the shaded (R2b): behind the nearest pillar from the boss.
                if (hazard.Shades)
                {
                    if (world.Shaded(hazard.Source, hazard.Position, player.Position)) continue;
                    var shade = NearestShade(world, hazard, player.Position);
                    if (shade != null) away += (shade.Value - player.Position).Normalized * 2;
                    continue;
                }
                if (hazard.Spares)
                {
                    if (world.OnRock(hazard.Source, player.Position)) continue;
                    var rock = NearestRock(world, hazard.Source, player.Position);
                    if (rock != null) away += (rock.Value - player.Position).Normalized * 2;
                    continue;
                }
                var offset = player.Position - hazard.Position;
                if (hazard.Shape == HazardShape.Line || hazard.Shape == HazardShape.Sweep || hazard.IsGround && hazard.Width > 0)
                {
                    // Sideways, toward whichever edge is nearer.
                    var side = new Vec2(-hazard.Direction.Y, hazard.Direction.X);
                    float across = Vec2.Dot(offset, side);
                    away += side * (across >= 0 ? 1 : -1);
                    beams++;
                    if (MathF.Abs(across) > widest)
                    {
                        widest = MathF.Abs(across);
                        var fromMiddle = player.Position - (hazard.Position + hazard.Direction * (hazard.Size / 2));
                        outOfStar = (fromMiddle.LengthSquared > 1e-4f ? fromMiddle.Normalized : hazard.Direction) + side * (across >= 0 ? 1 : -1);
                    }
                }
                else if (hazard.Shape == HazardShape.Ring)
                {
                    // Into the safe middle when nearer it than the outer edge, else out past the edge.
                    float distance = offset.Length;
                    var outward = distance > 1e-4f ? offset / distance : new Vec2(1, 0);
                    away += distance - hazard.Width < hazard.Size - distance ? outward * -1 : outward;
                }
                else if (hazard.Shape == HazardShape.Share || hazard.Shape == HazardShape.Web)
                {
                    // A web only slows: a bot walks through it to get at the boss.
                    // Taken together: the bots stay in and share it (alone, the one in it takes it all).
                    continue;
                }
                else
                {
                    away += offset.LengthSquared > 1e-4f ? offset.Normalized : new Vec2(1, 0);
                }
            }
            // Isles over the void (EB6): straight away from a mark mostly ends at the edge, so along the ground to the
            // nearest spot out of every mark noticed.
            if (away.LengthSquared > 0 && world.Bosses.FirstOrDefault(b => !b.IsDead && World.GroundGone(b)) is Boss swims && WayOverIsles(world, player, swims, reactionTicks) is Vec2 over) return over;
            foreach (var projectile in world.Projectiles)
            {
                if (projectile.Friendly || projectile.Stuck) continue;
                var toPlayer = player.Position - projectile.Position;
                var heading = projectile.Velocity.Normalized;
                float along = Vec2.Dot(toPlayer, heading);
                if (along < 0 || along > 3) continue;
                var side = new Vec2(-heading.Y, heading.X);
                float across = Vec2.Dot(toPlayer, side);
                if (MathF.Abs(across) > projectile.Radius + World.PlayerRadius + 0.2f) continue;
                away += side * (across >= 0 ? 1 : -1);
            }
            if (beams >= 2 && away.Length < 1.2f) away = outOfStar;
            // A wall of water that will cross where the bot stands (R3): into its gap, or ahead of a closing wall to the
            // middle it leaves.
            // Only the first of walls one after another (R4a, Morg's ranks): their gaps lie apart, so heading for both at
            // once goes nowhere; the next is read once this one has passed.
            // (F3, 2026-11-29) The first that has not yet passed the bot: a wall gone by is no longer read, so close ranks
            // (the ghost cavalry) are taken one gap after another as a person would.
            foreach (var wave in world.Hazards.Where(h => h.Shape == HazardShape.Wave && world.Tick < h.ResolveTick && !Passed(world, h, player.Position)).OrderBy(h => h.StartTick).Take(1))
            {
                if (world.Tick + World.Ticks(1.5f) < wave.StartTick - reactionTicks || !world.WaveStrikes(wave, player.Position)) continue;
                var side = new Vec2(-wave.Direction.Y, wave.Direction.X);
                float across = Vec2.Dot(player.Position - wave.Position, side);
                away += wave.Width > 0 ? side * (across > 0 ? -2 : 2) : wave.Direction * 2;
            }
            // Bands landing one after another (R4a, Morg's volley): in the next to land, step back into where the last one
            // fell (or, the first, on into the next).
            var bands = world.Hazards.Where(h => h.Order > 0 && h.Shape == HazardShape.Line && world.Tick - h.StartTick >= reactionTicks).OrderBy(h => h.ResolveTick).ToList();
            if (bands.Count > 0 && bands[0].Contains(player.Position, World.PlayerRadius))
            {
                var next = bands[0];
                var across = new Vec2(-next.Direction.Y, next.Direction.X);
                var middle = next.Position + next.Direction * (next.Size / 2);
                var later = bands.Count > 1 ? bands[1].Position + bands[1].Direction * (bands[1].Size / 2) : (Vec2?)null;
                var on = later is Vec2 l ? (Vec2.Dot(l - middle, across) >= 0 ? across : across * -1)
                    : world.FindBoss(next.Source) is Boss b ? (Vec2.Dot(b.Home - middle, across) >= 0 ? across : across * -1) : across;
                away += (next.Order == 1 ? on : on * -1) * 3;
            }
            away += Clockwork(world, player, reactionTicks);
            // The star maze (R4b): from the gap of the ring that has fallen, straight in to the next ring's band, then along
            // it to that ring's gap before it falls.
            var ring = world.Hazards.Where(h => h.Shape == HazardShape.Maze && !h.Burning && h.Beat == 0).OrderBy(h => h.ResolveTick).FirstOrDefault();
            if (ring != null)
            {
                var off = player.Position - ring.Position;
                float distance = off.Length;
                float band = Math.Min(ring.Size, ring.Width + 2.2f);
                var spot = distance > band
                    ? ring.Position + (distance > 1e-4f ? off / distance : ring.Direction) * (band - 0.6f)
                    : ring.Position + ring.Direction * ((band + ring.Width) / 2);
                if (Vec2.Distance(spot, player.Position) > 0.3f) away = (spot - player.Position).Normalized * 3;
            }
            // Out of a boss's edge that bites, back toward its middle.
            var edged = world.Bosses.FirstOrDefault(b => !b.IsDead && World.InEdge(b, player.Position));
            if (edged != null && world.BadGround(player.Position)) away += (edged.Home - player.Position).Normalized * 2;
            return away.Normalized;
        }

        // The ground nearest a spot over the void.
        static Vec2 GroundBy(World world, Vec2 at)
        {
            Vec2? best = null;
            int cx = TileMap.Cell(at.X), cy = TileMap.Cell(at.Y);
            for (int dy = -8; dy <= 8; dy++)
                for (int dx = -8; dx <= 8; dx++)
                {
                    if (!world.Map.InBounds(cx + dx, cy + dy) || world.Map.IsSolid(cx + dx, cy + dy)) continue;
                    var tile = TileMap.Center(cx + dx, cy + dy);
                    if (best == null || Vec2.Distance(tile, at) < Vec2.Distance(best.Value, at)) best = tile;
                }
            return best ?? at;
        }

        // The first step of the shortest way over the ground to a tile no noticed mark lies on; null when it stands on one
        // or there is none within fifteen steps.
        static Vec2? WayOverIsles(World world, Player player, Boss boss, int reactionTicks)
        {
            var marks = world.Hazards.Where(h => world.Tick - h.StartTick >= reactionTicks && !h.Safe && h.Damage > 0 && h.Sparing != player.Id && h.Shape != HazardShape.Pull && h.Shape != HazardShape.Share).ToList();
            bool Bad(Vec2 at) => marks.Any(h => (h.Shape == HazardShape.Sweep ? world.SweepStrikes(h, at, 0.3f) : h.Contains(at, World.PlayerRadius + 0.2f)) && !(h.Spares && world.OnRock(h.Source, at)) && !world.TintSpares(h, at, player));
            return WayOver(world, player, at => !Bad(at), 15);
        }

        // The first step of the shortest way over the ground to a tile that will do, within so many steps.
        static Vec2? WayOver(World world, Player player, Func<Vec2, bool> does, int most)
        {
            var start = (X: TileMap.Cell(player.Position.X), Y: TileMap.Cell(player.Position.Y));
            var from = new Dictionary<(int X, int Y), (int X, int Y)> { [start] = start };
            var queue = new Queue<((int X, int Y) At, int Steps)>();
            queue.Enqueue((start, 0));
            while (queue.Count > 0)
            {
                var (at, steps) = queue.Dequeue();
                if (at != start && does(TileMap.Center(at.X, at.Y)))
                {
                    while (from[at] != start) at = from[at];
                    return (TileMap.Center(at.X, at.Y) - player.Position).Normalized;
                }
                if (steps >= most) continue;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) })
                {
                    var next = (X: at.X + dx, Y: at.Y + dy);
                    if (from.ContainsKey(next) || world.Map.IsSolid(next.X, next.Y) || dx != 0 && dy != 0 && (world.Map.IsSolid(at.X + dx, at.Y) || world.Map.IsSolid(at.X, at.Y + dy))) continue;
                    from[next] = at;
                    queue.Enqueue((next, steps + 1));
                }
            }
            return null;
        }

        // The way to walk: as given unless a step that way goes onto a boss's ground that bites, then the nearest turn
        // that does not (or stand still).
        // Whether a wall's middle line has gone past a spot (it can strike there no more).
        static bool Passed(World world, Hazard wave, Vec2 at)
        {
            var front = World.WaveFront(wave.Position, wave.Direction, wave.Size, wave.StartTick, wave.ResolveTick, world.Tick);
            return Vec2.Dot(at - front, wave.Direction) < -(World.WaveThick / 2 + World.PlayerRadius);
        }

        static Vec2 RoundGround(World world, Player player, Vec2 way)
        {
            bool Bad(Vec2 at) => world.BadGround(at) || world.Hazards.Any(h => (h.Shape == HazardShape.Lava || h.Shape == HazardShape.Crack || h.Shape == HazardShape.Pit) && h.Damage > 0
                && h.Contains(at, World.PlayerRadius) && !(h.Shape == HazardShape.Lava && world.OnRock(h.Source, at)));
            if (Bad(player.Position)) return way;
            foreach (float turn in new[] { 0f, 45, -45, 90, -90 })
            {
                var dir = Vec2.FromAngle(way.Angle + turn * MathF.PI / 180);
                if (!Bad(player.Position + dir * 0.7f)) return dir * way.Length;
            }
            return Vec2.Zero;
        }

        // The spot just behind the nearest pillar of the boss's, from where its blast comes.
        static Vec2? NearestShade(World world, Hazard blast, Vec2 from)
        {
            var spots = world.Props.Where(p => p.Owner == blast.Source && p.Kind == PropKind.Pillar)
                .Select(p => p.Position + (p.Position - blast.Position).Normalized * (p.Radius + World.PlayerRadius + 0.2f)).ToList();
            return spots.Count == 0 ? (Vec2?)null : spots.OrderBy(s => Vec2.Distance(s, from)).First();
        }

        // The middle of the nearest cooled rock of the boss's (a pool, or an edge's island).
        static Vec2? NearestRock(World world, int bossId, Vec2 from)
        {
            var spots = world.Hazards.Where(h => h.Shape == HazardShape.Rock && h.Source == bossId)
                .Select(h => h.Width > 0 ? h.Position + h.Direction * (h.Size / 2) : h.Position).ToList();
            var boss = world.FindBoss(bossId);
            if (boss != null) spots.AddRange(World.Islands(boss));
            return spots.Count == 0 ? (Vec2?)null : spots.OrderBy(s => Vec2.Distance(s, from)).First();
        }
    }
}
