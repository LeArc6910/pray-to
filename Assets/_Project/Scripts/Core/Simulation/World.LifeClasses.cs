using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The life classes' rules (Docs/ClassW0.md W0d, LifeClassSheet): two chosen apart from the combat classes, any time;
    // one taken into an empty slot is free, giving one up for another costs LifeClassRules.ChangeCoins. Each grows from
    // its actions (LifeAction), its experience kept by id even while it is not chosen. W0 hooks: cooking at a furnace
    // (cook), a consumable made elsewhere (brew), a crop reaped by hand (herb), anvil work (anvil), a dungeon cleared
    // (dungeon). Dolls, machines and new ground come with their classes (W1).
    public sealed partial class World
    {
        // Sets the player's life classes (none, one or two, no class twice). False when it cannot: dead, too many, an
        // unknown or repeated class, or the coins short for one given up.
        public bool ChooseLifeClasses(int playerId, IReadOnlyList<LifeClassDefinition> classes)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || classes == null || classes.Count > LifeClassRules.Slots) return false;
            if (classes.Any(c => c == null) || classes.Distinct().Count() != classes.Count) return false;
            bool givesUp = player.LifeClasses.Any(c => !classes.Contains(c));
            if (givesUp)
            {
                var coin = CoinMaterial;
                if (coin != null)
                {
                    if (player.Inventory.CountOf(coin) < LifeClassRules.ChangeCoins) return false;
                    player.Inventory.TakeMaterial(coin, LifeClassRules.ChangeCoins);
                    player.InventoryVersion++;
                }
            }
            player.LifeClasses.Clear();
            player.LifeClasses.AddRange(classes);
            player.LifeVersion++;
            return true;
        }

        // An action of everyday life done by the player (LifeClassRules.Actions): each chosen life class that grows from
        // it gains its worth, times count; a LifeClassLevel event when one reaches a new level (Amount: the class's sheet
        // index × 16 + the level).
        internal void LifeAction(Player player, string action, int count = 1)
        {
            if (player == null || count <= 0) return;
            foreach (var chosen in player.LifeClasses)
            {
                if (!chosen.Actions.Contains(action)) continue;
                int before = LifeClassRules.LevelOf(player.LifeClassExperienceOf(chosen));
                int most = LifeClassRules.TotalFor(LifeClassRules.MaxLevel);
                player.LifeClassExperience[chosen.Id] = Math.Min(most, player.LifeClassExperienceOf(chosen) + LifeClassRules.WorthOf(action) * count);
                player.LifeVersion++;
                int after = LifeClassRules.LevelOf(player.LifeClassExperienceOf(chosen));
                if (after > before) _events.Add(new SimEvent(SimEventType.LifeClassLevel, player.Id, amount: chosen.Index * 16 + after, position: player.Position));
            }
        }

        // Puts back what a character save remembered: the classes chosen (unknown ids dropped, two at most) and each
        // class's experience.
        public static void RestoreLifeClasses(Player player, LifeClassData sheet, IEnumerable<string> chosen, IEnumerable<(string Id, int Experience)> experience)
        {
            player.LifeClasses.Clear();
            player.LifeClassExperience.Clear();
            if (sheet == null) return;
            foreach (string id in chosen ?? Enumerable.Empty<string>())
            {
                var found = sheet.Find(id);
                if (found != null && !player.LifeClasses.Contains(found) && player.LifeClasses.Count < LifeClassRules.Slots) player.LifeClasses.Add(found);
            }
            foreach (var (id, amount) in experience ?? Enumerable.Empty<(string, int)>())
            {
                if (sheet.Find(id) != null) player.LifeClassExperience[id] = Math.Clamp(amount, 0, LifeClassRules.TotalFor(LifeClassRules.MaxLevel));
            }
            player.LifeVersion++;
        }
    }
}
