namespace Game.Client
{
    // The black hydra's songs (EB9, Docs/BlackHydra.md): every tune of it is a round. One throat begins, the second comes
    // in with the same tune late and low, the third later and high; only in the last phrase do all three strike at once,
    // as its three heads have to fall at once. In scales none of the others have.
    static partial class MusicArt
    {
        // A minor scale with its fourth pulled up: it leans over an edge and does not come back.
        static readonly int[] Drowned = { 0, 2, 3, 6, 7, 8, 11 };
        // Every step but the root let down by half: nothing in it is firm to stand on.
        static readonly int[] Sunken = { 0, 1, 3, 4, 6, 8, 10 };

        // Three against the bar's four from the first beat to the last (x..x..x.), low and wet: no saw in it anywhere.
        static Style BlackHydraStyle() => new Style
        {
            Bpm = 144, Root = 37, Scale = Drowned, Chords = new[] { 0, 5, 0, 1, 0, 5, 4, 0 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Sine, BassNotes = 4, BassVolume = 0.42f,
            Lead = Wave.Square, LeadOctave = 1, LeadVolume = 0.12f, Round = 0.15f, RoundStep = 3, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.1f, ArpOctave = 1, Rest = 0.42f,
            Pad = Wave.Triangle, PadVolume = 0.06f, Kick = "x..x..x.x..x..x.", Snare = "............x...", Tom = "......x...x..x.x", Tek = "x.....x.....x...", Echo = 0.2f, Seed = 90,
        };

        static partial void BlackHydraFinales(int which, ref Style style) => style = which switch
        {
            // 검은 물기둥: the lake stands up every third beat (1.4 s) all round the one dry place. A hollow tune over a
            // held low note, drops falling through it.
            1 => new Style
            {
                Bpm = 129, Root = 35, Scale = Sunken, Chords = new[] { 0, 0, 3, 3, 1, 1, 6, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Square, BassNotes = 1, BassVolume = 0.2f,
                Lead = Wave.Sine, LeadOctave = 1, LeadVolume = 0.24f, Round = 0.14f, RoundStep = 2, Arp = Wave.Bell, ArpRate = 3, ArpVolume = 0.09f, ArpOctave = 2, Rest = 0.36f,
                Pad = Wave.Triangle, PadVolume = 0.12f, Kick = "x...........x...", Tom = "x..x......x.x..x", Tek = "..x..x..x..x..x.", Echo = 0.4f, Seed = 901,
            },
            // 어미의 해일: a bar is as long as one wave takes to follow another (1.55 s), and the whole band is the wave.
            2 => new Style
            {
                Bpm = 155, Root = 37, Scale = Drowned, Chords = new[] { 0, 1, 0, 5, 0, 1, 4, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Triangle, BassNotes = 8, BassVolume = 0.36f,
                Lead = Wave.Saw, LeadOctave = 1, LeadVolume = 0.13f, LeadDouble = 0.05f, Round = 0.15f, RoundStep = 1, Arp = Wave.Sine, ArpRate = 4, ArpVolume = 0.13f, ArpOctave = 1, Rest = 0.25f,
                Pad = Wave.Saw, PadVolume = 0.08f, Kick = "x..x..x.x.x.x.x.", Snare = "....x..x....x.xx", Tom = "x.....x...x.xxxx", Hat = "x.x.x.x.x.x.xxxx", Echo = 0.24f, Seed = 912,
            },
            _ => null,
        };
    }
}
