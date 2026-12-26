using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The black lake's bed (EB9): the mud and what lies in it, the water that is left, the light on it.
    sealed partial class WorldView
    {
        const string LakebedOf = "black_hydra";
        const int LakeFoams = 26;

        // The water while the mother lives, and the same water once she is gone.
        static readonly Color LakeBlack = new Color(0.13f, 0.25f, 0.28f), LakeClear = new Color(0.52f, 0.95f, 0.93f, 0.72f);

        DungeonInstance _hydraLake;
        SpriteRenderer _hydraBed, _hydraWater;
        readonly List<SpriteRenderer> _hydraGlints = new List<SpriteRenderer>(), _hydraFoam = new List<SpriteRenderer>();
        Vector3 _hydraMiddle;
        float _hydraClear;

        // How far the lake has cleared, 0 (black) to 1: called while and after the hydra falls. A new visit starts black.
        internal void HydraLakeClears(float share) => _hydraClear = Mathf.Clamp01(share);

        void DrawHydraLakebed()
        {
            var hall = _client.DungeonHere;
            if (hall?.Gate.Lair?.Id != LakebedOf) hall = null;
            if (hall != _hydraLake)
            {
                var shape = hall == null ? null : _client.GroundAt(_client.Position);
                if (hall != null && shape == null) return;
                _hydraLake = hall;
                _hydraClear = 0;
                if (hall != null)
                {
                    _hydraMiddle = At3(shape.Middle);
                    LayLakebed();
                }
                if (_hydraBed != null)
                {
                    _hydraBed.enabled = _hydraWater.enabled = hall != null;
                    foreach (var glint in _hydraGlints) glint.enabled = hall != null;
                    foreach (var foam in _hydraFoam) foam.enabled = hall != null;
                }
            }
            if (_hydraLake == null) return;
            float clear = _hydraClear * _hydraClear * (3 - 2 * _hydraClear);
            _hydraWater.color = Color.Lerp(LakeBlack, LakeClear, clear);
            float now = Settings.ReduceMotion ? 0 : Time.time;
            for (int i = 0; i < _hydraGlints.Count; i++)
            {
                // Each opens and shuts in its own time; most of them are shut while the water is black.
                float beat = Mathf.Sin(now * (0.7f + 0.5f * PixelNoise.Value(i, 1, 981)) + i * 2.4f);
                float open = Mathf.Clamp01((beat - Mathf.Lerp(0.35f, -0.5f, clear)) / 0.8f);
                _hydraGlints[i].enabled = open > 0;
                int frame = Mathf.Min(BlackHydraArt.GlintFrames - 1, (int)(open * BlackHydraArt.GlintFrames));
                _hydraGlints[i].sprite = Sprites.Centered($"fx/hydraglint/{frame}", () => BlackHydraArt.LakeGlint(frame));
                _hydraGlints[i].color = new Color(1, 1, 1, Mathf.Lerp(0.34f, 0.95f, clear));
            }
            // What is left of the lake still goes round, as it did when it was drawn off.
            for (int i = 0; i < _hydraFoam.Count; i++)
            {
                float round = 15.9f + 0.85f * PixelNoise.Value(i, 2, 981);
                float way = i * Mathf.PI * 2 / LakeFoams + 0.2f * PixelNoise.Value(i, 3, 981) + now * (0.022f + 0.012f * PixelNoise.Value(i, 4, 981));
                int turn = Mathf.RoundToInt(way / (Mathf.PI * 2) * BlackHydraArt.FoamTurns) % BlackHydraArt.FoamTurns, kind = i % 3;
                _hydraFoam[i].sprite = Sprites.Centered($"fx/hydrafoam/{kind}/{turn}", () => BlackHydraArt.LakeFoam(turn, kind));
                _hydraFoam[i].transform.localPosition = _hydraMiddle + new Vector3(Mathf.Cos(way), Mathf.Sin(way), 0) * round;
                _hydraFoam[i].color = new Color(1, 1, 1, Mathf.Lerp(0.3f, 0.75f, clear));
            }
        }

        void LayLakebed()
        {
            if (_hydraBed == null)
            {
                _hydraBed = Renderer(_root.transform, "The lake's bed", Sprites.Centered("fx/hydrabed", BlackHydraArt.Lakebed), Color.white);
                _hydraWater = Renderer(_root.transform, "What is left of the lake", Sprites.Centered("fx/hydrawater", BlackHydraArt.LakeWater), LakeBlack);
                _hydraBed.sortingOrder = 5;
                _hydraWater.sortingOrder = 6;
                for (int i = 0; i < BlackHydraArt.Pools.Length * 3; i++)
                {
                    var glint = Renderer(_root.transform, "Light on the lake", null, Color.white);
                    glint.sortingOrder = 6;
                    _hydraGlints.Add(glint);
                }
                for (int i = 0; i < LakeFoams; i++)
                {
                    var foam = Renderer(_root.transform, "Foam on the lake", null, Color.white);
                    foam.sortingOrder = 6;
                    _hydraFoam.Add(foam);
                }
            }
            _hydraBed.transform.localPosition = _hydraWater.transform.localPosition = _hydraMiddle;
            for (int i = 0; i < _hydraGlints.Count; i++) _hydraGlints[i].transform.localPosition = _hydraMiddle + (Vector3)LakeGlintAt(i);
        }

        // In the deep of each pool, never at its edge.
        static Vector2 LakeGlintAt(int i)
        {
            var pool = BlackHydraArt.Pools[i / 3];
            return new Vector2(pool.X + (i % 3 - 1) * 0.42f * pool.Wide, pool.Y + (PixelNoise.Value(i, 5, 981) - 0.5f) * 0.7f * pool.High);
        }
    }
}
