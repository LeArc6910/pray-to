using System;
using Game.Core;

namespace Game.Client
{
    // ---- How the void devourer is shown from one moment to the next: its head coming round with its weight behind it, its
    // body leaning over into the turn, its beat driven by the way it covers, what it has rested, and each motion gone into
    // from the last (WhaleFlow). The game and the previews both show it through this, so what is looked at there is what is
    // seen in the game (Docs/BossMotion.md). ----
    sealed class WhaleGait
    {
        // What it does, and the pose last shown for it.
        public WhaleMotion Motion { get; private set; }
        public WhalePose Pose { get; private set; }
        // Which way its body lies from the head back.
        public Vec2 Way { get; private set; }
        // Which way its head is shown to point (radians); how far it leans for how it turns; how fast it swims (1: as fast
        // as it goes about the isles) and how much further that has brought its slow beat.
        public float Faces { get; private set; }
        public float Leans { get; private set; }
        public float Pace { get; private set; }
        public float Swum { get; private set; }
        // How long it has been left alone, or worn out (seconds).
        public float RestFor { get; private set; }
        // Worth drawing more often: it is doing something.
        public bool Lively { get; private set; }

        readonly WhaleFlow _flow = new WhaleFlow();
        float _turn;
        bool _met, _falls;
        // Which side its tail is wound to: from one lash into the next it goes on from the side the last left it on.
        int _side = 1;

        public WhaleGait(Vec2 way) => Way = way;

        // The pose to show: which motion and how far it is (VoidDevourerArt.Pose), the clock its body beats by, the seconds
        // since the last (seen: no more than what is made up for at once) and those it was turned by, the way it faces, and
        // how fast it goes (tiles a second).
        public WhalePose Next(WhaleMotion motion, float at, float time, float seen, float turned, Vec2 facing, float speed, int phase, int awakening)
        {
            // A crossing is one straight line from the start, and down in the void it is not seen to turn.
            bool straight = motion == WhaleMotion.Pass || motion == WhaleMotion.Asleep;
            if (!_met || straight || Pose.Sunk > 0.97f)
            {
                (Faces, _turn, _met) = (facing.Angle, 0, true);
                Leans = Toward(Leans, 0, seen * 4);
            }
            else if (seen > 0)
            {
                Faces = WhaleFlow.Turned(Faces, facing.Angle, ref _turn, 16, 7, seen);
                // The body comes round for a while after the head.
                float behind = Faces - Way.Angle - MathF.PI;
                behind -= 2 * MathF.PI * MathF.Round(behind / (2 * MathF.PI));
                float lean = Math.Clamp(Math.Clamp(_turn * 0.16f, -0.6f, 0.6f) + 0.2f * Math.Clamp(behind, -1.4f, 1.4f), -0.7f, 0.7f);
                Leans += (lean - Leans) * (1 - MathF.Exp(-6 * seen));
            }
            Pace = Toward(Pace, motion == WhaleMotion.Pass ? 0 : Math.Min(speed / 3.6f, 1.2f), seen * 3);
            Swum += seen * 2.6f * Pace;
            RestFor = motion == Motion && (motion == WhaleMotion.Spent || Pace < 0.1f) ? RestFor + seen : 0;
            if (motion == WhaleMotion.TailWind && Motion != motion) _side = Motion == WhaleMotion.Tail ? -_side : 1;
            // Stunned it lies with its belly to whoever looks, whichever way it is headed.
            if (motion == WhaleMotion.Stun && Motion != motion) _side = MathF.Cos(facing.Angle) >= 0 ? 1 : -1;
            Motion = motion;
            Way = World.SwingBody(Way, facing, straight ? 100 : World.BodyTurn * turned);
            if (motion == WhaleMotion.Idle || motion == WhaleMotion.Spent) at = RestFor;

            var pose = VoidDevourerArt.Pose(motion, at, time, Faces, Way.Angle, phase, awakening, _side);
            if (motion != WhaleMotion.Asleep)
            {
                pose.Swim += Swum;
                if (!WhaleFlow.Strikes(motion))
                {
                    // Under way it lays its fins back and beats them; the more it turns the more all of it leans.
                    pose.Beat *= 1 + 0.35f * Pace;
                    pose.FinSweep = Math.Min(1, pose.FinSweep + 0.25f * Pace);
                    pose.FinRaise += 0.2f * Pace * MathF.Sin(pose.Swim);
                    pose.HeadLift -= 0.12f * Pace;
                }
                pose.Roll += Leans;
            }
            Pose = _flow.Next(motion, at, pose, seen);
            Lively = WhaleFlow.Strikes(motion) || _flow.Flowing || MathF.Abs(Leans) > 0.12f || motion is WhaleMotion.Enter or WhaleMotion.Roar or WhaleMotion.PartLost;
            return Pose;
        }

        // Its fall (t: how far through it), out of the pose the last blow found it in and lying as it lay then.
        public WhalePose Falls(float t, float time, float seen, int awakening)
        {
            if (!_falls) (_falls, Faces, Way, Lively) = (true, Pose.Facing, Vec2.FromAngle(Pose.Body), true);
            Motion = WhaleMotion.Die;
            var pose = VoidDevourerArt.Pose(WhaleMotion.Die, t, time, Faces, Way.Angle, 3, awakening);
            pose.Swim += Swum;
            return Pose = _flow.Next(WhaleMotion.Die, t, pose, seen);
        }

        static float Toward(float from, float to, float most) => from + Math.Clamp(to - from, -most, most);
    }
}
