using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- A boss worn out by its own finisher (BossState.Groggy, Docs/BossPace.md): its pose is its own (Art/BossTired.cs; the
    // three of bones in their own motions), and over all of them alike its breath is seen, puffed out in time with its heaving,
    // and a drop of sweat now and again. Nothing like it is over a stunned one, which has stars. ----
    sealed partial class WorldView
    {
        static readonly Color TiredBreath = new Color(0.9f, 0.93f, 0.97f, 0.62f), TiredSweat = new Color(0.62f, 0.84f, 1f, 0.9f);

        // For the playtests: how many bosses in view are worn out.
        public int TiredShown => _others.Values.Count(b => b.Kind == BodyKind.Boss && b.BossState == BossState.Groggy);

        // And how many breaths they have let out since they sagged.
        public int TiredBreathsShown => _others.Values.Where(b => b.Kind == BodyKind.Boss && b.BossState == BossState.Groggy).Sum(b => b.TiredBreaths);

        void TiredExtras(Body body, EntityView view)
        {
            if (view.BossState != BossState.Groggy || body.Shape.sprite == null)
            {
                body.TiredBreaths = 0;
                return;
            }
            float since = Time.time - body.BossSince;
            // Out with each breath; none while it is getting up.
            int breaths = Mathf.FloorToInt(since / BossTired.Breath + 0.35f);
            if (breaths <= body.TiredBreaths || since > body.TiredFor - BossTired.GetsUp) return;
            body.TiredBreaths = breaths;
            foreach (var (at, toward) in TiredMouths(body, view))
            {
                for (int i = 0; i < 3; i++)
                {
                    int size = i == 0 ? 9 : 7;
                    var puff = Renderer(_root.transform, "Breath", Sprites.Centered($"fx/hazard/puff/{size}", () => HazardArt.Puff(size)), TiredBreath);
                    puff.transform.localPosition = at + toward * (0.12f * i);
                    puff.sortingOrder = 19003;
                    _bits.Add(new Bit { Renderer = puff, Velocity = toward * (1.3f - 0.3f * i) + new Vector3(0, 0.35f + 0.1f * i, 0), Color = TiredBreath, Life = 0.6f + 0.1f * i, Drag = 1.6f });
                }
                if (Feel.Bits) Puff(at + new Vector3(-toward.x * 0.35f, 0.45f, 0), TiredSweat, new Vector3(-toward.x * 0.5f, -0.7f, 0), 0.5f, 2);
            }
        }

        // Where its mouths are and which way they blow: known of those of bones, and about there on a sprite.
        IEnumerable<(Vector3 At, Vector3 Toward)> TiredMouths(Body body, EntityView view)
        {
            if (body.Id == DragonId && _dragons.TryGetValue(body, out var dragon)) return new[] { (body.Position + dragon.Mouth, dragon.Along.normalized) };
            if (body.Id == HydraId && _hydras.TryGetValue(body, out var hydra))
                return Enumerable.Range(0, World.HydraHeads).Where(i => (hydra.Cut >> i & 1) == 0).Select(i => (body.Position + hydra.Mouth[i], hydra.Along[i].normalized)).ToArray();
            var shown = body.Shape.bounds;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y * 0.5f, 0);
            return new[] { (new Vector3(shown.center.x + ahead.x * shown.size.x * 0.16f, shown.min.y + shown.size.y * 0.42f, 0), ahead.sqrMagnitude < 0.01f ? Vector3.down : ahead.normalized) };
        }
    }
}
