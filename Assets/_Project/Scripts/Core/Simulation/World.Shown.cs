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
        // The gunner's and the hunter's (World.Gunner.cs, World.Hunter.cs, World.Barriers.cs). Subject: the owner.
        Muzzle,      // a skill's shot leaving the barrel at At toward To (Value: 0 a shot, 1 저격, 2 결정적 한 발)
        Aiming,      // a gunner aiming (Subject, Value: 0 저격, 1 결정적 한 발)
        HotRounds,   // charged rounds left (Subject, Value)
        Cover,       // 엄폐물 from At to To (Value: its health in percent, 128 more for 철판)
        Fence,       // 가시 울타리 from At to To (Value: 1 poisoned)
        Keg,         // 화약통 at At (Value: 1 a small one)
        Snare,       // 올가미 at At
        BearTrap,    // 곰덫 at At (Value: 1 the big one)
        BlastTrap,   // 폭발 덫 at At
        TrapSprung,  // a trap going off at At, Radius (Value: World.TrapKind, 3 몰이's jaws)
        Decoy,       // 미끼 at At (Value: its health in percent)
        HuntingField, // 사냥터 at At, Radius
        DriveHunt,   // 몰이 at At, Radius
        Caught,      // a monster or a boss a trap caught (Subject)
        // The artillerist's (World.Artillery.cs). Subject: the owner, but for Focused.
        Turret,      // a turret at At aiming at To (Value: World.TurretKind, 8 fed, 16 supplied, 32 in the air, 64 its fork's look,
                     // 128 the other fork: with 64 the long barrel, alone burning shells or chilled shot)
        TurretShot,  // a turret at At firing toward To (Value: its kind, 8 fed)
        TurretGone,  // a turret taken down at At (Value: its kind)
        TurretMove,  // a turret flying from At to To (Value: its kind)
        Shell,       // a shell from At down on To, Radius (Value: World.ShellKind)
        AmmoCrate,   // 보급 상자 at At, Radius (Value: 1 폭약 상자)
        Bunker,      // 방호막 at At, Radius (Value: 1 전류, 2 막는 장막)
        FireMission, // 포격 요청 on At, Radius
        Focused,     // whom every turret aims at (Subject; Value: 1 유도 신호탄's mark, 2 무너지는 방어, 4 이어 겨누기)
        // The alchemist's (World.Alchemist.cs). Subject: the owner.
        Flask,       // a bottle from At to To (Value: World.FlaskKind, 6 폭발 시약, 7 응급약, 8 튕기는 약병)
        AcidPool,    // the pools at At, Radius (Value: 1 a small one, 2 boiling, 4 mixing with another)
        HealPool,
        PowerPool,
        HastePool,
        GuardPool,
        GrandPool,
        Mixed,       // two kinds meeting at At, Radius (Value: the first kind * 8 + the second)
        Soaked,      // an ally with pools' boons on them (Subject; Value: a bit for each of power, haste, guard, health)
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
            && kind != ShownKind.Song && kind != ShownKind.Asleep && kind != ShownKind.Aiming && kind != ShownKind.HotRounds && kind != ShownKind.Caught
            && kind != ShownKind.Focused && kind != ShownKind.Soaked;
        public static bool Travels(ShownKind kind) => 
            kind == ShownKind.TimeTrail || kind == ShownKind.Soul || kind == ShownKind.Muzzle || kind == ShownKind.Cover || kind == ShownKind.Fence
            || kind == ShownKind.Turret || kind == ShownKind.TurretShot || kind == ShownKind.TurretMove || kind == ShownKind.Shell || kind == ShownKind.Flask;
        public static bool Wide(ShownKind kind) =>
            kind == ShownKind.TimeStop || kind == ShownKind.SlowField || kind == ShownKind.HasteField || kind == ShownKind.Smoke
            || kind == ShownKind.TrapSprung || kind == ShownKind.HuntingField || kind == ShownKind.DriveHunt
            || kind == ShownKind.Shell || kind == ShownKind.AmmoCrate || kind == ShownKind.Bunker || kind == ShownKind.FireMission
            || kind >= ShownKind.AcidPool && kind <= ShownKind.Mixed;
    }

    public sealed partial class World
    {
        // Brief marks in flight: added where they happen, dropped once over. Display only.
        readonly List<(ShownState Mark, long Start)> _passing = new List<(ShownState, long)>();
        int _passingSerial;
        const int PassingMost = 96;
        public const float TrailSeconds = 0.6f, BeatSeconds = 0.35f, DodgeShownSeconds = 0.4f, SoulSeconds = 0.7f,
            MuzzleSeconds = 0.25f, SprungSeconds = 0.5f, JawsSeconds = 0.8f, TurretGoneSeconds = 0.4f, MixedSeconds = 0.6f;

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
            foreach (int id in _caught.Keys) Lasting(shown, ShownKind.Caught, id, _caught[id].Ticks);
            foreach (var barrier in _barriers)
                shown.Add(new ShownState(barrier.Fence ? ShownKind.Fence : ShownKind.Cover, 0, barrier.Owner, barrier.At, barrier.End, 0, barrier.Ticks, barrier.Span, BarrierLook(barrier)));
            foreach (var keg in _kegs)
                shown.Add(new ShownState(ShownKind.Keg, 0, keg.Owner, keg.At, default, 0, keg.Ticks, keg.Span, (byte)(keg.Small ? 1 : 0)));
            foreach (var trap in _laid)
                shown.Add(new ShownState(trap.Kind == TrapKind.Snare ? ShownKind.Snare : trap.Kind == TrapKind.Bear ? ShownKind.BearTrap : ShownKind.BlastTrap, 0,
                    trap.Owner, trap.At, default, 0, trap.Ticks, trap.Span, (byte)(trap.Reach > StepReach ? 1 : 0)));
            foreach (var decoy in _decoys)
                shown.Add(new ShownState(ShownKind.Decoy, 0, decoy.Owner, decoy.At, default, 0, decoy.Ticks, decoy.Span, (byte)Math.Clamp(decoy.Health / decoy.Full * 100, 0, 100)));
            foreach (var ground in _huntGrounds)
                shown.Add(new ShownState(ground.Drive ? ShownKind.DriveHunt : ShownKind.HuntingField, 0, ground.Owner, ground.At, default, ground.Radius, ground.Ticks, ground.Span, 0));
            foreach (var turret in _turrets)
                shown.Add(new ShownState(ShownKind.Turret, 0, turret.Owner, turret.At, turret.AimAt, 0, turret.Ticks, turret.Span, TurretLook(turret)));
            foreach (var crate in _crates)
                shown.Add(new ShownState(ShownKind.AmmoCrate, 0, crate.Owner, crate.At, default, crate.Radius, crate.Ticks, crate.Span,
                    (byte)(FindPlayer(crate.Owner)?.Forked(crate.Skill, SkillForkRules.BlastCrate) == true ? 1 : 0)));
            foreach (var bunker in _bunkers)
                shown.Add(new ShownState(ShownKind.Bunker, 0, bunker.Owner, bunker.At, default, bunker.Radius, bunker.Ticks, bunker.Span,
                    (byte)(bunker.Stops > 0 ? 2 : FindPlayer(bunker.Owner)?.Forked(bunker.Skill, SkillForkRules.ShockBunker) == true ? 1 : 0)));
            foreach (var mission in _missions)
                shown.Add(new ShownState(ShownKind.FireMission, 0, mission.Owner, mission.At, default, mission.Radius, mission.Span - mission.Age, mission.Span, 0));
            foreach (var pool in _pools)
                shown.Add(new ShownState((ShownKind)((int)ShownKind.AcidPool + (int)pool.Kind), 0, pool.Owner, pool.At, default, pool.Radius, pool.Ticks, Math.Max(pool.Span, pool.Ticks),
                    (byte)((pool.Small ? 1 : 0) | (pool.Boiled ? 2 : 0) | (pool.Mixing ? 4 : 0))));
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
                var gun = player.Gunner;
                if (gun.Aimed != null)
                    shown.Add(new ShownState(ShownKind.Aiming, 0, player.Id, default, default, 0, gun.AimLeft, gun.AimSpan, (byte)(gun.Aimed.Rule == SkillRuleNames.DecisiveShot ? 1 : 0)));
                if (gun.Hot > 0) Lasting(shown, ShownKind.HotRounds, player.Id, 1, (byte)gun.Hot);
                var guns = player.Artillery;
                if (guns.FocusTicks > 0 && guns.FocusId != 0) Lasting(shown, ShownKind.Focused, guns.FocusId, guns.FocusTicks,
                    (byte)(player.Forked(guns.Focus, SkillForkRules.CrackFocus) ? 2 : player.Forked(guns.Focus, SkillForkRules.ChainFocus) ? 4 : 0));
                if (guns.SpotTicks > 0 && guns.SpotId != guns.FocusId) Lasting(shown, ShownKind.Focused, guns.SpotId, guns.SpotTicks, 1);
                byte soaked = SoakLook(player);
                if (soaked != 0) Lasting(shown, ShownKind.Soaked, player.Id, 1, soaked);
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

        byte TurretLook(Turret turret)
        {
            var owner = FindPlayer(turret.Owner);
            bool forked = owner != null && (owner.Forked(turret.Skill, SkillForkRules.LongTurret) || owner.Forked(turret.Skill, SkillForkRules.TwinTurret)
                || owner.Forked(turret.Skill, SkillForkRules.TwinMortar) || owner.Forked(turret.Skill, SkillForkRules.WideScatter));
            // The other of a gun's two: the long barrel (with 64), burning shells, chilled shot (without).
            bool other = owner != null && owner.ForkChoiceOf(turret.Skill) > 0 && (!forked || owner.Forked(turret.Skill, SkillForkRules.LongTurret));
            return (byte)((int)turret.Kind | (turret.Fed ? 8 : 0) | (turret.Supplied ? 16 : 0) | (turret.Air > 0 ? 32 : 0) | (forked ? 64 : 0) | (other ? 128 : 0));
        }

        // Which of the pools' boons an ally has on them now.
        byte SoakLook(Player player)
        {
            int look = _soaks.ContainsKey(player.Id) ? 8 : 0;
            foreach (var grace in player.Graces)
                look |= grace.Key == "flask_power" ? 1 : grace.Key == "flask_haste" ? 2 : grace.Key == "flask_guard" ? 4 : 0;
            return (byte)look;
        }

        byte BarrierLook(Barrier barrier)
        {
            var owner = FindPlayer(barrier.Owner);
            if (barrier.Fence) return (byte)(owner?.Forked(barrier.Skill, SkillForkRules.PoisonFence) == true ? 1 : 0);
            return (byte)(Math.Clamp((int)(barrier.Health / barrier.Full * 100), 0, 100) + (owner?.Forked(barrier.Skill, SkillForkRules.IronCover) == true ? 128 : 0));
        }

        // Which of the bone heaps a corpse is: from where it lies, so it does not change between snapshots.
        static byte CorpseLook(Vec2 at) => (byte)((int)(MathF.Floor(at.X * 4) * 7 + MathF.Floor(at.Y * 4) * 13) & 0x7f);
    }
}
