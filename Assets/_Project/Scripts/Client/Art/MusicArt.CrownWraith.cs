namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void CrownWraithFinales(int which, ref Style style) => style = which switch
        {
            // The procession: a waltz on a music box. A bar is one bar of the dance (2.9 s, boss_beats.csv procession), its long
            // step on the first of it and its two short ones where they land after; triplets go round under it, in the light of
            // its fight's own key.
            1 => new Style
            {
                Bpm = 82.8f, Root = 47, Scale = Dorian, Chords = new[] { 0, 3, 4, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Triangle, BassNotes = 2,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.26f, Arp = Wave.Triangle, ArpRate = 3, ArpOctave = 1, ArpVolume = 0.13f, Rest = 0.2f,
                Pad = Wave.Sine, PadVolume = 0.08f, Kick = "x.......x.......", Tom = ".....x..x.......", Tek = "..x..x..x..x..x.", Echo = 0.42f, Seed = 71,
            },
            // The brand: the same king with his roof gone. The beat is the falling of the brands (0.6 s) and the roll the storm
            // running between them (0.3 s); a saw under it and hardly any tune, a bell far off over it.
            2 => new Style
            {
                Bpm = 100, Root = 35, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.2f, Arp = Wave.Square, ArpRate = 4, ArpOctave = 1, ArpVolume = 0.06f, Rest = 0.45f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x...x...x...x...", Snare = "............X.x.", Tom = "......x.x.x.x.x.", Hat = "..x...x...x...x.", Echo = 0.34f, Seed = 72,
            },
            _ => null,
        };
    }
}
