namespace Game.Client
{
    // The red dragon's two finishers (EB8, Docs/BossUltimate.md): 떨어지는 별비, stars going by one after another over a
    // gallop that never lets up; 붉은 초신성, one heart beating slowly under a chord that keeps climbing.
    static partial class MusicArt
    {
        static partial void RedDragonFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 168, Root = 40, Scale = Phrygian, Chords = new[] { 0, 1, 5, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8, BassVolume = 0.22f,
                Lead = Wave.Pulse, LeadOctave = 1, LeadVolume = 0.12f, LeadDouble = 0.05f, Arp = Wave.Bell, ArpRate = 4, ArpVolume = 0.12f, ArpOctave = 2, Rest = 0.32f,
                Pad = Wave.Saw, PadVolume = 0.06f, Kick = "x..xx..xx..xx.x.", Snare = "....x.......x...", Tom = "..x...x...x...xx", Tek = "x.xxx.xxx.xxx.xx", Echo = 0.3f, Seed = 801,
            },
            2 => new Style
            {
                Bpm = 96, Root = 38, Scale = Harmonic, Chords = new[] { 0, 1, 2, 3, 4, 5, 6, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Sine, BassNotes = 2, BassVolume = 0.42f,
                Lead = Wave.Saw, LeadOctave = 1, LeadVolume = 0.12f, LeadDouble = 0.07f, Arp = Wave.Triangle, ArpRate = 3, ArpVolume = 0.12f, ArpOctave = 1, Rest = 0.42f,
                Pad = Wave.Saw, PadVolume = 0.14f, Kick = "x..x....x..x....", Tom = "............x.xx", Snare = "........x.......", Echo = 0.42f, Seed = 812,
            },
            _ => null,
        };
    }
}
