using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- R2b (2026-11-28, Docs/BossRedesign.md 5.1·5.9, Docs/Bosses.md "기둥·광맥·벽 돌기"): the cave warden's pillars
    // (raised where its rocks land, stopping its shots, stunning it when it charges into one: its core shows and takes
    // more), the vein eater's veins (it runs to eat one and rages; broken first, it cannot) and its run through the
    // arena's wall. ----
    public sealed partial class World
    {
        // How much more a stunned boss takes (its chest rock fallen away, the core bare).
        public const float StunTakenShare = 1.5f;
        // How long the vein eater stands out of the wall after it throws, before it digs in again: the moment to hit it.
        public const float OrbitOpen = 0.9f;
        // How far past its body the shaking where it will come out of the wall reaches.
        public const float OrbitMark = 0.4f;
        // What share of the boss's health a vein takes to break.
        public const float VeinShare = 0.03f / HealthGrown;
        // How far inside a pillar's edge the way to a spot must pass for the spot to be in its shadow (no longer used by
        // the shadow itself; kept for what reads it).
        public const float ShadeMargin = 0.15f;
        // The shadow behind a pillar from the core overload (2026-11-28, the person's sketch: "not that long; a room just
        // behind the pillar"): a fan from the pillar's middle, away from the blast, this long and this wide (degrees).
        public const float ShadeLength = 3.5f;
        public const float ShadeAngle = 80;
        // How near a vein the boss must come to eat it, past both their edges.
        const float EatReach = 0.3f;

        // ---- Pillars ----

        // How long past a blast that spares the shaded its pillars stand at least (ticks).
        const int ShelterLinger = TicksPerSecond;

        // A herald (finisher review B, World.Heralds) is an image apart: it neither walks, copies nor scatters with the rest.
        IEnumerable<BossProp> PropsOf(Boss boss, PropKind kind) => _props.Where(p => p.Owner == boss.Id && p.Kind == kind && !p.Herald);

        // A pillar rises at a spot for seconds (an attack's pool), unless the boss or another pillar is in the way. Too
        // many of the boss's things standing and its oldest raised pillar crumbles first.
        void RaisePillar(Boss boss, Vec2 at, float seconds) => RaiseProp(boss, PropKind.Pillar, at, seconds);

        // Every tick of a fight: raised pillars whose time is up crumble; whoever stands in a puddle wades (R3 left over:
        // the tide serpent's two pools in its second phase, the crown wraith's sea water too).
        void WorkProps(Boss boss)
        {
            _props.RemoveAll(p => p.Owner == boss.Id && p.Until >= 0 && Tick >= p.Until);
            foreach (var puddle in _props)
            {
                if (puddle.Owner != boss.Id || puddle.Kind != PropKind.Puddle) continue;
                foreach (var player in _players)
                    if (!player.IsDead && Vec2.Distance(player.Position, puddle.Position) <= puddle.Radius)
                        player.Afflictions.WadeTicks = Math.Max(player.Afflictions.WadeTicks, Ticks(SnareSeconds));
            }
        }

        // The pillar of its own a charging boss has run into, if any.
        BossProp PillarHit(Boss boss) => PropsOf(boss, PropKind.Pillar)
            .FirstOrDefault(p => Vec2.Distance(p.Position, boss.Position) <= p.Radius + boss.Definition.Radius);

        // Walking, a boss goes round its pillars rather than into them (so a charge only stuns it when it runs into one).
        Vec2 OutOfPillars(Boss boss, Vec2 position)
        {
            foreach (var pillar in PropsOf(boss, PropKind.Pillar))
            {
                var off = position - pillar.Position;
                float keep = pillar.Radius + boss.Definition.Radius + 0.05f;
                if (off.Length >= keep) continue;
                position = pillar.Position + (off.LengthSquared > 1e-6f ? off.Normalized : boss.Facing * -1) * keep;
            }
            return position;
        }

        // Its strong blast all round with nothing standing to hide behind: two pillars rise first, evenly round the
        // middle as its props stand (Docs/BossRedesign.md 5.1 핵 폭주: only behind a pillar is safe).
        // A pillar standing already lasts past the blast (2026-11-28: seed 6's first-hour bot hid behind a raised pillar
        // whose time ran out in the wind-up and fell to the blast twice — a person hiding there would have too).
        void Shelters(Boss boss, BossAttack attack, long resolve)
        {
            // A pair's own bodies are the shelter (World.BossTwin.cs).
            if (attack.Shape != AttackShape.Cover) return;
            foreach (var pillar in PropsOf(boss, PropKind.Pillar))
                if (pillar.Until >= 0 && pillar.Until < resolve + ShelterLinger) pillar.Until = resolve + ShelterLinger;
            if (PropsOf(boss, PropKind.Pillar).Any()) return;
            float turn = (boss.Position - boss.Home).LengthSquared > 1e-4f ? (boss.Position - boss.Home).Angle + MathF.PI / 2 : 0;
            for (int i = 0; i < 2; i++)
                RaisePillar(boss, boss.Arena.Out(Vec2.FromAngle(turn + i * MathF.PI), FloorRadius(boss) * 0.6f), attack.Telegraph + 6);
        }

        // Whether a spot is in a pillar's shadow from a blast at from: inside the fan that opens from the pillar's middle
        // away from the blast (ShadeLength, ShadeAngle), the same fan the screen marks green. For the blast that spares
        // the shaded, the bots and the screen.
        public bool Shaded(int bossId, Vec2 from, Vec2 at)
        {
            foreach (var (pillar, _) in Shelters(bossId))
            {
                if (ShadeOf(pillar, from) is Vec2 away && InShade(pillar, away, at)) return true;
            }
            return false;
        }

        // The way a pillar's shadow opens from a blast at from, or null for a pillar on the blast.
        static Vec2? ShadeOf(Vec2 pillar, Vec2 from)
        {
            var way = pillar - from;
            return way.LengthSquared < 1e-4f ? (Vec2?)null : way.Normalized;
        }

        static bool InShade(Vec2 pillar, Vec2 away, Vec2 at)
        {
            var offset = at - pillar;
            float distance = offset.Length;
            if (distance > ShadeLength) return false;
            return distance < 1e-4f || Vec2.Dot(offset / distance, away) >= MathF.Cos(ShadeAngle * 0.5f * MathF.PI / 180f);
        }

        // For the playtests: the boss stands stunned now, as after running into a pillar; its veins are broken.
        internal void ForceStun(Boss boss)
        {
            if (boss.IsDead || boss.State == BossState.Dormant) return;
            boss.Attack = null;
            boss.RepeatsLeft = 0;
            boss.RepeatNext = false;
            boss.State = BossState.Stun;
            boss.StateTicks = Ticks(StunSeconds);
        }

        internal void ForceBreakVeins(Boss boss) => _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Vein);

        // For the playtests and tests: a breakable thing is struck for all it has left, as a player's blows would.
        internal void ForceBreak(BossProp prop) => StrikeProp(prop, prop.Health);
        internal void ForceStrike(BossProp prop, float damage) => StrikeProp(prop, damage);

        // ---- Veins ----

        // What a breakable thing standing in the arena takes to break (a vein: a share of its boss's health).
        float PropHealthFor(Boss boss, PropKind kind)
        {
            float share = kind switch
            {
                PropKind.Vein => VeinShare,
                PropKind.Crystal => CrystalShare,
                PropKind.Egg => EggShare,
                PropKind.Banner => BannerShare,
                PropKind.Nest => NestShare,
                PropKind.Drummer => DrummerShare,
                _ => 0,
            };
            if (kind == PropKind.Lamp && boss.Plumes) return 1;
            return share > 0 ? Math.Max(1, boss.MaxHealth * share) : 0;
        }

        // A player's blow on a vein: it takes the hit (no armor) and breaks at none left.
        internal void StrikeProp(BossProp prop, float damage)
        {
            if (!prop.Breakable || prop.Health <= 0) return;
            // A lamp of the fight takes the light and stands (World.FallenApostle.Quills.cs).
            if (prop.Kind == PropKind.Lamp)
            {
                LampStruck(prop);
                return;
            }
            HeapStruck(prop, Math.Min(damage, prop.Health));
            prop.Health -= damage;
            // A gimmick's bell rings and stays (World.BossGimmick).
            if (prop.Health <= 0 && prop.Kind == PropKind.Bell)
            {
                prop.Health = 0;
                prop.Lit = true;
                _events.Add(new SimEvent(SimEventType.Impact, prop.Owner, amount: 1, position: prop.Position));
                return;
            }
            if (prop.Health <= 0)
            {
                _props.Remove(prop);
                _events.Add(new SimEvent(SimEventType.Impact, prop.Owner, amount: 3, position: prop.Position));
                // A crystal broken before its turn in order does not burst (finisher review 2: the crown's constellation).
                if (prop.Kind == PropKind.Crystal)
                {
                    _hazards.RemoveAll(h => h.OfProp == prop.Id && h.Source == prop.Owner && h.ResolveTick > Tick);
                    // A prison's ring all broken lets no constellation follow it (World.Prepared).
                    FindBoss(prop.Owner)?.CageSpots.RemoveAll(s => StandsAt(prop, s));
                }
                // A banner broken outside the interlude leaves its boss staggering (R4a).
                if (prop.Kind == PropKind.Banner && !prop.Interlude && !prop.Wakes) BannerBroken(prop);
                PartBroken(prop);
                HeapBroken(prop);
                if (prop.Kind == PropKind.Drummer) (FindBoss(prop.Owner)?.Device as GhostCompany)?.DrumBroken();
            }
        }

        // Every breakable thing touching a circle takes the hit (a skill's burst, a shot).
        void HitProps(Vec2 centre, float radius, float damage)
        {
            // A wedge only to a pickaxe (World.BossGimmick).
            foreach (var prop in _props.Where(p => p.Breakable && p.Kind != PropKind.Wedge && Vec2.Distance(p.Position, centre) <= radius + p.Radius).ToList()) StrikeProp(prop, damage);
        }

        // A swing: every breakable thing in its arc (its damage rolled only when one is there, so nothing else rolls
        // differently in a fight without one).
        bool SwingProps(Player player, float reach, float arc, Func<float> damage)
        {
            bool hit = false;
            bool pickaxe = HoldsPickaxe(player);
            foreach (var prop in _props.Where(p => p.Breakable && (p.Kind != PropKind.Wedge || pickaxe) && Combat.InArc(player.Position, player.Facing, p.Position, p.Radius, reach, arc)).ToList())
            {
                // A wedge is mined a blow at a time, whatever the pickaxe.
                StrikeProp(prop, prop.Kind == PropKind.Wedge ? 1 : damage());
                hit = true;
            }
            return hit;
        }

        public bool TouchesBreakable(Vec2 at, float radius) => _props.Any(p => p.Breakable && Vec2.Distance(p.Position, at) <= radius + p.Radius);

        // The vein a boss would run to: its nearest.
        BossProp VeinFor(Boss boss) => PropsOf(boss, PropKind.Vein).OrderBy(v => Vec2.Distance(v.Position, boss.Position)).FirstOrDefault();

        // Its eating run begins: the way to the vein is marked (no harm), and it runs there through the telegraph.
        void StartEating(Boss boss, BossAttack attack, long resolve, int cause)
        {
            var vein = VeinFor(boss);
            boss.EatVein = vein?.Id ?? 0;
            if (vein == null) return;
            var way = vein.Position - boss.Position;
            if (way.LengthSquared > 1e-6f) boss.Facing = way.Normalized;
            AddHazard(boss, cause, HazardShape.Line, boss.Position, boss.Facing, Math.Max(0.5f, way.Length), boss.Definition.Radius * 2, 0, resolve);
        }

        // Every tick of its run: on toward the vein, to reach it as the telegraph ends.
        void RunToVein(Boss boss)
        {
            var vein = _props.FirstOrDefault(p => p.Id == boss.EatVein);
            if (vein == null) return;
            var way = vein.Position - boss.Position;
            float gap = way.Length - vein.Radius - boss.Definition.Radius;
            if (gap <= 0) return;
            float step = Math.Max(boss.Definition.Speed * TickSeconds, gap / Math.Max(1, boss.StateTicks));
            MoveBoss(boss, way.Normalized * Math.Min(step, gap));
        }

        // The run is over: the vein still there and in reach, it is eaten and the boss rages.
        void Eat(Boss boss)
        {
            var vein = _props.FirstOrDefault(p => p.Id == boss.EatVein);
            boss.EatVein = 0;
            if (vein == null || Vec2.Distance(vein.Position, boss.Position) > vein.Radius + boss.Definition.Radius + EatReach) return;
            _props.Remove(vein);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 4, position: vein.Position));
            if (vein.Order > 0) ForceOre(boss, (VeinOre)vein.Order);
            Enrage(boss);
        }

        // ---- The wall run (AttackShape.Orbit) ----

        // Where it comes out of the wall next: the first time ahead of where it dug in, then spread degrees on each time.
        void NextOrbit(Boss boss, BossAttack attack, bool first)
        {
            var fromHome = boss.Position - boss.Home;
            if (first) boss.OrbitAngle = fromHome.LengthSquared > 1e-4f ? fromHome.Angle + attack.Spread * MathF.PI / 180f : 0;
            else boss.OrbitAngle += attack.Spread * MathF.PI / 180f;
            float reach = Math.Max(0, FloorRadius(boss) - boss.Definition.Radius - 0.3f);
            boss.LandAt = LandingFor(boss, boss.Arena.Out(Vec2.FromAngle(boss.OrbitAngle), reach));
        }

        // Out of the wall: it turns to the nearest and throws its rocks fanned at them.
        void ComeOutOfWall(Boss boss, BossAttack attack)
        {
            boss.Position = boss.LandAt;
            var fighters = Fighters(boss);
            if (fighters.Count > 0)
            {
                var toward = PickTarget(boss, AttackTarget.Nearest, fighters).Position - boss.Position;
                if (toward.LengthSquared > 1e-6f) boss.Facing = toward.Normalized;
            }
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 4));
            Burst(boss, attack);
        }
    }
}
