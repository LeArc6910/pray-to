using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The lava titan's floor (Docs/Bosses.md 용암 거인): what it pours runs out from where it broke through, sets into
    // black crust that ticks as it cools, and the crust reddens again before the heat that melts it. The rules are
    // World.LavaTitan.cs; the pictures GroundArt.LavaTitan.cs. ----
    sealed partial class WorldView
    {
        const float TitanPourSeconds = 0.32f, TitanSetSeconds = 1.3f, TitanStepSeconds = 0.3f;

        // How near the next of its heats is, 0 none to 1 now, and the marks of the crusts it stokes one by one.
        float _titanHeat, _titanStepAt = -9;
        readonly List<(Vector3 At, Vector3 Way, float Long, float Progress)> _titanStokes = new List<(Vector3, Vector3, float, float)>();

        // Told of each of its marks (TrackTitanStrokes).
        void TitanWarms(HazardState hazard, BossBeat beat, float progress)
        {
            if (TitanBeat(beat, "heat") || TitanBeat(beat, "flood")) _titanHeat = Mathf.Max(_titanHeat, progress);
            if (TitanBeat(beat, "flood") && hazard.Warning != AttackWarning.Safe) _titanFlood = Mathf.Max(_titanFlood, progress);
            if (TitanBeat(beat, "glow")) _titanStokes.Add((At3(hazard.Position), At3(hazard.Direction), hazard.Size, progress));
        }

        // How hot the seams of a crust round here are, by what is coming for it.
        float TitanStoked(HazardState crust)
        {
            float hot = _titanHeat * _titanHeat;
            var middle = At3(crust.Position + crust.Direction * (crust.Width > 0 ? crust.Size / 2 : 0));
            foreach (var (at, way, far, progress) in _titanStokes)
            {
                float along = Vector3.Dot(middle - at, way);
                if (along < 0 || along > far || (middle - at - way * along).magnitude > 1.5f) continue;
                hot = Mathf.Max(hot, 0.3f + 0.7f * progress);
            }
            // Its tread shakes them open a moment.
            return Mathf.Max(hot, 0.4f * (1 - Mathf.Clamp01((Time.time - _titanStepAt) / TitanStepSeconds)));
        }

        static Sprite TitanGround(HazardState hazard, int frame, int heat)
        {
            bool strip = hazard.Width > 0, crust = hazard.Shape == HazardShape.Rock;
            int w = Px(strip ? hazard.Size : hazard.Size * 2), h = Px(strip ? hazard.Width : hazard.Size * 2);
            // By where it lies, so that the crust has the outline of the lava it was.
            int variant = (Mathf.RoundToInt(hazard.Position.X * 4) * 7 + Mathf.RoundToInt(hazard.Position.Y * 4)) & 1;
            return Sprites.Centered($"fx/titanground/{(crust ? 1 : 0)}/{(strip ? 1 : 0)}/{w}x{h}/{variant}/{frame}/{heat}", () => GroundArt.Titan(crust, strip, w, h, variant, frame, heat));
        }

        // Its lava and its crust; false for anything else on the floor.
        // Just under the ground it makes (32 and 33).
        const int TitanScarOrder = 31;

        bool DrawTitanGround(Mark mark, HazardView view)
        {
            var hazard = view.State;
            if (_bossInView?.Id != TitanId || hazard.Shape != HazardShape.Lava && hazard.Shape != HazardShape.Rock) return false;
            bool strip = hazard.Width > 0;
            float age = view.Progress * hazard.Duration / World.TicksPerSecond, left = (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
            var glow = GroundLavaColor;
            if (hazard.Shape == HazardShape.Rock)
            {
                float hot = Mathf.Max(1 - Mathf.Clamp01(age / TitanSetSeconds), TitanStoked(hazard)), fade = Mathf.Clamp01(left);
                // The pads left standing in its flood keep dark tops: they and who is on them are to be told from the lava all round.
                if (!strip && BlowOf(hazard).Attack == "fire_rain") hot = Mathf.Min(hot, 0.3f);
                int heat = Mathf.Clamp(Mathf.FloorToInt(hot * GroundArt.TitanHeats), 0, GroundArt.TitanHeats - 1);
                mark.Edge.sprite = TitanGround(hazard, Mathf.FloorToInt(Time.time * 5 + hazard.Id) & 1, heat);
                mark.Edge.transform.localScale = Vector3.one;
                // In the canyon the light in the deep is what is to be seen: a crust lies thin and dull over it until a heat stokes it.
                float dull = SceneNow is TitanCanyon ? 0.6f * (1 - hot) : 0;
                mark.Edge.color = new Color(1 - 0.5f * dull, 1 - 0.5f * dull, 1 - 0.5f * dull, fade * (1 - dull));
                mark.Fill.color = new Color(glow.r, glow.g, glow.b, 0);
                if (Feel.Bits && hot > 0.6f && Random.value < Time.deltaTime * 3) Ember(hazard);
                return true;
            }
            mark.Edge.sprite = TitanGround(hazard, Mathf.FloorToInt(Time.time * 9) % GroundArt.TitanFrames, 0);
            // Poured, it runs out from its source; a crust melting again glows up where it lies.
            bool melted = strip && hazard.Duration > World.FlowSeconds * World.TicksPerSecond * 1.5f && hazard.Duration < World.TicksPerSecond * 2;
            float run = melted ? 1 : Mathf.Clamp01(age / TitanPourSeconds), cool = Mathf.Clamp01(left / 0.35f);
            if (strip)
            {
                mark.Edge.transform.localScale = new Vector3(Mathf.Max(0.05f, run), 1, 1);
                mark.Edge.transform.localPosition = new Vector3((run - 1) * hazard.Size / 2, 0, 0);
            }
            else mark.Edge.transform.localScale = Vector3.one * (0.4f + 0.6f * run);
            float seen = melted ? Mathf.Clamp01(age / 0.15f) : 1;
            mark.Edge.color = Color.Lerp(new Color(0.6f, 0.42f, 0.38f), Color.white, cool) * new Color(1, 1, 1, seen);
            mark.Fill.color = new Color(glow.r, glow.g, glow.b, 0);
            if (Feel.Bits && hazard.Harmful && Random.value < 0.05f) Ember(hazard);
            if (hazard.Harmful && cool > 0.5f) Bubble(hazard);
            return true;
        }

        // A crust of its own set just now: it hisses and ticks.
        void TitanCrustSet(HazardState hazard)
        {
            if (_bossInView?.Id != TitanId || hazard.Shape != HazardShape.Rock) return;
            if (KyleOnce(_titanStruck, -1, 0.4f)) Hear(Sound.TitanCool, At3(hazard.Position + hazard.Direction * (hazard.Width > 0 ? hazard.Size / 2 : 0)), 0.7f);
        }

        // Before a heat its whole body goes white, brighter and quicker the nearer it is (after its body is drawn).
        void TitanWhitens(Body body)
        {
            if (_titanHeat <= 0 || body.Glow == null || body.FlashTime > 0) return;
            float white = 0.8f * _titanHeat * _titanHeat * (0.8f + 0.2f * Mathf.Sin(Time.time * (10 + 25 * _titanHeat)));
            WhiteOf(body);
            body.Glow.color = new Color(1, 0.97f, 0.88f, Mathf.Max(body.Glow.color.a, white));
        }

        // The slowest tread there is: the floor jumps under each foot, dust runs out round it and the crusts crack a little.
        void TitanTreads(Body body, Vec2 facing, bool near)
        {
            _titanStepAt = Time.time;
            Thud(body, 0.09f, 0.35f);
            // Only under the foot that came down: a little ahead of its middle, on that side of it.
            var ahead = facing.LengthSquared > 1e-6f ? new Vector3(facing.X, facing.Y, 0).normalized : Vector3.down;
            var at = body.Position - new Vector3(0, body.Feet, 0) + 0.45f * ahead + (near ? 0.42f : -0.42f) * new Vector3(ahead.y, -ahead.x * 0.6f, 0);
            Shockwave(at, 0.95f, new Color(0.72f, 0.6f, 0.52f, 0.75f));
            Chips(at, new Vector3(0, 1, 0), FxRamp.Dust, 4, 13, 150);
            AddBossFx(BossFx.Slam, at, new BossContext { Ramp = FxRamp.Dust, Size = 0.42f * Ppu, Count = 2, Plain = true, Seed = body.EntityId & 0xFF });
            Hear(Sound.TitanStep, body.Position, 0.75f);
        }

        // One of its streams through the hall: out from each stone that lies on it to both sides, or from its own end.
        void TitanPours(HazardState hazard)
        {
            var at = At3(hazard.Position);
            var way = At3(hazard.Direction);
            var from = new List<float>();
            foreach (var stone in _titanStones.Values)
            {
                float along = Vector3.Dot(stone.Goal - at, way);
                if (along > 0.5f && along < hazard.Size - 0.5f && (stone.Goal - at - way * along).magnitude < Mathf.Max(1.4f, hazard.Width / 2)) from.Add(along);
            }
            from.Sort();
            if (from.Count == 0)
            {
                Run(0, hazard.Size);
                return;
            }
            for (int i = 0; i < from.Count; i++)
            {
                Run(from[i], i == 0 ? 0 : (from[i] + from[i - 1]) / 2);
                Run(from[i], i == from.Count - 1 ? hazard.Size : (from[i] + from[i + 1]) / 2);
            }

            void Run(float start, float end)
            {
                if (Mathf.Abs(end - start) < 1) return;
                AddBossFx(BossFx.TitanFlow, at + way * start, new BossContext { Ramp = FxRamp.Fire, Dir = hazard.Direction.Angle * Mathf.Rad2Deg + (end < start ? 180 : 0), Size = Mathf.Min(16, Mathf.Abs(end - start)) * Ppu, Width = hazard.Width * Ppu });
            }
        }
    }
}
