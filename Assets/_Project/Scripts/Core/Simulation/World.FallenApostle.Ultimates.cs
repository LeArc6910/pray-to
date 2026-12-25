using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The fallen apostle's two finishers (Docs/BossUltimate.md), told with its feathers and its lamps
    // (World.FallenApostle.Quills.cs).
    //
    // fallen_rain: the light falls on the whole court twice, and a feather that has kept someone from it burns away with
    // it (BurnShades). Between the two every other one of the rest flies back to the lamp, so the second time another has
    // to be found among the few that are left. What is left then flies back too.
    //
    // nameless_judgment: the light goes round and every shade turns with it, and a feather comes down into the shade one
    // has just gone to (chase). Whoever strikes a lamp turns the light there at once, and it comes from there the next
    // time as well (TurnJudgment). In the end two lamps burn together, and only where the shades of both fall is anyone
    // spared.
    public sealed partial class World
    {
        const string FallenRain = "fallen_rain", NamelessJudgment = "nameless_judgment";
        public const float RainBrokenSeconds = 3, JudgmentBrokenSeconds = 5;
        // The beat of the second lamp of the last judgment.
        const string BesideIt = "judge5b";
        // A light this close to falling is turned no more: everyone has to have the time to go round with the shade.
        public const float TurnNotice = 0.8f;

        // A feather that has given its shade has burnt away (Cue).
        public const int CueBurnt = 26;

        static partial void FallenApostleUltimates(UltimateBook book)
        {
            book.Add("fallen_apostle", FallenRain, new UltimateRule { Last = "fall2", Anew = new[] { "glare2" }, DownSeconds = RainBrokenSeconds });
            book.Add("fallen_apostle", NamelessJudgment, new UltimateRule { Last = BesideIt, Anew = new[] { "judge5" }, DownSeconds = JudgmentBrokenSeconds });
        }

        // The light goes on before a judgment, but for the first and for the one after a lamp was struck.
        void MoveJudgment(Boss boss, BossBeat beat, bool first)
        {
            if (beat.Id == BesideIt)
            {
                // Beside the lamp that burns the next one is lit as well.
                var lamps = LampsOf(boss);
                if (lamps.Count > 1) lamps[Beside(boss, lamps)].Lit = true;
                return;
            }
            bool held = Tick < boss.LampHeld;
            boss.LampHeld = 0;
            if (!first && !held) MoveLight(boss, 2 * boss.LampSide);
        }

        static int Beside(Boss boss, List<BossProp> lamps) => (Math.Max(0, lamps.FindIndex(l => l.Lit)) + boss.LampSide + lamps.Count) % lamps.Count;

        IEnumerable<Hazard> Judgments(Boss boss) => _hazards.Where(h => h.InShade && h.Source == boss.Id && h.ResolveTick > Tick).OrderBy(h => h.Id);

        // Whether two lamps burn together, each with a judgment of its own.
        bool TwoBurn(Boss boss) => Judgments(boss).Select(h => h.LightAt).Distinct().Count() > 1;

        // The lamp a light is made by: the one that burns, or the one lit beside it.
        BossProp LampOf(Boss boss, BossBeat beat)
        {
            if (beat.Id != BesideIt) return BurningLamp(boss);
            var with = Judgments(boss).Select(h => h.LightAt).ToList();
            return LampsOf(boss).FirstOrDefault(l => l.Lit && !with.Contains(l.Position));
        }

        void LayShades(Boss boss, Hazard light, Vec2 lamp)
        {
            light.LightAt = lamp;
            foreach (var quill in boss.Quills)
            {
                var way = ShadeWay(quill.At, lamp);
                // A sheet of light throws no shade where it does not reach.
                if (!light.Contains(quill.At + way * (ShadeFrom + ShadeLong / 2), 0)) continue;
                var shade = AddHazard(boss, light.Cause, HazardShape.Line, quill.At + way * ShadeFrom, way, ShadeLong, ShadeWide, 0, light.ResolveTick);
                shade.Safe = true;
                shade.Draws = quill.Shot.Id;
            }
        }

        // A lamp struck under the judgment: the light that is about to fall comes from there, and so do its shades.
        void TurnJudgment(Boss boss)
        {
            if (boss.Attack?.Id != NamelessJudgment) return;
            var lights = Judgments(boss).ToList();
            if (lights.Count == 0 || !(BurningLamp(boss) is BossProp lamp) || lights[0].ResolveTick - Tick < Ticks(TurnNotice)) return;
            _hazards.RemoveAll(h => h.Safe && h.Draws != 0 && h.Source == boss.Id && h.ResolveTick == lights[0].ResolveTick);
            LayShades(boss, lights[0], lamp.Position);
            if (lights.Count == 1) return;
            var lamps = LampsOf(boss);
            var beside = lamps[Beside(boss, lamps)];
            beside.Lit = true;
            LayShades(boss, lights[1], beside.Position);
        }

        // The feathers that keep anyone of these from the rain's light go up in it.
        void BurnShades(Boss boss, Hazard light, List<Player> under)
        {
            if (boss.Attack?.Id != FallenRain) return;
            foreach (var quill in boss.Quills.Where(q => under.Any(p => Shades(q, light.LightAt, p.Position))).ToList())
            {
                _projectiles.Remove(quill.Shot);
                boss.Quills.Remove(quill);
                _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueBurnt, position: quill.At));
            }
        }

        static bool Shades(Quill quill, Vec2 lamp, Vec2 at)
        {
            var way = ShadeWay(quill.At, lamp);
            var off = at - quill.At - way * ShadeFrom;
            float along = Vec2.Dot(off, way);
            return along >= 0 && along <= ShadeLong && Math.Abs(way.X * off.Y - way.Y * off.X) <= ShadeWide / 2;
        }
    }
}
