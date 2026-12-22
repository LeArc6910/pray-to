using System.Collections.Generic;

namespace Game.Core
{
    // The world's difficulty (Docs/Difficulty.md 난이도 고르기, 2026-12-03): every monster's and boss's health and every
    // blow of theirs, times its row of difficulty.csv (DifficultySheet). Chosen when the world is made (WorldConfig.Difficulty),
    // kept in its save (WorldSave format 19) and told to joiners (WelcomeMessage).
    //
    // Where it is laid on, once each:
    // - a monster's health: MonsterHealth, wherever its health is set from its sheet (SpawnEnemy, a zone's toughening, a
    //   base defense's wave, a big one's halves of another kind); the rest of the game's multiples (a dungeon's party,
    //   an elite, a rift's stage, a split) go on top of what it already has.
    // - a monster's blows: Enemy.Fierce, set as it comes (SpawnEnemy) and part of Enemy.Damage, which every hit of a
    //   monster's is worked out from (its swing, its attacks, shots, pools, trails, bursts, and its hits on summons,
    //   walls and the stone), whether it was called by a boss, split, or came in a dungeon, a rift or a raid.
    // - a boss's health: BossHealth, as it is placed, as it wakes and as it is set back (World.Boss.cs).
    // - a boss's blows: BossBlow, as one lands on a player (HurtPlayer) or a warden's wall, from whatever it left behind
    //   (its hazards, waves, threads, pools, shots and ground), even after it has gone (_bossIds).
    public sealed partial class World
    {
        // Every boss placed in this world, kept after it goes (a dungeon's, a called one's), so what it left still hits as hard.
        readonly HashSet<int> _bossIds = new HashSet<int>();

        public WorldDifficulty Difficulty => _difficulty ?? _config.Difficulty;
        WorldDifficulty? _difficulty;
        public DifficultyLevel DifficultyLevel => DifficultySheet.Current.Of(Difficulty);
        public float MonsterHealthScale => DifficultyLevel.Health;
        public float MonsterDamageScale => DifficultyLevel.Damage;

        // A monster's health as its sheet has it in this world.
        public float MonsterHealth(MonsterDefinition definition) => definition.Health * MonsterHealthScale;

        // A boss's health for one fighter as its sheet has it in this world.
        public float BossHealth(BossDefinition definition) => definition.Health * MonsterHealthScale;

        // A saved world's difficulty, when the host was made before it was read: the monsters and bosses already in the
        // world are made over to it (their health in the same share of the whole, their blows as the new one's).
        public void RestoreDifficulty(WorldDifficulty difficulty)
        {
            if (difficulty == Difficulty) return;
            var before = DifficultyLevel;
            _difficulty = difficulty;
            var after = DifficultyLevel;
            float health = after.Health / before.Health;
            foreach (var enemy in _enemies)
            {
                enemy.MaxHealth *= health;
                enemy.Health *= health;
                enemy.Fierce = after.Damage;
            }
            foreach (var boss in _bosses)
            {
                boss.MaxHealth *= health;
                boss.Health *= health;
            }
        }

        // A boss's blow as it lands: its sheet's damage times the world's; anything else's as it is.
        internal float BossBlow(int source, float damage) => source != 0 && _bossIds.Contains(source) ? damage * MonsterDamageScale * AwakenedBlow(source) : damage;
    }
}
