namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void GateTwinsFinales(int which, ref Style style) => style = which switch
        {
            // The frost mirror: their own bell up on the snow's side, the same tune an octave down in the ash's under it, and
            // running sixteenths of thin ice between. One beat to a fall of the shafts (1 s, boss_beats.csv frost_mirror).
            1 => new Style
            {
                Bpm = 118, Root = 43, Scale = Phrygian, Chords = new[] { 0, 5, 1, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Triangle, BassNotes = 8,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.24f, LeadDouble = 0.16f, Arp = Wave.Bell, ArpRate = 4, ArpVolume = 0.09f, ArpOctave = 2, Rest = 0.12f,
                Pad = Wave.Sine, PadVolume = 0.08f, Kick = "x...x...x...x...", Tek = "..x...x...x...xx", Snare = "............X...", Echo = 0.42f, Seed = 38,
            },
            // The vow at the gate: a march of iron. The bass saws eight to the bar on two chords only, the great drum falls
            // where a door shuts, chains rattle after it, and the lead swears in long notes over them.
            2 => new Style
            {
                Bpm = 140, Root = 38, Scale = Harmonic, Chords = new[] { 0, 0, 5, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8,
                Lead = Wave.Saw, LeadOctave = 1, LeadVolume = 0.15f, LeadDouble = 0.09f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.09f, ArpOctave = 1, Rest = 0.34f,
                Pad = Wave.Saw, PadVolume = 0.04f, Kick = "x.....x.x...x...", Snare = "....X.......X.xx", Tom = "x.x.........x.x.", Hat = "..xx..xx..xx..xx", Echo = 0.24f, Seed = 77,
            },
            _ => null,
        };
    }
}
