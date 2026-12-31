using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The tide serpent's own water for each of its blows (Docs/EffectReview/tide_serpent.md): a crescent run round by its tail,
    // a thin jet, an eddy with an eye, water squeezed out at the sides, water broken from below; and what the water does before
    // them. The weight of each is in one place, so that who stands in it is seen.
    static partial class BossEffects
    {
        static bool SerpentWaters(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Tide: TideGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Tide: life = TideBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Tide: life = TideAsh(c, t, o); return true;
                case BossFx.SerpentTail: life = SerpentTail(c, t, o); return true;
                case BossFx.SerpentJet: life = SerpentJet(c, t, o); return true;
                case BossFx.SerpentEddy: life = SerpentEddy(c, t, o); return true;
                case BossFx.SerpentSqueeze: life = SerpentSqueeze(c, t, o); return true;
                case BossFx.SerpentBreach: life = SerpentBreach(c, t, o); return true;
                case BossFx.SerpentTrail: life = SerpentTrail(c, t, o); return true;
                case BossFx.SerpentSummon: life = SerpentSummon(c, t, o); return true;
                case BossFx.SerpentPinch: life = SerpentPinch(c, t, o); return true;
                case BossFx.SerpentThread: life = SerpentThread(c, t, o); return true;
            }
            life = float.MaxValue;
            switch (fx)
            {
                case BossFx.SerpentPool: SerpentPool(c, t, o); return true;
                case BossFx.SerpentFroth: SerpentFroth(c, t, o); return true;
                case BossFx.SerpentWhirl: SerpentWhirl(c, t, o); return true;
                case BossFx.SerpentUnder: SerpentUnder(c, t, o); return true;
                case BossFx.SerpentShore: SerpentShore(c, t, o); return true;
                case BossFx.SerpentVoice: SerpentVoice(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // ---- What every beat of it has: thin, for the blow's own water is the picture ----

        // Drops running over the floor to where the blow starts, quicker as it nears.
        static void TideGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), own = 0.6f - 0.2f * p;
            int n = Math.Min(12, 5 + SurgeCount(c, 1200) / 2);
            for (int i = 0; i < n; i++)
            {
                float u = t / own + Rnd(c.Seed, i, 1301);
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 17 * round, 1302) > 0.3f + 0.6f * p) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 1303);
                var (x, y, way) = SurgeAt(c, along, across);
                float far = 14 * (1 - u) * (1 + p);
                Put(o, i % 3 == 0 ? FxShape.Ember : FxShape.Streak, i % 2 == 0 ? c.Glow : c.Ramp, i % 3 == 0 ? 3 : 7, i % 3 == 0 ? 0 : 1, x + Cos(way) * far, y + Sin(way) * far, Math.Min(1, 4 * u) * (1 - u * u) * (0.4f + 0.4f * p), way + 180, true);
            }
        }

        // A light, scraps of ripple running on the way of the blow, and small drops hopping.
        static float TideBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f, life = 0.6f;
            var middle = c.Form == HazardForm.Cone || c.Form == HazardForm.Band || c.Form == HazardForm.Arc ? SurgeAt(c, 0.5f * Out(U(t, 0, run)), 0.5f) : (X: 0f, Y: 0f, Way: 0f);
            float lit = 1 - U(t, 0.05f, 0.3f);
            if (lit > 0) FxLayers.Light(o, c.Ramp, Math.Min(150, SurgeReach(c)), 0.55f * lit, middle.X, middle.Y, t < 0.07f ? 2 : 1);
            int n = Math.Min(20, SurgeCount(c, 620));
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 1311);
                float u = (t - run * along) / (0.26f + 0.14f * Rnd(c.Seed, i, 1313));
                if (u < 0 || u >= 1) continue;
                var (x, y, way) = SurgeAt(c, along, across);
                float far = (10 + 14 * Rnd(c.Seed, i, 1315)) * Out(u);
                x += Cos(way) * far;
                y += Sin(way) * far;
                if (i % 3 == 0) Put(o, FxShape.Streak, c.Glow, Even(14 - 6 * u), 1, x, y, 0.75f * (1 - u), way, true);
                else Put(o, FxShape.Ember, i % 2 == 0 ? c.Glow : c.Ramp, 3 + (i & 1), 0, x, y + 40 * u * (1 - u), 1 - u * u, way);
            }
            return life;
        }

        // After: thin rings of drips, fewer and fewer, soon gone. A Big one is where it comes again, and quickens as it does.
        static float TideAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? Math.Max(0.1f, c.Progress) : SurgeAshSeconds * 0.5f, gone = Math.Min(1, t / life);
            int n = Math.Min(9, 4 + SurgeCount(c, 1500) / 2);
            for (int i = 0; i < n; i++)
            {
                float own = c.Big ? 0.8f - 0.4f * gone : 0.9f, u = t / own + Rnd(c.Seed, i, 1325);
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 13 * round, 1326) > (c.Big ? 0.35f + 0.5f * gone : 0.6f * (1 - gone))) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 1321);
                var (x, y, _) = SurgeAt(c, along, across);
                Put(o, FxShape.Ripple, c.Ramp, Even(5 + 13 * u), u < 0.35f ? 0 : u < 0.7f ? 1 : 2, x, y, 0.8f * (1 - u), 0, true);
            }
            return life;
        }

        // ---- Blows ----

        // Round the tip from one side to the other: a thin crescent, thick at its head and trailing off behind it, its end hooked
        // in as the tail is, and only drops thrown wide. Big: back the other way.
        static float SerpentTail(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f, life = 0.72f;
            const int bits = 13;
            float R = c.Size, half = c.Width / 2, turn = c.Big ? -1 : 1, u = Math.Min(1, t / run), head = c.Dir + turn * half * (2 * u - 1), fade = 1 - U(t, run, run + 0.24f);
            float from = c.Dir - turn * half, spread = c.Width * 0.5f, each = spread / bits, arc = each * 0.01745f * R;
            for (int i = 0; i < bits && fade > 0; i++)
            {
                float back = (i + 0.5f) / bits, a = head - turn * (i + 0.5f) * each;
                if ((a - from) * turn < 0) continue;
                float r = R * (0.95f - 0.2f * back * back);
                Put(o, FxShape.Streak, back < 0.6f ? FxRamp.Mist : FxRamp.Cold, Even(arc * 1.5f), back < 0.3f ? 3 : back < 0.65f ? 2 : 1, Cos(a) * r, Sin(a) * r, fade * (1 - 0.65f * back), a + turn * (90 + 24 * back));
                if (i % 2 == 0 && back < 0.6f) Put(o, FxShape.Streak, FxRamp.Cold, Even(arc * 1.3f), 1, Cos(a) * (r - 9 - 8 * back), Sin(a) * (r - 9 - 8 * back), 0.8f * fade * (1 - back), a + turn * (90 + 20 * back));
            }
            if (fade > 0) FxLayers.Light(o, FxRamp.Cold, 74, 0.7f * fade, Cos(head) * R * 0.94f, Sin(head) * R * 0.94f);
            // The hook of the water at the end of it.
            float hook = (t - run * 0.9f) / 0.34f;
            if (hook > 0 && hook < 1)
                for (int i = 0; i < 6; i++)
                {
                    float q = i / 5f, a = c.Dir + turn * (half + (7 + 5 * Out(hook)) * Sin(180 * q)), r = R * (0.98f - 0.26f * q);
                    Put(o, FxShape.Streak, FxRamp.Mist, Even(17 - 8 * q), q < 0.5f ? 2 : 1, Cos(a) * r, Sin(a) * r, 1 - hook * hook, a + turn * (90 + 150 * q));
                }
            // Foam going on round after it, along the same arc.
            for (int i = 0; i < 12; i++)
            {
                float where = (i + 0.5f) / 12, q = (t - run * where) / 0.46f;
                if (q < 0 || q >= 1) continue;
                float a = from + turn * (c.Width * where + 9 * Out(q)), r = R * (0.72f + 0.2f * Rnd(c.Seed, i, 951));
                if (i % 3 == 0) Put(o, FxShape.Lump, FxRamp.Mist, Even(7 - 3 * q), i & 3, Cos(a) * r, Sin(a) * r, 0.8f * (1 - q), 0, true);
                else Put(o, FxShape.Streak, FxRamp.Mist, Even(13 - 5 * q), 1, Cos(a) * r, Sin(a) * r, 0.7f * (1 - q), a + turn * 90, true);
            }
            for (int i = 0; i < 16; i++)
            {
                float where = (i + 0.5f) / 16, q = (t - run * where) / 0.42f;
                if (q < 0 || q >= 1) continue;
                float a = from + turn * (c.Width * where + (16 + 14 * Rnd(c.Seed, i, 953)) * Out(q)), r = R * (0.95f + (0.06f + 0.16f * Rnd(c.Seed, i, 955)) * Out(q));
                Put(o, FxShape.Ember, (i & 1) == 0 ? FxRamp.Mist : FxRamp.Cold, 3 + (i & 1), 0, Cos(a) * r, Sin(a) * r + 34 * q * (1 - q), 1 - q * q, a + turn * 60);
            }
            return life;
        }

        // A straight thin core, a quick wave at each side of it, and only at its end does it come apart in heavy drops.
        static float SerpentJet(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.1f, life = 0.46f;
            float L = c.Size, half = c.Width / 2, dx = Cos(c.Dir), dy = Sin(c.Dir), head = L * Math.Min(1, t / run), tail = L * U(t, 0.24f, 0.4f), fade = 1 - U(t, 0.3f, 0.42f);
            (float X, float Y) At(float along, float aside) => (dx * along - dy * aside, dy * along + dx * aside);
            for (float along = 38; along < L - 10; along += 36)
            {
                if (along > head || along < tail) continue;
                var (x, y) = At(along, 0);
                Put(o, FxShape.Streak, FxRamp.Mist, 44, 3, x, y, fade, c.Dir);
            }
            for (int i = 0; i < 20; i++)
            {
                int side = (i & 1) * 2 - 1;
                float f = SkillFx.Frac((i >> 1) / 10f + t * 2.6f), along = 34 + f * (L - 40);
                if (along > head || along < tail) continue;
                var (x, y) = At(along, side * half * (0.52f + 0.22f * Sin(along * 5 + t * 1300)));
                Put(o, FxShape.Streak, FxRamp.Cold, 15, 2, x, y, 0.9f * fade, c.Dir + side * 14 * Cos(along * 5 + t * 1300));
            }
            // The pressure at its root.
            if (t < 0.22f)
            {
                Put(o, FxShape.Edge, FxRamp.Cold, Even(14 + 26 * Out(t / 0.22f)), t < 0.08f ? 3 : 1, 0, 0, 1 - t / 0.22f);
                if (t < 0.08f) Put(o, FxShape.Glint, FxRamp.Mist, 15, 1, 0, 0, 1);
            }
            float q = (t - run) / (life - run);
            if (q >= 0 && q < 1)
            {
                for (int i = 0; i < 13; i++)
                {
                    float off = (i / 12f - 0.5f) * 2, go = (16 + 26 * Rnd(c.Seed, i, 961)) * Out(q);
                    var (x, y) = At(L - 12 + go * Cos(off * 62), go * Sin(off * 62) + off * half * 0.4f);
                    Put(o, i % 3 == 0 ? FxShape.Lump : FxShape.Ember, i % 3 == 0 ? FxRamp.Mist : FxRamp.Cold, i % 3 == 0 ? Even(9 - 5 * q) : 4, i % 3 == 0 ? i & 3 : 0, x, y, 1 - q * q, c.Dir + off * 62);
                }
                var (lx, ly) = At(L - 10, 0);
                FxLayers.Light(o, FxRamp.Cold, 60, 0.6f * (1 - q), lx, ly);
            }
            return life;
        }

        // Five arms of foam, none as long as another, turning down into a dark eye; the last one (Big) throws the water up.
        static float SerpentEddy(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? 1.05f : 0.72f, R = c.Size, fade = 1 - U(t, life * 0.5f, life * 0.94f), eye = R * 0.2f;
            Put(o, FxShape.Puddle, FxRamp.Blackwater, SkillFxArt.Even(2 * eye * (1.1f + 0.25f * U(t, 0, 0.15f))), (int)(t * 9) & 3, 0, 0, 0.95f * fade, 0, true);
            for (int arm = 0; arm < 5; arm++)
            {
                float from = 0.94f - 0.09f * (arm * 2 % 5);
                int bits = 9 - (arm & 1);
                for (int i = 0; i < bits; i++)
                {
                    float q = i / (float)(bits - 1), r = R * (from + (0.25f - from) * q) * (1 - 0.12f * U(t, 0, life)), a = arm * 72 + 118 * (float)Math.Log(R / r) + t * (240 + 220 * q);
                    float size = 0.3f * r + 6;
                    Put(o, FxShape.Streak, q < 0.35f ? FxRamp.Cold : FxRamp.Mist, Even(size), q > 0.55f ? 2 : 1, Cos(a) * r, Sin(a) * r, fade * (0.55f + 0.45f * q), a + 116, q < 0.6f);
                }
            }
            if (t < 0.4f) FxLayers.Light(o, FxRamp.Cold, R * 0.8f, 0.5f * (1 - t / 0.4f));
            if (!c.Big) return life;
            float up = (t - 0.14f) / 0.8f;
            if (up <= 0 || up >= 1) return life;
            float high = 74 * (up < 0.25f ? Out(up / 0.25f) : 1 - (up - 0.25f) / 0.75f);
            for (int i = 0; i < 5; i++) Water(o, 24 - 3 * i, i == 4 ? 0 : 1 + (i & 1), t, i, 3 * Sin(t * 800 + i * 70), high * i / 4f, 1 - up * up);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40 + 30 * Rnd(c.Seed, i, 963), go = R * (0.3f + 0.4f * Rnd(c.Seed, i, 965)) * Out(up);
                Put(o, FxShape.Ember, (i & 1) == 0 ? FxRamp.Mist : FxRamp.Cold, 4, 0, Cos(a) * go, Sin(a) * go * 0.8f + 90 * up * (1 - up), 1 - up * up, a);
            }
            return life;
        }

        // Pressed together to the middle, and as the coils let go the water leaves at two sides.
        static float SerpentSqueeze(in BossContext c, float t, List<FxStamp> o)
        {
            const float press = 0.2f, life = 0.86f;
            float R = c.Size;
            if (t < press + 0.05f)
            {
                float p = Math.Min(1, t / press), close = 1 - 0.68f * p * p;
                Put(o, FxShape.Edge, FxRamp.Mist, Math.Min(160, Even(2 * R * close)), 2, 0, 0, 1);
                Put(o, FxShape.Broken, FxRamp.Cold, SkillFxArt.Even(2 * R * Math.Min(1, close + 0.16f)), SkillFxArt.BrokenFrame(2, 6, (int)(t * 30)), 0, 0, 0.8f);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30 + 12, r = R * (1 - 0.6f * p) * (0.8f + 0.2f * (i & 1));
                    Put(o, FxShape.Streak, FxRamp.Mist, Even(18 - 8 * p), 1, Cos(a) * r, Sin(a) * r, 0.9f, a + 180 + 22);
                }
                FxLayers.Light(o, FxRamp.Cold, R, 0.6f * p);
                return life;
            }
            float u = (t - press) / (life - press);
            for (int side = -1; side <= 1; side += 2)
                for (int line = 0; line < 3; line++)
                {
                    float go = R * (0.34f + (0.95f - 0.24f * line) * Out(u));
                    for (int i = -2; i <= 2; i++)
                    {
                        // A bent front, its middle ahead.
                        float bend = i * (19 - 3 * line), a = bend + (side < 0 ? 180 : 0);
                        Put(o, FxShape.Streak, line == 0 ? FxRamp.Mist : FxRamp.Cold, Even(go * 0.32f), line == 0 && Math.Abs(i) < 2 ? 2 : 1, Cos(a) * go, Sin(a) * go * 0.72f, (1 - u) * (1 - 0.25f * line), a + 90, true);
                    }
                }
            for (int i = 0; i < 12; i++)
            {
                float a = ((i & 1) == 0 ? 0 : 180) + 46 * (Rnd(c.Seed, i, 967) - 0.5f), go = R * (0.4f + 1.1f * Rnd(c.Seed, i, 969)) * Out(u);
                Put(o, FxShape.Ember, FxRamp.Mist, 4, 0, Cos(a) * go, Sin(a) * go + 46 * u * (1 - u), 1 - u * u, a);
            }
            return life;
        }

        // Out of a dark hole in the water: a column that comes apart in petals, no two of a size, and falls open. Weak: a small one.
        static float SerpentBreach(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Weak ? 0.62f : 0.86f, R = c.Size, u = t / life;
            int petals = c.Weak ? 3 : 6, bits = c.Weak ? 2 : 4;
            float high = R * (c.Weak ? 1.5f : 0.75f) + 26, up = high * (u < 0.2f ? Out(u / 0.2f) : 1 - U(u, 0.35f, 1) * 0.9f), lean = (Rnd(c.Seed, 1, 971) - 0.5f) * 12;
            Put(o, FxShape.Puddle, FxRamp.Blackwater, SkillFxArt.Even(R * (0.9f + 0.4f * U(u, 0, 0.2f))), (int)(t * 9) & 3, 0, 0, 0.9f * (1 - U(u, 0.55f, 1)), 0, true);
            Put(o, FxShape.Broken, FxRamp.Mist, SkillFxArt.Even(Math.Min(160, 2 * R * (0.5f + 0.5f * Out(u)))), SkillFxArt.BrokenFrame(1, 5, (int)(t * 8)), 0, 0, 0.8f * (1 - u), 0, true);
            int column = c.Weak ? 2 : 4;
            for (int i = 0; i < column; i++) Water(o, (c.Weak ? 13 : 22) - 3 * i, i == column - 1 ? 0 : 1 + (i & 1), t, i, lean * i / column, up * i / column, 1 - U(u, 0.4f, 0.9f));
            for (int p = 0; p < petals; p++)
            {
                // Fans out from the top, up and over: long ones to one side.
                float a = 90 + (p - (petals - 1) / 2f) * (150f / petals) + 14 * (Rnd(c.Seed, p, 973) - 0.5f), reach = R * (0.55f + 0.5f * Rnd(c.Seed, p, 975)), open = Out(U(u, 0.06f, 0.75f));
                for (int i = 0; i < bits; i++)
                {
                    float q = (i + 1f) / bits * open, x = lean + Cos(a) * reach * q * 1.2f, y = up * 0.7f + Sin(a) * reach * q * 0.7f - high * 0.9f * q * q * U(u, 0.15f, 1);
                    float falls = a + (Cos(a) > 0 ? -1 : 1) * 95 * q * U(u, 0.1f, 0.8f);
                    Put(o, FxShape.Streak, i == bits - 1 ? FxRamp.Mist : FxRamp.Cold, Even((c.Weak ? 11 : 17) * (0.7f + 0.3f * i / bits)), i == 0 ? 3 : 2, x, y, 1 - u * u, falls);
                }
            }
            int drops = c.Weak ? 3 : 10;
            for (int i = 0; i < drops; i++)
            {
                float a = (i + Rnd(c.Seed, i, 977)) * 360f / drops, go = R * (0.4f + 0.7f * Rnd(c.Seed, i, 979)) * Out(u);
                Put(o, FxShape.Ember, FxRamp.Mist, 3 + (i & 1), 0, Cos(a) * go, Sin(a) * go * 0.7f + high * 1.6f * u * (1 - u), 1 - u * u, a);
            }
            if (u < 0.4f && !c.Weak) FxLayers.Light(o, FxRamp.Cold, R * 1.6f, 0.7f * (1 - u / 0.4f), 0, up * 0.4f);
            return life;
        }

        // What a tide leaves on its way over a band (Inner: which way it goes): to each lane two lines of foam, long bubbles that
        // break off from the back, and the V between them.
        static float SerpentTrail(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.34f, life = 1.05f;
            float dx = Cos(c.Dir), dy = Sin(c.Dir), side = c.Inner < 0 ? 1 : -1, way = c.Dir + 90 * side;
            int lanes = Math.Clamp((int)(c.Size / 92), 1, 5);
            for (int k = 0; k < lanes; k++)
                for (int i = 0; i < 12; i++)
                {
                    bool vee = i >= 10;
                    float far = vee ? 0.4f + 0.45f * (i - 10) : ((i >> 1) + 0.5f) / 5, q = (t - run * far) / (0.2f + 0.5f * far);
                    if (q < 0 || q >= 1) continue;
                    float mid = (k + 0.5f) / lanes * c.Size, aside = side * (far - 0.5f) * c.Width;
                    if (vee)
                    {
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float along = mid + s * 9;
                            Put(o, FxShape.Streak, FxRamp.Cold, 18, 1, dx * along - dy * aside, dy * along + dx * aside, 0.7f * (1 - q), way + s * side * 34, true);
                        }
                        continue;
                    }
                    float line = mid + ((i & 1) * 2 - 1) * (23 + 3 * Sin(far * 400));
                    Put(o, FxShape.Streak, FxRamp.Mist, Even(18 - 12 * q), q < 0.5f ? 2 : 1, dx * line - dy * aside, dy * line + dx * aside, 0.9f * (1 - q * q), way, true);
                }
            return life;
        }

        // ---- Before a blow (t: the clock, Progress: how near it is) ----

        // Water drawn in to where it will come out, and the hole there getting deeper.
        static void SerpentPool(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Min(c.Size, 60), near = c.Progress;
            Put(o, FxShape.Puddle, FxRamp.Blackwater, SkillFxArt.Even(R * (0.2f + 0.5f * near)), (int)(t * 5) & 3, 0, 0, 0.35f + 0.5f * near, 0, true);
            for (int i = 0; i < 8; i++)
            {
                float f = SkillFx.Frac(t * (0.9f + 0.9f * near) + i * 0.381f), a = i * 45 + 50 * f + 8 * Sin(i * 90), r = R * (0.95f - 0.8f * f);
                Put(o, FxShape.Streak, f > 0.5f ? FxRamp.Mist : FxRamp.Cold, Even(5 + 7 * f), 1, Cos(a) * r, Sin(a) * r * 0.85f, 0.85f * Math.Min(1, 5 * f * (1 - f)), a + 180 + 25);
            }
        }

        // Small bubbles coming together into the one that will burst.
        static void SerpentFroth(in BossContext c, float t, List<FxStamp> o)
        {
            float R = c.Size, near = c.Progress;
            for (int i = 0; i < 6; i++)
            {
                float joins = 0.3f + 0.11f * i, q = Math.Min(1, near / joins);
                if (q >= 1) continue;
                float a = i * 137.5f + (c.Seed & 63) * 6 + 24 * Sin(t * 90 + i * 60), r = R * (0.72f - 0.1f * (i % 3)) * (1 - q * q);
                Put(o, FxShape.Edge, FxRamp.Mist, Even(5 + (i % 3) * 2 + 2 * q), 1, Cos(a) * r, Sin(a) * r, 0.9f);
            }
            // What they have made of it so far, wavering.
            float grown = Math.Min(1, near / 0.85f), size = 6 + R * 0.55f * grown * grown + 1.5f * Sin(t * 500 + c.Seed * 40);
            Put(o, FxShape.Edge, FxRamp.Cold, Even(size), 1, 2 * Sin(t * 260 + c.Seed * 70), 2 * grown, 0.8f);
            Put(o, FxShape.Dot, FxRamp.Mist, 2, 0, -size * 0.24f, size * 0.24f + 2, 0.95f);
        }

        // Bubbles going round and in, quicker and smaller the nearer the middle, and gone there.
        static void SerpentWhirl(in BossContext c, float t, List<FxStamp> o)
        {
            float R = c.Size;
            for (int i = 0; i < 16; i++)
            {
                float f = SkillFx.Frac(t * (0.32f + 0.3f * c.Progress) + i * 0.618f), r = R * (0.92f - 0.76f * f), a = i * 90 + 118 * (float)Math.Log(R / r) + 260 * f * f + t * 40;
                float seen = Math.Min(1, 6 * f * (1 - f));
                if (f < 0.55f) Put(o, FxShape.Edge, FxRamp.Mist, Even(8 - 5 * f), 1, Cos(a) * r, Sin(a) * r, 0.8f * seen);
                else Put(o, FxShape.Streak, FxRamp.Mist, Even(9 - 4 * f), 1, Cos(a) * r, Sin(a) * r, 0.95f * seen, a + 116);
            }
        }

        // It, deep under the water it swims through: dark shapes going along the way it goes, quicker as it comes up.
        static void SerpentUnder(in BossContext c, float t, List<FxStamp> o)
        {
            float dx = Cos(c.Dir), dy = Sin(c.Dir), head = c.Size * c.Progress;
            for (int i = 0; i < 6; i++)
            {
                float along = head - i * 15;
                if (along < 4) continue;
                float aside = 4 * Sin(along * 5 + t * 200), s = 20 - 2.4f * i;
                PutLow(o, FxShape.Puddle, FxRamp.Blackwater, SkillFxArt.Even(s), i & 3, dx * along - dy * aside, dy * along + dx * aside, 0.75f - 0.09f * i);
            }
        }

        // Before the great waves: the shoreline drawn back at the side they come in by, and foam rising along it.
        static void SerpentShore(in BossContext c, float t, List<FxStamp> o)
        {
            float dx = Cos(c.Dir), dy = Sin(c.Dir), side = c.Inner < 0 ? 1 : -1, way = c.Dir + 90 * side;
            for (int i = 0; i < 16; i++)
            {
                float along = c.Size * (i + 0.5f) / 16, high = 5 * Sin(i * 97) + 3 * Sin(t * 200 + i * 60), aside = -side * (c.Width / 2 - 5 - 12 * (1 - c.Progress)) - side * high;
                Put(o, i % 3 == 0 ? FxShape.Lump : FxShape.Streak, FxRamp.Mist, i % 3 == 0 ? Even(5 + 5 * c.Progress) : Even(c.Size / 22), i % 3 == 0 ? ((int)(t * 8) + i) & 3 : 1 + (i & 1), dx * along - dy * aside, dy * along + dx * aside, 0.45f + 0.5f * c.Progress, i % 3 == 0 ? 0 : c.Dir);
            }
            // Thin lines of water still running back out to it.
            for (int i = 0; i < 9; i++)
            {
                float f = SkillFx.Frac(t * 0.8f + i * 0.41f), along = c.Size * (i + 0.5f) / 9, aside = -side * (c.Width / 2 - 40 * (1 - f));
                Put(o, FxShape.Streak, FxRamp.Cold, 12, 1, dx * along - dy * aside, dy * along + dx * aside, 0.7f * Math.Min(1, 5 * f * (1 - f)), way + 180, true);
            }
        }

        // Its voice: small rings one after another out of its throat, each carrying the bubbles it meets a little way on.
        static void SerpentVoice(in BossContext c, float t, List<FxStamp> o)
        {
            const float gap = 0.42f, runs = 1.26f;
            for (int i = 0; i < 3; i++)
            {
                float f = SkillFx.Frac(t / runs + i * gap / runs);
                Put(o, FxShape.Broken, i == 0 ? FxRamp.Mist : FxRamp.Cold, SkillFxArt.Even(18 + 138 * f), SkillFxArt.BrokenFrame(1, 6, i), 0, 6, 0.85f * (1 - f) * Math.Min(1, f * 8));
            }
            for (int i = 0; i < 12; i++)
            {
                float f = SkillFx.Frac(t / gap + 0.13f * (i % 3)), a = i * 30 + 11 * Sin(i * 77), r = 34 + 24 * (i % 3) + 9 * Out(f);
                Put(o, FxShape.Edge, FxRamp.Mist, 4 + 2 * (i % 2), 1, Cos(a) * r, 6 + Sin(a) * r, 0.75f * (1 - 0.6f * f));
            }
        }

        // ---- The crabs ----

        // The call: three streams of unlike length bent away from it, teal and violet by turns, with bubbles where they end.
        static float SerpentSummon(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.0f;
            float u = t / life, R = c.Size;
            for (int k = 0; k < 3; k++)
            {
                float reach = R * (1.15f - 0.22f * k), from = 25 + 126 * k, head = Out(U(u, 0.04f * k, 0.6f));
                for (int i = 0; i < 9; i++)
                {
                    float q = i / 8f;
                    if (q > head) continue;
                    float r = 10 + reach * q, a = from + 92 * q * (1 - 0.25f * q), left = 1 - U(u, 0.35f + 0.35f * q, 0.7f + 0.3f * q);
                    Put(o, FxShape.Streak, (i + k) % 4 == 3 ? FxRamp.Violet : i > 5 ? FxRamp.Mist : FxRamp.Cold, Even(reach / 6), q < 0.3f ? 3 : q < 0.75f ? 2 : 1, Cos(a) * r, Sin(a) * r, left, a + 34 + 34 * q);
                }
                if (head < 0.9f) continue;
                for (int i = 0; i < 3; i++)
                {
                    float a = from + 74 + 9 * i, r = 10 + reach * (1.02f + 0.09f * i) + 8 * u;
                    Put(o, FxShape.Edge, i == 1 ? FxRamp.Violet : FxRamp.Mist, 5 + 2 * i, 1, Cos(a) * r, Sin(a) * r, 1 - U(u, 0.6f, 1));
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float q = U(u, 0.12f * i, 0.5f + 0.12f * i);
                Put(o, FxShape.Broken, i == 0 ? FxRamp.Violet : FxRamp.Cold, SkillFxArt.Even(14 + R * 1.1f * Out(q)), SkillFxArt.BrokenFrame(2 - i, 5, i * 2), 0, 0, 0.8f * (1 - q), 0, true);
            }
            return life;
        }

        // One coming up: the water dark for a moment, a short white splash in three, and two bent ripples shut like claws.
        static float SerpentPinch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float u = t / life, R = c.Size;
            Put(o, FxShape.Puddle, FxRamp.Blackwater, SkillFxArt.Even(R * (1.1f + 0.5f * Out(u))), (int)(t * 8) & 3, 0, 0, 0.85f * (1 - u * u), 0, true);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                {
                    float shut = Out(U(u, 0, 0.45f)), a = 90 - s * (118 - 30 * i - 18 * shut), r = R * (1.15f - 0.06f * i);
                    Put(o, FxShape.Streak, FxRamp.Mist, Even(R * 0.55f), i == 1 || i == 2 ? 3 : 1, Cos(a) * r, Sin(a) * r * 0.85f, 1 - U(u, 0.45f, 1), a + s * 90);
                }
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    float a = 90 + (i - 1) * 44, q = U(u, 0.04f * j, 0.7f), go = (9 + 22 * Out(q)) * (1 - 0.2f * j);
                    Put(o, j == 0 ? FxShape.Lump : FxShape.Ember, FxRamp.Mist, j == 0 ? Even(9 - 6 * q) : 4, j == 0 ? i & 3 : 0, Cos(a) * go, Sin(a) * go + 6 * q * (1 - q), 1 - q, a);
                }
            // Its outline lit a moment.
            if (u < 0.5f)
            {
                Put(o, FxShape.Edge, FxRamp.Cold, Even(R * 1.35f), 1, 0, 4, 1 - u / 0.5f);
                FxLayers.Light(o, FxRamp.Cold, 34, 0.8f * (1 - u / 0.5f));
            }
            return life;
        }

        // Bubbles left along the way its call ran, from it to the crab.
        static float SerpentThread(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            int n = Math.Clamp((int)(c.Size / 16), 5, 22);
            float dx = Cos(c.Dir), dy = Sin(c.Dir);
            for (int i = 0; i < n; i++)
            {
                float q = (i + 0.5f) / n, late = U(t, 0.1f + 0.35f * q, 0.45f + 0.45f * q), along = q * c.Size, aside = 6 * Sin(q * 540 + c.Seed * 30);
                Put(o, FxShape.Edge, i % 4 == 2 ? FxRamp.Violet : FxRamp.Mist, 4 + 2 * (i % 3 == 0 ? 1 : 0), 1, dx * along - dy * aside, dy * along + dx * aside + 5 * late, 0.85f * (1 - late));
            }
            return life;
        }
    }
}
