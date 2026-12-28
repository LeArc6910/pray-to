using System.Globalization;
using System.Threading;
using UnityEngine;

namespace Game.Client
{
    // Numbers and dates are written the same on every device: a Windows or a phone set to German or French would show
    // "0,5초" and read "1.5" as fifteen (2026-12-28). The words are the game's own (Strings), never the system's.
    static class NumberStyle
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Apply()
        {
            var plain = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentCulture = plain;
            // The threads made after this one (the world's making, the saves' tasks).
            CultureInfo.DefaultThreadCurrentCulture = plain;
        }
    }
}
