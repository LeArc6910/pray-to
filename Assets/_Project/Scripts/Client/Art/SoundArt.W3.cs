using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the gunner and the hunter (Docs/ClassW3), and of the ranger's two newer skills. The gunner is iron
    // and powder: a dry crack, the boom behind it, a bolt worked home. The hunter is rope, wood and springs, and makes
    // little noise until the teeth close. Each shot of a skill brings the weapon's own report too (WorldView.Loosed), so
    // what is here is the hand on the weapon and the weight of the skill. SoundArt.Skill comes here before the older kits.
    static partial class SoundArt
    {
        // Powder going off: the crack, the body falling away, and the smoke after it.
        static void Report(List<Part> parts, float start, float weight, float volume, int seed)
        {
            parts.Add(Noise(start, 0.03f + 0.02f * weight, volume, 0.95f, attack: 0.001f, decay: 8, seed: seed));
            parts.Add(Tone(Wave.Sine, start, 0.1f + 0.2f * weight, 210 - 90 * weight, 60 - 20 * weight, volume * 0.8f, attack: 0.001f, decay: 5));
            parts.Add(Noise(start + 0.01f, 0.14f + 0.35f * weight, volume * 0.45f, 0.5f - 0.2f * weight, attack: 0.004f, decay: 4, seed: seed + 1));
        }

        // A piece of iron pushed home: the click, and the little ring of it.
        static void Latch(List<Part> parts, float start, float pitch, float volume, int seed)
        {
            parts.Add(Noise(start, 0.02f, volume, 0.9f, attack: 0.001f, decay: 12, seed: seed));
            parts.Add(Tone(Wave.Triangle, start, 0.045f, pitch, pitch * 0.6f, volume * 0.35f, attack: 0.001f, decay: 12));
            parts.Add(Tone(Wave.Sine, start, 0.05f, 300, 170, volume * 0.35f, attack: 0.001f, decay: 9));
        }

        // Rope or a spring drawn tight, creaking.
        static void Creak(List<Part> parts, float start, float seconds, float from, float to, float volume)
        {
            parts.Add(Tone(Wave.Saw, start, seconds, from, to, volume, attack: 0.02f, decay: 1, vibrato: 0.14f, vibratoRate: 24));
        }

        // Iron jaws closing.
        static void Jaws(List<Part> parts, float start, float volume, int seed)
        {
            parts.Add(Noise(start, 0.04f, volume, 0.85f, attack: 0.001f, decay: 7, seed: seed));
            parts.Add(Tone(Wave.Triangle, start, 0.26f, 940, 860, volume * 0.35f, attack: 0.001f, decay: 6));
            parts.Add(Tone(Wave.Square, start, 0.07f, 420, 200, volume * 0.25f, attack: 0.001f, decay: 7));
            parts.Add(Tone(Wave.Sine, start, 0.13f, 170, 80, volume * 0.6f, attack: 0.001f, decay: 5));
        }

        static float[] W3Skill(string id)
        {
            var parts = new List<Part>();
            float level = 0.7f;
            switch (id)
            {
                // ---- 총사 ----
                case "quick_shot":
                    for (int k = 0; k < 3; k++) Report(parts, k * 0.1f, 0.15f, 0.75f, 1700 + 3 * k);
                    Latch(parts, 0.36f, 1500, 0.25f, 1710);
                    break;
                case "recoil_leap":
                    Report(parts, 0, 0.55f, 0.95f, 1712);
                    Whoosh(parts, 0.04f, 0.26f, 0.4f, 0.65f, 1714);
                    Thump(parts, 0.32f, 130, 0.4f, 1715);
                    level = 0.85f;
                    break;
                case "buckshot":
                    Report(parts, 0, 0.8f, 1, 1716);
                    for (int k = 0; k < 7; k++) parts.Add(Noise(0.03f + 0.016f * k, 0.02f, 0.35f - 0.03f * k, 0.9f, attack: 0.001f, decay: 9, seed: 1718 + k));
                    Latch(parts, 0.36f, 700, 0.4f, 1726);
                    Latch(parts, 0.45f, 900, 0.45f, 1727);
                    level = 0.95f;
                    break;
                case "instant_reload":
                    // The drum let out, six rounds run in, the drum spun and shut.
                    Latch(parts, 0, 620, 0.5f, 1728);
                    for (int k = 0; k < 6; k++) Latch(parts, 0.08f + 0.045f * k, 1100 + 90 * k, 0.35f, 1729 + k);
                    for (int k = 0; k < 7; k++) parts.Add(Noise(0.38f + 0.02f * k, 0.01f, 0.3f, 0.95f, attack: 0.001f, decay: 20, seed: 1736 + k));
                    Latch(parts, 0.54f, 760, 0.8f, 1744);
                    level = 0.65f;
                    break;
                case "cover":
                    // Sacks thrown down one on another, and the iron on top of them.
                    for (int k = 0; k < 3; k++)
                    {
                        Thump(parts, 0.11f * k, 105 + 12 * k, 0.75f, 1745 + k);
                        parts.Add(Noise(0.11f * k, 0.12f, 0.35f, 0.35f, attack: 0.004f, decay: 5, seed: 1748 + k));
                    }
                    Latch(parts, 0.36f, 540, 0.5f, 1752);
                    level = 0.8f;
                    break;
                case "snipe":
                    // The breath, and the bolt. The shot itself is Sound.LongShot, when it goes.
                    Latch(parts, 0, 820, 0.5f, 1753);
                    Latch(parts, 0.09f, 640, 0.65f, 1754);
                    parts.Add(Noise(0.14f, 0.42f, 0.14f, 0.3f, attack: 0.15f, decay: 2, seed: 1755));
                    parts.Add(Tone(Wave.Sine, 0.16f, 0.44f, 260, 560, 0.2f, attack: 0.3f, decay: 1));
                    level = 0.55f;
                    break;
                case "flash_round":
                    // A hollow thud out of the barrel, the flare bursting, and the ringing in the ears.
                    Report(parts, 0, 0.35f, 0.6f, 1756);
                    parts.Add(Noise(0.16f, 0.28f, 0.75f, 0.98f, attack: 0.001f, decay: 5, seed: 1758));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.6f, 3100, 3050, 0.16f, attack: 0.01f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.5f, 4650, 4600, 0.07f, attack: 0.01f, decay: 3));
                    level = 0.8f;
                    break;
                case "powder_keg":
                    // The keg rolled out and set down, and the fuse caught.
                    for (int k = 0; k < 3; k++) Thump(parts, 0.07f * k, 190 - 15 * k, 0.45f, 1760 + k);
                    Thump(parts, 0.24f, 120, 0.8f, 1763);
                    parts.Add(Noise(0.3f, 0.55f, 0.3f, 0.9f, attack: 0.05f, decay: 1.5f, seed: 1764));
                    for (int k = 0; k < 5; k++) parts.Add(Noise(0.34f + 0.09f * k, 0.015f, 0.4f, 0.98f, attack: 0.001f, decay: 14, seed: 1765 + k));
                    level = 0.75f;
                    break;
                case "gun_instinct":
                    // The hammer drawn back, slow.
                    Creak(parts, 0, 0.12f, 180, 260, 0.2f);
                    Latch(parts, 0.13f, 700, 0.6f, 1768);
                    Latch(parts, 0.2f, 900, 0.5f, 1769);
                    level = 0.55f;
                    break;
                case "rapid_stance":
                    // Two boots set, the belt pulled through, the breech slapped shut.
                    Thump(parts, 0, 110, 0.7f, 1770);
                    Thump(parts, 0.1f, 125, 0.7f, 1771);
                    for (int k = 0; k < 6; k++) Latch(parts, 0.18f + 0.032f * k, 880, 0.3f, 1772 + k);
                    Latch(parts, 0.42f, 520, 0.85f, 1778);
                    level = 0.7f;
                    break;
                case "ricochet":
                    // The shot, and the round singing off one thing after another, higher each time.
                    Report(parts, 0, 0.3f, 0.8f, 1779);
                    for (int k = 0; k < 3; k++)
                    {
                        parts.Add(Noise(0.12f + 0.13f * k, 0.015f, 0.5f - 0.1f * k, 0.95f, attack: 0.001f, decay: 14, seed: 1781 + k));
                        parts.Add(Tone(Wave.Triangle, 0.12f + 0.13f * k, 0.1f, 2300 + 350 * k, 900 + 200 * k, 0.32f - 0.06f * k, attack: 0.001f, decay: 7));
                    }
                    level = 0.8f;
                    break;
                case "barrage":
                    // The barrels run out and cocked together, and the first of them speaking.
                    for (int k = 0; k < 4; k++) Latch(parts, 0.03f * k, 520 + 60 * k, 0.6f, 1785 + k);
                    for (int k = 0; k < 8; k++) Report(parts, 0.18f + 0.075f * k, 0.3f, 0.6f + 0.03f * k, 1790 + 3 * k);
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.8f, 78, 42, 0.6f, attack: 0.02f, decay: 2));
                    level = 1;
                    break;
                case "decisive_shot":
                    // One round, run home slowly. Then nothing but the charge rising: the shot is Sound.LongShot.
                    Latch(parts, 0, 980, 0.6f, 1815);
                    parts.Add(Noise(0.06f, 0.16f, 0.3f, 0.7f, attack: 0.02f, decay: 2, seed: 1816));
                    Latch(parts, 0.24f, 480, 1, 1817);
                    parts.Add(Tone(Wave.Sine, 0.3f, 1.1f, 110, 440, 0.4f, attack: 0.8f, decay: 0.6f));
                    parts.Add(Tone(Wave.Triangle, 0.3f, 1.1f, 220, 1320, 0.14f, attack: 0.9f, decay: 0.6f));
                    foreach (float at in new[] { 0.5f, 0.86f, 1.16f }) parts.Add(Tone(Wave.Sine, at, 0.14f, 105, 62, 0.75f, attack: 0.004f, decay: 5));
                    level = 0.85f;
                    break;

                // ---- 사냥꾼 ----
                case "snare":
                    // A coil of rope laid out and the knot drawn.
                    parts.Add(Noise(0, 0.2f, 0.35f, 0.45f, attack: 0.04f, decay: 3, seed: 1830));
                    Creak(parts, 0.12f, 0.16f, 150, 260, 0.3f);
                    Thump(parts, 0.27f, 170, 0.4f, 1831);
                    break;
                case "bear_trap":
                    // The springs trodden down a tooth at a time, and the pan caught.
                    for (int k = 0; k < 4; k++) Latch(parts, 0.055f * k, 380 + 40 * k, 0.45f + 0.06f * k, 1832 + k);
                    Creak(parts, 0, 0.24f, 110, 230, 0.3f);
                    Latch(parts, 0.28f, 760, 0.8f, 1837);
                    Thump(parts, 0.28f, 120, 0.6f, 1838);
                    level = 0.75f;
                    break;
                case "hunters_shot":
                    Twang(parts, 0, 0.8f, 1840);
                    parts.Add(Tone(Wave.Triangle, 0, 0.09f, 560, 210, 0.5f, attack: 0.002f, decay: 6));
                    Whoosh(parts, 0.03f, 0.18f, 0.4f, 0.8f, 1841);
                    break;
                case "net_throw":
                    // The net opening in the air and the weights coming down round it.
                    Whoosh(parts, 0, 0.32f, 0.5f, 0.5f, 1842);
                    for (int k = 0; k < 4; k++) parts.Add(Noise(0.04f + 0.05f * k, 0.05f, 0.25f, 0.6f, attack: 0.01f, decay: 5, seed: 1843 + k));
                    for (int k = 0; k < 4; k++) Thump(parts, 0.34f + 0.03f * k, 210 - 18 * k, 0.4f, 1847 + k);
                    break;
                case "thorn_fence":
                    // Stakes driven along a line.
                    for (int k = 0; k < 5; k++)
                    {
                        Thump(parts, 0.075f * k, 155 + 12 * k, 0.65f, 1852 + k);
                        parts.Add(Tone(Wave.Triangle, 0.075f * k, 0.06f, 520 + 40 * k, 360, 0.35f, attack: 0.001f, decay: 9));
                    }
                    parts.Add(Noise(0.3f, 0.3f, 0.3f, 0.7f, attack: 0.05f, decay: 3, seed: 1858));
                    level = 0.8f;
                    break;
                case "decoy":
                    // The post knocked in, and the bells on its arms shaking.
                    Thump(parts, 0, 140, 0.7f, 1859);
                    for (int k = 0; k < 6; k++) Bell(parts, 0.1f + 0.07f * k, 0.18f, k % 2 == 0 ? 1960 : 2340, 0.24f);
                    parts.Add(Noise(0.05f, 0.25f, 0.25f, 0.5f, attack: 0.02f, decay: 4, seed: 1860));
                    break;
                case "hunter_roll":
                    Whoosh(parts, 0, 0.24f, 0.4f, 0.45f, 1861);
                    Thump(parts, 0.08f, 120, 0.45f, 1862);
                    parts.Add(Noise(0.1f, 0.14f, 0.3f, 0.35f, attack: 0.01f, decay: 5, seed: 1863));
                    Latch(parts, 0.24f, 820, 0.55f, 1864);
                    break;
                case "blast_trap":
                    // The plate bedded down, the pin drawn, and the thing live.
                    Thump(parts, 0, 115, 0.75f, 1865);
                    parts.Add(Noise(0.05f, 0.14f, 0.35f, 0.4f, attack: 0.01f, decay: 4, seed: 1866));
                    Latch(parts, 0.2f, 1250, 0.55f, 1867);
                    for (int k = 0; k < 2; k++) parts.Add(Tone(Wave.Square, 0.31f + 0.09f * k, 0.035f, 1050, 1050, 0.18f, attack: 0.002f, decay: 3));
                    level = 0.75f;
                    break;
                case "trapper":
                    // Iron and rope knocking together in the bag.
                    for (int k = 0; k < 4; k++) Latch(parts, 0.06f * k, 520 + 110 * ((k * 3) % 4), 0.45f, 1955 + k);
                    parts.Add(Noise(0, 0.26f, 0.3f, 0.4f, attack: 0.04f, decay: 3, seed: 1959));
                    level = 0.55f;
                    break;
                case "hunting_instinct":
                    // A low growl in the chest, and two beats of the heart.
                    parts.Add(Tone(Wave.Saw, 0, 0.55f, 78, 112, 0.4f, attack: 0.12f, decay: 1.5f, vibrato: 0.12f, vibratoRate: 28));
                    parts.Add(Noise(0.02f, 0.5f, 0.2f, 0.3f, attack: 0.15f, decay: 2, seed: 1868));
                    foreach (float at in new[] { 0.3f, 0.44f }) parts.Add(Tone(Wave.Sine, at, 0.14f, 125, 66, 0.8f, attack: 0.004f, decay: 5));
                    break;
                case "trap_volley":
                    // Three of them out of the bag, one arm, and each one landing set.
                    Whoosh(parts, 0, 0.24f, 0.5f, 0.6f, 1870);
                    for (int k = 0; k < 3; k++)
                    {
                        Thump(parts, 0.2f + 0.08f * k, 150 + 15 * k, 0.6f, 1871 + k);
                        Latch(parts, 0.22f + 0.08f * k, 700 + 130 * k, 0.6f, 1875 + k);
                    }
                    level = 0.8f;
                    break;
                case "hunting_field":
                    // A horn over the wood, and jaw after jaw opening in the ground.
                    parts.Add(Tone(Wave.Saw, 0, 0.75f, 147, 196, 0.28f, attack: 0.09f, decay: 1.2f, vibrato: 0.015f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Triangle, 0, 0.75f, 294, 392, 0.4f, attack: 0.09f, decay: 1.2f, vibrato: 0.015f, vibratoRate: 6));
                    for (int k = 0; k < 7; k++) Latch(parts, 0.42f + 0.055f * k, 430 + 70 * ((k * 3) % 5), 0.6f, 1880 + k);
                    Thump(parts, 0.42f, 70, 1, 1888);
                    level = 0.95f;
                    break;
                case "drive_hunt":
                    // The horn twice, the ground running with feet, and the great jaws at the end of it.
                    for (int k = 0; k < 2; k++)
                    {
                        parts.Add(Tone(Wave.Saw, 0.24f * k, 0.22f, 196, 196 + 98 * k, 0.26f, attack: 0.03f, decay: 1.5f));
                        parts.Add(Tone(Wave.Triangle, 0.24f * k, 0.22f, 392, 392 + 196 * k, 0.36f, attack: 0.03f, decay: 1.5f));
                    }
                    for (int k = 0; k < 14; k++) Thump(parts, 0.36f + 0.07f * k, 82 + 16 * ((k * 5) % 4), 0.3f + 0.03f * k, 1890 + k);
                    Creak(parts, 0.7f, 0.62f, 60, 150, 0.35f);
                    Jaws(parts, 1.36f, 1, 1906);
                    level = 1;
                    break;

                // ---- 궁수: the two in the place of the trap and the still stance ----
                case "chase_arrows":
                    // Five strings let go in a hurry, and the arrows bending round after their mark.
                    for (int k = 0; k < 5; k++) Twang(parts, 0.045f * k, 0.5f, 1910 + k);
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.42f, 330, 640, 0.2f, attack: 0.1f, decay: 2, vibrato: 0.06f, vibratoRate: 12));
                    Whoosh(parts, 0.1f, 0.4f, 0.45f, 0.75f, 1916);
                    break;
                case "running_shot":
                    // Quick feet, the wind getting up under them, and a string half drawn.
                    for (int k = 0; k < 4; k++) parts.Add(Noise(0.075f * k, 0.035f, 0.42f, 0.35f, attack: 0.002f, decay: 8, seed: 1920 + k));
                    Whoosh(parts, 0.06f, 0.46f, 0.45f, 0.65f, 1925);
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.4f, 440, 880, 0.18f, attack: 0.15f, decay: 2));
                    Creak(parts, 0.26f, 0.2f, 150, 240, 0.22f);
                    level = 0.6f;
                    break;
                default:
                    return null;
            }
            return Mix(parts, level);
        }
    }
}
