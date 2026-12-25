using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The crown wraith's two finishers (Docs/BossUltimate.md).
    //
    // procession: the court dances a waltz round the middle of the hall, one long step and two short, three pairs a third
    // of the way round from each other, and sweeps all of the floor at every step of it: the middle (core), the outside
    // (rim) and everything round between (waltz). Only the pair the crown sits on does not strike, and who dances round
    // with that one is spared. After a bar the crown goes over to the next pair, the others run at whoever comes after it
    // (cut), and the next bar goes round the other way, with less room beside them.
    //
    // storm_brand: a brand falls on a head, then the next, and a dancer comes to stand in each. The storm runs back from
    // the last to the first (back), and the second time at once on again to the last (fore), where the crown hangs; from
    // there it takes the whole hall but its own eye, which opens on the far side of the middle from it (eye).
    public sealed partial class World
    {
        const string Procession = "procession", StormBrand = "storm_brand";
        public const float ProcessionBrokenSeconds = 3, StormBrokenSeconds = 5;
        // How far out from the middle the pairs dance in the procession, and the storm's eye opens.
        public const float WaltzOut = 5, EyeOut = 3;

        static partial void CrownWraithUltimates(UltimateBook book)
        {
            book.Add("crown_wraith", Procession, new UltimateRule { Last = "waltz8", Anew = new[] { "waltz4", "waltz7" }, DownSeconds = ProcessionBrokenSeconds });
            book.Add("crown_wraith", StormBrand, new UltimateRule { Last = "eye2", Anew = new[] { "brand4", "eye2" }, DownSeconds = StormBrokenSeconds });
        }

        internal sealed partial class WanderingCrown
        {
            // How far round from their prey the crown sits down first, how far the court goes round at a short step, and how
            // far the partners are from each other in it.
            const float FirstTurn = 60, LongTurn = 62, WaltzTurn = 34, WaltzApart = 1.9f;
            // How far past its prey one cutting in runs, and how far past two brands the storm.
            const float CutReach = 26, LinkPast = 12;
            // The way from the middle to the first pair (radians), and which of them the crown sits on.
            float _wheel;
            int _seat;
            // When they take the step told of last (-1 once they have), and whether it is the long one.
            long _treads = -1;
            bool _long;

            float SeatWay => _wheel + _seat * 2 * MathF.PI / _pairs.Count;

            // Null when it is none of theirs.
            IReadOnlyList<DeviceSpot> UltimateSpots(string name, int step, Player target, Vec2 facing)
            {
                switch (name)
                {
                    case "waltz":
                    {
                        int bar = step / 3;
                        // A bar one way, a bar the other.
                        float round = (bar % 2 == 0 ? _side : -_side) * MathF.PI / 180;
                        if (step == 0) _wheel = Way(Boss.Home, target.Position, facing).Angle + FirstTurn * round;
                        else _wheel += (step % 3 == 0 ? LongTurn : WaltzTurn) * round;
                        // On to the pair the new bar brings nearer.
                        if (step > 0 && step % 3 == 0) _seat = (_seat + (round > 0 ? _pairs.Count - 1 : 1)) % _pairs.Count;
                        // They are where they strike from when it comes down: a step told of early is taken once the one
                        // before it is over.
                        _treads = World.Tick;
                        foreach (var hazard in World._hazards)
                            if (hazard.Source == Boss.Id && hazard.Beat != 0 && step % 3 != 0) _treads = Math.Max(_treads, hazard.ResolveTick);
                        _long = step % 3 == 0;
                        TakeStep();
                        return new[] { new DeviceSpot(Boss.Home, Vec2.FromAngle(SeatWay) * -1) };
                    }

                    // One of a pair the crown is not on, then one of the other.
                    case "cut":
                    {
                        int i = (_seat + 1 + step % 2) % _pairs.Count * 2 + step / 2 % 2;
                        var from = _dancers[i].Prop.Position;
                        SendDancer(i, from);
                        return new[] { new DeviceSpot(from, Way(from, target.Position, facing), CutReach) };
                    }

                    case "brand":
                    {
                        // Set down on the wall's side of them, so that the way out is to the middle and no pillar stands in it.
                        var head = Next(target, step).Position;
                        var at = Keep(head + Turned(Way(Boss.Home, head, facing), (step % 3 - 1) * 50 * _side) * SetDown);
                        // It goes out to whoever stands in the doorway; the crown and the court do not.
                        if (!Boss.Arena.Holds(head, 0)) at = head;
                        Send(Keep(at), step % 3 == 0);
                        SendDancer(_marks.Count, at);
                        _marks.Add(at);
                        return new[] { new DeviceSpot(at, facing) };
                    }

                    case "back":
                        return Link(_marks.Count - 1 - step, _marks.Count - 2 - step, facing);
                    case "fore":
                        return Link(step, step + 1, facing);

                    case "eye":
                    {
                        if (_marks.Count == 0) return Array.Empty<DeviceSpot>();
                        var last = _marks[_marks.Count - 1];
                        Send(Keep(last), true);
                        _center = Keep(Boss.Home + Way(last, Boss.Home, facing * -1) * EyeOut);
                        return new[] { new DeviceSpot(_center, Way(_center, last, facing)) };
                    }
                }
                return null;
            }

            void TakeStep()
            {
                if (_treads < 0 || World.Tick < _treads) return;
                _treads = -1;
                for (int i = 0; i < _dancers.Count; i++)
                {
                    var outward = Vec2.FromAngle(_wheel + i / 2 * 2 * MathF.PI / _pairs.Count);
                    SendDancer(i, Boss.Home + outward * WaltzOut + Aside(outward) * (i % 2 == 0 ? WaltzApart : -WaltzApart));
                }
                Send(Boss.Home + Vec2.FromAngle(SeatWay) * WaltzOut, _long);
            }

            IReadOnlyList<DeviceSpot> Link(int a, int b, Vec2 facing)
            {
                if (Math.Min(a, b) < 0 || Math.Max(a, b) >= _marks.Count) return Array.Empty<DeviceSpot>();
                var (from, to) = (_marks[a], _marks[b]);
                var way = Way(from, to, Turned(facing, 90));
                Send(Keep(to), false);
                return new[] { new DeviceSpot(from - way * LinkPast, way, Vec2.Distance(from, to) + LinkPast * 2) };
            }
        }
    }
}
