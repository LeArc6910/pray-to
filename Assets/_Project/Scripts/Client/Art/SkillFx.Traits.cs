using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The boss weapons' traits as they show (Docs/WeaponTable.md 4절): a program for each trait's phase, in its boss's colours.
    // Small and short, for they come with ordinary blows; only what lasts on the host (a pit, a pool of lava, a sentence) lasts
    // here. Laid out from where the host says, a mark on somebody from their feet. Context: Radius the reach or how far along
    // the way, in pixels, the same as Length.
    static partial class SkillFx
    {
        const string TraitPrefix = "trait_";

        // How long each lasting one goes on, as World.WeaponTraits.cs has it.
        const float SandLife = 1.2f, LavaLife = 2.5f, StarFall = 0.7f, SoulTime = 0.3f, ScorchLife = 3, SilkLife = 3, WorkerBeat = 0.5f, WaveRun = 13 * 16, TideRun = 9 * 16, FeatherRun = 26 * 16;

        public static string TraitId(GearEffectKind kind, TraitPhase phase) =>
            TraitPrefix + kind.ToString().Substring("Trait".Length).ToLowerInvariant() + (phase == TraitPhase.Start ? "_start" : phase == TraitPhase.Mark ? "_mark" : "");

        public static bool IsTrait(string skill) => skill != null && skill.StartsWith(TraitPrefix, StringComparison.Ordinal);

        static float TraitCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, L = c.Length, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                // The cave warden: the ground cracks open in a straight line, stone jumping at its head.
                case "trait_wave":
                {
                    float run = L / WaveRun, head = L * U(t, 0, run);
                    for (int i = 0; i * 14 < head; i++)
                    {
                        float at = i * 14 + 7, born = at / WaveRun;
                        Put(o, FxShape.Crack, FxRamp.Dust, 16, SkillFxArt.SplitFrame(i + seed, t - born < 0.15f ? 0 : 1), dx * at, dy * at, 1 - U(t, run + 0.15f, run + 0.45f), face, true);
                        FxLayers.Rubble(o, FxRamp.Dust, 2, t, born, 9, seed + i, dx * at, dy * at);
                    }
                    if (t < run)
                    {
                        Put(o, FxShape.Crescent, FxRamp.Dust, 13, 120, dx * (head - 9), dy * (head - 9), 1, face);
                        Put(o, FxShape.Crescent, FxRamp.Steel, 11, 90, dx * (head - 9), dy * (head - 9), 0.8f, face);
                    }
                    return run + 0.6f;
                }
                // The antlion: a pit turning inward, grains pouring to its middle, jaws closing at the end.
                case "trait_sandpit":
                {
                    if (!In(t, 0, SandLife + 0.25f)) return SandLife + 0.25f;
                    float open = Out(U(t, 0, 0.15f)), fade = 1 - U(t, SandLife, SandLife + 0.25f);
                    Put(o, FxShape.Puddle, FxRamp.Sand, SkillFxArt.Even(2 * R * open), (int)(t * 6) & 3, 0, 0, 0.85f * fade, 0, true);
                    Put(o, FxShape.Puddle, FxRamp.Dust, SkillFxArt.Even(R * open), (int)(t * 8) & 3, 0, 0, 0.9f * fade, 0, true);
                    for (int i = 0; i < 8; i++)
                    {
                        float p = Frac(t * 1.6f + i * 0.37f), angle = i * 45 + t * 170 + p * 80, far = R * (1 - p);
                        Put(o, FxShape.Grains, FxRamp.Sand, 7, (int)(t * 12 + i) & 3, Cos(angle) * far, Sin(angle) * far * 0.85f, fade * (0.4f + 0.6f * p), angle + 200, true);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float shut = 45 - 35 * Math.Abs((float)Math.Sin(t * Math.PI / (SandLife / 3)));
                        Put(o, FxShape.Crescent, FxRamp.Blood, 7, 80, 0, 2, fade, 90 + side * shut);
                    }
                    return SandLife + 0.25f;
                }
                // The crystal queen: a seed set in the target, then all its shards at once.
                case "trait_seed_mark":
                {
                    const float life = 5;
                    float grow = Out(U(t, 0, 0.12f)), beat = 0.5f + 0.5f * (float)Math.Sin(t * 7);
                    if (t < life)
                    {
                        Put(o, FxShape.Shard, FxRamp.Crystal, (int)(3 + 5 * grow), 2, 0, Body + 3, 1, 90);
                        Put(o, FxShape.Shard, FxRamp.Crystal, (int)(2 + 3 * grow), 0, 3, Body + 1, 1, 40);
                        if (beat > 0.8f) Put(o, FxShape.Glint, FxRamp.Crystal, 5, 0, 1, Body + 6);
                    }
                    return life;
                }
                case "trait_seed":
                {
                    Fly(o, FxShape.Shard, FxRamp.Crystal, 8, 1, 9, t, 0, 0.26f, 3, R, seed, aimed: true);
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, FxRamp.Crystal, t < 0.05f ? 15 : 11, 2, 0, 0);
                    Ring(o, FxRamp.Crystal, t, 0, R, 1, 0.1f, 0.24f);
                    FxLayers.Embers(o, FxRamp.Crystal, 6, t, 0.03f, R, seed);
                    if (In(t, 0, 0.2f)) FxLayers.Light(o, FxRamp.Crystal, R * 1.4f, 0.7f * (1 - U(t, 0.05f, 0.2f)));
                    return 0.45f;
                }
                // The mad general: a boil swells and bursts into green fumes.
                case "trait_plague":
                {
                    if (In(t, 0, 0.08f)) Put(o, FxShape.Lump, FxRamp.Moss, (int)(8 + 90 * t), 4, 0, 0);
                    Put(o, FxShape.Puddle, FxRamp.Moss, SkillFxArt.Even(2 * R * Out(U(t, 0.05f, 0.18f))), (int)(t * 6) & 3, 0, 0, 0.7f * (1 - U(t, 0.35f, 0.7f)), 0, true);
                    Puffs(o, FxRamp.Moss, 8, t, 0.05f, 0.65f, 3, R, seed, 9, 0.7f);
                    Fly(o, FxShape.Lump, FxRamp.Moss, 4, 4, 8, t, 0.05f, 0.35f, 2, R, seed, hop: 9);
                    Float(o, FxShape.Edge, FxRamp.Moss, 4, 1, 6, t, 0.1f, 0.6f, R * 0.7f, 12, seed);
                    return 0.75f;
                }
                // The tide serpent: a breaker rolling out, and the same drawn back.
                case "trait_tide":
                {
                    float run = L / TideRun, back = t < run ? 0 : 1, at = L * (back == 0 ? U(t, 0, run) : 1 - U(t, run, 2 * run));
                    float way = back == 0 ? face : face + 180, fade = 1 - U(t, 2 * run, 2 * run + 0.2f);
                    Put(o, FxShape.Strip, FxRamp.Lake, 34, SkillFxArt.StripFrame(at, (int)(t * 8)), dx * at / 2, dy * at / 2, 0.45f * fade, face, true);
                    if (t < 2 * run)
                    {
                        float bx = dx * at - Cos(way) * 12, by = dy * at - Sin(way) * 12;
                        Put(o, FxShape.Crescent, FxRamp.Lake, 24, 110, bx, by, 1, way);
                        Put(o, FxShape.Crescent, FxRamp.Cold, 21, 100, bx, by, 0.9f, way);
                        Put(o, FxShape.Crescent, FxRamp.Lake, 17, 90, bx, by, 0.6f, way);
                        for (int i = 0; i < 5; i++)
                        {
                            float spread = way + (i - 2) * 22, hop = 5 * Math.Abs((float)Math.Sin(t * 14 + i * 1.7f));
                            Put(o, FxShape.Dot, FxRamp.Cold, 2, 3, bx + Cos(spread) * 25, by + Sin(spread) * 25 + hop);
                        }
                    }
                    return 2 * run + 0.2f;
                }
                // The crown wraith: a crowned soul leaves the struck one for another.
                case "trait_soul_start":
                {
                    if (t >= SoulTime) return SoulTime;
                    float u = t / SoulTime, far = Math.Max(L, 1), bow = (L < 8 ? 18 : 10) * (float)Math.Sin(u * Math.PI);
                    float x = L < 8 ? bow * Cos(u * 360) : dx * far * u - dy * bow, y = (L < 8 ? bow * Sin(u * 360) : dy * far * u + dx * bow) + 2;
                    Put(o, FxShape.Wisp, FxRamp.Soul, 8, 0, x, y, 1, L < 8 ? u * 360 + 90 : face + 40 * (float)Math.Cos(u * Math.PI));
                    for (int i = -1; i <= 1; i++) Put(o, FxShape.Dot, FxRamp.Gold, 2, 2, x + i * 3, y + 6 + (i == 0 ? 1 : 0));
                    FxLayers.Light(o, FxRamp.Soul, 16, 0.5f, x, y);
                    return SoulTime;
                }
                case "trait_soul":
                {
                    Float(o, FxShape.Wisp, FxRamp.Soul, 4, 0, 4, t, 0, 0.4f, 8, 14, seed);
                    FxLayers.Shock(o, FxRamp.Soul, t, 0, 12, life: 0.24f);
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Soul, 11, 1, 0, 0);
                    return 0.42f;
                }
                // The lava titan: the gathered blow leaves a pool that seethes.
                case "trait_lava":
                {
                    float open = Out(U(t, 0, 0.14f)), fade = 1 - U(t, LavaLife - 0.3f, LavaLife);
                    if (In(t, 0, SkillFxArt.BurstLife)) FxLayers.Ball(o, FxRamp.Fire, t, 0, R * 0.6f, seed);
                    FxLayers.Embers(o, FxRamp.Fire, 8, t, 0.03f, R * 1.1f, seed);
                    FxLayers.Scorch(o, t, 0, LavaLife + 0.4f, R * 1.1f, seed);
                    if (t < LavaLife)
                    {
                        Put(o, FxShape.Puddle, FxRamp.Fire, SkillFxArt.Even(2 * R * open), (int)(t * 5) & 3, 0, 0, 0.9f * fade, 0, true);
                        Put(o, FxShape.Dashes, FxRamp.Fire, SkillFxArt.Even(2 * R), (int)(t * 5) & 1, 0, 0, 0.6f * fade, 0, true);
                        Flames(o, 4, t, 0.1f, LavaLife - 0.2f, R * 0.7f, seed);
                        FxLayers.Light(o, FxRamp.Fire, R * 1.5f, 0.5f * fade);
                    }
                    return LavaLife + 0.4f;
                }
                // The vein eater: rows of teeth close on the same one, wider each time (Radius: how many bites, in fours).
                case "trait_gnaw":
                {
                    const float life = 0.24f;
                    int bites = Math.Max(1, (int)Math.Round(R / 4));
                    float shut = 9 * (1 - Out(U(t, 0, 0.09f))), fade = 1 - U(t, 0.14f, life);
                    int teeth = 2 + Math.Min(3, bites / 2);
                    for (int i = 0; i < teeth; i++)
                    {
                        float x = (i - (teeth - 1) / 2f) * 4;
                        Put(o, FxShape.Shard, FxRamp.Steel, 6, 0, x, 4 + shut, fade, 270);
                        Put(o, FxShape.Shard, FxRamp.Steel, 6, 0, x + 2, -4 - shut, fade, 90);
                    }
                    FxLayers.Embers(o, FxRamp.Blood, 2 + bites, t, 0.07f, 8 + bites * 2, seed, life: 0.18f);
                    return 0.4f;
                }
                // The shrine samurai: the drawn blade met as they raised theirs: one long cut and petals.
                case "trait_iai":
                {
                    float cut = face + 62;
                    if (In(t, 0, 0.3f)) Put(o, FxShape.Cut, FxRamp.Blossom, 60, t < 0.1f ? 3 : t < 0.18f ? 2 + 4 : 1 + 8, 0, 0, 1, cut);
                    if (In(t, 0.04f, 0.26f)) Put(o, FxShape.Cut, FxRamp.Steel, 36, t < 0.12f ? 2 : 1 + 4, 0, 0, 0.9f, cut - 20);
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Blossom, 15, 2, 0, 0);
                    for (int i = 0; i < 7; i++)
                    {
                        float p = U(t, 0.05f, 0.7f), angle = i * 51 + Rnd(seed, i, 5) * 30, far = 6 + 18 * Out(p);
                        if (t > 0.05f) Put(o, FxShape.Petal, FxRamp.Blossom, 4, (int)(t * 10 + i) & 3, Cos(angle) * far, Sin(angle) * far - 8 * p, 1 - p * p);
                    }
                    return 0.7f;
                }
                // The void lord: a shade of the blow hangs there, then falls again.
                case "trait_echo_start":
                {
                    const float life = 0.35f;
                    if (t < life)
                    {
                        Put(o, FxShape.Smear, FxRamp.Violet, 15, 120, -dx * 6, Body - dy * 6, 0.3f + 0.3f * U(t, 0, life), face);
                        Gather(o, FxRamp.Violet, t, life, 15, 4, seed);
                    }
                    return life;
                }
                case "trait_echo":
                {
                    int wide = 10 * (int)Math.Round((60 + 90 * Out(U(t, 0, 0.12f))) / 10);
                    Put(o, FxShape.Smear, FxRamp.Violet, 17, wide, -dx * 6, -dy * 6, 1 - U(t, 0.12f, 0.26f), face);
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, FxRamp.Violet, 11, 1, 0, 0);
                    FxLayers.Embers(o, FxRamp.Violet, 6, t, 0, 15, seed, cone: 140, toward: face, life: 0.2f);
                    return 0.4f;
                }
                // The black knight: what was taken given back, a black burst all round.
                case "trait_grudge":
                {
                    FxLayers.Shock(o, FxRamp.Blackfire, t, 0.02f, R, life: 0.36f);
                    Ring(o, FxRamp.Blackfire, t, 0, R, 3, 0.12f, 0.34f);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 45 + 20 * Rnd(seed, i, 3), far = R * Out(U(t, 0, 0.16f));
                        if (t < 0.4f) Put(o, FxShape.Spear, FxRamp.Blackfire, 14, t < 0.2f ? 0 : 1, Cos(angle) * far * 0.75f, Sin(angle) * far * 0.75f, 1 - U(t, 0.18f, 0.4f), angle);
                    }
                    FxLayers.Embers(o, FxRamp.Blood, 9, t, 0.04f, R, seed);
                    if (In(t, 0, 0.2f)) FxLayers.Light(o, FxRamp.Blood, R * 1.3f, 0.6f);
                    return 0.6f;
                }
                // The silk mother: a thread drawn tight between two, or wound round one alone.
                case "trait_thread":
                {
                    const float life = 0.36f;
                    float drawn = L * Out(U(t, 0, 0.08f)), fade = 1 - U(t, 0.2f, life);
                    if (t < life && L >= 4)
                    {
                        float shake = t < 0.2f ? 1.5f * (float)Math.Sin(t * 90) : 0;
                        Put(o, FxShape.Streak, FxRamp.Steel, SkillFxArt.Step4(drawn), 1, dx * drawn / 2 - dy * shake, dy * drawn / 2 + dx * shake, fade, face);
                        Put(o, FxShape.Tether, FxRamp.Plain, SkillFxArt.Step4(drawn), (int)(t * 16) & 3, dx * drawn / 2, dy * drawn / 2, fade * 0.7f, face);
                    }
                    if (t < life) Put(o, FxShape.Broken, FxRamp.Steel, 14, 1, 0, 0, fade, t * 200);
                    if (In(t, 0.06f, life)) Put(o, FxShape.Broken, FxRamp.Steel, 14, 1, dx * L, dy * L, fade, -t * 200);
                    FxLayers.Embers(o, FxRamp.Steel, 5, t, 0.08f, 11, seed, dx * L, dy * L, life: 0.18f);
                    return 0.45f;
                }
                case "trait_thread_mark":
                {
                    const float life = 0.32f;
                    if (t < life)
                    {
                        float tight = 1 - 0.45f * Out(U(t, 0, 0.16f)), fade = 1 - U(t, 0.18f, life);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Broken, FxRamp.Steel, SkillFxArt.Even((24 - i * 5) * tight), 1, 0, 0, fade, i * 40 + t * 240);
                        for (int i = 0; i < 4; i++) Put(o, FxShape.Streak, FxRamp.Plain, 10, 1, Cos(i * 45) * 1, Sin(i * 45) * 1, fade * 0.6f, i * 45);
                    }
                    return life;
                }
                // The royal colossus: they who stood their ground bring its weight down.
                case "trait_stand":
                {
                    float drop = 22 * (1 - U(t, 0, 0.06f));
                    if (t < 0.2f) Put(o, FxShape.Shield, FxRamp.Gold, 20, 1, 0, 4 + drop, 1 - U(t, 0.1f, 0.2f));
                    FxLayers.Splits(o, FxRamp.Gold, 6, t, 0.05f, 0.8f, R, seed);
                    FxLayers.Shock(o, FxRamp.Gold, t, 0.05f, R, life: 0.26f, ground: true);
                    FxLayers.Rubble(o, FxRamp.Gold, 5, t, 0.05f, R * 0.8f, seed);
                    return 0.85f;
                }
                // The plague marshal: a rat at their feet, biting every half second.
                case "trait_rats_start":
                case "trait_rats":
                {
                    const float life = 0.5f;
                    if (t >= life) return life;
                    bool comes = skill == "trait_rats_start";
                    float jump = comes ? 0 : 6 * (float)Math.Sin(Math.PI * U(t, 0, 0.16f)), u = Out(U(t, 0, 0.3f));
                    float x = comes ? -26 * (1 - u) - 9 : -9 + (t < 0.16f ? 5 * U(t, 0, 0.08f) : 5 * (1 - U(t, 0.16f, 0.3f))), y = -5 + jump;
                    float scurry = (int)(t * 20) & 1;
                    Put(o, FxShape.Shadow, FxRamp.Smoke, 8, 0, x, -7, 0.6f, 0, true);
                    Put(o, FxShape.Streak, FxRamp.Blossom, 7, 1, x - 6, y - 1 + scurry, 0.9f, 160);
                    Put(o, FxShape.Lump, FxRamp.Shade, 7, 3 * 4 + (int)scurry, x, y);
                    Put(o, FxShape.Lump, FxRamp.Shade, 5, 2 * 4, x + 3, y + 1);
                    Put(o, FxShape.Dot, FxRamp.Danger, 1, 3, x + 4, y + 2);
                    if (!comes && t > 0.06f) FxLayers.Embers(o, FxRamp.Blood, 4, t, 0.07f, 9, seed, x + 6, y, life: 0.16f);
                    return life;
                }
                // The gate twins: the other twin's blade, from the far side.
                case "trait_twin_start":
                {
                    const float strike = 0.14f, life = 0.4f;
                    float at = 24 - 24 * U(t, 0.04f, strike), fade = 1 - U(t, strike + 0.06f, life);
                    // Dir is already the way back toward the player.
                    if (t < 0.24f) Put(o, FxShape.Blade, FxRamp.Night, 18, 0, -dx * at, -dy * at, t < 0.04f ? 0.6f : fade, face);
                    if (In(t, 0.08f, life))
                    {
                        Put(o, FxShape.Smear, FxRamp.Night, 15, 150, -dx * 5, -dy * 5, fade, face);
                        Put(o, FxShape.Crescent, FxRamp.Steel, 12, 110, -dx * 5, -dy * 5, 0.7f * fade, face);
                    }
                    FxLayers.Embers(o, FxRamp.Night, 5, t, strike, 14, seed, cone: 120, toward: face, life: 0.2f);
                    return life;
                }
                // The ember keeper, alone: their shadow stays where they stood, then swings the same way once more. Embers in
                // place of its twin's night.
                case "trait_lone_start":
                {
                    const float wait = 0.35f;
                    if (t >= wait) return wait;
                    float rise = Out(U(t, 0, 0.14f)), drawn = 150 - 40 * U(t, 0.1f, wait);
                    Put(o, FxShape.Puddle, FxRamp.Shade, SkillFxArt.Even(16 * rise), (int)(t * 6) & 3, 0, -5, 0.7f, 0, true);
                    Put(o, FxShape.Lump, FxRamp.Shade, 9, 0, 0, -6 + 4 * rise, 0.9f * rise);
                    Put(o, FxShape.Lump, FxRamp.Shade, 6, 0, 0, -6 + 11 * rise, 0.9f * rise);
                    Put(o, FxShape.Blade, FxRamp.Fire, 14, 0, Cos(face + drawn) * 8, Sin(face + drawn) * 8, rise, face + drawn);
                    Float(o, FxShape.Ember, FxRamp.Fire, 3, 1, 4, t, 0.04f, 0.32f, 7, 11, seed);
                    return wait;
                }
                case "trait_lone":
                {
                    const float life = 0.4f;
                    float u = Out(U(t, 0, 0.12f)), fade = 1 - U(t, 0.16f, life);
                    if (t < 0.2f)
                    {
                        Put(o, FxShape.Lump, FxRamp.Shade, 9, 0, 0, -2, 0.9f * (1 - U(t, 0.08f, 0.2f)));
                        Put(o, FxShape.Lump, FxRamp.Shade, 6, 0, 0, 5, 0.9f * (1 - U(t, 0.08f, 0.2f)));
                    }
                    if (t < life)
                    {
                        int wide = 10 * (int)Math.Round((30 + 100 * u) / 10);
                        Put(o, FxShape.Smear, FxRamp.Shade, (int)R, wide, 0, 0, fade, face - 65 + wide / 2f);
                        Put(o, FxShape.Crescent, FxRamp.Fire, (int)(R * 0.85f), wide, 0, 0, fade, face - 65 + wide / 2f);
                    }
                    FxLayers.Embers(o, FxRamp.Fire, 8, t, 0.05f, R, seed, cone: 130, toward: face, life: 0.3f);
                    if (t < 0.25f) FxLayers.Light(o, FxRamp.Fire, R * 1.2f, 0.5f * fade);
                    return 0.5f;
                }
                // The silk mother's armour: threads spun flat over the ground they rolled from, sagging away at the end. The
                // host's reach to the pixel, drawn thin, for it only slows.
                case "trait_silk":
                {
                    const float end = SilkLife + 0.3f;
                    if (t >= end) return end;
                    float open = Out(U(t, 0, 0.18f)), fade = 1 - U(t, SilkLife - 0.2f, end), far = R * open;
                    int turn = seed % 45;
                    for (int i = 0; i < 8; i++)
                    {
                        // A spoke, and the threads from it to the next at three rounds.
                        float way = i * 45 + turn, mid = way + 22.5f;
                        Put(o, FxShape.Streak, FxRamp.Steel, SkillFxArt.Step4(far), 1, Cos(way) * far / 2, Sin(way) * far / 2, 0.8f * fade, way, true);
                        for (int k = 1; k <= 3; k++)
                        {
                            float round = far * (0.1f + 0.3f * k), chord = 2 * round * Sin(22.5f), sag = round * (k == 3 ? 0.96f : 0.88f);
                            Put(o, FxShape.Streak, k == 3 ? FxRamp.Steel : FxRamp.Plain, Math.Max(4, SkillFxArt.Step4(chord)), 1, Cos(mid) * sag, Sin(mid) * sag, 0.75f * fade, mid + 90, true);
                        }
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float beat = Frac(t / 0.9f + i * 0.33f), angle = i * 125 + seed % 60;
                        if (beat < 0.3f) Put(o, FxShape.Glint, FxRamp.Steel, 5, 0, Cos(angle) * far * 0.7f, Sin(angle) * far * 0.7f, fade);
                    }
                    return end;
                }
                // Kyle's crest: at the last moment daybreak closes round them and holds.
                case "trait_laststand":
                {
                    const float life = 0.9f;
                    if (t >= life) return life;
                    float fade = 1 - U(t, 0.5f, life);
                    Ring(o, FxRamp.Dawn, t, 0, R * 1.5f, 2, 0.16f, 0.45f);
                    if (t < 0.5f) Put(o, FxShape.Shield, FxRamp.Holy, 20, 1, 0, 2, 1 - U(t, 0.35f, 0.5f));
                    if (t < 0.16f) Put(o, FxShape.Glint, FxRamp.Holy, 21, 2, 0, 2);
                    for (int i = 0; i < 8; i++)
                    {
                        float out_ = R * (0.5f + 0.7f * Out(U(t, 0.04f, 0.3f)));
                        Put(o, FxShape.Streak, FxRamp.Dawn, 8, 2, Cos(i * 45) * out_, 2 + Sin(i * 45) * out_, fade, i * 45);
                    }
                    Float(o, FxShape.Ember, FxRamp.Gold, 3, 1, 8, t, 0.05f, 0.8f, 10, 20, seed);
                    FxLayers.Light(o, FxRamp.Dawn, R * 2, 0.8f * fade);
                    return life;
                }
                // Hero Kyle: the walk gathered into one broad arc of daybreak; for a shot, a dawn where it lands.
                case "trait_dawn":
                {
                    float u = Out(U(t, 0, 0.14f)), fade = 1 - U(t, 0.18f, 0.42f);
                    if (R < 2 * 16)
                    {
                        Ring(o, FxRamp.Dawn, t, 0, R, 2, 0.12f, 0.34f);
                        for (int i = 0; i < 8; i++) Put(o, FxShape.Streak, FxRamp.Dawn, SkillFxArt.Step4(R * 0.7f), 2, Cos(i * 45) * R * 0.6f * u, Sin(i * 45) * R * 0.6f * u, fade, i * 45);
                        if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Holy, 15, 2, 0, 0);
                    }
                    else
                    {
                        int wide = 10 * (int)Math.Round((40 + 160 * u) / 10);
                        Put(o, FxShape.Smear, FxRamp.Dawn, (int)R, wide, 0, 0, fade, face - 100 + wide / 2f);
                        Put(o, FxShape.Smear, FxRamp.Holy, (int)(R * 0.8f), wide, 0, 0, fade * 0.9f, face - 100 + wide / 2f);
                        FxLayers.Embers(o, FxRamp.Dawn, 10, t, 0.05f, R, seed, cone: 200, toward: face, life: 0.3f);
                    }
                    if (t < 0.42f) FxLayers.Light(o, FxRamp.Dawn, R * 1.3f, 0.7f * fade);
                    return 0.6f;
                }
                // The old demon king: a black sword hangs over the condemned until the sentence falls.
                case "trait_sentence_mark":
                {
                    float life = Math.Max(0.5f, L / 16), near = U(t, life - 0.25f, life);
                    if (t < life)
                    {
                        float up = Body + 26 + 2 * (float)Math.Sin(t * 5) + 5 * near;
                        Put(o, FxShape.Blade, FxRamp.Blackflame, 18, 1, 0, up, 0.55f + 0.45f * U(t, 0, life), 270);
                        Put(o, FxShape.Broken, FxRamp.Blackflame, 16, 1, 0, 1, 0.7f, t * 90, true);
                        Float(o, FxShape.Ember, FxRamp.Blackflame, 3, 1, 4, Frac(t / 0.6f) * 0.6f, 0, 0.6f, 6, 10, seed, 0, up);
                    }
                    return life;
                }
                case "trait_sentence":
                {
                    float y = 34 * (1 - U(t, 0, 0.06f));
                    if (t < 0.28f) Put(o, FxShape.Blade, FxRamp.Blackflame, 24, 1, 0, y, 1 - U(t, 0.14f, 0.28f), 270);
                    if (In(t, 0.05f, 0.3f)) Put(o, FxShape.Cut, FxRamp.Blackflame, 44, t < 0.14f ? 3 : 2 + 4, 0, 4, 1, 90);
                    FxLayers.Shock(o, FxRamp.Blackflame, t, 0.05f, 15);
                    FxLayers.Embers(o, FxRamp.Danger, 9, t, 0.05f, 20, seed);
                    if (In(t, 0.05f, 0.25f)) FxLayers.Light(o, FxRamp.Danger, 30, 0.6f);
                    return 0.55f;
                }
                // The void devourer: a breath from the weapon's mouth down a line, all it passes swallowed.
                case "trait_breath":
                {
                    const float life = 0.48f;
                    if (t < life + 0.12f)
                    {
                        float drawn = L * Out(U(t, 0, 0.08f)), fade = 1 - U(t, life - 0.06f, life + 0.12f);
                        int thick = (int)(26 * fade * (0.9f + 0.1f * (float)Math.Sin(t * 50)));
                        Put(o, FxShape.Strip, FxRamp.Night, 32, SkillFxArt.StripFrame(drawn, (int)(t * 10)), dx * drawn / 2, dy * drawn / 2, 0.45f * fade, face, true);
                        for (float at = 16; at - 16 < drawn; at += 32) Put(o, FxShape.Beam, FxRamp.Violet, Math.Max(2, thick), (int)(t * 20) & 3, dx * at, dy * at, 0.95f * fade, face);
                        Put(o, FxShape.Broken, FxRamp.Violet, 20, 2, 0, 0, fade, t * 300);
                        for (int i = 0; i < 6; i++)
                        {
                            float p = Frac(t * 3 + i * 0.29f), side = (Rnd(seed, i, 2) - 0.5f) * 26 * (1 - p);
                            Put(o, FxShape.Ember, FxRamp.Violet, 5, 0, dx * L * p - dy * side, dy * L * p + dx * side, fade, face);
                        }
                        FxLayers.Light(o, FxRamp.Violet, 34, 0.6f * fade, dx * L / 2, dy * L / 2);
                    }
                    return life + 0.12f;
                }
                // The fallen apostle: black feathers stuck where the blows fell, called home by the finisher.
                case "trait_feather_mark":
                {
                    const float life = 8;
                    float fall = 14 * (1 - U(t, 0, 0.12f));
                    if (t < life)
                    {
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, 0, -4, 0.6f, 0, true);
                        Put(o, FxShape.Leaf, FxRamp.Shade, 9, 0, 0, 1 + fall, 1, 70);
                        Put(o, FxShape.Shard, FxRamp.Shade, 8, 0, 0, 1 + fall, 1, 70);
                        if (Frac(t * 0.8f) < 0.15f) Put(o, FxShape.Glint, FxRamp.Violet, 5, 0, 1, 5 + fall);
                    }
                    return life;
                }
                case "trait_feather":
                {
                    float run = Math.Max(0.06f, L / FeatherRun), at = L * U(t, 0, run);
                    if (t < run + 0.12f)
                    {
                        Put(o, FxShape.Cut, FxRamp.Shade, SkillFxArt.Step4(Math.Max(4, at)), t < run ? 1 : 1 + 4, dx * at / 2, dy * at / 2, 1 - U(t, run, run + 0.12f), face);
                        if (t < run) Put(o, FxShape.Shard, FxRamp.Violet, 10, 1, dx * at, dy * at, 1, face);
                    }
                    return run + 0.12f;
                }
                // The red dragon: the finisher calls a star down, and it lands on that place.
                case "trait_star_start":
                {
                    if (t < StarFall)
                    {
                        float u = t / StarFall, up = 90 * (1 - u * u), side = 40 * (1 - u * u);
                        Put(o, FxShape.Broken, FxRamp.Gold, SkillFxArt.Even(2 * R), 1, 0, 0, MarkAlpha(u), t * 60, true);
                        Put(o, FxShape.Shadow, FxRamp.Smoke, (int)(4 + 12 * u), 0, 0, 0, 0.6f, 0, true);
                        Put(o, FxShape.Fireball, FxRamp.Fire, 12, (int)(t * 14) % 3, side, up, 1, 246);
                        FxLayers.Light(o, FxRamp.Fire, 14 + 14 * u, 0.4f, side, up);
                    }
                    return StarFall;
                }
                case "trait_star":
                    return FxLayers.Blast(o, t, R, FxRamp.Fire, seed, 12, 5);
                // The black hydra: three necks shoot out of the roll, each biting its own.
                case "trait_heads":
                {
                    const float life = 0.36f;
                    if (t < life)
                    {
                        float at = L * (t < 0.14f ? Out(t / 0.14f) : 1 - U(t, 0.2f, life)), fade = 1 - U(t, 0.3f, life);
                        for (float s = 0; s < at; s += 5)
                        {
                            float bend = 4 * (float)Math.Sin(s * 0.16f + t * 22 + seed) * (1 - s / Math.Max(at, 1));
                            Put(o, FxShape.Lump, FxRamp.MossStone, 7, 2 * 4 + ((int)(s / 5) & 3), dx * s - dy * bend, dy * s + dx * bend, fade);
                        }
                        float open = t < 0.14f ? 32 : 8;
                        Put(o, FxShape.Lump, FxRamp.Moss, 9, 4, dx * at, dy * at, fade);
                        Put(o, FxShape.Shard, FxRamp.Moss, 9, 0, dx * (at + 4), dy * (at + 4), fade, face + open);
                        Put(o, FxShape.Shard, FxRamp.Moss, 9, 0, dx * (at + 4), dy * (at + 4), fade, face - open);
                        Put(o, FxShape.Dot, FxRamp.Danger, 2, 3, dx * at - dy * 2, dy * at + dx * 2 + 1, fade);
                    }
                    FxLayers.Embers(o, FxRamp.Blood, 5, t, 0.14f, 10, seed, dx * L, dy * L, 160, face, 0.18f);
                    return 0.5f;
                }
                // ---- The elites' cores ----
                // The swarm: a spark hops from the struck one to the one beside it.
                case "trait_splash":
                {
                    const float run = 0.12f;
                    float u = U(t, 0, run), far = L * u, hop = 7 * (float)Math.Sin(u * Math.PI);
                    if (t < run)
                        for (int i = 0; i < 4; i++)
                        {
                            float lag = Math.Max(0, u - i * 0.13f), rise = 7 * (float)Math.Sin(lag * Math.PI);
                            Put(o, FxShape.Shard, i == 0 ? FxRamp.Gold : FxRamp.Sand, 7 - i, 0, dx * L * lag, dy * L * lag + rise, 1 - i * 0.2f, face + 50 * (float)Math.Cos(lag * Math.PI));
                        }
                    if (In(t, run, run + 0.1f)) Put(o, FxShape.Glint, FxRamp.Gold, 13, 1, dx * L, dy * L);
                    FxLayers.Embers(o, FxRamp.Gold, 6, t, run, 12, seed, dx * L, dy * L, 150, face, 0.2f);
                    return run + 0.28f;
                }
                // The coal: the struck ground keeps burning, low and in patches; the host's ring of it to the pixel.
                case "trait_scorch":
                {
                    float open = Out(U(t, 0, 0.16f)), fade = 1 - U(t, ScorchLife - 0.35f, ScorchLife);
                    FxLayers.Scorch(o, t, 0, ScorchLife + 0.3f, R, seed);
                    FxLayers.Embers(o, FxRamp.Fire, 5, t, 0, R, seed);
                    if (t < ScorchLife)
                    {
                        Put(o, FxShape.Dashes, FxRamp.Fire, SkillFxArt.Even(2 * R * open), (int)(t * 5) & 1, 0, 0, 0.7f * fade, 0, true);
                        Flames(o, 3, t, 0.05f, ScorchLife - 0.2f, R * 0.6f, seed);
                        FxLayers.Light(o, FxRamp.Fire, R * 1.3f, 0.35f * fade);
                    }
                    return ScorchLife + 0.3f;
                }
                // The ice: spikes shut in from all round the struck one, and cold mist sinks off it.
                case "trait_frost":
                {
                    float shut = Out(U(t, 0, 0.08f)), fade = 1 - U(t, 0.3f, 0.5f);
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i * 60 + 30, far = 15 - 7 * shut;
                        Put(o, FxShape.Shard, FxRamp.Cold, 7, i & 1, Cos(angle) * far, Sin(angle) * far * 0.8f, fade, angle + 180);
                    }
                    if (In(t, 0.06f, 0.16f)) Put(o, FxShape.Glint, FxRamp.Cold, 13, 2, 0, 0);
                    Ring(o, FxRamp.Cold, t, 0.05f, 13, 1, 0.1f, 0.25f);
                    Puffs(o, FxRamp.Mist, 5, t, 0.08f, 0.6f, 3, 12, seed, 7, 0.5f);
                    return 0.6f;
                }
                // The horn: a shadow rises where the tenth blow fell, then leaps from foe to foe, a claw at a time.
                case "trait_worker_start":
                {
                    if (t >= WorkerBeat) return WorkerBeat;
                    float up = Out(U(t, 0, 0.2f));
                    Put(o, FxShape.Puddle, FxRamp.Shade, SkillFxArt.Even(18 * up), (int)(t * 6) & 3, 0, -4, 0.8f, 0, true);
                    Worker(o, t, 0, -4 + 7 * up, up, dx < 0);
                    Ring(o, FxRamp.Shade, t, 0, 13, 1, 0.14f, 0.3f);
                    Float(o, FxShape.Wisp, FxRamp.Shade, 4, 0, 4, t, 0.05f, 0.45f, 9, 12, seed);
                    return WorkerBeat;
                }
                case "trait_worker":
                {
                    if (t >= WorkerBeat) return WorkerBeat;
                    float leap = Out(U(t, 0, 0.1f)), fade = 1 - U(t, WorkerBeat - 0.1f, WorkerBeat), side = dx < 0 ? 1 : -1;
                    Worker(o, t, side * (18 - 7 * leap), 2 + 6 * (float)Math.Sin(leap * Math.PI), fade, side > 0);
                    if (In(t, 0.06f, 0.24f))
                        for (int i = -1; i <= 1; i++) Put(o, FxShape.Cut, FxRamp.Shade, 20, t < 0.13f ? 2 : 1 + 4, i * 4, i * 2, 0.95f, side > 0 ? 125 : 55);
                    FxLayers.Embers(o, FxRamp.Shade, 5, t, 0.07f, 11, seed, life: 0.2f);
                    return WorkerBeat;
                }
                default: return 0;
            }
        }

        // The shadow worker: a smoky body with two pale eyes, bobbing.
        static void Worker(List<FxStamp> o, float t, float x, float y, float alpha, bool left)
        {
            float bob = (float)Math.Sin(t * 16);
            Put(o, FxShape.Lump, FxRamp.Shade, 6, 16, x + (left ? 3 : -3), y - 5, alpha * 0.7f);
            Put(o, FxShape.Lump, FxRamp.Shade, 13, 12 + ((int)(t * 8) & 3), x, y + bob * 0.5f, alpha * 0.9f);
            Put(o, FxShape.Lump, FxRamp.Shade, 11, 16 + ((int)(t * 8) & 3), x, y + bob * 0.5f, alpha);
            Put(o, FxShape.Lump, FxRamp.Shade, 9, 16, x, y + 6 + bob, alpha);
            for (int i = 0; i < 2; i++) Put(o, FxShape.Lump, FxRamp.Violet, 2, 0, x + (left ? -3 : 0) + i * 3, y + 7 + bob, alpha);
        }
    }
}
