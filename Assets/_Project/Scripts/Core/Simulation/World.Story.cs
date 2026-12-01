using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The story and its places (Docs/Story.md, 2026-11-10). Each player goes through story.csv a step at a time: they
    // talk to the step's giver, who says its lines; a step with nothing more to do is done then, and one with a goal
    // is done when its place is reached or its boss has fallen, or, for things to bring, when the player talks to the
    // giver again holding them. Each place's waypoint opens for a player who comes within WaypointReach of it, and
    // from beside any open waypoint they go to any other open one.
    public sealed partial class World
    {
        // How near a person a player talks to them, and how near a waypoint it opens and can be used.
        public const float TalkReach = 1.8f;
        // The host lets a talk through a little further (2026-11-11): the person may have walked on a step since the
        // player's screen showed them in reach.
        public const float TalkSlack = 1.2f;
        public const float WaypointReach = 1.6f;
        // A Story event's Amount for a step taken (talked to its giver, its goal still to do), and Waypoint's for one
        // newly open and for one gone to.
        public const int StoryTaken = -1;
        public const int WaypointOpened = 1;
        public const int WaypointUsed = 2;

        public StoryData Story { get; private set; }
        public IReadOnlyList<PlaceSite> Places { get; private set; } = Array.Empty<PlaceSite>();

        // The story sheets and where the generator put their places (the same seed and sheets on host and clients).
        internal void SetStory(StoryData story, IReadOnlyList<PlaceSite> places)
        {
            Story = story;
            Places = places ?? Array.Empty<PlaceSite>();
        }

        // The place the position is in, or null.
        public PlaceSite PlaceAt(Vec2 position) => Places.FirstOrDefault(p => p.Contains(position));

        public PlaceSite SiteOf(PlaceDefinition place) => place == null ? null : Places.FirstOrDefault(p => p.Definition == place);

        // The person of the story nearest the position within reach (TalkReach unless said), where they are at that
        // time (PlaceSite.PersonAt), or null.
        public static (CharacterDefinition Character, Vec2 At)? CharacterNear(IReadOnlyList<PlaceSite> places, Vec2 position, long clock, float reach = TalkReach,
            int dayMinutes = Calendar.BaseDayMinutes)
        {
            (CharacterDefinition, Vec2)? best = null;
            float nearest = reach;
            foreach (var site in places)
            {
                if (Vec2.Distance(position, site.Center) > site.Radius + reach + 1) continue;
                foreach (var (character, at) in site.PeopleAt(clock, dayMinutes))
                {
                    float distance = Vec2.Distance(position, at);
                    if (distance > nearest) continue;
                    nearest = distance;
                    best = (character, at);
                }
            }
            return best;
        }

        // The open waypoint within reach, or null.
        public static PlaceSite WaypointNear(IReadOnlyList<PlaceSite> places, Vec2 position) =>
            places.FirstOrDefault(p => p.Definition.Waypoint && Vec2.Distance(position, p.Center) <= WaypointReach);

        // The step the player is on in the main story, or null once the story so far is done.
        public StoryStep StepOf(Player player) => Story?.Step(player.JourneyStep) is StoryStep step && step.Chain.Length == 0 ? step : null;

        // The steps the player has now, main and side (StoryData.Current), and whether each is taken.
        public List<(StoryStep Step, bool Taken)> StepsOf(Player player) =>
            Story?.Current(player.JourneyStep, player.JourneyTaken, player.SideSteps, player.SideTaken) ?? new List<(StoryStep, bool)>();

        // The step the person gives the player now, or null. A step whose boss is not made yet, or that wants a higher
        // level (story.csv needs, level, EB0), is given by nobody: the player waits at it.
        (StoryStep Step, bool Taken)? GivenBy(Player player, CharacterDefinition who) =>
            Story?.GivenBy(who, player.JourneyStep, player.JourneyTaken, player.SideSteps, player.SideTaken) is (StoryStep step, bool taken) && Ready(player, step)
                ? (step, taken) : ((StoryStep, bool)?)null;

        // Whether the step can be given to the player now (not waiting for its boss or a level).
        public static bool Ready(Player player, StoryStep step) => !step.Unmade && (step.Level == 0 || player.Level >= step.Level);

        // Whether the step's goal is met for the player now.
        public bool GoalMet(Player player, StoryStep step)
        {
            switch (step.Goal)
            {
                case StoryGoal.Reach:
                    return SiteOf(step.Place)?.Contains(player.Position) ?? false;
                case StoryGoal.Boss:
                    return player.Records.TryGetValue((RecordKind.Boss, step.Boss), out int felled) && felled > 0;
                case StoryGoal.Have:
                    return (step.Material != null ? player.Inventory.CountOf(step.Material) : player.Inventory.CountOf(step.Consumable)) >= step.Count;
            }
            return true;
        }

        // The player talks to the person in reach. The step's giver gives the step (and, holding what it asks, takes
        // it); anyone else only chats, which the screen shows by itself. False when nothing changed.
        public bool TalkInStory(int playerId)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || Story == null) return false;
            var near = CharacterNear(Places, player.Position, Clock, TalkReach + TalkSlack, DayMinutes);
            if (near == null || !(GivenBy(player, near.Value.Character) is (StoryStep step, bool taken))) return false;
            if (!taken)
            {
                if (step.Chain.Length == 0) player.JourneyTaken = true;
                else player.SideTaken.Add(step.Chain);
                player.JourneyVersion++;
                _events.Add(new SimEvent(SimEventType.Story, player.Id, target: step.Index, amount: StoryTaken, position: near.Value.At));
            }
            // A step that asks waits for the answer (ChooseInStory).
            if (step.Choices.Count == 0 && (step.Goal == StoryGoal.None || GoalMet(player, step))) CompleteStep(player, step);
            return true;
        }

        // The player answers what the step's giver in reach asked (story.csv choices, 2026-11-10): the answer is
        // remembered, the step done, and the story goes on at the step the answer leads to. False when there is no
        // such question or answer.
        public bool ChooseInStory(int playerId, int choice)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || Story == null) return false;
            var near = CharacterNear(Places, player.Position, Clock, TalkReach + TalkSlack, DayMinutes);
            if (near == null || !(GivenBy(player, near.Value.Character) is (StoryStep step, _)) || choice < 0 || choice >= step.Choices.Count) return false;
            player.StoryChoices[step.Index] = choice;
            CompleteStep(player, step, step.Choices[choice].Step);
            return true;
        }

        void CompleteStep(Player player, StoryStep step, int? next = null)
        {
            // The main story's step for a gate's boss passes the gate (XP2: by the boss or by the story), before its reward.
            if (step.Chain.Length == 0 && step.Goal == StoryGoal.Boss) PassGate(player, step.Boss);
            if (step.Goal == StoryGoal.Have)
            {
                if (step.Material != null) player.Inventory.TakeMaterial(step.Material, step.Count);
                else for (int i = 0; i < step.Count; i++) player.Inventory.TakeConsumable(step.Consumable);
            }
            foreach (var reward in step.Rewards)
            {
                if (reward.IsExperience) GainExperience(player, reward.Count);
                else if (reward.Material != null) player.Inventory.AddMaterial(reward.Material, reward.Count);
                else player.Inventory.AddConsumable(reward.Consumable, reward.Count);
            }
            player.InventoryVersion++;
            if (step.Chain.Length == 0)
            {
                player.JourneyStep = next ?? step.Next;
                player.JourneyTaken = false;
            }
            else
            {
                player.SideSteps[step.Chain] = next ?? step.Next;
                player.SideTaken.Remove(step.Chain);
            }
            player.JourneyVersion++;
            _events.Add(new SimEvent(SimEventType.Story, player.Id, target: step.Index, amount: step.Index + 1, position: player.Position));
        }

        // Every half second: the waypoints the players have come to open, and a taken step whose place is reached or
        // whose boss has fallen is done.
        void UpdateStory()
        {
            if (Story == null || Places.Count == 0 || Tick % (TicksPerSecond / 2) != 0) return;
            foreach (var player in _players)
            {
                if (player.IsDead) continue;
                var waypoint = WaypointNear(Places, player.Position);
                if (waypoint != null && player.Waypoints.Add(waypoint.Definition.Id))
                {
                    player.JourneyVersion++;
                    _events.Add(new SimEvent(SimEventType.Waypoint, player.Id, target: waypoint.Definition.Index, amount: WaypointOpened, position: waypoint.Center));
                }
                foreach (var (step, taken) in StepsOf(player))
                {
                    if (taken && (step.Goal == StoryGoal.Reach || step.Goal == StoryGoal.Boss) && GoalMet(player, step)) CompleteStep(player, step);
                }
            }
        }

        // From beside an open waypoint or waystone (World.Travel.cs) to another open one: the player stands just below
        // it. A target of World.StoneTarget or more is a waystone (StoneTarget + its index in Pois), any other a place.
        // False when they are not by an open one or the other is not open to them.
        public bool Teleport(int playerId, int placeIndex)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || player.Riding) return false;
            if (placeIndex >= StoneTarget) return TravelToStone(player, placeIndex - StoneTarget);
            if (Story == null || placeIndex < 0 || placeIndex >= Story.Places.Count) return false;
            var there = SiteOf(Story.Places[placeIndex]);
            if (!AtOpenWaypoint(player, out var here, out _) || there == null || here == there || !player.Waypoints.Contains(there.Definition.Id))
                return false;
            player.Position = Collision.Resolve(Map, TileMap.Center(there.X, there.Y - 1), PlayerRadius);
            player.Corrections++;
            _events.Add(new SimEvent(SimEventType.Waypoint, player.Id, target: there.Definition.Index, amount: WaypointUsed, position: player.Position));
            return true;
        }

        // Puts back what a character save remembered: the step (no further than the story goes), whether it was taken,
        // the open waypoints that are still places, the answers given and where each side story that is still in the
        // sheet stood (a step no longer in that story starts it again).
        public void RestoreJourney(Player player, int step, bool taken, IEnumerable<string> waypoints, IEnumerable<(int Step, int Choice)> choices = null,
            IEnumerable<(string Chain, int Step, bool Taken)> sides = null)
        {
            int last = Story?.Steps.Count ?? int.MaxValue;
            player.JourneyStep = Math.Clamp(step, 0, last);
            if (Story?.Step(player.JourneyStep) is StoryStep side && side.Chain.Length > 0) player.JourneyStep = 0;
            // A step whose boss is not in this build (EB0 needs) is waited at, not taken.
            if (Story?.Step(player.JourneyStep) is StoryStep unmade && unmade.Unmade) taken = false;
            player.JourneyTaken = taken && player.JourneyStep < last;
            foreach (var (chain, savedAt, open) in sides ?? Enumerable.Empty<(string, int, bool)>())
            {
                if (Story != null && Story.Chain(chain) == null) continue;
                int at = savedAt;
                // Done is the end of the sheet it was saved with: the sheet may have grown since (EB0 added the
                // chapter 6 rows), so a step past every row of the side story is its end too.
                bool done = at >= last || Story != null && Story.Steps.Where(s => s.Chain == chain).All(s => s.Index < at) && Story.Step(at)?.Chain != chain;
                if (done) at = last;
                bool inChain = Story == null || done || Story.Step(at)?.Chain == chain;
                if (!inChain) continue;
                player.SideSteps[chain] = at;
                if (open && !done) player.SideTaken.Add(chain);
            }
            foreach (var (at, choice) in choices ?? Enumerable.Empty<(int, int)>()) player.StoryChoices[at] = choice;
            foreach (string id in waypoints ?? Enumerable.Empty<string>())
            {
                // A waystone's (World.Travel.cs) is kept whatever the world: each has one to a biome.
                if (Story == null || Story.Place(id) != null || IsStoneId(id)) player.Waypoints.Add(id);
            }
            player.JourneyVersion++;
        }
    }
}
