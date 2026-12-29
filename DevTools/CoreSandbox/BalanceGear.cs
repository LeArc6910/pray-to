using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // A stage of the game: the level, the gear tier found there, how good its rolls are and how far an anvil took it.
    sealed class BalanceStage
    {
        public string Name;
        public int Level, Tier, Upgrade, Affixes;
        public Rarity Rarity;

        public static readonly BalanceStage[] All =
        {
            new BalanceStage { Name = "초반", Level = 10, Tier = 2, Rarity = Rarity.Uncommon, Affixes = 1, Upgrade = 0 },
            new BalanceStage { Name = "중반", Level = 25, Tier = 3, Rarity = Rarity.Rare, Affixes = 3, Upgrade = 1 },
            new BalanceStage { Name = "후반", Level = 45, Tier = 5, Rarity = Rarity.Epic, Affixes = 5, Upgrade = 3 },
            new BalanceStage { Name = "최종", Level = 60, Tier = 7, Rarity = Rarity.Epic, Affixes = 6, Upgrade = 5 },
        };
    }

    // One worn piece before it is made: the base, the affixes and the runes. Rolls are in the middle of their range.
    sealed class BalancePiece
    {
        public ItemBase Base;
        public List<Affix> Affixes = new List<Affix>();
        public List<RuneDefinition> Runes = new List<RuneDefinition>();

        public BalancePiece Copy() => new BalancePiece { Base = Base, Affixes = new List<Affix>(Affixes), Runes = new List<RuneDefinition>(Runes) };

        public Item Make(LootData loot, BalanceStage stage)
        {
            Modifier Middle(ModifierRange r) => new Modifier(r.Stat, r.Kind, (r.Min + r.Max) / 2, r.Tags);
            // A drop's affixes go by the level of what dropped it, up to the stage's own.
            int level = Math.Max(Base.Level, stage.Level);
            var affixes = Affixes.Select(a => a.Tiers.Where(t => t.Level <= level && t.Weight > 0).OrderByDescending(t => t.Level).First())
                .Select(t => new ItemAffix(t, Middle(t.Modifier))).ToList();
            var item = new Item(Base, level, Base.IsLegendary ? Rarity.Legendary : stage.Rarity, Base.Implicits.Select(Middle).ToList(), affixes, Base.MaxSockets)
            {
                Upgrade = stage.Upgrade,
            };
            for (int i = 0; i < Runes.Count && i < item.Sockets.Count; i++) item.TryInsertRune(i, Runes[i], loot.Runewords);
            return item;
        }
    }

    static class BalanceGear
    {
        static readonly string[] Pieces = { "helmet", "armor", "boots", "ring", "amulet" };

        public static readonly string[] Weapons = { "sword", "dagger", "gauntlet", "greatsword", "bow", "crossbow", "gun", "cannon", "staff", "lute", "wand", "orb" };

        public static SkillTag BranchOf(string weapon) => weapon switch
        {
            "bow" or "crossbow" or "gun" or "cannon" => SkillTag.Ranged,
            "staff" or "lute" or "wand" or "orb" => SkillTag.Magic,
            _ => SkillTag.Melee,
        };

        static int PerKind(BalanceStage stage) => new LootConfig().RuleFor(stage.Rarity).MaxPerKind;

        static bool Allowed(BalancePiece piece, Affix affix, BalanceStage stage, int without = -1) =>
            affix.AllowedOn(piece.Base.Slot) && !piece.Affixes.Where((_, i) => i != without).Contains(affix)
            && piece.Affixes.Where((_, i) => i != without).Count(a => a.Kind == affix.Kind) < PerKind(stage)
            && affix.Tiers.Any(t => t.Level <= Math.Max(piece.Base.Level, stage.Level) && t.Weight > 0);

        static readonly string[] Liked = { "cruel", "swift", "precise", "ruinous", "sharp", "warrior", "hunter", "sage", "blazing", "vital", "sturdy" };

        // The tier's plain set with the affixes most players would look for, no runes.
        public static List<BalancePiece> Plain(LootData loot, BalanceStage stage, string weapon)
        {
            string tier = DamageBands.TierNames[stage.Tier - 1];
            return new[] { weapon }.Concat(Pieces).Select(p => loot.FindBase($"{tier}_{p}")).Where(b => b != null)
                .Select(b => Filled(loot, stage, new BalancePiece { Base = b })).ToList();
        }

        public static List<Affix> Fill(LootData loot, BalanceStage stage, ItemBase itemBase) => Filled(loot, stage, new BalancePiece { Base = itemBase }).Affixes;

        static BalancePiece Filled(LootData loot, BalanceStage stage, BalancePiece piece)
        {
            piece.Affixes.Clear();
            if (piece.Base.IsLegendary) return piece;
            foreach (var affix in Liked.Select(id => loot.Affixes.FirstOrDefault(a => a.Id == id)).Concat(loot.Affixes).Where(a => a != null))
            {
                if (piece.Affixes.Count < stage.Affixes && Allowed(piece, affix, stage)) piece.Affixes.Add(affix);
            }
            return piece;
        }

        public static List<Item> Make(LootData loot, BalanceStage stage, IEnumerable<BalancePiece> pieces) => pieces.Select(p => p.Make(loot, stage)).ToList();

        static bool Offence(Affix affix) => affix.Tiers[0].Modifier.Stat switch
        {
            StatType.MaxHealth or StatType.Armor or StatType.HealthRegen or StatType.MoveSpeed or StatType.ItemRarity or StatType.MiningSpeed => false,
            _ => true,
        };

        // Goes over every affix and socket once and keeps what deals the most, by fighting with it.
        public static List<BalancePiece> Tune(LootData loot, BalanceStage stage, List<BalancePiece> pieces, Func<List<BalancePiece>, double> score, SkillTag useful)
        {
            // Growth of a branch or an element the player has nothing of is passed over without a fight.
            bool Helps(ModifierRange m) => m.Kind == ModifierKind.Flat || m.Tags == SkillTag.None || (m.Tags & useful) != 0;
            pieces = pieces.Select(p => p.Copy()).ToList();
            double best = score(pieces);
            for (int at = 0; at < pieces.Count; at++)
            {
                for (int i = 0; i < pieces[at].Affixes.Count; i++)
                {
                    foreach (var affix in loot.Affixes.Where(a => Offence(a) && Helps(a.Tiers[0].Modifier)))
                    {
                        if (!Allowed(pieces[at], affix, stage, i)) continue;
                        var before = pieces[at];
                        var next = before.Copy();
                        next.Affixes[i] = affix;
                        pieces[at] = next;
                        double got = score(pieces);
                        if (got > best * 1.002) best = got;
                        else pieces[at] = before;
                    }
                }
                if (pieces[at].Base.MaxSockets == 0) continue;
                int sockets = pieces[at].Base.MaxSockets;
                var fills = loot.Runes.Where(r => r.Level <= stage.Level).Select(r => Enumerable.Repeat(r, sockets).ToList()).ToList();
                foreach (var word in loot.Runewords.Where(w => w.Slots.Contains(pieces[at].Base.Slot) && w.Runes.Count == sockets && w.Runes.All(r => r.Level <= stage.Level)))
                    fills.Add(word.Runes.ToList());
                foreach (var fill in fills)
                {
                    var before = pieces[at];
                    var next = before.Copy();
                    next.Runes = fill;
                    pieces[at] = next;
                    double got = score(pieces);
                    if (got > best * 1.002) best = got;
                    else pieces[at] = before;
                }
                // Mixed fills: one socket changed at a time.
                for (int s = 0; s < pieces[at].Runes.Count; s++)
                {
                    foreach (var rune in loot.Runes.Where(r => r.Level <= stage.Level))
                    {
                        var before = pieces[at];
                        var next = before.Copy();
                        next.Runes[s] = rune;
                        pieces[at] = next;
                        double got = score(pieces);
                        if (got > best * 1.002) best = got;
                        else pieces[at] = before;
                    }
                }
            }
            return pieces;
        }

        // Swaps in every other base the stage can wear (legendaries, sets, the elites' own) wherever it deals more.
        public static List<BalancePiece> Upgrade(LootData loot, BalanceStage stage, List<BalancePiece> pieces, Func<List<BalancePiece>, double> score, SkillTag branch)
        {
            pieces = pieces.Select(p => p.Copy()).ToList();
            double best = score(pieces);
            for (int round = 0; round < 2; round++)
            {
                for (int at = 0; at < pieces.Count; at++)
                {
                    var slot = pieces[at].Base.Slot;
                    foreach (var other in loot.Bases.Where(b => b.Slot == slot && !b.IsHidden && !b.IsPickaxe && b != pieces[at].Base
                        && Math.Max(b.Level, b.RequiredLevel) <= stage.Level
                        && (b.IsLegendary || b.Set != null || b.Level >= pieces[at].Base.Level)
                        && (slot != ItemSlot.Weapon || b.Kind.Branch == branch)))
                    {
                        var before = pieces[at];
                        var next = new BalancePiece { Base = other, Runes = before.Runes.Take(other.MaxSockets).ToList() };
                        if (!other.IsLegendary) next.Affixes = before.Affixes.Count > 0 ? new List<Affix>(before.Affixes) : Filled(loot, stage, new BalancePiece { Base = other }).Affixes;
                        while (next.Runes.Count < other.MaxSockets && before.Runes.Count > 0) next.Runes.Add(before.Runes[0]);
                        pieces[at] = next;
                        double got = score(pieces);
                        if (got > best * 1.002) best = got;
                        else pieces[at] = before;
                    }
                }
            }
            return pieces;
        }
    }
}
