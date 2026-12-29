using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // Whether a sound rings like a bell (2026-12-27, the owner: the samurai's cut sounds like a doorbell, not a blade).
    // A bell is one high pitch held: this counts the seconds in which the strongest pitch above 700 Hz holds more than
    // three tenths of all there is to hear and stays where it was a hundredth of a second before. A rush of air never
    // does, and a knock of iron only for a moment (Docs/SoundCredits.md 6차 has the numbers before and after).
    static class SoundRing
    {
        // What a blade, a blow or a shot may ring for.
        public const float Most = 0.13f;

        const int Window = 1024, Step = 256;
        const float Lowest = 700, Share = 0.3f, Same = 0.045f, Quiet = 1e-3f;

        // The sounds that are a blow, by what is in their names.
        static readonly string[] Blows = { "Cut", "Blade", "Slash", "Swing", "Heavy", "Crit", "Clang", "Thrust", "Lash", "Parry", "Sheathe", "Draw" };
        static readonly HashSet<Sound> AlsoBlows = new HashSet<Sound> { Sound.SamuraiClick, Sound.SamuraiSlide, Sound.SamuraiOpen, Sound.GunShot, Sound.CannonFire };

        // Skills that ring because that is what they are: a song, a blessing, a ward, time, a soul's small bell, the
        // bells on a decoy, ears after a flash.
        public static readonly HashSet<string> RingingSkills = new HashSet<string>
        {
            "guardian_oath", "iron_skin", "phoenix_descent", "eagle_eye", "heal", "blessing", "holy_shield",
            "purify", "holy_spring", "holy_nova", "guardian_angel", "great_heal", "resurrection", "heavens_grace",
            "spirits", "life_spring", "spirit_horde", "command", "spirit_legion", "lightning_rod", "ice_armor",
            "frost_spirit", "chill_aura", "soul_drink", "skeleton_mage", "pack_howl", "protect_sign", "raise_barrier",
            "reflect_veil", "resonance", "net_of_heaven", "lullaby", "harmony", "afterimage", "stasis",
            "premonition", "hourglass", "time_stop", "regression", "decoy", "flash_round",
        };

        public static bool IsBlow(Sound sound) => AlsoBlows.Contains(sound) || Blows.Any(sound.ToString().Contains);

        public static float Seconds(float[] samples, int rate)
        {
            var energies = new List<double>();
            var shares = new List<double>();
            var pitches = new List<double>();
            var re = new double[Window];
            var im = new double[Window];
            for (int start = 0; start < Math.Max(1, samples.Length - Window / 2); start += Step)
            {
                for (int i = 0; i < Window; i++)
                {
                    double value = start + i < samples.Length ? samples[start + i] : 0;
                    re[i] = value * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (Window - 1)));
                    im[i] = 0;
                }
                Transform(re, im);
                double all = 0, most = -1;
                int at = 0;
                for (int i = 0; i <= Window / 2; i++)
                {
                    double power = re[i] * re[i] + im[i] * im[i];
                    re[i] = power;
                    all += power;
                    if (i * (double)rate / Window < Lowest || power <= most) continue;
                    most = power;
                    at = i;
                }
                double near = 0;
                for (int i = Math.Max(0, at - 3); i <= Math.Min(Window / 2, at + 3); i++) near += re[i];
                energies.Add(all);
                shares.Add(all > 0 ? near / all : 0);
                pitches.Add(at * (double)rate / Window);
            }
            double loudest = energies.Max(), before = 0;
            int held = 0;
            for (int i = 0; i < energies.Count; i++)
            {
                if (energies[i] < loudest * Quiet || shares[i] <= Share)
                {
                    before = 0;
                    continue;
                }
                if (before > 0 && Math.Abs(pitches[i] / before - 1) < Same) held++;
                before = pitches[i];
            }
            return held * Step / (float)rate;
        }

        // The fast Fourier transform, in place.
        static void Transform(double[] re, double[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i >= j) continue;
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
            for (int length = 2; length <= n; length <<= 1)
            {
                double angle = -2 * Math.PI / length;
                for (int i = 0; i < n; i += length)
                {
                    for (int k = 0; k < length / 2; k++)
                    {
                        double c = Math.Cos(angle * k), s = Math.Sin(angle * k);
                        int a = i + k, b = a + length / 2;
                        double x = re[b] * c - im[b] * s, y = re[b] * s + im[b] * c;
                        re[b] = re[a] - x;
                        im[b] = im[a] - y;
                        re[a] += x;
                        im[a] += y;
                    }
                }
            }
        }
    }
}
