using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // Whose doing something drawn is: this player's, another player's, or neither's (a monster's, a boss's, the
    // world's), which is never thinned.
    enum FxBy : byte { None, Mine, Ally }

    // ---- How strongly the players' own effects are drawn (Settings.MyFx and AllyFx, Docs/SkillEffects.md 투명도
    // 설정): so a boss's warning can be read under a storm of skills. On this screen only: nothing is sent and nothing
    // in Core knows of it. Everything a player's fighting draws is laid through here: the skills' pieces by
    // EmitPlayerFx, and what an event throws up (flashes, rings, blasts, sparks) by remembering whose event it was
    // (_by) and asking InkOf when it is drawn, so a change in the menu is seen at once.
    //
    // At 0 what only passes is gone altogether, and its pieces and lights go back to the shared caps for the bosses'.
    // What stands and is played around (a ward's rim, a field, smoke, a mark over a head, a running buff, a summon)
    // keeps StandingFloor, so where it is can still be told. ----
    sealed partial class WorldView
    {
        const float StandingFloor = 0.35f;

        // Whose event is being shown, for what it adds. None between events.
        FxBy _by;

        static float InkOf(FxBy by, float floor = 0) =>
            by == FxBy.Mine ? Mathf.Max(floor, Settings.MyFx / 100f) : by == FxBy.Ally ? Mathf.Max(floor, Settings.AllyFx / 100f) : 1;

        // Whose a body's doings are.
        FxBy ByOf(int id)
        {
            if (id == _client.PlayerId) return FxBy.Mine;
            if (!_others.TryGetValue(id, out var body)) return FxBy.None;
            return ByOf(body);
        }

        FxBy ByOf(Body body) => body == _self ? FxBy.Mine : body.Kind == BodyKind.Player ? FxBy.Ally : body.Kind == BodyKind.Minion ? body.By : FxBy.None;

        // Whose something is that no snapshot names an owner for (a plain shot, a summon, a jump of lightning): the
        // player nearest to where it was first seen. Alone, always one's own.
        FxBy ByNearest(Vector3 at)
        {
            float nearest = (_self.Position - at).sqrMagnitude;
            foreach (var body in _others.Values)
            {
                if (body.Kind == BodyKind.Player && (body.Position - at).sqrMagnitude < nearest) return FxBy.Ally;
            }
            return FxBy.Mine;
        }

        // Whose fighting an event is. None for a monster's or a boss's, for a blow that lands on this player (never to
        // be missed), and for what is no fighting: levels, crafts, finds.
        FxBy ByOf(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Hit:
                    return e.Target == _client.PlayerId ? FxBy.None : ByOf(e.Source);
                case SimEventType.Attack:
                case SimEventType.SkillUsed:
                case SimEventType.Burst:
                case SimEventType.Healed:
                case SimEventType.Rolled:
                case SimEventType.Dodged:
                case SimEventType.Art:
                case SimEventType.Trait:
                case SimEventType.PassiveCue:
                case SimEventType.UltimateUsed:
                    return ByOf(e.Source);
                case SimEventType.Chained:
                    // From whoever it began at, or from the last body it struck, which says nothing of whose it is:
                    // then whoever last used a skill that jumps so, or else the nearest player.
                    var by = ByOf(e.Source);
                    if (by != FxBy.None || !(Find(e.Source) is Body struck)) return by;
                    var kind = e.Amount == World.LightChainMark ? SkillTag.None : SkillTag.Lightning;
                    int caster = 0;
                    float latest = Time.time - 1.5f;
                    foreach (var cast in _castTags)
                    {
                        if (cast.Value.Time <= latest || (cast.Value.Tags & kind) != kind) continue;
                        latest = cast.Value.Time;
                        caster = cast.Key;
                    }
                    by = caster != 0 ? ByOf(caster) : FxBy.None;
                    return by != FxBy.None ? by : ByNearest(struck.Position);
                default:
                    return FxBy.None;
            }
        }

        // One effect of a player's laid on the pool as EmitFx lays any, then thinned: each piece and light it added.
        // The thinning is done after, on what was laid, so EmitFx still sees whose it is and whatever new shapes it
        // learns to draw (large layers, a veil over the screen) are thinned with the rest.
        bool EmitPlayerFx(Vector3 origin, bool mine, Sprite ghost, FxBy by = FxBy.None, float floor = 0) =>
            EmitInked(origin, mine ? 1 : OthersFxAlpha, ghost, by != FxBy.None ? by : mine ? FxBy.Mine : FxBy.Ally, floor);

        bool EmitInked(Vector3 origin, float alpha, Sprite ghost, FxBy by, float floor = 0)
        {
            int first = _fxUsed, light = _fxLights.Count;
            bool lit = EmitFx(origin, alpha, ghost);
            float ink = InkOf(by, floor);
            if (ink >= 1) return lit;
            if (ink <= 0)
            {
                // As if never laid: the rest of the pool is put away at the end of the frame (UpdateSkillFx).
                _fxUsed = first;
                _fxLights.RemoveRange(light, _fxLights.Count - light);
                return lit;
            }
            for (int i = first; i < _fxUsed; i++)
            {
                var color = _fxPool[i].color;
                color.a *= ink;
                _fxPool[i].color = color;
            }
            for (int i = light; i < _fxLights.Count; i++)
            {
                var was = _fxLights[i];
                _fxLights[i] = new LightSource(was.Position, was.Radius, was.Intensity * ink, was.Color, was.Tints);
            }
            return lit;
        }

        // For the playtests: the pieces the players' effects laid last frame (their shots' aside), and the strongest
        // alpha of any piece of the players' and of the bosses'.
        public int PlayerFxPieces { get; private set; }
        public float PlayerFxStrongest { get; private set; }
        public float BossFxStrongest { get; private set; }

        float StrongestFrom(int first)
        {
            float most = 0;
            for (int i = first; i < _fxUsed; i++) most = Mathf.Max(most, _fxPool[i].color.a);
            return most;
        }
    }
}
