using System;

namespace Game.Core
{
    // The mirror between the gate twins (EB1, Docs/BossPersonality.md): the line down the middle of their hall parts the
    // frozen half from the burning one, and what one of them lays on its side comes up on the other's side too, left for
    // right, in the other's colour (BeatFrom.Glass). Whoever steps out of the one has to know where its likeness falls.
    // Here too is how each of them moves: Frost in short slides, Ember in long strides, the two face to face for the cut
    // they share and back to back, turning, for their finishers.
    public sealed partial class World
    {
        // The cut they make face to face, how far from the one between them each stands, and the time to get there.
        public const string GlassCut = "frost_sweep";
        const float GlassStand = 4.2f, GlassLeap = 0.35f;
        // A colour laid on the other's half goes out sooner than on its own.
        public const float TintShort = 2.3f;
        // The least of the cord's length left as it winds up.
        const float WoundLeast = 0.5f;
        // How far from the middle the two stand back to back, and how fast they turn.
        const float VowStand = 0.8f, VowTurning = 1.1f;
        // A slide or a stride and the moment before the next, and how much of the ground is covered in it.
        const float SlideBeat = 0.8f, SlidePart = 0.4f, StrideBeat = 0.66f, StridePart = 0.6f;

        public static float TintLasts(bool fire, float fromMiddle) => fire == fromMiddle >= 0 ? TintSeconds : TintShort;

        static Vec2 InGlass(Boss boss, Vec2 at) => new Vec2(boss.Home.X * 2 - at.X, at.Y);

        static bool FaceToFace(Boss boss, BossAttack attack) => boss.Twin != null && attack.Id == GlassCut;

        // What they lay from a way off, and how far that is: too near, its marks leave no walking out of them. Come up to
        // whoever they are after as they rested (CloseIn), they leap back to there as they begin.
        static bool TakesRoom(Boss boss, BossAttack attack) => boss.Twin != null && attack.Id is "mirror_step" or "ember_sweep" or "ember_spiral";
        const float TwinRoom = 5, FarRoom = 8;

        // Each to its own side of the one between them, in the hall.
        void TakeStand(Boss boss, BossAttack attack, BeatScore score)
        {
            if (TakesRoom(boss, attack))
            {
                boss.Stand = BackOff(boss, FindPlayer(boss.TargetId)?.Position ?? boss.Position, attack.Shape == AttackShape.Swap && boss.IsSecond ? FarRoom : TwinRoom);
                score.End = boss.Stand;
                if (Vec2.Distance(boss.Stand, boss.Position) > 0.05f) boss.Rides.Add(new TwinRide { From = boss.Position, To = boss.Stand, Starts = Tick, Lands = Tick + Ticks(GlassLeap) });
                return;
            }
            if (!FaceToFace(boss, attack)) return;
            float radius = boss.Definition.Radius;
            if (!boss.IsSecond)
            {
                var between = FindPlayer(boss.TargetId)?.Position ?? boss.Position;
                var off = new Vec2(GlassStand, 0);
                // Against a wall the two shift over together.
                between += boss.Arena.Keep(between + off, radius) - (between + off);
                between += boss.Arena.Keep(between - off, radius) - (between - off);
                boss.Stand = between - off;
                boss.Twin.Stand = between + off;
            }
            boss.Rides.Add(new TwinRide { From = boss.Position, To = boss.Stand, Starts = Tick, Lands = Tick + Ticks(GlassLeap) });
        }

        // Ember's steps: its body comes down on each print as it lands, and the next goes on from there.
        static bool Strides(Boss boss, BossBeat beat) => Tints(boss) && Is(beat, "step");

        void Stride(Boss boss, BeatScore score, Vec2 at, long lands)
        {
            var to = boss.Arena.Keep(at, boss.Definition.Radius);
            boss.Rides.Add(new TwinRide { From = boss.Rides.Count > 0 ? boss.Rides[boss.Rides.Count - 1].To : boss.Position, To = to, Starts = lands - Ticks(RideSeconds), Lands = lands });
            score.End = to;
        }

        // Frost goes in slides that stop short; Ember in long strides, a beat between each.
        float TwinGait(Boss boss)
        {
            if (boss.Twin == null) return 1;
            float beat = boss.IsSecond ? StrideBeat : SlideBeat, part = boss.IsSecond ? StridePart : SlidePart;
            return Tick * TickSeconds % beat < beat * part ? 1 / part : 0;
        }

        // ---- Back to back in the middle ----

        static Vec2 VowFacing(Boss boss) => Vec2.FromAngle(boss.Lead.VowTurn + (boss.IsSecond ? 0 : MathF.PI));

        static Vec2 VowSpot(Boss boss) => boss.Home + VowFacing(boss) * VowStand;

        // While what they swore still falls they turn as one, each guarding the other's back.
        void TurnBackToBack(Boss boss)
        {
            var twin = boss.Twin;
            if (boss.Score == null || boss.Score.Attack.Warning != AttackWarning.Strong || !Standing(twin) || twin.Score?.Attack.Id != boss.Score.Attack.Id) return;
            if (Math.Max(boss.Score.Ends, twin.Score.Ends) <= Tick) return;
            boss.VowTurn += boss.Score.Side * VowTurning * TickSeconds;
            foreach (var body in new[] { boss, twin })
            {
                body.Position = VowSpot(body);
                body.Facing = VowFacing(body);
            }
        }
    }
}
