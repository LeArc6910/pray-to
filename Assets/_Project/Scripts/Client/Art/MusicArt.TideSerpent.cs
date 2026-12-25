namespace Game.Client
{
    // The tide serpent's two (Docs/BossUltimate.md): the deep, slow, one low note held under everything and far apart
    // calls coming back out of the dark; and the storm, a pull at the oars that never lets go, drums before the beat.
    static partial class MusicArt
    {
        static partial void TideSerpentFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 88, Root = 38, Scale = Phrygian, Chords = new[] { 0, 1, 0, 5 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Sine, BassNotes = 2, BassVolume = 0.46f,
                Lead = Wave.Sine, LeadOctave = 2, LeadVolume = 0.24f, LeadDouble = 0.07f, Arp = Wave.Triangle, ArpRate = 3, ArpVolume = 0.09f, ArpOctave = 2, Rest = 0.5f,
                Pad = Wave.Triangle, PadVolume = 0.12f, Kick = "x.....x.........", Tom = "..........x..x.x", Tek = "....x.......x...", Echo = 0.62f, Seed = 83,
            },
            2 => new Style
            {
                Bpm = 176, Root = 43, Scale = Harmonic, Chords = new[] { 0, 3, 5, 4 }, BarsPerChord = 2, Bars = 8, Bass = Wave.Saw, BassNotes = 8, BassVolume = 0.24f,
                Lead = Wave.Saw, LeadOctave = 1, LeadVolume = 0.2f, LeadDouble = 0.1f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.07f, ArpOctave = 2, Rest = 0.2f,
                Pad = Wave.Saw, PadVolume = 0.06f, Kick = "x..x..x.x..x..x.", Snare = "....x.......x..x", Hat = "x.xxx.xxx.xxx.xx", Tom = "..............xx", Echo = 0.22f, Seed = 47,
            },
            _ => null,
        };
    }
}
