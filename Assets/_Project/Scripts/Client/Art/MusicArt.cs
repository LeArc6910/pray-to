using System;
using System.Collections.Generic;

namespace Game.Client
{
    // A tune that loops while the player is somewhere: one for each biome, one for a boss fight, and one for each
    // style of the story's places (2026-11-11), played inside them.
    enum Tune
    {
        Cave,
        Mushroom,
        Ice,
        Crystal,
        Lava,
        Boss,
        Abyss,
        Lake,
        Sand,
        Village,
        Kingdom,
        Hut,
        Nest,
        Harbor,
        Ruins,
        Mine,
        // The four endings (EB7, GameRoot.UpdateMusic).
        EndingDawn,
        EndingKing,
        EndingBlade,
        EndingIron,
    }

    // Sound that loops under the music: the cave's wind and drips, the lava's rumble and bubbles, the hum of a
    // running machine, and in the story's places (2026-11-11) a hearth's crackle or water lapping at a pier.
    enum Ambience
    {
        Cave,
        Lava,
        Hum,
        Hearth,
        Waves,
        // The biomes' own beds (2026-11-24, Docs/BiomeRework.md 4-1 소리, 묶음 B1a). The dirt cave: drips, old timber
        // creaking, and very seldom a pickaxe far off. The mushroom forest: a damp rustle, spores popping, a low drone.
        DirtCave,
        Spores,
        // The ice cave: wind whistling through the hall, and now and then the ice cracking. The sand cave: sand hissing
        // as it runs, dry clicks (묶음 B2a).
        Frost,
        Dunes,
        // The crystal cave: glass bells ringing far off over a clear held tone. The lake: water lapping the bank, drops
        // falling into it, frogs (묶음 B3a).
        Chimes,
        Lakeside,
        // The lava zone: the lava's rumble and bubbles, steam hissing from a crack, a hammer ringing far off. The
        // abyss: a low drone that beats, and a breath drawn the wrong way round (묶음 B4a).
        Forge,
        Abyss,
    }

    // What the music plays (2026-11-09): a field's tune, calm or in a fight, or a boss's theme at a phase.
    readonly struct Song : IEquatable<Song>
    {
        Song(Tune tune, bool battle, string boss, int phase, bool night = false, string scene = null)
        {
            Scene = scene;
            Night = night;
            Tune = tune;
            Battle = battle;
            Boss = boss;
            Phase = phase;
        }

        public Tune Tune { get; }
        public bool Battle { get; }
        // A place's tune at night (2026-11-11): quieter, slower, no drums.
        public bool Night { get; }
        // The boss's id in bosses.csv, or null for a field's tune.
        public string Boss { get; }
        public int Phase { get; }
        // Where it plays when that is not the field's tune: "title" for the menu, "dungeon" inside a dungeon, or null.
        // Only a recording (Recordings.MusicName) tells them apart; made in code they are the field's tune.
        public string Scene { get; }

        public static Song Field(Tune tune, bool battle = false, bool night = false) => new Song(tune, battle, null, 0, night && !battle);

        // Phases past the last theme play the last.
        // The same song played somewhere of its own (Scene).
        public Song In(string scene) => new Song(Tune, Battle, Boss, Phase, Night, scene);

        // The menu's: the dirt cave's tune, or the title's own recording.
        public static Song Title => Field(Tune.Cave).In("title");

        public static Song Of(string boss, int phase) => new Song(Tune.Boss, false, boss, Math.Clamp(phase, 1, MusicArt.BossPhases));

        // The song of a boss's finisher with a place of its own (WorldView.Ultimate.cs), after its last phase's: 1 the second
        // phase's, 2 the third's. Always made in code: no recording is of it (Recordings.MusicName).
        public static Song Finale(string boss, int which) => new Song(Tune.Boss, false, boss, MusicArt.BossPhases + which);
        public bool IsFinale => Boss != null && Phase > MusicArt.BossPhases;

        public string Key => Boss != null ? $"boss_{Boss}_{Phase}" : Battle ? $"tune_{Tune}_battle" : Night ? $"tune_{Tune}_night" : $"tune_{Tune}";

        // Two songs that are one loop in two arrangements, the same length, tempo and melody: a field's calm and
        // fight, or a boss's first two phases. One can take over from the other at the same place (Music).
        public bool InStepWith(Song other) =>
            Boss == null ? other.Boss == null && Tune == other.Tune && !Night && !other.Night
            : Boss == other.Boss && Math.Max(Phase, other.Phase) <= 2;

        public bool Equals(Song other) => Tune == other.Tune && Battle == other.Battle && Boss == other.Boss && Phase == other.Phase && Night == other.Night && Scene == other.Scene;
        public override bool Equals(object obj) => obj is Song other && Equals(other);
        public override int GetHashCode() => Key.GetHashCode();
        public override string ToString() => Key;
    }

    // Background music and ambience, made from code like the sound effects (SoundArt): bass, an arpeggio, a melody
    // and sometimes a held pad on chiptune waves and bells over a chord progression, with drums played from 16-step
    // patterns. The melody is written by a fixed scramble from the tune, so a tune always comes out the same.
    // Each field has a calm tune and a fight version of it: the same length, tempo, chords and melody with a driving
    // bass, quick arpeggios and full drums, so the music can turn urgent mid-bar (Music). Each boss has a theme in
    // three phases: the second adds those layers the same way; the third is a semitone higher and faster with the
    // melody doubled an octave up. Everything wraps round the end of its loop, so the loop has no seam. Mono, at
    // SoundArt.SampleRate. See Docs/ArtPipeline.md.
    static partial class MusicArt
    {
        public const int SampleRate = SoundArt.SampleRate;
        public const int BossPhases = 3;
        // Songs are brought to this loudness and kept under this peak (ambience is normalised to its peak), below the
        // sound effects, which play over them.
        const float Loudness = 0.11f;
        const float Peak = 0.55f;

        enum Wave
        {
            Square,
            Pulse,
            Triangle,
            Saw,
            Sine,
            // A struck bell: a sine with a fainter partial 2.76 times as high.
            Bell,
        }

        // How a tune goes: its speed, key, scale, chords and instruments. Drum patterns are 16 steps a bar, x a hit,
        // X a loud one, . a rest.
        sealed class Style
        {
            public float Bpm;
            public int Root;
            public int[] Scale;
            // Scale degrees of the chords, each lasting BarsPerChord bars, round and round for Bars bars.
            public int[] Chords;
            public int BarsPerChord = 2;
            public int Bars = 8;
            public Wave Bass = Wave.Triangle;
            // Bass notes a bar: 1 or 2 held, 4 bouncing, 8 driving with the octave on the off-beats.
            public int BassNotes = 2;
            public float BassVolume = 0.32f;
            public Wave Arp = Wave.Pulse;
            // Arpeggio notes a beat, and how loud.
            public int ArpRate = 2;
            public float ArpVolume = 0.12f;
            public int ArpOctave = 1;
            public Wave Lead = Wave.Square;
            public int LeadOctave = 1;
            public float LeadVolume = 0.22f;
            // The melody again an octave up, this loud (0 for none).
            public float LeadDouble;
            // The melody as a round (EB9): twice more, this loud, each so many eighths after the one before, the second an
            // octave down and the third an octave up; in the last phrase of four all of them together (0 for none).
            public float Round;
            public int RoundStep = 3;
            // The share of melody eighths left silent.
            public float Rest = 0.4f;
            // The chord held under everything, swelling in (0 for none).
            public Wave Pad = Wave.Triangle;
            public float PadVolume;
            public string Kick;
            public string Snare;
            public string Hat;
            // Low drums: a tom, or the deep "doum" of a hand drum.
            public string Tom;
            // The hand drum's sharp "tek".
            public string Tek;
            public float Echo = 0.3f;
            public int Seed;

            public Style Copy() => (Style)MemberwiseClone();
        }

        static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
        static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
        static readonly int[] Lydian = { 0, 2, 4, 6, 7, 9, 11 };
        static readonly int[] Phrygian = { 0, 1, 3, 5, 7, 8, 10 };
        static readonly int[] Harmonic = { 0, 2, 3, 5, 7, 8, 11 };
        // Phrygian with a major third, the "hijaz" of desert tunes.
        static readonly int[] Hijaz = { 0, 1, 4, 5, 7, 8, 10 };
        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        // The darkest of them: a flat second and a flat fifth, nothing to rest on.
        static readonly int[] Locrian = { 0, 1, 3, 5, 6, 8, 10 };
        static readonly int[] Mixolydian = { 0, 2, 4, 5, 7, 9, 10 };

        static Style StyleOf(Tune tune) => tune switch
        {
            // Whimsical and bouncing: a dorian melody on a soft triangle over a hopping bass and a woodblock tick.
            Tune.Mushroom => new Style
            {
                Bpm = 84, Root = 50, Scale = Dorian, Chords = new[] { 0, 3, 0, 6 }, Lead = Wave.Triangle, LeadVolume = 0.3f,
                Arp = Wave.Pulse, BassNotes = 4, BassVolume = 0.26f, Rest = 0.35f, Hat = "x...x...x...x.x.", Seed = 2,
            },
            // A music box: lydian bells high over a held bass, a glassy pad, wide echoes.
            Tune.Ice => new Style
            {
                Bpm = 66, Root = 52, Scale = Lydian, Chords = new[] { 0, 1, 0, 4 }, Lead = Wave.Bell, LeadOctave = 2, LeadVolume = 0.25f,
                Arp = Wave.Sine, ArpRate = 4, ArpOctave = 2, ArpVolume = 0.08f, BassNotes = 1, Rest = 0.5f, Pad = Wave.Sine, PadVolume = 0.07f,
                Echo = 0.45f, Seed = 3,
            },
            // Glittering: harmonic minor bells running in sixteenths, a pulse melody, a faint shimmer of hats.
            Tune.Crystal => new Style
            {
                Bpm = 76, Root = 49, Scale = Harmonic, Chords = new[] { 0, 3, 5, 4 }, Lead = Wave.Pulse, LeadVolume = 0.2f,
                Arp = Wave.Bell, ArpRate = 4, ArpOctave = 2, ArpVolume = 0.12f, Rest = 0.45f, Hat = "..x...x...x...x.", Echo = 0.4f, Seed = 4,
            },
            // Heavy and hot: phrygian over a driving saw bass, toms rolling under the beat.
            Tune.Lava => new Style
            {
                Bpm = 92, Root = 40, Scale = Phrygian, Chords = new[] { 0, 1, 0, 6 }, Bass = Wave.Saw, BassNotes = 8, Lead = Wave.Square,
                LeadVolume = 0.2f, Arp = Wave.Pulse, ArpVolume = 0.08f, Rest = 0.45f, Kick = "x.....x...x.....", Snare = "....x.......x...",
                Tom = "..........x...x.", Hat = "x.x.x.x.x.x.x.x.", Echo = 0.2f, Seed = 5,
            },
            // Slow and cold: a sine melody high over a held bass and a dark drone, wide echoes.
            Tune.Abyss => new Style
            {
                Bpm = 60, Root = 47, Scale = Phrygian, Chords = new[] { 0, 1, 5, 6 }, Lead = Wave.Sine, LeadOctave = 2, LeadVolume = 0.24f,
                Arp = Wave.Triangle, ArpRate = 2, ArpOctave = 1, ArpVolume = 0.1f, BassNotes = 1, Rest = 0.55f, Pad = Wave.Saw, PadVolume = 0.05f,
                Echo = 0.5f, Seed = 7,
            },
            // Gently rocking: a dorian melody over a slow bass, arpeggios like ripples, long echoes.
            Tune.Lake => new Style
            {
                Bpm = 72, Root = 48, Scale = Dorian, Chords = new[] { 0, 4, 3, 0 }, Lead = Wave.Sine, LeadOctave = 1, LeadVolume = 0.26f,
                Arp = Wave.Triangle, ArpRate = 3, ArpOctave = 2, ArpVolume = 0.12f, BassNotes = 2, Rest = 0.5f, Pad = Wave.Sine, PadVolume = 0.05f,
                Echo = 0.45f, Seed = 8,
            },
            // Dry and swaying: a hijaz melody over a plucked bass and a hand drum's doum and tek, short echoes.
            Tune.Sand => new Style
            {
                Bpm = 96, Root = 45, Scale = Hijaz, Chords = new[] { 0, 1, 0, 6 }, Lead = Wave.Pulse, LeadOctave = 1, LeadVolume = 0.2f,
                Arp = Wave.Triangle, ArpRate = 2, ArpOctave = 1, ArpVolume = 0.1f, BassNotes = 4, Rest = 0.45f,
                Tom = "x.....x...x.....", Tek = "...x.x.x...x.x.x", Echo = 0.2f, Seed = 9,
            },
            // The story's places (2026-11-11, Docs/ArtPipeline.md 장소의 음악). The dawn village: a warm folk tune, a
            // triangle melody in major over a plucked bass and a light shaker, like a hearth after the war.
            Tune.Village => new Style
            {
                Bpm = 88, Root = 48, Scale = Major, Chords = new[] { 0, 3, 4, 0 }, Lead = Wave.Triangle, LeadVolume = 0.28f,
                Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.09f, BassNotes = 2, BassVolume = 0.24f, Rest = 0.4f, Hat = "..x...x...x...x.",
                Echo = 0.25f, Seed = 31,
            },
            // The royal city: stately, a square fanfare in major over a marching snare and a full pad.
            Tune.Kingdom => new Style
            {
                Bpm = 96, Root = 50, Scale = Major, Chords = new[] { 0, 4, 5, 3 }, Lead = Wave.Square, LeadVolume = 0.22f,
                Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.1f, BassNotes = 4, Rest = 0.35f, Pad = Wave.Triangle, PadVolume = 0.06f,
                Kick = "x.......x.......", Snare = "....x.......x.xx", Echo = 0.2f, Seed = 32,
            },
            // The hero's hut: quiet and alone, a sine melody over a held bass, a soft pad and long echoes.
            Tune.Hut => new Style
            {
                Bpm = 64, Root = 45, Scale = Dorian, Chords = new[] { 0, 3, 0, 4 }, Lead = Wave.Sine, LeadOctave = 1, LeadVolume = 0.26f,
                Arp = Wave.Triangle, ArpRate = 1, ArpVolume = 0.08f, BassNotes = 1, Rest = 0.55f, Pad = Wave.Triangle, PadVolume = 0.06f,
                Echo = 0.45f, Seed = 33,
            },
            // The demon nest: low and uneasy, harmonic minor over a dark saw drone and a slow hand drum.
            Tune.Nest => new Style
            {
                Bpm = 70, Root = 42, Scale = Harmonic, Chords = new[] { 0, 5, 1, 4 }, Lead = Wave.Pulse, LeadVolume = 0.2f,
                Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.08f, BassNotes = 1, Rest = 0.5f, Pad = Wave.Saw, PadVolume = 0.05f,
                Tom = "x.......x..x....", Echo = 0.35f, Seed = 34,
            },
            // The misty harbour: lilting mixolydian, arpeggios in threes like water, a slow rocking bass.
            Tune.Harbor => new Style
            {
                Bpm = 80, Root = 47, Scale = Mixolydian, Chords = new[] { 0, 6, 3, 0 }, Lead = Wave.Triangle, LeadOctave = 1, LeadVolume = 0.25f,
                Arp = Wave.Triangle, ArpRate = 3, ArpOctave = 1, ArpVolume = 0.11f, BassNotes = 2, Rest = 0.45f, Pad = Wave.Sine,
                PadVolume = 0.05f, Echo = 0.4f, Seed = 35,
            },
            // The forgotten temple: lydian bells, very slow, over a held sine and the widest echoes.
            Tune.Ruins => new Style
            {
                Bpm = 58, Root = 50, Scale = Lydian, Chords = new[] { 0, 1, 4, 0 }, Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.24f,
                Arp = Wave.Sine, ArpRate = 2, ArpOctave = 2, ArpVolume = 0.07f, BassNotes = 1, Rest = 0.6f, Pad = Wave.Sine, PadVolume = 0.07f,
                Echo = 0.55f, Seed = 36,
            },
            // The mining village: a work song, dorian on a pulse over a walking bass and a hammer's tek on the beat.
            Tune.Mine => new Style
            {
                Bpm = 100, Root = 43, Scale = Dorian, Chords = new[] { 0, 3, 6, 4 }, Lead = Wave.Pulse, LeadVolume = 0.22f,
                Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.08f, BassNotes = 4, BassVolume = 0.26f, Rest = 0.4f,
                Kick = "x.......x.......", Tek = "x...x...x...x...", Echo = 0.15f, Seed = 37,
            },
            // The endings (EB7, Docs/EndgameBosses.md). Dawn: the village's morning opened out, a warm major with a pad under it.
            Tune.EndingDawn => new Style
            {
                Bpm = 84, Root = 48, Scale = Major, Chords = new[] { 0, 4, 5, 3 }, Lead = Wave.Triangle, LeadOctave = 1, LeadVolume = 0.26f,
                Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.08f, BassNotes = 2, BassVolume = 0.24f, Rest = 0.35f, Pad = Wave.Triangle, PadVolume = 0.07f,
                Hat = "..x...x...x...x.", Echo = 0.35f, Seed = 53,
            },
            // The king at the door: a music box over an organ's held chords, dorian, with a slow drum of the watchers.
            Tune.EndingKing => new Style
            {
                Bpm = 72, Root = 45, Scale = Dorian, Chords = new[] { 0, 3, 5, 4 }, Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.25f,
                Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.08f, BassNotes = 1, Rest = 0.4f, Pad = Wave.Square, PadVolume = 0.05f,
                Tom = "x.......x..x....", Echo = 0.42f, Seed = 54,
            },
            // The last sword: nearly nothing, a lone sine in minor with long echoes.
            Tune.EndingBlade => new Style
            {
                Bpm = 60, Root = 45, Scale = Minor, Chords = new[] { 0, 5, 3, 4 }, Lead = Wave.Sine, LeadOctave = 1, LeadVolume = 0.27f,
                Arp = Wave.Triangle, ArpRate = 1, ArpVolume = 0.08f, BassNotes = 1, Rest = 0.5f, Pad = Wave.Sine, PadVolume = 0.08f,
                Echo = 0.5f, Seed = 55,
            },
            // The iron peace: a guard's march gone cold, minor over a snare that never lets up.
            Tune.EndingIron => new Style
            {
                Bpm = 80, Root = 43, Scale = Minor, Chords = new[] { 0, 5, 6, 0 }, Lead = Wave.Square, LeadVolume = 0.19f,
                Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.08f, BassNotes = 2, Rest = 0.45f, Pad = Wave.Saw, PadVolume = 0.045f,
                Kick = "x.......x.......", Snare = "....x..x....x.xx", Echo = 0.3f, Seed = 56,
            },
            Tune.Boss => BossStyle(null),
            // The home caves: a slow minor melody with echoes over a held bass and a soft pad.
            _ => new Style
            {
                Bpm = 70, Root = 45, Scale = Minor, Chords = new[] { 0, 5, 2, 6 }, Lead = Wave.Triangle, LeadVolume = 0.3f,
                Arp = Wave.Pulse, ArpVolume = 0.1f, BassNotes = 1, Rest = 0.5f, Pad = Wave.Triangle, PadVolume = 0.05f, Echo = 0.4f, Seed = 1,
            },
        };

        // A field's tune in a fight: the same loop driven hard. The melody (seed, scale, rest, octave), chords, tempo
        // and length stay, so the two line up beat for beat.
        static Style Battle(Style calm)
        {
            var style = calm.Copy();
            style.Bass = Wave.Saw;
            style.BassNotes = 8;
            style.BassVolume = 0.3f;
            style.ArpRate = 4;
            style.ArpVolume = Math.Max(calm.ArpVolume, 0.11f);
            if (style.Lead == Wave.Sine || style.Lead == Wave.Triangle) style.Lead = Wave.Square;
            style.LeadVolume = Math.Min(0.24f, calm.LeadVolume);
            style.PadVolume = 0;
            style.Echo = Math.Min(calm.Echo, 0.18f);
            // Slow tunes get the drums in double time so the fight still runs.
            bool slow = calm.Bpm < 85;
            style.Kick = slow ? "x..x..x.x..x..x." : "x...x...x...x.x.";
            style.Snare = slow ? "....X..x....X..x" : "....X.......X...";
            style.Hat = slow ? "xxxxxxxxxxxxxxxx" : "x.xxx.xxx.xxx.xx";
            style.Tom = calm.Tek != null ? "x..x..x...x..x.." : "..............xx";
            if (calm.Tek != null) style.Tek = "x.xx.xx.x.xx.xxx";
            return style;
        }

        // The tunes of the story's places, which have a night arrangement too.
        public static readonly Tune[] PlaceTunes = { Tune.Village, Tune.Kingdom, Tune.Hut, Tune.Nest, Tune.Harbor, Tune.Ruins, Tune.Mine };

        // A place's tune at night (2026-11-11): the same melody slower and softer, the drums gone, the arpeggio
        // slowed to one note a beat, a held pad under it and longer echoes, as if heard from outside a lit window.
        static Style Night(Style day)
        {
            var style = day.Copy();
            style.Bpm = day.Bpm * 0.85f;
            style.Kick = null;
            style.Snare = null;
            style.Hat = null;
            style.Tom = null;
            style.Tek = null;
            style.BassNotes = 1;
            style.ArpRate = 1;
            style.ArpVolume = day.ArpVolume * 0.7f;
            style.LeadVolume = day.LeadVolume * 0.85f;
            if (style.Lead == Wave.Square || style.Lead == Wave.Saw) style.Lead = Wave.Triangle;
            if (day.PadVolume <= 0) style.Pad = Wave.Sine;
            style.PadVolume = Math.Max(day.PadVolume, 0.06f);
            style.Echo = Math.Max(day.Echo, 0.45f);
            style.Rest = Math.Min(0.7f, day.Rest + 0.1f);
            return style;
        }

        // A boss's theme, in the spirit of its place and of itself; null for a boss without one of its own.
        static Style BossStyle(string boss) => boss switch
        {
            // The stone golem of the home caves: minor, stomping toms and a heavy kick.
            "cave_warden" => new Style
            {
                Bpm = 120, Root = 45, Scale = Minor, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw, BassNotes = 4,
                Lead = Wave.Square, LeadVolume = 0.22f, Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.1f, Rest = 0.3f,
                Kick = "x.....x.x.......", Snare = "....x.......x...", Tom = "........x...x.x.", Echo = 0.15f, Seed = 21,
            },
            // The crystal spider: harmonic minor, bells skittering in sixteenths like legs, a ticking hat.
            "crystal_queen" => new Style
            {
                Bpm = 132, Root = 49, Scale = Harmonic, Chords = new[] { 0, 5, 1, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Triangle,
                BassNotes = 4, Lead = Wave.Pulse, LeadVolume = 0.2f, Arp = Wave.Bell, ArpRate = 4, ArpOctave = 2, ArpVolume = 0.12f, Rest = 0.3f,
                Kick = "x...x...x...x...", Snare = "....x.......x...", Hat = "xxx.xxx.xxx.xxx.", Echo = 0.2f, Seed = 22,
            },
            // The lava titan: low phrygian, a saw melody over a grinding bass and pounding drums.
            "lava_titan" => new Style
            {
                Bpm = 108, Root = 40, Scale = Phrygian, Chords = new[] { 0, 1, 0, 6 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw, BassNotes = 8,
                Lead = Wave.Saw, LeadVolume = 0.18f, Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.08f, Rest = 0.3f,
                Kick = "x.x...x.x.x...x.", Snare = "....X.......X...", Tom = "......x.......xx", Echo = 0.12f, Seed = 23,
            },
            // The lord of the void: slow and vast, a cold sine melody over a dark choir of a pad.
            "void_lord" => new Style
            {
                Bpm = 100, Root = 47, Scale = Phrygian, Chords = new[] { 0, 1, 5, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw, BassNotes = 2,
                Lead = Wave.Sine, LeadOctave = 2, LeadVolume = 0.24f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.1f, Rest = 0.35f,
                Pad = Wave.Saw, PadVolume = 0.06f, Kick = "x.......x.......", Snare = "........X.......", Tom = "............x.x.",
                Echo = 0.35f, Seed = 24,
            },
            // The tide serpent: dorian, rolling arpeggios in threes like waves.
            "tide_serpent" => new Style
            {
                Bpm = 126, Root = 48, Scale = Dorian, Chords = new[] { 0, 4, 3, 6 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Triangle,
                BassNotes = 4, Lead = Wave.Triangle, LeadVolume = 0.26f, Arp = Wave.Triangle, ArpRate = 3, ArpOctave = 2, ArpVolume = 0.12f,
                Rest = 0.3f, Kick = "x..x..x...x..x..", Snare = "....x.......x...", Echo = 0.25f, Seed = 25,
            },
            // The antlion in the sand: hijaz over hand drums.
            "antlion" => new Style
            {
                Bpm = 138, Root = 45, Scale = Hijaz, Chords = new[] { 0, 1, 6, 0 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw, BassNotes = 4,
                Lead = Wave.Pulse, LeadVolume = 0.2f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.1f, Rest = 0.3f,
                Kick = "x.......x.......", Tom = "x.....x...x.....", Tek = "...x.x.x...x.x.x", Echo = 0.15f, Seed = 26,
            },
            // The mad general of the demon nest (2026-11-10): low phrygian war drums under a burning saw lead.
            "mad_general" => new Style
            {
                Bpm = 116, Root = 43, Scale = Phrygian, Chords = new[] { 0, 1, 6, 5 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw, BassNotes = 8,
                Lead = Wave.Saw, LeadVolume = 0.2f, Arp = Wave.Square, ArpRate = 2, ArpVolume = 0.08f, Rest = 0.3f,
                Kick = "x...x.x.x...x.x.", Snare = "....X.......X...", Tom = "..x.....x.x...x.", Echo = 0.15f, Seed = 27,
            },
            // The crown wraith under the lake (2026-11-11): a drowned waltz, bells over rolling arpeggios in threes and a
            // cold pad, the drums slow and far off.
            "crown_wraith" => new Style
            {
                Bpm = 112, Root = 47, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Triangle,
                BassNotes = 2, Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.24f, Arp = Wave.Triangle, ArpRate = 3, ArpOctave = 1,
                ArpVolume = 0.12f, Rest = 0.3f, Pad = Wave.Sine, PadVolume = 0.06f, Kick = "x...........x...", Tom = "......x.......x.",
                Echo = 0.4f, Seed = 28,
            },
            // The vein eater in the mine (2026-11-12): a heavy dorian work song, a walking saw bass and anvil-like teks on
            // the off-beats, as if the miners' hammers went on underground.
            "vein_eater" => new Style
            {
                Bpm = 122, Root = 41, Scale = Dorian, Chords = new[] { 0, 6, 3, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw, BassNotes = 4,
                Lead = Wave.Square, LeadVolume = 0.2f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.1f, Rest = 0.3f,
                Kick = "x.....x.x.......", Snare = "....X.......X...", Tek = "..x...x...x...x.", Tom = "..........x.x...", Echo = 0.2f, Seed = 29,
            },
            // The shrine samurai (2026-11-12): a plucked bell like a koto over a phrygian drone, slow and spare, struck
            // through by taiko-like toms and long silences.
            "shrine_samurai" => new Style
            {
                Bpm = 104, Root = 45, Scale = Phrygian, Chords = new[] { 0, 1, 0, 5 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Triangle, BassNotes = 2,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.26f, Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.07f, Rest = 0.45f,
                Pad = Wave.Sine, PadVolume = 0.05f, Kick = "x.........x.....", Tom = "x.....x...x.x...", Echo = 0.35f, Seed = 30,
            },
            // The gatekeepers of the black castle (EB1, 2026-12-22): two voices over one march, cold bells answered by a
            // burning saw bass, the harmonic scale never quite coming home.
            "gate_twins" => new Style
            {
                Bpm = 132, Root = 43, Scale = Harmonic, Chords = new[] { 0, 5, 1, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw, BassNotes = 8,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.24f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.08f, Rest = 0.25f,
                Pad = Wave.Sine, PadVolume = 0.05f, Kick = "x...x...x..xx...", Snare = "....X.......X..x", Tom = "..x.......x...x.", Echo = 0.25f, Seed = 38,
            },
            // The royal colossus (EB3, 2026-12-22): a music box a size too big, its comb of bells over an escapement
            // ticking in even eighths, and anvils under it where a drum would be.
            "royal_colossus" => new Style
            {
                Bpm = 120, Root = 40, Scale = Harmonic, Chords = new[] { 0, 3, 5, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Square, BassNotes = 2,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.27f, Arp = Wave.Bell, ArpRate = 2, ArpVolume = 0.09f, Rest = 0.2f,
                Pad = Wave.Sine, PadVolume = 0.05f, Kick = "x.......x.x.....", Snare = "............X...", Tek = "x.x.x.x.x.x.x.x.", Tom = "......x.......xx", Echo = 0.3f, Seed = 41,
            },
            // Kyle the hero (EB2): the village's own song (its seed and rests, so the same melody) turned to the minor
            // and slowed, bowed instead of piped, over a heart that beats in the kick.
            "hero_kyle" => new Style
            {
                Bpm = 76, Root = 48, Scale = Minor, Chords = new[] { 0, 3, 4, 0, 5, 3, 4, 0 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Triangle, BassNotes = 2, BassVolume = 0.3f,
                Lead = Wave.Saw, LeadOctave = 1, LeadVolume = 0.15f, LeadDouble = 0.05f, Arp = Wave.Sine, ArpRate = 4, ArpVolume = 0.07f, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.045f, Kick = "x..x....x..x..x.", Tom = "............x.x.", Hat = "....x.......x...", Echo = 0.32f, Seed = 31,
            },
            // The void devourer (EB6, 2026-12-22): slow and wide, an octave of open fifths under a bell that calls and waits
            // for its echo, a heart beating somewhere below.
            "void_devourer" => new Style
            {
                Bpm = 92, Root = 36, Scale = Phrygian, Chords = new[] { 0, 5, 1, 0 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Sine, BassNotes = 4,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.22f, Arp = Wave.Triangle, ArpRate = 2, ArpVolume = 0.1f, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.055f, Kick = "x..x......x..x..", Tom = "............x.xx", Echo = 0.45f, Seed = 47,
            },
            // The marshal of the plague (2026-12-22): a march that has gone off. A low sawn string that never leaves the
            // root and its flat second, a drum on the wrong foot, and rats' feet scratching in sixteenths underneath.
            "plague_marshal" => new Style
            {
                Bpm = 112, Root = 38, Scale = Phrygian, Chords = new[] { 0, 1, 0, 4 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Saw, BassNotes = 4, BassVolume = 0.2f,
                Lead = Wave.Saw, LeadOctave = 0, LeadVolume = 0.13f, Arp = Wave.Pulse, ArpRate = 2, ArpVolume = 0.06f, Rest = 0.45f,
                Pad = Wave.Saw, PadVolume = 0.05f, Kick = "x.....x...x.....", Tom = "....x.......x.xx", Tek = "xx.xxx.xx.xxxx.x", Echo = 0.22f, Seed = 43,
            },
            // The black-winged apostle (EB10): a hymn slowed until it is a threat. A choir of low held chords moving a step
            // at a time, a bell for its tune, almost no drum but a heart under the floor.
            "fallen_apostle" => new Style
            {
                Bpm = 88, Root = 38, Scale = Harmonic, Chords = new[] { 0, 3, 5, 4, 0, 5, 1, 4 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Triangle, BassNotes = 2, BassVolume = 0.3f,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.22f, LeadDouble = 0.06f, Arp = Wave.Triangle, ArpRate = 4, ArpVolume = 0.085f, Rest = 0.3f,
                Pad = Wave.Saw, PadVolume = 0.085f, Kick = "x..x....x.......", Snare = "............X...", Tom = "..........x...xx", Tek = "....x.......x...", Echo = 0.4f, Seed = 50,
            },
            // The dragon of the red star (EB8): something very heavy walking, on a horn's two notes, with a saw under it that
            // hardly moves and high bells falling out of the sky over the top.
            "red_dragon" => new Style
            {
                Bpm = 132, Root = 36, Scale = Phrygian, Chords = new[] { 0, 0, 1, 0, 5, 4, 1, 0 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Saw, BassNotes = 4, BassVolume = 0.24f,
                Lead = Wave.Saw, LeadOctave = 1, LeadVolume = 0.13f, LeadDouble = 0.06f, Arp = Wave.Bell, ArpRate = 2, ArpVolume = 0.07f, ArpOctave = 2, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.07f, Kick = "x...x..xx...x...", Snare = "....x.......x...", Tom = "x..x..x.x..x..xx", Tek = "..x...x...x...x.", Echo = 0.28f, Seed = 80,
            },
            // The black hydra (EB9): a round for three throats (MusicArt.BlackHydra.cs).
            "black_hydra" => BlackHydraStyle(),
            // The old demon king (EB5): the lullaby of a child's music box, slow and mostly silence, with a pipe organ's
            // held chords and its pedal under it instead of a band.
            "old_demon_king" => new Style
            {
                Bpm = 84, Root = 45, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Square, BassNotes = 1, BassVolume = 0.26f,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.25f, LeadDouble = 0.06f, Arp = Wave.Bell, ArpRate = 2, ArpVolume = 0.08f, Rest = 0.35f,
                Pad = Wave.Square, PadVolume = 0.055f, Kick = "x.......x..x....", Tom = "......x.......x.", Echo = 0.42f, Seed = 45,
            },
            // The black knight (2026-11-12): a slow, heavy march in natural minor, an organ-like pad and a low saw bass,
            // the toms and kick falling like the hammer, with long rests between.
            "black_knight" => new Style
            {
                Bpm = 84, Root = 38, Scale = Minor, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Saw, BassNotes = 2,
                Lead = Wave.Square, LeadOctave = 0, LeadVolume = 0.18f, Arp = Wave.Triangle, ArpRate = 1, ArpVolume = 0.08f, Rest = 0.4f,
                Pad = Wave.Saw, PadVolume = 0.07f, Kick = "x.......x.......", Snare = "........X.......", Tom = "x.....x.x.......", Echo = 0.3f, Seed = 31,
            },
            // The silk mother (2026-11-13): locrian, with nowhere to rest. A plucked pulse that scuttles in sixteenths
            // like eight feet, a thin high bell over a low drone, ticking hats and almost no drum: the dread is in the
            // quiet, and each phase tightens it.
            "silk_mother" => new Style
            {
                Bpm = 132, Root = 40, Scale = Locrian, Chords = new[] { 0, 4, 1, 0 }, BarsPerChord = 2, Bars = 16, Bass = Wave.Triangle, BassNotes = 2,
                Lead = Wave.Bell, LeadOctave = 1, LeadVolume = 0.2f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.12f, Rest = 0.5f,
                Pad = Wave.Saw, PadVolume = 0.045f, Kick = "x.........x.....", Tek = "x.xx..x.x.xx..x.", Hat = "..x...x...x...xx", Tom = "............x.x.", Echo = 0.4f, Seed = 32,
            },
            // Any other boss: fast harmonic minor with driving drums.
            _ => new Style
            {
                Bpm = 140, Root = 45, Scale = Harmonic, Chords = new[] { 0, 5, 3, 4 }, BarsPerChord = 1, Bars = 16, Bass = Wave.Saw,
                BassNotes = 8, Lead = Wave.Square, LeadVolume = 0.22f, Arp = Wave.Pulse, ArpRate = 4, ArpVolume = 0.1f, Rest = 0.25f,
                Kick = "x...x...x...x...", Snare = "....x.......x...", Hat = "x.xxx.xxx.xxx.xx", Echo = 0.15f, Seed = 6,
            },
        };

        // The boss's theme at a phase: the first as written; the second with the bass driving, sixteenth arpeggios
        // and hats added (the same loop); the third a semitone up and an eighth faster with the melody doubled.
        static Style BossPhase(string boss, int phase)
        {
            if (phase > BossPhases) return Finale(boss, phase - BossPhases) ?? BossPhase(boss, BossPhases);
            var style = BossStyle(boss);
            if (phase < 2) return style;
            style.BassNotes = 8;
            style.ArpRate = 4;
            style.ArpVolume = Math.Max(style.ArpVolume, 0.11f);
            style.Hat ??= "x.xxx.xxx.xxx.xx";
            if (style.Snare != null) style.Snare = style.Snare.Substring(0, 15) + "x";
            if (phase < 3) return style;
            style.Root += 1;
            style.Bpm *= 1.12f;
            style.LeadDouble = 0.1f;
            style.Hat = "xxxxxxxxxxxxxxxx";
            if (style.Kick != null) style.Kick = "x...x...x...x.x.";
            return style;
        }

        // Samples in one bar of the song, for changing songs on a bar line (Music, 2026-11-11).
        public static int BarSamples(Song song)
        {
            var style = song.Boss != null ? BossPhase(song.Boss, song.Phase)
                : song.Battle ? Battle(StyleOf(song.Tune))
                : song.Night ? Night(StyleOf(song.Tune))
                : StyleOf(song.Tune);
            return Math.Max(1, Samples(60 / style.Bpm * 4));
        }

        public static float[] Make(Tune tune) => Make(Song.Field(tune));

        public static float[] Make(Song song)
        {
            var steps = Making(song);
            while (steps.MoveNext())
            {
                if (steps.Current != null) return steps.Current;
            }
            throw new InvalidOperationException(song.Key);
        }

        // The song made a little at a time, so it can be made ahead over several frames without a stall (Music): a
        // step per part of a bar and per phrase, null until the last, which is the finished loop.
        public static IEnumerator<float[]> Making(Song song)
        {
            var style = song.Boss != null ? BossPhase(song.Boss, song.Phase)
                : song.Battle ? Battle(StyleOf(song.Tune))
                : song.Night ? Night(StyleOf(song.Tune))
                : StyleOf(song.Tune);
            float beat = 60 / style.Bpm;
            float bar = beat * 4;
            var buffer = new float[Samples(bar * style.Bars)];
            var lead = new float[buffer.Length];
            var random = new Scramble(style.Seed);

            for (int b = 0; b < style.Bars; b++)
            {
                int degree = style.Chords[b / style.BarsPerChord % style.Chords.Length];
                var chord = new[] { Pitch(style, degree, 0), Pitch(style, degree + 2, 0), Pitch(style, degree + 4, 0) };
                float start = b * bar;

                // Bass: the chord's root, held, bouncing or driving in eighths with the octave on the off-beats.
                float bassLength = bar / style.BassNotes;
                for (int i = 0; i < style.BassNotes; i++)
                {
                    int note = chord[0] - 12 + (style.BassNotes == 8 && i % 2 == 1 ? 12 : 0);
                    Note(buffer, style.Bass, start + i * bassLength, bassLength * (style.BassNotes == 4 ? 0.6f : 0.9f), note, style.BassVolume,
                        decay: style.BassNotes >= 4 ? 4 : 1.2f);
                }

                yield return null;

                // Arpeggio: up and down the chord.
                int steps = style.ArpRate * 4;
                float arpLength = beat / style.ArpRate;
                int[] order = { 0, 1, 2, 1 };
                for (int i = 0; i < steps; i++)
                {
                    int note = chord[order[i % order.Length]] + 12 * style.ArpOctave;
                    Note(buffer, style.Arp, start + i * arpLength, arpLength * 0.8f, note, style.ArpVolume, decay: 3);
                }

                yield return null;

                // The pad: the chord held through its bars, swelling in and out.
                if (style.PadVolume > 0 && b % style.BarsPerChord == 0)
                {
                    float length = bar * style.BarsPerChord;
                    foreach (int note in chord) Note(buffer, style.Pad, start, length, note, style.PadVolume, decay: 0.6f, attack: length * 0.3f, vibrato: 0.004f);
                }

                yield return null;
                Drums(buffer, style, start, beat);
                yield return null;
            }

            // The melody: two-bar phrases A B A C, where C is A ending on the root. Bars past eight repeat them.
            var phraseA = Phrase(style, random);
            var phraseB = Phrase(style, random);
            var phraseC = new List<(int Slot, int Note, int Length)>(phraseA);
            if (phraseC.Count > 0)
            {
                var last = phraseC[phraseC.Count - 1];
                phraseC[phraseC.Count - 1] = (last.Slot, Pitch(style, 0, style.LeadOctave), last.Length);
            }
            var phrases = new[] { phraseA, phraseB, phraseA, phraseC };
            float eighth = beat / 2;
            for (int p = 0; p < style.Bars / 2; p++)
            {
                // Each phrase is played over the chords of its own two bars, moved to fit them.
                foreach (var (slot, note, length) in phrases[p % phrases.Length])
                {
                    int degree = style.Chords[(p * 2 + slot / 8) / style.BarsPerChord % style.Chords.Length];
                    int fitted = Fit(style, note, degree, slot % 8 == 0);
                    float at = p * 2 * bar + slot * eighth;
                    float vibrato = style.Lead == Wave.Sine || style.Lead == Wave.Triangle ? 0.006f : 0;
                    Note(lead, style.Lead, at, length * eighth * 0.85f, fitted, style.LeadVolume, decay: 1.5f, vibrato: vibrato);
                    if (style.LeadDouble > 0) Note(lead, Wave.Pulse, at, length * eighth * 0.7f, fitted + 12, style.LeadDouble, decay: 2);
                    for (int voice = 1; voice < 3 && style.Round > 0; voice++)
                    {
                        int late = p % phrases.Length == phrases.Length - 1 ? 0 : voice * style.RoundStep;
                        int under = style.Chords[(p * 2 + (slot + late) / 8) / style.BarsPerChord % style.Chords.Length];
                        int sung = Fit(style, note, under, (slot + late) % 8 == 0) + (voice == 1 ? -12 : 12);
                        Note(lead, voice == 1 ? Wave.Triangle : Wave.Sine, at + late * eighth, length * eighth * 0.85f, sung, style.Round * (voice == 1 ? 1.2f : 0.7f), decay: 1.7f);
                    }
                }
                yield return null;
            }
            // A dotted-eighth echo on the melody, wrapping round like everything else.
            int delay = Samples(eighth * 1.5f);
            for (int i = 0; i < lead.Length; i++)
            {
                buffer[i] += lead[i];
                buffer[(i + delay) % buffer.Length] += lead[i] * style.Echo;
                buffer[(i + delay * 2) % buffer.Length] += lead[i] * style.Echo * style.Echo;
            }
            yield return Levelled(buffer);
        }

        // A song brought to an even loudness (Loudness, the root mean square) whatever its drums, so a fight or a
        // later phase is not quieter than the calm tune; peaks over Peak are rounded off softly instead of clipping.
        static float[] Levelled(float[] buffer)
        {
            double sum = 0;
            foreach (float sample in buffer) sum += sample * sample;
            float rms = (float)Math.Sqrt(sum / Math.Max(1, buffer.Length));
            if (rms <= 0) return buffer;
            float scale = Loudness / rms;
            for (int i = 0; i < buffer.Length; i++) buffer[i] = Peak * (float)Math.Tanh(buffer[i] * scale / Peak);
            return buffer;
        }

        public static float[] Make(Ambience ambience)
        {
            switch (ambience)
            {
                case Ambience.Lava:
                {
                    float seconds = 20;
                    var buffer = Wind(seconds, smoothing: 0.006f, volume: 1, swell: 0.4f, seed: 11);
                    var random = new Scramble(12);
                    for (float t = 0.3f; t < seconds; t += 0.25f + random.Next() * 1.1f)
                    {
                        // A bubble rising and popping.
                        float from = 140 + random.Next() * 120;
                        Sweep(buffer, Wave.Sine, t, 0.09f, from, from * 2.6f, 0.35f + random.Next() * 0.25f);
                    }
                    return Normalised(buffer, 0.45f);
                }
                case Ambience.Hearth:
                {
                    // A fire crackling: a low warm rush with pops and snaps.
                    float seconds = 16;
                    var buffer = Wind(seconds, smoothing: 0.04f, volume: 0.35f, swell: 0.3f, seed: 15);
                    var random = new Scramble(16);
                    for (float t = 0.1f; t < seconds; t += 0.05f + random.Next() * 0.45f)
                    {
                        Click(buffer, t, 0.012f + random.Next() * 0.02f, 0.4f + random.Next() * 0.6f, seed: 100 + (int)(t * 50), hiss: random.Next() < 0.5f);
                    }
                    return Normalised(LowPass(buffer, 0.5f), 0.4f);
                }
                case Ambience.Waves:
                {
                    // Water lapping at a pier: slow swells of soft noise, a wave's wash every few seconds, a creak now
                    // and then.
                    float seconds = 24;
                    var buffer = Wind(seconds, smoothing: 0.012f, volume: 0.5f, swell: 0.8f, seed: 17);
                    var random = new Scramble(18);
                    for (float t = 0.5f; t < seconds; t += 2.2f + random.Next() * 1.8f)
                    {
                        Click(buffer, t, 0.9f + random.Next() * 0.5f, 0.25f + random.Next() * 0.15f, seed: 200 + (int)(t * 10));
                        if (random.Next() < 0.3f) Sweep(buffer, Wave.Triangle, t + 0.6f, 0.25f, 180, 140, 0.12f);
                    }
                    return Normalised(LowPass(buffer, 0.3f), 0.4f);
                }
                case Ambience.DirtCave:
                {
                    // A close, still air (less wind than the bare cave's), drips with their echoes, a timber creaking
                    // every several seconds, and twice in the loop a pickaxe ringing far away, three strokes.
                    float seconds = 32;
                    var buffer = Wind(seconds, smoothing: 0.012f, volume: 0.4f, swell: 0.5f, seed: 31);
                    var random = new Scramble(32);
                    for (float t = 0.6f; t < seconds; t += 1.0f + random.Next() * 2.4f)
                    {
                        float pitch = 1300 + random.Next() * 1000;
                        float volume = 0.45f + random.Next() * 0.5f;
                        for (int echo = 0; echo < 3; echo++)
                            Sweep(buffer, Wave.Sine, t + echo * 0.19f, 0.06f, pitch, pitch * 0.55f, volume * (float)Math.Pow(0.35, echo));
                    }
                    for (float t = 3.5f; t < seconds - 2; t += 5.5f + random.Next() * 4.5f)
                    {
                        // Wood under load: a low groan sliding up, then a tick.
                        float from = 70 + random.Next() * 30;
                        Sweep(buffer, Wave.Triangle, t, 0.5f + random.Next() * 0.3f, from, from * 1.5f, 0.3f);
                        Click(buffer, t + 0.55f, 0.02f, 0.35f, seed: 300 + (int)(t * 10));
                    }
                    foreach (float t in new[] { 9.5f, 24.5f })
                        for (int stroke = 0; stroke < 3; stroke++)
                        {
                            float at = t + stroke * 0.62f;
                            Sweep(buffer, Wave.Sine, at, 0.09f, 2100, 1900, 0.16f);
                            Sweep(buffer, Wave.Sine, at + 0.33f, 0.09f, 2100, 1900, 0.05f);
                        }
                    return Normalised(buffer, 0.4f);
                }
                case Ambience.Spores:
                {
                    // A low drone that swells and sinks, a soft damp rustle under it, and spores popping: a short round
                    // "pong" falling in pitch, now here, now there.
                    float seconds = 24;
                    var buffer = Wind(seconds, smoothing: 0.03f, volume: 0.45f, swell: 0.9f, seed: 33);
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        double t = i / (double)SampleRate;
                        // 55 and 82.5 Hz: whole cycles in the loop, so it closes without a click.
                        double swell = 0.5 + 0.5 * Math.Sin(2 * Math.PI * t / 12);
                        buffer[i] += (float)((Math.Sin(2 * Math.PI * 55 * t) * 0.3 + Math.Sin(2 * Math.PI * 82.5 * t) * 0.14) * (0.4 + 0.6 * swell));
                    }
                    var random = new Scramble(34);
                    for (float t = 0.7f; t < seconds; t += 0.9f + random.Next() * 2.6f)
                    {
                        float pitch = 420 + random.Next() * 360;
                        Sweep(buffer, Wave.Sine, t, 0.11f, pitch * 1.5f, pitch, 0.3f + random.Next() * 0.3f);
                    }
                    for (float t = 0.3f; t < seconds; t += 0.25f + random.Next() * 0.9f)
                        Click(buffer, t, 0.05f + random.Next() * 0.08f, 0.1f + random.Next() * 0.12f, seed: 400 + (int)(t * 20), hiss: true);
                    return Normalised(LowPass(buffer, 0.35f), 0.4f);
                }
                case Ambience.Frost:
                {
                    // A wide cold hall: a steady wind with a thin whistle that rises and falls over it, and every several
                    // seconds the ice giving somewhere: a sharp crack and its echoes running off.
                    float seconds = 28;
                    var buffer = Wind(seconds, smoothing: 0.03f, volume: 0.7f, swell: 0.9f, seed: 41);
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        double t = i / (double)SampleRate;
                        // The whistle: a tone near 880 Hz bent by two slow swells (7 and 14 second cycles close the loop).
                        // Its phase is the integral of the bent pitch, so the bend stays small all through the loop.
                        double turned = t - 0.035 * 7 / (2 * Math.PI) * Math.Cos(2 * Math.PI * t / 7) - 0.02 * 14 / (2 * Math.PI) * Math.Cos(2 * Math.PI * t / 14);
                        double loud = Math.Max(0, Math.Sin(2 * Math.PI * t / 14 - 0.6)) * (0.6 + 0.4 * Math.Sin(2 * Math.PI * t / 3.5));
                        buffer[i] += (float)(Math.Sin(2 * Math.PI * 880 * turned) * 0.05 * loud * loud);
                    }
                    var random = new Scramble(42);
                    for (float t = 2.5f; t < seconds - 1.5f; t += 4.5f + random.Next() * 5)
                    {
                        float volume = 0.5f + random.Next() * 0.4f;
                        Click(buffer, t, 0.012f, volume, seed: 500 + (int)(t * 10));
                        Sweep(buffer, Wave.Triangle, t, 0.07f, 2400, 700, volume * 0.5f);
                        for (int echo = 1; echo < 4; echo++)
                            Click(buffer, t + echo * 0.16f, 0.02f, volume * (float)Math.Pow(0.4, echo), seed: 520 + echo + (int)(t * 10), hiss: true);
                    }
                    return Normalised(buffer, 0.4f);
                }
                case Ambience.Dunes:
                {
                    // Dry still air: sand hissing as it runs somewhere, swelling and dying away, small stones ticking
                    // down a face, a low breath of wind under it.
                    float seconds = 26;
                    var buffer = Wind(seconds, smoothing: 0.008f, volume: 0.3f, swell: 0.5f, seed: 43);
                    var random = new Scramble(44);
                    for (float t = 0.8f; t < seconds - 3; t += 3.2f + random.Next() * 3.5f)
                    {
                        // A run of sand: many short hisses close together, louder then softer.
                        float length = 1.4f + random.Next() * 1.4f;
                        for (float at = 0; at < length; at += 0.045f)
                        {
                            float swell = (float)Math.Sin(Math.PI * at / length);
                            Click(buffer, t + at, 0.05f, 0.16f * swell + 0.02f, seed: 600 + (int)((t + at) * 40), hiss: true);
                        }
                    }
                    for (float t = 1.5f; t < seconds; t += 1.1f + random.Next() * 3.2f)
                    {
                        // Dry clicks: a pebble or two.
                        int taps = 1 + (int)(random.Next() * 3);
                        for (int tap = 0; tap < taps; tap++)
                            Click(buffer, t + tap * (0.09f + random.Next() * 0.08f), 0.008f, 0.3f + random.Next() * 0.3f, seed: 700 + tap + (int)(t * 10));
                    }
                    return Normalised(buffer, 0.4f);
                }
                case Ambience.Chimes:
                {
                    // A still, bright air: a faint clear tone that swells and sinks, and over it glass bells, one or
                    // two at a time from a five-note scale, each struck and left to ring out with a fainter echo.
                    float seconds = 30;
                    var buffer = Wind(seconds, smoothing: 0.006f, volume: 0.16f, swell: 0.4f, seed: 51);
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        double t = i / (double)SampleRate;
                        // 660 and 990 Hz, whole cycles in the loop; the swell's 10 and 15 second cycles close it too.
                        double swell = 0.5 + 0.5 * Math.Sin(2 * Math.PI * t / 10);
                        double shimmer = 0.5 + 0.5 * Math.Sin(2 * Math.PI * t / 15 + 1.1);
                        buffer[i] += (float)(Math.Sin(2 * Math.PI * 660 * t) * 0.035 * swell * swell + Math.Sin(2 * Math.PI * 990 * t) * 0.02 * shimmer * shimmer);
                    }
                    float[] bells = { 1318.5f, 1568f, 1760f, 2093f, 2637f };
                    var random = new Scramble(52);
                    for (float t = 1.2f; t < seconds - 3; t += 1.8f + random.Next() * 3.4f)
                    {
                        int notes = random.Next() < 0.35f ? 2 : 1;
                        for (int n = 0; n < notes; n++)
                        {
                            float pitch = bells[(int)(random.Next() * bells.Length) % bells.Length];
                            float at = t + n * (0.22f + random.Next() * 0.2f);
                            float volume = 0.2f + random.Next() * 0.22f;
                            // The strike, the ring, a partial above it, and the echo off the far wall.
                            Click(buffer, at, 0.004f, volume * 0.6f, seed: 800 + (int)(at * 20));
                            Sweep(buffer, Wave.Sine, at, 1.4f, pitch, pitch * 0.997f, volume);
                            Sweep(buffer, Wave.Sine, at, 0.5f, pitch * 2.76f, pitch * 2.75f, volume * 0.25f);
                            Sweep(buffer, Wave.Sine, at + 0.37f, 0.9f, pitch, pitch * 0.997f, volume * 0.22f);
                        }
                    }
                    return Normalised(buffer, 0.36f);
                }
                case Ambience.Lakeside:
                {
                    // Water lapping a stony bank in slow washes, drops falling into the pools with a round "plip" and
                    // its echo, and frogs: two voices answering each other in short runs of croaks.
                    float seconds = 30;
                    var buffer = Wind(seconds, smoothing: 0.012f, volume: 0.4f, swell: 0.7f, seed: 53);
                    var random = new Scramble(54);
                    for (float t = 0.4f; t < seconds - 1.5f; t += 2.4f + random.Next() * 2f)
                        Click(buffer, t, 0.8f + random.Next() * 0.5f, 0.2f + random.Next() * 0.14f, seed: 900 + (int)(t * 10));
                    for (float t = 0.9f; t < seconds - 0.5f; t += 0.8f + random.Next() * 2.2f)
                    {
                        // A drop: a quick rise in pitch, as a bubble closing.
                        float pitch = 700 + random.Next() * 700;
                        float volume = 0.3f + random.Next() * 0.35f;
                        Sweep(buffer, Wave.Sine, t, 0.05f, pitch, pitch * 1.9f, volume);
                        Sweep(buffer, Wave.Sine, t + 0.21f, 0.05f, pitch, pitch * 1.9f, volume * 0.25f);
                    }
                    var smooth = LowPass(buffer, 0.34f);
                    for (float t = 3.5f; t < seconds - 3; t += 5.5f + random.Next() * 5f)
                    {
                        // A frog: three to five croaks, each a low buzz falling a little; then, sometimes, another
                        // answers lower.
                        int voices = random.Next() < 0.5f ? 2 : 1;
                        for (int v = 0; v < voices; v++)
                        {
                            float low = v == 0 ? 190 + random.Next() * 40 : 140 + random.Next() * 25;
                            int croaks = 3 + (int)(random.Next() * 3);
                            for (int c = 0; c < croaks; c++)
                            {
                                float at = t + v * 1.3f + c * 0.24f;
                                Sweep(smooth, Wave.Square, at, 0.11f, low * 1.12f, low, v == 0 ? 0.07f : 0.05f);
                                Sweep(smooth, Wave.Triangle, at, 0.11f, low * 2.24f, low * 2, v == 0 ? 0.09f : 0.06f);
                            }
                        }
                    }
                    return Normalised(smooth, 0.4f);
                }
                case Ambience.Forge:
                {
                    // The lava's bed (its rumble, bubbles rising and popping), and over it steam let go from a crack
                    // every several seconds (a hiss that opens fast and dies away) and, three times in the loop, a
                    // hammer on an anvil far off: four strokes and their ring.
                    float seconds = 32;
                    var buffer = Wind(seconds, smoothing: 0.006f, volume: 0.9f, swell: 0.4f, seed: 61);
                    var random = new Scramble(62);
                    for (float t = 0.3f; t < seconds - 0.3f; t += 0.35f + random.Next() * 1.3f)
                    {
                        float from = 130 + random.Next() * 120;
                        Sweep(buffer, Wave.Sine, t, 0.09f, from, from * 2.6f, 0.3f + random.Next() * 0.22f);
                    }
                    for (float t = 2.5f; t < seconds - 2.5f; t += 4.5f + random.Next() * 4f)
                    {
                        // Steam: bright noise in a burst, then thinner.
                        Click(buffer, t, 0.5f + random.Next() * 0.3f, 0.5f, seed: 1000 + (int)(t * 10), hiss: true);
                        Click(buffer, t + 0.3f, 0.7f, 0.25f, seed: 1100 + (int)(t * 10), hiss: true);
                    }
                    for (float t = 6f; t < seconds - 4; t += 9f + random.Next() * 3f)
                    {
                        for (int stroke = 0; stroke < 4; stroke++)
                        {
                            float at = t + stroke * 0.46f + (stroke == 3 ? 0.1f : 0);
                            float volume = stroke == 0 ? 0.1f : 0.07f;
                            Click(buffer, at, 0.006f, volume * 2, seed: 1200 + stroke + (int)(t * 10));
                            Sweep(buffer, Wave.Sine, at, 0.35f, 1480, 1470, volume);
                            Sweep(buffer, Wave.Sine, at, 0.2f, 2960 * 1.19f, 2950 * 1.19f, volume * 0.4f);
                        }
                    }
                    return Normalised(buffer, 0.45f);
                }
                case Ambience.Abyss:
                {
                    // Almost no air: two low tones a little apart, so they beat slowly, under a faint high one; and
                    // every several seconds a breath played backwards: puffs that grow from nothing and are cut off,
                    // with a tone sliding up under them.
                    float seconds = 32;
                    var buffer = Wind(seconds, smoothing: 0.004f, volume: 0.22f, swell: 0.6f, seed: 63);
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        double t = i / (double)SampleRate;
                        // 55 and 55.25 Hz beat once in four seconds; 32 seconds holds whole cycles of all three.
                        double beat = Math.Sin(2 * Math.PI * 55 * t) + Math.Sin(2 * Math.PI * 55.25 * t);
                        double high = Math.Sin(2 * Math.PI * 440.5 * t) * (0.5 + 0.5 * Math.Sin(2 * Math.PI * t / 16));
                        buffer[i] += (float)(beat * 0.11 + high * 0.012);
                    }
                    var smooth = LowPass(buffer, 0.2f);
                    var random = new Scramble(64);
                    for (float t = 3f; t < seconds - 4; t += 6f + random.Next() * 5f)
                    {
                        float length = 1.6f + random.Next() * 0.8f;
                        for (int step = 0; step < 8; step++)
                        {
                            float f = step / 7f;
                            Click(smooth, t + f * length, length / 8f * (0.6f + f), 0.03f + 0.2f * f * f, seed: 1300 + step + (int)(t * 10), hiss: true);
                        }
                        float pitch = 150 + random.Next() * 50;
                        Sweep(smooth, Wave.Sine, t, length, pitch, pitch * 1.5f, 0.06f);
                    }
                    return Normalised(smooth, 0.38f);
                }
                case Ambience.Hum:
                {
                    // Two seconds holds a whole number of cycles of both tones, and ticks every half second.
                    float seconds = 2;
                    var buffer = new float[Samples(seconds)];
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        double t = i / (double)SampleRate;
                        double saw = 2 * (t * 55 - Math.Floor(t * 55 + 0.5));
                        double square = Math.Sin(2 * Math.PI * 110 * t) >= 0 ? 1 : -1;
                        buffer[i] = (float)(saw * 0.5 + square * 0.12);
                    }
                    var smooth = LowPass(buffer, 0.08f);
                    for (int k = 0; k < 4; k++) Click(smooth, k * 0.5f, 0.04f, 0.6f, seed: 20 + k);
                    return Normalised(smooth, 0.4f);
                }
                default:
                {
                    float seconds = 24;
                    var buffer = Wind(seconds, smoothing: 0.02f, volume: 0.6f, swell: 0.7f, seed: 13);
                    var random = new Scramble(14);
                    for (float t = 0.8f; t < seconds; t += 1.2f + random.Next() * 2.8f)
                    {
                        // A drip far off in the cave, with its echoes.
                        float pitch = 1500 + random.Next() * 900;
                        float volume = 0.5f + random.Next() * 0.5f;
                        for (int echo = 0; echo < 3; echo++)
                        {
                            Sweep(buffer, Wave.Sine, t + echo * 0.21f, 0.06f, pitch, pitch * 0.55f, volume * (float)Math.Pow(0.35, echo));
                        }
                    }
                    return Normalised(buffer, 0.4f);
                }
            }
        }

        // ---- Notes ----

        // The note in the scale degree steps up from the root, octaves up.
        static int Pitch(Style style, int degree, int octaves)
        {
            int n = style.Scale.Length;
            int octave = (int)Math.Floor(degree / (double)n);
            int step = degree - octave * n;
            return style.Root + 12 * (octave + octaves) + style.Scale[step];
        }

        // Two bars of melody in eighths: (slot 0-15, note, length in eighths). Notes walk the scale in small steps
        // and land on the chord on strong beats.
        static List<(int Slot, int Note, int Length)> Phrase(Style style, Scramble random)
        {
            var notes = new List<(int, int, int)>();
            int degree = (int)(random.Next() * 5);
            int slot = 0;
            while (slot < 16)
            {
                int length = random.Next() < 0.3f ? 2 : random.Next() < 0.15f ? 3 : 1;
                length = Math.Min(length, 16 - slot);
                bool strong = slot % 4 == 0;
                if (!strong && random.Next() < style.Rest)
                {
                    slot += length;
                    continue;
                }
                float r = random.Next();
                degree += r < 0.35f ? 1 : r < 0.7f ? -1 : r < 0.85f ? 2 : -2;
                degree = Math.Clamp(degree, -2, 9);
                notes.Add((slot, Pitch(style, degree, style.LeadOctave), length));
                slot += length;
            }
            return notes;
        }

        // On a strong beat, the nearest note of the chord; otherwise the note as written.
        static int Fit(Style style, int note, int degree, bool strong)
        {
            if (!strong) return note;
            int best = note;
            int distance = int.MaxValue;
            foreach (int tone in new[] { degree, degree + 2, degree + 4 })
            {
                for (int octave = -1; octave <= 3; octave++)
                {
                    int candidate = Pitch(style, tone, octave);
                    int d = Math.Abs(candidate - note);
                    if (d >= distance) continue;
                    distance = d;
                    best = candidate;
                }
            }
            return best;
        }

        static double Frequency(int note) => 440 * Math.Pow(2, (note - 69) / 12.0);

        // A note added into the loop, wrapping past its end: a quick attack, then a decay over its length.
        static void Note(float[] buffer, Wave wave, float start, float seconds, int note, float volume, float decay = 2, float vibrato = 0,
            float attack = 0.006f)
        {
            double frequency = Frequency(note);
            int first = Samples(start);
            int count = Samples(seconds);
            double phase = 0;
            // The decay as a factor a sample, so the loop multiplies instead of taking an exponential: the web build
            // makes a tune the first time it is needed, while the game runs.
            float fall = 1;
            float fallStep = (float)Math.Exp(-decay / (seconds * SampleRate));
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                phase += (vibrato > 0 ? frequency * (1 + vibrato * Math.Sin(2 * Math.PI * 5.5 * t)) : frequency) / SampleRate;
                float envelope = Math.Min(1, t / attack) * fall * Math.Min(1, (seconds - t) / Math.Max(0.01f, attack * 0.5f));
                fall *= fallStep;
                buffer[(first + i) % buffer.Length] += Value(wave, phase) * volume * Math.Max(0, envelope);
            }
        }

        // A tone swept in pitch with a sharp attack and a fast fall: drips and bubbles.
        static void Sweep(float[] buffer, Wave wave, float start, float seconds, float from, float to, float volume)
        {
            int first = Samples(start);
            int count = Samples(seconds);
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                phase += from * Math.Pow(to / from, t / seconds) / SampleRate;
                float envelope = Math.Min(1, t / 0.003f) * (float)Math.Exp(-4 * t / seconds) * Math.Min(1, (seconds - t) / 0.005f);
                buffer[(first + i) % buffer.Length] += Value(wave, phase) * volume * Math.Max(0, envelope);
            }
        }

        static float Value(Wave wave, double phase)
        {
            double p = phase - Math.Floor(phase);
            return wave switch
            {
                Wave.Square => p < 0.5 ? 0.6f : -0.6f,
                Wave.Pulse => p < 0.25 ? 0.5f : -0.5f,
                Wave.Triangle => (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p),
                Wave.Saw => (float)(2 * p - 1) * 0.6f,
                Wave.Bell => (float)(Math.Sin(2 * Math.PI * p) * 0.75 + Math.Sin(2 * Math.PI * 2.76 * phase) * 0.25),
                _ => (float)Math.Sin(2 * Math.PI * p),
            };
        }

        // The style's drums for a bar, from their 16-step patterns: a kick (a sine falling fast), a snare, hats, a tom
        // or a hand drum's doum (lower sines falling) and its tek (a sharp tick).
        static void Drums(float[] buffer, Style style, float start, float beat)
        {
            float step = beat / 4;
            for (int i = 0; i < 16; i++)
            {
                float at = start + i * step;
                float Loud(string pattern, float volume) => pattern == null || i >= pattern.Length || pattern[i] == '.' ? 0 : pattern[i] == 'X' ? volume * 1.35f : volume;
                float kick = Loud(style.Kick, 0.55f);
                if (kick > 0) Sweep(buffer, Wave.Sine, at, 0.16f, 130, 42, kick);
                float snare = Loud(style.Snare, 0.3f);
                if (snare > 0) Click(buffer, at, 0.12f, snare, seed: 3 + i);
                float hat = Loud(style.Hat, i % 4 == 0 ? 0.1f : 0.07f);
                if (hat > 0) Click(buffer, at, 0.03f, hat, seed: 9 + i, hiss: true);
                float tom = Loud(style.Tom, 0.42f);
                if (tom > 0) Sweep(buffer, Wave.Sine, at, 0.22f, style.Tek != null ? 120 : 190, style.Tek != null ? 70 : 90, tom);
                float tek = Loud(style.Tek, 0.2f);
                if (tek > 0)
                {
                    Click(buffer, at, 0.05f, tek, seed: 40 + i, hiss: true);
                    Sweep(buffer, Wave.Triangle, at, 0.04f, 900, 600, tek * 0.6f);
                }
            }
        }

        // A burst of noise: a snare or a tick, or with hiss a hat.
        static void Click(float[] buffer, float start, float seconds, float volume, int seed, bool hiss = false)
        {
            int first = Samples(start);
            int count = Samples(seconds);
            var random = new Scramble(seed);
            float filtered = 0;
            for (int i = 0; i < count; i++)
            {
                float white = random.Next() * 2 - 1;
                filtered += 0.35f * (white - filtered);
                // A hat keeps only the hiss: the noise less its smoothed self.
                float value = hiss ? white - filtered : filtered;
                float t = i / (float)SampleRate;
                buffer[(first + i) % buffer.Length] += value * volume * (float)Math.Exp(-5 * t / seconds);
            }
        }

        // Low noise that swells and falls a few times over the loop, its end crossfaded into its start so it runs on
        // without a seam.
        static float[] Wind(float seconds, float smoothing, float volume, float swell, int seed)
        {
            int length = Samples(seconds);
            int fade = Samples(1);
            var raw = new float[length + fade];
            var random = new Scramble(seed);
            float filtered = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                filtered += smoothing * (random.Next() * 2 - 1 - filtered);
                double t = i / (double)SampleRate;
                // Three swells a loop, so the swell itself wraps.
                float gain = 1 - swell * 0.5f * (1 + (float)Math.Sin(2 * Math.PI * 3 * t / seconds));
                raw[i] = filtered * gain * volume * 6;
            }
            var buffer = new float[length];
            for (int i = 0; i < length; i++)
            {
                buffer[i] = i < fade ? raw[i] * i / fade + raw[length + i] * (1 - i / (float)fade) : raw[i];
            }
            return buffer;
        }

        static float[] LowPass(float[] buffer, float smoothing)
        {
            var smooth = new float[buffer.Length];
            // Twice round, so the start already carries the end's filter state.
            float filtered = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < buffer.Length; i++)
                {
                    filtered += smoothing * (buffer[i] - filtered);
                    if (pass == 1) smooth[i] = filtered;
                }
            }
            return smooth;
        }

        static float[] Normalised(float[] buffer, float peak)
        {
            float loudest = 0;
            foreach (float sample in buffer) loudest = Math.Max(loudest, Math.Abs(sample));
            if (loudest <= 0) return buffer;
            float scale = peak / loudest;
            for (int i = 0; i < buffer.Length; i++) buffer[i] *= scale;
            return buffer;
        }

        static int Samples(float seconds) => (int)Math.Round(seconds * SampleRate);

        // A fixed stream of numbers from 0 to 1, the same for the same seed.
        sealed class Scramble
        {
            uint _state;

            public Scramble(int seed) => _state = 0x9E3779B9u * (uint)(seed + 1) + 0x7F4A7C15u;

            public float Next()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return (_state & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
