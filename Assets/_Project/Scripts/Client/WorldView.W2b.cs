using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the W2b classes leave standing in the world where no skill is being used (Docs/ClassW2): the floor of a
    // chronomancer's slowing or quickening field and time stopped round its caster (the host says where and the skill
    // sheet for how long: the snapshot carries no field, so one that ends early is still drawn to its time), a
    // warden's ward breaking into panes, the panes going round whoever bears a sign, and under a warden's feet a pip
    // for each ward that is theirs. Each is drawn by the skill effects' pieces (SkillFx.Mark). ----
    sealed partial class WorldView
    {
        sealed class Standing
        {
            public string Skill;
            public Vector3 At;
            public float Radius;
            public float Until;
            public float Next;
            public bool Mine;
        }

        readonly List<Standing> _standing = new List<Standing>();
        readonly Dictionary<int, float> _signGlow = new Dictionary<int, float>();
        readonly List<SpriteRenderer> _wardPips = new List<SpriteRenderer>();
        readonly Dictionary<int, int> _wardsOf = new Dictionary<int, int>();

        // For the playtests: fields and stopped time drawn now, and pips under wardens' feet.
        public int StandingShown => _standing.Count;
        public int WardPipsShown { get; private set; }
        // Wards seen breaking into panes.
        public int WardBreaks { get; private set; }

        // A field's burst (the host's Burst for the skill): its floor from now for as long as the skill lasts.
        void MarkField(SkillDefinition skill, Vector3 at, bool mine)
        {
            string mark = skill.Id == "slow_field" ? SkillFx.MarkSlowField : skill.Id == "haste_field" ? SkillFx.MarkHasteField
                : skill.Id == "time_stop" ? SkillFx.MarkTimeStop : null;
            if (mark == null || !Feel.SkillFx || skill.Duration <= 0) return;
            _standing.Add(new Standing { Skill = mark, At = at, Radius = skill.Radius, Until = Time.time + skill.Duration, Next = Time.time + 0.3f, Mine = mine });
        }

        void DrawStanding()
        {
            float now = Time.time;
            for (int i = _standing.Count - 1; i >= 0; i--)
            {
                var mark = _standing[i];
                if (now >= mark.Until)
                {
                    _standing.RemoveAt(i);
                    continue;
                }
                if (now < mark.Next) continue;
                mark.Next = now + SkillFx.MarkSeconds;
                AddFx(FxProgram.Cast, mark.Skill, mark.At, new FxContext { Radius = mark.Radius * Sprites.PixelsPerUnit, Main = FxRamp.Sand }, mark.Mine);
            }
        }

        // A ward broken: its panes thrown out where it stood.
        void WardBroke(Vector3 at)
        {
            WardBreaks++;
            if (Feel.SkillFx) AddFx(FxProgram.Cast, SkillFx.MarkWardBreak, at, new FxContext { Radius = Sprites.PixelsPerUnit, Main = FxRamp.Cold }, false, light: 2.5f);
        }

        // A sign on someone: the panes kept going round them for as long as it is on them.
        void SignGlow(WardState ward)
        {
            if (!Feel.SkillFx) return;
            if (_signGlow.TryGetValue(ward.Id, out float next) && Time.time < next) return;
            Body bearer = ward.Bearer == _client.PlayerId ? _self : _others.TryGetValue(ward.Bearer, out var other) ? other : null;
            if (bearer == null) return;
            _signGlow[ward.Id] = Time.time + SkillFx.MarkSeconds;
            AddFx(FxProgram.Cast, SkillFx.MarkWardSign, bearer.Position - new Vector3(0, bearer.Feet, 0), new FxContext { Main = FxRamp.Cold },
                ward.Bearer == _client.PlayerId, bearer);
        }

        // Under each warden's feet a small pane for each ward of theirs standing.
        void DrawWardPips(IEnumerable<WardState> wards)
        {
            _wardsOf.Clear();
            foreach (var ward in wards) _wardsOf[ward.Owner] = _wardsOf.TryGetValue(ward.Owner, out int n) ? n + 1 : 1;
            int used = 0;
            foreach (var pair in _wardsOf)
            {
                Body owner = pair.Key == _client.PlayerId ? _self : _others.TryGetValue(pair.Key, out var other) ? other : null;
                if (owner == null || owner.Root == null) continue;
                var feet = owner.Root.localPosition - new Vector3(0, owner.Feet, 0);
                for (int i = 0; i < pair.Value && i < 4; i++)
                {
                    if (used == _wardPips.Count)
                        _wardPips.Add(Renderer(_root.transform, "Ward pip",
                            Sprites.Centered("ward_pip", () => SkillFxArt.Draw(FxShape.Sign, FxRamp.Cold, 1, SkillFxArt.SignShard)), Color.white));
                    var pip = _wardPips[used++];
                    pip.enabled = true;
                    pip.transform.localPosition = feet + new Vector3((i - (pair.Value - 1) * 0.5f) * 0.3f, -0.32f, 0);
                    pip.color = new Color(1, 1, 1, 0.8f + 0.2f * Mathf.Sin(Time.time * 3 + i));
                    pip.sortingOrder = 34;
                }
            }
            for (int i = used; i < _wardPips.Count; i++) _wardPips[i].enabled = false;
            WardPipsShown = used;
            foreach (var id in _signGlow.Keys.Where(id => !_wardSeen.Contains(id)).ToList()) _signGlow.Remove(id);
        }
    }
}
