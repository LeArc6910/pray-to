using System;
using static Game.Client.Joint;

namespace Game.Client
{
    // Its blows, as stances about the moment each lands (Tell). No two have the same outline when they do: one shoulder
    // forward for the claws, a C for its tail, a swollen breast and a long neck for its breath, folded and head first for
    // the dive, spread wide for the plunge, its forefeet hauling for the light it draws, its neck held out ahead of a trunk that hauls back
    // for the chain, all about the breast for its heart, up and down for the meteors, shut and then thrown open for the nova.
    // Where a blow is at its furthest it is held there a moment (Held).
    sealed partial class DragonMotion
    {
        const float Held = 0.1f;

        // A mark shown: this blow of its attack lands so many seconds from now, off to that side of where it faces.
        public void Tell(string beat, int run, float lands, float way)
        {
            float at = _clock + lands, lead = MathF.Max(0.3f, lands);
            float aim = Aim(way);
            var before = _keys.Count;
            _blows++;
            _lead = Lead.Body;
            switch (beat)
            {
                case "left_paw":
                case "right_paw":
                {
                    int foot = beat == "left_paw" ? 0 : 1, other = 1 - foot;
                    float s = foot == 0 ? 1 : -1;
                    bool rakes = foot == 1;
                    _lead = Lead.Paw;
                    // Its weight goes over to the other foot and that shoulder comes up; the paw is drawn in under its breast and back, and
                    // the other wing and its tail go out against it.
                    var shift = Foot(One(Of((Roll, -7 * s), (Aside, -0.25f * s), (Ahead, -0.35f), (Bend, -7 * s), (HeadUp, 4.6f), (HeadAhead, 4.6f), (HeadSide, -0.7f * s), (HeadYaw, aim * 0.6f + 8 * s), (HeadPitch, -14), (TailRoot, 16 * s)), other, 56, 14, 0.9f, 36, 40, 0.6f), foot, -0.35f, -0.35f, 0.8f);
                    var raised = Foot(One(Of((Roll, -14 * s), (Pitch, 6), (Aside, -0.4f * s), (Ahead, -0.5f), (Bend, -14 * s), (HeadUp, 5.0f), (HeadAhead, 4.2f), (HeadSide, -1.2f * s), (HeadPitch, -20), (HeadYaw, aim + 16 * s), (Jaw, 14), (TailRoot, 34 * s), (TailOn, 40 * s)), other, 70, 4, 1, 30, 46, 0.55f), foot, 0.2f, rakes ? 0.42f : 1.12f, rakes ? 3.3f : 2.35f);
                    var held = raised.Copy();
                    held[FootA0 + foot * 3] = rakes ? 0.55f : -0.15f;
                    held[FootU0 + foot * 3] = rakes ? 3.8f : 2.45f;
                    held[FootS0 + foot * 3] = rakes ? 0.45f : 1.55f;
                    held[Roll] = -16 * s;
                    held[Pitch] = 7.5f;
                    // Out and round, open, before it: the first right across it; the second further ahead, to be dragged back.
                    var swung = Foot(One(Of((Roll, 2 * s), (Pitch, -1), (Ahead, 0.1f), (Bend, 4 * s), (HeadUp, 4.6f), (HeadAhead, 4.6f), (HeadSide, -1.0f * s), (HeadPitch, -16), (HeadYaw, aim + 10 * s), (Jaw, 26), (TailRoot, 6 * s), (TailOn, 30 * s)), other, 52, 14, 1, 44, 30, 0.8f), foot, rakes ? 2.2f : 1.7f, rakes ? 0.32f : 1.1f, rakes ? 2.3f : 1.15f);
                    var struck = Foot(One(Of((Roll, 11 * s), (Pitch, -6), (Ahead, 0.4f), (Aside, 0.2f * s), (Bend, 11 * s), (HeadUp, 4.0f), (HeadAhead, 5.0f), (HeadSide, -0.9f * s), (HeadPitch, -20), (HeadYaw, aim * 0.6f + 6 * s), (Jaw, 34), (TailRoot, -26 * s), (TailOn, -14 * s), (TailLift, 8)), other, 30, 30, 0.9f, 14, 30, 0.95f), foot, rakes ? 2.3f : 1.9f, rakes ? 0.1f : -0.1f, 0);
                    var through = struck.Copy();
                    through[FootA0 + foot * 3] = rakes ? 1.3f : 1.6f;
                    through[FootS0 + foot * 3] = rakes ? 0.05f : -0.85f;
                    through[Ahead] = rakes ? -0.1f : 0.5f;
                    through[Roll] = (rakes ? 8 : 14) * s;
                    through[HeadUp] = 3.7f;
                    Put(at - lead * 0.74f, shift, Sway.Both);
                    Put(at - lead * 0.4f, raised, Sway.Both);
                    Put(at - 0.14f, held, Sway.Both);
                    Put(at - 0.065f, swung, Sway.Both);
                    Put(at, struck, Sway.Both);
                    Put(at + 0.06f, struck, Sway.Both);
                    Put(at + 0.16f, through, Sway.Out);
                    Put(at + 0.4f, Blend(through, DragonPose.Guard(), 0.4f), Sway.Both);
                    Put(at + 0.85f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "both_paw":
                {
                    // The last, and all of its weight: brace low and spring forward, both paws landing under its breast.
                    var low = Wings(Of((Pitch, -5), (Ahead, -0.6f), (Up, -0.5f), (HeadUp, 3.2f), (HeadAhead, 4.7f), (HeadPitch, -14), (HeadYaw, aim), (TailLift, 8), (Breath, 1.4f)), 26, 50, 0.5f);
                    var up = Wings(Of((Pitch, 8), (Ahead, -0.36f), (HeadUp, 5.6f), (HeadAhead, 4.1f), (HeadPitch, -6), (HeadYaw, aim), (Jaw, 24), (Breath, 2), (TailLift, -4)), 76, 10, 1);
                    Foot(up, 0, -0.1f, 0.18f, 0);
                    Foot(up, 1, -0.1f, 0.18f, 0);
                    var top = up.Copy();
                    top[Pitch] = 9;
                    top[Ahead] = 0.1f;
                    top[FootA0] = top[FootA1] = 0.85f;
                    top[FootU0] = top[FootU1] = 1.25f;
                    var down = Wings(Of((Pitch, -13), (Ahead, 0.8f), (Up, -0.45f), (HeadUp, 2.6f), (HeadAhead, 5.9f), (HeadPitch, -14), (HeadYaw, aim * 0.4f), (Jaw, 42), (TailLift, 26), (Breath, -0.8f)), -8, 30, 1);
                    Foot(down, 0, 1.5f, 0.5f, 0);
                    Foot(down, 1, 1.5f, 0.5f, 0);
                    var springs = down.Copy();
                    springs[Up] = 0.05f;
                    springs[Pitch] = -7;
                    springs[HeadUp] = 3.4f;
                    Put(at - lead * 0.68f, low, Sway.Both);
                    Put(at - 0.24f, up, Sway.Both);
                    Put(at - 0.1f, top, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.14f, With(down, (Up, -0.76f), (HeadUp, 2.15f)), Sway.Out);
                    Put(at + 0.32f, springs, Sway.Both);
                    Put(at + 0.6f, Blend(down, DragonPose.Guard(), 0.35f), Sway.Both, true);
                    Put(at + 1.25f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "lash":
                case "lash2":
                {
                    float s = beat == "lash" ? 1 : -1;
                    _lead = Lead.Tail;
                    // Its fore end twists the other way and its haunches with that, and its tail winds up behind it, tighter and tighter; then its
                    // haunches go, the root of its tail after them, the middle, and the tip last: past where it struck, and back.
                    var wind = Wings(Of((Bend, 16 * s), (Roll, 5 * s), (TailRoot, 58 * s), (TailOn, 62 * s), (TailCurl, 48 * s), (TailLift, 9), (HeadYaw, 50 * s), (HeadSide, 1.2f * s), (HeadAhead, 4.8f), (HeadUp, 4.3f), (Jaw, 12)), 48, 34, 0.7f);
                    var wound = wind.Copy();
                    wound[TailRoot] = 78 * s;
                    wound[TailOn] = 80 * s;
                    wound[TailCurl] = 68 * s;
                    wound[Bend] = 26 * s;
                    wound[Roll] = 8 * s;
                    wound[Up] = -0.3f;
                    wound[HeadYaw] = 38 * s;
                    wound[HeadSide] = 0.35f * s;
                    wound[Aside] = -0.36f * s;
                    wound[HeadUp] = 3.7f;
                    var through = Wings(Of((Bend, -12 * s), (Roll, -3 * s), (TailRoot, 0), (TailOn, 58 * s), (TailCurl, 84 * s), (TailLift, 5), (HeadYaw, 24 * s), (HeadSide, 0.3f * s), (Jaw, 28)), 40, 40, 0.85f);
                    var past = One(Of((Bend, -24 * s), (Roll, -8 * s), (TailRoot, -74 * s), (TailOn, -44 * s), (TailCurl, 14 * s), (TailLift, 4), (HeadYaw, -46 * s), (HeadSide, -1.1f * s), (HeadUp, 5.0f), (Jaw, 22)), s > 0 ? 0 : 1, 56, 20, 0.95f, 24, 46, 0.7f);
                    var whipped = past.Copy();
                    whipped[TailRoot] = -70 * s;
                    whipped[TailOn] = -84 * s;
                    whipped[TailCurl] = -74 * s;
                    var back = past.Copy();
                    back[TailRoot] = -46 * s;
                    back[TailOn] = -40 * s;
                    back[TailCurl] = -26 * s;
                    back[Bend] = -14 * s;
                    Put(at - lead * 0.52f, wind, Sway.Both);
                    Put(at - 0.18f, wound, Sway.Both);
                    Put(at - 0.02f, through, Sway.Both);
                    Put(at + 0.1f, past, Sway.Out);
                    Put(at + 0.22f, whipped, Sway.Out);
                    Put(at + 0.42f, back, Sway.Both, true);
                    Put(at + 1.0f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "spike":
                case "rim2":
                {
                    // The tail over its back, and flat on the ground.
                    bool small = beat == "rim2";
                    float side = small ? -1 : 1;
                    _lead = Lead.Tail;
                    var over = Wings(Of((TailLift, small ? 44 : 60), (TailOn, 10 * side), (TailCurl, 30 * side), (Pitch, -8), (Up, small ? -0.1f : -0.3f), (Ahead, 0.3f), (HeadUp, 3.0f), (HeadYaw, 36 * side), (HeadSide, 0.9f * side), (Jaw, 12)), small ? 46 : 60, 26, 0.8f);
                    var flat = Wings(Of((TailLift, -9), (TailOn, 4 * side), (TailCurl, 2), (Pitch, 7), (Up, -0.3f), (Ahead, -0.3f), (HeadUp, 5.2f), (HeadYaw, 18 * side), (Jaw, 34)), 12, 40, 0.95f);
                    var springs = flat.Copy();
                    springs[TailLift] = small ? 7 : 13;
                    springs[TailCurl] = 34 * side;
                    springs[Up] = 0;
                    Put(at - lead * 0.45f, Blend(over, DragonPose.Guard(), 0.35f), Sway.Both);
                    Put(at - 0.22f, over, Sway.Out);
                    Put(at - 0.13f, over, Sway.Both);
                    Put(at, flat, Sway.In);
                    Put(at + 0.07f, flat, Sway.Both);
                    Put(at + 0.18f, springs, Sway.Out);
                    Put(at + 0.32f, flat, Sway.In, true);
                    Put(at + 0.95f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "neck":
                {
                    // Its breast fills and its neck goes back over it with its wings held up; then its head goes out along the ground after
                    // its own fire, the rest of it pushed back by that and its tail out against its head.
                    _lead = Lead.Head;
                    if (run == 0)
                    {
                        var draw = Wings(Of((HeadAhead, 3.9f), (HeadUp, 5.6f), (HeadPitch, 2), (HeadYaw, aim * 0.6f), (HeadSide, 0.9f * MathF.Sin(aim * MathF.PI / 180)), (Pitch, 7), (Breath, 2.2f), (Ahead, -0.4f), (Jaw, 9), (TailLift, 4)), 62, 26, 0.85f);
                        var full = draw.Copy();
                        full[Breath] = 3.6f;
                        full[HeadAhead] = 3.4f;
                        full[HeadUp] = 6.1f;
                        full[HeadPitch] = -6;
                        full[Pitch] = 10;
                        full[Ahead] = -0.7f;
                        Put(at - lead * 0.52f, draw, Sway.Both);
                        Put(at - 0.24f, full, Sway.Both);
                        Put(at - 0.15f, full, Sway.Both);
                    }
                    var sweep = Wings(Of((HeadAhead, 5.9f), (HeadUp, 4.0f), (HeadPitch, 16), (HeadYaw, aim), (HeadSide, 3.0f * MathF.Sin(aim * MathF.PI / 180)), (HeadRoll, aim * 0.12f), (Bend, aim * 0.12f), (Pitch, -4), (Ahead, -0.15f - 0.05f * run), (Jaw, 40), (Breath, 1.7f - run * 0.35f), (TailRoot, -aim * 0.45f), (TailOn, 20 - aim * 0.3f)), 44, 36, 0.92f);
                    Put(at, sweep, run == 0 ? Sway.In : Sway.Both);
                    // The muzzle stays on aim while the breast absorbs the pressure.
                    var recoil = With(sweep, (Ahead, sweep[Ahead] - 0.35f), (HeadAhead, 6.25f), (Up, -0.16f), (HeadUp, 4.16f), (TailLift, 10));
                    Put(at + 0.12f, recoil, Sway.Out, run != 0);
                    Put(at + 0.2f, sweep, Sway.Both, true);
                    // It has none left: its head comes down with its own weight, and its breast is flat.
                    var spent = Wings(Of((HeadAhead, 5.3f), (HeadUp, 3.1f), (HeadPitch, -18), (HeadYaw, aim * 0.5f), (HeadSide, 0.9f * MathF.Sin(aim * MathF.PI / 180)), (Jaw, 16), (Breath, -1.4f), (Pitch, -4), (Up, -0.2f)), 28, 36, 0.75f);
                    Put(at + 0.5f, spent, Sway.Both, true);
                    Put(at + 1.05f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "ember":
                {
                    // A stamp, and the embers it left burst.
                    _lead = Lead.Paw;
                    var up = Foot(One(Of((Roll, 9), (Aside, 0.2f), (HeadUp, 5.0f), (HeadAhead, 4.7f), (HeadSide, 0.5f), (Pitch, 5), (Jaw, 10), (TailRoot, -12)), 0, 52, 20, 0.85f, 38, 36, 0.7f), 1, 0.3f, 0.1f, 1.6f);
                    var down = Foot(Of((Roll, -6), (HeadUp, 3.4f), (HeadPitch, -16), (Pitch, -7), (Up, -0.25f), (Jaw, 20), (TailLift, 8)), 1, 0.35f, 0.1f, 0);
                    Put(at - 0.24f, up, Sway.Both);
                    Put(at - 0.12f, up, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.08f, down, Sway.Both, true);
                    Put(at + 0.6f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "puff":
                {
                    // What it has left, spat: its neck drawn in low and to a side like a snake's, a snap of it forward, and the kick of that
                    // throws it back on its haunches.
                    _lead = Lead.Head;
                    var coil = Wings(Of((HeadAhead, 3.4f), (HeadUp, 3.9f), (HeadPitch, -12), (HeadSide, -1.1f), (HeadYaw, aim + 18), (Pitch, -2), (Up, -0.4f), (Ahead, 0.2f), (Breath, 2.8f), (Jaw, 10)), 30, 50, 0.5f);
                    var spit = Wings(Of((HeadAhead, 6.7f), (HeadUp, 3.5f), (HeadPitch, 2), (HeadYaw, aim), (Pitch, 1), (Ahead, 0.3f), (Breath, -0.8f), (Jaw, 48), (TailLift, 4)), 50, 40, 0.8f);
                    var kicked = Wings(Of((HeadAhead, 5.0f), (HeadUp, 5.3f), (HeadPitch, 14), (HeadYaw, aim), (Pitch, 8), (Ahead, -0.7f), (Breath, -1), (Jaw, 34), (TailLift, -4)), 60, 20, 0.9f);
                    Put(at - lead * 0.45f, coil, Sway.Both);
                    Put(at - 0.12f, coil, Sway.Both);
                    Put(at, spit, Sway.In);
                    Put(at + 0.07f, spit, Sway.Both);
                    Put(at + 0.26f, kicked, Sway.Out);
                    Put(at + 0.5f, Blend(kicked, DragonPose.Guard(), 0.3f), Sway.Both, true);
                    Put(at + 1.1f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "maw":
                case "maw2":
                case "maw3":
                {
                    // Its heart's fire: its breast swells until it stands open, its wings held out behind that; it gives all of that at once, sinks in
                    // on itself, and its head is thrown up by it.
                    float k = beat == "maw" ? 0.75f : beat == "maw2" ? 0.95f : 1.25f;
                    _lead = Lead.Breast;
                    var draw = Wings(Of((HeadAhead, 4.0f), (HeadUp, 5.0f), (HeadPitch, -16), (HeadYaw, aim), (Pitch, 6 + 4 * k), (Up, 0.1f), (Ahead, -0.4f * k), (Breath, 2.2f + 1.4f * k), (Jaw, 10)), 44 + 18 * k, 12, 1);
                    Foot(draw, 0, 0.1f, -0.3f, 0);
                    Foot(draw, 1, 0.1f, -0.3f, 0);
                    var blow = Wings(Of((HeadAhead, 5.8f), (HeadUp, 3.4f), (HeadPitch, -10), (HeadYaw, aim), (Pitch, -3 - 5 * k), (Ahead, 0.4f * k), (Up, -0.3f * k), (Breath, -1.8f * k), (Jaw, 46), (TailLift, 8 + 8 * k)), 14 - 14 * k, 34, 1);
                    Foot(blow, 0, 0.35f, 0.4f, 0);
                    Foot(blow, 1, 0.35f, 0.4f, 0);
                    var thrown = Wings(Of((HeadAhead, 4.6f), (HeadUp, 5.4f + 0.5f * k), (HeadPitch, 20), (HeadYaw, aim * 0.6f), (Pitch, 1), (Up, -0.1f), (Breath, -0.8f), (Jaw, 34), (TailLift, 4)), 26, 34, 0.9f);
                    Put(at - lead * 0.52f, Blend(DragonPose.Guard(), draw, 0.7f), Sway.Both);
                    Put(at - 0.22f, draw, Sway.Both);
                    Put(at - 0.13f, draw, Sway.Both);
                    Put(at, blow, Sway.In);
                    Put(at + Held, blow, Sway.Both);
                    Put(at + 0.32f, thrown, Sway.Both, true);
                    Put(at + 1.05f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "beat1":
                case "beat2":
                case "beat3":
                case "beat4":
                {
                    // Its open heart: its breast draws in with its paws, and beats like a drum, harder each time: what holds on to that is thrown
                    // out from it, its wings at once, its head back after them, and its tail last.
                    float k = beat == "beat1" ? 0.65f : beat == "beat2" ? 0.85f : beat == "beat3" ? 1.05f : 1.3f;
                    _lead = Lead.Breast;
                    var draw = Wings(Of((HeadAhead, 4.7f), (HeadUp, 4.6f - 0.5f * k), (HeadPitch, -22), (Pitch, -2 * k), (Up, -0.35f * k), (Breath, -1.8f * k), (Jaw, 8)), 26, 44, 0.75f - 0.2f * k);
                    Foot(draw, 0, 0.1f, -0.3f * k, 0);
                    Foot(draw, 1, 0.1f, -0.3f * k, 0);
                    var beats = Wings(Of((HeadAhead, 4.5f - 0.4f * k), (HeadUp, 5.4f + 0.6f * k), (HeadPitch, 14 * k), (Pitch, 7 * k), (Up, 0.18f * k), (Breath, 2.4f + 1.4f * k), (Jaw, 20 + 16 * k), (TailLift, 9 * k)), 44 + 12 * k, 20 - 8 * k, 1);
                    Foot(beats, 0, 0.2f, 0.35f * k, 0);
                    Foot(beats, 1, 0.2f, 0.35f * k, 0);
                    Put(at - 0.26f, draw, Sway.Both);
                    Put(at - 0.12f, draw, Sway.Both);
                    Put(at, beats, Sway.In);
                    Put(at + 0.08f, beats, Sway.Both);
                    // A smaller second pulse stays in the rib cage.
                    Put(at + 0.17f, With(beats, (Breath, -0.4f * k), (Up, -0.14f * k)), Sway.Both);
                    Put(at + 0.26f, With(Blend(beats, draw, 0.35f), (Breath, 1.85f * k)), Sway.Out);
                    Put(at + 0.38f, Blend(beats, draw, 0.65f), Sway.Both, true);
                    Put(at + 0.75f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "draw":
                case "pull":
                case "pull2":
                case "pull3":
                {
                    // It takes hold of the light with a paw and its jaws, and hauls: that paw to its breast and all of it back on its haunches, further
                    // each time; its tail only comes after.
                    int n = beat == "draw" ? 0 : beat == "pull" ? 1 : beat == "pull2" ? 2 : 3, foot = n % 2;
                    float s = foot == 0 ? 1 : -1;
                    var reach = Foot(Wings(Of((HeadAhead, 6.1f), (HeadUp, 5.0f), (HeadPitch, 6), (HeadYaw, 8 * s), (HeadSide, 0.4f * s), (Jaw, 32), (Breath, 0.2f), (Ahead, 0.35f), (Pitch, 2), (Roll, -5 * s), (TailRoot, 10 * s), (TailLift, 8)), 58, 10, 1), foot, 1.6f, 0.1f, 1.2f);
                    var hauled = Foot(Wings(Of((HeadAhead, 3.7f - 0.1f * n), (HeadUp, 4.5f - 0.2f * n), (HeadPitch, -20 - 3 * n), (HeadYaw, -6 * s), (HeadSide, -0.3f * s), (Jaw, 20), (Breath, 2.6f + 0.35f * n), (Ahead, -0.85f - 0.2f * n), (Pitch, 7 + 2.4f * n), (Up, -0.3f - 0.1f * n), (Roll, 4 * s), (TailRoot, -16 * s), (TailLift, -2)), 30 - 4 * n, 34, 0.85f), foot, 0.1f, -0.25f, 0.15f);
                    if (n == 0) Put(at - lead * 0.6f, Blend(DragonPose.Guard(), reach, 0.6f), Sway.Both);
                    Put(at - (n == 0 ? 0.36f : 0.28f), reach, Sway.Both);
                    Put(at - 0.2f, reach, Sway.Both);
                    Put(at, hauled, Sway.In);
                    var strains = hauled.Copy();
                    strains[Ahead] -= 0.12f;
                    strains[FootU0 + foot * 3] = 0;
                    strains[FootA0 + foot * 3] = -0.24f;
                    strains[Aside] = -0.22f * s;
                    strains[WingBack0 + foot * 3] += 12 + 3 * n;
                    strains[Pitch] += 1;
                    Put(at + 0.14f, strains, Sway.Out);
                    Put(at + 0.85f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "draw2":
                {
                    // The last and the longest, both paws in it; and it lets all of that go at once, thrown forward by what it was hauling at.
                    var hauled = Wings(Of((HeadAhead, 3.4f), (HeadUp, 4.3f), (HeadPitch, -30), (Jaw, 14), (Breath, 3.8f), (Ahead, -1.3f), (Pitch, 13), (Up, -0.6f), (TailLift, -6)), 20, 44, 0.75f);
                    Foot(hauled, 0, -0.1f, -0.35f, 0);
                    Foot(hauled, 1, -0.1f, -0.35f, 0);
                    var lets = Wings(Of((HeadAhead, 6.4f), (HeadUp, 4.2f), (HeadPitch, 4), (Jaw, 50), (Breath, -1), (Pitch, -8), (Ahead, 0.8f), (TailLift, 18)), 34, 6, 1);
                    Foot(lets, 0, 1.0f, 0.35f, 0);
                    Foot(lets, 1, 1.0f, 0.35f, 0);
                    Put(at - MathF.Min(0.46f, lead * 0.5f), hauled, Sway.Both);
                    Put(at - 0.14f, With(hauled, (Ahead, -1.45f), (Pitch, 14.5f)), Sway.Both);
                    Put(at, lets, Sway.In);
                    Put(at + 0.13f, lets, Sway.Both);
                    Put(at + 0.4f, Blend(lets, DragonPose.Guard(), 0.35f), Sway.Both, true);
                    Put(at + 1.1f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "dive":
                {
                    // Down on its haunches, one stroke, and up; it hangs there, goes over head first with its tail still up behind it, and drops with
                    // its wings shut. Just off the ground they are thrown wide, and its breast goes down on it all the same.
                    float leaves = MathF.Max(_clock + 0.05f, at - lead + 0.3f), air = at - leaves, deep = MathF.Min(run, 1), s = run % 2 == 0 ? 1 : -1;
                    var crouch = Wings(Of((Up, -0.75f), (Pitch, 5), (HeadUp, 2.7f), (HeadAhead, 4.9f), (HeadPitch, 6), (HeadYaw, aim * 0.6f), (TailLift, 4), (Breath, 1.4f)), 78, 12, 1);
                    var leap = Flown(24, 4.8f, 5.6f, 8, -8, 26, -22);
                    var hangs = Flown(6, 5.2f, 4.8f, -20, 46, 14, -4);
                    var tips = Flown(-6, 5.6f, 2.8f, -46, 44, 50, 18);
                    Wings(tips, 44, 52, 0.5f);
                    tips[Roll] = -6 * s * deep;
                    var stoop = Flown(-26, 6.2f, 2.2f, -44, 26, 70, 34);
                    Wings(stoop, 26, 74, 0.22f);
                    stoop[TailOn] = 4;
                    stoop[TailCurl] = 4;
                    stoop[Roll] = -10 * s * deep;
                    for (int foot = 0; foot < 2; foot++) Foot(stoop, foot, 0.2f, -0.3f, 0.3f);
                    var brakes = Flown(-13, 5.8f, 2.8f, -24, 52, 4, 34);
                    for (int foot = 0; foot < 4; foot++) Foot(brakes, foot, foot < 2 ? 0.9f : 0.3f, 0.3f, -0.3f);
                    var land = Wings(Of((Up, -0.85f - 0.25f * deep), (Pitch, -8 - 2 * deep), (Roll, 5 * s * deep), (HeadUp, 2.2f), (HeadAhead, 5.9f), (HeadPitch, -6), (Jaw, 36), (TailLift, 26 + 6 * deep)), 24, 2, 1);
                    Foot(land, 0, 0.6f, 0.5f, 0);
                    Foot(land, 1, 0.6f, 0.5f, 0);
                    Foot(land, 2, 0, 0.35f, 0);
                    Foot(land, 3, 0, 0.35f, 0);
                    var sunk = Wings(land.Copy(), 0, 14, 1);
                    sunk[Up] = -1.05f - 0.2f * deep;
                    sunk[HeadUp] = 1.7f;
                    sunk[TailLift] = 6;
                    Put(leaves, crouch, Sway.Both);
                    Put(leaves + air * 0.2f, leap, Sway.Out);
                    Put(leaves + air * 0.48f, hangs, Sway.Both);
                    Put(leaves + air * 0.62f, tips, Sway.Both);
                    Put(at - MathF.Max(0.13f, air * 0.13f), stoop, Sway.Both);
                    Put(at - 0.055f, brakes, Sway.Both);
                    Put(at, land, Sway.Both);
                    Put(at + 0.1f, sunk, Sway.Out);
                    Put(at + 0.2f, sunk, Sway.Both);
                    Put(at + 0.46f, Blend(sunk, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    Put(at + 1.05f, DragonPose.Guard(), Sway.Both, true);
                    _leaves = leaves;
                    _lands = at;
                    _hangs = false;
                    break;
                }
                case "wake":
                case "wake_gust":
                {
                    // The wind of it: its wings thrown open once more against the ground.
                    if (at < _lands || at - _lands > 1.4f) { _blows--; return; }
                    _lead = Lead.Wings;
                    var up = Wings(Of((HeadUp, 3.4f), (Up, -0.35f), (Pitch, 4), (HeadPitch, -16)), 72, 8, 0.9f);
                    var down = Wings(Of((HeadUp, 4.2f), (Up, 0.12f), (Pitch, -4), (Jaw, 24), (TailLift, 10)), -10, 28, 1);
                    Put(at - 0.22f, up, Sway.Both);
                    Put(at - 0.12f, up, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.1f, down, Sway.Out, true);
                    Put(at + 0.6f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "shed1":
                case "shed2":
                case "shed3":
                {
                    // Down, and it heaves itself up all at once, its chin to the sky, and shakes: the stones fly off its spines. Then its
                    // forefeet and its head come down, and its back and its tail after them.
                    float s = beat == "shed2" ? -1 : 1;
                    if (run % 2 == 1) s = -s;
                    int foot = s > 0 ? 0 : 1;
                    float k = beat == "shed3" ? 1.2f : 1;
                    var low = Wings(Of((Roll, 5 * s), (Up, -0.6f), (Pitch, -7), (HeadUp, 2.9f), (HeadAhead, 5.4f), (HeadSide, 0.5f * s), (HeadPitch, -18), (TailRoot, -14 * s), (TailLift, 26)), 22, 44, 0.65f);
                    var heave = Foot(Wings(Of((Roll, -9 * s), (Up, 0.3f), (Pitch, 9 * k), (Ahead, -0.2f), (HeadUp, 6.4f), (HeadAhead, 4.2f), (HeadSide, -0.5f * s), (HeadRoll, 14 * s), (HeadPitch, 30), (Jaw, 24), (TailRoot, 16 * s), (TailOn, 34 * s), (TailLift, -4)), 58 * k, 16, 1), foot, 0.4f, 0.1f, 1.1f * k);
                    // The stones are thrown a while before they come down.
                    Put(at - 0.64f, low, Sway.Both);
                    Put(at - 0.44f, heave, Sway.In);
                    Put(at - 0.36f, With(heave, (Roll, 6 * s), (HeadRoll, -8 * s)), Sway.Both);
                    Put(at - 0.19f, low, Sway.In, true);
                    Put(at + 0.3f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "fall_mid":
                {
                    // It calls the great one down: chin high, braced on both forefeet until the stone drops.
                    var gathers = Wings(Of((HeadAhead, 5.0f), (HeadUp, 3.6f), (HeadPitch, -10), (Up, -0.6f), (Pitch, -3), (Breath, 1.6f)), 24, 44, 0.6f);
                    var call = Wings(Of((HeadAhead, 3.9f), (HeadUp, 7.0f), (HeadPitch, 56), (Jaw, 36), (Pitch, 15), (Ahead, -0.3f), (Breath, 1.8f), (TailLift, -6)), 74, 4, 1);
                    Foot(call, 0, 0.3f, 0.35f, 0);
                    Foot(call, 1, 0.3f, 0.35f, 0);
                    var down = Wings(Of((HeadAhead, 6.0f), (HeadUp, 1.9f), (HeadPitch, -20), (Pitch, -10), (Ahead, 0.3f), (Up, -0.2f), (Jaw, 38), (TailLift, 4)), 10, 34, 1);
                    Foot(down, 0, 1.0f, 0.45f, 0);
                    Foot(down, 1, 1.0f, 0.45f, 0);
                    var sinks = down.Copy();
                    sinks[Up] = -0.75f;
                    sinks[Pitch] = -7;
                    sinks[TailLift] = 40;
                    Put(at - lead * 0.72f, gathers, Sway.Both);
                    Put(at - 0.36f, call, Sway.Both);
                    Put(at - 0.14f, With(call, (Pitch, 16.5f), (HeadPitch, 60)), Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.13f, sinks, Sway.Out);
                    Put(at + 0.26f, With(sinks, (TailLift, 12)), Sway.Both);
                    Put(at + 0.5f, Blend(sinks, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    Put(at + 1.15f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "chain":
                {
                    // Its jaws on the chain: its neck stays out along it, as long as it goes, and the whole trunk hauls back from that, lower each time,
                    // its tail bent off to the other side; when it gives, it jumps forward.
                    float s = run % 2 == 0 ? 1 : -1;
                    var reach = Foot(Wings(Of((HeadAhead, 6.5f), (HeadUp, 4.2f), (HeadYaw, 14 * s), (HeadSide, 0.8f * s), (HeadPitch, -2), (Jaw, 34), (Ahead, 0.55f), (Pitch, -3), (Roll, -4 * s), (TailRoot, 10 * s)), 48, 40, 0.75f), s > 0 ? 0 : 1, 1.3f, 0.1f, 0.5f);
                    var hauls = Wings(Of((HeadAhead, 6.8f), (HeadUp, 3.4f - 0.2f * run), (HeadYaw, -6 * s), (HeadSide, 0.3f * s), (HeadPitch, -10), (HeadRoll, 12 * s), (Jaw, 5), (Ahead, -1.0f - 0.25f * run), (Pitch, 3 + 2 * run), (Up, -0.45f - 0.15f * run), (Roll, 5 * s), (Bend, 8 * s), (TailRoot, -34 * s), (TailOn, -30 * s), (TailLift, -3)), 26 - 5 * run, 56, 0.6f);
                    Foot(hauls, 0, 1.1f, 0.2f, 0);
                    Foot(hauls, 1, 1.1f, 0.2f, 0);
                    Put(at - 0.34f, reach, Sway.Both);
                    Put(at - 0.2f, reach, Sway.Both);
                    Put(at, hauls, Sway.In);
                    Put(at + 0.16f, With(hauls, (HeadAhead, 6.95f), (Ahead, -1.15f - 0.25f * run), (Up, -0.55f - 0.15f * run)), Sway.Out);
                    Put(at + 0.34f, With(Blend(hauls, DragonPose.Guard(), 0.5f), (Ahead, 0.5f), (HeadUp, 5.2f)), Sway.In, true);
                    Put(at + 0.9f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "burst":
                case "flare":
                case "clap":
                {
                    bool clap = beat == "clap", burst = beat == "burst";
                    _lead = Lead.Wings;
                    // It breaks: everything it was hauling with goes the other way. Then its wings alone, and once more, together over its back.
                    var shut = Wings(Of((Up, -0.5f), (Ahead, burst ? -0.9f : -0.1f), (HeadAhead, burst ? 5.4f : 4.4f), (HeadUp, 3.0f), (HeadPitch, -24), (Breath, 2.4f), (Pitch, burst ? 6 : -3)), clap ? 40 : burst ? 14 : 30, clap ? 10 : burst ? 60 : -26, burst ? 0.5f : 0.85f);
                    var open = Wings(Of((Up, 0.05f), (Ahead, burst ? 0.8f : 0.1f), (HeadAhead, burst ? 6.2f : 4.8f), (HeadUp, burst ? 4.4f : 5.8f), (HeadPitch, burst ? 6 : 20), (Jaw, 44), (Pitch, burst ? -5 : 7), (TailLift, 14)), clap ? 92 : burst ? 50 : 30, clap ? -6 : burst ? 14 : 34, 1);
                    Put(at - 0.28f, shut, Sway.Both);
                    Put(at - 0.13f, shut, Sway.Both);
                    Put(at, open, Sway.In);
                    Put(at + Held, open, Sway.Both);
                    Put(at + 0.3f, Blend(open, shut, 0.3f), Sway.Both, true);
                    Put(at + 0.95f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                // ---- 떨어지는 별비, 붉은 초신성 ----
                case "lift":
                {
                    // Its breast to the ground with its wings shut on it, those up, and off with one stroke of them; it stays up until it is
                    // told to come down.
                    _lead = Lead.Wings;
                    var folds = Wings(Of((Up, -0.8f), (Pitch, -6), (HeadUp, 2.7f), (HeadAhead, 5.1f), (HeadPitch, -6), (TailLift, 10), (Breath, 1.6f)), 18, 60, 0.25f);
                    var deep = Wings(Of((Up, -1.1f), (Pitch, 2), (HeadUp, 2.6f), (HeadAhead, 4.8f), (HeadPitch, 20), (TailLift, 4), (Breath, 2.6f)), 86, 4, 1);
                    Put(at - lead * 0.62f, folds, Sway.Both);
                    Put(at - lead * 0.4f, folds, Sway.Both);
                    Put(at - 0.24f, deep, Sway.Both);
                    Put(at - 0.14f, deep, Sway.Both);
                    Put(at + 0.02f, Flown(26, 4.7f, 5.9f, 14, -22, 22, -24), Sway.In);
                    Put(at + 0.36f, Flown(14, 5.2f, 5.0f, -6, 58, 10, -10), Sway.Both);
                    Put(at + 0.7f, Glide(0), Sway.Both);
                    Put(at + 1.2f, Glide(0), Sway.Both, true);
                    _leaves = at - 0.12f;
                    _lands = at + 9;
                    _hangs = true;
                    break;
                }
                case "lane":
                {
                    // Low over whoever it is after, one long stroke of its wings to each pass, leaning into the turn to the next.
                    float s = run % 2 == 0 ? 1 : -1;
                    _lead = Lead.Wings;
                    var bank = Wings(Glide(17 * s), 66, 6, 1);
                    bank[HeadYaw] = 30 * s;
                    bank[HeadSide] = 0.9f * s;
                    bank[Bend] = 10 * s;
                    bank[TailRoot] = -26 * s;
                    var stroke = Flown(-4, 6.1f, 3.3f, -26, -14, 30, 14);
                    stroke[Roll] = 6 * s;
                    stroke[Breath] = -1;
                    stroke[Jaw] = 26;
                    var sheds = Wings(Glide(-8 * s), 26, 14, 1);
                    sheds[HeadPitch] = -30;
                    sheds[TailRoot] = 20 * s;
                    Put(at - 0.56f, bank, Sway.Both);
                    Put(at - 0.34f, bank, Sway.Both);
                    Put(at - 0.16f, stroke, Sway.In);
                    Put(at, With(stroke, (Pitch, 4)), Sway.Out);
                    Put(at + 0.24f, sheds, Sway.Both, true);
                    Put(at + 0.6f, Glide(0), Sway.Both, true);
                    break;
                }
                case "plunge":
                {
                    // It stands up in the air with its wings as far out as they go, and comes down behind them, wide open: the whole sky with it.
                    var rears = Flown(30, 4.3f, 5.9f, -30, 64, -6, -18);
                    var stoop = Flown(6, 5.0f, 4.1f, -28, 26, 2, 14);
                    for (int foot = 0; foot < 4; foot++) Foot(stoop, foot, foot < 2 ? 0.9f : 0.3f, 0.4f, -0.45f);
                    var land = Wings(Of((Up, -1.0f), (Pitch, -10), (HeadUp, 2.0f), (HeadAhead, 6.0f), (HeadPitch, -4), (Jaw, 44), (TailLift, 34), (Breath, -1)), -14, 6, 1);
                    for (int foot = 0; foot < 4; foot++) Foot(land, foot, foot < 2 ? 0.7f : 0, 0.55f, 0);
                    var sunk = land.Copy();
                    sunk[Up] = -1.3f;
                    sunk[HeadUp] = 1.5f;
                    sunk[TailLift] = 8;
                    Put(at - 0.66f, rears, Sway.Both);
                    Put(at - 0.42f, With(rears, (Pitch, 32)), Sway.Both);
                    Put(at - 0.2f, stoop, Sway.Both);
                    Put(at - 0.065f, Wings(With(stoop, (Pitch, -2), (HeadUp, 3.4f), (TailLift, 22)), 4, 0, 1), Sway.Both);
                    Put(at, land, Sway.In);
                    Put(at + 0.1f, sunk, Sway.Out);
                    Put(at + 0.24f, sunk, Sway.Both);
                    Put(at + 0.5f, Blend(sunk, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    Put(at + 1.05f, DragonPose.Guard(), Sway.Both, true);
                    // A finisher seen from here on only (joined under way): up at once, to come down.
                    if (!_hangs || _lands < _clock) _leaves = _clock - 0.6f;
                    _lands = at;
                    _hangs = true;
                    break;
                }
                case "quake":
                {
                    // Up on its haunches and down on both paws: what still hangs in the sky is shaken loose.
                    var up = Wings(Of((Pitch, 17), (Ahead, -0.35f), (HeadUp, 6.2f), (HeadAhead, 4.1f), (HeadPitch, 24), (Jaw, 34), (Breath, 2.2f)), 74, 8, 1);
                    Foot(up, 0, 0.3f, 0.3f, 0);
                    Foot(up, 1, 0.3f, 0.3f, 0);
                    var down = Wings(Of((Pitch, -13), (Ahead, 0.4f), (Up, -0.35f), (HeadUp, 2.2f), (HeadAhead, 6.0f), (HeadPitch, -8), (Jaw, 46), (TailLift, 22), (Breath, -1)), -6, 32, 1);
                    Foot(down, 0, 1.0f, 0.5f, 0);
                    Foot(down, 1, 1.0f, 0.5f, 0);
                    Put(at - 0.44f, up, Sway.Both);
                    Put(at - 0.14f, With(up, (Pitch, 18.5f)), Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + Held, down, Sway.Both);
                    Put(at + 0.32f, Blend(down, DragonPose.Guard(), 0.3f), Sway.Both, true);
                    Put(at + 0.95f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "tail":
                {
                    // Its tail right up over it and round, all of its weight behind it, and the star in it. Its breast stays where it is: its head
                    // turns away first, then its haunches, and its tail comes round them.
                    const float s = -1;
                    _lead = Lead.Tail;
                    var wind = Wings(Of((Bend, 14 * s), (Roll, 5 * s), (TailRoot, 60 * s), (TailOn, 58 * s), (TailCurl, 34 * s), (TailLift, 34), (HeadYaw, -20 * s), (HeadSide, -0.5f * s), (HeadAhead, 4.7f), (HeadUp, 4.6f), (Jaw, 18), (Breath, 1.6f)), 52, 32, 0.75f);
                    var high = wind.Copy();
                    high[TailLift] = 54;
                    high[TailRoot] = 80 * s;
                    high[TailOn] = 72 * s;
                    high[TailCurl] = 60 * s;
                    high[Up] = -0.3f;
                    high[HeadYaw] = -34 * s;
                    var through = Wings(Of((Bend, -12 * s), (TailRoot, 0), (TailOn, 52 * s), (TailCurl, 80 * s), (TailLift, 2), (HeadYaw, 14 * s), (HeadUp, 4.6f), (Jaw, 34), (Pitch, -3)), 30, 40, 1);
                    var past = through.Copy();
                    past[Bend] = -18 * s;
                    past[TailRoot] = -70 * s;
                    past[TailOn] = -46 * s;
                    past[TailCurl] = 10 * s;
                    past[TailLift] = 5;
                    past[HeadYaw] = 40 * s;
                    past[HeadSide] = 0.8f * s;
                    var whipped = past.Copy();
                    whipped[TailOn] = -72 * s;
                    whipped[TailCurl] = -58 * s;
                    Put(at - lead * 0.55f, wind, Sway.Both);
                    Put(at - 0.26f, high, Sway.Both);
                    Put(at - 0.16f, high, Sway.Both);
                    Put(at - 0.01f, through, Sway.In);
                    Put(at + 0.13f, past, Sway.Out);
                    Put(at + 0.26f, whipped, Sway.Out);
                    Put(at + 0.5f, Blend(whipped, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    Put(at + 1.0f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "choke":
                {
                    // Its head round to the pit it is after, back, and all it has down into it: its breast pumps it out in two.
                    float to = Math.Clamp(way, -75, 75);
                    _lead = Lead.Head;
                    var draws = Wings(Of((HeadAhead, 3.7f), (HeadUp, 6.0f), (HeadPitch, 4), (HeadYaw, to * 0.6f), (HeadSide, 0.01f * to), (Pitch, 9), (Ahead, -0.5f), (Breath, 3.6f), (Jaw, 12)), 62, 16, 0.95f);
                    var pours = Wings(Of((HeadAhead, 5.9f), (HeadUp, 2.7f), (HeadPitch, -24), (HeadYaw, to), (HeadSide, 0.02f * to), (Bend, to * 0.12f), (Pitch, -8), (Breath, 0.6f), (Jaw, 52), (TailLift, 14), (TailRoot, -to * 0.4f)), 18, 40, 0.95f);
                    Put(at - 0.5f, draws, Sway.Both);
                    Put(at - 0.13f, With(draws, (Breath, 4), (HeadAhead, 3.5f)), Sway.Both);
                    Put(at, pours, Sway.In);
                    Put(at + 0.14f, With(pours, (Breath, -1), (HeadAhead, 5.5f), (HeadUp, 3.2f)), Sway.Both, true);
                    Put(at + 0.28f, With(pours, (Breath, -1.6f), (HeadAhead, 6.1f)), Sway.Both, true);
                    Put(at + 0.75f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "last":
                {
                    // The last of it, and the most: as tall as it can stand, all of it held a moment, and all of that down. It does not get up from it
                    // quickly.
                    var high = Wings(Of((HeadAhead, 3.7f), (HeadUp, 7.0f), (HeadPitch, 40), (Jaw, 30), (Pitch, 14), (Ahead, -0.6f), (Breath, 3.4f), (TailLift, -6)), 84, -4, 1);
                    var down = Wings(Of((HeadAhead, 6.2f), (HeadUp, 1.6f), (HeadPitch, -8), (Pitch, -13), (Ahead, 0.5f), (Up, -0.75f), (Jaw, 46), (TailLift, 32), (Breath, -1.6f)), -18, 22, 1);
                    Foot(down, 0, 0.8f, 0.6f, 0);
                    Foot(down, 1, 0.8f, 0.6f, 0);
                    var springs = Wings(down.Copy(), 22, 26, 1);
                    springs[Up] = -0.15f;
                    springs[Pitch] = -7;
                    springs[HeadUp] = 3.4f;
                    springs[TailLift] = 6;
                    var hangs = Wings(Of((Up, -0.45f), (Pitch, -5), (HeadAhead, 5.6f), (HeadUp, 2.6f), (HeadPitch, -24), (Jaw, 20), (Breath, -1.2f)), 6, 40, 0.8f);
                    Put(at - 0.6f, high, Sway.Both);
                    Put(at - 0.14f, With(high, (Pitch, 15.5f), (HeadUp, 7.2f)), Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.16f, down, Sway.Both);
                    Put(at + 0.38f, springs, Sway.Both);
                    Put(at + 0.72f, hangs, Sway.Both, true);
                    Put(at + 1.0f, hangs, Sway.Both, true);
                    Put(at + 1.6f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "wing":
                {
                    // The star has run up into one wing: that one goes up alone, and comes down flat on its side of the crater.
                    int w = way > 0 ? 0 : 1;
                    float s = w == 0 ? 1 : -1;
                    _lead = Lead.Wings;
                    var raised = One(Of((Roll, -14 * s), (Aside, -0.4f * s), (HeadYaw, 46 * s), (HeadSide, 0.9f * s), (HeadUp, 4.0f), (HeadAhead, 4.8f), (TailRoot, 24 * s), (Breath, 1.8f)), w, 92, -8, 1, 2, 44, 0.55f);
                    var held = raised.Copy();
                    held[Roll] = -18 * s;
                    held[Up] = -0.3f;
                    var beats = One(Of((Roll, 15 * s), (Aside, 0.5f * s), (HeadYaw, 28 * s), (HeadSide, 0.5f * s), (HeadUp, 3.4f), (Jaw, 36), (TailRoot, -20 * s), (Breath, -0.6f)), w, -24, 14, 1, 48, 12, 0.9f);
                    Put(at - lead * 0.5f, raised, Sway.Both);
                    Put(at - 0.14f, held, Sway.Both);
                    Put(at, beats, Sway.In);
                    Put(at + Held, beats, Sway.Both);
                    Put(at + 0.32f, Blend(beats, raised, 0.2f), Sway.Out, true);
                    Put(at + 0.85f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "crown":
                {
                    // And into its head: its neck goes back like a bow, and all of the star's fire is out before it, from one side to the other.
                    _lead = Lead.Head;
                    var draw = Wings(Of((HeadAhead, 3.5f), (HeadUp, 6.2f), (HeadPitch, 20), (HeadYaw, 26), (Pitch, 12), (Ahead, -0.8f), (Breath, 3.6f), (Jaw, 18), (TailLift, 2)), 78, 8, 1);
                    var one = Wings(Of((HeadAhead, 6.2f), (HeadUp, 2.7f), (HeadPitch, -8), (HeadYaw, 44), (HeadSide, 1.6f), (Bend, 6), (Pitch, -8), (Ahead, 0.3f), (Breath, 0.2f), (Jaw, 50), (TailRoot, -22), (TailLift, 12)), 14, 44, 1);
                    var other = one.Copy();
                    other[HeadYaw] = -44;
                    other[HeadSide] = -1.6f;
                    other[Bend] = -6;
                    other[Breath] = -1.4f;
                    other[Ahead] = -0.2f;
                    other[TailRoot] = 22;
                    Put(at - lead * 0.55f, Blend(DragonPose.Guard(), draw, 0.7f), Sway.Both);
                    Put(at - 0.24f, draw, Sway.Both);
                    Put(at - 0.13f, draw, Sway.Both);
                    Put(at, one, Sway.In);
                    Put(at + 0.07f, one, Sway.Both);
                    Put(at + 0.36f, other, Sway.Both);
                    Put(at + 0.7f, Blend(other, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    Put(at + 1.1f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "swell":
                {
                    // The star grows in its breast: each time it is further open, and what is over drives out of it.
                    float more = MathF.Min(run, 2);
                    _lead = Lead.Breast;
                    var holds = Wings(Of((Up, -0.45f), (HeadAhead, 4.4f), (HeadUp, 3.4f), (HeadPitch, -28), (Breath, 0.4f + 0.5f * more), (Pitch, -4)), 26, -14, 0.8f);
                    var swells = Wings(Of((Up, 0.1f + 0.08f * more), (HeadAhead, 4.4f), (HeadUp, 5.4f + 0.5f * more), (HeadPitch, 16 + 8 * more), (Jaw, 26 + 8 * more), (Pitch, 7 + 2 * more), (Breath, 3.0f + 0.7f * more), (TailLift, 12)), 50 + 10 * more, 16, 1);
                    Put(at - 0.38f, holds, Sway.Both);
                    Put(at - 0.13f, holds, Sway.Both);
                    Put(at, swells, Sway.In);
                    Put(at + Held, swells, Sway.Both, true);
                    Put(at + 0.4f, Blend(swells, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    Put(at + 0.85f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "cave":
                {
                    // Curled down about what falls in on it, one wing held out low over the room there is and the other shut; tighter with each. Its
                    // paws and its neck draw in first, then its wings, its haunches and its tail, and its head goes down in front of that.
                    int w = way > 0 ? 0 : 1;
                    float s = w == 0 ? 1 : -1, more = MathF.Min(run, 2);
                    var curls = One(Of((Up, -0.55f - 0.15f * more), (HeadAhead, 4.4f - 0.15f * more), (HeadUp, 3.0f - 0.25f * more), (HeadPitch, -34), (HeadSide, 0.5f * s), (HeadYaw, 14 * s), (Breath, 2.8f - 0.3f * more), (Roll, -5 * s), (Bend, -6 * s), (TailRoot, -40 * s), (TailOn, -72 * s), (TailCurl, -44 * s)), w, 16 - 4 * more, 2 + 8 * more, 1 - 0.1f * more, 38 - 8 * more, 64, 0.2f);
                    Foot(curls, 0, -0.2f, -0.35f, 0);
                    Foot(curls, 1, -0.2f, -0.35f, 0);
                    var tight = curls.Copy();
                    tight[Up] -= 0.4f;
                    tight[Breath] -= 1.6f;
                    tight[HeadUp] -= 0.6f;
                    tight[WingUp0] -= 10;
                    tight[WingUp1] -= 10;
                    if (run == 0)
                    {
                        // One after another into it.
                        float from = at - lead * 0.8f;
                        Put(from, Foot(Foot(With(DragonPose.Guard(), (Up, -0.3f), (HeadAhead, 4.0f), (HeadUp, 4.4f), (HeadPitch, -24), (Breath, 1.6f)), 0, -0.2f, -0.35f, 0), 1, -0.2f, -0.35f, 0), Sway.Both);
                        Put(from + 0.2f, With(curls, (TailRoot, -12 * s), (TailOn, -10 * s), (TailCurl, 10), (Up, -0.45f), (HeadUp, 4.4f), (HeadPitch, -20), (Bend, 0)), Sway.Both);
                        Put(at - 0.26f, curls, Sway.Both);
                        _pressed = at - 0.26f;
                        _bursts = at + 2.6f;
                    }
                    Put(at - 0.12f, curls, Sway.Both);
                    Put(at, tight, Sway.In);
                    Put(at + 0.07f, tight, Sway.Both);
                    Put(at + 0.3f, curls, Sway.Both);
                    Put(at + 0.9f, Blend(curls, DragonPose.Guard(), 0.3f), Sway.Both, true);
                    Put(at + 1.5f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "ray":
                case "flip":
                {
                    // Shut tight, and flung open with its light coming out of every part of it: its breast first, its head and its tail away from each
                    // other; it closes halfway after that, and once more, wider. The same side both times: it does not turn over.
                    bool again = beat == "flip";
                    const float s = 1;
                    _lead = Lead.Breast;
                    var flung = Wings(Of((Up, 0.1f), (HeadAhead, 5.6f), (HeadUp, again ? 6.0f : 5.0f), (HeadPitch, again ? 24 : 8), (HeadYaw, -8), (Jaw, 48), (Pitch, again ? 8 : 4), (Roll, -3 * s), (Breath, 0.2f), (TailRoot, -14 * s), (TailLift, again ? 22 : 14)), again ? 48 : 26, again ? 2 : 14, 1);
                    var shut = Wings(Of((Up, -0.8f), (HeadAhead, 4.1f), (HeadUp, 2.9f), (HeadPitch, -34), (HeadYaw, -12), (Breath, 3.4f), (Roll, 3 * s), (TailRoot, 26 * s), (TailOn, 60 * s)), 22, -36, 0.85f);
                    if (again) shut = Blend(shut, flung, 0.35f);
                    Put(at - (again ? 0.3f : 0.38f), shut, Sway.Both);
                    Put(at - 0.13f, shut, Sway.Both);
                    Put(at, flung, Sway.In);
                    Put(at + 0.12f, flung, Sway.Both);
                    Put(at + 0.3f, Blend(flung, shut, 0.3f), Sway.Both, true);
                    Put(at + 0.8f, DragonPose.Guard(), Sway.Both, true);
                    if (!again && _bursts > _clock) _bursts = at - 0.3f;
                    break;
                }
                case "core":
                {
                    // Shut round it with both wings, smaller and smaller, and still; its breast gives, and it stands in the roar of it with its
                    // head thrown back until it is over. What goes out past it then ("shell") is the same stroke. There is nothing left in it
                    // after that: its head hangs, and it is a good while getting that up again.
                    _lead = Lead.Breast;
                    var shut = Wings(Of((Up, -0.8f), (HeadAhead, 3.9f), (HeadUp, 2.9f), (HeadPitch, -40), (Breath, 2.8f), (Pitch, -2), (TailRoot, 30), (TailOn, 80), (TailCurl, 50)), 20, -46, 0.85f);
                    Foot(shut, 0, -0.25f, -0.4f, 0);
                    Foot(shut, 1, -0.25f, -0.4f, 0);
                    var tight = shut.Copy();
                    tight[Up] = -1.2f;
                    tight[Breath] = 4.2f;
                    tight[HeadUp] = 2.2f;
                    tight[TailCurl] = 80;
                    var open = Wings(Of((Up, 0.2f), (HeadAhead, 4.2f), (HeadUp, 6.8f), (HeadPitch, 44), (Jaw, 52), (Pitch, 12), (Breath, 1), (TailLift, 26), (TailOn, 6), (TailCurl, 6)), 60, 0, 1);
                    Foot(open, 0, 0.4f, 0.6f, 0);
                    Foot(open, 1, 0.4f, 0.6f, 0);
                    var folds = Wings(With(open, (Pitch, 7), (HeadUp, 6.0f), (HeadPitch, 26), (Up, -0.05f), (TailLift, 14)), 40, 26, 0.8f);
                    var spent = Wings(Of((Up, -0.55f), (Pitch, -6), (HeadAhead, 5.5f), (HeadUp, 2.3f), (HeadPitch, -30), (Jaw, 18), (Breath, -1.8f), (Roll, 3), (TailLift, -2)), 0, 44, 0.75f);
                    Put(at - lead * 0.5f, shut, Sway.Both);
                    Put(at - 0.26f, tight, Sway.Both);
                    Put(at - 0.12f, tight, Sway.Both);
                    Put(at, open, Sway.In);
                    // The wings spread out of the high V while the chest is still raised.
                    Put(at + 0.12f, open, Sway.Both);
                    Put(at + 0.3f, Wings(With(open, (HeadPitch, 34), (TailLift, 32)), 18, -6, 1), Sway.Both);
                    Put(at + 0.55f, folds, Sway.Both);
                    Put(at + 1.05f, spent, Sway.Both, true);
                    Put(at + 1.5f, With(spent, (Up, -0.4f), (Breath, 0.6f)), Sway.Both, true);
                    Put(at + 2.3f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                default:
                    _blows--;
                    return;
            }
            _blowsAt.Add(at);
            Weave(before);
        }
    }
}
