namespace Game.Core
{
    // The rolls a player has to spend (사용자 결정, 2027-01-01): World.MostRolls at most, one coming back every
    // World.RollChargeSeconds, one after another, and World.RollGapSeconds at the least between the beginnings of two. The
    // host keeps one for each player and the owning client its own, run by the same steps (World.Roll, WorldClient.Step).
    public struct RollCharges
    {
        // Rolls ready, ticks until the next is (0 when all are), and ticks until one may follow the last.
        public int Ready { get; private set; }
        public int Recharge { get; private set; }
        public int Gap { get; private set; }

        public RollCharges(int ready, int recharge, int gap = 0)
        {
            Ready = System.Math.Max(0, System.Math.Min(World.MostRolls, ready));
            Recharge = Ready == World.MostRolls ? 0 : System.Math.Max(1, recharge);
            Gap = System.Math.Max(0, gap);
        }

        public static RollCharges Full => new RollCharges(World.MostRolls, 0);

        // Ticks until the next roll may begin.
        public int Wait => System.Math.Max(Gap, Ready > 0 ? 0 : Recharge);

        // All of it told in ticks of charging, to compare the client's with the host's.
        public int Charged => Ready == World.MostRolls ? World.MostRolls * World.RollChargeTicks : (Ready + 1) * World.RollChargeTicks - Recharge;

        // How full the pip at index is, 0 to 1.
        public float Pip(int index) => index < Ready ? 1 : index > Ready ? 0 : 1 - System.Math.Min(1, Recharge / (float)World.RollChargeTicks);

        public void Tick()
        {
            if (Gap > 0) Gap--;
            Hasten();
        }

        // A tick of charging alone, the wait between two rolls as it was.
        public void Hasten()
        {
            if (Ready >= World.MostRolls || --Recharge > 0) return;
            Ready++;
            Recharge = Ready < World.MostRolls ? World.RollChargeTicks : 0;
        }

        // One roll begins, slack ticks early at the most. One that took the charge still coming owes what was left of it,
        // so rolling early again and again wins nothing.
        public bool Spend(int slack = 0)
        {
            if (Wait > slack) return false;
            if (Ready == 0) Recharge += World.RollChargeTicks;
            else if (Ready-- == World.MostRolls) Recharge = World.RollChargeTicks;
            Gap = World.RollGapTicks;
            return true;
        }
    }
}
