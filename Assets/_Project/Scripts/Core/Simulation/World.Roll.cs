using System;

namespace Game.Core
{
    // The dodge roll (Docs/Combat.md 구르기, Docs/WorldRework.md 4단계). Every class rolls by the same rules: RollDistance
    // tiles in RollSeconds the way the player is moving (or faces), unhurt by blows for the first DodgeSeconds. Up to
    // MostRolls are kept ready (RollCharges), to be saved for the blows that matter. The owning client moves itself with PlayerMotor.Roll, as it
    // does when walking (World.MovePlayer); the host is told the roll began (World.Roll), gives the unhurt ticks, and
    // takes the faster steps for as long as the roll lasts.
    public sealed partial class World
    {
        public const float RollDistance = 3.2f;
        public const float RollSeconds = 0.3f;
        public const float DodgeSeconds = 0.2f;
        // 사용자 결정, 2027-01-01: three rolls kept at most, one back every two seconds (three at
        // first; two, close to the old roll for the bots, the same day), one after another.
        public const int MostRolls = 3;
        public const float RollChargeSeconds = 2;
        // The least between the beginnings of two rolls: well past the unhurt ticks with the host's slack, so three in a
        // row leave gaps a blow can land in.
        public const float RollGapSeconds = 0.5f;
        public static readonly int RollTicks = Ticks(RollSeconds);
        public static readonly int DodgeTicks = Ticks(DodgeSeconds);
        public static readonly int RollChargeTicks = Ticks(RollChargeSeconds);
        public static readonly int RollGapTicks = Ticks(RollGapSeconds);
        // Tiles a second: the distance spread evenly over the roll's ticks.
        public static readonly float RollSpeed = RollDistance / (RollTicks * TickSeconds);
        // The host hears of a roll a little after the client began it, and its ticks do not line up with the client's:
        // it keeps the player unhurt this many ticks longer, and lets the next roll begin this many ticks early.
        public const int RollSlackTicks = 2;

        // A chill or a web shortens the roll as it slows the walk.
        public static float RollSlow(bool chilled, bool snared) => (chilled ? PlayerChillSpeed : 1) * (snared ? PlayerSnareSpeed : 1);

        // The player begins a roll along direction (the way they face if it is nothing). Returns false, changing
        // nothing, when they are fallen, rolled too recently or have no roll left. It ends the recovery of a basic attack, so a roll comes
        // out at once after a swing; the combo goes on if the next attack is soon enough after.
        public bool Roll(int id, Vec2 direction)
        {
            var player = FindPlayer(id);
            if (player == null || player.IsDead || player.SwallowedBy != 0) return false;
            var charges = player.RollCharges;
            if (!charges.Spend(RollSlackTicks)) return false;
            player.RollCharges = charges;
            if (!direction.IsFinite || direction.LengthSquared < 1e-6f) direction = player.Facing;
            player.RollDirection = direction.Normalized;
            player.RollTicks = RollTicks;
            player.DodgeTicks = DodgeTicks + RollSlackTicks;
            player.Dodged = false;
            player.Rolls++;
            player.AttackCooldown = 0;
            RaiseWard(player, WardTrigger.Roll);
            if (player.Stats.Effects.RollScorch is GearEffect scorch) Scorch(player, scorch, player.Position, player.RollDirection);
            if (player.Stats.Effects.RollSilk is GearEffect silk) LaySilk(player, silk);
            RogueRolled(player);
            ReadRoll(player);
            _events.Add(new SimEvent(SimEventType.Rolled, player.Id, direction: player.RollDirection));
            return true;
        }

        void UpdateRoll(Player player)
        {
            var charges = player.RollCharges;
            charges.Tick();
            // Rolls that come back faster (roll_faster): the part of a tick gained each tick, a whole one at a time.
            player.RollAhead += player.Stats.Effects.RollFaster / 100f;
            if (player.RollAhead >= 1)
            {
                player.RollAhead--;
                charges.Hasten();
            }
            player.RollCharges = charges;
            if (player.RollTicks > 0 && --player.RollTicks == 0)
            {
                player.RolledTo = player.Position;
                player.RolledTick = Tick;
                player.RollHasteTicks = Ticks(player.Stats.Effects.RollHasteSeconds);
                KeepRolledWay(player);
            }
            if (player.DodgeTicks > 0) player.DodgeTicks--;
            UpdateWard(player);
            UpdateGear(player);
        }

        static void EndRoll(Player player)
        {
            player.RollTicks = 0;
            player.DodgeTicks = 0;
        }

        // Whether a blow passes through the player because they are rolling. The first one of a roll is told to the
        // clients (Dodged), so the screen can say so.
        bool Dodges(Player player, int source)
        {
            // An ultimate's guard (World.UseUltimate): every blow passes through, untold.
            if (player.Guarded) return true;
            // The monk's evading stances (World.Monk.cs).
            if (MonkEvades(player, source)) return true;
            // 예지 (World.Chrono.cs).
            if (Foresees(player, source)) return true;
            if (!player.Dodging) return false;
            player.Dodges++;
            if (!player.Dodged)
            {
                _events.Add(new SimEvent(SimEventType.Dodged, source, player.Id));
                MonkRolled(player);
            }
            player.Dodged = true;
            return true;
        }
    }
}
