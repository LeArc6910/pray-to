using System;
using System.Collections.Generic;

namespace Game.Core
{
    // ---- Awakening (EB6 N19, Docs/Bosses.md 각성) ----
    // A felled boss whose bosses.csv awaken is not 0 can be called back stronger: at its empty place the caller picks how
    // far, from 0 (as it first was) to one past the furthest it was felled at in this world, up to the sheet's. Each step
    // is a row of rift_stages.csv, the rift defence's own table: its health and its blows times the row's, more runes and
    // a better chance of its legendaries. A boss with rows in boss_awaken.csv takes its health and blows from those instead
    // (BossDefinition.AwakenStep, 2026-12-24); its runes stay the rift's. What a step adds to the fight is
    // the boss's own: attacks by boss_attacks.csv awaken, and the rest asked of Boss.Awakening in its file.
    //
    // The furthest one is a record of the world's ("awaken:<id>" among World.DungeonRecords, Clears the step), so the save
    // keeps it with no field of its own.
    public sealed partial class World
    {
        const string AwakenKey = "awaken:";

        // What each step adds to a boss's legendaries, in points of a hundred. Half a rift stage's (RiftLegendaryPerStage),
        // as the bosses' own chances are half what they were (2027-01-01).
        public const float AwakeningLegendaryPerStep = 1.5f;

        // The awakened bosses placed in this world and what their blows are times, kept after they go as _bossIds is, for
        // what they left.
        readonly Dictionary<int, float> _awakened = new Dictionary<int, float>();

        // The furthest awakening the boss was felled at in this world, 0 for none.
        public int AwakeningOf(string bossId) => DungeonRecordOf(AwakenKey + bossId)?.Clears ?? 0;

        // The furthest it may be called at now.
        public int AwakeningsOpen(BossDefinition definition) =>
            definition.Awakenings == 0 || !Felled(definition.Id) ? 0 : Math.Min(definition.Awakenings, AwakeningOf(definition.Id) + 1);

        // A boss's health for one fighter in this world, at its awakening.
        internal float BossHealth(Boss boss) => BossHealth(boss.Definition) * boss.Definition.AwakenStep(boss.Awakening).Health;

        // What of its share of the boss's health a device (scales, a light, a lit part) still asks at its awakening: those
        // of the sheet's device column grow more slowly than the boss's health, or not at all.
        static float DeviceShare(Boss boss) => DeviceShare(boss.Definition, boss.Awakening);

        static float DeviceShare(BossDefinition boss, int awakening)
        {
            var step = boss.AwakenStep(awakening);
            return step.Device / step.Health;
        }

        void Awaken(Boss boss)
        {
            if (boss.Awakening > 0) _awakened[boss.Id] = boss.Definition.AwakenStep(boss.Awakening).Damage;
        }

        float AwakenedBlow(int source) => _awakened.TryGetValue(source, out float damage) ? damage : 1;

        void NoteAwakening(Boss boss)
        {
            if (boss.Awakening <= AwakeningOf(boss.Definition.Id)) return;
            RecordOf(AwakenKey + boss.Definition.Id).Clears = boss.Awakening;
        }

        // For the tests, sims and playtests: a boss as if it had been called at that awakening, its health whole again.
        internal void ForceAwakening(Boss boss, int awakening)
        {
            boss = boss.Lead;
            foreach (var body in new[] { boss, boss.Twin })
            {
                if (body == null) continue;
                float party = body.MaxHealth / BossHealth(body);
                body.Awakening = awakening;
                _awakened[body.Id] = body.Definition.AwakenStep(awakening).Damage;
                body.Health = body.MaxHealth = BossHealth(body) * party;
            }
        }

        // What an awakening adds for each fighter: the row's runes, and a better chance of its legendaries.
        static int AwakenedRunes(Boss boss) => boss.Awakening > 0 ? RiftStageSheet.Current.Of(boss.Awakening).Runes : 0;
        static float AwakenedLuck(Boss boss) => boss.Awakening * AwakeningLegendaryPerStep;

        // An empty place's word on the wire (EntityState.Elite): the furthest it may be called at above the one it is
        // being called at. A boss's own is its awakening alone.
        public int AwakeningField(BossCallSpot spot) => AwakeningsOpen(spot.Definition) << 8 | spot.Awakening;
    }
}
