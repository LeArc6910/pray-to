using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The old demon king's two finishers (Docs/BossUltimate.md).
    //
    // mirror_crown: the throne stands among broken mirrors, and what is done on one side is done on the other. The crown
    // comes down over the hall and its fighters, and over the far side of them (crown, head, inner, over); then one's own
    // shadow after one, and its likeness (chase, chased). Then the mirror cracks right under one's feet, through the whole
    // hall, and breaks half by half (split, other): there is no walking around it, one crosses to the broken half with a
    // roll. On its heels the whole of the way one has just walked, its likeness across the throne, and in the third phase
    // the rim (road, cross, rim), and the crown closes over the rest of it (last, close). Each of the three is a blow of
    // its own.
    //
    // dawn: three nights, each a blow of its own, and nothing but the light of the child's lantern spares one. Her light is
    // less each time (LanternLight), never twice in one place (NightBefore), and as she runs on the way one came burns black
    // (fire, fire2). From the second night one's own shadow is at the light first and burns there (ShadeInLight): the rim is
    // left the second time, the third time nothing, and one rolls in between the two. After the last night one's feet blow
    // up (heel), the walk is after one still (after) and burns out (embers).
    public sealed partial class World
    {
        const string MirrorCrown = "mirror_crown", DawnComes = "dawn";
        public const float MirrorCrownBrokenSeconds = 3, DawnBrokenSeconds = 5;
        // Her light, night by night, as a share of the attack's radius.
        static readonly float[] LanternLight = { 0.92f, 0.84f, 0.76f };
        // The next lantern is not lit so near the walk that is about to burn, if there is anywhere else.
        const float LanternOffWalk = 2.4f;

        static partial void OldDemonKingUltimates(UltimateBook book)
        {
            book.Add("old_demon_king", MirrorCrown, new UltimateRule { Last = "close", Anew = new[] { "chase", "split" }, DownSeconds = MirrorCrownBrokenSeconds });
            book.Add("old_demon_king", DawnComes, new UltimateRule { Last = "embers", DownSeconds = DawnBrokenSeconds });
        }

        // The last night comes over at once, a wave short.
        static int NightWavesOf(Boss boss) => boss.NightsLeft == 0 ? NightWaves - 1 : NightWaves;

        // How far her light reaches this night.
        static float LightOf(Boss boss, BossAttack attack) => attack.Radius * LanternLight[Math.Clamp(attack.Count - 1 - boss.NightsLeft, 0, LanternLight.Length - 1)];

        // One's own shadow is at the light too, and burns there, night by night: how long before the night, and how far past
        // the edge of her light. It does not come the first night; the second it stands in the middle and leaves the rim;
        // the third it burns all of it just before the dark, so one waits outside and is in with a roll.
        static readonly (float Before, float Past)?[] ShadeInLight = { null, (0, -0.95f), (0.3f, 1.2f) };

        // A night is no beat of the sheet, so the frame does not see it: it is told here. Each is a blow of its own, and what
        // burns while it is on its way is of the same blow.
        void CountNight(Boss boss, BossAttack attack, List<Hazard> waves)
        {
            if (!(UltimateOf(boss.Definition.Id, attack.Id) is UltimateRule rule)) return;
            boss.NightStruck.Clear();
            if (boss.Ultimate?.Attack != attack) boss.Ultimate = new UltimateRun { Attack = attack, Rule = rule };
            boss.Ultimate.Marks.AddRange(waves);
            if (boss.Score?.Attack != attack) return;
            boss.Score.Group = waves[0].Group;
            boss.Score.Struck.Clear();
        }

        // It is of the same blow as the night it comes before.
        void LayShadeInLight(Boss boss, BossAttack attack, Vec2 light, float lit, long resolve, int cause, List<Hazard> waves)
        {
            if (!(ShadeInLight[Math.Clamp(attack.Count - 1 - boss.NightsLeft, 0, ShadeInLight.Length - 1)] is (float before, float past))) return;
            long lands = resolve - After(before);
            var burn = AddHazard(boss, cause, HazardShape.Circle, light, boss.Facing, lit + past, 0, attack.Damage, lands);
            burn.Group = waves[0].Group;
            burn.Once = true;
            waves.Insert(0, burn);
            if (!(FindPlayer(boss.TargetId) is Player target) || target.IsDead) return;
            // It walks there over the floor from where its owner stands, ahead of them.
            AddShade(boss, target, target.Position, Tick, lands, new List<(long, Vec2)> { (Tick, target.Position), (lands - Ticks(0.3f), light) });
        }

        // For a bot under the falling night: where to be now. By the lantern; in what a shadow burning there leaves of its
        // light; or just out of its reach until it has burnt. Nothing when no lantern of the dawn is lit.
        public Vec2? StandInLight(Vec2 from)
        {
            var night = _hazards.FirstOrDefault(h => h.Night && h.LightRadius > 0);
            if (night == null) return null;
            var burn = _hazards.FirstOrDefault(h => !h.Night && h.Damage > 0 && h.Beat == 0 && h.Group == night.Group && h.Source == night.Source);
            if (burn == null) return night.LightAt;
            var off = from - night.LightAt;
            float reach = burn.Size + PlayerRadius;
            return night.LightAt + (off.LengthSquared > 1e-6f ? off.Normalized : new Vec2(0, 1)) * (reach < night.LightRadius ? (reach + night.LightRadius) / 2 : reach + 0.15f);
        }

        // Whether the floor goes all the way: no hole of the hall and no pillar between.
        bool StraightTo(Vec2 from, Vec2 to)
        {
            var way = to - from;
            int steps = Math.Max(1, (int)(way.Length / 0.4f));
            for (int i = 1; i <= steps; i++)
                if (!Stands(from + way * (i / (float)steps))) return false;
            return true;
        }

        // Whether the walk that burns next goes by there.
        bool OnBurningWalk(Boss boss, Vec2 at) =>
            _walks.TryGetValue(boss.TargetId, out var walk) && walk.Any(w => w.Tick >= Tick - Ticks(3) && Vec2.Distance(w.At, at) < LanternOffWalk);
    }
}
