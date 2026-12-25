namespace Game.Client
{
    // The crystal queen's two (Docs/BossUltimate.md): inside the stone, glass struck in threes over a deep hum, every
    // stroke of it coming back from the walls; and the crown's stars, a line of bells climbing without a rest over a beat
    // that runs, in the brightest of the scales.
    static partial class MusicArt
    {
        static partial void CrystalQueenFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 132, Root = 42, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Sine, BassNotes = 4, BassVolume = 0.4f,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.24f, LeadDouble = 0.08f, Arp = Wave.Bell, ArpRate = 3, ArpVolume = 0.13f, ArpOctave = 3, Rest = 0.45f,
                Pad = Wave.Triangle, PadVolume = 0.07f, Kick = "x.....x...x.....", Snare = "........x.......", Tek = "..x..x....x..x..", Tom = "x.............x.", Echo = 0.55f, Seed = 61,
            },
            2 => new Style
            {
                Bpm = 164, Root = 45, Scale = Lydian, Chords = new[] { 0, 1, 5, 4 }, BarsPerChord = 2, Bars = 8, Bass = Wave.Saw, BassNotes = 8, BassVolume = 0.22f,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.26f, LeadDouble = 0.12f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.1f, ArpOctave = 2, Rest = 0.22f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x...x...x...x...", Snare = "....x.......x.x.", Hat = "x.x.x.x.x.x.x.xx", Echo = 0.4f, Seed = 29,
            },
            _ => null,
        };
    }
}
