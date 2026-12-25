namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void ShrineSamuraiFinales(int which, ref Style style) => style = which switch
        {
            // The renka: ink on paper. A plucked string alone over a low bell, slow and mostly rests, one drum where a flash
            // falls; brighter than anything else of hers, and nowhere near the ougi's.
            1 => new Style
            {
                Bpm = 100, Root = 45, Scale = Dorian, Chords = new[] { 0, 3, 0, 4 }, BarsPerChord = 1, Bars = 4, Bass = Wave.Sine, BassNotes = 1,
                Lead = Wave.Triangle, LeadOctave = 2, LeadVolume = 0.34f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.12f, Rest = 0.45f,
                Pad = Wave.Sine, PadVolume = 0.06f, Kick = "x.........x.....", Tek = "......x.......x.", Echo = 0.45f, Seed = 41,
            },
            // The ougi: her scale and her bell with the silences gone, taiko on every beat that she runs a cut (0.45 s,
            // boss_beats.csv ougi), a low drone and no snare or hat at all, so that nothing of it is like the song it breaks
            // into. Eight bars, longer than the ougi.
            2 => new Style
            {
                Bpm = 133.33f, Root = 40, Scale = Phrygian, Chords = new[] { 0, 0, 1, 1, 5, 5, 1, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.3f, LeadDouble = 0.05f, Arp = Wave.Bell, ArpRate = 4, ArpVolume = 0.09f, Rest = 0.12f,
                Pad = Wave.Triangle, PadVolume = 0.07f, Kick = "x...x...x...x.x.", Tom = "x..xx.x.x..xx.xx", Tek = "..x...x...x...x.", Echo = 0.3f, Seed = 34,
            },
            _ => null,
        };
    }
}
