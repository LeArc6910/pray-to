using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The boss weapons' traits on screen (Docs/WeaponTable.md 4절): each trait event (SimEventType.Trait) starts its effect
    // program (SkillFx.Traits.cs), a light shake and a sound. A mark (a seed, a feather, a sentence) lasts until the same player's
    // trait strikes there. Nothing here decides anything.
    sealed partial class WorldView
    {
        // A mark still showing: whose, on whom (0 a place), and its effect.
        readonly List<(int Player, int Target, GearEffectKind Kind, Fx Fx)> _traitMarks = new List<(int, int, GearEffectKind, Fx)>();

        // For the playtests: traits seen (any player's), the last one and its phase.
        public int TraitsShown { get; private set; }
        public GearEffectKind LastTrait { get; private set; }
        public TraitPhase LastTraitPhase { get; private set; }

        void ShowTrait(SimEvent e)
        {
            var kind = World.TraitKindOf(e.Amount);
            var phase = World.TraitPhaseOf(e.Amount);
            float size = World.TraitSizeOf(e.Amount), px = Sprites.PixelsPerUnit;
            bool mine = e.Source == _client.PlayerId;
            TraitsShown++;
            LastTrait = kind;
            LastTraitPhase = phase;
            var at = new Vector3(e.Position.X, e.Position.Y, 0);
            _traitMarks.RemoveAll(m => !_fx.Contains(m.Fx));
            if (phase == TraitPhase.Strike) EndTraitMark(e.Source, e.Target, kind, at);

            if (Feel.SkillFx)
            {
                var context = new FxContext { Dir = e.Direction.Angle, Main = FxRamp.Steel, Radius = size * px, Length = size * px };
                // What sits on somebody goes with them, laid from their feet; the rest stays where it struck.
                var on = e.Target != 0 && (phase == TraitPhase.Mark || kind == GearEffectKind.TraitEcho && phase == TraitPhase.Start) ? Find(e.Target) : null;
                var origin = on != null ? on.Position - new Vector3(0, on.Feet, 0) : phase == TraitPhase.Mark && kind != GearEffectKind.TraitFeather || kind == GearEffectKind.TraitEcho && phase == TraitPhase.Start
                    ? at - new Vector3(0, 8 / px, 0) : at;
                var fx = AddFx(FxProgram.Cast, SkillFx.TraitId(kind, phase), origin, context, mine, on, phase == TraitPhase.Mark ? 0 : Mathf.Min(size, 3) + 1);
                if (fx != null && phase == TraitPhase.Mark) _traitMarks.Add((e.Source, e.Target, kind, fx));
            }
            else if (phase == TraitPhase.Strike) AddFlash(at, Mathf.Clamp(size, 0.6f, 2.5f), Palette.Weapons, FlashKind.Burst);

            if (mine && phase == TraitPhase.Strike)
                _shake = Mathf.Max(_shake, kind switch
                {
                    GearEffectKind.TraitStar or GearEffectKind.TraitLastStand => 0.12f,
                    GearEffectKind.TraitSentence or GearEffectKind.TraitStand or GearEffectKind.TraitGrudge => 0.09f,
                    GearEffectKind.TraitWave or GearEffectKind.TraitLava or GearEffectKind.TraitDawn or GearEffectKind.TraitBreath => 0.06f,
                    GearEffectKind.TraitRats or GearEffectKind.TraitGnaw or GearEffectKind.TraitFeather or GearEffectKind.TraitThread
                        or GearEffectKind.TraitSplash or GearEffectKind.TraitScorch or GearEffectKind.TraitWorker or GearEffectKind.TraitSilk => 0,
                    _ => 0.03f,
                });
            if (phase == TraitPhase.Mark || kind is GearEffectKind.TraitEcho or GearEffectKind.TraitLone && phase == TraitPhase.Start) return;
            Hear(kind switch
            {
                GearEffectKind.TraitWave or GearEffectKind.TraitStand => Sound.Thump,
                GearEffectKind.TraitSandpit => Sound.Dig,
                GearEffectKind.TraitSeed or GearEffectKind.TraitFrost => Sound.Ice,
                GearEffectKind.TraitScorch => Sound.Zap,
                GearEffectKind.TraitWorker => phase == TraitPhase.Start ? Sound.Cast : Sound.Swing,
                GearEffectKind.TraitPlague => Sound.Squelch,
                GearEffectKind.TraitTide => Sound.Splash,
                GearEffectKind.TraitSoul or GearEffectKind.TraitEcho => Sound.Zap,
                GearEffectKind.TraitLava => Sound.Boom,
                GearEffectKind.TraitGnaw or GearEffectKind.TraitHeads => Sound.Bite,
                GearEffectKind.TraitIai => Sound.Crit,
                GearEffectKind.TraitGrudge or GearEffectKind.TraitSentence => Sound.Heavy,
                GearEffectKind.TraitRats => Sound.Skitter,
                GearEffectKind.TraitDawn or GearEffectKind.TraitBreath => Sound.Nova,
                GearEffectKind.TraitStar => phase == TraitPhase.Start ? Sound.Cast : Sound.Boom,
                GearEffectKind.TraitSilk => Sound.Squelch,
                GearEffectKind.TraitLastStand => Sound.Nova,
                _ => Sound.Swing,
            }, at, kind == GearEffectKind.TraitRats || kind == GearEffectKind.TraitGnaw || kind == GearEffectKind.TraitFeather
                || kind == GearEffectKind.TraitSplash || kind == GearEffectKind.TraitScorch || kind == GearEffectKind.TraitWorker || kind == GearEffectKind.TraitSilk ? 0.4f : 0.65f);
        }

        // The blow a mark waited for: on the same one, or for a feather the one stuck where it left from.
        void EndTraitMark(int player, int target, GearEffectKind kind, Vector3 at)
        {
            for (int i = _traitMarks.Count - 1; i >= 0; i--)
            {
                var mark = _traitMarks[i];
                if (mark.Player != player || mark.Kind != kind) continue;
                if (kind == GearEffectKind.TraitFeather ? (mark.Fx.At - at).sqrMagnitude > 0.05f : mark.Target != target) continue;
                _fx.Remove(mark.Fx);
                _traitMarks.RemoveAt(i);
                return;
            }
        }
    }
}
