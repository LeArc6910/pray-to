namespace Game.Client
{
    // The royal colossus's two (Docs/BossUltimate.md): noon struck, a march of cogs that never misses a tooth with the
    // bells of a tower over it; and time stopped, a clock heard ticking in a hall so empty that every stroke of it is
    // answered, with whole beats of nothing between.
    static partial class MusicArt
    {
        static partial void RoyalColossusFinales(int which, ref Style style) => style = which switch
        {
            // Two of its beats to each toll of the second phase.
            1 => new Style
            {
                Bpm = 171, Root = 43, Scale = Minor, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Pulse, BassNotes = 4, BassVolume = 0.3f,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.34f, LeadDouble = 0.14f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.12f, ArpOctave = 2, Rest = 0.18f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x.......x.......", Snare = "....x.......x.x.", Hat = "x.x.x.x.x.x.x.x.", Tek = "x...x...x...x...", Tom = "..........x...x.", Echo = 0.26f, Seed = 1203,
            },
            // A beat of it is one of the third phase's.
            2 => new Style
            {
                Bpm = 100, Root = 36, Scale = Minor, Chords = new[] { 0, 0, 5, 1 }, BarsPerChord = 2, Bars = 8, Bass = Wave.Triangle, BassNotes = 1, BassVolume = 0.44f,
                Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.2f, LeadDouble = 0.05f, Rest = 0.62f,
                Pad = Wave.Triangle, PadVolume = 0.13f, Kick = "x...............", Tek = "x...x...x.......", Tom = "............x.x.", Echo = 0.62f, Seed = 1212,
            },
            _ => null,
        };
    }
}
