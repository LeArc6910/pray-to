using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- How a boss moves from one picture to the next (Docs/BossMotion.md): what every boss's drawing can share. Nothing
    // here decides when a blow lands; it only fills the way there. A boss turns through the views between instead of
    // flipping over in one frame, keeps the way it means to face while its aim wavers on the line between two, and walks
    // by the floor it covers, so its feet do not slide. ----
    sealed partial class WorldView
    {
        // A turn of one view on the spot or walking, and the least a turn may take per view when a blow is near.
        const float TurnSeconds = 0.065f, TurnRushed = 0.016f;
        // How far past the line to the next view the aim has to go (of a view) before the boss turns to it.
        const float TurnSlack = 0.62f;
        // A body that stood still this short between two moves was walking all along.
        const float WalkGrace = 0.12f;

        // What a boss's drawing remembers from frame to frame. A boss that remembers more of its own (its last pose, the
        // frames drawn between two) keeps it in a class of its own made from this one, in its own file.
        class BossMotion
        {
            // The view it means to face, the one drawn, and when it may turn on.
            public int Meant = -1, Shown = -1;
            public float TurnsOn;
            public float TurningSince = -1;
            // The floor covered in this walk (tiles), and when it last moved.
            public float Ran, MovedAt = -1;
            // How far it is through its breaths.
            public float Breath;
            // A blow felt: when the flinch began.
            public float FlinchAt = -99;
            // The pose and frame drawn last, as the boss's own numbers.
            public int Pose = -1, Frame;
            // The frames drawn between the pose it left and the one it goes to: from which frame of the one to which of the
            // other, how many there are, and since when.
            public int From, FromFrame, To, ToFrame, Joints;
            public float JointSince;
        }

        readonly Dictionary<int, BossMotion> _bossMotions = new Dictionary<int, BossMotion>();

        T MotionOf<T>(Body body) where T : BossMotion, new()
        {
            if (_bossMotions.TryGetValue(body.EntityId, out var known) && known is T motion) return motion;
            _bossMotions[body.EntityId] = motion = new T();
            return motion;
        }

        // The same for a fall, which only knows whose it is; null for a boss that was never drawn.
        T MotionLeft<T>(int id) where T : BossMotion => _bossMotions.TryGetValue(id, out var known) ? known as T : null;

        // The view a boss means to face: kept until its aim is well over the line, so it does not flicker between two.
        static int Steady(BossMotion m, Vec2 facing)
        {
            if (facing.LengthSquared < 1e-6f) return m.Meant < 0 ? m.Meant = 6 : m.Meant;
            float aim = Mathf.Atan2(facing.Y, facing.X) / (Mathf.PI / 4);
            if (m.Meant < 0 || Mathf.Abs(Mathf.Repeat(aim - m.Meant + 4, 8) - 4) > TurnSlack) m.Meant = SectorOf(facing);
            return m.Meant;
        }

        // How many views apart two are (0 to 4), and the way round: the shorter, and by the viewer's side when they are opposite.
        static int ViewsApart(int from, int to) => Mathf.Abs(ViewsBetween(from, to));

        static int ViewsBetween(int from, int to)
        {
            int by = ((to - from) % 8 + 8) % 8;
            if (by == 4) return (from + 2) % 8 == 6 || from == 6 || from == 7 || from == 5 ? 4 : -4;
            return by > 4 ? by - 8 : by;
        }

        // The view drawn on the way to the one meant: one view at a time, faster when there is little time left.
        static int TurnTo(BossMotion m, int goal, float left)
        {
            if (m.Shown < 0) m.Shown = goal;
            int by = ViewsBetween(m.Shown, goal);
            if (by == 0)
            {
                m.TurningSince = -1;
                return m.Shown;
            }
            float now = Time.time;
            if (m.TurningSince < 0) m.TurningSince = now;
            if (now < m.TurnsOn) return m.Shown;
            m.Shown = (m.Shown + (by > 0 ? 1 : 7)) % 8;
            m.TurnsOn = now + Mathf.Clamp(left / (Mathf.Abs(by) + 1), TurnRushed, TurnSeconds);
            return m.Shown;
        }

        // The floor it has covered in this walk, in tiles; it starts again from nothing after a stop.
        static bool Walks(Body body, BossMotion m, bool moving)
        {
            if (moving)
            {
                m.Ran += Vector3.Distance(body.Position, body.LastPosition);
                m.MovedAt = Time.time;
                return true;
            }
            if (Time.time - m.MovedAt < WalkGrace) return true;
            m.Ran = 0;
            return false;
        }

        // How long each frame drawn between two poses that do not follow on is shown (two frames of the game).
        const float JointSeconds = 0.034f;

        // The frame between two poses to draw now (1 to m.Joints), or 0 for the pose itself, which is kept in m as the
        // one drawn last. runsOn: this frame follows the one drawn last by itself. at: the frame of the pose it was in
        // to start from, and to: the one to come to (few of them, so there are not too many pictures to keep). between: how
        // many frames that takes (pose, frame, pose, frame).
        static int JointStep(BossMotion m, int pose, int frame, bool runsOn, int at, int to, System.Func<int, int, int, int, int> between)
        {
            if (!runsOn && m.Pose >= 0)
            {
                (m.From, m.FromFrame, m.To, m.ToFrame) = (m.Pose, at, pose, to);
                m.Joints = between(m.From, m.FromFrame, m.To, m.ToFrame);
                m.JointSince = Time.time;
            }
            (m.Pose, m.Frame) = (pose, frame);
            if (m.Joints == 0) return 0;
            int step = 1 + Mathf.FloorToInt((Time.time - m.JointSince) / JointSeconds);
            if (step <= m.Joints) return step;
            m.Joints = 0;
            return 0;
        }

        // What a boss drops is not shown before its body is down: from where, until when, and how wide the body lies.
        Vector3 _lootFrom;
        float _lootAt = -99, _lootAside, _lootLies = -99;
        // Kept at its two sides only, with the floor before it clear.
        bool _lootApart;
        const float LootFlies = 0.35f;

        // lies: how long after that the body still lies there; until then it is kept at its feet, not in it (only its picture).
        void HoldLoot(Vector3 at, float seconds, float aside, float lies = 0) => (_lootFrom, _lootAt, _lootAside, _lootLies, _lootApart) = (at, Time.time + seconds, aside, lies > 0 ? Time.time + seconds + lies : -99, false);

        // How far out of the body it has come (0: not yet, 1: where it lies).
        float LootShown(Drop drop) => Time.time >= _lootAt + LootFlies || (drop.Position - _lootFrom).sqrMagnitude > 9 ? 1 : Mathf.Clamp01((Time.time - _lootAt) / LootFlies);

        Vector3 LootRests(Drop drop)
        {
            const float Wide = 1.9f, Deep = 0.9f;
            var off = drop.Position - _lootFrom;
            if (Time.time > _lootLies + LootFlies || off.sqrMagnitude > 9 || off.y > 2.6f) return drop.Position;
            // In front of it, or out at its sides.
            var (x, y) = (off.x / Wide, -Mathf.Abs(off.y - 0.3f) / Deep);
            float far = Mathf.Sqrt(x * x + y * y);
            if (far >= 1 && off.y <= 0 && !_lootApart) return drop.Position;
            var front = far < 0.05f ? new Vector3(0, -Deep, 0) : new Vector3(x * Wide, y * Deep, 0) / far;
            if (_lootApart) front = new Vector3((off.x < 0 ? -1 : 1) * (2f + 0.5f * Mathf.Abs(off.x)), off.y, 0);
            return Vector3.Lerp(_lootFrom + front, drop.Position, Mathf.Clamp01((Time.time - _lootLies) / LootFlies));
        }

        Vector3 LootFrom(Drop drop, float shown) => MarshalLeaves(drop) ? MarshalLeft(drop, shown) : shown >= 1 ? LootRests(drop)
            : Vector3.Lerp(_lootFrom + new Vector3(Mathf.Clamp(drop.Position.x - _lootFrom.x, -_lootAside, _lootAside), 0.3f, 0), LootRests(drop), shown) + new Vector3(0, 1.6f * shown * (1 - shown), 0);

        readonly Dictionary<string, int> _jointCodes = new Dictionary<string, int>();

        // A number of its own for each picture named (Body.Frame tells one picture from the next).
        int JointCode(string key)
        {
            if (!_jointCodes.TryGetValue(key, out int code)) _jointCodes[key] = code = 1000000000 + _jointCodes.Count * 2;
            return code;
        }

        // How far it is through its breaths (one a whole number), a breath taking so many seconds. The first begins where it
        // comes to rest, not in the middle of one.
        static float Breathes(BossMotion m, bool resting, float seconds) => m.Breath = resting ? m.Breath + Time.deltaTime / seconds : 0;

        // How long ago a blow was last felt: at most one of them so often, however many land.
        static float SinceFlinch(BossMotion m, Body body, float every)
        {
            if (body.HurtTime > 0 && Time.time - m.FlinchAt > every) m.FlinchAt = Time.time;
            return Time.time - m.FlinchAt;
        }

        // ---- The falls of the bosses that had none (Docs/BossMotion.md): each is written in the boss's own file as the
        // second half of the method named here, which hands back the renderer it lies in and what draws it (called every
        // frame; false once it is over, and the renderer is destroyed). Not written, the boss is a grey ghost as before. ----

        sealed class BossFall
        {
            public SpriteRenderer Renderer = null;
            public System.Func<bool> Goes = null;
        }

        partial void KnightFalls(int id, Vector3 at, ref BossFall fall);
        partial void SamuraiFalls(int id, Vector3 at, ref BossFall fall);
        partial void GeneralFalls(int id, Vector3 at, ref BossFall fall);
        partial void AntlionFalls(int id, Vector3 at, ref BossFall fall);
        partial void VoidLordFalls(int id, Vector3 at, ref BossFall fall);
        partial void SerpentFalls(int id, Vector3 at, ref BossFall fall);
        partial void VeinFalls(int id, Vector3 at, ref BossFall fall);
        partial void TitanFalls(int id, Vector3 at, ref BossFall fall);

        readonly List<BossFall> _bossFalls = new List<BossFall>();
        // The bosses whose fall is drawn on its own: the body itself is not shown (Pose).
        readonly HashSet<int> _bossesFelled = new HashSet<int>();

        // Whether the boss that died here falls in its own way.
        bool BossFalls(int id, string boss, Vector3 at)
        {
            BossFall fall = null;
            switch (boss)
            {
                case KnightId: KnightFalls(id, at, ref fall); break;
                case SamuraiId: SamuraiFalls(id, at, ref fall); break;
                case GeneralId: GeneralFalls(id, at, ref fall); break;
                case AntlionId: AntlionFalls(id, at, ref fall); break;
                case VoidLordId: VoidLordFalls(id, at, ref fall); break;
                case SerpentId: SerpentFalls(id, at, ref fall); break;
                case VeinId: VeinFalls(id, at, ref fall); break;
                case TitanId: TitanFalls(id, at, ref fall); break;
            }
            if (fall == null) return false;
            _bossMotions.Remove(id);
            _bossesFelled.Add(id);
            _bossFalls.Add(fall);
            return true;
        }

        // For the playtests: each boss body as it is drawn now (its boss, what it is doing, and a number that is another one
        // for every picture), and how many bosses lie falling in their own way.
        public string BossMotionShown => string.Join(" ", _others.Values.Where(b => b.Kind == BodyKind.Boss && b.Shape.enabled && b.Shape.color.a > 0.05f && b.Shape.sprite != null)
            .Select(b => $"{b.Id}:{b.BossState}:{b.Shape.sprite.GetHashCode()}{(b.Shape.flipX ? "f" : "")}"));
        public int BossFallsShown => _bossFalls.Count + _falls.Count;

        void UpdateBossFalls()
        {
            for (int i = _bossFalls.Count - 1; i >= 0; i--)
            {
                if (_bossFalls[i].Goes()) continue;
                Object.Destroy(_bossFalls[i].Renderer.gameObject);
                _bossFalls.RemoveAt(i);
            }
        }
    }
}
