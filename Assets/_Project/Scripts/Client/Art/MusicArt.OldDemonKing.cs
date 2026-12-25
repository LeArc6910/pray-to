namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void OldDemonKingFinales(int which, ref Style style) => style = which switch
        {
            // The mirror crown: the music box of his own song (its key, scale and chords) wound far too tight, twice as fast
            // and answered by itself a moment late; glass on every off-beat, a drum only where a foot falls.
            1 => new Style
            {
                Bpm = 168, Root = 45, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Pulse, BassNotes = 4, BassVolume = 0.27f,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.3f, LeadDouble = 0.12f, Arp = Wave.Bell, ArpRate = 4, ArpVolume = 0.1f, ArpOctave = 2, Rest = 0.16f,
                Pad = Wave.Square, PadVolume = 0.045f, Kick = "x.....x.x.......", Snare = "....x.......x..x", Tek = "..x...x...x...x.", Echo = 0.5f, Seed = 451,
            },
            // The dawn: the same tonic in the major he has never played in, slow and wide, a held chord that keeps swelling
            // under a plain tune; low drums walking, no snare, no bells.
            2 => new Style
            {
                Bpm = 116, Root = 45, Scale = Major, Chords = new[] { 5, 3, 0, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 2, BassVolume = 0.24f,
                Lead = Wave.Triangle, LeadOctave = 1, LeadVolume = 0.36f, LeadDouble = 0.14f, Arp = Wave.Sine, ArpRate = 4, ArpVolume = 0.12f, ArpOctave = 2, Rest = 0.22f,
                Pad = Wave.Saw, PadVolume = 0.085f, Kick = "x...x...x...x...", Tom = "..x..xx...x.xx.x", Echo = 0.38f, Seed = 77,
            },
            _ => null,
        };
    }
}
