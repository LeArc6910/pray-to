namespace Game.Client
{
    // A stand-in until the hydra's own motion and picture have these; this file goes when they are here.
    struct HydraRiser
    {
        public float Up, Turn, Jaw, Water;
    }

    static class HydraRisers
    {
        public static HydraRiser Riser(this HydraMotion motion, int head) => default;
    }

    static partial class BlackHydraArt
    {
        public const int RiserWidth = 160, RiserHeight = 192, RiserFloor = 40;

        public static PixelImage DrawRiser(int head, float up, float yaw, float jaw, float water, PixelImage into = null) => into ?? new PixelImage(RiserWidth, RiserHeight);
    }
}
