using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the antlion's warnings are drawn as and what the sand does before them (Art/WarnReadArt.Antlion.cs,
    // Art/BossFx.Antlion.Sands.cs, Docs/EffectReview/antlion.md), and its scorpions coming up. Nothing here changes where or
    // when a blow lands, nor the way its front grows. ----
    sealed partial class WorldView
    {
        // The little pits of its later phases go off under whoever stands in them all through its other attacks. Those are
        // read as well, but do not make the attack's own mark wait its turn to be bright.
        bool PitsAside()
        {
            if (_bossInView?.Id != AntlionId) return false;
            foreach (var view in _client.Hazards())
            {
                if (view.State.Beat == 0 || view.State.FromMonster) continue;
                var (boss, attack) = BlowOf(view.State);
                if (boss == AntlionId && attack != "pit") return true;
            }
            return false;
        }

        void AntlionFill(Read read, string attack, string name)
        {
            var hazard = read.State;
            read.Far = Vec2.Zero;
            bool cone = hazard.Shape == HazardShape.Cone;
            // Of a wedge half of how far it opens, for its teeth and furrows run along its sides.
            var open = new Vec2(hazard.Width * Mathf.Deg2Rad / 2 / Ppu, 0);
            switch (name)
            {
                case "jaws":
                case "snap" when cone: (read.Fill, read.Far) = (WarnFill.Fangs, open); return;
                case "gape":
                case "chute": (read.Fill, read.Far) = (WarnFill.Suck, open); return;
                case "flick":
                case "spout": (read.Fill, read.Far) = (WarnFill.Spurt, open); return;
                case "sluice":
                case "tongue": read.Fill = WarnFill.Strata; return;
                case "arm":
                {
                    var way = _running.TryGetValue(hazard.Id, out var run) ? run.Way : SandWay(hazard);
                    (read.Fill, read.Far) = (WarnFill.Track, new Vec2(way.x, way.y));
                    return;
                }
                case "hump": read.Fill = WarnFill.Ridge; return;
                case "rain": read.Fill = WarnFill.Fount; return;
                case "heap" when attack == "sand_fountain": read.Fill = WarnFill.Fount; return;
                case "drain":
                case "ripple" when attack == "quicksand": (read.Fill, read.Far) = (WarnFill.Funnel, new Vec2((_sandSide > 0 ? 1f : -1f) / Ppu, 0)); return;
                case "jaw":
                case "ripple" when attack == "maw": read.Fill = WarnFill.Gums; return;
                case "ripple" when attack == "pit": read.Fill = WarnFill.Strata; return;
                case "ripple":
                case "gush": read.Fill = WarnFill.Cliff; return;
                case "gulp":
                case "coil":
                {
                    // The side the wall with the teeth is on is away from the middle of the pit.
                    var middle = _pitAt is Vector2 pit ? new Vec2(pit.x, pit.y) - hazard.Position : Vec2.Zero;
                    (read.Fill, read.Far) = (WarnFill.Gums, middle.Length > 1 ? middle : Vec2.Zero);
                    return;
                }
                default: read.Fill = cone ? WarnFill.Strata : WarnFill.Cave; return;
            }
        }

        // A mark of the running sand is drawn turned and closed as a whole, so that those that cover it have to be told as they
        // lie in its picture.
        HazardState AsDrawnIn(Read read, HazardState other, out Vec2 off)
        {
            off = other.Position - read.State.Position;
            if (_running.TryGetValue(other.Id, out var its))
                other = new HazardState(other.Id, other.Shape, other.Position, Vec2.FromAngle(its.Angle * Mathf.Deg2Rad), its.Size, other.Width, other.TicksLeft, other.Duration, other.Harmful, other.Warning, other.Cause, other.Sweep, other.Beat);
            if (!_running.TryGetValue(read.State.Id, out var run)) return other;
            float turned = read.State.Shape == HazardShape.Cone ? (run.Angle - run.FirstAngle) * Mathf.Deg2Rad : 0, scale = Mathf.Max(0.05f, run.Size / run.FirstSize), cos = Mathf.Cos(-turned), sin = Mathf.Sin(-turned);
            if (Mathf.Abs(turned) < 0.002f && Mathf.Abs(scale - 1) < 0.002f) return other;
            off = new Vec2(off.X * cos - off.Y * sin, off.X * sin + off.Y * cos) * (1 / scale);
            bool wedge = other.Shape == HazardShape.Cone;
            return new HazardState(other.Id, other.Shape, other.Position, Vec2.FromAngle(other.Direction.Angle - turned), other.Size / scale, wedge ? other.Width : other.Width / scale, other.TicksLeft, other.Duration,
                other.Harmful, other.Warning, other.Cause, other.Sweep, other.Beat);
        }

        // What those that land with it cover of it where it has come to: its own picture was made where it began.
        byte[] RunMask(Read read, HazardField field)
        {
            if (read.RunMasked) return read.RunMask;
            read.RunMasked = true;
            foreach (var other in _reads.Values)
            {
                if (other == read || other.Safe || Mathf.Abs(other.Lands - read.Lands) >= ReadsTogether) continue;
                var off = other.State.Position - read.State.Position;
                if (off.Length >= other.State.Size + read.State.Size) continue;
                read.RunMask ??= new byte[field.Width * field.Height];
                WarnReadArt.Share(field, FieldOf(other.State), off.X * Ppu, off.Y * Ppu, other.State.Id < read.State.Id ? WarnReadArt.Theirs : WarnReadArt.Inside, read.RunMask);
            }
            return read.RunMask;
        }

        // Changes as often as what covers a running mark is worked out again.
        int RunsWith(Read read) => _running.TryGetValue(read.State.Id, out var run) && run.Moves ? (int)(Time.time * 3) : 0;

        // Over its warnings, and none of it tells a time of its own.
        void AntlionWarns(HazardState hazard, float progress)
        {
            if (!_reads.TryGetValue(hazard.Id, out var read)) return;
            string attack = BlowOf(hazard).Attack, name = BeatOf(hazard) is BossBeat beat ? BeatNameOf(beat) : "";
            var at = At3(hazard.Position);
            var c = SandContext(hazard);
            c.Progress = progress;
            switch (name)
            {
                case "arm":
                {
                    // Its path from this one to the one after: only sand, for only the marks hurt.
                    Read next = null;
                    float near = 9;
                    foreach (var other in _reads.Values)
                    {
                        if (!other.Seen || other.State.Id <= hazard.Id || other.State.Cause != hazard.Cause || !(BeatOf(other.State) is BossBeat its) || BeatNameOf(its) != "arm") continue;
                        float far = (other.State.Position - hazard.Position).Length;
                        if (far < 0.5f || far >= near) continue;
                        (next, near) = (other, far);
                    }
                    if (next == null) return;
                    c.Dir = (next.State.Position - hazard.Position).Angle * Mathf.Rad2Deg;
                    (c.Inner, c.Width) = (hazard.Size * Ppu, near * Ppu);
                    _bossDraws.Add((BossFx.AntlionGroove, c, at));
                    return;
                }
                case "rain":
                case "heap" when attack == "sand_fountain":
                    if (read.Next) _bossDraws.Add((BossFx.AntlionStem, c, at));
                    return;
                case "" when attack == "pit" && hazard.Shape == HazardShape.Circle:
                    _bossDraws.Add((BossFx.AntlionCracks, c, at));
                    return;
            }
        }

        // ---- Its scorpions: something turns round under the sand by it, and each comes up through a slot of its own. Where that
        // will be is known to nobody before they are there. ----
        float _antlionStingsAt = -9;
        const float AntlionStingsWithin = 2.4f;

        void AntlionCalls(Vector3 boss)
        {
            _antlionStingsAt = Time.time;
            AddBossFx(BossFx.AntlionStirs, boss + new Vector3(0, -0.4f, 0), new BossContext { Ramp = FxRamp.Sand, Size = 3.2f * Ppu });
        }

        void AntlionCalled(EntityView view)
        {
            if (_bossInView?.Id != AntlionId || view.Monster.Id != "sand_scorpion" || Time.time - _antlionStingsAt > AntlionStingsWithin) return;
            AddBossFx(BossFx.AntlionSting, At3(view.Position) + new Vector3(0, -0.2f, 0), new BossContext { Ramp = FxRamp.Sand, Size = 1.2f * Ppu, Seed = view.Id & 0xFFFF });
        }
    }
}
