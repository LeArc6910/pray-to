using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The red dragon's crater (EB8), and which part of it a number stands over.
    sealed partial class WorldView
    {
        DungeonInstance _dragonCrater;
        SpriteRenderer _dragonPit, _dragonEmbers;

        void DrawDragonCrater()
        {
            var hall = _client.DungeonHere;
            if (hall?.Gate.Lair?.Id != DragonId) hall = null;
            if (hall != _dragonCrater)
            {
                var shape = hall == null ? null : _client.GroundAt(_client.Position);
                if (hall != null && shape == null) return;
                _dragonCrater = hall;
                if (_dragonPit != null) _dragonPit.enabled = _dragonEmbers.enabled = false;
                if (hall != null)
                {
                    if (_dragonPit == null)
                    {
                        _dragonPit = Renderer(_root.transform, "The star's crater", Sprites.Centered("fx/dragoncrater", () => RedDragonArt.Crater(false)), Color.white);
                        _dragonEmbers = Renderer(_root.transform, "The star's embers", Sprites.Centered("fx/dragonembers", () => RedDragonArt.Crater(true)), Color.white);
                        _dragonPit.sortingOrder = 5;
                        _dragonEmbers.sortingOrder = 6;
                    }
                    _dragonPit.enabled = _dragonEmbers.enabled = true;
                    _dragonPit.transform.localPosition = _dragonEmbers.transform.localPosition = At3(shape.Middle);
                }
            }
            if (_dragonCrater == null) return;
            // The light in the cracks breathes with it, quicker the further the fight has gone.
            int phase = ActiveBoss is EntityView boss && boss.BossState != BossState.Dormant ? Mathf.Clamp(boss.Phase, 1, 3) : 0;
            float beat = Settings.ReduceMotion ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.time * (1.1f + 0.7f * phase));
            _dragonEmbers.color = new Color(1, 1, 1, 0.42f + 0.12f * phase + 0.2f * beat);
        }

        // Where on the dragon the part lies that a blow met, from which way it lies (World.DamageBoss): the number stands
        // there and not over the middle of so large a body.
        Vector3 DragonMet(Body body, Vector2 way)
        {
            if (way.sqrMagnitude < 0.01f || !_dragons.TryGetValue(body, out var dragon) || !dragon.Met) return body.Position;
            var place = body.Position;
            float best = 0.9f;
            foreach (var at in dragon.At)
            {
                float like = Vector2.Dot(((Vector2)(at - body.Position)).normalized, way);
                if (like <= best) continue;
                best = like;
                place = at;
            }
            return place;
        }
    }
}
