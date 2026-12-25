namespace Game.Client
{
    // The void devourer's two (Docs/BossUltimate.md): the galaxy, a wheel of bells going round in threes over a bass as
    // long as a breath, quicker than anything else it swims to; and the jaws, its own flat second dragged down to half the
    // pace, a drum like a great heart from inside it, with a bite on every bar.
    static partial class MusicArt
    {
        static partial void VoidDevourerFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 148, Root = 36, Scale = Dorian, Chords = new[] { 0, 3, 5, 6 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Sine, BassNotes = 4, BassVolume = 0.44f,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.22f, LeadDouble = 0.07f, Arp = Wave.Triangle, ArpRate = 3, ArpVolume = 0.15f, ArpOctave = 2, Rest = 0.35f,
                Pad = Wave.Saw, PadVolume = 0.065f, Kick = "x.....x..x......", Snare = "............x...", Tom = "...x......x...x.", Hat = "x..x..x..x..x.x.", Echo = 0.5f, Seed = 101,
            },
            2 => new Style
            {
                Bpm = 116, Root = 31, Scale = Phrygian, Chords = new[] { 0, 1, 0, 6 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 2, BassVolume = 0.3f,
                Lead = Wave.Saw, LeadOctave = 2, LeadVolume = 0.17f, LeadDouble = 0.05f, Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.06f, ArpOctave = 1, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.09f, Kick = "x.x.....x.x.....", Snare = "............x..x", Tom = "....x.x.....x.xx", Tek = "x...............", Echo = 0.4f, Seed = 57,
            },
            _ => null,
        };
    }
}
