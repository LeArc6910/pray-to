using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The marks of what a gunner and a hunter leave standing or have on them (World.Shown.cs, WorldView.Shown.Hunt.cs;
    // Docs/ClassW3): the flash at the muzzle for each round of a skill, the sight closing while a shot is aimed, the hot
    // rounds left, the burning fuse of a keg, the poison off a fence, the bell of a decoy, dust as a thing is set down,
    // the iron on a caught monster, and the floors of the hunting field and the drive.
    static partial class SkillFx
    {
        public const string MarkRound = "mark_round", MarkAim = "mark_aim", MarkHot = "mark_hot", MarkFuse = "mark_fuse", MarkVenom = "mark_venom", MarkBell = "mark_bell",
            MarkSet = "mark_set", MarkCaught = "mark_caught", MarkHuntField = "mark_hunt_field", MarkDrive = "mark_drive",
            MarkDazed = "mark_dazed", MarkFold = "mark_fold", MarkGuard = "mark_guard", MarkPierce = "mark_pierce", MarkKeg = "mark_keg", MarkLaid = "mark_laid";
        // How often the line of an aim is laid anew, so it turns with the one who aims.
        public const float MarkAimSeconds = 0.1f;
        // What holds a caught monster (FxContext.Mark of MarkCaught).
        public const int HeldNot = 0, HeldRope = 1, HeldJaws = 2, HeldNet = 3, HeldFire = 4, HeldField = 5, HeldDrive = 6;
        // How often what changes from moment to moment (the rounds left) is drawn anew.
        public const float MarkBeatSeconds = 0.2f;

        // A mark laid again each beat lasts a little past it: ending on it, it went out for a frame between the two.
        const float MarkOverlap = 0.04f;

        static float HuntMark(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            float R = c.Radius, face = c.Dir * 57.29578f, dx = Cos(face), dy = Sin(face);
            switch (skill)
            {
                case MarkRound:
                {
                    // A skill's round let go: a flash at the muzzle for a frame or three, and a wisp of smoke going up. The
                    // round itself, all that is white, is drawn where the host has it (GunnerShot).
                    float tipX = dx * 15, tipY = Body + dy * 15;
                    if (In(t, 0, 0.055f))
                    {
                        float u = t / 0.055f;
                        int tongue = 13 - (int)(5 * u);
                        FxLayers.Light(o, c.Main, 26, 0.7f * (1 - u * 0.5f), tipX, tipY, 2);
                        Put(o, FxShape.Streak, c.Main, tongue, 3, tipX + dx * tongue / 2, tipY + dy * tongue / 2, 1 - u * u * 0.4f, face);
                        Put(o, FxShape.Glint, c.Main, u < 0.5f ? 9 : 7, 2, tipX, tipY);
                    }
                    FxLayers.Embers(o, c.Main, 2, t, 0, 14, seed, tipX, tipY, 24, face, 0.14f);
                    Puffs(o, FxRamp.Smoke, 1, t, 0.06f, 0.36f, 0, 2, seed, 4, 0.4f, tipX, tipY + 3, 10);
                    return 0.37f;
                }
                case MarkAim:
                {
                    // Aiming: the line the shot will take as the gunner faces now, in short pale strokes from past the
                    // muzzle out to its reach, filling in as the aim does; at the very end a bead on the sights. Span is
                    // how much of the aim is left (1 to 0) and Radius the seconds that is; Mark 1 for the great shot.
                    float whole = 1 - c.Span, left = R - t, far = Math.Max(48, c.Length), step = c.Mark > 0 ? 16 : 14;
                    for (int i = 0; i < 16; i++)
                    {
                        float d = 22 + step * i;
                        if (d > far) break;
                        // The near strokes are in first.
                        float shown = U(whole * 1.5f - i / 32f, 0, 0.6f);
                        if (shown > 0) Put(o, FxShape.Streak, c.Main, left < 0.14f ? 8 : 6, left < 0.14f ? 2 : 1, dx * d, Body + dy * d, 0.25f + 0.6f * shown * whole, face, true);
                    }
                    if (left < 0.12f) Put(o, FxShape.Dot, c.Main, 3, 3, dx * 17, Body + 1 + dy * 17);
                    return MarkAimSeconds;
                }
                case MarkHot:
                {
                    // Hot rounds left in the drum: six places over the head, those still loaded gold and those spent dark.
                    int left = (int)c.Length, places = Math.Max(6, left);
                    for (int i = 0; i < places; i++)
                    {
                        float x = (i - (places - 1) / 2f) * 5;
                        if (i >= left)
                        {
                            Put(o, FxShape.Dot, FxRamp.Smoke, 3, 0, x, 1, 0.8f);
                            continue;
                        }
                        Put(o, FxShape.Dot, FxRamp.Gold, 3, 1, x, 1);
                        Put(o, FxShape.Dot, FxRamp.Gold, 2, 2, x, 3);
                    }
                    return MarkBeatSeconds + MarkOverlap;
                }
                case MarkKeg:
                    // A keg let go of where it is to stand: as great as the arms that swung it, and down to its own size.
                    if (t < 0.16f)
                    {
                        float u = t / 0.16f;
                        GunnerPiece(o, SkillFxArt.GunKeg, 0, 48 - 26 * Out(u), 0, 7 + 9 * (1 - u) * (1 - u), (dx < 0 ? 1 : -1) * 90 * (1 - u), 1, 0, 0, 0, false);
                    }
                    Puffs(o, FxRamp.Dust, 4, t, 0.14f, 0.44f, 3, 11, seed, 5, 0.5f, 0, -1, 2);
                    return 0.45f;
                case MarkFuse:
                {
                    // A keg's fuse: it burns shorter and shorter down to the lid (Length the seconds left, Span the whole),
                    // spitting where it burns. The lid's rim and the fire are over whoever stands on it. How far the blast
                    // will reach is a broken ring that does not move, brighter in its last second (Mark 1).
                    float x = c.MarkX, y = c.MarkY, share = c.Span > 0 ? U(c.Length - t, 0, c.Span) : 0;
                    bool last = c.Mark > 0;
                    int beat = (int)(t * 20), cord = (int)(9 * share + 0.5f);
                    for (int i = 0; i < cord; i++)
                    {
                        float a = 70 - 13 * i;
                        Put(o, FxShape.Dot, FxRamp.Hide, 2, i % 2, x + Cos(a) * 1.2f, y + 1, 1);
                        x += Cos(a) * 1.5f;
                        y += Sin(a) * 1.5f;
                    }
                    Put(o, FxShape.Streak, FxRamp.Steel, R > 30 ? 9 : 6, 2, 0, c.MarkY - 4);
                    Put(o, FxShape.Glint, c.Main, 5 + (beat + seed & 1) * 2, beat % 3 == 0 ? 2 : 1, x, y);
                    FxLayers.Light(o, c.Main, last ? 22 : 14, 0.35f + 0.2f * Sin(t * 1400), x, y, 2);
                    for (int i = 0; i < 3; i++)
                    {
                        float u = Frac(t * 3.4f + i / 3f), a = Rnd(seed, i + (int)(t * 3.4f + i / 3f) * 7, 1) * 360;
                        Put(o, FxShape.Ember, c.Main, 3, u < 0.5f ? 0 : 1, x + Cos(a) * 7 * u, y + Sin(a) * 5 * u + 3 * u, 1 - u, a);
                    }
                    if (R > 0) Put(o, FxShape.Broken, c.Main, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 6, 0), 0, 0, last ? 0.8f : 0.45f, 0, true);
                    return MarkSeconds;
                }
                case MarkDazed:
                {
                    // Blinded: three small stars going round over the head, for just as long as it lasts (Span).
                    float span = Math.Max(0.2f, c.Span);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = 120 * i + 260 * t;
                        Put(o, FxShape.Glint, FxRamp.Gold, Sin(a) < 0 ? 7 : 5, 2, Cos(a) * 8, 3 + Sin(a) * 3, U(span - t, 0, 0.12f));
                    }
                    return span;
                }
                case MarkFold:
                    // A firing stance given up: the carriage shuts under the feet and its light goes out.
                    GunnerCarriage(o, 1, Math.Min(0.99f, t / 0.25f));
                    Puffs(o, FxRamp.Dust, 3, t, 0.1f, 0.4f, 6, 16, seed, 5, 0.5f, 0, -4, 2);
                    return 0.42f;
                case MarkGuard:
                    // Near enough to a wall to be behind it: a small shield at the feet.
                    Put(o, FxShape.Shield, FxRamp.Steel, 9, 0, 0, -8, 0.9f);
                    return MarkBeatSeconds + MarkOverlap;
                case MarkPierce:
                    // A shot gone clean through: the air shaken behind it for a moment and a few thin sparks out of its back.
                    for (int s = -1; s <= 1; s += 2)
                        if (t < 0.14f)
                            Put(o, FxShape.Streak, c.Main, 9, t < 0.05f ? 3 : 1, dx * (R + 5 + 60 * t) - dy * (3 + 22 * t) * s, Body + dy * (R + 5 + 60 * t) + dx * (3 + 22 * t) * s, 1 - U(t, 0.04f, 0.14f), face + 14 * s);
                    Fly(o, FxShape.Streak, c.Main, 5, 2, 4, t, 0, 0.2f, R, R + 20, seed, cx: 0, cy: Body, aimed: true, cone: 34, toward: face);
                    return 0.24f;
                case MarkVenom:
                    // Poison off a fence's points: drops running down along its line and a thin mist at its foot.
                    for (int i = 0; i < 6; i++)
                    {
                        float along = (i + Rnd(seed, i, 1)) / 6 * c.Length, u = Frac(t * 1.3f + Rnd(seed, i, 3));
                        Put(o, FxShape.Dot, FxRamp.Leaf, u < 0.7f ? 2 : 1, 2, dx * along, dy * along + 13 * (1 - u * u), 0.9f * (1 - u * 0.5f));
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float along = (i + 0.5f) / 3 * c.Length, u = U(t, 0, MarkSeconds);
                        Put(o, FxShape.Smoke, FxRamp.Leaf, 12, (int)(u * 3.9f), dx * along + 4 * u, dy * along + 3, 0.3f * Sin(u * 180), 0, true);
                    }
                    return MarkSeconds;
                case MarkLaid:
                    return HunterLaid(c, t, o);
                case MarkBell:
                {
                    // The decoy's bell: short broken waves low by its post, off the side its cloth swings to (Mark), and prints
                    // coming in to it from whoever it has drawn.
                    float side = c.Mark < 0 ? -1 : 1;
                    if (t < 0.16f) Put(o, FxShape.Glint, FxRamp.Gold, 7, 1, 2 * side, 16, 1 - U(t, 0, 0.16f));
                    for (int k = 0; k < 2; k++)
                    {
                        float from = 0.02f + 0.14f * k, u = U(t, from, from + 0.3f);
                        if (u <= 0 || u >= 1) continue;
                        Put(o, Sg, c.Main, 1, SkillFxArt.SignWave, side * (9 + 11 * Out(u)), 4 + 2 * k, 0.9f * (1 - u), side > 0 ? 0 : 180, true);
                    }
                    for (int i = 0; c.Points != null && i + 1 < c.Points.Length; i += 2)
                    {
                        float far = (float)Math.Sqrt(c.Points[i] * c.Points[i] + c.Points[i + 1] * c.Points[i + 1]), way = (float)Math.Atan2(c.Points[i + 1], c.Points[i]) * 57.29578f;
                        for (int k = 0; k < 3; k++)
                        {
                            float at = 0.05f + 0.16f * k, on = far * (0.8f - 0.2f * k), step = (k & 1) == 0 ? 3.5f : -3.5f;
                            if (on < 12 || !In(t, at, at + 0.4f)) continue;
                            Put(o, Sg, c.Main, 1, SkillFxArt.SignStep, Cos(way) * on - Sin(way) * step, Sin(way) * on + Cos(way) * step, 0.9f * (1 - U(t, at + 0.2f, at + 0.4f)), way + 90, true);
                        }
                    }
                    return 0.8f;
                }
                case MarkSet:
                    // A thing set down: low dust pushed out from under it and nothing that rings.
                    Puffs(o, FxRamp.Dust, 5, t, 0, 0.32f, 2, Math.Max(8, R), seed, 5, 0.6f, 0, 1, 2);
                    return 0.35f;
                case MarkCaught:
                {
                    // Caught: a notch over its head opening and closing (everyone hurts it the more), the same whatever did it.
                    // What holds its feet is that thing's own, and is there only as long as it holds.
                    float beat = Frac(t * 2);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float gap = 7 - 3 * Out(Math.Min(1, beat * 2));
                        Put(o, FxShape.Shard, c.Main, 7, 0, side * gap, c.MarkY + 3, 0.95f, side > 0 ? 180 : 0);
                    }
                    if (beat < 0.3f) Put(o, FxShape.Glint, c.Main, 7, 0, 0, c.MarkY + 3, 1 - beat / 0.3f);
                    HunterHolds((int)c.Mark, c, t, o);
                    return MarkSeconds;
                }
                case MarkHuntField:
                {
                    // The hunting ground while it stands: nothing of it moves but the stakes, which shake together as it bites,
                    // and the teeth then are under those it has (HeldField).
                    float bite = t % HunterBeat;
                    HunterGround(o, R, t, 1, bite < 0.14f ? 1.3f * (1 - bite / 0.14f) : 0);
                    HunterEdge(o, R, 0.5f);
                    return MarkSeconds;
                }
                case MarkDrive:
                {
                    // A drive that was already on when it came into sight: its edge, the teeth lying ready, and prints that grow
                    // short toward the middle. Nothing over those in it.
                    HunterEdge(o, R, 0.4f);
                    HunterTeeth(o, HunterJawR, 1, 0.9f);
                    for (int i = 0; i < 8; i++)
                    {
                        float u = Frac(t * 1.4f + Rnd(seed, i, 1)), a = i * 45 + 20, far = R - (R - HunterJawR) * u, step = (i & 1) == 0 ? 3 : -3;
                        Put(o, Sg, c.Main, 1, SkillFxArt.SignStep, Cos(a) * far - Sin(a) * step, Sin(a) * far + Cos(a) * step, 0.8f * Sin(u * 180), a + 90, true);
                    }
                    return MarkSeconds;
                }
            }
            return 0;
        }

        // How often the hunting ground bites (World.FieldBeatSeconds).
        const float HunterBeat = Game.Core.World.FieldBeatSeconds;

        // What is about a held monster's feet. Span is how long it goes on holding, Length how long it has.
        static void HunterHolds(int held, in FxContext c, float t, List<FxStamp> o)
        {
            float left = c.Span - t, at = Math.Clamp(c.Radius, 6, 26), on = Math.Min(1, left / 0.2f), age = c.Length + t;
            int seed = c.Seed;
            if (held == HeldFire)
            {
                // Sparks at its feet that go cold at once.
                FxLayers.Embers(o, FxRamp.Powder, 4, t, 0, at, seed, 0, 1, 180, 90, 0.4f);
                return;
            }
            if (held == HeldField)
            {
                // Teeth up under its feet each time the ground bites, and down again.
                float bite = t % HunterBeat;
                if (left <= 0 || bite > 0.2f) return;
                float up = bite < 0.05f ? bite / 0.05f : 1 - (bite - 0.05f) / 0.15f;
                for (int i = 0; i < 4; i++) Put(o, FxShape.Shard, HunterIron, 7, 0, (i - 1.5f) * at * 0.5f, -3 + 4 * up, up, 90);
                return;
            }
            if (left <= 0)
            {
                // The net's loose ends, after it has let go.
                if (held == HeldNet && left > -0.7f)
                    for (int side = -1; side < 2; side += 2) HunterRope(o, side * at * 0.5f, 0, side * (at + 5), -2 - 2 * (side + 1), 2 * side, 1 + left / 0.7f);
                return;
            }
            float tug = Math.Max(0, Sin(age * 420)) * (Frac(age * 1.1f) < 0.35f ? 1 : 0);
            switch (held)
            {
                case HeldRope:
                    // Two turns of rope crossed about the ankles, pulled to the knot's side.
                    HunterRope(o, -at * 0.75f, 3, at * 0.75f + tug, -1, -2, on, ground: false);
                    HunterRope(o, -at * 0.75f, -1, at * 0.75f + tug, 3, -2, on, ground: false);
                    HunterRope(o, at * 0.75f + tug, 1, at + 8 + 2 * tug, -3, 1, on);
                    Put(o, FxShape.Dot, HunterHide, 4, 1, at * 0.75f + tug, 1, on);
                    break;
                case HeldJaws:
                case HeldDrive:
                    // The jaws, no wider than what they are shut on, and under them dark drops.
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i - 1.5f) * at * 0.42f;
                        Put(o, FxShape.Shard, HunterIron, 8, 0, x, 3.5f, on, 90 + (i - 1.5f) * 9);
                    }
                    Put(o, FxShape.Streak, HunterIron, SkillFxArt.Even(at * 1.7f), 2, 0, 0, on, 0, false, HunterFar);
                    for (int side = -1; side < 2; side += 2) Put(o, FxShape.Dot, HunterIron, 4, 1, side * at * 0.85f, 0, on);
                    HunterDrops(o, t, 0.1f + 0.3f * Rnd(seed, 3, 883), held == HeldDrive ? 2 : 4, at * 0.5f, 5, seed);
                    break;
                case HeldNet:
                    // Mesh drawn in round both feet, and low: what wears it is not hidden.
                    for (int i = -1; i < 2; i++)
                    {
                        float x = i * at * 0.55f;
                        Put(o, FxShape.Streak, HunterHide, SkillFxArt.Even(at * 0.9f), 1, x, 3, on, 40);
                        Put(o, FxShape.Streak, HunterHide, SkillFxArt.Even(at * 0.9f), 1, x, 3, on, -40);
                    }
                    HunterRope(o, -at - 1, 0, at + 1, 0, 3, on, ground: false);
                    for (int i = -2; i < 3; i++) Put(o, FxShape.Dot, HunterIron, 3, 2, i * at * 0.5f, -2.5f + Math.Abs(i) * 1.2f, on);
                    break;
            }
        }
    }
}
