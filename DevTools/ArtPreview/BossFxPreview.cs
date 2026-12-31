using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // The bosses' own effects (out/bossfx/, BossEffects, E6 of Docs/EffectsRework.md): a sheet a boss, a row an
    // effect, a frame a moment, each laid over the blow's own shape burning under it as the game lays it. Each sheet
    // again in greys, and report.txt with the most pieces and lights each effect lays at once. Fails when one lays
    // more than the limits (72 pieces, 3 lights; a finisher's row 160 and 5).
    static partial class BossFxPreview
    {
        sealed class Row
        {
            public string Boss, Name;
            public BossFx Fx;
            public BossContext Context;
            // The blow's shape under it (sizes in tiles, as a hazard has them), and the colours it burns in.
            public HazardForm Form;
            public float Size, Width, Degrees;
            public FxRamp? Element;
            public WarnTone Tone = WarnTone.Danger;
            public bool NoShape;
            // A finisher's effect (F1): the finisher's limits (160 pieces, 5 lights) in place of 72 and 3.
            public bool Finisher;
            // The moments pictured, for an effect that outlasts Ages.
            public float[] Times;
            // A loop over the warning: the frames are moments of its filling.
            public bool Warning;
            public int Wide = 112, Tall = 96;
            // Where the origin is in the cell.
            public float AtX = 0.5f, AtY = 0.6f;
        }

        const int T = 16;

        static readonly float[] Ages = { 0.02f, 0.07f, 0.14f, 0.24f, 0.36f, 0.5f, 0.62f, 0.8f };
        static readonly float[] Fills = { 0.1f, 0.4f, 0.7f, 0.78f, 0.86f, 0.92f, 0.97f, 1f };

        // The finishers of boss_attacks.csv, as boss/attack: the rows whose warn is strong.
        static HashSet<string> Finishers()
        {
            var found = new HashSet<string>();
            string sheet = Path.Combine(Program.FindFolder(Path.Combine("Assets", "_Project", "Data", "Bosses")), "boss_attacks.csv");
            var lines = File.ReadAllLines(sheet);
            int warn = Array.IndexOf(lines[0].Split(','), "warn");
            foreach (var line in lines.Skip(1))
            {
                var cells = line.Split(',');
                if (warn >= 0 && cells.Length > warn && cells[warn].Trim() == "strong") found.Add(cells[0] + "/" + cells[1]);
            }
            return found;
        }

        static List<Row> Rows()
        {
            var rows = new List<Row>();
            void Add(string boss, string name, BossFx fx, HazardForm form, float size, float width, float degrees, FxRamp? element, Action<Row> more = null)
            {
                var row = new Row
                {
                    Boss = boss, Name = name, Fx = fx, Form = form, Size = size, Width = width, Degrees = degrees, Element = element,
                    Context = new BossContext { Size = size * T, Width = width * T, Dir = degrees, Ramp = element ?? FxRamp.Fire, Seed = rows.Count * 7 + 3 },
                };
                more?.Invoke(row);
                rows.Add(row);
            }
            var crystal = FxRamp.Crystal;
            Add("crystal_queen", "bite", BossFx.Fangs, HazardForm.Cone, 3.2f, 90, 0, crystal, r => { r.AtX = 0.25f; r.AtY = 0.5f; });
            Add("crystal_queen", "crystal_rain warned", BossFx.ShardDrop, HazardForm.Circle, 1.4f, 0, 0, crystal, r => { r.Warning = true; r.Tall = 144; r.AtY = 0.78f; });
            Add("crystal_queen", "crystal_rain", BossFx.ShardFall, HazardForm.Circle, 1.4f, 0, 0, crystal);
            Add("crystal_queen", "shard_hail", BossFx.ShardFall, HazardForm.Circle, 1.3f, 0, 0, crystal, r => r.Context.Big = true);
            Add("crystal_queen", "web_quake", BossFx.CrystalRing, HazardForm.Circle, 2f, 0, 0, crystal, r => r.Context.Size *= 0.86f);
            Add("crystal_queen", "crystal_ripple", BossFx.CrystalRing, HazardForm.Donut, 7f, 1.2f, 0, crystal, r =>
            {
                r.Context.Inner = (1.2f + 0.3f * (7 - 1.2f)) * T;
                r.Context.Width = 0;
                (r.Wide, r.Tall, r.AtY) = (240, 240, 0.5f);
            });
            Add("crystal_queen", "crystal_cross", BossFx.Beam, HazardForm.Band, 12f, 1.2f, 0, crystal, r => { r.Wide = 216; r.Tall = 64; r.AtX = 0.06f; r.AtY = 0.5f; });
            Add("crystal_queen", "crystal_lattice", BossFx.Beam, HazardForm.Band, 8f, 1.2f, 45, crystal, r => { r.Wide = 120; r.Tall = 120; r.AtX = 0.1f; r.AtY = 0.9f; });
            Add("crystal_queen", "venom_share", BossFx.Column, HazardForm.Circle, 1.8f, 0, 0, null, r => { r.Tone = WarnTone.Gather; r.Context.Ramp = crystal; r.Tall = 160; r.AtY = 0.78f; });
            Add("crystal_queen", "crown", BossFx.Spray, HazardForm.Circle, 1, 0, 90, crystal, r => { r.NoShape = true; r.Context = new BossContext { Ramp = crystal, Size = 46, Count = 8, Width = 60, Dir = 90, Seed = 5 }; });
            Add("crystal_queen", "shatter", BossFx.Spray, HazardForm.Circle, 1, 0, 0, crystal, r => { r.NoShape = true; r.Context = new BossContext { Ramp = crystal, Size = 52, Count = 16, Seed = 6 }; });
            // Her bent light (Docs/Bosses.md 꺾이는 빛).
            Add("crystal_queen", "guide", BossFx.QueenGuide, HazardForm.Band, 12f, 3.4f, 0, FxRamp.Cold, r => { r.Warning = true; r.Context.Big = true; r.Context.Width = 0; r.Context.Progress = 0.6f; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 96, 0.06f, 0.5f); });
            Add("crystal_queen", "plant", BossFx.QueenPlant, HazardForm.Circle, 2.6f, 0, 0, crystal, r => { r.Tall = 128; r.AtY = 0.7f; });
            Add("crystal_queen", "ray", BossFx.QueenRay, HazardForm.Band, 12f, 3.4f, 0, crystal, r => (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 96, 0.06f, 0.5f));
            Add("crystal_queen", "ray back", BossFx.QueenRay, HazardForm.Band, 12f, 5f, 0, crystal, r => { r.Context.Big = true; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 96, 0.06f, 0.5f); });
            Add("crystal_queen", "perch", BossFx.QueenPerch, HazardForm.Circle, 2.8f, 0, 0, crystal, r => { r.Tall = 128; r.AtY = 0.65f; });
            Add("crystal_queen", "crystal shatters", BossFx.QueenShatter, HazardForm.Circle, 1.4f, 0, 0, crystal, r => { r.NoShape = true; r.Tall = 128; r.AtY = 0.65f; });
            Add("crystal_queen", "shards lying", BossFx.QueenGlitter, HazardForm.Circle, 1, 0, 0, crystal, r => { r.Warning = true; r.NoShape = true; r.Context.Progress = 0.4f; });
            Add("crystal_queen", "bend", BossFx.QueenBend, HazardForm.Circle, 2f, 0, 0, crystal);
            Add("crystal_queen", "prism", BossFx.QueenPrism, HazardForm.Cone, 11f, 32, 0, crystal, r => { r.Context.Width = 32; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 152, 0.06f, 0.5f); });
            Add("crystal_queen", "tone", BossFx.QueenTone, HazardForm.Circle, 4.4f, 0, 0, crystal, r => (r.Wide, r.Tall, r.AtY) = (176, 176, 0.5f));
            Add("crystal_queen", "hedge", BossFx.QueenHedge, HazardForm.Band, 12f, 3.6f, 0, crystal, r => (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 96, 0.06f, 0.5f));
            Add("crystal_queen", "geode", BossFx.QueenGeode, HazardForm.Circle, 5.4f, 0, 0, crystal, r => (r.Wide, r.Tall, r.AtY) = (208, 208, 0.55f));
            Add("crystal_queen", "jaws", BossFx.QueenJaws, HazardForm.Cone, 11f, 64, 0, crystal, r => { r.Context.Width = 64; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 216, 0.06f, 0.5f); });
            Add("crystal_queen", "petals", BossFx.QueenPetals, HazardForm.Cone, 8f, 90, 0, crystal, r => { r.Context.Width = 90; (r.Wide, r.Tall, r.AtX, r.AtY) = (168, 216, 0.1f, 0.5f); });
            // What tells of her light before it leaves, and what is left where it met.
            Add("crystal_queen", "charge", BossFx.QueenCharge, HazardForm.Circle, 4.4f, 0, 0, crystal, r => { r.Warning = true; r.Context.Big = true; r.Context.Progress = 0.6f; (r.Wide, r.Tall, r.AtY) = (176, 176, 0.5f); });
            Add("crystal_queen", "charge shuts", BossFx.QueenCharge, HazardForm.Circle, 4.4f, 0, 0, crystal, r => { r.Warning = true; r.Context.Big = true; r.Context.Progress = 0.9f; (r.Wide, r.Tall, r.AtY) = (176, 176, 0.5f); });
            Add("crystal_queen", "edge of a wedge", BossFx.QueenEdge, HazardForm.Cone, 11f, 64, 0, crystal, r => { r.Warning = true; r.Context.Big = true; r.Context.Width = 64; r.Context.Progress = 0.5f; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 216, 0.06f, 0.5f); });
            Add("crystal_queen", "edge, the inside goes", BossFx.QueenEdge, HazardForm.Circle, 5.4f, 0, 0, crystal, r => { r.Warning = true; r.Context.Big = true; r.Context.Width = 0; r.Context.Progress = 0.2f; (r.Wide, r.Tall, r.AtY) = (208, 208, 0.5f); });
            Add("crystal_queen", "edge, the outside goes", BossFx.QueenEdge, HazardForm.Donut, 6.2f, 4f, 0, crystal, r => { r.Warning = true; r.Context.Big = true; r.Context.Width = 0; r.Context.Inner = 4 * T; r.Context.Progress = 0.2f; (r.Wide, r.Tall, r.AtY) = (216, 216, 0.5f); });
            Add("crystal_queen", "bead", BossFx.QueenBead, HazardForm.Circle, 1, 0, 0, crystal, r => { r.Warning = true; r.NoShape = true; r.Context.Size = 9 * T; r.Context.Progress = 0.6f; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 64, 0.1f, 0.7f); });
            Add("crystal_queen", "knot", BossFx.QueenKnot, HazardForm.Circle, 1, 0, 0, crystal, r => { r.Warning = true; r.NoShape = true; r.Context.Progress = 0.5f; });
            Add("crystal_queen", "hop", BossFx.QueenHop, HazardForm.Circle, 1, 0, 0, crystal, r => { r.Warning = true; r.NoShape = true; r.Context.Size = 9 * T; r.Context.Progress = 0.7f; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 80, 0.1f, 0.75f); });
            Add("crystal_queen", "cross", BossFx.QueenCross, HazardForm.Circle, 1, 0, 0, crystal, r => { r.NoShape = true; r.Context = new BossContext { Ramp = crystal, Width = 60 }; });
            Add("crystal_queen", "call", BossFx.QueenCall, HazardForm.Circle, 1, 0, 0, crystal, r => { r.NoShape = true; r.Context = new BossContext { Ramp = crystal, Size = 5.2f * T }; (r.Wide, r.Tall, r.AtY) = (200, 136, 0.55f); });
            Add("crystal_queen", "call thread", BossFx.QueenCallThread, HazardForm.Circle, 1, 0, 0, crystal, r => { r.NoShape = true; r.Context = new BossContext { Ramp = crystal, Size = 7 * T }; (r.Wide, r.Tall, r.AtX, r.AtY) = (152, 48, 0.1f, 0.5f); });
            Add("crystal_queen", "wall gone to dust", BossFx.QueenDust, HazardForm.Circle, 1, 0, 0, crystal, r => { r.NoShape = true; r.Context = new BossContext { Ramp = FxRamp.Cold, Size = 40, Seed = 3 }; });
            var fire = FxRamp.Fire;
            Add("mad_general", "cleave", BossFx.Cleave, HazardForm.Cone, 3.4f, 110, 0, fire, r => { r.Context.Width = 110; r.AtX = 0.22f; r.AtY = 0.5f; r.Tall = 128; });
            Add("mad_general", "cleave white-hot", BossFx.Cleave, HazardForm.Cone, 3.4f, 110, 0, fire, r => { r.Context.Width = 110; r.Context.Big = true; r.AtX = 0.22f; r.AtY = 0.5f; r.Tall = 128; });
            Add("mad_general", "hellfire warned", BossFx.ShardDrop, HazardForm.Circle, 1.5f, 0, 0, fire, r => { r.Warning = true; r.Context.Count = 1; r.Tall = 144; r.AtY = 0.78f; });
            Add("mad_general", "hellfire", BossFx.FireCall, HazardForm.Circle, 1.5f, 0, 0, fire, r => r.Context.Count = 1);
            Add("mad_general", "meteors warned", BossFx.ShardDrop, HazardForm.Circle, 1.4f, 0, 0, fire, r => { r.Warning = true; r.Context.Count = 2; r.Tall = 144; r.AtY = 0.78f; });
            Add("mad_general", "meteors", BossFx.FireCall, HazardForm.Circle, 1.4f, 0, 0, fire, r => r.Context.Count = 2);
            Add("mad_general", "dark_cross", BossFx.Spears, HazardForm.Band, 12f, 1.2f, 0, null, r => { r.Context.Ramp = FxRamp.Danger; r.Wide = 216; r.Tall = 80; r.AtX = 0.06f; r.AtY = 0.7f; });
            Add("mad_general", "flame_ring", BossFx.FireBand, HazardForm.Donut, 6f, 2.4f, 0, fire, r => { r.Context.Inner = 2.4f * T; r.Context.Dir = 90; (r.Wide, r.Tall, r.AtY) = (216, 216, 0.5f); });
            Add("mad_general", "ember_wake", BossFx.FireBand, HazardForm.Donut, 3.6f, 1.2f, 0, fire, r => { r.Context.Inner = 1.2f * T; r.Context.Dir = 90; (r.Wide, r.Tall, r.AtY) = (136, 136, 0.5f); });
            Add("mad_general", "cinders", BossFx.Cinders, HazardForm.Circle, 1, 0, 0, fire, r => { r.NoShape = true; r.Tall = 48; r.Context = new BossContext { Ramp = fire, Size = 18, Count = 3, Seed = 4 }; });
            var water = FxRamp.Cold;
            Add("tide_serpent", "tail_sweep", BossFx.SerpentTail, HazardForm.Cone, 6.5f, 130, 0, water, r => { r.Context.Width = 130; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 256, 0.2f, 0.5f); });
            Add("tide_serpent", "water_jet", BossFx.SerpentJet, HazardForm.Band, 12f, 1.4f, 0, water, r => { r.Wide = 216; r.Tall = 64; r.AtX = 0.06f; r.AtY = 0.5f; });
            // The water itself (Docs/Bosses.md 물때): over the land the way Inner has it, back out of it, and spilt from its edge.
            Add("tide_serpent", "tide in", BossFx.SerpentSwell, HazardForm.Band, 12f, 6, 0, water, r => { r.Context.Form = HazardForm.Band; r.Context.Inner = 1; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 136, 0.06f, 0.5f); });
            Add("tide_serpent", "tide out", BossFx.SerpentSwell, HazardForm.Band, 12f, 6, 0, water, r => { r.Context.Form = HazardForm.Band; r.Context.Inner = 1; r.Context.Big = true; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 136, 0.06f, 0.5f); });
            Add("tide_serpent", "spill", BossFx.SerpentSwell, HazardForm.Cone, 9f, 90, 0, water, r => { r.Context.Form = HazardForm.Cone; r.Context.Width = 90; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 216, 0.06f, 0.5f); });
            Add("tide_serpent", "brim", BossFx.SerpentHeave, HazardForm.Band, 12f, 6, 0, water, r => { r.Context.Form = HazardForm.Band; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 136, 0.06f, 0.55f); });
            Add("tide_serpent", "bubble", BossFx.SerpentBubble, HazardForm.Circle, 2.8f, 0, 0, water, r => { r.Tall = 128; r.AtY = 0.6f; });
            Add("tide_serpent", "eddy", BossFx.SerpentEddy, HazardForm.Circle, 5.6f, 0, 0, water, r => { r.Context.Form = HazardForm.Circle; r.Context.Big = true; (r.Wide, r.Tall, r.AtY) = (216, 216, 0.5f); });
            Add("tide_serpent", "coil", BossFx.SerpentBreach, HazardForm.Circle, 3.6f, 0, 0, water, r => { (r.Wide, r.Tall, r.AtY) = (152, 184, 0.66f); });
            Add("tide_serpent", "clench", BossFx.SerpentSqueeze, HazardForm.Circle, 3.9f, 0, 0, water, r => { (r.Wide, r.Tall, r.AtY) = (256, 152, 0.5f); });
            Add("tide_serpent", "trail", BossFx.SerpentTrail, HazardForm.Band, 12f, 4, 0, water, r => { r.Context.Form = HazardForm.Band; r.Context.Inner = 1; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 104, 0.06f, 0.5f); });
            Add("tide_serpent", "boil", BossFx.SerpentBreach, HazardForm.Circle, 0.85f, 0, 0, water, r => { r.Context.Weak = true; r.Tall = 96; });
            Add("tide_serpent", "gather", BossFx.SerpentPool, HazardForm.Circle, 3.6f, 0, 0, water, r => { r.Warning = true; r.Context.Progress = 0.6f; r.Tall = 128; });
            Add("tide_serpent", "froth", BossFx.SerpentFroth, HazardForm.Circle, 2.8f, 0, 0, water, r => { r.Warning = true; r.Context.Progress = 0.5f; r.Tall = 112; });
            Add("tide_serpent", "whirl", BossFx.SerpentWhirl, HazardForm.Circle, 5.6f, 0, 0, water, r => { r.Warning = true; r.Context.Progress = 0.5f; (r.Wide, r.Tall, r.AtY) = (216, 216, 0.5f); });
            Add("tide_serpent", "under", BossFx.SerpentUnder, HazardForm.Band, 10f, 1.6f, 0, water, r => { r.Warning = true; r.Context.Progress = 0.7f; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 64, 0.06f, 0.5f); });
            Add("tide_serpent", "shore", BossFx.SerpentShore, HazardForm.Band, 12f, 6, 0, water, r => { r.Warning = true; r.Context.Inner = 1; r.Context.Progress = 0.5f; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 136, 0.06f, 0.5f); });
            Add("tide_serpent", "voice", BossFx.SerpentVoice, HazardForm.Circle, 5, 0, 0, water, r => { r.Warning = true; r.NoShape = true; (r.Wide, r.Tall, r.AtY) = (184, 184, 0.5f); });
            Add("tide_serpent", "summon", BossFx.SerpentSummon, HazardForm.Circle, 3.4f, 0, 0, water, r => { r.NoShape = true; (r.Wide, r.Tall, r.AtY) = (184, 184, 0.5f); });
            Add("tide_serpent", "crab up", BossFx.SerpentPinch, HazardForm.Circle, 1.1f, 0, 0, water, r => { r.NoShape = true; r.Tall = 96; });
            Add("tide_serpent", "crab thread", BossFx.SerpentThread, HazardForm.Band, 9, 1, 0, water, r => { r.NoShape = true; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 48, 0.06f, 0.5f); });
            Add("tide_serpent", "maw", BossFx.SerpentMaw, HazardForm.Circle, 8f, 0, 0, water, r => { r.Context.Form = HazardForm.Circle; (r.Wide, r.Tall, r.AtY) = (288, 288, 0.5f); });
            var bolt = FxRamp.Bolt;
            Add("crown_wraith", "grasp", BossFx.Talons, HazardForm.Cone, 3.4f, 110, 0, bolt, r => { r.Context.Width = 110; r.AtX = 0.2f; r.AtY = 0.5f; r.Tall = 144; });
            Add("crown_wraith", "lightning_fall", BossFx.Thunder, HazardForm.Circle, 1.5f, 0, 0, bolt, r => { r.Tall = 160; r.AtY = 0.8f; });
            Add("crown_wraith", "storm_brand", BossFx.Thunder, HazardForm.Circle, 1.4f, 0, 0, bolt, r => { r.Context.Big = true; r.Tall = 176; r.AtY = 0.82f; });
            Add("crown_wraith", "soul_lance", BossFx.Lance, HazardForm.Band, 11f, 1.2f, 0, bolt, r => { r.Wide = 216; r.Tall = 64; r.AtX = 0.06f; r.AtY = 0.5f; });
            Add("crown_wraith", "crown_ring", BossFx.ArcRing, HazardForm.Donut, 6.5f, 2.4f, 0, bolt, r => { r.Context.Inner = 2.4f * T; (r.Wide, r.Tall, r.AtY) = (232, 232, 0.5f); });
            Add("crown_wraith", "soul_ripple", BossFx.ArcRing, HazardForm.Donut, 7f, 1.2f, 0, bolt, r => { r.Context.Inner = 1.2f * T; r.Context.Plain = true; (r.Wide, r.Tall, r.AtY) = (240, 240, 0.5f); });
            Add("crown_wraith", "deep_share", BossFx.Thunder, HazardForm.Circle, 1.8f, 0, 0, null, r => { r.Tone = WarnTone.Gather; r.Context.Ramp = bolt; r.Context.Big = true; r.Tall = 176; r.AtY = 0.82f; });
            // The remake's, about its crown (BossFx.CrownWraith.cs).
            Add("crown_wraith", "claw", BossFx.CrownClaw, HazardForm.Cone, 9f, 42, 0, FxRamp.Spirit, r => { r.Context.Width = 42; r.AtX = 0.04f; r.AtY = 0.5f; (r.Wide, r.Tall) = (176, 256); });
            Add("crown_wraith", "claw crown", BossFx.CrownClaw, HazardForm.Cone, 9f, 42, 180, FxRamp.Gold, r => { r.Context.Width = 42; r.AtX = 0.96f; r.AtY = 0.5f; (r.Wide, r.Tall) = (176, 256); });
            Add("crown_wraith", "rod", BossFx.CrownRod, HazardForm.Circle, 4.8f, 0, 0, bolt, r => { (r.Wide, r.Tall, r.AtY) = (176, 256, 0.66f); });
            Add("crown_wraith", "fork", BossFx.CrownFork, HazardForm.Circle, 3.8f, 0, 0, bolt, r => { r.Context.Dir = 180; r.Context.Width = 100; (r.Wide, r.Tall, r.AtX, r.AtY) = (208, 144, 0.62f, 0.5f); });
            Add("crown_wraith", "bend", BossFx.CrownBend, HazardForm.Band, 17f, 4.4f, 0, bolt, r => { r.Context.Big = true; (r.Wide, r.Tall, r.AtX, r.AtY) = (320, 112, 0.1f, 0.5f); });
            Add("crown_wraith", "swap", BossFx.CrownDash, HazardForm.Band, 14f, 4.8f, 0, FxRamp.Gold, r => { (r.Wide, r.Tall, r.AtX, r.AtY) = (272, 112, 0.08f, 0.5f); });
            Add("crown_wraith", "meet", BossFx.CrownMeet, HazardForm.Circle, 4.8f, 0, 0, FxRamp.Gold, r => { (r.Wide, r.Tall, r.AtY) = (208, 208, 0.5f); });
            Add("crown_wraith", "toe", BossFx.CrownToe, HazardForm.Circle, 5f, 0, 30, FxRamp.Gold, r => { r.Context.Dir = 30; (r.Wide, r.Tall, r.AtY) = (208, 208, 0.5f); });
            Add("crown_wraith", "seat", BossFx.CrownSeat, HazardForm.Donut, 10f, 2.5f, 0, FxRamp.Spirit, r => { r.Context.Inner = 2.5f * T; (r.Wide, r.Tall, r.AtY) = (336, 336, 0.5f); });
            Add("crown_wraith", "close", BossFx.CrownClose, HazardForm.Circle, 4.6f, 0, 0, bolt, r => { (r.Wide, r.Tall, r.AtY) = (176, 256, 0.66f); });
            Add("crown_wraith", "hunt", BossFx.CrownHand, HazardForm.Circle, 3f, 0, 0, FxRamp.Spirit, r => { (r.Wide, r.Tall, r.AtY) = (128, 144, 0.58f); });
            Add("crown_wraith", "hold", BossFx.CrownHand, HazardForm.Circle, 6.6f, 0, 0, FxRamp.Spirit, r => { r.Context.Big = true; (r.Wide, r.Tall, r.AtY) = (240, 256, 0.55f); });
            Add("crown_wraith", "drag", BossFx.CrownDrag, HazardForm.Band, 17f, 8f, 0, FxRamp.Gold, r => { (r.Wide, r.Tall, r.AtX, r.AtY) = (320, 176, 0.08f, 0.5f); });
            Add("crown_wraith", "tines", BossFx.SurgeBurst, HazardForm.Circle, 4.8f, 0, 0, FxRamp.Spirit, r => { r.Context.Motif = SurgeMotif.Tine; r.Context.Form = HazardForm.Circle; r.Context.Glow = FxRamp.Gold; (r.Wide, r.Tall, r.AtY) = (176, 176, 0.5f); });
            Add("lava_titan", "slam", BossFx.Magma, HazardForm.Circle, 2.2f, 0, 0, fire, r => { r.Context.Big = true; r.Tall = 144; r.AtY = 0.7f; });
            Add("lava_titan", "fire_wave", BossFx.FlameWave, HazardForm.Cone, 3.8f, 110, 0, fire, r => { r.Context.Width = 110; r.AtX = 0.2f; r.AtY = 0.5f; r.Tall = 144; });
            Add("lava_titan", "meteor warned", BossFx.ShardDrop, HazardForm.Circle, 1.6f, 0, 0, fire, r => { r.Warning = true; r.Context.Count = 1; r.Tall = 144; r.AtY = 0.78f; });
            Add("lava_titan", "meteor", BossFx.Magma, HazardForm.Circle, 1.6f, 0, 0, fire, r => { r.Tall = 128; r.AtY = 0.72f; });
            Add("lava_titan", "eruption", BossFx.Magma, HazardForm.Circle, 2.2f, 0, 0, fire, r => { r.Context.Count = 2; r.Tall = 176; r.AtY = 0.8f; });
            Add("lava_titan", "lava_trail", BossFx.Magma, HazardForm.Circle, 1.3f, 0, 0, fire, r => { r.Tall = 112; r.AtY = 0.7f; });
            Add("lava_titan", "lava_cross", BossFx.Fissure, HazardForm.Band, 9f, 1.6f, 0, fire, r => { r.Wide = 176; r.Tall = 96; r.AtX = 0.06f; r.AtY = 0.55f; });
            Add("lava_titan", "heat_ring", BossFx.FireBand, HazardForm.Donut, 7f, 2.6f, 0, fire, r => { r.Context.Inner = 2.6f * T; r.Context.Dir = 90; (r.Wide, r.Tall, r.AtY) = (240, 240, 0.5f); });
            Add("lava_titan", "fire_rain", BossFx.Magma, HazardForm.Circle, 1.5f, 0, 0, fire, r => { r.Context.Big = true; r.Tall = 144; r.AtY = 0.72f; });
            // What its floor does: split along a band, round a ring, over a wedge, and the wave its heat sends out.
            Add("lava_titan", "split", BossFx.TitanSplit, HazardForm.Band, 9f, 1.6f, 0, fire, r => { (r.Wide, r.Tall, r.AtX, r.AtY) = (176, 72, 0.06f, 0.5f); });
            Add("lava_titan", "split crossing", BossFx.TitanSplit, HazardForm.Band, 12f, 1.6f, 0, fire, r => { r.Context.Count = 1; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 72, 0.06f, 0.5f); });
            Add("lava_titan", "crossing spray", BossFx.Magma, HazardForm.Circle, 0.8f, 0, 0, fire, r => { r.Context.Big = true; r.Context.Count = 2; r.Tall = 144; r.AtY = 0.72f; });
            Add("lava_titan", "ring", BossFx.TitanRing, HazardForm.Donut, 4.5f, 2.5f, 0, fire, r => { r.Context.Inner = 2.5f * T; r.Context.Dir = 90; r.Context.Shut = 1; (r.Wide, r.Tall, r.AtY) = (176, 176, 0.5f); });
            Add("lava_titan", "ring wide", BossFx.TitanRing, HazardForm.Donut, 9f, 6.6f, 0, fire, r => { r.Context.Inner = 6.6f * T; r.Context.Dir = 90; (r.Wide, r.Tall, r.AtY) = (304, 304, 0.5f); });
            Add("lava_titan", "spew", BossFx.TitanSpew, HazardForm.Cone, 5f, 70, 0, fire, r => { r.Context.Width = 70; r.AtX = 0.2f; r.AtY = 0.5f; r.Tall = 144; });
            Add("lava_titan", "heat", BossFx.TitanHeat, HazardForm.Circle, 9f, 0, 0, fire, r => { r.NoShape = true; r.Context.Behind = true; r.Context.Width = 360; r.Context.Inner = 1.2f * T; (r.Wide, r.Tall, r.AtY) = (304, 304, 0.5f); });
            Add("lava_titan", "heat stopped", BossFx.TitanHeat, HazardForm.Circle, 4f, 0, 0, fire, r => { r.NoShape = true; r.Context.Count = 1; r.Context.Inner = 1.2f * T; r.Tall = 144; });
            // Its own finisher (F2, WorldView.Finisher.cs): drawn in while it gathers, going off at its feet, the cracks after.
            Add("lava_titan", "fire_rain gather", BossFx.TitanGather, HazardForm.Circle, 5f, 0, 0, fire, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; (r.Wide, r.Tall, r.AtY) = (176, 160, 0.5f); });
            Add("lava_titan", "fire_rain erupt", BossFx.TitanEruption, HazardForm.Circle, 6f, 0, 0, fire, r => { r.NoShape = true; r.Finisher = true; r.Context.Count = 6; (r.Wide, r.Tall, r.AtY) = (224, 240, 0.36f); r.Times = new[] { 0.02f, 0.1f, 0.2f, 0.35f, 0.5f, 0.7f, 0.95f, 1.25f }; });
            Add("lava_titan", "fire_rain cooling", BossFx.TitanCooling, HazardForm.Circle, 4f, 0, 0, fire, r => { r.NoShape = true; r.Finisher = true; (r.Wide, r.Tall, r.AtY) = (160, 128, 0.5f); r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; });
            // The other bosses' finishers (F2, WorldView.Finisher.cs OwnOf): gathering, going off, after. Inner the arena's radius (9 tiles here).
            Add("cave_warden", "core_burst gather", BossFx.WardenGather, HazardForm.Circle, 4f, 0, 0, FxRamp.Fire, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (160, 160, 0.5f); });
            Add("cave_warden", "core_burst release", BossFx.WardenBurst, HazardForm.Circle, 9f, 0, 0, FxRamp.Fire, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("cave_warden", "core_burst after", BossFx.WardenScorch, HazardForm.Circle, 6f, 0, 0, FxRamp.Fire, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (224, 224, 0.5f); });
            Add("antlion", "maw gather", BossFx.AntlionGather, HazardForm.Circle, 9f, 0, 0, FxRamp.Sand, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("antlion", "maw release", BossFx.AntlionMaw, HazardForm.Circle, 4f, 0, 0, FxRamp.Sand, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (192, 192, 0.62f); });
            Add("antlion", "maw after", BossFx.AntlionFunnel, HazardForm.Circle, 5f, 0, 0, FxRamp.Sand, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (192, 192, 0.5f); });
            Add("crystal_queen", "shard_hail gather", BossFx.QueenGather, HazardForm.Circle, 9f, 0, 0, FxRamp.Crystal, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 6; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("crystal_queen", "shard_hail release", BossFx.QueenStars, HazardForm.Circle, 3f, 0, 0, FxRamp.Crystal, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 6; (r.Wide, r.Tall, r.AtY) = (128, 128, 0.5f); });
            Add("crystal_queen", "shard_hail after", BossFx.QueenBloom, HazardForm.Circle, 3f, 0, 0, FxRamp.Crystal, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 6; (r.Wide, r.Tall, r.AtY) = (128, 128, 0.5f); });
            Add("mad_general", "meteors gather", BossFx.GeneralGather, HazardForm.Circle, 9f, 0, 0, FxRamp.Fire, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 5; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("mad_general", "meteors release", BossFx.GeneralVolley, HazardForm.Circle, 9f, 0, 0, FxRamp.Fire, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 5; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("mad_general", "meteors after", BossFx.GeneralEmbers, HazardForm.Circle, 9f, 0, 0, FxRamp.Fire, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 5; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("black_knight", "judgement gather", BossFx.KnightGather, HazardForm.Circle, 3f, 0, 0, FxRamp.Steel, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (128, 192, 0.68f); });
            Add("black_knight", "judgement release", BossFx.KnightJudgement, HazardForm.Circle, 7f, 0, 0, FxRamp.Steel, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (256, 256, 0.5f); });
            Add("black_knight", "judgement after", BossFx.KnightRift, HazardForm.Circle, 7f, 0, 0, FxRamp.Steel, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (256, 256, 0.5f); });
            // Its leap (phase 2): the same picture fainter and smaller (WorldView.Finisher.cs WeakFxSize).
            Add("black_knight", "leap release (weak)", BossFx.KnightJudgement, HazardForm.Circle, 4.9f, 0, 0, FxRamp.Steel, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Weak = true; (r.Wide, r.Tall, r.AtY) = (192, 192, 0.5f); });
            Add("shrine_samurai", "ougi gather", BossFx.SamuraiGather, HazardForm.Circle, 8f, 0, 0, FxRamp.Spirit, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 9; (r.Wide, r.Tall, r.AtY) = (288, 288, 0.5f); });
            Add("shrine_samurai", "ougi release", BossFx.SamuraiFlash, HazardForm.Circle, 8f, 0, 0, FxRamp.Spirit, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 9; (r.Wide, r.Tall, r.AtY) = (288, 288, 0.5f); });
            Add("shrine_samurai", "ougi after", BossFx.SamuraiPetals, HazardForm.Circle, 8f, 0, 0, FxRamp.Spirit, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 9; (r.Wide, r.Tall, r.AtY) = (288, 288, 0.5f); });
            Add("tide_serpent", "tsunami gather", BossFx.SerpentGather, HazardForm.Circle, 9f, 0, 0, FxRamp.Cold, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("tide_serpent", "tsunami release", BossFx.SerpentTsunami, HazardForm.Circle, 9f, 0, 0, FxRamp.Cold, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("tide_serpent", "tsunami after", BossFx.SerpentFoam, HazardForm.Circle, 9f, 0, 0, FxRamp.Cold, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("silk_mother", "eight_legs gather", BossFx.SilkLegsGather, HazardForm.Circle, 3f, 0, 0, FxRamp.Spirit, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 8; (r.Wide, r.Tall, r.AtY) = (128, 128, 0.5f); });
            Add("silk_mother", "eight_legs release", BossFx.SilkLegs, HazardForm.Circle, 8.5f, 0, 0, FxRamp.Spirit, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 8; (r.Wide, r.Tall, r.AtY) = (304, 304, 0.5f); });
            Add("silk_mother", "eight_legs after", BossFx.SilkLegsVenom, HazardForm.Circle, 6f, 0, 0, FxRamp.Spirit, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 8; (r.Wide, r.Tall, r.AtY) = (224, 224, 0.5f); });
            Add("vein_eater", "cave_in gather", BossFx.VeinCaveGather, HazardForm.Circle, 9f, 0, 0, FxRamp.Dust, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 3; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("vein_eater", "cave_in release", BossFx.VeinCaveIn, HazardForm.Circle, 4f, 0, 0, FxRamp.Dust, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 3; (r.Wide, r.Tall, r.AtY) = (160, 160, 0.5f); });
            Add("vein_eater", "cave_in after", BossFx.VeinCaveRubble, HazardForm.Circle, 3f, 0, 0, FxRamp.Dust, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 3; (r.Wide, r.Tall, r.AtY) = (128, 128, 0.5f); });
            Add("vein_eater", "quake gather", BossFx.VeinQuakeGather, HazardForm.Circle, 3f, 0, 0, FxRamp.Dust, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (128, 128, 0.5f); });
            Add("vein_eater", "quake release", BossFx.VeinQuake, HazardForm.Circle, 5f, 0, 0, FxRamp.Dust, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (192, 192, 0.5f); });
            Add("vein_eater", "quake after", BossFx.VeinQuakeScar, HazardForm.Circle, 4f, 0, 0, FxRamp.Dust, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 0; (r.Wide, r.Tall, r.AtY) = (160, 160, 0.5f); });
            Add("void_lord", "black_holes gather", BossFx.VoidMaw, HazardForm.Circle, 6f, 0, 0, FxRamp.Violet, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 3; (r.Wide, r.Tall, r.AtY) = (224, 224, 0.5f); });
            Add("void_lord", "black_holes release", BossFx.VoidMawOpen, HazardForm.Circle, 2.5f, 0, 0, FxRamp.Violet, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 3; (r.Wide, r.Tall, r.AtY) = (112, 112, 0.5f); });
            Add("void_lord", "black_holes after", BossFx.VoidHollow, HazardForm.Circle, 2.5f, 0, 0, FxRamp.Violet, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 3; (r.Wide, r.Tall, r.AtY) = (112, 112, 0.5f); });
            Add("crown_wraith", "storm_brand gather", BossFx.WraithGather, HazardForm.Circle, 9f, 0, 0, FxRamp.Bolt, r => { r.Warning = true; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 2; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); });
            Add("crown_wraith", "storm_brand release", BossFx.WraithBolt, HazardForm.Circle, 3f, 0, 0, FxRamp.Bolt, r => { r.Times = new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.85f, 1.15f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 2; (r.Wide, r.Tall, r.AtY) = (128, 128, 0.5f); });
            Add("crown_wraith", "storm_brand after", BossFx.WraithScorch, HazardForm.Circle, 2.5f, 0, 0, FxRamp.Bolt, r => { r.Times = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4.2f, 5.1f }; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9 * T; r.Context.Count = 2; (r.Wide, r.Tall, r.AtY) = (112, 112, 0.5f); });
            foreach (var (name, fx, ramp, gather, times) in new[]
            {
                ("flash gather", BossFx.KyleMist, FxRamp.Mist, true, null), ("flash", BossFx.KyleFlash, FxRamp.Steel, false, new[] { 0.02f, 0.08f, 0.16f, 0.24f, 0.34f, 0.46f, 0.6f, 0.8f }),
                ("flash after", BossFx.KyleParted, FxRamp.Mist, false, new[] { 0.05f, 0.3f, 0.6f, 0.9f, 1.2f, 1.5f, 1.8f, 2.1f }),
                ("last_day gather", BossFx.KyleDusk, FxRamp.Blood, true, null), ("last_day", BossFx.KyleSeven, FxRamp.Blood, false, new[] { 0.05f, 0.3f, 0.8f, 1.2f, 1.7f, 2.1f, 2.6f, 3f }),
                ("last_day after", BossFx.KyleDawn, FxRamp.Holy, false, new[] { 0.05f, 0.2f, 0.4f, 0.6f, 0.9f, 1.2f, 1.6f, 2.1f }),
            })
                Add("hero_kyle", name, fx, HazardForm.Circle, 10.5f, 0, 0, ramp, r => { r.Warning = gather; r.NoShape = true; r.Finisher = true; r.Context.Inner = 10.5f * T; r.Context.Dir = 20; if (times != null) r.Times = times; (r.Wide, r.Tall, r.AtY) = (344, 344, 0.5f); });
            // Where his sword goes over each shape a beat may strike.
            foreach (var (name, form, size, width, ramp) in new[]
            {
                // His own, one clean stroke and the slit it leaves; then an echo's.
                ("own band", HazardForm.Band, 12f, 3.6f, FxRamp.Dawn), ("own cone", HazardForm.Cone, 5f, 150f, FxRamp.Dawn), ("own circle", HazardForm.Circle, 3.6f, 0f, FxRamp.Dawn),
                ("wake band", HazardForm.Band, 12f, 2.4f, FxRamp.Steel), ("wake cone", HazardForm.Cone, 5f, 170f, FxRamp.Blossom),
                ("wake circle", HazardForm.Circle, 3f, 0f, FxRamp.Violet), ("wake ring", HazardForm.Donut, 5f, 2f, FxRamp.Blood),
            })
                Add("hero_kyle", name, BossFx.KyleWake, form, size, width, 0, ramp, r =>
                {
                    r.Times = new[] { 0.02f, 0.05f, 0.09f, 0.13f, 0.18f, 0.25f, 0.34f, 0.44f };
                    r.Context.Form = form;
                    r.Context.Width = form == HazardForm.Cone ? width : width * T;
                    if (form == HazardForm.Donut) r.Context.Inner = width * T;
                    if (form == HazardForm.Band) (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 80, 0.06f, 0.5f);
                    else (r.Wide, r.Tall, r.AtX, r.AtY) = (192, 192, form == HazardForm.Cone ? 0.35f : 0.5f, 0.5f);
                });
            // The lump of iron a quake's shock breaks on, lying until it bursts.
            Add("vein_eater", "iron lump", BossFx.VeinLump, HazardForm.Circle, 3, 0, 0, FxRamp.Steel, r => { r.Context.Progress = 1.4f; (r.Wide, r.Tall, r.AtY) = (128, 112, 0.4f); });
            // What each of his blows does to the rock, and the ore he has eaten over it (BossFx.VeinEater.Rocks.cs).
            foreach (var (name, fx, form, size, ramp) in new[]
            {
                ("bank", BossFx.VeinBank, HazardForm.Circle, 2.6f, FxRamp.Dust), ("up", BossFx.VeinUp, HazardForm.Circle, 3.4f, FxRamp.Dust), ("up wide", BossFx.VeinUp, HazardForm.Circle, 6.5f, FxRamp.Dust), ("rake", BossFx.VeinRake, HazardForm.Cone, 9f, FxRamp.Dust),
                ("spike", BossFx.VeinSpike, HazardForm.Circle, 1.6f, FxRamp.Dust), ("stone", BossFx.VeinStone, HazardForm.Circle, 2.2f, FxRamp.Dust), ("pane", BossFx.VeinPane, HazardForm.Band, 9f, FxRamp.Dust), ("rift", BossFx.VeinRift, HazardForm.Circle, 6f, FxRamp.Dust),
                ("plate iron", BossFx.VeinPlate, HazardForm.Circle, 3f, FxRamp.Steel), ("plate iron cone", BossFx.VeinPlate, HazardForm.Cone, 9f, FxRamp.Steel), ("plate crystal", BossFx.VeinPlate, HazardForm.Circle, 3f, FxRamp.Spirit), ("plate coal", BossFx.VeinPlate, HazardForm.Circle, 5f, FxRamp.Fire), ("plate coal ring", BossFx.VeinPlate, HazardForm.Donut, 7f, FxRamp.Fire),
                ("scorch", BossFx.VeinScorch, HazardForm.Circle, 5f, FxRamp.Fire), ("bitten", BossFx.VeinBitten, HazardForm.Circle, 4f, FxRamp.Steel), ("feed", BossFx.VeinFeed, HazardForm.Circle, 4f, FxRamp.Steel), ("call", BossFx.VeinCall, HazardForm.Circle, 5f, FxRamp.Violet), ("come", BossFx.VeinCome, HazardForm.Circle, 2f, FxRamp.Violet),
                ("rush", BossFx.VeinRush, HazardForm.Band, 4f, FxRamp.Gold), ("cleft", BossFx.VeinCleft, HazardForm.Band, 4f, FxRamp.Dust), ("teeth", BossFx.VeinTeeth, HazardForm.Circle, 6.5f, FxRamp.Spirit), ("splint", BossFx.VeinSplint, HazardForm.Circle, 2f, FxRamp.Dust),
                ("shade", BossFx.VeinShade, HazardForm.Circle, 2.2f, FxRamp.Dust), ("head", BossFx.VeinHead, HazardForm.Circle, 2.6f, FxRamp.Steel), ("maw", BossFx.VeinMaw, HazardForm.Circle, 3f, FxRamp.Spirit), ("ticks", BossFx.VeinTicks, HazardForm.Circle, 2.6f, FxRamp.Fire), ("seam", BossFx.VeinSeam, HazardForm.Band, 6f, FxRamp.Spirit), ("dot", BossFx.VeinDot, HazardForm.Circle, 5f, FxRamp.Dust), ("top", BossFx.VeinTop, HazardForm.Circle, 2f, FxRamp.Steel), ("route", BossFx.VeinRoute, HazardForm.Band, 6f, FxRamp.Fire), ("wall", BossFx.VeinWall, HazardForm.Circle, 1f, FxRamp.Dust),
            })
                Add("vein_eater", name, fx, form, size, 0, 0, ramp, r =>
                {
                    r.Context.Form = form;
                    r.Context.Inner = form == HazardForm.Donut ? 4 * T : 0;
                    r.Context.Width = form == HazardForm.Cone ? 90 : form == HazardForm.Donut ? 4 * T : form == HazardForm.Band ? 2.4f * T : 0;
                    r.Context.Count = name.StartsWith("plate") ? (int)(ramp == FxRamp.Steel ? Game.Core.VeinOre.Iron : ramp == FxRamp.Spirit ? Game.Core.VeinOre.Crystal : Game.Core.VeinOre.Coal) : 1;
                    (r.Wide, r.Tall, r.AtY) = (232, 232, 0.5f);
                    if (form == HazardForm.Cone) (r.AtX, r.Wide, r.Tall) = (0.1f, 176, 224);
                    if (form == HazardForm.Band) (r.AtX, r.Tall) = (0.2f, 112);
                    if (fx is BossFx.VeinShade or BossFx.VeinHead or BossFx.VeinMaw or BossFx.VeinTicks or BossFx.VeinSeam or BossFx.VeinDot or BossFx.VeinTop or BossFx.VeinRoute or BossFx.VeinWall)
                    {
                        r.Warning = true;
                        r.Context.Progress = 0.8f;
                    }
                    if (fx is BossFx.VeinTop or BossFx.VeinRoute or BossFx.VeinWall or BossFx.VeinFeed or BossFx.VeinCall or BossFx.VeinCome or BossFx.VeinTeeth or BossFx.VeinSplint or BossFx.VeinScorch or BossFx.VeinBitten) r.NoShape = true;
                });
            var after = new[] { 0.05f, 0.4f, 1f, 1.6f, 2.4f, 3.2f, 4f, 4.8f };
            var land = new[] { 0.02f, 0.1f, 0.2f, 0.35f, 0.5f, 0.75f, 1.1f, 1.5f };
            foreach (var (name, fx, gather, times) in new[]
            {
                ("plague_banner gather", BossFx.PlagueSpores, true, null), ("plague_banner", BossFx.PlagueRot, false, land), ("plague_banner after", BossFx.PlagueFlakes, false, after),
                ("rat_flood gather", BossFx.FloodGather, true, null), ("rat_flood", BossFx.FloodRelease, false, land), ("rat_flood after", BossFx.FloodAfter, false, after),
            })
                Add("plague_marshal", name, fx, HazardForm.Circle, 9f, 0, 0, FxRamp.Leaf, r => { r.Warning = gather; r.NoShape = true; r.Finisher = true; r.Context.Inner = 9f * T; (r.Wide, r.Tall, r.AtY) = (320, 320, 0.5f); if (times != null) r.Times = times; });
            foreach (var (name, fx, ramp, size, times) in new[]
            {
                ("fallen_rain gather", BossFx.ApostleVigil, FxRamp.Violet, 10.5f, null), ("fallen_rain", BossFx.ApostleFallen, FxRamp.Violet, 4.5f, new[] { 0.02f, 0.08f, 0.16f, 0.24f, 0.36f, 0.5f, 0.7f, 0.9f }),
                ("fallen_rain after", BossFx.ApostlePlumes, FxRamp.Shade, 10.5f, new[] { 0.05f, 0.4f, 0.8f, 1.2f, 1.6f, 2f, 2.4f, 2.8f }),
                ("nameless gather", BossFx.ApostleName, FxRamp.Holy, 10.5f, null), ("nameless", BossFx.ApostleSentence, FxRamp.Holy, 10.5f, new[] { 0.02f, 0.07f, 0.14f, 0.24f, 0.36f, 0.5f, 0.8f, 1.1f }),
                ("nameless after", BossFx.ApostleErased, FxRamp.Violet, 10.5f, new[] { 0.05f, 0.3f, 0.6f, 0.9f, 1.3f, 1.7f, 2.1f, 2.4f }),
            })
                Add("fallen_apostle", name, fx, HazardForm.Circle, size, 0, 0, ramp, r => { r.Warning = times == null; r.NoShape = true; r.Finisher = true; r.Context.Inner = 10.5f * T; if (times != null) r.Times = times; (r.Wide, r.Tall, r.AtY) = (344, 344, 0.5f); });
            foreach (var (name, fx, size, width, big, gather, times) in new[]
            {
                ("black_fire", BossFx.DemonFire, 2.4f, 0f, false, false, null), ("my_shade", BossFx.DemonShade, 3.2f, 120f, false, false, null), ("lou_face", BossFx.DemonGlass, 1.6f, 0f, false, false, null),
                ("mirror_crown gather", BossFx.DemonCrown, 8f, 0f, true, true, null), ("mirror_crown", BossFx.DemonLance, 2.8f, 0f, false, false, new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.42f, 0.6f, 0.8f, 1f }),
                ("mirror_crown after", BossFx.DemonAsh, 9f, 0f, true, false, new[] { 0.05f, 0.3f, 0.6f, 0.9f, 1.2f, 1.5f, 1.8f, 2.1f }),
                ("dawn gather", BossFx.DemonDusk, 10f, 0f, true, true, null), ("dawn", BossFx.DemonNight, 10f, 0f, true, false, new[] { 0.02f, 0.08f, 0.16f, 0.28f, 0.4f, 0.55f, 0.7f, 0.9f }),
                ("dawn after", BossFx.DemonDawn, 10f, 0f, true, false, new[] { 0.05f, 0.2f, 0.5f, 0.8f, 1.2f, 1.6f, 2.1f, 2.7f }),
            })
                Add("old_demon_king", name, fx, width > 0 ? HazardForm.Cone : HazardForm.Circle, size, width, 0, FxRamp.Blackfire, r => { r.Warning = gather; r.NoShape = big; r.Finisher = big; r.Context.Inner = big ? size * T : 0; r.Context.Width = width; if (times != null) r.Times = times; (r.Wide, r.Tall, r.AtY) = big ? (344, 344, 0.5f) : (136, 136, 0.45f); });
            // The king's rings and the curl of his spiral's fire, then the colossus's bell.
            Add("old_demon_king", "echo_tide", BossFx.DemonTide, HazardForm.Circle, 6f, 0, 0, FxRamp.Blackfire, r => (r.Wide, r.Tall, r.AtY) = (232, 232, 0.5f));
            Add("old_demon_king", "spiral", BossFx.DemonCurl, HazardForm.Circle, 2.7f, 0, 0, FxRamp.Blackfire, r => { r.Context.Count = 1; (r.Wide, r.Tall, r.AtY) = (136, 136, 0.45f); });
            foreach (var (name, fx, size, count, times) in new[]
            {
                ("noon_bell gather", BossFx.ColossusHours, 4f, 0, null), ("noon_bell", BossFx.ColossusToll, 10.5f, 0, new[] { 0.02f, 0.1f, 0.2f, 0.32f, 0.46f, 0.62f, 0.85f, 1.1f }),
                ("noon_bell after", BossFx.ColossusStopped, 6f, 0, new[] { 0.05f, 0.4f, 0.8f, 1.4f, 2f, 2.7f, 3.4f, 4f }),
                ("time_stop gather", BossFx.ColossusHours, 4f, 1, null), ("time_stop after", BossFx.ColossusStopped, 6f, 1, new[] { 0.05f, 0.4f, 0.8f, 1.4f, 2f, 2.7f, 3.4f, 4f }),
            })
                Add("royal_colossus", name, fx, HazardForm.Circle, size, 0, 90, FxRamp.Gold, r => { r.Warning = times == null; r.NoShape = true; r.Finisher = true; r.Context.Inner = 10.5f * T; r.Context.Count = count; if (times != null) r.Times = times; (r.Wide, r.Tall, r.AtY) = size > 8 ? (344, 344, 0.5f) : (216, 216, 0.5f); });
            // What every beat gets (Docs/BossRework.md 3), in the stuff of each boss that has them: gathering over the mark,
            // landing, smouldering after, landing again as an echo; then the other shapes once.
            void Surge(string boss, string attack, BossFx fx, HazardForm form, float size, float width, bool echo = false)
            {
                var theme = SurgeTheme.Of(boss, attack);
                string what = fx == BossFx.SurgeGather ? "gathers" : fx == BossFx.SurgeAsh ? "smoulders" : echo ? "lands again" : "lands";
                Add(boss, $"beat {attack} {form} {what}", fx, form, size, width, 0, echo ? theme.Echo : theme.Ramp, r =>
                {
                    r.Warning = fx == BossFx.SurgeGather;
                    r.NoShape = fx == BossFx.SurgeAsh;
                    r.Context.Form = form;
                    r.Context.Motif = theme.Motif;
                    r.Context.Glow = echo ? theme.Echo : theme.Glow;
                    r.Context.Progress = 1;
                    if (form == HazardForm.Cone) r.Context.Width = width;
                    if (fx == BossFx.SurgeAsh) r.Times = new[] { 0.1f, 0.5f, 0.9f, 1.3f, 1.7f, 2.1f, 2.6f, 3f };
                    (r.Wide, r.Tall, r.AtX, r.AtY) = form == HazardForm.Band ? (216, 80, 0.06f, 0.55f) : form == HazardForm.Cone ? (136, 176, 0.2f, 0.5f) : (136, 136, 0.5f, 0.55f);
                });
            }
            foreach (var (boss, attack) in new[]
            {
                ("gate_twins", "ice_lance"), ("gate_twins_ember", "cinder_fall"), ("hero_kyle", "cuts"), ("royal_colossus", "hands"), ("plague_marshal", "spore"),
                ("old_demon_king", "black_fire"), ("void_devourer", "bite"), ("fallen_apostle", "feather"),
            })
            {
                Surge(boss, attack, BossFx.SurgeGather, HazardForm.Circle, 2.6f, 0);
                Surge(boss, attack, BossFx.SurgeBurst, HazardForm.Circle, 2.6f, 0);
                Surge(boss, attack, BossFx.SurgeAsh, HazardForm.Circle, 2.6f, 0);
                Surge(boss, attack, BossFx.SurgeBurst, HazardForm.Circle, 2.6f, 0, true);
            }
            foreach (var fx in new[] { BossFx.SurgeGather, BossFx.SurgeBurst, BossFx.SurgeAsh })
                Surge("mad_general", "cleave", fx, HazardForm.Band, 4.4f, 5.6f);
            foreach (var (name, fx, form, size, width) in new[]
            {
                ("ghosts thrust", BossFx.GhostSpears, HazardForm.Band, 4.4f, 5.6f), ("ghosts shoot", BossFx.GhostVolley, HazardForm.Circle, 3.3f, 0f),
                ("ghosts stamp", BossFx.GhostStamp, HazardForm.Band, 7f, 7f), ("ghosts shut", BossFx.GhostShut, HazardForm.Band, 5.6f, 11f),
                ("ghosts close in", BossFx.GhostCore, HazardForm.Circle, 5f, 0f),
                ("ghosts pikes", BossFx.GhostPikes, HazardForm.Band, 12f, 4.6f), ("ghosts ride", BossFx.GhostRide, HazardForm.Band, 5.6f, 4.8f),
            })
                Add("mad_general", name, fx, form, size, width, 0, FxRamp.Soul, r =>
                {
                    r.Context.Form = form;
                    r.Context.Glow = FxRamp.Mist;
                    (r.Wide, r.Tall, r.AtX, r.AtY) = form == HazardForm.Band ? (176, 200, 0.12f, 0.5f) : (184, 184, 0.5f, 0.55f);
                });
            // What each order of his leaves on its mark.
            foreach (var (name, order, form, size, width, big) in new[]
            {
                ("order cleave", GeneralOrder.Cleave, HazardForm.Band, 4.8f, 6.6f, false), ("order own cut", GeneralOrder.Cleave, HazardForm.Band, 2.4f, 0f, true),
                ("order cross", GeneralOrder.Cross, HazardForm.Band, 6.2f, 4.6f, false), ("order crossing", GeneralOrder.Cross, HazardForm.Circle, 2f, 0f, true),
                ("order spiral", GeneralOrder.Spiral, HazardForm.Band, 9.6f, 5.6f, false), ("order wake", GeneralOrder.Wake, HazardForm.Band, 7f, 7f, false),
                ("order rally", GeneralOrder.Ring, HazardForm.Band, 4.4f, 7.4f, false), ("order apart", GeneralOrder.Ring, HazardForm.Band, 4.4f, 7.4f, true),
                ("order cavalry", GeneralOrder.Cavalry, HazardForm.Band, 6.5f, 4.8f, false), ("order hellfire", GeneralOrder.Hellfire, HazardForm.Circle, 3.3f, 0f, false),
                ("order walls", GeneralOrder.Volley, HazardForm.Band, 4.4f, 12f, false), ("order core", GeneralOrder.Volley, HazardForm.Circle, 5f, 0f, false),
                ("order charge", GeneralOrder.Charge, HazardForm.Band, 9f, 4.6f, true), ("order wedge", GeneralOrder.Charge, HazardForm.Band, 5.4f, 4.6f, false),
                ("order call", GeneralOrder.Call, HazardForm.Circle, 2f, 0f, false), ("order risen", GeneralOrder.Risen, HazardForm.Circle, 1f, 0f, false),
            })
                Add("mad_general", name, BossFx.GhostOrder, form, size, width, 0, FxRamp.Soul, r =>
                {
                    r.Context.Form = form;
                    (r.Context.Count, r.Context.Big) = ((int)order, big);
                    (r.Wide, r.Tall, r.AtX, r.AtY) = form == HazardForm.Band ? (176, 200, 0.12f, 0.5f) : (184, 184, 0.5f, 0.55f);
                });
            Surge("old_demon_king", "spear", BossFx.SurgeBurst, HazardForm.Band, 12f, 1.8f);
            Surge("old_demon_king", "gesture", BossFx.SurgeBurst, HazardForm.Circle, 3.1f, 0);
            Surge("old_demon_king", "echo_tide", BossFx.SurgeBurst, HazardForm.Donut, 3.6f, 1.4f);
            Add("old_demon_king", "spear", BossFx.DemonSpear, HazardForm.Band, 12f, 2.8f, 0, FxRamp.Blackfire, r => { r.Wide = 216; r.Tall = 96; r.AtX = 0.06f; r.AtY = 0.5f; });
            var voidRamp = FxRamp.Violet;
            Add("void_lord", "grasp", BossFx.VoidClaw, HazardForm.Cone, 3.8f, 110, 0, voidRamp, r => { r.Context.Width = 110; r.AtX = 0.2f; r.AtY = 0.5f; r.Tall = 144; });
            Add("void_lord", "beam", BossFx.Rift, HazardForm.Band, 12f, 1.6f, 0, voidRamp, r => { r.Wide = 216; r.Tall = 72; r.AtX = 0.06f; r.AtY = 0.5f; });
            Add("void_lord", "void_lance", BossFx.Rift, HazardForm.Band, 12f, 1.6f, 0, voidRamp, r => { r.Context.Big = true; r.Wide = 216; r.Tall = 72; r.AtX = 0.06f; r.AtY = 0.5f; });
            Add("void_lord", "star_fall", BossFx.Comet, HazardForm.Circle, 1.8f, 0, 0, voidRamp, r => { r.Tall = 144; r.AtY = 0.78f; });
            Add("void_lord", "collapse", BossFx.Singularity, HazardForm.Circle, 2.6f, 0, 0, voidRamp, r => r.Tall = 128);
            Add("void_lord", "black_holes", BossFx.Singularity, HazardForm.Circle, 1.6f, 0, 0, voidRamp, r => r.Context.Big = true);
            Add("void_lord", "gravity_share", BossFx.Singularity, HazardForm.Circle, 2f, 0, 0, null, r => { r.Tone = WarnTone.Gather; r.Context.Ramp = voidRamp; r.Context.Big = true; r.Tall = 128; });
            Add("void_lord", "event_horizon", BossFx.Horizon, HazardForm.Donut, 9f, 3f, 0, voidRamp, r => { r.Context.Inner = 3f * T; (r.Wide, r.Tall, r.AtY) = (304, 304, 0.5f); });
            Add("void_lord", "void_ripple", BossFx.Horizon, HazardForm.Donut, 7.5f, 1.2f, 0, voidRamp, r => { r.Context.Inner = 1.2f * T; (r.Wide, r.Tall, r.AtY) = (256, 256, 0.5f); });
            Add("void_lord", "star", BossFx.VoidStar, HazardForm.Circle, 1.8f, 0, 0, FxRamp.Cold, r => { r.NoShape = true; r.Context.Inner = 7 * T; r.Context.Dir = 150; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 160, 0.7f, 0.5f); });
            Add("void_lord", "beam gap", BossFx.VoidGap, HazardForm.Circle, 1.6f, 0, 0, FxRamp.Cold, r => r.NoShape = true);
            Add("void_lord", "blink pass", BossFx.VoidPass, HazardForm.Band, 9f, 1.6f, 0, FxRamp.Cold, r => { r.NoShape = true; (r.Wide, r.Tall, r.AtX, r.AtY) = (216, 72, 0.06f, 0.5f); });
            Add("void_lord", "rewind", BossFx.VoidReturn, HazardForm.Circle, 6f, 0, 0, FxRamp.Cold, r => { (r.Wide, r.Tall, r.AtY) = (224, 224, 0.5f); });
            var dust = FxRamp.Dust;
            Add("stone", "slam", BossFx.Slam, HazardForm.Circle, 2.5f, 0, 0, dust, r => r.Tall = 112);
            Add("stone", "slam over cracks", BossFx.Slam, HazardForm.Circle, 2f, 0, 0, dust, r => r.Context.Plain = true);
            Add("stone", "cave_in", BossFx.Slam, HazardForm.Circle, 1.6f, 0, 0, dust, r => r.Context.Big = true);
            Add("stone", "sweep", BossFx.Sweep, HazardForm.Cone, 4f, 120, 0, dust, r => { r.Context.Width = 120; r.AtX = 0.2f; r.AtY = 0.5f; r.Tall = 144; });
            Add("stone", "shockwave", BossFx.Rumble, HazardForm.Donut, 5f, 2f, 0, dust, r => { r.Context.Inner = 2 * T; (r.Wide, r.Tall, r.AtY) = (184, 184, 0.5f); });
            Add("stone", "rock_trail", BossFx.Spike, HazardForm.Circle, 1.1f, 0, 0, dust);
            Add("stone", "stones", BossFx.Cinders, HazardForm.Circle, 1, 0, 0, dust, r => { r.NoShape = true; r.Tall = 64; r.Context = new BossContext { Ramp = dust, Size = 28, Count = 8, Width = 360, Dir = 90, Seed = 4 }; });
            var sand = FxRamp.Sand;
            // What each of its blows is made of (BossFx.Antlion.Sands.cs).
            foreach (var (name, fx, form, size) in new[]
                {
                    ("gape pull", BossFx.AntlionPull, HazardForm.Cone, 7f), ("snap jaws", BossFx.AntlionSnap, HazardForm.Circle, 6.8f), ("bite cave", BossFx.AntlionCave, HazardForm.Circle, 5f), ("spill furrow", BossFx.AntlionFurrow, HazardForm.Circle, 3f),
                    ("fount", BossFx.AntlionFount, HazardForm.Circle, 4.2f), ("path", BossFx.AntlionTrail, HazardForm.Circle, 2.6f), ("path end", BossFx.AntlionTrail, HazardForm.Circle, 2.6f), ("puff", BossFx.AntlionPuff, HazardForm.Circle, 2f), ("sink", BossFx.AntlionSink, HazardForm.Circle, 5.5f),
                    ("sink ring", BossFx.AntlionSink, HazardForm.Donut, 6f), ("rise ring", BossFx.AntlionRise, HazardForm.Donut, 6f), ("strata ring", BossFx.AntlionStrata, HazardForm.Donut, 6f), ("strata cone", BossFx.AntlionStrata, HazardForm.Cone, 7f), ("teeth", BossFx.AntlionTeeth, HazardForm.Circle, 4f),
                    ("gleam", BossFx.AntlionGleam, HazardForm.Circle, 5f), ("implode", BossFx.AntlionImplode, HazardForm.Circle, 7f), ("stirs", BossFx.AntlionStirs, HazardForm.Circle, 3.2f), ("sting", BossFx.AntlionSting, HazardForm.Circle, 1.4f), ("split", BossFx.AntlionSplit, HazardForm.Band, 2.5f),
                    ("groove", BossFx.AntlionGroove, HazardForm.Circle, 2.6f), ("cracks", BossFx.AntlionCracks, HazardForm.Circle, 2.2f), ("stem", BossFx.AntlionStem, HazardForm.Circle, 4.2f), ("brink", BossFx.AntlionBrink, HazardForm.Circle, 6.6f),
                })
                Add("antlion", name, fx, form, size, 0, 0, sand, r =>
                {
                    r.Context.Form = form;
                    r.Context.Inner = form == HazardForm.Circle ? 0 : 180;
                    r.Context.Big = name == "path end";
                    r.Context.Width = form == HazardForm.Cone ? 90 : form == HazardForm.Donut ? 44 : form == HazardForm.Band ? 0.6f * 16 : 0;
                    (r.Wide, r.Tall, r.AtY) = (232, 232, 0.5f);
                    if (form == HazardForm.Cone) (r.AtX, r.Wide, r.Tall) = (0.06f, 200, 184);
                    if (fx is BossFx.AntlionGroove or BossFx.AntlionCracks or BossFx.AntlionStem or BossFx.AntlionBrink)
                    {
                        r.Warning = true;
                        r.Context.Progress = 0.8f;
                        r.Context.Count = 2;
                        if (fx == BossFx.AntlionGroove) (r.Context.Inner, r.Context.Width) = (42, 100);
                    }
                    if (fx is BossFx.AntlionStirs or BossFx.AntlionSting or BossFx.AntlionImplode or BossFx.AntlionGleam or BossFx.AntlionTeeth or BossFx.AntlionBrink) r.NoShape = true;
                });
            Add("antlion", "bite", BossFx.SandBurst, HazardForm.Cone, 3.2f, 90, 0, sand, r => { r.Context.Width = 90; r.AtX = 0.25f; r.AtY = 0.5f; });
            Add("antlion", "sand_jet", BossFx.SandJet, HazardForm.Band, 10f, 1.4f, 0, sand, r => { r.Wide = 184; r.Tall = 64; r.AtX = 0.06f; r.AtY = 0.5f; });
            Add("antlion", "pit", BossFx.Whirl, HazardForm.Circle, 2.2f, 0, 0, sand);
            Add("antlion", "sandstorm", BossFx.Whirl, HazardForm.Circle, 1.8f, 0, 0, null, r => { r.Tone = WarnTone.Gather; r.Context.Ramp = sand; r.Context.Big = true; });
            Add("antlion", "sand_trail", BossFx.SandBurst, HazardForm.Circle, 1.1f, 0, 0, sand, r => r.Context.Width = 0);
            Add("antlion", "quicksand", BossFx.Rumble, HazardForm.Donut, 6f, 2.4f, 0, sand, r => { r.Context.Inner = 2.4f * T; (r.Wide, r.Tall, r.AtY) = (216, 216, 0.5f); });
            // The running sand (Docs/BossRemake.md 4), Inner the way it runs.
            Add("antlion", "run ring", BossFx.AntlionRun, HazardForm.Donut, 6f, 2.4f, 0, sand, r => { r.Context.Form = HazardForm.Donut; r.Warning = true; r.Context.Width = 2.4f * T; r.Context.Progress = 0.5f; (r.Wide, r.Tall, r.AtY) = (216, 216, 0.5f); });
            Add("antlion", "run slide", BossFx.AntlionRun, HazardForm.Cone, 9f, 60, 0, sand, r => { r.Context.Form = HazardForm.Cone; r.Warning = true; r.Context.Width = 60; r.Context.Inner = 0; r.Context.Progress = 0.5f; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 168, 0.06f, 0.5f); });
            Add("antlion", "ring", BossFx.AntlionSlump, HazardForm.Donut, 6f, 2.4f, 0, sand, r => { r.Context.Form = HazardForm.Donut; r.Context.Width = 2.4f * T; (r.Wide, r.Tall, r.AtY) = (216, 216, 0.5f); });
            Add("antlion", "slide", BossFx.AntlionSlump, HazardForm.Cone, 9f, 60, 0, sand, r => { r.Context.Form = HazardForm.Cone; r.Context.Width = 60; r.Context.Inner = 0; (r.Wide, r.Tall, r.AtX, r.AtY) = (200, 184, 0.06f, 0.5f); });
            Add("antlion", "heap", BossFx.AntlionHeap, HazardForm.Circle, 3.4f, 0, 0, sand, r => { r.Context.Form = HazardForm.Circle; r.Context.Inner = -90; (r.Wide, r.Tall, r.AtY) = (152, 152, 0.45f); });
            Add("antlion", "hump", BossFx.AntlionHump, HazardForm.Circle, 2.5f, 0, 0, sand, r => { r.Context.Form = HazardForm.Circle; (r.Wide, r.Tall, r.AtY) = (152, 152, 0.45f); });
            Add("antlion", "flick", BossFx.AntlionSpray, HazardForm.Cone, 9f, 60, 0, sand, r => { r.Context.Form = HazardForm.Cone; r.Context.Width = 60; r.Context.Inner = 0; (r.Wide, r.Tall, r.AtX, r.AtY) = (184, 168, 0.06f, 0.5f); });
            Add("antlion", "jaws", BossFx.AntlionShears, HazardForm.Cone, 7.5f, 100, 0, sand, r => { r.Context.Form = HazardForm.Cone; r.Times = new[] { 0.02f, 0.06f, 0.1f, 0.14f, 0.2f, 0.3f, 0.45f, 0.6f }; r.Context.Width = 100; r.Context.Inner = 0; (r.Wide, r.Tall, r.AtX, r.AtY) = (152, 216, 0.06f, 0.5f); });
            Add("antlion", "sand", BossFx.Cinders, HazardForm.Circle, 1, 0, 0, sand, r => { r.NoShape = true; r.Tall = 48; r.Context = new BossContext { Ramp = sand, Size = 20, Count = 3, Dir = 120, Seed = 4 }; });
            foreach (var (name, ramp) in new[] { ("lava", FxRamp.Fire), ("void", FxRamp.Violet), ("water", FxRamp.Cold), ("wraith", FxRamp.Spirit), ("wraith bolt", FxRamp.Bolt) })
            {
                Add("elements", name + " circle", BossFx.Element, HazardForm.Circle, 2.2f, 0, 0, ramp, r => r.Tall = 128);
                Add("elements", name + " wedge", BossFx.Element, HazardForm.Cone, 3.8f, 90, 0, ramp, r => { r.Context.Width = 90; r.Context.Form = HazardForm.Cone; r.AtX = 0.2f; r.AtY = 0.55f; r.Tall = 128; });
                Add("elements", name + " line", BossFx.Element, HazardForm.Band, 11f, 1.5f, 0, ramp, r => { r.Context.Form = HazardForm.Band; r.Wide = 200; r.Tall = 96; r.AtX = 0.06f; r.AtY = 0.6f; });
                Add("elements", name + " ring", BossFx.Element, HazardForm.Donut, 6.5f, 2.4f, 0, ramp, r => { r.Context.Form = HazardForm.Donut; r.Context.Inner = 2.4f * T; r.Context.Width = 0; (r.Wide, r.Tall, r.AtY) = (232, 232, 0.5f); });
            }
            // F2: shots let fly. A fan of three (fire), a round of twelve (crystal) and of thirty-two (the void), one
            // shot of sand, and a monster's own colour.
            void Fired(string name, FxRamp ramp, int count, float spread, float far, uint tint = 0) =>
                Add("muzzle", name, BossFx.Muzzle, HazardForm.Circle, 1, 0, 0, ramp, r =>
                {
                    r.NoShape = true;
                    (r.Tall, r.AtY, r.AtX) = (spread >= 300 ? 96 : 64, 0.5f, spread >= 300 ? 0.5f : 0.3f);
                    r.Context = new BossContext { Ramp = ramp, Tint = tint, Size = far, Count = count, Width = spread, Dir = spread >= 300 ? 20 : 10, Seed = 4 + rows.Count };
                });
            Fired("fan of 3 (fire)", FxRamp.Fire, 3, 40, 22);
            Fired("round of 12 (crystal)", FxRamp.Crystal, 12, 360, 26);
            Fired("round of 32 (void)", FxRamp.Violet, 32, 360, 26);
            Fired("one (sand)", FxRamp.Sand, 1, 0, 14);
            Fired("one (a kind's own colour)", FxRamp.Plain, 1, 0, 8, MonsterFx.TintOf(Rgba.Hex("#8CD94D")));
            HydraRows((name, fx, form, size, width, more) => Add("black_hydra", name, fx, form, size, width, 0, FxRamp.Lake, more));
            // A finisher's rows (warn strong in the sheet) have the finisher's limits (F1).
            var finishers = Finishers();
            foreach (var row in rows) row.Finisher |= finishers.Contains(row.Boss + "/" + row.Name);
            return rows;
        }

        public static bool Write(string folder, PixelImage floor, string only = null)
        {
            Directory.CreateDirectory(folder);
            var report = new List<string>();
            bool fine = true;
            foreach (var boss in Rows().Where(row => only == null || row.Boss == only).GroupBy(row => row.Boss))
            {
                var sheet = new List<List<PixelImage>>();
                foreach (var row in boss)
                {
                    var cells = new List<PixelImage>();
                    int most = 0, lights = 0;
                    var stamps = new List<FxStamp>();
                    for (int i = 0; i < Ages.Length; i++)
                    {
                        cells.Add(Cell(row, floor, row.Warning ? Fills[i] : (row.Times ?? Ages)[i]));
                    }
                    // The limits, at every thirtieth of a second of its life.
                    for (float t = 0; t < (row.Warning ? 2 : 8); t += 1 / 30f)
                    {
                        stamps.Clear();
                        var context = row.Context;
                        if (row.Warning) context.Progress = t / 2;
                        if (!BossEffects.Stamps(row.Fx, context, row.Warning ? 0 : t, stamps)) break;
                        most = Math.Max(most, stamps.Count(stamp => stamp.Shape != FxShape.Light));
                        lights = Math.Max(lights, stamps.Count(stamp => stamp.Shape == FxShape.Light));
                    }
                    report.Add($"{row.Boss} {row.Name}: {most} pieces, {lights} lights");
                    int mostPieces = row.Finisher ? BossEffects.FinisherMost : BossEffects.Most;
                    int mostLights = row.Finisher ? FxLayers.FinisherMostLights : FxLayers.MostLights;
                    if (most > mostPieces || lights > mostLights)
                    {
                        Console.Error.WriteLine($"boss effect {row.Boss} {row.Name}: {most} pieces and {lights} lights at once, more than {mostPieces} and {mostLights}");
                        fine = false;
                    }
                    sheet.Add(cells);
                }
                var image = SkillFxPreview.Sheet(sheet);
                Png.Save(SkillFxPreview.Scaled(image, 2), Path.Combine(folder, boss.Key + ".png"));
                Png.Save(SkillFxPreview.Scaled(SkillFxPreview.Grey(image), 2), Path.Combine(folder, boss.Key + "_gray.png"));
            }
            File.WriteAllLines(Path.Combine(folder, "report.txt"), report);
            Console.WriteLine($"Wrote bossfx/<boss>.png, <boss>_gray.png and report.txt to {folder}");
            return fine;
        }

        static PixelImage Cell(Row row, PixelImage floor, float t)
        {
            var cell = new PixelImage(row.Wide, row.Tall);
            for (int y = 0; y < cell.Height; y++)
                for (int x = 0; x < cell.Width; x++)
                    cell[x, y] = floor[x % floor.Width, y % floor.Height];
            float ox = (float)Math.Round(row.Wide * row.AtX), oy = (float)Math.Round(row.Tall * row.AtY);
            var stamps = new List<FxStamp>();
            var context = row.Context;
            if (row.Warning) context.Progress = t;
            BossEffects.Stamps(row.Fx, context, row.Warning ? 0 : t, stamps);
            foreach (var stamp in stamps) if (stamp.Ground) MonsterFxPreview.Blit(cell, ox, oy, stamp);
            if (!row.NoShape)
            {
                var field = HazardArt.Field(row.Form, row.Size, row.Width, row.Degrees * (float)Math.PI / 180);
                var buffer = field.Buffer();
                bool drawn = true;
                if (row.Warning) HazardArt.Warn(field, row.Tone, (float)Math.Floor(t * HazardArt.FillSteps) / HazardArt.FillSteps, false, false, buffer, false);
                else
                {
                    drawn = HazardArt.Blast(field, row.Element.HasValue ? SkillFxArt.Ramp5(row.Element.Value) : HazardArt.Tone(row.Tone), t, 3, buffer, false);
                    if (!drawn && row.Boss == "hero_kyle" && row.Fx == BossFx.KyleWake) HazardArt.CutScar(field, 3, buffer, false);
                    else if (!drawn) HazardArt.Scar(field, FloorStuff.Stone, 3, buffer, false);
                }
                var shape = HazardArt.Image(field, buffer);
                int left = (int)(ox - field.OriginX * field.Scale), top = (int)(oy - field.OriginY * field.Scale);
                for (int y = 0; y < shape.Height * field.Scale; y++)
                    for (int x = 0; x < shape.Width * field.Scale; x++)
                    {
                        var c = shape[x / field.Scale, y / field.Scale];
                        if (c.A > 0 && cell.Inside(left + x, top + y)) cell.Blend(left + x, top + y, c);
                    }
            }
            foreach (var stamp in stamps) if (!stamp.Ground && stamp.Shape != FxShape.Light) MonsterFxPreview.Blit(cell, ox, oy, stamp);
            return cell;
        }
    }
}
