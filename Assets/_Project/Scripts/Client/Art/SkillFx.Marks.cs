using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What the world leaves standing where no skill is being used: the marks of wards, songs, time and the like, and the
    // small shapes the four classes they came with share (panes of glass, notes, rings of sound, a clock's face, sand).
    static partial class SkillFx
    {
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

        static bool IsMark(string skill) => skill != null && skill.StartsWith("mark_", StringComparison.Ordinal);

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
            if (IsFlaskMark(skill)) return FlaskMark(skill, c, t, o);
            float battery = ArtilleryMark(skill, c, t, o);
            return battery > 0 ? battery : HuntMark(skill, c, t, o);
        }

        const FxRamp Ki = FxRamp.Gold, Pane = FxRamp.Cold, Song = FxRamp.Violet, Hours = FxRamp.Sand;
        const FxShape Sg = FxShape.Sign;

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
    }
}
