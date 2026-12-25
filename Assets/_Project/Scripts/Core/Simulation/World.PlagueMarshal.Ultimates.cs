using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The plague marshal's two finishers (Docs/BossUltimate.md 5):
    //  - the plague banner: three stains creep out from under his banners, each at its own beat, and then the whole hall
    //    blooms at once. Only where one of his banners was broken is the ground clean (Boss.Cleansed): which of them to
    //    bring down is the party's to say, and the last one down still staggers him.
    //  - the flood of rats: three times over, walls of rats without a gap run through the hall and then all of its floor
    //    boils over. A sound cap keeps whoever stands by it; the rats gnaw one through every time, the one their prey is
    //    nearest to, which is shown first (BossProp.Lit) and keeps no one from then on. Packs run at everyone in between.
    public sealed partial class World
    {
        const string PlagueBanner = "plague_banner", RatFlood = "rat_flood";

        // How far round a broken banner the ground stays clean of the bloom.
        public const float CleanReach = 2.2f;
        // The caps that stand as the flood sets in, the most there may be while it runs, and how they are spread.
        public const int FloodFrom = 4;
        public const int FloodCaps = 6;
        const float CapsApart = 4;
        const int CapThrows = 60;

        static partial void PlagueMarshalUltimates(UltimateBook book)
        {
            book.Add("plague_marshal", PlagueBanner, new UltimateRule { Last = "bloom", Anew = new[] { "bloom" }, DownSeconds = 3 });
            book.Add("plague_marshal", RatFlood, new UltimateRule { Last = "boil3", Anew = new[] { "flood2", "flood3" }, DownSeconds = 5 });
        }

        static bool Floods(Boss boss) => boss.Score?.Attack.Id == RatFlood;

        // ---- What they spare ----

        // Whether one is out of a finisher's way there: by a sound cap in the flood, on clean ground under the bloom.
        public bool CapSpares(Hazard hazard, Vec2 at)
        {
            if (!hazard.CapsSpare) return false;
            if (hazard.Blooms) return FindBoss(hazard.Source) is Boss boss && boss.Cleansed.Any(c => Vec2.Distance(c, at) <= CleanReach);
            return _props.Any(p => p.Owner == hazard.Source && p.Kind == PropKind.Cap && !p.Lit && Vec2.Distance(p.Position, at) <= CapKeeps);
        }

        // For the bots: the nearest spot that will be spared, out of the way of what lands there first; what lands after
        // that is stepped round once it is next. Null when there is nothing left to stand by.
        Vec2? PlagueHaven(Player player)
        {
            var mark = _hazards.First(h => h.CapsSpare);
            if (!(FindBoss(mark.Source) is Boss boss)) return null;
            var middles = mark.Blooms ? boss.Cleansed : PropsOf(boss, PropKind.Cap).Where(c => !c.Lit).Select(c => c.Position).ToList();
            var soon = _hazards.Where(h => !h.CapsSpare && !h.Safe && h.Damage > 0 && h.Source == boss.Id && h.ResolveTick - Tick < Ticks(1.3f)).ToList();
            long first = soon.Count == 0 ? 0 : soon.Min(h => h.ResolveTick);
            Vec2? best = null;
            float least = float.MaxValue;
            foreach (var middle in middles)
                for (int i = 0; i < 12; i++)
                {
                    var at = middle + Vec2.FromAngle(i * MathF.PI / 6) * 1.1f;
                    if (Collision.Overlaps(Map, at, PlayerRadius)) continue;
                    float cost = Vec2.Distance(at, player.Position);
                    foreach (var h in soon)
                        if (h.Contains(at, PlayerRadius + 0.1f)) cost += h.ResolveTick == first ? 6 : 1;
                    if (cost >= least) continue;
                    (best, least) = (at, cost);
                }
            return best;
        }

        // ---- The banner's bloom ----

        // A finisher's own marks, as the engine lays them (LayBeat).
        void MarkPlague(Boss boss, BeatScore score, BossBeat beat, Hazard hazard)
        {
            if (score.Attack.Warning != AttackWarning.Strong || beat.From != BeatFrom.Middle || beat.Shape != HazardShape.Circle) return;
            hazard.CapsSpare = true;
            if (score.Attack.Id != PlagueBanner) return;
            hazard.Blooms = true;
            // Shown now and not as the banner fell: till then its ground is only out of its own stain.
            foreach (var at in boss.Cleansed) MarkClean(boss, at, hazard);
        }

        void MarkClean(Boss boss, Vec2 at, Hazard bloom) =>
            AddHazard(boss, bloom.Cause, HazardShape.Circle, at, boss.Facing, CleanReach, 0, 0, bloom.ResolveTick).Safe = true;

        // Where a banner's stains come from: a finisher's beats off the middle each have one.
        static Vec2 BannerPost(Boss boss, BossBeat beat) =>
            boss.Home + Vec2.FromAngle((boss.Score.Any + boss.Score.Side * beat.Turn) * MathF.PI / 180) * beat.Out;

        static bool HoldsStain(BossBeat beat) => beat.From == BeatFrom.Middle && beat.Aim == BeatAim.Any && beat.Out > 0 && beat.Shape == HazardShape.Blot;

        // Its beats written out, a banner goes up at each middle its stains have, and stands till the bloom has fallen.
        void PlantPlague(Boss boss, BossAttack attack)
        {
            if (!boss.Definition.Swarms || attack.Warning != AttackWarning.Strong || boss.Score == null) return;
            boss.Cleansed.Clear();
            if (attack.Id == RatFlood)
            {
                RaiseCaps(boss);
                return;
            }
            _props.RemoveAll(p => p.Owner == boss.Id && p.Kind == PropKind.Banner);
            foreach (var post in attack.Beats.Where(b => b.InPhase(boss.Phase) && HoldsStain(b)).Select(b => BannerPost(boss, b)).Distinct())
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Banner, post, PropRadius(PropKind.Banner), Math.Max(1, boss.MaxHealth * PlagueBannerShare),
                    boss.Score.Ends + Ticks(0.2f)));
        }

        // One of its banners down: its stains go with it, its ground is clean, and the others stand. True unless it was
        // the last.
        bool LowerPlague(Boss boss, BossProp banner)
        {
            if (!boss.Definition.Swarms) return false;
            _hazards.RemoveAll(h => h.Source == boss.Id && h.Beat != 0 && h.Shape == HazardShape.Blot && Tick < h.ResolveTick && Vec2.Distance(h.Position, banner.Position) < 0.05f);
            if (boss.Score != null) boss.Score.Due.RemoveAll(d => HoldsStain(d.Beat) && Vec2.Distance(BannerPost(boss, d.Beat), banner.Position) < 0.05f);
            if (PropsOf(boss, PropKind.Banner).Any())
            {
                boss.Cleansed.Add(banner.Position);
                if (boss.Floor != null)
                    foreach (var (x, y) in boss.Floor.Within(at => Vec2.Distance(at, banner.Position) <= CleanReach)) boss.Floor.Set(x, y, BossFloor.Clean);
                if (_hazards.FirstOrDefault(h => h.Source == boss.Id && h.Blooms) is Hazard bloom) MarkClean(boss, banner.Position, bloom);
                return true;
            }
            _hazards.RemoveAll(h => h.Source == boss.Id && (h.Beat != 0 || h.Safe) && Tick < h.ResolveTick);
            boss.Cleansed.Clear();
            boss.Score = null;
            return false;
        }

        // ---- The flood ----

        // There is always something to stand by when it sets in: what caps are missing come up, well apart from the rest.
        void RaiseCaps(Boss boss)
        {
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 3100 + (ulong)boss.Id);
            float radius = PropRadius(PropKind.Cap);
            for (int have = PropsOf(boss, PropKind.Cap).Count(c => !c.Lit); have < FloodFrom; have++)
            {
                Vec2? best = null;
                float most = float.MinValue;
                for (int turn = 0; turn < CapThrows; turn++)
                {
                    var at = boss.Home + Vec2.FromAngle(roll.NextFloat() * 2 * MathF.PI) * (FloorRadius(boss) * (0.26f + 0.12f * roll.NextFloat()));
                    // Room to stand all round it.
                    if (Collision.Overlaps(Map, at, radius + PlayerRadius * 2) || !boss.Arena.Holds(at, -1)) continue;
                    if (_players.Any(p => !p.IsDead && Vec2.Distance(p.Position, at) < radius + PlayerRadius + 0.1f)) continue;
                    float off = _props.Where(p => p.Owner == boss.Id && p.Kind != PropKind.Banner).Select(p => Vec2.Distance(p.Position, at) - (p.Kind == PropKind.Cap ? 0 : -CapsApart / 2)).DefaultIfEmpty(9).Min();
                    if (off <= most) continue;
                    most = off;
                    best = at;
                    if (off >= CapsApart) break;
                }
                if (!(best is Vec2 spot)) return;
                _props.Add(new BossProp(_nextId++, boss.Id, PropKind.Cap, spot, radius, 0));
                if (boss.Floor != null)
                    foreach (var (x, y) in boss.Floor.Within(at => Vec2.Distance(at, spot) <= CapKeeps)) boss.Floor.Set(x, y, BossFloor.Clean);
            }
        }

        // A wall of the flood, over the whole hall with no way through it: the first of each round comes over the cap its
        // prey is nearest to, which it gnaws through; those after it run across that way. True when the beat was one.
        bool FloodRuns(Boss boss, BeatScore score, BossBeat beat, Player target, long lands)
        {
            if (beat.Shape != HazardShape.Wave) return false;
            int gnawed = 0;
            if (beat.Turn == 0)
            {
                var caps = PropsOf(boss, PropKind.Cap).Where(c => !c.Lit).OrderBy(c => Vec2.Distance(c.Position, target.Position)).ThenBy(c => c.Id).ToList();
                var toward = boss.Home - (caps.Count > 0 ? caps[0].Position : target.Position);
                score.End = (toward.Length > 0.5f ? toward : boss.Facing).Normalized;
                // The last one standing is left: there is somewhere to go in every round.
                if (caps.Count > 1)
                {
                    caps[0].Lit = true;
                    caps[0].Order = beat.Index;
                    gnawed = caps[0].Id;
                }
            }
            var way = Vec2.FromAngle(score.End.Angle + score.Side * beat.Turn * MathF.PI / 180);
            AddWave(boss, Cause(boss, score.Attack), boss.Home - way * beat.Size, way, beat.Size * 2, beat.Width, Math.Max(1, (int)MathF.Round(score.Attack.Damage * beat.Share)),
                lands, lands + Ticks(beat.Size * 2 / score.Attack.Speed));
            var wall = _hazards[_hazards.Count - 1];
            wall.Beat = (byte)beat.Index;
            wall.CapsSpare = true;
            wall.OfProp = gnawed;
            if (score.Group == 0) score.Group = wall.Id;
            wall.Group = score.Group;
            wall.Once = true;
            foreach (int struck in score.Struck) wall.Struck.Add(struck);
            KeepUltimate(boss, score, beat, wall);
            return true;
        }

        // A pack off the middle in the flood runs right over the cap that will be left, before its walls set off: whoever
        // is already there has to let it by first. It is the only ground no wall and no boiling ever reaches.
        Vec2? Sweeps(Boss boss, BossBeat beat, Player target) =>
            !boss.Definition.Swarms || beat.Shape != HazardShape.Herd || !Floods(boss) ? null
                : PropsOf(boss, PropKind.Cap).Where(c => !c.Lit).OrderBy(c => Vec2.Distance(c.Position, target.Position)).ThenBy(c => c.Id).Select(c => (Vec2?)c.Position).FirstOrDefault();

        // Every tick: a gnawed cap goes as its wall runs over it, or with the wall.
        void DimCaps(Boss boss)
        {
            for (int i = _props.Count - 1; i >= 0; i--)
            {
                var cap = _props[i];
                if (cap.Owner != boss.Id || cap.Kind != PropKind.Cap || !cap.Lit) continue;
                var wall = _hazards.FirstOrDefault(h => h.OfProp == cap.Id && h.Shape == HazardShape.Wave);
                if (wall != null && (Tick < wall.StartTick || Vec2.Dot(cap.Position - WaveFront(wall.Position, wall.Direction, wall.Size, wall.StartTick, wall.ResolveTick, Tick), wall.Direction) > 0)) continue;
                _props.RemoveAt(i);
            }
        }
    }
}
