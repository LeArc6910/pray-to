using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public enum SkillKind : byte
    {
        // Hits everything around the player.
        Nova,
        // Flies where the player aims and bursts on the first enemy or wall.
        Projectile,
        // Puts modifiers and tags on the player for a while.
        Buff,
        // Calls spirits that fight beside the player for a while (Minion).
        Summon,
        // Rushes the player the way they face, striking what lies along the way (none when damage is 0).
        Dash,
        // Gives back that percent of the player's most health.
        Heal,
        // Sets the ground burning where the player aims, up to its range (W1, 불타는 땅·불기둥·유성우): every half
        // second for its duration it strikes everything within its radius, its damage (the whole of it) shared out over
        // those strikes. With an area, each strike falls on a spot of its own somewhere within the area.
        Zone,
        // Always on once learned and takes no slot (W1 버서커 광폭화·학살): its rule works from World.Berserker.
        Passive,
    }

    // What a skill does past its kind (skills.csv rule, W1): called by name, as gear effects are.
    public static class SkillRuleNames
    {
        // Sets off every burn stack around (its radius) and clears them: the damage a stack, five stacks the whole.
        public const string Ignite = "ignite";
        // Strikes the nearest enemy where the player aims and passes its burn stacks to every enemy within the radius.
        public const string Combust = "combust";
        // A zone that rises after a moment and strikes hardest first (불기둥).
        public const string Pillar = "pillar";
        // A buff that lessens blows taken, sets stacks on whoever strikes and burns what stands close (화염 방패).
        public const string FlameShield = "flame_shield";
        // A zone that is a firebird out along the aim and back, its path burning after it (불사조 강림).
        public const string Phoenix = "phoenix";

        // Freezes every monster with frost stacks around (its radius) at once, longer the more stacks (동결).
        public const string Freeze = "freeze";
        // Shatters every frozen monster around, bursting on those near each (서리 폭발).
        public const string Shatter = "shatter";
        // A buff that strikes and frosts the monsters around its caster every second while on (한기).
        public const string ChillAura = "chill_aura";
        // A wall of ice across the way ahead for its duration (얼음벽).
        public const string IceWall = "ice_wall";
        // Freezes every monster around for its duration after the hit (절대영도).
        public const string DeepCold = "deep_cold";
        // A half ring of ice in front traps the monsters within its radius, then breaks on them for its damage after its
        // duration (빙하; bosses are only walled).
        public const string Glacier = "glacier";

        // The electromancer's (Docs/ClassW1/electromancer.md, World.Electromancy.cs).
        // A dash that is a leap: straight to the end of its range, striking around where it left and where it lands (번개 도약).
        public const string Blink = "blink";
        // Bursts every shocked or paralysed monster around (its radius), striking those near each (과부하).
        public const string Overload = "overload";
        // A slow projectile that strikes around it every OrbBeat as it goes and bursts at its end (번개 구).
        public const string Orb = "orb";
        // Chains the monster nearest the aim and those within its radius of it, paralysing them its duration (전류 사슬).
        public const string ChainBind = "chain_bind";
        // A rod where the player aims: once a second a bolt on a monster within its radius, two while one is shocked (피뢰침).
        public const string Rod = "rod";
        // A buff: while on, monsters around its caster struck by anyone are shocked and may be paralysed (정전기장).
        public const string StaticField = "static_field";
        // Its count of great bolts ThunderfallGap apart, each somewhere within its area of the aim (낙뢰).
        public const string Thunderfall = "thunderfall";
        // The ultimate that is its caster wrapped in lightning: faster, striking around them every ThunderGodBeat (뇌신 강림).
        public const string ThunderGod = "thunder_god";
        // The ultimate that rains a bolt somewhere within its area of the aim every ThunderStormBeat (천둥 폭풍).
        public const string ThunderStorm = "thunder_storm";

        // The summoner's (W1, Docs/ClassW1/summoner.md; World.Summoning.cs). A summon's rule is its branch: spirits (fast
        // and many, six at most), the beast (one in front), the phantom (one, big and strong); the guardian follows an
        // ally; the phantom king (환수왕) and the legion (정령 군세) are the ultimates.
        public const string Spirit = "spirit";
        public const string Beast = "beast";
        public const string Phantom = "phantom";
        public const string Guardian = "guardian";
        public const string PhantomKing = "phantom_king";
        public const string Legion = "legion";
        // Bursts around each summon out (정령 폭발), around its caster with none.
        public const string SpiritBlast = "spirit_blast";
        // Changes places with the summon nearest the aim (자리 바꾸기).
        public const string Swap = "swap";
        // Every summon rushes the monster aimed at and strikes it once (군주의 명령).
        public const string Command = "command";
        // A buff that hurries the summons' blows and steps (야성).
        public const string Wild = "wild";

        // The ranger's (Docs/ClassW1/ranger.md, World.Ranger.cs).
        // Marks the monster nearest the aim with every stack at once (사냥꾼의 표식).
        public const string HuntersMark = "hunters_mark";
        // Arrows that turn after the caster's mark, or the nearest foe with none (추적 화살).
        public const string ChaseArrows = "chase_arrows";
        // An arrow through everything, softer by PierceFalloff each (꿰뚫는 화살).
        public const string Piercing = "piercing";
        // A hawk that strikes every HawkSeconds, going for its owner's marks first (사냥 매).
        public const string Hawk = "hawk";
        // Faster on foot, and basic shots loosed on the move strike harder (달리며 쏘기).
        public const string RunningShot = "running_shot";
        // The ultimate that rains arrows on the aim, twice as hard on marks (화살 폭풍).
        public const string ArrowStorm = "arrow_storm";
        // The ultimate that is one arrow through all, harder for each mark stack (천공의 일시).
        public const string SkyPiercer = "sky_piercer";

        // The priest's (Docs/ClassW1/priest.md, World.Priest.cs), the first skills aimed at allies.
        // A bolt that strikes monsters and mends the allies it passes through (빛의 화살).
        public const string HolyBolt = "holy_bolt";
        // Mends the ally nearest the aim, or its caster with none (치유).
        public const string Mend = "mend";
        // The allies around grow stronger for a while (축복).
        public const string Bless = "bless";
        // A shield of the ally's most health on the ally nearest the aim (보호막).
        public const string HolyWard = "holy_ward";
        // Clears burning, chill, snares and poison from the allies around, keeps them clear a while, and mends (정화).
        public const string Purify = "purify";
        // A spring on the ground that mends the allies in it each second (치유의 샘).
        public const string HolySpring = "holy_spring";
        // Strikes the monsters around and pushes them off; mends the allies around (신성 폭발).
        public const string HolyNova = "holy_nova";
        // The ally nearest the aim does not die to the next deadly blow while it lasts (수호 천사).
        public const string Angel = "angel";
        // Turned on and off: the allies around regain health and mana while it drains its caster's (신앙의 오라).
        public const string FaithAura = "faith_aura";
        // Binds the monster nearest the aim and the nearest ones around it, and strikes them (빛의 사슬).
        public const string LightChain = "light_chain";
        // Mends the whole team in reach, who take less for a while (대치유).
        public const string GreatHeal = "great_heal";
        // The ultimate that raises the fallen and guards the team; alone it fills its caster (부활의 빛).
        public const string Resurrection = "resurrection";
        // The ultimate that is a field of light: allies mend, monsters burn (천상의 은총).
        public const string HeavensGrace = "heavens_grace";

        // Those used again while on to go off (World.UseSkill).
        public static bool IsToggle(string rule) => rule == RapidStance || rule == FaithAura || IsSong(rule);

        // 버서커 (W1, Docs/ClassW1/berserker.md): every skill has a rule, so World.Berserker picks it up by name.
        // Cleaves the arc ahead, leeching more than the class's own (피의 베기).
        public const string BloodSlash = "blood_slash";
        // Attack speed and melee damage up (함성).
        public const string BerserkCry = "berserk_cry";
        // Leaps to where the player aims and lands a blow around (도약 강타).
        public const string LeapStrike = "leap_strike";
        // More leech, health back on each kill (피의 갈증).
        public const string Bloodthirst = "bloodthirst";
        // Spins while walking, striking all around every quarter second (회오리).
        public const string BerserkWhirl = "berserk_whirl";
        // Puts off part of the harm taken, taking it bit by bit (고통 무시).
        public const string IgnorePain = "ignore_pain";
        // Strikes the arc ahead and wears down the struck one's armour (분쇄).
        public const string Crush = "crush";
        // (passive) More damage the less health is left (광폭화).
        public const string BerserkFrenzy = "berserk_frenzy";
        // Drags the first enemy along a line to the player, or the player to a boss (사슬 끌기).
        public const string ChainPull = "chain_pull";
        // Holds on at 1 health once against a deadly blow (최후의 저항).
        public const string LastStand = "last_stand";
        // (passive) Cooldowns and health back on each kill (학살).
        public const string Slaughter = "slaughter";
        // (ultimate) Cannot fall below 1 health, faster and leeching more, skills free of health (피의 광란).
        public const string BloodFrenzy = "blood_frenzy";
        // (ultimate) Splits the ground in a line ahead, which bursts again a moment later (대지 가르기).
        public const string GroundRift = "ground_rift";

        // Knight (기사, World.Knight.cs). Bashes the front and pushes back, a resolve point on a hit (방패 밀치기).
        public const string ShieldBash = "shield_bash";
        // Blocks a share of blows from the front for a moment (막기 자세).
        public const string BlockStance = "block_stance";
        // Monsters and bosses around turn on the knight (도발).
        public const string KnightTaunt = "taunt";
        // Rushes ahead and stuns the first one met (방패 돌진).
        public const string ShieldCharge = "shield_charge";
        // Takes a share of an ally's damage for a while (수호의 맹세).
        public const string GuardianOath = "guardian_oath";
        // Cuts all around (회전베기).
        public const string SpinSlash = "spin_slash";
        // Strikes the front, harder the more armour (반격).
        public const string CounterStrike = "counter_strike";
        // More armour and regeneration for a while (강철 피부).
        public const string IronSkin = "iron_skin";
        // The shield bounces between enemies and comes back (방패 던지기).
        public const string ShieldThrow = "shield_throw";
        // Armour and melee damage for the allies around (결의의 함성).
        public const string RallyingCry = "rallying_cry";
        // A wide slam that stuns, stronger with resolve spent (대지 강타).
        public const string EarthSlam = "earth_slam";
        // (ultimate) Spends all resolve on shields for the team (성벽).
        public const string Bulwark = "bulwark";
        // (ultimate) Spends all resolve on a great sword from the sky (심판의 검).
        public const string JudgementSword = "judgement_sword";

        // Rogue (도적, World.Rogue.cs). Stabs the front, twice as hard from behind (급소 찌르기).
        public const string VitalStab = "vital_stab";
        // Hides a while: monsters lose them, the first blow from hiding lands harder (은신).
        public const string Stealth = "stealth";
        // Blows poison what they strike for a while (독 바르기).
        public const string PoisonCoat = "poison_coat";
        // Steps behind the nearest enemy ahead (그림자 걸음).
        public const string ShadowStep = "shadow_step";
        // A burst of smoke: monsters lose their targets and notice no one a while (연막탄).
        public const string SmokeBomb = "smoke_bomb";
        // Cuts the front and leaves a wound that bleeds and stacks (출혈).
        public const string Rend = "rend";
        // A shadow that draws the monsters around (그림자 분신).
        public const string ShadowClone = "shadow_clone";
        // Only from hiding: a great stab that kills a weakened monster outright (암습).
        public const string Assassinate = "assassinate";
        // (passive) A roll hides a moment (회피 숙련).
        public const string EvasionMastery = "evasion_mastery";
        // One enemy takes more from everyone a while (죽음의 표식).
        public const string DeathMark = "death_mark";
        // (ultimate) Strikes six from behind one after another (그림자 처형).
        public const string ShadowExecution = "shadow_execution";
        // (ultimate) A storm of smoke that hides and cuts (연막 폭풍).
        public const string SmokeStorm = "smoke_storm";

        // Samurai (사무라이, World.Samurai.cs).
        // Draws and cuts a line ahead, harder for the sheath (발도).
        public const string Iaido = "iaido";
        // Sheathes the sword: the sheath fills fast a while (납도 자세).
        public const string Sheathe = "sheathe";
        // Three quick cuts ahead (잔월).
        public const string WaningMoon = "waning_moon";
        // Cuts ahead and steps back (물러나 베기).
        public const string RetreatSlash = "retreat_slash";
        // A moment's parry that answers the blow (간파).
        public const string Foresight = "foresight";
        // Cuts through a line, passing along it (질풍참).
        public const string GaleSlash = "gale_slash";
        // Cuts all round and leaves them bleeding (벚꽃 베기).
        public const string BlossomCut = "blossom_cut";
        // More crits and a faster sheath a while (명경지수).
        public const string StillWater = "still_water";
        // Three draws in a row (삼단 발도).
        public const string TripleDraw = "triple_draw";
        // A while every draw is a full one (무념).
        public const string NoMind = "no_mind";
        // (ultimate) One long line cut very hard (일섬).
        public const string Issen = "issen";
        // (ultimate) Petals that cut all round a while (천본앵).
        public const string Senbonzakura = "senbonzakura";

        // Necromancer (네크로맨서, World.Necromancer.cs).
        // Spends every soul for health and mana (영혼 흡수).
        public const string SoulDrink = "soul_drink";
        // Raises skeletons from corpses, a soul each where there are none (해골 일으키기).
        public const string RaiseSkeleton = "raise_skeleton";
        // Locks the nearest enemy ahead in bone: struck and stunned (뼈 감옥).
        public const string BonePrison = "bone_prison";
        // The enemies around a spot take more from everyone a while (저주).
        public const string Curse = "curse";
        // Bursts the corpses near a spot, or a soul there (시체 폭발).
        public const string CorpseExplosion = "corpse_explosion";
        // A shield that grows with the souls (뼈 갑옷).
        public const string BoneArmor = "bone_armor";
        // Strikes a line ahead and heals by what it took (생명 흡수).
        public const string LifeDrain = "life_drain";
        // Two souls for a skeleton that strikes from afar (해골 마법사).
        public const string SkeletonMage = "skeleton_mage";
        // Strikes around and poisons; the poison spreads (역병).
        public const string Plague = "plague";
        // (passive) More skeletons, stronger summons (망자의 왕).
        public const string LordOfDead = "lord_of_dead";
        // (ultimate) A skeleton from every corpse and soul (망자의 군단).
        public const string ArmyOfDead = "army_of_dead";
        // (ultimate) Strikes all round every half second and heals (영혼 수확).
        public const string SoulHarvest = "soul_harvest";

        // Druid (드루이드, World.Druid.cs).
        // Becomes a wolf, the slots turning to the wolf's skills; again, a person (늑대 변신).
        public const string WolfForm = "wolf_form";
        // Becomes a bear, taunting around (곰 변신).
        public const string BearForm = "bear_form";
        // Health over a while to the druid and allies around (재생의 비).
        public const string RegrowthRain = "regrowth_rain";
        // (wolf) Strikes ahead so many times (할퀴기).
        public const string Claw = "claw";
        // (bear) Strikes around and stuns (내려찍기).
        public const string Maul = "maul";
        // Strikes and holds the enemies around a spot (얽매는 뿌리).
        public const string EntanglingRoots = "entangling_roots";
        // (wolf) Quicker allies around a while (무리의 울음).
        public const string PackHowl = "pack_howl";
        // (bear) Less taken a while (두꺼운 가죽).
        public const string ThickHide = "thick_hide";
        // (ultimate) A treant a while: taunts, takes less, mends allies around (고대 나무 정령).
        public const string AncientTreant = "ancient_treant";
        // (ultimate) A dragon a while: harder blows, fire for its swing (용의 각성).
        public const string DragonAwakening = "dragon_awakening";

        // Monk (무도가, World.Monk.cs, Docs/ClassW2/monk.md).
        // Strikes an arc ahead so many times; ki if any landed (연환권).
        public const string FlurryFist = "flurry_fist";
        // A moment in which blows are evaded for ki (흘려보내기).
        public const string Deflect = "deflect";
        // Taunts around, a second longer for each ki spent (도발의 손짓).
        public const string Beckon = "beckon";
        // Blinks ahead; monsters near the old spot chase an afterimage (잔영 걸음).
        public const string AfterimageStep = "afterimage_step";
        // A moment in which an evaded blow is sent back at another enemy (받아넘기기).
        public const string Redirect = "redirect";
        // Throws the body ahead, striking and pushing along the way (철산고).
        public const string IronMountain = "iron_mountain";
        // Strikes all round (선풍각).
        public const string WhirlwindKick = "whirlwind_kick";
        // Spends ki on one hard blow ahead that stuns (붕권).
        public const string CollapseFist = "collapse_fist";
        // Spends ki on a line ahead (기공파).
        public const string KiWave = "ki_wave";
        // Quicker blows a while; basic hits fill ki (연격 자세).
        public const string FlowStance = "flow_stance";
        // Spends all ki on a blast all round (기 폭발).
        public const string KiBurst = "ki_burst";
        // (ultimate) Many blows ahead over two seconds, unhurt (백열권).
        public const string HundredFists = "hundred_fists";
        // (ultimate) Five seconds of evading, taunting around and answering every blow (무영보).
        public const string ShadowlessStep = "shadowless_step";

        // Warden (결계술사, World.Ward.cs, Docs/ClassW2/warden.md).
        // A bolt that shields the allies where it lands (결계탄).
        public const string WardBolt = "ward_bolt";
        // A sign on an ally that takes their blows first (보호의 인).
        public const string ProtectSign = "protect_sign";
        // A wall monsters and their shots do not pass (방벽 세우기).
        public const string RaiseBarrier = "raise_barrier";
        // Takes the wards back, striking round each (결계 거두기).
        public const string RecallWards = "recall_wards";
        // Turns shots ahead back at their shooters a moment (반사막).
        public const string ReflectVeil = "reflect_veil";
        // A circle that roots monsters stepping in (봉인진).
        public const string SealCircle = "seal_circle";
        // Monsters in the wards come after the warden (끌어들이는 결계).
        public const string DrawingWard = "drawing_ward";
        // Allies in the wards take less a while (공명).
        public const string Resonance = "resonance";
        // Bursts the wards (결계 폭발).
        public const string WardBurst = "ward_burst";
        // (passive) One ward more, tougher (이중 결계).
        public const string DualWard = "dual_ward";
        // A circle that mends allies and slows enemies (수호진).
        public const string GuardianCircle = "guardian_circle";
        // (ultimate) Unhurt a moment, then a ward over all in it (성역).
        public const string Sanctuary = "sanctuary";
        // (ultimate) Gathers, roots and bursts the enemies around (천라지망).
        public const string NetOfHeaven = "net_of_heaven";

        // Bard (음유시인, World.Bard.cs, Docs/ClassW2/bard.md).
        // A note shot (음표) is the usual projectile; these are the rest.
        // Songs, switched on and off: allies around get damage, armor, speed, or mending (전쟁·보호·질풍·고요의 노래).
        public const string WarSong = "war_song";
        public const string GuardSong = "guard_song";
        public const string GaleSong = "gale_song";
        public const string CalmSong = "calm_song";
        // Strikes around and lowers armor a while, bosses' too (불협화음).
        public const string Discord = "discord";
        // Monsters around sleep until struck; bosses slow (자장가).
        public const string Lullaby = "lullaby";
        // The songs on stronger a while, or the last one back on (앙코르).
        public const string Encore = "encore";
        // A blow that jumps from one enemy to the next (메아리).
        public const string Echo = "echo";
        // One ally strikes harder and faster a while (영웅의 발라드).
        public const string Ballad = "ballad";
        // (passive) Two songs at once (화음).
        public const string Harmony = "harmony";
        // (ultimate) The whole team stronger a while (대합창).
        public const string GrandChorus = "grand_chorus";
        // (ultimate) Beats that strike and weaken enemies around and mend allies (진혼곡).
        public const string Requiem = "requiem";

        // Chronomancer (World.Chrono.cs, Docs/ClassW2/chronomancer.md).
        // A shot that slows what it strikes (시간 화살).
        public const string TimeBolt = "time_bolt";
        // One ally's cooldowns shorter (가속).
        public const string Haste = "haste";
        // One ally back to a few seconds ago: health, place, afflictions (되감기).
        public const string Rewind = "rewind";
        // Ground that slows monsters (감속장).
        public const string SlowField = "slow_field";
        // Each blow struck again a while (잔상).
        public const string Afterimage = "afterimage";
        // Monsters around stand still a moment (정지장).
        public const string Stasis = "stasis";
        // A leap ahead and another skill's cooldown shorter (시간 도약).
        public const string TimeLeap = "time_leap";
        // One ally passes through the next blow (예지).
        public const string Premonition = "premonition";
        // One enemy struck and slowed long (노화).
        public const string Aging = "aging";
        // (passive) Sand fills faster and costs less (모래시계).
        public const string Hourglass = "hourglass";
        // Ground that runs allies' cooldowns faster (가속장).
        public const string HasteField = "haste_field";
        // (ultimate) Monsters around stand still a long moment (시간 정지).
        public const string TimeStop = "time_stop";
        // (ultimate) The whole team back to the best of ten seconds ago (회귀).
        public const string Regression = "regression";

        // The gunner's (Docs/ClassW3/gunner.md, World.Gunner.cs): aim, stacked by standing still.
        // Three shots one after another along the facing (속사).
        public const string QuickShot = "quick_shot";
        // A shot ahead that throws its shooter back, keeping the aim (반동 사격).
        public const string RecoilLeap = "recoil_leap";
        // A cone of shot that shoves (산탄).
        public const string Buckshot = "buckshot";
        // The magazine full, two points of aim, the next shots harder (즉시 장전).
        public const string InstantReload = "instant_reload";
        // A barrier that stops shots and monsters; by it the aim fills twice as fast (엄폐물 세우기).
        public const string Cover = "cover";
        // A moment's aim, then a shot through everything, harder for each point of aim (저격).
        public const string Snipe = "snipe";
        // Bursts and stuns monsters; a boss takes more for a while (섬광탄).
        public const string FlashRound = "flash_round";
        // A keg thrown to the aim: blows when its fuse is out, or harder at once when shot (화약통).
        public const string PowderKeg = "powder_keg";
        // (passive) More critical chance and harder criticals at range (직감).
        public const string GunInstinct = "gun_instinct";
        // Turned on and off: slower on foot, faster shots, faster still for each point of aim (연사 자세).
        public const string RapidStance = "rapid_stance";
        // A shot that leaps from foe to foe (도탄).
        public const string Ricochet = "ricochet";
        // (ultimate) Twenty-four shots over four seconds, for as long as its shooter stands (일제 사격).
        public const string Barrage = "barrage";
        // (ultimate) A long aim and one shot through everything (결정적 한 발).
        public const string DecisiveShot = "decisive_shot";

        // The hunter's (Docs/ClassW3/hunter.md, World.Hunter.cs): traps out of a bag that fills by itself.
        // A snare that binds what steps on it (올가미).
        public const string Snare = "snare";
        // Jaws that bite hard and leave a wound (곰덫).
        public const string BearTrap = "bear_trap";
        // Three shots, harder on what is caught (사냥꾼의 사격).
        public const string HuntersShot = "hunters_shot";
        // A net that binds, then slows, those under it (그물 던지기).
        public const string NetThrow = "net_throw";
        // A fence of thorns monsters do not pass and are pricked by (가시 울타리).
        public const string ThornFence = "thorn_fence";
        // A decoy the monsters around go for (미끼).
        public const string Decoy = "decoy";
        // A roll that leaves a snare where it began (덫 놓고 구르기).
        public const string HunterRoll = "hunter_roll";
        // A trap that blows up (폭발 덫).
        public const string BlastTrap = "blast_trap";
        // (passive) Harder traps, a faster bag, the caught take more (덫꾼).
        public const string Trapper = "trapper";
        // Ranged damage and speed for a while (사냥 본능).
        public const string HuntingInstinct = "hunting_instinct";
        // Snares cast in a fan (덫 뿌리기).
        public const string TrapVolley = "trap_volley";
        // (ultimate) A wide field of traps (사냥터).
        public const string HuntingField = "hunting_field";
        // (ultimate) Monsters driven into one great trap that shuts on them (몰이).
        public const string DriveHunt = "drive_hunt";
        // A turret that shoots at the nearest (기본 포탑).
        public const string GunTurret = "gun_turret";
        // A shell that bursts and brings ammunition (포탄 사격).
        public const string ShellShot = "shell_shot";
        // A turret that lobs shells over walls into the thick of them (박격 포탑).
        public const string MortarTurret = "mortar_turret";
        // Every turret flown to the aim (포탑 옮기기).
        public const string MoveTurrets = "move_turrets";
        // A turret that sweeps and shoves what comes near (산탄 포탑).
        public const string ScatterTurret = "scatter_turret";
        // Every turret at one enemy (집중 포화).
        public const string FocusFire = "focus_fire";
        // Ammunition filled at once and a crate that keeps turrets quick (보급 상자).
        public const string AmmoCrate = "ammo_crate";
        // A guarding field round each turret (방호막).
        public const string BunkerField = "bunker_field";
        // (passive) Harder, longer turrets and more ammunition (포병 숙련).
        public const string Gunnery = "gunnery";
        // Every turret blown up (포탑 폭파).
        public const string Detonate = "detonate";
        // Shells called down on a place (포격 요청).
        public const string FireMission = "fire_mission";
        // (ultimate) One great gun (거대 공성포).
        public const string SiegeCannon = "siege_cannon";
        // (ultimate) Four small guns round the caster (포대 전개).
        public const string Battery = "battery";
        // The alchemist's pools (World.Alchemist.cs): acid that eats armor (산성 병),
        public const string AcidFlask = "acid_flask";
        // health a second for allies (회복 병),
        public const string HealingFlask = "healing_flask";
        // damage (힘의 병),
        public const string PowerFlask = "power_flask";
        // speed (신속의 병)
        public const string HasteFlask = "haste_flask";
        // and a shield and less damage taken (수호의 병).
        public const string GuardFlask = "guard_flask";
        // A blast that grows with the pools it touches (폭발 시약).
        public const string BlastVial = "blast_vial";
        // A slide that leaves a small pool of the last flask (병 흘리기).
        public const string SpillStep = "spill_step";
        // A remedy thrown at an ally (응급약).
        public const string FirstAid = "first_aid";
        // (passive) Wider pools that linger longer and mix harder (농축).
        public const string Concentration = "concentration";
        // Every pool longer and boiling over at once (촉매).
        public const string Catalyst = "catalyst";
        // A bottle that goes from body to body (튕기는 약병).
        public const string BouncingVial = "bouncing_vial";
        // (ultimate) Health and every boon for the team (현자의 영약).
        public const string SagesElixir = "sages_elixir";
        // (ultimate) One wide pool of all five (대연성 장판).
        public const string GrandTransmutation = "grand_transmutation";

        public static bool IsSong(string rule) => rule == WarSong || rule == GuardSong || rule == GaleSong || rule == CalmSong;

        static readonly string[] All = { Ignite, Combust, Pillar, FlameShield, Phoenix, Freeze, Shatter, ChillAura, IceWall, DeepCold, Glacier,
            Blink, Overload, Orb, ChainBind, Rod, StaticField, Thunderfall, ThunderGod, ThunderStorm,
            Spirit, Beast, Phantom, Guardian, PhantomKing, Legion, SpiritBlast, Swap, Command, Wild,
            HuntersMark, ChaseArrows, Piercing, Hawk, RunningShot, ArrowStorm, SkyPiercer,
            HolyBolt, Mend, Bless, HolyWard, Purify, HolySpring, HolyNova, Angel, FaithAura, LightChain, GreatHeal, Resurrection, HeavensGrace,
            BloodSlash, BerserkCry, LeapStrike, Bloodthirst, BerserkWhirl, IgnorePain, Crush, BerserkFrenzy, ChainPull, LastStand, Slaughter, BloodFrenzy, GroundRift,
            ShieldBash, BlockStance, KnightTaunt, ShieldCharge, GuardianOath, SpinSlash, CounterStrike, IronSkin, ShieldThrow, RallyingCry, EarthSlam, Bulwark, JudgementSword,
            VitalStab, Stealth, PoisonCoat, ShadowStep, SmokeBomb, Rend, ShadowClone, Assassinate, EvasionMastery, DeathMark, ShadowExecution, SmokeStorm,
            Iaido, Sheathe, WaningMoon, RetreatSlash, Foresight, GaleSlash, BlossomCut, StillWater, TripleDraw, NoMind, Issen, Senbonzakura,
            SoulDrink, RaiseSkeleton, BonePrison, Curse, CorpseExplosion, BoneArmor, LifeDrain, SkeletonMage, Plague, LordOfDead, ArmyOfDead, SoulHarvest,
            WolfForm, BearForm, RegrowthRain, Claw, Maul, EntanglingRoots, PackHowl, ThickHide, AncientTreant, DragonAwakening,
            FlurryFist, Deflect, Beckon, AfterimageStep, Redirect, IronMountain, WhirlwindKick, CollapseFist, KiWave, FlowStance, KiBurst, HundredFists, ShadowlessStep,
            WardBolt, ProtectSign, RaiseBarrier, RecallWards, ReflectVeil, SealCircle, DrawingWard, Resonance, WardBurst, DualWard, GuardianCircle, Sanctuary, NetOfHeaven,
            WarSong, GuardSong, GaleSong, CalmSong, Discord, Lullaby, Encore, Echo, Ballad, Harmony, GrandChorus, Requiem,
            TimeBolt, Haste, Rewind, SlowField, Afterimage, Stasis, TimeLeap, Premonition, Aging, Hourglass, HasteField, TimeStop, Regression,
            QuickShot, RecoilLeap, Buckshot, InstantReload, Cover, Snipe, FlashRound, PowderKeg, GunInstinct, RapidStance, Ricochet, Barrage, DecisiveShot,
            Snare, BearTrap, HuntersShot, NetThrow, ThornFence, Decoy, HunterRoll, BlastTrap, Trapper, HuntingInstinct, TrapVolley, HuntingField, DriveHunt,
            GunTurret, ShellShot, MortarTurret, MoveTurrets, ScatterTurret, FocusFire, AmmoCrate, BunkerField, Gunnery, Detonate, FireMission, SiegeCannon, Battery,
            AcidFlask, HealingFlask, PowerFlask, HasteFlask, GuardFlask, BlastVial, SpillStep, FirstAid, Concentration, Catalyst, BouncingVial, SagesElixir, GrandTransmutation };

        // The gunner's and the hunter's novas, which take only what their rules read (World.Gunner.cs, World.Hunter.cs).
        public static bool IsGunnerNova(string rule) => rule == Buckshot || rule == InstantReload || rule == Cover || rule == PowderKeg;
        public static bool IsHunterNova(string rule) => rule == Snare || rule == BearTrap || rule == ThornFence || rule == Decoy || rule == BlastTrap
            || rule == TrapVolley || rule == HuntingField || rule == DriveHunt;

        // The artillerist's and the alchemist's (World.Artillery.cs, World.Alchemist.cs).
        public static bool IsArtilleryNova(string rule) => rule == GunTurret || rule == MortarTurret || rule == MoveTurrets || rule == ScatterTurret || rule == FocusFire
            || rule == AmmoCrate || rule == BunkerField || rule == Detonate || rule == FireMission || rule == SiegeCannon || rule == Battery;
        public static bool IsAlchemistNova(string rule) => rule == AcidFlask || rule == HealingFlask || rule == PowerFlask || rule == HasteFlask || rule == GuardFlask
            || rule == BlastVial || rule == FirstAid || rule == Catalyst || rule == BouncingVial || rule == SagesElixir || rule == GrandTransmutation;

        // The warden's novas, which take only what their rules read (World.Ward.cs).
        public static bool IsWardNova(string rule) => rule == ProtectSign || rule == RaiseBarrier || rule == RecallWards || rule == ReflectVeil
            || rule == SealCircle || rule == DrawingWard || rule == Resonance || rule == WardBurst || rule == GuardianCircle || rule == Sanctuary || rule == NetOfHeaven;

        public static bool Known(string rule) => string.IsNullOrEmpty(rule) || Array.IndexOf(All, rule) >= 0;

        public static string List => string.Join(", ", All);

        // The kind of skill each rule is for.
        public static SkillKind KindOf(string rule) => rule switch
        {
            Pillar => SkillKind.Zone,
            Phoenix => SkillKind.Zone,
            FlameShield => SkillKind.Buff,
            ChillAura => SkillKind.Buff,
            Blink => SkillKind.Dash,
            Orb => SkillKind.Projectile,
            Rod => SkillKind.Zone,
            Thunderfall => SkillKind.Zone,
            ThunderGod => SkillKind.Zone,
            ThunderStorm => SkillKind.Zone,
            StaticField => SkillKind.Buff,
            Wild => SkillKind.Buff,
            Spirit => SkillKind.Summon,
            Beast => SkillKind.Summon,
            Phantom => SkillKind.Summon,
            Guardian => SkillKind.Summon,
            PhantomKing => SkillKind.Summon,
            Legion => SkillKind.Summon,
            Piercing => SkillKind.Projectile,
            SkyPiercer => SkillKind.Projectile,
            Hawk => SkillKind.Summon,
            ChaseArrows => SkillKind.Projectile,
            RunningShot => SkillKind.Buff,
            ArrowStorm => SkillKind.Zone,
            HolyBolt => SkillKind.Projectile,
            Mend => SkillKind.Heal,
            Bless => SkillKind.Buff,
            HolyWard => SkillKind.Buff,
            Purify => SkillKind.Buff,
            HolySpring => SkillKind.Zone,
            Angel => SkillKind.Buff,
            FaithAura => SkillKind.Buff,
            GreatHeal => SkillKind.Heal,
            Resurrection => SkillKind.Heal,
            HeavensGrace => SkillKind.Zone,
            BerserkCry => SkillKind.Buff,
            Bloodthirst => SkillKind.Buff,
            BerserkWhirl => SkillKind.Buff,
            IgnorePain => SkillKind.Buff,
            LastStand => SkillKind.Buff,
            BerserkFrenzy => SkillKind.Passive,
            Slaughter => SkillKind.Passive,
            BlockStance => SkillKind.Buff,
            ShieldCharge => SkillKind.Dash,
            GuardianOath => SkillKind.Buff,
            IronSkin => SkillKind.Buff,
            RallyingCry => SkillKind.Buff,
            Stealth => SkillKind.Buff,
            PoisonCoat => SkillKind.Buff,
            ShadowStep => SkillKind.Dash,
            ShadowClone => SkillKind.Summon,
            EvasionMastery => SkillKind.Passive,
            Sheathe => SkillKind.Buff,
            SoulDrink => SkillKind.Heal,
            WolfForm => SkillKind.Buff,
            BearForm => SkillKind.Buff,
            RegrowthRain => SkillKind.Heal,
            PackHowl => SkillKind.Buff,
            ThickHide => SkillKind.Buff,
            RaiseSkeleton => SkillKind.Summon,
            BoneArmor => SkillKind.Buff,
            SkeletonMage => SkillKind.Summon,
            LordOfDead => SkillKind.Passive,
            ArmyOfDead => SkillKind.Summon,
            Foresight => SkillKind.Buff,
            StillWater => SkillKind.Buff,
            NoMind => SkillKind.Buff,
            RetreatSlash => SkillKind.Dash,
            GaleSlash => SkillKind.Dash,
            Deflect => SkillKind.Buff,
            Redirect => SkillKind.Buff,
            FlowStance => SkillKind.Buff,
            AfterimageStep => SkillKind.Dash,
            IronMountain => SkillKind.Dash,
            WardBolt => SkillKind.Projectile,
            DualWard => SkillKind.Passive,
            WarSong => SkillKind.Buff,
            GuardSong => SkillKind.Buff,
            GaleSong => SkillKind.Buff,
            CalmSong => SkillKind.Buff,
            Encore => SkillKind.Buff,
            Ballad => SkillKind.Buff,
            Harmony => SkillKind.Passive,
            TimeBolt => SkillKind.Projectile,
            Afterimage => SkillKind.Buff,
            Hourglass => SkillKind.Passive,
            QuickShot => SkillKind.Projectile,
            RecoilLeap => SkillKind.Projectile,
            Snipe => SkillKind.Projectile,
            FlashRound => SkillKind.Projectile,
            Ricochet => SkillKind.Projectile,
            Barrage => SkillKind.Projectile,
            DecisiveShot => SkillKind.Projectile,
            GunInstinct => SkillKind.Passive,
            RapidStance => SkillKind.Buff,
            HuntersShot => SkillKind.Projectile,
            NetThrow => SkillKind.Projectile,
            HunterRoll => SkillKind.Dash,
            Trapper => SkillKind.Passive,
            HuntingInstinct => SkillKind.Buff,
            ShellShot => SkillKind.Projectile,
            Gunnery => SkillKind.Passive,
            SpillStep => SkillKind.Dash,
            Concentration => SkillKind.Passive,
            _ => SkillKind.Nova,
        };
    }

    public sealed class SkillDefinition
    {
        internal SkillDefinition(
            string id,
            string name,
            ClassDefinition owner,
            SkillKind kind,
            SkillTag tags,
            int damage,
            float cooldown,
            float radius,
            float speed,
            float range,
            float duration,
            IReadOnlyList<Modifier> modifiers,
            SkillTag grants,
            string description,
            int count = 1,
            int mana = 0,
            int level = 1,
            int slot = 0,
            bool ultimate = false,
            SkillFork forkA = null,
            SkillFork forkB = null,
            float guard = 0,
            bool defensive = false,
            float minCooldown = 0,
            string rule = "",
            int stacks = 1,
            float area = 0,
            int pierce = 0,
            float health = 0,
            int rage = 0,
            byte form = 0)
        {
            Form = form;
            Pierce = Math.Max(0, pierce);
            HealthCost = health;
            RageCost = rage;
            Rule = rule ?? "";
            Stacks = Math.Max(1, stacks);
            Area = area;
            Defensive = defensive;
            MinCooldown = minCooldown;
            Guard = guard;
            Slot = slot;
            IsUltimate = ultimate;
            ForkA = forkA;
            ForkB = forkB;
            Mana = mana;
            Level = Math.Max(1, level);
            Id = id;
            Name = name;
            Class = owner;
            Kind = kind;
            Tags = tags;
            Damage = damage;
            Cooldown = cooldown;
            Radius = radius;
            Speed = speed;
            Range = range;
            Duration = duration;
            Modifiers = modifiers;
            Grants = grants;
            Description = description;
            Count = count;
        }

        public string Id { get; }
        // Its place in the sheet (ClassData.Skills), which the network uses to name it.
        public int Index { get; internal set; }
        public string Name { get; }
        public ClassDefinition Class { get; }
        public SkillKind Kind { get; }
        public SkillTag Tags { get; }
        // Percent of the player's damage for the skill's tags: for a summon, each spirit's every hit.
        public int Damage { get; }
        // Seconds.
        public float Cooldown { get; }
        // What using it costs (PlayerStats.MaxMana); 0 for nothing.
        public int Mana { get; }
        // The character level it can be learned from (Docs/Classes.md, 스킬 포인트와 단계).
        public int Level { get; }
        // A class's first skill: known at rank 1 without a point while the class is chosen.
        public bool IsBasic => Class != null && Class.Skills.Count > 0 && Class.Skills[0] == this;
        // A nova's reach, or how wide a projectile bursts (0: only what it hits).
        public float Radius { get; }
        // A projectile's tiles per second and how far it flies. For a summon, how fast its spirits move and how far
        // from the player they go after enemies.
        public float Speed { get; }
        public float Range { get; }
        // Seconds a buff or a summon's spirits last.
        public float Duration { get; }
        // How many projectiles fly at once, fanned out (1 for a single one), or how many spirits a summon calls.
        public int Count { get; }
        public IReadOnlyList<Modifier> Modifiers { get; }
        // Tags a buff adds to all of the player's attacks and skills.
        public SkillTag Grants { get; }
        public string Description { get; }
        // Its place among the class's twelve (skills.csv slot, 1 to ClassRules.MaxSkillsPerClass; Docs/ClassW0.md). The
        // two ultimates share the last.
        public int Slot { get; internal set; }
        // One of the class's two ultimates (skills.csv ultimate): only one of them is learned, it has its own slot
        // and goes up to SkillRules.UltimateRanks (Docs/ClassOverhaul.md, 필살기).
        public bool IsUltimate { get; }
        // The two ways rank 5 may branch (skills.csv fork_a, fork_b; Docs/ProgressionReview.md P2). Read and checked
        // since W0; one is picked once the skill is at rank 5 (World.ChooseFork) and kept until a skill reset (W1).
        public SkillFork ForkA { get; }
        public SkillFork ForkB { get; }
        public bool HasFork => ForkA != null && ForkB != null;
        // The fork a pick names (1 ㄱ, 2 ㄴ; anything else none).
        public SkillFork ForkOf(int choice) => choice == 1 ? ForkA : choice == 2 ? ForkB : null;
        // The highest rank points can raise it to.
        public int MaxRank => IsUltimate ? SkillRules.UltimateRanks : SkillRules.MaxRank;

        public int CooldownTicks => World.Ticks(Cooldown);
        public int DurationTicks => World.Ticks(Duration);
        // An ultimate's moment untouchable as it is used (skills.csv guard, seconds; Docs/ClassW0.md W0b), 0 for none.
        public float Guard { get; }
        public int GuardTicks => World.Ticks(Guard);
        // A defensive skill (skills.csv defensive: a block, less damage taken, armor, a shield, immunity, a wall) whose
        // cooldown starts only once its effect is over (Docs/SkillBalance.md, 대기 감소 상한과 방어 스킬).
        public bool Defensive { get; }
        // The shortest its cooldown gets however much is taken off it (skills.csv min_cooldown, seconds): 60 for the
        // skills that keep their user from dying. 0 for none past the common cap.
        public float MinCooldown { get; }
        // Its rule past its kind (skills.csv rule, SkillRuleNames), empty for none.
        public string Rule { get; }
        // Burn stacks each of its fire hits adds while a pyromancer is about (skills.csv stacks, 1 unless written).
        public int Stacks { get; }
        // A zone's spread (skills.csv area): each strike falls somewhere within it. 0: every strike on the same spot.
        public float Area { get; }
        // Monsters its projectiles go through (skills.csv pierce), besides crystals' and a fork's.
        public int Pierce { get; }
        // Percent of the most health it costs to use (skills.csv health, 버서커): it cannot be used at that or less.
        public float HealthCost { get; }
        // Rage it spends (skills.csv rage, 버서커 고통 무시·최후의 저항): it cannot be used with less.
        public int RageCost { get; }
        // Always on once learned, never in a slot (SkillKind.Passive).
        public bool IsPassive => Kind == SkillKind.Passive;
        // The druid's form whose slots it goes in (skills.csv form: 1 wolf, 2 bear), or 0 for a skill of the person's
        // slots (Docs/ClassW2/druid.md). One of a form never goes in the person's slots.
        public byte Form { get; }
        public bool IsFormSkill => Form != 0;
    }

    // What a combat class does in a party (Docs/ClassOverhaul.md 2절).
    public enum ClassRole : byte
    {
        Tank,
        Damage,
        Control,
        Support,
    }

    public sealed class ClassDefinition
    {
        readonly List<SkillDefinition> _skills = new List<SkillDefinition>();

        internal ClassDefinition(string id, string name, string description, IReadOnlyList<Modifier> passive, SkillTag weapon = SkillTag.None,
            ClassRole role = ClassRole.Damage, string mechanic = "", IReadOnlyList<string> old = null, IReadOnlyList<int> levelDamage = null)
        {
            LevelDamage = levelDamage ?? Array.Empty<int>();
            Role = role;
            Mechanic = mechanic ?? "";
            Old = old ?? Array.Empty<string>();
            Weapon = weapon;
            Id = id;
            Name = name;
            Description = description;
            Passive = passive;
        }

        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        // Always on while the class is chosen, added up like gear.
        public IReadOnlyList<Modifier> Passive { get; }
        // The branch of weapon its skills draw on (classes.csv weapon: melee, ranged or magic; Docs/Weapons.md), or None
        // for the weapon in hand.
        public SkillTag Weapon { get; }
        // What it does in a party (classes.csv role): what the class cards are sorted by.
        public ClassRole Role { get; }
        // The name of its own rule (classes.csv mechanic, Docs/ClassOverhaul.md 고유 장치), empty for none yet.
        public string Mechanic { get; }
        // Ids of classes from before the overhaul that a saved character's class turns into this one
        // (classes.csv old, Docs/ClassOverhaul.md 5절). Empty until the new classes come (W1).
        public IReadOnlyList<string> Old { get; }
        // How much of the common damage growth it has reached by each of Leveling.ClassStages, in percent (classes.csv
        // level_damage), or empty for all of it throughout.
        public IReadOnlyList<int> LevelDamage { get; }
        // In the order they take skill slots.
        public IReadOnlyList<SkillDefinition> Skills => _skills;
        // Its ultimates (none, one or two).
        public IEnumerable<SkillDefinition> Ultimates => _skills.Where(s => s.IsUltimate);

        internal void Add(SkillDefinition skill) => _skills.Add(skill);
    }

    // A point on the passive tree (Docs/Classes.md, 패시브 트리): what it gives, where it is drawn, and the points
    // next to it. A point can be taken once one of the points it links to has been, starting from the start.
    public sealed class PassiveNode
    {
        readonly List<PassiveNode> _links = new List<PassiveNode>();

        internal PassiveNode(string id, string name, int x, int y, IReadOnlyList<Modifier> modifiers, bool notable, bool start,
            bool keystone = false, IReadOnlyList<GearEffect> effects = null, IReadOnlyList<string> path = null)
        {
            Keystone = keystone;
            Effects = effects ?? Array.Empty<GearEffect>();
            Path = path ?? Array.Empty<string>();
            Id = id;
            Name = name;
            X = x;
            Y = y;
            Modifiers = modifiers;
            Notable = notable;
            IsStart = start;
        }

        public string Id { get; }
        public string Name { get; }
        // Its place on the drawn tree, in steps; y grows downward like the screen.
        public int X { get; }
        public int Y { get; }
        public IReadOnlyList<Modifier> Modifiers { get; }
        // A bigger point, drawn larger.
        public bool Notable { get; }
        // Where everyone begins: always taken, worth nothing, costs nothing.
        public bool IsStart { get; }
        // A point that turns a rule over (passives.csv kind keystone, Docs/ClassW0.md P1): drawn biggest, and it has
        // a cost beside what it gives.
        public bool Keystone { get; }
        // What it does besides its stats, written as gear effects are (passives.csv effects, GearEffects).
        public IReadOnlyList<GearEffect> Effects { get; }
        // The classes whose suggested way through the tree it is on (passives.csv path, class ids).
        public IReadOnlyList<string> Path { get; }
        public bool OnPathOf(IEnumerable<ClassDefinition> classes) => classes != null && classes.Any(c => Path.Contains(c.Id));
        public IReadOnlyList<PassiveNode> Links => _links;

        internal void Link(PassiveNode other)
        {
            if (other == this || _links.Contains(other)) return;
            _links.Add(other);
            other._links.Add(this);
        }
    }

    public sealed class ClassData
    {
        internal ClassData(IReadOnlyList<ClassDefinition> classes, IReadOnlyList<SkillDefinition> skills, IReadOnlyList<string> errors,
            IReadOnlyList<PassiveNode> passives = null)
        {
            Classes = classes;
            Skills = skills;
            Errors = errors;
            Passives = passives ?? Array.Empty<PassiveNode>();
        }

        // The life skills and their passives (Docs/LifeSkills.md, LifeSkillSheet); empty without their sheets.
        public LifeSkillData Life { get; internal set; } = LifeSkillData.Empty;

        // The passive tree in sheet order; the network names points by their index here. Empty without the sheet.
        public IReadOnlyList<PassiveNode> Passives { get; }
        public PassiveNode PassiveStart => Passives.FirstOrDefault(p => p.IsStart);

        public PassiveNode FindPassive(string id) => Passives.FirstOrDefault(p => p.Id == id);

        public IReadOnlyList<ClassDefinition> Classes { get; }
        // Every skill in sheet order. The network names skills by their index here.
        public IReadOnlyList<SkillDefinition> Skills { get; }
        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;

        public ClassDefinition Find(string id) =>
            Classes.FirstOrDefault(c => c.Id == id) ?? throw new ArgumentException($"Unknown class '{id}'.", nameof(id));
    }

    // How chosen classes turn into a player's kit. See Docs/Classes.md.
    // What a skill's rank does (Docs/Classes.md, 스킬 포인트와 단계): each rank past the first adds 15% to its damage
    // (a spirit's every hit, a heal's amount), takes 5% off its cooldown and adds 10% to a buff's or spirits' time.
    // A skill's power is its learned rank plus the ranks the passive tree and gear add for its tags (SkillRank), up to
    // MaxPower; cooldowns and durations also take the player's CooldownRecovery and SkillDuration.
    public static class SkillRules
    {
        public const int MaxRank = 5;
        // An ultimate's top rank (Docs/ClassOverhaul.md 1절).
        public const int UltimateRanks = 3;
        // Learned ranks and added ones together.
        public const int MaxPower = MaxRank + 3;
        const float DamagePerRank = 0.15f;
        const float CooldownPerRank = 0.05f;
        const float DurationPerRank = 0.1f;

        static int Above(int power) => Math.Clamp(power, 1, MaxPower) - 1;

        public static float DamageScale(int power) => 1 + DamagePerRank * Above(power);

        // The most all that shortens a cooldown together may take off it (ranks, recovery, crystals, runes, a support's
        // haste): never under half the sheet's (2026-12-01, Docs/SkillBalance.md).
        public const float MaxCooldownCut = 0.5f;

        // Ticks of the skill's cooldown: its ranks and recovery, times what its crystals make of it (factor), cut by at
        // most MaxCooldownCut and never under its MinCooldown.
        public static int CooldownTicks(SkillDefinition skill, int power, float recovery = 0, float factor = 1)
        {
            float scale = (1 - CooldownPerRank * Above(power)) / (1 + Math.Max(0, recovery) / 100) * Math.Max(0, factor);
            int ticks = (int)Math.Round(skill.CooldownTicks * Math.Max(1 - MaxCooldownCut, scale));
            if (skill.MinCooldown > 0) ticks = Math.Max(ticks, World.Ticks(Math.Min(skill.MinCooldown, skill.Cooldown)));
            return Math.Max(1, ticks);
        }

        // Ticks from using it to its being ready: a defensive skill's cooldown waits for its effect (duration ticks) to end.
        public static int WaitTicks(SkillDefinition skill, int cooldown, int duration) => skill.Defensive ? cooldown + Math.Max(0, duration) : cooldown;

        public static int DurationTicks(SkillDefinition skill, int power, float bonus = 0) =>
            (int)Math.Round(skill.DurationTicks * (1 + DurationPerRank * Above(power) + Math.Max(0, bonus) / 100));

        // The rank a learned skill works at: its own and what the stats add for its tags; 0 for one not learned.
        public static int Power(int rank, PlayerStats stats, SkillDefinition skill) =>
            rank <= 0 ? 0 : Math.Min(MaxPower, rank + (stats?.SkillRankFor(skill.Tags) ?? 0));

        // Coins to forget every learned skill and have the points back (World.ResetSkills): so many a point spent.
        public const int ResetCoinsPerPoint = 10;

        public static int SpentPoints(IEnumerable<KeyValuePair<SkillDefinition, int>> ranks) => ranks.Sum(pair => pair.Value - (pair.Key.IsBasic ? 1 : 0));

        // Whether a player could put a point in the skill now: one of their classes', their level high enough, a point
        // to spend, and not yet at the top rank.
        public static bool CanRaise(Player player, SkillDefinition skill) =>
            CanRaise(skill, player.Classes, player.Level, player.SkillPoints, player.RankOf(skill)) && !OtherUltimateKnown(skill, player.Knows);

        // Only one of a class's two ultimates is learned (Docs/ClassOverhaul.md 1절): the other is shut while one is.
        public static bool OtherUltimateKnown(SkillDefinition skill, Func<SkillDefinition, bool> knows) =>
            skill != null && skill.IsUltimate && skill.Class.Ultimates.Any(u => u != skill && knows(u));

        public static bool CanRaise(SkillDefinition skill, IEnumerable<ClassDefinition> classes, int level, int points, int rank) =>
            skill != null && classes.Contains(skill.Class) && level >= skill.Level && points > 0 && rank < skill.MaxRank;

        // The skill points a character of the level has, one a level past the first, less those spent (a class's
        // first skill's first rank costs none).
        public static int PointsLeft(int level, IEnumerable<KeyValuePair<SkillDefinition, int>> ranks) => Math.Max(0, level - 1 - SpentPoints(ranks));
    }

    public static class ClassRules
    {
        // How many classes a player may mix unless the host says otherwise (HostConfig.MaxClasses). Two since the
        // class overhaul (Docs/ClassOverhaul.md, 2026-11-29; three before).
        public const int DefaultMaxClasses = 2;

        // The class that wears a shield (ItemSlot.Shield, 2026-12-29): the knight, picked first or second.
        public const string ShieldClass = "warrior";

        public static bool CarriesShield(IEnumerable<ClassDefinition> classes) => classes != null && classes.Any(c => c?.Id == ShieldClass);
        // Eight slots in two rows of four, A and B (2026-12-03, Docs/Classes.md 스킬 칸): the screen shows one row at a
        // time (Shift on a PC, the [A→B] button on a phone), the host keeps all eight.
        public const int SkillSlots = 8;
        public const int RowSlots = 4;
        // The slot layouts a player keeps aside in the skill window and loads out of a fight (World.LoadSkillSet).
        public const int SkillSets = 3;
        // How near a living monster or boss keeps a player in a fight (World.InCombat), tiles.
        public const float CombatRange = 12;
        // Each class brings up to this many skills (eleven and the ultimate's slot, Docs/ClassOverhaul.md); the player
        // learns them with skill points and picks which SkillSlots of the learned ones go in the slots.
        public const int MaxSkillsPerClass = 12;
        // A class's ultimates, one of which is learned.
        public const int MaxUltimates = 2;
        // The ultimate's slot past the SkillSlots (Player.Ultimate): its hits carry this + 1 as their Cause.
        public const int UltimateSlot = SkillSlots;

        // The one ultimate in the player's ultimate slot (Docs/ClassW0.md W0b): the learned one of the first class that has
        // one learned, or null. A second class's learned ultimate waits until the first class is given up.
        public static SkillDefinition UltimateOf(IEnumerable<ClassDefinition> classes, Func<SkillDefinition, bool> knows) =>
            classes?.SelectMany(c => c.Ultimates).FirstOrDefault(knows);
        // Up to this many classes each passive counts in full; past it, each counts this share.
        public const int PassiveClasses = 2;

        public static float PassiveShare(int classes) => classes > PassiveClasses ? (float)PassiveClasses / classes : 1;

        // The level each class slot opens at: a new character has no class and picks one in the game, and a second at
        // level 25 (the owner's call in the class overhaul, 2026-11-29; 10 and a third at 20 before). Docs/Classes.md.
        public static readonly int[] SlotLevels = { 1, 25 };

        // How many classes a character of the level may have.
        public static int SlotsAt(int level, int max = DefaultMaxClasses) => Math.Min(max, SlotLevels.Count(l => level >= l));

        // The level the next class slot opens at, or 0 when every one is open.
        public static int NextSlotLevel(int level) => SlotLevels.FirstOrDefault(l => l > level);

        // Coins to give a class up for another (World.ChangeClasses, 2026-11-09): more the further the character has
        // come, 30 at level 1 and 520 at 50. Taking a class into an open slot and reordering stay free.
        public static int ChangeCoins(int level) => 20 + 10 * Math.Max(1, level);

        // Coins a point to take the whole passive tree back (World.ResetPassives), half what a skill point costs.
        public const int PassiveResetCoinsPerPoint = 5;

        // The classes that count from a requested list: known ones, each once, at most max of them, in order.
        public static List<ClassDefinition> Choose(ClassData data, IEnumerable<string> ids, int max)
        {
            var chosen = new List<ClassDefinition>();
            if (data == null || ids == null) return chosen;
            foreach (string id in ids)
            {
                var found = Migrate(data, id);
                if (found == null || chosen.Contains(found)) continue;
                if (chosen.Count >= max) break;
                chosen.Add(found);
            }
            return chosen;
        }

        // Every skill the chosen classes have, each class's in sheet order, the classes in the order chosen: what the
        // slots are filled from.
        // Ultimates are left out: they have a slot of their own. Passives are in (they are learned and forked from the
        // same list) but SkillsFor never slots them.
        public static List<SkillDefinition> AllSkillsFor(IEnumerable<ClassDefinition> classes) => classes.SelectMany(c => c.Skills.Where(s => !s.IsUltimate)).ToList();

        // The class from the sheet a saved class id stands for now: the same id, or the class whose old column
        // names it (Docs/ClassOverhaul.md 5절); null when neither is there.
        public static ClassDefinition Migrate(ClassData data, string id) =>
            data?.Classes.FirstOrDefault(c => c.Id == id) ?? data?.Classes.FirstOrDefault(c => c.Old.Contains(id));

        // The skills in the slots unless the player picks: the known ones (all of them when known is null, as for
        // another player's view), each class's first skills, an equal share of the slots each (four each for two
        // classes), class by class, then the next known ones to fill what is left.
        public static List<SkillDefinition> SkillsFor(IEnumerable<ClassDefinition> classes, Func<SkillDefinition, bool> known = null)
        {
            var list = classes.ToList();
            if (list.Count == 0) return new List<SkillDefinition>();
            known ??= _ => true;
            int share = Math.Max(1, SkillSlots / list.Count);
            var skills = list.SelectMany(c => c.Skills.Where(s => !s.IsUltimate && !s.IsPassive && !s.IsFormSkill && known(s)).Take(share)).Take(SkillSlots).ToList();
            skills.AddRange(AllSkillsFor(list).Where(s => !s.IsPassive && !s.IsFormSkill && known(s) && !skills.Contains(s)).Take(SkillSlots - skills.Count));
            return skills;
        }

        // The skills the player picked for the slots: order[i] is which of AllSkillsFor's goes in slot i. Only known
        // skills may be slotted; anything but as many different known ones as the slots hold (or as are known)
        // leaves the defaults.
        public static List<SkillDefinition> SkillsFor(IEnumerable<ClassDefinition> classes, IReadOnlyList<int> order, Func<SkillDefinition, bool> known = null)
        {
            var all = AllSkillsFor(classes);
            known ??= _ => true;
            // A passive (버서커 광폭화·학살) is on once known and never takes a slot.
            // A druid form's skill goes in that form's slots only (World.Druid.cs).
            bool Slottable(SkillDefinition s) => !s.IsPassive && !s.IsFormSkill && known(s);
            int knownCount = all.Count(Slottable);
            int full = Math.Min(SkillSlots, knownCount);
            // An order of a whole row of four, when more are known (one saved with the four slots before 2026-12-03, or
            // picked then), keeps its skills in front and the defaults fill the rest, so an old save comes back with its
            // four as row A. Any other length that is not every slot is no order (the defaults, as before).
            bool row = order != null && order.Count == RowSlots && full > RowSlots;
            if (!IsOrder(order, all.Count) || order.Count != full && !row || !order.All(i => Slottable(all[i]))) return SkillsFor(classes, known);
            var skills = order.Select(i => all[i]).ToList();
            skills.AddRange(SkillsFor(classes, known).Concat(all.Where(Slottable)).Where(s => !skills.Contains(s)).Distinct()
                .Take(full - skills.Count));
            return skills;
        }

        // Whether a skill may be used by itself when it is ready (World.UseAutoSkills, 2026-12-03): a summon, or a buff
        // that strikes nothing; never a druid's shift into a form, nor anything that attacks.
        public static bool CanAuto(SkillDefinition skill) =>
            skill != null && !skill.IsUltimate && !skill.IsPassive && !skill.IsFormSkill
            && (skill.Kind == SkillKind.Summon || skill.Kind == SkillKind.Buff && skill.Damage == 0
                && skill.Rule != SkillRuleNames.WolfForm && skill.Rule != SkillRuleNames.BearForm);

        // Exactly the skills the order names (as the host has put them in the slots), or the defaults when it is no
        // order: how a client reads the kit the host sends.
        public static List<SkillDefinition> Slotted(IEnumerable<ClassDefinition> classes, IReadOnlyList<int> order)
        {
            var all = AllSkillsFor(classes);
            return IsOrder(order, all.Count) && order.Count > 0 ? order.Select(i => all[i]).ToList() : SkillsFor(classes);
        }

        public static bool IsOrder(IReadOnlyList<int> order, int count) =>
            order != null && order.Count <= SkillSlots && order.Count <= count && order.All(i => i >= 0 && i < count) && order.Distinct().Count() == order.Count;
    }

    // Reads Assets/_Project/Data/Classes: classes.csv for the classes and skills.csv for their skills.
    // Columns are explained in Docs/Classes.md.
    public static class ClassSheet
    {
        public const string ClassesFile = "classes.csv";
        public const string SkillsFile = "skills.csv";
        public const string PassivesFile = "passives.csv";
        // Most projectiles in one volley, or spirits in one summon.
        public const int MaxCount = 8;
        // The longest an ultimate keeps its user untouchable (skills.csv guard), seconds.
        public const float MaxGuard = 3;

        // Without passivesCsv (an older asset) there is no passive tree.
        public static ClassData Parse(string classesCsv, string skillsCsv, string passivesCsv = null, string lifeSkillsCsv = null, string lifePassivesCsv = null)
        {
            var errors = new List<string>();
            var classes = ParseClasses(classesCsv, errors);
            var skills = ParseSkills(skillsCsv, classes, errors);
            var passives = string.IsNullOrWhiteSpace(passivesCsv) ? new List<PassiveNode>() : ParsePassives(passivesCsv, errors);
            var life = LifeSkillSheet.Parse(lifeSkillsCsv, lifePassivesCsv);
            errors.AddRange(life.Errors);
            return new ClassData(classes, skills, errors, passives) { Life = life };
        }

        // passives.csv: id, name, x, y, links (ids of points next to it, | between), stats (as a class passive),
        // kind (start, notable, or empty for a small point). Links go both ways; a link may name a later row.
        static List<PassiveNode> ParsePassives(string csv, List<string> errors)
        {
            var nodes = new List<PassiveNode>();
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("id", "name", "x", "y", "links", "stats", "kind");
            if (missing.Count > 0)
            {
                errors.Add($"{PassivesFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return nodes;
            }
            var links = new List<(PassiveNode Node, string Links, int Line)>();
            foreach (var row in table.Rows)
            {
                TryRow(PassivesFile, row, errors, () =>
                {
                    string id = row["id"];
                    if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    if (nodes.Any(n => n.Id == id)) throw new FormatException($"id '{id}'가 이미 있습니다.");
                    string kind = row["kind"];
                    if (kind != "" && kind != "start" && kind != "notable" && kind != "keystone")
                        throw new FormatException($"kind '{kind}'는 start, notable, keystone이나 빈칸입니다.");
                    int x = SheetValues.ParseSigned(row["x"], "x");
                    int y = SheetValues.ParseSigned(row["y"], "y");
                    if (nodes.Any(n => n.X == x && n.Y == y)) throw new FormatException($"({x}, {y})에 이미 다른 점이 있습니다.");
                    var path = row["path"].Split('|').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                    var node = new PassiveNode(id, Required(row, "name"), x, y, FixedModifiers(row["stats"]), kind == "notable" || kind == "keystone", kind == "start",
                        kind == "keystone", GearEffect.ParseList(row["effects"]), path);
                    if (node.Keystone && node.Modifiers.Count + node.Effects.Count == 0) throw new FormatException("keystone은 stats나 effects가 있어야 합니다.");
                    nodes.Add(node);
                    links.Add((node, row["links"], row.Line));
                });
            }
            foreach (var (node, cell, line) in links)
            {
                foreach (string other in cell.Split('|').Select(p => p.Trim()).Where(p => p.Length > 0))
                {
                    var found = nodes.FirstOrDefault(n => n.Id == other);
                    if (found == null) errors.Add($"{PassivesFile} {line}행: 이어진 점 '{other}'가 없습니다.");
                    else node.Link(found);
                }
            }
            int starts = nodes.Count(n => n.IsStart);
            if (nodes.Count > 0 && starts != 1) errors.Add($"{PassivesFile}: 시작점(kind start)이 {starts}개입니다. 하나여야 합니다.");
            // Every point must be reachable from the start.
            var start = nodes.FirstOrDefault(n => n.IsStart);
            if (start != null)
            {
                var reached = new HashSet<PassiveNode> { start };
                var queue = new Queue<PassiveNode>(reached);
                while (queue.Count > 0)
                {
                    foreach (var next in queue.Dequeue().Links.Where(reached.Add)) queue.Enqueue(next);
                }
                foreach (var lost in nodes.Where(n => !reached.Contains(n))) errors.Add($"{PassivesFile}: '{lost.Id}'는 시작점에서 이어지지 않습니다.");
            }
            return nodes;
        }

        static List<ClassDefinition> ParseClasses(string csv, List<string> errors)
        {
            var classes = new List<ClassDefinition>();
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("id", "name", "description", "passive");
            if (missing.Count > 0)
            {
                errors.Add($"{ClassesFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return classes;
            }

            foreach (var row in table.Rows)
            {
                TryRow(ClassesFile, row, errors, () =>
                {
                    string id = row["id"];
                    if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    if (classes.Any(c => c.Id == id)) throw new FormatException($"id '{id}'가 이미 있습니다.");
                    var weapon = row["weapon"].Length == 0 ? SkillTag.None : SheetValues.ParseEnum<SkillTag>(row["weapon"], "weapon");
                    if (weapon != SkillTag.None && weapon != SkillTag.Melee && weapon != SkillTag.Ranged && weapon != SkillTag.Magic)
                        throw new FormatException("weapon은 melee, ranged, magic 가운데 하나이거나 비웁니다.");
                    var role = row["role"].Length == 0 ? ClassRole.Damage : SheetValues.ParseEnum<ClassRole>(row["role"], "role");
                    string mechanic = row["mechanic"];
                    if (mechanic.Length > 0 && !SheetValues.IsValidId(mechanic)) throw new FormatException($"mechanic '{mechanic}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    // Since W0c only a rule ClassMechanics knows (Docs/ClassW0.md).
                    if (!ClassMechanics.Known(mechanic))
                        throw new FormatException($"mechanic '{mechanic}'은 없는 규칙입니다({string.Join(", ", ClassMechanics.All.Select(r => r.Id).Prepend(ClassMechanics.None))}).");
                    var old = row["old"].Split('|').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                    classes.Add(new ClassDefinition(id, Required(row, "name"), row["description"], FixedModifiers(row["passive"]), weapon, role, mechanic, old,
                        LevelDamage(row["level_damage"])));
                });
            }
            return classes;
        }

        static IReadOnlyList<int> LevelDamage(string text)
        {
            if (text.Length == 0) return Array.Empty<int>();
            var stages = text.Split('/').Select(p => SheetValues.ParseNumber(p.Trim(), "level_damage")).ToList();
            if (stages.Count != Leveling.ClassStages.Length || stages.Any(s => s < 50 || s > 200))
                throw new FormatException($"level_damage는 레벨 {string.Join("/", Leveling.ClassStages)}의 값(50~200)을 /로 나눠 {Leveling.ClassStages.Length}개 적습니다.");
            for (int i = 0; i < stages.Count; i++)
            {
                double step = Leveling.ClassStep(stages, i);
                if (step < Leveling.LeastClassStep || step > Leveling.MostClassStep)
                    throw new FormatException($"level_damage대로면 레벨 {Leveling.ClassStages[i]}까지의 계단(10레벨마다)이 하나에 피해 {step:0.#}%씩입니다. {Leveling.LeastClassStep}~{Leveling.MostClassStep}% 안이어야 레벨이 올라도 안 세지거나 한꺼번에 세지는 구간이 없습니다.");
            }
            return stages;
        }

        static List<SkillDefinition> ParseSkills(string csv, List<ClassDefinition> classes, List<string> errors)
        {
            var skills = new List<SkillDefinition>();
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns(
                "id", "name", "class", "kind", "tags", "damage", "cooldown", "radius", "speed", "range", "duration", "modifiers", "grants", "description");
            if (missing.Count > 0)
            {
                errors.Add($"{SkillsFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return skills;
            }

            foreach (var row in table.Rows)
            {
                TryRow(SkillsFile, row, errors, () =>
                {
                    string id = row["id"];
                    if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    if (skills.Any(s => s.Id == id)) throw new FormatException($"id '{id}'가 이미 있습니다.");
                    var owner = classes.FirstOrDefault(c => c.Id == row["class"])
                        ?? throw new FormatException($"클래스 '{row["class"]}'가 {ClassesFile}에 없습니다.");
                    if (owner.Skills.Count(s => !s.IsUltimate) >= ClassRules.MaxSkillsPerClass - 1 && !IsYes(row["ultimate"]))
                        throw new FormatException(
                            $"'{owner.Id}'의 일반 스킬이 {ClassRules.MaxSkillsPerClass - 1}개를 넘습니다(마지막 칸은 필살기).");
                    bool ultimate = IsYes(row["ultimate"]);
                    if (ultimate && owner.Ultimates.Count() >= ClassRules.MaxUltimates)
                        throw new FormatException($"'{owner.Id}'의 필살기가 {ClassRules.MaxUltimates}개를 넘습니다.");
                    int slot = row["slot"].Length > 0 ? Whole(row, "slot") : ultimate ? ClassRules.MaxSkillsPerClass : owner.Skills.Count(s => !s.IsUltimate) + 1;
                    if (ultimate && slot != ClassRules.MaxSkillsPerClass) throw new FormatException($"필살기의 slot은 {ClassRules.MaxSkillsPerClass}입니다.");
                    if (!ultimate && (slot < 1 || slot >= ClassRules.MaxSkillsPerClass))
                        throw new FormatException($"slot은 1에서 {ClassRules.MaxSkillsPerClass - 1} 사이입니다(필살기만 {ClassRules.MaxSkillsPerClass}).");
                    if (!ultimate && owner.Skills.Any(s => s.Slot == slot)) throw new FormatException($"'{owner.Id}'의 slot {slot}이 이미 있습니다.");
                    var forkA = SkillFork.Parse(row["fork_a"], FixedModifiers);
                    var forkB = SkillFork.Parse(row["fork_b"], FixedModifiers);
                    if ((forkA != null) != (forkB != null)) throw new FormatException("fork_a와 fork_b는 둘 다 적거나 둘 다 비웁니다.");
                    if (ultimate && forkA != null) throw new FormatException("필살기에는 갈림길이 없습니다.");

                    var skill = new SkillDefinition(
                        id,
                        Required(row, "name"),
                        owner,
                        SheetValues.ParseEnum<SkillKind>(row["kind"], "kind"),
                        ParseTags(row["tags"]),
                        Whole(row, "damage"),
                        Number(row, "cooldown"),
                        Number(row, "radius"),
                        Number(row, "speed"),
                        Number(row, "range"),
                        Number(row, "duration"),
                        FixedModifiers(row["modifiers"]),
                        ParseTags(row["grants"]),
                        row["description"],
                        row["count"].Length == 0 ? 1 : Whole(row, "count"),
                        Whole(row, "mana"),
                        row["level"].Length > 0 ? Whole(row, "level") : 1,
                        slot,
                        ultimate,
                        forkA,
                        forkB,
                        row["guard"].Length > 0 ? Number(row, "guard") : 0,
                        IsYes(row["defensive"]),
                        Number(row, "min_cooldown"),
                        row["rule"],
                        row["stacks"].Length > 0 ? Whole(row, "stacks") : 1,
                        Number(row, "area"),
                        row["pierce"].Length > 0 ? Whole(row, "pierce") : 0,
                        Number(row, "health"),
                        row["rage"].Length > 0 ? Whole(row, "rage") : 0,
                        FormOf(row["form"]));
                    Validate(skill);
                    skill.Index = skills.Count;
                    owner.Add(skill);
                    skills.Add(skill);
                });
            }
            return skills;
        }

        // Each kind needs its own columns filled in; the rest may stay blank.
        // skills.csv form: blank for the person's slots, wolf or bear for a druid form's.
        static byte FormOf(string text) => text switch
        {
            "" => 0,
            "wolf" => DruidForms.Wolf,
            "bear" => DruidForms.Bear,
            _ => throw new FormatException($"form '{text}'은 없는 형태입니다(wolf, bear)."),
        };

        static void Validate(SkillDefinition skill)
        {
            string kind = skill.Kind.ToString().ToLowerInvariant();

            void Need(bool ok, string what)
            {
                if (!ok) throw new FormatException($"{kind} 스킬은 {what} 칸을 채워야 합니다.");
            }

            if (skill.Cooldown <= 0) throw new FormatException("cooldown은 0보다 커야 합니다.");
            if (skill.Mana < 0 || skill.Mana > PlayerStats.BaseMana) throw new FormatException($"mana는 0에서 {PlayerStats.BaseMana} 사이여야 합니다.");
            if (skill.Count < 1 || skill.Count > MaxCount) throw new FormatException($"count는 1에서 {MaxCount} 사이여야 합니다.");
            if (skill.HealthCost < 0 || skill.HealthCost >= 50) throw new FormatException("health는 0 이상 50 미만(최대 생명력의 %)입니다.");
            if (skill.RageCost < 0 || skill.RageCost > 100) throw new FormatException("rage는 0에서 100 사이여야 합니다.");
            switch (skill.Kind)
            {
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Glacier:
                    Need(skill.Damage > 0 && skill.Radius > 0 && skill.Duration > 0, "damage, radius, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.ChainBind:
                    Need(skill.Damage > 0 && skill.Radius > 0 && skill.Range > 0 && skill.Duration > 0, "damage, radius, range, duration");
                    break;
                case SkillKind.Buff when skill.Rule == SkillRuleNames.StaticField:
                    Need(skill.Duration > 0 && skill.Radius > 0, "duration, radius");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.IceWall:
                    Need(skill.Range > 0 && skill.Duration > 0, "range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.HuntersMark:
                    Need(skill.Range > 0 && skill.Duration > 0, "range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.LightChain:
                    Need(skill.Damage > 0 && skill.Radius > 0 && skill.Range > 0 && skill.Duration > 0 && skill.Count > 0, "damage, radius, range, duration, count");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Swap:
                    Need(skill.Range > 0 && skill.Radius > 0, "range, radius");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.ChainPull:
                    Need(skill.Damage > 0 && skill.Range > 0, "damage, range");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.BloodFrenzy:
                    Need(skill.Duration > 0, "duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.GroundRift:
                    Need(skill.Damage > 0 && skill.Range > 0 && skill.Radius > 0, "damage, range, radius");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.KnightTaunt || skill.Rule == SkillRuleNames.Bulwark || skill.Rule == SkillRuleNames.Beckon:
                    Need(skill.Radius > 0 && skill.Duration > 0, "radius, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.ShieldThrow:
                    Need(skill.Damage > 0 && skill.Range > 0 && skill.Count > 0, "damage, range, count");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.BonePrison:
                    Need(skill.Damage > 0 && skill.Range > 0 && skill.Duration > 0, "damage, range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Curse:
                    Need(skill.Radius > 0 && skill.Range > 0 && skill.Duration > 0, "radius, range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.DeathMark:
                    Need(skill.Range > 0 && skill.Duration > 0, "range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.SmokeStorm || skill.Rule == SkillRuleNames.SmokeBomb:
                    Need(skill.Damage > 0 && skill.Radius > 0 && skill.Duration > 0, "damage, radius, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Maul || skill.Rule == SkillRuleNames.EntanglingRoots:
                    Need(skill.Damage > 0 && skill.Radius > 0 && skill.Duration > 0, "damage, radius, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.AncientTreant || skill.Rule == SkillRuleNames.DragonAwakening:
                    Need(skill.Radius > 0 && skill.Duration > 0, "radius, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Lullaby:
                    Need(skill.Radius > 0 && skill.Duration > 0, "radius, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Echo:
                    Need(skill.Damage > 0 && skill.Range > 0 && skill.Radius > 0 && skill.Count > 0, "damage, range, radius, count");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.GrandChorus:
                    Need(skill.Duration > 0, "duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Haste || skill.Rule == SkillRuleNames.Premonition || skill.Rule == SkillRuleNames.TimeLeap:
                    Need(skill.Range > 0, "range");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Rewind:
                    Need(skill.Range > 0 && skill.Duration > 0, "range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.SlowField:
                    Need(skill.Radius > 0 && skill.Range > 0 && skill.Duration > 0, "radius, range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Stasis || skill.Rule == SkillRuleNames.HasteField || skill.Rule == SkillRuleNames.TimeStop:
                    Need(skill.Radius > 0 && skill.Duration > 0, "radius, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Aging:
                    Need(skill.Damage > 0 && skill.Range > 0 && skill.Duration > 0, "damage, range, duration");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Regression:
                    break;
                case SkillKind.Nova when SkillRuleNames.IsGunnerNova(skill.Rule):
                    Need(skill.Rule == SkillRuleNames.InstantReload || skill.Damage > 0 || skill.Duration > 0, "damage나 duration");
                    break;
                case SkillKind.Nova when SkillRuleNames.IsHunterNova(skill.Rule):
                    Need(skill.Damage > 0 && skill.Range > 0 && skill.Duration > 0, "damage, range, duration");
                    break;
                case SkillKind.Nova when SkillRuleNames.IsArtilleryNova(skill.Rule):
                    Need(skill.Damage > 0 || skill.Duration > 0, "damage나 duration");
                    Need(skill.Range > 0 || skill.Radius > 0, "range나 radius");
                    break;
                case SkillKind.Nova when SkillRuleNames.IsAlchemistNova(skill.Rule):
                    Need(skill.Range > 0 || skill.Radius > 0, "range나 radius");
                    break;
                case SkillKind.Nova when SkillRuleNames.IsWardNova(skill.Rule):
                    Need(skill.Range > 0 || skill.Radius > 0, "range나 radius");
                    break;
                case SkillKind.Passive:
                    if (skill.IsUltimate) throw new FormatException("필살기는 패시브일 수 없습니다.");
                    break;
                case SkillKind.Nova when skill.Rule == SkillRuleNames.Command:
                    Need(skill.Damage > 0 && skill.Range > 0 && skill.Radius > 0, "damage, range, radius");
                    break;
                case SkillKind.Nova:
                    Need(skill.Damage > 0 && skill.Radius > 0, "damage, radius");
                    break;
                case SkillKind.Projectile:
                    Need(skill.Damage > 0, "damage");
                    Need(skill.Speed > 0, "speed");
                    Need(skill.Range > 0, "range");
                    break;
                case SkillKind.Buff:
                    Need(skill.Duration > 0, "duration");
                    Need(skill.Modifiers.Count > 0 || skill.Grants != SkillTag.None || skill.Rule.Length > 0, "modifiers나 grants(또는 rule) 중 하나");
                    break;
                case SkillKind.Summon:
                    Need(skill.Damage > 0, "damage");
                    Need(skill.Speed > 0, "speed");
                    Need(skill.Range > 0, "range");
                    Need(skill.Duration > 0, "duration");
                    break;
                case SkillKind.Dash:
                    Need(skill.Range > 0, "range");
                    Need(skill.Damage == 0 || skill.Radius > 0, "damage가 있으면 radius");
                    break;
                case SkillKind.Heal:
                    Need(skill.Damage > 0 && skill.Damage <= 100, "damage(1~100, 최대 생명력의 %)");
                    break;
                case SkillKind.Zone:
                    // range 0 (blank): at its caster's feet.
                    Need(skill.Damage > 0 && skill.Radius > 0, "damage, radius");
                    Need(skill.Duration > 0, "duration");
                    break;
            }
            if (!SkillRuleNames.Known(skill.Rule)) throw new FormatException($"rule '{skill.Rule}'은 없는 규칙입니다({SkillRuleNames.List}).");
            if (skill.Rule.Length > 0 && skill.Kind != SkillRuleNames.KindOf(skill.Rule)) throw new FormatException($"rule '{skill.Rule}'은 {SkillRuleNames.KindOf(skill.Rule).ToString().ToLowerInvariant()} 스킬에만 적습니다.");
            if (skill.Rule == SkillRuleNames.FlameShield && skill.Damage > 0 && skill.Radius <= 0) throw new FormatException("화염 방패의 damage는 radius와 함께 적습니다.");
            if (skill.Stacks > Afflictions.MaxStacks) throw new FormatException($"stacks는 1에서 {Afflictions.MaxStacks} 사이입니다.");
            if (skill.Area < 0) throw new FormatException("area는 0 이상입니다.");
            if (skill.IsBasic && skill.Level > 1) throw new FormatException("클래스의 첫 스킬(기본 스킬)은 level이 1이어야 합니다.");
            if (skill.IsUltimate && skill.Class.Skills.Count == 0) throw new FormatException("클래스의 첫 스킬은 필살기일 수 없습니다.");
            // The ultimate's slot has no buff timer of its own (W0b); a buff ultimate comes with its class's rules (W1 on).
            if (skill.IsUltimate && skill.Kind == SkillKind.Buff) throw new FormatException("필살기는 buff일 수 없습니다(필살기 칸에는 버프 시간이 없다).");
            if (skill.Guard < 0 || skill.Guard > MaxGuard) throw new FormatException($"guard는 0에서 {MaxGuard}초 사이여야 합니다.");
            if (skill.Guard > 0 && !skill.IsUltimate) throw new FormatException("guard는 필살기에만 적습니다.");
            if (skill.MinCooldown < 0 || skill.MinCooldown > skill.Cooldown) throw new FormatException("min_cooldown은 0에서 cooldown 사이입니다.");
            if (skill.Defensive && skill.Duration <= 0) throw new FormatException("defensive 스킬은 duration이 있어야 합니다(효과가 끝난 뒤 재사용 대기시간이 돈다).");
        }

        // Classes and skills always give the same amount, so their modifiers are written without a range.
        static List<Modifier> FixedModifiers(string cell) =>
            ModifierSyntax.ParseList(cell)
                .Select(range => range.IsFixed
                    ? new Modifier(range.Stat, range.Kind, range.Min, range.Tags)
                    : throw new FormatException($"'{range}'처럼 범위로 적을 수 없습니다. 하나의 값으로 적습니다."))
                .ToList();

        static SkillTag ParseTags(string cell) =>
            cell.Split('|')
                .Select(part => part.Trim())
                .Where(part => part.Length > 0)
                .Aggregate(SkillTag.None, (tags, part) => tags | SheetValues.ParseEnum<SkillTag>(part, "태그"));

        static bool IsYes(string cell) => cell == "yes" || cell == "1";

        static float Number(CsvRow row, string column) => row[column].Length == 0 ? 0 : SheetValues.ParseDecimal(row[column], column);

        static int Whole(CsvRow row, string column) => row[column].Length == 0 ? 0 : SheetValues.ParseNumber(row[column], column);

        static string Required(CsvRow row, string column)
        {
            string value = row[column];
            if (value.Length == 0) throw new FormatException($"'{column}' 칸이 비어 있습니다.");
            return value;
        }

        static void TryRow(string sheet, CsvRow row, List<string> errors, Action parse)
        {
            try
            {
                parse();
            }
            catch (FormatException e)
            {
                errors.Add($"{sheet} {row.Line}행: {e.Message}");
            }
        }
    }
}
