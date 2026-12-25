namespace Game.Client
{
    static partial class MusicArt
    {
        // Both are his own song, which is the town's (Bpm 76, C minor, the same seed and rests): the same tune twice more.
        static partial void HeroKyleFinales(int which, ref Style style) => style = which switch
        {
            // The one stroke: the tune alone on a bell over a held breath, a heart under it and nothing else, wound twice as
            // fast; the clack of wood he trained with.
            1 => new Style
            {
                Bpm = 152, Root = 48, Scale = Minor, Chords = new[] { 0, 3, 4, 0, 5, 3, 4, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Sine, BassNotes = 2, BassVolume = 0.34f,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.42f, LeadDouble = 0, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.05f, ArpOctave = 2, Rest = 0.4f,
                Pad = Wave.Sine, PadVolume = 0.09f, Kick = "x..x........x...", Tek = "........x.....x.", Echo = 0.55f, Seed = 31,
            },
            // The last day: the tune as it was sung on the way there, broad and high over a march, every voice in it.
            2 => new Style
            {
                Bpm = 132, Root = 48, Scale = Minor, Chords = new[] { 0, 3, 4, 0, 5, 3, 4, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 4, BassVolume = 0.28f,
                Lead = Wave.Saw, LeadOctave = 2, LeadVolume = 0.3f, LeadDouble = 0.2f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.07f, ArpOctave = 1, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.1f, Kick = "x...x...x..xx...", Snare = "....x..x....x.xx", Tom = "..........x...x.", Hat = "x.x.x.x.x.x.x.x.", Echo = 0.3f, Seed = 31,
            },
            _ => null,
        };
    }
}
