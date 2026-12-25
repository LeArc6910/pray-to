namespace Game.Client
{
    // The plague marshal's two (Docs/BossUltimate.md): the camp of the sick, a limping march under one cracked bell; and
    // the flood, small quick feet that never stop, more of them each time round.
    static partial class MusicArt
    {
        static partial void PlagueMarshalFinales(int which, ref Style style) => style = which switch
        {
            1 => new Style
            {
                Bpm = 96, Root = 39, Scale = Phrygian, Chords = new[] { 0, 1, 0, 5 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Saw, BassNotes = 2, BassVolume = 0.3f,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.26f, LeadDouble = 0.05f, Arp = Wave.Triangle, ArpRate = 3, ArpVolume = 0.1f, ArpOctave = 1, Rest = 0.45f,
                Pad = Wave.Saw, PadVolume = 0.07f, Kick = "x.......x..x....", Snare = "....x.......x.xx", Tom = "x..x....x..x..x.", Echo = 0.55f, Seed = 131,
            },
            2 => new Style
            {
                Bpm = 172, Root = 36, Scale = Phrygian, Chords = new[] { 0, 0, 1, 0, 3, 3, 1, 4 }, BarsPerChord = 1, Bars = 8, Bass = Wave.Pulse, BassNotes = 4, BassVolume = 0.3f,
                Lead = Wave.Saw, LeadOctave = 1, LeadVolume = 0.18f, LeadDouble = 0.09f, Arp = Wave.Square, ArpRate = 4, ArpVolume = 0.08f, ArpOctave = 2, Rest = 0.35f,
                Pad = Wave.Triangle, PadVolume = 0.06f, Kick = "x..x..x.x..x..x.", Snare = "....x.......x...", Hat = "xxxxxxxxxxxxxxxx", Tek = "..x..x....x..x.x", Echo = 0.22f, Seed = 139,
            },
            _ => null,
        };
    }
}
