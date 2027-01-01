using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- The old demon king (EB5, Docs/EndgameBosses.md 2.5): what a fighter did a moment ago comes back at them. Each of
    // these is a shape any boss may use:
    //  - shade (AttackShape.Shade, N14): every fighter's own shadow gets up, walks ShadeLag behind them for spread seconds
    //    and swings where they swung. Its swing spares its owner while others fight beside them; alone, it is half;
    //  - lou (AttackShape.Lou, N15): for its wind-up the boss is the child it was. Struck then, it is not hurt but healed;
    //  - steps (AttackShape.Steps): the last StepsSeconds each fighter walked, walked again by a shadow, burning;
    //  - crown (AttackShape.Crown): a mark over each fighter and its mirror across the arena's middle, count times;
    //  - dawn (AttackShape.Dawn): the whole arena, all but the light of one lantern; count nights of it, the lantern
    //    carried elsewhere after each.
    // Its hall falls to a corridor and comes back as a broken mirror (ArenaForm.Dream, BreakDream). ----
    public sealed partial class World
    {
        // How far behind its owner a shadow walks, how long before its swing lands it is marked, and the least between two.
        public const float ShadeLag = 1.5f;
        const float ShadeTell = 0.9f, ShadePace = 1.6f;
        // Alone, one's own shadow hurts this much of the blow; an archer's or a mage's shadow throws a line this long.
        public const float LoneShade = 0.5f;
        const float ShadeReach = 7, ShadeLine = 1.1f;
        // The walk that comes back: how much of it, how far apart its burning steps, the most of them, and between two.
        public const float StepsSeconds = 10;
        const float StepsApart = 1.7f, StepsGap = 0.3f;
        public const int MostSteps = 10;
        // The child shows this long after the wind-up begins (before, it only flickers), and what one showing may heal.
        // How long before it lands a crown stops following, in seconds.
        public const float CrownLock = 0.8f;
        // How far off the lantern is lit, in tiles.
        public const float LanternLeast = 4.5f, LanternMost = 6.2f;
        // How far off the last one the next night's is lit: a run with little to spare (Docs/BossRework.md 4.1).
        public const float NextLanternLeast = 4.4f, NextLanternMost = 5.0f;
        // The night of the dawn comes down so many times over, so far apart: longer than a roll's unhurt moment (EB5).
        public const int NightWaves = 3;
        public const float NightGap = 0.25f;
        public const float LouFlicker = 0.6f, LouHeals = 0.02f / KingHealthGrown;
        public const int CueLou = 12;
        // Between two samples of a fighter's walk.
        const int WalkEvery = 3;
        // How long the hall trembles before it falls, and the corridor's half width that stays.
        public const float DreamShake = 1.4f;
        public const int DreamCorridor = 6, DreamHalf = 13;
        public const float DreamHoleIn = 4.2f, DreamHoleOut = 5.8f, DreamBridge = 20;

        sealed class ShadeWalk
        {
            public int Boss, Prop, Player;
            // Null for one that follows its owner; else the walk it goes over again.
            public List<(long Tick, Vec2 At)> Path;
            public long From, Until, NextSwing;
        }

        readonly Dictionary<int, List<(long Tick, Vec2 At)>> _walks = new Dictionary<int, List<(long Tick, Vec2 At)>>();
        readonly List<(int Player, long Tick, Vec2 At, Vec2 Facing, bool Shoots)> _swings = new List<(int, long, Vec2, Vec2, bool)>();
        readonly List<ShadeWalk> _shades = new List<ShadeWalk>();

        static bool Haunts(Boss boss) => boss.Definition.Attacks.Any(a => a.Shape == AttackShape.Shade || a.Shape == AttackShape.Steps);

        // Each tick of the fight: the walks kept, the shadows moved, the next crown laid, the hall falling.
        void WorkOldKing(Boss boss, List<Player> fighters)
        {
            if (Haunts(boss)) KeepWalks(fighters);
            if (_shades.Count > 0) WalkShades(boss, fighters);
            if (boss.CrownsLeft > 0 && Tick >= boss.CrownTick)
            {
                boss.CrownsLeft--;
                boss.CrownTick = Tick + Ticks(boss.CrownAttack.Spread);
                LayCrown(boss, boss.CrownAttack, fighters, boss.CrownTick, Cause(boss, boss.CrownAttack));
            }
            // The night fallen, the child has run on with her lantern: the next is seen only now.
            if (boss.NightsLeft > 0 && Tick >= boss.NightTick)
            {
                boss.NightsLeft--;
                var last = boss.NightLight;
                if (fighters.Count > 0) LayNight(boss, boss.NightAttack, LanternFor(boss, last, NextLanternLeast, NextLanternMost), Tick + Ticks(boss.NightAttack.Spread), Cause(boss, boss.NightAttack));
                boss.NightBefore = last;
            }
            BreakDream(boss);
        }

        // Set back, felled, or roaring into a new phase: nothing of it goes on.
        void SettleOldKing(Boss boss)
        {
            boss.CrownsLeft = 0;
            boss.NightsLeft = 0;
            boss.LouHealed = 0;
            foreach (var shade in _shades.Where(s => s.Boss == boss.Id)) _props.RemoveAll(p => p.Id == shade.Prop);
            _shades.RemoveAll(s => s.Boss == boss.Id);
        }

        // ---- What a fighter did ----

        void KeepWalks(List<Player> fighters)
        {
            if (Tick % WalkEvery != 0) return;
            foreach (var player in fighters)
            {
                if (!_walks.TryGetValue(player.Id, out var walk)) _walks[player.Id] = walk = new List<(long, Vec2)>();
                walk.Add((Tick, player.Position));
                walk.RemoveAll(w => w.Tick < Tick - Ticks(StepsSeconds + ShadeLag));
            }
        }

        static Vec2 WalkAt(List<(long Tick, Vec2 At)> walk, long tick)
        {
            for (int i = walk.Count - 1; i >= 0; i--)
            {
                if (walk[i].Tick > tick) continue;
                if (i == walk.Count - 1) return walk[i].At;
                float along = (tick - walk[i].Tick) / (float)(walk[i + 1].Tick - walk[i].Tick);
                return walk[i].At + (walk[i + 1].At - walk[i].At) * along;
            }
            return walk[0].At;
        }

        // A swing or a shot (World.Attack), kept while the player's shadow is up to do it again.
        void NoteSwing(Player player, bool shoots)
        {
            if (_shades.Any(s => s.Player == player.Id && s.Path == null)) _swings.Add((player.Id, Tick, player.Position, player.Facing, shoots));
        }

        // ---- Shadows ----

        void RaiseShades(Boss boss, BossAttack attack, List<Player> fighters)
        {
            foreach (var old in _shades.Where(s => s.Boss == boss.Id && s.Path == null).ToList()) DropShade(old);
            foreach (var player in fighters)
                if (_walks.TryGetValue(player.Id, out var walk) && walk.Count > 0)
                    AddShade(boss, player, WalkAt(walk, Tick - Ticks(ShadeLag)), Tick, Tick + Ticks(attack.Spread), null);
        }

        void AddShade(Boss boss, Player player, Vec2 at, long from, long until, List<(long Tick, Vec2 At)> path)
        {
            // Which fighter's it is: its place among the players by id (PropState.Mark), for the screen to draw them.
            int order = _players.Count(p => p.Id <= player.Id);
            var prop = new BossProp(_nextId++, boss.Id, PropKind.Shade, at, PropRadius(PropKind.Shade), 0) { Order = order };
            _props.Add(prop);
            _shades.Add(new ShadeWalk { Boss = boss.Id, Prop = prop.Id, Player = player.Id, Path = path, From = from, Until = until, NextSwing = from });
        }

        void DropShade(ShadeWalk shade)
        {
            _props.RemoveAll(p => p.Id == shade.Prop);
            _shades.Remove(shade);
        }

        void WalkShades(Boss boss, List<Player> fighters)
        {
            foreach (var shade in _shades.Where(s => s.Boss == boss.Id).ToList())
            {
                var prop = _props.FirstOrDefault(p => p.Id == shade.Prop);
                var owner = FindPlayer(shade.Player);
                if (prop == null || Tick >= shade.Until || shade.Path == null && (owner == null || owner.IsDead || !fighters.Contains(owner)))
                {
                    DropShade(shade);
                    continue;
                }
                prop.Position = shade.Path != null ? WalkAt(shade.Path, Tick) : WalkAt(_walks[shade.Player], Tick - Ticks(ShadeLag));
            }
            for (int i = _swings.Count - 1; i >= 0; i--)
            {
                var swing = _swings[i];
                if (Tick < swing.Tick + Ticks(ShadeLag - ShadeTell)) continue;
                _swings.RemoveAt(i);
                var shade = _shades.FirstOrDefault(s => s.Boss == boss.Id && s.Player == swing.Player && s.Path == null);
                if (shade == null || Tick < shade.NextSwing || swing.Tick + Ticks(ShadeLag) >= shade.Until) continue;
                shade.NextSwing = Tick + Ticks(ShadePace);
                SwingShade(boss, swing.Player, swing.At, swing.Facing, swing.Shoots, fighters.Count > 1, swing.Tick + Ticks(ShadeLag));
            }
        }

        void SwingShade(Boss boss, int owner, Vec2 at, Vec2 facing, bool shoots, bool company, long resolve)
        {
            var attack = boss.Definition.Attacks.FirstOrDefault(a => a.Shape == AttackShape.Shade)?.ForPhase(boss.Phase);
            if (attack == null) return;
            int damage = company ? attack.Damage : Math.Max(1, (int)MathF.Round(attack.Damage * LoneShade));
            var swing = shoots
                ? AddHazard(boss, Cause(boss, attack), HazardShape.Line, at, facing, ShadeReach, ShadeLine, damage, resolve)
                : AddHazard(boss, Cause(boss, attack), HazardShape.Cone, at, facing, attack.Length, attack.Angle, damage, resolve);
            // Beside others one's own shadow never cuts oneself: it is they who must mind it.
            if (company) swing.Sparing = owner;
        }

        // ---- The walk that comes back ----

        void LaySteps(Boss boss, BossAttack attack, List<Player> fighters, long resolve, int cause)
        {
            int each = Math.Max(3, Math.Min(attack.Count, MostSteps / Math.Max(1, fighters.Count)));
            foreach (var player in fighters)
            {
                if (!_walks.TryGetValue(player.Id, out var walk) || walk.Count == 0) continue;
                // From where they stand now back along their walk, then the other way round: it ends at their feet.
                var spots = new List<Vec2> { player.Position };
                for (int i = walk.Count - 1; i >= 0 && spots.Count < each && walk[i].Tick >= Tick - Ticks(StepsSeconds); i--)
                    if (Vec2.Distance(walk[i].At, spots[^1]) >= StepsApart) spots.Add(walk[i].At);
                spots.Reverse();
                var path = new List<(long, Vec2)>();
                for (int i = 0; i < spots.Count; i++)
                {
                    long lands = resolve + Ticks(i * StepsGap);
                    var step = AddHazard(boss, cause, HazardShape.Circle, spots[i], boss.Facing, attack.Radius, 0, attack.Damage, lands);
                    step.Order = i + 1;
                    path.Add((lands, spots[i]));
                }
                AddShade(boss, player, spots[0], Tick, resolve + Ticks((spots.Count - 1) * StepsGap + 0.5f), path);
            }
        }

        // ---- The mirror crown ----

        void LayCrown(Boss boss, BossAttack attack, List<Player> fighters, long resolve, int cause)
        {
            foreach (var player in fighters)
            {
                // They burn a moment (NightGap): a roll on the spot does not do, one is to be out. Many together: once each,
                // so the marks still fit a snapshot.
                int group = 0;
                for (int i = 0; i < (fighters.Count > 2 ? 1 : 2); i++)
                    foreach (bool across in new[] { false, true })
                    {
                        long lands = resolve + Ticks(i * NightGap);
                        var crown = AddHazard(boss, cause, HazardShape.Circle, across ? Across(boss, player.Position) : player.Position, boss.Facing, attack.Radius, 0, attack.Damage, lands);
                        if (group == 0) group = crown.Id;
                        crown.Follows = player.Id;
                        crown.LockTick = resolve - Ticks(CrownLock);
                        crown.Mirrored = across;
                        // At the very middle the two lie on each other: one blow.
                        crown.Group = group;
                        crown.Once = true;
                    }
            }
        }

        static Vec2 Across(Boss boss, Vec2 at) => boss.Home * 2 - at;

        // ---- The dawn ----

        void LayDawn(Boss boss, BossAttack attack, Player target, long resolve, int cause)
        {
            boss.NightAttack = attack;
            boss.NightsLeft = Math.Max(1, attack.Count) - 1;
            boss.NightStruck.Clear();
            boss.NightBefore = null;
            LayNight(boss, attack, LanternFor(boss, target.Position, LanternLeast, LanternMost), resolve, cause);
        }

        void LayNight(Boss boss, BossAttack attack, Vec2 light, long resolve, int cause)
        {
            // It reaches past the way in, to wherever one may stand and still be in the fight. The night stays: a roll carries no one through it, only the light does. One night takes one but once.
            int group = 0;
            float lit = LightOf(boss, attack);
            var waves = new List<Hazard>();
            int many = NightWavesOf(boss);
            for (int i = 0; i < many; i++)
            {
                var night = AddHazard(boss, cause, HazardShape.Circle, boss.Home, boss.Facing, boss.ArenaRadius * 2 + ArenaMargin, 0, attack.Damage, resolve + Ticks(i * NightGap));
                if (i == 0) group = night.Id;
                night.Group = group;
                night.Once = true;
                night.Night = true;
                night.LightAt = light;
                night.LightRadius = lit;
                waves.Add(night);
            }
            LayShadeInLight(boss, attack, light, lit, resolve, cause, waves);
            CountNight(boss, attack, waves);
            var lantern = AddHazard(boss, cause, HazardShape.Circle, light, boss.Facing, lit, 0, 0, resolve + Ticks((many - 1) * NightGap));
            lantern.Safe = true;
            lantern.Group = lantern.Id;
            boss.NightLight = light;
            // A tick past the last wave, when this lantern is out.
            boss.NightTick = lantern.ResolveTick + 1;
        }

        // Where the child holds up her lantern: a run away from the one the dawn is called on (or from her last), on open ground and off the
        // very edge of the hall.
        Vec2 LanternFor(Boss boss, Vec2 from, float least, float most)
        {
            var roll = new GameRandom(_forageSeed + (ulong)Tick, stream: 9000 + (ulong)boss.Id);
            float turn = roll.NextFloat() * 2 * MathF.PI;
            float far = least + (most - least) * roll.NextFloat();
            // Where one can run straight to, and off the way that is about to burn; then only the first; then anywhere.
            for (int i = 0; i < 72; i++)
            {
                var at = from + Vec2.FromAngle(turn + i * 5 * MathF.PI / 12) * (i % 24 < 12 ? far : least);
                if (i < 48 && !StraightTo(from, at) || i < 24 && OnBurningWalk(boss, at)) continue;
                // Never where her light has been this dawn: no one spot is lit twice.
                if (boss.NightBefore is Vec2 before && Vec2.Distance(at, before) < boss.NightAttack.Radius * 2) continue;
                var off = at - boss.Home;
                if (Math.Max(Math.Abs(off.X), Math.Abs(off.Y)) > DreamHalf - 1.5f || Vec2.Distance(at, boss.Position) < boss.Definition.Radius + 1.2f) continue;
                if (Stands(at) && !Collision.Overlaps(Map, at, PlayerRadius + 0.2f)) return at;
            }
            return DreamGround(from, 1);
        }

        // ---- The child ----

        // The old king as the child, for its attack's wind-up past the first flicker: not to be struck.
        public bool LouShown(Boss boss) => boss.State == BossState.Telegraph && boss.Attack?.Shape == AttackShape.Lou && Tick - boss.WindUpTick >= Ticks(LouFlicker);

        // A blow that would hurt the child: it does not, and what was meant for it goes to the king (at most LouHeals of its
        // health a showing). A burn from before does nothing either way.
        bool Soothes(Boss boss, int amount, SkillTag tags, bool critical)
        {
            if (!LouShown(boss)) return false;
            if (tags == SkillTag.None && !critical) return true;
            int most = (int)(boss.MaxHealth * LouHeals) - boss.LouHealed;
            int healed = (int)Math.Min(Math.Min(amount, most), boss.MaxHealth - boss.Health);
            if (healed <= 0) return true;
            boss.LouHealed += healed;
            boss.Health += healed;
            _events.Add(new SimEvent(SimEventType.Cue, boss.Id, amount: CueLou, position: boss.Position));
            return true;
        }

        // ---- The hall that falls (ArenaForm.Dream) ----

        public static bool InDream(Boss boss) => boss.Arena.Form == ArenaForm.Dream;

        // An arena part of whose floor is void: isles, or the hall once it has fallen. What walks there goes by the ground.
        public static bool GroundGone(Boss boss) => OnIsles(boss) || InDream(boss) && boss.Phase >= 2;

        // Its second phase drops both sides of the hall and leaves the corridor; its third lays the sides back as a mirror
        // and breaks a ring out of the middle. Marked first (no hurt in the marks themselves), then gone; whoever stands
        // where it goes comes to at the edge, a little hurt.
        void BreakDream(Boss boss)
        {
            if (!InDream(boss) || boss.Phase < 2 || LairOf(boss) is not DungeonInstance lair) return;
            var flag = lair.Has(DungeonFlags.LairPhase2) ? DungeonFlags.LairPhase3 : DungeonFlags.LairPhase2;
            if (lair.Has(flag) || flag == DungeonFlags.LairPhase3 && boss.Phase < 3) return;
            if (boss.IsleFalls < 0)
            {
                boss.IsleFalls = Tick + Ticks(DreamShake);
                if (flag == DungeonFlags.LairPhase2)
                {
                    float width = DreamHalf - DreamCorridor;
                    for (int side = -1; side <= 1; side += 2)
                        AddHazard(boss, 0, HazardShape.Line, boss.Home + new Vec2(side * (DreamCorridor + 0.5f + width / 2), -DreamHalf - 0.5f), new Vec2(0, 1), DreamHalf * 2 + 1, width, 0, boss.IsleFalls);
                }
                else AddHazard(boss, 0, HazardShape.Ring, boss.Home, boss.Facing, DreamHoleOut, DreamHoleIn, 0, boss.IsleFalls);
                return;
            }
            if (Tick < boss.IsleFalls) return;
            boss.IsleFalls = -1;
            Progress(lair, flag);
            _events.Add(new SimEvent(SimEventType.Impact, boss.Id, amount: 10, position: boss.Home));
            if (!Stands(boss.Position) || Collision.Overlaps(Map, boss.Position, boss.Definition.Radius)) boss.Position = DreamGround(boss.Position, 2);
            foreach (var player in _players)
            {
                if (player.IsDead || player.Held || !boss.Arena.Holds(player.Position, 0) || Stands(player.Position)) continue;
                var at = player.Position;
                player.Position = DreamGround(at, 1);
                player.Corrections++;
                _events.Add(new SimEvent(SimEventType.MonsterFx, player.Id, TileMap.Cell(at.Y) * Map.Width + TileMap.Cell(at.X), MonsterFxFall, position: player.Position));
                HurtPlayer(player, 0, Math.Max(1, player.Stats.MaxHealth * FallShare), armor: false, dodge: false, kind: "추락");
            }
        }

        // Whether a circle touches rock, a pillar or a wall; the void is none of these.
        bool OnStone(Vec2 at, float radius)
        {
            for (int y = TileMap.Cell(at.Y - radius); y <= TileMap.Cell(at.Y + radius); y++)
                for (int x = TileMap.Cell(at.X - radius); x <= TileMap.Cell(at.X + radius); x++)
                {
                    if (!Map.InBounds(x, y) || !Map.IsSolid(x, y) || Map[x, y] == TileType.BrokenPlate) continue;
                    var near = new Vec2(Math.Max(x, Math.Min(at.X, x + 1)), Math.Max(y, Math.Min(at.Y, y + 1)));
                    if (Vec2.Distance(near, at) < radius) return true;
                }
            return false;
        }

        // The nearest tile with room open tiles round it each way.
        Vec2 DreamGround(Vec2 near, int room)
        {
            int cx = TileMap.Cell(near.X), cy = TileMap.Cell(near.Y);
            Vec2? best = null;
            for (int dy = -DreamHalf; dy <= DreamHalf; dy++)
                for (int dx = -DreamHalf; dx <= DreamHalf; dx++)
                {
                    var at = TileMap.Center(cx + dx, cy + dy);
                    if (best is Vec2 b && Vec2.Distance(b, near) <= Vec2.Distance(at, near)) continue;
                    bool open = true;
                    for (int oy = -room; oy <= room && open; oy++)
                        for (int ox = -room; ox <= room && open; ox++) open = Stands(TileMap.Center(cx + dx + ox, cy + dy + oy));
                    if (open) best = at;
                }
            return best ?? near;
        }
    }
}
