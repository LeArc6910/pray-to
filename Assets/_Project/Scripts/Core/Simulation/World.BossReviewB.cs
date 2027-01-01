using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- Finisher review B (2026-11-29, Docs/FinisherReview.md, Docs/BossFinishers.md 9): Shigure's remembered lotus
    // flashes (boost recall), the crown wraith's heralds and their procession of lances (boost heralds) and its flooded
    // storm brand (boost flood). ----
    public sealed partial class World
    {
        // Recall: how far either side of where its target stood each lane may pass (so the lanes do not all cross on
        // one spot), and what share of a slot of its telegraph each shown lane stays marked.
        public const float RecallScatter = 2.5f;
        const float RecallMarked = 0.85f;
        // Heralds: how often one more forms, what share of the boss's health one takes to break, how near a player or
        // the boss it does not form, and the most standing with many players.
        public const float HeraldEvery = 5;
        public const float HeraldShare = 0.02f / HealthGrown;
        const float HeraldRoom = 2.5f;
        public const int MostHeralds = 5;
        // Procession: seconds between two throws, how long each lance is marked, and what a herald's lance hits for of
        // the boss's own.
        public const float ThrowGap = 0.4f;
        public const float ThrowSeconds = 0.8f;
        public const float HeraldLanceShare = 0.6f;
        // Flood: the most puddles a boss may have at once, how long a flood's puddles stand past its blow, and how far
        // apart two may lie at least (of a puddle's width: below one they touch, so lightning runs between them).
        public const int MostPuddles = 12;
        public const float FloodLinger = 4;
        const float FloodApart = 0.6f;
        // Finisher review 2 (2026-11-29): a bolt of a flood that falls in a puddle, and every puddle it lights, bursts
        // this many times as wide; and lightning runs on between two puddles this many times as far as touching.
        // Finisher review 3 (2026-11-29): the brand's bolts are twice as wide in the sheet (2.8) and that is final, in
        // water or not (FloodGrow 1); the puddles they light flash FloodFlash times as wide (1.5 → 1.2), the lightning
        // runs on between puddles FloodReach times as far as touching, and a flooding boss's puddles are FloodPuddle
        // times World.PuddleRadius. Measured so a fifth of the floor stays dry on average, an eighth at least
        // (FinisherReview3Tests.TheWiderFloodStillLeavesDryFloor).
        public const float FloodGrow = 1f;
        public const float FloodFlash = 1.2f;
        public const float FloodReach = 1.5f;
        public const float FloodPuddle = 1.5f;

        // How wide the boss's puddles lie: wider for one whose lightning floods (the crown wraith's storm brand).
        public static float PuddleRadiusOf(BossDefinition definition) =>
            definition.Attacks.Any(a => Enumerable.Range(1, definition.PhaseCount).Any(p => a.InPhase(p) && a.ForPhase(p).Flood > 0))
                ? PuddleRadius * FloodPuddle : PuddleRadius;

        // ---- Recall (Shigure's lotus flashes) ----

        // The first wind-up plans every run, aimed through a spot near the target: the first from the rim across from where
        // it stands, each later one from the side the run before came out at, World.RimTurn further round, unmarked. So
        // one that runs (BossDevice.Runs) need only follow the rim to it.
        void PlanRecall(Boss boss, Player target, bool again)
        {
            var attack = boss.Attack;
            if (!again)
            {
                boss.RecallRuns.Clear();
                boss.RecallShown = 0;
                boss.ThrowFrom = Tick;
                var toward = target.Position - boss.Home;
                var way = toward.Length > 0.5f ? toward.Normalized : boss.Facing;
                float reach = Math.Max(0, FloorRadius(boss) - boss.Definition.Radius - 0.2f);
                var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8000 + (ulong)boss.Id);
                int runs = Math.Max(1, attack.Count);
                for (int run = 0; run < runs; run++)
                {
                    float turn = (run * RimTurn + (run % 2 == 1 ? 180 : 0)) * MathF.PI / 180f;
                    var from = Collision.Resolve(Map, boss.Arena.Out(Vec2.FromAngle(way.Angle + MathF.PI + turn), reach), boss.Definition.Radius);
                    var line = target.Position - from;
                    var side = line.LengthSquared > 1e-6f ? new Vec2(-line.Normalized.Y, line.Normalized.X) : new Vec2(0, 1);
                    var through = target.Position + side * ((roll.NextFloat() * 2 - 1) * RecallScatter);
                    var aim = through - from;
                    boss.RecallRuns.Add((from, aim.LengthSquared > 1e-6f ? aim.Normalized : way));
                }
            }
            int at = again ? Math.Clamp(attack.Count - 1 - boss.ChargesLeft, 0, boss.RecallRuns.Count - 1) : 0;
            if (boss.RecallRuns.Count == 0) return;
            var (start, heading) = boss.RecallRuns[at];
            if (boss.Device?.Runs(start, again) != true)
            {
                boss.Position = start;
                boss.LastPosition = start;
            }
            boss.Facing = heading;
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueBehind, direction: heading));
            if (!again) ShowRecall(boss);
            // Nothing is laid for a run that comes unmarked, so its beats are begun here: each run takes up the ones before.
            if (attack.Beats.Count > 0) BeginBeats(boss, attack);
        }

        // Through its first wind-up, the planned lanes one after another, each alone and harmless, in slots of its
        // telegraph (count of them and half a slot to set off).
        void ShowRecall(Boss boss)
        {
            var attack = boss.Attack;
            if (boss.RecallShown >= boss.RecallRuns.Count) return;
            float slot = Ticks(attack.Telegraph) / (boss.RecallRuns.Count + 0.5f);
            if (Tick - boss.ThrowFrom < boss.RecallShown * slot) return;
            var (from, way) = boss.RecallRuns[boss.RecallShown++];
            AddHazard(boss, Cause(boss, attack), HazardShape.Line, from, way, attack.Length, attack.Width, 0, Tick + Math.Max(1, (int)(slot * RecallMarked)));
        }

        // Whether a spot is within reach of the way swept from a to b.
        static bool InLane(Vec2 at, Vec2 a, Vec2 b, float reach)
        {
            var ab = b - a;
            float t = ab.LengthSquared > 1e-8f ? Math.Clamp(Vec2.Dot(at - a, ab) / ab.LengthSquared, 0, 1) : 0;
            return Vec2.Distance(at, a + ab * t) <= reach;
        }

        // ---- Heralds and their procession (the crown wraith's) ----

        IEnumerable<BossProp> HeraldsOf(Boss boss) => _props.Where(p => p.Owner == boss.Id && p.Herald);

        // The attack that keeps the boss's heralds in its phase, if any.
        static BossAttack HeraldAttack(Boss boss) =>
            boss.Definition.Attacks.Where(a => boss.Uses(a)).Select(a => a.ForPhase(boss.Phase)).FirstOrDefault(a => a.Heralds > 0);

        // Every tick of a fight: in a phase of its procession, one more herald forms every HeraldEvery seconds while it
        // has fewer than the boost's heralds (one more for each player past the first, up to MostHeralds), somewhere on
        // the floor away from everyone. They stand until broken (or the fight ends); breaking one gives nothing.
        void KeepHeralds(Boss boss, List<Player> fighters)
        {
            var attack = HeraldAttack(boss);
            if (attack == null || boss.State == BossState.Enter || boss.State == BossState.Interlude) return;
            int most = Math.Min(MostHeralds, attack.Heralds + Math.Max(0, fighters.Count - 1));
            if (HeraldsOf(boss).Count() >= most)
            {
                boss.HeraldTicks = Ticks(HeraldEvery);
                return;
            }
            if (boss.HeraldTicks == 0) boss.HeraldTicks = Ticks(HeraldEvery);
            if (--boss.HeraldTicks > 0) return;
            boss.HeraldTicks = Ticks(HeraldEvery);
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8100 + (ulong)boss.Id);
            float floor = FloorRadius(boss);
            float radius = boss.Definition.Radius;
            for (int tries = 0; tries < 12; tries++)
            {
                float reach = floor * (0.3f + 0.5f * roll.NextFloat());
                var spot = LandingFor(boss, boss.Arena.Out(Vec2.FromAngle(roll.NextFloat() * 2 * MathF.PI), reach));
                if (Vec2.Distance(spot, boss.Position) < HeraldRoom + radius || fighters.Any(p => Vec2.Distance(p.Position, spot) < HeraldRoom)
                    || _props.Any(p => p.Owner == boss.Id && Vec2.Distance(p.Position, spot) < p.Radius + radius)) continue;
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Clone, spot, radius, Math.Max(1, boss.MaxHealth * HeraldShare)) { Herald = true });
                _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueClones, direction: boss.Facing));
                return;
            }
        }

        // For the playtests: n heralds stand round the arena now (or none), as many as it may have.
        internal bool ForceHeralds(Boss boss, int count)
        {
            if (boss.IsDead || boss.State == BossState.Dormant) return false;
            _props.RemoveAll(p => p.Owner == boss.Id && p.Herald);
            float turn = new GameRandom(_forageSeed + (ulong)Tick, stream: 8300 + (ulong)boss.Id).NextFloat() * 2 * MathF.PI;
            float reach = FloorRadius(boss) * CloneReach;
            for (int i = 0; i < Math.Clamp(count, 0, MostHeralds); i++)
            {
                var spot = LandingFor(boss, boss.Arena.Out(Vec2.FromAngle(turn + i * 2 * MathF.PI / Math.Max(1, count)), reach));
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Clone, spot, boss.Definition.Radius, Math.Max(1, boss.MaxHealth * HeraldShare)) { Herald = true });
            }
            boss.HeraldTicks = Ticks(HeraldEvery);
            if (count > 0) _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueClones, direction: boss.Facing));
            return true;
        }

        // Its procession begins: the boss and then each herald standing, by id, will throw in turn.
        void BeginProcession(Boss boss, List<Player> fighters)
        {
            boss.Throwers.Clear();
            // A beaten one is written in its sheet: the crown goes among them (World.CrownWraith.cs).
            if (boss.Attack.Shape == AttackShape.Beats)
            {
                BeginBeats(boss, boss.Attack);
                WorkBeats(boss, fighters);
                return;
            }
            boss.Throwers.Add(0);
            boss.Throwers.AddRange(HeraldsOf(boss).OrderBy(p => p.Id).Select(p => p.Id));
            boss.ThrowsMade = 0;
            boss.ThrowFrom = Tick;
            Throw(boss, fighters);
        }

        // Through its wind-up, a lance every ThrowGap: from the boss or a herald still standing, at where its player
        // stands now (the players in turn), marked ThrowSeconds. The boss's hits as the sheet says, a herald's a share.
        void Throw(Boss boss, List<Player> fighters)
        {
            var attack = boss.Attack;
            while (boss.ThrowsMade < boss.Throwers.Count && Tick - boss.ThrowFrom >= (int)MathF.Round(ThrowGap * TicksPerSecond * boss.ThrowsMade))
            {
                int who = boss.Throwers[boss.ThrowsMade];
                int turn = boss.ThrowsMade++;
                var herald = who == 0 ? null : HeraldsOf(boss).FirstOrDefault(p => p.Id == who);
                if (who != 0 && herald == null) continue;
                if (fighters.Count == 0) return;
                var from = herald?.Position ?? boss.Position;
                var aimed = fighters.OrderBy(p => p.Id).ElementAt(turn % fighters.Count);
                var aim = aimed.Position - from;
                var way = aim.LengthSquared > 1e-6f ? aim.Normalized : boss.Facing;
                if (herald == null) boss.Facing = way;
                int damage = herald == null ? attack.Damage : Math.Max(1, (int)MathF.Round(attack.Damage * HeraldLanceShare));
                AddHazard(boss, Cause(boss, attack), HazardShape.Line, from, way, attack.Length, attack.Width, damage, Tick + Ticks(ThrowSeconds));
            }
        }

        // ---- Flood (the crown wraith's storm brand) ----

        // As it is named, flood puddles spill over the floor, scattered but each near enough another to touch now and
        // then, standing through its blow and FloodLinger after (the boss's own puddles stay as they were).
        void Flood(Boss boss, BossAttack attack)
        {
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8200 + (ulong)boss.Id);
            long until = Tick + Ticks(AnnounceSeconds + attack.Telegraph + FloodLinger);
            int raised = 0;
            for (int tries = 0; tries < attack.Flood * 30 && raised < attack.Flood; tries++)
                if (Spill(boss, roll, until)) raised++;
        }

        // A puddle of the boss's somewhere on its floor, clear of its body and not on top of another; past MostPuddles
        // the oldest dries first (finisher review 3). False if the spot rolled would not do.
        bool Spill(Boss boss, GameRandom roll, long until)
        {
            float radius = PuddleRadiusOf(boss.Definition);
            float reach = Math.Max(0, FloorRadius(boss) - radius) * MathF.Sqrt(roll.NextFloat());
            var spot = boss.Arena.Out(Vec2.FromAngle(roll.NextFloat() * 2 * MathF.PI), reach);
            if (Vec2.Distance(spot, boss.Position) < boss.Definition.Radius + radius
                || PropsOf(boss, PropKind.Puddle).Any(p => Vec2.Distance(p.Position, spot) < (p.Radius + radius) * FloodApart)) return false;
            while (PropsOf(boss, PropKind.Puddle).Count() >= MostPuddles)
                _props.Remove(PropsOf(boss, PropKind.Puddle).First());
            _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Puddle, spot, radius, 0, until));
            return true;
        }

        // ---- Seeping puddles and the brand's bolts in them (finisher review 3, 2026-11-29) ----

        // How many of its puddles a flood's bolts also fall in, chosen at random each brand.
        public const int FloodBolts = 5;

        // The attack that keeps the boss's puddles seeping in its phase, if any.
        static BossAttack SeepAttack(Boss boss) =>
            boss.Definition.Attacks.Where(a => boss.Uses(a)).Select(a => a.ForPhase(boss.Phase)).FirstOrDefault(a => a.Seep > 0);

        // Every tick of a fight: in a phase of a boost seep, one more puddle seeps up every seep seconds and stands for
        // the phase (or until MostPuddles newer ones push it out). A breath of water marks it (the screen's splash).
        void Seep(Boss boss, List<Player> fighters)
        {
            var attack = SeepAttack(boss);
            if (attack == null || boss.State == BossState.Enter || boss.State == BossState.Interlude) return;
            if (boss.SeepTicks == 0) boss.SeepTicks = Ticks(attack.Seep);
            if (--boss.SeepTicks > 0) return;
            boss.SeepTicks = Ticks(attack.Seep);
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8400 + (ulong)boss.Id);
            for (int tries = 0; tries < 30; tries++)
                if (Spill(boss, roll, -1)) return;
        }

        // As a flood's telegraph is laid: besides its marks on the players, a bolt on FloodBolts of its puddles at
        // random (as many as there are), each as wide as its blast; Conduct then bursts them wider and runs them on.
        void BoltPuddles(Boss boss, BossAttack attack, long resolve, int cause)
        {
            var puddles = PropsOf(boss, PropKind.Puddle).ToList();
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8500 + (ulong)boss.Id);
            for (int i = 0; i < FloodBolts && puddles.Count > 0; i++)
            {
                var puddle = puddles[roll.Next(puddles.Count)];
                puddles.Remove(puddle);
                AddHazard(boss, cause, HazardShape.Circle, puddle.Position, boss.Facing, attack.Radius, 0, attack.Damage, resolve);
            }
        }

        // For the playtests: n puddles of the boss's spill now (finisher review 3), as they would seep.
        internal bool ForcePuddles(Boss boss, int count)
        {
            if (boss.IsDead || boss.State == BossState.Dormant) return false;
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8600 + (ulong)boss.Id);
            for (int tries = 0, raised = 0; tries < count * 30 && raised < count; tries++)
                if (Spill(boss, roll, -1)) raised++;
            return true;
        }
    }
}
