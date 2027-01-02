using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Bosses: they sleep in their arena until a player walks in, then pick attacks by weight for their current
    // phase, walk into range, mark where the attack will land and let it land after the telegraph. Every hit can
    // be dodged by reading the marks. Crossing a health threshold starts the next phase with a roar. If everyone
    // leaves or falls, the boss resets.
    public sealed partial class World
    {
        // The kind of warning each attack shape gives (Tell, Docs/Bosses.md 전조 말).
        public static Tell TellOf(AttackShape shape) => shape switch
        {
            // A burrow or a leap marks where it comes down, like any area.
            AttackShape.Charge => Tell.Dash,
            AttackShape.Share => Tell.Gather,
            AttackShape.Burst or AttackShape.Spiral or AttackShape.Feathers => Tell.Barrage,
            AttackShape.Summon => Tell.Call,
            _ => Tell.Area,
        };

        // A boss's state for the wire: its BossState in the low four bits, and while it winds up, its Tell above them.
        public static byte BossStateByte(Boss boss) =>
            (byte)((byte)boss.State | (boss.State == BossState.Telegraph && boss.Attack != null ? (int)TellOf(boss.Attack.Shape) << 4 : 0));

        // The boss's phase for the wire with the attack it is on (its place in the sheet, plus one) above it, so the
        // view can draw that attack's own wind-up (2026-11-12). An attack past the fifteenth is sent as none.
        // A burst or a spiral all the way round starts at an angle no screen could know: it was rolled as the shots
        // left. It is settled as the wind-up begins instead (StartTelegraph) and sent with the boss while it winds up,
        // in AimSteps to a turn, so the lines drawn before the shots are the ways the shots go. The roll comes from a
        // stream of its own (the world's seed, the tick and the boss), and Unleash still draws the number it used to
        // draw there and throws it away, so nothing else in the world rolls differently for it.
        public const int AimSteps = 1024;

        public static float AimAngle(int step) => step * (2 * MathF.PI / AimSteps);

        // Whether the attack's shots start at a rolled angle: all the way round, as a burst, a spiral, or the rocks a
        // burrow or a leap flings.
        public static bool AimsRound(BossAttack attack) =>
            attack != null && attack.Count > 0 && (attack.Shape == AttackShape.Spiral
                || attack.Shape == AttackShape.Burst && !(attack.Angle > 0 && attack.Angle < 360)
                || attack.Shape == AttackShape.Burrow || attack.Shape == AttackShape.Leap);

        // For the wire: the settled start plus one while the boss winds up a burst or a spiral all the way round, or a
        // burrow or a leap that flings rocks; 0 otherwise. The rocks leave from where it comes down, not from where
        // it is seen winding up: that is the middle of the circle it marked (WorldClient.ComesDownAt), so the screen
        // draws their lines from there (0.114.0). One of a pair that is down (EB1): the ticks until it rises.
        // One that reads which way its target rolls (EB2): that way, all the time (RollHabit).
        public static int BossAim(Boss boss) => boss.State == BossState.Down ? boss.StateTicks : boss.Habit != RollHabit.None ? (int)boss.Habit : boss.State == BossState.Telegraph && AimsRound(boss.Attack) ? boss.AimStep + 1 : 0;

        public static int BossPhaseField(Boss boss)
        {
            // Coming in, the attack's place says which entrance it is: the whole one or the short one (EntranceWhole,
            // EntranceAgain).
            if (boss.State == BossState.Enter) return Math.Min(boss.Phase, BossPhaseMask) | (boss.EntersAgain ? EntranceAgain : EntranceWhole) << BossAttackShift;
            int index = boss.Attack == null || boss.State == BossState.Dormant || boss.State == BossState.Roar ? 0 : Cause(boss, boss.Attack);
            return Math.Min(boss.Phase, BossPhaseMask) | (index <= 15 ? index : 0) << BossAttackShift;
        }

        public const int BossPhaseMask = 3;
        public const int BossAttackShift = 2;
        public const int EntranceWhole = 1;
        public const int EntranceAgain = 2;

        // The bosses that have come in once since this world was started (by id). A boss comes in the short way
        // (arenas.csv again) when it has, or when everyone at hand has felled it before (their records, which their
        // characters keep): nobody sits through an entrance they have seen, and a newcomer beside a veteran still sees it.
        readonly HashSet<string> _bossesMet = new HashSet<string>();
        public IReadOnlyCollection<string> BossesMet => _bossesMet;

        bool SeenBefore(Boss boss)
        {
            if (_bossesMet.Contains(boss.Definition.Id)) return true;
            var near = _players.Where(p => !p.IsDead && boss.Arena.Holds(p.Position, ArenaMargin + NearArena)).ToList();
            return near.Count > 0 && near.All(p => p.Records.TryGetValue((RecordKind.Boss, boss.Definition.Id), out int felled) && felled > 0);
        }

        // How far outside the arena players still count as fighting it.
        const float ArenaMargin = 6;
        // An attack starts after this long even if the boss could not get into range.
        const float ApproachSeconds = 3;
        const float ProjectileSeconds = 4;

        readonly List<Boss> _bosses = new List<Boss>();
        readonly List<Hazard> _hazards = new List<Hazard>();
        readonly List<Projectile> _projectiles = new List<Projectile>();

        public IReadOnlyList<Boss> Bosses => _bosses;
        public IReadOnlyList<Hazard> Hazards => _hazards;
        public IReadOnlyList<Projectile> Projectiles => _projectiles;

        public Boss PlaceBoss(BossDefinition definition, Vec2 home, float arenaRadius) => PlaceBoss(definition, ArenaShape.Round(home, arenaRadius));

        public Boss PlaceBoss(BossDefinition definition, ArenaShape arena) => PlaceBoss(definition, arena, 0);

        internal Boss PlaceBoss(BossDefinition definition, ArenaShape arena, int awakening)
        {
            var boss = new Boss(_nextId++, definition, arena) { Awakening = awakening };
            Awaken(boss);
            // The world's difficulty (World.Difficulty.cs).
            boss.Health = boss.MaxHealth = BossHealth(boss);
            _bossIds.Add(boss.Id);
            _bosses.Add(boss);
            PlaceTwin(boss);
            SetTriggers(boss);
            return boss;
        }

        public Boss FindBoss(int id) => _bosses.FirstOrDefault(b => b.Id == id);

        // Its fighters still in the fight: alive, at its arena, and there when it woke (Docs/BossEncounters.md 2절).
        List<Player> Fighters(Boss boss) =>
            _players.Where(p => !p.IsDead && boss.CountedFor.Contains(p.Id) && AtIt(boss, p)).ToList();

        // In its arena, or inside it, wherever it swims (EB6: its pass goes well beyond the rim).
        static bool AtIt(Boss boss, Player player) => player.SwallowedBy == boss.Id || boss.Arena.Holds(player.Position, ArenaMargin);

        // Whether this player's screen must have it however far off it is (WorldHost.Snapshot): awake, and they are one of
        // its fighters at its ground, on their feet or fallen. The void devourer's isles lie wider than a screen is sent.
        public bool FightsNow(Boss boss, Player player) =>
            boss.State != BossState.Dormant && (boss.CountedFor.Contains(player.Id) || boss.Fallen.Contains(player.Id)) && AtIt(boss, player);

        // Everyone who shares a win: the fighters still standing at it and those who fell in it (8절 ③).
        List<Player> Sharers(Boss boss) =>
            _players.Where(p => boss.Fallen.Contains(p.Id) || (!p.IsDead && boss.CountedFor.Contains(p.Id) && AtIt(boss, p))).ToList();

        // How far beyond the arena's edge the waking looks for players about to come in (a waking that is not about
        // them standing in it, World.SeenBefore).
        public const float NearArena = 8;

        // Internal for the playtests' scenes (scene bosscontrol): a boss woken at once, whatever its rule.
        internal void Wake(Boss boss)
        {
            boss = boss.Lead;
            var definition = boss.Definition;
            // Its fighters are the players at its arena as it wakes, and only they (Docs/BossEncounters.md 2절): its
            // health is counted for them and stays so; a friend who comes later meets its fog wall.
            var counted = _players.Where(p => !p.IsDead && boss.Arena.Holds(p.Position, ArenaMargin)).ToList();
            int players = Math.Max(1, counted.Count);
            boss.CountedFor.Clear();
            boss.Fallen.Clear();
            foreach (var p in counted) boss.CountedFor.Add(p.Id);
            // With no steps to its waking, finding it was all there was to find out (boss_hints.csv).
            if (StepsOf(boss).Count == 0) LearnWaking(boss);
            boss.MaxHealth = BossHealth(boss) * (1 + definition.HealthPerPlayer / 100f * (players - 1));
            boss.Health = boss.MaxHealth;
            boss.Phase = 1;
            boss.TaughtTick = -1;
            boss.PillarTaughtTick = -1;
            boss.EdgeTick = -1;
            CalmDown(boss);
            // A duelist of its gimmick still standing (woken by other means) leaves with the duel (BE3·BE4).
            EndDuel(boss);
            PlaceProps(boss);
            _events.Add(new SimEvent(SimEventType.BossAwake, boss.Id));
            // It comes in first (arenas.csv): a moment in which it neither attacks nor can be hurt. The host decides
            // it, so everyone in the game sees the same entrance and the fight starts for all at once.
            boss.EntersAgain = SeenBefore(boss);
            float seconds = definition.Arena == null ? 0 : boss.EntersAgain ? definition.Arena.Again : definition.Arena.Seconds;
            int enter = seconds > 0 ? Ticks(seconds) : 0;
            _bossesMet.Add(definition.Id);
            WakeTwin(boss, enter);
            if (enter > 0)
            {
                boss.Attack = null;
                boss.State = BossState.Enter;
                boss.StateTicks = enter;
                return;
            }
            ChooseAttack(boss, Fighters(boss));
        }

        void UpdateBosses()
        {
            UpdateCallSpots();
            UpdateDawn();

            foreach (var boss in _bosses)
            {
                if (!boss.IsDead) UpdateBoss(boss);
            }
            // A boss felled before, set back by a wipe, goes back to its empty place (BE5): it is not met by its
            // gimmick again.
            foreach (var boss in _bosses.Where(b => !b.IsDead && !b.IsSecond && b.State == BossState.Dormant && b.Dismissed).ToList()) LeaveForCallSpot(boss);
        }

        void UpdateBoss(Boss boss)
        {
            if (boss.State == BossState.Dormant)
            {
                if (!boss.IsSecond) Slumber(boss);
                return;
            }

            KeepFighters(boss);
            if (boss.TauntTicks > 0) boss.TauntTicks--;
            var fighters = Fighters(boss);
            // All its fighters fallen or gone: back to the start at once (2절 전멸 리셋).
            if (fighters.Count == 0)
            {
                // The second of a pair goes back with the first, which sees the same (World.BossTwin.cs).
                if (boss.IsSecond) return;
                ResetBoss(boss);
                boss.Dismissed = Felled(boss.Definition.Id) && !ComesAtDawn(boss.Definition);
                return;
            }
            if (!boss.IsSecond)
            {
                ShutOut(boss);
                KeepFunnel(boss);
                KeepBelt(boss);
                WorkClock(boss);
                ShiftLair(boss);
            }
            RunRage(boss);
            WorkEdge(boss);
            WorkRot(boss);
            WorkTint(boss);
            WorkProps(boss);
            WorkFloater(boss);
            WorkPlates(boss);
            WorkPits(boss);
            WalkClones(boss);
            RainDown(boss, fighters);
            KeepHeralds(boss, fighters);
            Seep(boss, fighters);
            Landing(boss, fighters);
            WorkApostle(boss, fighters);
            WorkOldKing(boss, fighters);
            WorkKyle(boss);
            WorkBeats(boss, fighters);

            NoteRest(boss, fighters);
            // Its finisher over, it is worn out as soon as it has followed through.
            if (boss.State == BossState.Recover && WornOut(boss) && !StillComing(boss)) StartGroggy(boss);
            switch (boss.State)
            {
                case BossState.Down:
                    LieDown(boss);
                    break;

                case BossState.Interlude:
                    WorkInterlude(boss, fighters);
                    break;

                case BossState.Scatter:
                    WorkSwarm(boss, fighters);
                    break;

                case BossState.Spent:
                case BossState.Stun:
                    if (--boss.StateTicks <= 0) ChooseAttack(boss, fighters);
                    break;

                case BossState.Groggy:
                    if (--boss.StateTicks > 0) break;
                    Over(boss);
                    // A rage that ran out meanwhile was slept off with it.
                    if (boss.SpendNext) CoolRage(boss);
                    ChooseAttack(boss, fighters);
                    break;

                case BossState.Approach when Frays(boss, fighters):
                    break;

                case BossState.Approach:
                    var target = FindPlayer(boss.TargetId);
                    if (target == null || target.IsDead || target.Held || !fighters.Contains(target))
                    {
                        ChooseAttack(boss, fighters);
                        break;
                    }
                    if (boss.Definition.Speed <= 0 || Vec2.Distance(target.Position, boss.Position) <= boss.Attack.Range || --boss.StateTicks <= 0)
                    {
                        // A plain blow waits for a finisher's marks to be over (finisher review 3).
                        if (KeepClear && boss.Attack.Warning != AttackWarning.Strong && MarksLeft(boss, finisher: true)) break;
                        // Nor before a breath after a finisher has landed (finisher review 4): it may close in meanwhile.
                        if (boss.Attack.Warning != AttackWarning.Strong && Catching(boss)) break;
                        // Held (an electromancer's), it waits a moment before it winds up (World.BossControl.cs).
                        if (HeldBack(boss)) break;
                        // One of a pair waits its turn, and for the other before what they lay together (World.BossTwin.cs).
                        if (TwinWaits(boss))
                        {
                            CloseIn(boss);
                            break;
                        }
                        // A finisher is named first and laid a moment after (Announce).
                        if (boss.Attack.Warning == AttackWarning.Strong) Announce(boss, target);
                        else StartTelegraph(boss, target, fighters);
                        break;
                    }
                    if (OnThrone(boss))
                    {
                        GlideOver(boss, target);
                        break;
                    }
                    MoveBoss(boss, (OnIsles(boss) && boss.Definition.Floats ? (SwimGoal(boss, target.Position) - boss.Position).Normalized : Fencing(boss, target)) * (boss.Definition.Speed * MoveTempo(boss.Phase) * GaitFactor(boss) * TwinGait(boss) * RageSpeed(boss) * SlowFactor(boss) * TickSeconds) + ApartFromTwin(boss));
                    if (boss.Definition.ReadsHabits) boss.Facing = (target.Position - boss.Position).Normalized;
                    break;

                case BossState.Announce:
                    // It stands gathering itself, turned to its target, then lays the finisher (on another if that one left).
                    var named = FindPlayer(boss.TargetId);
                    if (named == null || named.IsDead || named.Held || !fighters.Contains(named))
                    {
                        named = PickTarget(boss, boss.Attack.Target, fighters);
                        boss.TargetId = named.Id;
                    }
                    var toward = named.Position - boss.Position;
                    if (toward.LengthSquared > 1e-6f) boss.Facing = toward.Normalized;
                    // Named, it holds its name up until the marks of the blows before it are over (finisher review 3):
                    // a finisher is never laid over another's danger.
                    bool gathered = GatherTwins(boss);
                    if (--boss.StateTicks <= 0 && (KeepClear && MarksLeft(boss, finisher: false) || Gathering(boss) || !gathered)) boss.StateTicks = 1;
                    else if (boss.StateTicks <= 0 && HeldBack(boss)) boss.StateTicks = 1;
                    else if (boss.StateTicks <= 0) StartTelegraph(boss, named, fighters);
                    break;

                case BossState.Telegraph:
                    // A late blow gives its tell a moment before it comes (boost hold).
                    if (boss.Cues && boss.StateTicks <= Ticks(CueSeconds))
                    {
                        boss.Cues = false;
                        _events.Add(new SimEvent(SimEventType.Cue, boss.Id, direction: boss.Facing));
                    }
                    // Eating (R2b), it runs to the vein through its telegraph.
                    if (boss.Attack?.Shape == AttackShape.Eat) RunToVein(boss);
                    // A mound (R3) comes after its target under the floor, then stops.
                    if (boss.Attack?.Chases == true) Chase(boss);
                    // Its planned runs shown one by one, its procession's lances thrown one by one (finisher review B).
                    if (boss.Attack?.Recall == true) ShowRecall(boss);
                    if (boss.Attack?.Heralds > 0) Throw(boss, fighters);
                    if (--boss.StateTicks <= 0) Unleash(boss);
                    break;

                case BossState.Charge:
                    if (boss.Attack?.Shape == AttackShape.Pass && boss.Attack.Beats.Count > 0) Cross(boss);
                    else if (boss.Attack?.Shape == AttackShape.Pass) Pass(boss);
                    else
                    {
                        boss.Device?.Dashes();
                        Charge(boss);
                        boss.Device?.Dashed();
                    }
                    break;

                case BossState.Enter:
                    if (--boss.StateTicks <= 0) ChooseAttack(boss, fighters);
                    break;

                case BossState.Recover:
                case BossState.Roar:
                    // A spiral fires its later volleys while the boss rests, each turned on from the last.
                    if (boss.State == BossState.Recover && boss.VolleysLeft > 0 && --boss.VolleyTicks <= 0 && boss.Attack?.Shape == AttackShape.Spiral)
                    {
                        boss.VolleysLeft--;
                        boss.VolleyTicks = Ticks(SpiralSeconds);
                        boss.VolleyAngle += boss.Attack.Angle * MathF.PI / 180f;
                        Volley(boss, boss.Attack, boss.VolleyAngle);
                        _events.Add(new SimEvent(SimEventType.Attack, boss.Id, direction: Vec2.FromAngle(boss.VolleyAngle)));
                    }
                    // Some come up to whoever they are after as they rest (bosses.csv close).
                    if (boss.State == BossState.Recover) CloseIn(boss);
                    // Slowed, it rests longer (World.BossControl.cs).
                    if (boss.State == BossState.Recover && Lags(boss)) break;
                    if (--boss.StateTicks > 0) break;
                    // Its interlude comes as the roar ends (R4a).
                    if (boss.State == BossState.Roar && boss.InterludeNext && boss.Definition.Interlude != null)
                    {
                        StartInterlude(boss, fighters);
                        break;
                    }
                    // Its feathers have stuck: the charge along them (EB10, World.FallenApostle.cs).
                    if (boss.State == BossState.Recover && boss.LungeNext && boss.Attack?.FollowUp != null)
                    {
                        Lunge(boss, fighters);
                        break;
                    }
                    if (boss.State == BossState.Recover && boss.RepeatNext && boss.Attack != null)
                    {
                        // The same blow again at once (boost repeat), wound up in less time and hitting for a share.
                        boss.RepeatNext = false;
                        boss.RepeatsLeft--;
                        var phased = boss.Attack.Base.ForPhase(boss.Phase);
                        boss.Attack = phased.RepeatForm ?? phased;
                        var next = PickTarget(boss, phased.Target, fighters);
                        boss.TargetId = next.Id;
                        StartTelegraph(boss, next, fighters, repeat: true);
                        break;
                    }
                    // It stands until those it fights have had their opening.
                    if (boss.State == BossState.Recover && Tick < boss.RestsUntil)
                    {
                        boss.StateTicks = 1;
                        break;
                    }
                    ChooseAttack(boss, fighters);
                    break;
            }
        }

        // ---- An opening after every blow (2026-12-27, Docs/BossRework.md 2; 1 s → 2 s 2027-01-01, Docs/BossPace.md):
        // whatever the sheet's cooldown and the phase's tempo leave, the boss stands LeastRest seconds after the last of a
        // blow (its dashes, beats and volleys, a repeat among them), and after a blow that carried it off fast the walk to
        // where it stopped and as long again to strike it as is left of LeastRest past a second's walk, up to MostRest. A
        // blow's own parts are not spaced; they are the pattern. A boss's own rest (bosses.csv, BossDefinition.LeastRest)
        // stands in for both: the shrine samurai is off so often that it has longer. ----
        public const float LeastRest = 2f, MostRest = 2.5f;
        const float UsualWalk = 1f;
        // A step in one tick at more than this speed (tiles a second) is a dash, and this far of it in one blow is one that
        // moved it.
        const float DashPace = 8, DashFar = 2.5f;

        // Spent, it does not stand where its blow left it: at its own walk it comes on, and stops this near to the one it is
        // after, so that its rest is theirs to strike in and not to run after it in (bosses.csv close). Not while anything of
        // its blow is still to come, nor one of a pair whom the other calls to the middle.
        void CloseIn(Boss boss)
        {
            float near = boss.Definition.ClosesTo;
            if (near <= 0 || !Free(boss) || boss.Twin?.State == BossState.Announce) return;
            var target = FindPlayer(boss.TargetId);
            if (target == null || target.IsDead || target.Held) return;
            var way = target.Position - boss.Position;
            if (way.Length <= near) return;
            boss.Facing = way.Normalized;
            MoveBoss(boss, boss.Facing * Math.Min(way.Length - near, boss.Definition.Speed * MoveTempo(boss.Phase) * GaitFactor(boss) * TwinGait(boss) * SlowFactor(boss) * TickSeconds) + ApartFromTwin(boss));
        }

        // So far off from there, or where it stands if it is that far already. Into the rock behind it, it does not back:
        // along it, whichever way is the freer.
        static Vec2 BackOff(Boss boss, Vec2 from, float far)
        {
            var off = boss.Position - from;
            if (off.Length >= far) return boss.Position;
            var away = off.LengthSquared > 0.09f ? off.Normalized : boss.Facing * -1;
            var best = boss.Position;
            foreach (int turn in new[] { 0, 45, -45, 90, -90 })
            {
                var at = boss.Arena.Keep(from + Vec2.FromAngle(away.Angle + turn * MathF.PI / 180) * far, boss.Definition.Radius);
                if (Vec2.Distance(at, from) > Vec2.Distance(best, from) + 0.5f) best = at;
            }
            return best;
        }

        // Each tick, before it acts: how far this blow has carried it, and until when it stands after it.
        void NoteRest(Boss boss, List<Player> fighters)
        {
            float step = Vec2.Distance(boss.Position, boss.WasAt);
            boss.WasAt = boss.Position;
            if (boss.State != BossState.Approach && boss.State != BossState.Announce && step > DashPace * TickSeconds) boss.Dashed += step;
            if (!Striking(boss)) return;
            // (Two that strike in turn leave less between them than each of them stands: each stands the longer.)
            float least = boss.Definition.LeastRest, most = boss.Definition.MostRest;
            float rest = Standing(boss.Twin) ? most : least;
            if (boss.Dashed >= DashFar && fighters.Count > 0)
                rest = Math.Max(rest, Math.Min(most, least - UsualWalk + fighters.Min(p => Vec2.Distance(p.Position, boss.Position)) / PlayerStats.BaseMoveSpeed));
            // What a misread roll won (World.HeroKyle.Feet.cs) comes on top.
            if (boss.Score != null && boss.Score.Misread && !boss.Score.Opens) rest += MisreadSeconds;
            boss.RestsUntil = Tick + Ticks(rest);
        }

        // Whether a blow is under way: wound up, run, or parts of it (beats, volleys, a repeat) still to come.
        bool Striking(Boss boss) => boss.State == BossState.Telegraph || boss.State == BossState.Charge || boss.State == BossState.Scatter
            || boss.State == BossState.Recover && (boss.VolleysLeft > 0 && boss.Attack?.Shape == AttackShape.Spiral || boss.RepeatNext || boss.LungeNext || BeatsLeft(boss) > 0);

        // For the sandbox: a blow under way, or a mark of one still to land (the other's of a pair too).
        internal bool Dangerous(Boss boss) => Striking(boss) || MarksLeft(boss, finisher: true) || MarksLeft(boss, finisher: false);

        // ---- Phases (2026-11-09): each phase is felt, not only its health bar. The attacks a phase brings come
        // first after its roar and come up most often in it; the ones from before fade; the boss rests less between
        // attacks; and from phase 2 it sometimes lays a second area attack at once on someone else, from phase 3
        // often. ----

        // How much shorter the rest after an attack is in each phase (2026-11-28: 0.85 · 0.7 → 0.75 · 0.6, with the
        // telegraphs shortened too: BossAttack.ForPhase, Docs/BossRedesign.md 4.2).
        static float Tempo(int phase) => phase >= 3 ? 0.6f : phase == 2 ? 0.75f : 1f;

        // How much faster the boss walks in each phase (its charges and shots: BossAttack.ForPhase).
        static float MoveTempo(int phase) => BossDefinition.MoveTempo[Math.Max(0, Math.Min(BossDefinition.MoveTempo.Count, phase) - 1)];

        // The pause between a blow and its repeat (boost repeat): the follow-through, then the next wind-up.
        public const float RepeatGap = BossAttack.RepeatGapSeconds;

        // The chance a phase lays a second area attack with the one chosen.
        static float DoubleChance(int phase) => phase >= 3 ? 0.5f : phase == 2 ? 0.25f : 0f;

        static int FirstPhase(BossAttack attack) => attack.Phases.Count == 0 ? 1 : attack.Phases.Min();

        // An attack's weight in a phase (in tenths of the sheet's): two and a half times for one the phase brought,
        // less for each phase since an older one came.
        internal static int PhaseWeight(BossAttack attack, int phase)
        {
            int first = FirstPhase(attack);
            float factor = phase > 1 && first == phase ? 2.5f : 1 / (1 + 0.5f * Math.Max(0, phase - first));
            return Math.Max(1, (int)MathF.Round(attack.Weight * 10 * factor));
        }

        void ChooseAttack(Boss boss, List<Player> fighters)
        {
            if (fighters.Count == 0) return;
            // Everyone is inside it (EB6 N17): it has no one to strike until one of them is out.
            if (fighters.All(p => p.Held))
            {
                boss.Attack = null;
                boss.State = BossState.Recover;
                boss.StateTicks = 1;
                return;
            }
            // A finisher cast is never followed by a blow at once: it stands until the last of it is over, then it is groggy
            // (up from a stagger that broke the finisher, for what that has left of the time).
            if (WornOut(boss))
            {
                if (StillComing(boss))
                {
                    boss.State = BossState.Recover;
                    boss.StateTicks = 1;
                    return;
                }
                if (StartGroggy(boss)) return;
            }
            // Its rage spent, it cowers first (R2).
            if (Spend(boss)) return;
            // A vein to eat only while one of its own stands (R2b).
            bool vein = VeinFor(boss) != null;
            var choices = boss.Definition.Attacks.Where(a => boss.Uses(a) && a.Weight > 0 && (a.Shape != AttackShape.Eat || vein) && (!a.Joint || CanJoin(boss, a)) && boss.Device?.Can(a) != false && CanEcho(a) && CanRead(a, fighters) && LampsAllow(boss, a, fighters)).ToList();
            // A finisher cast is over now. The next comes by the clock (FinisherDue), never by the draw, which is among the
            // plain blows alone (unless it has none). A new phase's opening blow is one it brought.
            Over(boss);
            if (boss.OpensPhase || boss.FinisherNext < 0) boss.FinisherNext = Tick + Ticks(FirstFinisher);
            var due = FinisherDue(boss, choices);
            var plain = choices.Where(a => a.Warning != AttackWarning.Strong).ToList();
            if (plain.Count > 0) choices = plain;
            if (boss.OpensPhase)
            {
                boss.OpensPhase = false;
                var fresh = choices.Where(a => FirstPhase(a) == boss.Phase).ToList();
                if (fresh.Count > 0) choices = fresh;
            }
            boss.Attack = AsShown(boss, due ?? HourStrikes(boss) ?? _random.PickWeighted(choices, a => PhaseWeight(a, boss.Phase))).ForPhase(boss.Phase);
            boss.Dashed = 0;
            boss.VolleysLeft = 0;
            boss.RainLeft = 0;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.GaitTicks = 0;
            ForgetApostle(boss);
            boss.TargetId = PickTarget(boss, boss.Attack.Target, fighters).Id;
            boss.State = BossState.Approach;
            boss.StateTicks = Ticks(ApproachSeconds);
        }

        // ---- Finishers by the clock (2026-12-27, Docs/BossFinishers.md 8; the draw let one crowd the other out). A phase's
        // first is named FirstFinisher seconds after its roar, and each next FinisherEvery seconds after the last was
        // named, or as soon after as the blow under way is done. The one it has gone longest without comes, so a third
        // phase takes turns between its own and the second's. No sooner than FinisherGap after the last was over, and one
        // with an after (boss_attacks.csv) only once that one has been cast since it last came and what that one leaves
        // (pillars, crystals, webs) still stands. Named, it stands still AnnounceSeconds with its name up before its
        // telegraph is laid. ----
        // (15 → 27, 2027-01-01, Docs/BossPace.md: 25 to 30 seconds from one to the next as they come in a fight, FinisherEarly
        // sooner or a plain blow later.)
        public const float FinisherEvery = 27;
        public const float FirstFinisher = 5;
        public const float FinisherGap = 3;
        public const float AnnounceSeconds = 1;
        // Choosing with no more than this to its time, it comes now: a blow begun first would make it late by more.
        public const float FinisherEarly = 2;

        // The finisher whose turn it is now, among those the boss may choose; null while none is ready.
        BossAttack FinisherDue(Boss boss, List<BossAttack> choices) => choices
            .Where(a => a.Warning == AttackWarning.Strong && FinisherReady(boss, a))
            .OrderBy(a => boss.FinisherCast.TryGetValue(a.Base, out long last) ? last : -1)
            .ThenByDescending(FirstPhase)
            .FirstOrDefault();

        // Whether a finisher may be chosen now.
        internal bool FinisherReady(Boss boss, BossAttack attack)
        {
            attack = attack.Base;
            if (boss.FinisherOn != null || Tick + Ticks(FinisherEarly) < boss.FinisherNext) return false;
            if (attack.After == null) return true;
            if (!boss.FinisherCast.TryGetValue(attack.After, out long before)) return false;
            if (boss.FinisherCast.TryGetValue(attack, out long last) && before <= last) return false;
            return Prepared(boss, attack.After);
        }

        // Whether what an attack leaves for a later finisher still stands: its pillars, its crystals, webs on the floor.
        bool Prepared(Boss boss, BossAttack before)
        {
            if (before.Pool == PoolKind.Pillar) return PropsOf(boss, PropKind.Pillar).Any();
            // A prison leaves its ring for as long as any of it is unbroken: her crown raises its six again (QueenLight.Six).
            if (before.Cage) return boss.CageSpots.Count > 0;
            if (before.Pool == PoolKind.Web) return _hazards.Any(h => h.Shape == HazardShape.Web && h.Source == boss.Id);
            return true;
        }

        // A finisher cast: the next one's time runs from now, and none comes until it is over.
        void Finishing(Boss boss, BossAttack attack)
        {
            if (attack.Warning != AttackWarning.Strong) return;
            boss.FinisherCast[attack.Base] = Tick;
            boss.FinisherOn = attack.Base;
            boss.FinisherNext = Tick + Ticks(FinisherEvery);
        }

        // Choosing again: a finisher cast is over now, and the gap runs from here (a long one's outlasts the clock).
        void Over(Boss boss)
        {
            if (boss.FinisherOn == null) return;
            boss.FinisherOn = null;
            boss.FinisherNext = Math.Max(boss.FinisherNext, Tick + Ticks(FinisherGap + FinisherEarly));
        }

        // ---- Finishers apart from plain blows (finisher review 3, 2026-11-29): a finisher's telegraph is not laid while
        // a plain blow's marks are still to land (its circles, follow-ups, images' copies, shots in flight), nor a plain
        // blow's while a finisher's are. Ground left to lie (lava, cracks, webs, puddles, pillars) does not count. ----

        // Off only for the sandbox's before-and-after count (CoreSandbox --no-clear).
        internal bool KeepClear { get; set; } = true;

        // ---- Groggy after a finisher (2027-01-01, Docs/BossPace.md; in place of finisher review 4's breath of 1.5 s): once
        // the last of a finisher is over (its blast, its last rock, its last shot, its last beat) and the boss has followed
        // through, it is worn out (BossState.Groggy) for GroggySeconds (or the finisher's own groggy column): it neither
        // moves nor strikes, and takes no more harm than at any time. A stagger won by breaking the finisher counts towards
        // it, and a rage run out is slept off in it, so no two rests stand one behind the other. A new phase's roar, and the
        // fall of one of a pair, end it: what comes after them is their own. ----
        public const float GroggySeconds = 4;

        // How much more the bosses have had since 2027-01-01 (bosses.csv, Docs/BossPace.md), and the level-60 ones whose
        // fights were long already. What must be struck down within a time (a crystal, a vein, a banner, a heart) is given as
        // a share of its boss's health: divided by these, it takes as long as it did.
        // (The old demon king, of level 57, a tenth: level with the least of those of 60, not over them all.)
        internal const float HealthGrown = 1.5f, LongHealthGrown = 1.25f, KingHealthGrown = 1.1f;
        // The apostle, the devourer and the red dragon had twice as much again on 2027-01-02 (Docs/BossHealthPlan.md), on top of
        // LongHealthGrown; what their awakenings add is the sheet's (DeviceShare).
        internal const float EndHealthGrown = 2;
        // What its last stroke takes to play out before it sags.
        public const float FollowThrough = 0.4f;
        // The breath between a finisher and plain blows where no groggy comes between them, and before a finisher's telegraph
        // (Gathering). 1.5 s: a reaction (0.5 s, the bots' and a person's) and the walk out of a pillar's shade (ShadeLength
        // 3.5 tiles at 5 tiles a second, 0.7 s), and a moment for the blast's flash (0.3 s).
        public const float FinisherBreath = 1.5f;

        // Off only for the sandbox's before-and-after count (CoreSandbox --no-breath): neither the groggy nor the breath.
        internal bool Breathe { get; set; } = true;

        // Whether it has a finisher behind it that it is still to be worn out by.
        bool WornOut(Boss boss) => Breathe && boss.FinisherOn != null && boss.FinisherLanded >= 0 && !boss.OpensPhase;

        // Whether anything of a finisher cast is still to come: its marks, its beats, its follow-through, what it is judged by.
        bool StillComing(Boss boss) =>
            MarksLeft(boss, finisher: true) || Striking(boss) || boss.Twin != null && boss.Twin.State != BossState.Down && Joined(boss) && Striking(boss.Twin)
            || boss.Ultimate != null && boss.Ultimate.Ends > 0
            || boss.State == BossState.Recover && Tick < boss.FinisherLanded + Ticks(FollowThrough);

        static bool Joined(Boss boss) => boss.FinisherOn?.Joint == true;

        // Worn out from now, the other of a pair with it if it did its part. False when its time is over already.
        bool StartGroggy(Boss boss)
        {
            float seconds = boss.FinisherOn.Groggy > 0 ? boss.FinisherOn.Groggy : GroggySeconds;
            int ticks = (int)Math.Min(Ticks(seconds), boss.FinisherLanded + Ticks(FollowThrough) + Ticks(seconds) - Tick);
            if (boss.SpendNext) ticks = Math.Max(ticks, CoolRage(boss));
            if (ticks <= 0)
            {
                Over(boss);
                return false;
            }
            Sag(boss, ticks);
            // The two of a pair share the marks of a finisher, and the rest after it.
            if (Standing(boss.Twin) && boss.Twin.FinisherOn == null && !Striking(boss.Twin) && boss.Twin.State != BossState.Roar) Sag(boss.Twin, ticks);
            return true;
        }

        static void Sag(Boss boss, int ticks)
        {
            boss.Attack = null;
            boss.VolleysLeft = 0;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.State = BossState.Groggy;
            boss.StateTicks = ticks;
        }

        // For the playtests: it is worn out now, as after a finisher.
        internal bool ForceGroggy(Boss boss)
        {
            if (boss.IsDead || boss.State == BossState.Dormant || boss.State == BossState.Down) return false;
            foreach (var body in boss.Twin == null ? new[] { boss } : new[] { boss, boss.Twin })
            {
                if (body.State == BossState.Down) continue;
                ClearLaid(body);
                body.Score = null;
                Sag(body, Ticks(GroggySeconds));
            }
            return true;
        }

        // Each tick: while a finisher is named, being laid or has anything still to come, its breath starts over from now.
        void Landing(Boss boss, List<Player> fighters)
        {
            var on = boss.FinisherOn;
            // (Everyone swallowed by it, there is nobody to have the opening yet.)
            bool busy = on != null && (boss.State == BossState.Announce || boss.State != BossState.Groggy && (Striking(boss) || fighters.All(p => p.Held)));
            // A plain blow being laid or with marks still to land: a finisher's telegraph waits its breath after it.
            var attack = boss.Attack;
            bool plain = attack != null && attack.Warning != AttackWarning.Strong
                && (boss.State == BossState.Telegraph || boss.State == BossState.Charge);
            if (plain || MarksLeft(boss, finisher: false)) boss.PlainLanded = Tick;
            ShareLandings(boss);
            if (!busy && !MarksLeft(boss, finisher: true)) return;
            boss.FinisherLanded = Tick;
            boss.Breathing = true;
        }

        // Whether a plain blow still waits for its breath after a finisher.
        bool Catching(Boss boss) => Breathe && boss.FinisherLanded >= 0 && Tick < boss.FinisherLanded + Ticks(FinisherBreath);

        // The other way round (finisher review 4, the person's second ask): a finisher named holds its name up until a
        // breath after the plain blows before it have landed, so whoever dodged them has the same moment to see it and
        // make for its refuge. Its name's AnnounceSeconds count towards it: only a blow landing late in (or after) the
        // announce makes the name stay up longer. The same breath (FinisherBreath).
        internal bool BreatheBefore { get; set; } = true;

        bool Gathering(Boss boss)
        {
            if (!BreatheBefore || boss.PlainLanded < 0 || boss.Attack == null) return false;
            return Tick < boss.PlainLanded + Ticks(FinisherBreath);
        }

        // Whether marks of the boss's finishers (or of its plain blows) are still to land; a pair's are one boss's.
        bool MarksLeft(Boss boss, bool finisher) => MarksLeftOf(boss, finisher) || boss.Twin != null && MarksLeftOf(boss.Twin, finisher);

        bool MarksLeftOf(Boss boss, bool finisher)
        {
            bool Of(int cause) => cause > 0 && cause <= boss.Definition.Attacks.Count
                && (boss.Definition.Attacks[cause - 1].Warning == AttackWarning.Strong) == finisher;
            foreach (var hazard in _hazards)
                if (hazard.Source == boss.Id && !hazard.Lingers && (finisher || !Turning(hazard)) && Tick < hazard.ResolveTick && Of(hazard.Cause)
                    && (hazard.Damage > 0 || hazard.Shape == HazardShape.Push || hazard.Shape == HazardShape.Wave || hazard.FlipSpeed != 0)) return true;
            foreach (var shot in _projectiles)
                if (!shot.Friendly && !shot.Stuck && shot.Source == boss.Id && Of(shot.Cause)) return true;
            return false;
        }

        // For the playtests: a finisher laid at once clears the marks of the blows before it, so its picture is its own.
        void ClearMarks(Boss boss)
        {
            _hazards.RemoveAll(h => h.Source == boss.Id && !h.Lingers && Tick < h.ResolveTick && h.Cause > 0 && h.Cause <= boss.Definition.Attacks.Count
                && boss.Definition.Attacks[h.Cause - 1].Warning != AttackWarning.Strong);
            _projectiles.RemoveAll(p => !p.Friendly && p.Source == boss.Id && p.Cause > 0 && p.Cause <= boss.Definition.Attacks.Count
                && boss.Definition.Attacks[p.Cause - 1].Warning != AttackWarning.Strong);
        }

        // A finisher's name goes up and it gathers itself before its telegraph (BossState.Announce).
        void Announce(Boss boss, Player target)
        {
            Finishing(boss, boss.Attack);
            if (boss.PlainLanded >= 0) boss.NameLeads.Add((Tick - boss.PlainLanded) / (float)TicksPerSecond);
            // The floor floods as it is named (boost flood, finisher review B).
            if (boss.Attack.Flood > 0) Flood(boss, boss.Attack);
            var aim = target.Position - boss.Position;
            if (aim.LengthSquared > 1e-6f) boss.Facing = aim.Normalized;
            boss.State = BossState.Announce;
            boss.StateTicks = Ticks(AnnounceSeconds);
        }

        // For the playtests: bosses stay asleep whoever walks in, so an arena can be looked at; a boss is put back to
        // sleep; and a boss asleep is made to come in now, the whole way or the short one.
        internal bool BossesHold { get; set; }
        // An attack laid at once for the playtests is being laid: what it would wait for may be made for it.
        bool _forcing;

        internal void ForceSleep(Boss boss)
        {
            if (!boss.IsDead) ResetBoss(boss);
        }

        internal bool ForceEntrance(Boss boss, bool again)
        {
            if (boss.IsDead || boss.Definition.Arena == null) return false;
            ResetBoss(boss);
            if (again) _bossesMet.Add(boss.Definition.Id);
            else _bossesMet.Remove(boss.Definition.Id);
            Wake(boss);
            return boss.State == BossState.Enter;
        }

        // For the playtests: the awake boss lays down that attack's telegraph at once, on the target its rule picks; or,
        // with announce, a finisher is named first as it would be when chosen (BossState.Announce).
        internal bool ForceAttack(Boss boss, string attackId, bool announce = false, bool keepMarks = false)
        {
            var attack = boss.Definition.Attacks.FirstOrDefault(a => a.Id == attackId);
            // What a pair lays together the first begins.
            if (attack != null && attack.Joint && boss.IsSecond) return ForceAttack(boss.Lead, attackId, announce, keepMarks);
            var fighters = Fighters(boss);
            if (attack == null || fighters.Count == 0 || boss.State == BossState.Dormant || boss.IsDead) return false;
            if (attack.Joint && !FreeTwin(boss, keepMarks)) return false;
            boss.Attack = attack.ForPhase(boss.Phase);
            // A finisher used so rests as one chosen would (F3: the playtest's second phase finishers came again at once);
            // it is laid at once, without its announce, for the playtests' pictures.
            Over(boss);
            Finishing(boss, attack);
            boss.VolleysLeft = 0;
            boss.RainLeft = 0;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            var target = PickTarget(boss, attack.Target, fighters);
            boss.TargetId = target.Id;
            // A finisher used so clears the marks of the blows before it, so its picture is its own (finisher review 3).
            // (keepMarks, for the tests: as one chosen in a fight, it waits for them instead.)
            // Cleared so, it does not wait a breath after them either (finisher review 4).
            if (attack.Warning == AttackWarning.Strong && !keepMarks)
            {
                ClearMarks(boss);
                boss.PlainLanded = -1;
                if (boss.Twin != null)
                {
                    ClearMarks(boss.Twin);
                    boss.Twin.PlainLanded = -1;
                }
            }
            if (announce && attack.Warning == AttackWarning.Strong) Announce(boss, target);
            else
            {
                // Laid at once, its floor floods now as it would have as it was named (finisher review B).
                if (boss.Attack.Flood > 0) Flood(boss, boss.Attack);
                _forcing = true;
                try { StartTelegraph(boss, target, fighters); }
                finally { _forcing = false; }
            }
            return true;
        }

        Player PickTarget(Boss boss, AttackTarget mode, List<Player> fighters)
        {
            // Those it has swallowed are out of the fight for now (EB6 N17).
            if (fighters.Any(p => p.Held) && fighters.Any(p => !p.Held)) fighters = fighters.Where(p => !p.Held).ToList();
            // A taunt (기사 도발) draws every blow that picks one person, whatever way it picks.
            if (boss.TauntTicks > 0 && fighters.FirstOrDefault(p => p.Id == boss.TauntBy) is Player taunter) return taunter;
            // The hidden (도적 은신) are passed over, unless every fighter hides (World.Rogue.cs).
            var seen = fighters.Where(p => !Hidden(p)).ToList();
            if (seen.Count > 0 && seen.Count < fighters.Count) fighters = seen;
            switch (mode)
            {
                case AttackTarget.Farthest:
                    return fighters.OrderByDescending(p => Vec2.Distance(p.Position, boss.Position)).First();
                case AttackTarget.Random:
                case AttackTarget.Banner:
                    return fighters[_random.Next(fighters.Count)];
                case AttackTarget.Rolled:
                    return LastRolled(fighters);
                default:
                    return fighters.OrderBy(p => Vec2.Distance(p.Position, boss.Position)).First();
            }
        }

        // Marks where the attack will land. Circles stay where their target stood, so moving away dodges them. A charge
        // that runs again (count) winds up the later runs in less time (again).
        void StartTelegraph(Boss boss, Player target, List<Player> fighters, bool again = false, bool repeat = false)
        {
            if (boss.Heaps.Count > 0) SettleSwarm(boss);
            var attack = boss.Attack;
            if (attack.Base.EchoOf != null) ClearDummies(boss);
            // Its reading cut falls where the last roll ended, whoever's it was by now (World.BossEcho.cs).
            if (attack.Target == AttackTarget.Rolled) boss.TargetId = (target = PickTarget(boss, attack.Target, fighters)).Id;
            // Counted for the sandbox: a finisher laid over a plain blow's marks, or the other way round.
            if (!_forcing && !again && !repeat && MarksLeft(boss, finisher: attack.Warning != AttackWarning.Strong)) boss.MarkOverlaps++;
            // Counted for the sandbox: the seconds from a finisher's last mark to the first plain telegraph after it.
            if (!_forcing && !again && !repeat && attack.Warning != AttackWarning.Strong && boss.Breathing)
            {
                boss.Breaths.Add((Tick - boss.FinisherLanded) / (float)TicksPerSecond);
                boss.Breathing = false;
            }
            // Counted for the sandbox: the seconds from the plain blows' last mark to a finisher's telegraph and its name.
            if (!_forcing && !again && !repeat && attack.Warning == AttackWarning.Strong && boss.PlainLanded >= 0)
                boss.Leads.Add((Tick - boss.PlainLanded) / (float)TicksPerSecond);
            // A blow from behind (R4b, boost behind): it comes out behind its target first.
            if (attack.Behind && !again) ComeBehind(boss, target);
            // In company each cut after its first is made beside whoever is farthest (EB10, boost hop).
            if (attack.Hop && repeat && fighters.Count > 1) target = HopToFarthest(boss, fighters);
            // Out at the rim across from its target, each run from another place (F3, boost rim).
            if (attack.Rim && !attack.Recall) FromRim(boss, target, again ? Math.Max(0, attack.Count - 1 - boss.ChargesLeft) : 0);
            if (attack.Shape == AttackShape.Flash) FromRim(boss, target, 0);
            var aim = (attack.Target == AttackTarget.Rolled ? RollEnd(target) : target.Position) - boss.Position;
            if (aim.LengthSquared > 1e-6f) boss.Facing = aim.Normalized;
            if (AlongQuill(boss, attack, target) is Vec2 quill) boss.Facing = quill;
            if (attack.Base.Joint) boss.Facing = JointFacing(boss, attack);
            if (attack.Shape == AttackShape.Pass && attack.Beats.Count == 0) PlanPass(boss, attack, target);
            boss.State = BossState.Telegraph;
            boss.WindUpTick = Tick;
            boss.RepeatIndex = repeat ? boss.RepeatIndex + 1 : 0;
            // A repeat is already its shorter copy (BossAttack.RepeatForm); a charge's later run takes AgainSeconds.
            boss.StateTicks = Ticks(again ? attack.AgainSeconds : attack.Shape == AttackShape.Order ? OrderTelegraph(attack) : attack.Telegraph);
            // The hour's bell lands as the hands meet, so its wind-up lasts until then (EB3).
            if (attack.Id == HourBell && HandsMeetIn(boss) is int meet && meet <= boss.StateTicks + Ticks(BellWait)) boss.StateTicks = Math.Max(boss.StateTicks, meet);
            if (!again && !repeat)
            {
                boss.ChargesLeft = attack.Shape == AttackShape.Charge || attack.Shape == AttackShape.Pass ? Math.Max(0, attack.Count - 1) : 0;
                // Raging, every blow that can comes once more (R2, BossRage); not a finisher.
                boss.RepeatsLeft = attack.Repeat + (boss.Raging && attack.CanRepeat && attack.Beats.Count == 0 && attack.Warning != AttackWarning.Strong ? 1 : 0);
                if (attack.Hop && boss.Awakening >= FourthCutAwakening) boss.RepeatsLeft++;
                boss.ShedRun = 0;
                // The wall run comes out width times, one after another (R2b).
                if (attack.Shape == AttackShape.Orbit) boss.RepeatsLeft = Math.Max(0, (int)attack.Width - 1);
            }
            if (attack.Shape == AttackShape.Orbit) NextOrbit(boss, attack, first: !repeat);
            // A late blow (boost hold) waits 0.4 to 1 of its hold past its telegraph, rolled from a stream of its own
            // (as the aim of a burst) so nothing else rolls differently for it; its tell comes CueSeconds before it lands.
            boss.Countered = false;
            boss.Cues = false;
            boss.Caught = false;
            // A rain's first rocks are marked now and land as its telegraph ends.
            boss.RainLeft = attack.Rains && !again && !repeat ? attack.Count : 0;
            boss.RainTicks = 0;
            if (attack.Hold > 0 && !again && !repeat)
            {
                float roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 1000 + (ulong)boss.Id).NextFloat();
                boss.StateTicks += Ticks(attack.Hold * (HoldLeast + (1 - HoldLeast) * roll));
                boss.Cues = true;
            }
            // The second half of a pair's halves lands a moment after the first (World.BossTwin.cs).
            if (attack.Base.Joint && boss.IsSecond && attack.Shape == AttackShape.Half) boss.StateTicks += Ticks(HalfGap);
            long resolve = Tick + boss.StateTicks;
            int cause = Cause(boss, attack);
            if (AimsRound(attack) || attack.Shape == AttackShape.Guard) boss.AimStep = (int)(new GameRandom(_forageSeed + (ulong)Tick, stream: 40 + (ulong)boss.Id).NextUInt() % AimSteps);

            Shelters(boss, attack, resolve);
            if (attack.Shape == AttackShape.Flash) ShelterFromFlash(boss, attack, target, resolve);
            if (attack.Shape == AttackShape.Eat) StartEating(boss, attack, resolve, cause);
            PileNests(boss, attack);
            int laid = _hazards.Count;
            // Its runs shown one by one and then run unmarked (boost recall), or a procession of lances (boost heralds):
            // laid as it winds up, not now (World.BossReviewB.cs).
            if (attack.Recall) PlanRecall(boss, target, again);
            else if (attack.Heralds > 0) BeginProcession(boss, fighters);
            else LayHazards(boss, attack, target, fighters, boss.Facing, resolve, cause);
            // A flood's bolts fall in its puddles too (finisher review 3).
            if (attack.Flood > 0) BoltPuddles(boss, attack, resolve, cause);
            Falls(attack, laid);
            // A ring of crystals round each target (F3, pool cage); a finisher's images come to stand by it (F3).
            if (attack.Cage) RaiseCage(boss, attack, fighters, resolve);
            // Its images lay it too (R4b); whatever lightning touches a puddle flashes through it (at the end).
            int laidFirst = laid;
            Mimic(boss, attack, target, fighters, resolve, cause);
            // The first circle of a fight that raises a pillar (a crystal, a banner: R4a) harms no one: it shows what comes
            // (R2b, like the first lava).
            // Not a finisher's (F3, the cave warden's rockfall): its rocks hurt from the first.
            if ((attack.Pool == PoolKind.Pillar || attack.Pool == PoolKind.Crystal || attack.Pool == PoolKind.Banner) && attack.Shape == AttackShape.Circle && boss.Phase >= attack.PoolFrom
                && attack.Warning != AttackWarning.Strong)
            {
                if (boss.PillarTaughtTick < 0) boss.PillarTaughtTick = Tick;
                if (boss.PillarTaughtTick == Tick)
                    for (int i = laid; i < _hazards.Count; i++) _hazards[i].Damage = 0;
            }
            // A pull toward its middle, or a push out of a ring's safe middle, while it winds up (pull column, R3).
            if (attack.Pull != 0) LayDrag(boss, attack, laid, resolve, cause);
            // Its follow-up (follow column) is marked now too and lands a moment after: one roll does not clear both.
            // Only in the follow-up's own phases (2026-11-28: the rings come from phase 2, so phase 1 lays one pattern).
            // A finisher's follow-up comes with each of its blows (2026-11-29: the silk mother's net after every drop).
            bool follows = attack.FollowUp != null && !again && (!repeat || attack.Warning == AttackWarning.Strong) && boss.Uses(attack.FollowUp) && attack.Shape != AttackShape.Feathers;
            if (follows)
            {
                var follow = attack.FollowUp.ForPhase(boss.Phase);
                LayHazards(boss, follow, target, fighters, boss.Facing, resolve + Ticks(attack.FollowDelay), Cause(boss, follow));
            }
            if (attack.Shape == AttackShape.Charge) boss.ChargeDirection = boss.Facing;
            if (attack.GoesAway && attack.Shape != AttackShape.Orbit && attack.Shape != AttackShape.Pass && attack.Shape != AttackShape.Skyfall) boss.LandAt = attack.Chases ? boss.Position : LandingFor(boss, LandSpot(boss, attack, target));

            // A later phase sometimes lays another area attack of this phase at once, on someone (else, when there is
            // anyone else), resolving a moment after. Not with a follow-up laid: at most two patterns at once (2026-11-28).
            // One of a pair does not while the other stands: the other's blow is the second.
            // Nor with a beaten one: what lands beside its beats is in its sheet.
            if (attack.LaysAreas && attack.Beats.Count == 0 && !follows && !again && !repeat && !Standing(boss.Twin) && (_random.NextFloat() < DoubleChance(boss.Phase) || EchoesTwice(boss, attack)))
            {
                // Never a finisher: a finisher is named first (Announce), so it is only ever the attack chosen.
                var others = boss.Definition.Attacks.Where(a => a != attack.Base && boss.Uses(a) && a.Weight > 0 && a.LaysAreas && a.Beats.Count == 0 && a.Warning != AttackWarning.Strong && CanEcho(a) && CanRead(a, fighters)).ToList();
                // Two echoes at once in its last phase (N6): the other an echo too, while there is one.
                bool echoing = EchoesTwice(boss, attack) && others.Any(a => a.EchoOf != null);
                if (echoing) others.RemoveAll(a => a.EchoOf == null);
                if (others.Count > 0)
                {
                    var second = _random.PickWeighted(others, a => PhaseWeight(a, boss.Phase)).ForPhase(boss.Phase);
                    laid = _hazards.Count;
                    var victim = fighters.Count > 1 ? fighters.Where(p => p != target).ElementAt(_random.Next(fighters.Count - 1)) : target;
                    var toward = victim.Position - boss.Position;
                    var facing = toward.LengthSquared > 1e-6f ? toward.Normalized : boss.Facing;
                    LayHazards(boss, second, victim, fighters, facing, resolve + Ticks(echoing ? EchoDelay : SecondDelay), Cause(boss, second));
                    Falls(second, laid);
                }
            }
            Conduct(boss, laidFirst);
            // A flood's bolts and the water they run through are one blow (finisher review 3: wide enough to overlap).
            if (attack.Flood > 0 && laidFirst < _hazards.Count)
                for (int i = laidFirst; i < _hazards.Count; i++)
                    if (_hazards[i].Source == boss.Id && _hazards[i].Damage > 0) _hazards[i].Group = _hazards[laidFirst].Id;
            // The other of a pair lays its own share of what they lay together.
            if (attack.Base.Joint && !boss.IsSecond) JoinTwin(boss, attack, fighters);
        }

        // ---- R1b (2026-11-28, Docs/BossRedesign.md 8): the late blow, the noto counter and the colours. ----

        // Seconds before a late blow lands that its tell comes (SimEventType.Cue), and the least of its hold it waits.
        public const float CueSeconds = 0.25f;
        const float HoldLeast = 0.4f;

        // The Cue's Amount when the noto counter answers a blow.
        public const int CueCounter = 1;

        // Struck in its noto stance, the boss answers this soon: its cuts are marked and land together.
        public const float CounterSeconds = CueSeconds;
        // Left alone through the stance, it stands open this long.
        public const float CounterOpening = 1;

        // A blow struck on a boss waiting in its noto stance (AttackShape.Counter): once, it turns to the striker and
        // answers with count cuts right through itself, laid now and landing in CounterSeconds.
        void Counter(Boss boss, Player striker)
        {
            if (boss.IsDead || boss.State != BossState.Telegraph || boss.Attack?.Shape != AttackShape.Counter || boss.Countered) return;
            var attack = boss.Attack;
            if (AnswerInBeats(boss, attack, striker)) return;
            boss.Countered = true;
            var aim = striker.Position - boss.Position;
            if (aim.LengthSquared > 1e-6f) boss.Facing = aim.Normalized;
            boss.StateTicks = Ticks(CounterSeconds);
            int cause = Cause(boss, attack);
            for (int i = 0; i < attack.Count; i++)
            {
                var along = Vec2.FromAngle(boss.Facing.Angle + i * MathF.PI / attack.Count);
                AddHazard(boss, cause, HazardShape.Line, boss.Position - along * attack.Length, along, attack.Length * 2, attack.Width, attack.Damage, Tick + boss.StateTicks);
            }
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueCounter, direction: boss.Facing));
        }

        // A colour's blow (AttackWarning.Near, Far) marks its hazards to hurt by how near one stands.
        void Falls(BossAttack attack, int from)
        {
            if (attack.Warning != AttackWarning.Near && attack.Warning != AttackWarning.Far) return;
            for (int i = from; i < _hazards.Count; i++) _hazards[i].Falloff = attack.Warning;
        }

        // What share of a colour's blow lands on whoever stands distance from its middle: red (Near) hurts least right
        // beside the boss and most at its edge; blue (Far) the other way round, and nothing past its edge.
        public const float NearLeast = 0.25f;
        public const float FarLeast = 0.4f;

        public static float FalloffShare(AttackWarning falloff, float distance, float size)
        {
            float t = size > 0 ? Math.Clamp(distance / size, 0, 1) : 1;
            return falloff == AttackWarning.Near ? NearLeast + (1 - NearLeast) * t
                : falloff == AttackWarning.Far ? 1 - (1 - FarLeast) * t
                : 1;
        }

        // Seconds after the first that a second attack laid with it lands.
        const float SecondDelay = 0.4f;

        // A bursting gait (2026-11-12): a rush at five times its pace for a short moment, then barely moving, over and over.
        const float BurstSeconds = 0.12f;
        const float BurstCycle = 0.7f;
        const float BurstRush = 5;
        const float BurstRest = 0.3f;

        static float GaitFactor(Boss boss)
        {
            if (!boss.Definition.Bursts) return 1;
            int at = boss.GaitTicks++ % Ticks(BurstCycle);
            return at < Ticks(BurstSeconds) ? BurstRush : BurstRest;
        }

        // How much of its telegraph a charge's later runs take (an attack's boost may say otherwise: BossAttack.Again).
        public const float AgainTelegraph = BossAttack.DefaultAgain;

        // Where a burrow or leap aims: its target, or the arena's middle (F3, target middle).
        // (EB6: or the middle of the isle its target stands on).
        Vec2 LandSpot(Boss boss, BossAttack attack, Player target) => attack.Target == AttackTarget.Middle || attack.Shape == AttackShape.Refuge ? boss.Home
            : attack.Target == AttackTarget.Lamp ? LampSpot(boss, target)
            : attack.Target == AttackTarget.Island ? IsleOf(boss, target.Position).At : target.Position;

        // How far a circle or a leap reaches: the whole isle for one aimed at an isle (EB6 N18).
        float StrikeRadius(Boss boss, BossAttack attack, Vec2 at) => attack.Target == AttackTarget.Island ? Math.Max(attack.Radius, IsleOf(boss, at).Radius + 0.5f) : attack.Radius;

        // Where a burrow or leap aimed at a spot can come down: on open ground inside the arena.
        Vec2 LandingFor(Boss boss, Vec2 spot)
        {
            spot = KeepOnFloor(boss, spot, boss.Definition.Radius);
            // One that floats comes down anywhere, over the void too (BossDefinition.Floats).
            return boss.Definition.Floats ? spot : Collision.Resolve(Map, spot, boss.Definition.Radius);
        }

        // The marked areas of an attack, aimed along facing (cones, lines, trails) at the target, resolving at tick
        // resolve. A charge's path is marked without harm: the charge itself hurts.
        void LayHazards(Boss boss, BossAttack attack, Player target, List<Player> fighters, Vec2 facing, long resolve, int cause)
        {
            // The whole of a beaten attack; laid over the attack's own for any other shape.
            if (attack.Beats.Count > 0)
            {
                BeginBeats(boss, attack);
                PlantPlague(boss, attack);
                WorkBeats(boss, fighters);
            }
            switch (attack.Shape)
            {
                case AttackShape.Circle when attack.Target == AttackTarget.Pits:
                    LayFountains(boss, attack, target, facing, resolve, cause);
                    break;
                case AttackShape.Circle when attack.Rains:
                    // Its rocks fall one after another (RainDown).
                    break;
                case AttackShape.Circle:
                    var centres = attack.Target == AttackTarget.Self ? new[] { boss.Position }
                        : attack.Target == AttackTarget.Middle ? new[] { boss.Home }
                        : attack.Target == AttackTarget.Banner ? new[] { BannerSpot(boss, target.Position) ?? target.Position }
                        : attack.Target == AttackTarget.Rolled ? new[] { RollEnd(target) }
                        : attack.Target == AttackTarget.Island ? new[] { IsleOf(boss, target.Position).At }
                        : attack.Target == AttackTarget.Each ? fighters.Select(p => p.Position).ToArray()
                        : new[] { target.Position };
                    foreach (var centre in centres)
                    {
                        for (int i = 0; i < attack.Count; i++)
                        {
                            var offset = attack.Spread > 0
                                ? Vec2.FromAngle(_random.NextFloat() * 2 * MathF.PI) * (MathF.Sqrt(_random.NextFloat()) * attack.Spread)
                                : Vec2.Zero;
                            AddHazard(boss, cause, HazardShape.Circle, Bent(boss, attack, centre + offset), facing, StrikeRadius(boss, attack, centre), 0, attack.Damage, resolve);
                        }
                    }
                    break;
                case AttackShape.Cone:
                    AddHazard(boss, cause, HazardShape.Cone, boss.Position, facing, attack.Length, attack.Angle, attack.Damage, resolve);
                    break;
                case AttackShape.Swallow:
                    AddHazard(boss, cause, HazardShape.Cone, boss.Position, facing, attack.Length, attack.Angle, attack.Damage, resolve).Swallows
                        = boss.Awakening >= TwoMouthsAwakening ? Math.Max(2, attack.Count) : attack.Count;
                    break;
                case AttackShape.Pass when attack.Beats.Count > 0:
                    break;
                case AttackShape.Pass:
                    AddHazard(boss, cause, HazardShape.Line, boss.PassFrom, boss.ChargeDirection, Vec2.Distance(boss.PassFrom, boss.LandAt) + boss.Definition.Radius, attack.Width, 0, resolve);
                    break;
                case AttackShape.Line when attack.Split > 0:
                    LaySplitLine(boss, attack, target, facing, resolve, cause);
                    break;
                case AttackShape.Feathers:
                    AimFans(boss, attack, target, fighters, resolve, cause);
                    break;
                case AttackShape.Snuff:
                    LaySnuff(boss, attack, fighters, resolve, cause);
                    break;
                case AttackShape.Judge:
                    LayJudgment(boss, attack, resolve, cause);
                    break;
                case AttackShape.Skyfall:
                    BeginSkyfall(boss, attack, fighters);
                    break;
                case AttackShape.Line when attack.Count > 1:
                    // A fan of count lines angle degrees apart, the middle one at the target (R4b left over, the crown
                    // wraith's soul lances).
                    for (int i = 0; i < attack.Count; i++)
                    {
                        float off = (i - (attack.Count - 1) / 2f) * attack.Angle * MathF.PI / 180f;
                        AddHazard(boss, cause, HazardShape.Line, boss.Position, Vec2.FromAngle(facing.Angle + off), attack.Length, attack.Width, attack.Damage, resolve);
                    }
                    break;
                case AttackShape.Line:
                    AddHazard(boss, cause, HazardShape.Line, boss.Position, facing, attack.Length, attack.Width, attack.Damage, resolve);
                    break;
                case AttackShape.Charge:
                    AddHazard(boss, cause, HazardShape.Line, boss.Position, facing, attack.Length, attack.Width, 0, resolve);
                    if (attack.Cross > 0) LayCrossing(boss, attack, target, facing, resolve, cause);
                    break;
                case AttackShape.Ring:
                    var middle = attack.Target == AttackTarget.Self ? boss.Position : target.Position;
                    AddHazard(boss, cause, HazardShape.Ring, middle, facing, attack.Length, attack.Radius, attack.Damage, resolve);
                    break;
                case AttackShape.Cross:
                    var crossing = attack.Target == AttackTarget.Self ? boss.Position : target.Position;
                    // Each repeat a little further round (boost turn, 2026-11-29: the lava titan's rift).
                    float turn = (attack.Angle + attack.Turn * boss.RepeatIndex) * MathF.PI / 180f;
                    if (attack.Count >= 2)
                    {
                        // A star (2026-11-13, the silk mother's eight legs): count pairs of beams evenly turned, each arm
                        // laid by itself from radius out to length, so the middle is clear and no arm lies on another.
                        int arms = 4 * attack.Count;
                        int group = 0;
                        for (int arm = 0; arm < arms; arm++)
                        {
                            var outward = Vec2.FromAngle(turn + arm * 2 * MathF.PI / arms);
                            var laidArm = AddHazard(boss, cause, HazardShape.Line, crossing + outward * attack.Radius, outward, attack.Length - attack.Radius, attack.Width, attack.Damage, resolve);
                            if (attack.Band > 0) laidArm.Group = group = group == 0 ? laidArm.Id : group;
                        }
                        // A band round its arms' outer reach (boost band, finisher review 3: the lava titan's rift), from
                        // band out to the arms' length, so running out past the arms is no way out. One blow with them.
                        if (attack.Band > 0)
                            AddHazard(boss, cause, HazardShape.Ring, crossing, facing, attack.Length, attack.Band, attack.Damage, resolve).Group = group;
                        break;
                    }
                    for (int arm = 0; arm < 2; arm++)
                    {
                        var along = Vec2.FromAngle(turn + arm * MathF.PI / 2);
                        AddHazard(boss, cause, HazardShape.Line, crossing - along * attack.Length, along, attack.Length * 2, attack.Width, attack.Damage, resolve);
                    }
                    break;
                case AttackShape.Trail:
                    // The blasts walk out from the boss toward where the target stood, one after another.
                    float gap = attack.Length / attack.Count;
                    for (int i = 0; i < attack.Count; i++)
                    {
                        long at = resolve + Ticks(gap * i / attack.Speed);
                        var blast = AddHazard(boss, cause, HazardShape.Circle, boss.Position + facing * (gap * (i + 1)), facing, attack.Radius, 0, attack.Damage, at);
                        // Ground left along it (pool) is one strip, laid as the last lands (World.LeavePool).
                        if (i == attack.Count - 1) blast.StripFrom = boss.Position + facing * (gap * 0.5f);
                    }
                    break;
                case AttackShape.Vent:
                    LayVents(boss, attack, resolve, cause);
                    break;
                case AttackShape.Refuge:
                    LayRefuge(boss, attack, resolve, cause);
                    break;
                case AttackShape.Cord:
                case AttackShape.Swap:
                    LayJoint(boss, attack, resolve, cause);
                    break;
                case AttackShape.Cover:
                    AddHazard(boss, cause, HazardShape.Circle, boss.Position, facing, boss.ArenaRadius * 2 + ArenaMargin, 0, attack.Damage, resolve).Shades = true;
                    // The shadow behind each pillar, marked green as the place to stand (Shaded is the rule; this shows it).
                    foreach (var pillar in PropsOf(boss, PropKind.Pillar).ToList())
                    {
                        var way = pillar.Position - boss.Position;
                        if (way.LengthSquared < 1e-4f) continue;
                        AddHazard(boss, cause, HazardShape.Cone, pillar.Position, way.Normalized, ShadeLength, ShadeAngle, 0, resolve).Safe = true;
                    }
                    break;
                case AttackShape.Share:
                    AddHazard(boss, cause, HazardShape.Share, target.Position, facing, attack.Radius, 0, attack.Damage, resolve);
                    break;
                case AttackShape.Orbit:
                    // Where it comes out of the wall shakes (World.NextOrbit set it).
                    AddHazard(boss, cause, HazardShape.Circle, boss.LandAt, facing, boss.Definition.Radius + OrbitMark, 0, 0, resolve);
                    break;
                case AttackShape.Burrow when attack.Chases:
                    // A mound: marked only once it stops (World.Chase).
                    break;
                case AttackShape.Wave:
                    LayWaves(boss, attack, target, resolve, cause);
                    break;
                case AttackShape.Close:
                    LayClose(boss, attack, target, resolve, cause);
                    break;
                case AttackShape.Half:
                    LayHalf(boss, attack, resolve, cause);
                    break;
                case AttackShape.Order:
                    LayOrder(boss, attack, target, resolve, cause);
                    break;
                case AttackShape.Beam:
                    LayBeam(boss, attack, facing, resolve, cause);
                    break;
                case AttackShape.Mark:
                    LayMarks(boss, attack, target, fighters, resolve, cause);
                    break;
                case AttackShape.Bands:
                    LayBands(boss, attack, resolve, cause);
                    break;
                case AttackShape.Clone:
                    LayCloneSpots(boss, attack, resolve, cause);
                    break;
                case AttackShape.Hands:
                    LayHands(boss, attack, fighters, resolve, cause);
                    break;
                case AttackShape.Rewind:
                    if (boss.Definition.ReadsHabits) LayRolledWays(boss, attack, resolve, cause);
                    else LayRewind(boss, attack, resolve, cause);
                    _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueRewind, direction: boss.Facing));
                    break;
                case AttackShape.Sweep:
                    LaySweeps(boss, attack, facing, resolve, cause);
                    break;
                case AttackShape.Flash:
                    LayFlash(boss, attack, facing, resolve, cause);
                    break;
                case AttackShape.Shade:
                    foreach (var player in fighters) AddHazard(boss, cause, HazardShape.Circle, player.Position, facing, attack.Radius, 0, attack.Damage, resolve);
                    break;
                case AttackShape.Lou:
                    boss.LouHealed = 0;
                    AddHazard(boss, cause, HazardShape.Circle, boss.Position, facing, attack.Radius, 0, 0, resolve).Safe = true;
                    break;
                case AttackShape.Steps:
                    LaySteps(boss, attack, fighters, resolve, cause);
                    break;
                case AttackShape.Dawn:
                    LayDawn(boss, attack, target, resolve, cause);
                    break;
                case AttackShape.Crown:
                    boss.CrownAttack = attack;
                    boss.CrownsLeft = attack.Count - 1;
                    boss.CrownTick = resolve;
                    LayCrown(boss, attack, fighters, resolve, cause);
                    break;
                case AttackShape.Burrow:
                case AttackShape.Leap:
                    // Where it will come down, which is where the boss will stand.
                    AddHazard(boss, cause, HazardShape.Circle, LandingFor(boss, LandSpot(boss, attack, target)), facing, StrikeRadius(boss, attack, target.Position), 0, attack.Damage, resolve);
                    break;
                case AttackShape.Pluck:
                    // With count it spins that many more webs across the floor first, and one under each player (SpinWebs).
                    if (attack.Count > 0) SpinWebs(boss, attack, fighters, facing, resolve, cause);
                    // Every web of its own on the floor, a little past its edge; none down, under each player.
                    var webs = _hazards.Where(h => h.Shape == HazardShape.Web && h.Source == boss.Id).ToList();
                    foreach (var web in webs)
                        AddHazard(boss, cause, HazardShape.Circle, web.Position, facing, web.Size + PluckReach, 0, attack.Damage, resolve).Plucks = web.Id;
                    if (webs.Count == 0)
                        foreach (var fighter in fighters) AddHazard(boss, cause, HazardShape.Circle, fighter.Position, facing, attack.Radius, 0, attack.Damage, resolve);
                    break;
            }
        }

        // How far past a plucked web its burst reaches.
        public const float PluckReach = 0.4f;

        // A web burst's own webs (2026-11-29, count): one under each player, so the first step is out of a web while it
        // slows, and count more across the floor, one in each of as many even slices of the arena at a rolled turn and
        // reach, so there are ways between them to find; the webs already down stay (as many as MaxPools leaves room
        // for). Each is radius wide and stays until it bursts.
        void SpinWebs(Boss boss, BossAttack attack, List<Player> fighters, Vec2 facing, long resolve, int cause)
        {
            float floor = FloorRadius(boss);
            float seconds = (resolve - Tick) * TickSeconds + 1;
            int had = _hazards.Count(h => h.Shape == HazardShape.Web && h.Source == boss.Id);
            foreach (var fighter in fighters)
                LayGround(boss, cause, PoolKind.Web, fighter.Position, facing, attack.Radius, 0, seconds, 0);
            float start = _random.NextFloat() * 2 * MathF.PI;
            int spun = Math.Max(0, Math.Min(attack.Count, MaxPools - fighters.Count - had));
            for (int i = 0; i < spun; i++)
            {
                float turn = start + (i + 0.2f + 0.6f * _random.NextFloat()) * 2 * MathF.PI / spun;
                float reach = floor * (0.3f + 0.45f * _random.NextFloat());
                var at = Collision.Resolve(Map, boss.Arena.Out(Vec2.FromAngle(turn), reach), 0.3f);
                LayGround(boss, cause, PoolKind.Web, at, facing, attack.Radius, 0, seconds, 0);
            }
        }

        // For the playtests' pictures: count webs lie across the floor now, as its drops that leave webs until they burst
        // (pool web:burst, or the silk mother's own) would have left them. False for a boss with no such drop.
        internal bool ForceWebs(Boss boss, int count)
        {
            var drop = boss.Definition.Attacks.FirstOrDefault(a => a.Pool == PoolKind.Web && a.Linger >= BossSheet.BurstWebSeconds)
                ?? (boss.Device is SilkThreads ? boss.Definition.Attacks.FirstOrDefault(a => a.Id == ThreadDrop) : null);
            if (drop == null || boss.IsDead) return false;
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8800 + (ulong)boss.Id);
            float floor = FloorRadius(boss);
            float start = roll.NextFloat() * 2 * MathF.PI;
            for (int i = 0; i < count; i++)
            {
                float turn = start + (i + 0.2f + 0.6f * roll.NextFloat()) * 2 * MathF.PI / Math.Max(1, count);
                var at = Collision.Resolve(Map, boss.Arena.Out(Vec2.FromAngle(turn), floor * (0.3f + 0.45f * roll.NextFloat())), 0.3f);
                LayGround(boss, Cause(boss, drop), PoolKind.Web, at, boss.Facing, drop.Pool == PoolKind.Web ? drop.Radius : DropWeb, 0, BossSheet.BurstWebSeconds, 0);
            }
            return true;
        }

        // The telegraph is over. Marked areas resolve by themselves in UpdateHazards; this fires, charges or summons.
        void Unleash(Boss boss)
        {
            var attack = boss.Attack;
            _events.Add(new SimEvent(SimEventType.Attack, boss.Id, direction: boss.Facing));
            switch (attack.Shape)
            {
                case AttackShape.Charge:
                    boss.State = BossState.Charge;
                    boss.StateTicks = Ticks(attack.Length / attack.Speed);
                    boss.ChargeHits.Clear();
                    boss.ChargeFrom = boss.Position;
                    return;
                case AttackShape.Pass:
                    if (attack.Beats.Count > 0) BeginCrossing(boss, attack);
                    else BeginPass(boss, attack);
                    return;
                case AttackShape.Swarm:
                    Scatter(boss, attack);
                    return;
                case AttackShape.Refuge when attack.GoesAway:
                    // Up out of the void in the middle (EB6, the swallowing of the world).
                    boss.Position = boss.LandAt;
                    break;
                case AttackShape.Burst:
                    Burst(boss, attack);
                    break;
                case AttackShape.Cord:
                    if (!boss.IsSecond) StretchCord(boss, attack);
                    break;
                case AttackShape.Swap:
                    if (!boss.IsSecond) SwapTwins(boss);
                    break;
                case AttackShape.Spiral:
                    // The first volley now; the rest while the boss rests (UpdateBoss).
                    _random.NextFloat();
                    boss.VolleyAngle = AimAngle(boss.AimStep);
                    boss.VolleysLeft = Math.Max(1, (int)attack.Width) - 1;
                    boss.VolleyTicks = Ticks(SpiralSeconds);
                    Volley(boss, attack, boss.VolleyAngle);
                    break;
                case AttackShape.Burrow:
                case AttackShape.Leap:
                    // Up out of the ground, or down out of the air, where it marked; rocks fly out all round.
                    var from = boss.Position;
                    boss.Position = boss.LandAt;
                    var moved = boss.Position - from;
                    if (moved.LengthSquared > 1e-6f) boss.Facing = moved.Normalized;
                    _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: (int)MathF.Ceiling(attack.Radius) + 2));
                    if (attack.Count > 0) Burst(boss, attack, 0.4f);
                    if (attack.Plume > 0 && boss.Awakening >= PlumeAwakening) boss.PlumeTicks = Ticks(PlumeSeconds);
                    break;
                case AttackShape.Skyfall:
                    boss.Position = boss.LandAt;
                    _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: (int)MathF.Ceiling(attack.Radius) + 2));
                    break;
                case AttackShape.Feathers:
                    ThrowFans(boss, attack);
                    if (!boss.LungeNext) break;
                    // The last of them stuck, the sword comes after them.
                    boss.State = BossState.Recover;
                    boss.StateTicks = Ticks(attack.Length / attack.Speed);
                    return;
                case AttackShape.Guard:
                    OpenGuard(boss, attack);
                    return;
                case AttackShape.Orbit:
                    ComeOutOfWall(boss, attack);
                    break;
                case AttackShape.Eat:
                    Eat(boss);
                    break;
                case AttackShape.Beats:
                case AttackShape.Wind:
                    if (IsClock(boss) && attack.Id == WindBack) WindTheClock(boss);
                    break;
                case AttackShape.Clone:
                    FormClones(boss, attack.Spread);
                    break;
                case AttackShape.Shade:
                    RaiseShades(boss, attack, Fighters(boss));
                    break;
                case AttackShape.Tether:
                    LayThreads(boss, attack);
                    break;
                case AttackShape.Counter:
                    // Answered, it rests as after any blow; left alone, it stands open (CounterOpening).
                    boss.State = BossState.Recover;
                    boss.StateTicks = boss.Countered ? Ticks(attack.Cooldown * Tempo(boss.Phase)) : Ticks(CounterOpening);
                    boss.RepeatsLeft = 0;
                    return;
                case AttackShape.Summon:
                    // Beside its banner when one stands (R4a, Morg's soldiers).
                    var around = BannerSpot(boss, boss.Position) ?? boss.Position;
                    for (int i = 0; i < attack.Count; i++)
                    {
                        float angle = (i + _random.NextFloat() * 0.5f) * 2 * MathF.PI / attack.Count;
                        var position = Collision.Resolve(Map, around + Vec2.FromAngle(angle) * attack.Spread, attack.Summon.Radius);
                        if (!Collision.Overlaps(Map, position, attack.Summon.Radius)) SpawnEnemy(attack.Summon, position).FromBoss = true;
                    }
                    break;
            }
            boss.State = BossState.Recover;
            if (boss.RepeatsLeft > 0)
            {
                // A blow that comes again (boost repeat): a moment's follow-through, then its next wind-up (UpdateBoss).
                boss.RepeatNext = true;
                // Out of the wall it stands a moment before it digs in again (R2b): the moment to hit it.
                boss.StateTicks = Ticks(attack.Shape == AttackShape.Orbit ? OrbitOpen : RepeatGap);
                return;
            }
            // A quicker phase rests less, but never so little that a spiral's later volleys go unfired, or that a sequence
            // (R4a) is still landing when the next comes.
            boss.StateTicks = Math.Max(Ticks(attack.Cooldown * Tempo(boss.Phase)), boss.VolleysLeft * Ticks(SpiralSeconds) + 1);
            if (attack.Shape == AttackShape.Order || attack.Shape == AttackShape.Bands || attack.Shape == AttackShape.Steps)
                boss.StateTicks = (int)Math.Max(boss.StateTicks, SequenceLeft(boss, Cause(boss, attack)) + Ticks(attack.Cooldown * Tempo(boss.Phase) * 0.5f));
            // The rest of its beats land first; what is left of its rest after that is the moment to hit it.
            if (attack.Shape == AttackShape.Beats) boss.StateTicks += (int)BeatsLeft(boss);
            else if (boss.Score != null) boss.StateTicks = Math.Max(boss.StateTicks, (int)BeatsLeft(boss) + Ticks(attack.Cooldown));
            // The two go round until the cord between them is gone, then stand spent (EB1).
            if (attack.Shape == AttackShape.Cord) boss.StateTicks = Math.Max(boss.StateTicks, Ticks(attack.Spread) + Ticks(attack.Cooldown));
            // Every crown of the mirror's falls before it goes on (EB5).
            if (attack.Shape == AttackShape.Crown) boss.StateTicks += (int)Math.Max(0, boss.CrownTick - Tick) + boss.CrownsLeft * Ticks(attack.Spread);
            // And every night of the dawn (EB5).
            if (attack.Shape == AttackShape.Dawn) boss.StateTicks += (int)Math.Max(0, boss.NightTick - Tick) + boss.NightsLeft * Ticks(attack.Spread + NightGap * (NightWaves - 1));
            // A rain rests once its last rock is down.
            if (boss.RainLeft > 0)
                boss.StateTicks = Math.Max(boss.StateTicks, (boss.RainLeft - 1) * RainGap(attack) + boss.RainTicks + Ticks(attack.Telegraph) + Ticks(attack.Cooldown * Tempo(boss.Phase) * 0.5f));
        }

        // ---- A rain of rocks (BossAttack.Rains, the vein eater's cave-in) ----

        static int RainGap(BossAttack attack) => Math.Max(1, Ticks(1 / attack.Speed));

        // While it winds up and rests, a rock round each fighter every RainGap: one in three right where they stand, the
        // rest scattered within spread of them, each marked its telegraph before it lands, on the arena's floor.
        void RainDown(Boss boss, List<Player> fighters)
        {
            var attack = boss.Attack;
            if (boss.RainLeft <= 0 || attack == null || !attack.Rains || !(boss.State == BossState.Telegraph || boss.State == BossState.Recover)) return;
            if (--boss.RainTicks > 0) return;
            boss.RainTicks = RainGap(attack);
            int drop = attack.Count - boss.RainLeft;
            boss.RainLeft--;
            int cause = Cause(boss, attack);
            float limit = Math.Max(0, FloorRadius(boss) - attack.Radius * 0.5f);
            for (int f = 0; f < fighters.Count; f++)
            {
                var fighter = fighters[f];
                var at = fighter.Position;
                if (drop % 3 != 0 && attack.Spread > 0)
                {
                    // Finisher review 2 (2026-11-29): the scattered rocks fall over a wide field round them (spread, two
                    // thirds of the arena), the field's rocks shared out among the fighters in turn, so the floor is as
                    // thick with them whoever is there and a snapshot still carries them; one that would fall past the
                    // floor is rolled again, a few times, so none pile up at the rim.
                    if (fighters.Count > 1 && (drop - drop / 3 - 1) % fighters.Count != f) continue;
                    var spot = at;
                    for (int tries = 0; tries < 4; tries++)
                    {
                        spot = at + Vec2.FromAngle(_random.NextFloat() * 2 * MathF.PI) * (MathF.Sqrt(_random.NextFloat()) * attack.Spread);
                        if (boss.Arena.Holds(spot, limit - boss.ArenaRadius)) break;
                    }
                    at = spot;
                }
                at = boss.Arena.Keep(at, boss.ArenaRadius - limit);
                AddHazard(boss, cause, HazardShape.Circle, at, boss.Facing, attack.Radius, 0, attack.Damage, Tick + Ticks(attack.Telegraph));
            }
        }

        // Seconds between a spiral's volleys.
        const float SpiralSeconds = 0.3f;

        // One ring of a spiral: projectiles evenly all the way round from the angle given.
        void Volley(Boss boss, BossAttack attack, float start)
        {
            for (int i = 0; i < attack.Count; i++)
            {
                var direction = Vec2.FromAngle(start + 2 * MathF.PI * i / attack.Count);
                _projectiles.Add(new Projectile(_nextId++, boss.Id, Cause(boss, attack), boss.Position + direction * boss.Definition.Radius,
                    direction * attack.Speed, attack.Radius, attack.Damage, Ticks(ProjectileSeconds)));
            }
        }

        // Evenly spaced projectiles: all the way round from a random start, or fanned out toward the target. A burrow or
        // leap flings rocks of the size given (its own radius is the circle's).
        void Burst(Boss boss, BossAttack attack, float rockRadius = 0)
        {
            bool fan = attack.Angle > 0 && attack.Angle < 360;
            float spread = (fan ? attack.Angle : 360) * MathF.PI / 180f;
            // All the way round starts where the wind-up settled (AimStep); the roll once made here is still drawn.
            if (!fan) _random.NextFloat();
            float start = fan ? boss.Facing.Angle - spread / 2 : AimAngle(boss.AimStep);
            int gaps = fan ? Math.Max(1, attack.Count - 1) : attack.Count;
            bool plumed = Plumed(boss);
            for (int i = 0; i < attack.Count; i++)
            {
                if (!fan && InGap(i, attack.Count, attack.Gaps)) continue;
                // White feathers fly faster between the black (EB10, boost white).
                bool white = attack.White && i % 2 == 1;
                var direction = Vec2.FromAngle(start + (fan && attack.Count == 1 ? spread / 2 : spread * i / gaps));
                _projectiles.Add(new Projectile(
                    _nextId++,
                    boss.Id,
                    Cause(boss, attack),
                    boss.Position + direction * boss.Definition.Radius,
                    direction * (attack.Speed * (white ? WhiteSpeed : 1)),
                    rockRadius > 0 ? rockRadius : attack.Radius,
                    rockRadius > 0 ? RockDamage(attack) : attack.Damage,
                    Ticks(ProjectileSeconds + (rockRadius > 0 || attack.Back <= 0 ? 0 : attack.Back * 2 + TurnPause)))
                {
                    // Out for back seconds, a pause, then home to the boss (boost back, the void lord's ring).
                    TurnTicks = rockRadius > 0 || attack.Back <= 0 ? 0 : Math.Max(1, Ticks(attack.Back)),
                    Look = white ? ShotLook.White : plumed ? ShotLook.Feather : ShotLook.Plain,
                });
            }
        }

        // What each rock a burrow or a leap flings hits for: a third of its blow, or its width's share (2026-11-29, the vein
        // eater's raid: rocks as hard as the rise, so where they fly next counts as much as where it comes up).
        public static int RockDamage(BossAttack attack) =>
            Math.Max(1, attack.Width > 0 ? (int)MathF.Round(attack.Damage * attack.Width) : attack.Damage / 3);

        // How far a remembered run may be put aside from its lane in a tick before it stops (World.Charge).
        const float LaneSlip = 0.02f;

        static bool KeepLane(Boss boss, Vec2 before, Vec2 step)
        {
            if (!boss.Attack.Recall || Vec2.Distance(boss.Position, before + step) <= LaneSlip) return false;
            boss.Position = before + boss.ChargeDirection * Math.Max(0, Vec2.Dot(boss.Position - before, boss.ChargeDirection));
            return true;
        }

        // A dash from where the boss stands, at the sheet's speed: where it is each tick until something stops it.
        List<Vec2> TrackOf(Boss boss)
        {
            var (at, facing) = (boss.Position, boss.Facing);
            var track = new List<Vec2> { at };
            var step = boss.ChargeDirection * (boss.Attack.Speed * TickSeconds);
            bool blocked = false;
            for (int left = Math.Max(1, boss.StateTicks); left > 0 && !blocked; left--)
            {
                var before = boss.Position;
                MoveBoss(boss, step);
                blocked = KeepLane(boss, before, step) || Vec2.Distance(before, boss.Position) < step.Length * 0.3f;
                track.Add(boss.Position);
            }
            (boss.Position, boss.Facing) = (at, facing);
            return track;
        }

        void Charge(Boss boss)
        {
            var attack = boss.Attack;
            var before = boss.Position;
            var step = boss.ChargeDirection * (attack.Speed * TickSeconds);
            MoveBoss(boss, step);
            boss.Facing = boss.ChargeDirection;
            Shed(boss, attack, Vec2.Distance(before, boss.Position));
            // A remembered run keeps to the lane it showed (2026-11-29, the person: "표시했던 길로"): where the rim or a
            // wall would turn it aside it stops there, rather than slide along the rim out of its lane.
            bool offLane = KeepLane(boss, before, step);

            foreach (var player in _players)
            {
                if (player.IsDead || boss.ChargeHits.Contains(player.Id)) continue;
                // A remembered run (boost recall) cuts its whole lane, swept from where it was to where it is.
                if (attack.Recall ? !InLane(player.Position, before, boss.Position, Math.Max(boss.Definition.Radius, attack.Width / 2) + PlayerRadius)
                    : Vec2.Distance(player.Position, boss.Position) > boss.Definition.Radius + PlayerRadius) continue;
                boss.ChargeHits.Add(player.Id);
                AfflictPlayer(player, boss.Id, HurtPlayer(player, boss.Id, attack.Damage, Cause(boss, attack)));
            }

            // Into a pillar of its own (R2): the pillar breaks, the boss stops there and stands stunned, its core bare.
            var pillar = PillarHit(boss);
            if (pillar != null)
            {
                _props.Remove(pillar);
                EndCharge(boss, attack, boss.ChargeFrom);
                _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 8));
                boss.ChargesLeft = 0;
                boss.State = BossState.Stun;
                boss.StateTicks = Ticks(StunSeconds);
                return;
            }
            // Into a crystal of its own (R4a): it shatters and the charge stops there.
            var crystal = PillarHit(boss) == null ? CrystalHit(boss) : null;
            if (crystal != null)
            {
                _props.Remove(crystal);
                _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 3, position: crystal.Position));
                EndCharge(boss, attack, boss.ChargeFrom);
                boss.ChargesLeft = 0;
                boss.State = BossState.Recover;
                boss.StateTicks = Ticks(attack.Cooldown * Tempo(boss.Phase));
                return;
            }
            bool blocked = offLane || Vec2.Distance(before, boss.Position) < step.Length * 0.3f;
            // Into a cryomancer's ice wall (얼음벽, W1 R4 뒤): the ice it ran into breaks and the charge stops there, no
            // run after it (World.BossControl.cs).
            if (blocked && BreakIce(boss)) boss.ChargesLeft = 0;
            if (--boss.StateTicks > 0 && !blocked) return;
            EndCharge(boss, attack, boss.ChargeFrom);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 6));
            // Another run at whoever is nearest now, wound up in less time.
            var fighters = Fighters(boss);
            if (boss.ChargesLeft > 0 && fighters.Count > 0)
            {
                boss.ChargesLeft--;
                var next = PickTarget(boss, AttackTarget.Nearest, fighters);
                boss.TargetId = next.Id;
                StartTelegraph(boss, next, fighters, again: true);
                return;
            }
            boss.State = BossState.Recover;
            boss.StateTicks = Ticks(attack.Cooldown * Tempo(boss.Phase));
            // What the run set off (BossBeats.cs) comes down before it moves on.
            if (attack.Shape == AttackShape.Charge && boss.Score != null) boss.StateTicks = Math.Max(boss.StateTicks, (int)BeatsLeft(boss) + Ticks(attack.Cooldown));
        }

        // Bosses stay in their arena so a fight cannot be dragged off through the caves.
        void MoveBoss(Boss boss, Vec2 delta)
        {
            var position = boss.Definition.Floats ? boss.Position + delta : Collision.Move(Map, boss.Position, boss.Definition.Radius, delta, monster: true);
            // Once its edge has come (R2), it keeps to the floor that is left, so no one has to follow it into the edge.
            position = KeepOnFloor(boss, position, boss.Definition.Radius);
            // The old king glides over what is gone of his hall, but not through what still stands (EB5).
            if (GroundGone(boss) && InDream(boss) && !OnStone(boss.Position + delta, boss.Definition.Radius)) position = KeepOnFloor(boss, boss.Position + delta, boss.Definition.Radius);
            if (boss.State != BossState.Charge) position = OutOfPillars(boss, position);
            if (delta.LengthSquared > 1e-8f) boss.Facing = delta.Normalized;
            boss.Position = position;
        }

        internal void DamageBoss(Boss boss, int source, int amount, bool critical, int cause = 0, SkillTag tags = SkillTag.None)
        {
            if (boss.State == BossState.Down) return;
            // The child it was takes no harm (EB5 N15).
            if (Soothes(boss, amount, tags, critical)) return;
            // Stunned (it ran into a pillar), its core is bare (R2b).
            if (boss.State == BossState.Stun) amount = (int)MathF.Round(amount * StunTakenShare);
            // The clock's heart is bared in its last phase (EB3).
            amount = HeartTakes(boss, amount);
            // Struck itself, its mirror images scatter (R4b).
            if (amount > 0) ScatterClones(boss);
            if (boss.Device?.Takes(ref amount) != true) boss.Health -= amount;
            // Which way from its middle the part lies that was met, for the number over it.
            _events.Add(new SimEvent(SimEventType.Hit, source, boss.Id, amount, critical, cause: cause, tags: tags,
                direction: boss.Device?.Told is Vec2 met ? (met - boss.Position).Normalized : Vec2.Zero));
            if (!boss.IsDead) Heat(boss, amount);
            if (boss.Definition.Swarms) boss.Frayed += amount;
            if (boss.IsDead)
            {
                Felt(boss.Definition, ElementTags);
                // One of a pair only goes down while the other stands (World.BossTwin.cs).
                if (boss.Twin != null)
                {
                    if (!TwinDown(boss)) FellTwins(boss);
                    return;
                }
                SettleFloater(boss);
                ClearAttacksFrom(boss);
                // Everyone in the fight has it in their bestiary.
                foreach (var fighter in Sharers(boss)) Record(fighter, RecordKind.Boss, boss.Definition.Id);
                DropFrom(boss);
                // Where it fell, for the host to send the fall to whoever could see it: the boss itself leaves the
                // snapshots at once (WorldHost).
                _events.Add(new SimEvent(SimEventType.Died, boss.Id, position: boss.Position));
                _events.Add(new SimEvent(SimEventType.BossDefeated, boss.Id));
                return;
            }

            if (boss.Twin != null)
            {
                TwinPhase(boss);
                return;
            }
            int phase = boss.Device?.PhaseNow ?? PhaseAt(boss, boss.Health * 100 / boss.MaxHealth);
            if (phase > boss.Phase) EnterPhase(boss, phase);
            boss.Device?.Struck(source);
        }

        static int PhaseAt(Boss boss, float percent)
        {
            int phase = 1;
            foreach (int threshold in boss.Definition.Thresholds)
            {
                if (percent <= threshold) phase++;
            }
            return phase;
        }

        // A new phase: roar, unhurt, then blast everyone standing too close. The roar's circle, or null without one.
        Hazard EnterPhase(Boss boss, int phase, bool told = true)
        {
            var definition = boss.Definition;
            boss.Phase = phase;
            boss.Attack = null;
            // A finisher broken off by the roar is over, and its groggy with it.
            Over(boss);
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.Cues = false;
            boss.Countered = false;
            boss.RainLeft = 0;
            SettleOldKing(boss);
            boss.OpensPhase = true;
            boss.InterludeNext = definition.Interlude != null && definition.Interlude.Phase == phase;
            ForgetApostle(boss);
            CalmDown(boss);
            RestartHeart(boss);
            EdgeComes(boss);
            PlaceProps(boss);
            boss.State = BossState.Roar;
            boss.StateTicks = Ticks(definition.Roar);
            if (told) _events.Add(new SimEvent(SimEventType.PhaseChanged, boss.Id, amount: phase));
            if (definition.RoarDamage > 0 && definition.RoarRadius > 0)
            {
                return AddHazard(boss, 0, HazardShape.Circle, DeviceOf(boss)?.RoarsAt ?? boss.Position, boss.Facing, definition.RoarRadius, 0, definition.RoarDamage, Tick + boss.StateTicks);
            }
            return null;
        }

        void ResetBoss(Boss boss)
        {
            boss = boss.Lead;
            ResetBody(boss);
            if (boss.Twin != null) ResetBody(boss.Twin);
            SetTriggers(boss);
            SettleLair(boss);
        }

        void ResetBody(Boss boss)
        {
            SettleFloater(boss);
            ClearAttacksFrom(boss);
            boss.Health = BossHealth(boss);
            boss.MaxHealth = BossHealth(boss);
            boss.Phase = 1;
            boss.Position = boss.Start;
            boss.WindUpTick = -1000;
            boss.Attack = null;
            boss.State = BossState.Dormant;
            boss.OpensPhase = false;
            boss.FinisherCast.Clear();
            boss.CageSpots.Clear();
            boss.FinisherOn = null;
            boss.FinisherNext = -1;
            boss.Dashed = 0;
            boss.RestsUntil = 0;
            boss.WasAt = boss.Start;
            boss.FinisherLanded = -1;
            boss.Breathing = false;
            boss.PlainLanded = -1;
            boss.RainLeft = 0;
            boss.TaughtTick = -1;
            boss.PillarTaughtTick = -1;
            boss.EatVein = 0;
            boss.EdgeTick = -1;
            boss.BeltWay = 1;
            boss.BeltFrom = 0;
            boss.ClockHour = 0;
            boss.ClockNext = 0;
            boss.RoamStep = 0;
            boss.CountedFor.Clear();
            boss.Fallen.Clear();
            CalmDown(boss);
            boss.Countered = false;
            boss.Cues = false;
            boss.InterludeNext = false;
            boss.ChargesToCome = 0;
            boss.RecallRuns.Clear();
            boss.Throwers.Clear();
            boss.HeraldTicks = 0;
            boss.SeepTicks = 0;
            ForgetApostle(boss);
        }

        void RemoveDefeatedBosses()
        {
            foreach (var boss in _bosses.Where(b => b.IsDead && !b.IsSecond).ToList())
            {
                SettleLair(boss);
                // Felled, it does not come back of itself: its place waits empty for a calling (BE5, World.BossCall).
                NoteFelled(boss);
                // One of the dawn needs no calling: it comes back by itself (World.BossEcho.cs).
                if (ComesAtDawn(boss.Definition)) LeaveTillDawn(boss);
                else LeaveForCallSpot(boss);
            }
        }

        void ClearAttacksFrom(Boss boss)
        {
            _hazards.RemoveAll(h => h.Source == boss.Id);
            _projectiles.RemoveAll(p => p.Source == boss.Id);
            _props.RemoveAll(p => p.Owner == boss.Id);
            boss.Heaps.Clear();
            boss.Frayed = boss.FrayTicks = 0;
            ForgetHoles(boss);
            boss.Device?.Drop();
            HealFloor(boss);
        }

        Hazard AddHazard(Boss boss, int cause, HazardShape shape, Vec2 position, Vec2 direction, float size, float width, int damage, long resolve)
        {
            var hazard = new Hazard(_nextId++, boss.Id, cause, shape, position, direction, size, width, damage, Tick, resolve);
            _hazards.Add(hazard);
            return hazard;
        }

        // For the tests: the cause its hazards carry for that attack of the boss.
        internal static int CauseOf(Boss boss, string attackId) => Cause(boss, boss.Definition.Attacks.Single(a => a.Id == attackId));

        static int Cause(Boss boss, BossAttack attack)
        {
            for (int i = 0; i < boss.Definition.Attacks.Count; i++)
            {
                if (boss.Definition.Attacks[i] == attack.Base) return i + 1;
            }
            return 0;
        }

        void UpdateHazards()
        {
            List<int> plucked = null;
            // Webs that lie over each other burst together: whoever stands in two of them is struck once.
            HashSet<int> burst = null;
            HashSet<(int, int)> grouped = null;
            List<Hazard> cooled = null;
            for (int i = _hazards.Count - 1; i >= 0; i--)
            {
                var hazard = _hazards[i];
                if (hazard.Lingers)
                {
                    if (Tick >= hazard.ResolveTick)
                    {
                        _hazards.RemoveAt(i);
                        if (hazard.Shape == HazardShape.Lava) (cooled ??= new List<Hazard>()).Add(hazard);
                    }
                    else Linger(hazard);
                    continue;
                }
                if (Tick < hazard.ResolveTick)
                {
                    // A wall on its way, a push out of a middle (R3); the rest as before.
                    // A marked circle follows its player until it locks (R4a).
                    if (hazard.Follows != 0) FollowMark(hazard);
                    if (hazard.Shape == HazardShape.Wave) WorkWave(hazard);
                    else if (hazard.Shape == HazardShape.Push) Pushes(hazard);
                    else if (hazard.Shape == HazardShape.Sweep) WorkSweep(hazard);
                    else Pending(hazard);
                    if (Tick < hazard.ResolveTick) continue;
                }
                _hazards.RemoveAt(i);
                // A drag that turns over: the other comes for the rest of the wind-up.
                if (hazard.FlipSpeed != 0) Flip(hazard);
                // A wall, or a line that turns, has struck on its way and is gone at its end.
                if (hazard.Shape == HazardShape.Wave || hazard.Shape == HazardShape.Sweep) continue;
                // A fallen ring of the star maze burns on (R4b).
                if (hazard.Shape == HazardShape.Maze) BurnMaze(hazard);
                LeavePool(hazard);
                LeaveMonsterPool(hazard);
                RotUnder(hazard);
                EatUnder(hazard);
                PlumeUnder(hazard);
                TintUnder(hazard);
                if (hazard.Beat != 0) FindBoss(hazard.Source)?.Device?.Land(hazard);
                if (hazard.Plucks != 0) (plucked ??= new List<int>()).Add(hazard.Plucks);
                if (hazard.Snuffs != 0) PutOut(hazard);
                if (hazard.Damage <= 0) continue;
                SplitSides(hazard);
                // Kept for its boss's rewind (R4b).
                KeepEcho(hazard);
                var hit = _players.Where(p => !p.IsDead && hazard.Contains(p.Position, PlayerRadius)).ToList();
                if (hazard.Plucks != 0)
                {
                    burst ??= new HashSet<int>();
                    hit.RemoveAll(p => !burst.Add(p.Id));
                }
                // Before a finisher's one blow is counted: who was up on a pillar has not had it yet (World.CaveWarden.cs).
                if (hazard.SparesLying) hit.RemoveAll(p => OnFallen(hazard.Source, p.Position));
                if (hazard.Group != 0)
                {
                    grouped ??= new HashSet<(int, int)>();
                    hit.RemoveAll(p => !grouped.Add((hazard.Group, p.Id)));
                }
                // A blast that spares cooled rock (AttackShape.Refuge).
                if (hazard.Spares) hit.RemoveAll(p => OnRock(hazard.Source, p.Position));
                if (hazard.Shades) hit.RemoveAll(p => Shaded(hazard.Source, hazard.Position, p.Position));
                if (hazard.LampReach > 0) SpareByLamps(hazard, hit);
                if (hazard.SparedOn != BossFloor.Clean) hit.RemoveAll(p => TintSpares(hazard, p.Position, p));
                if (hazard.CapsSpare) hit.RemoveAll(p => CapSpares(hazard, p.Position));
                else if (hazard.Shape == HazardShape.Blot) SpareOnCaps(hazard, hit);
                if (hazard.Fells) FellDummies(hazard);
                CutDummy(hazard);
                if (hazard.LightRadius > 0) hit.RemoveAll(p => hazard.Lights(p.Position));
                if (hazard.Sparing != 0) hit.RemoveAll(p => p.Id == hazard.Sparing);
                if (hazard.Once) hit.RemoveAll(p => hazard.Struck.Contains(p.Id));
                // A shared circle splits its damage among everyone in it; alone, one takes it all.
                int damage = hazard.Shape == HazardShape.Share ? (int)MathF.Ceiling(hazard.Damage / (float)Math.Max(1, hit.Count)) : hazard.Damage;
                foreach (var player in hit)
                {
                    if (hazard.Falloff != AttackWarning.Marked)
                        damage = Math.Max(1, (int)MathF.Round(hazard.Damage * FalloffShare(hazard.Falloff, Vec2.Distance(player.Position, hazard.Position), hazard.Size)));
                    // A mouth that swallows: the snap itself, then in (EB6 N17).
                    if (hazard.Swallows > 0)
                    {
                        if (FindBoss(hazard.Source) is Boss mouth && HurtPlayer(player, hazard.Source, Math.Max(1, (int)(damage * SnapShare)), hazard.Cause) > 0)
                            Swallow(mouth, player, hazard.Swallows, damage, hazard.Cause);
                        continue;
                    }
                    int dealt = HurtPlayer(player, hazard.Source, damage, hazard.Cause);
                    AfflictPlayer(player, hazard.Source, dealt);
                    Brand(player, hazard.Source, damage, dealt, hazard.Cause);
                    if (hazard.Once && dealt > 0) SpareTheRest(hazard, player);
                    Affect(player, hazard.Effect, hazard.EffectAmount, hazard.Position, hazard.Source, damage);
                }
                // Where it landed rides along, so a mark no one laid (an icicle, a vent's burst) still reaches those who can
                // see it (WorldHost's events).
                _events.Add(new SimEvent(SimEventType.Impact, hazard.Source, hazard.Id, (int)MathF.Ceiling(hazard.Size), position: hazard.Position));
            }
            // A plucked web bursts and is gone.
            if (plucked != null) _hazards.RemoveAll(h => h.Shape == HazardShape.Web && plucked.Contains(h.Id));
            // Lava whose time is up cools into rock (R2).
            if (cooled != null) foreach (var lava in cooled) Cool(lava);
        }

        // What a landed circle leaves behind (boss_attacks.csv pool): a web or a pool of venom the same size, for the
        // attack's linger. Too many at once and the oldest goes: the arena fills but never wholly, and with a star's
        // eight arms marked as well they still fit in a snapshot (WorldHost.MaxHazardsPerSnapshot).
        public const int MaxPools = 6;

        // A web snares whoever is in it; venom hurts whoever stands in it, every VenomSeconds from when it fell.
        void Linger(Hazard pool)
        {
            if (pool.Shape == HazardShape.Tether)
            {
                WorkThread(pool);
                return;
            }
            if (pool.Shape == HazardShape.Cord)
            {
                WorkCord(pool);
                return;
            }
            if (pool.IsGround)
            {
                LingerGround(pool);
                return;
            }
            if (pool.Shape != HazardShape.Web && pool.Shape != HazardShape.Venom)
            {
                LingerMonsterPool(pool);
                return;
            }
            bool bites = pool.Shape == HazardShape.Venom && Tick > pool.StartTick && (Tick - pool.StartTick) % Ticks(VenomSeconds) == 0;
            if (pool.Shape != HazardShape.Web && !bites) return;
            foreach (var player in _players)
            {
                if (player.IsDead || !pool.Contains(player.Position, PlayerRadius)) continue;
                if (pool.Shape == HazardShape.Web) player.Afflictions.SnareTicks = Math.Max(player.Afflictions.SnareTicks, Ticks(SnareSeconds));
                else HurtPlayer(player, pool.Source, pool.Damage, pool.Cause, ground: true);
            }
        }

        void UpdateProjectiles()
        {
            // A player's projectile can fell a boss, which takes the boss's projectiles with it, so this goes
            // through a copy of the list.
            var flying = _projectiles.ToArray();
            for (int i = flying.Length - 1; i >= 0; i--)
            {
                var projectile = flying[i];
                if (!_projectiles.Contains(projectile)) continue;
                if (projectile.Shield != null)
                {
                    if (FlyShield(projectile)) _projectiles.Remove(projectile);
                    continue;
                }
                // A feather stuck in the ground (EB10, N31) only waits its time.
                if (projectile.Stuck)
                {
                    if (--projectile.RemainingTicks <= 0) _projectiles.Remove(projectile);
                    continue;
                }
                Steer(projectile);
                var from = projectile.Position;
                projectile.Position += projectile.Velocity * TickSeconds;
                // A warden's wall and 반사막 (World.Ward.cs).
                if (WardStops(projectile, from))
                {
                    _projectiles.Remove(projectile);
                    continue;
                }
                // A gunner's cover stops a monster's shot; a gunner's own shot sets off their keg (World.Barriers.cs, World.Gunner.cs).
                if (BarrierStops(projectile, from) || ScreenStops(projectile, from))
                {
                    _projectiles.Remove(projectile);
                    continue;
                }
                SetOffKegs(projectile, from);
                // A monster's shot may come off the wall or turn back there (World.MonsterAttacks.cs).
                bool wall = Collision.Overlaps(Map, projectile.Position, projectile.Radius * 0.5f);
                // Crystal turns any shot, a player's too (World.CrystalLake.cs, B3b).
                if (wall && IceBetween(projectile.Position, projectile.Radius * 0.5f)) wall = false;
                // The void between a devourer's isles stops nothing that flies (EB6 N18).
                if (wall && OverVoid(projectile.Position)) wall = false;
                if (wall && Glance(projectile)) wall = false;
                if (wall && !projectile.Friendly && Rebound(projectile))
                {
                    wall = false;
                    Refract(projectile);
                }
                // A crystal tortoise's shell turns a player's shot back at them.
                if (projectile.Friendly && ReflectOff(projectile))
                {
                    _projectiles.Remove(projectile);
                    continue;
                }
                bool ended = --projectile.RemainingTicks <= 0 || wall || ComesBack(projectile) || Blocked(projectile);
                bool gone = projectile.Friendly ? FlyFriendly(projectile, ended) : ended && !Stick(projectile) || !projectile.Stuck && StrikePlayer(projectile);
                if (gone) _projectiles.Remove(projectile);
            }
        }

        // A boss's projectile stops at the first player it touches.
        bool StrikePlayer(Projectile projectile)
        {
            // A returning shot goes on through, striking each player once on the way out and once on the way back.
            bool returns = projectile.TurnTicks != 0;
            var victim = _players.FirstOrDefault(p => !p.IsDead && Vec2.Distance(p.Position, projectile.Position) <= projectile.Radius + PlayerRadius
                && !(returns && projectile.Pierced.Contains(p.Id)));
            if (victim == null) return false;
            // It flies on through a rolling player (World.Roll.cs).
            if (Dodges(victim, projectile.Source)) return false;
            AfflictPlayer(victim, projectile.Source, HurtPlayer(victim, projectile.Source, projectile.Damage, projectile.Cause));
            Affect(victim, projectile.Effect, projectile.EffectAmount, projectile.Position - projectile.Velocity * TickSeconds, projectile.Source, projectile.Damage);
            if (!returns) return true;
            projectile.Pierced.Add(victim.Id);
            return false;
        }
    }
}
