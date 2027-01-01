using System;
using Game.Core;

namespace Game.Client
{
    // ---- A boss worn out by its own finisher (BossState.Groggy, World.Boss.cs, Docs/BossPace.md): which of its pictures is seen
    // when. It goes down into the pose it is spent in, hangs there fighting for breath (slower and deeper than when it is
    // stunned, and never the same as its rest), and by the last half second it is getting up again, so that the end of it is
    // seen coming. WorldView and the preview (--only tired) both ask here. ----
    static class BossTired
    {
        // One whole breath, in and out, and how long it takes to get up again.
        public const float Breath = 1.3f, GetsUp = 0.55f;

        // So far into it and how long it lasts in all; lay: it was down already (stunned out of its finisher), so it does not
        // go down again.
        public readonly struct At
        {
            public readonly float Since, Whole;
            public readonly bool Lay;

            public At(float since, float whole, bool lay = false) => (Since, Whole, Lay) = (since, MathF.Max(0.1f, whole), lay);

            // How far up it is again: under nothing while it is down.
            public float Up(float takes) => (Since - (Whole - takes)) / takes;
        }

        // Down through the first `fall` frames, over and over through the `breath` frames after them, and back up through the
        // ones it came down by.
        static int Down(At at, int fall, float fallSeconds, int breath, float takes = GetsUp, float oneBreath = Breath)
        {
            float up = at.Up(takes), since = at.Since;
            if (up >= 0) return Math.Clamp(fall - 1 - (int)(up * fall), 0, fall - 1);
            float falls = at.Lay ? 0 : fall * fallSeconds;
            return since < falls ? (int)(since / fallSeconds) : fall + (int)((since - falls) / oneBreath * breath) % breath;
        }

        // Up through frames of its own for it.
        static int Rises(float up, int frames) => Math.Clamp((int)(up * frames), 0, frames - 1);

        // Slumped where it stands, the core bare and dim, its arms hanging; then the core takes again.
        public static (WardenPose, int) Warden(At at)
        {
            const float rises = 0.7f;
            if (at.Up(rises) is float up && up >= 0) return (WardenPose.Revive, Rises(up, WardenArt.ReviveFrames));
            return (WardenPose.Stun, WardenArt.StunHit + (int)(at.Since / (2 * Breath) * WardenArt.StunLoop) % WardenArt.StunLoop);
        }

        public static (CrystalQueenPose, int) CrystalQueen(At at)
        {
            if (at.Up(GetsUp) is float up && up >= 0) return (CrystalQueenPose.Rise, Rises(up, CrystalQueenArt.FramesOf(CrystalQueenPose.Rise)));
            return (CrystalQueenPose.Broken, Down(at, CrystalQueenArt.BrokenFall, 0.055f, CrystalQueenArt.FramesOf(CrystalQueenPose.Broken) - CrystalQueenArt.BrokenFall));
        }

        public static (LavaTitanPose, int) LavaTitan(At at)
        {
            if (at.Up(LavaTitanArt.RiseSeconds) is float up && up >= 0) return (LavaTitanPose.Rise, Rises(up, LavaTitanArt.RiseFrames));
            return (LavaTitanPose.Broken, Down(at, LavaTitanArt.BrokenFall, 0.05f, LavaTitanArt.FramesOf(LavaTitanPose.Broken) - LavaTitanArt.BrokenFall));
        }

        public static (VoidLordPose, int) VoidLord(At at)
        {
            const int down = VoidLordArt.BrokenFall + VoidLordArt.BrokenBreath;
            if (at.Up(VoidLordArt.BrokenRise * VoidLordArt.RiseSeconds) is float up && up >= 0) return (VoidLordPose.Broken, down + Rises(up, VoidLordArt.BrokenRise));
            return (VoidLordPose.Broken, Down(at, VoidLordArt.BrokenFall, VoidLordArt.BrokenSeconds, VoidLordArt.BrokenBreath));
        }

        // The chin, the neck, then the head back up, by frames of its own.
        public static (SerpentPose, int) Serpent(At at)
        {
            if (at.Up(SerpentArt.RiseSeconds) is float up && up >= 0) return (SerpentPose.Broken, SerpentArt.BrokenFall + SerpentArt.BrokenBreath + Rises(up, SerpentArt.BrokenRise));
            return (SerpentPose.Broken, Down(at, SerpentArt.BrokenFall, SerpentArt.BrokenSeconds, SerpentArt.BrokenBreath, oneBreath: 1.6f));
        }

        public static (AntlionPose, int) Antlion(At at)
        {
            if (at.Up(AntlionArt.RiseSeconds) is float up && up >= 0) return (AntlionPose.Broken, AntlionArt.BrokenFall + AntlionArt.BrokenHold + Rises(up, AntlionArt.BrokenRise));
            return (AntlionPose.Broken, Down(at, AntlionArt.BrokenFall, AntlionArt.BrokenSeconds, AntlionArt.BrokenHold));
        }

        public static (GeneralPose, int) General(At at)
        {
            if (at.Up(GeneralArt.RiseSeconds) is float up && up >= 0) return (GeneralPose.Broken, GeneralArt.BrokenFall + GeneralArt.BrokenHold + Rises(up, GeneralArt.BrokenRise));
            return (GeneralPose.Broken, Down(at, GeneralArt.BrokenFall, 0.055f, GeneralArt.BrokenHold));
        }

        public static (CrownWraithPose, int) CrownWraith(At at)
        {
            float up = at.Up(GetsUp), falls = at.Lay ? 0 : CrownWraithArt.SinkFrames * CrownWraithArt.SinkSeconds;
            if (up >= 0) return (CrownWraithPose.Wake, Rises(up, CrownWraithArt.WakeFrames));
            return at.Since < falls ? (CrownWraithPose.Sink, (int)(at.Since / CrownWraithArt.SinkSeconds))
                : (CrownWraithPose.Stun, (int)((at.Since - falls) / Breath * CrownWraithArt.FramesOf(CrownWraithPose.Stun)) % CrownWraithArt.FramesOf(CrownWraithPose.Stun));
        }

        public static (VeinPose, int) VeinEater(At at)
        {
            if (at.Up(VeinEaterArt.RiseSeconds) is float up && up >= 0) return (VeinPose.Broken, VeinEaterArt.BrokenFall + VeinEaterArt.BrokenHold + Rises(up, VeinEaterArt.BrokenRise));
            return (VeinPose.Broken, Down(at, VeinEaterArt.BrokenFall, VeinEaterArt.BrokenSeconds, VeinEaterArt.BrokenHold));
        }

        public static (SamuraiPose, int) ShrineSamurai(At at)
        {
            if (at.Up(SamuraiArt.RiseSeconds) is float up && up >= 0) return (SamuraiPose.Broken, SamuraiArt.BrokenFall + SamuraiArt.BrokenHold + Rises(up, SamuraiArt.BrokenRise));
            return (SamuraiPose.Broken, Down(at, SamuraiArt.BrokenFall, SamuraiArt.FrameSeconds(SamuraiPose.Broken, 0), SamuraiArt.BrokenHold));
        }

        public static (KnightPose, int) BlackKnight(At at) =>
            KnightArt.WornAt(at.Since, at.Up(KnightArt.RiseFrames * KnightArt.RiseSeconds), at.Lay);

        // Her feet under her again by frames of her own.
        public static (SpiderPose, int) SilkMother(At at)
        {
            const int lies = SpiderArt.BrokenDown + SpiderArt.BrokenLies;
            if (at.Up(GetsUp) is float up && up >= 0) return (SpiderPose.Broken, lies + Rises(up, SpiderArt.FramesOf(SpiderPose.Broken) - lies));
            return (SpiderPose.Broken, Down(at, SpiderArt.BrokenDown, 0.045f, SpiderArt.BrokenLies));
        }

        public static (GateTwinsPose, int) GateTwins(At at)
        {
            const int down = GateTwinsArt.BrokenFall + GateTwinsArt.BrokenBreath;
            if (at.Up(GateTwinsArt.BrokenRise * GateTwinsArt.BrokenRiseSeconds) is float up && up >= 0) return (GateTwinsPose.Broken, down + Rises(up, GateTwinsArt.BrokenRise));
            return (GateTwinsPose.Broken, Down(at, GateTwinsArt.BrokenFall, 0.06f, GateTwinsArt.BrokenBreath));
        }

        public static (ColossusPose, int) RoyalColossus(At at) =>
            (ColossusPose.Broken, Down(at, ColossusArt.BrokenFall, ColossusArt.FrameSeconds(ColossusPose.Broken), ColossusArt.FramesOf(ColossusPose.Broken) - ColossusArt.BrokenFall, 0.7f));

        // Over his sword.
        public static (KylePose, int) HeroKyle(At at) => (KylePose.Spent, (int)(at.Since / Breath * HeroKyleArt.FramesOf(KylePose.Spent)) % HeroKyleArt.FramesOf(KylePose.Spent));

        public static (MarshalPose, int) PlagueMarshal(At at) => (MarshalPose.Stun, (int)(at.Since / Breath * PlagueMarshalArt.FramesOf(MarshalPose.Stun)) % PlagueMarshalArt.FramesOf(MarshalPose.Stun));

        public static (ApostlePose, int) FallenApostle(At at) => (ApostlePose.Spent, (int)(at.Since / 1.6f * FallenApostleArt.SpentFrames) % FallenApostleArt.SpentFrames);

        public static (DemonKingPose, int) OldDemonKing(At at) =>
            (DemonKingPose.Broken, Down(at, OldDemonKingArt.BrokenFall, OldDemonKingArt.BrokenSeconds, OldDemonKingArt.FramesOf(DemonKingPose.Broken) - OldDemonKingArt.BrokenFall, 0.7f));
    }
}
