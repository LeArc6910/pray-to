namespace Game.Client
{
    // The silk mother's two (Docs/BossUltimate.md): the hole, slow drops falling into a deep note and hardly a beat under
    // them; and the net, a string plucked faster and faster from edge to edge over a drum that does not let up.
    static partial class MusicArt
    {
        static partial void SilkMotherFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 96, Root = 38, Scale = Locrian, Chords = new[] { 0, 1, 0, 4 }, BarsPerChord = 1, Bars = 4, Bass = Wave.Sine, BassNotes = 1, BassVolume = 0.42f,
                Lead = Wave.Bell, LeadOctave = 3, LeadVolume = 0.2f, LeadDouble = 0.05f, Arp = Wave.Sine, ArpRate = 1, ArpVolume = 0.1f, ArpOctave = 2, Rest = 0.62f,
                Pad = Wave.Saw, PadVolume = 0.03f, Kick = "x.......x.......", Tom = "......x.......xx", Echo = 0.6f, Seed = 57,
            },
            2 => new Style
            {
                Bpm = 150, Root = 40, Scale = Locrian, Chords = new[] { 0, 1, 4, 1 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Triangle, BassNotes = 8, BassVolume = 0.34f,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.22f, Arp = Wave.Triangle, ArpRate = 4, ArpVolume = 0.2f, ArpOctave = 2, Rest = 0.35f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x...x...x...x.x.", Snare = "....x.......x..x", Tek = "x.xx.xx.x.xx.xx.", Tom = "..........x.x.xx", Echo = 0.32f, Seed = 83,
            },
            _ => null,
        };
    }
}
