using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Client.Editor
{
    // Builds everything the game needs in the editor from code, so nobody has to wire it by hand:
    // the GameSheets asset pointing at the CSV sheets, and the Main scene with a camera and GameRoot.
    public static class SceneSetup
    {
        public const string ProjectFolder = "Assets/_Project";
        const string ScenePath = ProjectFolder + "/Scenes/Main.unity";
        const string SheetsPath = ProjectFolder + "/Resources/" + GameSheets.ResourcePath + ".asset";
        const string LootFolder = ProjectFolder + "/Data/Loot/";
        const string MonstersFolder = ProjectFolder + "/Data/Monsters/";
        const string BossesFolder = ProjectFolder + "/Data/Bosses/";
        const string ClassesFolder = ProjectFolder + "/Data/Classes/";
        const string WorldFolder = ProjectFolder + "/Data/World/";
        const string GuideFolder = ProjectFolder + "/Data/Guide/";
        const string NpcsFolder = ProjectFolder + "/Data/Npcs/";
        const string StoryFolder = ProjectFolder + "/Data/Story/";
        // The words on screen in each language (Docs/Strings.md, 2026-11-11).
        const string StringsFolder = ProjectFolder + "/Data/Strings/";

        [MenuItem("Game/Set Up Main Scene")]
        public static void SetUp()
        {
            UpdateSheets();
            // Saving the scene again renumbers its objects even when nothing changed, which makes every setup
            // commit noisy, so an existing scene is kept. GameRoot sets up the camera at runtime anyway.
            // Delete the scene file to have it rebuilt.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
            AddToBuild();
            if (!Application.isBatchMode && EditorSceneManager.GetActiveScene().path != ScenePath
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
            Debug.Log($"Main scene ready at {ScenePath}. Press Play.");
        }

        [MenuItem("Game/Update Sheets")]
        public static void UpdateSheets()
        {
            EnsureFolder(ProjectFolder, "Resources");
            var sheets = AssetDatabase.LoadAssetAtPath<GameSheets>(SheetsPath);
            if (sheets == null)
            {
                sheets = ScriptableObject.CreateInstance<GameSheets>();
                AssetDatabase.CreateAsset(sheets, SheetsPath);
            }

            sheets.itemBases = Sheet(LootFolder + LootSheets.BasesFile);
            sheets.affixes = Sheet(LootFolder + LootSheets.AffixesFile);
            sheets.runes = Sheet(LootFolder + LootSheets.RunesFile);
            sheets.runewords = Sheet(LootFolder + LootSheets.RunewordsFile);
            sheets.consumables = Sheet(LootFolder + LootSheets.ConsumablesFile);
            sheets.materials = Sheet(LootFolder + LootSheets.MaterialsFile);
            sheets.recipes = Sheet(LootFolder + LootSheets.RecipesFile);
            sheets.sets = Sheet(LootFolder + LootSheets.SetsFile);
            sheets.weaponKinds = Sheet(LootFolder + WeaponKind.File);
            sheets.cores = Sheet(LootFolder + LootSheets.CoresFile);
            sheets.tiles = Sheet(WorldFolder + TileSheet.File);
            sheets.crops = Sheet(WorldFolder + TileSheet.CropsFile);
            sheets.machines = Sheet(WorldFolder + TileSheet.MachinesFile);
            sheets.terrain = Sheet(WorldFolder + TerrainSheet.File);
            sheets.rooms = Sheet(WorldFolder + RoomSheet.File);
            sheets.roomRoles = Sheet(WorldFolder + RoomSheet.RolesFile);
            sheets.pois = Sheet(WorldFolder + PoiSheet.File);
            sheets.dungeons = Sheet(WorldFolder + DungeonSheet.File);
            sheets.dungeonGraphs = Sheet(WorldFolder + DungeonSheet.GraphsFile);
            sheets.monsters = Sheet(MonstersFolder + MonsterSheet.File);
            sheets.monsterAttacks = Sheet(MonstersFolder + MonsterAttackSheet.File);
            sheets.packs = Sheet(MonstersFolder + PackSheet.File);
            sheets.bosses = Sheet(BossesFolder + BossSheet.BossesFile);
            sheets.bossAttacks = Sheet(BossesFolder + BossSheet.AttacksFile);
            sheets.bossBeats = Sheet(BossesFolder + BossBeatSheet.BeatsFile);
            sheets.bossAwaken = Sheet(BossesFolder + BossAwakenSheet.File);
            sheets.bossHints = Sheet(BossesFolder + BossHintSheet.File);
            sheets.hintRules = Sheet(BossesFolder + BossHintSheet.RulesFile);
            sheets.arenas = Sheet(BossesFolder + ArenaSheet.File);
            sheets.classes = Sheet(ClassesFolder + ClassSheet.ClassesFile);
            sheets.skills = Sheet(ClassesFolder + ClassSheet.SkillsFile);
            sheets.passives = Sheet(ClassesFolder + ClassSheet.PassivesFile);
            sheets.lifeSkills = Sheet(ClassesFolder + LifeSkillSheet.SkillsFile);
            sheets.lifePassives = Sheet(ClassesFolder + LifeSkillSheet.PassivesFile);
            sheets.goals = Sheet(GuideFolder + GuideSheet.File);
            sheets.npcs = Sheet(NpcsFolder + NpcSheet.NpcsFile);
            sheets.shop = Sheet(NpcsFolder + NpcSheet.ShopFile);
            sheets.requests = Sheet(NpcsFolder + NpcSheet.RequestsFile);
            sheets.events = Sheet(WorldFolder + DayEventSheet.File);
            sheets.riftStages = Sheet(WorldFolder + RiftStageSheet.File);
            sheets.difficulty = Sheet(WorldFolder + DifficultySheet.File);
            sheets.places = Sheet(StoryFolder + StorySheet.PlacesFile);
            sheets.characters = Sheet(StoryFolder + StorySheet.CharactersFile);
            sheets.townsfolk = Sheet(StoryFolder + TownsfolkSheet.File);
            sheets.asks = Sheet(StoryFolder + StoryAskSheet.File);
            sheets.quests = Sheet(StoryFolder + QuestSheet.File);
            sheets.story = Sheet(StoryFolder + StorySheet.StoryFile);
            sheets.strings = Sheet(StringsFolder + StringSheet.File);
            EditorUtility.SetDirty(sheets);
            AssetDatabase.SaveAssets();
        }

        static void CreateScene()
        {
            EnsureFolder(ProjectFolder, "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.04f, 0.06f);

            new GameObject("Game", typeof(GameRoot));

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // First and enabled in the build list. Leaves the list alone when it already is.
        static void AddToBuild()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Count > 0 && scenes[0].path == ScenePath && scenes[0].enabled) return;
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static TextAsset Sheet(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (asset == null) Debug.LogError($"Sheet not found: {path}");
            return asset;
        }

        internal static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
