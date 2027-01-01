using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // The pace of a boss's fight (Docs/BossPace.md): from one telegraph to the next, the empty time between a blow's last
    // danger and the next telegraph (or a finisher's name), and from one finisher's name to the next in the same phase.
    // Each body of a pair is watched by itself.
    sealed class PaceWatch
    {
        sealed class Body
        {
            public BossState Was;
            public int Phase = 1;
            public long Telegraph = -1, Danger = -1, Named = -1;
            public bool Finished;
        }

        readonly Dictionary<int, Body> _bodies = new Dictionary<int, Body>();
        readonly List<float> _telegraphs = new List<float>(), _rests = new List<float>(), _afterFinisher = new List<float>(), _finishers = new List<float>();
        int _named;

        public void Watch(World world, Boss boss)
        {
            if (!_bodies.TryGetValue(boss.Id, out var body)) _bodies[boss.Id] = body = new Body();
            // Asleep, roaring, in an interlude or down, its pace starts over.
            if (boss.IsDead || boss.State is BossState.Dormant or BossState.Enter or BossState.Roar or BossState.Interlude or BossState.Down)
            {
                body.Telegraph = body.Danger = -1;
                body.Finished = false;
                if (boss.State == BossState.Dormant || boss.Phase != body.Phase) body.Named = -1;
            }
            body.Phase = boss.Phase;
            // (Scattering into its rats is a blow begun as well, or how it comes to where it winds one up.)
            bool begins = boss.State is BossState.Telegraph or BossState.Scatter && !(body.Was is BossState.Telegraph or BossState.Scatter);
            bool named = boss.State == BossState.Announce && body.Was != BossState.Announce;
            // A repeat or a further run of the same blow comes while it is still under way: no new one.
            if ((begins && body.Was != BossState.Announce || named) && body.Danger >= 0 && world.Tick - body.Danger > 1)
                (body.Finished ? _afterFinisher : _rests).Add(Seconds(world.Tick - body.Danger));
            if (begins)
            {
                if (body.Telegraph >= 0) _telegraphs.Add(Seconds(world.Tick - body.Telegraph));
                body.Telegraph = world.Tick;
            }
            if (named)
            {
                if (body.Named >= 0) _finishers.Add(Seconds(world.Tick - body.Named));
                body.Named = world.Tick;
                _named++;
            }
            if (world.Dangerous(boss))
            {
                body.Danger = world.Tick;
                if (boss.Attack != null) body.Finished = boss.FinisherOn != null;
            }
            body.Was = boss.State;
        }

        static float Seconds(long ticks) => ticks / (float)World.TicksPerSecond;

        static string Spread(List<float> list)
        {
            if (list.Count == 0) return "없음";
            list.Sort();
            float At(float share) => list[(int)MathF.Round((list.Count - 1) * share)];
            return $"중앙 {At(0.5f):0.00}초 (25% {At(0.25f):0.00}, 75% {At(0.75f):0.00}, 최소 {list[0]:0.00}, {list.Count}번)";
        }

        public void Print()
        {
            Console.WriteLine("  예고 시작 간격: " + Spread(_telegraphs));
            Console.WriteLine("  일반 공격 뒤 빈 시간: " + Spread(_rests));
            Console.WriteLine("  필살기 뒤 빈 시간: " + Spread(_afterFinisher));
            Console.WriteLine($"  필살기 이름 간격: {Spread(_finishers)} · 이름이 뜬 횟수 {_named}번");
        }
    }
}
