namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void VoidLordFinales(int which, ref Style style) => style = which switch
        {
            // The room come to pieces: a clock that will not agree with itself. Four beats to each half of the room gone
            // (2.5 s, boss_beats.csv event_collapse); square waves stepping off the scale's own ground, a tick on wood
            // out of step with the drum, and no pad to hold any of it together.
            1 => new Style
            {
                Bpm = 96, Root = 42, Scale = Locrian, Chords = new[] { 0, 4, 1, 5 }, BarsPerChord = 1, Bars = 4, Bass = Wave.Pulse, BassNotes = 4,
                Lead = Wave.Square, LeadOctave = 1, LeadVolume = 0.16f, LeadDouble = 0.12f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.1f, ArpOctave = 2, Rest = 0.3f,
                Kick = "x.....x...x.....", Snare = "....x.......x...", Tek = "x..x..x..x..x..x", Echo = 0.2f, Seed = 58,
            },
            // The black holes: an altar upside down. An organ of low triangles that climbs where his own song falls, a bell
            // far over it, a drum under each road between the doors (two beats, 1.1 s); wide, and mostly echo.
            2 => new Style
            {
                Bpm = 109, Root = 38, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 2, Bars = 8, Bass = Wave.Triangle, BassNotes = 2,
                Lead = Wave.Bell, LeadOctave = 3, LeadVolume = 0.24f, LeadDouble = 0.08f, Arp = Wave.Sine, ArpRate = 3, ArpVolume = 0.14f, ArpOctave = 1, Rest = 0.2f,
                Pad = Wave.Triangle, PadVolume = 0.13f, Kick = "x.......x.......", Tom = "x...x.x.x...x.xx", Hat = "..x...x...x...x.", Echo = 0.55f, Seed = 63,
            },
            _ => null,
        };
    }
}
