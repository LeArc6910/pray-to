using System.Collections.Generic;

namespace Game.Client
{
    // Each class's reworked effects (Docs/PlayerMotion.md), in a file of its own (SkillFx.New.<Class>.cs): it fills in
    // its partial method below, setting life to how long the effect takes in all, or leaves life alone for a program it does
    // not draw (a passive's cue is in SkillFx.Cues.cs; else nothing is drawn). A Loop or a Shot sets life to anything not
    // negative.
    static partial class SkillFx
    {
        // Below nought: this class draws nothing of its own for it.
        static float New(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float life = -1;
            switch (HeroArt.ClassOfSkill(skill))
            {
                case "warrior": WarriorNew(program, skill, c, t, o, ref life); break;
                case "fire_mage": FireMageNew(program, skill, c, t, o, ref life); break;
                case "archer": ArcherNew(program, skill, c, t, o, ref life); break;
                case "priest": PriestNew(program, skill, c, t, o, ref life); break;
                case "summoner": SummonerNew(program, skill, c, t, o, ref life); break;
                case "storm_caller": StormCallerNew(program, skill, c, t, o, ref life); break;
                case "cryomancer": CryomancerNew(program, skill, c, t, o, ref life); break;
                case "berserker": BerserkerNew(program, skill, c, t, o, ref life); break;
                case "rogue": RogueNew(program, skill, c, t, o, ref life); break;
                case "samurai": SamuraiNew(program, skill, c, t, o, ref life); break;
                case "necromancer": NecromancerNew(program, skill, c, t, o, ref life); break;
                case "druid": DruidNew(program, skill, c, t, o, ref life); break;
                case "monk": MonkNew(program, skill, c, t, o, ref life); break;
                case "warden": WardenNew(program, skill, c, t, o, ref life); break;
                case "bard": BardNew(program, skill, c, t, o, ref life); break;
                case "chronomancer": ChronomancerNew(program, skill, c, t, o, ref life); break;
                case "gunner": GunnerNew(program, skill, c, t, o, ref life); break;
                case "hunter": HunterNew(program, skill, c, t, o, ref life); break;
                case "alchemist": AlchemistNew(program, skill, c, t, o, ref life); break;
                case "artillery": ArtilleryNew(program, skill, c, t, o, ref life); break;
            }
            return life;
        }

        // How long a class's own effect takes; below nought for a program it draws nothing for (the check, SkillStage --check).
        public static float NewLife(FxProgram program, string skill, in FxContext c) => New(program, skill, c, 0.01f, new List<FxStamp>());

        static readonly Dictionary<string, bool> NewLoops = new Dictionary<string, bool>();

        // Whether a skill shows something while it runs (a buff, a stance), worked out once by asking for a moment of it.
        public static bool HasLoop(string skill)
        {
            if (skill == null) return false;
            if (!NewLoops.TryGetValue(skill, out bool has)) NewLoops[skill] = has = New(FxProgram.Loop, skill, new FxContext { Radius = 24, Main = FxRamp.Steel }, 0.5f, new List<FxStamp>()) >= 0;
            return has;
        }

        static partial void WarriorNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void FireMageNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void ArcherNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void PriestNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void SummonerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void StormCallerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void CryomancerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void BerserkerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void RogueNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void SamuraiNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void NecromancerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void DruidNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void MonkNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void WardenNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void BardNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void ChronomancerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void GunnerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void HunterNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void AlchemistNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
        static partial void ArtilleryNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life);
    }
}
