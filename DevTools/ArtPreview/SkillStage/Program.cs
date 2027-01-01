using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // A class's skills filmed as the game's own screen draws them (Docs/PlayerMotion.md 7): the player stands before two
    // dummies, uses the skill, then uses it again another way and walks off at once, which is where a motion breaks.
    //   dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- samurai [skill,skill] [--portrait] [--out folder]
    // --sheet lays every nth frame round the player side by side instead (--every n), for looking a motion over.
    // --check goes over the classes' own motions and effects without filming (Checks.cs), --moments draws every
    // effect at every moment, looking for one that falls over; --clips lays a class's own
    // motions out frame by frame, seen five ways.
    static partial class SkillStage
    {
        public static int Fps = 50;

        static int Main(string[] args)
        {
            var words = new List<string>();
            var options = new Dictionary<string, string>();
            FigurePictures.Read = name => File.Exists(Path.Combine(Root(), "Assets", "_Project", "Resources", "Figures", name + ".bytes")) ? File.ReadAllBytes(Path.Combine(Root(), "Assets", "_Project", "Resources", "Figures", name + ".bytes")) : null;
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--")) words.Add(args[i]);
                else if (args[i] == "--portrait" || args[i] == "--sheet" || args[i] == "--dark" || args[i] == "--check" || args[i] == "--moments" || args[i] == "--clips" || args[i] == "--measure") options[args[i]] = "";
                else options[args[i]] = args[++i];
            }
            if (options.TryGetValue("--piece", out string pieces)) return Pieces(pieces, options.TryGetValue("--out", out string picture) ? picture : "pieces.png");
            var data = GameData.Load();
            string classId = words.Count > 0 ? words[0] : "samurai";
            if (options.ContainsKey("--check")) return Check(data);
            if (options.ContainsKey("--moments")) return EveryMoment(data);
            var skills = data.Classes.Skills.Where(s => s.Class?.Id == classId && !s.IsPassive).Select(s => s.Id).ToList();
            if (skills.Count == 0)
            {
                Console.WriteLine("직업 id를 적는다: " + string.Join(" ", data.Classes.Classes.Select(c => c.Id)));
                return 1;
            }
            var scenes = new List<string>(skills);
            if (words.Count > 1) scenes = words[1].Split(',').ToList();
            else if (!options.ContainsKey("--measure")) scenes.Add("walk");
            Settings.Darkness = options.ContainsKey("--dark");
            if (options.TryGetValue("--weapon", out string held)) Stage.Weapon = held;
            if (options.TryGetValue("--fork", out string way)) Stage.Fork = int.Parse(way);
            if (options.TryGetValue("--hold", out string stay)) Stage.Hold = float.Parse(stay, System.Globalization.CultureInfo.InvariantCulture);
            string folder = options.TryGetValue("--out", out string given) ? given : Path.Combine(Root(), "DevTools", "ArtPreview", "out", "skills", classId);
            Directory.CreateDirectory(folder);
            if (options.ContainsKey("--clips"))
            {
                if (classId == "druid") Beasts(words.Count > 1 ? words[1].Split(',').ToList() : null, folder);
                Clips(classId, words.Count > 1 ? words[1].Split(',').ToList() : null, folder);
                return 0;
            }
            bool portrait = options.ContainsKey("--portrait"), sheet = options.ContainsKey("--sheet");
            int every = options.TryGetValue("--every", out string n) ? int.Parse(n) : 2;
            foreach (string id in scenes)
            {
                // An ultimate from further off: it fills what the skills' picture shows.
                bool far = data.Classes.Skills.Any(s => s.Id == id && s.IsUltimate);
                int wide = far ? 320 : 256, narrow = far ? 180 : 144;
                var clock = Stopwatch.StartNew();
                // Nothing of the skill filmed before is left standing, and the clock and the dice start over: the same film whether
                // the skill is asked for alone or among others.
                Scene.Clear();
                Time.time = 0;
                UnityEngine.Random.InitState(1);
                var stage = new Stage(data, classId, portrait ? narrow : wide, portrait ? wide : narrow);
                var film = stage.Film(id);
                if (options.ContainsKey("--measure")) Tell(id, film, stage, data.Classes.Skills.First(s => s.Id == id).Level, far);
                else if (sheet) Sheet(film, stage.Width, stage.Height, every, options, Path.Combine(folder, id + ".png"));
                else Mp4(film, stage.Width, stage.Height, Path.Combine(folder, id + (portrait ? "_portrait" : "") + ".mp4"));
                if (!options.ContainsKey("--measure")) Console.WriteLine($"{id}: {film.Count} frames, most {stage.MostStamps} stamps, {clock.Elapsed.TotalSeconds:0.0}s");
            }
            return 0;
        }

        public static string Root()
        {
            var at = new DirectoryInfo(AppContext.BaseDirectory);
            while (at != null && !Directory.Exists(Path.Combine(at.FullName, "Assets", "_Project"))) at = at.Parent;
            if (at == null && Directory.Exists(Path.Combine("Assets", "_Project"))) return Directory.GetCurrentDirectory();
            return at?.FullName ?? throw new DirectoryNotFoundException("Assets/_Project");
        }

        // --from and --to seconds, --box half the width shown round the player (pixels), --zoom.
        static void Sheet(List<Rgba[]> film, int width, int height, int every, Dictionary<string, string> options, string path)
        {
            float Number(string name, float usual) => options.TryGetValue(name, out string v) ? float.Parse(v, System.Globalization.CultureInfo.InvariantCulture) : usual;
            int from = (int)(Number("--from", 0) * Fps), to = Math.Min(film.Count, (int)(Number("--to", 99) * Fps)), box = (int)Number("--box", 60), zoom = (int)Number("--zoom", 1), columns = (int)Number("--columns", 10);
            int halfW = Math.Min(box, width / 2), halfH = Math.Min(box, height / 2), w = halfW * 2 * zoom, h = halfH * 2 * zoom;
            var shown = Enumerable.Range(from, Math.Max(0, to - from)).Where(i => (i - from) % every == 0).ToList();
            var sheet = new PixelImage((w + 2) * columns, (h + 2) * ((shown.Count + columns - 1) / columns));
            for (int i = 0; i < shown.Count; i++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        sheet[i % columns * (w + 2) + x, i / columns * (h + 2) + y] = film[shown[i]][(height / 2 - halfH + y / zoom) * width + width / 2 - halfW + x / zoom];
            Png.Save(sheet, path);
        }

        static void Mp4(List<Rgba[]> film, int width, int height, string path)
        {
            var start = new ProcessStartInfo("ffmpeg", $"-y -v error -f rawvideo -pix_fmt rgb24 -s {width}x{height} -r {Fps} -i - -vf scale={(width > height ? "1280:720" : "720:1280")}:flags=neighbor -c:v libx264 -preset slow -crf 23 -pix_fmt yuv420p -movflags +faststart \"{path}\"")
            {
                RedirectStandardInput = true,
            };
            using var process = Process.Start(start);
            var row = new byte[width * height * 3];
            foreach (var pixels in film)
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    row[i * 3] = pixels[i].R;
                    row[i * 3 + 1] = pixels[i].G;
                    row[i * 3 + 2] = pixels[i].B;
                }
                process.StandardInput.BaseStream.Write(row, 0, row.Length);
            }
            process.StandardInput.Close();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed on " + path);
        }
    }

    sealed class GameData
    {
        public LootData Loot;
        public TileData Tiles;
        public MonsterData Monsters;
        public BossData Bosses;
        public ClassData Classes;
        public StoryData Story;
        public NpcData Npcs;

        public static GameData Load()
        {
            var sheets = ScriptableObject.CreateInstance<GameSheets>();
            var files = Directory.GetFiles(Path.Combine(SkillStage.Root(), "Assets", "_Project", "Data"), "*.csv", SearchOption.AllDirectories).ToDictionary(Path.GetFileNameWithoutExtension);
            foreach (var field in typeof(GameSheets).GetFields().Where(f => f.FieldType == typeof(TextAsset)))
            {
                string name = string.Concat(field.Name.Select(c => char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : c.ToString()));
                if (files.TryGetValue(name, out string path)) field.SetValue(sheets, new TextAsset(File.ReadAllText(path)));
            }
            var data = new GameData { Loot = sheets.LoadLoot(), Monsters = sheets.LoadMonsters(), Classes = sheets.LoadClasses() };
            data.Tiles = sheets.LoadTiles(data.Loot);
            data.Bosses = sheets.LoadBosses(data.Monsters);
            data.Story = sheets.LoadStory(data.Loot, data.Bosses);
            data.Npcs = sheets.LoadNpcs(data.Loot);
            return data;
        }
    }

    sealed partial class Stage
    {
        const int OnPicture = 29000, PixelsPerTile = 16;
        const ulong Seed = 20261126;
        // The one skill that is only used from hiding.
        const string UsedHidden = "assassinate";

        readonly GameData _data;
        readonly WorldHost _host;
        readonly WorldClient _client;
        readonly Camera _camera;
        readonly WorldView _view;
        readonly Player _player;
        readonly List<Enemy> _dummies = new List<Enemy>();
        readonly List<Vec2> _places = new List<Vec2>();
        readonly List<Rgba[]> _film = new List<Rgba[]>();
        // What the hero holds in the film (--weapon); null for what the class has on its card.
        public static string Weapon;
        // Which of a skill's two forks is taken (--fork 1 or 2), and how many seconds the first use is filmed (--hold), for what
        // comes of it late: a decoy going up as its time ends.
        public static int Fork;
        public static float Hold;
        Vec2 _start, _middle;
        bool _follows;
        float _tickClock;
        public readonly int Width, Height;
        public int MostStamps;

        static readonly System.Reflection.FieldInfo Shown = typeof(WorldView).GetField("_fxShown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        static readonly System.Reflection.MethodInfo Parries = typeof(World).GetMethod("SamuraiParries", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.FieldInfo Blinded = typeof(World).GetField("_blinded", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        static readonly System.Reflection.FieldInfo Told = typeof(World).GetField("_events", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        World World => _host.World;

        public Stage(GameData data, string classId, int width, int height)
        {
            _data = data;
            Width = width;
            Height = height;
            var config = new HostConfig { MapSize = WorldGenerator.GameSize, MapVersion = WorldGenerator.NewWorldVersion, ViewRange = 30, MaxHazardsPerSnapshot = 64, MaxProjectilesPerSnapshot = 120, MaxSnapshotBytes = 60000 };
            _host = new WorldHost(Seed, data.Monsters, data.Loot, config, new WorldConfig { EnemyTarget = 0 }, data.Bosses, data.Classes, data.Tiles, npcs: data.Npcs, story: data.Story);
            _client = new WorldClient("film", "film", data.Monsters, data.Bosses, data.Loot, data.Classes, new[] { classId }, data.Tiles) { Npcs = data.Npcs, Story = data.Story };
            _host.Receive(1, _client.JoinMessage());
            for (int i = 0; i < 20 && _client.Status != ClientStatus.Playing; i++) Tick(Vec2.Zero, new Vec2(1, 0));
            if (_client.Status != ClientStatus.Playing) throw new InvalidOperationException("the player never got in");
            World.TestGround = true;
            _player = World.Players[0];
            World.SetUndying(_player.Id, true);
            TestKit.SetLevel(_player, data.Classes, data.Loot, 50, TestKit.Build.Points);
            var melee = data.Classes.Classes.First(c => c.Id == classId);
            string weapon = Weapon ?? GrowthArt.WeaponOf(melee);
            foreach (var item in TestKit.BandSet(data.Loot, 3, weapon, Rarity.Common, TestKit.Roll.Middle, 0)) World.WearForTest(_player, item);
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 12;
            FinisherLetters.Read = style => File.ReadAllBytes(Path.Combine(SkillStage.Root(), "Assets", "_Project", "Resources", "Letters", style + ".bytes"));
            _view = new WorldView(_client, _camera);
            _start = OpenGround();
            Put(_start);
        }

        // Bare floor out in the wilds, cleared for the film.
        Vec2 OpenGround()
        {
            // The world keeps its tiles to itself: this tool alone clears a floor.
            var set = typeof(World).GetMethod("SetTile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            int cx = (int)_player.Position.X + 60, cy = (int)_player.Position.Y;
            for (int y = cy - 13; y <= cy + 13; y++)
                for (int x = cx - 14; x <= cx + 14; x++) set.Invoke(World, new object[] { x, y, TileType.Floor });
            return new Vec2(cx + 0.5f, cy + 0.5f);
        }

        void Put(Vec2 at)
        {
            _player.Position = at;
            _player.Corrections++;
        }

        void Tick(Vec2 move, Vec2 aim, bool strike = false, bool roll = false)
        {
            // The dummies neither move, strike nor die.
            for (int i = 0; i < _dummies.Count; i++)
            {
                _dummies[i].Position = _places[i];
                _dummies[i].Health = _dummies[i].MaxHealth;
                // Blind to the player, they never wind up a blow, whose warning would lie over the film.
                _dummies[i].State = EnemyState.Idle;
                _dummies[i].StateTicks = 0;
                ((Dictionary<int, int>)Blinded.GetValue(World))[_dummies[i].Id] = 1000000;
            }
            byte[] input = _client.Step(move, aim, strike, roll);
            if (input != null) _host.Receive(1, input);
            _host.Tick();
            foreach (var sent in _host.TakeOutgoing()) if (sent.Connection == 1) _client.Receive(sent.Data);
        }

        void Dummies(Vec2 face)
        {
            var kind = _data.Monsters.Monsters.First(m => m.Id == "myconid");
            var side = new Vec2(-face.Y, face.X);
            foreach (var at in new[] { face * 1.5f, face * 2.6f + side * 0.9f, face * 3.4f - side * 0.7f, face * -2.2f + side * 1.2f })
            {
                var dummy = World.SpawnEnemy(kind, _start + at);
                // A hard blow would else kill them within the tick.
                dummy.MaxHealth = dummy.Health = 1000000;
                _dummies.Add(dummy);
                _places.Add(_start + at);
            }
        }

        // What the player does for a while: walks (or stands) facing a way, striking if asked.
        void Play(float seconds, Vec2 move, Vec2 aim, bool strike = false, bool roll = false, bool shown = true)
        {
            int frames = (int)MathF.Round(seconds * SkillStage.Fps);
            for (int i = 0; i < frames; i++)
            {
                const float step = 0.02f;
                _tickClock += step;
                while (_tickClock >= World.TickSeconds)
                {
                    _tickClock -= World.TickSeconds;
                    Tick(move, aim, strike, roll);
                    roll = false;
                }
                Time.deltaTime = step;
                Time.time += step;
                Time.frameCount++;
                _client.AdvanceRenderClock(step);
                _view.UpdateTiles(_client.TakeChangedTiles());
                var slots = _client.TakeRebuiltSlots();
                if (slots.Count > 0) _view.RelaySlots(slots);
                _view.Render(_tickClock / World.TickSeconds, step);
                MostStamps = Math.Max(MostStamps, (int)Shown.GetValue(_view));
                // Walking about, the camera goes along, a little behind.
                if (_follows) _middle += (_client.Position - _middle) * 0.12f;
                if (!shown) continue;
                var kept = _camera.transform.position;
                // The view's own shaking shows in the film.
                var jolt = kept - (Vector3)Target.GetValue(_view);
                _camera.transform.position = new Vector3(_middle.X + Mathf.Round(jolt.x * PixelsPerTile) / PixelsPerTile, _middle.Y + Mathf.Round(jolt.y * PixelsPerTile) / PixelsPerTile, kept.z);
                var drawn = Scene.Draw(_camera, Width, Height, PixelsPerTile, OnPicture, kept - _camera.transform.position);
                _camera.transform.position = kept;
                var pixels = new Rgba[Width * Height];
                for (int p = 0; p < pixels.Length; p++) pixels[p] = new Rgba(drawn[p].r, drawn[p].g, drawn[p].b, 255);
                Points(pixels);
                _film.Add(pixels);
                Weigh();
            }
        }

        void Use(string id, Vec2 aim, string next = null)
        {
            var skill = _data.Classes.Skills.First(s => s.Id == id);
            // (A beast's skill is in its form's slots since the shift: learning anew would end the form.)
            if (skill.Form > 0 && next == null)
            {
                _player.ClearCooldown(skill);
                _player.Mana = 9999;
                if (!World.UseSkill(_player.Id, _player.Skills.ToList().IndexOf(skill), aim)) Console.WriteLine($"  {id}: not used");
                return;
            }
            // The one skill known alone, so it is in the first slot (or is the ultimate); one used from hiding is learned with the
            // hiding, which forgetting would end.
            if (next != null) World.RestoreSkills(_player, _data.Classes, new[] { (id, 5), (next, 5) });
            else if (id != UsedHidden) World.RestoreSkills(_player, _data.Classes, new[] { (id, 5) });
            if (Fork > 0 && !World.ChooseFork(_player.Id, skill, Fork)) Console.WriteLine($"  {id}: no fork {Fork}");
            _player.Mana = 9999;
            // And what the class saves up for its skills. The other rules' values are a state, not a store.
            if (_player.Mechanic is { Id: ClassMechanics.Rage or ClassMechanics.Souls or ClassMechanics.Ki or ClassMechanics.Sand or ClassMechanics.Aim or ClassMechanics.TrapBag or ClassMechanics.Ammo } store) _player.MechanicValue = store.Max;
            _player.UltimateCooldown = 0;
            foreach (var known in _player.Skills) _player.ClearCooldown(known);
            int slot = _player.Skills.ToList().IndexOf(skill);
            if (!(skill.IsUltimate ? World.UseUltimate(_player.Id, aim) : World.UseSkill(_player.Id, slot, aim))) Console.WriteLine($"  {id}: not used");
        }

        // Gone into hiding a while before the picture starts, for a skill used only from there: its smoke is over, and
        // the hiding outlasts the wait.
        void Hide(string id, Vec2 aim)
        {
            // Likewise a skill of a druid's form: into the beast first.
            int form = _data.Classes.Skills.First(s => s.Id == id).Form;
            if (form > 0)
            {
                Use(form == DruidForms.Wolf ? "wolf_form" : "bear_form", aim, id);
                Play(1.6f, Vec2.Zero, aim, shown: false);
                return;
            }
            // The artillerist's orders go to guns already standing, one of each kind.
            if (Ordered.Contains(id))
            {
                var side = new Vec2(-aim.Y, aim.X);
                foreach (var (gun, at) in new[] { ("mortar_turret", aim * -0.6f + side * 1.7f), ("scatter_turret", aim * 0.6f - side * 1.7f), ("gun_turret", aim * 0.5f + side * 1.2f) })
                {
                    Use(gun, at, id);
                    Play(0.7f, Vec2.Zero, aim, shown: false);
                }
                Play(0.6f, Vec2.Zero, aim, shown: false);
                return;
            }
            if (id != UsedHidden) return;
            Use("stealth", aim, id);
            Play(1.6f, Vec2.Zero, aim, shown: false);
        }

        // What a beast's body does besides its skills: walks and turns, bites, bites on the move, rolls, is hit; and back
        // to a person, once standing and once on the way.
        void Beast(string shift, Vec2 right, Vec2 down)
        {
            _follows = true;
            Play(0.7f, right * -1, right * -1);
            Play(0.7f, right, right);
            Play(0.5f, down, down);
            Play(0.5f, down * -1, down * -1);
            Play(1.6f, Vec2.Zero, right, strike: true);
            Play(0.8f, new Vec2(0, 1), right, strike: true);
            Play(0.6f, new Vec2(0, -1), new Vec2(0, -1));
            Play(0.5f, right, right, roll: true);
            Play(0.4f, Vec2.Zero, right);
            ((List<SimEvent>)Told.GetValue(World)).Add(new SimEvent(SimEventType.Hit, _dummies[0].Id, _player.Id, 1));
            Play(0.6f, Vec2.Zero, right);
            Again();
            Play(1.1f, Vec2.Zero, right);
            Again();
            Play(0.24f, Vec2.Zero, right);
            Play(0.9f, right * -1, right * -1);

            void Again()
            {
                var skill = _data.Classes.Skills.First(s => s.Id == shift);
                _player.ClearCooldown(skill);
                World.UseSkill(_player.Id, _player.Skills.ToList().IndexOf(skill), right);
            }
        }

        // Skills whose later part (a trap closing, a fuse burnt down, an aim let go) comes after the usual film would end.
        static readonly Dictionary<string, float> LongFilms = new Dictionary<string, float>
        {
            ["snare"] = 2.4f, ["bear_trap"] = 2.4f, ["blast_trap"] = 2.4f, ["trap_volley"] = 2.4f, ["thorn_fence"] = 2.4f, ["cover"] = 2.4f, ["decoy"] = 3,
            ["powder_keg"] = 5, ["snipe"] = 2.6f, ["barrage"] = 5.4f, ["decisive_shot"] = 5.2f, ["hunting_field"] = 5.5f, ["drive_hunt"] = 5.5f, ["running_shot"] = 2.2f,
            ["acid_flask"] = 2.4f, ["healing_flask"] = 2.4f, ["power_flask"] = 2.4f, ["haste_flask"] = 2.4f, ["guard_flask"] = 2.4f, ["spill_step"] = 2.4f, ["catalyst"] = 2.4f, ["bouncing_vial"] = 2.6f,
            ["sages_elixir"] = 5, ["grand_transmutation"] = 5.4f,
            ["gun_turret"] = 3, ["mortar_turret"] = 3.4f, ["scatter_turret"] = 3, ["move_turrets"] = 2.4f, ["focus_fire"] = 2.6f, ["ammo_crate"] = 3, ["bunker_field"] = 3,
            ["detonate"] = 2.4f, ["fire_mission"] = 4.6f, ["siege_cannon"] = 5.5f, ["battery"] = 5.5f,
        };
        // What an alchemist's skill has to find on the floor to show all it does.
        static readonly Dictionary<string, string[]> LaidFirst = new Dictionary<string, string[]>
        {
            ["blast_vial"] = new[] { "acid_flask" }, ["catalyst"] = new[] { "acid_flask", "healing_flask", "power_flask", "guard_flask" },
        };

        void Lay(string id, Vec2 aim)
        {
            if (!LaidFirst.TryGetValue(id, out var first)) return;
            int fork = Fork;
            Fork = 0;
            for (int i = 0; i < first.Length; i++)
            {
                Use(first[i], id == "blast_vial" ? aim * 2.2f : new Vec2(aim.X * (3 - 2 * i) + aim.Y * (i % 2 * 2 - 1) * 1.6f, aim.Y * (3 - 2 * i) + aim.X * (i % 2 * 2 - 1) * 1.6f));
                Play(0.4f, Vec2.Zero, aim, shown: false);
            }
            Fork = fork;
            Play(0.8f, Vec2.Zero, aim, shown: false);
        }

        static readonly HashSet<string> Ordered = new HashSet<string> { "move_turrets", "focus_fire", "bunker_field", "detonate", "ammo_crate" };
        static readonly HashSet<string> SetDown = new HashSet<string> { "snare", "bear_trap", "blast_trap", "powder_keg", "decoy", "hunting_field", "drive_hunt", "ammo_crate" };

        public List<Rgba[]> Film(string id)
        {
            var right = new Vec2(1, 0);
            var down = new Vec2(-0.7071f, -0.7071f);
            _middle = _start;
            Dummies(right);
            // The dark lifts and the ground settles before the first frame.
            Play(1.2f, Vec2.Zero, right, shown: false);
            if (id == "walk")
            {
                _follows = true;
                // Standing, walking, turning, striking, and striking on the move.
                Play(1.2f, Vec2.Zero, right);
                Play(0.8f, right * -1, right * -1);
                Play(0.8f, right, right);
                Play(0.6f, down, down);
                Play(0.6f, down * -1, down * -1);
                Play(1.6f, Vec2.Zero, right, strike: true);
                Play(1, new Vec2(0, 1), right, strike: true);
                Play(0.6f, new Vec2(0, -1), new Vec2(0, -1));
                Play(0.5f, right, right, roll: true);
                Play(1, Vec2.Zero, right);
                return _film;
            }
            if (Extras.Contains(id)) return Extra(id);
            var skill = _data.Classes.Skills.First(s => s.Id == id);
            float hold = LongFilms.TryGetValue(id, out float asked) ? asked : skill.IsUltimate ? 4 : skill.Kind == SkillKind.Buff ? 2.2f : 1.7f;
            if (Hold > 0) hold = Hold;
            Hide(id, right);
            Lay(id, right);
            Play(0.5f, Vec2.Zero, right);
            // What is set down goes under the nearest foe (a longer aim says how far), so the film has it closing.
            Use(id, SetDown.Contains(id) ? right * 1.5f : id == "move_turrets" || id == "fire_mission" || id == "siege_cannon" ? right * 2.4f : id.EndsWith("_turret") ? new Vec2(0.3f, 1.6f) : right);
            if (id == "foresight")
            {
                // The nearest foe's blow, which the stance turns aside and answers: half the skill is that answer.
                Play(0.42f, Vec2.Zero, right);
                Parries.Invoke(World, new object[] { _player, _dummies[0].Id });
                hold -= 0.42f;
            }
            if (id == "bunker_field")
            {
                // Struck behind it from the side its guns are not firing at: the plates there light up.
                Play(1.9f, Vec2.Zero, right);
                ((List<SimEvent>)Told.GetValue(World)).Add(new SimEvent(SimEventType.Hit, _dummies.OrderBy(d => d.Position.X).First().Id, _player.Id, 1));
                hold -= 1.9f;
            }
            // What betters the basic attack is seen in the shots after it; one made for running, on the run.
            if (id == "running_shot") Run(right);
            else if (Strikes.Contains(id))
            {
                Play(0.6f, Vec2.Zero, right);
                Play(2.4f, Vec2.Zero, right, strike: true);
            }
            else Play(hold, Vec2.Zero, right);
            if (id == "wolf_form" || id == "bear_form")
            {
                Beast(id, right, down);
                return _film;
            }
            if (skill.IsUltimate) return _film;
            if (id == "hunting_hawk")
            {
                // The dive on a marked foe, which only the hawk's trait 급강하 brings: shown by hand, or no film would have it.
                _view.StageBlast(id, _places[0], skill.Radius);
                Play(1, Vec2.Zero, right);
            }
            // Back in place, and again another way, walking off a quarter of a second after.
            Put(_start);
            Hide(id, down);
            Play(0.3f, Vec2.Zero, down, shown: false);
            Play(0.3f, Vec2.Zero, down);
            Use(id, down);
            Play(0.24f, Vec2.Zero, down);
            Play(0.9f, new Vec2(1, 0), down);
            Play(0.3f, Vec2.Zero, down);
            return _film;
        }
    }
}
