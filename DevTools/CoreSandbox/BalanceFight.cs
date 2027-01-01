using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;

namespace CoreSandbox
{
    // When an action of a BalancePlan may be used: how full the class's own meter must be, whether it waits for the
    // main dummy's blow to be about to land (blocks, deflects), and whether it waits for one of the player's buffs.
    struct BalanceGate
    {
        public float Meter;
        public bool Incoming;
        public bool Buffed;
        // Held back for this long after the fight begins (an opener that wants stacks first).
        public float After;
        // Only while the meter is at this or under (a caster of shields who must not spend a full one).
        public float Under;
    }

    // How a player of a class plays: which skills are in the slots, which ultimate, the ways and crystals of each
    // skill, the order they are tried in and when. BalanceSearch looks for the best one. ArtId, RollId: the weapon's
    // art and the roll among the actions.
    sealed class BalancePlan
    {
        public const string ArtId = "@art", RollId = "@roll";
        public List<string> Order = new List<string>();
        public HashSet<string> Off = new HashSet<string>();
        public Dictionary<string, BalanceGate> Gates = new Dictionary<string, BalanceGate>();
        public Dictionary<string, int> Forks = new Dictionary<string, int>();
        public Dictionary<string, List<SupportKind>> Crystals = new Dictionary<string, List<SupportKind>>();
        // Skills whose buff stops the basic attack while it is on (a drawn-back sword, a hidden rogue).
        public HashSet<string> Still = new HashSet<string>();
        public string Ultimate;
        public float Health = 1;
        // How far from the target the player stands. The melee classes stand at it.
        public float Far = BalanceFight.Near;
        // A druid's beasts: turned into only when a skill of theirs is ready, and left again once it is used.
        public bool Dip;

        public BalancePlan Copy() => new BalancePlan
        {
            Order = new List<string>(Order),
            Off = new HashSet<string>(Off),
            Gates = new Dictionary<string, BalanceGate>(Gates),
            Forks = new Dictionary<string, int>(Forks),
            Crystals = Crystals.ToDictionary(p => p.Key, p => new List<SupportKind>(p.Value)),
            Still = new HashSet<string>(Still),
            Ultimate = Ultimate,
            Far = Far,
            Dip = Dip,
            Health = Health,
        };
    }

    // What the player wears and has grown into, apart from how they play.
    sealed class BalanceBuild
    {
        public ClassDefinition[] Classes;
        public int Level = 60;
        public int Rank = SkillRules.MaxRank;
        public List<Item> Items = new List<Item>();
        public Item Spare;
        public List<PassiveNode> Passives = new List<PassiveNode>();
        public string Food;
        public string Blessing;
        public PoiDefinition Shrine;
        // Something weak falls beside the target this often (ticks; 0 never): what souls and corpses come of.
        public int Falls;
        // The player keeps this far from the target whatever the plan says (0: as the plan says).
        public float Far;
        // The target never turns to the player (a friend holds it), so its back is open.
        public bool Behind;
        // An ordinary monster (it freezes, it is stunned) in the boss's place.
        public bool Common;
        // Every other second the player walks about (a step to and fro, never out of place), as a dodging one does.
        public bool Moving;
        // The element the smith put on the weapon in hand, and what the target resists (ElementResists: "cold:25|fire:-25"). A boss
        // of the game (BalancePrey) has its own.
        public SkillTag Enchant;
        public string Resist;
        // What one switch turns off, to weigh one growth at a time.
        public bool NoForks, NoCrystals, NoUltimate, NoSkills, NoArt, NoBasic;

        public BalanceBuild Copy()
        {
            var copy = (BalanceBuild)MemberwiseClone();
            copy.Items = new List<Item>(Items);
            copy.Passives = new List<PassiveNode>(Passives);
            return copy;
        }
    }

    sealed class BalanceResult
    {
        public double Main, Pack;
        public Dictionary<string, double> By = new Dictionary<string, double>();
        public Dictionary<string, int> Uses = new Dictionary<string, int>();
        public double ManaShort;
        // Against a boss of the game (BalanceFight.Kill): when it fell (0: it did not), and how much of that it could be hurt.
        public double Fell, Open;
    }

    // A boss of the game in the target's place, with its own life, phases and devices, and how far it is awakened.
    sealed class BalancePrey
    {
        public BossDefinition Boss;
        public MonsterData Monsters;
        public int Awaken;
    }

    // One fight against targets that never die: a boss (the rules of a boss: it is never frozen, stunned or pushed) or a
    // pack of thirteen monsters. Everything that hurts a target is the player's doing, summons, burns and circles too, so
    // it all counts. Mana is the player's own. The target swings about every three seconds so that blocks and deflects have
    // something to answer; the blow is slight, and life is put back to the plan's share after it.
    static class BalanceFight
    {
        public const float Near = 1.05f;
        // The targets are kept just under whole life: a real one is whole for its first blow alone, and at whole life every
        // blow of a fight would earn what "the first blow on a whole target" gives (three such bonuses, up to +90% each).
        // Before 0.198.0 they stood at 1; the tables before that are of whole targets.
        const float Whole = 0.99f;
        // How often a monster of a pack falls and another takes its place, for the souls and corpses it leaves.
        public const int PackFalls = 60;
        const string Header = "id,name,level,health,damage,armor,speed,radius,aggro,reach,windup,cooldown,weight,resist\n";
        // The world's own blow, for the weak one that has to fall whatever the player does.
        static readonly MethodInfo Blow = typeof(World).GetMethod("HitEnemy", BindingFlags.Instance | BindingFlags.NonPublic);
        static MonsterData _dummies;
        static readonly Dictionary<int, BossData> Bosses = new Dictionary<int, BossData>();
        // What stands in the way of a blow at each level: the bosses of the level have about this much armor.
        internal static int ArmorAt(int level) => level < 20 ? 10 : level < 40 ? 28 : level < 55 ? 40 : 50;
        static readonly int[] Levels = { 10, 25, 45, 60 };

        public static BalanceResult Run(LootData loot, BalanceBuild build, BalancePlan plan, bool pack, float seconds, ulong seed = 1, bool burst = false, BalancePrey prey = null)
        {
            // Room for the longest shot and the widest circle and no more: the way monsters walk is worked out every tick.
            int width = prey == null ? 25 : 41, height = prey == null ? 17 : 41;
            var map = new TileMap(width, height, TileType.Floor);
            for (int x = 0; x < width; x++) map[x, 0] = map[x, height - 1] = TileType.Wall;
            for (int y = 0; y < height; y++) map[0, y] = map[width - 1, y] = TileType.Wall;
            var centre = TileMap.Center(prey == null ? 8 : 18, height / 2);
            var world = new World(map, centre, prey?.Monsters ?? _dummies, seed, new WorldConfig { EnemyTarget = 0 }, loot);
            var player = Dress(world, loot, build, plan);
            if (build.Enchant != SkillTag.None) world.EnchantForTest(player, build.Enchant);
            var forward = new Vec2(build.Far > 0 ? build.Far : plan.Far, 0);
            var target = centre + forward;
            var places = new List<Vec2>();
            Boss boss = null;
            if (prey != null)
            {
                boss = world.PlaceBoss(prey.Boss, ArenaShape.Round(target, 15));
                if (prey.Awaken > 0) world.ForceAwakening(boss, prey.Awaken);
                world.Wake(boss);
                // One step first, for a body that is only laid out as the boss is worked (the red dragon's).
                world.Step();
                world.TakeEvents();
                // The boss's own blows are not what is measured: nothing touches the player.
                player.SpatUntil = int.MaxValue;
            }
            else if (!pack && !build.Common)
            {
                boss = world.PlaceBoss(Target(build.Level, build.Resist), ArenaShape.Round(target, 15));
                world.Wake(boss);
            }
            else
            {
                places.Add(target);
            }
            if (pack)
            {
                for (int i = 1; i <= 4; i++) places.Add(target + new Vec2(i * 1.2f, 0));
                for (int i = 0; i < 8; i++)
                {
                    double angle = Math.PI / 4 * i + Math.PI / 8;
                    places.Add(target + new Vec2((float)Math.Cos(angle) * 1.8f, (float)Math.Sin(angle) * 1.8f));
                }
            }
            var dummies = places.Select((p, i) => world.SpawnEnemy(Resisting(build.Resist).Find((i % 4 == 0 ? "striker" : "dummy") + build.Level), p)).ToList();
            var main = dummies.Count > 0 ? dummies[0] : null;
            int mainId = boss?.Id ?? main.Id;
            var ids = new HashSet<int>(dummies.Select(d => d.Id)) { mainId };
            var result = new BalanceResult();
            // A long fight begins half way to the next ultimate, so its length favours no cooldown; a burst begins with everything ready.
            if (!burst && player.Ultimate != null) player.UltimateCooldown = player.CooldownFor(player.Ultimate) / 2;
            var skills = player.Classes.SelectMany(c => c.Skills).ToDictionary(s => s.Id);
            bool beat = player.Classes[0].Mechanic == ClassMechanics.Beat;
            int ticks = (int)(seconds * World.TicksPerSecond);
            int falls = pack ? PackFalls : build.Falls;
            int needing = 0;
            var ready = new Dictionary<string, int>();
            player.Health = player.Stats.MaxHealth * plan.Health;
            // Which skill a slot last held: a beast's slots hold others than the druid's.
            var last = new Dictionary<int, string>();
            for (int tick = 0; tick < ticks; tick++)
            {
                if (falls > 0 && tick % falls == falls / 2)
                {
                    var weak = world.SpawnEnemy(_dummies.Find("weak"), target + new Vec2(0, 0.5f));
                    var call = new object[Blow.GetParameters().Length];
                    new object[] { player, weak, weak.Health + 1, false, player.Position, SkillTag.None }.CopyTo(call, 0);
                    for (int i = 6; i < call.Length; i++) call[i] = Blow.GetParameters()[i].DefaultValue;
                    Blow.Invoke(world, call);
                }
                bool still = build.NoBasic || plan.Still.Any(id => skills.TryGetValue(id, out var s) && Slot(player, s) is int at && at >= 0 && player.HasBuff(at));
                world.SetAttacking(player.Id, !still);
                bool incoming = boss != null ? boss.State == BossState.Telegraph && boss.StateTicks <= 3 : main.State == EnemyState.Windup && main.StateTicks <= 3;
                float meter = player.Mechanic == null || player.Mechanic.Max <= 0 ? 1 : player.MechanicValue / (float)player.Mechanic.Max;
                bool short_ = false;
                foreach (string id in plan.Order)
                {
                    if (plan.Off.Contains(id)) continue;
                    if (plan.Gates.TryGetValue(id, out var gate)
                        && (meter < gate.Meter || gate.Under > 0 && meter > gate.Under || gate.Incoming && !incoming || gate.After * World.TicksPerSecond > tick
                            || gate.Buffed && !Enumerable.Range(0, player.Skills.Count).Any(player.HasBuff))) continue;
                    if (id == BalancePlan.ArtId)
                    {
                        if (!build.NoArt && World.ArtOf(player) != null && player.Art == null && world.ArtTicksLeft(player, player.Stats.Kind) == 0
                            && world.UseWeaponArt(player.Id, forward)) Count(result, id);
                        continue;
                    }
                    if (id == BalancePlan.RollId)
                    {
                        if (player.RollCooldown == 0 && world.Roll(player.Id, new Vec2(0, 1))) Count(result, id);
                        continue;
                    }
                    if (!skills.TryGetValue(id, out var skill)) continue;
                    // A bard's every skill waits for the beat, a third of a second at most.
                    if (beat && !World.OnBeat(world.Tick)) continue;
                    if (skill.IsUltimate)
                    {
                        if (!build.NoUltimate && player.Ultimate == skill && player.UltimateCooldown == 0 && world.UseUltimate(player.Id, forward)) Count(result, id);
                        continue;
                    }
                    int slot = build.NoSkills ? -1 : Slot(player, skill);
                    if (slot < 0 || player.CooldownTicks(slot) > 0 || skill.IsPassive) continue;
                    // A stance already held is not let go of.
                    if (SkillRuleNames.IsToggle(skill.Rule) && player.HasBuff(slot)) continue;
                    if (skill.Rule == SkillRuleNames.WolfForm || skill.Rule == SkillRuleNames.BearForm)
                    {
                        // In a beast its own first slot turns the player back.
                        bool useful = player.Classes.SelectMany(c => c.Skills).Any(s => s.IsFormSkill && player.Knows(s) && !plan.Off.Contains(s.Id)
                            && s.Cooldown >= 10 && s.Form == FormOf(skill)
                            && ready.GetValueOrDefault(s.Id) <= tick);
                        if (player.Form == DruidForms.Person ? plan.Dip && !useful : !plan.Dip || useful) continue;
                    }
                    if (player.Mana < player.ManaCost(skill)) short_ = true;
                    if (!world.UseSkill(player.Id, slot, Aim(player, skill, forward))) continue;
                    Count(result, id);
                    last[slot + 1] = id;
                    if (skill.IsFormSkill) ready[id] = tick + player.CooldownFor(skill);
                }
                if (short_) needing++;
                player.Position = centre + (build.Moving && tick / World.TicksPerSecond % 2 == 1 ? new Vec2(0, tick % 2 == 0 ? 0.06f : -0.06f) : Vec2.Zero);
                world.Step();
                if (prey != null && !boss.Invulnerable) result.Open++;
                foreach (var e in world.TakeEvents())
                {
                    if (e.Type != SimEventType.Hit || !ids.Contains(e.Target)) continue;
                    result.Pack += e.Amount;
                    if (e.Target == mainId) result.Main += e.Amount;
                    string by = e.Source != player.Id ? "@summon" : e.Cause == 0 ? e.Tags == SkillTag.None ? "@burn" : "@basic" : e.Cause == World.ArtCause ? BalancePlan.ArtId
                        : e.Cause == World.TraitCause ? "@trait"
                        : e.Cause == ClassRules.UltimateSlot + 1 ? player.Ultimate?.Id ?? "@other"
                        : last.GetValueOrDefault(e.Cause) ?? "@other";
                    result.By[by] = result.By.GetValueOrDefault(by) + e.Amount;
                }
                for (int i = 0; i < dummies.Count; i++)
                {
                    dummies[i].Position = places[i];
                    dummies[i].Health = dummies[i].MaxHealth * Whole;
                    if (build.Behind) dummies[i].Facing = new Vec2(1, 0);
                }
                if (prey != null)
                {
                    if (boss.IsDead)
                    {
                        result.Fell = (tick + 1) / (double)World.TicksPerSecond;
                        break;
                    }
                    if (!boss.Invulnerable) boss.Position = target;
                }
                else if (boss != null)
                {
                    boss.Position = target;
                    boss.Health = boss.MaxHealth * Whole;
                    if (build.Behind) boss.Facing = new Vec2(1, 0);
                }
                // The blow is the plan's worry only as a share of life, never as a death.
                player.Health = Math.Max(1, player.Stats.MaxHealth * plan.Health);
            }
            result.Main /= seconds;
            result.Pack /= seconds;
            foreach (string key in result.By.Keys.ToList()) result.By[key] /= seconds;
            result.ManaShort = needing / (double)ticks;
            result.Open /= World.TicksPerSecond;
            return result;
        }

        // An alchemist's boons are thrown so that the player still stands in them, as near the target's own pool as that
        // allows (two pools that meet mix): aimed at the target they would help nobody.
        static readonly HashSet<string> Boons = new HashSet<string> { "healing_flask", "power_flask", "haste_flask", "guard_flask", "catalyst" };

        static Vec2 Aim(Player player, SkillDefinition skill, Vec2 forward) =>
            Boons.Contains(skill.Id) ? forward.Normalized * Math.Max(1.05f, Math.Min(forward.Length, player.RadiusOf(skill) - 0.4f)) : forward;

        static byte FormOf(SkillDefinition shift) => shift.Rule == SkillRuleNames.WolfForm ? DruidForms.Wolf : DruidForms.Bear;

        static int Slot(Player player, SkillDefinition skill)
        {
            for (int i = 0; i < player.Skills.Count; i++) if (player.Skills[i] == skill) return i;
            return -1;
        }

        static void Count(BalanceResult result, string id) => result.Uses[id] = result.Uses.GetValueOrDefault(id) + 1;

        internal static Player Dress(World world, LootData loot, BalanceBuild build, BalancePlan plan)
        {
            var equipment = new Equipment();
            foreach (var item in build.Items) equipment.Equip(item);
            if (build.Spare != null) equipment.EquipSpare(build.Spare);
            var player = world.AddPlayer("bot", equipment, build.Classes);
            player.Experience = Leveling.TotalFor(build.Level);
            player.SkillRanks.Clear();
            player.Supports.Clear();
            player.Passives.Clear();
            var all = ClassRules.AllSkillsFor(player.Classes);
            foreach (var skill in player.Classes.SelectMany(c => c.Skills))
            {
                if (skill.Level > build.Level || skill.IsUltimate && skill.Id != plan.Ultimate) continue;
                player.SkillRanks[skill] = Math.Min(build.Rank, skill.MaxRank);
                if (!build.NoForks && build.Rank >= SkillRules.MaxRank && plan.Forks.TryGetValue(skill.Id, out int fork) && fork > 0) player.Forks[skill] = fork;
                if (build.NoCrystals || !plan.Crystals.TryGetValue(skill.Id, out var kinds)) continue;
                var fit = kinds.Take(SkillSupports.SlotsFor(build.Rank)).ToList();
                if (fit.Count > 0) player.Supports[skill] = fit.Select(k => Crystal(loot, k)).ToList();
            }
            foreach (var node in build.Passives) player.Passives.Add(node);
            player.RefreshStats();
            var order = plan.Order.Select(id => all.ToList().FindIndex(s => s.Id == id))
                .Where(i => i >= 0 && !all[i].IsUltimate && !all[i].IsPassive && !all[i].IsFormSkill && player.Knows(all[i])).Take(ClassRules.SkillSlots).ToList();
            order.AddRange(Enumerable.Range(0, all.Count).Where(i => !order.Contains(i) && !all[i].IsPassive && !all[i].IsFormSkill && !all[i].IsUltimate)
                .Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            if (build.Blessing != null) player.Bless(build.Shrine, 1000000);
            if (build.Food != null) player.Eat(loot.Consumables.First(c => c.Id == build.Food), 100000);
            player.RefreshStats();
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            player.UltimateCooldown = 0;
            player.Facing = new Vec2(1, 0);
            player.Mana = player.Stats.MaxMana;
            return player;
        }

        // The same targets with resistances, each made once: the boss's and the monsters' caps are their own (ElementResists).
        static readonly Dictionary<string, MonsterData> Resistings = new Dictionary<string, MonsterData>();
        static readonly Dictionary<(int, string), BossDefinition> Targets = new Dictionary<(int, string), BossDefinition>();

        static MonsterData Resisting(string resist)
        {
            if (string.IsNullOrEmpty(resist)) return _dummies;
            lock (Resistings) return Resistings.TryGetValue(resist, out var made) ? made : Resistings[resist] = Dummies(resist);
        }

        static BossDefinition Target(int level, string resist)
        {
            if (string.IsNullOrEmpty(resist)) return Bosses[level].Bosses[0];
            lock (Targets) return Targets.TryGetValue((level, resist), out var made) ? made : Targets[(level, resist)] = BossOf(level, resist).Bosses[0];
        }

        static readonly Dictionary<SupportKind, MaterialDefinition> CrystalOf = new Dictionary<SupportKind, MaterialDefinition>();

        public static void Load(LootData loot)
        {
            _dummies = Dummies("");
            foreach (int level in Levels) Bosses[level] = BossOf(level, "");
            foreach (var material in SkillSupports.Ids.Select(loot.FindMaterial).Where(m => m != null)) CrystalOf[SkillSupports.KindOf(material).Value] = material;
        }

        static MonsterData Dummies(string resist)
        {
            var made = MonsterSheet.Parse(Header + "weak,쓰러지는 것,1,1,0,0,0.01,0.3,0,0.5,0.5,1,1,\n" + string.Concat(Levels.Select(l =>
                $"dummy{l},허수아비,{l},1000000000,0,{ArmorAt(l)},0.01,0.4,0,0.5,0.5,1,1,{resist}\nstriker{l},치는 허수아비,{l},1000000000,10,{ArmorAt(l)},0.01,0.4,9,2.2,0.6,2.4,1,{resist}\n")));
            if (made.Errors.Count > 0) throw new InvalidOperationException(string.Join("\n", made.Errors));
            return made;
        }

        static BossData BossOf(int level, string resist)
        {
            var made = BossSheet.Parse("id,name,health,health_per_player,armor,speed,radius,phases,roar,roar_radius,roar_damage,drop_count,drop_level,drop_rarity,rune_count,potion_count,material,material_count,element,level,resist\n"
                + $"target,과녁,1000000000,0,{ArmorAt(level)},0,1.3,,1,3,1,0,1,common,0,0,,,,{level},{resist}\n",
                "boss,id,name,phases,shape,target,telegraph,damage,radius,length,angle,width,count,spread,speed,cooldown,weight,summon\ntarget,slam,내려치기,,circle,nearest,0.8,10,2.5,,,,1,,,2.2,1,\n", _dummies);
            if (made.Errors.Count > 0) throw new InvalidOperationException(string.Join("\n", made.Errors));
            return made;
        }

        static MaterialDefinition Crystal(LootData loot, SupportKind kind) => CrystalOf[kind];
    }
}
