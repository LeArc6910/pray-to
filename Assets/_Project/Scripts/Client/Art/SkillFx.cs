using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // One piece of an effect this frame: a picture from SkillFxArt, where it sits from the effect's origin in pixels
    // (x right, y up), how it is turned (degrees, counterclockwise) and how solid it is.
    struct FxStamp
    {
        public FxShape Shape;
        public FxRamp Ramp;
        public int Size;
        public int Frame;
        public float X;
        public float Y;
        public float Angle;
        public float Alpha;
        // On the floor, under everyone (cracks, burns, rune circles, shadows); otherwise over everyone.
        public bool Ground;
        // In the air but under the warnings on the floor (smoke and dust of the monsters' effects, E5): over the
        // bodies, never over a mark.
        public bool Low;
        // Behind whoever stands on it, over the floor and its warnings (BossContext.Behind).
        public bool Behind;
        // 0, or a colour (0x1RRGGBB) the view multiplies the piece by: a monster's own, over the Plain ramp (MonsterFx).
        public uint Tint;

        public long Key => ((long)Shape << 48) | ((long)Ramp << 40) | ((long)(Size & 0xFFFF) << 16) | (long)(Frame & 0xFFFF);
    }

    enum FxProgram
    {
        // What happens where a skill is used.
        Cast,
        // A skill's projectile in flight, drawn round where it is.
        Shot,
        // Where a skill's projectile lands or ends.
        Hit,
        // Lightning jumping between two enemies (origin at the middle, Length and Dir its line).
        Chain,
        // The quiet cue of a buff that is running, for as long as it runs.
        Loop,
        // What comes a while after the use, when the host says so: the shot of a skill that takes aim first (at the muzzle, Dir
        // and Length its way), the ground of one put down away from its user (Radius the ground's).
        Later,
    }

    struct FxContext
    {
        // The real reach of the skill in pixels (its radius and the player's), so the effect's edge is where it hits.
        public float Radius;
        // The way the caster faces or the projectile flies, in radians.
        public float Dir;
        // A dash's way back to where it began, or a bolt's length, in pixels.
        public float Length;
        public int Seed;
        // The colours of a skill that has no element of its own: steel or wind, or the element a buff lends.
        public FxRamp Main;
        // Other places the effect reaches, as x, y pairs in pixels from the origin (the caster's spirits).
        public float[] Points;
        // How far above the origin (the caster's feet) the middle of the skill's reach is, in pixels: a nova's whole
        // effect is lifted by this, so its edge is centred where the host measures from.
        public float Lift;
        // A projectile's whole flight when nothing stops it, in seconds (its range over its speed; Length its range
        // in pixels): what is drawn coming down from above (the meteor) lands as the flight ends. 0 when not known.
        public float Span;
        // Where a projectile will end as things stand, in pixels from where it is, and the radius of what it does
        // there (World.Landing, 0.113.0); Mark 0 when not known. The meteor shows it as a pale amber ring of dashes: the
        // player's own mark, never the red of an enemy's.
        public float MarkX, MarkY, Mark;
        // How far the caster has gone from where the skill was used, in pixels: what happens at their body later on (a
        // blade clicking home) is laid here, while what was cut stays where it was. 0 for an effect that follows them.
        public float AwayX { get; set; }
        public float AwayY { get; set; }
    }

    // Every skill's effect as a function of time (Docs/SkillEffects.md): for a moment after the skill is used it says
    // which pieces are where. Each has three parts, a short gathering (anticipation), the blow itself (the most pieces
    // and the brightest, the shortest part) and what is left to thin out (smoke, embers, mist, motes). Nothing here
    // keeps state, so the game (WorldView.SkillFx) and the preview tool (DevTools/ArtPreview) draw the very same thing.
    static partial class SkillFx
    {
        // The gathering before a blow, in seconds: the skill has already happened on the host, so it is short.
        public const float Lead = 0.1f;
        // The middle of a body above its feet, in pixels.
        const float Body = 8;
        const float Deg = 180f / (float)Math.PI;

        // The dodge roll's three looks (HeroMove.Roll), which are no skill's: a tumble's dust, a slide's scuffed
        // floor, a gliding step's afterimages (and a tucked roll's, which is only where the boots touch). Each starts where the roll begins and stays there, with Dir the way
        // of the roll and Length how far it goes (a wall cuts it short), so the pieces lie along the way the body goes.
        public const string Roll = "roll", RollSlide = "roll_slide", RollBlink = "roll_blink", RollTuck = "roll_tuck";
        // How long the roll takes to go its Length, in seconds (World.RollSeconds).
        const float RollTime = 0.3f;

        // A skill without an effect of its own (a new one in the sheet) keeps the plain look of its kind (WorldView).
        public static bool Knows(string skill) => HeroArt.ClassOfSkill(skill) != null || IsArt(skill) || IsTrait(skill) || IsMark(skill) || IsRoll(skill);

        static bool IsRoll(string skill) => skill == Roll || skill == RollSlide || skill == RollBlink || skill == RollTuck;

        // The archer's skills that ride the wind; the rest of the archer's are steel.
        static readonly HashSet<string> Windy = new HashSet<string>
        {
            "volley", "gale_step", "power_shot", "chase_arrows", "running_shot", "arrow_rain", "explosive_arrow", "piercing_arrow", "arrow_storm", "sky_piercer",
        };

        // The colours of a skill with no element of its own.
        public static FxRamp MainOf(string skill, SkillTag tags = SkillTag.None)
        {
            if (RampOf(tags) is FxRamp element) return element;
            switch (HeroArt.ClassOfSkill(skill))
            {
                case "priest": return FxRamp.Holy;
                case "berserker": return FxRamp.Blood;
                case "rogue": return FxRamp.Shade;
                case "samurai": return FxRamp.Blossom;
                case "necromancer": return FxRamp.Soul;
                case "druid": return FxRamp.Leaf;
                case "archer": return Windy.Contains(skill) ? FxRamp.Wind : FxRamp.Steel;
                case "gunner": return FxRamp.Powder;
                case "hunter": return FxRamp.Hide;
                case "alchemist": return FxRamp.Elixir;
                case "artillery": return FxRamp.Brass;
                default: return FxRamp.Steel;
            }
        }

        // The colours of the first element among the tags, or null for none. Poison takes the healing green's ramp, dark the void's.
        public static FxRamp? RampOf(SkillTag tags)
        {
            if ((tags & SkillTag.Fire) != 0) return FxRamp.Fire;
            if ((tags & SkillTag.Cold) != 0) return FxRamp.Cold;
            if ((tags & SkillTag.Lightning) != 0) return FxRamp.Bolt;
            if ((tags & SkillTag.Poison) != 0) return FxRamp.Heal;
            if ((tags & SkillTag.Dark) != 0) return FxRamp.Violet;
            if ((tags & SkillTag.Holy) != 0) return FxRamp.Holy;
            return null;
        }

        // Adds this moment's pieces to the list. False once the effect is over (a Shot or a Loop never is).
        public static bool Stamps(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (t < 0) return true;
            int from = o.Count;
            float life = New(program, skill, c, t, o);
            switch (program)
            {
                case FxProgram.Cast:
                {
                    if (life < 0) life = Cast(skill, c, t, o);
                    for (int i = from; c.Lift != 0 && i < o.Count; i++)
                    {
                        var stamp = o[i];
                        stamp.Y += c.Lift;
                        o[i] = stamp;
                    }
                    return t < life;
                }
                case FxProgram.Hit: return t < (life >= 0 ? life : Hit(skill, c, t, o));
                case FxProgram.Chain: return t < (life >= 0 ? life : Chain(c, t, o));
                case FxProgram.Later: return t < life;
                default: return true;
            }
        }

        // ---- helpers ----

        internal static void Put(List<FxStamp> o, FxShape shape, FxRamp ramp, int size, int frame, float x, float y, float alpha = 1, float angle = 0, bool ground = false, uint tint = 0)
        {
            if (alpha <= 0.03f || size <= 0) return;
            o.Add(new FxStamp { Shape = shape, Ramp = ramp, Size = size, Frame = frame, X = x, Y = y, Alpha = Math.Min(1, alpha), Angle = angle, Ground = ground, Tint = tint });
        }

        // How strongly a landing mark shows by how far along the flight is: pale, never as strong as an enemy's warning.
        internal static float MarkAlpha(float p) => 0.35f + 0.25f * Math.Clamp(p, 0, 1);

        internal static float U(float t, float from, float to) => Math.Clamp((t - from) / (to - from), 0, 1);

        internal static bool In(float t, float from, float to) => t >= from && t < to;

        // Fast, then slow: sizes grow on this so the last one is the one that reads (rule 2).
        internal static float Out(float u) => 1 - (1 - u) * (1 - u) * (1 - u);

        internal static float Rnd(int seed, int i, int salt) => PixelNoise.Value(seed * 31 + i, i * 17 + salt, salt);

        internal static float Cos(float degrees) => (float)Math.Cos(degrees / Deg);

        internal static float Sin(float degrees) => (float)Math.Sin(degrees / Deg);

        internal static float Frac(float value) => value - (float)Math.Floor(value);

        // Lines drawn in toward a point: radial lines pull the eye to the middle (rule 3), the anticipation.
        internal static void Gather(List<FxStamp> o, FxRamp ramp, float t, float until, float radius, int count, int seed, float cx = 0, float cy = Body)
        {
            if (!In(t, 0, until)) return;
            float u = t / until;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Rnd(seed, i, 1) * 0.7f) / count * 360;
                float distance = 4 + (radius * (0.7f + 0.3f * Rnd(seed, i, 2)) - 4) * (1 - u * u);
                Put(o, FxShape.Streak, ramp, 5, 1, cx + Cos(angle) * distance, cy + Sin(angle) * distance, 0.45f + 0.55f * u, angle + 180);
            }
        }

        // The thin edge at the skill's real reach (rule 5): opens fast and slows, thins, and is gone.
        internal static void Ring(List<FxStamp> o, FxRamp ramp, float t, float from, float radius, int thick = 2, float grow = 0.12f, float life = 0.32f, float cx = 0, float cy = 0, bool ground = false)
        {
            if (!In(t, from, from + life)) return;
            float k = (t - from) / life;
            float diameter = 2 * radius * (0.3f + 0.7f * Out(U(t, from, from + grow)));
            int now = k < 0.4f ? thick : k < 0.7f ? Math.Max(1, thick - 1) : 1;
            Put(o, FxShape.Edge, ramp, SkillFxArt.Even(diameter), now, cx, cy, k < 0.5f ? 1 : 1 - (k - 0.5f) / 0.5f, 0, ground);
        }

        // Bits thrown out from a point, slowing as they go; with a hop they arc up and come down, with a rise they
        // drift up. Turned the way they fly when aimed.
        internal static void Fly(List<FxStamp> o, FxShape shape, FxRamp ramp, int size, int frame, int count, float t, float from, float life, float near, float far, int seed,
            float hop = 0, float rise = 0, float cx = 0, float cy = 0, bool aimed = false, float cone = 360, float toward = 0, float alpha = 1)
        {
            if (!In(t, from, from + life * 1.2f)) return;
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.75f + 0.45f * Rnd(seed, i, 3));
                float u = (t - from) / own;
                if (u >= 1) continue;
                float angle = toward + ((i + Rnd(seed, i, 4)) / count - 0.5f) * cone;
                float distance = near + (far * (0.6f + 0.4f * Rnd(seed, i, 5)) - near) * Out(u);
                float y = cy + Sin(angle) * distance + (float)Math.Sin(u * Math.PI) * hop + rise * u;
                Put(o, shape, ramp, size, frame, cx + Cos(angle) * distance, y, alpha * (1 - u * u), aimed ? angle : 0);
            }
        }

        // Bits rising from somewhere in a disc, one after another: embers, motes, sparkles.
        internal static void Float(List<FxStamp> o, FxShape shape, FxRamp ramp, int size, int frame, int count, float t, float from, float to, float radius, float rise, int seed,
            float cx = 0, float cy = 0, float alpha = 1)
        {
            if (!In(t, from, to)) return;
            float span = to - from;
            for (int i = 0; i < count; i++)
            {
                float start = from + span * 0.45f * Rnd(seed, i, 6);
                float u = (t - start) / (span * 0.55f);
                if (u < 0 || u >= 1) continue;
                float angle = Rnd(seed, i, 7) * 360, distance = radius * (float)Math.Sqrt(Rnd(seed, i, 8));
                float sway = (float)Math.Sin(u * 6 + i) * 1.5f;
                Put(o, shape, ramp, size, frame, cx + Cos(angle) * distance + sway, cy + Sin(angle) * distance * 0.6f + rise * u, alpha * (1 - u));
            }
        }

        // Puffs that swell a little, drift up and thin out: smoke, dust, mist. Low in contrast and never for long.
        static void Puffs(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float to, float near, float far, int seed, int size = 7, float alpha = 0.55f,
            float cx = 0, float cy = 0, float rise = 6)
        {
            if (!In(t, from, to)) return;
            float u = (t - from) / (to - from);
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Rnd(seed, i, 9)) / count * 360;
                float distance = near + (far - near) * Out(u) * (0.7f + 0.3f * Rnd(seed, i, 10));
                int frame = u < 0.3f ? 0 : u < 0.55f ? 1 : u < 0.8f ? 2 : 3;
                Put(o, FxShape.Smoke, ramp, size + (i & 1) * 2, frame, cx + Cos(angle) * distance, cy + Sin(angle) * distance * 0.8f + rise * u, alpha * (1 - u * 0.7f));
            }
        }

        // The weight going on to the back foot before the body moves: a little dust low behind the heels, gone before the act
        // itself. For a skill whose first stroke comes late, so the press of the key is answered at once.
        static void Heels(List<FxStamp> o, FxRamp ramp, in FxContext c, float t) =>
            Puffs(o, ramp, 2, t, 0, 0.18f, 1, 5, c.Seed, 4, 0.5f, -(float)Math.Cos(c.Dir) * 5, -(float)Math.Sin(c.Dir) * 4 - 1, 1);

        // A bolt from one point to another, a new one every 1/25 s.
        static void Zap(List<FxStamp> o, float t, float x0, float y0, float x1, float y1, int seed, bool thick = false, float alpha = 1, FxRamp ramp = FxRamp.Bolt, bool halo = false)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 4) return;
            int kind = (int)((uint)(seed * 7 + (int)(t * 25)) % 6);
            Put(o, FxShape.Bolt, ramp, SkillFxArt.Step4(length), kind + (thick ? 8 : 0) + (halo ? 16 : 0), (x0 + x1) / 2, (y0 + y1) / 2, alpha, (float)Math.Atan2(dy, dx) * Deg);
        }

        // Lightning's flicker: on, a blink off, on again, off, and a last dim one.
        static float Flicker(float t) => t < 0.05f ? 1 : t < 0.07f ? 0 : t < 0.12f ? 1 : t < 0.14f ? 0 : t < 0.18f ? 0.6f : 0;

        // A flash at the hand the skill leaves from, and sparks off it.
        static float Muzzle(List<FxStamp> o, FxRamp ramp, in FxContext c, float t, int size)
        {
            float hx = (float)Math.Cos(c.Dir) * 9, hy = Body + (float)Math.Sin(c.Dir) * 9;
            Gather(o, ramp, t, 0.06f, 12, 5, c.Seed, hx, hy);
            if (In(t, 0.03f, 0.13f))
            {
                Put(o, FxShape.Blob, ramp, size, t < 0.07f ? 0 : t < 0.1f ? 1 : 3, hx, hy);
                FxLayers.Light(o, ramp, size * 2.4f, 0.6f, hx, hy);
            }
            Fly(o, FxShape.Dot, ramp, 1, 2, 5, t, 0.05f, 0.22f, 2, 11, c.Seed, cx: hx, cy: hy, cone: 120, toward: c.Dir * Deg);
            return 0.3f;
        }

        // A ball of fire in flight (the rework's comet): a tail of lumps that shrink and darken, sparks shed behind,
        // and a head of three lumps, the palest foremost. dx, dy is the way it goes on the screen; size the head's
        // radius. A rock is dark with a glowing heart and drags smoke. Thirteen pieces.
        static void Comet(List<FxStamp> o, FxRamp ramp, float t, int seed, float dx, float dy, float size, float x = 0, float y = 0, bool rock = false)
        {
            float face = (float)Math.Atan2(dy, dx) * Deg;
            for (int i = 5; i >= 1; i--)
            {
                float back = i * size * 0.8f, wave = (float)Math.Sin(t * 30 + i * 1.3f) * size * 0.12f * i;
                bool smoke = rock && i > 3;
                Put(o, FxShape.Lump, smoke ? FxRamp.Smoke : ramp, Math.Max(2, (int)Math.Round(2 * size * (1 - i * 0.15f))), (smoke ? 2 : i > 3 ? 4 : i > 1 ? 3 : 2) * 4 + (((int)(t * 25) + i) & 3),
                    x - dx * back - dy * wave, y - dy * back + dx * wave, i > 3 ? 0.65f : 1);
            }
            for (int i = 0; i < 5; i++)
            {
                float phase = Frac(t * 3.2f + i / 5f);
                float back = size * 1.6f + phase * size * 4.5f, side = (Rnd(seed, i, 35) - 0.5f) * size * 2.2f;
                Put(o, FxShape.Ember, ramp, phase < 0.4f ? 3 : 2, phase < 0.5f ? 0 : 1, x - dx * back - dy * side, y - dy * back + dx * side + phase * 3, 1 - phase, face);
            }
            int wave3 = (int)(t * 25) & 3;
            Put(o, FxShape.Lump, rock ? FxRamp.Dust : ramp, (int)Math.Round(2 * size), (rock ? 4 : 2) * 4 + wave3, x, y);
            Put(o, FxShape.Lump, ramp, (int)Math.Round(1.4f * size), (rock ? 3 : 1) * 4 + ((wave3 + 1) & 3), x + dx * size * 0.2f, y + dy * size * 0.2f);
            Put(o, FxShape.Lump, ramp, Math.Max(2, (int)Math.Round(0.84f * size)), (rock ? 1 : 0) * 4 + ((wave3 + 2) & 3), x + dx * size * 0.4f, y + dy * size * 0.4f);
        }

        // Flames left burning on the floor a while after a blast, shrinking as they go out.
        internal static void Flames(List<FxStamp> o, int count, float t, float from, float until, float R, int seed, float cx = 0, float cy = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float left = U(until - t - i * 0.08f, 0, 0.5f);
                if (t < from || left <= 0) continue;
                float angle = (i + 0.3f) / count * 360 + 110;
                int size = 2 * (int)Math.Round((2 + 8 * left) / 2);
                Put(o, FxShape.Flame, FxRamp.Fire, size, (int)(t * 14) + i, cx + Cos(angle) * R * 0.45f, cy + Sin(angle) * R * 0.35f + size / 2f - 2, 1);
            }
        }

        // Crystals standing round the edge of a reach as the wave gets there, each leaning out from the middle and up
        // a little (as a thing standing on a floor does, seen from above), tall and short by turns; they hold until
        // breaks, then fall in two pieces each until over.
        internal static void Crystals(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float breaks, float over, float R, int tall, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.4f * Rnd(seed, i, 19)) / count * 360, born = from + 0.05f * Rnd(seed, i, 20);
                float bx = Cos(angle) * (R - 3), by = Sin(angle) * (R - 3);
                float lean = (float)Math.Atan2(Sin(angle) + 0.45f, Cos(angle)) * Deg;
                if (In(t, born, breaks))
                {
                    int length = 2 * (int)Math.Round((4 + ((i & 1) == 0 ? tall : tall * 0.6f) * Out(U(t, born, born + 0.07f))) / 2);
                    Put(o, FxShape.Shard, ramp, length, (i & 1) == 0 ? 1 : 0, bx + Cos(lean) * length * 0.3f, by + Sin(lean) * length * 0.3f, 1, lean);
                }
                else if (In(t, breaks, over))
                {
                    float u = U(t, breaks, over);
                    for (int piece = 0; piece < 2; piece++)
                    {
                        float away = angle + (piece == 0 ? -35 : 35), distance = 3 + 8 * Out(u) * (piece + 1) / 2f;
                        Put(o, FxShape.Shard, ramp, 4 + 2 * (1 - piece), 0, bx + Cos(away) * distance, by + Sin(away) * distance + 5 * (1 - u) - 9 * u * u, 1 - u * u, away + 220 * u);
                    }
                }
            }
        }

        // The element lying over the floor out to the reach, spreading fast, with pale veins running out through it.
        internal static void Floor(List<FxStamp> o, FxRamp ramp, int veins, float t, float from, float until, float R, int seed)
        {
            if (!In(t, from, until)) return;
            float grow = Out(U(t, from, from + 0.22f)), left = U(until - t, 0, 0.3f);
            Put(o, FxShape.Wash, ramp, SkillFxArt.Step4(Math.Min(128, 2 * R * grow)), seed & 3, 0, 0, left, 0, true);
            for (int i = 0; i < veins; i++)
            {
                float angle = (i + 0.3f * Rnd(seed, i, 36)) / veins * 360;
                int length = SkillFxArt.Step4(R * (0.6f + 0.25f * Rnd(seed, i, 37)) * grow);
                Put(o, FxShape.Crack, ramp, length, SkillFxArt.SplitFrame(i + seed, 1), Cos(angle) * (R * 0.12f + length / 2f), Sin(angle) * (R * 0.12f + length / 2f), 0.6f * left, angle, true);
            }
        }

        // Bits shed behind a projectile, each drifting back and aside as it fades and then starting over.
        static void Trail(List<FxStamp> o, FxShape shape, FxRamp ramp, float t, in FxContext c, int count, float near, float length, float wide, float rise, bool dots, float up = 0)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            for (int k = 0; k < count; k++)
            {
                float turn = t * 5 + k / (float)count, phase = Frac(turn);
                float aside = (Rnd(c.Seed, (int)Math.Floor(turn) * 7 + k, 29) - 0.5f) * wide, back = near + phase * length;
                if (dots) Put(o, shape, ramp, phase < 0.5f ? 2 : 1, phase < 0.3f ? 3 : phase < 0.6f ? 2 : 1, -dx * back - dy * aside, up - dy * back + dx * aside + rise * phase, 1 - phase);
                else Put(o, shape, ramp, 4, phase < 0.5f ? 1 : 2, -dx * back - dy * aside, up - dy * back + dx * aside + rise * phase, 0.5f * (1 - phase));
            }
        }

        // Lightning between two enemies: a jagged line, a new one each flicker, a glint and sparks where it lands.
        static float Chain(in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir) * c.Length / 2, dy = (float)Math.Sin(c.Dir) * c.Length / 2;
            float flick = Flicker(t);
            if (flick > 0)
            {
                Zap(o, t, -dx, -dy, dx, dy, c.Seed, c.Length >= 24, flick, FxRamp.Bolt, c.Length >= 24);
                FxLayers.Light(o, FxRamp.Bolt, 26, flick, dx, dy, 3);
            }
            if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Bolt, 9, 2, dx, dy);
            if (In(t, 0, 0.45f)) Put(o, FxShape.Scorch, FxRamp.Smoke, 8, 4 + (c.Seed & 3), dx, dy - 5, 0.8f * (1 - U(t, 0.25f, 0.45f)), 0, true);
            FxLayers.Embers(o, FxRamp.Bolt, 4, t, 0.03f, 10, c.Seed, dx, dy, life: 0.2f);
            return 0.45f;
        }
    }
}
