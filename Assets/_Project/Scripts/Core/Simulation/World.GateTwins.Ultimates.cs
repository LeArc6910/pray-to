using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The gate twins' two finishers (Docs/BossUltimate.md). Both are laid by the first of them, the second's marks in its
    // name (the beats whose ids begin with "twin", drawn as its rows of the same shape), so that they are one blow of the
    // two; the second's own rows only say what its marks look like, for they never come while both stand.
    //
    // frost_mirror: a night of snow and a night of ash with a cracked glass between them. Slanted shafts of frost fall over
    // the whole hall and leave narrow ways between; what was safe is safe again in the glass, left for right, for the
    // embers that follow fall where the frost's likeness lies. The crack down the middle strikes along with them, and an
    // icicle on the head comes back out of the glass as a cinder where one would have stood. At the last both nights fall
    // at once, and only where the ways of the one cross those of the other, on the crack itself, is there room; and the
    // glass breaks out from it over half the hall a moment after, too wide to be walked out of: it is rolled.
    //
    // door_vow: the black gate shuts on the whole hall, again and again. Light falls in through its cracks, blue and red
    // by turns round the hall: the light of the colour one does not bear spares (ByBrand), and every time it shuts everyone's
    // brand turns over. The cracks get narrower, and the light of the last stays on the floor. Every other fighter swears
    // the other colour, and two who touch trade theirs, once between two doors.
    public sealed partial class World
    {
        public const string FrostMirror = "frost_mirror";
        public const float MirrorBrokenSeconds = 3, VowBrokenSeconds = 5;
        // What a door is spared by (Hazard.SparedOn): the light of the colour one does not bear.
        internal const byte ByBrand = 255;
        // How many shafts of each colour a shut gate lets in, and how near two must come to trade their brands.
        public const int VowShafts = 3;
        public const float VowTrade = 1.1f;

        static partial void GateTwinsUltimates(UltimateBook book)
        {
            book.Add("gate_twins", FrostMirror, new UltimateRule { Last = "break", Anew = new[] { "bars2", "bars3", "last" }, DownSeconds = MirrorBrokenSeconds, Broken = BothFall });
            book.Add("gate_twins", DoorVow, new UltimateRule { Last = "door9", Anew = new[] { "door4", "door7" }, DownSeconds = VowBrokenSeconds, Broken = BothFall });
        }

        // The two swore it together, and go down together.
        static bool BothFall(World world, Boss boss, int struck, int party)
        {
            if (struck > party / 2) return false;
            var twin = boss.Twin;
            if (!Standing(twin)) return true;
            world.ForceStun(twin);
            if (twin.State == BossState.Stun) twin.StateTicks = Ticks(UltimateOf(boss.Definition.Id, boss.Attack.Id).DownSeconds);
            return true;
        }

        // The other stays by the first until the last of it has fallen.
        static void StayTogether(Boss boss)
        {
            if (boss.Score == null || boss.Twin.Score == null) return;
            boss.Twin.Score.Ends = Math.Max(boss.Twin.Score.Ends, boss.Score.Ends);
        }

        // Whether a body is still about a finisher of the two, its wind-up over.
        static bool Finishes(Boss boss) => boss.State == BossState.Recover && boss.Score?.Attack.Warning == AttackWarning.Strong && boss.Attack == boss.Score.Attack;

        // ---- The doors ----

        static bool Shuts(Boss boss, BossAttack attack, BossBeat beat) => attack.Id == DoorVow && Tints(boss) && Is(beat, "door");

        // Which light falls there, looking out from the middle (off) at a door that shuts this way: the first shaft of the
        // ice lies along the way, the embers' halfway between two of the ice's. None between them.
        public static BrandKind VowLight(Vec2 off, Vec2 way, float wide)
        {
            float apart = 180f / VowShafts;
            float turn = (off.Angle - way.Angle) * 180 / MathF.PI;
            int nearest = (int)MathF.Round(turn / apart);
            if (off.LengthSquared < 0.01f || MathF.Abs(turn - nearest * apart) > wide / 2) return BrandKind.None;
            return nearest % 2 == 0 ? BrandKind.Cold : BrandKind.Fire;
        }

        // How wide a door's shafts are, in degrees: the sheet's fan.
        public static float VowWide(BossAttack vow, int beat) => vow.BeatAt(beat)?.Fan ?? 0;

        void ShutDoor(Boss boss, Hazard door)
        {
            door.SparedOn = ByBrand;
            (boss.Lead.Tint ??= new TwinTint()).Doors.Add(door.ResolveTick);
        }

        // What light the last of the doors let in lies on the floor for a while after it: frost where it was blue, embers where
        // it was red. It takes the brand off whoever it spared, and either of them has the other's colour to storm around.
        void LeaveLight(Boss boss, Hazard door)
        {
            var vow = boss.Definition.Attacks.First(a => a.Id == DoorVow);
            if (vow.BeatAt(door.Beat)?.Id != UltimateOf(boss.Definition.Id, DoorVow).Last) return;
            var floor = FloorOf(boss.Lead);
            foreach (var (x, y) in floor.Within(at => (at - door.Position).Length > door.Width))
            {
                var light = VowLight(TileMap.Center(x, y) - door.Position, door.Direction, VowWide(vow, door.Beat));
                if (light != BrandKind.None) TintTile(boss, floor, x, y, light == BrandKind.Cold ? BossFloor.Frost : BossFloor.Embers, Tick + Ticks(TintSeconds));
            }
        }

        // Whether a door spares someone standing there: by the brand they will bear as it shuts, of whoever is asked about
        // (the one the pair is after, if no one is).
        bool LightSpares(Hazard door, Vec2 at, Player player)
        {
            if (!(FindBoss(door.Source) is Boss boss)) return false;
            player ??= FindPlayer(boss.Lead.TargetId);
            var brand = player?.Afflictions.Brand ?? BrandKind.None;
            if (brand == BrandKind.None) return false;
            if (boss.Lead.Tint is TwinTint tint && tint.Doors.Count(d => d < door.ResolveTick) % 2 == 1) brand = Other(brand);
            return VowLight(at - door.Position, door.Direction, VowWide(boss.Definition.Attacks.First(a => a.Id == DoorVow), door.Beat)) == Other(brand);
        }

        // The vow is begun: they bear the ice and the embers by turns, the first the ice, and the floor is wiped of both.
        void SwearVow(Boss boss, List<Player> fighters)
        {
            int turn = 0;
            foreach (var player in fighters.OrderBy(p => p.Id)) player.Afflictions.SetBrand(turn++ % 2 == 0 ? BrandKind.Cold : BrandKind.Fire, Ticks(BrandSeconds));
            var tint = boss.Lead.Tint ??= new TwinTint();
            // Its first door is already up.
            tint.Doors.RemoveAll(d => d <= Tick);
            tint.Traded.Clear();
            if (tint.Until == null) return;
            for (int i = 0; i < tint.Until.Length; i++) if (tint.Until[i] > Tick) tint.Until[i] = Tick;
        }

        // Every tick of it, before anything lands: a door that has shut turns every brand over, and two of different brands
        // who touch have each other's.
        void WorkVow(Boss boss)
        {
            if (!(boss.Tint is TwinTint tint)) return;
            if (!Vowing(boss) || boss.Attack != boss.Score.Attack)
            {
                tint.Doors.Clear();
                return;
            }
            var sworn = _players.Where(p => !p.IsDead && boss.Arena.Holds(p.Position, ArenaMargin)).ToList();
            foreach (var late in sworn.Where(p => p.Afflictions.Brand == BrandKind.None)) late.Afflictions.SetBrand(BrandKind.Cold, Ticks(BrandSeconds));
            if (tint.Doors.RemoveAll(d => d < Tick) % 2 == 1)
            {
                tint.Traded.Clear();
                foreach (var player in sworn) player.Afflictions.SetBrand(Other(player.Afflictions.Brand), Ticks(BrandSeconds));
            }
            for (int i = 0; i < sworn.Count; i++)
                for (int j = i + 1; j < sworn.Count; j++)
                {
                    Player one = sworn[i], other = sworn[j];
                    if (one.Afflictions.Brand == other.Afflictions.Brand || tint.Traded.Contains(one.Id) || tint.Traded.Contains(other.Id)
                        || Vec2.Distance(one.Position, other.Position) > VowTrade) continue;
                    var had = one.Afflictions.Brand;
                    one.Afflictions.SetBrand(other.Afflictions.Brand, Ticks(BrandSeconds));
                    other.Afflictions.SetBrand(had, Ticks(BrandSeconds));
                    tint.Traded.Add(one.Id);
                    tint.Traded.Add(other.Id);
                }
        }
    }
}
