namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void LavaTitanFinales(int which, ref Style style) => style = which switch
        {
            // The canyon: something very heavy dragged step by step. Four beats are the time from one heat to the next
            // (1.8 s, boss_beats.csv rift), the last of them a held breath; stone knocks on stone over a low saw.
            1 => new Style
            {
                Bpm = 132.4f, Root = 36, Scale = Phrygian, Chords = new[] { 0, 0, 1, 0, 0, 0, 4, 1 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 2, BassVolume = 0.38f,
                Lead = Wave.Triangle, LeadOctave = 1, LeadVolume = 0.2f, Arp = Wave.Triangle, ArpRate = 1, ArpVolume = 0.09f, Rest = 0.55f,
                Pad = Wave.Saw, PadVolume = 0.045f, Kick = "x...x...x.......", Tom = "..x...x...x.x...", Tek = "x.....x.....x...", Echo = 0.4f, Seed = 71,
            },
            // The crater: the mountain going off. Twice as quick, the drums filling up over two bars and breaking on the
            // third beat's flood (2.8 s, boss_beats.csv fire_rain); a siren of a lead over it that never comes to rest.
            2 => new Style
            {
                Bpm = 171.4f, Root = 41, Scale = Harmonic, Chords = new[] { 0, 0, 5, 5, 3, 3, 4, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8, BassVolume = 0.34f,
                Lead = Wave.Saw, LeadOctave = 2, LeadVolume = 0.16f, LeadDouble = 0.04f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.06f, Rest = 0.15f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x.xxx.xxx.xxx.xx", Snare = "....x.......x.xx", Tom = "x.......x.x.x.xx", Hat = "..x...x...x...x.", Echo = 0.14f, Seed = 72,
            },
            _ => null,
        };
    }
}
