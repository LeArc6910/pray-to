using System.Collections.Generic;

namespace Game.Client
{
    // One stroke of his on its way: when it lands, and the blow it is. An attack of beats is a run of them.
    sealed class KyleStroke
    {
        public readonly int Cause, Beat;
        // When its mark showed, and when it lands (seconds, the view's clock).
        public readonly float Shown, Lands;
        public readonly KylePose Blow;
        // Which of the strokes in the blow's own picture it is (the last day's seven are one).
        public readonly int Which;
        // The way he turns for it.
        public readonly Game.Core.Vec2 Way;
        public bool Swung { get; set; }

        public KyleStroke(int cause, int beat, float shown, float lands, KylePose blow, int which, Game.Core.Vec2 way) =>
            (Cause, Beat, Shown, Lands, Blow, Which, Way) = (cause, beat, shown, lands, blow, which, way);
    }

    // His body on the beats of an attack (Docs/BossRework.md 4.3): whatever the beats are and however close they come,
    // each strike falls on its landing. After one he follows through a moment, winds the next up, and swings into it;
    // the echoes' chains go from one boss's blow to another's.
    static partial class HeroKyleArt
    {
        // How long he follows a stroke through before he winds up the next.
        const float FollowThrough = 0.2f;
        // The strokes of his last day in one picture (LastCuts).
        public const int LastDayStrokes = 7;

        // The blow of a beat of the sheet (0: the attack's own).
        public static KylePose BlowOfBeat(string attack, string beat, int index) => (attack, beat) switch
        {
            ("last_day", _) => KylePose.LastCuts,
            ("flash", _) => KylePose.FlashCut,
            ("thrust", "road") => KylePose.ReadCut,
            ("thrust", _) => KylePose.Thrust,
            // A short cut, the one that shuts the way you roll, and the turn on his heel.
            ("cuts", "road") => KylePose.CutBack,
            ("cuts", _) => KylePose.Cut,
            ("noto", "road") => KylePose.CutBack,
            ("noto", "spin") => KylePose.Cut,
            ("noto", _) => KylePose.NotoCut,
            ("noto_answer", "one") => KylePose.NotoCut,
            ("noto_answer", "road") => KylePose.Thrust,
            ("noto_answer", "sides") => KylePose.CutBack,
            ("noto_answer", _) => KylePose.ReadCut,
            ("read", _) => KylePose.ReadCut,
            // The fire arrows, then the samurai's draw.
            ("echo_general", "iai") or ("echo_general", "back") => KylePose.SamuraiCut,
            // The draw, then the black knight's hammer.
            ("echo_samurai", "smash") => KylePose.KnightSmash,
            // The hammer, then the floor split.
            ("echo_knight", "rift") or ("echo_knight", "turned") => KylePose.TitanPlant,
            // The floor split, then the fire arrows.
            ("echo_titan", "bands") or ("echo_titan", "last") => KylePose.GeneralCall,
            ("echo_titan", "habit") => KylePose.KnightSmash,
            ("echo_void", "habit") or ("echo_void", "here") => KylePose.ReadCut,
            ("shade_thrust", "shade") => KylePose.Cut,
            ("shade_thrust", "cross") => KylePose.CutBack,
            ("shade_thrust", _) => KylePose.Thrust,
            ("shade_cut", "habit") => KylePose.ReadCut,
            ("shade_cut", "front") => KylePose.Cut,
            ("shade_cut", _) => KylePose.CutBack,
            _ => PosesOf(attack, out _, out var blow) ? blow : KylePose.Idle,
        };

        // Whose light a beat strikes in: its blow's, but every cut of an echo stays in the light of the one it is of, or the
        // general's would end in petals and the titan's in violet (the external review).
        public static KyleTint TintOfBeat(string attack, KylePose blow) => attack switch
        {
            "echo_general" => KyleTint.General,
            "echo_samurai" => KyleTint.Samurai,
            "echo_knight" => KyleTint.Knight,
            "echo_titan" => KyleTint.Titan,
            "echo_void" => KyleTint.Void,
            _ => TintOf(blow),
        };

        // Whether a beat is the black Kyle's and not his own: the one from where he stands, and the one across his own.
        public static bool ByShade(string attack, string beat) => (attack, beat) switch
        {
            ("shade_thrust", "shade") or ("shade_thrust", "cross") => true,
            ("shade_cut", "shade") or ("shade_cut", "lines") => true,
            _ => false,
        };

        // The frame the which-th stroke of a blow lands on, and the one its swing begins at.
        public static int StrikeFrame(KylePose blow, int which)
        {
            var stages = StagesOf(blow);
            if (stages == null) return -1;
            int found = -1;
            for (int f = 0; f < stages.Length; f++)
                if (stages[f] == Stage.Strike && ++found == which) return f;
            return StrikeFrame(blow);
        }

        static int SwingFrom(KylePose blow, int which) => which == 0 ? 0 : StrikeFrame(blow, which - 1) + 2;

        static float SwingSeconds(KylePose blow, int which)
        {
            float sum = 0;
            int strike = StrikeFrame(blow, which);
            for (int f = SwingFrom(blow, which); f < strike; f++) sum += FrameSeconds(blow, f);
            return sum;
        }

        // So many seconds after it struck: the frame, or -1 once it is over. Held where another of the same picture comes.
        static int FollowFrame(KyleStroke stroke, float since, bool more)
        {
            int strike = System.Math.Max(0, StrikeFrame(stroke.Blow, stroke.Which));
            int end = StrikeFrame(stroke.Blow, stroke.Which + 1) > strike ? strike + 2 : FramesOf(stroke.Blow);
            for (int f = strike; f < end; f++)
            {
                since -= FrameSeconds(stroke.Blow, f);
                if (since < 0) return f;
            }
            return more ? end - 1 : -1;
        }

        // What he is doing for a run of strokes in the order they land; false when it is over. The stroke is the one he is in.
        public static bool StrokeFrame(IReadOnlyList<KyleStroke> strokes, float now, out KylePose pose, out int frame, out KyleStroke stroke)
        {
            KyleStroke next = null, last = null;
            foreach (var one in strokes)
            {
                if (one.Lands <= now) last = one;
                else if (next == null) next = one;
            }
            pose = KylePose.Idle;
            frame = 0;
            stroke = next ?? last;
            if (stroke == null) return false;
            // An older run's end tells nothing of the next.
            if (next != null && last != null && next.Shown > last.Lands + 0.3f) last = null;
            if (next == null)
            {
                pose = last.Blow;
                frame = FollowFrame(last, now - last.Lands, false);
                return frame >= 0;
            }
            float swing = SwingSeconds(next.Blow, next.Which), apart = last == null ? float.MaxValue : next.Lands - last.Lands;
            float quick = System.Math.Min(swing, apart * 0.5f), left = next.Lands - now;
            int from = SwingFrom(next.Blow, next.Which), strike = System.Math.Max(from + 1, StrikeFrame(next.Blow, next.Which));
            if (left <= quick)
            {
                pose = next.Blow;
                float into = swing * (1 - left / System.Math.Max(0.01f, quick));
                frame = from;
                while (frame < strike - 1 && (into -= FrameSeconds(next.Blow, frame)) >= 0) frame++;
                return true;
            }
            float start = next.Shown;
            if (last != null)
            {
                float follow = System.Math.Min(FollowThrough, (apart - quick) * 0.6f);
                bool same = last.Blow == next.Blow && next.Which > 0;
                if (same || now < last.Lands + follow)
                {
                    stroke = last;
                    pose = last.Blow;
                    frame = FollowFrame(last, now - last.Lands, true);
                    return true;
                }
                start = last.Lands + follow;
            }
            pose = WindUpOf(next.Blow);
            float share = Clamp01((now - start) / System.Math.Max(0.01f, next.Lands - quick - start));
            // Not from his guard again: he is in the middle of it.
            frame = FrameAt(pose, last == null ? share : 0.35f + 0.65f * share);
            return true;
        }

        public const int HabitSize = 15;

        // The way you roll, at the point of his sword: a chevron of gold with a second following it out, dark edged so
        // that it reads over anything. Points right.
        public static PixelImage HabitMark(int step)
        {
            var image = new PixelImage(HabitSize, HabitSize);
            Rgba core = new Rgba(255, 250, 214), gold = new Rgba(255, 206, 84), dark = new Rgba(92, 46, 16);
            int middle = HabitSize / 2;
            void Chevron(int tip, int arm, Rgba tone)
            {
                for (int i = 0; i <= arm; i++)
                    for (int s = -1; s <= 1; s += 2)
                        for (int w = 0; w < 2; w++)
                        {
                            int x = tip - i - w, y = middle + s * i;
                            if (x >= 0 && x < HabitSize && y >= 0 && y < HabitSize) image[x, y] = tone;
                        }
            }
            int shift = step & 3;
            Chevron(6 + shift / 2, 3, gold);
            Chevron(11 + shift / 2, 5, shift == 3 ? gold : core);
            var edged = new PixelImage(HabitSize, HabitSize);
            for (int y = 0; y < HabitSize; y++)
                for (int x = 0; x < HabitSize; x++)
                {
                    if (image[x, y].A > 0)
                    {
                        edged[x, y] = image[x, y];
                        continue;
                    }
                    bool by = (x > 0 && image[x - 1, y].A > 0) || (x < HabitSize - 1 && image[x + 1, y].A > 0) || (y > 0 && image[x, y - 1].A > 0) || (y < HabitSize - 1 && image[x, y + 1].A > 0);
                    if (by) edged[x, y] = dark;
                }
            return edged;
        }
    }
}
