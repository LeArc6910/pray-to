using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the warnings of the tide serpent and the antlion (WorldView.AntlionReads.cs) are drawn as (Art/WarnReadArt.Trio.cs, Docs/EffectReview/tide_serpent.md): the
    // order of many of them is WorldView.WarnReads.cs, as the lava titan's and the void lord's. Nothing here changes where or
    // when a blow lands, nor the way its front grows. ----
    sealed partial class WorldView
    {
        static bool IsTrio(string id) => id == SerpentId || id == AntlionId || id == VeinId;

        // Lengths of one thing that come one after another: they are bordered as one band.
        static bool Chained(Read a, Read b) => a.Chain != 0 && a.Chain == b.Chain;

        // The jet turns round where it comes from: all of its lines lie over one another there.
        bool Turns(Read read) => read.Fill == WarnFill.Jet || BeatOf(read.State) is BossBeat beat && BlowOf(read.State).Boss == SerpentId && SerpentArt.BeatName(beat.Id) == "hose";

        bool TrioMarks()
        {
            foreach (var read in _reads.Values) if (read.Seen && IsTrio(BlowOf(read.State).Boss)) return true;
            return false;
        }

        int ChainOf(HazardState hazard)
        {
            // One tunnel, one outline.
            if (_bossInView?.Id == VeinId) return BeatOf(hazard) is BossBeat dug && dug.Id == "dig" ? hazard.Cause * 256 + hazard.Beat : 0;
            if (_bossInView?.Id != SerpentId || hazard.Shape != HazardShape.Line || !(BeatOf(hazard) is BossBeat beat)) return 0;
            string name = SerpentArt.BeatName(beat.Id);
            return name is "swim" or "wind" or "loop" or "body" or "hose" ? hazard.Cause * 256 + hazard.Beat : 0;
        }

        void TrioFill(Read read)
        {
            var hazard = read.State;
            var (boss, attack) = BlowOf(hazard);
            if (!IsTrio(boss) || read.Safe) return;
            string name = BeatOf(hazard) is BossBeat beat ? beat.Id : "";
            if (boss == SerpentId) SerpentFill(read, attack, SerpentArt.BeatName(name));
            if (boss == AntlionId) AntlionFill(read, attack, AntlionArt.BeatName(name));
            if (boss == VeinId) VeinFill(read, attack, name);
        }

        void SerpentFill(Read read, string attack, string name)
        {
            var hazard = read.State;
            read.Far = Vec2.Zero;
            if (hazard.Shape == HazardShape.Line && name is "push" or "turn" or "flow" or "wet" or "dry" or "sea" or "under" or "front" or "brim")
            {
                // The way the water goes over it: to the right of the way it lies, or back from there.
                var right = new Vec2(hazard.Direction.Y, -hazard.Direction.X);
                bool back = name is "under" or "front" ? LandSide(hazard) < 0 : name is "push" or "turn" && UnderTide(MiddleOf(hazard));
                read.Far = back ? right * -1 : right;
            }
            if (attack == "abyss_roar" && name is "wet" or "dry" or "brim" or "sea" or "roar" or "gape")
            {
                read.Fill = WarnFill.Sonar;
                read.Far = new Vec2(_serpentAt.x, _serpentAt.y) - hazard.Position;
                return;
            }
            switch (name)
            {
                case "sweep":
                case "back": read.Fill = WarnFill.Arcs; break;
                case "flow":
                case "wet":
                case "dry": read.Fill = WarnFill.Current; break;
                case "hose": read.Fill = WarnFill.Jet; break;
                case "swim":
                case "wind":
                case "loop":
                case "body": read.Fill = WarnFill.Scales; break;
                case "eddy":
                case "well":
                case "drain":
                case "maw": (read.Fill, read.Far) = (WarnFill.Spiral, new Vec2(1f / Ppu, 0)); break;
                case "clench": read.Fill = WarnFill.Knot; break;
                case "rows":
                case "burst":
                case "bubble":
                    // Where the light lies on it: up and to the left, more or less, of each its own.
                    (read.Fill, read.Far) = (WarnFill.Bubble, new Vec2((1.7f + 1.1f * PixelNoise.Value(hazard.Id, 3, 6401)) / Ppu, 0));
                    break;
                case "coil":
                case "spout":
                case "spire": read.Fill = WarnFill.Deep; break;
                case "spill":
                case "spit":
                case "breath": read.Fill = WarnFill.Spill; break;
                default: read.Fill = hazard.Shape == HazardShape.Line ? WarnFill.Crest : WarnFill.Deep; break;
            }
        }

        // The voice of it is drawn once a frame, whoever many marks it has.
        int _serpentCallFrame;

        // What the water does before a blow: over its warning, and nothing of it tells a time of its own.
        void SerpentWarns(HazardState hazard, float progress)
        {
            if (!(BeatOf(hazard) is BossBeat beat) || !_reads.TryGetValue(hazard.Id, out var read)) return;
            string name = SerpentArt.BeatName(beat.Id), attack = BlowOf(hazard).Attack;
            var at = At3(hazard.Position);
            var c = new BossContext { Ramp = FxRamp.Cold, Form = FieldFormOf(hazard), Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Progress = progress, Seed = hazard.Id & 0xFFFF };
            switch (name)
            {
                case "coil":
                case "spout":
                case "spire":
                    _bossDraws.Add((BossFx.SerpentPool, c, at));
                    break;
                case "hose" when read.Next:
                    c.Size = 1.3f * Ppu;
                    _bossDraws.Add((BossFx.SerpentPool, c, at));
                    break;
                case "rows":
                case "burst":
                case "bubble":
                    _bossDraws.Add((BossFx.SerpentFroth, c, at));
                    break;
                case "eddy":
                    _bossDraws.Add((BossFx.SerpentWhirl, c, at));
                    break;
                case "swim":
                    _bossDraws.Add((BossFx.SerpentUnder, c, at));
                    break;
                case "sea" when attack == "tsunami":
                case "front":
                    c.Inner = name == "front" ? LandSide(hazard) : 1;
                    _bossDraws.Add((BossFx.SerpentShore, c, at));
                    break;
            }
            if (attack != "abyss_roar" || _serpentCallFrame == Time.frameCount) return;
            _serpentCallFrame = Time.frameCount;
            _bossDraws.Add((BossFx.SerpentVoice, c, _serpentAt));
        }

        // ---- Its crabs: called in a voice that goes out in streams, and each comes up where a thread of bubbles ends. ----
        float _serpentCrabsAt = -9;
        const float SerpentCrabsWithin = 2.4f;

        void SerpentCalls()
        {
            _serpentCrabsAt = Time.time;
            AddBossFx(BossFx.SerpentSummon, _serpentAt, new BossContext { Ramp = FxRamp.Cold, Size = 3.4f * Ppu });
        }

        void SerpentCalled(Body body, EntityView view)
        {
            if (_bossInView?.Id != SerpentId || view.Monster.Id != "lake_crab" || Time.time - _serpentCrabsAt > SerpentCrabsWithin) return;
            var at = At3(view.Position);
            var from = at - _serpentAt;
            AddBossFx(BossFx.SerpentPinch, at + new Vector3(0, -0.2f, 0), new BossContext { Ramp = FxRamp.Cold, Size = 1.1f * Ppu, Seed = view.Id & 0xFFFF });
            if (from.magnitude < 1 || from.magnitude > 22) return;
            AddBossFx(BossFx.SerpentThread, _serpentAt, new BossContext { Ramp = FxRamp.Cold, Size = from.magnitude * Ppu, Dir = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg, Seed = view.Id & 0xFFFF });
        }
    }
}
