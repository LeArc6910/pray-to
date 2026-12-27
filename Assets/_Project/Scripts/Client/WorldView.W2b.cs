using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- A warden's wards where no skill is being used (Docs/ClassW2): a ward breaking into panes, the panes going round
    // whoever bears a sign, and under a warden's feet a pip for each ward that is theirs and a faint one for each they
    // could still raise. Each is drawn by the skill effects' pieces (SkillFx.Mark). The chronomancer's fields and the
    // other classes' marks come from the snapshot (WorldView.Shown.cs). ----
    sealed partial class WorldView
    {
        readonly Dictionary<int, float> _signGlow = new Dictionary<int, float>();
        readonly List<SpriteRenderer> _wardPips = new List<SpriteRenderer>();
        readonly Dictionary<int, int> _wardsOf = new Dictionary<int, int>();
        readonly Dictionary<int, int> _wardSlotsOf = new Dictionary<int, int>();

        public int WardPipsShown { get; private set; }
        // Empty pips: wards a warden could still raise (the most they hold, World.MostWardsOf).
        public int WardSlotsShown { get; private set; }
        // Wards seen breaking into panes.
        public int WardBreaks { get; private set; }

        // A ward broken: its panes thrown out where it stood.
        void WardBroke(Vector3 at)
        {
            WardBreaks++;
            if (!Feel.SkillFx) return;
            var fx = AddFx(FxProgram.Cast, SkillFx.MarkWardBreak, at, new FxContext { Radius = Sprites.PixelsPerUnit, Main = FxRamp.Cold }, false, light: 2.5f);
            if (fx != null) fx.By = _by;
        }

        // A sign on someone: the panes kept going round them for as long as it is on them.
        void SignGlow(WardState ward)
        {
            if (!Feel.SkillFx) return;
            if (_signGlow.TryGetValue(ward.Id, out float next) && Time.time < next) return;
            Body bearer = ward.Bearer == _client.PlayerId ? _self : _others.TryGetValue(ward.Bearer, out var other) ? other : null;
            if (bearer == null) return;
            _signGlow[ward.Id] = Time.time + SkillFx.MarkSeconds;
            var fx = AddFx(FxProgram.Cast, SkillFx.MarkWardSign, bearer.Position - new Vector3(0, bearer.Feet, 0), new FxContext { Main = FxRamp.Cold },
                ward.Bearer == _client.PlayerId, bearer);
            if (fx == null) return;
            fx.By = ByOf(ward.Owner);
            fx.Floor = StandingFloor;
        }

        // Under each warden's feet a small pane for each ward of theirs standing.
        void DrawWardPips(IEnumerable<WardState> wards)
        {
            _wardsOf.Clear();
            _wardSlotsOf.Clear();
            foreach (var ward in wards) _wardsOf[ward.Owner] = _wardsOf.TryGetValue(ward.Owner, out int n) ? n + 1 : 1;
            foreach (var mark in _client.Shown())
                if (mark.Kind == ShownKind.WardSlots) _wardSlotsOf[mark.Subject] = mark.Value;
            int used = 0, standing = 0, empty = 0;
            foreach (int id in _wardsOf.Keys.Union(_wardSlotsOf.Keys))
            {
                var owner = Find(id);
                if (owner == null || owner.Root == null) continue;
                int up = _wardsOf.TryGetValue(id, out int u) ? u : 0;
                int all = Mathf.Min(4, Mathf.Max(up, _wardSlotsOf.TryGetValue(id, out int most) ? most : 0));
                var feet = owner.Root.localPosition - new Vector3(0, owner.Feet, 0);
                for (int i = 0; i < all; i++)
                {
                    if (used == _wardPips.Count)
                        _wardPips.Add(Renderer(_root.transform, "Ward pip",
                            Sprites.Centered("ward_pip", () => SkillFxArt.Draw(FxShape.Sign, FxRamp.Cold, 1, SkillFxArt.SignShard)), Color.white));
                    var pip = _wardPips[used++];
                    pip.enabled = true;
                    pip.transform.localPosition = feet + new Vector3((i - (all - 1) * 0.5f) * 0.3f, -0.32f, 0);
                    // A ward standing glints; a slot still free is a dim grey pane.
                    bool raised = i < up;
                    pip.color = raised ? new Color(1, 1, 1, 0.8f + 0.2f * Mathf.Sin(Time.time * 3 + i)) : new Color(0.55f, 0.6f, 0.7f, 0.35f);
                    pip.sortingOrder = 34;
                    if (raised) standing++;
                    else empty++;
                }
            }
            for (int i = used; i < _wardPips.Count; i++) _wardPips[i].enabled = false;
            WardPipsShown = standing;
            WardSlotsShown = empty;
            foreach (var id in _signGlow.Keys.Where(id => !_wardSeen.Contains(id)).ToList()) _signGlow.Remove(id);
        }
    }
}
