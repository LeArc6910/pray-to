namespace Game.Client
{
    // The songs of the vein eater's two finishers (Docs/BossUltimate.md 4), both of his work song's hammers.
    static partial class MusicArt
    {
        static partial void VeinEaterFinales(int which, ref Style style) => style = which switch
        {
            // Under the ground with him: the bass digging in even eighths a fourth lower, the lead only a hum that slips by
            // half a step as the layers do, picks answering each other in the rock.
            1 => new Style
            {
                Bpm = 128, Root = 36, Scale = Phrygian, Chords = new[] { 0, 0, 1, 0, 3, 3, 1, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8, BassVolume = 0.34f,
                Lead = Wave.Triangle, LeadOctave = 0, LeadVolume = 0.2f, Arp = Wave.Bell, ArpRate = 2, ArpOctave = 1, ArpVolume = 0.08f, Rest = 0.5f, Pad = Wave.Saw, PadVolume = 0.04f,
                Kick = "x...x...x...x...", Tom = "..x..x....x..x..", Tek = "x..x..x...x.x...", Echo = 0.35f, Seed = 77,
            },
            // The working coming down: the whole gang's song at a run, the hammers now the timbers breaking, a bell rung for
            // everyone to get out.
            2 => new Style
            {
                Bpm = 142, Root = 41, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4, 0, 5, 1, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.24f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.08f, Rest = 0.18f, Pad = Wave.Sine, PadVolume = 0.06f,
                Kick = "x..x..x.x..x..x.", Snare = "....X.......X.xx", Tek = "x.x.x.x.x.x.x.x.", Tom = "......x...x...xx", Echo = 0.22f, Seed = 78,
            },
            _ => null,
        };
    }
}
