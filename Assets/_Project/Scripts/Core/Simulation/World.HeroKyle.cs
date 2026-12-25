using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Which way someone mostly rolls, as a boss that reads it sees them: toward it, away from it, or to its left or right.
    public enum RollHabit : byte
    {
        None,
        Toward,
        Away,
        Left,
        Right,
    }

    // ---- Hero Kyle (EB2, Docs/BossRework.md 4.3), each a rule any boss may use:
    //  - habits (BeatFrom.Habit, BeatAim.Habit): of the last HabitRolls rolls of the one it is after, the way most of
    //    them went. A light at its blade's tip tells it (Boss.Habit), and its cuts fall there first. One who has not
    //    rolled yet is taken to step back.
    //  - flash (AttackShape.Flash, "용사의 일섬"): from the rim across from its target one broad stroke over the whole
    //    arena; behind a dummy (PropKind.Pillar) one is safe, and every dummy it crosses is cut down with it;
    //  - rewind by one that reads habits: the ways its fighters rolled are cut open again, the newest first;
    //  - counter with an attack <id>_answer: struck in its stance, it breaks off into that attack at whoever struck. ----
    public sealed partial class World
    {
        // How far past the arena's edge its strokes run each way.
        const float StrokeMargin = 3;
        // The rolls a habit is read from.
        public const int HabitRolls = 3;
        // Along or across the way to the boss: within an eighth of a turn.
        const float HabitCone = 0.7071f;
        // The ways rolled that a rewind cuts open again: the most of them, and how long and wide each cut is.
        const int MostWays = 4;
        const float WayLength = 14, WayWidth = 2, WayGap = 0.35f;

        // Every fighter's rolls while a boss that reads them fights: where from and where to.
        readonly List<(int Player, Vec2 From, Vec2 To, long Tick)> _ways = new List<(int, Vec2, Vec2, long)>();

        Boss ReaderOf(Player player) =>
            _bosses.Where(b => !b.IsDead && b.Definition.ReadsHabits && Vec2.Distance(b.Home, player.Position) <= b.ArenaRadius + 1)
                .OrderBy(b => Vec2.Distance(b.Position, player.Position)).FirstOrDefault();

        void ReadRoll(Player player)
        {
            player.RolledFrom = player.Position;
            if (!(ReaderOf(player) is Boss boss)) return;
            player.ReadTick = Tick;
            player.Habits.Add(WayOf(boss.Position - player.Position, player.RollDirection));
            if (player.Habits.Count > HabitRolls) player.Habits.RemoveAt(0);
        }

        static RollHabit WayOf(Vec2 toBoss, Vec2 roll)
        {
            var toward = toBoss.LengthSquared > 1e-4f ? toBoss.Normalized : new Vec2(0, 1);
            float along = Vec2.Dot(toward, roll);
            if (along >= HabitCone) return RollHabit.Toward;
            if (along <= -HabitCone) return RollHabit.Away;
            return Vec2.Dot(new Vec2(-toward.Y, toward.X), roll) > 0 ? RollHabit.Left : RollHabit.Right;
        }

        void KeepRolledWay(Player player)
        {
            if (ReaderOf(player) == null) return;
            _ways.RemoveAll(w => Tick - w.Tick > Ticks(EchoSeconds));
            if (Vec2.Distance(player.RolledFrom, player.RolledTo) > 0.5f) _ways.Add((player.Id, player.RolledFrom, player.RolledTo, Tick));
        }

        // The way most of the last rolls went, the newest of equals; back, before any.
        public static RollHabit HabitOf(Player player)
        {
            if (player == null) return RollHabit.None;
            var rolls = player.Habits;
            var most = RollHabit.Away;
            int count = 0;
            for (int i = rolls.Count - 1; i >= 0; i--)
            {
                int same = rolls.Count(r => r == rolls[i]);
                if (same <= count) continue;
                count = same;
                most = rolls[i];
            }
            return most;
        }

        // Which way that is on the ground, from where the player stands.
        static Vec2 HabitWay(Boss boss, Player target)
        {
            var toward = boss.Position - target.Position;
            toward = toward.LengthSquared > 1e-4f ? toward.Normalized : boss.Facing * -1;
            return HabitOf(target) switch
            {
                RollHabit.Toward => toward,
                RollHabit.Left => new Vec2(-toward.Y, toward.X),
                RollHabit.Right => new Vec2(toward.Y, -toward.X),
                _ => toward * -1,
            };
        }

        Vec2 HabitSpot(Boss boss, Player target) => KeepOnFloor(boss, target.Position + HabitWay(boss, target) * RollDistance, PlayerRadius);

        float HabitAim(Boss boss, Player target, BeatFrom from)
        {
            var way = HabitWay(boss, target);
            if (from != BeatFrom.Boss) return way.Angle;
            var to = target.Position + way * RollDistance - boss.Position;
            return (to.LengthSquared > 1e-4f ? to : boss.Facing).Angle;
        }

        // Where its fighters rolled in the last spread seconds, cut open again: each way the length of a stroke.
        void LayRolledWays(Boss boss, BossAttack attack, long resolve, int cause)
        {
            var ways = _ways.Where(w => Tick - w.Tick <= Ticks(attack.Spread) && Vec2.Distance(w.To, boss.Home) <= boss.ArenaRadius + 1).OrderByDescending(w => w.Tick).Take(MostWays).ToList();
            for (int i = 0; i < ways.Count; i++)
            {
                var along = (ways[i].To - ways[i].From).Normalized;
                var cut = AddHazard(boss, cause, HazardShape.Line, (ways[i].From + ways[i].To) * 0.5f - along * (WayLength / 2), along, WayLength, WayWidth,
                    Math.Max(1, (int)MathF.Round(attack.Damage * EchoShare)), resolve + Ticks(WayGap) * i);
                cut.Echo = true;
                cut.Order = i + 1;
            }
        }

        // Struck in its stance, one with an answer of its own breaks off into it at whoever struck.
        bool AnswerInBeats(Boss boss, BossAttack stance, Player striker)
        {
            var answer = boss.Definition.Attacks.FirstOrDefault(a => a.Id == stance.Id + "_answer");
            if (answer == null) return false;
            var fighters = Fighters(boss);
            if (fighters.All(p => p.Id != striker.Id)) return true;
            int cause = Cause(boss, stance);
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Cause == cause && Tick < h.ResolveTick);
            boss.Score = null;
            boss.TargetId = striker.Id;
            boss.Attack = answer.ForPhase(boss.Phase);
            StartTelegraph(boss, striker, fighters);
            boss.Countered = true;
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueCounter, direction: boss.Facing));
            return true;
        }

        void LayFlash(Boss boss, BossAttack attack, Vec2 facing, long resolve, int cause)
        {
            var stroke = AddHazard(boss, cause, HazardShape.Line, boss.Position - facing * StrokeMargin, facing, boss.ArenaRadius * 2 + StrokeMargin * 2, attack.Width, attack.Damage, resolve);
            stroke.Shades = true;
            stroke.Fells = true;
            // With beats after it, all of it is one finisher: it strikes a player once.
            if (boss.Score != null)
            {
                stroke.Once = true;
                stroke.Group = boss.Score.Group = boss.Score.Group == 0 ? stroke.Id : boss.Score.Group;
            }
            foreach (var dummy in PropsOf(boss, PropKind.Pillar).ToList())
            {
                if (!stroke.Contains(dummy.Position, 0) || !(ShadeOf(dummy.Position, stroke.Position) is Vec2 away)) continue;
                AddHazard(boss, cause, HazardShape.Cone, dummy.Position, away, ShadeLength, ShadeAngle, 0, resolve).Safe = true;
            }
        }

        // Nothing standing in the stroke's way: two dummies rise in it, either side of where its target stands.
        void ShelterFromFlash(Boss boss, BossAttack attack, Player target, long resolve)
        {
            float half = attack.Width / 2;
            var across = new Vec2(-boss.Facing.Y, boss.Facing.X);
            foreach (var dummy in PropsOf(boss, PropKind.Pillar))
                if (dummy.Until >= 0 && dummy.Until < resolve + ShelterLinger) dummy.Until = resolve + ShelterLinger;
            bool InWay(Vec2 at)
            {
                var off = at - boss.Position;
                return Vec2.Dot(off, boss.Facing) > 1.5f && Math.Abs(Vec2.Dot(off, across)) < half;
            }
            if (PropsOf(boss, PropKind.Pillar).Any(p => InWay(p.Position))) return;
            for (int side = -1; side <= 1; side += 2)
            {
                var at = KeepOnFloor(boss, target.Position + across * (side * Math.Min(half - 0.5f, 3)), PropRadius(PropKind.Pillar) + 0.3f);
                RaisePillar(boss, at, attack.Telegraph + 6);
            }
        }

        // The stroke has landed: every dummy in its way is cut in two.
        void FellDummies(Hazard stroke)
        {
            foreach (var dummy in _props.Where(p => p.Owner == stroke.Source && p.Kind == PropKind.Pillar && stroke.Contains(p.Position, 0)).ToList())
            {
                _props.Remove(dummy);
                _events.Add(new SimEvent(SimEventType.Impact, stroke.Source, amount: 3, position: dummy.Position));
            }
        }

        // Struck by one cut, its player is spared the rest of the same casting.
        void SpareTheRest(Hazard cut, Player player)
        {
            // This one is off the floor already, and whom it struck is asked of it yet (World.Ultimate.cs).
            cut.Struck.Add(player.Id);
            foreach (var other in _hazards)
                if (other.Group == cut.Group && other.Once) other.Struck.Add(player.Id);
            // Nor by the beats of it still to be shown (World.BossBeats.cs).
            if (FindBoss(cut.Source)?.Score is BeatScore score && score.Group == cut.Group) score.Struck.Add(player.Id);
            // What a pair lays together is one finisher.
            if (FindBoss(cut.Source)?.Twin?.Score is BeatScore others && others.Group == cut.Group) others.Struck.Add(player.Id);
            if (cut.Night) FindBoss(cut.Source)?.NightStruck.Add(player.Id);
        }

        // Where a coming casting leaves one safe (the old demon king's lamps), for the bots: null with none on its way.
        public Vec2? EyeOfCuts() => _hazards.FirstOrDefault(h => h.Safe && h.Group != 0)?.Position;
    }
}
