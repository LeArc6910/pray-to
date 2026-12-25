namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void MadGeneralFinales(int which, ref Style style) => style = which switch
        {
            // The ghost cavalry: a gallop. Three quick hooves and a rest over a horn that keeps to open fifths, in the major-ish
            // light of a morning, the ranks (0.95 s, boss_beats.csv ghost_cavalry) coming every two bars' halves.
            1 => new Style
            {
                Bpm = 126.3f, Root = 41, Scale = Dorian, Chords = new[] { 0, 0, 6, 3 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Triangle, BassNotes = 4,
                Lead = Wave.Square, LeadOctave = 1, LeadVolume = 0.22f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.07f, Rest = 0.35f,
                Pad = Wave.Sine, PadVolume = 0.08f, Kick = "x.xxx.xxx.xxx.xx", Tom = "....x.......x...", Tek = "..x...x...x...x.", Echo = 0.32f, Seed = 63,
            },
            // The volley: no gallop and hardly a tune, a slow heavy drum as bows are drawn and a roll as they are loosed, low
            // saw under it and a bell of alarm over.
            2 => new Style
            {
                Bpm = 92, Root = 38, Scale = Harmonic, Chords = new[] { 0, 5, 0, 4 }, BarsPerChord = 1, Bars = 4, Bass = Wave.Saw, BassNotes = 2,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.2f, Arp = Wave.Saw, ArpRate = 4, ArpVolume = 0.05f, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x.....x.x.......", Snare = "............xxxx", Tom = "x.......x...x.x.", Echo = 0.22f, Seed = 64,
            },
            _ => null,
        };
    }
}
