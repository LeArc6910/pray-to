using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The weakness of the monster this player is turned to, by its health bar (Docs/ElementRework.md 4.3): the icon of
    // its first element found out, or a "?" while that is not known. Facing is the mouse's way on a PC and the aimed or
    // nearest foe's on a phone, so both go by it.
    sealed partial class WorldView
    {
        const float WeaknessReach = 9;

        SpriteRenderer _weakness;
        Body _aimed;
        MonsterDefinition _aimedKind;
        float _aimedScore;

        // For the playtests: "monster:fire" or "monster:?" as drawn, null for none.
        internal string WeaknessShown { get; private set; }

        // For the playtests: the later elements' marks on the monster faced, "venom 3 weak lit" as drawn, null for none.
        internal string ElementMarksShown { get; private set; }

        string _aimedMarks;

        void AimAt(Body body, EntityView view)
        {
            if (view.Health <= 0 || view.Buried) return;
            var to = view.Position - _client.Position;
            float along = to.X * _client.Facing.X + to.Y * _client.Facing.Y;
            float aside = Mathf.Abs(to.X * _client.Facing.Y - to.Y * _client.Facing.X);
            if (along < -0.3f || along > WeaknessReach || aside > 0.6f + view.Monster.Radius + along * 0.25f) return;
            float score = along + aside * 2;
            if (_aimed != null && score >= _aimedScore) return;
            (_aimed, _aimedKind, _aimedScore) = (body, view.Monster, score);
            _aimedMarks = view.VenomStacks == 0 && !view.Weakened && !view.Lit ? null
                : ((view.VenomStacks > 0 ? $"venom {view.VenomStacks} " : "") + (view.Weakened ? "weak " : "") + (view.Lit ? "lit" : "")).Trim();
        }

        void ShowWeakness()
        {
            var (body, kind) = (_aimed, _aimedKind);
            ElementMarksShown = body == null ? null : _aimedMarks;
            (_aimed, _aimedKind) = (null, null);
            WeaknessShown = null;
            var known = kind == null ? SkillTag.None : Records.ElementsKnown(_client.Records, kind);
            var weak = kind == null ? SkillTag.None : kind.Resists.Weaknesses.FirstOrDefault(e => (known & e) != 0);
            bool nothing = kind == null || weak == SkillTag.None && known == World.ElementTags;
            if (nothing)
            {
                if (_weakness != null) _weakness.enabled = false;
                return;
            }
            _weakness ??= Renderer(_root.transform, "Weakness", null, Color.white);
            _weakness.enabled = true;
            _weakness.sprite = weak == SkillTag.None
                ? Sprites.Centered("weak/unknown", () => UiIcons.Of(ElementMarks.Unknown, ToRgba(ElementMarks.UnknownColor)))
                : Sprites.Centered("weak/" + weak, () => UiIcons.Of(ElementMarks.Glyph(weak), ToRgba(Palette.Of(weak))));
            float side = MonsterLook.BarWidth(body.Diameter) / 2 + 0.34f;
            _weakness.transform.localPosition = body.Root.localPosition + new Vector3(side, body.Top + 0.15f, 0);
            _weakness.sortingOrder = body.Shape.sortingOrder + 6;
            WeaknessShown = $"{kind.Id}:{(weak == SkillTag.None ? "?" : weak.ToString().ToLowerInvariant())}";
        }

        static Rgba ToRgba(Color color) => new Rgba(Mathf.RoundToInt(color.r * 255), Mathf.RoundToInt(color.g * 255), Mathf.RoundToInt(color.b * 255));

        // What poison, darkness and light left on a monster or a boss (Docs/ElementRework.md 2.2): the element's icon over
        // its health bar, one beside the other, poison's with a pip for each stack. Each element has its own shape, so none
        // is told by colour alone.
        static void ShowElementMarks(Body body, EntityView view)
        {
            int shown = (view.VenomStacks > 0 ? 1 : 0) + (view.Weakened ? 1 : 0) + (view.Lit ? 1 : 0);
            if (shown == 0)
            {
                if (body.Afflicted != null)
                {
                    foreach (var mark in body.Afflicted) mark.enabled = false;
                }
                return;
            }
            body.Afflicted ??= new[] { Renderer(body.Root, "Venom", null, Color.white), Renderer(body.Root, "Weakened", null, Color.white), Renderer(body.Root, "Lit", null, Color.white) };
            const float step = 0.5f;
            // Above the daunted mark's place, beside a boss's other shoulder.
            float x = view.Kind == EntityKind.Boss ? -body.Diameter * 0.5f : -(shown - 1) * step / 2;
            float y = view.Kind == EntityKind.Boss ? body.Top + 0.1f : body.Top + 0.62f;
            Mark(0, view.VenomStacks > 0, SkillTag.Poison, view.VenomStacks);
            Mark(1, view.Weakened, SkillTag.Dark, 0);
            Mark(2, view.Lit, SkillTag.Holy, 0);

            void Mark(int index, bool on, SkillTag element, int pips)
            {
                var mark = body.Afflicted[index];
                mark.enabled = on;
                if (!on) return;
                mark.sprite = Sprites.Centered($"mark/{element}/{pips}", () => UiIcons.Of(Pipped(ElementMarks.Glyph(element), pips), ToRgba(Palette.Of(element))));
                mark.transform.localPosition = new Vector3(x, y, 0);
                mark.sortingOrder = 20001;
                x += step;
            }
        }

        // An icon with a row of pips under it.
        internal static string[] Pipped(string[] glyph, int pips)
        {
            if (pips <= 0) return glyph;
            int width = Mathf.Max(glyph.Max(row => row.Length), pips * 2 - 1);
            string dots = string.Join(".", Enumerable.Repeat("#", pips));
            int left = (width - dots.Length) / 2;
            return glyph.Select(row => row.PadRight(width, '.')).Append(new string('.', width)).Append(dots.PadLeft(dots.Length + left, '.').PadRight(width, '.')).ToArray();
        }

        // How the one struck takes the hit's elements, 1 for anything but a monster or a boss.
        float TakenBy(Body target, SkillTag elements)
        {
            if (elements == SkillTag.None) return 1;
            if (target.Kind == BodyKind.Monster) return _client.MonsterKinds.Find(target.Id)?.Resists.Factor(elements) ?? 1;
            return target.Kind == BodyKind.Boss && target.Takes != null ? target.Takes.Factor(elements) : 1;
        }

        // The last number's sign and the count of each, for the playtests.
        internal int WeakNumbersShown { get; private set; }
        internal int ResistNumbersShown { get; private set; }
    }
}
