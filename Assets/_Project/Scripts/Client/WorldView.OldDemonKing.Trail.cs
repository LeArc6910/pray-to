using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the old demon king's blows are laid on, to be seen (Docs/Bosses.md 옛 마왕): the prints every fighter leaves
    // in his hall, kept as long as he remembers a walk (World.StepsSeconds) and longer where one was struck; the hands of
    // their shadows that reach out of them; and which way his spirals turn. ----
    sealed partial class WorldView
    {
        // How far apart prints fall, how far a jump is no walk, how long a struck one stays, and the most there are.
        const float PrintApart = 0.8f, PrintJump = 3, PrintScar = 14;
        const int PrintsMost = 220;
        // How near a shadow has to be to its owner's print to light it.
        const float PrintLit = 2.2f;
        // How long the prints of a shadow itself stay: not a walk he remembers, only the way it came.
        const float ShadePrint = 2.5f;
        // The shadows and the hands that strike stand over every mark and burst (FxOverOrder), under whoever fights (ReadsBodyOrder)
        // and the edge of the next mark.
        const int HandOrder = FxOverOrder + 509, ShadeOrder = FxOverOrder + 512;

        sealed class Print
        {
            public SpriteRenderer Renderer;
            public Body Owner;
            public Vector3 At;
            public float Since, Until;
            public bool Struck;
        }

        sealed class ShadowHand
        {
            public SpriteRenderer Renderer;
            public float Slams = -1;
            public int Size, Curls;
            public bool Seen;
        }

        readonly List<Print> _prints = new List<Print>();
        readonly Stack<SpriteRenderer> _printsIdle = new Stack<SpriteRenderer>();
        readonly Dictionary<int, (Vector3 At, bool Left)> _printLast = new Dictionary<int, (Vector3, bool)>();
        // The shadows walking this frame, by whose they are.
        readonly List<(int Id, Body Owner, Vector3 At)> _shadesWalking = new List<(int, Body, Vector3)>();
        readonly Dictionary<int, ShadowHand> _demonHands = new Dictionary<int, ShadowHand>();
        readonly List<int> _demonHandsGone = new List<int>();
        float _curlDir, _curlAt = -1;
        int _curlWay = 1;

        // For the playtests.
        public int DemonPrints => _prints.Count;
        public int DemonHandsSlammed { get; private set; }
        public int DemonCurls { get; private set; }

        void DrawPrints()
        {
            bool awake = _client.NewestBossState(DemonKingId) is BossState now && now != BossState.Dormant;
            if (!awake)
            {
                foreach (var print in _prints) Idle(print);
                _prints.Clear();
                _printLast.Clear();
            }
            else
            {
                Walk(-1, _self, _self.Position, World.StepsSeconds);
                foreach (var body in _others.Values)
                    if (body.Kind == BodyKind.Player) Walk(-2 - body.EntityId, body, body.Position, World.StepsSeconds);
                foreach (var (id, owner, at) in _shadesWalking) Walk(id, owner, at, ShadePrint);
            }
            int kept = 0;
            for (int i = 0; i < _prints.Count; i++)
            {
                var print = _prints[i];
                float left = print.Until - Time.time;
                if (left <= 0)
                {
                    Idle(print);
                    continue;
                }
                _prints[kept++] = print;
                bool lit = false;
                foreach (var (_, owner, at) in _shadesWalking) lit |= owner == print.Owner && (at - print.At).sqrMagnitude < PrintLit * PrintLit;
                print.Renderer.sprite = Sprites.Centered(lit ? "fx/dream/print/lit" : "fx/dream/print", () => OldDemonKingArt.Footprint(lit));
                // One he remembers is whole. A struck one he has forgotten stays as a stain.
                bool remembered = Time.time - print.Since < World.StepsSeconds;
                print.Renderer.color = new Color(1, 1, 1, (lit ? 1 : remembered ? 0.95f : 0.5f) * Mathf.Clamp01(left / 0.8f));
            }
            _prints.RemoveRange(kept, _prints.Count - kept);
            _shadesWalking.Clear();

            void Idle(Print print)
            {
                print.Renderer.enabled = false;
                _printsIdle.Push(print.Renderer);
            }

            void Walk(int key, Body owner, Vector3 now, float stays)
            {
                if (!_printLast.TryGetValue(key, out var last))
                {
                    _printLast[key] = (now, false);
                    return;
                }
                var way = now - last.At;
                float far = way.magnitude;
                if (far < PrintApart) return;
                _printLast[key] = (now, !last.Left);
                if (far > PrintJump || _prints.Count >= PrintsMost) return;
                way /= far;
                SpriteRenderer renderer;
                if (_printsIdle.Count > 0) renderer = _printsIdle.Pop();
                else
                {
                    renderer = Renderer(_root.transform, "Print", null, Color.white);
                    renderer.sortingOrder = DemonFloorOrder;
                }
                var at = now + new Vector3(-way.y, way.x, 0) * (last.Left ? -0.2f : 0.2f);
                renderer.enabled = true;
                renderer.flipX = last.Left;
                renderer.transform.localPosition = at;
                renderer.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90);
                _prints.Add(new Print { Renderer = renderer, Owner = owner, At = at, Since = Time.time, Until = Time.time + stays });
            }
        }

        // The prints a blow came down on are burnt in.
        void ScarPrints(HazardState hazard)
        {
            var from = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            foreach (var print in _prints)
            {
                if (print.Struck) continue;
                var off = print.At - from;
                bool under;
                if (hazard.Shape == HazardShape.Line)
                {
                    float far = Vector3.Dot(off, along);
                    under = far >= 0 && far <= hazard.Size && (off - along * far).magnitude <= hazard.Width / 2;
                }
                else
                {
                    float far = off.magnitude;
                    under = far <= hazard.Size && (hazard.Shape != HazardShape.Ring || far >= hazard.Width);
                }
                if (!under) continue;
                print.Struck = true;
                print.Until += PrintScar;
            }
        }

        // ---- The hands of the king's gesture: each mark on a print is a hand of that shadow opening, and it comes down. ----

        ShadowHand HandOf(HazardState hazard)
        {
            if (!_demonHands.TryGetValue(hazard.Id, out var hand))
            {
                hand = new ShadowHand { Renderer = Renderer(_root.transform, "A shadow's hand", null, Color.white), Size = Mathf.Clamp(Mathf.RoundToInt(hazard.Size * 2 * Ppu), 48, 112) / 8 * 8 };
                hand.Renderer.sortingOrder = HandOrder;
                hand.Renderer.transform.localPosition = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                hand.Renderer.transform.localRotation = Quaternion.Euler(0, 0, hazard.Direction.Angle * Mathf.Rad2Deg - 90);
                _demonHands[hazard.Id] = hand;
            }
            return hand;
        }

        static bool IsHand(HazardState hazard, BossBeat beat) => hazard.Shape == HazardShape.Circle && beat != null && (beat.Of ?? beat.Id) != "near";

        void HandSlams(HazardState hazard)
        {
            var hand = HandOf(hazard);
            if (hand.Slams >= 0) return;
            hand.Slams = Time.time;
            DemonHandsSlammed++;
        }

        // A spiral's flame stands the same way: a comma curling the way his arms turn, over the fire they share.
        void FireCurls(HazardState hazard, int way)
        {
            var curl = HandOf(hazard);
            if (curl.Slams >= 0) return;
            curl.Slams = Time.time;
            curl.Curls = way;
            // The picture winds in as angles fall; turned over it winds the other way.
            curl.Renderer.transform.localRotation = Quaternion.Euler(0, 0, hazard.Direction.Angle * Mathf.Rad2Deg);
            curl.Renderer.flipY = way > 0;
            DemonCurls++;
        }

        void DrawHands()
        {
            foreach (var view in _client.Hazards())
            {
                if (view.State.Warning == AttackWarning.Safe || BlowOf(view.State) != (DemonKingId, "gesture") || !IsHand(view.State, BeatOf(view.State))) continue;
                var hand = HandOf(view.State);
                hand.Seen = true;
                if (hand.Slams < 0) Show(hand, Mathf.Min(OldDemonKingArt.HandSlams - 1, Mathf.FloorToInt(view.Progress * OldDemonKingArt.HandSlams)), 0.45f + 0.4f * view.Progress);
            }
            _demonHandsGone.Clear();
            foreach (var pair in _demonHands)
            {
                var hand = pair.Value;
                if (hand.Slams >= 0)
                {
                    // Down and spread for a moment, then it shuts on what it caught.
                    float age = Time.time - hand.Slams;
                    if (hand.Curls != 0)
                    {
                        int size = hand.Size, turn = Mathf.FloorToInt(age / 0.08f);
                        if (turn < OldDemonKingArt.CurlFrames) hand.Renderer.sprite = Sprites.Centered($"fx/dream/curl/{size}/{turn}", () => OldDemonKingArt.Curl(size, turn));
                        else _demonHandsGone.Add(pair.Key);
                        hand.Seen = false;
                        continue;
                    }
                    int frame = OldDemonKingArt.HandSlams + (age < 0.1f ? 0 : 1 + Mathf.FloorToInt((age - 0.1f) / 0.075f));
                    if (frame < OldDemonKingArt.HandFrames) Show(hand, frame, 1);
                    else _demonHandsGone.Add(pair.Key);
                }
                else if (!hand.Seen) _demonHandsGone.Add(pair.Key);
                hand.Seen = false;
            }
            foreach (int id in _demonHandsGone)
            {
                Object.Destroy(_demonHands[id].Renderer.gameObject);
                _demonHands.Remove(id);
            }

            void Show(ShadowHand hand, int frame, float alpha)
            {
                int size = hand.Size;
                hand.Renderer.sprite = Sprites.Centered($"fx/dream/hand/{size}/{frame}", () => OldDemonKingArt.ShadowHand(size, frame));
                hand.Renderer.color = new Color(1, 1, 1, alpha);
            }
        }

        // Which way his fire curls: the way its arms have turned from the last beat of them to this one (1 as angles grow).
        int CurlWay(HazardState hazard)
        {
            float dir = hazard.Direction.Angle * Mathf.Rad2Deg;
            if (Time.time - _curlAt > 0.1f)
            {
                // Four arms a quarter apart: whichever of them came first, the turn is what is over a quarter.
                float turned = Mathf.Repeat(dir - _curlDir + 45, 90) - 45;
                if (Time.time - _curlAt < 0.6f && Mathf.Abs(turned) > 3) _curlWay = turned > 0 ? 1 : -1;
                (_curlDir, _curlAt) = (dir, Time.time);
            }
            return _curlWay;
        }
    }
}
