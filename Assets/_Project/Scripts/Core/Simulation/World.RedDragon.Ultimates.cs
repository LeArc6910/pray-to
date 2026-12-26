using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The two great blows of the dragon of the red star (EB8, Docs/RedDragon.md 6, Docs/BossUltimate.md).
    //
    // The star's rain: it leaps up, and three stars come down after whoever it is after, one after another, while it flies
    // over with the rest of the rain under it. They keep apart from one another. They burst in the order they fell and
    // each leaves a pit, and from there on nothing but a pit keeps anyone: the dragon comes down in the nearest, the one
    // stood in as the ground heaves fills with fire, and only the third is left when the great star falls. Where they lie,
    // and so how far it is from one to the next, is up to whom they fell after.
    //
    // The red star: it swells in the dragon's breast and drives everyone out to the rim, the dragon striking after them;
    // it caves in, from the rim inwards, to a hollow under one wing; and it goes out in rays, one from each part of the
    // body, twice, and the third time with everything within them. A part that is broken sends out a narrower one. It is stopped by
    // cutting open its chest.
    public sealed partial class World
    {
        static partial void RedDragonUltimates(UltimateBook book)
        {
            book.Add(RedDragon, StarRain, new UltimateRule { Last = "last", Anew = new[] { "bloom", "plunge", "last" }, DownSeconds = 3 });
            book.Add(RedDragon, RedNova, new UltimateRule { Last = "shell", Anew = new[] { "cave", "ray", "core" }, DownSeconds = 5 });
        }

        internal sealed partial class DragonBody
        {
            // How near and how far from one another its stars come to lie, how far out, and how wide a pit they leave.
            internal const float PitsApart = 6.5f, PitsReach = 8.5f, PitsOut = 12.5f, PitRadius = 2.4f;
            // How far beside it its wing makes room.
            internal const float NestOut = 4.8f;
            // How much further its star reaches each time it swells, and how much less room is left each time it caves in.
            const float SwellsBy = 2.5f, CavesBy = 4.3f;
            // How far what it strikes with leans that way before.
            const float Lean = 0.3f;
            // The parts its rays come out of, in the order they lie round it from its head to its left.
            static readonly DragonPart[] RayParts = { DragonPart.Head, DragonPart.LeftClaw, DragonPart.LeftWing, DragonPart.Tail, DragonPart.RightWing, DragonPart.RightClaw };
            // How much less of the ground a broken part burns, in degrees.
            const float Dimmed = 24, DimmedRay = 10;

            // Up in the air until it comes down again.
            bool _aloft;
            // Which way it last flew over.
            float _lane;
            // Where its stars lie, in the order they fell; which of them it came down in and which has been stood in.
            readonly List<Vec2> _pits = new List<Vec2>();
            int _taken = -1, _spent = -1;
            // The pits each mark that takes everything else spares.
            readonly Dictionary<int, Vec2[]> _spared = new Dictionary<int, Vec2[]>();
            // The part the star is in (-1: none), and under which of its wings there is room (1: its left).
            int _star = -1, _side = 1;
            Vec2 _hollow;

            void BeginsFinisher()
            {
                (_aloft, _star, _taken, _spent) = (false, -1, -1, -1);
                _pits.Clear();
                _spared.Clear();
            }

            static readonly DeviceSpot[] Nowhere = Array.Empty<DeviceSpot>();

            IReadOnlyList<DeviceSpot> FinisherSpots(BossBeat beat, int run, Player target, Vec2 way)
            {
                // ---- The star's rain ----
                if (Is(beat, "seed"))
                {
                    if (run == 0) _pits.Clear();
                    _pits.Add(PitFor(target.Position));
                    return One(_pits[_pits.Count - 1], way);
                }
                if (Is(beat, "lane"))
                {
                    // Over its target each time, and never back the way it came.
                    _lane = run == 0 ? (target.Position - Boss.Position).LengthSquared > 1 ? way.Angle : World._random.Next(360) * MathF.PI / 180
                        : _lane + (World._random.Next(2) * 2 - 1) * (1.2f + 0.1f * World._random.Next(8));
                    var along = Vec2.FromAngle(_lane);
                    // The end of the lane nearer to it is where it flies in.
                    if (Vec2.Dot(Boss.Position - target.Position, along) > 0) along *= -1;
                    return One(target.Position - along * 20, along);
                }
                if (Is(beat, "bloom")) return run < _pits.Count ? One(_pits[run], way) : Nowhere;
                if (Is(beat, "plunge"))
                {
                    _taken = Nearest(target.Position);
                    return _taken < 0 ? Nowhere : One(_pits[_taken], way);
                }
                if (Is(beat, "quake")) return One(Boss.Home, way);
                if (Is(beat, "choke"))
                {
                    _spent = Nearest(target.Position);
                    return _spent < 0 ? Nowhere : One(_pits[_spent], way);
                }
                if (Is(beat, "last")) return One(Boss.Home, way);

                // ---- The red star ----
                if (Is(beat, "swell"))
                {
                    _star = (int)DragonPart.Chest;
                    if (run == 0) _side = World._random.Next(2) * 2 - 1;
                    return One(Boss.Home, way, beat.Size + SwellsBy * run);
                }
                var off = target.Position - Boss.Home;
                var out_ = off.Length > 1 ? off.Normalized : way;
                // Every blow leans over to where there will be room: the short way out of it is the way from there.
                var leant = Vec2.FromAngle(out_.Angle + _side * Lean);
                if (Is(beat, "tail"))
                {
                    _aim = out_ * -1;
                    return One(Boss.Home, leant);
                }
                if (Is(beat, "wing"))
                {
                    // Whichever wing is the nearer to being over them.
                    var left = new Vec2(-Boss.BodyWay.Y, Boss.BodyWay.X);
                    float side = Vec2.Dot(left, out_) >= 0 ? 1 : -1;
                    _aim = Vec2.FromAngle(out_.Angle - side * MathF.PI / 2);
                    return One(Boss.Home, leant);
                }
                if (Is(beat, "crown"))
                {
                    _aim = out_;
                    return One(Boss.Home, leant);
                }
                var ahead = _aim ?? Boss.BodyWay;
                if (Is(beat, "cave"))
                {
                    if (run == 0)
                    {
                        _aim = ahead;
                        _hollow = Boss.Home + new Vec2(-ahead.Y, ahead.X) * (_side * NestOut);
                    }
                    return One(_hollow, way, beat.Size, beat.Width - CavesBy * run);
                }
                if (Is(beat, "ray")) return Rays(ahead, beat.Width);
                if (Is(beat, "flip"))
                {
                    // It wrenches itself round by half the way from one ray to the next, towards the side it had left free.
                    _aim = Vec2.FromAngle(ahead.Angle + _side * MathF.PI / RayParts.Length);
                    return Rays(_aim.Value, beat.Width);
                }
                if (Is(beat, "shell"))
                {
                    _aim = Vec2.FromAngle(ahead.Angle + _side * MathF.PI / RayParts.Length);
                    return Rays(_aim.Value, beat.Width);
                }
                return Nowhere;
            }

            static DeviceSpot[] One(Vec2 at, Vec2 way, float size = 0, float width = 0) => new[] { new DeviceSpot(at, way, size, width) };

            // One from each part, of a broken one a narrower one: by its last phase six of the nine are.
            List<DeviceSpot> Rays(Vec2 ahead, float width)
            {
                var rays = new List<DeviceSpot>();
                for (int i = 0; i < RayParts.Length; i++)
                    rays.Add(new DeviceSpot(Boss.Home, Vec2.FromAngle(ahead.Angle + i * MathF.PI * 2 / RayParts.Length), 0, Broken(RayParts[i]) ? width - DimmedRay : width));
                return rays;
            }

            // As near to there as its stars come to lie: apart from the others, and not so far that no one gets from one to the next.
            Vec2 PitFor(Vec2 at)
            {
                Vec2 best = Boss.Home;
                float least = float.MaxValue;
                for (int x = (int)-PitsOut * 2; x <= PitsOut * 2; x++)
                    for (int y = (int)-PitsOut * 2; y <= PitsOut * 2; y++)
                    {
                        var off = new Vec2(x, y) * 0.5f;
                        if (off.Length > PitsOut) continue;
                        var here = Boss.Home + off;
                        float far = Vec2.Distance(here, at);
                        if (far >= least || _pits.Any(p => Vec2.Distance(p, here) is float gap && (gap < PitsApart || gap > PitsReach))) continue;
                        (best, least) = (here, far);
                    }
                return best;
            }

            // The nearest pit that is still one.
            int Nearest(Vec2 at)
            {
                int best = -1;
                for (int i = 0; i < _pits.Count; i++)
                    if (i != _taken && i != _spent && (best < 0 || Vec2.Distance(_pits[i], at) < Vec2.Distance(_pits[best], at))) best = i;
                return best;
            }

            public override bool Spares(Hazard hazard, Vec2 at) => _spared.TryGetValue(hazard.Id, out var pits) && pits.Any(p => Vec2.Distance(p, at) <= PitRadius);

            void LaidFinisher(Hazard hazard, BossBeat beat, int run)
            {
                if (Is(beat, "lane"))
                {
                    // Over them just as it falls, and on to where it can turn; the first time it leaves with its leap.
                    var end = Within(hazard.Position + hazard.Direction * 32, 5);
                    (_from, _to, _land) = (Boss.Position, end, hazard.ResolveTick + Ticks(0.1f));
                    _leave = World.Tick + Ticks(0.45f);
                    _aim = hazard.Direction;
                }
                if (Is(beat, "plunge"))
                {
                    (_from, _to, _land, _leave) = (Boss.Position, hazard.Position, hazard.ResolveTick, World.Tick);
                    _aim = Toward(_to);
                }
                if (Is(beat, "quake") || Is(beat, "last"))
                {
                    var pits = _pits.Where((_, i) => i != _taken && i != _spent).ToArray();
                    _spared[hazard.Id] = pits;
                    hazard.SparedOn = BossFloor.Shaded;
                    foreach (var pit in pits) World.AddHazard(Boss, hazard.Cause, HazardShape.Circle, pit, Boss.Facing, PitRadius, 0, 0, hazard.ResolveTick).Safe = true;
                }
            }

            void LandedFinisher(BossBeat beat)
            {
                if (Is(beat, "lift")) _aloft = true;
                if (Is(beat, "plunge")) _aloft = false;
            }

            // What burns in a part that is broken burns less far round.
            (float Size, float Width) ShapedFinisher(BossAttack attack, BossBeat beat, float size, float width)
            {
                bool dim = attack.Id == RedNova && (Is(beat, "tail") && Broken(DragonPart.Tail) || Is(beat, "crown") && Broken(DragonPart.Head)
                    || Is(beat, "wing") && (Broken(DragonPart.LeftWing) || Broken(DragonPart.RightWing)));
                return dim ? (size, width - Dimmed) : (size, width);
            }
        }
    }
}
