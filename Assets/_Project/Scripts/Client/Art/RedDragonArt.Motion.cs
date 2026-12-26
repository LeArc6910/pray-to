using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Which way from one stance to the next: gathering speed into a blow, losing it out of one, both, or a little past
    // it and back.
    enum Sway { Both, In, Out, Over }

    // How the dragon moves. It is one body all the time: whatever it does next begins where it is now. Its blows are
    // told to it as their marks are (Tell), each is a few stances laid out about the moment it lands, and what it stands
    // in between, walking, breathing and turning, goes on under them. Seconds are its own clock's; angles are degrees.
    sealed class DragonMotion
    {
        struct Key
        {
            public float At;
            public DragonPose Pose;
            public Sway Sway;
            // The blow it belongs to, and whether only its settling after it: another blow may cut that short.
            public int Blow;
            public bool After;
        }

        readonly List<Key> _keys = new List<Key>();
        DragonPose _now = DragonPose.Guard(), _base = DragonPose.Guard(), _shown = DragonPose.Guard(), _from = DragonPose.Guard();
        float _clock, _started, _gait, _stride, _spin, _tailLag, _headLag, _look, _restless = 5, _habit = -9;
        int _blows, _kind;

        public float Clock => _clock;
        // How bright its throat burns, how hot it is all over, and how far off the ground it is.
        public float Fire { get; private set; }
        public float Heat { get; private set; }
        public float High { get; private set; }
        // Which foot came down since last asked, as bits.
        public int Stepped { get; private set; }
        public DragonPose Pose => _shown;

        // ---- Stances ----

        static DragonPose Of(params (Joint, float)[] set)
        {
            var pose = DragonPose.Guard();
            foreach (var (joint, value) in set) pose[joint] = value;
            return pose;
        }

        static DragonPose Wings(DragonPose pose, float up, float back, float open)
        {
            for (int s = 0; s < 2; s++)
            {
                pose[Joint.WingUp0 + s * 3] = up;
                pose[Joint.WingBack0 + s * 3] = back;
                pose[Joint.WingOpen0 + s * 3] = open;
            }
            return pose;
        }

        static DragonPose Foot(DragonPose pose, int foot, float ahead, float aside, float up)
        {
            pose[Joint.FootA0 + foot * 3] = ahead;
            pose[Joint.FootS0 + foot * 3] = aside;
            pose[Joint.FootU0 + foot * 3] = up;
            return pose;
        }

        void Put(float at, DragonPose pose, Sway sway, bool after = false) => _keys.Add(new Key { At = at, Pose = pose, Sway = sway, Blow = _blows, After = after });

        // Where its head must look for something that way, from where its body faces.
        static float Aim(float way) => MathF.Max(-70, MathF.Min(70, way));

        // A mark shown: this blow of its attack lands so many seconds from now, off to that side of where it faces.
        public void Tell(string beat, int run, float lands, float way)
        {
            float at = _clock + lands, lead = MathF.Max(0.3f, lands);
            float aim = Aim(way);
            var before = _keys.Count;
            _blows++;
            switch (beat)
            {
                case "left_paw":
                case "right_paw":
                {
                    int foot = beat == "left_paw" ? 0 : 1;
                    float s = foot == 0 ? 1 : -1;
                    // Its weight goes over to the other foot, then the paw is up beside its head, and down past where it stood.
                    var shift = Wings(Of((Joint.Roll, -5 * s), (Joint.Aside, -0.18f * s), (Joint.Ahead, -0.3f), (Joint.HeadUp, 3.9f), (Joint.HeadAhead, 5.2f), (Joint.HeadYaw, aim * 0.6f), (Joint.TailRoot, 12 * s)), 44, 30, 0.72f);
                    var raised = Foot(Wings(Of((Joint.Roll, -8 * s), (Joint.Pitch, 7), (Joint.Aside, -0.3f * s), (Joint.Ahead, -0.45f), (Joint.HeadUp, 4.9f), (Joint.HeadAhead, 4.6f), (Joint.HeadSide, -0.5f * s), (Joint.HeadPitch, -20), (Joint.HeadYaw, aim), (Joint.Jaw, 16), (Joint.TailRoot, 26 * s)), 56, 26, 0.85f), foot, 0.95f, 0.2f, 3.0f);
                    var held = raised.Copy();
                    held[Joint.FootU0 + foot * 3] = 3.25f;
                    held[Joint.Pitch] = 8.5f;
                    held[Joint.HeadUp] = 5.05f;
                    var struck = Foot(Wings(Of((Joint.Roll, 6 * s), (Joint.Pitch, -9), (Joint.Ahead, 0.95f), (Joint.Aside, 0.15f * s), (Joint.Up, 0), (Joint.HeadUp, 2.5f), (Joint.HeadAhead, 6.3f), (Joint.HeadPitch, -12), (Joint.HeadYaw, aim * 0.5f), (Joint.Jaw, 24), (Joint.TailRoot, -20 * s), (Joint.TailLift, 8)), 24, 40, 0.8f), foot, 1.75f, 0.1f, 0);
                    var deep = struck.Copy();
                    deep[Joint.Pitch] = -11.5f;
                    deep[Joint.HeadUp] = 2.2f;
                    deep[Joint.WingUp0] = deep[Joint.WingUp1] = 14;
                    Put(at - lead * 0.72f, shift, Sway.Both);
                    Put(at - lead * 0.36f, raised, Sway.Out);
                    Put(at - 0.11f, held, Sway.Both);
                    Put(at, struck, Sway.In);
                    Put(at + 0.09f, deep, Sway.Out);
                    Put(at + 0.3f, Blend(deep, struck, 0.6f), Sway.Both, true);
                    Put(at + 0.75f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "both_paw":
                {
                    var low = Wings(Of((Joint.Pitch, -6), (Joint.Ahead, -0.5f), (Joint.Up, -0.25f), (Joint.HeadUp, 3.0f), (Joint.HeadAhead, 5.0f), (Joint.HeadYaw, aim), (Joint.TailLift, 6)), 34, 44, 0.6f);
                    var up = Wings(Of((Joint.Pitch, 13), (Joint.Ahead, 0), (Joint.HeadUp, 5.6f), (Joint.HeadAhead, 4.7f), (Joint.HeadPitch, -24), (Joint.HeadYaw, aim), (Joint.Jaw, 22)), 66, 18, 1);
                    Foot(up, 0, 0.4f, 0.2f, 1.25f);
                    Foot(up, 1, 0.4f, 0.2f, 1.25f);
                    var down = Wings(Of((Joint.Pitch, -13), (Joint.Ahead, 0.9f), (Joint.HeadUp, 2.1f), (Joint.HeadAhead, 6.3f), (Joint.HeadPitch, -6), (Joint.HeadYaw, aim * 0.4f), (Joint.Jaw, 34), (Joint.TailLift, 14)), 8, 40, 1);
                    Foot(down, 0, 1.5f, 0.5f, 0);
                    Foot(down, 1, 1.5f, 0.5f, 0);
                    Put(at - lead * 0.66f, low, Sway.Both);
                    Put(at - 0.16f, up, Sway.Out);
                    Put(at, down, Sway.In);
                    Put(at + 0.4f, Blend(down, DragonPose.Guard(), 0.15f), Sway.Out);
                    Put(at + 1.05f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "lash":
                case "lash2":
                {
                    float s = beat == "lash" ? 1 : -1;
                    // Its haunches swing the other way first; the root goes, and the tip comes after it.
                    var wind = Wings(Of((Joint.Bend, 16 * s), (Joint.Roll, 4 * s), (Joint.TailRoot, 62 * s), (Joint.TailOn, 70 * s), (Joint.TailCurl, 60 * s), (Joint.TailLift, 9), (Joint.HeadYaw, 58 * s), (Joint.HeadSide, 1.3f * s), (Joint.HeadAhead, 4.9f), (Joint.HeadUp, 3.9f), (Joint.Jaw, 14)), 48, 34, 0.7f);
                    var wound = wind.Copy();
                    wound[Joint.TailRoot] = 72 * s;
                    wound[Joint.Bend] = 20 * s;
                    var through = Wings(Of((Joint.Bend, -10 * s), (Joint.TailRoot, 4 * s), (Joint.TailOn, 62 * s), (Joint.TailCurl, 80 * s), (Joint.TailLift, 6), (Joint.HeadYaw, 20 * s), (Joint.HeadSide, 0.3f * s), (Joint.Jaw, 26)), 40, 40, 0.85f);
                    var past = Wings(Of((Joint.Bend, -20 * s), (Joint.Roll, -5 * s), (Joint.TailRoot, -66 * s), (Joint.TailOn, -34 * s), (Joint.TailCurl, 10 * s), (Joint.TailLift, 4), (Joint.HeadYaw, -44 * s), (Joint.HeadSide, -1.1f * s), (Joint.Jaw, 20)), 34, 40, 0.8f);
                    var rest = past.Copy();
                    rest[Joint.TailRoot] = -58 * s;
                    rest[Joint.TailOn] = -72 * s;
                    rest[Joint.TailCurl] = -50 * s;
                    Put(at - lead * 0.45f, wind, Sway.Both);
                    Put(at - 0.16f, wound, Sway.Out);
                    Put(at - 0.02f, through, Sway.In);
                    Put(at + 0.1f, past, Sway.Out);
                    Put(at + 0.26f, rest, Sway.Out);
                    Put(at + 0.95f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "spike":
                case "rim2":
                {
                    // The tail over its back, and flat on the ground.
                    bool small = beat == "rim2";
                    var over = Wings(Of((Joint.TailLift, small ? 40 : 58), (Joint.TailOn, 8), (Joint.TailCurl, 6), (Joint.Pitch, -5), (Joint.HeadUp, 3.0f), (Joint.HeadYaw, 34), (Joint.HeadSide, 0.8f), (Joint.Jaw, 12)), 54, 26, 0.8f);
                    var flat = Wings(Of((Joint.TailLift, -8), (Joint.TailOn, 4), (Joint.TailCurl, 2), (Joint.Pitch, 5), (Joint.Up, -0.18f), (Joint.HeadUp, 4.3f), (Joint.HeadYaw, 20), (Joint.Jaw, 30)), 20, 40, 0.9f);
                    var springs = flat.Copy();
                    springs[Joint.TailLift] = 5;
                    Put(at - lead * 0.42f, Blend(over, DragonPose.Guard(), 0.3f), Sway.Both);
                    Put(at - 0.13f, over, Sway.Out);
                    Put(at, flat, Sway.In);
                    Put(at + 0.12f, springs, Sway.Out);
                    Put(at + 0.26f, flat, Sway.In, true);
                    Put(at + 0.9f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "neck":
                {
                    // Drawn back and up as it fills, then low along the ground after its own fire.
                    if (run == 0)
                    {
                        var draw = Wings(Of((Joint.HeadAhead, 3.9f), (Joint.HeadUp, 5.3f), (Joint.HeadPitch, 4), (Joint.HeadYaw, aim * 0.7f), (Joint.Pitch, 6), (Joint.Breath, 1.8f), (Joint.Ahead, -0.45f), (Joint.Jaw, 9)), 58, 30, 0.8f);
                        var full = draw.Copy();
                        full[Joint.Breath] = 2.6f;
                        full[Joint.HeadAhead] = 3.6f;
                        full[Joint.HeadUp] = 5.5f;
                        Put(at - lead * 0.5f, draw, Sway.Both);
                        Put(at - 0.17f, full, Sway.Out);
                    }
                    var sweep = Wings(Of((Joint.HeadAhead, 5.6f), (Joint.HeadUp, 4.3f), (Joint.HeadPitch, 22), (Joint.HeadYaw, aim), (Joint.HeadSide, 2.6f * MathF.Sin(aim * MathF.PI / 180)), (Joint.HeadRoll, aim * 0.12f), (Joint.Pitch, -5), (Joint.Ahead, 0.3f), (Joint.Jaw, 38), (Joint.Breath, 1.6f - run * 0.25f), (Joint.TailRoot, -aim * 0.3f)), 40, 36, 0.92f);
                    Put(at, sweep, run == 0 ? Sway.In : Sway.Both);
                    Put(at + 0.24f, sweep, Sway.Both, true);
                    Put(at + 0.85f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "ember":
                {
                    // A stamp, and the embers it left burst.
                    var up = Foot(Of((Joint.Roll, 5), (Joint.HeadUp, 4.6f), (Joint.HeadAhead, 5.0f), (Joint.Pitch, 4), (Joint.Jaw, 10)), 1, 0.3f, 0, 0.9f);
                    var down = Of((Joint.Roll, -3), (Joint.HeadUp, 3.2f), (Joint.Pitch, -6), (Joint.Up, -0.12f), (Joint.Jaw, 18));
                    Put(at - 0.22f, up, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.5f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "puff":
                case "maw":
                case "maw2":
                case "maw3":
                {
                    // One great mouthful: the breast swells, the neck goes back like a bow, and all of it out at once.
                    bool last = beat == "maw3";
                    var draw = Wings(Of((Joint.HeadAhead, 4.0f), (Joint.HeadUp, 4.6f), (Joint.HeadPitch, 6), (Joint.HeadYaw, aim), (Joint.Pitch, 7), (Joint.Ahead, -0.6f), (Joint.Breath, 3), (Joint.Jaw, 14)), last ? 68 : 56, 20, 1);
                    var blow = Wings(Of((Joint.HeadAhead, 6.5f), (Joint.HeadUp, 2.6f), (Joint.HeadPitch, -7), (Joint.HeadYaw, aim), (Joint.HeadSide, 1.2f * MathF.Sin(aim * MathF.PI / 180)), (Joint.Pitch, -8), (Joint.Ahead, 0.65f), (Joint.Breath, -0.6f), (Joint.Jaw, 44), (Joint.TailLift, 10)), last ? 6 : 18, 48, 1);
                    var shaking = blow.Copy();
                    shaking[Joint.HeadAhead] = 6.3f;
                    shaking[Joint.HeadUp] = 2.85f;
                    Put(at - lead * 0.5f, Blend(DragonPose.Guard(), draw, 0.7f), Sway.Both);
                    Put(at - 0.15f, draw, Sway.Out);
                    Put(at, blow, Sway.In);
                    Put(at + 0.2f, shaking, Sway.Out);
                    Put(at + 0.4f, blow, Sway.Both, true);
                    Put(at + 1.0f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "beat1":
                case "beat2":
                case "beat3":
                case "beat4":
                {
                    // Its open heart: the breast draws in, and strikes like a drum.
                    var draw = Wings(Of((Joint.HeadAhead, 4.7f), (Joint.HeadUp, 4.5f), (Joint.Pitch, 4), (Joint.Breath, -1.2f), (Joint.Jaw, 12)), 46, 34, 0.8f);
                    var beats = Wings(Of((Joint.HeadAhead, 5.3f), (Joint.HeadUp, 3.9f), (Joint.Pitch, -3), (Joint.Up, -0.2f), (Joint.Breath, 3.2f), (Joint.Jaw, 26)), 26, 42, 0.95f);
                    Put(at - 0.16f, draw, Sway.Both);
                    Put(at, beats, Sway.In);
                    Put(at + 0.22f, Blend(beats, draw, 0.5f), Sway.Out, true);
                    Put(at + 0.7f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "draw":
                case "draw2":
                case "pull":
                case "pull2":
                case "pull3":
                {
                    // Its wings open as far as they go and it breathes the light in, a stroke at a time; then lets it out.
                    bool out_ = beat == "draw2";
                    var open = Wings(Of((Joint.HeadAhead, 4.4f), (Joint.HeadUp, 5.6f), (Joint.HeadPitch, 16), (Joint.Jaw, 30), (Joint.Breath, 1.4f), (Joint.Pitch, 5), (Joint.TailLift, 10)), 62, 6, 1);
                    var stroke = Wings(Of((Joint.HeadAhead, 4.8f), (Joint.HeadUp, 4.9f), (Joint.HeadPitch, 6), (Joint.Jaw, 34), (Joint.Breath, 2.8f), (Joint.Pitch, 0), (Joint.Up, -0.2f)), 6, 24, 1);
                    if (out_)
                    {
                        stroke = Wings(Of((Joint.HeadAhead, 6.0f), (Joint.HeadUp, 3.4f), (Joint.HeadPitch, 0), (Joint.Jaw, 46), (Joint.Breath, -0.6f), (Joint.Pitch, -7), (Joint.Ahead, 0.4f), (Joint.TailLift, 8)), 12, 44, 1);
                    }
                    Put(at - MathF.Min(0.3f, lead * 0.4f), open, Sway.Both);
                    Put(at, stroke, Sway.In);
                    Put(at + 0.14f, Blend(stroke, open, 0.12f), Sway.Out);
                    Put(at + 0.85f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "dive":
                {
                    // Down on its haunches, one stroke, and up; it comes down with its feet before it.
                    float leaves = MathF.Max(_clock + 0.05f, at - lead + 0.3f);
                    var crouch = Wings(Of((Joint.Up, -0.55f), (Joint.Pitch, 4), (Joint.HeadUp, 2.7f), (Joint.HeadAhead, 5.2f), (Joint.HeadPitch, 6), (Joint.HeadYaw, aim * 0.6f), (Joint.TailLift, 4)), 70, 14, 1);
                    var leap = Flown(16, 5.2f, 4.8f, -8, 8, 30, -14);
                    var glide = Flown(4, 5.8f, 3.6f, -16, 52, 14, 6);
                    var stoop = Flown(-14, 6.0f, 2.3f, -30, 68, 40, 24);
                    for (int foot = 0; foot < 2; foot++) Foot(stoop, foot, 0.9f, 0.2f, -0.35f);
                    var land = Wings(Of((Joint.Up, -0.75f), (Joint.Pitch, -7), (Joint.HeadUp, 1.9f), (Joint.HeadAhead, 6.0f), (Joint.HeadPitch, 0), (Joint.Jaw, 36), (Joint.TailLift, 18)), -4, 22, 1);
                    Foot(land, 0, 0.6f, 0.5f, 0);
                    Foot(land, 1, 0.6f, 0.5f, 0);
                    Foot(land, 2, 0, 0.35f, 0);
                    Foot(land, 3, 0, 0.35f, 0);
                    var sunk = land.Copy();
                    sunk[Joint.Up] = -0.95f;
                    sunk[Joint.HeadUp] = 1.6f;
                    Put(leaves, crouch, Sway.Both);
                    Put(leaves + (at - leaves) * 0.18f, leap, Sway.Out);
                    Put(leaves + (at - leaves) * 0.52f, glide, Sway.Both);
                    Put(at - (at - leaves) * 0.16f, stoop, Sway.Both);
                    Put(at, land, Sway.In);
                    Put(at + 0.08f, sunk, Sway.Out);
                    Put(at + 0.34f, Blend(sunk, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    Put(at + 0.9f, DragonPose.Guard(), Sway.Both, true);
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
                    var up = Wings(Of((Joint.HeadUp, 3.4f), (Joint.Up, -0.25f), (Joint.Pitch, 3)), 64, 10, 1);
                    var down = Wings(Of((Joint.HeadUp, 3.0f), (Joint.Up, -0.1f), (Joint.Pitch, -4), (Joint.Jaw, 22)), 2, 30, 1);
                    Put(at - 0.2f, up, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.5f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "shed1":
                case "shed2":
                case "shed3":
                {
                    // It shakes itself from the neck back, and the stones fly off its spines.
                    float s = beat == "shed2" ? -1 : 1;
                    if (run % 2 == 1) s = -s;
                    var one = Wings(Of((Joint.Roll, 11 * s), (Joint.Up, -0.3f), (Joint.Pitch, -3), (Joint.HeadUp, 2.9f), (Joint.HeadAhead, 5.2f), (Joint.HeadSide, 0.9f * s), (Joint.HeadRoll, -20 * s), (Joint.HeadYaw, 16 * s), (Joint.TailRoot, -22 * s), (Joint.TailOn, -30 * s), (Joint.TailLift, 14)), 36, 46, 0.6f);
                    var two = Wings(Of((Joint.Roll, -8 * s), (Joint.Up, 0.12f), (Joint.Pitch, 2), (Joint.HeadUp, 3.5f), (Joint.HeadAhead, 5.4f), (Joint.HeadSide, -0.7f * s), (Joint.HeadRoll, 16 * s), (Joint.HeadYaw, -12 * s), (Joint.Jaw, 18), (Joint.TailRoot, 18 * s), (Joint.TailOn, 36 * s), (Joint.TailLift, 18)), 50, 38, 0.7f);
                    // The stones are thrown a while before they come down.
                    Put(at - 0.52f, one, Sway.Both);
                    Put(at - 0.36f, two, Sway.In);
                    Put(at + 0.1f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "fall_mid":
                {
                    var call = Wings(Of((Joint.HeadAhead, 4.3f), (Joint.HeadUp, 6.0f), (Joint.HeadPitch, 34), (Joint.Jaw, 34), (Joint.Pitch, 7), (Joint.Breath, 1.6f)), 66, 12, 1);
                    var down = Wings(Of((Joint.HeadAhead, 6.0f), (Joint.HeadUp, 2.4f), (Joint.HeadPitch, -8), (Joint.Pitch, -8), (Joint.Up, -0.25f), (Joint.Jaw, 30)), 4, 34, 1);
                    Put(at - lead * 0.55f, call, Sway.Both);
                    Put(at - 0.16f, call, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.2f, Blend(down, DragonPose.Guard(), 0.1f), Sway.Out);
                    Put(at + 0.9f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "chain":
                {
                    // Hauled in hand over hand: its head goes round with it, and its wings close a little each time.
                    float s = run % 2 == 0 ? 1 : -1;
                    var reach = Wings(Of((Joint.HeadAhead, 5.4f), (Joint.HeadUp, 4.9f), (Joint.HeadYaw, 34 * s), (Joint.HeadSide, 1.1f * s), (Joint.HeadPitch, 10), (Joint.Jaw, 24), (Joint.Pitch, 4), (Joint.Roll, 4 * s)), 60 - run * 6, 8, 1);
                    var haul = Wings(Of((Joint.HeadAhead, 4.2f), (Joint.HeadUp, 4.0f), (Joint.HeadYaw, -12 * s), (Joint.HeadSide, -0.3f * s), (Joint.HeadPitch, -14), (Joint.Jaw, 6), (Joint.Pitch, 1), (Joint.Ahead, -0.35f), (Joint.Up, -0.15f - 0.1f * run), (Joint.Roll, -3 * s)), 48 - run * 8, -8 - run * 8, 0.95f - run * 0.08f);
                    Put(at - 0.32f, reach, Sway.Both);
                    Put(at, haul, Sway.In);
                    Put(at + 0.12f, haul, Sway.Both);
                    Put(at + 0.8f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "burst":
                case "flare":
                case "clap":
                {
                    bool clap = beat == "clap";
                    var shut = Wings(Of((Joint.Up, -0.45f), (Joint.HeadAhead, 4.6f), (Joint.HeadUp, 2.9f), (Joint.HeadPitch, -22), (Joint.Breath, 2.4f), (Joint.Pitch, -3)), clap ? 70 : 30, clap ? 2 : -26, clap ? 1 : 0.8f);
                    var open = Wings(Of((Joint.Up, 0), (Joint.HeadAhead, 5.4f), (Joint.HeadUp, 4.9f), (Joint.HeadPitch, 14), (Joint.Jaw, 44), (Joint.Pitch, 5), (Joint.TailLift, 14)), clap ? -8 : 44, clap ? 10 : 26, 1);
                    Put(at - 0.24f, shut, Sway.Both);
                    Put(at, open, Sway.In);
                    Put(at + 0.16f, Blend(open, shut, 0.1f), Sway.Out);
                    Put(at + 0.85f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                // ---- 떨어지는 별비, 붉은 초신성 ----
                case "lift":
                {
                    // Down on its haunches a good while, then off with one stroke; and it stays up until it is told to come down.
                    var crouch = Wings(Of((Joint.Up, -0.6f), (Joint.Pitch, 3), (Joint.HeadUp, 2.6f), (Joint.HeadAhead, 5.1f), (Joint.HeadPitch, 14), (Joint.TailLift, 2)), 58, 20, 1);
                    var deep = crouch.Copy();
                    deep[Joint.Up] = -0.95f;
                    deep[Joint.HeadUp] = 2.2f;
                    Wings(deep, 80, 8, 1);
                    Put(at - lead * 0.6f, crouch, Sway.Both);
                    Put(at - 0.2f, deep, Sway.Both);
                    Put(at, Flown(20, 5.0f, 5.2f, 4, -2, 26, -18), Sway.In);
                    Put(at + 0.4f, Glide(0), Sway.Out);
                    Put(at + 1.6f, Glide(0), Sway.Both, true);
                    _leaves = at - 0.12f;
                    _lands = at + 9;
                    _hangs = true;
                    break;
                }
                case "lane":
                {
                    // Low over whoever it is after, one long stroke of its wings to each pass, leaning into the turn to the next.
                    float s = run % 2 == 0 ? 1 : -1;
                    var bank = Glide(9 * s);
                    Wings(bank, 58, 10, 1);
                    var stroke = Flown(6, 5.8f, 4.2f, -14, 4, 30, 8);
                    stroke[Joint.Roll] = 5 * s;
                    var sheds = Glide(-3 * s);
                    Wings(sheds, 14, 26, 1);
                    Put(at - 0.55f, bank, Sway.Both);
                    Put(at - 0.22f, stroke, Sway.In);
                    Put(at, sheds, Sway.Out);
                    Put(at + 0.4f, Glide(0), Sway.Both, true);
                    break;
                }
                case "plunge":
                {
                    // It stands up in the air, its wings above it, and drops into the pit.
                    var rears = Flown(24, 4.6f, 5.4f, -26, 72, 4, -10);
                    var stoop = Flown(-16, 6.0f, 2.2f, -34, 74, 42, 26);
                    for (int foot = 0; foot < 4; foot++) Foot(stoop, foot, foot < 2 ? 0.9f : 0.3f, 0.3f, -0.35f);
                    var land = Wings(Of((Joint.Up, -0.8f), (Joint.Pitch, -8), (Joint.HeadUp, 1.8f), (Joint.HeadAhead, 6.1f), (Joint.HeadPitch, 0), (Joint.Jaw, 40), (Joint.TailLift, 24)), -8, 20, 1);
                    for (int foot = 0; foot < 4; foot++) Foot(land, foot, foot < 2 ? 0.6f : 0, 0.5f, 0);
                    var sunk = land.Copy();
                    sunk[Joint.Up] = -1;
                    sunk[Joint.HeadUp] = 1.5f;
                    Put(at - 0.62f, rears, Sway.Both);
                    Put(at - 0.24f, stoop, Sway.Both);
                    Put(at, land, Sway.In);
                    Put(at + 0.09f, sunk, Sway.Out);
                    Put(at + 0.3f, Blend(sunk, DragonPose.Guard(), 0.3f), Sway.Both, true);
                    Put(at + 0.9f, DragonPose.Guard(), Sway.Both, true);
                    // A finisher seen from here on only (joined under way): up at once, to come down.
                    if (!_hangs || _lands < _clock) _leaves = _clock - 0.6f;
                    _lands = at;
                    _hangs = true;
                    break;
                }
                case "quake":
                {
                    // Up on its haunches and down on both paws: what still hangs in the sky is shaken loose.
                    var up = Wings(Of((Joint.Pitch, 17), (Joint.Ahead, -0.3f), (Joint.HeadUp, 5.9f), (Joint.HeadAhead, 4.3f), (Joint.HeadPitch, 20), (Joint.Jaw, 34), (Joint.Breath, 1.4f)), 72, 10, 1);
                    Foot(up, 0, 0.3f, 0.2f, 1.7f);
                    Foot(up, 1, 0.3f, 0.2f, 1.7f);
                    var down = Wings(Of((Joint.Pitch, -12), (Joint.Ahead, 0.4f), (Joint.HeadUp, 2.0f), (Joint.HeadAhead, 6.2f), (Joint.HeadPitch, -4), (Joint.Jaw, 46), (Joint.TailLift, 16)), 0, 32, 1);
                    Foot(down, 0, 1.0f, 0.5f, 0);
                    Foot(down, 1, 1.0f, 0.5f, 0);
                    Put(at - 0.42f, up, Sway.Both);
                    Put(at - 0.14f, up, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.2f, Blend(down, DragonPose.Guard(), 0.2f), Sway.Out, true);
                    Put(at + 0.8f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "tail":
                {
                    // Its tail right up over it and round, all of its weight behind it, and the star in it.
                    const float s = -1;
                    var wind = Wings(Of((Joint.Bend, 20 * s), (Joint.Roll, 6 * s), (Joint.TailRoot, 66 * s), (Joint.TailOn, 74 * s), (Joint.TailCurl, 50 * s), (Joint.TailLift, 34), (Joint.HeadYaw, 64 * s), (Joint.HeadSide, 1.4f * s), (Joint.HeadAhead, 4.7f), (Joint.HeadUp, 4.2f), (Joint.Jaw, 18)), 52, 32, 0.75f);
                    var high = wind.Copy();
                    high[Joint.TailLift] = 52;
                    high[Joint.TailRoot] = 78 * s;
                    high[Joint.Up] = -0.2f;
                    var through = Wings(Of((Joint.Bend, -14 * s), (Joint.TailRoot, 0), (Joint.TailOn, 50 * s), (Joint.TailCurl, 80 * s), (Joint.TailLift, 2), (Joint.HeadYaw, 10 * s), (Joint.Jaw, 34), (Joint.Pitch, -4)), 26, 44, 1);
                    var past = through.Copy();
                    past[Joint.TailRoot] = -62 * s;
                    past[Joint.TailOn] = -40 * s;
                    past[Joint.TailCurl] = 20 * s;
                    past[Joint.TailLift] = 4;
                    Put(at - lead * 0.5f, wind, Sway.Both);
                    Put(at - 0.16f, high, Sway.Out);
                    Put(at - 0.01f, through, Sway.In);
                    Put(at + 0.13f, past, Sway.Out);
                    Put(at + 0.32f, Blend(past, DragonPose.Guard(), 0.2f), Sway.Both, true);
                    Put(at + 0.9f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "choke":
                {
                    // Its head round to the pit it is after, back, and all it has down into it.
                    float to = Math.Clamp(way, -75, 75);
                    var draws = Wings(Of((Joint.HeadAhead, 4.2f), (Joint.HeadUp, 5.2f), (Joint.HeadPitch, 10), (Joint.HeadYaw, to * 0.7f), (Joint.HeadSide, 0.012f * to), (Joint.Pitch, 6), (Joint.Breath, 3.2f), (Joint.Jaw, 12)), 48, 24, 0.8f);
                    var pours = Wings(Of((Joint.HeadAhead, 6.0f), (Joint.HeadUp, 2.6f), (Joint.HeadPitch, -16), (Joint.HeadYaw, to), (Joint.HeadSide, 0.016f * to), (Joint.Pitch, -7), (Joint.Breath, -0.4f), (Joint.Jaw, 52), (Joint.TailLift, 12)), 20, 40, 0.9f);
                    Put(at - 0.46f, draws, Sway.Both);
                    Put(at - 0.12f, draws, Sway.Both);
                    Put(at, pours, Sway.In);
                    Put(at + 0.3f, pours, Sway.Both, true);
                    Put(at + 0.65f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "last":
                {
                    var high = Wings(Of((Joint.HeadAhead, 4.0f), (Joint.HeadUp, 6.3f), (Joint.HeadPitch, 26), (Joint.Jaw, 20), (Joint.Pitch, 10), (Joint.Breath, 2.4f)), 76, 2, 1);
                    var down = Wings(Of((Joint.HeadAhead, 6.2f), (Joint.HeadUp, 1.5f), (Joint.HeadPitch, -4), (Joint.Pitch, -13), (Joint.Up, -0.5f), (Joint.Jaw, 40), (Joint.TailLift, 20)), -8, 30, 1);
                    Put(at - 0.55f, high, Sway.Both);
                    Put(at - 0.14f, high, Sway.Both);
                    Put(at, down, Sway.In);
                    Put(at + 0.5f, Blend(down, DragonPose.Guard(), 0.08f), Sway.Out);
                    break;
                }
                case "wing":
                {
                    // The star has run up into one wing: that one goes up alone, and comes down flat on its side of the crater.
                    int w = way > 0 ? 0 : 1;
                    float s = w == 0 ? 1 : -1;
                    var raised = One(Of((Joint.Roll, -11 * s), (Joint.Aside, -0.35f * s), (Joint.HeadYaw, 46 * s), (Joint.HeadSide, 0.9f * s), (Joint.HeadUp, 3.6f), (Joint.HeadAhead, 5.0f), (Joint.TailRoot, 18 * s), (Joint.Breath, 1.4f)), w, 88, -6, 1, 6, 34, 0.7f);
                    var held = raised.Copy();
                    held[Joint.Roll] = -14 * s;
                    held[Joint.Up] = -0.2f;
                    var beats = One(Of((Joint.Roll, 12 * s), (Joint.Aside, 0.4f * s), (Joint.HeadYaw, 30 * s), (Joint.HeadSide, 0.5f * s), (Joint.HeadUp, 3.0f), (Joint.Jaw, 34), (Joint.TailRoot, -14 * s)), w, -14, 16, 1, 34, 20, 0.8f);
                    Put(at - lead * 0.45f, raised, Sway.Both);
                    Put(at - 0.15f, held, Sway.Both);
                    Put(at, beats, Sway.In);
                    Put(at + 0.18f, Blend(beats, raised, 0.12f), Sway.Out, true);
                    Put(at + 0.7f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "crown":
                {
                    // And into its head: its neck goes back like a bow, and all of the star's fire is out before it.
                    var draw = Wings(Of((Joint.HeadAhead, 3.7f), (Joint.HeadUp, 5.6f), (Joint.HeadPitch, 22), (Joint.Pitch, 11), (Joint.Ahead, -0.7f), (Joint.Breath, 3.4f), (Joint.Jaw, 18), (Joint.TailLift, 8)), 74, 12, 1);
                    var one = Wings(Of((Joint.HeadAhead, 6.4f), (Joint.HeadUp, 2.4f), (Joint.HeadPitch, -8), (Joint.HeadYaw, 40), (Joint.HeadSide, 1.1f), (Joint.Pitch, -9), (Joint.Ahead, 0.7f), (Joint.Breath, -0.6f), (Joint.Jaw, 50), (Joint.TailLift, 12)), 10, 48, 1);
                    var other = one.Copy();
                    other[Joint.HeadYaw] = -40;
                    other[Joint.HeadSide] = -1.1f;
                    Put(at - lead * 0.5f, Blend(DragonPose.Guard(), draw, 0.7f), Sway.Both);
                    Put(at - 0.14f, draw, Sway.Out);
                    Put(at, one, Sway.In);
                    Put(at + 0.34f, other, Sway.Both);
                    Put(at + 0.6f, Blend(other, DragonPose.Guard(), 0.4f), Sway.Both, true);
                    break;
                }
                case "swell":
                {
                    // The star grows in its breast: each time it is further open, and what is over drives out of it.
                    float more = MathF.Min(run, 2);
                    var holds = Wings(Of((Joint.Up, -0.35f), (Joint.HeadAhead, 4.4f), (Joint.HeadUp, 3.2f), (Joint.HeadPitch, -24), (Joint.Breath, 1.8f + 0.7f * more), (Joint.Pitch, -3)), 26, -20, 0.8f);
                    var swells = Wings(Of((Joint.Up, 0.05f + 0.08f * more), (Joint.HeadAhead, 4.8f), (Joint.HeadUp, 5.0f + 0.5f * more), (Joint.HeadPitch, 16 + 6 * more), (Joint.Jaw, 26 + 8 * more), (Joint.Pitch, 6 + 2 * more), (Joint.Breath, 2.6f + 0.6f * more), (Joint.TailLift, 12)), 48 + 10 * more, 20, 1);
                    Put(at - 0.34f, holds, Sway.Both);
                    Put(at - 0.12f, holds, Sway.Both);
                    Put(at, swells, Sway.In);
                    Put(at + 0.3f, Blend(swells, DragonPose.Guard(), 0.3f), Sway.Out, true);
                    Put(at + 0.7f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "cave":
                {
                    // Curled down about what falls in on it, one wing held out low over the room there is and the other shut;
                    // tighter with each.
                    int w = way > 0 ? 0 : 1;
                    float s = w == 0 ? 1 : -1, more = MathF.Min(run, 2);
                    var curls = One(Of((Joint.Up, -0.5f - 0.12f * more), (Joint.HeadAhead, 4.0f), (Joint.HeadUp, 3.0f - 0.2f * more), (Joint.HeadPitch, -34), (Joint.HeadSide, -0.7f * s), (Joint.HeadYaw, -30 * s), (Joint.Breath, 2.8f - 0.5f * more), (Joint.Roll, -5 * s), (Joint.TailRoot, -34 * s), (Joint.TailOn, -80 * s), (Joint.TailCurl, -60 * s)), w, 16, 2, 1, 38, 64, 0.2f);
                    var tight = curls.Copy();
                    tight[Joint.Up] -= 0.3f;
                    tight[Joint.Breath] -= 1.2f;
                    tight[Joint.HeadUp] -= 0.5f;
                    if (run == 0) Put(at - lead * 0.45f, curls, Sway.Both);
                    Put(at - 0.14f, curls, Sway.Both);
                    Put(at, tight, Sway.In);
                    Put(at + 0.26f, curls, Sway.Out);
                    Put(at + 0.7f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "ray":
                case "flip":
                {
                    // Shut tight, and flung open with its light coming out of every part of it; the second time from the other side.
                    float s = beat == "ray" ? 1 : -1;
                    var shut = Wings(Of((Joint.Up, -0.7f), (Joint.HeadAhead, 4.0f), (Joint.HeadUp, 2.9f), (Joint.HeadPitch, -30), (Joint.HeadYaw, -20 * s), (Joint.Breath, 2.4f), (Joint.Roll, 5 * s), (Joint.TailRoot, 34 * s), (Joint.TailOn, 60 * s)), 24, -36, 0.85f);
                    var flung = Wings(Of((Joint.Up, 0.05f), (Joint.HeadAhead, 6.1f), (Joint.HeadUp, 4.4f), (Joint.HeadPitch, 6), (Joint.Jaw, 48), (Joint.Pitch, 2), (Joint.Roll, -4 * s), (Joint.Breath, 0.2f), (Joint.TailLift, 14)), 22, 14, 1);
                    Put(at - 0.36f, shut, Sway.Both);
                    Put(at - 0.12f, shut, Sway.Both);
                    Put(at, flung, Sway.In);
                    Put(at + 0.2f, Blend(flung, shut, 0.15f), Sway.Out);
                    Put(at + 0.6f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                case "core":
                {
                    // Shut round it with both wings, smaller and smaller; its breast gives, and it stands in the roar of it
                    // with its head thrown back until it is over. What goes out past it then ("shell") is the same stroke.
                    var shut = Wings(Of((Joint.Up, -0.7f), (Joint.HeadAhead, 3.9f), (Joint.HeadUp, 2.7f), (Joint.HeadPitch, -40), (Joint.Breath, 2.6f), (Joint.Pitch, -2), (Joint.TailRoot, 30), (Joint.TailOn, 90), (Joint.TailCurl, 70)), 22, -46, 0.85f);
                    var tight = shut.Copy();
                    tight[Joint.Up] = -1;
                    tight[Joint.Breath] = 3.8f;
                    tight[Joint.HeadUp] = 2.2f;
                    var open = Wings(Of((Joint.Up, 0.15f), (Joint.HeadAhead, 4.4f), (Joint.HeadUp, 6.2f), (Joint.HeadPitch, 34), (Joint.Jaw, 50), (Joint.Pitch, 11), (Joint.Breath, 0.6f), (Joint.TailLift, 22), (Joint.TailOn, 10)), 56, 6, 1);
                    Put(at - lead * 0.5f, shut, Sway.Both);
                    Put(at - 0.16f, tight, Sway.Both);
                    Put(at, open, Sway.In);
                    Put(at + 0.55f, Blend(open, DragonPose.Guard(), 0.15f), Sway.Out);
                    Put(at + 1.3f, DragonPose.Guard(), Sway.Both, true);
                    break;
                }
                default:
                    _blows--;
                    return;
            }
            Weave(before);
        }

        // One wing for itself (0 its left), and the other.
        static DragonPose One(DragonPose pose, int wing, float up, float back, float open, float otherUp, float otherBack, float otherOpen)
        {
            Wings(pose, otherUp, otherBack, otherOpen);
            pose[Joint.WingUp0 + wing * 3] = up;
            pose[Joint.WingBack0 + wing * 3] = back;
            pose[Joint.WingOpen0 + wing * 3] = open;
            return pose;
        }

        // Its wings out flat over what is under it, leaning so far.
        static DragonPose Glide(float lean)
        {
            var pose = Flown(4, 5.8f, 3.7f, -18, 30, 12, 6);
            pose[Joint.Roll] = lean;
            return pose;
        }

        static DragonPose Blend(DragonPose a, DragonPose b, float t)
        {
            var into = a.Copy();
            DragonPose.Mix(a, b, t, into);
            return into;
        }

        // In the air: every foot drawn up under it (feet go with the body there), the tail straight out behind.
        static DragonPose Flown(float pitch, float headAhead, float headUp, float headPitch, float wing, float back, float tail)
        {
            var pose = Wings(Of((Joint.Pitch, pitch), (Joint.HeadAhead, headAhead), (Joint.HeadUp, headUp), (Joint.HeadPitch, headPitch), (Joint.TailLift, tail), (Joint.TailOn, 12), (Joint.TailCurl, 14)), wing, back, 1);
            for (int foot = 0; foot < 4; foot++) Foot(pose, foot, foot < 2 ? -0.7f : -0.8f, -0.35f, foot < 2 ? 0.95f : 0.75f);
            return pose;
        }

        float _leaves = -9, _lands = -9;
        // Whether it stays up between the two, not in one leap from the one to the other.
        bool _hangs;

        // The keys of a blow just told, from `before` on, among those already there: what only settled after another one
        // gives way, and it starts from how it stands now.
        void Weave(int before)
        {
            float first = float.MaxValue;
            for (int i = before; i < _keys.Count; i++) first = MathF.Min(first, _keys[i].At);
            int blow = _blows;
            _keys.RemoveAll(k => k.Blow != blow && k.After && k.At > _clock);
            // A blow that lands within another's gathering: the one that gathers waits for it.
            float lands = float.MinValue;
            foreach (var key in _keys) if (key.Blow != blow && !key.After) lands = MathF.Max(lands, key.At);
            if (lands > first) _keys.RemoveAll(k => k.Blow == blow && k.At <= lands + 0.02f);
            // From here, unless a key it is on its way to is still to come.
            bool under = false;
            foreach (var key in _keys) under |= key.Blow != blow && key.At > _clock;
            if (!under)
            {
                _keys.RemoveAll(k => k.At <= _clock);
                _keys.Add(new Key { At = _clock, Pose = _now.Copy(), Blow = blow, Sway = Sway.Both });
            }
            _keys.Sort((a, b) => a.At.CompareTo(b.At));
        }

        // Called off: it reels, roars, falls or is somewhere else.
        public void Drop()
        {
            _keys.Clear();
            _leaves = _lands = -9;
            _hangs = false;
        }

        // ---- What it does apart from its blows: a whole of so many seconds from when it began ----

        public enum Whole { None, Asleep, Enter, Roar, Stun, Rise, Fall }

        Whole _whole;
        float _wholeFor = 1;

        public void Begin(Whole whole, float seconds)
        {
            if (whole == _whole) return;
            if (whole != Whole.None) Drop();
            // What it was in goes on into what comes: up from the ground after a stun is a stance of its own.
            _from = _now.Copy();
            _whole = whole;
            _wholeFor = MathF.Max(0.1f, seconds);
            _started = _clock;
            if (whole == Whole.None)
            {
                _keys.Clear();
                _keys.Add(new Key { At = _clock, Pose = _from, Sway = Sway.Both });
                _keys.Add(new Key { At = _clock + 0.55f, Pose = DragonPose.Guard(), Sway = Sway.Both, After = true });
            }
        }

        public Whole Doing => _whole;
        public float WholeShare => MathF.Min(1, (_clock - _started) / _wholeFor);

        static readonly DragonPose Curled = Lain(Wings(Of((Joint.Up, -1.35f), (Joint.HeadAhead, 3.7f), (Joint.HeadSide, 2.3f), (Joint.HeadUp, 0.75f), (Joint.HeadPitch, -4), (Joint.HeadYaw, 100), (Joint.TailRoot, 34), (Joint.TailOn, 116), (Joint.TailCurl, 60), (Joint.Jaw, 1), (Joint.Bend, 14)), 12, 58, 0.3f));
        static readonly DragonPose Down = Lain(Wings(Of((Joint.Up, -1.3f), (Joint.Roll, -7), (Joint.HeadAhead, 5.6f), (Joint.HeadSide, 0.7f), (Joint.HeadUp, 0.85f), (Joint.HeadPitch, 2), (Joint.HeadYaw, 22), (Joint.HeadRoll, -14), (Joint.Jaw, 14), (Joint.TailOn, 40), (Joint.TailCurl, 30)), -14, 34, 0.8f));
        static readonly DragonPose Dead = Lain(Wings(Of((Joint.Up, -1.45f), (Joint.Roll, -13), (Joint.Pitch, -3), (Joint.HeadAhead, 5.9f), (Joint.HeadSide, 0.7f), (Joint.HeadUp, 0.7f), (Joint.HeadPitch, 2), (Joint.HeadYaw, 24), (Joint.HeadRoll, -38), (Joint.Jaw, 20), (Joint.TailOn, -26), (Joint.TailCurl, -10), (Joint.Bend, -8)), -22, 40, 0.95f));

        static DragonPose Lain(DragonPose pose)
        {
            Foot(pose, 0, 0.7f, 0.45f, 0);
            Foot(pose, 1, 0.7f, 0.45f, 0);
            Foot(pose, 2, 0.35f, 0.5f, 0);
            Foot(pose, 3, 0.35f, 0.5f, 0);
            return pose;
        }

        // Stances over the length of it, for what is not a blow.
        static readonly (float, DragonPose, Sway)[] Enters =
        {
            (0, Curled, Sway.Both),
            // It wakes: only its head comes up, and looks.
            (0.13f, Curled, Sway.Both),
            (0.25f, With(Curled, (Joint.HeadUp, 2.5f), (Joint.HeadYaw, 62), (Joint.HeadSide, 1.6f), (Joint.HeadAhead, 4.4f), (Joint.HeadPitch, 2)), Sway.Both),
            (0.33f, With(Curled, (Joint.HeadUp, 2.8f), (Joint.HeadYaw, 10), (Joint.HeadSide, 0.4f), (Joint.HeadAhead, 4.9f), (Joint.HeadPitch, -8), (Joint.Bend, 0)), Sway.Both),
            // Its fore end, then its haunches, and it shakes the ash off.
            (0.44f, With(DragonPose.Guard(), (Joint.Up, -0.7f), (Joint.Pitch, 11), (Joint.HeadUp, 3.4f), (Joint.HeadAhead, 5.0f), (Joint.TailOn, 80)), Sway.Both),
            (0.54f, With(DragonPose.Guard(), (Joint.Pitch, -5), (Joint.HeadUp, 2.9f), (Joint.Roll, 5), (Joint.TailOn, 40)), Sway.Both),
            (0.60f, With(DragonPose.Guard(), (Joint.Roll, -8), (Joint.HeadRoll, 14), (Joint.HeadSide, -0.5f), (Joint.TailRoot, 14)), Sway.Both),
            (0.655f, With(DragonPose.Guard(), (Joint.Roll, 6), (Joint.HeadRoll, -12), (Joint.HeadSide, 0.4f), (Joint.TailRoot, -14)), Sway.Both),
            // As tall as it is, its wings open, and it roars.
            (0.74f, Wings(With(DragonPose.Stand(), (Joint.HeadAhead, 3.9f), (Joint.HeadUp, 5.4f), (Joint.HeadPitch, -26), (Joint.Breath, 3), (Joint.Pitch, 3)), 70, 14, 1), Sway.Both),
            (0.79f, Wings(With(DragonPose.Stand(), (Joint.HeadAhead, 5.5f), (Joint.HeadUp, 5.8f), (Joint.HeadPitch, 16), (Joint.Jaw, 46), (Joint.Breath, -0.4f), (Joint.Pitch, 2), (Joint.TailLift, 14)), 40, 6, 1), Sway.In),
            (0.94f, Wings(With(DragonPose.Stand(), (Joint.HeadAhead, 5.4f), (Joint.HeadUp, 5.9f), (Joint.HeadPitch, 20), (Joint.Jaw, 42), (Joint.TailLift, 14)), 46, 6, 1), Sway.Both),
            (1, DragonPose.Guard(), Sway.Both),
        };

        static readonly (float, DragonPose, Sway)[] Roars =
        {
            (0.16f, Wings(With(DragonPose.Guard(), (Joint.Up, -0.5f), (Joint.HeadAhead, 4.2f), (Joint.HeadUp, 3.0f), (Joint.HeadPitch, -26), (Joint.Breath, 3), (Joint.Pitch, -3)), 24, 50, 0.55f), Sway.Both),
            (0.28f, Wings(With(DragonPose.Guard(), (Joint.HeadAhead, 5.3f), (Joint.HeadUp, 5.7f), (Joint.HeadPitch, 22), (Joint.Jaw, 48), (Joint.Pitch, 7), (Joint.Breath, -0.4f), (Joint.TailLift, 16)), 48, 4, 1), Sway.In),
            (0.86f, Wings(With(DragonPose.Guard(), (Joint.HeadAhead, 5.4f), (Joint.HeadUp, 5.6f), (Joint.HeadPitch, 18), (Joint.Jaw, 42), (Joint.Pitch, 5), (Joint.TailLift, 14)), 40, 8, 1), Sway.Both),
            (1, DragonPose.Guard(), Sway.Both),
        };

        static readonly (float, DragonPose, Sway)[] Stuns =
        {
            // Struck: its head flung aside, its knees go, and its chin is on the ground.
            (0.05f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 5.0f), (Joint.HeadAhead, 4.4f), (Joint.HeadSide, 1.3f), (Joint.HeadRoll, 26), (Joint.HeadYaw, 30), (Joint.Jaw, 40), (Joint.Pitch, 5), (Joint.Roll, 9)), 60, 10, 0.95f), Sway.Out),
            (0.17f, With(Down, (Joint.Up, -0.9f), (Joint.HeadUp, 1.9f), (Joint.Pitch, -8)), Sway.In),
            (0.22f, With(Down, (Joint.Up, -1.42f), (Joint.HeadUp, 0.75f)), Sway.In),
            (0.28f, With(Down, (Joint.HeadUp, 1.1f)), Sway.Out),
            (0.34f, Down, Sway.In),
            (0.66f, Down, Sway.Both),
            // It tries once, and sinks again.
            (0.74f, With(Down, (Joint.Up, -1.0f), (Joint.Pitch, 5), (Joint.HeadUp, 1.9f), (Joint.HeadRoll, 0)), Sway.Both),
            (0.80f, With(Down, (Joint.HeadUp, 1.1f)), Sway.In),
            (0.90f, With(DragonPose.Guard(), (Joint.Up, -0.5f), (Joint.Pitch, 8), (Joint.HeadUp, 2.6f), (Joint.HeadAhead, 5.2f)), Sway.Both),
            (1, DragonPose.Guard(), Sway.Both),
        };

        static readonly (float, DragonPose, Sway)[] Falls =
        {
            // One last breath that does not come; the fore legs go, then the haunches; the wings are the last to lie down.
            (0.07f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 5.2f), (Joint.HeadAhead, 4.2f), (Joint.HeadPitch, 10), (Joint.Jaw, 36), (Joint.Pitch, 7), (Joint.Roll, 6)), 58, 14, 0.95f), Sway.Out),
            (0.18f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 5.8f), (Joint.HeadAhead, 4.4f), (Joint.HeadPitch, 34), (Joint.Jaw, 46), (Joint.Pitch, 8), (Joint.Roll, -4), (Joint.Breath, 2)), 62, 8, 1), Sway.Both),
            (0.27f, Wings(With(DragonPose.Guard(), (Joint.HeadUp, 5.3f), (Joint.HeadAhead, 4.7f), (Joint.HeadPitch, 20), (Joint.Jaw, 30), (Joint.HeadSide, -0.5f), (Joint.Pitch, 3), (Joint.Roll, -6)), 40, 20, 0.95f), Sway.Both),
            (0.36f, Wings(With(DragonPose.Guard(), (Joint.Up, -0.6f), (Joint.Pitch, -13), (Joint.HeadUp, 2.6f), (Joint.HeadAhead, 5.7f), (Joint.Jaw, 22), (Joint.Roll, -5)), 50, 24, 0.95f), Sway.In),
            (0.41f, With(Dead, (Joint.HeadUp, 0.6f), (Joint.Up, -1.2f), (Joint.Pitch, -9), (Joint.Roll, -5)), Sway.In),
            (0.45f, With(Dead, (Joint.HeadUp, 1.0f), (Joint.Up, -1.2f), (Joint.Roll, -8)), Sway.Out),
            (0.50f, Wings(With(Dead, (Joint.HeadUp, 0.68f)), 24, 34, 0.95f), Sway.In),
            (0.70f, Wings(With(Dead), -12, 38, 0.95f), Sway.Both),
            (0.76f, Dead, Sway.In),
            (1, Dead, Sway.Both),
        };

        static DragonPose With(DragonPose pose, params (Joint, float)[] set)
        {
            pose = pose.Copy();
            foreach (var (joint, value) in set) pose[joint] = value;
            return pose;
        }

        static float Eased(float t, Sway sway)
        {
            t = MathF.Max(0, MathF.Min(1, t));
            switch (sway)
            {
                case Sway.In: return t * t * (0.35f + 0.65f * t);
                case Sway.Out: return 1 - (1 - t) * (1 - t);
                case Sway.Over: { float u = t - 1; return 1 + u * u * (2.4f * u + 1.4f); }
                default: return t * t * (3 - 2 * t);
            }
        }

        void Along((float At, DragonPose Pose, Sway Sway)[] keys, float share, DragonPose into)
        {
            float was = 0;
            var pose = _from;
            foreach (var key in keys)
            {
                if (share <= key.At)
                {
                    DragonPose.Mix(pose, key.Pose, key.At <= was ? 1 : Eased((share - was) / (key.At - was), key.Sway), into);
                    return;
                }
                (was, pose) = (key.At, key.Pose);
            }
            into.Set(pose);
        }

        // ---- A step of time ----

        // How far it has walked in it (tiles), how far it has turned (degrees, to its left), and which way it wants to
        // look (degrees off from where it faces).
        public void Step(float seconds, float walked, float turned, float look, bool walking)
        {
            _clock += seconds;
            Stepped = 0;
            var pose = _base;
            float follow = 1 - MathF.Exp(-seconds * 7);
            _spin += ((seconds > 0 ? turned / seconds : 0) - _spin) * follow;
            _stride += ((walking ? 1 : MathF.Min(0.6f, MathF.Abs(_spin) / 90)) - _stride) * follow;
            _look += (Aim(look) - _look) * (1 - MathF.Exp(-seconds * 4));
            // Its tail comes round after it, and its head goes before.
            _tailLag += (-_spin * 0.32f - _tailLag) * (1 - MathF.Exp(-seconds * 4));
            _headLag += (_spin * 0.22f - _headLag) * (1 - MathF.Exp(-seconds * 6));

            bool on = false;
            High = 0;
            if (_whole != Whole.None)
            {
                float share = WholeShare;
                var keys = _whole == Whole.Enter ? Enters : _whole == Whole.Roar ? Roars : _whole == Whole.Stun ? Stuns : _whole == Whole.Fall ? Falls : null;
                if (keys != null) Along(keys, share, pose);
                else pose.Set(Curled);
            }
            else
            {
                on = Swings(pose);
                if (_clock > _leaves && _clock < _lands)
                {
                    float u = (_clock - _leaves) / (_lands - _leaves);
                    // Up quickly, a while at its height, and down faster than it went.
                    if (_hangs) High = 5.2f * Eased((_clock - _leaves) / 0.6f, Sway.Out) * (1 - Eased(1 - (_lands - _clock) / 0.4f, Sway.In));
                    else High = 5.2f * (u < 0.55f ? Eased(u / 0.55f, Sway.Out) : 1 - Eased((u - 0.55f) / 0.45f, Sway.In));
                }
            }
            _now.Set(pose);
            var shown = _shown;
            shown.Set(pose);
            Live(shown, seconds, walked, turned, on);
            Burn(seconds, pose);
        }

        // Its stance on the way through its blows; false once it has none.
        bool Swings(DragonPose into)
        {
            while (_keys.Count > 1 && _keys[1].At <= _clock) _keys.RemoveAt(0);
            if (_keys.Count == 0)
            {
                into.Set(DragonPose.Guard());
                return false;
            }
            if (_keys.Count == 1)
            {
                into.Set(_keys[0].Pose);
                if (_keys[0].After) { _keys.Clear(); return false; }
                // Held at the end of a blow with nothing after it: back to its guard.
                if (_clock > _keys[0].At + 0.05f)
                {
                    _keys[0] = new Key { At = _clock, Pose = _keys[0].Pose, Blow = _keys[0].Blow };
                    _keys.Add(new Key { At = _clock + 0.8f, Pose = DragonPose.Guard(), After = true, Blow = _keys[0].Blow });
                }
                return true;
            }
            Key a = _keys[0], b = _keys[1];
            DragonPose.Mix(a.Pose, b.Pose, b.At <= a.At ? 1 : Eased((_clock - a.At) / (b.At - a.At), b.Sway), into);
            return true;
        }

        static readonly float[] GaitOf = { 0.25f, 0.75f, 0, 0.5f };
        const float Stride = 2.9f, Swing = 0.34f;
        readonly bool[] _off = new bool[4];

        // What never stops: breath, a gaze, the sway of its tail and wings, its walk.
        void Live(DragonPose pose, float seconds, float walked, float turned, bool busy)
        {
            bool lying = _whole == Whole.Asleep || _whole == Whole.Stun || _whole == Whole.Enter && WholeShare < 0.3f;
            bool dead = _whole == Whole.Fall && WholeShare > 0.45f;
            float still = dead ? MathF.Max(0, 1 - (WholeShare - 0.45f) * 8) : 1;
            float pace = lying ? 1.5f : 2.0f;
            float breath = MathF.Sin(_clock * pace) * still;
            pose[Joint.Breath] += breath * (lying ? 1.1f : 0.7f);
            pose[Joint.HeadUp] += MathF.Sin(_clock * pace - 0.7f) * 0.09f * still;
            pose[Joint.HeadAhead] += MathF.Sin(_clock * pace * 0.5f) * 0.06f * still;
            pose[Joint.WingUp0] += MathF.Sin(_clock * pace - 0.5f) * 2.2f * still;
            pose[Joint.WingUp1] += MathF.Sin(_clock * pace - 0.75f) * 2.2f * still;
            // Its tail is never quite still.
            float sway = dead ? 0 : lying ? 0.25f : busy ? 0.4f : 1;
            pose[Joint.TailRoot] += MathF.Sin(_clock * 1.1f) * 5 * sway + _tailLag;
            pose[Joint.TailOn] += MathF.Sin(_clock * 1.1f - 0.9f) * 12 * sway + _tailLag * 0.8f;
            pose[Joint.TailCurl] += MathF.Sin(_clock * 1.1f - 1.8f) * 14 * sway;
            if (_whole == Whole.None && !busy)
            {
                pose[Joint.HeadYaw] += _look * 0.8f + _headLag;
                pose[Joint.HeadSide] += 1.6f * MathF.Sin((_look * 0.8f + _headLag) * MathF.PI / 180);
                Restless(pose, seconds);
            }
            Tremble(pose);
            if (_whole != Whole.None || pose[Joint.Up] < -0.4f) return;

            // On its feet: one after another, each stays where it is set while the body goes on over it.
            float way = walked + MathF.Abs(turned) * 0.028f;
            _gait += way / Stride;
            float s = _stride * (High > 0 || busy ? 0 : 1);
            if (s < 0.02f) { Array.Clear(_off, 0, 4); return; }
            float along = walked >= way * 0.4f ? 1 : 0.25f;
            for (int foot = 0; foot < 4; foot++)
            {
                float u = _gait + GaitOf[foot];
                u -= MathF.Floor(u);
                bool air = u < Swing;
                float ahead, up = 0;
                if (air)
                {
                    float v = u / Swing;
                    ahead = -0.5f + Eased(v, Sway.Both);
                    up = MathF.Sin(v * MathF.PI) * (foot < 2 ? 0.75f : 0.6f);
                }
                else ahead = 0.5f - (u - Swing) / (1 - Swing);
                if (_off[foot] && !air) Stepped |= 1 << foot;
                _off[foot] = air;
                pose[Joint.FootA0 + foot * 3] += ahead * Stride * (1 - Swing) * s * along;
                pose[Joint.FootU0 + foot * 3] += up * s;
            }
            float roll = MathF.Sin((_gait + 0.1f) * MathF.PI * 2);
            pose[Joint.Roll] += roll * 3.2f * s;
            pose[Joint.Bend] += MathF.Sin((_gait + 0.3f) * MathF.PI * 2) * 6 * s;
            pose[Joint.Pitch] += MathF.Sin(_gait * MathF.PI * 4) * 1.2f * s;
            pose[Joint.Up] += MathF.Sin(_gait * MathF.PI * 4 + 1) * 0.07f * s;
            pose[Joint.HeadUp] += MathF.Sin(_gait * MathF.PI * 4 + 0.4f) * 0.16f * s;
            pose[Joint.HeadSide] -= roll * 0.16f * s;
            pose[Joint.TailRoot] -= roll * 7 * s;
            pose[Joint.WingUp0] += roll * 2.5f * s;
            pose[Joint.WingUp1] -= roll * 2.5f * s;
        }

        // Left alone a while: it scrapes the ground, or looks up at the star, or settles its wings.
        void Restless(DragonPose pose, float seconds)
        {
            if (_stride > 0.3f) { _restless = MathF.Max(_restless, 2); _habit = -9; }
            _restless -= seconds;
            if (_restless <= 0)
            {
                _restless = 6.5f;
                _habit = _clock;
                _kind = (_kind + 1) % 3;
            }
            float u = (_clock - _habit) / 2.2f;
            if (u < 0 || u > 1) return;
            float up = MathF.Sin(MathF.Min(1, MathF.Min(u, 1 - u) * 3.4f) * MathF.PI / 2);
            switch (_kind)
            {
                case 0:
                    // A fore foot drawn back over the stone, twice.
                    float rake = MathF.Sin(u * MathF.PI * 4);
                    pose[Joint.FootA0] += 0.6f * rake * up;
                    pose[Joint.FootU0] += MathF.Max(0, MathF.Cos(u * MathF.PI * 4)) * 0.4f * up;
                    pose[Joint.Roll] -= 3 * up;
                    pose[Joint.HeadUp] -= 0.7f * up;
                    pose[Joint.HeadPitch] -= 12 * up;
                    break;
                case 1:
                    pose[Joint.HeadUp] += 2.0f * up;
                    pose[Joint.HeadAhead] -= 1.0f * up;
                    pose[Joint.HeadPitch] += 34 * up;
                    pose[Joint.Jaw] += 6 * up;
                    break;
                default:
                    for (int s = 0; s < 2; s++)
                    {
                        pose[Joint.WingUp0 + s * 3] += (24 + 6 * MathF.Sin(u * 26 + s)) * up;
                        pose[Joint.WingOpen0 + s * 3] += 0.25f * up;
                    }
                    pose[Joint.HeadRoll] += 10 * up;
                    break;
            }
        }

        // Roaring, breathing fire, holding a star: it shakes.
        void Tremble(DragonPose pose)
        {
            float jaw = pose[Joint.Jaw], held = pose[Joint.Breath];
            float shake = jaw > 32 ? (jaw - 32) / 14 : 0;
            if (_whole == Whole.None) shake += MathF.Max(0, held - 2.2f) * 0.5f;
            if (shake <= 0 || _whole == Whole.Fall) return;
            shake = MathF.Min(1, shake);
            pose[Joint.HeadUp] += MathF.Sin(_clock * 47) * 0.05f * shake;
            pose[Joint.HeadSide] += MathF.Sin(_clock * 41 + 1) * 0.05f * shake;
            pose[Joint.Jaw] += MathF.Sin(_clock * 38) * 3 * shake;
            pose[Joint.WingUp0] += MathF.Sin(_clock * 34) * 2 * shake;
            pose[Joint.WingUp1] += MathF.Sin(_clock * 36 + 2) * 2 * shake;
        }

        // Its throat glows as it fills, and dims once it has breathed out.
        void Burn(float seconds, DragonPose pose)
        {
            float want = MathF.Max(0, MathF.Min(1, (pose[Joint.Breath] - 0.9f) / 1.6f));
            if (pose[Joint.Jaw] > 30 && _whole != Whole.Stun && _whole != Whole.Fall) want = 1;
            if (_whole == Whole.Asleep) want = 0;
            Fire += (want - Fire) * (1 - MathF.Exp(-seconds * (want > Fire ? 9 : 4)));
            float heat = _whole == Whole.Fall ? 0 : MathF.Max(0, (pose[Joint.Breath] - 2.2f) / 1.4f);
            Heat += (MathF.Min(1, heat) - Heat) * (1 - MathF.Exp(-seconds * 6));
        }
    }
}
