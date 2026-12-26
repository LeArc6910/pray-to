using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The black hydra (EB9, Docs/BlackHydra.md): one body, three heads from the first, each with a third of its health and a
    // temper of its own. The first head cut off starts the time in which the other two have to fall as well; else each
    // that fell grows back, one for one. A head that is gone lays none of its marks.
    public sealed partial class World
    {
        internal const string BlackHydra = "black_hydra", HydraBite = "hydra_bite", HydraJets = "hydra_jets", BlackRain = "black_rain", HydraSweep = "hydra_sweep",
            HydraDive = "hydra_dive", HydraRope = "hydra_rope", HydraQuarrel = "hydra_quarrel", BlackPillar = "black_pillar", MotherTide = "mother_tide";

        // Its left head snaps at where one stands, its middle one at where one is going, its right one, slow and heavy, at
        // where one was.
        public enum HydraHead : byte { Fierce, Sly, Drowsy }

        public const int HydraHeads = 3;
        // How its heads are told apart from the dragon's parts on the wire (BossProp.Order): its heads, then its tail and its
        // breast, by which a client knows which way it lies.
        public const int HydraFirst = 10, HydraTailMark = 13, HydraBreastMark = 14;
        // From the first head cut off until they grow back: with others about, and alone. What of a head grows back.
        public const float HydraWindow = 8, HydraWindowAlone = 12, HydraGrown = 0.3f;
        public const float HydraReel = 2;
        // How long ago the slow head saw one where it strikes.
        const float DrowsyBehind = 1.4f;
        // A blow at a neck or at the trunk goes on to a head for this much.
        const float NeckShare = 0.8f, TrunkShare = 0.6f;
        // How far from its middle a head can come down, and the calm in the middle of the pillar.
        const float HeadNear = 3, HeadFar = 9;
        public const float PillarEye = 3.4f;
        const float PillarStep = 4.3f;

        // Where each head rests from the middle of the body: ahead, to its left, up.
        static readonly (float Ahead, float Side, float Up)[] HeadRest = { (5.0f, 3.1f, 5.0f), (3.0f, 0, 8.0f), (5.1f, -3.1f, 4.3f) };
        // Where each neck leaves the body.
        static readonly (float Ahead, float Side, float Up)[] NeckRoot = { (1.9f, 0.8f, 1.6f), (2.3f, 0, 1.8f), (1.9f, -0.8f, 1.6f) };
        const float HeadRound = 1.1f, NeckRound = 0.8f;
        const float HydraTail = -5.6f, HydraBreast = 2.2f;

        // The same as OutOfDragon for one who has only what was told of it (WorldClient).
        internal static Vec2 OutOfHydra(IReadOnlyList<PropState> props, Vec2 at, float radius, float give)
        {
            Vec2? tail = null, breast = null;
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i].Kind != PropKind.Limb || (props[i].Mark & 128) != 0) continue;
                int order = props[i].Order & 15;
                if (order == HydraTailMark) tail = props[i].Position;
                else if (order == HydraBreastMark) breast = props[i].Position;
            }
            if (!(tail is Vec2 behind) || !(breast is Vec2 before)) return at;
            var lies = new Vec2(before.X - behind.X, (before.Y - behind.Y) / DragonFlat);
            if (lies.Length < 1) return at;
            var way = lies.Normalized;
            return OutOfDragon(before - DragonOnGround(way, HydraBreast, 0), way, at, radius, give);
        }

        internal sealed class HydraBody : BossDevice
        {
            sealed class Head
            {
                public float Left = 1;
                // Where it is from the middle of the body, on the ground, and how high.
                public Vec2 Off;
                public float Up;
                // Where on the ground it is to come down, when, and until when it stays there.
                public Vec2 Down;
                public long Lands = -1, Stays = -1;
                public bool Gone => Left <= 0;
            }

            readonly Head[] _heads = { new Head(), new Head(), new Head() };
            readonly BossProp[] _props = new BossProp[HydraHeads + 2];
            readonly List<(Vec2 At, float Radius)> _bodies = new List<(Vec2, float)>();
            readonly List<int> _fell = new List<int>();
            readonly Dictionary<int, List<Vec2>> _been = new Dictionary<int, List<Vec2>>();
            readonly Dictionary<int, Vec2> _eyes = new Dictionary<int, Vec2>();
            readonly Vec2[] _holes = new Vec2[HydraHeads];
            readonly List<int> _shut = new List<int>();
            List<Player> _fighters = new List<Player>();
            int _met = -1;
            float _set = -1, _max;
            // Until when the others have to fall, and how long that was to be; nothing while all three stand.
            long _until = -1, _window = 1;
            Vec2? _aim;
            Vec2 _way, _middle, _eye;
            // From where to where it goes under the water, when it leaves, comes to rest and rises.
            Vec2 _from, _to;
            long _sinks = -1, _there = -1, _rises = -1;
            float _turn;
            // Which way round the mouths follow one another in the tide.
            int _spin = 1;
            bool _set_up;

            public float LeftOf(HydraHead head) => _heads[(int)head].Left;
            public bool Gone(HydraHead head) => _heads[(int)head].Gone;
            // What is left of the time to cut off the others: 1 as the first falls, 0 as they grow back.
            public float WindowLeft => _until < 0 ? 0 : Math.Clamp((_until - World.Tick) / (float)_window, 0, 1);
            public float WindowSeconds => _until < 0 ? 0 : (_until - World.Tick) * TickSeconds;
            // Under the water but for its heads.
            public bool Sunk => _sinks >= 0;
            public bool IsLow(HydraHead head) => _heads[(int)head].Up < 1.6f;

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);
            static Vec2 Turned(Vec2 way, float degrees) => Vec2.FromAngle(way.Angle + degrees * MathF.PI / 180);
            Vec2 On(float ahead, float side) => Boss.Position + DragonOnGround(Boss.BodyWay, ahead, side);
            Vec2 HeadAt(int i) => Boss.Position + _heads[i].Off + new Vec2(0, _heads[i].Up * DragonRise);
            Vec2 RootAt(int i) => On(NeckRoot[i].Ahead, NeckRoot[i].Side) + new Vec2(0, NeckRoot[i].Up * DragonRise);

            // ---- Where it is met ----

            public override bool Rushing => Sunk && World.Tick < _there;
            public override IReadOnlyList<(Vec2 At, float Radius)> Bodies => Rounds();

            // Its heads, its necks where they leave the body, its trunk; of one that is under the water only the heads.
            List<(Vec2 At, float Radius)> Rounds()
            {
                _bodies.Clear();
                for (int i = 0; i < HydraHeads; i++) _bodies.Add((HeadAt(i), HeadRound));
                if (Sunk) return _bodies;
                for (int i = 0; i < HydraHeads; i++) _bodies.Add((RootAt(i), NeckRound));
                foreach (var (ahead, round) in DragonTrunk) _bodies.Add((On(ahead, 0), round));
                return _bodies;
            }

            Vec2 MeetBy(Func<Vec2, (float Far, Vec2 From)> far, Vec2 or, bool swing, Vec2 facing)
            {
                var rounds = Rounds();
                float best = float.MaxValue;
                int met = -1;
                var stood = or;
                for (int i = 0; i < rounds.Count; i++)
                {
                    var (off, from) = far(rounds[i].At);
                    float gap = off - rounds[i].Radius + (swing && Vec2.Dot(rounds[i].At - from, facing) < 0 ? 3 : 0);
                    // Up on its neck a head is out of a sword's reach; where one was cut off there is only its stump.
                    if (i < HydraHeads && (_heads[i].Gone || swing && _heads[i].Up >= 1.6f)) gap += 40;
                    else if (i >= HydraHeads && i < HydraHeads * 2 && _heads[i - HydraHeads].Gone) gap += 0.4f;
                    // A head that is down is what one strikes at, not the neck beside it.
                    else if (i < HydraHeads) gap -= 0.3f;
                    if (gap >= best) continue;
                    (best, met, stood) = (gap, i, from);
                }
                _met = met;
                var to = rounds[met].At - stood;
                float reach = to.Length;
                var way = reach > 1e-3f ? to / reach : swing ? facing : Boss.BodyWay;
                return stood + way * Math.Max(0, reach - rounds[met].Radius + Boss.Definition.Radius);
            }

            public override Vec2? Meet(Vec2 from, Vec2 facing) => MeetBy(at => (Vec2.Distance(at, from), from), from, facing.LengthSquared > 0.01f, facing);

            public override Vec2? MeetLine(Vec2 from, Vec2 to) => MeetBy(at =>
            {
                var along = to - from;
                float share = along.LengthSquared < 1e-6f ? 0 : Math.Clamp(Vec2.Dot(at - from, along) / along.LengthSquared, 0, 1);
                var near = from + along * share;
                return (Vec2.Distance(at, near), near);
            }, from, false, Vec2.Zero);

            // ---- What a blow takes ----

            void SetHealth()
            {
                float left = _heads.Sum(h => h.Left) / HydraHeads;
                Boss.Health = _heads.All(h => h.Gone) ? 0 : Math.Max(1, (int)MathF.Ceiling(Boss.MaxHealth * left - 0.01f));
                _set = Boss.Health;
                _max = Boss.MaxHealth;
            }

            // Its health was set from outside (a playtest, a test, a harder waking): its heads all go the same way.
            void Follow()
            {
                if (_set == Boss.Health && _max == Boss.MaxHealth || Boss.IsDead) return;
                float share = Boss.Health / (float)Boss.MaxHealth, now = _heads.Sum(h => h.Left) / HydraHeads;
                foreach (var head in _heads)
                {
                    if (share >= 1) head.Left = 1;
                    else if (now > 1e-4f && !head.Gone) head.Left = Math.Clamp(head.Left * share / now, 0.001f, 1);
                }
                if (share >= 1) _until = -1;
                _set = Boss.Health;
                _max = Boss.MaxHealth;
            }

            public override Vec2? Told => _met >= 0 && _met < HydraHeads ? HeadAt(_met) : (Vec2?)null;

            public override bool Takes(ref int amount)
            {
                Follow();
                if (amount >= Boss.MaxHealth)
                {
                    foreach (var head in _heads) head.Left = 0;
                    SetHealth();
                    return true;
                }
                int met = _met;
                float share = met >= 0 && met < HydraHeads ? 1 : met >= HydraHeads && met < HydraHeads * 2 ? NeckShare : TrunkShare;
                int at = met >= 0 && met < HydraHeads * 2 ? met % HydraHeads : -1;
                if (at < 0 || _heads[at].Gone)
                {
                    var from = met >= 0 && met < _bodies.Count ? _bodies[met].At : Boss.Position;
                    at = Enumerable.Range(0, HydraHeads).Where(i => !_heads[i].Gone).OrderBy(i => Vec2.Distance(RootAt(i), from)).First();
                }
                _met = at;
                amount = Math.Max(1, (int)MathF.Round(amount * share));
                Cut(at, amount * HydraHeads / (float)Boss.MaxHealth);
                SetHealth();
                return true;
            }

            void Cut(int at, float share)
            {
                var head = _heads[at];
                head.Left -= share;
                if (head.Left > 1e-5f) return;
                head.Left = 0;
                head.Lands = head.Stays = -1;
                _fell.Add(at);
                if (_until >= 0) return;
                _window = Ticks(_fighters.Count(p => !p.IsDead) > 1 ? HydraWindow : HydraWindowAlone);
                _until = World.Tick + _window;
            }

            // For the playtests: that head cut off it now.
            internal void Force(int at)
            {
                if (at < 0 || at >= HydraHeads || _heads[at].Gone || _heads.Count(h => !h.Gone) == 1) return;
                Cut(at, 2);
                SetHealth();
                Struck(-1);
            }

            public override void Struck(int source)
            {
                if (_fell.Count == 0) return;
                foreach (int at in _fell)
                {
                    World._events.Add(new SimEvent(SimEventType.Impact, Boss.Id, amount: 4, position: HeadAt(at)));
                    World._hazards.RemoveAll(h => h.Source == Boss.Id && Boss.Attack?.BeatAt(h.Beat) is BossBeat beat && HeadOf(beat) == at);
                    var scale = World.Loot.Materials.FirstOrDefault(m => m.Id == Boss.Definition.MaterialId);
                    if (scale != null && !Boss.IsDead) World.DropMaterial(scale, World.Scatter(HeadAt(at), 1.5f));
                }
                _fell.Clear();
                // The others writhe, unless it rears up for a new phase or is at its great blow.
                if (Boss.IsDead || Boss.State == BossState.Roar || Boss.Attack?.Warning == AttackWarning.Strong) return;
                World.ClearMarks(Boss);
                World.ForceStun(Boss);
                Boss.StateTicks = Ticks(HydraReel);
                Settle();
            }

            void Settle()
            {
                _aim = null;
                _sinks = _there = _rises = -1;
                foreach (var head in _heads) head.Lands = head.Stays = -1;
            }

            // Not all of them in time: each that fell is there again, one for one.
            void Grow()
            {
                if (_until < 0) return;
                // Nothing can be cut off it while it rears up.
                if (Boss.State == BossState.Roar) _until++;
                if (World.Tick < _until) return;
                _until = -1;
                for (int i = 0; i < HydraHeads; i++)
                {
                    if (!_heads[i].Gone) continue;
                    _heads[i].Left = HydraGrown;
                    _heads[i].Off = DragonOnGround(Boss.BodyWay, NeckRoot[i].Ahead, NeckRoot[i].Side);
                    _heads[i].Up = NeckRoot[i].Up;
                    World._events.Add(new SimEvent(SimEventType.Impact, Boss.Id, amount: 3, position: RootAt(i)));
                }
                SetHealth();
            }

            // ---- Its blows ----

            public override bool Pools => false;

            // The head that makes that mark alone, or -1.
            static int HeadOf(BossBeat beat) =>
                Is(beat, "fierce") || Is(beat, "left") || Is(beat, "jet_l") ? 0 : Is(beat, "sly") || Is(beat, "jet_mid") ? 1 : Is(beat, "drowsy") || Is(beat, "right") || Is(beat, "jet_r") ? 2 : -1;

            public override bool Comes(BossBeat beat) => HeadOf(beat) is int at && (at < 0 || !_heads[at].Gone);

            Vec2 Toward(Vec2 at) => (at - Boss.Position).LengthSquared > 0.25f ? (at - Boss.Position).Normalized : Boss.BodyWay;

            // Where a head comes down for a mark there: no nearer and no farther than its neck lets it.
            Vec2 Reach(Vec2 at) => Boss.Position + Toward(at) * Math.Clamp(Vec2.Distance(at, Boss.Position), HeadNear, HeadFar);

            // Each head has one of its own to strike at, if there are so many.
            Player Prey(int head, Player target)
            {
                if (_fighters.Count < 2) return target;
                int first = Math.Max(0, _fighters.IndexOf(target));
                return _fighters[(first + head) % _fighters.Count];
            }

            Vec2 Seen(int head, BossBeat beat, Player target)
            {
                var prey = Prey(head, target);
                if (head == 1) return prey.Position + World.Ahead(prey, beat.Tell);
                if (head == 2 && _been.TryGetValue(prey.Id, out var been) && been.Count > 0) return been[0];
                return prey.Position;
            }

            public override void Begins(BossAttack attack)
            {
                Settle();
                _eyes.Clear();
                _shut.Clear();
                var target = _fighters.FirstOrDefault(p => p.Id == Boss.TargetId) ?? _fighters.FirstOrDefault();
                _way = target == null ? Boss.BodyWay : Toward(target.Position);
                _eye = target?.Position ?? Boss.Home;
                if (attack.Id == MotherTide)
                {
                    var from = target == null ? Boss.BodyWay : target.Position - Boss.Home;
                    _way = from.LengthSquared > 0.25f ? from.Normalized : Boss.BodyWay;
                    _spin = World._random.Next(2) * 2 - 1;
                    int last = -1;
                    for (int i = 0; i < 8; i++)
                    {
                        int next = World._random.Next(last < 0 ? HydraHeads : HydraHeads - 1);
                        if (last >= 0 && next >= last) next++;
                        // It never opens on the side one already stands on.
                        if (i == 0 && next == 1) next = World._random.Next(2) * 2;
                        _shut.Add(last = next);
                    }
                }
            }

            // Which way each head faces from the middle for the mother's tide.
            Vec2 Third(int head) => Turned(_way, head == 0 ? 120 : head == 2 ? -120 : 0);

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var way = Toward(target.Position);
                int own = HeadOf(beat);
                switch (Boss.Attack?.Id)
                {
                    case HydraBite:
                        if (own >= 0)
                        {
                            if (own == 0) _aim = way;
                            return One(Reach(Seen(own, beat, target)), way);
                        }
                        if (Is(beat, "necks"))
                            return Standing().Select(i => new DeviceSpot(Boss.Position, Toward(_heads[i].Down))).ToList();
                        _aim = way;
                        return One(Boss.Position, way);

                    case HydraJets:
                        if (own == 0 || own == 2)
                        {
                            // From both sides, across one another in front of it.
                            if (run == 0 && own == 0 || _aim == null) _aim = _way = way;
                            return One(Boss.Position, Turned(_way, (own == 0 ? 1 : -1) * (52 - 21 * run)));
                        }
                        if (own == 1) return One(Boss.Position, way);
                        return One(Boss.Position + _way * 8, _way);

                    case BlackRain:
                        if (Is(beat, "drop"))
                        {
                            _middle = Within(target.Position, 5);
                            _way = way;
                        }
                        if (Is(beat, "channel"))
                            return Enumerable.Range(0, HydraHeads).Where(i => !_heads[i].Gone && !_heads[(i + 1) % HydraHeads].Gone).Select(i =>
                            {
                                Vec2 a = Corner(i), b = Corner((i + 1) % HydraHeads);
                                return new DeviceSpot(a - (b - a).Normalized * 6, (b - a).Normalized, Vec2.Distance(a, b) + 12);
                            }).ToList();
                        if (Is(beat, "drop") || Is(beat, "geyser")) return Standing().Select(i => new DeviceSpot(Corner(i), way)).ToList();
                        return One(_middle, way);

                    case HydraSweep:
                        _aim = way;
                        return One(Boss.Position, Turned(way, own == 0 ? 68 : -68));

                    case HydraDive:
                        if (Is(beat, "hole"))
                        {
                            Sink(Within(target.Position, 7), World.Tick + Ticks(beat.Tell));
                            for (int i = 0; i < HydraHeads; i++) _holes[i] = _to + Turned(way, i * 120 + 60) * 5.4f;
                            return Standing().Select(i => new DeviceSpot(_holes[i], way)).ToList();
                        }
                        return One(Is(beat, "chase") ? target.Position : _to, way);

                    case HydraRope:
                        if (Is(beat, "rope")) _aim = _way = way;
                        if (Is(beat, "untwist")) return new[] { new DeviceSpot(Boss.Position, Turned(_way, 90)), new DeviceSpot(Boss.Position, Turned(_way, -90)) };
                        return One(Boss.Position, _way);

                    case HydraQuarrel:
                        if (own >= 0) return One(Within(Seen(own, beat, target), 1), way);
                        if (Is(beat, "yank")) return Standing().Select(i => new DeviceSpot(Boss.Position, Turned(way, 120 * i))).ToList();
                        return One(Boss.Position, way);

                    case BlackPillar:
                        if (own >= 0)
                        {
                            if (own == 0) _aim = way;
                            return One(Reach(Seen(own, beat, target)), way);
                        }
                        if (Is(beat, "eye"))
                        {
                            // It walks on from where one is after the bites.
                            if (Is(beat, "eye2") && run == 0) _eye = target.Position;
                            NextEye();
                            return One(Boss.Home, way);
                        }
                        return One(_eye, way);

                    case MotherTide:
                    {
                        // One mouth after another, all round: from the side one was safe on, so one goes in behind it.
                        if (Is(beat, "round")) return Standing().Where(i => i == (_shut[2] + _spin * run + 15) % HydraHeads).Select(i => new DeviceSpot(Boss.Home, Third(i))).ToList();
                        // A road for each, and then between where those were.
                        if (Is(beat, "yank")) return Standing().Select(i => new DeviceSpot(Boss.Home, Turned(Third(i), run == 0 ? 40 : -20))).ToList();
                        int shut = _shut[run % _shut.Count];
                        return Standing().Where(i => i != shut).Select(i => new DeviceSpot(Boss.Home, Third(i))).ToList();
                    }
                }
                return Array.Empty<DeviceSpot>();
            }

            static DeviceSpot[] One(Vec2 at, Vec2 way) => new[] { new DeviceSpot(at, way) };
            IEnumerable<int> Standing() => Enumerable.Range(0, HydraHeads).Where(i => !_heads[i].Gone);
            Vec2 Corner(int i) => _middle + Turned(_way, i * 120 + 60) * 5.6f;

            // The calm in the pillar walks on, never back the way it came and never against the wall.
            void NextEye()
            {
                var from = _eye;
                float turn = World._random.Next(360);
                for (int i = 0; i < 12; i++)
                {
                    var at = from + Vec2.FromAngle((turn + i * 37) * MathF.PI / 180) * PillarStep;
                    if (Vec2.Distance(at, Boss.Home) > Boss.Arena.Span - PillarEye - 0.5f || Vec2.Distance(at, Boss.Home) < 3.6f) continue;
                    _eye = at;
                    return;
                }
                _eye = from + (Boss.Home - from).Normalized * PillarStep;
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                int own = HeadOf(beat);
                if (own >= 0 && (Boss.Attack?.Id == HydraBite || Boss.Attack?.Id == HydraQuarrel || Boss.Attack?.Id == BlackPillar)) Dart(own, hazard.Position, hazard.ResolveTick, 0.75f);
                if (Boss.Attack?.Id == HydraDive && Is(beat, "hole"))
                    for (int i = 0; i < HydraHeads; i++)
                        if (Vec2.Distance(_holes[i], hazard.Position) < 0.1f) Dart(i, hazard.Position, hazard.ResolveTick, 9);
                if (Boss.Attack?.Id == HydraDive && Is(beat, "body")) _rises = hazard.ResolveTick;
                if (Boss.Attack?.Id == HydraRope && Is(beat, "rope"))
                    for (int i = 0; i < HydraHeads; i++) Dart(i, Boss.Position + _way * (HeadFar - 1) + new Vec2(-_way.Y, _way.X) * (1 - i) * 1.2f, hazard.ResolveTick, 0.6f);
                if (!Is(beat, "eye")) return;
                hazard.SparedOn = BossFloor.Shaded;
                _eyes[hazard.Id] = _eye;
                World.AddHazard(Boss, hazard.Cause, HazardShape.Circle, _eye, Boss.BodyWay, PillarEye, 0, 0, hazard.ResolveTick).Safe = true;
            }

            public override bool Spares(Hazard hazard, Vec2 at) => _eyes.TryGetValue(hazard.Id, out var eye) && Vec2.Distance(at, eye) <= PillarEye;

            void Dart(int i, Vec2 at, long lands, float stays)
            {
                if (_heads[i].Gone) return;
                _heads[i].Down = at;
                _heads[i].Lands = lands;
                _heads[i].Stays = lands + Ticks(stays);
            }

            void Sink(Vec2 to, long there)
            {
                (_from, _to) = (Boss.Position, to);
                (_sinks, _there, _rises) = (World.Tick, there, there + Ticks(8));
            }

            Vec2 Within(Vec2 at, float limit)
            {
                var from = at - Boss.Home;
                float most = Boss.Arena.Span - limit;
                return from.Length > most ? Boss.Home + from.Normalized * most : at;
            }

            // ---- Every tick ----

            public override void Work(List<Player> fighters)
            {
                _fighters = fighters;
                Follow();
                foreach (var player in fighters)
                {
                    if (!_been.TryGetValue(player.Id, out var been)) _been[player.Id] = been = new List<Vec2>();
                    been.Add(player.Position);
                    if (been.Count > Ticks(DrowsyBehind)) been.RemoveAt(0);
                }
                Grow();
                if (Boss.State == BossState.Stun || Boss.State == BossState.Roar) _sinks = _there = _rises = -1;
                if (Sunk)
                {
                    if (World.Tick >= _rises || Boss.Attack?.Id != HydraDive) _sinks = _there = _rises = -1;
                    // It goes once it is under, and is there before its heads come up.
                    else if (World.Tick <= _there)
                    {
                        long leaves = _sinks + Ticks(0.35f), comes = _there - Ticks(0.25f);
                        float share = Math.Clamp((World.Tick - leaves) / (float)Math.Max(1, comes - leaves), 0, 1);
                        Boss.Position = _from + (_to - _from) * (share * share * (3 - 2 * share));
                    }
                }
                else if (Boss.Attack?.Id == BlackPillar || Boss.Attack?.Id == MotherTide)
                {
                    var home = Boss.Home - Boss.Position;
                    float step = 7 * TickSeconds;
                    Boss.Position = home.Length <= step ? Boss.Home : Boss.Position + home.Normalized * step;
                    if (Boss.Attack.Id == MotherTide) _aim = _way;
                }
                else if (Boss.State != BossState.Dormant && Boss.State != BossState.Enter) Boss.Position = Within(Boss.Position, 5);
                if (Boss.Score == null && Boss.State != BossState.Telegraph) _aim = null;
                if (Boss.State != BossState.Stun) Turn(_aim ?? Boss.Facing, _aim != null ? DragonTurnFast : DragonTurn);
                for (int i = 0; i < HydraHeads; i++) Move(i);
                Place();
                if (Sunk) return;
                foreach (var player in fighters)
                {
                    if (player.IsDead || player.Rolling) continue;
                    var out_ = OutOfDragon(Boss.Position, Boss.BodyWay, player.Position, PlayerRadius, TrunkGive);
                    if (Vec2.Distance(out_, player.Position) < 1e-3f) continue;
                    player.Position = Collision.Resolve(World.Map, out_, PlayerRadius);
                    player.Corrections++;
                }
            }

            void Turn(Vec2 to, float speed)
            {
                if (Boss.BodyWay.LengthSquared < 0.5f) Boss.BodyWay = to.LengthSquared > 0.01f ? to.Normalized : new Vec2(0, -1);
                if (to.LengthSquared < 0.01f) return;
                float now = Boss.BodyWay.Angle, off = to.Angle - now;
                while (off > MathF.PI) off -= MathF.PI * 2;
                while (off < -MathF.PI) off += MathF.PI * 2;
                float want = Math.Clamp(off * 6, -speed * MathF.PI / 180, speed * MathF.PI / 180);
                _turn += (want - _turn) * 0.35f;
                Boss.BodyWay = Vec2.FromAngle(now + _turn * TickSeconds);
            }

            void Move(int i)
            {
                var head = _heads[i];
                var rest = DragonOnGround(Boss.BodyWay, HeadRest[i].Ahead, HeadRest[i].Side);
                float up = HeadRest[i].Up, pace = 0.2f;
                if (!_set_up)
                {
                    (head.Off, head.Up) = (rest, up);
                    if (i == HydraHeads - 1) _set_up = true;
                    return;
                }
                if (head.Gone)
                {
                    (head.Off, head.Up) = (DragonOnGround(Boss.BodyWay, NeckRoot[i].Ahead, NeckRoot[i].Side), NeckRoot[i].Up);
                    return;
                }
                if (Boss.State == BossState.Stun)
                {
                    // Reeling, its heads hang down in front of it.
                    (rest, up) = (DragonOnGround(Boss.BodyWay, HeadRest[i].Ahead - 0.4f, HeadRest[i].Side * 1.1f), 0.7f);
                }
                else if (Sunk && World.Tick < _there - Ticks(0.2f)) (rest, up) = (Vec2.Zero, 0);
                else if (head.Lands >= 0 && World.Tick >= head.Lands - Ticks(0.22f))
                {
                    if (World.Tick > head.Stays) head.Lands = head.Stays = -1;
                    else
                    {
                        // Down it comes: there as the mark strikes.
                        rest = head.Down - Boss.Position;
                        up = Sunk ? 1.4f : 0.6f;
                        long left = head.Lands - World.Tick;
                        pace = left <= 0 ? 1 : 1f / (left + 1);
                    }
                }
                head.Off += (rest - head.Off) * pace;
                head.Up += (up - head.Up) * pace;
            }

            void Place()
            {
                if (_props[0] == null || !World._props.Contains(_props[0]))
                {
                    if (Boss.State == BossState.Dormant) return;
                    World._props.RemoveAll(p => p.Owner == Boss.Id && p.Kind == PropKind.Limb);
                    for (int i = 0; i < _props.Length; i++)
                        World._props.Add(_props[i] = new BossProp(World._nextId++, Boss.Id, PropKind.Limb, Boss.Position, i < HydraHeads ? HeadRound : 0.5f, 0) { Order = HydraFirst + i });
                }
                for (int i = 0; i < _props.Length; i++)
                {
                    var prop = _props[i];
                    prop.Flying = Sunk;
                    if (i >= HydraHeads)
                    {
                        prop.Position = On(i == HydraHeads ? HydraTail : HydraBreast, 0);
                        // What its tail tells is the time that is left.
                        prop.Health = i == HydraHeads ? WindowLeft : 1;
                        continue;
                    }
                    prop.Position = HeadAt(i);
                    prop.Health = Math.Max(0, _heads[i].Left);
                    prop.Broken = _heads[i].Gone;
                    prop.Bared = _heads[i].Up < 1.6f && !_heads[i].Gone;
                    prop.Lit = Boss.Attack?.Id == MotherTide && Boss.Score != null && MouthShut == i;
                }
            }

            // The head whose mouth stays shut for the wave that comes next.
            int MouthShut
            {
                get
                {
                    var next = World._hazards.Where(h => h.Source == Boss.Id && Boss.Attack.BeatAt(h.Beat) is BossBeat beat && Is(beat, "wave")).OrderBy(h => h.ResolveTick).FirstOrDefault();
                    if (next == null) return -1;
                    var open = World._hazards.Where(h => h.Source == Boss.Id && h.ResolveTick == next.ResolveTick && h.Shape == HazardShape.Cone).ToList();
                    // A stump is silent too, but it is not the head that keeps its mouth shut.
                    for (int i = 0; i < HydraHeads; i++) if (!_heads[i].Gone && !open.Any(h => Vec2.Dot(h.Direction, Third(i)) > 0.9f)) return i;
                    return -1;
                }
            }

            public override void Placed()
            {
                if (Boss.Health >= Boss.MaxHealth)
                {
                    foreach (var head in _heads) head.Left = 1;
                    _until = -1;
                    _set = _max = Boss.MaxHealth;
                }
                Follow();
                Place();
            }

            public override void Forget()
            {
                Settle();
                _been.Clear();
                _eyes.Clear();
            }
        }
    }
}
