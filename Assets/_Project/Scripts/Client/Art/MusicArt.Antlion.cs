namespace Game.Client
{
    static partial class MusicArt
    {
        static partial void AntlionFinales(int which, ref Style style) => style = which switch
        {
            // The sand sea at dusk: a caravan that sinks as it walks. Four beats are the time from one tongue of sand to the
            // next (2.05 s, boss_beats.csv swallow), over a held low pipe; hand drums only, no other boss's drums of war.
            1 => new Style
            {
                Bpm = 117, Root = 40, Scale = Hijaz, Chords = new[] { 0, 0, 1, 1, 0, 6, 1, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Triangle, BassNotes = 2, BassVolume = 0.36f,
                Lead = Wave.Pulse, LeadOctave = 1, LeadVolume = 0.19f, LeadDouble = 0.05f, Arp = Wave.Triangle, ArpRate = 3, ArpVolume = 0.08f, Rest = 0.25f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x.....x...x.....", Tom = "x..x..x.x..x.x..", Tek = "..x..x.x..x..xxx", Echo = 0.34f, Seed = 77,
            },
            // The bottom of the pit: something ticking its way round the wall. Four beats are the time from one giving way of
            // the floor to the next (1.7 s, boss_beats.csv maw); the root goes nowhere, the jaws click on the off-beats.
            2 => new Style
            {
                Bpm = 141, Root = 35, Scale = Locrian, Chords = new[] { 0, 0, 1, 0, 4, 4, 1, 0 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 8, BassVolume = 0.32f,
                Lead = Wave.Square, LeadOctave = 1, LeadVolume = 0.15f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.07f, Rest = 0.35f,
                Pad = Wave.Triangle, PadVolume = 0.06f, Kick = "x...x...x..xx...", Snare = "............x...", Tom = "..x..x....x..x.x", Tek = "x.xx..x.x.xx..x.", Echo = 0.42f, Seed = 78,
            },
            _ => null,
        };
    }
}
