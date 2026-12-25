using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The old demon king's two finishers (Docs/BossUltimate.md).
    //
    // mirror_crown: the throne stands among broken mirrors, and what is done on one side is done on the other. The crown
    // comes down over the hall and its fighters, and over the far side of them (crown, head, inner, over); then one's own
    // shadow after one, and its likeness (chase, chased); then the whole of the way one has just walked at once, its
    // likeness across the throne, and in the third phase the rim (road, cross, rim): what is left is the ground one has not
    // walked, so one runs with that in mind. The crown closes over the rest of it (last, close). Each of the three is a blow
    // of its own.
    //
    // dawn: three nights, each a blow of its own, and nothing but the light of the child's lantern spares one. Her light is
    // less each time (LanternLight), and as she runs on the way one came burns black (fire, fire2), so there is no waiting
    // at the old light and no going back. After the last night the walk is after one still (heel) and burns out (embers).
    public sealed partial class World
    {
        const string MirrorCrown = "mirror_crown", DawnComes = "dawn";
        public const float CrownBrokenSeconds = 3, DawnBrokenSeconds = 5;
        // Her light, night by night, as a share of the attack's radius.
        static readonly float[] LanternLight = { 0.92f, 0.84f, 0.76f };
        // The next lantern is not lit so near the walk that is about to burn, if there is anywhere else.
        const float LanternOffWalk = 2.4f;

        static partial void OldDemonKingUltimates(UltimateBook book)
        {
            book.Add("old_demon_king", MirrorCrown, new UltimateRule { Last = "close", Anew = new[] { "chase", "road" }, DownSeconds = CrownBrokenSeconds });
            book.Add("old_demon_king", DawnComes, new UltimateRule { Last = "embers", DownSeconds = DawnBrokenSeconds });
        }

        // How far her light reaches this night.
        static float LightOf(Boss boss, BossAttack attack) => attack.Radius * LanternLight[Math.Clamp(attack.Count - 1 - boss.NightsLeft, 0, LanternLight.Length - 1)];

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
