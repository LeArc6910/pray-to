namespace Game.Client
{
    // The black hydra's song (EB9, Docs/BlackHydra.md): it is a round. One throat begins, the second comes
    // in with the same tune late and low, the third later and high; only in the last phrase do all three strike at once,
    // as its three heads have to fall at once. In a scale none of the others have.
    static partial class MusicArt
    {
        // A minor scale with its fourth pulled up: it leans over an edge and does not come back.
        static readonly int[] Drowned = { 0, 2, 3, 6, 7, 8, 11 };

        // Three against the bar's four from the first beat to the last (x..x..x.), low and wet: no saw in it anywhere.
        static Style BlackHydraStyle() => new Style
        {
            Bpm = 144, Root = 37, Scale = Drowned, Chords = new[] { 0, 5, 0, 1, 0, 5, 4, 0 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Sine, BassNotes = 4, BassVolume = 0.42f,
            Lead = Wave.Square, LeadOctave = 1, LeadVolume = 0.12f, Round = 0.15f, RoundStep = 3, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.1f, ArpOctave = 1, Rest = 0.42f,
            Pad = Wave.Triangle, PadVolume = 0.06f, Kick = "x..x..x.x..x..x.", Snare = "............x...", Tom = "......x...x..x.x", Tek = "x.....x.....x...", Echo = 0.2f, Seed = 90,
        };
    }
}
