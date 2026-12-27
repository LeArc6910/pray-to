using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Client
{
    // Plays the sound effects (Art/SoundArt.cs). The clips are made once from code. A small pool of 2D audio sources
    // plays them, so sounds overlap without one cutting another off. A sound in the world gets quieter with
    // distance from the player and is not heard past Hearing. The same sound cannot start twice within MinGap, so
    // a swing that hits five slimes does not play five hits at once. As loud as the menu says (Settings.Volume).
    static class Sounds
    {
        const int Voices = 16;
        const float Hearing = 16;
        const float MinGap = 0.05f;
        // A little random pitch, so repeated sounds do not drone.
        const float PitchJitter = 0.06f;

        static readonly int Count = Enum.GetValues(typeof(Sound)).Length;
        static AudioClip[] _clips;
        static readonly float[] LastPlayed = new float[Count];
        static GameObject _host;
        static AudioSource[] _sources;
        static int _next;

        // When a UI sound last played: a button's own sound (Ui.Button, UiMotion) stands in for the click its caller
        // still plays after it, so the two do not sound together (Docs/UiRework.md 4-6: 52 callers play the click).
        static float _uiSound = -10;

        // set: a recorded set to play first in place of the sound's own (a fire spell's burst, a mushroom picked, a
        // boss's own roar); the sound's own recording, or the sound made in code, while that set has no takes yet.
        // How much of the effects' volume plays now: less under a boss's song (Music.BossEffectsLevel, 2026-11-28).
        public static float Duck { get; set; } = 1;

        public static void Play(Sound sound, float volume = 1, string set = null)
        {
            if (!Settings.Sound || volume <= 0) return;
            float now = Time.unscaledTime;
            if (sound >= Sound.UiOpen) _uiSound = now;
            else if (sound == Sound.Click && now - _uiSound < 0.12f) return;
            int index = (int)sound;
            if (now - LastPlayed[index] < MinGap && LastPlayed[index] > 0) return;
            LastPlayed[index] = now;
            var source = NextSource();
            var recorded = Settings.RecordedSounds ? Recordings.Pick(set) ?? Recordings.Pick(Recordings.BladeName(sound)) ?? Recordings.Pick(Recordings.NameOf(sound)) : null;
            source.clip = recorded ?? Clip(sound);
            source.volume = Mathf.Clamp01(volume * (recorded != null ? Recordings.GainOf(sound) : 1)) * Settings.Volume / Settings.MaxVolume * Duck;
            source.pitch = 1 + UnityEngine.Random.Range(-PitchJitter, PitchJitter);
            source.Play();
        }

        // A footstep on that ground (2026-11-11, the owner: steps were loud and did not sound like walking; each floor
        // its own): a recording of that ground, never the same one twice running, a little higher or lower and louder
        // or softer each time; the made-in-code step when recordings are off or there are none.
        public static void Step(Ground ground, float volume)
        {
            if (!Settings.Sound || volume <= 0) return;
            var clip = Settings.RecordedSounds ? Recordings.Pick(Recordings.StepName(ground)) : null;
            if (clip == null)
            {
                Play(Sound.Step, volume);
                return;
            }
            var source = NextSource();
            source.clip = clip;
            float gain = Recordings.StepGain(ground) * UnityEngine.Random.Range(0.8f, 1f);
            source.volume = Mathf.Clamp01(volume * gain) * Settings.Volume / Settings.MaxVolume * Duck;
            source.pitch = 1 + UnityEngine.Random.Range(-0.05f, 0.05f);
            source.Play();
        }

        public static void StepAt(Ground ground, Vector3 at, Vector3 listener, float volume)
        {
            float distance = Vector2.Distance(at, listener);
            if (distance >= Hearing) return;
            Step(ground, volume * (1 - distance / Hearing));
        }

        // A sound at a place in the world, heard from the listener's place.
        public static void PlayAt(Sound sound, Vector3 at, Vector3 listener, float volume = 1, string set = null)
        {
            float distance = Vector2.Distance(at, listener);
            if (distance >= Hearing) return;
            Play(sound, volume * (1 - distance / Hearing), set);
        }

        // A skill's own sound (SoundArt.Skill) at a place in the world; false when the skill has none.
        public static bool PlaySkillAt(string id, Vector3 at, Vector3 listener, float volume = 1)
        {
            // A skill's own recording (skill_<id>) where there is one; else fire, frost and lightning skills play their
            // element's (2026-11-26) and the sword's a cut's (2026-12-27).
            var recorded = Settings.RecordedSounds ? Recordings.Pick("skill_" + id) ?? Recordings.Pick(Recordings.SkillName(id)) : null;
            var clip = recorded ?? SkillClip(id);
            if (clip == null) return false;
            float distance = Vector2.Distance(at, listener);
            if (!Settings.Sound || distance >= Hearing) return true;
            float now = Time.unscaledTime;
            if (SkillPlayed.TryGetValue(id, out float last) && now - last < MinGap) return true;
            SkillPlayed[id] = now;
            var source = NextSource();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * (recorded != null ? 0.7f : 1) * (1 - distance / Hearing)) * Settings.Volume / Settings.MaxVolume * Duck;
            source.pitch = 1 + UnityEngine.Random.Range(-PitchJitter, PitchJitter) * 0.5f;
            source.Play();
            return true;
        }

        // A monster's voice at a place (2026-11-09), quieter than the fight's own sounds; one voice and kind no more than
        // every CreatureGap, so a crowd does not drown everything.
        public static void PlayCreatureAt(string monster, Voice voice, Vector3 at, Vector3 listener, float volume = 0.6f)
        {
            if (!Settings.Sound) return;
            float distance = Vector2.Distance(at, listener);
            if (distance >= Hearing) return;
            var creature = SoundArt.VoiceOf(monster);
            var key = (creature, voice);
            float now = Time.unscaledTime;
            if (CreaturePlayed.TryGetValue(key, out float last) && now - last < CreatureGap) return;
            CreaturePlayed[key] = now;
            // A recorded voice for the kind (2026-11-26) where there is one.
            var clip = Settings.RecordedSounds ? Recordings.Pick(Recordings.VoiceName(creature, voice)) : null;
            if (clip == null && !CreatureClips.TryGetValue(key, out clip))
            {
                var samples = SoundArt.Creature(creature, voice);
                clip = AudioClip.Create($"creature_{creature}_{voice}", samples.Length, 1, SoundArt.SampleRate, false);
                clip.SetData(samples, 0);
                CreatureClips[key] = clip;
            }
            var source = NextSource();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * (1 - distance / Hearing)) * Settings.Volume / Settings.MaxVolume * Duck;
            source.pitch = 1 + UnityEngine.Random.Range(-PitchJitter, PitchJitter) * 2;
            source.Play();
        }

        const float CreatureGap = 0.15f;
        static readonly Dictionary<(CreatureVoice, Voice), AudioClip> CreatureClips = new Dictionary<(CreatureVoice, Voice), AudioClip>();
        static readonly Dictionary<(CreatureVoice, Voice), float> CreaturePlayed = new Dictionary<(CreatureVoice, Voice), float>();

        static readonly Dictionary<string, AudioClip> SkillClips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> SkillPlayed = new Dictionary<string, float>();

        static AudioClip SkillClip(string id)
        {
            if (id == null) return null;
            if (SkillClips.TryGetValue(id, out var clip)) return clip;
            var samples = SoundArt.Skill(id);
            if (samples != null)
            {
                clip = AudioClip.Create("skill_" + id, samples.Length, 1, SoundArt.SampleRate, false);
                clip.SetData(samples, 0);
            }
            SkillClips[id] = clip;
            return clip;
        }

        static AudioSource NextSource()
        {
            if (_host == null)
            {
                _host = new GameObject("Sounds");
                Object.DontDestroyOnLoad(_host);
                _sources = new AudioSource[Voices];
                for (int i = 0; i < Voices; i++)
                {
                    _sources[i] = _host.AddComponent<AudioSource>();
                    _sources[i].playOnAwake = false;
                    _sources[i].spatialBlend = 0;
                }
            }
            // The next source that is free, or else the one that started longest ago.
            for (int i = 0; i < Voices; i++)
            {
                var source = _sources[(_next + i) % Voices];
                if (source.isPlaying) continue;
                _next = (_next + i + 1) % Voices;
                return source;
            }
            var oldest = _sources[_next];
            _next = (_next + 1) % Voices;
            return oldest;
        }

        // A browser only accepts a clip whose samples are all given at once, not streamed (Docs/ArtPipeline.md).
        static AudioClip Clip(Sound sound)
        {
            _clips ??= new AudioClip[Count];
            int index = (int)sound;
            if (_clips[index] != null) return _clips[index];
            var samples = SoundArt.Make(sound);
            var clip = AudioClip.Create(sound.ToString(), samples.Length, 1, SoundArt.SampleRate, false);
            clip.SetData(samples, 0);
            _clips[index] = clip;
            return clip;
        }
    }
}
