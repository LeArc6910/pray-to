using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The monk, the warden, the bard and the chronomancer (Docs/ClassW2): each skill's own effect. The monk's is gold
    // ki, fists, palms and steps; the warden's pale blue panes of glass and paper charms; the bard's violet notes and
    // rings of sound; the chronomancer's sand, clock faces and things held still. Functions of time alone.
    static partial class SkillFx
    {
        static readonly HashSet<string> W2b = new HashSet<string>
        {
            "flurry_fist", "deflect", "beckon", "afterimage_step", "redirect", "iron_mountain", "whirlwind_kick", "collapse_fist", "ki_wave", "flow_stance",
            "ki_burst", "hundred_fists", "shadowless_step",
            "ward_bolt", "protect_sign", "raise_barrier", "recall_wards", "reflect_veil", "seal_circle", "drawing_ward", "resonance", "ward_burst", "dual_ward",
            "guardian_circle", "sanctuary", "net_of_heaven",
            "sound_note", "war_song", "guard_song", "gale_song", "calm_song", "discord", "lullaby", "encore", "echo", "ballad", "harmony", "grand_chorus", "requiem",
            "time_bolt", "haste", "rewind", "slow_field", "afterimage", "stasis", "time_leap", "premonition", "aging", "hourglass", "haste_field", "time_stop",
            "regression",
        };

        static readonly HashSet<string> W2bLooping = new HashSet<string>
        {
            "deflect", "redirect", "flow_stance", "war_song", "guard_song", "gale_song", "calm_song", "encore", "ballad", "afterimage",
        };

        // What the world leaves standing where no skill is being used (WorldView.W2b.cs): a ward breaking, the light
        // on whoever bears a sign, a slowing or a quickening field's floor, time stopped round its caster.
        public const string MarkWardBreak = "mark_ward_break", MarkWardSign = "mark_ward_sign", MarkSlowField = "mark_slow_field",
            MarkHasteField = "mark_haste_field", MarkTimeStop = "mark_time_stop";
        // The classes' marks from the snapshot (World.Shown.cs, WorldView.Shown.cs). Those over a head are drawn from the
        // feet lifted by c.Lift (the body's height); a ghost is the body's own picture, lifted to its middle.
        public const string MarkTimeSlowed = "mark_time_slowed", MarkAfterimage = "mark_afterimage", MarkForesight = "mark_foresight",
            MarkTimeTrail = "mark_time_trail", MarkSong = "mark_song", MarkBeat = "mark_beat", MarkAsleep = "mark_asleep", MarkDodge = "mark_dodge",
            MarkSmoke = "mark_smoke", MarkSoul = "mark_soul";
        public const float AfterimageSeconds = 0.5f;
        // How long one drawing of a standing mark lasts: the view draws it again as it ends.
        public const float MarkSeconds = 1f;

        static bool IsMark(string skill) => skill.StartsWith("mark_", StringComparison.Ordinal);

        static bool IsW2b(string skill) => W2b.Contains(skill) || IsMark(skill);

        static float Mark(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            float R = c.Radius;
            switch (skill)
            {
                case MarkWardBreak:
                    // The ward's glass gone: panes thrown out and falling, a cold ring where it stood.
                    Shatter(o, t, 0, Math.Max(14, R * 0.8f), 12, seed);
                    Ring(o, Pane, t, 0, Math.Max(10, R), 1, 0.1f, 0.3f, 0, 0, true);
                    FxLayers.Light(o, Pane, 18, 0.6f * (1 - U(t, 0, 0.3f)), 0, 0, 2);
                    return 0.5f;
                case MarkWardSign:
                {
                    // A sign borne: three panes of the ward going slowly round the body, a glint on it now and then.
                    float turn = t * 120 + seed * 53 % 360;
                    Panes(o, 3, 9, 0.75f, turn, Body - 6);
                    float beat = Frac(t * 2);
                    Put(o, FxShape.Glint, Pane, 5, 0, Cos(turn * 2) * 5, Body + 4 + Sin(turn * 2) * 3, 0.8f * (1 - beat));
                    return MarkSeconds;
                }
                case MarkSlowField:
                {
                    // Slowed ground: a broken ring of sand at its edge creeping backwards, a clock's face on the floor
                    // with its hand going back, and sand hanging in the air, barely falling.
                    Put(o, FxShape.Broken, Hours, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 6, 7 - ((int)(t * 2) & 7)), 0, 0, 0.7f, 0, true);
                    Put(o, FxShape.Edge, Hours, SkillFxArt.Even(2 * R * 0.6f), 1, 0, 0, 0.3f, 0, true);
                    Dial(o, t, 0, 0, 0.55f, 2, 2, true, true);
                    Float(o, FxShape.Dot, Hours, 1, 2, 7, t, 0, MarkSeconds * 2, R * 0.85f, -3, 91, 0, Body + 6, 0.8f);
                    return MarkSeconds;
                }
                case MarkHasteField:
                {
                    // Quickened ground: the ring whole and bright, the clock's hand racing, light running up off it.
                    Put(o, FxShape.Edge, Hours, SkillFxArt.Even(2 * R), 1, 0, 0, 0.75f, 0, true);
                    Put(o, FxShape.Broken, Hours, SkillFxArt.Even(2 * R * 0.7f), SkillFxArt.BrokenFrame(1, 4, (int)(t * 8)), 0, 0, 0.45f, 0, true);
                    Dial(o, t, 0, 0, 0.6f, 2, 12, false, true);
                    Rising(o, Hours, 6, t, 0, MarkSeconds, R * 0.85f, 16, 92);
                    return MarkSeconds;
                }
                case MarkTimeStop:
                {
                    // Time stopped: the clock under the caster with its hand still, the two bars of the pause over it,
                    // and dust hung where it was, not moving at all.
                    Put(o, Sg, Hours, 2, SkillFxArt.SignClock, 0, 0, 0.7f, 0, true);
                    Put(o, Sg, Hours, 1, SkillFxArt.SignPause, 0, Body + 14, 0.6f + 0.3f * Sin(t * 360));
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Rnd(93, i, 1) * 360, far = 14 + 46 * Rnd(93, i, 2);
                        Put(o, FxShape.Dot, Hours, 1, 2, Cos(a) * far, Body + Sin(a) * far * 0.7f, 0.5f + 0.4f * Rnd(93, i, 3));
                    }
                    return MarkSeconds;
                }
                case MarkTimeSlowed:
                {
                    // Slowed by time: a small clock over the head, its hand dragging backwards, sand hanging by it.
                    Dial(o, t, 0, 6, 0.85f, 1, 2, true);
                    Put(o, FxShape.Dot, Hours, 1, 2, 7, 4 + 3 * Sin(t * 90), 0.6f);
                    return MarkSeconds;
                }
                case MarkForesight:
                {
                    // 예지: an open eye over the head, glowing as it watches, a glint now and then.
                    float beat = Frac(t * 1.5f);
                    Put(o, Sg, Hours, 1, SkillFxArt.SignEye, 0, 7 + Sin(t * 180), 0.75f + 0.25f * Sin(t * 360));
                    Put(o, FxShape.Glint, Hours, 3, 0, 5, 10, 0.8f * (1 - beat));
                    return MarkSeconds;
                }
                case MarkAfterimage:
                    // 잔상: the body left behind a moment, in sand, thinning out.
                    Put(o, FxShape.Ghost, Hours, 1, 0, 0, 0, 0.45f * (1 - U(t, 0, AfterimageSeconds)));
                    return AfterimageSeconds;
                case MarkDodge:
                {
                    // A blow turned aside: the body slipped out to either side and gone, a puff of ki at the feet.
                    float u = U(t, 0, 0.35f);
                    Put(o, FxShape.Ghost, Ki, 1, 0, -10 * Out(u), 0, 0.5f * (1 - u));
                    Put(o, FxShape.Ghost, Ki, 1, 0, 10 * Out(u), 0, 0.35f * (1 - u));
                    Put(o, FxShape.Glint, Ki, 5, 0, 0, 2, 0.8f * (1 - u));
                    return 0.4f;
                }
                case MarkTimeTrail:
                {
                    // The way a rewind or a leap took: sand dots along it from the start to here, fading out from the
                    // start, the back sign where it began.
                    float dx = Cos(c.Dir * 57.29578f), dy = Sin(c.Dir * 57.29578f), L = c.Length;
                    int count = Math.Max(3, (int)(L / 6));
                    float fade = 1 - U(t, 0, 0.6f);
                    for (int i = 0; i <= count; i++)
                    {
                        float back = L * i / count;
                        Put(o, FxShape.Dot, Hours, 1, 2, -dx * back, Body - dy * back, fade * (0.9f - 0.5f * i / count), 0, false);
                    }
                    Put(o, Sg, Hours, 1, SkillFxArt.SignBack, -dx * L, Body + 8 - dy * L, fade);
                    Dial(o, t, -dx * L, -dy * L, 0.5f * fade, 1, 10, true, true);
                    return 0.6f;
                }
                case MarkSong:
                    // A song on: notes rising over the head, one or two at a time.
                    Notes(o, Song, Math.Max(2, c.Seed % 2 + 2), t, 0, MarkSeconds, 7, 12, 94, 0, 0);
                    return MarkSeconds;
                case MarkBeat:
                {
                    // Struck on the beat: a bright glint at the body and a ring of sound out from it.
                    float u = U(t, 0, 0.35f);
                    Put(o, FxShape.Glint, Song, 7, 0, 0, Body + 2, 1 - u);
                    Sound(o, Song, t, 0, 16, 0.8f);
                    return 0.35f;
                }
                case MarkAsleep:
                    // Sleeping a lullaby: Z after Z drifting up from the head.
                    Float(o, Sg, Song, 1, SkillFxArt.SignZ, 2, t, 0, MarkSeconds, 3, 10, 95, 3, 0);
                    return MarkSeconds;
                case MarkSmoke:
                {
                    // A smoke cloud as long as it stands: grey puffs swelling over it, one wave after another, its edge
                    // faint on the floor.
                    for (int k = 0; k < 3; k++)
                        Puffs(o, FxRamp.Smoke, 8, t, -0.5f + k * 0.5f, 0.5f + k * 0.5f, R * 0.15f, R * 0.85f, 96 + k * 7, 9, 0.5f, 0, 4, 5);
                    Put(o, FxShape.Broken, FxRamp.Smoke, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 6, (int)(t * 2) & 7), 0, 0, 0.35f, 0, true);
                    return MarkSeconds;
                }
                case MarkSoul:
                {
                    // A soul from a death to the necromancer: a wisp on a curling path, quicker as it nears, a glint as
                    // it arrives.
                    float dx = Cos(c.Dir * 57.29578f), dy = Sin(c.Dir * 57.29578f), L = c.Length;
                    float u = U(t, 0, 0.6f), along = L * u * u;
                    float swing = Sin(u * 180) * 10 * (c.Seed % 2 == 0 ? 1 : -1);
                    float x = dx * along - dy * swing, y = Body + dy * along + dx * swing;
                    if (u < 1)
                    {
                        Put(o, FxShape.Wisp, FxRamp.Soul, 5, (int)(t * 12) & 3, x, y, 0.9f, c.Dir * 57.29578f);
                        Put(o, FxShape.Dot, FxRamp.Soul, 1, 2, x - dx * 5, y - dy * 5, 0.5f);
                    }
                    Put(o, FxShape.Glint, FxRamp.Soul, 5, 0, dx * L, Body + dy * L, In(t, 0.55f, 0.75f) ? 1 - U(t, 0.55f, 0.75f) : 0);
                    return 0.75f;
                }
            }
            return 0;
        }


        static bool W2bLoops(string skill) => W2bLooping.Contains(skill);

        const FxRamp Ki = FxRamp.Gold, Pane = FxRamp.Cold, Song = FxRamp.Violet, Hours = FxRamp.Sand;
        const FxShape Sg = FxShape.Sign;

        // The colour a song is sung in: war red, guard steel, gale green-white, calm green.
        static FxRamp SongOf(string skill) =>
            skill == "war_song" ? FxRamp.Danger : skill == "guard_song" ? FxRamp.Steel : skill == "gale_song" ? FxRamp.Wind : skill == "calm_song" ? FxRamp.Heal : Song;

        // A fist thrown at a place: the fist for a moment, a streak behind it, a glint as it lands.
        static void Punch(List<FxStamp> o, float t, float from, float x, float y, float face, int size = 1)
        {
            if (!In(t, from, from + 0.16f)) return;
            float u = U(t, from, from + 0.16f), back = 8 * (1 - Out(u));
            Put(o, FxShape.Streak, Ki, 10, 1, x - Cos(face) * (back + 7), y - Sin(face) * (back + 7), 0.8f * (1 - u), face);
            Put(o, Sg, Ki, size, SkillFxArt.SignFist, x - Cos(face) * back, y - Sin(face) * back, u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f);
            if (u > 0.4f) Put(o, FxShape.Glint, Ki, 7, 0, x + Cos(face) * 4, y + Sin(face) * 4, 1 - u);
        }

        // Panes of the ward's glass standing round a ring.
        static void Panes(List<FxStamp> o, int count, float radius, float alpha, float turn = 0, float cy = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float a = turn + i * 360f / count;
                Put(o, Sg, Pane, 1, SkillFxArt.SignPane, Cos(a) * radius, cy + 6 + Sin(a) * radius * 0.8f, alpha);
            }
        }

        // Glass breaking: slivers thrown out and falling, a white glint.
        static void Shatter(List<FxStamp> o, float t, float from, float reach, int count, int seed, float cx = 0, float cy = Body)
        {
            if (In(t, from, from + 0.12f)) Put(o, FxShape.Glint, Pane, 11, 2, cx, cy, 1 - U(t, from, from + 0.12f));
            Fly(o, Sg, Pane, 1, SkillFxArt.SignShard, count / 2, t, from, 0.45f, 3, reach, seed, 7, 0, cx, cy);
            Fly(o, Sg, Pane, 1, SkillFxArt.SignSliver, count - count / 2, t, from + 0.02f, 0.4f, 2, reach * 0.8f, seed + 5, 5, 0, cx, cy);
        }

        // Notes drifting up, swaying.
        static void Notes(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float to, float radius, float rise, int seed, float cx = 0, float cy = Body)
        {
            Float(o, Sg, ramp, 1, SkillFxArt.SignNote, (count + 1) / 2, t, from, to, radius, rise, seed, cx, cy);
            Float(o, Sg, ramp, 1, SkillFxArt.SignNotes, count / 2, t, from + 0.05f, to, radius, rise * 0.8f, seed + 9, cx, cy);
        }

        // A ring of sound: thin, quick, and arcs of it thrown out to either side.
        static void Sound(List<FxStamp> o, FxRamp ramp, float t, float from, float radius, float strength = 1)
        {
            if (!In(t, from, from + 0.4f)) return;
            float u = U(t, from, from + 0.4f), far = radius * (0.25f + 0.75f * Out(u));
            Put(o, FxShape.Edge, ramp, SkillFxArt.Even(2 * far), u < 0.4f ? 2 : 1, 0, 0, strength * (1 - u), 0, true);
            for (int i = 0; i < 4; i++)
            {
                float a = 45 + i * 90;
                Put(o, Sg, ramp, 1, SkillFxArt.SignWave, Cos(a) * far * 0.8f, Body + Sin(a) * far * 0.6f, strength * (1 - u), a);
            }
        }

        // A clock's face, its long hand going round (or back).
        static void Dial(List<FxStamp> o, float t, float x, float y, float alpha, int size = 1, float speed = 8, bool back = false, bool ground = false)
        {
            int quarter = (int)(t * speed) & 3;
            Put(o, Sg, Hours, size, SkillFxArt.SignClock + (back ? 3 - quarter : quarter), x, y, alpha, 0, ground);
        }

        // Sand running down.
        static void SandFall(List<FxStamp> o, int count, float t, float from, float to, float radius, int seed, float cx = 0, float cy = Body + 8)
            => Float(o, FxShape.Dot, Hours, 1, 2, count, t, from, to, radius, -14, seed, cx, cy);

        // Lines going straight up: quick time.
        static void Rising(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float to, float radius, float rise, int seed)
        {
            if (!In(t, from, to)) return;
            float span = to - from;
            for (int i = 0; i < count; i++)
            {
                float u = Frac((t - from) / (span * 0.4f) + Rnd(seed, i, 6));
                float a = Rnd(seed, i, 7) * 360, far = radius * (float)Math.Sqrt(Rnd(seed, i, 8));
                Put(o, FxShape.Streak, ramp, 8, 1, Cos(a) * far, 2 + Sin(a) * far * 0.6f + rise * u, 0.9f * (1 - u), 90);
            }
        }

        static float W2bCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (IsMark(skill)) return Mark(skill, c, t, o);
            float R = Math.Min(c.Radius, 80), face = c.Dir * Deg, L = c.Length;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                // ---- 무도가 ----
                case "flurry_fist":
                {
                    // Three fists one after another, a little apart, each landing with a glint.
                    for (int k = 0; k < 3; k++)
                    {
                        float aside = (k - 1) * 5, far = Math.Max(10, R - 6);
                        Punch(o, t, k * 0.08f, dx * far - dy * aside, Body + dy * far + dx * aside, face);
                    }
                    if (In(t, 0.04f, 0.34f)) Put(o, FxShape.Crescent, Ki, SkillFxArt.Step4(R), 60, 0, Body, 0.5f * (1 - U(t, 0.04f, 0.34f)), face);
                    return 0.34f;
                }
                case "deflect":
                {
                    // An open palm set before the body, and the arc it sweeps.
                    if (In(t, 0, 0.4f))
                    {
                        float u = U(t, 0, 0.12f), fade = 1 - U(t, 0.25f, 0.4f);
                        Put(o, Sg, Ki, 1, SkillFxArt.SignPalm, dx * 11 * Out(u), Body + dy * 11 * Out(u), fade);
                        Put(o, FxShape.Crescent, Ki, 16, 140, 0, Body, 0.8f * fade, face - 40 + 80 * Out(u));
                    }
                    Ring(o, Ki, t, 0.05f, 12, 1, 0.1f, 0.25f, 0, Body);
                    return 0.42f;
                }
                case "beckon":
                {
                    // A palm raised and curled twice; rings drawn in from the reach to the monk.
                    if (In(t, 0, 0.6f)) Put(o, Sg, Ki, 2, SkillFxArt.SignPalm, 0, 28 + 2 * (float)Math.Sin(t * 22), 1 - U(t, 0.45f, 0.6f));
                    for (int k = 0; k < 2; k++)
                    {
                        float from = k * 0.18f;
                        if (!In(t, from, from + 0.4f)) continue;
                        float u = U(t, from, from + 0.4f);
                        Put(o, FxShape.Broken, Ki, SkillFxArt.Even(2 * R * (1 - 0.8f * u * u)), SkillFxArt.BrokenFrame(1, 6, k), 0, 0, 0.3f + 0.6f * u, 0, true);
                    }
                    Fly(o, FxShape.Streak, Ki, 8, 1, 8, t, 0, 0.01f, R, R, seed);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45 + 20, u = U(t, 0.05f, 0.45f), far = R * (1 - 0.8f * u);
                        if (In(t, 0.05f, 0.45f)) Put(o, FxShape.Streak, Ki, 8, 1, Cos(a) * far, Body + Sin(a) * far * 0.8f, 0.7f * (1 - u), a + 180);
                    }
                    return 0.65f;
                }
                case "afterimage_step":
                {
                    // Gone and there: gold afterimages left along the way, a step printed under each.
                    for (int k = 0; k < 4; k++)
                    {
                        float at = L * (1 - (k + 0.5f) / 4.5f), from = k * 0.06f;
                        if (In(t, 0, from + 0.3f)) Put(o, FxShape.Ghost, Ki, 1, 0, -dx * at, -dy * at, 0.55f * (1 - U(t, from, from + 0.3f)));
                        if (In(t, 0, from + 0.5f)) Put(o, Sg, Ki, 1, SkillFxArt.SignStep, -dx * at, -dy * at - 1, 0.7f * (1 - U(t, from + 0.1f, from + 0.5f)), 0, true);
                    }
                    Ring(o, Ki, t, 0, 10, 1, 0.08f, 0.2f, 0, 2, true);
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, Ki, 9, 1, 0, Body, 1 - U(t, 0, 0.14f));
                    return 0.7f;
                }
                case "redirect":
                {
                    // Two arcs turning round the body, one behind the other: what comes is led aside.
                    if (In(t, 0, 0.5f))
                    {
                        float turn = 540 * Out(U(t, 0, 0.5f)), fade = 1 - U(t, 0.3f, 0.5f);
                        Put(o, FxShape.Crescent, Ki, 16, 100, 0, Body, fade, face + turn);
                        Put(o, FxShape.Crescent, FxRamp.Steel, 12, 100, 0, Body, 0.8f * fade, face + 180 + turn);
                    }
                    if (In(t, 0, 0.3f)) Put(o, Sg, Ki, 1, SkillFxArt.SignPalm, dx * 9, Body + dy * 9, 1 - U(t, 0.15f, 0.3f));
                    return 0.5f;
                }
                case "iron_mountain":
                {
                    // The shoulder driven in: heavy lines along the way, and where it stops a blunt ring, dust and stones.
                    Puffs(o, FxRamp.Dust, 4, t, 0, 0.45f, 2, 9, seed, 6, 0.55f, -dx * L, -dy * L, 4);
                    if (In(t, 0, 0.22f))
                    {
                        float u = t / 0.22f;
                        for (int i = 0; i < 5; i++)
                        {
                            float along = L * Rnd(seed, i, 11), aside = (i - 2) * 4;
                            Put(o, FxShape.Streak, Ki, 16, 3, -dx * along - dy * aside, Body - dy * along + dx * aside, 1 - u, face);
                        }
                    }
                    if (In(t, 0.02f, 0.3f)) Put(o, FxShape.Crescent, Ki, 20, 150, 0, Body, 1 - U(t, 0.12f, 0.3f), face);
                    FxLayers.Shock(o, Ki, t, 0.04f, 18, dx * 8, dy * 8, 0.3f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 5, t, 0.04f, 16, seed, dx * 8, dy * 8);
                    Puffs(o, FxRamp.Dust, 5, t, 0.04f, 0.6f, 6, 18, seed + 2, 7, 0.55f, dx * 6, dy * 6, 5);
                    return 0.65f;
                }
                case "whirlwind_kick":
                {
                    // A leg swung all the way round, twice: the arc of it, the air dragged after, dust thrown to the reach.
                    if (In(t, 0, 0.42f))
                    {
                        float turn = 720 * U(t, 0, 0.42f), fade = 1 - U(t, 0.3f, 0.42f);
                        Put(o, FxShape.Crescent, Ki, SkillFxArt.Step4(R), 150, 0, Body - 3, fade, face + turn);
                        Put(o, FxShape.Crescent, FxRamp.Wind, SkillFxArt.Step4(R * 0.75f), 120, 0, Body - 3, 0.6f * fade, face + turn - 70);
                        Put(o, Sg, Ki, 1, SkillFxArt.SignStep, Cos(face + turn) * (R - 5), Body - 3 + Sin(face + turn) * (R - 5) * 0.8f, fade);
                    }
                    Ring(o, FxRamp.Dust, t, 0.05f, R, 1, 0.2f, 0.4f, 0, 0, true);
                    Puffs(o, FxRamp.Dust, 6, t, 0.08f, 0.6f, R * 0.5f, R, seed, 6, 0.5f);
                    return 0.6f;
                }
                case "collapse_fist":
                {
                    // One fist brought down: the ground under it splits, a ring, stones.
                    if (In(t, 0, 0.28f))
                    {
                        float u = U(t, 0, A);
                        Put(o, Sg, Ki, 2, SkillFxArt.SignFist, dx * 8, Body + 14 * (1 - u * u) + dy * 8, 1 - U(t, 0.18f, 0.28f));
                        Put(o, FxShape.Streak, Ki, 12, 2, dx * 8, Body + 24 * (1 - u) + dy * 8, 0.7f * (1 - u), -90);
                    }
                    FxLayers.Splits(o, Ki, 5, t, A, 0.7f, R, seed, dx * 6, dy * 6);
                    FxLayers.Shock(o, Ki, t, A, R, 0, 0, 0.32f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 6, t, A, R, seed);
                    if (In(t, A, A + 0.2f)) FxLayers.Light(o, Ki, R, 0.6f * (1 - U(t, A, A + 0.2f)));
                    return 0.75f;
                }
                case "ki_wave":
                {
                    // Both palms thrust out and the ki goes on without them: arcs travelling to the reach, growing.
                    Gather(o, Ki, t, A, 12, 6, seed);
                    if (In(t, A - 0.04f, 0.3f)) Put(o, Sg, Ki, 1, SkillFxArt.SignPalm, dx * 9, Body + dy * 9, 1 - U(t, 0.2f, 0.3f));
                    for (int k = 0; k < 3; k++)
                    {
                        float from = A + k * 0.07f;
                        if (!In(t, from, from + 0.4f)) continue;
                        float u = U(t, from, from + 0.4f), far = 8 + (c.Radius - 16) * Out(u);
                        Put(o, FxShape.Crescent, k == 1 ? FxRamp.Holy : Ki, 12 + 4 * k, 120, dx * far, Body + dy * far, 1 - u * u, face);
                    }
                    if (In(t, A, 0.5f))
                    {
                        float u = U(t, A, 0.5f);
                        for (int i = 0; i < 6; i++)
                        {
                            float along = c.Radius * Rnd(seed, i, 3) * Out(u), aside = (Rnd(seed, i, 4) - 0.5f) * 14;
                            Put(o, FxShape.Streak, Ki, 12, 1, dx * along - dy * aside, Body + dy * along + dx * aside, 0.8f * (1 - u), face);
                        }
                    }
                    if (In(t, A, A + 0.2f)) FxLayers.Light(o, Ki, 18, 0.6f * (1 - U(t, A, A + 0.2f)), dx * 10, dy * 10);
                    return 0.6f;
                }
                case "flow_stance":
                {
                    // The breath drawn in: motes come to the body, a quiet ring settles underfoot.
                    Gather(o, Ki, t, 0.35f, 22, 10, seed);
                    if (In(t, 0.2f, 0.8f)) Put(o, FxShape.Broken, Ki, 24, SkillFxArt.BrokenFrame(1, 3, (int)(t * 6)), 0, 0, 0.7f * U(t, 0.2f, 0.35f) * (1 - U(t, 0.6f, 0.8f)), 0, true);
                    Float(o, FxShape.Wisp, Ki, 3, 0, 4, t, 0.25f, 0.8f, 8, 16, seed, 0, 4);
                    if (In(t, 0.3f, 0.5f)) FxLayers.Light(o, Ki, 16, 0.5f * (1 - U(t, 0.3f, 0.5f)));
                    return 0.85f;
                }
                case "ki_burst":
                {
                    // Everything held let go at once: a white heart, a gold shock to the reach, sparks.
                    Gather(o, Ki, t, A, 16, 8, seed);
                    if (In(t, A, A + 0.14f)) Put(o, FxShape.Glint, FxRamp.Holy, 15, 2, 0, Body, 1 - U(t, A, A + 0.14f));
                    FxLayers.Shock(o, Ki, t, A, R, 0, 0, 0.36f, true);
                    Ring(o, FxRamp.Holy, t, A + 0.04f, R * 0.7f, 2, 0.14f, 0.3f, 0, 0, true);
                    FxLayers.Embers(o, Ki, 12, t, A, R, seed, 0, Body);
                    Fly(o, Sg, Ki, 1, SkillFxArt.SignPalm, 4, t, A, 0.3f, 4, R * 0.8f, seed + 4, 0, 0, 0, Body);
                    if (In(t, A, A + 0.25f)) FxLayers.Light(o, Ki, R, 0.8f * (1 - U(t, A, A + 0.25f)));
                    return 0.6f;
                }
                case "hundred_fists":
                {
                    // More fists than can be counted, all over the front, for most of a second.
                    for (int k = 0; k < 14; k++)
                    {
                        float a = face + (Rnd(seed, k, 2) - 0.5f) * 110, far = R * (0.5f + 0.5f * Rnd(seed, k, 5));
                        Punch(o, t, k * 0.055f, Cos(a) * far, Body + Sin(a) * far * 0.85f, a, k % 5 == 4 ? 2 : 1);
                    }
                    if (In(t, 0, 0.85f)) Put(o, FxShape.Crescent, Ki, SkillFxArt.Step4(R), 110, 0, Body, 0.35f + 0.2f * (float)Math.Sin(t * 40), face);
                    Ring(o, Ki, t, 0.78f, R, 2, 0.1f, 0.25f, dx * R * 0.5f, Body + dy * R * 0.5f);
                    return 1.0f;
                }
                case "shadowless_step":
                {
                    // Seen in six places and in none: afterimages flash about the reach, each with its cut.
                    for (int k = 0; k < 6; k++)
                    {
                        float a = Rnd(seed, k, 1) * 360, far = R * (0.35f + 0.6f * Rnd(seed, k, 2)), from = k * 0.07f;
                        float x = Cos(a) * far, y = Sin(a) * far * 0.8f;
                        if (In(t, from, from + 0.2f)) Put(o, FxShape.Ghost, Ki, 1, 0, x, y, 0.6f * (1 - U(t, from, from + 0.2f)));
                        if (In(t, from + 0.02f, from + 0.16f)) Put(o, FxShape.Crescent, Ki, 12, 120, x, y + Body, 1 - U(t, from + 0.02f, from + 0.16f), a + 150);
                        if (In(t, from, from + 0.4f)) Put(o, Sg, Ki, 1, SkillFxArt.SignStep, x, y - 1, 0.6f * (1 - U(t, from + 0.1f, from + 0.4f)), 0, true);
                    }
                    Ring(o, Ki, t, 0.5f, R, 1, 0.15f, 0.3f, 0, 0, true);
                    return 0.85f;
                }

                // ---- 결계술사 ----
                case "protect_sign":
                {
                    // A charm thrown up, and the pane it becomes set before the one it guards.
                    if (In(t, 0, 0.3f)) Put(o, Sg, Pane, 1, SkillFxArt.SignCharm, 0, Body + 8 + 14 * Out(U(t, 0, 0.2f)), 1 - U(t, 0.2f, 0.3f));
                    if (In(t, 0.18f, 0.7f)) Put(o, Sg, Pane, 2, SkillFxArt.SignPane, 0, Body + 1, U(t, 0.18f, 0.3f) * (1 - U(t, 0.5f, 0.7f)));
                    Ring(o, Pane, t, 0.18f, 14, 1, 0.12f, 0.3f, 0, 0, true);
                    Float(o, FxShape.Plus, Pane, 3, 0, 4, t, 0.2f, 0.7f, 10, 14, seed, 0, 4);
                    return 0.75f;
                }
                case "raise_barrier":
                {
                    // A wall of panes comes up out of the floor before the warden.
                    for (int k = -1; k <= 1; k++)
                    {
                        float from = 0.04f * (k + 1), x = dx * 14 - dy * k * 11, y = dy * 14 + dx * k * 11;
                        if (In(t, from, 0.8f)) Put(o, Sg, Pane, k == 0 ? 2 : 1, SkillFxArt.SignPane, x, y + (k == 0 ? 12 : 7) * Out(U(t, from, from + 0.15f)), 1 - U(t, 0.6f, 0.8f));
                    }
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Streak, Pane, 24, 1, dx * 14, dy * 14, 1 - U(t, 0.2f, 0.5f), face + 90, true);
                    Puffs(o, FxRamp.Mist, 4, t, 0, 0.5f, 8, 16, seed, 6, 0.45f, dx * 10, dy * 10);
                    return 0.85f;
                }
                case "recall_wards":
                {
                    // Every pane out there comes home: glass flying in from all sides, and a ring as they meet.
                    if (In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.3f);
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60 + seed % 60, far = (R + 30) * (1 - Out(u));
                            Put(o, Sg, Pane, 1, i % 2 == 0 ? SkillFxArt.SignPane : SkillFxArt.SignShard, Cos(a) * far, Body + Sin(a) * far * 0.8f, 0.4f + 0.6f * u);
                            Put(o, FxShape.Streak, Pane, 10, 1, Cos(a) * (far + 8), Body + Sin(a) * (far + 8) * 0.8f, 0.6f * (1 - u), a + 180);
                        }
                    }
                    Ring(o, Pane, t, 0.3f, R, 2, 0.12f, 0.3f, 0, 0, true);
                    if (In(t, 0.3f, 0.44f)) Put(o, FxShape.Glint, Pane, 13, 2, 0, Body, 1 - U(t, 0.3f, 0.44f));
                    return 0.65f;
                }
                case "reflect_veil":
                {
                    // A veil of glass all round, turning: what strikes it goes back.
                    if (In(t, 0, 0.8f))
                    {
                        float fade = U(t, 0, 0.1f) * (1 - U(t, 0.6f, 0.8f));
                        Panes(o, 5, R * 0.8f, 0.85f * fade, t * 160);
                        Put(o, FxShape.Edge, Pane, SkillFxArt.Even(2 * R), 1, 0, 0, 0.6f * fade, 0, true);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float from = 0.15f + k * 0.25f;
                        if (In(t, from, from + 0.14f)) Put(o, FxShape.Glint, FxRamp.Holy, 9, 1, Cos(seed + k * 140) * R * 0.8f, Body + Sin(seed + k * 140) * R * 0.6f, 1 - U(t, from, from + 0.14f));
                    }
                    return 0.85f;
                }
                case "seal_circle":
                {
                    // Four charms set at the corners and the circle drawn between them.
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45 + i * 90, from = i * 0.05f;
                        if (In(t, from, 0.9f)) Put(o, Sg, Pane, 1, SkillFxArt.SignCharm, Cos(a) * R * 0.8f, Sin(a) * R * 0.65f + 5 + 12 * (1 - Out(U(t, from, from + 0.12f))), 1 - U(t, 0.7f, 0.9f));
                    }
                    if (In(t, 0.2f, 0.9f))
                    {
                        Put(o, FxShape.Rune, Pane, SkillFxArt.Even(Math.Min(2 * R, 48)), (int)(t * 8) % 16, 0, 0, 0.85f * U(t, 0.2f, 0.32f) * (1 - U(t, 0.7f, 0.9f)), 0, true);
                        Put(o, FxShape.Edge, Pane, SkillFxArt.Even(2 * R), 1, 0, 0, 0.8f * U(t, 0.2f, 0.3f) * (1 - U(t, 0.7f, 0.9f)), 0, true);
                    }
                    return 0.95f;
                }
                case "drawing_ward":
                {
                    // A pane that pulls: lines of light drawn in to it from the whole reach.
                    if (In(t, 0, 0.6f)) Put(o, Sg, Pane, 2, SkillFxArt.SignPane, 0, Body + 2, U(t, 0, 0.1f) * (1 - U(t, 0.45f, 0.6f)));
                    if (In(t, 0.04f, 0.5f))
                    {
                        float u = U(t, 0.04f, 0.5f);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * 45 + 10, far = R * (1 - 0.75f * Frac(u * 2 + i * 0.13f));
                            Put(o, FxShape.Streak, Pane, 10, 1, Cos(a) * far, Body + Sin(a) * far * 0.8f, 0.8f * (1 - u), a + 180);
                        }
                        Put(o, FxShape.Edge, Pane, SkillFxArt.Even(2 * R * (1 - 0.7f * u)), 1, 0, 0, 0.4f + 0.5f * u, 0, true);
                    }
                    return 0.65f;
                }
                case "resonance":
                {
                    // The wards ring together: three rings, each a beat after the last, and the glass humming.
                    for (int k = 0; k < 3; k++) Ring(o, k == 1 ? FxRamp.Holy : Pane, t, A + k * 0.12f, R * (0.6f + 0.2f * k), 1, 0.2f, 0.35f, 0, 0, true);
                    if (In(t, 0, 0.6f)) Panes(o, 3, R * 0.5f, (0.6f + 0.3f * (float)Math.Sin(t * 50)) * (1 - U(t, 0.4f, 0.6f)), 30);
                    Fly(o, FxShape.Plus, Pane, 3, 0, 6, t, A, 0.4f, 4, R * 0.8f, seed, 0, 6, 0, Body);
                    return 0.7f;
                }
                case "ward_burst":
                {
                    // The glass let break: a white flash in the pane, then slivers to the reach and a ring behind them.
                    if (In(t, 0, A)) Put(o, Sg, Pane, 2, SkillFxArt.SignPane, 0, Body + 2, 0.5f + 0.5f * U(t, 0, A));
                    Shatter(o, t, A, R, 12, seed);
                    FxLayers.Shock(o, Pane, t, A, R, 0, 0, 0.32f, true);
                    FxLayers.Embers(o, Pane, 8, t, A, R, seed + 2, 0, Body);
                    if (In(t, A, A + 0.2f)) FxLayers.Light(o, Pane, R, 0.7f * (1 - U(t, A, A + 0.2f)));
                    return 0.6f;
                }
                case "dual_ward":
                {
                    // Two panes where there was one.
                    if (In(t, 0, 0.6f))
                    {
                        float apart = 10 * Out(U(t, 0, 0.2f)), fade = 1 - U(t, 0.4f, 0.6f);
                        Put(o, Sg, Pane, 1, SkillFxArt.SignPane, -apart, Body, fade);
                        Put(o, Sg, Pane, 1, SkillFxArt.SignPane, apart, Body, fade);
                    }
                    return 0.65f;
                }
                case "guardian_circle":
                {
                    // Six panes stood in a ring round the party, the floor between them marked.
                    if (In(t, 0, 1.0f))
                    {
                        float fade = 1 - U(t, 0.75f, 1.0f), up = Out(U(t, 0, 0.18f));
                        Panes(o, 6, R * 0.9f, up * fade, 30, -6 * (1 - up));
                        Put(o, FxShape.Broken, Pane, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 6, (int)(t * 4)), 0, 0, 0.7f * fade, 0, true);
                    }
                    Ring(o, Pane, t, 0, R, 2, 0.16f, 0.3f, 0, 0, true);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Pane, R * 0.7f, 0.5f * (1 - U(t, 0, 0.3f)));
                    return 1.05f;
                }
                case "sanctuary":
                {
                    // Holy ground: a great circle written on the floor, pillars of pale light on its edge.
                    if (In(t, 0, 1.2f))
                    {
                        float fade = U(t, 0, 0.15f) * (1 - U(t, 0.9f, 1.2f));
                        Put(o, FxShape.Rune, Pane, 48, (int)(t * 6) % 16, 0, 0, 0.8f * fade, 0, true);
                        Put(o, FxShape.Edge, Pane, SkillFxArt.Even(2 * R), 2, 0, 0, 0.8f * fade, 0, true);
                        Put(o, FxShape.Broken, FxRamp.Holy, SkillFxArt.Even(2 * R * 0.7f), SkillFxArt.BrokenFrame(1, 8, (int)(t * 5)), 0, 0, 0.6f * fade, 0, true);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * 45, rise = 14 * Out(U(t, 0.05f + i * 0.02f, 0.3f + i * 0.02f));
                            Put(o, FxShape.Streak, i % 2 == 0 ? Pane : FxRamp.Holy, 16, 2, Cos(a) * R, Sin(a) * R * 0.8f + rise, 0.8f * fade, 90);
                        }
                    }
                    Float(o, FxShape.Plus, FxRamp.Holy, 3, 0, 8, t, 0.2f, 1.1f, R * 0.8f, 16, seed);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Pane, R * 0.8f, 0.5f * (1 - U(t, 0.1f, 0.5f)));
                    return 1.25f;
                }
                case "net_of_heaven":
                {
                    // A net of light let down over everything: its lines cross above, sink, and bind.
                    if (In(t, 0, 1.0f))
                    {
                        float fall = 30 * (1 - Out(U(t, 0, 0.3f))), fade = U(t, 0, 0.1f) * (1 - U(t, 0.75f, 1.0f));
                        for (int i = -2; i <= 2; i++)
                        {
                            float off = i * R * 0.4f, len = 2 * R * (float)Math.Sqrt(Math.Max(0.05f, 1 - (i * 0.4f) * (i * 0.4f)));
                            Put(o, FxShape.Tether, Pane, SkillFxArt.Step4(len), (int)(t * 6) & 3, 0, off * 0.8f + fall, 0.8f * fade, 0, fall < 1);
                            Put(o, FxShape.Tether, Pane, SkillFxArt.Step4(len * 0.8f), (int)(t * 6) & 3, off, fall, 0.8f * fade, 90, fall < 1);
                        }
                        for (int i = 0; i < 6; i++)
                            Put(o, FxShape.Glint, FxRamp.Holy, 5, 0, (i % 3 - 1) * R * 0.4f, (i / 3 * 2 - 1) * R * 0.2f * 0.8f + fall, fade * (0.5f + 0.5f * (float)Math.Sin(t * 30 + i)));
                    }
                    Ring(o, Pane, t, 0.3f, R, 2, 0.1f, 0.35f, 0, 0, true);
                    if (In(t, 0.3f, 0.5f)) FxLayers.Light(o, Pane, R * 0.8f, 0.6f * (1 - U(t, 0.3f, 0.5f)));
                    return 1.05f;
                }

                // ---- 음유시인 ----
                case "war_song":
                case "guard_song":
                case "gale_song":
                case "calm_song":
                {
                    // The first bar: a ring of sound in the song's colour and its notes going up.
                    var tone = SongOf(skill);
                    Sound(o, tone, t, 0, Math.Min(R, 40));
                    Sound(o, Song, t, 0.15f, Math.Min(R, 28), 0.7f);
                    Notes(o, tone, 5, t, 0, 0.7f, 12, 20, seed);
                    if (In(t, 0.1f, 0.75f)) Put(o, FxShape.Broken, tone, 28, SkillFxArt.BrokenFrame(1, 5, (int)(t * 6)), 0, 0, 0.8f * U(t, 0.1f, 0.2f) * (1 - U(t, 0.5f, 0.8f)), 0, true);
                    if (skill == "war_song") FxLayers.Embers(o, tone, 6, t, 0.02f, 16, seed, 0, Body);
                    else if (skill == "guard_song") { if (In(t, 0, 0.5f)) Put(o, FxShape.Shield, tone, 11, 1, 0, Body + 12, 1 - U(t, 0.3f, 0.5f)); }
                    else if (skill == "gale_song") Fly(o, FxShape.Streak, tone, 10, 1, 6, t, 0, 0.35f, 6, 26, seed, 0, 0, 0, Body, true);
                    else Float(o, FxShape.Plus, tone, 3, 0, 4, t, 0.05f, 0.7f, 12, 14, seed + 3, 0, 4);
                    return 0.75f;
                }
                case "discord":
                {
                    // A wrong chord: rings that jar against each other, notes knocked about, red in the violet.
                    if (t < A + 0.06f) Put(o, FxShape.Glint, Song, 7, 0, 0, Body, 0.4f + 0.6f * U(t, 0, A));
                    Sound(o, Song, t, A, R);
                    Sound(o, FxRamp.Danger, t, A + 0.06f, R * 0.8f, 0.8f);
                    Fly(o, Sg, Song, 1, SkillFxArt.SignNote, 4, t, A, 0.4f, 4, R * 0.9f, seed, 6, 0, 0, Body);
                    Fly(o, Sg, FxRamp.Danger, 1, SkillFxArt.SignNotes, 3, t, A + 0.03f, 0.4f, 4, R * 0.8f, seed + 7, 4, 0, 0, Body);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Rnd(seed, i, 3) * 360, from = A + i * 0.04f;
                        if (In(t, from, from + 0.12f)) Put(o, FxShape.Crack, FxRamp.Danger, 14, SkillFxArt.SplitFrame(i, 0), Cos(a) * R * 0.5f, Body + Sin(a) * R * 0.4f, 1 - U(t, from, from + 0.12f), a);
                    }
                    return 0.5f;
                }
                case "lullaby":
                {
                    // Slow notes sinking over the whole reach, and sleep rising out of what hears them.
                    if (In(t, 0, 1.1f)) Put(o, FxShape.Edge, FxRamp.Mist, SkillFxArt.Even(2 * R * Out(U(t, 0, 0.5f))), 1, 0, 0, 0.6f * (1 - U(t, 0.7f, 1.1f)), 0, true);
                    Float(o, Sg, Song, 1, SkillFxArt.SignNote, 5, t, 0, 1.0f, R * 0.8f, -8, seed, 0, Body + 14);
                    Float(o, Sg, FxRamp.Mist, 1, SkillFxArt.SignZ, 5, t, 0.2f, 1.1f, R * 0.8f, 14, seed + 4, 0, Body);
                    Float(o, Sg, FxRamp.Mist, 2, SkillFxArt.SignZ, 1, t, 0.3f, 1.1f, 4, 16, seed + 8, 6, Body + 8);
                    Puffs(o, FxRamp.Mist, 4, t, 0.1f, 1.0f, R * 0.3f, R * 0.8f, seed, 7, 0.35f);
                    return 1.15f;
                }
                case "encore":
                {
                    // Once more: the notes just played come round the bard again and go up together.
                    if (In(t, 0, 0.5f))
                    {
                        float u = U(t, 0, 0.5f);
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * 90 + 540 * u;
                            Put(o, Sg, i % 2 == 0 ? Song : Ki, 1, i % 2 == 0 ? SkillFxArt.SignNote : SkillFxArt.SignNotes, Cos(a) * 12, Body + 2 + Sin(a) * 6 + 10 * u * u, 1 - U(t, 0.4f, 0.5f));
                        }
                    }
                    if (In(t, 0.42f, 0.56f)) Put(o, FxShape.Glint, Ki, 11, 2, 0, Body + 14, 1 - U(t, 0.42f, 0.56f));
                    Sound(o, Song, t, 0.42f, 18, 0.8f);
                    return 0.85f;
                }
                case "echo":
                {
                    // The same ring three times, each fainter and later than the last.
                    if (t < A + 0.06f) Put(o, FxShape.Glint, Song, 7, 0, 0, Body, 0.4f + 0.6f * U(t, 0, A));
                    for (int k = 0; k < 3; k++) Sound(o, k == 0 ? Song : FxRamp.Mist, t, A + k * 0.2f, R * (1 - 0.12f * k), 1 - 0.3f * k);
                    Notes(o, Song, 4, t, A, 0.6f, R * 0.5f, 12, seed);
                    if (In(t, A, A + 0.2f)) FxLayers.Light(o, Song, R * 0.6f, 0.5f * (1 - U(t, A, A + 0.2f)));
                    return 0.8f;
                }
                case "ballad":
                {
                    // A long warm tune: gold among the violet, notes going up slowly, a light on the floor.
                    Notes(o, Ki, 3, t, 0, 0.9f, 10, 18, seed);
                    Notes(o, Song, 3, t, 0.1f, 0.9f, 14, 14, seed + 5);
                    if (In(t, 0, 0.9f)) Put(o, FxShape.Broken, Ki, 26, SkillFxArt.BrokenFrame(1, 5, (int)(t * 4)), 0, 0, 0.6f * U(t, 0, 0.15f) * (1 - U(t, 0.6f, 0.9f)), 0, true);
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, Ki, 18, 0.45f * (1 - U(t, 0.2f, 0.6f)));
                    return 0.95f;
                }
                case "harmony":
                {
                    // Two notes going up twined together.
                    if (In(t, 0, 0.7f))
                    {
                        float u = U(t, 0, 0.7f), sway = 6 * (float)Math.Sin(u * 9);
                        Put(o, Sg, Song, 1, SkillFxArt.SignNote, sway, Body + 4 + 20 * u, 1 - u * u);
                        Put(o, Sg, Ki, 1, SkillFxArt.SignNote, -sway, Body + 4 + 20 * u, 1 - u * u);
                    }
                    return 0.75f;
                }
                case "grand_chorus":
                {
                    // Every song at once: a stave of five lines thrown wide, notes of every colour on it, a great ring.
                    if (In(t, 0, 0.9f))
                    {
                        float wide = Math.Min(2 * R, 96) * Out(U(t, 0, 0.2f)), fade = 1 - U(t, 0.65f, 0.9f);
                        for (int i = 0; i < 5; i++) Put(o, FxShape.Streak, Song, SkillFxArt.Step4(wide), 1, 0, Body + 6 + i * 4 + 2 * (float)Math.Sin(t * 8 + i), 0.7f * fade);
                        var tones = new[] { FxRamp.Danger, FxRamp.Steel, FxRamp.Wind, FxRamp.Heal, Ki, Song };
                        for (int i = 0; i < 6; i++)
                        {
                            float x = (i - 2.5f) * wide / 7, from = 0.08f + i * 0.06f;
                            if (t >= from) Put(o, Sg, tones[i], 1, i % 2 == 0 ? SkillFxArt.SignNote : SkillFxArt.SignNotes, x, Body + 10 + (i * 5 % 4) * 4 + 3 * Out(U(t, from, from + 0.1f)), fade);
                        }
                    }
                    Sound(o, Ki, t, 0.1f, R);
                    Sound(o, Song, t, 0.3f, R * 0.8f, 0.8f);
                    if (In(t, 0.1f, 0.4f)) FxLayers.Light(o, Ki, Math.Min(R, 40), 0.6f * (1 - U(t, 0.1f, 0.4f)));
                    return 0.95f;
                }
                case "requiem":
                {
                    // The last song: a dark ring closing in, notes falling, and the dead's breath going up.
                    if (In(t, 0, 0.6f))
                    {
                        float u = U(t, 0, 0.6f);
                        Put(o, FxShape.Edge, FxRamp.Spirit, SkillFxArt.Even(2 * R * (1 - 0.85f * u * u)), 2, 0, 0, 0.4f + 0.6f * u, 0, true);
                        Put(o, FxShape.Broken, Song, SkillFxArt.Even(2 * R * (1 - 0.7f * u)), SkillFxArt.BrokenFrame(1, 8, (int)(t * 8)), 0, 0, 0.7f, 0, true);
                    }
                    Float(o, Sg, Song, 1, SkillFxArt.SignNote, 6, t, 0, 0.7f, R * 0.7f, -16, seed, 0, Body + 22);
                    Float(o, Sg, FxRamp.Spirit, 1, SkillFxArt.SignRest, 3, t, 0.1f, 0.7f, R * 0.5f, -12, seed + 6, 0, Body + 20);
                    FxLayers.Shock(o, FxRamp.Spirit, t, 0.6f, R * 0.6f, 0, 0, 0.35f, true);
                    Float(o, FxShape.Wisp, FxRamp.Spirit, 4, 0, 6, t, 0.6f, 1.2f, R * 0.5f, 22, seed + 2);
                    if (In(t, 0.6f, 0.85f)) FxLayers.Light(o, Song, R * 0.6f, 0.6f * (1 - U(t, 0.6f, 0.85f)));
                    return 1.25f;
                }

                // ---- 시간술사 ----
                case "haste":
                {
                    // A clock whose hand flies round, and the air running upward past the body.
                    if (In(t, 0, 0.6f)) Dial(o, t, 0, Body + 16, 1 - U(t, 0.45f, 0.6f), 1, 24);
                    Ring(o, Hours, t, 0, 12, 1, 0.1f, 0.25f, 0, 0, true);
                    Rising(o, Hours, 6, t, 0, 0.6f, 9, 26, seed);
                    return 0.65f;
                }
                case "rewind":
                {
                    // Back along the way come: afterimages gathered in from behind, the hand going the wrong way round.
                    if (In(t, 0, 0.6f)) Dial(o, t, 0, Body + 16, 1 - U(t, 0.45f, 0.6f), 1, 16, true);
                    for (int k = 0; k < 3; k++)
                    {
                        float from = (2 - k) * 0.08f, far = 8 + k * 9;
                        if (In(t, 0, from + 0.2f)) Put(o, FxShape.Ghost, Hours, 1, 0, -dx * far, -dy * far, 0.5f * (1 - U(t, from, from + 0.2f)));
                    }
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Broken, Hours, 24, SkillFxArt.BrokenFrame(1, 4, 7 - ((int)(t * 16) & 7)), 0, 0, 0.8f * (1 - U(t, 0.3f, 0.5f)), 0, true);
                    if (In(t, 0.02f, 0.4f)) Put(o, Sg, Hours, 1, SkillFxArt.SignBack, 0, Body + 28, 1 - U(t, 0.25f, 0.4f));
                    return 0.65f;
                }
                case "slow_field":
                {
                    // A patch of thick time: its edge drawn, a slow clock lying on the floor, sand hanging in it.
                    if (In(t, 0, 1.0f))
                    {
                        float fade = U(t, 0, 0.12f) * (1 - U(t, 0.75f, 1.0f));
                        Put(o, FxShape.Edge, Hours, SkillFxArt.Even(2 * R * Out(U(t, 0, 0.15f))), 2, 0, 0, 0.9f * fade, 0, true);
                        Put(o, FxShape.Dashes, Hours, SkillFxArt.Even(2 * R * 0.7f), (int)(t * 2) & 1, 0, 0, 0.6f * fade, 0, true);
                        Dial(o, t, 0, 0, 0.75f * fade, 2, 2, false, true);
                    }
                    SandFall(o, 8, t, 0.1f, 1.0f, R * 0.8f, seed, 0, Body + 4);
                    return 1.05f;
                }
                case "afterimage":
                {
                    // The body a moment ago, left standing either side.
                    if (In(t, 0, 0.45f))
                    {
                        float apart = 12 * Out(U(t, 0, 0.2f)), fade = 0.55f * (1 - U(t, 0.25f, 0.45f));
                        Put(o, FxShape.Ghost, Hours, 1, 0, -apart, 0, fade);
                        Put(o, FxShape.Ghost, Hours, 1, 0, apart, 0, fade);
                    }
                    Ring(o, Hours, t, 0, 12, 1, 0.1f, 0.25f, 0, 0, true);
                    if (In(t, 0.1f, 0.5f)) Put(o, FxShape.Broken, Hours, 20, SkillFxArt.BrokenFrame(1, 4, (int)(t * 8)), 0, 0, 0.8f * (1 - U(t, 0.3f, 0.55f)), 0, true);
                    return 0.5f;
                }
                case "stasis":
                {
                    // Held: the ring is simply there, nothing in it moves, two bars over the middle.
                    if (In(t, 0, 0.9f))
                    {
                        float fade = 1 - U(t, 0.7f, 0.9f);
                        Put(o, FxShape.Edge, FxRamp.Crystal, SkillFxArt.Even(2 * R), 2, 0, 0, fade, 0, true);
                        Put(o, FxShape.Edge, Hours, SkillFxArt.Even(2 * R * 0.85f), 1, 0, 0, 0.6f * fade, 0, true);
                        Put(o, Sg, Hours, 2, SkillFxArt.SignPause, 0, Body + 16, fade);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = Rnd(seed, i, 1) * 360, far = R * (0.3f + 0.6f * Rnd(seed, i, 2));
                            Put(o, FxShape.Glint, FxRamp.Crystal, 5, 0, Cos(a) * far, Body + Sin(a) * far * 0.8f, 0.8f * fade);
                        }
                    }
                    if (In(t, 0, 0.12f)) FxLayers.Light(o, FxRamp.Crystal, R, 0.7f * (1 - U(t, 0, 0.12f)));
                    return 0.95f;
                }
                case "time_leap":
                {
                    // A moment skipped: lines straight up where the body is now, a glint, the clock a quarter on.
                    if (In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.3f);
                        for (int i = -2; i <= 2; i++) Put(o, FxShape.Streak, Hours, 16, 1, i * 4, Body + 4 + 14 * u + Math.Abs(i) * 2, 1 - u, 90);
                        Put(o, FxShape.Ghost, Hours, 1, 0, -dx * 10, -dy * 10, 0.5f * (1 - u));
                    }
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, FxRamp.Holy, 13, 2, 0, Body, 1 - U(t, 0, 0.14f));
                    if (In(t, 0.05f, 0.5f)) Dial(o, t, 0, Body + 18, 1 - U(t, 0.35f, 0.5f), 1, 4);
                    Ring(o, Hours, t, 0, 14, 1, 0.1f, 0.25f, 0, 0, true);
                    return 0.5f;
                }
                case "premonition":
                {
                    // An eye opened over the head, and what is to come marked on the floor before it comes.
                    if (In(t, 0, 0.8f)) Put(o, Sg, Hours, 1, SkillFxArt.SignEye, 0, Body + 18, U(t, 0, 0.12f) * (1 - U(t, 0.6f, 0.8f)));
                    for (int i = 0; i < 3; i++)
                    {
                        float a = face + (i - 1) * 50, from = 0.12f + i * 0.1f;
                        if (In(t, from, from + 0.4f)) Put(o, FxShape.Reticle, Hours, 12, 0, Cos(a) * 20, Sin(a) * 16, 0.8f * (1 - U(t, from + 0.2f, from + 0.4f)), 0, true);
                    }
                    Ring(o, Hours, t, 0.05f, 16, 1, 0.14f, 0.3f, 0, 0, true);
                    if (In(t, 0.06f, 0.2f)) Put(o, FxShape.Glint, FxRamp.Holy, 7, 1, 0, Body + 18, 1 - U(t, 0.06f, 0.2f));
                    return 0.85f;
                }
                case "aging":
                {
                    // Years poured on: the glass turned, sand and grey dust falling from everything it touches.
                    if (In(t, 0, 0.7f)) Put(o, Sg, Hours, 2, SkillFxArt.SignGlass, 0, Body + 20, U(t, 0, 0.1f) * (1 - U(t, 0.5f, 0.7f)), 180 * Out(U(t, 0.05f, 0.3f)));
                    Ring(o, FxRamp.Smoke, t, A, R, 2, 0.2f, 0.4f, 0, 0, true);
                    SandFall(o, 8, t, A, 0.8f, Math.Max(10, R * 0.7f), seed);
                    Puffs(o, FxRamp.Dust, 5, t, A, 0.8f, 4, Math.Max(10, R * 0.7f), seed + 3, 6, 0.45f);
                    return 0.85f;
                }
                case "hourglass":
                {
                    // The glass and its sand.
                    if (In(t, 0, 0.7f)) Put(o, Sg, Hours, 1, SkillFxArt.SignGlass, 0, Body + 14 + 4 * U(t, 0, 0.7f), 1 - U(t, 0.5f, 0.7f));
                    SandFall(o, 4, t, 0.05f, 0.7f, 4, seed, 0, Body + 12);
                    return 0.75f;
                }
                case "haste_field":
                {
                    // A patch of quick time: its edge running round, the air inside going up fast.
                    if (In(t, 0, 1.0f))
                    {
                        float fade = U(t, 0, 0.1f) * (1 - U(t, 0.75f, 1.0f));
                        Put(o, FxShape.Edge, Ki, SkillFxArt.Even(2 * R * Out(U(t, 0, 0.12f))), 1, 0, 0, 0.9f * fade, 0, true);
                        Put(o, FxShape.Broken, Hours, SkillFxArt.Even(2 * R * 0.85f), SkillFxArt.BrokenFrame(2, 5, (int)(t * 24)), 0, 0, 0.8f * fade, 0, true);
                        Dial(o, t, 0, 0, 0.7f * fade, 2, 24, false, true);
                    }
                    Rising(o, Ki, 10, t, 0.05f, 1.0f, R * 0.8f, 30, seed);
                    return 1.05f;
                }
                case "time_stop":
                {
                    // Everything stops: a white flash, a great clock whose hand halts, a ring thrown wide that then just
                    // stays, and sparks hanging where they were.
                    if (In(t, 0, 0.16f)) FxLayers.Light(o, FxRamp.Plain, R, 0.9f * (1 - U(t, 0, 0.16f)), 0, 0, 3);
                    if (In(t, 0, 1.3f))
                    {
                        float fade = 1 - U(t, 1.0f, 1.3f), wide = Out(U(t, 0, 0.18f));
                        Put(o, FxShape.Edge, FxRamp.Plain, SkillFxArt.Even(2 * R * wide), 2, 0, 0, fade, 0, true);
                        Put(o, FxShape.Broken, Hours, SkillFxArt.Even(2 * R * 0.8f * wide), SkillFxArt.BrokenFrame(1, 8, Math.Min(3, (int)(t * 20))), 0, 0, 0.8f * fade, 0, true);
                        Dial(o, Math.Min(t, 0.25f), 0, Body + 20, fade, 2, 16);
                        if (t > 0.25f) Put(o, Sg, FxRamp.Plain, 1, SkillFxArt.SignPause, 0, Body + 40, fade);
                        for (int i = 0; i < 14; i++)
                        {
                            float a = Rnd(seed, i, 1) * 360, far = R * (0.25f + 0.7f * Rnd(seed, i, 2)) * wide;
                            Put(o, i % 3 == 0 ? FxShape.Glint : FxShape.Dot, i % 2 == 0 ? Hours : FxRamp.Plain, i % 3 == 0 ? 5 : 1, i % 3 == 0 ? 0 : 3, Cos(a) * far, Body + Sin(a) * far * 0.8f, 0.9f * fade);
                        }
                    }
                    return 1.35f;
                }
                case "regression":
                {
                    // Put back as it was: a ring closing home, the hand going back, what was lost coming down into the body.
                    if (In(t, 0, 0.8f)) Dial(o, t, 0, Body + 18, 1 - U(t, 0.55f, 0.85f), 2, 20, true);
                    if (In(t, 0, 0.5f))
                    {
                        float u = U(t, 0, 0.5f);
                        Put(o, FxShape.Broken, Hours, SkillFxArt.Even(2 * (8 + 22 * (1 - u))), SkillFxArt.BrokenFrame(2, 6, 7 - ((int)(t * 20) & 7)), 0, 0, 0.5f + 0.5f * u, 0, true);
                    }
                    Float(o, FxShape.Plus, FxRamp.Heal, 3, 0, 6, t, 0, 0.6f, 12, -18, seed, 0, Body + 22);
                    if (In(t, 0.5f, 0.66f)) Put(o, FxShape.Glint, FxRamp.Holy, 13, 2, 0, Body, 1 - U(t, 0.5f, 0.66f));
                    if (In(t, 0.5f, 0.75f)) FxLayers.Light(o, Hours, 18, 0.6f * (1 - U(t, 0.5f, 0.75f)));
                    return 0.78f;
                }
            }
            return 0;
        }

        static void W2bShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            switch (skill)
            {
                case "ward_bolt":
                    // A paper charm thrown flat, pale light streaming off it.
                    Put(o, FxShape.Streak, Pane, 18, 1, -dx * 12, -dy * 12, 0.7f, face);
                    Put(o, Sg, Pane, 1, SkillFxArt.SignCharm, 0, 0, 1, (float)Math.Sin(t * 30) * 12);
                    Put(o, FxShape.Glint, Pane, 5, (int)(t * 12) & 1, -dx * 6, -dy * 6 + 3, 0.8f);
                    FxLayers.Light(o, Pane, 12, 0.45f);
                    return;
                case "sound_note":
                    // A note that bobs as it goes, arcs of sound falling behind.
                    Put(o, Sg, Song, 2, SkillFxArt.SignNote, 0, 2 * (float)Math.Sin(t * 26));
                    for (int k = 1; k <= 2; k++) Put(o, Sg, Song, 1, SkillFxArt.SignWave, -dx * (6 + 7 * k), -dy * (6 + 7 * k), 1 - k / 3f, face + 180);
                    FxLayers.Light(o, Song, 12, 0.4f);
                    return;
                case "time_bolt":
                    // A small clock flying, its hand spinning, sand shed behind.
                    Put(o, FxShape.Streak, Hours, 16, 1, -dx * 12, -dy * 12, 0.6f, face);
                    Dial(o, t, 0, 0, 1, 1, 20);
                    for (int k = 1; k <= 3; k++) Put(o, FxShape.Dot, Hours, 1, 3 - (k & 1), -dx * (5 + 5 * k), -dy * (5 + 5 * k) - 2 * k * Frac(t * 6 + k * 0.3f), 1 - k / 4f);
                    FxLayers.Light(o, Hours, 12, 0.4f);
                    return;
            }
        }

        static float W2bHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            float turn = seed * 37 % 360;
            switch (skill)
            {
                case "flurry_fist": case "deflect": case "beckon": case "afterimage_step": case "redirect": case "iron_mountain": case "whirlwind_kick":
                case "collapse_fist": case "ki_wave": case "flow_stance": case "ki_burst": case "hundred_fists": case "shadowless_step":
                {
                    // A blow of the hand: a fist's print, a gold glint, a ring no wider than the body, sparks.
                    bool heavy = skill == "collapse_fist" || skill == "iron_mountain" || skill == "ki_burst";
                    bool foot = skill == "whirlwind_kick" || skill == "shadowless_step" || skill == "afterimage_step";
                    if (In(t, 0, 0.14f)) Put(o, Sg, Ki, heavy ? 2 : 1, skill == "ki_wave" || skill == "deflect" || skill == "redirect" ? SkillFxArt.SignPalm : foot ? SkillFxArt.SignStep : SkillFxArt.SignFist, 0, Body, 1 - U(t, 0.06f, 0.14f));
                    if (In(t, 0, 0.16f)) Put(o, FxShape.Glint, Ki, heavy ? 13 : 9, 1, 0, Body, 1 - U(t, 0, 0.16f), turn);
                    if (foot && In(t, 0, 0.16f)) Put(o, FxShape.Crescent, Ki, 12, 110, 0, Body, 1 - U(t, 0, 0.16f), turn);
                    Ring(o, Ki, t, 0, heavy ? 14 : 9, 1, 0.1f, 0.22f, 0, Body);
                    FxLayers.Embers(o, Ki, heavy ? 6 : 4, t, 0, heavy ? 14 : 10, seed, 0, Body);
                    if (heavy) FxLayers.Rubble(o, FxRamp.Dust, 3, t, 0, 10, seed);
                    return 0.4f;
                }
                case "ward_bolt": case "protect_sign": case "raise_barrier": case "recall_wards": case "reflect_veil": case "seal_circle": case "drawing_ward":
                case "resonance": case "ward_burst": case "dual_ward": case "guardian_circle": case "sanctuary": case "net_of_heaven":
                {
                    // Glass against flesh: a pane seen for a moment, cracked, and its slivers falling.
                    bool bind = skill == "seal_circle" || skill == "net_of_heaven" || skill == "drawing_ward";
                    if (In(t, 0, 0.12f)) Put(o, Sg, Pane, 1, SkillFxArt.SignPane, 0, Body, 1 - U(t, 0.04f, 0.12f));
                    Shatter(o, t, 0.04f, skill == "ward_burst" ? 16 : 11, skill == "ward_burst" ? 6 : 4, seed);
                    if (bind && In(t, 0, 0.4f)) Put(o, FxShape.Broken, Pane, 14, SkillFxArt.BrokenFrame(1, 4, (int)(t * 12)), 0, 0, 1 - U(t, 0.2f, 0.4f), 0, true);
                    else Ring(o, Pane, t, 0, 9, 1, 0.1f, 0.22f, 0, Body);
                    if (skill == "ward_bolt" && In(t, 0, 0.2f)) FxLayers.Light(o, Pane, 12, 0.5f * (1 - U(t, 0, 0.2f)), 0, Body);
                    return 0.5f;
                }
                case "sound_note": case "war_song": case "guard_song": case "gale_song": case "calm_song": case "discord": case "lullaby": case "encore":
                case "echo": case "ballad": case "harmony": case "grand_chorus": case "requiem":
                {
                    // Struck by a sound: a ring through the body and a note knocked out of it.
                    var tone = skill == "discord" ? FxRamp.Danger : skill == "requiem" ? FxRamp.Spirit : SongOf(skill);
                    Ring(o, tone, t, 0, 10, 1, 0.1f, 0.24f, 0, Body);
                    Ring(o, Song, t, 0.06f, 7, 1, 0.1f, 0.2f, 0, Body);
                    if (skill == "lullaby") Float(o, Sg, FxRamp.Mist, 1, SkillFxArt.SignZ, 2, t, 0, 0.5f, 4, 14, seed, 0, Body + 8);
                    else Fly(o, Sg, tone, 1, SkillFxArt.SignNote, 2, t, 0, 0.35f, 3, 12, seed, 5, 0, 0, Body);
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, Song, 7, 0, 0, Body, 1 - U(t, 0, 0.12f), turn);
                    return skill == "lullaby" ? 0.55f : 0.4f;
                }
                default:
                {
                    // Touched by time: a clock's glint, a ring of sand, grains running off downward.
                    bool held = skill == "stasis" || skill == "time_stop" || skill == "slow_field";
                    if (In(t, 0, 0.3f)) Dial(o, held ? 0 : t, 0, Body + 2, 1 - U(t, 0.15f, 0.3f), 1, 16, skill == "rewind" || skill == "regression");
                    Ring(o, held ? FxRamp.Crystal : Hours, t, 0, 10, 1, 0.1f, 0.24f, 0, Body);
                    SandFall(o, 4, t, 0, 0.45f, 6, seed, 0, Body + 4);
                    if (skill == "aging") Puffs(o, FxRamp.Dust, 2, t, 0, 0.45f, 2, 8, seed, 5, 0.45f, 0, Body);
                    if (skill == "time_bolt" && In(t, 0, 0.2f)) FxLayers.Light(o, Hours, 12, 0.5f * (1 - U(t, 0, 0.2f)), 0, Body);
                    return 0.5f;
                }
            }
        }

        static void W2bLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            switch (skill)
            {
                case "deflect":
                    // The palm kept up, its arc breathing.
                    Put(o, Sg, Ki, 1, SkillFxArt.SignPalm, dx * 10, Body + dy * 10 + 0.5f * (float)Math.Sin(t * 12), 0.85f);
                    Put(o, FxShape.Crescent, Ki, 16, 110, 0, Body, 0.4f + 0.15f * (float)Math.Sin(t * 9), face);
                    return;
                case "redirect":
                    // One arc going slowly round, a second opposite it, fainter.
                    Put(o, FxShape.Crescent, Ki, 16, 70, 0, Body, 0.55f, t * 200);
                    Put(o, FxShape.Crescent, FxRamp.Steel, 12, 70, 0, Body, 0.4f, t * 200 + 180);
                    return;
                case "flow_stance":
                {
                    // Two motes circling the body like breath, a thin ring underfoot.
                    Put(o, FxShape.Broken, Ki, 22, SkillFxArt.BrokenFrame(1, 3, (int)(t * 3)), 0, 0, 0.5f, 0, true);
                    for (int k = 0; k < 2; k++)
                    {
                        float a = t * 150 + k * 180;
                        Put(o, FxShape.Wisp, Ki, 3, 0, Cos(a) * 10, Body + Sin(a) * 5 + 3 * (float)Math.Sin(t * 3 + k), 0.8f, a + 90);
                    }
                    return;
                }
                case "war_song": case "guard_song": case "gale_song": case "calm_song":
                {
                    // The song going on: a note of its colour up from the bard each beat, a faint ring of it on the floor.
                    var tone = SongOf(skill);
                    float period = skill == "gale_song" ? 0.5f : skill == "calm_song" ? 1.0f : 0.7f, beat = Frac(t / period);
                    int bar = (int)(t / period);
                    Put(o, Sg, tone, 1, (bar & 1) == 0 ? SkillFxArt.SignNote : SkillFxArt.SignNotes, Cos(bar * 137f) * 9 + 2 * (float)Math.Sin(t * 5), Body + 8 + 16 * beat, 0.9f * (1 - beat * beat));
                    Put(o, FxShape.Edge, tone, SkillFxArt.Even(16 + 14 * beat), 1, 0, 0, 0.5f * (1 - beat), 0, true);
                    return;
                }
                case "encore":
                    // A gold note keeps going round.
                    Put(o, Sg, Ki, 1, SkillFxArt.SignNotes, Cos(t * 220) * 11, Body + 4 + Sin(t * 220) * 5, 0.85f);
                    return;
                case "ballad":
                {
                    // Slow gold notes, a warm thin ring.
                    float beat = Frac(t / 1.2f);
                    Put(o, Sg, Ki, 1, SkillFxArt.SignNote, Cos((int)(t / 1.2f) * 97f) * 8, Body + 6 + 14 * beat, 0.85f * (1 - beat));
                    Put(o, FxShape.Broken, Ki, 24, SkillFxArt.BrokenFrame(1, 5, (int)(t * 2)), 0, 0, 0.45f, 0, true);
                    return;
                }
                case "afterimage":
                    // The body a moment ago, a step behind, flickering.
                    Put(o, FxShape.Ghost, Hours, 1, 0, -dx * 7, -dy * 7, 0.22f + 0.12f * (float)Math.Sin(t * 14));
                    return;
            }
        }
    }
}
