using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The old demon king's own device (Docs/BossPersonality.md): his blows are laid on the way his target walked, so what
    // they draw is drawn by the one they strike.
    //  - BeatFrom.Steps: the prints of the last StepsSeconds of that walk, gap tiles apart, the oldest first; count of them
    //    at once, and the next of them each time the beat comes again. steps:<beat> takes the prints that beat took. A ring
    //    comes from the same count prints each time and only widens;
    //  - BeatAim.Stride: the way the walk went at that print;
    //  - what one has not walked, one's shadow walks for them: on round the throne and slowly away from it;
    //  - a shadow goes over those prints as they burn (PropKind.Shade), so each line is seen to be someone's;
    //  - his spirals turn the way the target has been circling the throne.
    // He himself only beckons from where he stands. Called out of his reach, his shadow stretches to where he will be, and
    // he slides over it. ----
    public sealed partial class World
    {
        // The nearest and the farthest from the throne a shadow walks for one who stood, and how much farther with each tile.
        const float ShadowRoundLeast = 3.4f, ShadowRoundMost = 9.5f, ShadowRoundOut = 0.11f;
        // How long a walk the turning of his spirals is read from, and the least of a turn that counts (in radians).
        const float CircledSeconds = 4, CircledLeast = 0.35f;
        // How long his shadow lies stretched before he slides, how much faster than a walk he then goes, for how long at the
        // most, and how near he comes.
        public const float GlideShadow = 0.5f;
        const float GlidePace = 2.6f, GlideMost = 1.2f, GlideNear = 3.2f;

        static bool OnThrone(Boss boss) => boss.Definition.Arena?.Kind == ArenaKind.Dream;

        // The prints a beat of steps is laid on, the newest first, each with the way it was walked.
        List<(Vec2 At, Vec2 Way)> TrailOf(Boss boss, BeatScore score, BossBeat beat, Player target)
        {
            string key = beat.Of ?? beat.Id;
            if (score.Trails.TryGetValue(key, out var kept)) return kept;
            int most = score.Attack.Beats.Where(b => b.From == BeatFrom.Steps && (b.Of ?? b.Id) == key).Max(PrintsOf);
            return score.Trails[key] = Trail(boss, target, most, beat.Gap, score.Side);
        }

        static int PrintsOf(BossBeat beat) => beat.Shape == HazardShape.Ring ? beat.Count : beat.Count * beat.Again;

        List<(Vec2 At, Vec2 Way)> Trail(Boss boss, Player player, int count, float apart, int side)
        {
            var spots = new List<Vec2> { player.Position };
            if (_walks.TryGetValue(player.Id, out var walk))
                for (int i = walk.Count - 1; i >= 0 && spots.Count < count && walk[i].Tick >= Tick - Ticks(StepsSeconds); i--)
                {
                    float far = Vec2.Distance(walk[i].At, spots[^1]);
                    // Through a door, or put elsewhere: no walk, and nothing before it is.
                    if (far > apart + 4) break;
                    if (far >= apart) spots.Add(walk[i].At);
                }
            var off = spots[^1] - boss.Home;
            float round = Math.Max(ShadowRoundLeast, Math.Min(ShadowRoundMost, off.Length)), angle = (off.LengthSquared > 0.01f ? off : new Vec2(0, -1)).Angle;
            while (spots.Count < count + 1)
            {
                angle -= side * apart / round;
                round = Math.Min(ShadowRoundMost, round + apart * ShadowRoundOut);
                spots.Add(OnHall(boss, Vec2.FromAngle(angle) * round));
            }
            var trail = new List<(Vec2, Vec2)>();
            for (int i = 0; i < count; i++)
            {
                // Between the prints before and after, so a turn is cut and not kinked.
                var way = spots[Math.Max(0, i - 1)] - spots[i + 1];
                trail.Add((spots[i], way.LengthSquared > 0.01f ? way.Normalized : boss.Facing));
            }
            return trail;
        }

        // A place so far off the throne, or as near to that as the hall still has a floor.
        Vec2 OnHall(Boss boss, Vec2 off)
        {
            foreach (float share in new[] { 1, 0.85f, 1.2f, 0.7f, 0.55f, 0.4f })
                if (boss.Arena.Holds(boss.Home + off * share, 0) && Stands(boss.Home + off * share)) return boss.Home + off * share;
            return boss.Home + off;
        }

        void LayTrail(Boss boss, BeatScore score, BossBeat beat, int run, Player target, long lands, Action<Vec2, Vec2, float, float> lay)
        {
            var trail = TrailOf(boss, score, beat, target);
            bool ring = beat.Shape == HazardShape.Ring;
            for (int i = 0; i < beat.Count; i++)
            {
                int print = ring ? i : beat.Again - 1 - run + i * beat.Again;
                if (print >= trail.Count) continue;
                var (spot, went) = trail[print];
                float aim = beat.Aim == BeatAim.Stride ? went.Angle : Facing(boss, score, beat, target, spot);
                var way = Vec2.FromAngle(aim + score.Side * (beat.Turn + beat.Spin * run) * MathF.PI / 180);
                float wider = ring ? beat.Grow * run : 0;
                lay(spot + way * (beat.Out + (ring ? 0 : beat.Grow * run)), way, beat.Size + wider, beat.Width + wider);
            }
            if (run == 0) Retrace(boss, beat, target, trail, lands);
        }

        // The shadows that do it: along the prints as they burn, or one across all of them while they are marked. For rings one
        // stands on each print and stamps.
        void Retrace(Boss boss, BossBeat beat, Player target, List<(Vec2 At, Vec2 Way)> trail, long lands)
        {
            long until = lands + Ticks(beat.Every * (beat.Again - 1) + 0.35f);
            if (beat.Shape == HazardShape.Ring)
            {
                foreach (var (at, _) in trail.Take(beat.Count)) AddShade(boss, target, at, Tick, until, new List<(long, Vec2)> { (Tick, at) });
                return;
            }
            if (beat.Again > 1)
            {
                // One for each line of a run: it is on the print as the line there burns.
                for (int i = 0; i < beat.Count; i++)
                {
                    var stretch = new List<(long Tick, Vec2 At)>();
                    for (int run = 0; run < beat.Again; run++) stretch.Add((lands + Ticks(beat.Every * run), trail[beat.Again - 1 - run + i * beat.Again].At));
                    AddShade(boss, target, stretch[0].At, Tick, until, stretch);
                }
                return;
            }
            var path = new List<(long Tick, Vec2 At)>();
            for (int i = beat.Count - 1; i >= 0; i--) path.Add((Tick + (lands - Tick) * (beat.Count - 1 - i) / Math.Max(1, beat.Count - 1), trail[i].At));
            AddShade(boss, target, path[0].At, Tick, until, path);
        }

        // And over them once more, or over their likeness across the throne (same:, mirror:).
        void RetraceAgain(Boss boss, BeatScore score, BossBeat beat, BossBeat of, Player target, long lands)
        {
            var trail = TrailOf(boss, score, of, target);
            Retrace(boss, of, target, beat.From == BeatFrom.Same ? trail : trail.Select(step => (boss.Home * 2 - step.At, step.Way * -1)).ToList(), lands);
        }

        // Which way round the throne someone has been going of late: 1 as angles grow, -1 against them, 0 for neither.
        int Circled(Boss boss, int player)
        {
            if (!_walks.TryGetValue(player, out var walk)) return 0;
            float turned = 0;
            for (int i = 1; i < walk.Count; i++)
            {
                if (walk[i].Tick < Tick - Ticks(CircledSeconds)) continue;
                Vec2 was = walk[i - 1].At - boss.Position, now = walk[i].At - boss.Position;
                if (was.LengthSquared < 0.25f || now.LengthSquared < 0.25f || Vec2.Distance(was, now) > 4) continue;
                turned += MathF.Atan2(was.X * now.Y - was.Y * now.X, Vec2.Dot(was, now));
            }
            return turned > CircledLeast ? 1 : turned < -CircledLeast ? -1 : 0;
        }

        // Closing in: he stands while his shadow stretches toward where he will be, then slides there over it.
        void GlideOver(Boss boss, Player target)
        {
            if (Tick > boss.GlideUntil)
            {
                var way = target.Position - boss.Position;
                boss.GlideTo = target.Position - (way.LengthSquared > 0.01f ? way.Normalized : boss.Facing) * GlideNear;
                boss.GlideStarts = Tick + Ticks(GlideShadow);
                boss.GlideUntil = boss.GlideStarts + Ticks(GlideMost);
            }
            var left = boss.GlideTo - boss.Position;
            if (left.LengthSquared > 1e-6f) boss.Facing = left.Normalized;
            if (Tick < boss.GlideStarts) return;
            float step = boss.Definition.Speed * GlidePace * MoveTempo(boss.Phase) * RageSpeed(boss) * SlowFactor(boss) * TickSeconds;
            if (left.Length <= step) boss.GlideUntil = Tick;
            MoveBoss(boss, left.Length <= step ? left : left.Normalized * step);
        }
    }
}
