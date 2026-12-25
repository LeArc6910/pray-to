namespace Game.Client
{
    // The cave warden's two (Docs/BossUltimate.md): the temple coming down, a slow heavy tread of low drums with an old
    // tune in stone over it; and the core running away, one note driven on and on under a call that keeps climbing.
    static partial class MusicArt
    {
        static partial void CaveWardenFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 118, Root = 41, Scale = Minor, Chords = new[] { 0, 0, 5, 6 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Triangle, BassNotes = 2, BassVolume = 0.42f,
                Lead = Wave.Triangle, LeadOctave = 1, LeadVolume = 0.28f, LeadDouble = 0.12f, Arp = Wave.Bell, ArpRate = 1, ArpVolume = 0.1f, ArpOctave = 2, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x.....x.x.......", Snare = "............x...", Tom = "x..x..x.x..x.xx.", Tek = "....x.......x.x.", Echo = 0.5f, Seed = 83,
            },
            2 => new Style
            {
                Bpm = 156, Root = 38, Scale = Dorian, Chords = new[] { 0, 2, 3, 5 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8, BassVolume = 0.28f,
                Lead = Wave.Square, LeadOctave = 2, LeadVolume = 0.19f, LeadDouble = 0.07f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.09f, ArpOctave = 1, Rest = 0.25f,
                Pad = Wave.Triangle, PadVolume = 0.07f, Kick = "x...x...x...x...", Snare = "....x.......x..x", Hat = "x.x.x.x.x.x.x.xx", Tom = "..x.....x.x.....", Echo = 0.32f, Seed = 97,
            },
            _ => null,
        };
    }
}
