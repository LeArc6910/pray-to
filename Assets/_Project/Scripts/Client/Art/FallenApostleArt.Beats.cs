using System;
using System.Collections.Generic;

namespace Game.Client
{
    // One strike of the apostle's on its way, as its mark tells it (WorldView.FallenApostle.Beats.cs).
    sealed class ApostleStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly ApostlePose Aim, Blow;
        // The way it turns for it.
        public readonly Game.Core.Vec2 Way;
        public bool Swung { get; set; }

        public ApostleStroke(int cause, int beat, float shown, float lands, ApostlePose aim, ApostlePose blow, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Aim, Blow, Way) = (cause, beat, shown, lands, aim, blow, way);
    }

    // The apostle on the beats of an attack (Docs/BossRework.md 4.7): a pose for every beat of the sheet, and each
    // strike on its landing however close the beats come. And what goes with the lamp that burns: the shade a feather
    // throws under the judgment, and the glint on a stuck feather's side toward the light.
    static partial class FallenApostleArt
    {
        const float ApostleFollows = 0.2f;

        // What a beat does, by its name (World.FallenApostle.Quills.cs reads the same names).
        public static bool Pins(string beat) => beat.StartsWith("pin") || beat.StartsWith("white") || beat.StartsWith("dark");
        public static bool Returns(string beat) => beat.StartsWith("back") || beat.StartsWith("half");
        public static bool Glares(string beat) => beat.StartsWith("glare");
        public static bool Runs(string beat) => beat.StartsWith("thread") || beat.StartsWith("star");

        public static (ApostlePose Aim, ApostlePose Blow) BlowOfBeat(string attack, string beat)
        {
            // Called back: the free hand thrown out toward the lamp that burns, the same in every attack.
            if (Returns(beat)) return (ApostlePose.SnuffAim, ApostlePose.Snuff);
            // The lamp's light let go: its wings shut before it, and opened on the way it shines.
            if (Glares(beat)) return (ApostlePose.GlareAim, ApostlePose.Glare);
            return (attack, beat) switch
            {
                ("feather_fan", _) => (ApostlePose.FanAim, ApostlePose.Fan),
                ("chase_dash", "pin1") => (ApostlePose.FanAim, ApostlePose.Fan),
                ("chase_dash", "thread") => (ApostlePose.DashAim, ApostlePose.Dash),
                ("chase_dash", "wing") => (ApostlePose.RingAim, ApostlePose.Ring),
                // Its wings shut and its blade laid level at the feather it will follow, from the moment that one stands.
                ("chase_dash", "pin2") => (ApostlePose.DashAim, ApostlePose.White),
                ("chase_dash", _) => (ApostlePose.WhiteAim, ApostlePose.White),
                ("triple_slash", "pin2") => (ApostlePose.SlashBackAim, ApostlePose.SlashBack),
                ("triple_slash", "hop") => (ApostlePose.SlashDownAim, ApostlePose.SlashDown),
                ("triple_slash", _) => (ApostlePose.SlashAim, ApostlePose.Slash),
                ("feather_ring", "white2") => (ApostlePose.WhiteAim, ApostlePose.White),
                ("feather_ring", _) => (ApostlePose.RingAim, ApostlePose.Ring),
                ("lamp_descend", "land1") => (ApostlePose.LeapAim, ApostlePose.LeapLand),
                ("lamp_descend", "slam") => (ApostlePose.SlashDownAim, ApostlePose.SlashDown),
                ("lamp_descend", _) => (ApostlePose.WhiteAim, ApostlePose.White),
                ("wing_guard", "wing") => (ApostlePose.GuardStance, ApostlePose.GuardParry),
                ("wing_guard", _) => (ApostlePose.RainAim, ApostlePose.Rain),
                ("feather_rain", _) => (ApostlePose.RainAim, ApostlePose.Rain),
                ("wing_charge", "star") => (ApostlePose.GlideAim, ApostlePose.Glide),
                ("wing_charge", "gust") => (ApostlePose.RingAim, ApostlePose.Ring),
                ("wing_charge", _) => (ApostlePose.RainAim, ApostlePose.Rain),
                ("snuff_lamp", "dark1") => (ApostlePose.SnuffAim, ApostlePose.Snuff),
                ("snuff_lamp", "fall") => (ApostlePose.SlashDownAim, ApostlePose.SlashDown),
                ("snuff_lamp", _) => (ApostlePose.FanAim, ApostlePose.Fan),
                ("fallen_rain", "left1") => (ApostlePose.SkyGather, ApostlePose.Rain),
                ("fallen_rain", "right1") => (ApostlePose.SkyGather, ApostlePose.Rain),
                ("fallen_rain", _) => (ApostlePose.RainAim, ApostlePose.Rain),
                ("nameless_judgment", "pin") => (ApostlePose.RingAim, ApostlePose.Ring),
                ("nameless_judgment", _) => (ApostlePose.JudgeGather, ApostlePose.Judge),
                _ => PosesOf(attack, out var aim, out var blow) ? (aim, blow) : (ApostlePose.Idle, ApostlePose.Idle),
            };
        }

        public static float SwingOf(ApostlePose blow)
        {
            float swing = 0;
            for (int f = 0; f < StrikeFrame(blow); f++) swing += FrameSeconds(blow, f);
            return swing;
        }

        // The frame of a blow this long after it struck; -1 once it is over, or held at its end.
        static int FollowOf(ApostlePose blow, float since, bool hold)
        {
            int last = FramesOf(blow) - 1;
            for (int f = Math.Max(0, StrikeFrame(blow)); f <= last; f++)
            {
                since -= FrameSeconds(blow, f);
                if (since < 0) return f;
            }
            return hold ? last : -1;
        }

        // Its pose for the strokes in order of landing: it follows one through a moment, winds the next up, and swings so
        // that the strike falls as the mark does. False when there are none, or the last is long over.
        public static bool StrokeFrame(IReadOnlyList<ApostleStroke> strokes, float now, out ApostlePose pose, out int frame, out ApostleStroke stroke)
        {
            ApostleStroke next = null, last = null;
            foreach (var one in strokes)
            {
                if (one.Lands <= now) last = one;
                else if (next == null) next = one;
            }
            pose = ApostlePose.Idle;
            frame = 0;
            stroke = next ?? last;
            if (stroke == null) return false;
            if (next != null && last != null && next.Shown > last.Lands + 0.3f) last = null;
            if (next == null)
            {
                pose = last.Blow;
                frame = FollowOf(last.Blow, now - last.Lands, false);
                return frame >= 0;
            }
            float swing = SwingOf(next.Blow), apart = last == null ? float.MaxValue : next.Lands - last.Lands;
            float quick = Math.Min(swing, apart * 0.5f), left = next.Lands - now;
            if (left <= quick)
            {
                pose = next.Blow;
                float into = swing * (1 - left / Math.Max(0.01f, quick));
                int strike = Math.Max(1, StrikeFrame(next.Blow));
                while (frame < strike - 1 && (into -= FrameSeconds(next.Blow, frame)) >= 0) frame++;
                return true;
            }
            float start = next.Shown;
            if (last != null)
            {
                float follow = Math.Min(ApostleFollows, (apart - quick) * 0.6f);
                if (now < last.Lands + follow)
                {
                    stroke = last;
                    pose = last.Blow;
                    frame = FollowOf(last.Blow, now - last.Lands, true);
                    return true;
                }
                start = last.Lands + follow;
            }
            pose = next.Aim;
            float share = Math.Max(0, Math.Min(1, (now - start) / Math.Max(0.01f, next.Lands - quick - start)));
            // In the middle of a run it does not start from rest again.
            frame = FrameAt(pose, last == null ? share : 0.35f + 0.65f * share);
            return true;
        }

        public const int ShadeLength = 44, ShadeTall = 27;

        // The shade a stuck feather throws under the judgment, lying along +x away from the lamp: a feather's own shape
        // drawn long, dark, with a cool rim that says it is safe ground. grown 0 to 1 as the light climbs.
        public static PixelImage ShadeOf(float grown, int beat)
        {
            var image = new PixelImage(ShadeLength, ShadeTall);
            float m = (ShadeTall - 1) / 2f, end = Math.Max(6, ShadeLength * grown);
            Rgba deep = new Rgba(12, 8, 34, 205), barb = new Rgba(34, 24, 72, 205), rim = beat % 2 == 0 ? new Rgba(126, 232, 222) : new Rgba(196, 255, 246);
            float Wide(float x)
            {
                float u = x / end;
                return u < 0 || u > 1 ? -1 : m * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.12f + 0.84f * u)), 0.42);
            }
            for (int y = 0; y < ShadeTall; y++)
                for (int x = 0; x < ShadeLength; x++)
                {
                    float off = Math.Abs(y - m), wide = Wide(x + 0.5f);
                    if (off > wide) continue;
                    bool edge = off > wide - 1.2f || off > Wide(x - 0.5f) || off > Wide(x + 1.5f);
                    image[x, y] = edge ? ((x + (y < m ? 0 : 3)) % 6 < 4 ? rim : deep) : off < 0.6f || (x + (int)off) % 5 == 0 ? barb : deep;
                }
            return image;
        }

        public const int GlintLength = 17;

        // On the floor beside a stuck feather: a short dart of the lamp's light, the way it would fly. Points right.
        public static PixelImage LampGlint(int step, bool bright)
        {
            var image = new PixelImage(GlintLength, 7);
            Rgba core = bright ? Rgba.White : new Rgba(214, 196, 255, 230), glow = bright ? new Rgba(255, 214, 120) : new Rgba(136, 104, 226, 190), dark = new Rgba(20, 12, 44, 170);
            for (int x = 0; x < GlintLength; x++)
            {
                float u = x / (float)(GlintLength - 1);
                int wide = x > GlintLength - 5 ? (GlintLength - 1 - x) / 2 + 1 : x > 5 ? 1 : 0;
                for (int k = -wide - 1; k <= wide + 1; k++)
                {
                    int y = 3 + k;
                    if (y < 0 || y > 6) continue;
                    if (Math.Abs(k) > wide) { image[x, y] = dark; continue; }
                    if ((x + 9 - step) % 9 < 2 && u < 0.7f) continue;
                    image[x, y] = k == 0 ? core : glow;
                }
            }
            return image;
        }
    }
}
