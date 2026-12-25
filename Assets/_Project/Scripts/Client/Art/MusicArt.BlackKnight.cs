namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void BlackKnightFinales(int which, ref Style style) => style = which switch
        {
            // The leap: the floor going. Nothing plays a tune but a low saw that keeps falling a step; one heavy drum for
            // each spring and one for each landing, wide apart, over a drone that never moves, with stones dropping in the echo.
            1 => new Style
            {
                Bpm = 126, Root = 33, Scale = Phrygian, Chords = new[] { 0, 0, 1, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 4,
                Lead = Wave.Saw, LeadOctave = 0, LeadVolume = 0.16f, Arp = Wave.Triangle, ArpRate = 3, ArpVolume = 0.08f, Rest = 0.55f,
                Pad = Wave.Sine, PadVolume = 0.09f, Kick = "x.....x...x.....", Tom = "....xx......x.xx", Snare = "............x...", Echo = 0.5f, Seed = 57,
            },
            // The judgement: a forge. The anvil rings on every beat (a bell, and the tek under it), the hammer falls on the
            // first and the third, and the chords climb a half step at a time to the one great blow.
            2 => new Style
            {
                Bpm = 96, Root = 38, Scale = Harmonic, Chords = new[] { 0, 4, 5, 6 }, BarsPerChord = 1, Bars = 4, Bass = Wave.Square, BassNotes = 8, BassVolume = 0.26f,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.28f, Arp = Wave.Bell, ArpRate = 1, ArpVolume = 0.16f, ArpOctave = 2, Rest = 0.3f,
                Pad = Wave.Saw, PadVolume = 0.08f, Kick = "x.......x.x.....", Snare = "....x.......x...", Tek = "x...x...x...x.x.", Echo = 0.22f, Seed = 63,
            },
            _ => null,
        };
    }
}
