using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The dragon of the red star (EB8, Docs/RedDragon.md): a body of ten parts that is won part by part. A blow meets the
    // part nearest to it; three broken take it to its second phase, six to its last, and then its bared chest ends it.
    public sealed partial class World
    {
        internal const string RedDragon = "red_dragon", DragonClaw = "dragon_claw", DragonTail = "dragon_tail", DragonBreath = "dragon_breath", StarDraw = "star_draw",
            DragonDive = "dragon_dive", DragonMeteor = "dragon_meteor", StarChain = "star_chain", DragonHeart = "dragon_heart", StarRain = "star_rain", RedNova = "red_nova";

        // Its parts, by the order their props go by (BossProp.Order).
        public enum DragonPart : byte { Head, LeftClaw, RightClaw, LeftWing, RightWing, Nape, Back, Rump, Tail, Chest }

        public const int DragonParts = 10;
        // How far its crater reaches (LairGenerator, ArenaKind.Crater).
        public const float CraterReach = 17;
        // What one part and its chest are of all it has; six parts and the chest are the whole of it.
        const float LimbShare = 0.13f, ChestShare = 0.22f;
        // How flat the ground is seen, and how much of a height goes up the screen: its rounds are where it is drawn.
        public const float DragonFlat = 0.64f, DragonRise = 0.77f;
        // Shut away behind its scales in its last phase, its chest takes this much of a blow.
        const float ChestShut = 0.4f;
        const float DrawSeconds = 12, DrawAlone = 18, DrawSpine = 2, DrawNeeds = 0.22f, DrawBlast = 6;
        public const float PartStun = 3, NovaStun = 5;
        const float NovaNeeds = 0.15f;
        const float DragonTurn = 90, DragonTurnFast = 210;

        // Where a part is from the middle of the body: ahead, to its left, up; and its round. With its head low, or up.
        static readonly (float Ahead, float Side, float Up, float Radius)[] DragonForm =
        {
            (6.0f, 0, 2.8f, 1.0f), (3.0f, 2.0f, 0.2f, 0.9f), (3.0f, -2.0f, 0.2f, 0.9f), (-0.5f, 3.6f, 1.8f, 1.2f), (-0.5f, -3.6f, 1.8f, 1.2f),
            (2.4f, 0, 2.6f, 0.7f), (-0.6f, 0, 2.2f, 0.7f), (-2.8f, 0, 1.9f, 0.7f), (-6.5f, 0, 0.4f, 1.0f), (2.7f, 0, 1.0f, 0.9f),
        };

        // Between them, the trunk nobody walks through: from its haunches to its breast, and how thick.
        public const float TrunkGive = 0.05f;
        const float TrunkBack = -3.6f, TrunkFront = 2.0f, TrunkWide = 1.35f;
        static readonly (float Ahead, float Radius)[] DragonTrunk = { (1.2f, 1.6f), (-1.5f, 1.6f), (-4.2f, 0.8f) };

        // From its middle to a part, its head the way it faces.
        public static Vec2 DragonAt(Vec2 middle, Vec2 way, int part, bool low)
        {
            var form = DragonForm[part];
            return middle + DragonOnGround(way, form.Ahead, form.Side) + new Vec2(0, (part == 0 && low ? 0.7f : form.Up) * DragonRise);
        }

        static Vec2 DragonOnGround(Vec2 way, float ahead, float side)
        {
            var at = way * ahead + new Vec2(-way.Y, way.X) * side;
            return new Vec2(at.X, at.Y * DragonFlat);
        }

        // Out of its trunk by the shortest way, if someone stands in it by more than that.
        public static Vec2 OutOfDragon(Vec2 middle, Vec2 way, Vec2 at, float radius, float give)
        {
            Vec2 back = middle + DragonOnGround(way, TrunkBack, 0), along = DragonOnGround(way, TrunkFront - TrunkBack, 0);
            float share = Math.Clamp(Vec2.Dot(at - back, along) / along.LengthSquared, 0, 1);
            var from = at - (back + along * share);
            float deep = TrunkWide + radius - from.Length;
            if (deep <= give) return at;
            var side = new Vec2(-along.Y, along.X).Normalized;
            return at + (from.LengthSquared > 1e-4f ? from.Normalized : side) * deep;
        }

        // The same for one who only has its parts as they were told (WorldClient): where it stands and which way it lies are
        // read off its tail and its chest. In the air it is in no one's way.
        internal static Vec2 OutOfDragon(IReadOnlyList<PropState> props, Vec2 at, float radius, float give)
        {
            Vec2? tail = null, chest = null;
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i].Kind != PropKind.Limb) continue;
                if ((props[i].Mark & 128) != 0) return at;
                if ((props[i].Order & 15) == (int)DragonPart.Tail) tail = props[i].Position;
                else if ((props[i].Order & 15) == (int)DragonPart.Chest) chest = props[i].Position;
            }
            if (!(tail is Vec2 behind) || !(chest is Vec2 before)) return at;
            var (last, first) = (DragonForm[(int)DragonPart.Tail], DragonForm[(int)DragonPart.Chest]);
            var lies = new Vec2(before.X - behind.X, (before.Y - behind.Y - (first.Up - last.Up) * DragonRise) / DragonFlat);
            if (lies.Length < 1) return at;
            var way = lies.Normalized;
            return OutOfDragon(before - DragonOnGround(way, first.Ahead, first.Side) - new Vec2(0, first.Up * DragonRise), way, at, radius, give);
        }

        // That part of it broken (a playtest's "breakpart"), and a new phase if that was one too many.
        internal void ForcePart(Boss boss, int part)
        {
            if (boss.Device is HydraBody hydra)
            {
                hydra.Force(part);
                Hurt(boss, 1);
                return;
            }
            if (!(boss.Device is DragonBody body)) return;
            body.Force(part);
            Hurt(boss, 1);
        }

        internal sealed class DragonBody : BossDevice
        {
            readonly float[] _left = Enumerable.Repeat(1f, DragonParts).ToArray();
            readonly bool[] _scars = new bool[DragonParts];
            readonly BossProp[] _props = new BossProp[DragonParts];
            readonly List<(Vec2 At, float Radius)> _bodies = new List<(Vec2, float)>();
            // The parts broken since it was last told, whom the last blow met, and its health as this last set it.
            readonly List<int> _broke = new List<int>();
            int _met = -1;
            float _set = -1, _max;
            // The part it draws light into, until when, and what is still to be cut off it.
            int _lit = -1;
            long _litUntil;
            float _litLeft;
            // Which way its body is to go for the blow it makes; what its blows this attack go by.
            Vec2? _aim;
            Vec2 _paw, _pawWay, _mouthWay;
            readonly List<Vec2> _embers = new List<Vec2>();
            // From where to where it flies, and the ticks it leaves and lands.
            Vec2 _from, _to;
            long _leave = -1, _land = -1;
            float _nova;
            bool _cut;
            float _turn;

            public float LeftOf(DragonPart part) => _left[(int)part];
            public bool Broken(DragonPart part) => _left[(int)part] <= 0;
            public int Count => _left.Take((int)DragonPart.Chest).Count(l => l <= 0);
            public int Lit => _lit;
            // Its head down within reach of a sword: stunned, or getting over a blow it stooped for.
            public bool Low => Boss.State == BossState.Stun || (Boss.State == BossState.Recover || Boss.State == BossState.Telegraph && Boss.Score != null)
                && Boss.Attack?.Id is string id && (id == DragonClaw || id == DragonBreath || id == DragonHeart || id == StarRain);
            public bool Open => Boss.Phase >= 3 && (Boss.State == BossState.Stun || Boss.Attack?.Id == DragonHeart || Boss.Attack?.Id == RedNova);

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);
            Vec2 On(float ahead, float side) => Boss.Position + DragonOnGround(Boss.BodyWay, ahead, side);

            // ---- Where it is met ----

            public override bool Flown => _land >= 0 && World.Tick >= _leave && World.Tick < _land;
            public override bool Rushing => Flown;
            public override IReadOnlyList<(Vec2 At, float Radius)> Bodies => Rounds();

            List<(Vec2 At, float Radius)> Rounds()
            {
                _bodies.Clear();
                bool low = Low;
                for (int i = 0; i < DragonParts; i++) _bodies.Add((DragonAt(Boss.Position, Boss.BodyWay, i, low), DragonForm[i].Radius));
                foreach (var (ahead, round) in DragonTrunk) _bodies.Add((On(ahead, 0), round));
                return _bodies;
            }

            Vec2 MeetBy(Func<Vec2, (float Far, Vec2 From)> far, Vec2 or, bool swing, Vec2 facing)
            {
                var rounds = Rounds();
                float best = float.MaxValue;
                int met = -1;
                Vec2 stood = or;
                for (int i = 0; i < rounds.Count; i++)
                {
                    if (swing && i == 0 && !Low) continue;
                    var (off, from) = far(rounds[i].At);
                    float gap = off - rounds[i].Radius + (swing && Vec2.Dot(rounds[i].At - from, facing) < 0 ? 3 : 0);
                    // One already broken only where nothing else is as near.
                    if (i < DragonParts && _left[i] <= 0) gap += 0.4f;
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
                float limbs = _left.Take((int)DragonPart.Chest).Select(l => 1 - l).OrderByDescending(l => l).Take(6).Sum() * LimbShare;
                float chest = (1 - _left[(int)DragonPart.Chest]) * ChestShare;
                bool done = _left[(int)DragonPart.Chest] <= 0 && Count >= 6;
                Boss.Health = done ? 0 : Math.Max(1, (int)MathF.Ceiling(Boss.MaxHealth * (1 - limbs - chest) - 0.01f));
                _set = Boss.Health;
                _max = Boss.MaxHealth;
            }

            // Its health was set from outside (a playtest, a test, a phase forced): its parts go the same way, one by one.
            void Follow()
            {
                if (_set < 0 || _max != Boss.MaxHealth)
                {
                    _max = Boss.MaxHealth;
                    if (_set < 0 || Boss.Health >= Boss.MaxHealth) Array.Fill(_left, 1f);
                    _set = Boss.MaxHealth;
                }
                if (Boss.Health >= _set) return;
                float share = (_set - Boss.Health) / (float)Boss.MaxHealth;
                for (int i = 0; i < DragonParts && share > 1e-5f; i++)
                {
                    // The spines, the tail and the claws go before what it fights with.
                    int part = i < 9 ? new[] { 7, 8, 6, 5, 3, 1, 4, 2, 0 }[i] : 9;
                    if (i < 9 && Count >= 6) continue;
                    float whole = part == 9 ? ChestShare : LimbShare, take = Math.Min(_left[part] * whole, share);
                    if (take <= 0) continue;
                    share -= take;
                    _left[part] -= take / whole;
                    if (_left[part] < 1e-4f) Break(part, false);
                }
                SetHealth();
            }

            void Break(int part, bool told = true)
            {
                _left[part] = 0;
                if (part < 9) _scars[part] = true;
                if (part == _lit) _lit = -1;
                if (told) _broke.Add(part);
            }

            // For the playtests: that part broken off it now.
            internal void Force(int part)
            {
                if (part < 0 || part >= (int)DragonPart.Chest || _left[part] <= 0) return;
                Break(part);
                SetHealth();
                Struck(-1);
            }

            public override int? PhaseNow => Math.Min(3, 1 + Count / 3);

            public override Vec2? Told => _met >= 0 && _met < DragonParts ? DragonAt(Boss.Position, Boss.BodyWay, _met, Low) : (Vec2?)null;

            public override bool Takes(ref int amount)
            {
                Follow();
                if (amount >= Boss.MaxHealth)
                {
                    // More than all of it at once (a playtest's blow).
                    Array.Clear(_left, 0, DragonParts);
                    SetHealth();
                    return true;
                }
                int part = _met >= 0 && _met < DragonParts ? _met : -1;
                if (Boss.Phase >= 3)
                {
                    if (part >= 0 && part != 9 && _left[part] > 0) Cut(part, amount);
                    amount = Math.Max(1, (int)MathF.Round(amount * (Open ? 1 : ChestShut)));
                    if (Boss.Attack?.Id == RedNova) _nova += amount / (Boss.MaxHealth * ChestShare);
                    _met = 9;
                    _left[9] -= amount / (Boss.MaxHealth * ChestShare);
                    if (_left[9] <= 1e-4f) _left[9] = 0;
                }
                else
                {
                    if (part < 0 || part == 9 || _left[part] <= 0) part = Nearest(part);
                    if (part == _lit) amount *= 2;
                    _met = part;
                    Cut(part, amount);
                }
                SetHealth();
                return true;
            }

            void Cut(int part, float amount)
            {
                float share = amount / (Boss.MaxHealth * LimbShare);
                _left[part] -= share;
                if (part == _lit && (_litLeft -= share) <= 0) _lit = -1;
                if (_left[part] <= 1e-4f) Break(part);
            }

            // The whole part nearest to where the blow fell.
            int Nearest(int part)
            {
                var at = _met >= 0 && _met < _bodies.Count ? _bodies[_met].At : Boss.Position;
                return Enumerable.Range(0, 9).Where(i => _left[i] > 0).OrderBy(i => Vec2.Distance(DragonAt(Boss.Position, Boss.BodyWay, i, Low), at)).First();
            }

            public override void Struck(int source)
            {
                if (_broke.Count > 0)
                {
                    foreach (int part in _broke)
                    {
                        var at = DragonAt(Boss.Position, Boss.BodyWay, part, Low);
                        World._events.Add(new SimEvent(SimEventType.Impact, Boss.Id, amount: 3, position: at));
                        var scale = World.Loot.Materials.FirstOrDefault(m => m.Id == Boss.Definition.MaterialId);
                        if (scale != null && !Boss.IsDead) World.DropMaterial(scale, World.Scatter(at, 1.5f));
                    }
                    _broke.Clear();
                    // It reels, unless it rears up for a new phase or is at its great blow.
                    if (!Boss.IsDead && Boss.State != BossState.Roar && Boss.Attack?.Warning != AttackWarning.Strong && !Flown) Reel(PartStun);
                }
                if (!_cut && _nova >= NovaNeeds && Boss.Attack?.Id == RedNova && !Boss.IsDead)
                {
                    _cut = true;
                    World._hazards.RemoveAll(h => h.Source == Boss.Id);
                    World._events.Add(new SimEvent(SimEventType.Impact, Boss.Id, amount: 5, position: Boss.Position));
                    Reel(NovaStun);
                }
            }

            void Reel(float seconds)
            {
                World.ClearMarks(Boss);
                World.ForceStun(Boss);
                Boss.StateTicks = Ticks(seconds);
                _aim = null;
            }

            // ---- What it has lost ----

            public override bool Can(BossAttack attack) => attack.Id switch
            {
                DragonDive => !(Broken(DragonPart.LeftWing) && Broken(DragonPart.RightWing)),
                DragonClaw => !(Broken(DragonPart.LeftClaw) && Broken(DragonPart.RightClaw)),
                StarDraw => _lit < 0,
                _ => true,
            };

            public override bool Comes(BossBeat beat)
            {
                // A foot that is broken still falls, but nothing cracks from it.
                if (Is(beat, "left_crack")) return !Broken(DragonPart.LeftClaw);
                if (Is(beat, "right_crack")) return !Broken(DragonPart.RightClaw);
                return true;
            }

            public override (float Size, float Width) Shaped(BossAttack attack, BossBeat beat, float size, float width)
            {
                if (attack.Id == DragonBreath && Is(beat, "neck") && Broken(DragonPart.Head)) return (size * 0.6f, width);
                if (attack.Id == DragonTail && Is(beat, "lash") && Broken(DragonPart.Tail)) return (size * 0.6f, width);
                if (attack.Id == DragonDive && Is(beat, "dive") && (Broken(DragonPart.LeftWing) || Broken(DragonPart.RightWing))) return (size * 0.8f, width);
                // A broken foot falls lighter, and of a broken spine the smaller stones.
                if (Is(beat, "left_paw") && Broken(DragonPart.LeftClaw) || Is(beat, "right_paw") && Broken(DragonPart.RightClaw)) return (size * 0.75f, width);
                if (Is(beat, "shed1") && Broken(DragonPart.Nape) || Is(beat, "shed2") && Broken(DragonPart.Back) || Is(beat, "shed3") && Broken(DragonPart.Rump)) return (size * 0.75f, width);
                return (size, width);
            }

            // ---- Its blows ----

            public override bool Pools => false;

            public override void Begins(BossAttack attack)
            {
                _aim = null;
                _embers.Clear();
                _cut = false;
                _nova = 0;
                if (attack.Id == RedNova) World._props.RemoveAll(p => p.Owner == Boss.Id && p.Kind == PropKind.Boulder);
                if (attack.Id != StarDraw) return;
                var whole = Enumerable.Range(0, 9).Where(i => _left[i] > 0).ToList();
                if (whole.Count == 0 || Boss.Phase >= 3) return;
                _lit = whole[World._random.Next(whole.Count)];
                _litLeft = Math.Min(DrawNeeds, _left[_lit]);
                int spines = new[] { DragonPart.Nape, DragonPart.Back, DragonPart.Rump }.Count(Broken);
                _litUntil = World.Tick + Ticks((World.Players.Count(p => !p.IsDead) > 1 ? DrawSeconds : DrawAlone) + DrawSpine * spines);
            }

            Vec2 Toward(Vec2 at) => (at - Boss.Position).LengthSquared > 0.25f ? (at - Boss.Position).Normalized : Boss.BodyWay;

            // The edges of a chain drawn in to that far out, but the one that is broken.
            IEnumerable<DeviceSpot> Links(float out_, int run, float start)
            {
                const int sides = 6;
                int gone = run * 2 % sides;
                for (int i = 0; i < sides; i++)
                {
                    if (i == gone) continue;
                    var a = Boss.Home + Vec2.FromAngle(start + i * MathF.PI * 2 / sides) * out_;
                    var b = Boss.Home + Vec2.FromAngle(start + (i + 1) * MathF.PI * 2 / sides) * out_;
                    yield return new DeviceSpot(a, (b - a).Normalized, Vec2.Distance(a, b));
                }
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                var way = Toward(target.Position);
                float off = Vec2.Distance(target.Position, Boss.Position);
                if (Is(beat, "left_paw") || Is(beat, "right_paw") || Is(beat, "both_paw"))
                {
                    _aim = _pawWay = way;
                    float side = Is(beat, "left") ? 1.2f : Is(beat, "right") ? -1.2f : 0;
                    _paw = Boss.Position + way * Math.Clamp(off, 3, 8) + new Vec2(-way.Y, way.X) * side;
                    return new[] { new DeviceSpot(_paw, way) };
                }
                if (Is(beat, "left") || Is(beat, "right") || Is(beat, "both")) return new[] { new DeviceSpot(_paw, _pawWay) };
                if (Is(beat, "lash"))
                {
                    _aim = way * -1;
                    return new[] { new DeviceSpot(Boss.Position, way) };
                }
                if (Is(beat, "neck"))
                {
                    // Its body squares up to where it began; the neck does the sweeping.
                    if (run == 0) _aim = _mouthWay = way;
                    return new[] { new DeviceSpot(Boss.Position + _mouthWay * 1.5f, _mouthWay) };
                }
                if (Is(beat, "ember")) return _embers.Select(e => new DeviceSpot(e, way)).ToList();
                if (Is(beat, "maw"))
                {
                    _aim = way;
                    return new[] { new DeviceSpot(Boss.Position, way) };
                }
                if (Is(beat, "dive")) return new[] { new DeviceSpot(Within(target.Position, 5), way) };
                if (Is(beat, "wake")) return new[] { new DeviceSpot(_to, way) };
                if (Is(beat, "chain"))
                {
                    if (run == 0) _pawWay = Vec2.FromAngle(World._random.Next(360) * MathF.PI / 180);
                    return Links(beat.Out + beat.Grow * run, run, _pawWay.Angle + run * 0.35f).Select(l => new DeviceSpot(l.At - l.Way * (beat.Out + beat.Grow * run), l.Way, l.Size)).ToList();
                }
                if (Is(beat, "rock"))
                {
                    float turn = way.Angle + MathF.PI / 4;
                    return Enumerable.Range(0, 4).Select(i => new DeviceSpot(Boss.Home + Vec2.FromAngle(turn + i * MathF.PI / 2) * 8, way)).ToList();
                }
                return Array.Empty<DeviceSpot>();
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "puff") || Is(beat, "flame")) _aim = hazard.Direction;
                if (Is(beat, "dive"))
                {
                    _from = Boss.Position;
                    _to = hazard.Position;
                    _land = hazard.ResolveTick;
                    _leave = Math.Min(_land - 2, World.Tick + Ticks(0.3f));
                    _aim = Toward(_to);
                }
                if (Is(beat, "nova"))
                {
                    hazard.SparedOn = BossFloor.Shaded;
                    foreach (var rock in Rocks())
                        World.AddHazard(Boss, hazard.Cause, HazardShape.Line, rock, (rock - Boss.Home).Normalized, ShadeLong, ShadeWide * 2, 0, hazard.ResolveTick).Safe = true;
                }
            }

            const float ShadeLong = 7, ShadeWide = 1.7f;
            List<Vec2> Rocks() => World.PropsOf(Boss, PropKind.Boulder).Select(p => p.Position).ToList();

            // Behind one of the fallen stones, from the star in the middle.
            public override bool Spares(Hazard hazard, Vec2 at) => Rocks().Any(rock =>
            {
                var way = (rock - Boss.Home).Normalized;
                float along = Vec2.Dot(at - rock, way);
                return along >= -0.2f && along <= ShadeLong && MathF.Abs((at - rock).X * way.Y - (at - rock).Y * way.X) <= ShadeWide;
            });

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "neck") && run % 2 == 1)
                {
                    var at = hazard.Position + hazard.Direction * Math.Min(9, hazard.Size * 0.7f);
                    if (!Boss.Arena.Holds(at, 1.5f)) at = Boss.Arena.Keep(at, 1.5f);
                    _embers.Add(at);
                    World.LayGround(Boss, hazard.Cause, PoolKind.Lava, at, hazard.Direction, 1.4f, 0, 5, Boss.Attack?.Damage ?? 900);
                }
                if (Is(beat, "rock")) World._props.Add(new BossProp(World._nextId++, Boss.Id, PropKind.Boulder, hazard.Position, 1.3f, 0, World.Tick + Ticks(30)));
                // Each burst takes half the stones that stood against it.
                if (Is(beat, "nova"))
                {
                    var stones = World.PropsOf(Boss, PropKind.Boulder).ToList();
                    foreach (var stone in stones.Skip((stones.Count + 1) / 2)) World._props.Remove(stone);
                }
            }

            Vec2 Within(Vec2 at, float limit)
            {
                var from = at - Boss.Home;
                float most = Boss.Arena.Span - limit;
                return from.Length > most ? Boss.Home + from.Normalized * most : at;
            }

            public override void Work(List<Player> fighters)
            {
                Follow();
                if (_lit >= 0 && World.Tick >= _litUntil && fighters.Count > 0)
                {
                    // Not cut away in time: the light it drew bursts out of that part.
                    var at = DragonAt(Boss.Position, Boss.BodyWay, _lit, Low);
                    _lit = -1;
                    var draw = Boss.Definition.Attacks.First(a => a.Id == StarDraw);
                    World.AddHazard(Boss, Cause(Boss, draw), HazardShape.Circle, at, Boss.BodyWay, DrawBlast, 0, Boss.Definition.RoarDamage, World.Tick + Ticks(1.2f));
                }
                if (_land >= 0)
                {
                    if (Boss.State == BossState.Stun || Boss.State == BossState.Roar || Boss.IsDead) _land = -1;
                    else if (World.Tick >= _leave)
                    {
                        float share = Math.Clamp((World.Tick - _leave) / (float)(_land - _leave), 0, 1);
                        Boss.Position = _from + (_to - _from) * (share * share * (3 - 2 * share));
                        if (World.Tick >= _land) _land = -1;
                    }
                }
                else if (Boss.Attack?.Id == RedNova)
                {
                    // To the middle, where its star is to burst.
                    var home = Boss.Home - Boss.Position;
                    float step = 7 * TickSeconds;
                    Boss.Position = home.Length <= step ? Boss.Home : Boss.Position + home.Normalized * step;
                }
                else if (Boss.State != BossState.Dormant && Boss.State != BossState.Enter) Boss.Position = Within(Boss.Position, 5);
                if (Boss.Score == null && Boss.State != BossState.Telegraph) _aim = null;
                if (Boss.State != BossState.Stun) Turn(_aim ?? Boss.Facing, _aim != null ? DragonTurnFast : DragonTurn);
                Place();
                if (Flown) return;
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
                // A heavy body gathers way before it turns and loses it again.
                float want = Math.Clamp(off * 6, -speed * MathF.PI / 180, speed * MathF.PI / 180);
                _turn += (want - _turn) * 0.35f;
                Boss.BodyWay = Vec2.FromAngle(now + _turn * TickSeconds);
            }

            void Place()
            {
                if (_props[0] == null || !World._props.Contains(_props[0]))
                {
                    if (Boss.State == BossState.Dormant) return;
                    World._props.RemoveAll(p => p.Owner == Boss.Id && p.Kind == PropKind.Limb);
                    for (int i = 0; i < DragonParts; i++) World._props.Add(_props[i] = new BossProp(World._nextId++, Boss.Id, PropKind.Limb, Boss.Position, DragonForm[i].Radius, 0) { Order = i });
                }
                bool low = Low, open = Open;
                for (int i = 0; i < DragonParts; i++)
                {
                    var prop = _props[i];
                    prop.Position = DragonAt(Boss.Position, Boss.BodyWay, i, low);
                    prop.Health = Math.Max(0, _left[i]);
                    prop.Broken = _left[i] <= 0;
                    prop.Lit = i == _lit;
                    prop.Bared = i == 0 ? low : i == 9 && open;
                    prop.Flying = Flown;
                }
            }

            public override void Placed()
            {
                if (Boss.Health >= Boss.MaxHealth)
                {
                    // It wakes: whole, but for what was broken off it before in this place.
                    Array.Fill(_left, 1f);
                    _set = _max = Boss.MaxHealth;
                    _lit = -1;
                    _land = -1;
                    for (int i = 0; i < 9; i++) if (_scars[i] && Count < 6) _left[i] = 0;
                    if (Count > 0) SetHealth();
                    if (PhaseNow is int phase && phase > Boss.Phase) Boss.Phase = phase;
                }
                Follow();
                Place();
            }

            public override void Forget()
            {
                _lit = -1;
                _land = -1;
                _aim = null;
                if (Boss.IsDead) Array.Clear(_scars, 0, _scars.Length);
            }
        }
    }
}
