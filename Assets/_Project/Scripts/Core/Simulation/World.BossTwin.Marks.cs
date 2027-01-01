using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a player bears from the pair of the gate (EB1, Docs/BossRework.md 4.2): the colour that last struck them.
    public enum BrandKind : byte
    {
        None,
        Cold,
        Fire,
    }

    // The pair's colours (EB1, Docs/BossRework.md 4.2). A blow of theirs brands who it strikes with its colour and leaves
    // that colour on the ground for a while. Struck again by the colour one bears, the brand bursts, on whoever stands
    // near too; the ground of the other colour takes it off. The vow brands everyone (World.GateTwins.Ultimates.cs).
    public sealed partial class World
    {
        public const float BrandSeconds = 8;
        // What bursts: this share of the blow more for the one who bears it, this much for each within reach.
        public const float BrandBurst = 0.25f, BrandSpread = 0.5f, BrandReach = 2.8f;
        // How long their colours stay on the ground; how many of the last blows a beat may come again from (BeatFrom.Floor).
        public const float TintSeconds = 3;
        const int TintSpots = 3;
        // A blow wider than this leaves its colour in patches this big, the bigger it is the more of them.
        const float TintWide = 3.4f, TintPatch = 1.9f;
        // The vow of the gate, the wheel of embers, and the cut the two make together.
        public const string DoorVow = "door_vow", EmberWheel = "ember_spiral", TwinHalves = "ice_and_ash";
        // A wing of fire is no shorter than this, however near the ice.
        const float WingLeast = 1.6f;
        // The Cue's Amount as a brand bursts (from the player).
        public const int CueBrandBurst = 23;

        internal sealed class TwinTint
        {
            // When each tile's colour goes, and the last blows that left any.
            public long[] Until;
            public readonly List<(Vec2 At, long Until, bool Fire)> Spots = new List<(Vec2, long, bool)>();
            // The vow (World.GateTwins.Ultimates.cs): when each door yet to turn the brands over shuts, and who has traded since the last.
            public readonly List<long> Doors = new List<long>();
            public readonly HashSet<int> Traded = new HashSet<int>();
        }

        static bool Tints(Boss boss) => boss?.Twin != null;

        static byte TintOf(Boss boss) => boss.IsSecond ? BossFloor.Embers : BossFloor.Frost;
        static BrandKind BrandOf(Boss boss) => boss.IsSecond ? BrandKind.Fire : BrandKind.Cold;
        static BrandKind Other(BrandKind brand) => brand == BrandKind.Cold ? BrandKind.Fire : BrandKind.Cold;

        bool Vowing(Boss boss) => Swears(boss.Lead) || Swears(boss.Lead.Twin);
        bool Swears(Boss body) => body.Score is BeatScore vow && vow.Attack.Id == DoorVow && vow.Ends >= Tick;

        // ---- The ground ----

        void TintTile(Boss boss, BossFloor floor, int x, int y, byte colour, long until)
        {
            var tint = boss.Lead.Tint ??= new TwinTint();
            tint.Until ??= new long[floor.Width * floor.Height];
            floor.Set(x, y, colour);
            int i = (y - floor.Bottom) * floor.Width + x - floor.Left;
            if (i >= 0 && i < tint.Until.Length) tint.Until[i] = until;
        }

        // What a blow of theirs that has landed leaves (UpdateHazards).
        void TintUnder(Hazard hazard)
        {
            if (hazard.SparedOn == ByBrand && FindBoss(hazard.Source) is Boss vowed) LeaveLight(vowed, hazard);
            // A storm leaves the ground as it was: who it spares stands on the other's colour.
            if (hazard.Safe || hazard.SparedOn != BossFloor.Clean || FindBoss(hazard.Source) is not Boss boss || !Tints(boss) || boss.IsDead) return;
            var floor = FloorOf(boss.Lead);
            // Harmless as it may be, the first mirror of ice is one to come again from.
            if (hazard.Shape == HazardShape.Circle && hazard.Size <= TintWide)
            {
                var spots = (boss.Lead.Tint ??= new TwinTint()).Spots;
                spots.Add((hazard.Position, Tick + Ticks(TintSeconds), boss.IsSecond));
            }
            if (hazard.Damage <= 0) return;
            var struck = floor.Within(at => hazard.Contains(at, TintInset(hazard)));
            bool whole = WholeTint(hazard);
            var attack = boss.Attack?.Id;
            // The vow's own light is all the colour there is while it lasts.
            if (Vowing(boss)) return;
            if (!whole && attack != TwinHalves && struck.Count > 0)
            {
                var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 8300 + (ulong)hazard.Id);
                var middles = Enumerable.Range(0, 2 + struck.Count / 30).Select(_ => struck[roll.Next(struck.Count)]).Select(t => TileMap.Center(t.X, t.Y)).ToList();
                struck.RemoveAll(t => middles.All(m => Vec2.Distance(m, TileMap.Center(t.X, t.Y)) > TintPatch));
            }
            foreach (var (x, y) in struck) TintTile(boss, floor, x, y, TintOf(boss), Tick + Ticks(TintLasts(boss.IsSecond, x + 0.5f - boss.Home.X)));
        }

        // ---- The storm that the other's colour spares from ----

        // Beats of theirs are told apart by how their ids begin: "twin" is laid by the other of the pair, in its colour;
        // "storm" strikes everyone but those on that colour; both only while the other stands, and "lone" in their place
        // while it lies.
        // The vein eater's wait for the ore in him (World.VeinEater.cs).
        static bool Comes(Boss boss, BossBeat beat) => OreAllows(boss, beat) && boss.Device?.Comes(beat) != false && (!Tints(boss)
            || (Is(beat, "twin") || Is(beat, "storm") ? Standing(boss.Twin) : !Is(beat, "lone") || !Standing(boss.Twin)));

        static bool Storms(Boss boss, BossBeat beat) => Tints(boss) && Is(beat, "storm");

        // Whose blow a beat is, and as what it is drawn and told: the other's own beat of that shape.
        static (Boss Hand, int Cause, byte Beat) LaidBy(Boss boss, BossAttack attack, BossBeat beat)
        {
            // A finisher's in the name of the other's row of the same finisher.
            if (Tints(boss) && Is(beat, "twin") && attack.Warning == AttackWarning.Strong && boss.Twin.Definition.Attacks.FirstOrDefault(a => a.Id == attack.Id) is BossAttack shared
                && shared.Beats.FirstOrDefault(b => b.Shape == beat.Shape) is BossBeat its) return (boss.Twin, Cause(boss.Twin, shared), (byte)its.Index);
            if (Tints(boss) && Is(beat, "twin"))
                foreach (var own in boss.Twin.Definition.Attacks)
                    if (!own.Joint && own.Beats.FirstOrDefault(b => b.Shape == beat.Shape && !Is(b, "twin") && !Is(b, "storm")) is BossBeat same) return (boss.Twin, Cause(boss.Twin, own), (byte)same.Index);
            return (boss, Cause(boss, attack), (byte)beat.Index);
        }

        // Whether the ground there keeps one from it: coloured by the other until it lands, or about to be by a mark that
        // lands first.
        public bool TintSpares(Hazard hazard, Vec2 at, Player player = null)
        {
            if (hazard.SparesLying && OnFallen(hazard.Source, at)) return true;
            if (hazard.SparedOn == ByBrand) return LightSpares(hazard, at, player);
            if (hazard.SparedOn == BossFloor.Clean || FindBoss(hazard.Source) is not Boss boss) return false;
            // Behind the lava titan's stones (World.LavaTitan.cs).
            if (hazard.SparedOn == BossFloor.Shaded) return boss.Device?.Spares(hazard, at) == true;
            var floor = FloorOf(boss.Lead);
            int x = TileMap.Cell(at.X), y = TileMap.Cell(at.Y);
            // The vein eater's rising ground: what fell in stays down, for as long as it shows (World.VeinEater.Ultimates.cs).
            if (hazard.SparedOn == BossFloor.Dug) return floor.At(x, y) == BossFloor.Dug;
            if (floor.At(x, y) == hazard.SparedOn && boss.Lead.Tint?.Until is long[] until)
            {
                int i = (y - floor.Bottom) * floor.Width + x - floor.Left;
                if (i >= 0 && i < until.Length && until[i] > hazard.ResolveTick) return true;
            }
            var middle = TileMap.Center(x, y);
            return floor.Holds(x, y) && _hazards.Any(h => h.Beat != 0 && h.Damage > 0 && h.Source == boss.Twin?.Id && h.ResolveTick < hazard.ResolveTick && h.SparedOn == BossFloor.Clean
                && WholeTint(h) && h.Contains(middle, TintInset(h)));
        }

        static float TintInset(Hazard hazard) => hazard.Shelters ? -0.45f : -0.15f;

        // A blow small enough to leave its colour all over where it struck.
        static bool WholeTint(Hazard hazard) => hazard.Shape == HazardShape.Line && hazard.Width <= TintWide || hazard.Shape == HazardShape.Circle && hazard.Size <= TintWide;

        // A wall of ash leaves embers where it passes, not everywhere.
        void TintWaves(Boss boss)
        {
            if (Tick % 3 != 0) return;
            foreach (var wave in _hazards)
            {
                if (wave.Shape != HazardShape.Wave || wave.Source != boss.Id || Tick < wave.StartTick) continue;
                var front = WaveFront(wave.Position, wave.Direction, wave.Size, wave.StartTick, wave.ResolveTick, Tick);
                var side = new Vec2(-wave.Direction.Y, wave.Direction.X);
                var floor = FloorOf(boss.Lead);
                foreach (var (x, y) in floor.Within(at => MathF.Abs(Vec2.Dot(at - front, wave.Direction)) <= 0.6f && MathF.Abs(Vec2.Dot(at - wave.Position, side)) > wave.Width / 2))
                    if ((x * 7 + y * 13 + wave.Id) % 3 == 0) TintTile(boss, floor, x, y, TintOf(boss), Tick + Ticks(TintSeconds * 0.6f));
            }
        }

        // Every tick of the fight, once for the two: the wall's embers, what has cooled, and the brands walked off.
        void WorkTint(Boss boss)
        {
            if (!Tints(boss)) return;
            Ride(boss);
            TintWaves(boss);
            if (boss.IsSecond) return;
            CircleTwins(boss);
            TurnBackToBack(boss);
            WorkVow(boss);
            var floor = boss.Floor;
            if (boss.Tint is TwinTint tint)
            {
                tint.Spots.RemoveAll(s => s.Until <= Tick);
                if (floor != null && floor.Spoilt > 0 && tint.Until != null)
                    for (int i = 0; i < tint.Until.Length; i++)
                    {
                        if (tint.Until[i] == 0 || tint.Until[i] > Tick) continue;
                        tint.Until[i] = 0;
                        floor.Set(floor.Left + i % floor.Width, floor.Bottom + i / floor.Width, BossFloor.Clean);
                    }
            }
            if (floor == null || Vowing(boss)) return;
            foreach (var player in _players)
            {
                var brand = player.Afflictions.Brand;
                if (brand == BrandKind.None || player.IsDead) continue;
                if (floor.At(player.Position) == (brand == BrandKind.Cold ? BossFloor.Embers : BossFloor.Frost)) player.Afflictions.Unbrand();
            }
        }

        // The last spots of a body's own colour, the newest first (BeatFrom.Floor); its target with none.
        Vec2[] TintedSpots(Boss boss, Player target)
        {
            var spots = boss.Lead.Tint?.Spots.Where(s => s.Fire == boss.IsSecond && s.Until > Tick).Reverse().Select(s => s.At).Take(TintSpots).ToArray();
            return spots == null || spots.Length == 0 ? new[] { target.Position } : spots;
        }

        // How far a wing of fire reaches before it meets ice.
        float WingUntilIce(Boss boss, Vec2 at, Vec2 way, float size)
        {
            var floor = boss.Lead.Floor;
            if (floor == null) return size;
            for (float along = WingLeast; along < size; along += 0.5f)
                if (floor.At(at + way * along) == BossFloor.Frost) return along;
            return size;
        }

        // ---- The brand ----

        // A blow of theirs has struck someone (dealt is what it did; nothing for one it missed or that rolled).
        void Brand(Player player, int source, int damage, int dealt, int cause, BrandKind? colour = null)
        {
            if (dealt <= 0 || FindBoss(source) is not Boss boss || !Tints(boss) || player.IsDead) return;
            var brand = colour ?? BrandOf(boss);
            var bears = player.Afflictions;
            // The vow brands by its own rule (WorkVow).
            if (Vowing(boss)) return;
            if (bears.Brand != brand)
            {
                bears.SetBrand(brand, Ticks(BrandSeconds));
                return;
            }
            bears.Unbrand();
            _events.Add(new SimEvent(SimEventType.Cue, player.Id, amount: CueBrandBurst, direction: new Vec2(brand == BrandKind.Fire ? 1 : -1, 0), position: player.Position));
            HurtPlayer(player, source, Math.Max(1, (int)MathF.Round(damage * BrandBurst)), cause, ground: true);
            foreach (var near in _players)
                if (near != player && !near.IsDead && Vec2.Distance(near.Position, player.Position) <= BrandReach + PlayerRadius)
                    HurtPlayer(near, source, Math.Max(1, (int)MathF.Round(damage * BrandSpread)), cause);
        }

        // For the tests: a round blow of theirs there, landing in a moment.
        internal void LayFor(Boss boss, Vec2 at, float size, int damage) =>
            _hazards.Add(new Hazard(_nextId++, boss.Id, 0, HazardShape.Circle, at, boss.Facing, size, 0, damage, Tick, Tick + Ticks(0.2f)));

        // ---- The slide from wall to wall (BeatFrom.End) ----

        internal sealed class TwinRide
        {
            public Vec2 From, To;
            public long Starts, Lands;
        }

        const float RideSeconds = 0.22f, BackToBack = 1.3f;
        // How far past the one it is after a slide of Frost's goes: it stops where it can be walked up to.
        const float SlidePast = 3.5f;

        // What the two beat together comes from where the first stands, not from two places.
        static Vec2 BeatsFrom(Boss boss, BossAttack attack) => FaceToFace(boss, attack) || TakesRoom(boss, attack) && attack.Shape == AttackShape.Beats ? boss.Stand : boss.IsSecond && attack.Base.Joint && attack.Shape == AttackShape.Beats ? boss.Lead.Position : boss.Position;

        static bool Slides(BossAttack attack) => attack.Beats.Any(b => b.From == BeatFrom.End && b.Shape == HazardShape.Line);

        // How far the ground reaches from there, a body's width short of the wall.
        static float ToWall(Boss boss, Vec2 at, Vec2 way, float most)
        {
            float far = 0;
            for (float along = 0.5f; along <= most; along += 0.5f)
                if (boss.Arena.Holds(at + way * along, -boss.Definition.Radius)) far = along;
                else if (far > 0) break;
            return Math.Max(2, far);
        }

        void Ride(Boss boss)
        {
            var rides = boss.Rides;
            if (rides.Count == 0) return;
            if (boss.State != BossState.Telegraph && boss.State != BossState.Recover)
            {
                rides.Clear();
                return;
            }
            var ride = rides[0];
            if (Tick < ride.Starts)
            {
                if ((ride.To - ride.From).LengthSquared > 1e-6f) boss.Facing = (ride.To - ride.From).Normalized;
                return;
            }
            float done = Math.Min(1, (Tick - ride.Starts + 1) / (float)Math.Max(1, ride.Lands - ride.Starts));
            boss.Position = boss.Arena.Keep(ride.From + (ride.To - ride.From) * done, boss.Definition.Radius);
            if (done >= 1) rides.RemoveAt(0);
        }

        // ---- The cord that sweeps the ground ----

        // How fast the two go round while the cord is between them, and how near the wall.
        const float CircleTurn = 0.8f, CircleInset = 1.9f;

        // Where each stands to go round: the two ends of the line through the middle nearest to where they are.
        static Vec2 CircleSpot(Boss boss, float angle)
        {
            var way = Vec2.FromAngle(boss.IsSecond ? angle + MathF.PI : angle);
            return boss.Arena.Keep(boss.Home + way * Math.Min(CircleMost, Math.Max(3, boss.Arena.Reach(way) - CircleInset)) * boss.Lead.CordLeft, boss.Definition.Radius);
        }

        const float CircleMost = 7.5f;

        // While the cord's line is shown they glide out to its ends; once it is stretched they go round with it.
        void CircleTwins(Boss boss)
        {
            if (boss.Attack?.Shape != AttackShape.Cord || !Standing(boss.Twin)) return;
            var bodies = new[] { boss, boss.Twin };
            if (boss.State == BossState.Telegraph)
            {
                boss.CordLeft = 1;
                foreach (var body in bodies)
                {
                    var way = CircleSpot(body, boss.CircleAngle) - body.Position;
                    float step = Math.Max(GlideSpeed * TickSeconds, way.Length / Math.Max(1, boss.StateTicks));
                    body.Position = way.Length <= step ? CircleSpot(body, boss.CircleAngle) : body.Position + way.Normalized * step;
                }
                return;
            }
            if (boss.State != BossState.Recover || !(_hazards.FirstOrDefault(h => h.Shape == HazardShape.Cord && h.Source == boss.Id) is Hazard cord)) return;
            // The first half of its time the cord winds up, the two drawn in by it; then it runs out again the other way.
            float run = (Tick - cord.StartTick) / (float)Math.Max(1, cord.ResolveTick - cord.StartTick);
            boss.CordLeft = 1 - (1 - WoundLeast) * (1 - Math.Abs(1 - 2 * run));
            boss.CircleAngle += (run < 0.5f ? 1 : -1) * boss.CircleSide * CircleTurn * TickSeconds;
            foreach (var body in bodies)
            {
                body.Position = CircleSpot(body, boss.CircleAngle);
                body.Facing = (boss.Home - body.Position).Normalized;
            }
        }
    }
}
