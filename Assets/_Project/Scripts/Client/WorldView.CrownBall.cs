using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The crown wraith's ball on the screen: its couples turning round each other, gold while the crown is by them,
    // running a line when they change places; and the prints of its waltz, heard as it treads them, a long and two short. ----
    sealed partial class WorldView
    {
        // Farther than this behind where it is, a dancer is running.
        const float DancerRuns = 0.9f;

        sealed class DancerLook
        {
            public Vector3 Shown;
            public float RunsUntil, TrailAt;
            public bool Lit, Lady;
            // As it is drawn, for its reflection and what it leaves behind it (WorldView.CrownWraith.Ultimates.cs).
            public Sprite Picture;
            public bool Left;
        }

        readonly Dictionary<int, DancerLook> _dancers = new Dictionary<int, DancerLook>();
        readonly HashSet<int> _stepsLit = new HashSet<int>();

        // For the playtests: dancers and lit prints drawn now, and lines a dancer has run.
        public int DancersShown { get; private set; }
        public int StepsShown { get; private set; }
        public int DancerLines { get; private set; }

        static Sprite DancerSprite(bool lady, bool lit, int frame, bool dash) =>
            Sprites.Get($"wraith/dancer/{lady}/{lit}/{frame}/{dash}", () => CrownWraithArt.Dancer(lady, lit, frame, dash), new Vector2(0.5f, CrownWraithArt.DancerPivot));

        void DrawDancer(PropState prop, SpriteRenderer sprite)
        {
            float now = Time.time, dt = Time.deltaTime;
            var at = At3(prop.Position);
            if (!_dancers.TryGetValue(prop.Id, out var look)) _dancers[prop.Id] = look = new DancerLook { Shown = at };
            PropState? partner = null;
            foreach (var other in _client.Props())
                if (other.Kind == PropKind.Dancer && other.Order == prop.Order && other.Id != prop.Id) partner = other;
            look.Lady = partner is PropState one && one.Id < prop.Id;

            var gap = at - look.Shown;
            if (gap.magnitude > DancerRuns) look.RunsUntil = now + 0.1f;
            bool runs = now < look.RunsUntil;
            var before = look.Shown;
            look.Shown = Vector3.Lerp(look.Shown, at, 1 - Mathf.Exp(-dt * 20));
            if (prop.Lit && !look.Lit) Chips(look.Shown + new Vector3(0, 1.2f, 0), Vector3.up, FxRamp.Gold, 4, 24, 80);
            look.Lit = prop.Lit;

            int frame = runs ? 0 : Mathf.FloorToInt(now * 5 + prop.Id) % CrownWraithArt.DancerFrames;
            sprite.sprite = DancerSprite(look.Lady, prop.Lit, frame, runs);
            sprite.transform.localPosition = look.Shown;
            sprite.sortingOrder = FootOrder(look.Shown.y);
            // Its hand out to its partner, or its face the way it runs.
            sprite.flipX = runs ? (look.Shown - before).x < 0 : partner is PropState with && with.Position.X < prop.Position.X;
            // In the storm there is no light but the lightning's.
            sprite.color = new Color(1, 1, 1, SceneOf("crown_wraith", "storm_brand") is CrownStorm storm ? storm.DancersSeen : 1);
            (look.Picture, look.Left) = (sprite.sprite, sprite.flipX);
            DancersShown++;
            if (!runs || now < look.TrailAt) return;
            look.TrailAt = now + 0.03f;
            DancerGhost(sprite.sprite, look.Shown, sprite.flipX, 0.26f);
        }

        void DancerGhost(Sprite picture, Vector3 at, bool left, float life)
        {
            var color = new Color(1f, 0.86f, 0.45f, 0.5f);
            var ghost = Renderer(_root.transform, "Dancer afterimage", picture, color);
            ghost.transform.localPosition = at;
            ghost.flipX = left;
            ghost.sortingOrder = FootOrder(at.y) - 1;
            _bits.Add(new Bit { Renderer = ghost, Color = color, Life = life });
        }

        // The line a dancer has run: its shape left down all of it, so that it is seen who drew it.
        void DancerRan(Vec2 from, Vec2 to)
        {
            DancerLines++;
            bool lady = false;
            float nearest = 2;
            foreach (var look in _dancers.Values)
            {
                float apart = (look.Shown - At3(from)).magnitude;
                if (apart < nearest) (nearest, lady) = (apart, look.Lady);
            }
            int count = Mathf.Clamp(Mathf.RoundToInt((to - from).Length / 2.4f), 3, 8);
            for (int k = 0; k < count; k++)
                DancerGhost(DancerSprite(lady, true, 0, true), Vector3.Lerp(At3(from), At3(to), (k + 0.5f) / count), to.X < from.X, 0.2f + 0.05f * k);
        }

        void DrawStep(PropState prop, SpriteRenderer sprite)
        {
            int way = (prop.Order - 1) % CrownWraithArt.StepWays;
            bool brief = prop.Order - 1 >= CrownWraithArt.StepWays, lit = prop.Lit;
            sprite.sprite = Sprites.Centered($"wraith/step/{way}/{brief}/{lit}", () => CrownWraithArt.Step(way, brief, lit));
            sprite.sortingOrder = lit ? 33 : 31;
            sprite.color = new Color(1, 1, 1, lit ? 0.8f + 0.2f * Mathf.Sin(Time.time * 9) : 0.75f);
            if (lit)
            {
                StepsShown++;
                _stepsLit.Add(prop.Id);
            }
            else if (_stepsLit.Remove(prop.Id))
            {
                // Trodden: gold off the floor, and the beat of the waltz.
                var at = At3(prop.Position);
                Chips(at, Vector3.up, FxRamp.Gold, brief ? 2 : 4, 18, 120);
                Hear(brief ? Sound.WaltzShort : Sound.WaltzLong, at, 0.4f);
            }
        }

        void ForgetBall(int id)
        {
            _dancers.Remove(id);
            _stepsLit.Remove(id);
        }
    }
}
