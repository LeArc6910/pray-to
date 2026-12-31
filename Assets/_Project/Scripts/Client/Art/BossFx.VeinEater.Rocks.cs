using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // What each of the vein eater's blows does to the floor (Docs/EffectReview/vein_eater.md): low and few, most of it
    // under the marks, its weight in one place, so that who stands there and what comes next are never under it. The small
    // signs over his warnings (loops) are here too, and what goes from a vein into him.
    static partial class BossEffects
    {
        static bool VeinRocks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Ore: OreGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Ore: life = OreBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Ore: life = OreAsh(c, t, o); return true;
                case BossFx.VeinBank: life = LodeBank(c, t, o); return true;
                case BossFx.VeinUp: life = LodeUp(c, t, o); return true;
                case BossFx.VeinRake: life = LodeRake(c, t, o); return true;
                case BossFx.VeinSpike: life = LodeSpike(c, t, o); return true;
                case BossFx.VeinStone: life = LodeStone(c, t, o); return true;
                case BossFx.VeinPane: life = LodePane(c, t, o); return true;
                case BossFx.VeinRift: life = LodeRift(c, t, o); return true;
                case BossFx.VeinPlate: life = LodePlate(c, t, o); return true;
                case BossFx.VeinScorch: life = LodeScorch(c, t, o); return true;
                case BossFx.VeinBitten: life = LodeBitten(c, t, o); return true;
                case BossFx.VeinFeed: life = LodeFeed(c, t, o); return true;
                case BossFx.VeinCall: life = LodeCall(c, t, o); return true;
                case BossFx.VeinCome: life = LodeCome(c, t, o); return true;
                case BossFx.VeinRush: life = LodeRush(c, t, o); return true;
                case BossFx.VeinCleft: life = LodeCleft(c, t, o); return true;
                case BossFx.VeinTeeth: life = LodeTeeth(c, t, o); return true;
                case BossFx.VeinSplint: life = LodeSplint(c, t, o); return true;
                case BossFx.VeinShade: life = float.MaxValue; LodeShade(c, t, o); return true;
                case BossFx.VeinHead: life = float.MaxValue; LodeHead(c, t, o); return true;
                case BossFx.VeinMaw: life = float.MaxValue; LodeMaw(c, t, o); return true;
                case BossFx.VeinTicks: life = float.MaxValue; LodeTicks(c, t, o); return true;
                case BossFx.VeinSeam: life = float.MaxValue; LodeSeam(c, t, o); return true;
                case BossFx.VeinDot: life = float.MaxValue; LodeDot(c, t, o); return true;
                case BossFx.VeinTop: life = float.MaxValue; LodeTop(c, t, o); return true;
                case BossFx.VeinRoute: life = float.MaxValue; LodeRoute(c, t, o); return true;
                case BossFx.VeinWall: life = float.MaxValue; LodeWall(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // ---- What his beats have in common: a few bits of what he has eaten, and nothing that stands across the blow. ----

        static void OreGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), own = 0.6f - 0.2f * p;
            int n = Math.Min(8, 3 + SurgeCount(c, 1600) / 2);
            for (int i = 0; i < n; i++)
            {
                float u = t / own + Rnd(c.Seed, i, 1601);
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 17 * round, 1602) > 0.2f + 0.5f * p) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 1603);
                var (x, y, _) = SurgeAt(c, along, across);
                // Grit that hops where the rock below it moves.
                PutUnder(o, FxShape.Chunk, FxRamp.Dust, 2 + (i & 1), i & 3, x, y + 9 * u * (1 - u) * (1 + p), 0.75f * Math.Min(1, 4 * u) * (1 - u * u));
            }
        }

        static float OreBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.16f, life = 0.5f;
            var middle = c.Form == HazardForm.Cone || c.Form == HazardForm.Band || c.Form == HazardForm.Arc ? SurgeAt(c, 0.5f * Out(U(t, 0, run)), 0.5f) : (X: 0f, Y: 0f, Way: 0f);
            float lit = 1 - U(t, 0.03f, 0.18f);
            if (lit > 0 && c.Form != HazardForm.Donut) FxLayers.Light(o, c.Glow, Math.Min(84, SurgeReach(c) * 0.8f), 0.32f * lit, middle.X, middle.Y);
            int n = Math.Min(12, SurgeCount(c, 900));
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 1611);
                float u = (t - run * along) / (0.22f + 0.12f * Rnd(c.Seed, i, 1613));
                if (u < 0 || u >= 1) continue;
                var (x, y, way) = SurgeAt(c, along, across);
                float far = (6 + 12 * Rnd(c.Seed, i, 1615)) * Out(u);
                x += Cos(way) * far;
                y += Sin(way) * far;
                if (i % 4 == 0) Put(o, FxShape.Shard, c.Ramp, 6, 0, x, y + 26 * u * (1 - u), 1 - u * u, way);
                else Put(o, FxShape.Chunk, FxRamp.Dust, 2 + (i & 1), i & 3, x, y + 22 * u * (1 - u), 0.9f * (1 - u * u));
            }
            return life;
        }

        static float OreAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? Math.Max(0.1f, c.Progress) : SurgeAshSeconds * 0.4f, gone = Math.Min(1, t / life);
            int n = Math.Min(6, 2 + SurgeCount(c, 1900) / 2);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 1621);
                var (x, y, _) = SurgeAt(c, along, across);
                float glint = 0.5f + 0.5f * Sin(t * 260 + i * 97);
                PutUnder(o, FxShape.Dot, c.Glow, 2, 0, x, y, 0.55f * glint * (1 - gone));
            }
            return life;
        }

        // ---- Blows ----

        // Earth pushed up in two lips along both sides of the way he goes, dust that stays low outside them; one bit of ore
        // on the foremost of it.
        static float LodeBank(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float R = c.Size, way = c.Inner, up = Out(U(t, 0, 0.12f)), gone = 1 - U(t, 0.38f, life);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float along = (i - 1.5f) * R * 0.44f, off = side * R * (0.66f - 0.05f * (i & 1)) * (0.7f + 0.3f * up);
                    float x = Cos(way) * along - Sin(way) * off, y = Sin(way) * along + Cos(way) * off;
                    PutUnder(o, FxShape.Streak, FxRamp.Soil, Even(R * 0.5f), 3, x, y - 1, 0.85f * gone, way + 4 * side);
                    PutUnder(o, FxShape.Streak, c.Plain ? FxRamp.Smoke : FxRamp.Dust, Even(R * 0.42f), 2, x, y + 1, 0.8f * up * gone, way + 4 * side);
                }
                float u = U(t, 0.02f, 0.45f);
                if (u > 0 && u < 1)
                    for (int i = 0; i < 2; i++)
                    {
                        float along = (i - 0.5f) * R * 0.8f, off = side * R * (0.75f + 0.45f * Out(u));
                        PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(R * 0.36f), Math.Min(3, (int)(u * 4)), Cos(way) * along - Sin(way) * off, Sin(way) * along + Cos(way) * off, 0.5f * (1 - u));
                    }
            }
            float hop = U(t, 0, 0.32f);
            if (hop < 1) Put(o, FxShape.Shard, c.Plain ? FxRamp.Fire : FxRamp.Steel, 8, 2, Cos(way) * R * (0.3f + 0.5f * hop), Sin(way) * R * (0.3f + 0.5f * hop) + 30 * hop * (1 - hop), 1, way + 200 * hop);
            // What a frenzy leaves cools: two red scratches along the way he went, dark at last.
            if (c.Plain)
                for (int side = -1; side <= 1; side += 2)
                    PutUnder(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(R * 1.3f), SkillFxArt.SplitFrame((int)(3 * U(t, 0.05f, life)), 2), -Cos(way) * R * 0.65f - Sin(way) * side * R * 0.24f, -Sin(way) * R * 0.65f + Cos(way) * side * R * 0.24f, 0.8f * gone, way);
            return life;
        }

        // The floor broken up from below, once: a stone and the splits it makes in the middle, a short pillar of dust, the
        // earth of it going outward and low, so that the middle is clear first.
        static float LodeUp(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.72f;
            float R = c.Size, gone = 1 - U(t, 0.4f, life), flash = 1 - U(t, 0.02f, 0.14f);
            if (flash > 0) FxLayers.Light(o, c.Ramp, Math.Min(90, R), 0.45f * flash);
            int splits = R > 60 ? 6 : 4;
            for (int i = 0; i < splits; i++)
            {
                float a = (i + 0.35f * Rnd(c.Seed, i, 1631)) * 360f / splits + (c.Seed & 63), far = R * (0.62f + 0.2f * Rnd(c.Seed, i, 1632)) * Out(U(t, 0, 0.12f));
                PutUnder(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(Math.Max(8, far)), i & 3, Cos(a) * 3, Sin(a) * 3, 0.9f * gone, a);
            }
            float rise = U(t, 0, 0.34f);
            if (rise < 1)
            {
                // Slabs of the floor stood up round the hole, gone back down before the dust is.
                float tall = Math.Clamp(R * 0.62f, 12, 34) * Out(Math.Min(1, 5 * rise)) * (1 - U(rise, 0.5f, 1));
                for (int i = 0; i < 5 && tall > 5; i++)
                {
                    float a = 180f * (i + 0.5f) / 5, lean = 90 + (Cos(a) > 0 ? -1 : 1) * Math.Abs(Cos(a)) * 34, px = Cos(a) * R * 0.34f, py = (Sin(a) - 0.5f) * R * 0.2f, long_ = tall * (0.75f + 0.25f * (i & 1));
                    Rock(o, 0, Even(long_ + 4), 2, px, py + long_ * 0.4f - 1, lean);
                    Rock(o, 1, Even(long_), 2, px, py + long_ * 0.4f, lean);
                }
                float high = 38 * Out(rise) * Math.Min(1.4f, R / 44);
                EarthLump(o, Math.Min(22, R * 0.42f), c.Seed, 0, high * (1 - 0.6f * rise), 1 - rise * rise);
                for (int i = 0; i < 3; i++) Put(o, FxShape.Smoke, FxRamp.Dust, Even(12 + 4 * i), Math.Min(3, (int)(rise * 4)), (i - 1) * 4, high * 0.4f * i, 0.6f * (1 - rise));
            }
            int n = Math.Min(12, (int)(R / 5));
            for (int i = 0; i < n; i++)
            {
                float a = (i + Rnd(c.Seed, i, 1635)) * 360f / n, u = U(t, 0, 0.3f + 0.16f * Rnd(c.Seed, i, 1636));
                if (u >= 1) continue;
                float far = R * (0.35f + 0.75f * Out(u));
                if (i % 3 == 0) PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(R * 0.3f), Math.Min(3, (int)(u * 4)), Cos(a) * far, Sin(a) * far, 0.5f * (1 - u));
                else Clod(o, FxShape.Chunk, i % 3 == 1 ? 1 : 2, 3 + (i & 1), i & 3, Cos(a) * far, Sin(a) * far + 20 * u * (1 - u), 1 - u * u);
            }
            // Along the wall: stone powder back the way he came from, and his drill's round scratches.
            if (c.Big)
            {
                float u = U(t, 0, 0.4f);
                for (int i = 0; i < 6 && u < 1; i++)
                {
                    float a = c.Inner + 180 + (i - 2.5f) * 11, far = R * (0.3f + 0.9f * Out(u)) * (0.8f + 0.1f * (i & 3));
                    PutLow(o, FxShape.Grains, FxRamp.Plain, 14, i, Cos(a) * far, Sin(a) * far, 0.7f * (1 - u));
                }
                for (int i = 0; i < 3; i++) Groove(o, FxShape.Crescent, Even(R * (0.4f + 0.18f * i)), 70, 0, 0, 0.8f * gone, c.Inner);
            }
            return life;
        }

        // Furrows from where the claw starts, one after another in the way it goes: their floor is seen, only the fresh lip
        // of each is light earth, and iron dust curls off its first inch alone.
        static float LodeRake(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float R = c.Size, half = Math.Max(10, c.Width / 2), gone = 1 - U(t, 0.4f, life);
            const int rows = 3;
            for (int k = 0; k < rows; k++)
            {
                float a = c.Dir + (k - 1) * half * 0.6f, run = Out(U(t, 0.02f * k, 0.12f + 0.02f * k)), far = R * (0.9f - 0.06f * Math.Abs(k - 1));
                if (run <= 0) continue;
                const int cuts = 4;
                for (int i = 0; i < cuts; i++)
                {
                    float at = far * (i + 0.7f) / cuts;
                    if (at > far * run) break;
                    float lip = 1 - U(t, 0.05f + 0.03f * i, 0.3f + 0.03f * i), side = 2.5f * (k == 0 ? -1 : 1);
                    // Fresh, it is wide and black with the light earth it threw up along its far side; then only its floor is left.
                    if (lip > 0)
                    {
                        PutUnder(o, FxShape.Streak, FxRamp.Dust, Even(far / cuts * 1.2f), 3, Cos(a) * at - Sin(a) * side * 1.5f, Sin(a) * at + Cos(a) * side * 1.5f, lip, a);
                        Groove(o, FxShape.Streak, Even(far / cuts * 1.3f), 3, Cos(a) * at + Sin(a) * side * 0.8f, Sin(a) * at - Cos(a) * side * 0.8f, lip, a);
                    }
                    Groove(o, FxShape.Streak, Even(far / cuts * 1.2f), 3, Cos(a) * at, Sin(a) * at, 0.95f * gone, a);
                    // Torn out slantwise, never a clean line.
                    PutUnder(o, FxShape.Streak, c.Ramp, Even(far / cuts * 0.7f), 1, Cos(a) * at - Sin(a) * side, Sin(a) * at + Cos(a) * side, (0.35f + 0.6f * lip) * gone, a + (k == 0 ? -7 : 7));
                    if (lip > 0.5f && i == cuts - 1) Put(o, FxShape.Glint, c.Ramp, 7, 0, Cos(a) * at, Sin(a) * at, lip);
                    float u = U(t, 0.03f * i, 0.26f + 0.03f * i);
                    if (u > 0 && u < 1) Clod(o, FxShape.Chunk, 1 + (i & 1), 3, i & 3, Cos(a) * (at + 10 * u) - Sin(a) * side * 4 * u, Sin(a) * (at + 10 * u) + Cos(a) * side * 4 * u + 14 * u * (1 - u), 1 - u * u);
                }
            }
            float curl = U(t, 0, 0.3f);
            for (int i = 0; i < 6 && curl < 1; i++)
            {
                float a = c.Dir + 40 + i * 24 - 200 * curl, far = 5 + 2 * i + 8 * curl;
                Put(o, FxShape.Dot, i % 3 == 0 ? FxRamp.Gold : FxRamp.Steel, 2, 0, Cos(c.Dir) * R * 0.14f + Cos(a) * far, Sin(c.Dir) * R * 0.14f + Sin(a) * far, 1 - curl);
            }
            return life;
        }

        // The floor opens along the row and one long split stone comes up out of it: a light face, orange ore down one side,
        // sparks at both sides of its foot only.
        static float LodeSpike(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.72f;
            float R = c.Size, open = Out(U(t, 0, 0.08f)), gone = 1 - U(t, 0.5f, life);
            var ore = c.Count == (int)VeinOre.Crystal ? FxRamp.Spirit : c.Count == (int)VeinOre.Iron ? FxRamp.Steel : FxRamp.Fire;
            for (int side = -1; side <= 1; side += 2) PutUnder(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(Math.Max(8, R * 0.95f * open)), (c.Seed + side) & 3, 0, 0, 0.95f * gone, c.Dir + (side < 0 ? 180 : 0));
            PutUnder(o, FxShape.Shadow, FxRamp.Smoke, Even(R * 0.7f), 0, 0, -1, 0.5f * gone);
            float up = Out(U(t, 0.02f, 0.12f)) * (1 - 0.92f * U(t, 0.36f, 0.56f)), high = Math.Clamp(R * 1.35f, 28, 58) * up;
            if (high > 4)
            {
                // Split at its top: a tall half and one beside it that is shorter.
                Rock(o, 0, Even(high + 5), 2, 0, high * 0.5f - 1, 90);
                Rock(o, 1, Even(high), 2, -1, high * 0.5f, 91);
                Rock(o, 0, Even(high * 0.7f), 2, 5, high * 0.34f - 1, 81);
                Rock(o, 1, Even(high * 0.62f), 0, 5, high * 0.33f, 81);
                Put(o, FxShape.Streak, ore, Even(high * 0.62f), 1, 2, high * 0.36f, 0.95f, 88);
                float face = 1 - U(t, 0.06f, 0.2f);
                if (face > 0) Put(o, FxShape.Streak, FxRamp.Steel, Even(high * 0.7f), 1, -3, high * 0.5f, face, 91);
            }
            float u = U(t, 0.02f, 0.26f);
            for (int i = 0; i < 6 && u < 1; i++)
            {
                int side = (i & 1) * 2 - 1;
                Put(o, FxShape.Ember, ore, 3, 0, side * (5 + (5 + 4 * i) * u), 10 * u * (1 - u) * (1 + i % 3) - 2, 1 - u * u, side > 0 ? 20 : 160);
            }
            return life;
        }

        static readonly uint[] RockTints = { 0x14A443E, 0x1948A7E };

        // A cut in the floor with the dark of below in it, under the marks.
        static void Groove(List<FxStamp> o, FxShape shape, int size, int frame, float x, float y, float alpha, float angle)
        {
            int from = o.Count;
            PutUnder(o, shape, FxRamp.Plain, size, frame, x, y, alpha, angle);
            for (int i = from; i < o.Count; i++)
            {
                var one = o[i];
                one.Tint = 0x11E1814;
                o[i] = one;
            }
        }

        // A long stone the grey of the rock below, on its foot.
        static void Rock(List<FxStamp> o, int tint, int size, int kind, float x, float y, float angle)
        {
            int from = o.Count;
            Put(o, FxShape.Shard, FxRamp.Plain, size, kind, x, y, 1, angle);
            for (int i = from; i < o.Count; i++)
            {
                var one = o[i];
                one.Tint = RockTints[tint];
                o[i] = one;
            }
        }

        // A lump of earth lying flat, under the marks.
        static void Sod(List<FxStamp> o, int size, int frame, float x, float y, float alpha)
        {
            int from = o.Count;
            PutUnder(o, FxShape.Lump, FxRamp.Plain, size, frame, x, y, alpha);
            for (int i = from; i < o.Count; i++)
            {
                var one = o[i];
                one.Tint = EarthTints[0];
                o[i] = one;
            }
        }

        // A thrown stone breaking: two flat bright faces of ore as it splits, brown rock round them; the floor scooped a
        // little on the side it came from, the earth thick on the other.
        static float LodeStone(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float R = c.Size, way = c.Inner, gone = 1 - U(t, 0.42f, life), flash = 1 - U(t, 0.02f, 0.12f);
            if (flash > 0) Put(o, FxShape.Edge, FxRamp.Steel, Even(Math.Min(22, R * 0.5f) * (1 + 0.4f * (1 - flash))), 1, 0, 0, 0.8f * flash);
            Groove(o, FxShape.Crescent, Even(R * 0.55f), 120, 0, 0, 0.8f * gone, way + 180);
            PutUnder(o, FxShape.Crescent, FxRamp.Soil, Even(R * 0.42f), 90, 0, 0, 0.7f * gone, way + 180);
            for (int i = 0; i < 5; i++)
            {
                float a = way + (i - 2) * 26, far = R * (0.4f + 0.3f * Out(U(t, 0, 0.16f)));
                Sod(o, Even(R * (0.3f - 0.04f * Math.Abs(i - 2))), 4 * 2 + (i & 3), Cos(a) * far, Sin(a) * far, 0.9f * gone);
                float u = U(t, 0, 0.32f + 0.04f * i);
                if (u < 1) Clod(o, FxShape.Chunk, 1 + (i & 1), 4, i & 3, Cos(a) * R * (0.2f + 0.8f * Out(u)), Sin(a) * R * (0.2f + 0.8f * Out(u)) + 24 * u * (1 - u), 1 - u * u);
            }
            float part = U(t, 0, 0.36f);
            for (int side = -1; side <= 1 && part < 1; side += 2)
            {
                float a = way + side * 58, far = 4 + R * 0.42f * Out(part), x = Cos(a) * far, y = Sin(a) * far + 26 * part * (1 - part);
                EarthLump(o, Math.Min(15, R * 0.36f), side + 1, x, y, 1 - part * part);
                Put(o, FxShape.Shard, FxRamp.Steel, Even(Math.Min(14, R * 0.34f)), 2, x - side, y + 1, 1 - part * part, way + 90 + side * 30 * part);
            }
            for (int i = 0; i < 3 && part < 1; i++)
            {
                float a = way + (i - 1) * 40;
                PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(R * 0.32f), Math.Min(3, (int)(part * 4)), Cos(a) * R * (0.4f + 0.6f * part), Sin(a) * R * (0.4f + 0.6f * part), 0.5f * (1 - part));
            }
            return life;
        }

        // Plates of the roof come down and lie: those are the floor's own colour at once; only under what strikes now a
        // little dust and light bits.
        static float LodePane(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            float R = c.Size, gone = 1 - U(t, 0.7f, life), sink = Out(U(t, 0, 0.1f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90 + 30 + 20 * Rnd(c.Seed, i, 1641), far = R * 0.4f, size = R * (0.5f + 0.1f * (i & 1));
                PutUnder(o, FxShape.Lump, FxRamp.Smoke, Even(size + 3), 4 * 4 + (i & 3), Cos(a) * far, Sin(a) * far - 1, 0.8f * gone);
                Sod(o, Even(size), 4 * 3 + (i & 3), Cos(a) * far, Sin(a) * far + 2 * (1 - sink), 0.9f * gone);
                PutUnder(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(Math.Max(8, R * 0.7f)), i, 0, 0, 0.8f * gone, a + 45);
            }
            float u = U(t, 0, 0.3f);
            for (int i = 0; i < 7 && u < 1; i++)
            {
                float a = i * 360f / 7 + (c.Seed & 31), far = R * (0.5f + 0.6f * Out(u));
                if (i % 2 == 0) PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(R * 0.34f), Math.Min(3, (int)(u * 4)), Cos(a) * far, Sin(a) * far, 0.5f * (1 - u));
                else Put(o, FxShape.Chunk, FxRamp.Dust, 3, i & 3, Cos(a) * far, Sin(a) * far + 18 * u * (1 - u), 1 - u * u);
            }
            return life;
        }

        // The rock parts away from the middle he came down on: courses of it lift where the earth meets it; the nearest dies
        // first and only the far end of the split has dust.
        static float LodeRift(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float R = c.Size, way = c.Inner;
            const int steps = 4;
            for (int i = 0; i < steps; i++)
            {
                float from = 0.03f * i, gone = 1 - U(t, 0.24f + 0.1f * i, 0.4f + 0.1f * i), at = (-0.75f + 1.5f * (i + 0.5f) / steps) * R, open = Out(U(t, from, from + 0.1f));
                if (open <= 0) continue;
                PutUnder(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(R * 0.46f), i & 3, Cos(way) * (at - R * 0.2f), Sin(way) * (at - R * 0.2f), 0.95f * gone, way);
                Groove(o, FxShape.Streak, Even(R * 0.5f), 3, Cos(way) * at, Sin(way) * at, 0.95f * gone, way);
                Groove(o, FxShape.Streak, Even(R * 0.4f), 3, Cos(way) * at - Sin(way) * 2, Sin(way) * at + Cos(way) * 2, 0.95f * gone * open, way);
                for (int side = -1; side <= 1; side += 2)
                {
                    float off = side * (2 + R * 0.2f * open);
                    PutUnder(o, FxShape.Streak, FxRamp.Soil, Even(R * 0.44f), 3, Cos(way) * at - Sin(way) * off, Sin(way) * at + Cos(way) * off, 0.8f * gone, way + side * 8);
                    PutUnder(o, FxShape.Streak, FxRamp.Dust, Even(R * 0.36f), 1, Cos(way) * at - Sin(way) * (off - side * 2), Sin(way) * at + Cos(way) * (off - side * 2), 0.9f * gone, way + side * 8);
                }
            }
            // Courses of the rock tipped up along both lips, gone back before the next one is due.
            for (int i = 0; i < steps; i++)
            {
                float from = 0.03f * i, up = Out(U(t, from, from + 0.08f)) * (1 - U(t, from + 0.16f, from + 0.32f)), tall = Math.Clamp(R * 0.5f, 10, 26) * up;
                if (tall < 5) continue;
                int side = (i & 1) * 2 - 1;
                float at = (-0.6f + 1.2f * (i + 0.5f) / steps) * R, off = side * (4 + R * 0.24f), x = Cos(way) * at - Sin(way) * off, y = Sin(way) * at + Cos(way) * off, lean = 90 - 24 * Math.Sign(x == 0 ? side : x);
                Rock(o, 0, Even(tall + 4), 2, x, y + tall * 0.4f - 1, lean);
                Rock(o, 1, Even(tall), 2, x, y + tall * 0.4f, lean);
            }
            float u = U(t, 0.1f, 0.42f);
            for (int i = 0; i < 4 && u > 0 && u < 1; i++)
            {
                float a = way + (i - 1.5f) * 22, far = R * (0.75f + 0.35f * Out(u));
                if (i % 2 == 0) PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(R * 0.34f), Math.Min(3, (int)(u * 4)), Cos(a) * far, Sin(a) * far, 0.55f * (1 - u));
                else Clod(o, FxShape.Chunk, 2, 3, i & 3, Cos(a) * far, Sin(a) * far + 18 * u * (1 - u), 1 - u * u);
            }
            return life;
        }

        // A beat with ore in it, light on the eye: iron comes down as one plate and rings, crystal stands up small and is
        // gone, coal goes up once and its smoke leaves the middle first.
        static float LodePlate(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            var ore = (VeinOre)c.Count;
            float gone = 1 - U(t, 0.36f, life), flash = 1 - U(t, 0.03f, 0.14f);
            int n = Math.Clamp((int)(VeinArea(c) / 420), 4, 11);
            if (flash > 0) VeinLight(c, c.Ramp, 0.4f * flash, o);
            for (int i = 0; i < n; i++)
            {
                var (x, y) = VeinSpot(c, i, n);
                float from = 0.1f * i / n, u = U(t, from, from + 0.3f + 0.1f * Rnd(c.Seed, i, 1651)), a = 360 * Rnd(c.Seed, i, 1652);
                if (t < from) continue;
                if (ore == VeinOre.Iron)
                {
                    PutUnder(o, FxShape.Crack, FxRamp.Smoke, 16, i & 3, x, y, 0.8f * gone, a);
                    PutUnder(o, FxShape.Streak, FxRamp.Steel, 12, 2, x, y, 0.75f * (1 - U(t, 0.12f, 0.5f)), a + 30);
                    if (u < 1 && i % 2 == 0) Put(o, FxShape.Ember, FxRamp.Gold, 3, 0, x + Cos(a) * 14 * u, y + Sin(a) * 14 * u + 16 * u * (1 - u), 1 - u * u, a);
                }
                else if (ore == VeinOre.Crystal)
                {
                    float up = Out(Math.Min(1, 4 * u)) * (1 - U(t, 0.24f + from, 0.42f + from)), high = 14 * up;
                    if (high > 3) Put(o, FxShape.Shard, FxRamp.Spirit, Even(high), i % 3 == 0 ? 2 : 0, x, y + high * 0.45f, 0.95f, 90 + 24 * (Rnd(c.Seed, i, 1653) - 0.5f));
                    PutUnder(o, FxShape.Dot, FxRamp.Spirit, 2, 0, x, y, 0.8f * gone);
                    if (u > 0.5f && u < 1) Put(o, FxShape.Glint, FxRamp.Spirit, 5, 0, x + 6 * Cos(a), y + 8 + 6 * Sin(a), 1 - u);
                }
                else
                {
                    PutUnder(o, FxShape.Scorch, FxRamp.Smoke, 18, i & 3, x, y, 0.7f * gone);
                    PutUnder(o, FxShape.Crack, FxRamp.Fire, 16, SkillFxArt.SplitFrame((int)(3 * u), i & 3), x, y, 0.95f * gone, a);
                    if (u < 0.7f) Put(o, FxShape.Flame, FxRamp.Fire, Even(20 * (1 - u)), (int)(t * 14 + i) & 3, x, y + 7 * (1 - u), 1 - u * u);
                    if (u < 1) Clod(o, FxShape.Chunk, i & 1, 4, i & 3, x + Cos(a) * 12 * u, y + 26 * u * (1 - u), 1 - u * u);
                    float off = (float)Math.Sqrt(x * x + y * y) + 0.01f, clear = 12 * u;
                    // Smoke goes out from the middle.
                    if (i % 2 == 0 && u < 1) PutLow(o, FxShape.Smoke, FxRamp.Smoke, 14, Math.Min(3, (int)(u * 4)), x + x / off * clear, y + y / off * clear + 6 * u, 0.5f * (1 - u) * Math.Min(1, off / 18));
                    PutUnder(o, FxShape.Dot, FxRamp.Fire, 2, 0, x + 3, y - 2, 0.9f * gone);
                }
            }
            return life;
        }

        // Burnt floor from the middle of one to the middle of the other that went up with it.
        static float LodeScorch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float gone = 1 - U(t, 0.45f, life);
            int n = Math.Max(2, (int)(c.Size / 12));
            for (int i = 0; i < n; i++)
            {
                float at = c.Size * (i + 0.5f) / n, off = 3 * (Rnd(c.Seed, i, 1661) - 0.5f);
                PutUnder(o, FxShape.Scorch, FxRamp.Smoke, 14, i & 3, Cos(c.Dir) * at - Sin(c.Dir) * off, Sin(c.Dir) * at + Cos(c.Dir) * off, 0.75f * gone);
            }
            PutUnder(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(c.Size), SkillFxArt.SplitFrame((int)(3 * U(t, 0.05f, 0.6f)), 2), 0, 0, 0.8f * gone, c.Dir);
            return life;
        }

        // The vein bitten: at its foot the rock splits along black lines and falls inward, and two small prints of his teeth
        // stay; where silver bits come to him a short light. Dir from him to it, Size how far.
        static float LodeBitten(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            float X = Cos(c.Dir) * c.Size, Y = Sin(c.Dir) * c.Size, gone = 1 - U(t, 0.6f, life), sx = -Sin(c.Dir), sy = Cos(c.Dir);
            for (int i = 0; i < 5; i++)
            {
                float a = c.Dir + (i - 2) * 38;
                PutUnder(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(20 * Out(U(t, 0, 0.1f)) + 8), i & 3, X, Y, 0.95f * gone, a);
                float u = U(t, 0.02f * i, 0.24f + 0.02f * i);
                if (u > 0 && u < 1) Clod(o, FxShape.Chunk, i & 1, 4, i & 3, X + Cos(a) * 22 * (1 - u), Y + Sin(a) * 22 * (1 - u) + 12 * u * (1 - u), 1 - u * u * u);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = X - Cos(c.Dir) * 12 + sx * 7 * side, y = Y - Sin(c.Dir) * 12 + sy * 7 * side;
                PutUnder(o, FxShape.Shard, FxRamp.Smoke, 10, 0, x, y, 0.95f * gone, c.Dir);
                PutUnder(o, FxShape.Shard, c.Ramp, 6, 0, x + 1, y + 1, 0.8f * gone, c.Dir);
            }
            for (int i = 0; i < 3; i++)
            {
                float u = U(t, 0.12f + 0.08f * i, 0.28f + 0.08f * i);
                if (u > 0 && u < 1) Put(o, FxShape.Glint, FxRamp.Steel, 7, 0, sx * (i - 1) * 6, sy * (i - 1) * 6 + 6, 1 - u);
            }
            return life;
        }

        // The ore on its way: out of the vein to the side of his mouth, from there up to his back, the first bit of it seen
        // clearest; and on his back one glint in its colour. Here is his mouth; Dir and Size to the vein, Inner and Width to
        // the back.
        static float LodeFeed(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float X = Cos(c.Dir) * c.Size, Y = Sin(c.Dir) * c.Size;
            for (int i = 0; i < 6; i++)
            {
                float u = U(t, 0.07f * i, 0.42f + 0.07f * i);
                if (u <= 0 || u >= 1) continue;
                bool inside = u > 0.55f;
                float v = inside ? (u - 0.55f) / 0.45f : u / 0.55f, x, y, a;
                if (!inside) (x, y, a) = (X * (1 - v * v), Y * (1 - v * v) + 10 * v * (1 - v), c.Dir + 180);
                else (x, y, a) = (c.Inner * v, c.Width * v + 14 * v * (1 - v), 90);
                Put(o, i == 0 ? FxShape.Shard : FxShape.Chunk, c.Ramp, i == 0 ? 12 : 3 + (i & 1), i == 0 ? 2 : i & 3, x, y, i == 0 ? 1 : 0.85f, a + (i == 0 ? 220 * v : 0));
                if (i == 0) Put(o, FxShape.Streak, c.Ramp, 10, 1, x - Cos(a) * 8, y - Sin(a) * 8, 0.6f, a);
            }
            float g = U(t, 0.44f, 0.8f);
            if (g > 0 && g < 1)
            {
                Put(o, FxShape.Glint, c.Ramp, g < 0.4f ? 17 : 11, 1, c.Inner, c.Width, 1 - g * g);
                FxLayers.Light(o, c.Ramp, 26, 0.6f * (1 - g), c.Inner, c.Width);
            }
            return life;
        }

        // His call: a small wave off him with three violet dots in it that go out and stay a while.
        static float LodeCall(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float go = Out(U(t, 0, 0.5f)), wave = U(t, 0, 0.5f);
            if (wave < 1) PutUnder(o, FxShape.Broken, c.Ramp, Even(18 + c.Size * 1.3f * go), SkillFxArt.BrokenFrame(1, 3, c.Seed), 0, 0, 0.6f * (1 - wave));
            for (int i = 0; i < 3; i++)
            {
                float a = 90 + 120 * i, far = 9 + c.Size * 0.65f * go, dim = (1 - U(t, 0.8f, life)) * (0.75f + 0.25f * Sin(t * 500 + 120 * i));
                Put(o, FxShape.Dot, c.Ramp, 4, 1, Cos(a) * far, Sin(a) * far, dim);
                Put(o, FxShape.Dot, c.Ramp, 2, 3, Cos(a) * far, Sin(a) * far, dim);
                if (wave < 1) PutUnder(o, FxShape.Streak, c.Ramp, 12, 1, Cos(a) * (far - 9), Sin(a) * (far - 9), 0.6f * (1 - wave), a);
            }
            return life;
        }

        // One of them come up: a small black shadow, three violet dots that burst, a trail that thins toward it from him.
        static float LodeCome(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.0f;
            float gone = 1 - U(t, 0.5f, life), u = U(t, 0, 0.34f);
            PutUnder(o, FxShape.Shadow, FxRamp.Smoke, Even(c.Size * 1.5f), 0, 0, -1, 0.8f * gone);
            for (int i = 0; i < 3; i++)
            {
                float a = 90 + 120 * i;
                Put(o, FxShape.Dot, c.Ramp, u < 0.5f ? 4 : 2, 2, Cos(a) * (4 + 14 * Out(u)), Sin(a) * (4 + 14 * Out(u)), 1 - u * u);
                Put(o, FxShape.Dot, c.Ramp, 2, 1, Cos(a) * c.Size, Sin(a) * c.Size * 0.7f, 0.8f * gone);
            }
            for (int i = 0; i < 5; i++)
            {
                float v = U(t, 0.03f * i, 0.3f + 0.03f * i), at = -c.Inner * (1 - i / 5f) * 0.9f;
                if (v < 1) PutUnder(o, FxShape.Streak, c.Ramp, Even(12 - i), i < 2 ? 3 : i < 4 ? 2 : 1, Cos(c.Dir) * at, Sin(c.Dir) * at, 0.55f * (1 - v), c.Dir);
            }
            return life;
        }

        // A beetle's rush gone by: the floor cracked from the middle out along it, no slab of colour; its head's short line.
        // The way a beetle will run, over its strip: arrowheads from its feet on, each lit in its turn, all of them by the time
        // it goes.
        static float LodeRush(in BossContext c, float t, List<FxStamp> o)
        {
            int n = Math.Clamp((int)(c.Size / 20), 2, 6);
            for (int i = 0; i < n; i++)
            {
                float at = c.Size * (i + 0.6f) / n, lit = U(c.Progress * n, i, i + 0.5f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = Cos(c.Dir) * at - Sin(c.Dir) * side * 3, y = Sin(c.Dir) * at + Cos(c.Dir) * side * 3;
                    Groove(o, FxShape.Streak, 10, 3, x, y - 1, 0.8f, c.Dir - side * 45);
                    PutUnder(o, FxShape.Streak, lit > 0 ? c.Ramp : FxRamp.Dust, 8, 2, x, y, 0.35f + 0.65f * lit, c.Dir - side * 45);
                }
            }
            return 1;
        }

        static float LodeCleft(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.55f;
            float gone = 1 - U(t, 0.25f, life), L = c.Size, run = Out(U(t, 0, 0.14f));
            for (int i = 0; i < 3; i++)
            {
                float at = L * i / 3f;
                if (at > L * run) break;
                PutUnder(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(L / 3), i, Cos(c.Dir) * at, Sin(c.Dir) * at, 0.85f * gone, c.Dir);
                for (int side = -1; side <= 1; side += 2)
                {
                    float u = U(t, 0.04f * i, 0.26f + 0.04f * i), off = side * c.Width * (0.2f + 0.4f * Out(u));
                    if (u > 0 && u < 1) Put(o, FxShape.Chunk, FxRamp.Dust, 3, i & 3, Cos(c.Dir) * (at + 8) - Sin(c.Dir) * off, Sin(c.Dir) * (at + 8) + Cos(c.Dir) * off + 10 * u * (1 - u), 1 - u * u);
                }
            }
            float head = 1 - U(t, 0.08f, 0.24f);
            if (head > 0) PutUnder(o, FxShape.Streak, c.Ramp, Even(Math.Max(8, c.Width)), 2, Cos(c.Dir) * L * run, Sin(c.Dir) * L * run, head, c.Dir + 90);
            return life;
        }

        // Down the seam of the caving gallery: on both of its sides the ends of crystals that face each other, and where they
        // met a pair of dents. Size the seam's length each way, along x.
        static float LodeTeeth(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float gone = 1 - U(t, 0.5f, life), shut = Out(U(t, 0, 0.1f)), apart = 9 * (1 - shut) + 5 + 5 * U(t, 0.16f, 0.4f);
            int n = Math.Clamp((int)(c.Size * 2 / 26), 4, 13);
            for (int i = 0; i < n; i++)
            {
                float x = -c.Size + (i + 0.5f) * 2 * c.Size / n;
                for (int side = -1; side <= 1; side += 2)
                {
                    PutUnder(o, FxShape.Shard, FxRamp.Smoke, 14, 0, x + side * 2, side * (apart + 1), 0.9f * gone, side > 0 ? -90 : 90);
                    PutUnder(o, FxShape.Shard, FxRamp.Spirit, 12, i % 3 == 0 ? 2 : 0, x + side * 2, side * apart, 0.95f * gone, side > 0 ? -90 : 90);
                    // Dents, and thick lumps thrown away from the seam.
                    if (i % 2 == 0) PutUnder(o, FxShape.Shadow, FxRamp.Smoke, 8, 0, x + side * 4, side * 2, 0.8f * gone);
                    float u = U(t, 0.05f, 0.35f);
                    if (i % 2 == 1 && u > 0 && u < 1) Clod(o, FxShape.Chunk, 1 + (i >> 1 & 1), 5, i & 3, x, side * (8 + 34 * Out(u)) + 16 * u * (1 - u), 1 - u * u);
                }
            }
            return life;
        }

        // A prop of the gallery gives way: splinters along the grain of its timber from where it stood. Dir the timber's.
        static float LodeSplint(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            float gone = 1 - U(t, 0.3f, life), go = Out(U(t, 0, 0.24f));
            PutUnder(o, FxShape.Shadow, FxRamp.Smoke, 14, 0, 0, 0, 0.8f * gone);
            for (int i = 0; i < 7; i++)
            {
                float a = c.Dir + (i % 2 == 0 ? 0 : 180) + 16 * (Rnd(c.Seed, i, 1671) - 0.5f), far = (8 + 26 * Rnd(c.Seed, i, 1672)) * go, off = (i - 3) * 1.6f;
                float x = Cos(a) * far - Sin(c.Dir) * off, y = Sin(a) * far + Cos(c.Dir) * off;
                Put(o, FxShape.Streak, FxRamp.Soil, 14 - (i & 3), 2, x, y - 1, 0.9f * gone, a);
                Put(o, FxShape.Streak, FxRamp.Dust, 10 - (i & 3), 1, x, y, gone, a);
            }
            return life;
        }

        // ---- Over his warnings (loops) ----

        // A thrown stone's shadow, longer and longer toward where it comes down: from the side it comes from, thick at its
        // head. A plain cross in the middle of the one that comes first.
        static void LodeShade(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), long_ = c.Inner * p, back = c.Dir + 180;
            int n = Math.Clamp((int)(long_ / 13), 1, 8);
            for (int i = 0; i < n; i++)
            {
                float at = c.Inner - long_ + (i + 0.5f) * long_ / n, u = (i + 0.5f) / n;
                Put(o, FxShape.Streak, FxRamp.Smoke, 14, i > n / 2 ? 2 : 1, Cos(back) * (c.Inner - at), Sin(back) * (c.Inner - at), 0.3f + 0.35f * u, c.Dir, true);
            }
            float ahead = c.Inner - long_;
            Put(o, FxShape.Lump, FxRamp.Smoke, Even(6 + 8 * p), 4 * 4 + (c.Seed & 3), Cos(back) * ahead, Sin(back) * ahead, 0.75f, 0, true);
            if (c.Big)
                for (int i = 0; i < 4; i++) Put(o, FxShape.Dot, FxRamp.Holy, 2, 1, Cos(90 * i) * (6 + 2 * (1 - p)), Sin(90 * i) * (6 + 2 * (1 - p)), 0.95f);
        }

        // What runs at the head of his tunnel, and across it a short line of the way he goes: a bit of silver ore (his rush),
        // black stone with fire in its splits (his frenzy), a dark hole with two green teeth (below).
        static void LodeHead(in BossContext c, float t, List<FxStamp> o)
        {
            float beat = 0.5f + 0.5f * Sin(t * 900), way = c.Dir;
            for (int side = -1; side <= 1; side += 2)
                Put(o, FxShape.Streak, FxRamp.Holy, 8, 1, Cos(way) * 13 - Sin(way) * 9 * side, Sin(way) * 13 + Cos(way) * 9 * side, 0.9f, way + 90);
            if (c.Count == 2)
            {
                Put(o, FxShape.Lump, FxRamp.Smoke, 18, 4 * 4, 0, 0, 1);
                Put(o, FxShape.Edge, FxRamp.Dust, 18, 1, 0, 0, 0.9f);
                for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Shard, FxRamp.Spirit, 8, 2, -Sin(way) * side * (6 - beat), Cos(way) * side * (6 - beat), 1, way - 90 * side);
                return;
            }
            float hop = 2 * beat;
            Put(o, FxShape.Lump, FxRamp.Smoke, 16, 4 * 4 + 1, 0, hop - 1, 1);
            Put(o, FxShape.Lump, c.Count == 1 ? FxRamp.Smoke : FxRamp.Dust, 12, 4 * 3 + 1, 0, hop, 1);
            if (c.Count == 1)
            {
                Put(o, FxShape.Shard, FxRamp.Fire, 9, 0, 0, hop + 1, 0.8f + 0.2f * beat, way);
                Put(o, FxShape.Dot, FxRamp.Gold, 2, 2, Cos(way) * 4, Sin(way) * 4 + hop, 1);
                // Claw marks behind it, the outer one longer where he turns.
                for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Streak, FxRamp.Danger, side > 0 ? 18 : 12, 1, -Cos(way) * 14 - Sin(way) * 5 * side, -Sin(way) * 14 + Cos(way) * 5 * side, 0.85f, way, true);
            }
            else
            {
                Put(o, FxShape.Shard, FxRamp.Steel, 10, 2, 0, hop + 2, 1, way + 20);
                if (SkillFx.Frac(t * 1.7f) < 0.25f) Put(o, FxShape.Glint, FxRamp.Steel, 9, 0, 3, hop + 5, 1);
            }
        }

        // The hole he is about to come out of: dark, bright round its lip, two green teeth facing each other that part as it
        // comes.
        static void LodeMaw(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), r = Math.Clamp(c.Size * 0.34f, 9, 24) * (0.6f + 0.4f * p), lit = c.Big ? 1 : 0.6f;
            Put(o, FxShape.Shadow, FxRamp.Smoke, Even(2 * r), 0, 0, 0, 0.95f, 0, true);
            Put(o, FxShape.Edge, c.Big ? FxRamp.Holy : FxRamp.Dust, Even(2 * r), 1, 0, 0, 0.9f * lit, 0, true);
            float gap = r * (0.45f + 0.25f * p) + (c.Big ? Sin(t * 700) : 0);
            for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Shard, FxRamp.Spirit, Even(r * 0.8f), 2, side * gap, 0, lit, side > 0 ? 180 : 0, true);
        }

        // How far along a big one is, told by ticks outside its edge that light one after another: apart from the small ones
        // that come before it.
        static void LodeTicks(in BossContext c, float t, List<FxStamp> o)
        {
            const int n = 12;
            float p = Math.Clamp(c.Progress, 0, 1);
            for (int i = 0; i < n; i++)
            {
                float a = 90 - i * 360f / n, far = c.Size - 5;
                bool on = p * n > i;
                Put(o, FxShape.Streak, on ? FxRamp.Holy : FxRamp.Smoke, on ? 8 : 6, on ? 2 : 1, Cos(a) * far, Sin(a) * far, on ? 0.95f : 0.6f, a, true);
            }
        }

        // The split that joins the middles of a row: bright only of the row that comes next. The ends have a point of stone.
        static void LodeSeam(in BossContext c, float t, List<FxStamp> o)
        {
            float lit = c.Big ? 1 : 0.35f, L = c.Width;
            if (c.Count == 1 || c.Plain)
            {
                Put(o, FxShape.Streak, FxRamp.Smoke, Even(L), 2, Cos(c.Dir) * L / 2, Sin(c.Dir) * L / 2, 0.85f * lit, c.Dir, true);
                Put(o, FxShape.Streak, c.Big ? FxRamp.Gold : FxRamp.Dust, Even(L), 1, Cos(c.Dir) * L / 2, Sin(c.Dir) * L / 2, 0.9f * lit, c.Dir, true);
            }
            if (!c.Plain) return;
            float out_ = c.Dir + 180;
            Put(o, FxShape.Shard, FxRamp.Smoke, 16, 0, Cos(out_) * 7, Sin(out_) * 7, 0.6f + 0.4f * lit, out_, true);
            Put(o, FxShape.Shard, c.Big ? FxRamp.Holy : FxRamp.Dust, 12, 0, Cos(out_) * 7, Sin(out_) * 7, 0.4f + 0.6f * lit, out_, true);
        }

        // The middle of one that comes after this one.
        static void LodeDot(in BossContext c, float t, List<FxStamp> o)
        {
            Put(o, FxShape.Dot, FxRamp.Smoke, 6, 0, 0, 0, 0.8f, 0, true);
            Put(o, FxShape.Dot, FxRamp.Holy, 3, 1, 0, 0, 0.75f, 0, true);
        }

        // The vein he is about to bite: bright over its top only, and at its foot, on his side, two small teeth.
        static void LodeTop(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), beat = 0.7f + 0.3f * Sin(t * 600);
            for (int i = -3; i <= 3; i++)
            {
                float a = 90 + i * 17;
                Put(o, FxShape.Streak, FxRamp.Holy, 8, 1, Cos(a) * 14, 6 + Sin(a) * 14, beat, a + 90);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -Cos(c.Dir) * (16 - 5 * p) - Sin(c.Dir) * 5 * side, y = -Sin(c.Dir) * (16 - 5 * p) + Cos(c.Dir) * 5 * side;
                Put(o, FxShape.Shard, FxRamp.Smoke, 10, 0, x, y, 0.9f, c.Dir, true);
                Put(o, FxShape.Shard, FxRamp.Holy, 7, 0, x, y, 0.95f, c.Dir, true);
            }
        }

        // Along the wall: whole where he goes now, ticks where he turns to after it. While he is in the rock (Plain) a mark
        // of him runs along it.
        static void LodeRoute(in BossContext c, float t, List<FxStamp> o)
        {
            int n = Math.Clamp((int)(c.Size / (c.Big ? 16 : 22)), 1, 14);
            for (int i = 0; i < n; i++)
            {
                float at = c.Size * (i + 0.5f) / n;
                if (c.Big) Put(o, FxShape.Streak, FxRamp.Smoke, 18, 2, Cos(c.Dir) * at, Sin(c.Dir) * at, 0.6f, c.Dir);
                Put(o, FxShape.Streak, c.Big ? FxRamp.Gold : FxRamp.Dust, c.Big ? 16 : 6, 1, Cos(c.Dir) * at, Sin(c.Dir) * at, c.Big ? 0.85f : 0.6f, c.Dir);
            }
            // A pair of ticks where it meets what it is going to.
            for (int side = -1; side <= 1; side += 2)
                Put(o, FxShape.Streak, c.Big ? FxRamp.Holy : FxRamp.Dust, 8, 2, Cos(c.Dir) * c.Size - Sin(c.Dir) * 7 * side, Sin(c.Dir) * c.Size + Cos(c.Dir) * 7 * side, 0.9f, c.Dir + 90);
            if (!c.Big || !c.Plain) return;
            float u = SkillFx.Frac(t * 1.5f);
            Put(o, FxShape.Lump, FxRamp.Dust, 12, 4 * 3, Cos(c.Dir) * c.Size * u, Sin(c.Dir) * c.Size * u, 1);
            Put(o, FxShape.Shard, FxRamp.Steel, 9, 2, Cos(c.Dir) * (c.Size * u + 5), Sin(c.Dir) * (c.Size * u + 5), 1, c.Dir);
        }

        // One tile's edge of a wall, Dir into the rock: broken bricks and the round scratches of his drill along it where he
        // comes through; on the one nearest to it (Big) its edge in the light, and powder going back the way he came (Inner).
        static void LodeWall(in BossContext c, float t, List<FxStamp> o)
        {
            float nx = Cos(c.Dir), ny = Sin(c.Dir), half = c.Size / 2;
            if (!c.Plain)
            {
                for (int i = 0; i < 2; i++)
                {
                    float along = (i - 0.5f) * half + 3 * Rnd(c.Seed, i, 1691) - 1.5f, into = -3 - 3 * Rnd(c.Seed, i, 1692);
                    Rock(o, i, Even(8 + 2 * Rnd(c.Seed, i, 1693)), 1 + i, nx * into - ny * along, ny * into + nx * along, c.Dir + 90 + (i == 0 ? 14 : -22));
                }
                for (int i = 0; i < 2; i++) Groove(o, FxShape.Streak, 12, 1, nx * (3 + i * 4) - ny * (i * 3 - 1), ny * (3 + i * 4) + nx * (i * 3 - 1), 0.85f, c.Dir + 90 + 12);
            }
            if (!c.Big) return;
            Groove(o, FxShape.Streak, 26, 3, nx * 1.5f, ny * 1.5f, 0.9f, c.Dir + 90);
            for (int i = -1; i <= 1; i++) Put(o, FxShape.Streak, FxRamp.Holy, 14, 1, -ny * i * 6, nx * i * 6, 0.9f, c.Dir + 90);
            for (int i = 0; i < 3; i++)
            {
                float u = SkillFx.Frac(t * 1.4f + i / 3f), a = c.Inner + 180 + (i - 1) * 24, far = 4 + 13 * u;
                PutLow(o, FxShape.Grains, FxRamp.Plain, 10, i, Cos(a) * far, Sin(a) * far, 0.75f * (1 - u));
            }
        }
    }
}
