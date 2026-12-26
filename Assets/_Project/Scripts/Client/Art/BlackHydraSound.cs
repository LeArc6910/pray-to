using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the black hydra (EB9, Docs/BlackHydra.md). It does not speak: three throats hiss, and water does the
    // rest. Each is made whole here (22050 Hz, mono).
    static partial class SoundArt
    {
        public static float[] HydraHiss() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1500) }, 0.8f);
        public static float[] HydraRoar() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1501) }, 0.8f);
        public static float[] HydraYawn() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1502) }, 0.8f);
        public static float[] HydraHurt() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1503) }, 0.8f);
        public static float[] HydraStep() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1504) }, 0.8f);
        public static float[] HydraBite() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1505) }, 0.8f);
        public static float[] HydraSnap() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1506) }, 0.8f);
        public static float[] HydraJet() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1507) }, 0.8f);
        public static float[] HydraSpew() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1508) }, 0.8f);
        public static float[] HydraRain() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1509) }, 0.8f);
        public static float[] HydraGeyser() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1510) }, 0.8f);
        public static float[] HydraTail() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1511) }, 0.8f);
        public static float[] HydraDive() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1512) }, 0.8f);
        public static float[] HydraSurface() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1513) }, 0.8f);
        public static float[] HydraBraid() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1514) }, 0.8f);
        public static float[] HydraCrack() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1515) }, 0.8f);
        public static float[] HydraQuarrel() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1516) }, 0.8f);
        public static float[] HydraYank() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1517) }, 0.8f);
        public static float[] HydraCut() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1518) }, 0.8f);
        public static float[] HydraRegrow() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1519) }, 0.8f);
        public static float[] HydraPillar() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1520) }, 0.8f);
        public static float[] HydraDrip() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1521) }, 0.8f);
        public static float[] HydraWave() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1522) }, 0.8f);
        public static float[] HydraEbb() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1523) }, 0.8f);
        public static float[] HydraFall() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1524) }, 0.8f);
        public static float[] HydraClear() => Mix(new List<Part> { Noise(0, 0.3f, 0.5f, 0.4f, attack: 0.02f, decay: 1.6f, seed: 1525) }, 0.8f);
    }
}
