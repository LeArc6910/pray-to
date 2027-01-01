using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The gunner's motions (Docs/PlayerMotion.md 4): planted, then fired. The feet go wide and down before anything else,
    // the shot is thrown back through the whole trunk, and the feet do not leave their place for it; only the one skill
    // that is all recoil lifts them. Where the ranger is sideways and tall, the gunner faces the mark low and broad.
    // Every skill is built from the same three holds (at the shoulder, at the hip, muzzle up), each written for the gun,
    // the cannon, the crossbow and the bow, so no skill asks a gun for a string.
    static partial class HeroArt
    {
        // At ease: feet apart, the weight in the knees, the weapon held across the body with its muzzle up.
        static Pose GunnerEase(Pose rest, HeroStyle style) => With(rest, (ref Pose p) =>
        {
            GunnerPort(ref p, style);
            p.Drop = 0.9f;
            p.Lean = 0.4f;
            p.Twist = -10;
            p.FootL = V(-3.9f, 1.4f, 0);
            p.FootR = V(3.9f, -1.2f, 0);
        });

        // Only the hands: the weapon across the chest, muzzle up past the left shoulder.
        static void GunnerPort(ref Pose p, HeroStyle style)
        {
            (p.HandL, p.HandR, p.Yaw, p.Pitch) = style switch
            {
                HeroStyle.Gun => (V(-2, 4.2f, 7.8f), V(3.4f, 2.8f, 6), 64f, 38f),
                HeroStyle.Cannon => (V(-3.6f, 3.6f, 10), V(2, 2.6f, 6.4f), 48f, 46f),
                HeroStyle.Crossbow => (V(-1.4f, 4.8f, 8), V(3.2f, 2.6f, 6), 62f, 36f),
                _ => (V(-3.6f, 4.8f, 7.6f), V(3.8f, 2.8f, 5.8f), 56f, 30f),
            };
            p.Draw = 0;
        }

        // Feet: `wide` (0 to 1) from a firm stand to as low and broad as it goes, the left one ahead.
        static void GunnerPlant(ref Pose p, float wide)
        {
            p.Drop = 1 + 2.6f * wide;
            p.FootL = V(-3.6f - 1.2f * wide, 3 + 1.6f * wide, 0);
            p.FootR = V(3.8f + 1.4f * wide, -2.4f - 2 * wide, 0);
        }

        // At the shoulder, leaned into.
        static Pose GunnerAimed(Pose rest, HeroStyle style, float wide, float pitch = 0, float yaw = 0) => With(rest, (ref Pose p) =>
        {
            GunnerPlant(ref p, wide);
            p.Yaw = yaw;
            p.Pitch = pitch;
            p.Lean = 1.2f + 0.8f * wide;
            p.Nod = 0.3f;
            p.Arrow = 1;
            switch (style)
            {
                case HeroStyle.Gun: p.HandL = V(-1, 7, 10.8f); p.HandR = V(1.8f, 2.8f, 10.2f); p.Twist = -20; break;
                case HeroStyle.Cannon: p.HandL = V(-6.4f, 5.2f, 10); p.HandR = V(-1.4f, 2.4f, 9.6f); p.Twist = -16; p.Glow = 0.3f; break;
                case HeroStyle.Crossbow: p.HandL = V(-1, 6.6f, 10.6f); p.HandR = V(1.6f, 2, 10.4f); p.Twist = -20; break;
                default: p.HandL = V(-2, 7.4f, 9.6f); p.HandR = V(2.6f, -2.4f, 10); p.Draw = 1; p.Twist = -46; p.Lean = 0.2f; break;
            }
        });

        // At the hip, square on to them.
        static Pose GunnerHip(Pose rest, HeroStyle style, float wide, float yaw = 0) => With(GunnerAimed(rest, style, wide, 0, yaw), (ref Pose p) =>
        {
            p.Nod = 0;
            p.Lean = 1.8f;
            switch (style)
            {
                case HeroStyle.Gun: p.HandL = V(-1.6f, 6.8f, 7.4f); p.HandR = V(3, 1.6f, 6.6f); p.Twist = 8; break;
                case HeroStyle.Cannon: p.HandL = V(-6.2f, 5, 7.4f); p.HandR = V(-0.6f, 2, 7); p.Twist = 4; break;
                case HeroStyle.Crossbow: p.HandL = V(-1.6f, 6.6f, 7.4f); p.HandR = V(3, 1.4f, 7); p.Twist = 8; break;
                default: p.HandL = V(-3, 7, 7.4f); p.HandR = V(3.4f, -2.2f, 7.8f); p.Twist = -38; break;
            }
        });

        // Fired: taken straight back. `back` is how far the shot shoves the arms, the rear shoulder and the trunk; `kick` the
        // few degrees the muzzle lifts. The muzzle stays on them: thrown up on end, the next round had nowhere to come from.
        static Pose GunnerFired(Pose aimed, HeroStyle style, float kick, float back) => With(aimed, (ref Pose p) =>
        {
            p.Arrow = 0;
            p.Glow = 1;
            p.Pitch += kick;
            p.Lean -= 1.2f + back;
            p.Twist -= 7 + 3 * back;
            if (style == HeroStyle.Bow)
            {
                p.Draw = 0;
                p.Glow = 0;
                p.HandR = V(p.HandR.S + 1.2f, p.HandR.F - 2.4f - back, p.HandR.U + 0.6f + 0.4f * back);
                p.HandL.F -= 0.4f * back;
                p.HandL.U += 0.5f * back;
                return;
            }
            p.HandL.F -= 1.2f + 0.9f * back;
            p.HandR.F -= 1.2f + 0.9f * back;
            p.HandL.U += 0.2f;
        });

        static Stage[] GunnerPart(params Stage[] stages) => stages;

        // Home: the weapon swung up across the chest, a slap on its side that seats the next round, and still.
        static Stage[] GunnerHome(Pose rest, HeroStyle style, bool slap = true, float slow = 1)
        {
            var ease = GunnerEase(rest, style);
            // The front hand out past the body first, so the barrel comes down inside the knees and not through them.
            if (!slap) return GunnerPart(
                St(0.1f * slow, With(ease, (ref Pose p) => { p.HandL.S -= 1.6f; p.HandL.F += 1; p.Yaw *= 0.5f; p.Pitch *= 0.5f; p.Drop = 1.6f; }), Ease.Both, least: 3),
                St(0.12f * slow, ease, Ease.Both, least: 3));
            var open = With(ease, (ref Pose p) => { p.HandL.S -= 1; p.HandR = V(5.6f, 2.8f, 9.4f); p.Twist = 4; p.Drop = 1.3f; });
            var shut = With(ease, (ref Pose p) => { p.HandR = V(0.6f, 4.4f, 8); p.Twist = -18; p.Drop = 1.9f; p.Lean = 1; p.Pitch -= 8; });
            return GunnerPart(
                St(0.15f * slow, open, Ease.Both, least: 5),
                St(0.05f, shut, Ease.In, Beat.Step, least: 3),
                St(0.05f, With(shut, (ref Pose p) => p.Drop = 1.6f), Ease.Out, least: 1),
                St(0.16f * slow, ease, Ease.Both, least: 4));
        }

        static Clip GunnerBuild(Pose from, params Stage[][] parts)
        {
            var all = new List<Stage>();
            foreach (var part in parts) all.AddRange(part);
            var clip = Build(from, all.ToArray());
            clip.AtEase = true;
            return clip;
        }

        static partial void GunnerClip(string what, HeroStyle style, Pose rest, ref Clip clip)
        {
            // Something that shoots has to be in hand: with anything else the shared motions stay.
            if (FamilyOf(style) != HeroWeapon.Bow) return;
            var ease = GunnerEase(rest, style);
            switch (what)
            {
                case OwnStand: clip = GunnerStand(ease); break;
                case OwnTurnLeft: clip = TurnClip(ease, 1, GunnerTurned); break;
                case OwnTurnRight: clip = TurnClip(ease, -1, GunnerTurned); break;
                case OwnWalk: clip = GunnerWalk(ease); break;
                case OwnEase: clip = GunnerBuild(rest, GunnerHome(rest, style)); break;
                case OwnHurt:
                {
                    // Taken on the turned shoulder behind the weapon: the feet stay, the back foot only grinds back.
                    var hit = With(ease, (ref Pose p) =>
                    {
                        p.Lean = -1.6f; p.Drop = 3; p.Nod = 2; p.Shut = 1; p.Twist = -34;
                        p.HandL.U += 2.4f; p.HandL.F -= 0.8f; p.HandR.U += 2; p.Pitch += 14;
                        p.FootR = V(4.4f, -3.8f, 0); p.FootL = V(-4, 2, 0);
                    });
                    clip = GunnerBuild(ease, GunnerPart(
                        St(0.04f, hit, Ease.Out, Beat.Strike, least: 3),
                        St(0.1f, With(hit, (ref Pose p) => { p.Lean = -0.4f; p.Drop = 2.6f; p.Shut = 0; }), least: 2),
                        St(0.13f, ease, Ease.Both, least: 5)));
                    break;
                }
                case OwnRoll: clip = GunnerRoll(ease, style); break;
                case OwnLoose: clip = GunnerLoose(rest, style); break;
                case OwnLooseBig: clip = GunnerLooseBig(rest, style); break;
                case "quick_shot": clip = GunnerQuick(rest, style); break;
                case "recoil_leap": clip = GunnerRecoil(rest, style); break;
                case "buckshot": clip = GunnerBuckshot(rest, style); break;
                case "instant_reload": clip = GunnerReload(rest, style); break;
                case "cover": clip = GunnerCover(rest, style); break;
                case "snipe": clip = GunnerSnipe(rest, style); break;
                case "flash_round": clip = GunnerFlash(rest, style); break;
                case "powder_keg": clip = GunnerKeg(rest, style); break;
                case "rapid_stance": clip = GunnerStance(rest, style); break;
                case "ricochet": clip = GunnerRicochet(rest, style); break;
                case "barrage": clip = GunnerBarrage(rest, style); break;
                case "decisive_shot": clip = GunnerDecisive(rest, style); break;
            }
        }

        // Breathing: the trunk hardly moves, and only the muzzle sinks a little as the breath goes out.
        static Clip GunnerStand(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            foreach (float b in new[] { 0, 0, 0.5f, 1, 1, 0.5f })
            {
                frames.Add(With(ease, (ref Pose p) => { p.Drop -= 0.8f * b; p.Pitch -= 4 * (1 - b); p.Nod = 0.3f * (1 - b); }));
                seconds.Add(0.27f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Turning, the front hand and the muzzle get there before the chest: the butt stays at its shoulder and the weapon
        // is swung level across the front of them.
        static void GunnerTurned(ref Pose p, int way, float left)
        {
            p.Yaw -= 34 * way * left;
            p.Pitch -= 16 * left;
            p.HandL.S -= (1.4f + 1.2f * way) * left;
            p.HandL.F += 1.4f * left;
            p.HandR.F -= 0.4f * left;
        }

        // Over the front shoulder: the chin in, the weapon held flat to the chest all the way, a round back and the heels up
        // at the lowest of it. Out of it at the height of the front knee with the muzzle level before the body is.
        static Clip GunnerRoll(Pose ease, HeroStyle style)
        {
            void Hug(ref Pose p)
            {
                p.Yaw = 70; p.Pitch = 12;
                p.HandR = V(3, 2.6f, 5.6f);
                p.HandL = style == HeroStyle.Cannon ? V(-3.4f, 3, 7) : V(-2.4f, 3.4f, 6.8f);
            }
            var dive = With(ease, (ref Pose p) =>
            {
                Hug(ref p);
                p.Roll = 55; p.Lean = 3.6f; p.Drop = 6; p.Nod = 2.8f; p.Twist = 16;
                p.FootL = V(-2.5f, -0.5f, 0); p.FootR = V(2.5f, -3, 0.8f);
            });
            var tucked = With(dive, (ref Pose p) =>
            {
                p.Roll = 185; p.Lean = 0; p.Drop = 9; p.Nod = 4.5f; p.Hop = 1.2f; p.Twist = 0;
                p.FootL = V(-1.6f, 1, 2.4f); p.FootR = V(1.6f, 1, 2.4f);
            });
            var over = With(tucked, (ref Pose p) =>
            {
                p.Roll = 305; p.Drop = 8.5f; p.Hop = 0; p.Nod = 3.5f;
                p.FootL = V(-2.8f, 2.6f, 0.4f); p.FootR = V(2.6f, -1.4f, 0.4f);
            });
            // Roll is counted in whole turns from here on, so the last of it does not unwind.
            var knee = With(GunnerHip(ease, style, 0.6f), (ref Pose p) => { p.Roll = 360; p.Drop = 5; p.Lean = 2; p.Nod = 0.4f; p.Arrow = 0; p.Draw = 0; });
            return GunnerBuild(ease, GunnerPart(
                St(0.05f, dive, Ease.Out, Beat.Swing, least: 2),
                St(0.09f, tucked, Ease.Even, Beat.Swing, least: 4),
                St(0.07f, over, Ease.Even, Beat.Swing, least: 4),
                St(0.05f, knee, Ease.Out, Beat.Swing, least: 3),
                St(0.04f, With(ease, (ref Pose p) => p.Roll = 360), Ease.Out, Beat.Swing, least: 2)));
        }

        // Heavy on the feet: a wide tread that sinks at every step, the shoulders rolling over it and the weapon riding
        // still across the chest.
        static Clip GunnerWalk(Pose ease)
        {
            var frames = new List<Pose>();
            var seconds = new List<float>();
            var beats = new List<Beat>();
            for (int i = 0; i < WalkFrames; i++)
            {
                float phase = i / (float)WalkFrames * 2 * MathF.PI, swing = MathF.Sin(phase), lift = MathF.Cos(phase);
                frames.Add(With(ease, (ref Pose p) =>
                {
                    p.FootR = V(3.3f, 2.8f * swing, MathF.Max(0, lift) * 1.9f);
                    p.FootL = V(-3.3f, -2.8f * swing, MathF.Max(0, -lift) * 1.9f);
                    p.Shift = lift * -0.8f;
                    p.Twist = -10 - 9 * swing;
                    p.Lean = 1.6f;
                    // Lowest where the heel comes down, over a bent knee; the hands do not go with it.
                    p.Drop = 0.4f + 1.9f * MathF.Abs(swing);
                    p.HandL.U += 0.9f * MathF.Abs(swing);
                    p.HandR.U += 0.9f * MathF.Abs(swing);
                    p.Pitch += swing;
                }));
                seconds.Add(0.0625f);
                beats.Add(Beat.Step);
            }
            return Finish(frames, seconds, beats, 0, true);
        }

        // Three out of one held stance, a tenth of a second apart: the back foot does not move for any of them, and each is
        // leaned into a little harder.
        static Clip GunnerQuick(Pose rest, HeroStyle style)
        {
            Pose At(int i) => With(GunnerAimed(rest, style, 0.5f), (ref Pose p) => { p.Lean += 0.5f * i; p.Drop += 0.3f * i; });
            Pose Off(int i) => GunnerFired(At(i), style, 3 + 2 * i, 0.5f + 0.5f * i);
            return GunnerBuild(At(0), GunnerPart(
                St(0.025f, Off(0), Ease.Out, Beat.Strike, least: 1),
                St(0.075f, At(1), Ease.Out, Beat.Swing, least: 3),
                St(0.025f, Off(1), Ease.Out, Beat.Strike, least: 1),
                St(0.075f, At(2), Ease.Out, Beat.Swing, least: 3),
                St(0.025f, Off(2), Ease.Out, Beat.Strike, least: 1),
                St(0.09f, With(Off(2), (ref Pose p) => { p.Lean -= 0.6f; p.Glow = 0.6f; }), Ease.Out, least: 3),
                St(0.08f, With(At(2), (ref Pose p) => { p.Arrow = 0; p.Glow = 0.3f; }), Ease.Both, least: 2)),
                GunnerHome(rest, style));
        }

        // One low shot at the ground ahead and the shooter thrown off their feet by it, folded over the weapon, landing
        // in a long skid on the back foot with the muzzle still on them.
        static Clip GunnerRecoil(Pose rest, HeroStyle style)
        {
            var low = With(GunnerHip(rest, style, 0.8f), (ref Pose p) => { p.Pitch = -14; p.Lean = 3; });
            var off = With(GunnerFired(low, style, 12, 2.4f), (ref Pose p) => { p.Hop = 3; p.Drop = 0; p.FootL = V(-3, 5.5f, 2.4f); p.FootR = V(3, 4, 1.4f); p.Lean = -4; });
            var flown = With(off, (ref Pose p) => { p.Hop = 5; p.Lean = -5.2f; p.Nod = 1; p.Pitch = 0; p.FootL = V(-3, 6.6f, 3); p.FootR = V(3, 5.4f, 2); p.Glow = 0.5f; });
            var skid = With(GunnerHip(rest, style, 0.8f), (ref Pose p) =>
            {
                p.Arrow = 0; p.Draw = 0;
                p.Drop = 5.6f; p.Lean = 2.4f; p.Twist = -14; p.FootL = V(-4.4f, 6.4f, 0); p.FootR = V(4.6f, -4, 0);
            });
            return GunnerBuild(low, GunnerPart(
                St(0.025f, off, Ease.Out, Beat.Strike, least: 1),
                St(0.09f, flown, Ease.Out, Beat.Swing, least: 4),
                St(0.09f, skid, Ease.In, Beat.Swing, least: 4),
                St(0.14f, With(skid, (ref Pose p) => { p.Drop = 6.2f; p.Lean = 1; p.FootL.F = 5.4f; }), Ease.Out, least: 3),
                St(0.09f, With(skid, (ref Pose p) => { p.Drop = 5; p.Lean = 2; p.FootL.F = 5; }), least: 2)),
                GunnerHome(rest, style, false));
        }

        // From the hip and as low as it goes, dragged across them from the left to the right as it goes off, then the
        // fore-end hauled back and rammed home.
        static Clip GunnerBuckshot(Pose rest, HeroStyle style)
        {
            var low = With(GunnerHip(rest, style, 1, 24), (ref Pose p) => { p.Twist += 16; p.Lean = 2.6f; });
            var off = With(GunnerFired(low, style, 12, 1.8f), (ref Pose p) => { p.Yaw = 8; });
            var swept = With(off, (ref Pose p) => { p.Yaw = -22; p.Pitch = 16; p.Twist = -34; p.Lean = -2.6f; p.Drop = 2.4f; });
            var hauled = With(GunnerHip(rest, style, 0.7f, -10), (ref Pose p) => { p.Arrow = 0; p.Draw = 0; p.Pitch = 16; p.HandL.F -= 3.4f; p.HandL.U += 1.4f; p.HandR.F -= 1.6f; p.Twist = -20; p.Lean = -0.8f; p.Glow = 0.4f; });
            var rammed = With(hauled, (ref Pose p) => { p.HandL.F += 3.8f; p.HandL.U -= 0.8f; p.HandR.F += 2; p.Pitch = 6; p.Lean = 2.2f; p.Drop = 3.4f; p.Twist = 2; p.Glow = 0; });
            return GunnerBuild(low, GunnerPart(
                St(0.025f, off, Ease.Out, Beat.Strike, least: 1),
                St(0.075f, swept, Ease.Out, Beat.Swing, least: 4),
                St(0.11f, With(swept, (ref Pose p) => { p.Pitch = 20; p.Lean = -3; p.Glow = 0.6f; }), Ease.Out, least: 3),
                St(0.1f, hauled, Ease.Both, Beat.Swing, least: 4),
                St(0.05f, rammed, Ease.In, Beat.Swing, least: 2),
                St(0.08f, With(rammed, (ref Pose p) => p.Drop = 3), Ease.Out, least: 2)),
                GunnerHome(rest, style, false));
        }

        // Thrown up on end, a fistful from the belt slammed in from below, and jerked down level, ready: six rounds at once.
        static Clip GunnerReload(Pose rest, HeroStyle style)
        {
            var upright = With(rest, (ref Pose p) =>
            {
                p.HandL = style == HeroStyle.Cannon ? V(-3.6f, 4.6f, 9.5f) : V(-1.6f, 5, 10); p.Yaw = 6; p.Pitch = 78; p.HandR = V(5.4f, -1.2f, 3.6f);
                p.Twist = 18; p.Drop = 2.2f; p.Lean = 0.6f; p.Nod = 0.8f; p.FootL = V(-4, 2, 0); p.FootR = V(4, -1.6f, 0); p.Arrow = 0;
            });
            var slammed = With(upright, (ref Pose p) => { p.HandR = V(0.2f, 4.8f, 9); p.HandL.U += 2; p.Pitch = 88; p.Twist = -16; p.Drop = 0; p.Hop = 1; p.Lean = -0.8f; p.Nod = -0.6f; p.Glow = 1; });
            var ready = With(GunnerHip(rest, style, 0.9f), (ref Pose p) => { p.Pitch = -6; p.Lean = 3; p.Glow = 1; p.Draw = style == HeroStyle.Bow ? 0.5f : 0; });
            return GunnerBuild(upright, GunnerPart(
                St(0.03f, With(upright, (ref Pose p) => { p.Drop = 2.8f; p.HandR.U = 3; }), least: 1),
                St(0.05f, slammed, Ease.In, Beat.Strike, least: 3),
                St(0.12f, With(slammed, (ref Pose p) => { p.Hop = 0.4f; p.HandL.U += 0.8f; }), Ease.Out, least: 3),
                St(0.07f, ready, Ease.In, Beat.Swing, least: 4),
                St(0.17f, With(ready, (ref Pose p) => { p.Drop += 0.8f; p.Pitch = 0; p.Glow = 0.8f; }), Ease.Out, least: 3)),
                GunnerHome(rest, style, false));
        }

        // The wall heaved out in front with both arms from the knees and stamped down, then crouched behind it with the
        // weapon laid over the top.
        static Clip GunnerCover(Pose rest, HeroStyle style)
        {
            var hoisted = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-6, 4.4f, 12.5f); p.HandR = V(6, 4.4f, 12.5f); p.Yaw = 78; p.Pitch = 10; p.Drop = 0.6f; p.Hop = 1.4f; p.Lean = -2; p.Nod = -0.6f;
                p.Twist = 0; p.FootL = V(-3.8f, 3.4f, 1); p.FootR = V(3.8f, -2, 0);
            });
            var stamped = With(hoisted, (ref Pose p) => { p.HandL = V(-6, 7.4f, 2.6f); p.HandR = V(6, 7.4f, 2.6f); p.Hop = 0; p.Drop = 6; p.Lean = 5; p.Nod = 1.6f; p.Pitch = -8; p.FootL = V(-4.6f, 4.6f, 0); p.FootR = V(4.6f, -4.6f, 0); });
            var over = With(GunnerAimed(rest, style, 1), (ref Pose p) => { p.Drop = 5.4f; p.Lean = 2.2f; p.Nod = 1; p.Draw = style == HeroStyle.Bow ? 0.6f : 0; p.FootL = V(-4, 4, 0); p.FootR = V(4.4f, -5, 0); });
            return GunnerBuild(hoisted, GunnerPart(
                St(0.02f, With(hoisted, (ref Pose p) => p.HandL.U = 13), least: 1),
                St(0.06f, stamped, Ease.In, Beat.Strike, least: 3),
                St(0.16f, With(stamped, (ref Pose p) => { p.Drop = 6.6f; p.Lean = 4.4f; }), Ease.Out, least: 3),
                St(0.14f, over, Ease.Both, Beat.Swing, least: 5),
                St(0.3f, With(over, (ref Pose p) => { p.Drop = 5; p.Nod = 0.6f; }), Ease.Both, least: 4)),
                GunnerHome(rest, style, false, 1.2f));
        }

        // Down on the back knee, the weapon seated into the shoulder and the breath let out. It is held far past the 0.6 s
        // the aim takes: the shot itself is another motion (GunnerLoose) that begins where this one is.
        static Pose GunnerKnelt(Pose rest, HeroStyle style) => With(GunnerAimed(rest, style, 0.6f), (ref Pose p) =>
        {
            p.Drop = 4.8f; p.Lean = 1.8f; p.Nod = 0.8f; p.FootL = V(-3.2f, 4.6f, 0); p.FootR = V(3.6f, -5.2f, 0);
        });

        static Clip GunnerSnipe(Pose rest, HeroStyle style)
        {
            var knelt = GunnerKnelt(rest, style);
            var brought = With(knelt, (ref Pose p) => { p.Pitch = 24; p.Drop = 3; p.HandL.F -= 1; p.Lean = 0.6f; });
            return GunnerBuild(brought, GunnerPart(
                St(0.09f, With(knelt, (ref Pose p) => { p.Pitch = -3; p.Drop = 5.4f; }), Ease.In, Beat.Step, least: 4),
                St(0.1f, knelt, Ease.Out, least: 2),
                St(0.34f, With(knelt, (ref Pose p) => { p.Drop = 4.4f; p.Pitch = 1.5f; }), Ease.Both, least: 3),
                St(0.34f, With(knelt, (ref Pose p) => { p.Drop = 5.1f; p.Lean = 2.3f; }), Ease.Both, least: 3)),
                GunnerHome(rest, style, false, 1.2f));
        }

        // Out of the kneel: one hard shove straight back, held low with the muzzle smoking.
        static Clip GunnerLoose(Pose rest, HeroStyle style)
        {
            var knelt = With(GunnerKnelt(rest, style), (ref Pose p) => p.Lean = 2.6f);
            var off = With(GunnerFired(knelt, style, 7, 2.6f), (ref Pose p) => { p.Drop = 4.2f; p.FootR.F -= 0.8f; });
            var up = With(off, (ref Pose p) => { p.Pitch = 11; p.Lean = -2.6f; p.Drop = 4.6f; });
            return GunnerBuild(knelt, GunnerPart(
                St(0.025f, off, Ease.Out, Beat.Strike, least: 1),
                St(0.08f, up, Ease.Out, Beat.Swing, least: 4),
                St(0.15f, With(up, (ref Pose p) => { p.Pitch = 8; p.Lean = -1.6f; p.Glow = 0.6f; }), Ease.Both, least: 3),
                St(0.14f, With(knelt, (ref Pose p) => { p.Arrow = 0; p.Draw = 0; p.Drop = 3.6f; p.Lean = 1; p.Pitch = 6; }), Ease.Both, least: 4)),
                GunnerHome(rest, style));
        }

        // Lobbed: the butt at the hip and the muzzle high, a dull thump, and then the back turned on it with the arm across
        // the eyes before it goes off.
        static Clip GunnerFlash(Pose rest, HeroStyle style)
        {
            var high = With(GunnerHip(rest, style, 0.5f), (ref Pose p) => { p.Pitch = 46; p.Lean = -0.8f; p.Nod = -0.8f; if (style == HeroStyle.Bow) p.HandR.U = 5; p.HandL.U += 1.4f; });
            var thumped = With(GunnerFired(high, style, 14, 0.8f), (ref Pose p) => { p.Drop = 3.6f; p.HandL.U -= 2; p.Lean = -1.6f; });
            var hidden = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-5, 0.6f, 4.6f); p.Yaw = 60; p.Pitch = -34; p.HandR = V(0.6f, 5.4f, 15); p.Twist = -62; p.Head = -40; p.Shut = 1; p.Nod = 1.8f;
                p.Lean = -1.6f; p.Drop = 3.4f; p.FootL = V(-3.8f, 2.6f, 0); p.FootR = V(4, -3.4f, 0);
            });
            return GunnerBuild(high, GunnerPart(
                St(0.025f, thumped, Ease.Out, Beat.Strike, least: 1),
                St(0.06f, With(thumped, (ref Pose p) => { p.Drop = 2.4f; p.Pitch -= 8; }), Ease.Out, least: 2),
                St(0.12f, hidden, Ease.Both, Beat.Swing, least: 5),
                St(0.24f, With(hidden, (ref Pose p) => { p.Drop = 4; p.Nod = 2.2f; }), Ease.Out, least: 3),
                St(0.1f, With(hidden, (ref Pose p) => { p.HandR = V(3.4f, 4.4f, 12); p.Twist = -26; p.Head = 0; p.Shut = 0; p.Nod = 0; p.Lean = 0; }), Ease.Both, least: 3)),
                GunnerHome(rest, style, false));
        }

        // Bowled underarm: the free arm swung through from behind with the whole weight stepping after it, and the fingers
        // left pointing where it rolls; then a crouch, turned half away, waiting for it.
        static Clip GunnerKeg(Pose rest, HeroStyle style)
        {
            var back = With(rest, (ref Pose p) =>
            {
                GunnerPort(ref p, style);
                p.HandL.F -= 1.4f; p.Pitch = 58; p.HandR = V(5.4f, -6.4f, 5); p.Twist = -48; p.Lean = 0.6f; p.Drop = 2.6f; p.Nod = 0.4f; p.FootL = V(-3.4f, -2.4f, 0.8f); p.FootR = V(3.4f, 1, 0);
            });
            var bowled = With(back, (ref Pose p) => { p.HandR = V(2.6f, 7.6f, 3.6f); p.Twist = 34; p.Lean = 4.6f; p.Drop = 5; p.Nod = 0.8f; p.FootL = V(-3.8f, 6, 0); p.FootR = V(4, -5, 0); });
            var after = With(bowled, (ref Pose p) => { p.HandR = V(0.6f, 8.4f, 9.6f); p.Twist = 46; p.Drop = 4; p.Lean = 4; });
            var crouched = With(rest, (ref Pose p) =>
            {
                GunnerPort(ref p, style);
                p.HandL.U += 1.4f; p.Pitch = 66; p.HandR = V(3, 3.6f, 13.4f); p.Twist = -36; p.Drop = 5; p.Lean = -0.6f; p.Nod = 1.8f; p.FootL = V(-4, 3.4f, 0); p.FootR = V(4.4f, -3.4f, 0);
            });
            return GunnerBuild(back, GunnerPart(
                St(0.02f, With(back, (ref Pose p) => { p.HandR.F -= 0.8f; p.Drop = 3; }), least: 1),
                St(0.06f, bowled, Ease.In, Beat.Strike, least: 3),
                St(0.06f, after, Ease.Out, Beat.Swing, least: 3),
                St(0.17f, With(after, (ref Pose p) => p.Lean = 3.4f), Ease.Out, least: 3),
                St(0.13f, crouched, Ease.Both, Beat.Swing, least: 4),
                St(0.18f, With(crouched, (ref Pose p) => p.Drop = 5.5f), Ease.Out, least: 2)),
                GunnerHome(rest, style, false));
        }

        // One foot stamped down and then the other, further out, and the weapon dropped level between them: it will not
        // be moved from there.
        static Clip GunnerStance(Pose rest, HeroStyle style)
        {
            var lifted = With(GunnerEase(rest, style), (ref Pose p) => { p.FootL = V(-5, 3.6f, 3.4f); p.Shift = 1.4f; p.Lean = -1.2f; p.Drop = 0; p.HandL.U += 1.6f; p.HandR.U += 1.2f; p.Pitch += 12; });
            var one = With(lifted, (ref Pose p) => { p.FootL = V(-5.4f, 3.6f, 0); p.Shift = -1.4f; p.Drop = 3.6f; p.Lean = 0.8f; });
            var other = With(one, (ref Pose p) => { p.FootR = V(5.6f, -1.6f, 3); p.Shift = -1.8f; p.Drop = 2; });
            var set = With(GunnerHip(rest, style, 1), (ref Pose p) => { p.FootL = V(-5.4f, 3.6f, 0); p.FootR = V(5.8f, -2.6f, 0); p.Drop = 5.4f; p.Lean = 3; p.Glow = 0.8f; p.Nod = 0.6f; });
            return GunnerBuild(lifted, GunnerPart(
                St(0.05f, one, Ease.In, Beat.Strike, least: 3),
                St(0.08f, With(one, (ref Pose p) => p.Drop = 3), Ease.Out, least: 2),
                St(0.08f, other, Ease.Both, Beat.Swing, least: 3),
                St(0.06f, set, Ease.In, Beat.Swing, least: 3),
                St(0.12f, With(set, (ref Pose p) => { p.Drop = 6; p.Pitch = -5; }), Ease.Out, least: 3),
                St(0.3f, With(set, (ref Pose p) => { p.Drop = 4.8f; p.Glow = 0.3f; }), Ease.Both, least: 5)),
                GunnerHome(rest, style, false, 1.2f));
        }

        // Banked off the ground from across the body, and the muzzle nodding after it: left, right, left.
        static Clip GunnerRicochet(Pose rest, HeroStyle style)
        {
            var across = With(GunnerHip(rest, style, 0.4f, -18), (ref Pose p) => { p.Pitch = -26; p.Twist += 34; p.Lean = 2.4f; p.Shift = -1.2f; p.HandL.U += 2.4f; p.HandR.U += 3; });
            var off = With(GunnerFired(across, style, 22, 1.4f), (ref Pose p) => p.Yaw = 4);
            Pose Look(float yaw, float shift) => With(GunnerEase(rest, style), (ref Pose p) =>
            {
                p.Yaw = yaw; p.Pitch = 20; p.HandL.F += 1.6f; p.Twist = yaw * -0.8f; p.Head = yaw * -0.6f; p.Shift = shift; p.Drop = 2.4f; p.Lean = 1.4f; p.Glow = 0.4f;
            });
            return GunnerBuild(across, GunnerPart(
                St(0.025f, off, Ease.Out, Beat.Strike, least: 1),
                St(0.09f, With(off, (ref Pose p) => { p.Pitch += 4; p.Lean -= 0.6f; }), Ease.Out, least: 3),
                St(0.09f, Look(34, -1.2f), Ease.Both, Beat.Swing, least: 4), St(0.05f, Look(36, -1.3f), least: 1),
                St(0.08f, Look(-30, 1.2f), Ease.Both, Beat.Swing, least: 4), St(0.05f, Look(-32, 1.3f), least: 1),
                St(0.08f, Look(26, -0.8f), Ease.Both, Beat.Swing, least: 4), St(0.06f, Look(27, -0.8f), least: 1)),
                GunnerHome(rest, style, false));
        }

        // Four seconds in one place. A fist thrown up brings the battery to the ready while the first are already going;
        // then every quarter of a second is a blow through the arms, dragged slowly from one side to the other and back
        // as the feet dig in, faster and leaning harder, until it runs dry; a held breath, and everything at once.
        static Clip GunnerBarrage(Pose rest, HeroStyle style)
        {
            var called = With(rest, (ref Pose p) =>
            {
                GunnerPort(ref p, style);
                p.Pitch = 20; p.Yaw = 6; p.HandR = V(4.2f, 1.6f, 17.5f); p.Twist = -16; p.Lean = -1.4f; p.Nod = -1; p.Drop = 1; p.FootL = V(-4, 2.6f, 0); p.FootR = V(4, -2, 0);
            });
            var brought = With(called, (ref Pose p) => { p.HandR = V(3, 6.8f, 8); p.Twist = 24; p.Lean = 3; p.Drop = 4; p.Nod = 0.4f; });
            var stages = new List<Stage>
            {
                // The order itself is the first blow: the fist thrown up on the moment of use.
                St(0.06f, With(called, (ref Pose p) => { p.HandR.U = 18.4f; p.Hop = 0.6f; }), Ease.Out, Beat.Strike, least: 2),
                St(0.09f, called, least: 2),
                St(0.05f, brought, Ease.In, Beat.Strike, least: 3),
                St(0.063f, With(brought, (ref Pose p) => p.Drop = 4.4f), Ease.Out, least: 2),
                St(0.07f, GunnerHip(rest, style, 0.5f, 22), Ease.Both, Beat.Swing, least: 3),
            };
            // One blow for every round that leaves, from the third on: a sixth of a second each.
            const int shots = 20;
            for (int i = 0; i < shots; i++)
            {
                float along = i / (shots - 1f), yaw = 22 * MathF.Cos(along * 3 * MathF.PI);
                var held = With(GunnerHip(rest, style, 0.5f + 0.5f * along, yaw), (ref Pose p) => { p.Lean = 1.8f + 2.4f * along; p.Drop += 1.6f * along; p.Twist -= yaw * 0.5f; p.Glow = 0.4f + 0.4f * along; });
                var off = GunnerFired(held, style, 2 + 3 * along, 0.5f + 0.7f * along);
                stages.Add(St(0.025f, off, Ease.Out, i % 2 == 0 ? Beat.Strike : Beat.Swing, least: 1));
                stages.Add(St(0.055f, With(off, (ref Pose p) => { p.Pitch *= 0.6f; p.Lean += 0.6f; }), Ease.Out, least: 1));
                stages.Add(St(0.0867f, held, Ease.Both, least: 2));
            }
            var empty = With(GunnerHip(rest, style, 1), (ref Pose p) => { p.Drop = 5.6f; p.Lean = 4; p.Nod = 1.4f; p.Glow = 1; });
            var all = With(GunnerFired(empty, style, 14, 2.8f), (ref Pose p) => { p.Drop = 2.4f; p.Lean = -4.6f; p.Nod = -0.6f; p.FootR = V(4.8f, -6.4f, 0); });
            stages.Add(St(0.1f, empty, Ease.Both, least: 3));
            stages.Add(St(0.08f, With(empty, (ref Pose p) => p.Drop = 6), least: 1));
            stages.Add(St(0.03f, all, Ease.Out, Beat.Strike, least: 1));
            stages.Add(St(0.1f, With(all, (ref Pose p) => { p.Lean = -4.8f; p.Pitch += 2; p.Drop = 3.4f; }), Ease.Out, least: 4));
            stages.Add(St(0.4f, With(all, (ref Pose p) => { p.Lean = -2.4f; p.Pitch -= 6; p.Drop = 3; p.Glow = 0.5f; }), Ease.Both, least: 5));
            return GunnerBuild(called, stages.ToArray(), GunnerHome(rest, style, true, 1.3f));
        }

        // The one that decides it, and it begins with nothing: the weapon let down, the head bowed, one breath. Then it
        // comes up slowly, the feet going out under it, and stops, and does not move at all.
        static Pose GunnerDead(Pose rest, HeroStyle style) => With(GunnerAimed(rest, style, 1), (ref Pose p) =>
        {
            p.FootL = V(-5, 6, 0); p.FootR = V(5, -6, 0); p.Drop = 6; p.Lean = 3; p.Nod = 1.2f; p.Glow = 0.8f;
        });

        static Clip GunnerDecisive(Pose rest, HeroStyle style)
        {
            var bowed = With(GunnerEase(rest, style), (ref Pose p) =>
            {
                p.HandL = style == HeroStyle.Cannon ? V(-5, 4, 5.6f) : V(-2.6f, 5, 5); p.HandR = style == HeroStyle.Cannon ? V(-0.6f, 2, 6) : V(2.6f, 2.6f, 7);
                p.Yaw = 4; p.Pitch = -46; p.Nod = 2.2f; p.Shut = 1; p.Lean = 0.8f; p.Drop = 1.2f; p.Twist = -8; p.Arrow = 1;
            });
            var dead = GunnerDead(rest, style);
            return GunnerBuild(bowed, GunnerPart(
                St(0.1f, With(bowed, (ref Pose p) => { p.Drop = 2; p.Nod = 2.6f; }), Ease.Out, Beat.Step, least: 2),
                St(0.2f, With(bowed, (ref Pose p) => { p.Drop = 0.6f; p.Nod = 1.8f; }), Ease.Both, least: 3),
                St(0.36f, With(dead, (ref Pose p) => { p.Drop = 5.2f; p.Pitch = 3; p.Lean = 2.2f; }), Ease.Both, Beat.Step, least: 9),
                St(0.12f, dead, Ease.Out, least: 3),
                St(1.1f, With(dead, (ref Pose p) => { p.Drop = 6.4f; p.Lean = 3.4f; p.Glow = 1; }), Ease.Both, least: 5)),
                GunnerHome(rest, style, false, 1.4f));
        }

        // And it goes: driven straight back along the floor with the back foot digging in and the long barrel hardly lifting,
        // down on one knee with it smoking, and after a long look the empty thrown out over the shoulder.
        static Clip GunnerLooseBig(Pose rest, HeroStyle style)
        {
            var dead = With(GunnerDead(rest, style), (ref Pose p) => { p.Drop = 6.6f; p.Lean = 3.6f; });
            var off = With(GunnerFired(dead, style, 8, 3.4f), (ref Pose p) => { p.Drop = 4.4f; p.Lean = -2.6f; p.FootR = V(5, -7, 0); });
            var flung = With(off, (ref Pose p) => { p.Pitch = 15; p.Lean = -4.4f; p.Drop = 4.2f; p.Nod = -0.4f; p.FootL = V(-4.8f, 6.6f, 0); p.FootR = V(5, -8, 0); });
            var knelt = With(rest, (ref Pose p) =>
            {
                p.HandL = V(-3, 5.4f, 7.4f); p.HandR = style == HeroStyle.Bow ? V(5, -2, 4) : V(2, 2.6f, 6); p.Yaw = 8; p.Pitch = 26; p.Twist = -14; p.Drop = 6; p.Lean = 1.6f; p.Nod = 0.6f; p.Glow = 0.8f;
                p.FootL = V(-4, 5, 0); p.FootR = V(4.2f, -5.6f, 0);
            });
            var tossed = With(knelt, (ref Pose p) => { p.HandR = V(6.4f, -4, 12.6f); p.Pitch = 34; p.Twist = -34; p.Drop = 4.4f; p.Lean = 0; p.Glow = 0.2f; });
            return GunnerBuild(dead, GunnerPart(
                St(0.025f, off, Ease.Out, Beat.Strike, least: 1),
                St(0.09f, flung, Ease.Out, Beat.Swing, least: 5),
                St(0.16f, With(flung, (ref Pose p) => { p.Pitch = 12; p.Lean = -3.8f; }), Ease.Out, least: 3),
                St(0.16f, knelt, Ease.In, Beat.Swing, least: 5),
                St(0.44f, With(knelt, (ref Pose p) => { p.Drop = 6.6f; p.Pitch = 22; }), Ease.Both, least: 4),
                St(0.09f, tossed, Ease.Both, Beat.Swing, least: 4),
                St(0.12f, With(tossed, (ref Pose p) => p.HandR.U = 12), Ease.Out, least: 2)),
                GunnerHome(rest, style, true, 1.2f));
        }

        // ---- The coat and the belts ----

        static readonly Rgba GunnerHide = new Rgba(74, 50, 44), GunnerHideLight = new Rgba(112, 76, 60), GunnerHideDark = new Rgba(48, 32, 34),
            GunnerStrap = new Rgba(134, 88, 52), GunnerBrass = new Rgba(240, 196, 96), GunnerBrassDark = new Rgba(176, 120, 52);

        // A heavy coat's skirts, split behind and hanging wide over the legs, and two cartridge belts crossed over the chest
        // with a powder flask on the right hip. The skirts widen the figure at the bottom as the ranger's quiver sharpens
        // it at the top. Asked for with a sword as well (Wears): it belongs to the class and not to the gun.
        static partial void GunnerWear(HeroGear gear, in Rig rig, Pose pose, List<(float Depth, int Order, PixelImage Image)> layers)
        {
            float wide = 2 * ShoulderWide;
            float rx = (rig.ShoulderR.X - rig.ShoulderL.X) / wide, ry = (rig.ShoulderR.Depth - rig.ShoulderL.Depth) / wide;
            float fx = -ry, fy = rx;
            float mx = (rig.ShoulderR.X + rig.ShoulderL.X) / 2, my = (rig.ShoulderR.Y + rig.ShoulderL.Y) / 2;
            (float X, float Y, float Away) At(float side, float down, float ahead)
            {
                float gx = rx * side + fx * ahead, gy = ry * side + fy * ahead;
                return (mx + gx, my + down - gy * BodyDepth, gy);
            }

            // The skirts: panels round the hips from one front edge round the back to the other, each a strip that flares
            // and is thrown out behind by whatever the trunk leans into.
            const int panels = 9;
            float hem = MathF.Min(6.4f, FeetY - 1.2f - (my + 4.4f)), flung = Math.Max(-1.6f, Math.Min(2.2f, (pose.Lean + pose.Hop) * 0.35f));
            var behind = new PixelImage(Size, Size);
            var before = new PixelImage(Size, Size);
            for (int i = 0; i < panels; i++)
            {
                // From the right front edge (55 degrees off straight ahead) round the back.
                float round = (55 + 250f * i / (panels - 1)) * Deg, side = MathF.Sin(round), ahead = MathF.Cos(round);
                float flare = 1.35f + (i % 2 == 0 ? 0.12f : 0);
                var top = At(side * 3.5f, 4.2f, ahead * 2.4f);
                var low = At(side * 3.5f * flare, 4.4f + hem, ahead * 2.4f * flare - flung);
                var image = low.Away > 0.4f ? behind : before;
                bool edge = i == 0 || i == panels - 1, split = i == panels / 2;
                var colour = split ? GunnerHideDark : edge || i % 3 == 1 ? GunnerHideLight : GunnerHide;
                Line(image, top.X, top.Y, low.X, low.Y, split ? 0.5f : 0.95f, colour);
                Dot(image, low.X, low.Y, edge ? GunnerStrap : GunnerHideDark);
            }
            // Orders under nothing: on the body, and under the weapon and the arms.
            layers.Add((Behind + 3, -4, behind));
            layers.Add((0, -3, before));

            // The belts, over the chest and over the back alike; brass only on the front of them.
            var belts = new PixelImage(Size, Size);
            bool any = false;
            for (int cross = -1; cross <= 1; cross += 2)
                for (int face = -1; face <= 1; face += 2)
                {
                    var high = At(cross * 3, -0.4f, face * 1.6f);
                    var low = At(-cross * 3, 4.4f, face * 1.6f);
                    if ((high.Away + low.Away) / 2 > 0.3f) continue;
                    any = true;
                    Thin(belts, high.X, high.Y, low.X, low.Y, GunnerStrap);
                    if (face < 0) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        float along = 0.15f + 0.35f * k;
                        Dot(belts, high.X + (low.X - high.X) * along, high.Y + (low.Y - high.Y) * along, cross > 0 ? GunnerBrass : GunnerBrassDark);
                    }
                }
            if (any) layers.Add((0, -2, belts));

            // A pale strap over each instep, so which foot is down reads under the skirts.
            var boots = new PixelImage(Size, Size);
            foreach (var foot in new[] { rig.FootR, rig.FootL })
            {
                Dot(boots, foot.X, foot.Y - 1, GunnerStrap);
                Dot(boots, foot.X + (rig.Toe == 0 ? 1 : rig.Toe), foot.Y - 1, GunnerStrap);
            }
            layers.Add((0, -1, boots));

            var flask = At(4, 5.4f, -0.4f);
            var horn = new PixelImage(Size, Size);
            Dot(horn, flask.X, flask.Y, GunnerBrassDark);
            Dot(horn, flask.X, flask.Y + 1, GunnerBrass);
            Dot(horn, flask.X + (rx >= 0 ? 1 : -1), flask.Y + 1, GunnerBrassDark);
            layers.Add((flask.Away > 0.5f ? Behind + 3.5f : 0, -1, horn));

            // One dark line between the cheek and the barrel laid along it: without it the two were one pale shape.
            if (gear.Kind == HeroWeapon.None || rig.HeadLook == Look.Up || rig.WeaponDepth > Behind || pose.Empty >= 0.99f) return;
            var gun = new PixelImage(Size, Size);
            Weapon(gun, gear, rig.Grip.X, rig.Grip.Y, rig.WayX, rig.WayY, rig.Reach, pose, rig.NockX, rig.NockY);
            var cheek = new PixelImage(Size, Size);
            int left = HeadX + rig.HeadDx + 1, chin = HeadY + rig.HeadDy + 7;
            for (int y = chin - 4; y <= chin; y++)
                for (int x = left; x < left + 10; x++)
                    if (x >= 0 && x < Size && y >= 0 && y + 1 < Size && gun[x, y + 1].A > 0 && gun[x, y].A == 0) cheek[x, y] = GunnerHideDark;
            layers.Add((rig.WeaponDepth, -1, cheek));
        }
    }
}
