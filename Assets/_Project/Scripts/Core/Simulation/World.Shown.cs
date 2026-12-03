using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a class's state looks like on screen and nothing more (World.Shown.cs): sent in the snapshot so the client
    // can draw it, never saved and never read by a rule. Kept apart from the rules so a mark here can never change play.
    public enum ShownKind : byte
    {
        None,
        TimeSlowed,  // a monster slowed by time (Subject)
        Afterimage,  // 잔상 on a player (Subject)
        Foresight,   // 예지 on a player (Subject)
        TimeTrail,   // a rewind or a time leap: At → To
        TimeStop,    // 시간 정지 at At, Radius
        SlowField,   // a slowing field at At, Radius (Subject: its owner)
        HasteField,  // a hastening field at At, Radius (Subject: its owner)
        WardSlots,   // a warden's most wards (Subject, Value)
        Song,        // a bard with a song on (Subject, Value: songs)
        Beat,        // a bard struck on the beat (Subject, At, Value: the beat)
        Asleep,      // a monster sleeping a lullaby (Subject)
        Dodge,       // a monk turned a blow aside (Subject, At)
        Smoke,       // a smoke cloud at At, Radius (Subject: its owner)
        Corpse,      // a corpse at At (Value: its look)
        Soul,        // a soul flying from At to the necromancer Subject (To: where it left from is At)
    }

    public readonly struct ShownState
    {
        public ShownState(ShownKind kind, int serial, int subject, Vec2 at, Vec2 to, float radius, int left, int span, byte value)
        {
            Kind = kind;
            Serial = serial;
            Subject = subject;
            At = at;
            To = to;
            Radius = radius;
            Left = left;
            Span = span;
            Value = value;
        }

        public ShownKind Kind { get; }
        // Brief marks (a trail, a beat, a dodge, a soul) are numbered so the client starts each once; lasting ones are 0.
        public int Serial { get; }
        // The body it belongs to (a player or a monster), or 0.
        public int Subject { get; }
        public Vec2 At { get; }
        public Vec2 To { get; }
        public float Radius { get; }
        // Ticks left and ticks in all (Span is Left for a mark that does not know its start).
        public int Left { get; }
        public int Span { get; }
        public byte Value { get; }

        // Which kinds carry a place, a second place and a radius (the rest hang on their Subject's body).
        public static bool Placed(ShownKind kind) =>
            kind != ShownKind.TimeSlowed && kind != ShownKind.Afterimage && kind != ShownKind.Foresight && kind != ShownKind.WardSlots
            && kind != ShownKind.Song && kind != ShownKind.Asleep;
        public static bool Travels(ShownKind kind) => kind == ShownKind.TimeTrail || kind == ShownKind.Soul;
        public static bool Wide(ShownKind kind) =>
            kind == ShownKind.TimeStop || kind == ShownKind.SlowField || kind == ShownKind.HasteField || kind == ShownKind.Smoke;
    }

    public sealed partial class World
    {
        // Brief marks in flight: added where they happen, dropped once over. Display only.
        readonly List<(ShownState Mark, long Start)> _passing = new List<(ShownState, long)>();
        int _passingSerial;
        const int PassingMost = 64;
        public const float TrailSeconds = 0.6f, BeatSeconds = 0.35f, DodgeShownSeconds = 0.4f, SoulSeconds = 0.7f;

        void Pass(ShownKind kind, int subject, Vec2 at, Vec2 to = default, float radius = 0, int ticks = 0, byte value = 0)
        {
            _passing.RemoveAll(p => Tick - p.Start >= p.Mark.Span);
            if (kind == ShownKind.Dodge && _passing.Any(p => p.Mark.Kind == kind && p.Mark.Subject == subject)) return;
            if (_passing.Count >= PassingMost) _passing.RemoveAt(0);
            _passing.Add((new ShownState(kind, ++_passingSerial, subject, at, to, radius, ticks, Math.Max(1, ticks), value), Tick));
        }

        // Everything worth drawing now. The host picks what each player sees (WorldHost).
        public List<ShownState> Shown()
        {
            var shown = new List<ShownState>();
            foreach (var (mark, start) in _passing)
            {
                int left = mark.Span - (int)(Tick - start);
                if (left > 0) shown.Add(new ShownState(mark.Kind, mark.Serial, mark.Subject, mark.At, mark.To, mark.Radius, left, mark.Span, mark.Value));
            }
            foreach (var slow in _timeSlows) Lasting(shown, ShownKind.TimeSlowed, slow.Key, slow.Value.Ticks);
            foreach (var field in _timeFields)
                shown.Add(new ShownState(field.Haste ? ShownKind.HasteField : ShownKind.SlowField, 0, field.Owner, field.Centre, default, field.Radius,
                    field.Ticks, field.Ticks, 0));
            foreach (var sleep in _lullabies) Lasting(shown, ShownKind.Asleep, sleep.Key, sleep.Value.Ticks);
            foreach (var smoke in _smokes)
                shown.Add(new ShownState(ShownKind.Smoke, 0, smoke.Owner, smoke.Centre, default, smoke.Radius, smoke.Ticks, smoke.Ticks, 0));
            bool necromancers = false;
            foreach (var player in _players)
            {
                if (player.IsDead) continue;
                if (IsNecromancer(player)) necromancers = true;
                var chrono = player.Chrono;
                if (chrono.AfterimageTicks > 0) Lasting(shown, ShownKind.Afterimage, player.Id, chrono.AfterimageTicks);
                if (chrono.ForeseenTicks > 0 && chrono.Foreseen > 0) Lasting(shown, ShownKind.Foresight, player.Id, chrono.ForeseenTicks, (byte)chrono.Foreseen);
                if (IsWarden(player)) Lasting(shown, ShownKind.WardSlots, player.Id, 1, (byte)MostWardsOf(player));
                if (IsBard(player) && player.Bard.Songs.Count > 0) Lasting(shown, ShownKind.Song, player.Id, 1, (byte)player.Bard.Songs.Count);
                if (IsRogue(player) && player.Rogue.StormTicks > 0)
                    shown.Add(new ShownState(ShownKind.Smoke, 0, player.Id, player.Rogue.StormAt, default, player.Rogue.StormRadius,
                        player.Rogue.StormTicks, player.Rogue.StormTicks, 1));
            }
            if (necromancers)
                foreach (var corpse in _corpses)
                    shown.Add(new ShownState(ShownKind.Corpse, 0, 0, corpse.At, default, 0, corpse.Ticks, corpse.Ticks, CorpseLook(corpse.At)));
            return shown;
        }

        static void Lasting(List<ShownState> shown, ShownKind kind, int subject, int ticks, byte value = 0) =>
            shown.Add(new ShownState(kind, 0, subject, default, default, 0, ticks, ticks, value));

        // Which of the bone heaps a corpse is: from where it lies, so it does not change between snapshots.
        static byte CorpseLook(Vec2 at) => (byte)((int)(MathF.Floor(at.X * 4) * 7 + MathF.Floor(at.Y * 4) * 13) & 0x7f);
    }
}
