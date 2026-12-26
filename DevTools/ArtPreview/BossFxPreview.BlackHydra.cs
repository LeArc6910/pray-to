using System;
using Game.Core;

namespace Game.Client
{
    // The black hydra's effects (Art/BossFx.BlackHydra.cs), each over the shape of the beat it is laid on.
    static partial class BossFxPreview
    {
        static readonly float[] Stays = { 0.05f, 0.2f, 0.5f, 0.9f, 1.4f, 2f, 2.5f, 2.9f };

        static void HydraRows(Action<string, BossFx, HazardForm, float, float, Action<Row>> add)
        {
            void Round(string name, BossFx fx, float size, int count, float[] times = null, bool warned = false, Action<Row> more = null) => add(name, fx, HazardForm.Circle, size, 0, r =>
            {
                r.Context.Count = count;
                r.Context.Dir = 25;
                (r.Times, r.Warning) = (times, warned);
                (r.Wide, r.Tall, r.AtY) = ((int)(size * 38), (int)(size * 38), 0.5f);
                more?.Invoke(r);
            });
            void Band(string name, BossFx fx, float length, float width, float[] times = null, bool warned = false, Action<Row> more = null) => add(name, fx, HazardForm.Band, length, width, r =>
            {
                r.Context.Form = HazardForm.Band;
                (r.Times, r.Warning) = (times, warned);
                (r.Wide, r.Tall, r.AtX, r.AtY) = ((int)(length * 16) + 70, (int)(width * 16) + 90, 0.08f, 0.55f);
                more?.Invoke(r);
            });
            void Fan(string name, BossFx fx, float size, float degrees, float[] times = null, bool warned = false, Action<Row> more = null) => add(name, fx, HazardForm.Cone, size, degrees, r =>
            {
                r.Context.Form = HazardForm.Cone;
                r.Context.Width = degrees;
                (r.Times, r.Warning) = (times, warned);
                (r.Wide, r.Tall, r.AtX, r.AtY) = ((int)(size * 16) + 90, (int)(size * 32) + 30, 0.18f, 0.5f);
                more?.Invoke(r);
            });
            void Ring(string name, BossFx fx, float size, float inner, float[] times = null, Action<Row> more = null) => add(name, fx, HazardForm.Donut, size, inner, r =>
            {
                r.Context.Form = HazardForm.Donut;
                r.Context.Inner = inner * T;
                r.Times = times;
                (r.Wide, r.Tall, r.AtY) = ((int)(size * 36), (int)(size * 36), 0.5f);
                more?.Invoke(r);
            });
            Round("bite fierce", BossFx.HydraFangs, 4.6f, 0);
            Round("bite sly", BossFx.HydraFangs, 5.2f, 1);
            Round("bite drowsy", BossFx.HydraFangs, 6.6f, 2);
            Round("bite holes", BossFx.HydraHoles, 4.6f, 0, Stays);
            Round("bite holes sly", BossFx.HydraHoles, 5.2f, 1, Stays);
            Round("column down", BossFx.HydraColumn, 3.6f, 0, null, false, r => (r.Tall, r.AtY) = (270, 0.78f));
            Round("column up", BossFx.HydraColumn, 5f, 1, null, false, r => (r.Tall, r.AtY) = (260, 0.7f));
            Round("dropping", BossFx.HydraDropping, 3.6f, 0, null, true, r => (r.Tall, r.AtY) = (290, 0.78f));
            Round("well head", BossFx.HydraWell, 5f, 0, null, true);
            Round("well body", BossFx.HydraWell, 8.5f, 1, null, true);
            Round("pool", BossFx.HydraPool, 6.5f, 0, Stays);
            Round("maw", BossFx.HydraMaw, 2f, 0, null, true, r => (r.NoShape, r.Wide, r.Tall) = (true, 110, 110));
            Round("cut", BossFx.HydraCut, 1.6f, 0, new[] { 0.03f, 0.1f, 0.2f, 0.32f, 0.46f, 0.6f, 0.8f, 1f }, false, r => (r.NoShape, r.Wide, r.Tall, r.AtY) = (true, 130, 150, 0.7f));
            Round("sprout", BossFx.HydraSprout, 1.6f, 0, new[] { 0.05f, 0.2f, 0.35f, 0.5f, 0.6f, 0.75f, 0.95f, 1.15f }, false, r => (r.NoShape, r.Wide, r.Tall, r.AtY) = (true, 130, 180, 0.75f));
            Band("jet", BossFx.HydraJet, 20, 3, null, false, r => (r.Context.Progress, r.Tall, r.AtY) = (84, 190, 0.7f));
            Band("jet groove", BossFx.HydraGouge, 20, 3, Stays);
            Band("braiding", BossFx.HydraBraiding, 19, 7, null, true);
            Band("rope hit", BossFx.HydraRopeHit, 19, 7);
            Band("rope fell", BossFx.HydraRopeFell, 19, 7, Stays);
            Band("tugging", BossFx.HydraTugging, 16, 3.4f, null, true);
            Band("tug", BossFx.HydraTug, 16, 3.4f);
            Fan("sweep", BossFx.HydraSweep, 15, 170, null, false, r => r.Context.Count = 1);
            Fan("scales", BossFx.HydraScales, 15, 170, Stays, false, r => r.Context.Count = 1);
            BossEffects.HydraLees.AddRange(new[] { 15f, 135, 255 });
            BossEffects.HydraKept.AddRange(new[] { (90f, 50f), (-90f, -50f) });
            Round("whirl", BossFx.HydraWhirl, 20, 0, null, false, r => (r.Context.Width, r.Context.Inner, r.Context.Count) = (30, 10 * T, 1));
            Ring("ring", BossFx.HydraRings, 18, 9);
            Ring("ring scales", BossFx.HydraScales, 17, 8, Stays);
            Round("pelt", BossFx.HydraPelt, 20, 0, null, false, r => r.Context.Width = 2.4f * T);
            Round("froth", BossFx.HydraFroth, 5, 0, null, false, r => (r.NoShape, r.Context.Width, r.Context.Dir, r.Context.Big) = (true, 20, 30, true));
            Round("clear", BossFx.HydraClear, 9, 0, new[] { 0.2f, 0.6f, 1f, 1.5f, 2f, 2.6f, 3.2f, 3.8f }, false, r => r.NoShape = true);
            foreach (var (name, fx, times, warned) in new[] { ("ripple gather", BossFx.SurgeGather, (float[])null, true), ("ripple burst", BossFx.SurgeBurst, null, false), ("ripple ash", BossFx.SurgeAsh, Stays, false) })
                Fan(name, fx, 11, 110, times, warned, r => (r.Context.Motif, r.Context.Ramp, r.Context.Glow) = (SurgeMotif.Ripple, FxRamp.Lake, FxRamp.Lake));
        }
    }
}
