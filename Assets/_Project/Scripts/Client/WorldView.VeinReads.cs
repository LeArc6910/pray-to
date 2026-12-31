using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the vein eater's warnings are drawn as and what the rock does before them (Art/WarnReadArt.VeinEater.cs,
    // Art/BossFx.VeinEater.Rocks.cs, Docs/EffectReview/vein_eater.md), and the beetles he calls. Nothing here changes where
    // or when a blow lands, nor the way its front grows. ----
    sealed partial class WorldView
    {
        // The way each length of his tunnel goes, kept until it is gone: the ones before it are gone first.
        readonly Dictionary<int, Vec2> _veinWays = new Dictionary<int, Vec2>();
        int _veinHeadFrame = -1, _veinRouteFrame = -1, _veinWallFrame = -1;

        static bool VeinRow(string name) => name is "root" or "crysroot";

        // Where he digs or stands, for what leads away from him.
        Vec2 VeinFrom => _veinBody?.Root != null ? new Vec2(_veinBody.Position.x, _veinBody.Position.y) : Vec2.Zero;
        bool VeinHides => _veinBody?.Shape == null || !_veinBody.Shape.enabled || _veinBody.Shape.color.a < 0.5f;
        Body _veinBody;

        // From the length before it to this one; of the first of them the way on to the next.
        Vec2 VeinWay(HazardState hazard)
        {
            if (_veinWays.TryGetValue(hazard.Id, out var kept)) return kept;
            HazardState? before = null, after = null;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Cause != hazard.Cause || other.Id == hazard.Id || BeatOf(other) is not BossBeat its || its.Id != "dig") continue;
                if (other.Id < hazard.Id && (before is null || other.Id > before.Value.Id)) before = other;
                if (other.Id > hazard.Id && (after is null || other.Id < after.Value.Id)) after = other;
            }
            var way = before is HazardState a ? hazard.Position - a.Position : after is HazardState b ? b.Position - hazard.Position : hazard.Position - VeinFrom;
            if (way.Length < 0.05f) way = hazard.Direction;
            way = way.Normalized;
            if (_veinWays.Count > 160) _veinWays.Clear();
            return _veinWays[hazard.Id] = way;
        }

        // Its neighbours in the row of spikes it stands in: the nearest, and the nearest on the other side of it.
        (Read Near, Read Far) VeinNeighbours(HazardState hazard)
        {
            Read near = null, far = null;
            float at = 9;
            foreach (var other in _reads.Values)
            {
                if (!other.Seen || other.State.Id == hazard.Id || other.State.Cause != hazard.Cause || other.State.Beat != hazard.Beat || other.State.Shape != hazard.Shape) continue;
                float gap = (other.State.Position - hazard.Position).Length;
                if (gap > 0.2f && gap < at) (near, at) = (other, gap);
            }
            if (near == null) return (null, null);
            var way = (near.State.Position - hazard.Position).Normalized;
            at = at * 2 + 0.5f;
            foreach (var other in _reads.Values)
            {
                if (!other.Seen || other == near || other.State.Id == hazard.Id || other.State.Cause != hazard.Cause || other.State.Beat != hazard.Beat || other.State.Shape != hazard.Shape) continue;
                var off = other.State.Position - hazard.Position;
                if (off.Length < at && off.Length > 0.2f && Vec2.Dot(off.Normalized, way) < -0.4f) (far, at) = (other, off.Length);
            }
            return (near, far);
        }

        void VeinFill(Read read, string attack, string name)
        {
            var hazard = read.State;
            read.Far = Vec2.Zero;
            var beat = BeatOf(hazard);
            bool cone = hazard.Shape == HazardShape.Cone, line = hazard.Shape == HazardShape.Line;
            var ore = beat == null ? VeinOre.None : World.OreOf(beat);
            if (VeinEaterArt.IsClaw(name) || cone && name is "crysfork" or "coalthroat" or "crysmouth" || attack == "claw" && cone)
            {
                (read.Fill, read.Far) = (WarnFill.VeinClaw, new Vec2(hazard.Width * Mathf.Deg2Rad / 2 / Ppu, (int)ore / (float)Ppu));
                return;
            }
            if (attack == "eat_vein") { read.Fill = WarnFill.VeinBite; return; }
            if (hazard.Beat == 0)
            {
                // The marks of the attack itself, before its beats.
                read.Fill = attack == "quake" ? WarnFill.VeinStorm : line ? WarnFill.VeinStrata : cone ? WarnFill.VeinScrew : WarnFill.VeinRock;
                if (cone) read.Far = hazard.Direction;
                return;
            }
            if (name == "stormquake") { read.Fill = WarnFill.VeinStorm; return; }
            if (name == "timber") { read.Fill = WarnFill.VeinTimber; return; }
            if (name is "strata" or "laststrata" || line && ore == VeinOre.None) { read.Fill = WarnFill.VeinStrata; return; }
            if (VeinRow(name))
            {
                var (near, _) = VeinNeighbours(hazard);
                if (near != null) (read.Fill, read.Far) = (WarnFill.VeinRoot, near.State.Position - hazard.Position);
                else (read.Fill, read.Far) = (WarnFill.VeinRoot, hazard.Direction);
                return;
            }
            if (ore != VeinOre.None && name != "crysscrew")
            {
                read.Fill = ore == VeinOre.Iron ? WarnFill.VeinIron : ore == VeinOre.Crystal ? WarnFill.VeinCrystal : WarnFill.VeinCoal;
                return;
            }
            switch (name)
            {
                case "dig": (read.Fill, read.Far) = (WarnFill.VeinDig, VeinWay(hazard)); return;
                case "rock": read.Fill = WarnFill.VeinRock; return;
                case "fall":
                case "pair": read.Fill = WarnFill.VeinFallen; return;
                case "screw":
                case "crysscrew":
                {
                    var away = hazard.Position - VeinFrom;
                    (read.Fill, read.Far) = (WarnFill.VeinScrew, away.Length > 0.4f ? away : hazard.Direction);
                    return;
                }
                default:
                    if (cone) (read.Fill, read.Far) = (WarnFill.VeinScrew, hazard.Direction);
                    else read.Fill = WarnFill.VeinMouth;
                    return;
            }
        }

        // The last of the way, where his teeth meet the vein, keeps its border; the way there is only filled.
        void BorderAtBite(HazardState hazard, HazardField field, byte[] mask)
        {
            const float bite = 1.3f;
            int w = field.Width, px = field.Scale;
            for (int y = 0; y < field.Height; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (field.Depth[i] == 0 || mask[i] != WarnReadArt.Own) continue;
                    var off = new Vec2((x + 0.5f - field.OriginX) * px / Ppu, (field.OriginY - (y + 0.5f)) * px / Ppu);
                    if (Vec2.Dot(off, hazard.Direction) < hazard.Size - bite) mask[i] = WarnReadArt.Inside;
                }
        }

        BossContext RockContext(HazardState hazard, float progress = 0)
        {
            bool cone = hazard.Shape == HazardShape.Cone;
            return new BossContext
            {
                Ramp = FxRamp.Dust, Form = FieldFormOf(hazard), Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = cone ? hazard.Width : hazard.Width * Ppu,
                Progress = progress, Seed = hazard.Id & 0xFFFF,
            };
        }

        // Over his warnings, and none of it tells a time the front does not.
        void VeinWarns(HazardState hazard, float progress)
        {
            if (!_reads.TryGetValue(hazard.Id, out var read) || hazard.Shape == HazardShape.Cone && hazard.Beat == 0) return;
            string attack = BlowOf(hazard).Attack, name = BeatOf(hazard) is BossBeat beat ? beat.Id : "";
            var at = At3(hazard.Position);
            var c = RockContext(hazard, progress);
            if (attack == "wall_run")
            {
                VeinRoute();
                if (read.Next && _veinWallFrame != Time.frameCount) VeinWalls(hazard, progress);
            }
            if (attack == "eat_vein")
            {
                _bossDraws.Add((BossFx.VeinTop, c, at + new Vector3(hazard.Direction.X, hazard.Direction.Y, 0) * hazard.Size));
                return;
            }
            switch (name)
            {
                case "rock":
                case "ironball":
                case "ironrock":
                {
                    var from = hazard.Position - VeinFrom;
                    c.Dir = from.Angle * Mathf.Rad2Deg;
                    c.Inner = Mathf.Min(from.Length, 7) * Ppu;
                    c.Big = read.Next;
                    _bossDraws.Add((BossFx.VeinShade, c, at));
                    return;
                }
                case "dig":
                    if (!read.Next || _veinHeadFrame == Time.frameCount) return;
                    _veinHeadFrame = Time.frameCount;
                    c.Dir = VeinWay(hazard).Angle * Mathf.Rad2Deg;
                    // Iron in his rush, black stone and fire in his frenzy, teeth where he hunts below.
                    c.Count = attack == "frenzy" ? 1 : attack == "burrow" ? 2 : 0;
                    _bossDraws.Add((BossFx.VeinHead, c, TunnelHead(At3(VeinFrom))));
                    return;
                case "firstheart":
                case "grab":
                case "snatch":
                case "rise":
                    c.Big = read.Next;
                    _bossDraws.Add((BossFx.VeinMaw, c, at));
                    return;
                case "mouth":
                case "bursthole":
                case "ironhole":
                case "coalhole":
                case "irontunnel":
                case "coaltunnel":
                    _bossDraws.Add((BossFx.VeinTicks, c, at));
                    return;
            }
            if (VeinRow(name))
            {
                var (near, far) = VeinNeighbours(hazard);
                if (near == null) return;
                c.Big = read.Next;
                c.Dir = (near.State.Position - hazard.Position).Angle * Mathf.Rad2Deg;
                c.Width = (near.State.Position - hazard.Position).Length * Ppu;
                // An end of the row has a neighbour on one side only.
                c.Plain = far == null;
                c.Count = near.State.Id > hazard.Id ? 1 : 0;
                _bossDraws.Add((BossFx.VeinSeam, c, at));
                return;
            }
            // Where the ones after this will come, over the splits.
            if (attack == "quake" && hazard.Shape == HazardShape.Circle && !read.Next) _bossDraws.Add((BossFx.VeinDot, c, at));
        }

        // Along the wall: from where he is to where he comes next, drawn whole, and only ticks of the way he turns to from
        // there; and something of him that is seen to move while he is in the wall.
        void VeinRoute()
        {
            if (_veinRouteFrame == Time.frameCount) return;
            _veinRouteFrame = Time.frameCount;
            Read first = null, second = null;
            foreach (var read in _reads.Values)
            {
                if (!read.Seen || BlowOf(read.State).Attack != "wall_run" || read.State.Shape == HazardShape.Cone) continue;
                if (first == null || read.Lands < first.Lands - ReadsTogether) (first, second) = (read, first);
                else if (read.Lands > first.Lands + ReadsTogether && (second == null || read.Lands < second.Lands)) second = read;
            }
            if (first == null) return;
            var from = VeinFrom;
            void Leg(Vec2 a, Vec2 b, bool now)
            {
                var way = b - a;
                if (way.Length < 0.8f) return;
                _bossDraws.Add((BossFx.VeinRoute, new BossContext { Ramp = FxRamp.Dust, Dir = way.Angle * Mathf.Rad2Deg, Size = Mathf.Min(way.Length, 14) * Ppu, Big = now, Plain = VeinHides, Seed = 7 }, At3(a)));
            }
            Leg(from, first.State.Position, true);
            if (second != null) Leg(first.State.Position, second.State.Position, false);
        }

        // The wall beside where he comes next: the edge of it nearest to that is told over whatever burns there, and what of
        // it his warning has come to is broken bricks and scratches, inside the warning only.
        void VeinWalls(HazardState hazard, float progress)
        {
            var map = _client.Map;
            if (map == null) return;
            _veinWallFrame = Time.frameCount;
            var at = hazard.Position;
            float size = hazard.Size, near = size + 2.5f, way = (at - VeinFrom).Angle * Mathf.Rad2Deg;
            int reach = Mathf.CeilToInt(near), cx = TileMap.Cell(at.X), cy = TileMap.Cell(at.Y), nearest = -1, from = _bossDraws.Count;
            for (int y = cy - reach; y <= cy + reach; y++)
                for (int x = cx - reach; x <= cx + reach; x++)
                {
                    if (!map.InBounds(x, y) || map.IsSolid(x, y)) continue;
                    for (int side = 0; side < 4; side++)
                    {
                        int dx = side == 0 ? 1 : side == 2 ? -1 : 0, dy = side == 1 ? 1 : side == 3 ? -1 : 0;
                        if (!map.InBounds(x + dx, y + dy) || !map.IsSolid(x + dx, y + dy)) continue;
                        var edge = TileMap.Center(x, y) + new Vec2(0.5f * dx, 0.5f * dy);
                        float far = (edge - at).Length;
                        bool broken = far < size * progress && far < size - 0.3f;
                        if (far < near) (near, nearest) = (far, _bossDraws.Count);
                        else if (!broken) continue;
                        _bossDraws.Add((BossFx.VeinWall, new BossContext { Ramp = FxRamp.Dust, Dir = side * 90, Inner = way, Size = Ppu, Plain = !broken, Seed = (x * 31 + y * 17 + side) & 0xFF }, At3(edge)));
                    }
                }
            // Those that were the nearest for a moment and are not broken say nothing.
            for (int i = _bossDraws.Count - 1; i >= from; i--)
            {
                var (fx, c, where) = _bossDraws[i];
                if (i == nearest) { c.Big = true; _bossDraws[i] = (fx, c, where); }
                else if (c.Plain) _bossDraws.RemoveAt(i);
            }
        }

        // ---- Where his blows land ----

        // What the floor does under a beat, in place of the lumps that lay over all of it.
        static BossFx RockOf(string beat, VeinOre ore)
        {
            if (VeinEaterArt.IsClaw(beat) || beat is "crysfork" or "coalthroat" or "crysmouth" or "spray" or "forktip") return BossFx.VeinRake;
            if (VeinRow(beat) || beat is "crysrootback" or "crystip" or "irontip" or "ironfang" or "coaltip") return BossFx.VeinSpike;
            if (beat is "rock" or "ironball" or "ironrock") return BossFx.VeinStone;
            if (ore != VeinOre.None) return BossFx.VeinPlate;
            return beat switch { "dig" => BossFx.VeinBank, "fall" => BossFx.VeinPane, "pair" => BossFx.VeinPane, "screw" => BossFx.VeinRift, _ => BossFx.VeinUp };
        }

        // The same with all it is told by; the ramp is the ore's, dust of none.
        BossContext RockBlow(HazardState hazard, BossBeat beat, VeinOre ore)
        {
            var c = RockContext(hazard);
            c.Ramp = ore == VeinOre.None ? FxRamp.Dust : OreRamp(ore);
            c.Count = (int)ore;
            string attack = BlowOf(hazard).Attack;
            var way = beat.Id == "dig" ? VeinWay(hazard) : hazard.Position - VeinFrom;
            // Which way what came down was going, or he.
            c.Inner = (way.Length > 0.1f ? way.Angle : hazard.Direction.Angle) * Mathf.Rad2Deg;
            c.Plain = attack == "frenzy";
            c.Big = attack == "wall_run";
            if (_reads.TryGetValue(hazard.Id, out var read) && read.Fill == WarnFill.VeinRoot) c.Dir = read.Far.Angle * Mathf.Rad2Deg;
            return c;
        }

        // Several of one beat that share ground flash once, and between two middles the floor stays burnt.
        void VeinBetween(HazardState hazard, VeinOre ore)
        {
            if (ore != VeinOre.Coal || hazard.Shape != HazardShape.Circle) return;
            foreach (var other in _reads.Values)
            {
                if (other.State.Cause != hazard.Cause || other.State.Beat != hazard.Beat || other.State.Id <= hazard.Id || other.State.Shape != HazardShape.Circle) continue;
                var way = other.State.Position - hazard.Position;
                if (way.Length < 0.5f || way.Length > hazard.Size + other.State.Size) continue;
                AddBossFx(BossFx.VeinScorch, At3(hazard.Position), new BossContext { Ramp = FxRamp.Fire, Dir = way.Angle * Mathf.Rad2Deg, Size = way.Length * Ppu, Seed = hazard.Id & 0xFFFF });
                return;
            }
        }

        // ---- Eating: from the vein into his mouth and out again on his back ----

        Vector3 _veinEatenAt;
        float _veinEatenSeen = -9;

        void VeinEats(Vector3 vein)
        {
            _veinEatenAt = vein;
            _veinEatenSeen = Time.time;
        }

        // A vein gone, bitten off or broken: felt and heard as anything that falls apart, but seen as its own stone splitting,
        // with no ring round where it stood.
        void VeinShatters(Vector3 at)
        {
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.13f);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.375f);
            var way = At3(VeinFrom) - at;
            AddBossFx(BossFx.VeinStone, at, new BossContext { Ramp = FxRamp.Dust, Size = 1.2f * Ppu, Inner = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Seed = (int)(at.x * 7 + at.y * 13) & 0xFFFF });
            Hear(Sound.Boom, at, 0.75f);
            Hear(Sound.Thump, at, 1);
        }

        void VeinSwallows(Body body, EntityView view, VeinOre ore)
        {
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            var mouth = body.Position + ahead * 0.9f + new Vector3(0, 0.7f, 0);
            var vein = Time.time - _veinEatenSeen < 1.5f ? _veinEatenAt : body.Position + ahead * 2;
            var way = vein - mouth;
            AddBossFx(BossFx.VeinFeed, mouth, new BossContext
            {
                Ramp = OreRamp(ore), Count = (int)ore, Dir = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Size = Mathf.Clamp(way.magnitude, 0.6f, 4) * Ppu, Inner = -ahead.x * 1.1f * Ppu, Width = 1.0f * Ppu, Seed = view.Id & 0xFFFF,
            });
        }

        // ---- His beetles: where each will come up is known to nobody before it is there. ----

        float _veinCallsAt = -9;
        const float VeinCallsWithin = 2.4f;

        void VeinCalls(Vector3 boss)
        {
            _veinCallsAt = Time.time;
            AddBossFx(BossFx.VeinCall, boss + new Vector3(0, -0.3f, 0), new BossContext { Ramp = FxRamp.Violet, Size = 3 * Ppu, Seed = 3 });
        }

        void VeinCalled(EntityView view)
        {
            if (_bossInView?.Id != VeinId || view.Monster.Id != "cave_beetle" || Time.time - _veinCallsAt > VeinCallsWithin) return;
            var way = view.Position - VeinFrom;
            AddBossFx(BossFx.VeinCome, At3(view.Position) + new Vector3(0, -0.2f, 0), new BossContext { Ramp = FxRamp.Violet, Dir = way.Angle * Mathf.Rad2Deg, Inner = Mathf.Min(way.Length, 5) * Ppu, Size = 1.1f * Ppu, Seed = view.Id & 0xFFFF });
        }
    }
}
