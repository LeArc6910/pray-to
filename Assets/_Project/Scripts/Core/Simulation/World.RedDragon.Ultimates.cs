using System;
using System.Linq;

namespace Game.Core
{
    // The two great blows of the dragon of the red star (EB8, Docs/RedDragon.md 6, Docs/BossUltimate.md).
    //
    // The star's rain: it leaps up and flies across its crater under the falling stars, and only beneath it do none fall.
    // Where it has flown to last is where it comes down: out from under it, back in from what it shakes loose, round it
    // from its tail, and off to the rim from the great star.
    //
    // The red star: it draws the star into itself, and the star goes about in it, from its tail to a wing to its head. The
    // part it is in burns, and only the far side of the body is out of it. Then it curls about it, with room under one
    // wing alone, and it bursts: first where it lies, then everywhere else. It is stopped by cutting open its chest.
    public sealed partial class World
    {
        static partial void RedDragonUltimates(UltimateBook book)
        {
            book.Add(RedDragon, StarRain, new UltimateRule { Last = "last", Anew = new[] { "plunge", "last" }, DownSeconds = 3 });
            book.Add(RedDragon, RedNova, new UltimateRule { Last = "shell", Anew = new[] { "crown", "nest", "core" }, DownSeconds = 5 });
        }

        internal sealed partial class DragonBody
        {
            // How far it flies from one star to the next, how far off the middle, and how far beside it its wing makes room.
            const float Leg = 7, LegOut = 9, NestOut = 4.8f;
            // How much less of the ground a broken part burns, in degrees.
            const float Dimmed = 24;

            // Up in the air until it comes down again, where over the ground it is bound, and which way it went there.
            bool _aloft;
            Vec2 _under, _wentBy;
            // The part the star is in (-1: none), and which of its sides the star came out at (1: its left).
            int _star = -1, _side = 1;

            void BeginsFinisher() => (_aloft, _star) = (false, -1);

            DeviceSpot? FinisherSpot(BossBeat beat, int run, Player target, Vec2 way)
            {
                if (Is(beat, "shade1"))
                {
                    // Somewhere between its target and the middle, so that no one has the whole crater to cross.
                    var to = Boss.Home - target.Position;
                    float turn = (World._random.Next(2) * 2 - 1) * 0.7f;
                    _wentBy = Vec2.FromAngle((to.Length > 1 ? to.Angle : way.Angle) + turn);
                    _under = Near(target.Position + _wentBy * 8, 7);
                    return new DeviceSpot(_under, way);
                }
                if (Is(beat, "shade"))
                {
                    var from = _under;
                    var home = Boss.Home - from;
                    // The last of them over the middle, where the great star is to fall; before it, never straight on.
                    if (run >= beat.Again - 1) _wentBy = home.Length > 0.5f ? home.Normalized : _wentBy;
                    else
                    {
                        float now = _wentBy.Angle;
                        var ways = new[] { -2.5f, -2.2f, -1.9f, -1.6f, 1.6f, 1.9f, 2.2f, 2.5f }.Select(a => Vec2.FromAngle(now + a))
                            .Where(w => (from + w * Leg - Boss.Home).Length is float off && off <= LegOut && (run < beat.Again - 2 || off >= 6)).ToList();
                        _wentBy = ways.Count > 0 ? ways[World._random.Next(ways.Count)] : home.Normalized;
                    }
                    _under = from + _wentBy * (run >= beat.Again - 1 ? Math.Min(Leg, home.Length) : Leg);
                    return new DeviceSpot(_under, _wentBy);
                }
                if (Is(beat, "plunge") || Is(beat, "quake")) return new DeviceSpot(_under, _wentBy);
                if (Is(beat, "swish"))
                {
                    _aim = way * -1;
                    return new DeviceSpot(_under, way);
                }
                if (Is(beat, "tail"))
                {
                    // Its tail lies out past its target, not over them: the nearer way to its head is there to be seen.
                    var off = target.Position - Boss.Home;
                    _side = World._random.Next(2) * 2 - 1;
                    _aim = Vec2.FromAngle((off.Length > 1 ? off.Angle : way.Angle) + MathF.PI + (World._random.Next(2) * 2 - 1) * 0.8f);
                    _star = (int)DragonPart.Tail;
                    return new DeviceSpot(Boss.Home, _aim.Value * -1);
                }
                var ahead = _aim ?? Boss.BodyWay;
                var left = new Vec2(-ahead.Y, ahead.X);
                if (Is(beat, "wing"))
                {
                    _star = (int)(_side > 0 ? DragonPart.LeftWing : DragonPart.RightWing);
                    return new DeviceSpot(Boss.Home, left * _side);
                }
                if (Is(beat, "crown"))
                {
                    _star = (int)DragonPart.Head;
                    return new DeviceSpot(Boss.Home, ahead);
                }
                if (Is(beat, "nest"))
                {
                    _star = (int)DragonPart.Chest;
                    return new DeviceSpot(Boss.Home - left * (_side * NestOut), left * -_side);
                }
                return null;
            }

            Vec2 Near(Vec2 at, float most)
            {
                var off = at - Boss.Home;
                return off.Length > most ? Boss.Home + off.Normalized * most : at;
            }

            void LaidFinisher(Hazard hazard, BossBeat beat)
            {
                if (!Is(beat, "shade") && !Is(beat, "plunge")) return;
                (_from, _to, _land) = (Boss.Position, hazard.Position, hazard.ResolveTick);
                // It leaves with the leap that is still to come.
                _leave = Is(beat, "shade1") ? World.Tick + Ticks(0.35f) : World.Tick;
                if (Is(beat, "shade")) _aim = Toward(_to);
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
                    || Is(beat, "wing") && Broken(_side > 0 ? DragonPart.LeftWing : DragonPart.RightWing))
                    || attack.Id == StarRain && Is(beat, "swish") && Broken(DragonPart.Tail);
                return dim ? (size, width - Dimmed) : (size, width);
            }
        }
    }
}
