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
    // A boss's own effects ride on the three beats (F2, Docs/BossFinishers.md 4): so far the lava titan's.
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
            bool gathering = active is EntityView boss && boss.BossState == BossState.Telegraph && IsFinisher(boss.BossAttack);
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
                    _finisherTelegraph = _others.TryGetValue(view.Id, out var b) ? TelegraphOf(b, view.BossAttack) : Mathf.Max(0.1f, view.BossAttack.Telegraph);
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
            float dark = FinisherWeak ? WeakDark : FinisherDark;
            float fill = FinisherStage == FinisherBeat.Gather ? Mathf.Lerp(0.4f, 1, Mathf.Clamp01(since / _finisherTelegraph)) : 1;
            FinisherDim = FinisherStage == FinisherBeat.None ? 0 : dark * weight * fill;
            if (FinisherDim > 0) Dim(FinisherDim, FinisherColor(FinisherBoss));
            MusicLowered = Mathf.Lerp(1, FinisherWeak ? 0.55f : 0.35f, weight);
            // The view draws back only while the frame is on and motion is allowed.
            float target = Settings.ReduceMotion || !_finisherFocused ? 0 : weight;
            _drawBack = Mathf.MoveTowards(_drawBack, target, deltaTime * 3);
            if (FinisherStage == FinisherBeat.None && _drawBack <= 0) _finisherFocused = false;
            ViewScale = Mathf.Lerp(1, DrawBackFit(), _drawBack);

            // The boss glows white as it gathers itself.
            if (FinisherStage == FinisherBeat.Gather && active is EntityView glowing && _others.TryGetValue(glowing.Id, out var body) && body.Glow != null && body.FlashTime <= 0)
            {
                float heat = Mathf.Clamp01(since / _finisherTelegraph) * (0.35f + 0.15f * Mathf.Abs(Mathf.Sin(Time.time * 10)));
                var glow = body.Glow.color;
                body.Glow.color = new Color(1, 1, 1, Mathf.Max(glow.a, heat));
            }
        }

        // A blow of a finisher landing: the first sets it off.
        void FinisherLanded(HazardState hazard)
        {
            if (FinisherStage == FinisherBeat.Gather) GoOff(new Vector3(hazard.Position.X, hazard.Position.Y, 0), true);
        }

        // Any blow of the gathering boss once its wind-up is over (one whose landing is no warning's, as the
        // samurai's thousand flashes): it goes off where the boss stands.
        void FinisherImpact(int source)
        {
            if (FinisherStage != FinisherBeat.Gather || _finisherWound < 0 || source != _finisherBody) return;
            var at = _others.TryGetValue(source, out var body) ? body.Position : _finisherFocus;
            GoOff(at, true);
        }

        void GoOff(Vector3 at, bool light)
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
            OwnRelease();
        }

        // ---- a boss's own effects on the beats (F2) ----

        // While it gathers: drawn each frame round the boss.
        void OwnGather(EntityView boss, float progress)
        {
            if (FinisherWeak || !Feel.Bits) return;
            var feet = new Vector3(boss.Position.X, boss.Position.Y, 0);
            switch (FinisherBoss)
            {
                case "lava_titan":
                    // Lava's heat drawn in to its heart from five tiles round.
                    _bossDraws.Add((BossFx.TitanGather, new BossContext { Size = 5 * Ppu, Progress = progress, Seed = boss.Id & 0xFFFF }, feet + new Vector3(0, 1.3f, 0)));
                    FinisherOwnGather++;
                    break;
            }
        }

        // Going off: at the boss's feet, and what it leaves after.
        void OwnRelease()
        {
            if (FinisherWeak || !_others.TryGetValue(_finisherBody, out var body)) return;
            var feet = body.Position;
            switch (FinisherBoss)
            {
                case "lava_titan":
                    AddBossFx(BossFx.TitanEruption, feet, new BossContext { Size = 6 * Ppu, Count = 6 });
                    AddBossFx(BossFx.TitanCooling, feet, new BossContext { Size = 4 * Ppu }, -0.5f);
                    FinisherOwnRelease++;
                    FinisherOwnAfter++;
                    break;
            }
        }

        static bool IsFinisherFx(BossFx fx) => fx == BossFx.TitanGather || fx == BossFx.TitanEruption || fx == BossFx.TitanCooling;

        // The pieces and lights one of a boss's own finisher effects laid this frame (DrawBossFx).
        void CountFinisherFx(BossFx fx, List<FxStamp> stamps)
        {
            if (!IsFinisherFx(fx)) return;
            int lights = 0;
            foreach (var stamp in stamps) if (stamp.Shape == FxShape.Light) lights++;
            FinisherOwnPieces = Mathf.Max(FinisherOwnPieces, Pieces(stamps));
            FinisherOwnLights = Mathf.Max(FinisherOwnLights, lights);
        }

        // The middle of the arena the boss stands in (where the view draws back to), else the boss.
        Vector3 ArenaFocus(Vec2 boss)
        {
            var arenas = _client.Arenas;
            for (int i = 0; i < arenas.Count; i++)
                if (Vec2.Distance(boss, arenas[i]) <= _client.ArenaRadius + 2) return new Vector3(arenas[i].X, arenas[i].Y, 0);
            return new Vector3(boss.X, boss.Y, 0);
        }

        // How far the view must draw back to hold the whole arena round its middle, on the shorter side of the screen.
        float DrawBackFit()
        {
            float half = _camera.orthographicSize / Mathf.Max(0.01f, ViewScale);
            float shorter = Mathf.Min(half, half * _camera.aspect);
            float radius = _client.ArenaRadius > 0 ? _client.ArenaRadius : 10;
            return Mathf.Clamp((radius + 0.8f) / Mathf.Max(1, shorter), 1, MostDrawBack);
        }

        // Where the view looks while drawn back: toward the middle of the arena, as far as it has drawn back.
        Vector3 FinisherFocus(Vector3 focus)
        {
            if (!_finisherFocused || _drawBack <= 0) return focus;
            var middle = new Vector3(_finisherFocus.x, _finisherFocus.y, focus.z);
            return Vector3.Lerp(focus, middle, _drawBack);
        }
    }
}
