using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How loud the classes' ordinary skills are (Docs/PlayerMotion.md 11): the layers that fill the screen round an
    // effect are turned down after it is laid out, so a fight of many skills stays readable, while its own small shapes,
    // its colours and the edge at its true reach stay as they were drawn. An ultimate is never touched.
    // To make them all quieter or louder, change Strength alone; the rest say what each layer keeps at Strength 1.
    static partial class FxTone
    {
        // Off, every effect is as it was drawn (SkillStage --loud, the before of a comparison).
        public static bool On = true;

        // 0 as drawn, 1 the table below, 1.5 (what the samples are at) half as much again.
        public static float Strength = 1.5f;

        // The whole floor sunk in dark or washed in colour; the flash over the whole screen; the view's shaking.
        public const float Floor = 0.4f, Flash = 0.4f, Shake = 0.5f;

        // Soft light and its spikes round a point, and how wide they still are.
        public const float Glow = 0.62f, GlowSize = 0.85f;

        // The wide pieces (waves, columns, a class's own great shapes): over the bodies, where they hide the foes, and
        // lying on the floor.
        public const float Over = 0.72f, Under = 0.75f;

        // How much of the wide pieces is still there as an effect ends: they clear off early, before the next skill's come.
        public const float Linger = 0.5f;

        // Smoke, dust and fields of bits; how many of the bits thrown out one by one are left.
        public const float Scraps = 0.65f, Count = 0.65f;

        // The light thrown on the floor round about.
        public const float Light = 0.6f;

        // A piece narrower than this is the skill itself and stays; from the second on it is turned down in full.
        const float Small = 40, Large = 120;

        // The same for a class's own figures (a wolf's head, a pane of glass, a spire of ice), whose size is their width:
        // they stand far taller and hide more than it says. (A column of light goes by its height for the same reason.)
        const float Slight = 24, Grown = 72;

        static readonly HashSet<string> Ultimates = Spared();

        // Whether an ordinary skill is being laid out just now: the helpers that throw bits ask (Few).
        static bool _quiet;

        static HashSet<string> Spared()
        {
            // The two at the end of a class's list (a check holds it to the sheet, SkillStage --check).
            var last = new HashSet<string>();
            foreach (var (_, skills) in HeroArt.OwnSkillLists)
                for (int i = Math.Max(0, skills.Length - 2); i < skills.Length; i++) last.Add(skills[i]);
            return last;
        }

        public static bool Turns(string skill) => On && skill != null && !Ultimates.Contains(skill);

        // What is kept of the shaking a kind of skill has besides its effect's own.
        public static float Jolt(string skill) => Turns(skill) ? Keep(Shake) : 1;

        // What is kept of something whose share at Strength 1 is given.
        public static float Keep(float share) => Math.Clamp(1 - (1 - share) * Strength, 0.1f, 1);

        // Tells the helpers whose effect comes now; gives back what it was, for End.
        internal static bool Begin(string skill)
        {
            bool was = _quiet;
            _quiet = Turns(skill);
            return was;
        }

        // How many bits to throw of so many. A handful is the skill's own shape and stays.
        internal static int Few(int count) => !_quiet || count <= 4 ? count : Math.Max(4, (int)Math.Round(count * Keep(Count)));

        // Turns down the pieces laid out since the given one; done is how far through its life the effect is.
        internal static void End(bool was, List<FxStamp> o, int from, float done)
        {
            bool quiet = _quiet;
            _quiet = was;
            if (!quiet) return;
            float left = 1 - (1 - Keep(Linger)) * Math.Clamp((done - 0.3f) / 0.5f, 0, 1);
            for (int i = from; i < o.Count; i++)
            {
                var stamp = o[i];
                // By how wide it is, so a growing piece is turned down little by little and never jumps.
                float wide = stamp.Shape >= FxShape.OfWarrior && stamp.Shape <= FxShape.OfChronomancer ? Math.Clamp((stamp.Size - Slight) / (Grown - Slight), 0, 1)
                    : Math.Clamp(((stamp.Shape == FxShape.Pillar ? (stamp.Frame & 63) * 8 : stamp.Size) - Small) / (Large - Small), 0, 1);
                switch (stamp.Shape)
                {
                    case FxShape.Veil: stamp.Alpha *= Keep(stamp.Ground ? Floor : Flash); break;
                    case FxShape.Shake: stamp.Alpha *= Keep(Shake); break;
                    case FxShape.Light: stamp.Alpha *= Keep(Light); break;
                    case FxShape.Halo:
                    case FxShape.Rays:
                    case FxShape.Glow:
                        stamp.Alpha *= Part(Keep(Glow) * left, wide);
                        if (stamp.Shape != FxShape.Glow && wide > 0) stamp.Size = SkillFxArt.Wide(stamp.Size * Part(Keep(GlowSize), wide));
                        break;
                    case FxShape.Billow:
                    case FxShape.Field:
                    case FxShape.Pall:
                    case FxShape.Plume:
                    case FxShape.Smoke:
                    case FxShape.Swarm:
                        stamp.Alpha *= Keep(Scraps) * left;
                        break;
                    // The edge at the reach says how far the skill hurts.
                    case FxShape.Edge:
                    case FxShape.Broken:
                    case FxShape.Dashes:
                    case FxShape.StripDashes:
                    case FxShape.Reticle:
                    case FxShape.Ghost:
                        break;
                    default: stamp.Alpha *= Part(Keep(stamp.Ground ? Under : Over) * left, wide); break;
                }
                if (stamp.Shape == FxShape.OfCryomancer) CryomancerFigure(ref stamp, wide);
                o[i] = stamp;
            }
        }

        // What the cryomancer's ice does besides (SkillFx.Tone.Cryomancer.cs, only where its new effects are).
        static partial void CryomancerFigure(ref FxStamp stamp, float wide);

        static float Part(float share, float wide) => 1 - (1 - share) * wide;
    }
}
