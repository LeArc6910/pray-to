using System;

namespace Game.Client
{
    // How the black hydra moves: one body all the time, three heads each with its own temper. The view tells it of a beat
    // when its mark is shown (Tell), of a neck cut or grown again (Cut, Grow), and of the states that take all of it (Begin).
    sealed class HydraMotion
    {
        public enum Whole { None, Asleep, Enter, Roar, Stun, Regrow, Fall }

        readonly HydraPose _shown = HydraPose.Stand();
        HydraLook _look = HydraLook.Whole;

        public float Clock { get; private set; }
        public Whole Doing { get; private set; }
        // How far through what takes all of it, 0 to 1.
        public float WholeShare { get; private set; }
        public HydraPose Pose => _shown;
        // Throats, stumps and whether it is in the water, for the picture.
        public HydraLook Look => _look;
        // How far off the ground (or, below nought, down in the water) its body is, in tiles.
        public float High { get; private set; }
        // Which foot came down since last asked, as bits.
        public int Stepped { get; private set; }

        public void Begin(Whole whole, float seconds) { Doing = whole; }
        // A mark shown: this blow of its attack lands so many seconds from now, on that spot of its own (ahead, to its left, up).
        public void Tell(string beat, int run, float lands, Bone3 at) { }
        public void Cut(int head) { }
        // Every cut neck grows again, in so many seconds.
        public void Grow(float seconds) { }
        // Heads shut fast for the next wave, and lit, as bits; how angry it is, 0 to 1.
        public void Heads(int shut, int lit, float glow) { }
        public void Step(float seconds, float walked, float turned, float look, bool walking) { Clock += seconds; Stepped = 0; }
    }
}
