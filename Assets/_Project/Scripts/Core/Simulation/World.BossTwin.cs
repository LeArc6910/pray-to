using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A pair of bosses (EB1, Docs/Bosses.md 쌍둥이 보스): two bodies, each with its own health and its own attacks
    // (bosses.csv twin), that are one fight. They are placed, woken, set back and felled together; their phases go by
    // their health added up; a body whose health runs out only goes down (BossState.Down) and rises again unless the
    // other goes down before it does; and what both have a row for (BossAttack.Joint) the first chooses and both lay
    // at once. The first (Boss.Lead) speaks for the two: the record, the drops, the lair and the fighters are its.
    public sealed partial class World
    {
        // How long a body lies before it rises: with company, and longer for one alone, who has to run between the two.
        public const float TwinDownSeconds = 8;
        public const float TwinDownSecondsAlone = 12;
        // The share of its health it rises with, and the moment it takes to get up.
        public const float RiseShare = 0.3f;
        const float RiseSeconds = 1;
        // A body starts no telegraph sooner than this after the other's began, so two are never to be read at once.
        public const float TwinBeat = 0.7f;
        // The second half of a pair's halves lands this long after the first: the time to cross over.
        public const float HalfGap = 1.2f;
        // They keep this far apart as they walk.
        const float TwinApart = 2.4f;
        // Where they stand asleep, side by side before their gate: this far from the middle line, this far up the ground.
        public const float GateStand = 1.3f;
        public const float GateDepth = 0.55f;
        // For a finisher they glide to the middle, back to back, this fast (World.BossTwin.Glass.cs).
        const float GlideSpeed = 12;
        // The cord between them hurts for this share of its first strike, no more often than this for any one.
        const float CordShare = 0.6f;
        public const float CordBite = 0.8f;
        const float CordDodge = 0.25f;

        // The Cue's Amount as a body falls, rises, and as the two change places (their other cues: World.Boss.cs,
        // World.BossOrder.cs, World.BossMirror.cs).
        public const int CueFall = 7;
        public const int CueRise = 8;
        public const int CueSwap = 9;

        static bool Standing(Boss boss) => boss != null && !boss.IsDead && boss.State != BossState.Down && boss.State != BossState.Dormant;

        void PlaceTwin(Boss boss)
        {
            var definition = boss.Definition;
            if (definition.Twin == null || definition.IsSecond) return;
            var twin = new Boss(_nextId++, definition.Twin, boss.Arena) { IsSecond = true, Twin = boss, Awakening = boss.Awakening };
            Awaken(twin);
            twin.Health = twin.MaxHealth = BossHealth(twin);
            boss.Twin = twin;
            float up = boss.Arena.Reach(new Vec2(0, 1)) * GateDepth;
            boss.Position = boss.Start = boss.Home + new Vec2(-GateStand, up);
            twin.Position = twin.Start = boss.Home + new Vec2(GateStand, up);
            _bossIds.Add(twin.Id);
            _bosses.Add(twin);
        }

        void WakeTwin(Boss boss, int enter)
        {
            var twin = boss.Twin;
            if (twin == null) return;
            twin.MaxHealth = BossHealth(twin) * (1 + twin.Definition.HealthPerPlayer / 100f * (Math.Max(1, boss.CountedFor.Count) - 1));
            twin.Health = twin.MaxHealth;
            twin.Phase = 1;
            twin.TaughtTick = -1;
            twin.PillarTaughtTick = -1;
            twin.EdgeTick = -1;
            CalmDown(twin);
            twin.EntersAgain = boss.EntersAgain;
            if (enter > 0)
            {
                twin.Attack = null;
                twin.State = BossState.Enter;
                twin.StateTicks = enter;
            }
            else ChooseAttack(twin, Fighters(twin));
        }

        // ---- Taking turns ----

        // Whether the body may be called to a joint attack: closing in, or at rest with nothing of its last blow to come.
        bool Free(Boss boss) =>
            boss.State == BossState.Approach || boss.State == BossState.Recover && boss.VolleysLeft == 0 && !boss.RepeatNext && boss.RainLeft == 0
            // A beaten blow of its own, or the cord between them, is played out first.
            && BeatsLeft(boss) == 0 && !Corded(boss);

        bool Corded(Boss boss) => boss.Twin != null && _hazards.Any(h => h.Shape == HazardShape.Cord && h.Source == boss.Lead.Id);

        // Whether the first may choose what the two lay together: the other stands, and no cord is between them yet.
        bool CanJoin(Boss boss, BossAttack attack) =>
            !boss.IsSecond && Standing(boss.Twin) && (attack.Shape != AttackShape.Cord || !_hazards.Any(h => h.Shape == HazardShape.Cord && h.Source == boss.Id));

        // Ready to wind up, it waits while the other names a finisher or is about to call it to a joint attack, and a
        // beat after the other's telegraph began; the first waits with a joint attack until the other is free for it.
        bool TwinWaits(Boss boss)
        {
            var twin = boss.Twin;
            if (!Standing(twin)) return false;
            if (boss.Attack.Base.Joint) return !Free(twin);
            if (twin.State == BossState.Announce || twin.State == BossState.Approach && twin.Attack?.Base.Joint == true) return true;
            return Tick < twin.WindUpTick + Ticks(TwinBeat);
        }

        // The step that keeps a walking body off the other.
        Vec2 ApartFromTwin(Boss boss)
        {
            if (boss.Twin == null || boss.Twin.IsDead) return Vec2.Zero;
            var off = boss.Position - boss.Twin.Position;
            if (off.Length >= TwinApart) return Vec2.Zero;
            var way = off.LengthSquared > 1e-6f ? off.Normalized : new Vec2(boss.IsSecond ? 1 : -1, 0);
            return way * (boss.Definition.Speed * 0.8f * TickSeconds);
        }

        // The breaths about a finisher (finisher review 4) go by the marks of both.
        static void ShareLandings(Boss boss)
        {
            var twin = boss.Twin;
            if (twin == null) return;
            boss.PlainLanded = Math.Max(boss.PlainLanded, twin.PlainLanded);
            if (twin.FinisherLanded <= boss.FinisherLanded) return;
            boss.FinisherLanded = twin.FinisherLanded;
            boss.Breathing = true;
        }

        // ---- What they lay together ----

        // For the playtests: the other is freed for a joint attack laid at once. False while it is down.
        bool FreeTwin(Boss boss, bool keepMarks)
        {
            var twin = boss.Twin;
            if (!Standing(twin)) return false;
            if (!keepMarks) ClearLaid(twin);
            twin.StateTicks = 0;
            Over(twin);
            ChooseAttack(twin, Fighters(twin));
            return true;
        }

        void ClearLaid(Boss boss)
        {
            _hazards.RemoveAll(h => h.Source == boss.Id && !h.Lingers);
            _projectiles.RemoveAll(p => !p.Friendly && p.Source == boss.Id);
        }

        // While their vow is named both glide to its place. True once they stand there (or the finisher is no vow).
        bool GatherTwins(Boss boss)
        {
            if (boss.Twin == null || !boss.Attack.Base.Joint) return true;
            var twin = boss.Twin;
            if (!Free(twin)) return false;
            // Called, it does nothing of its own until the telegraph is laid.
            twin.Attack = null;
            twin.State = BossState.Recover;
            twin.StateTicks = Ticks(0.2f);
            if (boss.Attack.Warning != AttackWarning.Strong) return true;
            boss.VowTurn = 0;
            bool there = Glide(boss);
            return Glide(twin) && there;
        }

        static bool Glide(Boss boss)
        {
            var way = VowSpot(boss) - boss.Position;
            float step = GlideSpeed * TickSeconds;
            boss.Facing = VowFacing(boss);
            if (way.Length <= step)
            {
                boss.Position = VowSpot(boss);
                return true;
            }
            boss.Position += way.Normalized * step;
            return false;
        }

        // Which way each turns for it: at the other, out to its own side of the ground for the halves, down the hall for
        // the vow (laid without being named, in a playtest, it stands at the vow's place at once).
        static Vec2 JointFacing(Boss boss, BossAttack attack)
        {
            if (attack.Warning == AttackWarning.Strong)
            {
                boss.Position = VowSpot(boss);
                return VowFacing(boss);
            }
            switch (attack.Shape)
            {
                case AttackShape.Half:
                    var lead = boss.Lead;
                    if (boss.IsSecond) return lead.Facing * -1;
                    return new Vec2(lead.Position.X > lead.Home.X + 0.5f && lead.Position.X > lead.Twin.Position.X ? 1 : -1, 0);
                case AttackShape.Beats:
                    // Face to face across the one they cut at; else back to back, the first at its target.
                    if (attack.Id == GlassCut) return new Vec2(boss.IsSecond ? -1 : 1, 0);
                    return boss.IsSecond ? boss.Lead.Facing * -1 : boss.Facing;
                default:
                    var way = boss.Twin.Position - boss.Position;
                    return way.LengthSquared > 1e-6f ? way.Normalized : new Vec2(boss.IsSecond ? -1 : 1, 0);
            }
        }

        // The first's telegraph laid, the other lays its own row of the same id.
        void JoinTwin(Boss boss, BossAttack attack, List<Player> fighters)
        {
            var twin = boss.Twin;
            if (!Standing(twin)) return;
            var own = twin.Definition.Attacks.First(a => a.Id == attack.Id);
            Over(twin);
            twin.VolleysLeft = 0;
            twin.RainLeft = 0;
            twin.RepeatsLeft = 0;
            twin.RepeatNext = false;
            twin.Attack = own.ForPhase(twin.Phase);
            // Beaten, it is one blow at one target.
            var target = own.Shape == AttackShape.Beats ? fighters.FirstOrDefault(p => p.Id == boss.TargetId) ?? fighters[0] : PickTarget(twin, own.Target, fighters);
            twin.TargetId = target.Id;
            StartTelegraph(twin, target, fighters);
            if (attack.Warning == AttackWarning.Strong) StayTogether(boss);
            if (attack.Id == DoorVow) SwearVow(boss, fighters);
            // It leaps in to stand back to back with the first.
            else if (own.Shape == AttackShape.Beats && attack.Warning != AttackWarning.Strong && attack.Id != GlassCut)
                twin.Rides.Add(new TwinRide { From = twin.Position, To = boss.Position - boss.Facing * BackToBack, Starts = Tick, Lands = Tick + Ticks(RideSeconds) });
        }

        void LayJoint(Boss boss, BossAttack attack, long resolve, int cause)
        {
            var twin = boss.Twin;
            if (attack.Shape == AttackShape.Swap)
            {
                AddHazard(boss, cause, HazardShape.Circle, TakesRoom(boss, attack) ? boss.Stand : boss.Position, boss.Facing, attack.Radius, 0, attack.Damage, resolve);
                return;
            }
            // One line between the two: the first's. They glide out to its ends as it shows (CircleTwins).
            if (boss.IsSecond) return;
            boss.CircleAngle = (boss.Position - twin.Position).LengthSquared > 1e-6f ? (boss.Position - twin.Position).Angle : MathF.PI;
            boss.CircleSide = boss.Score?.Side ?? 1;
            Vec2 one = CircleSpot(boss, boss.CircleAngle), end = CircleSpot(twin, boss.CircleAngle);
            AddHazard(boss, cause, HazardShape.Line, one, (end - one).Normalized, Vec2.Distance(one, end), attack.Width, attack.Damage, resolve);
        }

        // The spots of shade a boss's blast from there leaves: each of its pillars.
        internal IEnumerable<(Vec2 At, float Radius)> Shelters(int bossId)
        {
            return _props.Where(p => p.Owner == bossId && p.Kind == PropKind.Pillar).Select(p => (p.Position, p.Radius));
        }

        // The line has struck; from now a cord is between the two wherever they go, until its time is up or one falls.
        void StretchCord(Boss boss, BossAttack attack)
        {
            CutCord(boss);
            if (!Standing(boss.Twin)) return;
            var way = boss.Twin.Position - boss.Position;
            _hazards.Add(new Hazard(_nextId++, boss.Id, Cause(boss, attack), HazardShape.Cord, boss.Position, way.LengthSquared > 1e-6f ? way.Normalized : boss.Facing,
                way.Length, attack.Width, Math.Max(1, (int)MathF.Round(attack.Damage * CordShare)), Tick, Tick + Ticks(attack.Spread)));
        }

        void CutCord(Boss boss) => _hazards.RemoveAll(h => h.Shape == HazardShape.Cord && h.Source == boss.Lead.Id);

        void WorkCord(Hazard cord)
        {
            var boss = FindBoss(cord.Source);
            if (!Standing(boss) || !Standing(boss.Twin))
            {
                cord.ResolveTick = Tick;
                return;
            }
            var way = boss.Twin.Position - boss.Position;
            cord.Position = boss.Position;
            cord.Size = way.Length;
            if (way.LengthSquared > 1e-6f) cord.Direction = way.Normalized;
            foreach (var player in _players)
            {
                if (player.IsDead || !OnCord(cord, player.Position)) continue;
                if (cord.Bites.TryGetValue(player.Id, out long next) && Tick < next) continue;
                int dealt = HurtPlayer(player, cord.Source, cord.Damage, cord.Cause);
                AfflictPlayer(player, cord.Source, dealt);
                // Ice at the one's end of it, fire at the other's.
                Brand(player, cord.Source, cord.Damage, dealt, cord.Cause, Vec2.Dot(player.Position - cord.Position, cord.Direction) < cord.Size / 2 ? BrandKind.Cold : BrandKind.Fire);
                cord.Bites[player.Id] = Tick + Ticks(dealt > 0 ? CordBite : CordDodge);
            }
        }

        // Whether someone standing there touches the cord.
        internal static bool OnCord(Hazard cord, Vec2 at)
        {
            float along = Math.Max(0, Math.Min(cord.Size, Vec2.Dot(at - cord.Position, cord.Direction)));
            return Vec2.Distance(at, cord.Position + cord.Direction * along) <= cord.Width * 0.5f + PlayerRadius;
        }

        void SwapTwins(Boss boss)
        {
            var twin = boss.Twin;
            if (!Standing(twin)) return;
            (boss.Position, twin.Position) = (twin.Position, boss.Position);
            // Still face to face, for what each steps out next.
            (boss.Facing, twin.Facing) = (twin.Facing, boss.Facing);
            foreach (var body in new[] { boss, twin })
                _events.Add(new SimEvent(SimEventType.Cue, body.Id, amount: CueSwap, direction: body.Facing, position: body.Position));
        }

        // ---- Falling and rising ----

        // A body's health has run out. While the other stands it only goes down; false when the other is down already.
        bool TwinDown(Boss boss)
        {
            var twin = boss.Twin;
            if (!Standing(twin)) return false;
            ClearAttacksFrom(boss);
            CutCord(boss);
            boss.Health = 1;
            boss.State = BossState.Down;
            boss.DownTicks = boss.StateTicks = Ticks(boss.CountedFor.Count > 1 ? TwinDownSeconds : TwinDownSecondsAlone);
            boss.Attack = null;
            boss.VolleysLeft = 0;
            boss.RainLeft = 0;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.Cues = false;
            boss.Countered = false;
            boss.Afflictions.Clear();
            Over(boss);
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueFall, direction: boss.Facing, position: boss.Position));
            // Its colour will not be there to stand on.
            _hazards.RemoveAll(h => h.Source == twin.Id && h.SparedOn != BossFloor.Clean);
            // What they were about to do together, the other cannot alone.
            bool called = twin.Attack?.Base.Joint == true && (twin.State == BossState.Approach || twin.State == BossState.Announce || twin.State == BossState.Telegraph || Finishes(twin));
            if (called)
            {
                ClearLaid(twin);
                // Broken off, it has worn no one out.
                Over(twin);
                ChooseAttack(twin, Fighters(twin));
            }
            TwinPhase(boss);
            return true;
        }

        void LieDown(Boss boss)
        {
            if (--boss.StateTicks > 0) return;
            boss.Health = Math.Max(1, MathF.Round(boss.MaxHealth * RiseShare));
            boss.State = BossState.Recover;
            boss.StateTicks = Ticks(RiseSeconds);
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueRise, direction: boss.Facing, position: boss.Position));
        }

        // Both down: the fight is won, once for the two.
        void FellTwins(Boss boss)
        {
            var lead = boss.Lead;
            var twin = lead.Twin;
            var bodies = new[] { lead, twin };
            foreach (var body in bodies)
            {
                body.Health = 0;
                ClearAttacksFrom(body);
            }
            foreach (var fighter in Sharers(lead)) Record(fighter, RecordKind.Boss, lead.Definition.Id);
            DropFrom(lead);
            foreach (var body in bodies) _events.Add(new SimEvent(SimEventType.Died, body.Id, position: body.Position));
            _events.Add(new SimEvent(SimEventType.BossDefeated, lead.Id));
        }

        // Their phase goes by the health of both added up (one down counts for none), and never back when one rises.
        void TwinPhase(Boss boss)
        {
            var lead = boss.Lead;
            var bodies = new[] { lead, lead.Twin };
            int phase = PhaseAt(lead, bodies.Sum(b => b.State == BossState.Down ? 0 : b.Health) * 100 / bodies.Sum(b => b.MaxHealth));
            if (phase <= lead.Phase) return;
            CutCord(lead);
            Hazard first = null;
            bool told = true;
            foreach (var body in bodies)
            {
                if (body.State == BossState.Down)
                {
                    body.Phase = phase;
                    body.OpensPhase = true;
                    continue;
                }
                var roar = EnterPhase(body, phase, told);
                told = false;
                if (roar == null) continue;
                // The two roars are one blow.
                first ??= roar;
                roar.Group = first.Id;
            }
        }

        // Whether all that stops a circle there is a lair's wall of ice (ArenaForm.Split), which shots go through.
        bool IceBetween(Vec2 at, float radius)
        {
            if (!Map.InPocket(at)) return false;
            bool ice = false;
            for (int y = TileMap.Cell(at.Y - radius); y <= TileMap.Cell(at.Y + radius); y++)
                for (int x = TileMap.Cell(at.X - radius); x <= TileMap.Cell(at.X + radius); x++)
                {
                    if (!Map.IsSolid(x, y)) continue;
                    if (Map[x, y] != TileType.IceColumn) return false;
                    ice = true;
                }
            return ice;
        }
    }
}
