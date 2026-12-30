using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // When a class's own rule is told something happened (Docs/ClassW0.md W0c): the player was struck, struck something,
    // felled something, used a skill (the ultimate too).
    public enum MechanicHook : byte
    {
        Hurt,
        Strike,
        Kill,
        Skill,
    }

    // A class's own rule (classes.csv mechanic, Docs/ClassOverhaul.md 고유 장치: 결의, 분노, 영혼…): a name the sheet calls
    // it by, the most its one state byte holds (Player.MechanicValue, 0 to Max), what each hook adds to it, and a slow
    // fall while nothing feeds it. A rule that does more than count (spending it on a skill, a shield of it) comes with
    // its class (W1 on) as code here, called by its name, as GearEffects' are.
    public sealed class ClassMechanic
    {
        readonly int[] _gains;

        internal ClassMechanic(string id, string name, int max, int hurt = 0, int strike = 0, int kill = 0, int skill = 0, float fallSeconds = 0)
        {
            Id = id;
            Name = name;
            Max = Math.Clamp(max, 1, byte.MaxValue);
            _gains = new[] { hurt, strike, kill, skill };
            FallSeconds = fallSeconds;
        }

        public string Id { get; }
        // Shown under the bars (결의 3/10).
        public string Name { get; }
        public int Max { get; }
        // Seconds without a gain before it loses one, and one more each such span after; 0 for never.
        public float FallSeconds { get; }

        public int GainOf(MechanicHook hook) => _gains[(int)hook];
    }

    // Every rule the sheet may name (Docs/ClassW0.md W0c). W0 has only the empty rule (a blank mechanic, no rule) and
    // test_charge, a stand-in to try the frame with: struck, it gains one, up to ten, and loses one every four seconds
    // unhurt. The eighteen classes' rules come with them (W1 on).
    public static class ClassMechanics
    {
        public const string None = "none";
        public const string TestCharge = "test_charge";
        // The pyromancer's (W1): the burn stacks of what they last struck (World.Scorch sets it), fading a stack every
        // four seconds as the stacks themselves do.
        public const string BurnStack = "burn_stack";
        // The cryomancer's (W1): the frost stacks of what they last struck (World.Frost sets it), gone with them.
        public const string FrostStack = "frost_stack";
        // The electromancer's (W1): charge, one a lightning jump up to MaxCharge, kept until a lightning skill spends
        // it (World.Electromancy.cs).
        public const string Charge = "charge";
        public const int MaxCharge = 5;
        // The summoner's (W1): the branches of summons out, a bit each (1 spirits, 2 the beast, 4 the phantom), set by
        // World.UpdateMinions every tick; shown as three dots under the bars.
        public const string SummonBranches = "summon_branches";
        // The ranger's (W1): the mark stacks on what they marked (World.Ranger.cs sets it every tick), shown as five
        // green dots.
        public const string Mark = "mark";
        // The priest's faith (World.Priest.cs): filled by healing and boons, spent whole on the next.
        public const string Faith = "faith";
        public const int FaithMax = 5;
        // The berserker's rage (World.Berserker.cs): 2 for each 1% of health a skill spends, 1 a blow taken; it falls 5 a
        // second after 4 seconds out of a fight. Each point is 0.3% more damage.
        public const string Rage = "rage";
        public const int RageMax = 100;
        // The knight's resolve (World.Knight.cs): 1 a blow taken (once each half second), 2 a block, 1 a shield bash hit;
        // up to ResolveMax (ResolveCap with the keystone 철벽), falling 1 a second after 5 seconds out of a fight. Each
        // point is 2% less damage taken.
        public const string Resolve = "resolve";
        public const int ResolveMax = 10;
        public const int ResolveCap = 12;
        // The rogue's stealth (World.Rogue.cs): the tenths of a second left hidden (StealthMax at most), set every tick;
        // shown as a thin violet bar.
        public const string Stealth = "stealth";
        public const int StealthMax = 60;
        // The samurai's sheath (World.Samurai.cs): filled by waiting with the sword put away, spent whole by a draw;
        // shown as five cherry dots.
        public const string Iai = "iai";
        public const int IaiMax = 5;
        // The necromancer's souls (World.Necromancer.cs): one for each monster that falls near (three for a boss), spent by
        // skills; shown as ten pale green dots. Gone on death.
        public const string Souls = "souls";
        public const int SoulsMax = 10;
        // The monk's ki (World.Monk.cs): filled by evading blows and by landing 연환권, spent by 붕권, 기공파, 기 폭발 and
        // 도발의 손짓; falls one every three seconds without a gain. Shown as ten gold dots.
        public const string Ki = "ki";
        public const int KiMax = 10;
        public const float KiFallSeconds = 3f;
        // The warden's ward (World.Ward.cs): 100 at first and on rising, put into each ward raised and back from one that
        // runs out or is taken back (not from one broken); fills 4 a second while no ward stands. A light blue bar.
        public const string Ward = "ward";
        public const int WardMax = 100;
        // The bard's beat (World.Bard.cs): a skill used on the beat (once a second, BeatWindow either side) adds one, up
        // to four; one used off it empties it; falls one every three seconds without a beat. Shown as four lilac dots.
        public const string Beat = "beat";
        public const int BeatMax = 4;
        public const float BeatFallSeconds = 3f;
        // The druid's form (World.Druid.cs, DruidForms): 0 a person, 1 wolf, 2 bear, 3 treant, 4 dragon. It never falls.
        public const string Forms = "forms";
        // The chronomancer's sand (World.Chrono.cs): half at first and on rising, 3 a second and 2 a skill's blow, spent by
        // the skills that bend time for allies. An amber bar.
        public const string Sand = "sand";
        public const int SandMax = 100;
        // The gunner's aim (World.Gunner.cs): a point each half second stood still, one lost each AimFallSeconds on the
        // move. Each is more damage and critical chance at range. Shown as five steel-blue dots.
        public const string Aim = "aim";
        public const int AimMax = 5;
        // The hunter's traps ready in the bag (World.Hunter.cs): full at first and on rising, one more each BagSeconds.
        // Shown as five amber dots.
        public const string TrapBag = "trap_bag";
        public const int TrapBagMax = 5;
        // The artillerist's ammunition (World.Artillery.cs): basic attacks that land bring it in, a turret's shot spends one
        // to have the next ready sooner. Kept until spent. Shown as ten brass dots.
        public const string Ammo = "ammo";
        public const int AmmoMax = 10;
        // The alchemist's mixes (World.Alchemist.cs): how many pairs of kinds their pools make now, set every tick. Shown
        // as five sea-green dots.
        public const string Mixing = "mixing";
        public const int MixingMax = 5;

        static readonly ClassMechanic[] Rules =
        {
            new ClassMechanic(TestCharge, "충전(시험)", 10, hurt: 1, fallSeconds: 4),
            new ClassMechanic(BurnStack, "화상 층", Afflictions.MaxStacks, fallSeconds: World.StackSeconds),
            new ClassMechanic(FrostStack, "냉기 층", Afflictions.MaxFrost, fallSeconds: World.FrostStackSeconds),
            new ClassMechanic(Charge, "전류", MaxCharge),
            new ClassMechanic(SummonBranches, "공명", 7),
            new ClassMechanic(Mark, "표식 층", Afflictions.MaxMark),
            new ClassMechanic(Faith, "신앙", FaithMax),
            new ClassMechanic(Rage, "분노", RageMax, hurt: 1),
            new ClassMechanic(Resolve, "결의", ResolveCap),
            new ClassMechanic(Stealth, "은신", StealthMax),
            new ClassMechanic(Iai, "납도", IaiMax),
            new ClassMechanic(Souls, "영혼", SoulsMax),
            new ClassMechanic(Forms, "형태", DruidForms.Dragon),
            new ClassMechanic(Ki, "기", KiMax, fallSeconds: KiFallSeconds),
            new ClassMechanic(Ward, "결계 내구도", WardMax),
            new ClassMechanic(Beat, "연주 박자", BeatMax, fallSeconds: BeatFallSeconds),
            new ClassMechanic(Sand, "시간 모래", SandMax),
            new ClassMechanic(Aim, "조준", AimMax),
            new ClassMechanic(TrapBag, "덫 주머니", TrapBagMax),
            new ClassMechanic(Ammo, "탄약", AmmoMax),
            new ClassMechanic(Mixing, "조합", MixingMax),
        };

        public static IReadOnlyList<ClassMechanic> All => Rules;

        // The rule of that name, or null for a blank or "none".
        public static ClassMechanic Find(string id) => string.IsNullOrEmpty(id) || id == None ? null : Rules.FirstOrDefault(r => r.Id == id);

        // Whether the sheet may name it: blank, none, or one of the rules.
        public static bool Known(string id) => string.IsNullOrEmpty(id) || id == None || Find(id) != null;

        // The player's rule: the first of their classes that has one (a second class's waits, as its ultimate does).
        public static ClassMechanic Of(IEnumerable<ClassDefinition> classes) =>
            classes?.Select(c => Find(c.Mechanic)).FirstOrDefault(r => r != null);
    }

    public sealed partial class World
    {
        // The points a class's skill works with (Docs/Classes.md, 고유 장치). Only the first class's rule is on, so a
        // second class's skills never see or spend the points of the first's: what grows with points grows by none, and
        // what costs points is used without them, as though holding just that cost (need).
        static int PointsOf(Player player, string mechanic, int need = 0) =>
            player.Mechanic?.Id == mechanic ? player.MechanicValue : need;

        // Takes up to that many of the class's points; how many there were to take (all of it where the rule is off).
        static int SpendPoints(Player player, string mechanic, int points)
        {
            int spent = Math.Min(points, PointsOf(player, mechanic, points));
            if (player.Mechanic?.Id == mechanic) player.MechanicValue -= spent;
            return spent;
        }

        // Tells the player's rule something happened: it gains what the rule says, up to its most.
        static void FeedMechanic(Player player, MechanicHook hook)
        {
            var rule = player?.Mechanic;
            if (rule == null || player.IsDead) return;
            int gain = rule.GainOf(hook);
            if (gain == 0) return;
            player.MechanicValue = Math.Clamp(player.MechanicValue + gain, 0, rule.Max);
            if (gain > 0) player.MechanicIdle = 0;
        }

        // Once a tick: its slow fall while nothing feeds it, and nothing left of a rule the classes no longer bring.
        static void TickMechanic(Player player)
        {
            var rule = player.Mechanic;
            if (rule == null)
            {
                player.MechanicValue = 0;
                return;
            }
            if (player.MechanicValue > rule.Max) player.MechanicValue = rule.Max;
            if (rule.FallSeconds <= 0 || player.MechanicValue == 0) return;
            if (++player.MechanicIdle < Ticks(rule.FallSeconds)) return;
            player.MechanicIdle = 0;
            player.MechanicValue--;
        }
    }
}
