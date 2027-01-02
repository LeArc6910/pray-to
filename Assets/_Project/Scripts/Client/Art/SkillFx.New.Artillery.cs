using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The artillerist's effects (Docs/PlayerMotion.md 4): a workshop that goes to war. What the hands do is brass and iron,
    // gears biting tooth by tooth, bolts struck home, a flare over the field; what comes of it is the battery's: shells that
    // fall out of the sky, earth thrown up in columns, craters that glow and go out. The person gives the order and the guns
    // do the shooting, so the caster's own effects are tools and signals and the fire is where the guns are.
    // Here: what is seen round the caster (Cast) and the shell in flight (Shot). The great pieces, what stands up where a gun
    // is put (Later) and the blasts (Hit) are in SkillFx.New.Artillery.Grand.cs. The times are the motions'
    // (HeroArt.Skills.Artillery.cs).
    static partial class SkillFx
    {
        const FxRamp ArtyBrass = FxRamp.Brass, ArtyFire = FxRamp.Powder, ArtyIron = FxRamp.Steel, ArtySmoke = FxRamp.Smoke, ArtyDust = FxRamp.Dust;

        static partial void ArtilleryNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast:
                    life = skill == "siege_cannon" ? ArtillerySiege(c, t, o) : skill == "battery" ? ArtilleryBattery(c, t, o) : ArtilleryCast(skill, c, t, o);
                    if (life > 0 && skill != "shell_shot" && skill != "gunnery" && skill != "fire_mission") Heels(o, ArtyDust, c, t);
                    break;
                case FxProgram.Later: life = ArtilleryLater(skill, c, t, o); break;
                case FxProgram.Hit: life = ArtilleryHit(skill, c, t, o); break;
                case FxProgram.Shot: life = ArtilleryShot(skill, c, t, o); break;
            }
        }

        // ---- small things ----

        // Sparks a tool strikes off iron: short, bright, away from it and falling.
        static void ArtySparks(List<FxStamp> o, int count, float t, float from, float x, float y, float toward, float cone, float far, int seed)
        {
            Fly(o, FxShape.Streak, ArtyBrass, 7, 2, count, t, from, 0.15f, 2, far, seed, cx: x, cy: y, aimed: true, cone: cone, toward: toward);
            Fly(o, FxShape.Dot, ArtyFire, 1, 2, count, t, from, 0.36f, 2, far * 0.9f, seed + 5, 7, -9, x, y, false, cone * 1.3f, toward);
        }

        // Nuts and small gears flung off and falling back: the class's own rubble.
        static void ArtyNuts(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float far, int seed, int size = 16)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.75f + 0.25f * Rnd(seed, i, 740)), u = (t - from) / own;
                if (u >= 1) continue;
                float a = (i + Rnd(seed, i, 741)) / count * 360, d = far * (0.5f + 0.5f * Rnd(seed, i, 742)) * Out(U(u, 0, 0.7f)), hop = u < 0.6f ? ArtyHump(u / 0.6f) * far * 0.45f : 5 * ArtyHump((u - 0.6f) / 0.4f);
                // Over the heads as they fly up, then down among the feet.
                ArtyPiece(o, SkillFxArt.ArtyGear, (int)(u * 30 + i) & 7, size + 8 * (i & 1), x + Cos(a) * d, y + Sin(a) * d * 0.7f + hop, 0, 1 - U(u, 0.8f, 1), 0, i % 3 == 0 ? 1 : 0, 0, u > 0.35f);
            }
        }

        // A jet of steam let out of a valve: one way, quick, thinning.
        static void ArtySteam(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float face, float far, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + life * 0.4f * i / count, u = (t - at) / (life * 0.6f);
                if (u < 0 || u >= 1) continue;
                float a = face + 24 * (Rnd(seed, i, 743) - 0.5f), d = far * Out(u);
                Put(o, FxShape.Smoke, FxRamp.Mist, 6 + (int)(4 * u), (int)(u * 3.9f), x + Cos(a) * d, y + Sin(a) * d + 5 * u, 0.75f * (1 - 0.6f * u));
            }
        }

        // The flare climbing off the pistol on a thread of smoke, and the star it leaves burning up there, dripping.
        static void ArtyFlare(List<FxStamp> o, float t, float from, float climb, float until, float x, float y, float tx, float ty, float size, int seed)
        {
            float age = t - from;
            if (age < 0 || t >= until) return;
            float u = Out(U(age, 0, climb)), px = x + (tx - x) * u, py = y + (ty - y) * u;
            for (int i = 0; i < 7; i++)
            {
                float v = i / 7f;
                if (v > u) break;
                float old = U(age - v * climb, 0, 0.85f);
                if (old < 1) Put(o, FxShape.Smoke, ArtySmoke, 6 + (i & 1) * 2, (int)(old * 3.9f), x + (tx - x) * v + 4 * old * (Rnd(seed, i, 744) - 0.3f), y + (ty - y) * v + 6 * old, 0.7f * (1 - 0.6f * old));
            }
            if (age < climb)
            {
                Aura(o, ArtyFire, 48, px, py, 0.9f);
                Put(o, FxShape.Glint, ArtyFire, 9, 1, px, py);
                return;
            }
            float burst = t - from - climb, left = U(until - t, 0, 0.3f), flick = 0.86f + 0.14f * Sin(t * 1900);
            Flare(o, ArtyFire, t, from + climb, 0.28f, size, tx, ty, seed);
            Aura(o, ArtyFire, size * 0.7f, tx, ty - 8 * burst, 0.85f * left * flick);
            Put(o, FxShape.Glint, ArtyFire, burst < 0.1f ? 19 : 13, 2, tx, ty - 8 * burst, left);
            // It drips as it burns.
            for (int i = 0; i < 6; i++)
            {
                float v = Frac(burst * 1.7f + i / 6f);
                Put(o, FxShape.Ember, ArtyFire, v < 0.5f ? 4 : 3, v < 0.6f ? 0 : 1, tx + (Rnd(seed, i, 745) - 0.5f) * (10 + 22 * v), ty - 8 * burst - 40 * v * v, (1 - v) * left, 90);
            }
        }

        // Dust (or smoke) driven one way along the floor, under everyone's feet: behind whoever fires, past where a shell came down.
        static void ArtyPush(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float life, float x, float y, float toward, float cone, float near, float far, int seed, int size = 7, float alpha = 0.7f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            for (int i = 0; i < count; i++)
            {
                float a = toward + cone * ((i + 0.2f + 0.6f * Rnd(seed, i, 760)) / count - 0.5f), d = near + (far - near) * Out(u) * (0.65f + 0.35f * Rnd(seed, i, 761));
                Put(o, FxShape.Smoke, ramp, size + 2 * (i & 1) + (int)(3 * u), (int)(u * 3.9f), x + Cos(a) * d, y + Sin(a) * d * 0.75f + 3 * u, alpha * (1 - 0.75f * u), 0, true);
            }
        }

        // Thin smoke going straight up from a muzzle or a hole, one curl after another: over the gun, never round it.
        static void ArtyRise(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float life, float x, float y, float high, int seed, int size = 6, float alpha = 0.6f)
        {
            for (int i = 0; i < count; i++)
            {
                float u = (t - from - 0.07f * i) / life;
                if (u < 0 || u >= 1) continue;
                Put(o, FxShape.Smoke, ramp, size + (int)(4 * u), (int)(u * 3.9f), x + 5 * u * (Rnd(seed, i, 762) - 0.35f), y + high * Out(u), alpha * (1 - 0.8f * u));
            }
        }

        // A chain pulled tight between two points, link by link.
        static void ArtyChain(List<FxStamp> o, float x0, float y0, float x1, float y1, float alpha = 1, bool ground = false)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy), face = (float)Math.Atan2(dy, dx) * Deg;
            int links = Math.Min(24, (int)(length / 7));
            for (int i = 0; i < links; i++)
            {
                float v = (i + 0.5f) / links;
                Put(o, FxShape.Streak, i % 2 == 0 ? ArtyIron : ArtyBrass, i % 2 == 0 ? 7 : 5, i % 2 == 0 ? 3 : 2, x0 + dx * v, y0 + dy * v, alpha, face, ground);
            }
        }

        // Four sights, one from each side, closed on a point to `half` of it.
        static void ArtySights(List<FxStamp> o, FxRamp ramp, float x, float y, float half, float alpha, int long_ = 7, int thick = 3, bool ground = false)
        {
            for (int i = 0; i < 4; i++) Put(o, FxShape.Streak, ramp, long_, thick, x + Cos(90 * i) * (half + long_ / 2f), y + Sin(90 * i) * (half + long_ / 2f), alpha, 90 * i + 180, ground);
        }

        // ---- the moment a skill is used ----
        // (Small, and by the hands: the guns are the class's picture, so what the caster gives off stays tools, sparks and
        // dust at their own feet; nothing stands over the field that is not really there.)

        static float ArtilleryCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, hx = dx * 13, hy = Body + dy * 13;
            int seed = c.Seed;
            switch (skill)
            {
                case "gun_turret":
                {
                    // The kit put down, two pulls of the wrench, a rap.
                    ArtyPush(o, ArtyDust, 4, t, 0.05f, 0.3f, dx * 10, dy * 8, face, 300, 5, 15, seed, 5, 0.55f);
                    for (int k = 0; k < 2; k++)
                    {
                        float at = 0.27f + 0.24f * k;
                        Warmth(o, ArtyFire, t, at, 0.28f, 88, hx, hy - Body, 0.65f);
                        ArtySparks(o, 7, t, at, hx, hy - 3, 90 - 50 * dx, 120, 34, seed + k);
                    }
                    if (In(t, 0.7f, 0.82f)) Put(o, FxShape.Glint, ArtyBrass, t < 0.75f ? 11 : 7, 1, hx, hy + 1);
                    return 0.95f;
                }
                case "shell_shot":
                {
                    // All the kick goes back: a short torn flame at the muzzle, a thread of smoke, and dust ploughed up behind the heels.
                    Warmth(o, ArtyFire, t, 0.02f, 0.5f, 176, hx + dx * 20, hy - Body + dy * 20, 0.95f);
                    for (int s = -1; s <= 1; s += 2) ArtyBlastAt(o, t, 0.02f, 0.2f, 48, hx, hy, face + 48 * s, seed + s, 0.9f);
                    ArtyBlastAt(o, t, 0.02f, 0.24f, 96, hx, hy, face, seed);
                    ArtyBlastAt(o, t, 0.02f, 0.16f, 48, hx, hy, face, seed, 1, false);
                    ArtySparks(o, 6, t, 0.02f, hx, hy, face, 50, 50, seed);
                    Burning(o, ArtyFire, 12, t, 0.02f, 74, seed, hx, hy, 60, face);
                    ArtyRise(o, ArtySmoke, 4, t, 0.08f, 0.5f, hx + dx * 6, hy + dy * 6 + 2, 22, seed, 5, 0.55f);
                    ArtyPush(o, ArtyDust, 7, t, 0.03f, 0.5f, -dx * 6, -dy * 5, face + 180, 80, 4, 34, seed, 8, 0.8f);
                    FxLayers.Rubble(o, ArtyDust, 3, t, 0.04f, 20, seed + 3, -dx * 10, -dy * 8);
                    ArtyCase(o, t, 0.2f, 0.95f, 12, -dx * 4, Body, (dx >= 0 ? -1 : 1) * 22, -6);
                    Quake(o, t, 0.02f, 0.08f);
                    return 0.95f;
                }
                case "mortar_turret":
                {
                    // Two stamps of the boot, a bomb let fall down the tube, and the tube coughs straight up.
                    float px = dx * 16, py = dy * 13;
                    for (int k = 0; k < 2; k++) ArtyPush(o, ArtyDust, 4, t, 0.05f + 0.24f * k, 0.28f, dx * 9, dy * 7, 90 + 180 * k, 360, 3, 12, seed + k, 5, 0.6f);
                    if (In(t, 0.32f, 0.47f))
                    {
                        float u = (t - 0.32f) / 0.15f;
                        ArtyPiece(o, SkillFxArt.ArtyShell, 0, 16, hx + (px - hx) * u, hy + 12 - 12 * u * u, 270, 1, 0, 1, 0, false);
                    }
                    Warmth(o, ArtyFire, t, 0.47f, 0.4f, 128, px, py, 0.85f);
                    ArtyBlastAt(o, t, 0.47f, 0.18f, 40, px, py + 14, 90, seed);
                    Burning(o, ArtyFire, 8, t, 0.47f, 46, seed, px, py + 16, 70, 90);
                    ArtyRise(o, ArtySmoke, 4, t, 0.5f, 0.45f, px, py + 18, 34, seed, 7, 0.6f);
                    return 1f;
                }
                case "move_turrets":
                {
                    // The hook thrown out on its chain, small, and pulled in again.
                    const float thrown = 0.31f;
                    ArtyPush(o, ArtyDust, 6, t, thrown, 0.4f, -dx * 5, -dy * 4, face + 180, 100, 3, 26, seed, 7, 0.7f);
                    // Where the hook bites: a splash of sparks, and the floor lit under it.
                    Warmth(o, ArtyFire, t, thrown + 0.13f, 0.36f, 104, hx + dx * 42, hy - Body + dy * 42, 0.75f);
                    ArtySparks(o, 7, t, thrown + 0.13f, hx + dx * 42, hy + dy * 42, face + 180, 170, 32, seed);
                    if (In(t, thrown - 0.14f, 0.78f))
                    {
                        float far = t < thrown ? 0 : t < thrown + 0.14f ? 38 * Out((t - thrown) / 0.14f) : 38 * (1 - U(t, thrown + 0.2f, 0.78f));
                        if (t < thrown)
                        {
                            // Swung once round over the head first.
                            float a = face + 200 + 900 * (t - thrown + 0.14f);
                            ArtyChain(o, 0, 26, Cos(a) * 13, 26 + Sin(a) * 6, 1, false);
                            ArtyPiece(o, SkillFxArt.ArtyHook, 0, 16, Cos(a) * 15, 26 + Sin(a) * 7, a, 1, 0, 0, 0, false, ArtyIron);
                        }
                        else if (far > 3)
                        {
                            ArtyChain(o, hx, hy, hx + dx * far, hy + dy * far);
                            ArtyPiece(o, SkillFxArt.ArtyHook, 0, 16, hx + dx * (far + 5), hy + dy * (far + 5), face, 1, 0, 0, 0, false, ArtyIron);
                        }
                    }
                    if (In(t, thrown, thrown + 0.08f)) Put(o, FxShape.Glint, ArtyIron, 9, 1, hx, hy);
                    return 0.78f;
                }
                case "scatter_turret":
                {
                    // Kicked open: one scuff of the boot, sparks off the lock.
                    const float blow = 0.295f;
                    ArtyPush(o, ArtyDust, 7, t, blow, 0.42f, dx * 9, dy * 7, face, 120, 3, 32, seed, 8, 0.7f);
                    Warmth(o, ArtyFire, t, blow, 0.34f, 112, dx * 14, dy * 12, 0.75f);
                    ArtySparks(o, 8, t, blow, dx * 12, 6 + dy * 10, face, 100, 40, seed);
                    if (In(t, blow, blow + 0.07f)) Put(o, FxShape.Glint, ArtyFire, 9, 1, dx * 12, 6 + dy * 10);
                    return 0.71f;
                }
                case "focus_fire":
                {
                    // The arm comes down on the one that is meant: a short line of light from the hand, and that is all; the rest
                    // is on the enemy and at the guns.
                    const float chop = 0.45f;
                    if (In(t, 0.1f, chop)) Put(o, FxShape.Glint, ArtyBrass, 5 + 2 * ((int)(t * 20) & 1), 1, 0, 34);
                    for (int i = 0; i < 3; i++)
                    {
                        float u = (t - chop - 0.03f * i) / 0.2f;
                        if (u >= 0 && u < 1) Put(o, FxShape.Streak, ArtyFire, 11 - 2 * i, 2, hx + dx * (8 + 34 * u), hy + dy * (8 + 34 * u), 1 - u, face);
                    }
                    Warmth(o, ArtyFire, t, chop, 0.34f, 112, dx * 16, dy * 14, 0.7f);
                    Burning(o, ArtyFire, 8, t, chop, 52, seed, hx, hy, 50, face);
                    ArtyPush(o, ArtyDust, 5, t, chop, 0.36f, 0, 0, 90, 360, 5, 21, seed, 6, 0.6f);
                    return 0.76f;
                }
                case "ammo_crate":
                {
                    // Heaved off the shoulder and down; the crate itself is where it was put (Later).
                    const float lid = 0.38f;
                    ArtyPush(o, ArtyDust, 6, t, 0.16f, 0.4f, dx * 8, dy * 6, face, 280, 4, 23, seed, 7, 0.65f);
                    if (In(t, lid, lid + 0.1f)) Put(o, FxShape.Glint, ArtyBrass, 9, 1, hx, hy);
                    ArtySparks(o, 6, t, lid, hx, hy, 90, 100, 28, seed);
                    return 0.8f;
                }
                case "bunker_field":
                {
                    // The stake driven in by the caster's own foot; the walls come up round the guns.
                    const float drive = 0.05f, locked = 0.47f;
                    Warmth(o, ArtyFire, t, drive, 0.4f, 120, dx * 10, dy * 8, 0.8f);
                    ArtyPush(o, ArtyDust, 8, t, drive, 0.42f, dx * 9, dy * 7, 0, 360, 6, 28, seed, 8, 0.7f);
                    ArtySparks(o, 9, t, drive, dx * 10, 4 + dy * 8, 90, 160, 40, seed);
                    FxLayers.Rubble(o, ArtyDust, 2, t, drive, 14, seed, dx * 9, dy * 7);
                    if (In(t, locked, locked + 0.1f)) Put(o, FxShape.Glint, ArtyBrass, 9, 1, hx, hy);
                    return 0.8f;
                }
                case "gunnery":
                {
                    // Full: the needle of a pressure gauge runs round to its stop and the valve lifts.
                    const float full = 0.26f;
                    float y = 40 + 3 * Out(U(t, 0, 0.2f)), gone = U(t, 0.5f, 0.72f);
                    ArtyPiece(o, SkillFxArt.ArtyGauge, t < full ? (int)(6.9f * Out(U(t, 0, full))) : t < 0.5f ? 7 : 6, t < 0.05f ? 20 : 24, 0, y + (t > full ? 2 * Sin((t - full) * 4200) * (1 - U(t, full, 0.45f)) : 0), 0, 1, gone, 0, 0, false);
                    for (int side = -1; side <= 1; side += 2) ArtySteam(o, 3, t, full, 0.35f, side * 13, y, side > 0 ? 20 : 160, 13, seed + side);
                    ArtySparks(o, 4, t, full, 0, y + 9, 90, 140, 18, seed);
                    return 0.72f;
                }
                case "detonate":
                {
                    // The handle driven down, and fire runs out along the wires to every gun there is: no more than the wires, so the
                    // one who pushed it stands clear of what is about to happen.
                    const float push = 0.045f;
                    Warmth(o, ArtyFire, t, push, 0.34f, 112, hx, hy - Body, 0.8f);
                    ArtySparks(o, 9, t, push, hx, hy - 6, 90, 160, 36, seed);
                    ArtyPush(o, ArtyDust, 6, t, push, 0.4f, 0, 0, 90, 360, 6, 26, seed, 7, 0.65f);
                    int guns = c.Points == null ? 0 : c.Points.Length / 2;
                    for (int i = 0; i < guns; i++)
                    {
                        float gx = c.Points[2 * i], gy = c.Points[2 * i + 1];
                        // The floor lit along the wire as the fire goes by.
                        for (int k = 0; k < 2; k++) Warmth(o, ArtyFire, t, push + 0.07f * (k + 1) / 3, 0.24f, 72, gx * (k + 1) / 3, gy * (k + 1) / 3, 0.6f);
                        for (int k = 0; k < 7; k++)
                        {
                            float v = (k + 1) / 8f, burnt = U(t, push + 0.07f * v, push + 0.07f * v + 0.22f);
                            if (t < push + 0.07f * v || burnt >= 1) continue;
                            Put(o, FxShape.Streak, ArtyFire, 7, burnt < 0.4f ? 2 : 1, hx + (gx - hx) * v, hy * (1 - v) + gy * v, 1 - burnt, (float)Math.Atan2(gy - hy, gx - hx) * Deg, true);
                        }
                    }
                    Quake(o, t, push, 0.1f);
                    return 0.46f;
                }
                case "fire_mission":
                {
                    // The flare goes up; two guns far out behind answer it, one flash each, and are dark again before the first shell
                    // is down: then there is only the ground that was named.
                    const float order = 0.71f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float fires = order + (side > 0 ? 0.13f : 0), shown = U(t, 0.1f, 0.3f) * (1 - U(t, fires + 0.06f, fires + 0.24f)), kick = t > fires ? 5 * (float)Math.Exp(-(t - fires) * 8) : 0;
                        float gx = side * (104 + kick), gy = 46;
                        Warmth(o, ArtyFire, t, fires, 0.4f, 208, gx + side * 10, gy, 1);
                        ArtyPiece(o, SkillFxArt.ArtySiege, t < fires ? 4 : 6, 80, gx, gy, 0, 0.8f * shown, 0, side > 0 ? 0 : 1, t < fires ? ArtyDeep : ArtyShade, true, ArtyIron);
                        ArtyBlastAt(o, t, fires, 0.24f, 96, gx + side * 30, gy + 18, side > 0 ? 27 : 153, seed + side);
                        Burning(o, ArtyFire, 8, t, fires, 64, seed + side, gx + side * 34, gy + 20, 60, side > 0 ? 27 : 153);
                        // Their shells, up and over.
                        for (int i = 0; i < 3; i++)
                        {
                            float at = fires + 0.03f + 0.05f * i, u = U(t, at, at + 0.26f), a = side > 0 ? 50 : 130;
                            if (u > 0 && u < 1) Put(o, FxShape.Streak, ArtyFire, 20, 3, gx + side * 34 + Cos(a) * 130 * u, gy + 20 + Sin(a) * 130 * u, 1 - u * u, a);
                        }
                    }
                    // The flare's own light lies on the floor as long as it burns, and its sparks rain down.
                    if (In(t, 0.035f, 1.11f)) Lit(o, ArtyFire, 256, 0, 14, 0.6f * U(t, 0.03f, 0.3f) * (1 - U(t, 0.75f, 1.11f)) * (0.85f + 0.15f * (float)Math.Sin(t * 40)));
                    ArtyFlare(o, t, 0.035f, 0.32f, 1.1f, dx * 5, Body + 12, 0, 84, 64, seed);
                    for (int i = 0; i < 14; i++)
                    {
                        float at = 0.32f + 0.5f * Rnd(seed, i, 891), u = U(t, at, at + 0.5f);
                        if (u > 0 && u < 1) Put(o, FxShape.Ember, ArtyFire, 3, u < 0.5f ? 0 : 1, (Rnd(seed, i, 892) - 0.5f) * 110 * (0.3f + u), 84 - 62 * u * u, 1 - u * u, 90);
                    }
                    ArtyPush(o, ArtyDust, 3, t, order, 0.3f, 0, 0, 90, 360, 3, 13, seed, 5, 0.55f);
                    return 1.11f;
                }
            }
            return -1;
        }

        // The great gun (the real one is where it was put: TurretArt, and Later). What the hands do for it: bolts home, one
        // after another, then the arm that lets the first shell go.
        static float ArtillerySiege(in FxContext c, float t, List<FxStamp> o)
        {
            const float hush = 1.86f, fire = 2.06f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 13, hy = Body + dy * 13;
            int seed = c.Seed;
            for (int k = 0; k < 4; k++)
            {
                float at = 0.3f + 0.34f * k;
                ArtySparks(o, 8, t, at, hx, hy - 2, 90 - 40 * dx, 130, 40, seed + k);
                Warmth(o, ArtyFire, t, at, 0.34f, 144, hx, hy - Body, 0.9f);
                Burning(o, ArtyFire, 5, t, at, 56, seed + 40 + k, hx, hy - 2, 150, 90);
                if (In(t, at, at + 0.07f)) Put(o, FxShape.Glint, ArtyBrass, 13, 1, hx, hy - 2);
                ArtyPush(o, ArtyDust, 2, t, at, 0.25f, 0, 0, 90 * k, 200, 4, 12, seed + k, 5, 0.5f);
            }
            if (In(t, hush, fire)) Put(o, FxShape.Glint, ArtyFire, 5 + 2 * ((int)(t * 24) & 1), 1, 0, 36);
            Warmth(o, ArtyFire, t, fire, 0.54f, 320, 0, 0, 1);
            FxLayers.Splits(o, ArtyFire, 7, t, fire, fire + 0.52f, 52, seed + 8, 0, -3);
            Roller(o, ArtyDust, 11, t, fire, 0.52f, 26, 76, 40, seed + 9, 0, -2, 0.8f);
            Spray(o, ArtyFire, SkillFxArt.Outward, t, fire, 0.5f, 224, 0, 0, seed, 0.95f, true);
            Quake(o, t, fire, 0.3f);
            return 2.6f;
        }

        // Four small guns round the caster. What joins them is one axle each, run out from the feet in the order they are bolted
        // down and taken in again; the guns and the ground between them are left to be seen.
        static float ArtilleryBattery(in FxContext c, float t, List<FxStamp> o)
        {
            const float order = 1.32f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 13, hy = Body + dy * 13, face = c.Dir * Deg;
            int seed = c.Seed;
            for (int k = 0; k < 4; k++)
            {
                float at = 0.06f + 0.1f * k, a = 45 + 90 * k, gone = U(t, at + 0.4f, at + 0.6f), reach = 21 * Out(U(t, at, at + 0.14f));
                if (t < at || gone >= 1) continue;
                float ax = Cos(a), ay = Sin(a);
                Put(o, FxShape.Streak, ArtyIron, SkillFxArt.Even(Math.Max(4, reach - 6)), 3, ax * (6 + (reach - 6) / 2), ay * (6 + (reach - 6) / 2), 1 - gone, a, true);
                // A ring of teeth at its end bites once round and lets go.
                ArtyPiece(o, SkillFxArt.ArtyGear, (int)(12 * (t - at) / 0.5f) & 7, 16, ax * reach, ay * reach, 0, 1, gone);
                ArtySparks(o, 5, t, at + 0.14f, ax * reach, 3 + ay * reach, a, 120, 30, seed + k);
                Warmth(o, ArtyFire, t, at + 0.14f, 0.42f, 160, ax * 30, ay * 30, 1);
                Burning(o, ArtyFire, 6, t, at + 0.14f, 56, seed + 20 + k, ax * reach, 3 + ay * reach, 90, a);
            }
            ArtyPush(o, ArtyDust, 5, t, 0.05f, 0.35f, 0, 0, 90, 360, 6, 20, seed, 6, 0.55f);
            if (In(t, order, order + 0.09f)) Put(o, FxShape.Glint, ArtyFire, 11, 1, hx, hy + 4);
            // The order: fire goes out four ways at once, between the guns, and the dust is thrown clear of them and gone before they speak.
            Warmth(o, ArtyFire, t, order, 0.6f, 352, 0, 0, 1);
            if (t >= order)
                for (int k = 0; k < 4; k++)
                {
                    float a = 90 * k, ax = Cos(a), ay = Sin(a), at = order + 0.03f * k;
                    ArtyBlastAt(o, t, at, 0.28f, 80, ax * 22, ay * 22, a, seed + k);
                    Burning(o, ArtyFire, 7, t, at, 120, seed + 30 + k, ax * 20, 4 + ay * 20, 60, a);
                }
            FxLayers.Splits(o, ArtyFire, 9, t, order, order + 0.62f, 78, seed + 31, 0, -2);
            Roller(o, ArtyDust, 13, t, order, 0.5f, 48, 104, 48, seed + 32, 0, 0, 0.8f);
            Spray(o, ArtyFire, SkillFxArt.Outward, t, order, 0.5f, 256, 0, 0, seed, 0.95f, true);
            Quake(o, t, order, 0.45f, 0.14f);
            return 1.95f;
        }

        // ---- in flight ----

        static float ArtilleryShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            switch (skill)
            {
                case "gun_turret":
                case "battery":
                {
                    // A turret's round: one thin line, its nose bright, so that a row of them reads as a line of fire and the small
                    // guns' as four shorter ones. It leaves the muzzle, which stands higher than the line it flies on.
                    bool small = skill == "battery";
                    float up = (small ? 8 : 11) * (1 - U(t, 0, 0.2f));
                    int length = small ? 9 : 17;
                    Put(o, FxShape.Streak, ArtyFire, length, 2, -dx * length * 0.5f, up - dy * length * 0.5f, 0.95f, face);
                    Put(o, FxShape.Streak, ArtyFire, length, 1, -dx * length * 1.3f, up - dy * length * 1.3f, 0.5f, face);
                    Put(o, FxShape.Dot, small ? ArtyBrass : ArtyFire, 2, 3, dx, up + dy);
                    return 9;
                }
                case "shell_shot":
                {
                    // The shell itself, long and heavy and brighter than anything behind it: a short flame at its tail, a thin line of
                    // smoke; where it is going to burst, a ring of teeth on the floor.
                    float back = Math.Min(44, 256 * t);
                    for (int i = 0; i < 5; i++)
                    {
                        float v = (i + Frac(t * 9)) / 5, d = 18 + back * v;
                        Put(o, FxShape.Smoke, ArtySmoke, 4 + (int)(3 * v), (int)(v * 3.9f), -dx * d, -dy * d + 3 * v, 0.55f * (1 - 0.8f * v));
                    }
                    for (int i = 0; i < 2; i++) Put(o, FxShape.Streak, ArtyFire, 11 - 4 * i, 3 - i, -dx * (18 + 7 * i), -dy * (18 + 7 * i), 0.85f - 0.3f * i, face);
                    ArtyPiece(o, SkillFxArt.ArtyShell, 1, 40, 0, 0, face, 1, 0, 0, 0, false, ArtyBrass);
                    Put(o, FxShape.Glint, ArtyBrass, 7, 1, dx * 15, dy * 15 + 2, 0.9f);
                    if (c.Mark > 0) ArtyAim(o, t, c.MarkX, c.MarkY, c.Mark, 0.8f);
                    return 9;
                }
            }
            return -1;
        }

        // Where a shell will land: a toothed ring going round and four ticks closing on the middle.
        static void ArtyAim(List<FxStamp> o, float t, float x, float y, float R, float alpha)
        {
            Put(o, FxShape.Broken, ArtyBrass, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(2, 8, (int)(t * 12) & 7), x, y, alpha, 0, true);
            for (int i = 0; i < 4; i++)
            {
                float a = 45 + 90 * i, d = R * (0.95f - 0.35f * Frac(t * 2.5f));
                Put(o, FxShape.Streak, ArtyBrass, 7, 2, x + Cos(a) * d, y + Sin(a) * d, alpha, a + 180, true);
            }
        }
    }
}
