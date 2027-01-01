using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Each class's own motions (Docs/PlayerMotion.md): a clip for every skill, and for how the class stands, walks and
    // so on while nothing is going on. A class writes them in a file of its own (HeroArt.Skills.<Class>.cs) by filling
    // in its three partial methods below; what it does not fill in keeps the shared motions (Cast, Thrust, Spread), so
    // classes can be worked on side by side without touching one file.
    static partial class HeroArt
    {
        // The classes in the sheet's order and their skills (classes.csv, skills.csv; a test holds them to the sheets).
        // The order numbers the moves: a class has a block of BlockSize from FirstOwn on, its skills first.
        static readonly (string Class, string[] Skills)[] OwnSkills =
        {
            ("warrior", new[] { "shield_bash", "block_stance", "taunt", "charge", "guardian_oath", "whirlwind", "counter_strike", "iron_skin", "shield_throw", "war_cry", "ground_slam", "bulwark", "judgement_sword" }),
            ("fire_mage", new[] { "fireball", "flame_brand", "fire_ring", "burning_ground", "ignite", "meteor", "flame_burst", "flame_shield", "fire_pillar", "combustion", "inferno", "meteor_shower", "phoenix_descent" }),
            ("archer", new[] { "volley", "hunters_mark", "gale_step", "power_shot", "chase_arrows", "eagle_eye", "explosive_arrow", "piercing_arrow", "hunting_hawk", "running_shot", "arrow_rain", "arrow_storm", "sky_piercer" }),
            ("priest", new[] { "holy_bolt", "heal", "blessing", "holy_shield", "purify", "holy_spring", "holy_nova", "guardian_angel", "faith_aura", "light_chain", "great_heal", "resurrection", "heavens_grace" }),
            ("summoner", new[] { "spirits", "spirit_pact", "life_spring", "beast_call", "spirit_horde", "spirit_blast", "phantom_call", "swap", "guardian", "wild", "command", "phantom_king", "spirit_legion" }),
            ("storm_caller", new[] { "chain_lightning", "static_charge", "lightning_leap", "thunderclap", "overload", "ball_lightning", "storm_mantle", "current_chain", "lightning_rod", "static_field", "thunderfall", "thunder_god", "thunder_storm" }),
            ("cryomancer", new[] { "ice_bolt", "rime_ring", "ice_armor", "ice_field", "deep_freeze", "frost_spear", "shatter", "ice_wall", "frost_spirit", "chill_aura", "snowstorm", "absolute_zero", "glacier" }),
            ("berserker", new[] { "blood_slash", "berserk_cry", "leap_strike", "bloodthirst", "berserk_whirl", "ignore_pain", "crush", "frenzy", "chain_pull", "last_stand", "slaughter", "blood_frenzy", "ground_rift" }),
            ("rogue", new[] { "vital_stab", "stealth", "poison_coat", "shadow_step", "smoke_bomb", "fan_of_knives", "rend", "shadow_clone", "assassinate", "evasion_mastery", "death_mark", "shadow_execution", "smoke_storm" }),
            ("samurai", new[] { "iaido", "sheathe", "waning_moon", "retreat_slash", "foresight", "gale_slash", "blossom_cut", "still_water", "flying_swallow", "triple_draw", "no_mind", "issen", "senbonzakura" }),
            ("necromancer", new[] { "soul_bolt", "soul_drink", "raise_skeleton", "bone_prison", "curse", "corpse_explosion", "bone_armor", "life_drain", "skeleton_mage", "plague", "lord_of_dead", "army_of_dead", "soul_harvest" }),
            ("druid", new[] { "thorn_vine", "wolf_form", "bear_form", "regrowth_rain", "claw", "maul", "entangling_roots", "pack_howl", "pack_hunt", "thick_hide", "nature_wrath", "ancient_treant", "dragon_awakening" }),
            ("monk", new[] { "flurry_fist", "deflect", "beckon", "afterimage_step", "redirect", "iron_mountain", "whirlwind_kick", "collapse_fist", "ki_wave", "flow_stance", "ki_burst", "hundred_fists", "shadowless_step" }),
            ("warden", new[] { "ward_bolt", "protect_sign", "raise_barrier", "recall_wards", "reflect_veil", "seal_circle", "drawing_ward", "resonance", "ward_burst", "dual_ward", "guardian_circle", "sanctuary", "net_of_heaven" }),
            ("bard", new[] { "sound_note", "war_song", "guard_song", "discord", "lullaby", "gale_song", "encore", "echo", "ballad", "harmony", "calm_song", "grand_chorus", "requiem" }),
            ("chronomancer", new[] { "time_bolt", "haste", "rewind", "slow_field", "afterimage", "stasis", "time_leap", "premonition", "aging", "hourglass", "haste_field", "time_stop", "regression" }),
            ("gunner", new[] { "quick_shot", "recoil_leap", "buckshot", "instant_reload", "cover", "snipe", "flash_round", "powder_keg", "gun_instinct", "rapid_stance", "ricochet", "barrage", "decisive_shot" }),
            ("hunter", new[] { "snare", "bear_trap", "hunters_shot", "net_throw", "thorn_fence", "decoy", "hunter_roll", "blast_trap", "trapper", "hunting_instinct", "trap_volley", "hunting_field", "drive_hunt" }),
            ("artillery", new[] { "gun_turret", "shell_shot", "mortar_turret", "move_turrets", "scatter_turret", "focus_fire", "ammo_crate", "bunker_field", "gunnery", "detonate", "fire_mission", "siege_cannon", "battery" }),
            ("alchemist", new[] { "acid_flask", "healing_flask", "power_flask", "blast_vial", "haste_flask", "guard_flask", "spill_step", "first_aid", "concentration", "catalyst", "bouncing_vial", "sages_elixir", "grand_transmutation" }),
        };

        // What a class has besides its skills. Only while it is at ease (the last blow a while ago), except Ease, which
        // leads there from the shared stance with the weapon in hand.
        public const string OwnStand = "stand", OwnWalk = "walk", OwnEase = "ease", OwnHurt = "hurt", OwnRoll = "roll";
        // And striking back out of a skill that waits to be struck at (AnswerOf), when the blow comes.
        public const string OwnAnswer = "answer";
        // And the shot itself of a skill that takes aim first, the lighter and the heavier (the gunner's 저격, 결정적 한 발).
        public const string OwnLoose = "loose", OwnLooseBig = "loose_big";
        // And coming round to face another way while at ease, by which way it goes (TurnClip).
        public const string OwnTurnLeft = "turn_left", OwnTurnRight = "turn_right";
        public static readonly string[] OwnManners = { OwnStand, OwnWalk, OwnEase, OwnHurt, OwnRoll, OwnAnswer, OwnLoose, OwnLooseBig, OwnTurnLeft, OwnTurnRight };
        static readonly string[] Waiting = { "foresight", "deflect", "redirect" };

        // The motion the caster answers with when a skill they were waiting in goes off; HeroMove.Stand for any other.
        public static HeroMove AnswerOf(string classId, string skill, HeroStyle style) =>
            Array.IndexOf(Waiting, skill) >= 0 ? OwnMove(classId, OwnAnswer, style) : HeroMove.Stand;

        const int FirstOwn = 32, BlockSize = 32, FirstManner = 20;

        static readonly Dictionary<string, HeroMove> OwnMoves = NumberMoves();
        static readonly Dictionary<string, string> ClassesOfSkills = MapClasses();

        static Dictionary<string, HeroMove> NumberMoves()
        {
            var moves = new Dictionary<string, HeroMove>();
            for (int c = 0; c < OwnSkills.Length; c++)
            {
                int block = FirstOwn + c * BlockSize;
                for (int i = 0; i < OwnSkills[c].Skills.Length; i++) moves[OwnSkills[c].Class + "/" + OwnSkills[c].Skills[i]] = (HeroMove)(block + i);
                for (int i = 0; i < OwnManners.Length; i++) moves[OwnSkills[c].Class + "/" + OwnManners[i]] = (HeroMove)(block + FirstManner + i);
            }
            return moves;
        }

        static Dictionary<string, string> MapClasses()
        {
            var classes = new Dictionary<string, string>();
            foreach (var (owner, skills) in OwnSkills)
                foreach (string skill in skills) classes[skill] = owner;
            return classes;
        }

        public static bool IsOwn(HeroMove move) => (int)move >= FirstOwn;

        // Whose skill it is; null for one that is no class's.
        public static string ClassOfSkill(string skill) => skill != null && ClassesOfSkills.TryGetValue(skill, out string owner) ? owner : null;

        public static string ClassOf(HeroMove move) => IsOwn(move) ? OwnSkills[((int)move - FirstOwn) / BlockSize].Class : null;

        // Every class id and skill id as numbered here, for the test against the sheets.
        public static IReadOnlyList<(string Class, string[] Skills)> OwnSkillLists => OwnSkills;

        // A class's own motion for a skill (or one of its manners) with what they hold; HeroMove.Stand when it has none.
        public static HeroMove OwnMove(string classId, string what, HeroStyle style) =>
            classId != null && OwnMoves.TryGetValue(classId + "/" + what, out var move) && ClipOf(move, style) != null ? move : HeroMove.Stand;

        // Ends at ease (the sword back in its scabbard), so the class's own stance follows and not the shared one.
        public static bool EndsAtEase(HeroMove move, HeroStyle style) => IsOwn(move) && ClipOf(move, style) is Clip clip && clip.AtEase;

        // Whether the motion is made for what is in hand: a class's own is only for the weapons its class carries, and what
        // is in hand can change in the middle of one.
        public static bool Has(HeroMove move, HeroStyle style) => ClipOf(move, style) != null;

        static Clip MakeOwn(HeroMove move, HeroStyle style, Pose rest)
        {
            int block = ((int)move - FirstOwn) / BlockSize, at = ((int)move - FirstOwn) % BlockSize;
            var (owner, skills) = OwnSkills[block];
            string what = at >= FirstManner ? OwnManners[at - FirstManner] : skills[at];
            Clip clip = null;
            switch (owner)
            {
                case "warrior": WarriorClip(what, style, rest, ref clip); break;
                case "fire_mage": FireMageClip(what, style, rest, ref clip); break;
                case "archer": ArcherClip(what, style, rest, ref clip); break;
                case "priest": PriestClip(what, style, rest, ref clip); break;
                case "summoner": SummonerClip(what, style, rest, ref clip); break;
                case "storm_caller": StormCallerClip(what, style, rest, ref clip); break;
                case "cryomancer": CryomancerClip(what, style, rest, ref clip); break;
                case "berserker": BerserkerClip(what, style, rest, ref clip); break;
                case "rogue": RogueClip(what, style, rest, ref clip); break;
                case "samurai": SamuraiClip(what, style, rest, ref clip); break;
                case "necromancer": NecromancerClip(what, style, rest, ref clip); break;
                case "druid": DruidClip(what, style, rest, ref clip); break;
                case "monk": MonkClip(what, style, rest, ref clip); break;
                case "warden": WardenClip(what, style, rest, ref clip); break;
                case "bard": BardClip(what, style, rest, ref clip); break;
                case "chronomancer": ChronomancerClip(what, style, rest, ref clip); break;
                case "gunner": GunnerClip(what, style, rest, ref clip); break;
                case "hunter": HunterClip(what, style, rest, ref clip); break;
                case "alchemist": AlchemistClip(what, style, rest, ref clip); break;
                case "artillery": ArtilleryClip(what, style, rest, ref clip); break;
            }
            return clip;
        }

        // What a class wears besides its clothes (a scabbard at the hip): layers added to the figure's, drawn before the
        // body or after it by how far from the viewer they are. The gear says whose it is (HeroGear.Class).
        static void Wear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            // A shield worn shows on whoever wears it: a knight picked second is drawn as the first class.
            if (gear.Shield != null && gear.Class != "warrior") WarriorWear(gear, rig, pose, layers);
            switch (gear.Class)
            {
                case "warrior": WarriorWear(gear, rig, pose, layers); break;
                case "fire_mage": FireMageWear(gear, rig, pose, layers); break;
                case "archer": ArcherWear(gear, rig, pose, layers); break;
                case "priest": PriestWear(gear, rig, pose, layers); break;
                case "summoner": SummonerWear(gear, rig, pose, layers); break;
                case "storm_caller": StormCallerWear(gear, rig, pose, layers); break;
                case "cryomancer": CryomancerWear(gear, rig, pose, layers); break;
                case "berserker": BerserkerWear(gear, rig, pose, layers); break;
                case "rogue": RogueWear(gear, rig, pose, layers); break;
                case "samurai": SamuraiWear(gear, rig, pose, layers); break;
                case "necromancer": NecromancerWear(gear, rig, pose, layers); break;
                case "druid": DruidWear(gear, rig, pose, layers); break;
                case "monk": MonkWear(gear, rig, pose, layers); break;
                case "warden": WardenWear(gear, rig, pose, layers); break;
                case "bard": BardWear(gear, rig, pose, layers); break;
                case "chronomancer": ChronomancerWear(gear, rig, pose, layers); break;
                case "gunner": GunnerWear(gear, rig, pose, layers); break;
                case "hunter": HunterWear(gear, rig, pose, layers); break;
                case "alchemist": AlchemistWear(gear, rig, pose, layers); break;
                case "artillery": ArtilleryWear(gear, rig, pose, layers); break;
            }
        }

        // Whether a class wears anything, worked out once by asking it: only then does its gear have a key of its own.
        static readonly Dictionary<string, bool> Wearers = new Dictionary<string, bool>();

        public static bool Wears(string classId)
        {
            if (string.IsNullOrEmpty(classId)) return false;
            if (Wearers.TryGetValue(classId, out bool wears)) return wears;
            var layers = new List<(float, int, PixelImage)>();
            var gear = new HeroGear(HeroGear.Plain(HeroWeapon.Sword), classId);
            Wear(gear, Solve(Look.Side, RestOf(HeroWeapon.Sword), HeroWeapon.Sword), RestOf(HeroWeapon.Sword), layers);
            return Wearers[classId] = layers.Count > 0;
        }

        // ---- Coming round to face another way ----

        delegate void TurnTouch(ref Pose p, int way, float left);

        // Already drawn the new way, so it begins with the body still turned back to the old one and is over in a step: the
        // head first, one foot kept and the hips brought round over it, the other set down where they end. way is 1 for the
        // body coming round from its left and -1 from its right; carry says what the hands do with what they hold, left going
        // from 1 to nothing.
        static Clip TurnClip(Pose ease, int way, TurnTouch carry)
        {
            Pose At(float left, float lift, float drop) => With(ease, (ref Pose p) =>
            {
                p.Pivot = 40 * way * left;
                p.Head = -30 * way * left;
                p.Drop += drop;
                p.Lean += 0.5f * left;
                if (way > 0) { p.FootL.U = lift; p.FootL.F += 1.2f * left; p.FootR.S += 0.5f; }
                else { p.FootR.U = lift; p.FootR.F += 1.2f * left; p.FootL.S -= 0.5f; }
                carry(ref p, way, left);
            });
            var clip = Build(At(1, 1, 0.8f),
                St(0.05f, At(0.55f, 1.6f, 1.2f), Ease.Even, Beat.Step, least: 2),
                St(0.05f, At(0.15f, 0, 1.9f), Ease.Out, Beat.Step, least: 2),
                St(0.05f, ease, Ease.Out, least: 2));
            clip.AtEase = true;
            return clip;
        }

        // ---- A skill's motion while they walk ----

        // A frame's number says more than which frame: from WalkingFrom on, the legs go on walking under it (the
        // eight steps of Walk), and from SettledFrom on, the rest of the body is that many of SettleSteps on the way to the
        // walk's own pose. Without it the body jumped from the end of a blow straight into a step.
        const int WalkingFrom = 256, SettledFrom = WalkingFrom * 16;
        public const int SettleSteps = 3;
        public const float SettleSeconds = 0.04f;
        // The most a frame's number can be, for packing it.
        public const int FrameNumbers = SettledFrom * 4;

        public static int Blended(int frame, int walk, int settled) => frame + WalkingFrom * (walk % WalkFrames + 1) + SettledFrom * Math.Max(0, Math.Min(SettleSteps, settled));

        static Pose Blend(HeroMove move, HeroStyle style, int number)
        {
            var clip = ClipOf(move, style);
            var pose = clip.Frames[Math.Max(0, Math.Min(clip.Frames.Length - 1, number % WalkingFrom))];
            int walk = number / WalkingFrom % 16 - 1, settled = number / SettledFrom;
            if (walk < 0) return pose;
            var steps = clip.AtEase && OwnMove(ClassOf(move), OwnWalk, style) is var own && own != HeroMove.Stand ? ClipOf(own, style) : style == HeroStyle.Gun || style == HeroStyle.Cannon ? ClipOf(HeroMove.Walk, style) : ClipOf(HeroMove.Walk, FamilyOf(style));
            var step = steps.Frames[walk % steps.Frames.Length];
            // The nearest way round for whatever was turned, so a full turn does not unwind.
            step.Pivot = pose.Pivot + Nearest(step.Pivot - pose.Pivot);
            step.Yaw = pose.Yaw + Nearest(step.Yaw - pose.Yaw);
            float u = settled / (float)(SettleSteps + 1);
            var mixed = Lerp(pose, step, u * u * (3 - 2 * u));
            mixed.FootR = step.FootR;
            mixed.FootL = step.FootL;
            mixed.Drop *= 0.6f;
            return mixed;
        }

        static float Nearest(float degrees) => degrees - 360 * MathF.Round(degrees / 360);

        // ---- What each class fills in (HeroArt.Skills.<Class>.cs) ----

        static partial void WarriorClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void FireMageClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void ArcherClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void PriestClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void SummonerClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void StormCallerClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void CryomancerClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void BerserkerClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void RogueClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void SamuraiClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void NecromancerClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void DruidClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void MonkClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void WardenClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void BardClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void ChronomancerClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void GunnerClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void HunterClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void AlchemistClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void ArtilleryClip(string what, HeroStyle style, Pose rest, ref Clip clip);
        static partial void WarriorWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void FireMageWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void ArcherWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void PriestWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void SummonerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void StormCallerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void CryomancerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void BerserkerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void RogueWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void SamuraiWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void NecromancerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void DruidWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void MonkWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void WardenWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void BardWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void ChronomancerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void GunnerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void HunterWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void AlchemistWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
        static partial void ArtilleryWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers);
    }
}
