using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A bard's songs and timers (World.Bard.cs): the host's alone; only the beat is sent (the mechanic), and the songs
    // ride as the skill slots' buffs.
    public sealed class BardState
    {
        // How much stronger the skill being used now is, from the beat (1 off it). Set as a skill is used, back to 1 each tick.
        internal float Boost = 1;
        // The songs on, oldest first: the slot, its rule and the beat's boost when it was switched on.
        internal readonly List<Song> Songs = new List<Song>();
        // The slot of the song switched on last (앙코르 switches it back on), or -1.
        internal int LastSongSlot = -1;
        // 앙코르: ticks left of the songs at EncoreShare.
        internal int EncoreTicks;
        // 진혼곡: ticks left, the clock to its next beat, the skill and the beat's boost when it was used.
        internal int RequiemTicks;
        internal int RequiemClock;
        internal SkillDefinition RequiemSkill;
        internal float RequiemBoost = 1;

        internal sealed class Song
        {
            internal int Slot;
            internal string Rule;
            internal float Boost;
        }

        internal void Clear()
        {
            Boost = 1;
            Songs.Clear();
            EncoreTicks = 0;
            RequiemTicks = 0;
            RequiemClock = 0;
            RequiemSkill = null;
            RequiemBoost = 1;
        }
    }

    // The bard (Docs/ClassW2/bard.md): songs switched on and off give allies around damage, armor, speed or mending
    // (one at a time, two with 화음). A skill used on the beat (once a second, BeatWindowTicks either side) adds one to
    // the beat (ClassMechanics.Beat, 0 to 4) and is that many tenths stronger; one used off it empties it. The beat is
    // counted in host ticks alone, so the host, its guests and the tests see the same.
    public sealed partial class World
    {
        // Either side of the beat, in ticks: 4 before and 4 after it and the beat itself, 9 ticks (0.3 s).
        public const int BeatWindowTicks = 4;
        public const float BeatStep = 0.1f;
        public const float SongDrain = 2;
        public const float EncoreShare = 1.5f;
        public const float DiscordShare = 0.3f;
        const float DeepDiscordShare = 0.45f;
        public const float RequiemArmorShare = 0.4f;
        const float RequiemArmorSeconds = 1.5f;
        const float RequiemHealShare = 0.05f;
        public const float LullabyBossShare = 0.4f;
        public const float DreamShare = 1.5f;
        public const float EchoFalloff = 0.8f;
        const float OvationShare = 0.1f;
        const float CalmHealShare = 0.01f;
        const float ClearSongSeconds = 2f;
        const float SongRefreshSeconds = 0.5f;
        static readonly IReadOnlyList<Modifier> WarSongMods = KnightModifiers("Damage+15%");
        static readonly IReadOnlyList<Modifier> FervorSongMods = KnightModifiers("Damage+25%");
        static readonly IReadOnlyList<Modifier> GuardSongMods = KnightModifiers("Armor+25%;Resistance+10");
        static readonly IReadOnlyList<Modifier> LifeTuneMods = KnightModifiers("Armor+25%;MaxHealth+10%;Resistance+10");
        static readonly IReadOnlyList<Modifier> GaleSongMods = KnightModifiers("MoveSpeed+10%;AttackSpeed+12%");
        static readonly IReadOnlyList<Modifier> WindStepMods = KnightModifiers("MoveSpeed+20%;AttackSpeed+12%");
        static readonly IReadOnlyList<Modifier> CalmSongMods = KnightModifiers("ManaRegen+3");
        static readonly IReadOnlyList<Modifier> BalladMods = KnightModifiers("Damage+30%;AttackSpeed+15%");
        static readonly IReadOnlyList<Modifier> ChorusMods = KnightModifiers("Damage+30%;AttackSpeed+20%;Armor+30%;MoveSpeed+10%");
        static readonly IReadOnlyList<Modifier> ResoundMods = KnightModifiers("Damage+10%");

        // 불협화음 and 진혼곡: monsters' and bosses' armor less a while, by id (ticks left, the share).
        readonly Dictionary<int, (int Ticks, float Share)> _discords = new Dictionary<int, (int, float)>();
        readonly Dictionary<int, (int Ticks, float Share)> _dirges = new Dictionary<int, (int, float)>();
        // 자장가: sleeping monsters by id (ticks left, whether the first blow is 꿈결's).
        // The monsters asleep under 자장가 now (the playtest's report).
        internal int Lulled => _lullabies.Count;
        readonly Dictionary<int, (int Ticks, bool Dream)> _lullabies = new Dictionary<int, (int, bool)>();

        static bool IsBard(Player player) => player?.Mechanic?.Id == ClassMechanics.Beat;

        // Whether a skill used on this tick is on the beat: within BeatWindowTicks of a whole second.
        public static bool OnBeat(long tick)
        {
            long t = tick % TicksPerSecond;
            return t <= BeatWindowTicks || t >= TicksPerSecond - BeatWindowTicks;
        }

        // Counts the beat for a skill a bard uses now (Perform calls it): how much stronger it is.
        float BeatBoost(Player player)
        {
            if (!IsBard(player) || player.IsDead) return 1;
            if (!OnBeat(Tick))
            {
                player.MechanicValue = 0;
                return 1;
            }
            player.MechanicValue = Math.Min(ClassMechanics.BeatMax, player.MechanicValue + 1);
            player.MechanicIdle = 0;
            Pass(ShownKind.Beat, player.Id, player.Position, ticks: Ticks(BeatSeconds), value: (byte)player.MechanicValue);
            return 1 + player.MechanicValue * BeatStep;
        }

        static bool HasHarmony(Player player) =>
            player.Classes.Any(c => c.Skills.Any(s => s.Rule == SkillRuleNames.Harmony && player.Knows(s)));

        // How much less armor the target has from 불협화음 and 진혼곡 (the stronger of the two).
        internal float DiscordArmor(int id, float armor)
        {
            if (armor <= 0) return armor;
            float share = 0;
            if (_discords.TryGetValue(id, out var discord)) share = discord.Share;
            if (_dirges.TryGetValue(id, out var dirge)) share = Math.Max(share, dirge.Share);
            return armor * (1 - share);
        }

        // A sleeping monster struck wakes; the first blow is 꿈결's stronger.
        float Wake(Enemy enemy)
        {
            if (!_lullabies.TryGetValue(enemy.Id, out var sleep)) return 1;
            _lullabies.Remove(enemy.Id);
            enemy.Afflictions.StunTicks = 0;
            return sleep.Dream ? DreamShare : 1;
        }

        // What a bard's skill does (Perform calls it); false for one it leaves to the usual (음표's shot).
        bool PerformBard(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            switch (skill.Rule)
            {
                case SkillRuleNames.WarSong:
                case SkillRuleNames.GuardSong:
                case SkillRuleNames.GaleSong:
                case SkillRuleNames.CalmSong:
                    StartSong(player, skill, slot, player.Bard.Boost);
                    return true;
                case SkillRuleNames.Discord: Discord(player, skill, slot); return true;
                case SkillRuleNames.Lullaby: Lullaby(player, skill); return true;
                case SkillRuleNames.Encore: Encore(player, skill, slot); return true;
                case SkillRuleNames.Echo: Echo(player, skill, slot, aim); return true;
                case SkillRuleNames.Ballad: Ballad(player, skill, aim); return true;
                case SkillRuleNames.GrandChorus: GrandChorus(player, skill, slot); return true;
                case SkillRuleNames.Requiem:
                    player.Bard.RequiemTicks = player.DurationFor(skill);
                    player.Bard.RequiemClock = 0;
                    player.Bard.RequiemSkill = skill;
                    player.Bard.RequiemBoost = player.Bard.Boost;
                    return true;
                default: return false;
            }
        }

        void StartSong(Player player, SkillDefinition skill, int slot, float boost)
        {
            if (slot < 0 || slot >= player.Skills.Count) return;
            var bard = player.Bard;
            player.StartBuff(slot);
            bard.Songs.RemoveAll(s => s.Slot == slot);
            bard.Songs.Add(new BardState.Song { Slot = slot, Rule = skill.Rule, Boost = boost });
            bard.LastSongSlot = slot;
            int most = HasHarmony(player) ? 2 : 1;
            while (bard.Songs.Count > most)
            {
                var oldest = bard.Songs[0];
                bard.Songs.RemoveAt(0);
                if (oldest.Slot < player.Skills.Count) player.EndBuff(oldest.Slot);
            }
        }

        // Strikes every monster and boss within radius of centre, without pushing; the ids struck.
        List<int> StrikeAround(Player player, Vec2 centre, float radius, float damage, bool critical, int cause, SkillTag tags)
        {
            var struck = new List<int>();
            foreach (var enemy in _enemies.ToList())
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, centre) > radius + enemy.Definition.Radius) continue;
                struck.Add(enemy.Id);
                if (damage > 0) HitEnemy(player, enemy, damage, critical, centre, tags, cause, knockback: false);
            }
            foreach (var boss in _bosses)
            {
                if (boss.IsDead || Vec2.Distance(boss.Meet(centre), centre) > radius + boss.Definition.Radius) continue;
                struck.Add(boss.Id);
                if (damage > 0) HitBoss(player, boss, damage, critical, tags, cause);
            }
            if (damage > 0) HitProps(centre, radius, damage);
            return struck;
        }

        void Discord(Player player, SkillDefinition skill, int slot)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float share = player.Forked(skill, SkillForkRules.DeepDiscord) ? DeepDiscordShare : DiscordShare;
            int ticks = player.DurationFor(skill);
            foreach (int id in StrikeAround(player, player.Position, player.RadiusOf(skill), damage, critical, slot + 1, skill.Tags))
                _discords[id] = (ticks, share);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: player.Position));
        }

        void Lullaby(Player player, SkillDefinition skill)
        {
            float radius = player.RadiusOf(skill);
            int ticks = (int)MathF.Round(player.DurationFor(skill) * player.Bard.Boost);
            bool dream = player.Forked(skill, SkillForkRules.Dream);
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || enemy.Away || Vec2.Distance(enemy.Position, player.Position) > radius + enemy.Definition.Radius) continue;
                enemy.Afflictions.StunTicks = Math.Max(enemy.Afflictions.StunTicks, ticks);
                _lullabies[enemy.Id] = (ticks, dream);
            }
            foreach (var boss in _bosses)
                if (!boss.IsDead && Vec2.Distance(boss.Meet(player.Position), player.Position) <= radius + boss.Definition.Radius)
                    SlowBoss(boss, LullabyBossShare, ticks / (float)TicksPerSecond);
        }

        void Encore(Player player, SkillDefinition skill, int slot)
        {
            var bard = player.Bard;
            PruneSongs(player);
            if (bard.Songs.Count == 0 && bard.LastSongSlot >= 0 && bard.LastSongSlot < player.Skills.Count
                && SkillRuleNames.IsSong(player.Skills[bard.LastSongSlot].Rule))
                StartSong(player, player.Skills[bard.LastSongSlot], bard.LastSongSlot, bard.Boost);
            bard.EncoreTicks = player.DurationFor(skill);
            if (slot >= 0 && slot < player.Skills.Count) player.StartBuff(slot);
            if (player.Forked(skill, SkillForkRules.Ovation))
                foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill))) PriestHeal(player, ally, OvationShare * bard.Boost);
        }

        void Echo(Player player, SkillDefinition skill, int slot, Vec2 aim)
        {
            float damage = RollSkill(player, skill, out bool critical);
            float range = skill.Range;
            var spot = player.Position + (aim.IsFinite && aim.Length > 1f ? aim : player.Facing * Math.Min(4, range));
            var targets = Targets(player.Position).Where(t => t.Id != 0).ToList();
            var first = targets.Where(t => Vec2.Distance(t.Position, player.Position) <= range + t.Radius)
                .OrderBy(t => Vec2.Distance(t.Position, spot)).ThenBy(t => t.Id).FirstOrDefault();
            if (first.Id == 0) return;
            var hit = new HashSet<int>();
            var at = first;
            int jumps = player.CountOf(skill);
            bool ringing = player.Forked(skill, SkillForkRules.RingingEcho);
            float reach = player.RadiusOf(skill);
            for (int i = 0; ; i++)
            {
                hit.Add(at.Id);
                StrikeTarget(player, at.Id, damage, critical, skill.Tags, slot + 1);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: at.Position));
                if (i >= jumps) break;
                var from = at.Position;
                var next = Targets(from).Where(t => t.Id != 0 && !hit.Contains(t.Id) && Vec2.Distance(t.Position, from) <= reach + t.Radius)
                    .OrderBy(t => Vec2.Distance(t.Position, from)).ThenBy(t => t.Id).FirstOrDefault();
                if (next.Id == 0) break;
                at = next;
                if (!ringing) damage *= EchoFalloff;
            }
        }

        void Ballad(Player player, SkillDefinition skill, Vec2 aim)
        {
            int ticks = player.DurationFor(skill);
            string key = "ballad" + player.Id;
            var first = AllyNear(player, aim, skill.Range);
            Bless(first, key, BalladMods, ticks, player.Bard.Boost);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: -1, position: first.Position));
            if (!player.Forked(skill, SkillForkRules.TwoHeroes) || first == player) return;
            var spot = player.Position + (aim.IsFinite && aim.Length > 1f ? aim : player.Facing * Math.Min(4, skill.Range));
            var second = _players.Where(p => p != player && p != first && !p.IsDead && Vec2.Distance(p.Position, player.Position) <= skill.Range + PlayerRadius)
                .OrderBy(p => Vec2.Distance(p.Position, spot)).ThenBy(p => p.Id).FirstOrDefault();
            if (second != null) Bless(second, key, BalladMods, ticks, player.Bard.Boost);
        }

        void GrandChorus(Player player, SkillDefinition skill, int slot)
        {
            int ticks = player.DurationFor(skill);
            foreach (var ally in _players.Where(p => !p.IsDead))
            {
                Bless(ally, "chorus" + player.Id, ChorusMods, ticks, player.Bard.Boost);
                _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: slot, position: ally.Position));
            }
        }

        // 울림 (the lute's art): the allies in it strike harder a while.
        void Resound(Player player, WeaponArt art)
        {
            foreach (var ally in AlliesAround(player, player.Position, art.Radius)) Bless(ally, "resound" + player.Id, ResoundMods, Ticks(art.Time), 1);
        }

        // Forgets songs whose slot is off or holds something else now.
        static void PruneSongs(Player player)
        {
            var bard = player.Bard;
            bard.Songs.RemoveAll(s => s.Slot >= player.Skills.Count || player.Skills[s.Slot].Rule != s.Rule || !player.HasBuff(s.Slot));
            if (bard.LastSongSlot >= player.Skills.Count || (bard.LastSongSlot >= 0 && !SkillRuleNames.IsSong(player.Skills[bard.LastSongSlot].Rule)))
                bard.LastSongSlot = -1;
        }

        // Once a tick: the boost back to 1, the songs (their mana, the allies around), 앙코르, 진혼곡's beats, and the
        // discords and sleeps running out.
        void UpdateBard()
        {
            foreach (var player in _players)
            {
                var bard = player.Bard;
                bard.Boost = 1;
                if (bard.EncoreTicks > 0) bard.EncoreTicks--;
                if (player.IsDead) continue;
                if (bard.Songs.Count > 0) Sing(player);
                if (bard.RequiemTicks > 0)
                {
                    if (bard.RequiemClock++ % TicksPerSecond == 0 && bard.RequiemSkill != null) RequiemBeat(player, bard.RequiemSkill, bard.RequiemBoost);
                    bard.RequiemTicks--;
                }
            }
            if (_discords.Count > 0) CountDown(_discords);
            if (_dirges.Count > 0) CountDown(_dirges);
            if (_lullabies.Count > 0)
                foreach (int id in _lullabies.Keys.ToList())
                {
                    var sleep = _lullabies[id];
                    var enemy = FindEnemy(id);
                    if (--sleep.Ticks <= 0 || enemy == null || enemy.IsDead) _lullabies.Remove(id);
                    else _lullabies[id] = sleep;
                }
        }

        static void CountDown(Dictionary<int, (int Ticks, float Share)> marks)
        {
            foreach (int id in marks.Keys.ToList())
            {
                var mark = marks[id];
                if (--mark.Ticks <= 0) marks.Remove(id);
                else marks[id] = mark;
            }
        }

        void Sing(Player player)
        {
            PruneSongs(player);
            var bard = player.Bard;
            bool second = Tick % TicksPerSecond == 0;
            bool clear = Tick % Ticks(ClearSongSeconds) == 0;
            foreach (var song in bard.Songs.ToList())
            {
                var skill = player.Skills[song.Slot];
                player.Mana -= SongDrain / TicksPerSecond;
                if (player.Mana <= 0)
                {
                    player.Mana = 0;
                    player.EndBuff(song.Slot);
                    bard.Songs.Remove(song);
                    continue;
                }
                float boost = song.Boost * (bard.EncoreTicks > 0 ? EncoreShare : 1);
                var modifiers = SongModifiers(player, skill);
                string key = "song" + player.Id + ":" + skill.Rule;
                int first = modifiers.Count > 0 ? (int)MathF.Round(modifiers[0].Value * boost) : 0;
                foreach (var ally in AlliesAround(player, player.Position, player.RadiusOf(skill)))
                {
                    var grace = ally.Graces.FirstOrDefault(g => g.Key == key);
                    if (grace != null && grace.Modifiers.Count == modifiers.Count && grace.Modifiers[0].Value == first) grace.TicksLeft = Ticks(SongRefreshSeconds);
                    else Bless(ally, key, modifiers, Ticks(SongRefreshSeconds), boost);
                    if (skill.Rule != SkillRuleNames.CalmSong) continue;
                    if (second) PriestHeal(player, ally, CalmHealShare * boost);
                    if (clear && player.Forked(skill, SkillForkRules.ClearSong)) Cleanse(ally.Afflictions);
                }
            }
        }

        static IReadOnlyList<Modifier> SongModifiers(Player player, SkillDefinition skill) => skill.Rule switch
        {
            SkillRuleNames.WarSong => player.Forked(skill, SkillForkRules.Fervor) ? FervorSongMods : WarSongMods,
            SkillRuleNames.GuardSong => player.Forked(skill, SkillForkRules.LifeTune) ? LifeTuneMods : GuardSongMods,
            SkillRuleNames.GaleSong => player.Forked(skill, SkillForkRules.WindStep) ? WindStepMods : GaleSongMods,
            _ => CalmSongMods,
        };

        void RequiemBeat(Player player, SkillDefinition skill, float boost)
        {
            float damage = RollSkill(player, skill, out bool critical) * boost;
            float radius = player.RadiusOf(skill);
            foreach (int id in StrikeAround(player, player.Position, radius, damage, critical, ClassRules.UltimateSlot + 1, skill.Tags))
                _dirges[id] = (Ticks(RequiemArmorSeconds), RequiemArmorShare);
            foreach (var ally in AlliesAround(player, player.Position, radius)) PriestHeal(player, ally, RequiemHealShare * boost);
            _events.Add(new SimEvent(SimEventType.Burst, player.Id, amount: ClassRules.UltimateSlot, position: player.Position));
        }

        void ClearBard(Player player)
        {
            var bard = player.Bard;
            foreach (var song in bard.Songs)
                if (song.Slot < player.Skills.Count) player.EndBuff(song.Slot);
            bard.Clear();
        }
    }
}
