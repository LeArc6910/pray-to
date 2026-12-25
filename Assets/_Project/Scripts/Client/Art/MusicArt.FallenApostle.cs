namespace Game.Client
{
    // The black-winged apostle's two (Docs/BossUltimate.md): a mass sung with no roof over it, an organ held under bells
    // that come down step by step like the feathers; and the judgment, a heartbeat under one high thread of light that is
    // never let go, faster than it is loud.
    static partial class MusicArt
    {
        static partial void FallenApostleFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 88, Root = 38, Scale = Minor, Chords = new[] { 0, 6, 5, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 2, BassVolume = 0.2f,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.24f, LeadDouble = 0.05f, Arp = Wave.Bell, ArpRate = 3, ArpVolume = 0.09f, ArpOctave = 2, Rest = 0.36f,
                Pad = Wave.Saw, PadVolume = 0.15f, Kick = "x.........x.....", Snare = "........x.......", Tom = "x.....x.....x...", Echo = 0.5f, Seed = 1901,
            },
            2 => new Style
            {
                Bpm = 138, Root = 45, Scale = Minor, Chords = new[] { 0, 1, 0, 5 }, BarsPerChord = 2, Bars = 8, Bass = Wave.Triangle, BassNotes = 8, BassVolume = 0.3f,
                Lead = Wave.Triangle, LeadOctave = 2, LeadVolume = 0.2f, LeadDouble = 0.12f, Arp = Wave.Bell, ArpRate = 4, ArpVolume = 0.07f, ArpOctave = 3, Rest = 0.5f,
                Pad = Wave.Triangle, PadVolume = 0.18f, Kick = "x..x............", Hat = "....x.......x...", Tek = "............x...", Echo = 0.4f, Seed = 1912,
            },
            _ => null,
        };
    }
}
