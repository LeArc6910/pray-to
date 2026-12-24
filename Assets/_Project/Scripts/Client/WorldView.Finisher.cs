using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The shared frame every boss finisher (a warn strong attack) is shown in (F1, 2026-11-29, Docs/BossFinishers.md
    // 3): three beats in one grammar, each boss only bringing its colour now (its own effects are F2's).
    //   gathering (its wind-up): the room steeped dark in the boss's colour, the view drawing back to show the whole
    //     arena (so no safe ground is off the screen), the music lowered, a swell rising, the boss glowing white;
    //   going off (its first blow landing): the picture held still, a flash of its colour, a big shake, a sound
    //     lower and longer than a heavy blow, a big light;
    //   after (6 s): the music back, the dark lifting, the scars of its blows on the floor six seconds
    //     (WorldView.Hazards.cs) where an ordinary blow's last 0.9 to 1.6.
    // A finisher of an earlier phase (the vein eater's burrow, the knight's leap, the silk mother's thread drop and
    // net, 2|3 in the sheet) has the same frame a step weaker: a smaller card, a lighter dark, a shorter after.
    // Reading comes first: the warnings are drawn over the dark (DarkOrder + 10 over + 5), the dark is light enough
    // that a red warning over it does not turn the screen red, the flash is a faint 0.04 s (F2 시안 2026-11-29: "어둠은
    // 조금 낮추고 번쩍임은 짧게"), and with Settings.ReduceMotion there is no flash, shake, hold or drawing back: only
    // the card and the colour.
    // A boss's own effects ride on the three beats (F2, Docs/BossFinishers.md 4): every boss's (OwnOf), a phase 2
    // finisher's the phase 3 picture it teaches, fainter.
    sealed partial class WorldView
    {
        public enum FinisherBeat { None, Gather, Release, After }

        // What the frame is at, for the playtest and the name card (GameRoot).
        public FinisherBeat FinisherStage { get; private set; }
        public string FinisherBoss { get; private set; }
        public bool FinisherWeak { get; private set; }
        // How far the view has drawn back (1 none): GameRoot sizes the camera by it.
        public float ViewScale { get; private set; } = 1;
        // The music's share while it gathers and goes off (Music.Lowered).
        public float MusicLowered { get; private set; } = 1;
        // How dark the room is steeped (0 to FinisherDark), for the playtest.
        public float FinisherDim { get; private set; }
        // Times the frame went off (the playtest checks one blow set it off once).
        public int FinisherReleases { get; private set; }
        // A boss's own finisher effects laid (F2): drawn in while it gathers, gone off, left after; and the most
        // pieces and lights one of them laid in a frame (against FinisherMostPieces and FinisherMostLights).
        public int FinisherOwnGather { get; private set; }
        public int FinisherOwnRelease { get; private set; }
        public int FinisherOwnAfter { get; private set; }
        public int FinisherOwnPieces { get; private set; }
        public int FinisherOwnLights { get; private set; }

        BossAttack _finisherAttack;
        int _finisherBody;
        float _finisherAt, _finisherTelegraph, _finisherWound, _finisherReleased;
        float _drawBack;
        Vector3 _finisherFocus;
        bool _finisherFocused;

        const float FinisherDark = 0.35f;
        const float WeakDark = 0.25f;
        // The flash at going off: short and faint, so the picture never goes white.
        const float FinisherFlashSeconds = 0.04f;
        const float FinisherFlashAlpha = 0.22f;
        const float WeakFinisherFlashAlpha = 0.14f;
        // How strongly a finisher's blow burns its (arena-wide) shape where an ordinary blow burns at 1.
        const float FinisherBlastStrength = 0.55f;
        const float AfterSeconds = 6;
        const float WeakAfterSeconds = 3;
        // How long after going off the boss may still be seen winding up the same blow (a tick or two behind).
        const float SameWindUp = 0.15f;
        // After the wind-up, how long the first blow may take to land (a leap's flight, a burrow's run) before the
        // frame goes on without it.
        const float LandingWait = 3;
        const float FinisherStop = 0.18f;
        const float WeakStop = 0.12f;
        const float MostDrawBack = 1.7f;
        // Scars of a finisher's blows, and the most pieces and lights one of its effects may lay (Docs/BossFinishers.md
        // 3 한도; the screen's 420 pieces and 12 lights stay).
        public const float FinisherScarSeconds = 6;
        public const int FinisherMostPieces = BossEffects.FinisherMost;
        public const int FinisherMostLights = FxLayers.FinisherMostLights;

        // A boss's colour for its finisher (Docs/BossFinishers.md 4 색).
        public static Color FinisherColor(string boss) => boss switch
        {
            "cave_warden" => new Color(1f, 0.58f, 0.22f),
            "crystal_queen" => new Color(0.55f, 0.85f, 1f),
            "lava_titan" => new Color(1f, 0.42f, 0.1f),
            "void_lord" => new Color(0.62f, 0.3f, 0.95f),
            "tide_serpent" => new Color(0.25f, 0.5f, 1f),
            "antlion" => new Color(0.95f, 0.76f, 0.32f),
            "mad_general" => new Color(0.92f, 0.22f, 0.16f),
            "crown_wraith" => new Color(0.62f, 0.6f, 1f),
            "shrine_samurai" => new Color(1f, 0.6f, 0.78f),
            "vein_eater" => new Color(0.3f, 0.86f, 0.76f),
            "black_knight" => new Color(1f, 0.36f, 0.26f),
            "silk_mother" => new Color(0.52f, 0.92f, 0.36f),
            "gate_twins" => new Color(0.6f, 0.86f, 1f),
            "gate_twins_ember" => new Color(1f, 0.6f, 0.24f),
            "royal_colossus" => new Color(1f, 0.84f, 0.4f),
            "hero_kyle" => new Color(0.98f, 0.8f, 0.6f),
            "void_devourer" => new Color(0.46f, 0.72f, 1f),
            "plague_marshal" => new Color(0.66f, 0.84f, 0.32f),
            "fallen_apostle" => new Color(0.72f, 0.52f, 1f),
            "old_demon_king" => new Color(0.56f, 0.30f, 0.92f),
            _ => new Color(1f, 0.36f, 0.22f),
        };

        static bool IsFinisher(BossAttack attack) => attack != null && attack.Warning == AttackWarning.Strong;

        // A finisher of an earlier phase than the boss's last (2|3 in the sheet): the weaker frame.
        internal static bool IsWeakFinisher(BossAttack attack, BossDefinition boss)
        {
            if (attack == null || boss == null) return false;
            int last = Mathf.Max(1, boss.PhaseCount);
            foreach (int phase in attack.Phases) if (phase < last) return true;
            return false;
        }

        // Whether a landing blow is a finisher's: the boss in view's attack, or what a staged warning was laid as.
        bool FinisherBlow(HazardState hazard)
        {
            var attack = AttackOf(hazard);
            if (attack == null && hazard.Id >= StagedIds)
            {
                var (boss, id) = BlowOf(hazard);
                if (boss != null) attack = _client.BossAttackOf(boss, id);
            }
            return IsFinisher(attack);
        }

        // Once a frame, after the bodies are placed: the beat the frame is at, the dark, the glow, the music.
        void UpdateFinisher(float deltaTime)
        {
            var active = ActiveBoss;
            // From its name (BossState.Announce, the host's second standing still) through its telegraph (2026-11-29).
            bool gathering = active is EntityView boss && (boss.BossState == BossState.Announce || boss.BossState == BossState.Telegraph) && IsFinisher(boss.BossAttack);
            // Its landing told before the boss's telegraph is seen to end (F3 web check): the same wind-up a moment
            // after it went off is not another gathering (a later run of it comes no sooner than SameWindUp after).
            if (gathering && (FinisherStage == FinisherBeat.Release || FinisherStage == FinisherBeat.After)
                && _finisherAttack == active.Value.BossAttack && _finisherBody == active.Value.Id && Time.time - _finisherReleased < SameWindUp)
                gathering = false;
            // A remembered charge's later runs (boost recall, finisher review B) are its blows, not another gathering.
            if (gathering && (FinisherStage == FinisherBeat.Release || FinisherStage == FinisherBeat.After)
                && _finisherAttack == active.Value.BossAttack && _finisherBody == active.Value.Id && active.Value.BossAttack.Recall)
                gathering = false;
            // One with a place of its own (WorldView.Ultimate.cs) goes on for seconds after its first blow: all of it is
            // gathering, and it goes off once, as the last of it lands.
            TrackUltimates(active);
            if (SceneNow != null) gathering = true;
            if (gathering)
            {
                var view = active.Value;
                if (FinisherStage != FinisherBeat.Gather || _finisherAttack != view.BossAttack || _finisherBody != view.Id)
                {
                    FinisherStage = FinisherBeat.Gather;
                    _finisherAttack = view.BossAttack;
                    _finisherBody = view.Id;
                    _finisherAt = Time.time;
                    _finisherWound = -1;
                    _finisherTelegraph = SceneSeconds(view) is float whole ? whole + (view.BossState == BossState.Announce ? World.AnnounceSeconds : 0) : (_others.TryGetValue(view.Id, out var b) ? TelegraphOf(b, view.BossAttack) : Mathf.Max(0.1f, view.BossAttack.Telegraph))
                        + (view.BossState == BossState.Announce ? World.AnnounceSeconds : 0);
                    FinisherBoss = view.Boss.Id;
                    FinisherWeak = IsWeakFinisher(view.BossAttack, view.Boss);
                    Hear(Sound.FinisherGather, new Vector3(view.Position.X, view.Position.Y, 0), FinisherWeak ? 0.7f : 1);
                }
                _finisherFocus = ArenaFocus(view.Position);
                _finisherFocused = true;
                OwnGather(view, Mathf.Clamp01((Time.time - _finisherAt) / _finisherTelegraph));
            }
            else if (FinisherStage == FinisherBeat.Gather)
            {
                // Wound up: waiting for its first blow to land (FinisherLanded), but not for ever.
                if (_finisherWound < 0) _finisherWound = Time.time;
                // A warning of it gone from the floor since it wound up has landed, even where no landing was told
                // (2026-11-29: the samurai's thousand flashes on the PC check never set it off).
                foreach (var pair in _landed)
                {
                    var state = pair.Value.State;
                    if (pair.Value.Time < _finisherWound - 0.2f || !state.Harmful || state.Warning == AttackWarning.Safe || AttackOf(state) != _finisherAttack || SceneHolds(state)) continue;
                    GoOff(new Vector3(state.Position.X, state.Position.Y, 0), true, Mathf.Atan2(state.Direction.Y, state.Direction.X) * Mathf.Rad2Deg);
                    break;
                }
                // Walls of water lay no warning that lands (F3, the ghost cavalry): they go off as they set out.
                if (FinisherStage == FinisherBeat.Gather && _finisherAttack?.Shape == AttackShape.Wave && active is EntityView rider)
                    GoOff(new Vector3(_finisherFocus.x, _finisherFocus.y, 0), true, FinisherWay(rider));
                // None landed (a counter stance not struck, the boss broken off): the after, with nothing set off.
                if (Time.time - _finisherWound > LandingWait)
                {
                    FinisherStage = FinisherBeat.After;
                    _finisherReleased = Time.time - 0.6f;
                }
            }
            float since = Time.time - _finisherAt;
            float after = FinisherWeak ? WeakAfterSeconds : AfterSeconds;
            if (FinisherStage == FinisherBeat.Release && Time.time - _finisherReleased > 0.35f) FinisherStage = FinisherBeat.After;
            if (FinisherStage == FinisherBeat.After && Time.time - _finisherReleased > after) FinisherStage = FinisherBeat.None;
            // The boss gone (killed, left behind) ends it at once.
            if (active == null && FinisherStage == FinisherBeat.Gather) FinisherStage = FinisherBeat.None;

            // How strongly the frame holds: in over the first half second of the wind-up, full until it goes off, out
            // over a second and a half of the after.
            float weight = FinisherStage switch
            {
                FinisherBeat.Gather => Mathf.Clamp01(since / 0.5f),
                FinisherBeat.Release => 1,
                FinisherBeat.After => 1 - Mathf.Clamp01((Time.time - _finisherReleased - 0.6f) / 1.5f),
                _ => 0,
            };
            weight = weight * weight * (3 - 2 * weight);
            // A place of its own is the dark already, and may have a song of its own.
            var scene = FinisherScene;
            float dark = scene != null ? scene.Dark : FinisherWeak ? WeakDark : FinisherDark;
            float fill = FinisherStage == FinisherBeat.Gather ? Mathf.Lerp(0.4f, 1, Mathf.Clamp01(since / _finisherTelegraph)) : 1;
            FinisherDim = FinisherStage == FinisherBeat.None ? 0 : dark * weight * fill;
            if (FinisherDim > 0) Dim(FinisherDim, FinisherColor(FinisherBoss));
            MusicLowered = scene?.Song > 0 ? 1 : Mathf.Lerp(1, FinisherWeak ? 0.55f : 0.35f, weight);
            // The view draws back only while the frame is on and motion is allowed.
            float target = Settings.ReduceMotion || !_finisherFocused ? 0 : weight;
            _drawBack = Mathf.MoveTowards(_drawBack, target, deltaTime * 3);
            if (FinisherStage == FinisherBeat.None && _drawBack <= 0) _finisherFocused = false;
            ViewScale = Mathf.Max(WhaleFit(deltaTime), Mathf.Lerp(1, DrawBackFit(), _drawBack));

            // The boss glows white as it gathers itself.
            if (FinisherStage == FinisherBeat.Gather && active is EntityView glowing && _others.TryGetValue(glowing.Id, out var body) && body.Glow != null && body.FlashTime <= 0)
            {
                float heat = Mathf.Clamp01(since / _finisherTelegraph) * (0.35f + 0.15f * Mathf.Abs(Mathf.Sin(Time.time * 10)));
                // The whale keeps its stars: a fainter light over so large a body, and none once its breath is out.
                if (glowing.Boss?.Id == WhaleId) heat = BreathOf() != null ? 0 : heat * 0.4f;
                // Over the whole of such a one it would be a white shape: only just before the last of it.
                if (scene != null) heat *= 0.5f * Mathf.Clamp01((since - _finisherTelegraph + 1) / 1);
                var glow = body.Glow.color;
                body.Glow.color = new Color(1, 1, 1, Mathf.Max(glow.a, heat));
            }
            DrawUltimates();
        }

        // A blow of a finisher landing: the first sets it off.
        void FinisherLanded(HazardState hazard)
        {
            if (SceneHolds(hazard)) return;
            // A procession's lances land one by one while it still winds up (boost heralds, finisher review B): the
            // frame holds through them and goes off as the wind-up ends.
            if (ActiveBoss is EntityView throwing && throwing.BossState == BossState.Telegraph && throwing.BossAttack?.Heralds > 0) return;
            if (FinisherStage == FinisherBeat.Gather) GoOff(FinisherScene != null ? _finisherFocus : new Vector3(hazard.Position.X, hazard.Position.Y, 0), true, Mathf.Atan2(hazard.Direction.Y, hazard.Direction.X) * Mathf.Rad2Deg);
        }

        // Any blow of the gathering boss once its wind-up is over (one whose landing is no warning's, as the
        // samurai's thousand flashes): it goes off where the boss stands.
        void FinisherImpact(int source)
        {
            if (FinisherStage != FinisherBeat.Gather || _finisherWound < 0 || source != _finisherBody || FinisherScene != null) return;
            var at = _others.TryGetValue(source, out var body) ? body.Position : _finisherFocus;
            GoOff(at, true, ActiveBoss is EntityView view ? Mathf.Atan2(view.Facing.Y, view.Facing.X) * Mathf.Rad2Deg : 270);
        }

        void GoOff(Vector3 at, bool light, float way)
        {
            FinisherStage = FinisherBeat.Release;
            _finisherReleased = Time.time;
            FinisherReleases++;
            var color = FinisherColor(FinisherBoss);
            bool motion = !Settings.ReduceMotion;
            if (motion && Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, FinisherWeak ? WeakStop : FinisherStop);
            if (motion) ScreenFlash(new Color(color.r, color.g, color.b, FinisherWeak ? WeakFinisherFlashAlpha : FinisherFlashAlpha), FinisherFlashSeconds);
            if (motion) _shake = Mathf.Max(_shake, FinisherWeak ? 0.3f : 0.45f);
            Hear(Sound.FinisherRelease, at, FinisherWeak ? 0.75f : 1);
            // The whole room lit for a moment.
            if (light) _blastLights.Add((new Vec2(at.x, at.y), 9, new Rgba((int)(color.r * 255), (int)(color.g * 255), (int)(color.b * 255)), Time.time));
            OwnRelease(at, way);
            FinisherScene?.End(true);
        }

        // ---- a boss's own effects on the beats (F2) ----

        // Where one of a boss's own finisher effects is laid: round its heart (Lift tiles over its feet), at its feet,
        // at the arena's middle, or where the finisher's first blow landed.
        enum FxAt : byte { Heart, Feet, Middle, Landing }

        // A boss's own finisher: what it draws while it gathers, going off and after; where; how far each reaches
        // (tiles, 0 the arena's radius); Count as BossFx's comment says; how long after going off the after starts.
        readonly struct OwnFinisher
        {
            public readonly BossFx Gather, Release, After;
            public readonly FxAt GatherAt, ReleaseAt;
            public readonly float GatherSize, ReleaseSize, AfterSize, Lift, AfterDelay, Turn;
            public readonly int Count;

            public OwnFinisher(BossFx gather, FxAt gatherAt, float gatherSize, BossFx release, FxAt releaseAt, float releaseSize, BossFx after, float afterSize,
                int count = 0, float lift = 0, float afterDelay = 0.5f, float turn = 0)
            {
                Turn = turn;
                (Gather, GatherAt, GatherSize, Release, ReleaseAt, ReleaseSize, After, AfterSize) = (gather, gatherAt, gatherSize, release, releaseAt, releaseSize, after, afterSize);
                (Count, Lift, AfterDelay) = (count, lift, afterDelay);
            }
        }

        // Each boss's (Docs/BossFinishers.md 4 표). A phase 2 finisher (weak) has the picture of the phase 3 one it
        // teaches, fainter and smaller. The eight legs and the quake are plain heavy blows since 2026-11-29 (one finisher
        // a phase); their pictures are kept for the thread drop and the burrow, which never set them off themselves.
        static OwnFinisher? OwnOf(string boss, string attack) => (boss, attack) switch
        {
            ("lava_titan", "fire_rain") => new OwnFinisher(BossFx.TitanGather, FxAt.Heart, 5, BossFx.TitanEruption, FxAt.Feet, 6, BossFx.TitanCooling, 4, count: 6, lift: 1.3f),
            ("cave_warden", "core_burst") => new OwnFinisher(BossFx.WardenGather, FxAt.Heart, 4, BossFx.WardenBurst, FxAt.Feet, 0, BossFx.WardenScorch, 6, lift: 1),
            ("antlion", "maw") => new OwnFinisher(BossFx.AntlionGather, FxAt.Middle, 0, BossFx.AntlionMaw, FxAt.Middle, 4, BossFx.AntlionFunnel, 5),
            ("crystal_queen", "shard_hail") => new OwnFinisher(BossFx.QueenGather, FxAt.Feet, 0, BossFx.QueenStars, FxAt.Landing, 3, BossFx.QueenBloom, 3, count: 6),
            // A band lies across the way they fall one after another (World.LayBands): Dir turned to that way.
            ("mad_general", "meteors") => new OwnFinisher(BossFx.GeneralGather, FxAt.Feet, 0, BossFx.GeneralVolley, FxAt.Middle, 0, BossFx.GeneralEmbers, 0, count: 5, turn: -90),
            ("black_knight", "judgement") => new OwnFinisher(BossFx.KnightGather, FxAt.Heart, 3, BossFx.KnightJudgement, FxAt.Feet, 7, BossFx.KnightRift, 7, lift: 1.4f),
            ("black_knight", "leap") => OwnOf(boss, "judgement"),
            // The ougi's second cut (finisher review B: round itself, then all but its side) has its picture too.
            ("shrine_samurai", "ougi_ring") => OwnOf(boss, "ougi"),
            ("shrine_samurai", "ougi") => new OwnFinisher(BossFx.SamuraiGather, FxAt.Feet, 8, BossFx.SamuraiFlash, FxAt.Feet, 8, BossFx.SamuraiPetals, 8, count: 9, afterDelay: 0.3f),
            // The twins' two borrow others' pictures (Docs/Bosses.md 쌍둥이): the queen's stars for the mirrors' light, the
            // knight's judgement for the vow at the gate.
            ("gate_twins", "frost_mirror") => new OwnFinisher(BossFx.QueenGather, FxAt.Feet, 0, BossFx.QueenStars, FxAt.Landing, 3, BossFx.QueenBloom, 3, count: 6),
            ("gate_twins", "door_vow") => new OwnFinisher(BossFx.KnightGather, FxAt.Middle, 3, BossFx.KnightJudgement, FxAt.Middle, 7, BossFx.KnightRift, 7, lift: 1.4f),
            // The colossus's two: the hours lit until the hands meet, the bell over the hall, the face left with its hands
            // stopped; when it stops time (count 1) the hours go cold.
            ("royal_colossus", "noon_bell") => new OwnFinisher(BossFx.ColossusHours, FxAt.Heart, 4, BossFx.ColossusToll, FxAt.Feet, 0, BossFx.ColossusStopped, 6, lift: 2.4f),
            ("royal_colossus", "time_stop") => new OwnFinisher(BossFx.ColossusHours, FxAt.Heart, 4, BossFx.ColossusToll, FxAt.Feet, 0, BossFx.ColossusStopped, 6, count: 1, lift: 2.4f),
            // Kyle's two: the mist drawn in, one stroke, the mist parted; the red day, seven beats, the dawn.
            ("hero_kyle", "flash") => new OwnFinisher(BossFx.KyleMist, FxAt.Feet, 0, BossFx.KyleFlash, FxAt.Feet, 0, BossFx.KyleParted, 0),
            ("hero_kyle", "last_day") => new OwnFinisher(BossFx.KyleDusk, FxAt.Heart, 0, BossFx.KyleSeven, FxAt.Middle, 0, BossFx.KyleDawn, 0, count: 7, lift: 1.3f, afterDelay: 3.5f),
            // The marshal's two: the spores of the whole floor, burst and come down; the edge of the room, broken in.
            ("plague_marshal", "plague_banner") => new OwnFinisher(BossFx.PlagueSpores, FxAt.Feet, 0, BossFx.PlagueRot, FxAt.Feet, 0, BossFx.PlagueFlakes, 0, afterDelay: 0.7f),
            ("plague_marshal", "rat_flood") => new OwnFinisher(BossFx.FloodGather, FxAt.Middle, 0, BossFx.FloodRelease, FxAt.Middle, 0, BossFx.FloodAfter, 0),
            // The apostle's two: the sky full of feathers and his coming down with the last of them; the name.
            ("fallen_apostle", "fallen_rain") => new OwnFinisher(BossFx.ApostleVigil, FxAt.Middle, 0, BossFx.ApostleFallen, FxAt.Middle, 0, BossFx.ApostlePlumes, 0, afterDelay: 0.4f),
            ("fallen_apostle", "nameless_judgment") => new OwnFinisher(BossFx.ApostleName, FxAt.Middle, 0, BossFx.ApostleSentence, FxAt.Middle, 0, BossFx.ApostleErased, 0, afterDelay: 0.7f),
            // The devourer's two borrow the void lord's, whose void it swims in.
            ("void_devourer", "star_breath") => new OwnFinisher(BossFx.VoidGather, FxAt.Feet, 6, BossFx.VoidCollapse, FxAt.Feet, 3, BossFx.VoidStardust, 5),
            ("void_devourer", "world_swallow") => new OwnFinisher(BossFx.VoidGather, FxAt.Middle, 9, BossFx.VoidCollapse, FxAt.Middle, 7, BossFx.VoidStardust, 7),
            // The mirror crown gathers in his chest and falls as lances where they stood; the night comes in over the hall from
            // its middle, and the morning after it (WorldView.OldDemonKing.cs draws the lances, the dark and the lantern).
            ("old_demon_king", "mirror_crown") => new OwnFinisher(BossFx.DemonCrown, FxAt.Heart, 0, BossFx.DemonLance, FxAt.Landing, 2.8f, BossFx.DemonAsh, 0, afterDelay: 2.4f),
            ("old_demon_king", "dawn") => new OwnFinisher(BossFx.DemonDusk, FxAt.Middle, 0, BossFx.DemonNight, FxAt.Middle, 0, BossFx.DemonDawn, 0, afterDelay: 4.9f),
            ("tide_serpent", "tsunami") => new OwnFinisher(BossFx.SerpentGather, FxAt.Middle, 0, BossFx.SerpentTsunami, FxAt.Middle, 0, BossFx.SerpentFoam, 0),
            ("silk_mother", "eight_legs") => new OwnFinisher(BossFx.SilkLegsGather, FxAt.Feet, 3, BossFx.SilkLegs, FxAt.Feet, 8.5f, BossFx.SilkLegsVenom, 8.5f, count: 8),
            ("silk_mother", "thread_drop") => OwnOf(boss, "eight_legs"),
            ("silk_mother", "web_burst") => new OwnFinisher(BossFx.SilkWebGather, FxAt.Feet, 0, BossFx.SilkWebBurst, FxAt.Feet, 0, BossFx.SilkWebShreds, 0),
            ("silk_mother", "silk_net") => OwnOf(boss, "web_burst"),
            ("vein_eater", "cave_in") => new OwnFinisher(BossFx.VeinCaveGather, FxAt.Feet, 0, BossFx.VeinCaveIn, FxAt.Landing, 4, BossFx.VeinCaveRubble, 3, count: 3),
            ("vein_eater", "quake") => new OwnFinisher(BossFx.VeinQuakeGather, FxAt.Feet, 3, BossFx.VeinQuake, FxAt.Landing, 5, BossFx.VeinQuakeScar, 4),
            ("vein_eater", "burrow") => OwnOf(boss, "quake"),
            ("void_lord", "black_holes") => new OwnFinisher(BossFx.VoidGather, FxAt.Feet, 6, BossFx.VoidCollapse, FxAt.Landing, 2.5f, BossFx.VoidStardust, 2.5f, count: 3),
            ("crown_wraith", "storm_brand") => new OwnFinisher(BossFx.WraithGather, FxAt.Middle, 0, BossFx.WraithBolt, FxAt.Landing, 3, BossFx.WraithScorch, 2.5f, count: 2),
            // F3 (2026-11-29, Docs/BossFinishers.md 2): the nine second phase finishers, each with the picture of the last
            // phase's it teaches (fainter: Weak). The swallow comes up where its mound stopped, not in the middle.
            ("cave_warden", "rockfall") => OwnOf(boss, "core_burst"),
            ("crystal_queen", "prison") => OwnOf(boss, "shard_hail"),
            ("lava_titan", "rift") => OwnOf(boss, "fire_rain"),
            ("void_lord", "event_collapse") => OwnOf(boss, "black_holes"),
            ("tide_serpent", "abyss_roar") => OwnOf(boss, "tsunami"),
            ("antlion", "swallow") => new OwnFinisher(BossFx.AntlionGather, FxAt.Feet, 4, BossFx.AntlionMaw, FxAt.Landing, 3, BossFx.AntlionFunnel, 3),
            ("mad_general", "ghost_cavalry") => OwnOf(boss, "meteors"),
            ("crown_wraith", "procession") => OwnOf(boss, "storm_brand"),
            ("shrine_samurai", "renka") => OwnOf(boss, "ougi"),
            _ => null,
        };

        // How much smaller a phase 2 finisher's picture is.
        const float WeakFxSize = 0.7f;

        float FxReach(float tiles) => (tiles > 0 ? tiles : _client.ArenaRadius > 0 ? _client.ArenaRadius : 10) * Ppu * (FinisherWeak ? WeakFxSize : 1);

        // The way the gathering finisher's first warning on the floor faces (degrees), else the boss's.
        float FinisherWay(EntityView boss)
        {
            foreach (var mark in _marks.Values)
                if (AttackOf(mark.State) == _finisherAttack) return Mathf.Atan2(mark.State.Direction.Y, mark.State.Direction.X) * Mathf.Rad2Deg;
            return Mathf.Atan2(boss.Facing.Y, boss.Facing.X) * Mathf.Rad2Deg;
        }

        // The devourer draws in the lord's void in its own blue (BossEffects.VoidOwn).
        static FxRamp OwnRamp(string boss) => boss == "void_devourer" ? FxRamp.Night : default;

        // While it gathers: drawn each frame.
        void OwnGather(EntityView boss, float progress)
        {
            if (!Feel.Bits) return;
            // The place itself is what gathers; anything more round the arena would lie over its warnings.
            if (FinisherScene != null)
            {
                FinisherOwnGather++;
                return;
            }
            if (!(OwnOf(FinisherBoss, _finisherAttack?.Id) is OwnFinisher own)) return;
            FinisherOwnGather++;
            var feet = new Vector3(boss.Position.X, boss.Position.Y, 0);
            var at = own.GatherAt == FxAt.Middle ? new Vector3(_finisherFocus.x, _finisherFocus.y, 0) : feet + new Vector3(0, own.GatherAt == FxAt.Heart ? own.Lift : 0, 0);
            _bossDraws.Add((own.Gather, new BossContext
            {
                Size = FxReach(own.GatherSize), Inner = FxReach(0), Progress = progress, Seed = boss.Id & 0xFFFF, Dir = FinisherWay(boss) + own.Turn, Count = own.Count, Weak = FinisherWeak, Ramp = OwnRamp(FinisherBoss),
            }, at));
        }

        // Going off, and what it leaves: at the boss's feet, the arena's middle or where the blow landed.
        void OwnRelease(Vector3 landed, float way)
        {
            // One with a place of its own may leave these out and do it all at its end (UltimateScene.Ends).
            if (FinisherScene != null && OwnOf(FinisherBoss, _finisherAttack?.Id) == null)
            {
                FinisherOwnRelease++;
                FinisherOwnAfter++;
                return;
            }
            if (!(OwnOf(FinisherBoss, _finisherAttack?.Id) is OwnFinisher own) || !_others.TryGetValue(_finisherBody, out var body)) return;
            var at = own.ReleaseAt == FxAt.Middle ? new Vector3(_finisherFocus.x, _finisherFocus.y, 0) : own.ReleaseAt == FxAt.Landing ? landed : body.Position;
            var context = new BossContext { Size = FxReach(own.ReleaseSize), Inner = FxReach(0), Dir = way + own.Turn, Count = own.Count, Weak = FinisherWeak, Ramp = OwnRamp(FinisherBoss) };
            AddBossFx(own.Release, at, context);
            context.Size = FxReach(own.AfterSize);
            AddBossFx(own.After, at, context, -own.AfterDelay);
            // The after on the same seed as its going off (where the arrows struck is where they stand after).
            int n = _bossFx.Count;
            if (n >= 2 && _bossFx[n - 1].Fx == own.After && _bossFx[n - 2].Fx == own.Release) _bossFx[n - 1].Context.Seed = _bossFx[n - 2].Context.Seed;
            FinisherOwnRelease++;
            FinisherOwnAfter++;
        }

        static bool IsFinisherFx(BossFx fx) => fx >= BossFx.TitanGather;

        // The pieces and lights one of a boss's own finisher effects laid this frame (DrawBossFx).
        void CountFinisherFx(BossFx fx, List<FxStamp> stamps)
        {
            if (!IsFinisherFx(fx)) return;
            int lights = 0;
            foreach (var stamp in stamps) if (stamp.Shape == FxShape.Light) lights++;
            FinisherOwnPieces = Mathf.Max(FinisherOwnPieces, Pieces(stamps));
            FinisherOwnLights = Mathf.Max(FinisherOwnLights, lights);
        }

        // The middle of the arena or the lair the boss stands in (where the view draws back to), else the boss.
        Vector3 ArenaFocus(Vec2 boss)
        {
            var ground = _client.GroundAt(boss);
            var at = ground != null && ground.Holds(boss, 2) ? ground.Middle : boss;
            return new Vector3(at.X, at.Y, 0);
        }

        // How far the view must draw back to hold the whole arena round its middle, on the shorter side of the screen.
        float DrawBackFit()
        {
            float half = _camera.orthographicSize / Mathf.Max(0.01f, ViewScale);
            float shorter = Mathf.Min(half, half * _camera.aspect);
            float radius = _client.ArenaRadius > 0 ? _client.ArenaRadius : 10;
            return Mathf.Clamp((radius + 0.8f) / Mathf.Max(1, shorter), 1, MostDrawBack);
        }

        // How near the side of the screen the view may leave the player as it draws back to the middle (a lair is wider
        // than the screen).
        const float FocusRoom = 2.5f;

        // Where the view looks while drawn back: toward the middle of the arena, as far as it has drawn back.
        Vector3 FinisherFocus(Vector3 focus)
        {
            if (!_finisherFocused || _drawBack <= 0) return focus;
            var middle = new Vector3(_finisherFocus.x, _finisherFocus.y, focus.z);
            float tall = Mathf.Max(0, _camera.orthographicSize - FocusRoom), wide = Mathf.Max(0, _camera.orthographicSize * _camera.aspect - FocusRoom);
            middle.x = Mathf.Clamp(middle.x, focus.x - wide, focus.x + wide);
            middle.y = Mathf.Clamp(middle.y, focus.y - tall, focus.y + tall);
            return Vector3.Lerp(focus, middle, _drawBack);
        }
    }
}
