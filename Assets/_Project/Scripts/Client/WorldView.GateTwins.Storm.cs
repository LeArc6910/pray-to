using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The storm of one of the gate twins (Docs/BossRework.md 7.6): it takes the whole hall but for the ground the other
    // has coloured. While it gathers that ground is lifted out of the red of the warning, bright and edged; where it
    // lands ice or fire stands up everywhere else.
    sealed partial class WorldView
    {
        // Over the warnings and what gathers on them, under everyone's feet.
        const int ShelterOrder = 47, StormBanners = 2;

        readonly List<SpriteRenderer> _shelters = new List<SpriteRenderer>();
        readonly HashSet<(int X, int Y)> _stormSpared = new HashSet<(int X, int Y)>();
        readonly HashSet<int> _stormTold = new HashSet<int>();
        // Goes up whenever the ground that will be safe changes, so the warning's red is cut anew.
        int _stormTaught, _stormGround, _stormHash;

        // For the playtest: tiles lit as safe from a storm now and the most so far, and storms landed.
        public int StormSheltersShown { get; private set; }
        public int StormSheltersMost { get; private set; }
        public int StormsLanded { get; private set; }

        static bool IsStorm(BossBeat beat) => beat != null && beat.Id.StartsWith("storm", System.StringComparison.Ordinal);

        void DrawShelters()
        {
            HazardState? storm = null;
            bool ember = false, cinders = false;
            float grown = 0;
            foreach (var view in _client.Hazards())
            {
                var (boss, attack) = BlowOf(view.State);
                if (!IsGateTwin(boss) || !IsStorm(BeatOf(view.State))) continue;
                if (storm is HazardState sooner && sooner.TicksLeft <= view.State.TicksLeft) continue;
                storm = view.State;
                ember = IsEmber(boss);
                cinders = attack == "cinder_fall";
                grown = view.Progress;
            }
            int shown = 0;
            if (storm is HazardState coming)
            {
                // The other's colour is what spares.
                bool spares = !ember;
                byte kind = spares ? BossFloor.Embers : BossFloor.Frost;
                float left = coming.TicksLeft / (float)World.TicksPerSecond;
                if (_stormTold.Add(coming.Id))
                {
                    if (_stormTold.Count > 60) _stormTold.RemoveWhere(id => id != coming.Id);
                    Hear(ember ? Sound.GateEmbers : Sound.GateIceCrack, _self.Position, 0.7f);
                    if (_stormTaught++ < StormBanners) ShowBanner(ember ? "불길이 방을 덮친다! 서리 바닥 위만 안전하다" : "얼음이 방을 덮친다! 잿불 바닥 위만 안전하다");
                }
                _stormSpared.Clear();
                foreach (var pair in _rot)
                {
                    var patch = pair.Value;
                    // What will have cooled by then does not save anyone.
                    if (patch.Kind == kind && patch.Healed < 0 && Time.time - patch.Since + left < World.TintLasts(!ember, pair.Key.X + 0.5f - _seamAt)) _stormSpared.Add(pair.Key);
                }
                int hash = _stormSpared.Count;
                foreach (var (x, y) in _stormSpared) hash = unchecked(hash + (x * 73856093 ^ y * 19349663));
                if (hash != _stormHash)
                {
                    _stormHash = hash;
                    _stormGround = (_stormGround + 1) & 0xFFFF;
                }
                // It beats faster as the storm nears; still, for who asked for less motion.
                int frame = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * (left < 0.4f ? 14 : 7)) % GateTwinsArt.TintFrames;
                foreach (var (x, y) in _stormSpared)
                {
                    if (shown == _shelters.Count)
                    {
                        var made = Renderer(_root.transform, "Shelter", null, Color.white);
                        made.sortingOrder = ShelterOrder;
                        _shelters.Add(made);
                    }
                    int mask = (_stormSpared.Contains((x + 1, y)) ? 1 : 0) | (_stormSpared.Contains((x, y + 1)) ? 2 : 0)
                        | (_stormSpared.Contains((x - 1, y)) ? 4 : 0) | (_stormSpared.Contains((x, y - 1)) ? 8 : 0);
                    var tile = _shelters[shown++];
                    tile.enabled = true;
                    tile.sprite = ShelterSprite(spares, mask, frame);
                    tile.transform.localPosition = new Vector3(x + 0.5f, y, 0);
                }
                if (cinders) CountShelters(grown);
            }
            for (int i = shown; i < _shelters.Count; i++) _shelters[i].enabled = false;
            StormSheltersShown = shown;
            StormSheltersMost = Mathf.Max(StormSheltersMost, shown);
        }

        // Takes the tiles that are safe out of a storm's warning: the red lies over everything, their colour would drown in it.
        void CutShelters(ShapeLayer layer, HazardState hazard)
        {
            var field = layer.Field;
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            foreach (var (x, y) in _stormSpared)
            {
                // The picture's rows run upwards, as the world does.
                int left = Mathf.RoundToInt((x - hazard.Position.X) * per + field.OriginX), low = Mathf.RoundToInt((y - hazard.Position.Y) * per + field.Height - field.OriginY);
                int from = Mathf.Max(0, left), to = Mathf.Min(field.Width, Mathf.RoundToInt(left + per));
                if (from >= to) continue;
                for (int row = Mathf.Max(0, low); row < Mathf.Min(field.Height, Mathf.RoundToInt(low + per)); row++)
                    System.Array.Clear(layer.Buffer, (row * field.Width + from) * 4, (to - from) * 4);
            }
        }

        static Sprite ShelterSprite(bool ember, int mask, int frame)
        {
            long key = 10L << 40 | (ember ? 1L : 0L) << 24 | (long)mask << 16 | (long)frame;
            return PropAtlas.TryGet(key, out var sprite) ? sprite : PropAtlas.Get(key, () => GateTwinsArt.ShelterTile(ember, mask, frame));
        }

        // Ice or fire up out of the whole floor in sight, but for what the other's colour kept.
        void StormLands(HazardState hazard, bool ember)
        {
            StormsLanded++;
            // Not the shared landing: a hall-wide shape burning whole would hide everyone on the screen for a moment.
            var middle = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            const float apart = 2.3f, wide = 11, tall = 7;
            bool cinders = ember && BlowOf(hazard).Attack == "cinder_fall";
            int seed = hazard.Id * 7;
            for (float dy = -tall; dy <= tall; dy += apart)
                for (float dx = -wide; dx <= wide; dx += apart)
                {
                    seed++;
                    var at = new Vector3(Mathf.Round(_self.Position.x / apart) * apart + dx + 0.5f * Mathf.Sin(seed * 2.4f), Mathf.Round(_self.Position.y / apart) * apart + dy + 0.5f * Mathf.Cos(seed * 1.7f), 0);
                    if (Vector3.Distance(at, middle) > hazard.Size || _stormSpared.Contains((Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)))) continue;
                    // Out from the one who called it.
                    StandShard(at, ember, Time.time + 0.008f * Vector3.Distance(at, middle), seed);
                    if (cinders) SideSparks(at, Time.time + 0.008f * Vector3.Distance(at, middle), seed);
                }
            foreach (var (x, y) in _stormSpared)
                if ((x + y) % 3 == 0) Chips(new Vector3(x + 0.5f, y + 0.5f, 0), Vector3.up, TwinRamp(!ember), 1, 20, 40);
            ScreenFlash(Faded(TwinColor(ember), cinders ? 0.1f : 0.3f), cinders ? 0.14f : 0.22f);
            if (Settings.ScreenShake)
            {
                _shake = Mathf.Max(_shake, 0.3f);
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.07f);
            }
            Hear(ember ? Sound.GateEmbers : Sound.GateIceCrack, _self.Position, 1);
            Hear(Sound.Boom, _self.Position, 0.6f);
        }
    }
}
