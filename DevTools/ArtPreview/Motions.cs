using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // Animated GIFs of the player's and the bosses' motions (2026-11-09), played the way WorldView plays them: the
    // same frames, timings, weapon and bottle positions and turns, lunges and glows, at a fixed 50 frames a second,
    // so the motions can be watched without Unity. Keep the numbers here in step with WorldView. Effects (the swing's
    // arc, rings, sparkles) are left out: they reach past the cells and are drawn in effects.png.
    //
    //   anim/player_turn.gif     eight ways round a compass, walking then standing, a sword in hand; in the middle
    //                            one player turns through all eight
    //   anim/player_motions.gif  a row a motion, a column a way faced (down, down-right, right, up-right, up):
    //                            sword combo, bow, staff, potion, food, skill thrown forward, skill all round, buff
    //                            cast, hit
    //   anim/bosses.gif          a row a boss: turning through eight ways, then its pattern facing down-right and
    //                            facing up-left (idle, wind-up, strike, charge, roar)
    static partial class Motions
    {
        const float Step = 0.02f;
        const int Ppu = TileArt.Size;

        // WorldView's timings.
        const float SwingSeconds = 0.15f;
        const float FlashSeconds = 0.12f;
        const float LungeSeconds = 0.14f;
        // A boss's strike pose (a player's strike lasts as long as its picture, HeroArt).
        const float StrikeSeconds = 0.24f;
        const float HurtSeconds = 0.25f;
        const float KnockSeconds = 0.12f;
        const float BlinkEvery = 3.4f;
        const float BlinkSeconds = 0.13f;
        const float LungeDistance = 2f / Ppu;

        enum Motion
        {
            None,
            Drink,
            Thrust,
            Spin,
        }

        static readonly (Look Look, bool Left)[] Sectors =
        {
            (Look.Side, false), (Look.UpSide, false), (Look.Up, false), (Look.UpSide, true),
            (Look.Side, true), (Look.DownSide, true), (Look.Down, false), (Look.DownSide, false),
        };

        static readonly (BossView View, bool Left)[] BossSectors =
        {
            (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true),
            (BossView.Side, true), (BossView.FrontSide, true), (BossView.Front, false), (BossView.FrontSide, false),
        };

        static int SectorOf(Vec2 facing) =>
            facing.LengthSquared < 1e-6f ? 6 : ((int)MathF.Round(MathF.Atan2(facing.Y, facing.X) / (MathF.PI / 4)) % 8 + 8) % 8;

        static Vec2 Way(int sector) => new Vec2(MathF.Cos(sector * MathF.PI / 4), MathF.Sin(sector * MathF.PI / 4));

        // ---- Drawing: sprites placed, turned and scaled the way Unity draws them, pixels sampled point-filtered ----

        struct Draw
        {
            public PixelImage Image;
            public float X;
            public float Y;
            public float PivotX;
            public float PivotY;
            public bool FlipX;
            public float Angle;
            public float ScaleX;
            public float ScaleY;
            public Rgba Tint;
            public int Order;
        }

        static Draw Sprite(PixelImage image, float x, float y, float pivotX, float pivotY, int order, bool flip = false, float angle = 0, float scaleX = 1,
            float scaleY = 1, Rgba? tint = null) => new Draw
        {
            Image = image, X = x, Y = y, PivotX = pivotX, PivotY = pivotY, FlipX = flip, Angle = angle, ScaleX = scaleX, ScaleY = scaleY,
            Tint = tint ?? Rgba.White, Order = order,
        };

        // A cell of the picture: world units round its centre, drawn at Scale screen pixels a sprite pixel.
        sealed class Cell
        {
            public Cell(Rgba[] pixels, int stride, int left, int top, int width, int height, int scale, float centreY)
            {
                Pixels = pixels;
                Stride = stride;
                Left = left;
                Top = top;
                Width = width;
                Height = height;
                Scale = scale;
                CentreY = centreY;
            }

            public Rgba[] Pixels { get; }
            public int Stride { get; }
            public int Left { get; }
            public int Top { get; }
            public int Width { get; }
            public int Height { get; }
            public int Scale { get; }
            // Where the world's origin sits from the top, as a share of the height.
            public float CentreY { get; }

            float Unit => Scale * Ppu;

            public void Floor(PixelImage tile)
            {
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        Pixels[(Top + y) * Stride + Left + x] = tile[x / Scale % tile.Width, y / Scale % tile.Height];
                    }
                }
            }

            public void Render(IEnumerable<Draw> draws)
            {
                foreach (var draw in draws.OrderBy(d => d.Order)) Render(draw);
            }

            void Render(Draw draw)
            {
                float cos = MathF.Cos(draw.Angle * MathF.PI / 180);
                float sin = MathF.Sin(draw.Angle * MathF.PI / 180);
                float ox = Width / 2f;
                float oy = Height * CentreY;
                // The corners on screen, for the box to fill.
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var (u, v) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
                {
                    float lx = (u - draw.PivotX) * draw.Image.Width / (float)Ppu * draw.ScaleX;
                    float ly = (v - draw.PivotY) * draw.Image.Height / (float)Ppu * draw.ScaleY;
                    float wx = draw.X + lx * cos - ly * sin;
                    float wy = draw.Y + lx * sin + ly * cos;
                    minX = MathF.Min(minX, ox + wx * Unit);
                    maxX = MathF.Max(maxX, ox + wx * Unit);
                    minY = MathF.Min(minY, oy - wy * Unit);
                    maxY = MathF.Max(maxY, oy - wy * Unit);
                }
                int x0 = Math.Max(0, (int)MathF.Floor(minX)), x1 = Math.Min(Width - 1, (int)MathF.Ceiling(maxX));
                int y0 = Math.Max(0, (int)MathF.Floor(minY)), y1 = Math.Min(Height - 1, (int)MathF.Ceiling(maxY));
                for (int sy = y0; sy <= y1; sy++)
                {
                    for (int sx = x0; sx <= x1; sx++)
                    {
                        float wx = (sx + 0.5f - ox) / Unit - draw.X;
                        float wy = (oy - sy - 0.5f) / Unit - draw.Y;
                        float lx = (wx * cos + wy * sin) / draw.ScaleX;
                        float ly = (-wx * sin + wy * cos) / draw.ScaleY;
                        if (draw.FlipX) lx = -lx;
                        int u = (int)MathF.Floor(lx * Ppu + draw.PivotX * draw.Image.Width);
                        int v = (int)MathF.Floor(ly * Ppu + draw.PivotY * draw.Image.Height);
                        if (u < 0 || v < 0 || u >= draw.Image.Width || v >= draw.Image.Height) continue;
                        var texel = draw.Image[u, draw.Image.Height - 1 - v];
                        int alpha = texel.A * draw.Tint.A / 255;
                        if (alpha <= 0) continue;
                        int at = (Top + sy) * Stride + Left + sx;
                        var under = Pixels[at];
                        Pixels[at] = new Rgba(
                            Mix(under.R, texel.R * draw.Tint.R / 255, alpha),
                            Mix(under.G, texel.G * draw.Tint.G / 255, alpha),
                            Mix(under.B, texel.B * draw.Tint.B / 255, alpha));
                    }
                }
            }

            static int Mix(int under, int over, int alpha) => (under * (255 - alpha) + over * alpha + 127) / 255;
        }

        // ---- A player, as WorldView's Body for one: the timers its events set and its frame-by-frame pose ----

        sealed class Player
        {
            public Vec2 Facing = new Vec2(0, -1);
            public ItemBase Weapon;
            public bool Moving;
            public float Walked;
            public float StrikeTime, StrikeLength, SwingTime, LungeTime, LungeReach = 1, CastTime, CastLength, HurtTime, FlashTime;
            public float KnockTime, KnockReach = 1;
            public Vec2 Lunge, Knock;
            public int Combo;
            public Motion Motion;
            public float MotionTime, MotionLength;
            public PixelImage Holding;

            HeroGear Gear => ItemArt.Held(Weapon);

            void Start(Motion motion)
            {
                Motion = motion;
                MotionTime = HeroArt.SecondsOf(motion == Motion.Spin ? HeroMove.Spread : motion == Motion.Drink ? HeroMove.Drink : HeroMove.Thrust, Gear.Kind);
                MotionLength = MotionTime;
                StrikeTime = 0;
            }

            // SimEventType.Attack for a player: the combo step, a swing or a shot.
            public void Attack(int step, BasicAttackKind kind)
            {
                bool finisher = step == World.ComboSteps - 1;
                Combo = step;
                LungeTime = LungeSeconds;
                LungeReach = finisher ? 2 : 1;
                Lunge = Facing;
                var move = (HeroMove)((int)HeroMove.Attack1 + step);
                bool chained = StrikeTime > 0;
                StrikeLength = HeroArt.SecondsOf(move, Gear.Kind);
                StrikeTime = StrikeLength - (chained ? HeroArt.ChainSeconds(move, Gear.Kind) : 0);
                Motion = Motion.None;
                MotionTime = 0;
                if (kind == BasicAttackKind.Swing) SwingTime = SwingSeconds;
            }

            public void Drink(PixelImage held)
            {
                Start(Motion.Drink);
                Holding = held;
            }

            public void Nova() => Start(Motion.Spin);

            bool Melee => Gear.Kind != HeroWeapon.Bow && Gear.Kind != HeroWeapon.Staff;

            public void Projectile()
            {
                Start(Motion.Thrust);
                if (!Melee) return;
                Combo = 0;
                SwingTime = SwingSeconds;
            }

            public void Buff()
            {
                CastLength = HeroArt.SecondsOf(HeroMove.Cast, Gear.Kind);
                CastTime = CastLength;
            }

            public void Hit(Vec2 from)
            {
                FlashTime = FlashSeconds;
                HurtTime = HurtSeconds;
                Knock = from;
                KnockTime = KnockSeconds;
                KnockReach = 1;
            }

            // WorldView.HeroPose.
            (HeroMove, int, bool) PoseNow(float time)
            {
                var held = Gear.Kind;
                if (HurtTime > 0) return (HeroMove.Hurt, HeroArt.FrameAt(HeroMove.Hurt, held, HurtSeconds - HurtTime), false);
                if (Motion != Motion.None && MotionTime > 0)
                {
                    var move = Motion == Motion.Drink ? HeroMove.Drink : Motion == Motion.Spin ? HeroMove.Spread : HeroMove.Thrust;
                    return (move, HeroArt.FrameAt(move, move == HeroMove.Drink ? HeroWeapon.None : held, MotionLength - MotionTime), false);
                }
                if (StrikeTime > 0)
                {
                    var move = (HeroMove)((int)HeroMove.Attack1 + Combo);
                    return (move, HeroArt.FrameAt(move, held, StrikeLength - StrikeTime), false);
                }
                if (CastTime > 0) return (HeroMove.Cast, HeroArt.FrameAt(HeroMove.Cast, held, CastLength - CastTime), false);
                if (Moving) return (HeroMove.Walk, HeroArt.FrameAt(HeroMove.Walk, held, Walked), false);
                return (HeroMove.Stand, HeroArt.FrameAt(HeroMove.Stand, held, time), time % BlinkEvery < BlinkSeconds);
            }

            // WorldView.Place, AnimateHero and ShowWeapon for this frame, then the timers run down.
            public List<Draw> Frame(float time, float deltaTime)
            {
                const float radius = World.PlayerRadius;
                const float feet = radius * 0.8f;
                var draws = new List<Draw>();
                Walked = Moving ? Walked + deltaTime : 0;

                var (look, left) = Sectors[SectorOf(Facing)];
                var (move, frame, blink) = PoseNow(time);
                var gear = move == HeroMove.Drink ? HeroGear.None : Gear;
                var body = HeroArt.Draw(look, move, frame, gear, Tunic, blink);
                // The canvas stands on the hero's feet point (Sprites.Anchored).
                const float pivotX = HeroArt.FeetX / (float)HeroArt.Size, pivotY = 1 - HeroArt.FeetY / (float)HeroArt.Size;

                float lean = LungeTime > 0 ? MathF.Sin(LungeTime / LungeSeconds * MathF.PI) * LungeDistance * LungeReach : 0;
                float knock = KnockTime > 0 ? MathF.Sin(KnockTime / KnockSeconds * MathF.PI) * LungeDistance * KnockReach : 0;
                float offsetX = Lunge.X * lean + Knock.X * knock;
                float offsetY = Lunge.Y * lean + Knock.Y * knock;
                KnockTime = MathF.Max(0, KnockTime - deltaTime);
                const int order = 10000;
                int shadowWidth = Math.Max(6, (int)MathF.Round(radius * 2 * Ppu * 0.9f));
                draws.Add(Sprite(CreatureArt.Shadow(shadowWidth), 0, -feet + 1f / Ppu, 0.5f, 0.5f, -30));
                draws.Add(Sprite(body, offsetX, -feet + offsetY, pivotX, pivotY, order, left));
                if (FlashTime > 0) draws.Add(Sprite(body.Silhouette(), offsetX, -feet + offsetY, pivotX, pivotY, order + 1, left, tint: new Rgba(255, 255, 255, 217)));
                LungeTime = MathF.Max(0, LungeTime - deltaTime);
                Held(draws, offsetX, offsetY, feet, order);

                SwingTime = MathF.Max(0, SwingTime - deltaTime);
                FlashTime = MathF.Max(0, FlashTime - deltaTime);
                StrikeTime = MathF.Max(0, StrikeTime - deltaTime);
                CastTime = MathF.Max(0, CastTime - deltaTime);
                HurtTime = MathF.Max(0, HurtTime - deltaTime);
                MotionTime = MathF.Max(0, MotionTime - deltaTime);
                if (MotionTime <= 0) Motion = Motion.None;
                return draws;
            }

            // WorldView.ShowWeapon: the bottle or food at the drinking hand.
            void Held(List<Draw> draws, float offsetX, float offsetY, float feet, int order)
            {
                if (!(Motion == Motion.Drink && MotionTime > 0 && Holding != null)) return;
                var (look, left) = Sectors[SectorOf(Facing)];
                int frame = HeroArt.FrameAt(HeroMove.Drink, HeroWeapon.None, MotionLength - MotionTime);
                var joints = HeroArt.JointsOf(look, HeroMove.Drink, frame, HeroGear.None);
                float x = (joints.RightX - HeroArt.FeetX) / Ppu, y = (HeroArt.FeetY - joints.RightY) / Ppu;
                float tip = joints.RightAngle - 90;
                draws.Add(Sprite(Holding, (left ? -x : x) + offsetX, -feet + y + 2f / Ppu + offsetY, 0.5f, 0.5f, joints.RightInFront ? order + 2 : order - 1,
                    left, left ? -tip : tip, 0.55f, 0.55f));
            }
        }

        // ---- A boss, as WorldView draws one: its state from the snapshots, the strike after an attack lands ----

        sealed class Boss
        {
            public string Id;
            public float Radius;
            public Vec2 Facing = new Vec2(0, -1);
            public BossState State = BossState.Recover;
            public bool Moving;
            public float StrikeTime, LungeTime;
            public Vec2 Lunge;

            public void Attack()
            {
                LungeTime = LungeSeconds;
                Lunge = Facing;
                StrikeTime = StrikeSeconds;
            }

            public List<Draw> Frame(float time, float deltaTime)
            {
                float feet = Radius * 0.8f;
                var draws = new List<Draw>();
                int frame = (int)MathF.Floor(time * (Moving ? 4 : 1.5f)) % CreatureArt.IdleFrames;
                var (view, turned) = BossSectors[SectorOf(Facing)];
                var pose = StrikeTime > 0 ? BossPose.Strike
                    : State == BossState.Telegraph ? BossPose.Windup
                    : State == BossState.Charge ? BossPose.Charge
                    : State == BossState.Roar ? BossPose.Roar
                    : BossPose.Idle;
                var body = CreatureArt.Boss(Id, BossColor, frame, view, pose);
                // The glow WorldView lays over a boss for its state, and the roar's pulse.
                Rgba? glow = State switch
                {
                    BossState.Telegraph => new Rgba(255, 255, 255, (int)(255 * (0.25f + 0.2f * MathF.Sin(time * 20)))),
                    BossState.Charge => new Rgba(255, 153, 51, 128),
                    BossState.Roar => new Rgba(255, 77, 51, 115),
                    _ => null,
                };
                float scaleY = State == BossState.Roar ? 1 + 0.05f * MathF.Sin(time * 30) : 1;
                float lean = LungeTime > 0 ? MathF.Sin(LungeTime / LungeSeconds * MathF.PI) * LungeDistance : 0;
                float x = Lunge.X * lean, y = -feet + Lunge.Y * lean;
                int shadowWidth = Math.Max(6, (int)MathF.Round(Radius * 2 * Ppu * 0.9f));
                draws.Add(Sprite(CreatureArt.Shadow(shadowWidth), 0, -feet + 1f / Ppu, 0.5f, 0.5f, -30));
                draws.Add(Sprite(body, x, y, 0.5f, 0, 10000, turned, scaleY: scaleY));
                if (glow != null) draws.Add(Sprite(body.Silhouette(), x, y, 0.5f, 0, 10001, turned, scaleY: scaleY, tint: glow));
                LungeTime = MathF.Max(0, LungeTime - deltaTime);
                StrikeTime = MathF.Max(0, StrikeTime - deltaTime);
                return draws;
            }
        }

        static readonly Rgba Tunic = Rgba.Hex("#3F7FD8");
        static readonly Rgba BossColor = Rgba.Hex("#8C7A6B");

        static int Ticks(float seconds) => (int)MathF.Round(seconds / Step);

        static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);

        // ---- The pictures ----

        // One boss's motions alone (Program's --only).
        public static bool WriteOnly(string folder, string name)
        {
            var arena = TileArt.Ground(TileArt.Index(GroundKind.Arena, 0, 0));
            switch (name)
            {
                case "spider":
                    Spider(folder, arena);
                    return true;
                case "knight":
                    Knight(Path.Combine(folder, "knight.gif"), arena);
                    return true;
                case "samurai":
                    Samurai(folder, arena);
                    return true;
                case "vein_eater":
                    VeinEater(folder, arena);
                    return true;
                case "warden":
                    Warden(folder, arena);
                    return true;
                case "antlion":
                    Antlion(folder, arena);
                    return true;
                case "serpent":
                    Serpent(folder, arena);
                    return true;
                case "titan":
                    Titan(folder, arena);
                    return true;
                case "voidlord":
                    VoidLord(folder, arena);
                    return true;
                case "wraith":
                    CrownWraith(folder, arena);
                    return true;
                case "crystal_queen":
                    CrystalQueen(folder, arena);
                    return true;
                case "general":
                    General(folder, arena);
                    return true;
                case "entrances":
                    Entrances(folder, arena);
                    return true;
                case "hero":
                    return HeroPreview.Write(folder, TileArt.Ground(TileArt.Index(GroundKind.Floor, 0, 0))) == 0;
                default:
                    Console.Error.WriteLine($"--only {name}: general, warden, antlion, crystal_queen, spider, knight, samurai, vein_eater, hero, entrances or arenas");
                    return false;
            }
        }

        public static void Write(string folder, LootData loot, MonsterData monsters, NpcData npcs)
        {
            Directory.CreateDirectory(folder);
            var sword = loot.Bases.First(b => b.Id == "iron_sword");
            var bow = loot.Bases.First(b => b.Id == "iron_bow");
            var staff = loot.Bases.First(b => b.Id == "iron_staff");
            var potion = ItemArt.Consumable(loot.Consumables.First(c => c.Id == "healing_potion"));
            var food = ItemArt.Consumable(loot.Consumables.First(c => c.Id == "grilled_fish"));
            var floor = TileArt.Ground(TileArt.Index(GroundKind.Floor, 0, 0));
            var arena = TileArt.Ground(TileArt.Index(GroundKind.Arena, 0, 0));

            PlayerTurn(Path.Combine(folder, "player_turn.gif"), sword, floor);
            PlayerMotions(Path.Combine(folder, "player_motions.gif"), sword, bow, staff, potion, food, floor);
            Bosses(Path.Combine(folder, "bosses.gif"), arena);
            VeinEater(folder, arena);
            Samurai(folder, arena);
            Knight(Path.Combine(folder, "knight.gif"), arena);
            Spider(folder, arena);
            Warden(folder, arena);
            Antlion(folder, arena);
            General(folder, arena);
            Entrances(folder, arena);
            Critters(Path.Combine(folder, "monsters.gif"), monsters, floor);
            People(Path.Combine(folder, "people.gif"), npcs, floor);
            StoryPeople(Path.Combine(folder, "story_people.gif"), floor);
            Animals(Path.Combine(folder, "animals.gif"), floor);
            Decor(Path.Combine(folder, "decor.gif"), sword, floor);
            Standing(Path.Combine(folder, "structures.gif"), sword);
            Machines(Path.Combine(folder, "machines.gif"), sword);
        }

        // Machines standing as blocks (2026-11-11, PropArt.Raised): a drill turning its bit, a turret sweeping, a
        // generator burning and the others, their parts on their tops as WorldView.DrawMachines places them, and a
        // player walking round them, in front and behind.
        static void Machines(string path, ItemBase sword)
        {
            var walker = new Player { Weapon = sword, Facing = new Vec2(1, 0) };
            var row = new (TileType Type, int X, int Y)[]
            {
                (TileType.Drill, -3, -1), (TileType.Smelter, -2, -1), (TileType.Generator, -1, -1), (TileType.Turret, 0, -1), (TileType.ArcFurnace, 1, -1),
                (TileType.Assembler, 2, -1), (TileType.Keg, -3, 1), (TileType.PreservesJar, -2, 1), (TileType.Coop, -1, 1), (TileType.Barn, 0, 1),
                (TileType.AlchemyTable, 1, 1), (TileType.TeslaTower, 2, 1),
            };
            var corners = new[] { new Vec2(-3.9f, -1.6f), new Vec2(3.4f, -1.6f), new Vec2(3.4f, 0.5f), new Vec2(-3.9f, 0.5f) };
            float perimeter = 0;
            for (int i = 0; i < 4; i++) perimeter += (corners[(i + 1) % 4] - corners[i]).Length;
            const float seconds = 9;
            Play(path, 1, 1, 160, 112, 3, 0.5f, seconds, TileArt.Object(TileType.StoneFloor), (column, r, time, step) =>
            {
                var draws = new List<Draw>();
                foreach (var (type, x, y) in row)
                {
                    int body = 10000 - y * 10;
                    draws.Add(Sprite(PropArt.Prop(type), x + 0.5f, y, 0.5f, 0, body));
                    float top = y + 0.5f + PropArt.LiftOf(type) / (float)TileArt.Size;
                    if (type == TileType.Drill) draws.Add(Sprite(ItemArt.DrillBit, x + 0.5f, top, 0.5f, 0.5f, body + 1, angle: time * 360 % 360));
                    if (type == TileType.Turret) draws.Add(Sprite(ItemArt.TurretBarrel, x + 0.5f, top, 0.5f, 0.5f, body + 1, angle: 90 + 60 * MathF.Sin(time * 2)));
                    if (type == TileType.Generator)
                        draws.Add(Sprite(ItemArt.Flame((int)(time * 8) % ItemArt.FlameFrames), x + 0.5f, top, 0.5f, 0.5f, body + 1));
                }
                float along = time / seconds * perimeter;
                var at = corners[0];
                var facing = new Vec2(1, 0);
                for (int i = 0; i < 4; i++)
                {
                    var from = corners[i];
                    var to = corners[(i + 1) % 4];
                    float length = (to - from).Length;
                    if (along <= length)
                    {
                        facing = (to - from) * (1 / length);
                        at = from + facing * along;
                        break;
                    }
                    along -= length;
                }
                walker.Facing = facing;
                walker.Moving = true;
                int lift = -(int)MathF.Round(at.Y * 10);
                foreach (var d in walker.Frame(time, step))
                {
                    var moved = d;
                    moved.X += at.X;
                    moved.Y += at.Y;
                    if (moved.Order > 0) moved.Order += lift;
                    draws.Add(moved);
                }
                return draws;
            });
        }

        // Structures standing on the floor (2026-11-10, PropArt): a player walks round a cottage, in front of it and
        // then behind it, where the roof hides them. Props sort as WorldView.DrawProps does (10000 - y*10 from the
        // bottom edge of the anchor tile) and people as WorldView.Place (10000 - y*10 from their centre).
        static void Standing(string path, ItemBase sword)
        {
            var walker = new Player { Weapon = sword, Facing = new Vec2(1, 0) };
            var props = new (TileType Type, int X, int Y)[]
            {
                (TileType.Cottage, -2, 0), (TileType.LampPost, -4, 1), (TileType.Barrel, 3, 0), (TileType.Crates, 3, 1),
                (TileType.Flowerbed, -4, -1), (TileType.Bench, 3, 3), (TileType.MushroomTree, -5, 3),
            };
            // The way round: along the front, up the right side, along the back, down the left side.
            var corners = new[] { new Vec2(-2.6f, -0.9f), new Vec2(2.6f, -0.9f), new Vec2(2.6f, 3.6f), new Vec2(-2.6f, 3.6f) };
            float perimeter = 0;
            for (int i = 0; i < 4; i++) perimeter += (corners[(i + 1) % 4] - corners[i]).Length;
            const float seconds = 8;
            Play(path, 1, 1, 160, 112, 3, 5f / 7, seconds, TileArt.Object(TileType.StoneFloor), (column, row, time, step) =>
            {
                var draws = new List<Draw>();
                foreach (var (type, x, y) in props)
                {
                    int w = Structures.Footprint(type).W;
                    draws.Add(Sprite(PropArt.Prop(type), x + w / 2f, y, 0.5f, 0, 10000 - y * 10));
                }
                float along = time / seconds * perimeter;
                var at = corners[0];
                var facing = new Vec2(1, 0);
                for (int i = 0; i < 4; i++)
                {
                    var from = corners[i];
                    var to = corners[(i + 1) % 4];
                    float length = (to - from).Length;
                    if (along <= length)
                    {
                        facing = (to - from) * (1 / length);
                        at = from + facing * along;
                        break;
                    }
                    along -= length;
                }
                walker.Facing = facing;
                walker.Moving = true;
                int lift = -(int)MathF.Round(at.Y * 10);
                foreach (var d in walker.Frame(time, step))
                {
                    var moved = d;
                    moved.X += at.X;
                    moved.Y += at.Y;
                    // The foot shadow stays under everything; the body and what it holds sort by where they stand.
                    if (moved.Order > 0) moved.Order += lift;
                    draws.Add(moved);
                }
                return draws;
            });
        }

        // A room (2026-11-09): a back wall hung with tapestries and shields, the three rugs on the floor, and a door in
        // the right wall that swings open as a player walks out through it and shuts behind them (WorldView.SwingDoors).
        static void Decor(string path, ItemBase sword, PixelImage floor)
        {
            var walker = new Player { Weapon = sword, Facing = new Vec2(1, 0) };
            var rock = TileArt.Ground(TileArt.Index(GroundKind.Rock, 0, 0));
            var back = new[] { TileType.TapestryWall, TileType.ShieldWall, TileType.TapestryWall, TileType.ShieldWall, TileType.TapestryWall };
            var rugs = new[] { TileType.RedCarpet, TileType.BlueCarpet, TileType.YellowCarpet };
            const float seconds = 6;
            Play(path, 1, 1, 128, 80, 5, 0.5f, seconds, floor, (column, row, time, step) =>
            {
                var draws = new List<Draw>();
                for (int i = 0; i < back.Length; i++) draws.Add(Sprite(TileArt.Object(back[i]), -2.5f + i, 1.5f, 0.5f, 0.5f, 0));
                for (int x = 0; x < 5; x++)
                {
                    for (int y = 0; y < 2; y++) draws.Add(Sprite(TileArt.Object(rugs[(x + y) % 3]), -2.5f + x, 0.5f - y, 0.5f, 0.5f, -1));
                }
                // The right wall: rock above and below the door.
                draws.Add(Sprite(rock, 2.5f, 1.5f, 0.5f, 0.5f, 0));
                draws.Add(Sprite(rock, 2.5f, -0.5f, 0.5f, 0.5f, 0));
                // Walking right along y = 0.5 from the left of the room and out through the door.
                float t = time % seconds;
                // Out of sight past the right edge for the last second, the door shut behind them.
                float x0 = -3f + MathF.Min(t, 5) * 1.6f;
                walker.Moving = true;
                bool open = MathF.Abs(x0 - 2.5f) <= 1.05f;
                // The door stands in a north-south wall (PropArt.Door): its leaf swings east while someone passes.
                var door = PropArt.Door(PropArt.DoorShape(false, open, false));
                draws.Add(Sprite(door, 2.5f, 0f, 8f / door.Width, 0f, 0));
                foreach (var d in walker.Frame(time, step))
                {
                    var moved = d;
                    moved.X += x0;
                    moved.Y += 0.5f;
                    draws.Add(moved);
                }
                return draws;
            });
        }

        // The coop, barn and fold with their animals wandering in front as WorldView.DrawChickens moves them, now and
        // then pecking or grazing (2026-11-09), and the iron wall beside a stone one.
        static void Animals(string path, PixelImage floor)
        {
            var houses = new[] { TileType.Coop, TileType.Barn, TileType.Fold };
            // The fifth: a fold opening into a fenced pen (World.Grazes), its sheep roaming the pen as WorldView does.
            var pen = new List<(int X, int Y)>();
            for (int y = 0; y >= -1; y--) for (int x = -1; x <= 1; x++) pen.Add((x, y));
            Play(path, 5, 1, 64, 76, 4, 0.5f, 8f, floor, (column, row, time, step) =>
            {
                if (column == 4)
                {
                    var penned = new List<Draw> { Sprite(TileArt.Object(TileType.Fold), 0, 1, 0.5f, 0.5f, 0) };
                    foreach (int x in new[] { -2, -1, 1, 2 }) penned.Add(Sprite(TileArt.Object(TileType.Fence), x, 1, 0.5f, 0.5f, 0));
                    for (int y = 0; y >= -1; y--) foreach (int x in new[] { -2, 2 }) penned.Add(Sprite(TileArt.Object(TileType.Fence), x, y, 0.5f, 0.5f, 0));
                    for (int x = -2; x <= 2; x++) penned.Add(Sprite(TileArt.Object(TileType.Fence), x, -2, 0.5f, 0.5f, 20));
                    for (int i = 0; i < 2; i++)
                    {
                        float leg = time / 5f + i * 0.37f;
                        int k = (int)MathF.Floor(leg);
                        float f = Math.Clamp((leg - k) * 1.6f, 0, 1);
                        f = f * f * (3 - 2 * f);
                        var from = pen[(i * 7 + k * 5) % pen.Count];
                        var to = pen[(i * 7 + (k + 1) * 5) % pen.Count];
                        float x = from.X + (to.X - from.X) * f, y = from.Y + (to.Y - from.Y) * f - 0.25f;
                        int frame = leg - k > 0.65f ? 1 : 0;
                        penned.Add(Sprite(ItemArt.Sheep(frame), x, y, 0.5f, 0, 10 - (int)(y * 10), flip: to.X >= from.X));
                    }
                    return penned;
                }
                if (column == 3)
                {
                    return new List<Draw>
                    {
                        Sprite(TileArt.Object(TileType.IronWall), -0.55f, 0.3f, 0.5f, 0.5f, 0),
                        Sprite(TileArt.Ground(TileArt.Index(GroundKind.Rock, 0, 0)), 0.55f, 0.3f, 0.5f, 0.5f, 0),
                        Sprite(TileArt.Cracks(2), -0.55f, 0.3f, 0.5f, 0.5f, 1),
                    };
                }
                var kind = houses[column];
                bool big = kind != TileType.Coop;
                int animals = kind == TileType.Coop ? 4 : kind == TileType.Barn ? 2 : 3;
                var draws = new List<Draw> { Sprite(TileArt.Object(kind), 0, 0.9f, 0.5f, 0.5f, 0) };
                for (int i = 0; i < animals; i++)
                {
                    float t = time * 0.45f + i * 1.7f + column * 0.3f;
                    if (big) t *= 0.6f;
                    float x = MathF.Sin(t) * (big ? 1.4f : 1.1f);
                    float y = -0.4f + MathF.Sin(t * 1.9f + i) * 0.3f;
                    int frame = MathF.Sin(t * 3.1f) > 0.6f ? 1 : 0;
                    var image = kind == TileType.Barn ? ItemArt.Cow(frame) : kind == TileType.Fold ? ItemArt.Sheep(frame) : ItemArt.Chicken(frame);
                    draws.Add(Sprite(image, x, y, 0.5f, 0, 10 - (int)(y * 10), flip: MathF.Cos(t) > 0));
                }
                return draws;
            });
        }

        // The people of the story in each look (Docs/Story.md, 2026-11-10), breathing and blinking; two loops.
        static void StoryPeople(string path, PixelImage floor)
        {
            var colors = new[] { "#E8C860", "#4A7AD8", "#8A6A4A", "#B84AC8", "#6A3A8A", "#5A7AB8", "#C85A6A", "#9A5AE0" };
            Play(path, PeopleArt.Looks.Length, 1, 22, 26, 5, 0.72f, 2 * PeopleArt.Frames / PeopleArt.FramesPerSecond, floor, (column, row, time, step) =>
            {
                int frame = (int)MathF.Floor(time * PeopleArt.FramesPerSecond) % PeopleArt.Frames;
                return new List<Draw> { Sprite(PeopleArt.Look(PeopleArt.Looks[column], Rgba.Hex(colors[column]), frame), 0, -0.2f, 0.5f, 0, 10) };
            });
        }

        // Each person at their stall as WorldView draws them (2026-11-09): the stall, the person standing in it, the
        // counter over their legs and the awning on the tile above over their head; two loops.
        static void People(string path, NpcData npcs, PixelImage floor)
        {
            var list = npcs.Npcs.ToList();
            var counter = TileArt.MerchantCounter;
            Play(path, list.Count, 1, 26, 44, 5, 0.72f, 2 * PeopleArt.Frames / PeopleArt.FramesPerSecond, floor, (column, row, time, step) =>
            {
                var npc = list[column];
                int frame = (int)MathF.Floor(time * PeopleArt.FramesPerSecond) % PeopleArt.Frames;
                var person = PeopleArt.Person(npc.Id, Rgba.Hex(npc.Color), frame) ?? HeroArt.Figure(HeroArt.Draw(Look.Down, HeroMove.Stand, 0, HeroGear.None, Rgba.Hex(npc.Color)));
                return new List<Draw>
                {
                    Sprite(TileArt.Object(npc.Tile), 0, 0, 0.5f, 0.5f, 0),
                    Sprite(person, 0, -0.2f, 0.5f, 0, 10),
                    Sprite(counter, 0, 0, 0.5f, 0.5f, 12),
                    Sprite(TileArt.Awning(npc.Tile), 0, 1, 0.5f, 0.5f, 13),
                };
            });
        }

        // ---- A monster (2026-11-09), as WorldView draws one: two looks flipped for eight ways, and a pose ----

        sealed class Critter
        {
            public string Id;
            public Rgba Color;
            public float Radius;
            public int Seed;
            public Vec2 Facing = new Vec2(1, 0);
            public bool Moving;
            public EnemyState State;
            public float StrikeTime, LungeTime, HurtTime, FlashTime, KnockTime;
            public Vec2 Lunge, Knock;

            public void Attack()
            {
                LungeTime = LungeSeconds;
                Lunge = Facing;
                StrikeTime = StrikeSeconds;
            }

            public void Hit()
            {
                FlashTime = FlashSeconds;
                HurtTime = HurtSeconds;
                Knock = new Vec2(-Facing.X, -Facing.Y);
                KnockTime = KnockSeconds;
            }

            public List<Draw> Frame(float time, float deltaTime)
            {
                float feet = Radius * 0.8f;
                var draws = new List<Draw>();
                int frame = (int)MathF.Floor(time * (Moving ? 6 : 3) + Seed * 0.37f) % CreatureArt.IdleFrames;
                int sector = SectorOf(Facing);
                var view = sector == 1 || sector == 2 || sector == 3 ? MonsterView.Back : MonsterView.Side;
                bool left = Facing.X < 0;
                var pose = HurtTime > 0 ? MonsterPose.Hurt : StrikeTime > 0 ? MonsterPose.Strike : State == EnemyState.Windup ? MonsterPose.Windup : MonsterPose.Idle;
                var body = CreatureArt.Monster(Id, Color, frame, view, pose);
                float lean = LungeTime > 0 ? MathF.Sin(LungeTime / LungeSeconds * MathF.PI) * LungeDistance : 0;
                float knock = KnockTime > 0 ? MathF.Sin(KnockTime / KnockSeconds * MathF.PI) * LungeDistance : 0;
                float x = Lunge.X * lean + Knock.X * knock, y = -feet + Lunge.Y * lean + Knock.Y * knock;
                float scaleY = State == EnemyState.Windup ? 1 + 0.06f * MathF.Sin(time * 30) : 1;
                int shadowWidth = Math.Max(6, (int)MathF.Round(Radius * 2 * Ppu * 0.9f));
                draws.Add(Sprite(CreatureArt.Shadow(shadowWidth), 0, -feet + 1f / Ppu, 0.5f, 0.5f, -30));
                draws.Add(Sprite(body, x, y, 0.5f, 0, 10000, left, scaleY: scaleY));
                // The red glow of a wind-up, and the white flash of a hit.
                if (State == EnemyState.Windup)
                    draws.Add(Sprite(body.Silhouette(), x, y, 0.5f, 0, 10001, left, scaleY: scaleY, tint: new Rgba(255, 77, 51, (int)(255 * (0.35f + 0.25f * MathF.Sin(time * 30))))));
                if (FlashTime > 0) draws.Add(Sprite(body.Silhouette(), x, y, 0.5f, 0, 10002, left, tint: new Rgba(255, 255, 255, 217)));
                LungeTime = MathF.Max(0, LungeTime - deltaTime);
                StrikeTime = MathF.Max(0, StrikeTime - deltaTime);
                HurtTime = MathF.Max(0, HurtTime - deltaTime);
                FlashTime = MathF.Max(0, FlashTime - deltaTime);
                KnockTime = MathF.Max(0, KnockTime - deltaTime);
                return draws;
            }
        }

        // Every monster, seven a row: a second walking right, a second walking away (its back), half a second walking
        // left, a wind-up of 0.6 seconds and the strike, then a hit; 4.8 seconds a loop.
        static void Critters(string path, MonsterData monsters, PixelImage floor)
        {
            var list = monsters.Monsters.ToList();
            const int columns = 7;
            int rows = (list.Count + columns - 1) / columns;
            var critters = list.Select((m, i) => new Critter { Id = m.Id, Color = Rgba.Hex(m.Color), Radius = m.Radius, Seed = i }).ToList();
            Play(path, columns, rows, 26, 22, 4, 0.7f, 4.8f, floor, (column, row, time, step) =>
            {
                int index = row * columns + column;
                if (index >= critters.Count) return null;
                var c = critters[index];
                int tick = Ticks(time);
                c.Moving = time < 2.6f;
                c.Facing = time < 1.0f ? new Vec2(1, 0) : time < 2.0f ? new Vec2(0, 1) : new Vec2(-1, 0);
                c.State = time >= 2.6f && time < 3.2f ? EnemyState.Windup : EnemyState.Chase;
                if (tick == Ticks(3.2f)) c.Attack();
                if (tick == Ticks(3.8f)) c.Hit();
                return c.Frame(time, step);
            });
        }

        // Plays cells side by side for so long, each cell's actor stepping every frame.
        static void Play(string path, int columns, int rows, int cellWidth, int cellHeight, int scale, float centreY, float seconds, PixelImage tile,
            Func<int, int, float, float, List<Draw>> frameOf)
        {
            int width = columns * cellWidth * scale;
            int height = rows * cellHeight * scale;
            var frames = new List<(Rgba[], int)>();
            int count = (int)MathF.Round(seconds / Step);
            for (int tick = 0; tick < count; tick++)
            {
                float time = tick * Step;
                var pixels = new Rgba[width * height];
                for (int row = 0; row < rows; row++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        var cell = new Cell(pixels, width, column * cellWidth * scale, row * cellHeight * scale, cellWidth * scale, cellHeight * scale, scale, centreY);
                        cell.Floor(tile);
                        var draws = frameOf(column, row, time, Step);
                        if (draws != null) cell.Render(draws);
                    }
                }
                // A dark line between cells.
                for (int row = 1; row < rows; row++) for (int x = 0; x < width; x++) pixels[row * cellHeight * scale * width + x] = Line;
                for (int column = 1; column < columns; column++) for (int y = 0; y < height; y++) pixels[y * width + column * cellWidth * scale] = Line;
                frames.Add((pixels, (int)MathF.Round(Step * 100)));
            }
            Gif.Save(path, width, height, frames);
        }

        static readonly Rgba Line = Rgba.Hex("#0A0A0F");

        // The eight ways round a compass: two seconds walking, two standing; in the middle a player turns, 0.4
        // seconds a way.
        static void PlayerTurn(string path, ItemBase sword, PixelImage floor)
        {
            // Compass cells: right, up-right, up, ... as grid places.
            var places = new (int Column, int Row)[] { (2, 1), (2, 0), (1, 0), (0, 0), (0, 1), (0, 2), (1, 2), (2, 2) };
            var players = new Player[3, 3];
            for (int sector = 0; sector < 8; sector++)
                players[places[sector].Column, places[sector].Row] = new Player { Facing = Way(sector), Weapon = sword };
            var turner = new Player { Weapon = sword };
            players[1, 1] = turner;
            Play(path, 3, 3, 32, 32, 5, 0.55f, 4f, floor, (column, row, time, step) =>
            {
                var player = players[column, row];
                if (player == turner) player.Facing = Way((6 + (int)(time / 0.4f)) % 8);
                else player.Moving = time < 2;
                return player.Frame(time, step);
            });
        }

        // A row a motion, a column a way faced. Each starts at 0.3 seconds into a 1.6-second loop; the sword strikes
        // its three steps 0.4 seconds apart.
        static void PlayerMotions(string path, ItemBase sword, ItemBase bow, ItemBase staff, PixelImage potion, PixelImage food, PixelImage floor)
        {
            int[] ways = { 6, 7, 0, 1, 2 };
            var weapons = new[] { sword, bow, staff, sword, sword, staff, sword, staff, sword };
            const int motions = 9;
            var players = new Player[ways.Length, motions];
            for (int column = 0; column < ways.Length; column++)
                for (int row = 0; row < motions; row++)
                    players[column, row] = new Player { Facing = Way(ways[column]), Weapon = weapons[row] };
            const float loop = 1.6f;
            Play(path, ways.Length, motions, 40, 34, 4, 0.55f, loop * 2, floor, (column, row, time, step) =>
            {
                var player = players[column, row];
                // On the frame that a moment of the loop falls on.
                bool At(float moment) => Ticks(time) % Ticks(loop) == Ticks(moment);
                if (row == 0)
                {
                    if (At(0.3f)) player.Attack(0, BasicAttackKind.Swing);
                    if (At(0.7f)) player.Attack(1, BasicAttackKind.Swing);
                    if (At(1.1f)) player.Attack(2, BasicAttackKind.Swing);
                }
                else if (At(0.3f))
                {
                    switch (row)
                    {
                        case 1: player.Attack(0, BasicAttackKind.Arrow); break;
                        case 2: player.Attack(0, BasicAttackKind.Bolt); break;
                        case 3: player.Drink(potion); break;
                        case 4: player.Drink(food); break;
                        case 5: player.Projectile(); break;
                        case 6: player.Nova(); break;
                        case 7: player.Buff(); break;
                        case 8: player.Hit(new Vec2(-player.Facing.X, -player.Facing.Y)); break;
                    }
                }
                return player.Frame(time, step);
            });
        }

        // The vein eater's motions (2026-11-13, VeinEaterArt), each as WorldView plays it (AnimateVeinEater): walk; claw;
        // rock throw; tunnel rush; burrow and burst up; cave-in; drill spikes; spin; quake; roar. Written with every frame
        // in strips and a continuity report (MotionCheck): the two drill arms are tracked.
        static void VeinEater(string folder, PixelImage arena)
        {
            MotionCheck.Step S(VeinPose pose, int frame, float seconds, int phase = 1, bool rage = false, MotionCheck.Kind kind = MotionCheck.Kind.Normal) => new MotionCheck.Step
            {
                Label = $"{pose}{frame}", Seconds = seconds, Kind = kind,
                Draw = view => VeinEaterArt.Draw(view, pose, frame, phase, rage),
                Measure = view =>
                {
                    var j = VeinEaterArt.JointsOf(view, pose, frame);
                    return new MotionCheck.Measure { Points = new[] { (j.AX, j.AY), (j.BX, j.BY) }, Top = j.Top, Bottom = j.Bottom };
                },
            };
            IEnumerable<MotionCheck.Step> Run(VeinPose pose, float seconds, int phase = 1, MotionCheck.Kind kind = MotionCheck.Kind.Normal, bool backward = false)
            {
                var frames = Enumerable.Range(0, VeinEaterArt.FramesOf(pose));
                return (backward ? frames.Reverse() : frames).Select(f => S(pose, f, seconds, phase, false, kind));
            }
            IEnumerable<MotionCheck.Step> Blow(VeinPose pose, int phase = 1, bool fromStrike = false) =>
                Enumerable.Range(fromStrike ? VeinEaterArt.StrikeFrame(pose) : 0, VeinEaterArt.FramesOf(pose) - (fromStrike ? VeinEaterArt.StrikeFrame(pose) : 0))
                    .Select(f => S(pose, f, VeinEaterArt.FrameSeconds(pose, f), phase, false,
                        f == VeinEaterArt.StrikeFrame(pose) ? (fromStrike ? MotionCheck.Kind.Cut : MotionCheck.Kind.Strike) : VeinEaterArt.Swinging(pose, f) ? (pose == VeinPose.Rise ? MotionCheck.Kind.Air : MotionCheck.Kind.Swing) : MotionCheck.Kind.Normal));
            IEnumerable<MotionCheck.Step> Rest(int phase = 1) => new[] { S(VeinPose.Idle, 0, 0.4f, phase) };
            // Each frame for as long as it is shown; where his weight drops or he is thrown, as fast as a blow.
            IEnumerable<MotionCheck.Step> Own(VeinPose pose) => Enumerable.Range(0, VeinEaterArt.FramesOf(pose)).Select(f => S(pose, f, VeinEaterArt.FrameSeconds(pose, f), 1, false,
                pose == VeinPose.Flinch && f == 0 ? MotionCheck.Kind.Strike : pose == VeinPose.Flinch || pose == VeinPose.Turn || pose == VeinPose.Fall && f <= VeinEaterArt.FallDrops + 1 || pose == VeinPose.Broken && f <= VeinEaterArt.BrokenLands ? MotionCheck.Kind.Swing : MotionCheck.Kind.Normal));
            MotionCheck.Step Hidden(MotionCheck.Step step, int i)
            {
                if (i == 0) step.Kind = MotionCheck.Kind.Cut;
                return step;
            }
            var rows = new[]
            {
                Run(VeinPose.Walk, 0.07f).Concat(Run(VeinPose.Walk, 0.07f)),
                Rest().Concat(Run(VeinPose.Rear, 0.06f)).Concat(Blow(VeinPose.Swipe)).Concat(Rest()),
                Rest().Concat(Run(VeinPose.Lift, 0.07f)).Concat(Blow(VeinPose.Throw)).Concat(Rest()),
                Rest().Concat(Run(VeinPose.Crouch, 0.08f)).Concat(Run(VeinPose.Rush, 0.05f)).Concat(Run(VeinPose.Rush, 0.05f))
                    .Concat(Run(VeinPose.Crouch, 0.03f, backward: true)).Concat(Rest()),
                Rest().Concat(Run(VeinPose.Sink, 0.1f, kind: MotionCheck.Kind.Air)).Concat(Blow(VeinPose.Rise)).Concat(Rest()),
                Rest(2).Concat(Run(VeinPose.Slam, 0.1f, 2)).Concat(Blow(VeinPose.Pound, 2)).Concat(Rest(2)),
                Rest(2).Concat(Run(VeinPose.Plunge, 0.08f, 2)).Concat(new[] { S(VeinPose.Plunge, VeinEaterArt.FramesOf(VeinPose.Plunge) - 1, 0.3f, 2) })
                    .Concat(Run(VeinPose.Plunge, 0.05f, 2, backward: true)).Concat(Rest(2)),
                Rest(2).Concat(Run(VeinPose.Curl, 0.07f, 2)).Concat(new[] { S(VeinPose.Curl, VeinEaterArt.FramesOf(VeinPose.Curl) - 1, 0.6f, 2) })
                    .Concat(Run(VeinPose.Curl, 0.04f, 2, backward: true)).Concat(Rest(2)),
                Rest(3).Concat(Run(VeinPose.Leap, 0.08f, 3, MotionCheck.Kind.Air)).Concat(Blow(VeinPose.Pound, 3, fromStrike: true)).Concat(Rest(3)),
                Rest(3).Concat(Enumerable.Range(0, VeinEaterArt.RoarRise).Select(f => S(VeinPose.Roar, f, 0.08f, 3)))
                    .Concat(Enumerable.Range(VeinEaterArt.RoarRise, 4).Select(f => S(VeinPose.Roar, f, 0.1f, 3))),
                // The entrance (arenas.csv, 3.2 s): asleep under its mound, then up through the floor.
                new[] { S(VeinPose.Emerge, 0, 0.6f) }.Concat(Enumerable.Range(0, VeinEaterArt.FramesOf(VeinPose.Emerge))
                    .Select(f => S(VeinPose.Emerge, f, 3.2f / VeinEaterArt.EmergeFrames, 1, false, VeinEaterArt.Emerging(f) ? MotionCheck.Kind.Air : MotionCheck.Kind.Normal))).Concat(Rest()),
                // Under the floor most of the time (out of sight at both ends of it), and out of breath where he comes out (2026-12-24).
                Rest().Concat(Run(VeinPose.Sink, 0.1f, kind: MotionCheck.Kind.Air)).Concat(Run(VeinPose.Dig, 0.08f).Select(Hidden)).Concat(Run(VeinPose.Dig, 0.08f)).Concat(Blow(VeinPose.Rise).Select(Hidden)).Concat(Rest()),
                Rest().Concat(Run(VeinPose.Pant, 0.18f)).Concat(Run(VeinPose.Pant, 0.18f)).Concat(Rest()),
                // Broken by a finisher that struck nobody: down, a breath there, and up again at the end of it.
                Rest().Concat(Own(VeinPose.Broken)).Concat(Rest()),
                // Two breaths; a blow felt; the walk stopped, on the one foot and on the other; the turn to either side with the
                // leaning out of it after; his end.
                Run(VeinPose.Idle, 0.15f).Concat(Rest()),
                Rest().Concat(Own(VeinPose.Flinch)).Concat(Rest()),
                Own(VeinPose.Halt).Concat(Rest()),
                Own(VeinPose.Turn).Concat(Rest()),
                Rest().Concat(Own(VeinPose.Fall)),
            };
            MotionCheck.Write(folder, "vein_eater", new[] { "walk", "claw", "throw", "rush", "burrow", "cavein", "spikes", "spin", "quake", "roar", "enter", "dig", "pant", "broken", "idle", "flinch", "halt", "turn", "fall" },
                rows.Select(r => r.ToList()).ToArray(), arena, VeinEaterArt.Width, VeinEaterArt.Height, 8);
        }

        // The silk mother's motions (2026-11-13, SpiderArt), each as WorldView plays it (AnimateSpider): rest, the
        // wind-up through a telegraph, the blow with its swing in the telegraph's last moment, back to rest. A row each,
        // facing right and facing the viewer: walk; rear and bite; cock and stab; spin and shoot; crouch, run and skid;
        // gape and spit; up its thread and down; all eight legs up and down; screech; flinch; death. All eight feet, the
        // mouth and the abdomen are tracked (spider_continuity.txt). And every pose's key frame turned all eight ways
        // (spider_turn.png).
        static void Spider(string folder, PixelImage arena)
        {
            MotionCheck.Step S(SpiderPose pose, int frame, float seconds, int phase = 1, MotionCheck.Kind kind = MotionCheck.Kind.Normal) => new MotionCheck.Step
            {
                Label = $"{pose}{frame}", Seconds = seconds, Kind = kind,
                Draw = view => SpiderArt.Draw(view, pose, frame, phase),
                Measure = view =>
                {
                    var j = SpiderArt.JointsOf(view, pose, frame);
                    return new MotionCheck.Measure { Points = j.Feet.Concat(new[] { (j.MouthX, j.MouthY), (j.AbdomenX, j.AbdomenY) }).ToArray(), Top = j.Top, Bottom = j.Bottom };
                },
            };
            IEnumerable<MotionCheck.Step> Run(SpiderPose pose, float seconds, int phase = 1, MotionCheck.Kind kind = MotionCheck.Kind.Normal, int from = 0) =>
                Enumerable.Range(from, SpiderArt.FramesOf(pose) - from).Select(f => S(pose, f, seconds, phase, kind));
            IEnumerable<MotionCheck.Step> Blow(SpiderPose pose, int phase = 1, bool fromStrike = false) =>
                Enumerable.Range(fromStrike ? SpiderArt.StrikeFrame(pose) : 0, SpiderArt.FramesOf(pose) - (fromStrike ? SpiderArt.StrikeFrame(pose) : 0))
                    .Select(f => S(pose, f, SpiderArt.FrameSeconds(pose, f), phase,
                        f == SpiderArt.StrikeFrame(pose) ? (fromStrike ? MotionCheck.Kind.Cut : MotionCheck.Kind.Strike) : SpiderArt.Swinging(pose, f) ? MotionCheck.Kind.Swing : MotionCheck.Kind.Normal));
            IEnumerable<MotionCheck.Step> Rest(int phase = 1) => new[] { S(SpiderPose.Idle, 0, 0.4f, phase) };
            var rows = new[]
            {
                Run(SpiderPose.Walk, 0.04f).Concat(Run(SpiderPose.Walk, 0.04f)).Concat(Run(SpiderPose.Walk, 0.04f)),
                Run(SpiderPose.Idle, 0.175f).Concat(Run(SpiderPose.Idle, 0.175f)),
                Rest().Concat(Run(SpiderPose.Rear, 0.06f)).Concat(Blow(SpiderPose.Bite)).Concat(Rest()),
                Rest().Concat(Run(SpiderPose.Cock, 0.075f)).Concat(Blow(SpiderPose.Stab)).Concat(Rest()),
                Rest().Concat(Run(SpiderPose.Spin, 0.075f)).Concat(Blow(SpiderPose.Shoot)).Concat(Rest()),
                Rest().Concat(Run(SpiderPose.Crouch, 0.1f)).Concat(Run(SpiderPose.Spring, 0.025f, kind: MotionCheck.Kind.Swing)).Concat(Run(SpiderPose.Rush, 0.04f, kind: MotionCheck.Kind.Swing)).Concat(Run(SpiderPose.Rush, 0.04f, kind: MotionCheck.Kind.Swing))
                    .Concat(Run(SpiderPose.Skid, 0.05f, from: 1)).Concat(Rest()),
                Rest(2).Concat(Run(SpiderPose.Gape, 0.07f, 2)).Concat(Blow(SpiderPose.Spit, 2)).Concat(Rest(2)),
                Rest(2).Concat(Run(SpiderPose.Gather, 0.1f, 2)).Concat(Run(SpiderPose.Rise, 0.035f, 2, MotionCheck.Kind.Air))
                    .Concat(new[] { S(SpiderPose.Rise, SpiderArt.FramesOf(SpiderPose.Rise) - 1, 0.4f, 2) })
                    .Concat(Blow(SpiderPose.Land, 2, fromStrike: true)).Concat(Rest(2)),
                Rest(3).Concat(Run(SpiderPose.Splay, 0.12f, 3)).Concat(Blow(SpiderPose.Slam, 3)).Concat(Rest(3)),
                Rest(3).Concat(Enumerable.Range(0, SpiderArt.ScreechRise).Select(f => S(SpiderPose.Screech, f, 0.07f, 3)))
                    .Concat(Enumerable.Range(0, 8).Select(i => S(SpiderPose.Screech, SpiderArt.ScreechRise + i % 4, 0.08f, 3))),
                Rest().Concat(Run(SpiderPose.Flinch, 0.05f)).Concat(Rest()),
                Rest(3).Concat(Run(SpiderPose.Die, 0.07f, 3)).Concat(new[] { S(SpiderPose.Die, SpiderArt.FramesOf(SpiderPose.Die) - 1, 0.8f, 3) }),
                Rest(3).Concat(Run(SpiderPose.Tug, 0.063f, 3)).Concat(Blow(SpiderPose.Snap, 3)).Concat(Rest(3)),
                // Hauled down off its thread, an ultimate of its broken (out of a pose of the blow, so cut to): flat on its belly, twitching, and up again.
                Rest(3).Concat(Enumerable.Range(0, SpiderArt.FramesOf(SpiderPose.Broken)).Select(f => S(SpiderPose.Broken, f, 0.07f, 3, f == 0 ? MotionCheck.Kind.Cut : f < SpiderArt.BrokenDown ? MotionCheck.Kind.Air : MotionCheck.Kind.Normal))).Concat(Rest(3)),
                // The entrance (arenas.csv, 3.4 s): down its thread from the roof, the legs opening, and its threat.
                Enumerable.Range(0, SpiderArt.FramesOf(SpiderPose.Descend))
                    .Select(f => S(SpiderPose.Descend, f, 0.074f, 1, SpiderArt.Descending(f) ? MotionCheck.Kind.Air : MotionCheck.Kind.Normal)).Concat(Rest()),
                // Down a thread along the floor with her legs folded, and stopped (World.GlideSeconds).
                Rest().Concat(Run(SpiderPose.Crouch, 0.05f)).Concat(Run(SpiderPose.Glide, 0.032f, kind: MotionCheck.Kind.Swing)).Concat(Run(SpiderPose.Skid, 0.045f)).Concat(Rest()),
                // Up onto a thread from the roof, swung there and back, and let down.
                Rest(2).Concat(Run(SpiderPose.Gather, 0.05f, 2)).Concat(Enumerable.Range(0, SpiderArt.HangFrame + 1).Select(f => S(SpiderPose.Rise, f, 0.03f, 2, MotionCheck.Kind.Air)))
                    .Concat(new[] { 4, 3, 2, 1, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 8, 7, 6, 5, 4 }.Select(sway => S(SpiderPose.Hang, sway * 2, 0.05f, 2, MotionCheck.Kind.Air)))
                    .Concat(Blow(SpiderPose.Land, 2)).Concat(Rest(2)),
            };
            MotionCheck.Write(folder, "spider", new[] { "walk", "idle", "bite", "stab", "web", "pounce", "spit", "drop", "eightlegs", "screech", "flinch", "die", "pluck", "broken", "enter", "glide", "hang" },
                rows.Select(r => r.ToList()).ToArray(), arena, SpiderArt.Width, SpiderArt.Height, 7);

            // Each pose's telling frame, turned all eight ways as WorldView turns it (five views, three of them flipped).
            var poses = new (SpiderPose Pose, int Frame, int Phase)[]
            {
                (SpiderPose.Idle, 0, 1), (SpiderPose.Walk, 3, 1), (SpiderPose.Rear, SpiderArt.FramesOf(SpiderPose.Rear) - 1, 1), (SpiderPose.Bite, SpiderArt.StrikeFrame(SpiderPose.Bite), 1),
                (SpiderPose.Cock, SpiderArt.FramesOf(SpiderPose.Cock) - 1, 1), (SpiderPose.Stab, SpiderArt.StrikeFrame(SpiderPose.Stab), 1),
                (SpiderPose.Spin, SpiderArt.FramesOf(SpiderPose.Spin) - 1, 1), (SpiderPose.Crouch, SpiderArt.FramesOf(SpiderPose.Crouch) - 1, 1), (SpiderPose.Rush, 2, 1),
                (SpiderPose.Gape, SpiderArt.FramesOf(SpiderPose.Gape) - 1, 2), (SpiderPose.Gather, SpiderArt.FramesOf(SpiderPose.Gather) - 1, 2), (SpiderPose.Rise, 6, 2),
                (SpiderPose.Land, SpiderArt.StrikeFrame(SpiderPose.Land), 2), (SpiderPose.Splay, SpiderArt.FramesOf(SpiderPose.Splay) - 1, 3), (SpiderPose.Slam, SpiderArt.StrikeFrame(SpiderPose.Slam), 3),
                (SpiderPose.Screech, SpiderArt.ScreechRise, 3), (SpiderPose.Die, SpiderArt.FramesOf(SpiderPose.Die) - 1, 3),
                (SpiderPose.Tug, SpiderArt.FramesOf(SpiderPose.Tug) - 1, 3), (SpiderPose.Snap, SpiderArt.StrikeFrame(SpiderPose.Snap), 3),
            };
            // Clockwise from facing right: right, down-right, down, down-left, left, up-left, up, up-right.
            var ways = new (BossView View, bool Flip)[]
            {
                (BossView.Side, false), (BossView.FrontSide, false), (BossView.Front, false), (BossView.FrontSide, true),
                (BossView.Side, true), (BossView.BackSide, true), (BossView.Back, false), (BossView.BackSide, false),
            };
            var sheet = new PixelImage(ways.Length * SpiderArt.Width, poses.Length * SpiderArt.Height);
            for (int r = 0; r < poses.Length; r++)
                for (int w = 0; w < ways.Length; w++)
                {
                    var image = SpiderArt.Draw(ways[w].View, poses[r].Pose, poses[r].Frame, poses[r].Phase);
                    if (ways[w].Flip) image = image.FlippedX();
                    for (int y = 0; y < SpiderArt.Height; y++)
                        for (int x = 0; x < SpiderArt.Width; x++)
                        {
                            var c = image[x, y];
                            var ground = arena[x % arena.Width, y % arena.Height];
                            sheet[w * SpiderArt.Width + x, r * SpiderArt.Height + y] = c.A == 255 ? c : c.A == 0 ? ground : ground.Mix(c.WithAlpha(255), c.A / 255f);
                        }
                }
            Png.Save(sheet, Path.Combine(folder, "spider_turn.png"));
        }

        // The shrine samurai's walk and iaido (2026-11-12, SamuraiArt), a row each, facing right and facing down: walk,
        // stance and draw and sheathing, a dash, the blade raised overhead and brought down, a shout.
        // The black knight's motions (2026-11-13, KnightArt), each as WorldView plays it: idle into the wind-up, the blow,
        // back to rest. A row each, facing right and facing down: walk; overhead smash; sweep; shoulder charge; pound at
        // its feet; leap; roar. The wind-ups run through a telegraph's length, the swing in its last moment, the blow
        // timed as AnimateKnight times it.
        static (KnightPose, int, float)[][] KnightSequences()
        {
            (KnightPose, int, float)[] Run(KnightPose pose, float seconds, int from = 0, int to = -1)
            {
                int last = to < 0 ? KnightArt.FramesOf(pose) - 1 : to;
                return Enumerable.Range(from, last - from + 1).Select(f => (pose, f, seconds)).ToArray();
            }
            // A blow's frames, each for its stage's time (KnightArt.FrameSeconds).
            (KnightPose, int, float)[] Blow(KnightPose pose) =>
                Enumerable.Range(0, KnightArt.FramesOf(pose)).Select(f => (pose, f, KnightArt.FrameSeconds(pose, f))).ToArray();
            var rest = new[] { (KnightPose.Idle, 0, 0.4f) };
            (KnightPose, int, float)[] Again(KnightPose last, KnightPose next) =>
                Blow(last).Take(KnightArt.StrikeFrame(last) + 4).Concat(Run(KnightPose.Haul, 0.042f, KnightArt.HaulOf(last, next), KnightArt.HaulOf(last, next) + KnightArt.HaulFrames - 1)).Concat(Blow(next)).ToArray();
            return new[]
            {
                Run(KnightPose.Walk, 0.075f).Concat(Run(KnightPose.Walk, 0.075f)).ToArray(),
                rest.Concat(Run(KnightPose.Raise, 0.12f)).Concat(Blow(KnightPose.Smash)).ToArray(),
                rest.Concat(Run(KnightPose.Wind, 0.11f)).Concat(Blow(KnightPose.Sweep)).ToArray(),
                rest.Concat(Run(KnightPose.Brace, 0.18f)).Concat(Run(KnightPose.Charge, 0.05f)).Concat(Run(KnightPose.Charge, 0.05f))
                    .Concat(Enumerable.Range(0, KnightArt.FramesOf(KnightPose.Brace)).Reverse().Select(f => (KnightPose.Brace, f, 0.07f))).ToArray(),
                rest.Concat(Run(KnightPose.Raise, 0.14f)).Concat(Blow(KnightPose.Pound)).ToArray(),
                rest.Concat(Run(KnightPose.Crouch, 0.13f)).Concat(Run(KnightPose.Leap, 0.04f)).Concat(new[] { (KnightPose.Leap, KnightArt.FramesOf(KnightPose.Leap) - 1, 0.3f) })
                    .Concat(Blow(KnightPose.Pound).Skip(KnightArt.StrikeFrame(KnightPose.Pound)))
                    .ToArray(),
                rest.Concat(Run(KnightPose.Roar, 0.08f)).Concat(Run(KnightPose.Roar, 0.1f, KnightArt.RoarRise)).Concat(Run(KnightPose.Roar, 0.1f, KnightArt.RoarRise)).ToArray(),
                // The entrance (arenas.csv, 4.6 s): up off its knee, two strides, the hammer brought down.
                new[] { (KnightPose.Enter, 0, 0.6f) }.Concat(Blow(KnightPose.Enter)).Concat(rest).ToArray(),
                Run(KnightPose.Broken, 0.06f).Take(KnightArt.BrokenFall).Concat(Run(KnightPose.Broken, 0.16f, KnightArt.BrokenFall)).Concat(Run(KnightPose.Broken, 0.16f, KnightArt.BrokenFall)).ToArray(),
                // A row of blows (WorldView.BlackKnight.cs): out of the floor and up again each time, never by way of rest.
                Again(KnightPose.Pound, KnightPose.Smash), Again(KnightPose.Smash, KnightPose.Pound), Again(KnightPose.Sweep, KnightPose.Sweep),
                // Breathing, a blow felt, and his fall.
                Run(KnightPose.Idle, 0.2f).Concat(Run(KnightPose.Flinch, 0.055f)).Concat(rest).ToArray(),
                rest.Concat(Enumerable.Range(0, KnightArt.FallFrames).Select(f => (KnightPose.Fall, f, KnightArt.FallSeconds(f)))).Concat(new[] { (KnightPose.Fall, KnightArt.FallFrames - 1, 1f) }).ToArray(),
            };
        }

        static readonly string[] KnightRows = { "walk", "smash", "sweep", "charge", "pound", "leap", "roar", "enter", "broken", "pound_smash", "smash_pound", "sweep_sweep", "idle", "fall" };

        // The body turns with the blow as WorldView turns it (AnimateKnight.Twist).
        static BossView KnightSideView(KnightPose pose, int frame)
        {
            int twist = KnightArt.TwistOf(pose, frame);
            return twist < 0 ? BossView.BackSide : twist > 0 ? BossView.FrontSide : BossView.Side;
        }

        static void Knight(string path, PixelImage arena)
        {
            var rows = KnightSequences();
            const int scale = 2;
            int cellWidth = KnightArt.Width * scale;
            int cellHeight = KnightArt.Height * scale;
            int width = cellWidth * 2;
            int height = cellHeight * rows.Length;
            var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
            float longest = rows.Max(r => r.Sum(f => f.Item3));
            for (float time = 0; time < longest; time += 0.02f)
            {
                var pixels = new Rgba[width * height];
                for (int row = 0; row < rows.Length; row++)
                {
                    float at = time % rows[row].Sum(f => f.Item3);
                    var step = rows[row][0];
                    foreach (var f in rows[row])
                    {
                        step = f;
                        if (at < f.Item3) break;
                        at -= f.Item3;
                    }
                    for (int column = 0; column < 2; column++)
                    {
                        var image = KnightArt.Draw(column == 0 ? KnightSideView(step.Item1, step.Item2) : BossView.Front, step.Item1, step.Item2, 1);
                        for (int y = 0; y < cellHeight; y++)
                        {
                            for (int x = 0; x < cellWidth; x++)
                            {
                                var floor = arena[x / scale % arena.Width, y / scale % arena.Height];
                                var c = image[x / scale, y / scale];
                                pixels[(row * cellHeight + y) * width + column * cellWidth + x] = c.A > 0 ? c : floor;
                            }
                        }
                    }
                }
                frames.Add((pixels, 2));
            }
            Gif.Save(path, width, height, frames);
            string folder = Path.GetDirectoryName(path);
            // Every frame of each motion in order, side (as turned) over front, each frame faintly over the one before it
            // (onion skin) so a jump shows (knight_frames_<motion>.png).
            for (int r = 0; r < rows.Length; r++)
            {
                var steps = rows[r].Select(f => (f.Item1, f.Item2)).Distinct().ToList();
                var strip = new PixelImage(steps.Count * KnightArt.Width, 2 * KnightArt.Height);
                for (int k = 0; k < steps.Count; k++)
                {
                    for (int v = 0; v < 2; v++)
                    {
                        var view = v == 0 ? KnightSideView(steps[k].Item1, steps[k].Item2) : BossView.Front;
                        var image = KnightArt.Draw(view, steps[k].Item1, steps[k].Item2, 1);
                        var before = k > 0 ? KnightArt.Draw(v == 0 ? KnightSideView(steps[k - 1].Item1, steps[k - 1].Item2) : BossView.Front, steps[k - 1].Item1, steps[k - 1].Item2, 1) : null;
                        for (int y = 0; y < KnightArt.Height; y++)
                            for (int x = 0; x < KnightArt.Width; x++)
                            {
                                var c = image[x, y];
                                var ground = arena[x % arena.Width, y % arena.Height];
                                if (c.A == 0 && before != null && before[x, y].A > 0) c = ground.Mix(new Rgba(120, 200, 255), 0.35f);
                                strip[k * KnightArt.Width + x, v * KnightArt.Height + y] = c.A > 0 ? c : ground;
                            }
                    }
                }
                Png.Save(strip, Path.Combine(folder, $"knight_frames_{KnightRows[r]}.png"));
            }
            // How far the hands, the hammer's head and the body's edges move from each frame to the next, on a fixed view
            // (side and front), and every step that moves more than a heavy body should (knight_continuity.txt).
            var report = new System.Text.StringBuilder();
            int jumps = 0;
            for (int r = 0; r < rows.Length; r++)
            {
                var steps = rows[r].Select(f => (f.Item1, f.Item2)).ToList();
                foreach (var view in new[] { BossView.Side, BossView.Front })
                {
                    report.AppendLine($"## {KnightRows[r]} ({view})");
                    KnightArt.Joints? last = null;
                    (KnightPose, int) lastStep = default;
                    foreach (var step in steps)
                    {
                        var j = KnightArt.JointsOf(view, step.Item1, step.Item2);
                        string line = $"{step.Item1}{step.Item2,-3} hand {j.HandX,5:0} {j.HandY,5:0} head {j.HeadX,5:0} {j.HeadY,5:0} body {j.Left}-{j.Right} {j.Top}-{j.Bottom}";
                        if (last is KnightArt.Joints l && !(lastStep.Item1 == step.Item1 && lastStep.Item2 == step.Item2))
                        {
                            float hand = Distance(j.HandX - l.HandX, j.HandY - l.HandY), head = Distance(j.HeadX - l.HeadX, j.HeadY - l.HeadY);
                            int top = System.Math.Abs(j.Top - l.Top), bottom = System.Math.Abs(j.Bottom - l.Bottom);
                            // A swing may move fast; the strike squashes the body at once; rising out of the leap moves the
                            // whole body; and it lands out of sight above (a cut, not a jump).
                            bool swing = KnightArt.Swinging(step.Item1, step.Item2);
                            bool strike = step.Item2 == KnightArt.StrikeFrame(step.Item1);
                            bool leap = step.Item1 == KnightPose.Leap;
                            // Hauled up again at once the hammer goes fast too; and falling he comes down on his knees all at once.
                            bool haul = step.Item1 == KnightPose.Haul, fall = step.Item1 == KnightPose.Fall;
                            bool landing = lastStep.Item1 == KnightPose.Leap && step.Item1 != KnightPose.Leap;
                            bool jump = !landing && (hand > (swing || leap || haul ? 16 : fall ? 9 : 7) || head > (swing ? 40 : haul ? 26 : leap ? 16 : fall ? 18 : 12)
                                || bottom > (leap ? 16 : strike ? 6 : 4) || top > (leap ? 16 : strike ? 20 : fall ? 14 : swing ? 8 : 6));
                            line += $"   move hand {hand,4:0.0} head {head,4:0.0} top {top} bottom {bottom}" + (jump ? "   <<< JUMP" : "");
                            if (jump) jumps++;
                        }
                        report.AppendLine(line);
                        last = j;
                        lastStep = step;
                    }
                }
            }
            report.Insert(0, $"jumps: {jumps}\n\n");
            File.WriteAllText(Path.Combine(folder, "knight_continuity.txt"), report.ToString());
            Console.WriteLine($"knight continuity: {jumps} jumps (anim/knight_continuity.txt)");
        }

        static float Distance(float x, float y) => (float)System.Math.Sqrt(x * x + y * y);

        // The shrine samurai's motions (2026-11-13, SamuraiArt), each as WorldView plays it (AnimateSamurai): walk; the
        // iaido draw (stance, slow pull, the cut, the blood shaken off, home); the dash and the cut swept round out of
        // it; a chain of dashes; the cut from overhead; the draw turned right round; the dart between attacks; the shout. Each is shown facing right and facing the viewer just as the game shows
        // it (SamuraiArt.Facing: the trunk turned by the frame's twist, the blade kept on its aim). Written with every
        // frame in strips and a continuity report (MotionCheck): the hand and the blade's tip are tracked.
        static void Samurai(string folder, PixelImage arena)
        {
            MotionCheck.Step S(SamuraiPose pose, int frame, float seconds, MotionCheck.Kind kind = MotionCheck.Kind.Normal)
            {
                int twist = SamuraiArt.TwistOf(pose, frame);
                return new MotionCheck.Step
                {
                    Label = $"{pose}{frame}", Seconds = seconds, Kind = kind,
                    SideView = twist < 0 ? BossView.BackSide : twist > 0 ? BossView.FrontSide : BossView.Side,
                    Draw = view =>
                    {
                        var (turned, mirrored, aim) = SamuraiArt.Facing(view == BossView.Front ? 6 : 0, pose, frame);
                        var image = SamuraiArt.Draw(turned, pose, frame, 1, aim);
                        return mirrored ? image.FlippedX() : image;
                    },
                    Measure = view =>
                    {
                        var j = SamuraiArt.JointsOf(view, pose, frame);
                        return new MotionCheck.Measure { Points = new[] { (j.HandX, j.HandY), (j.TipX, j.TipY) }, Top = j.Top, Bottom = j.Bottom };
                    },
                };
            }
            IEnumerable<MotionCheck.Step> Run(SamuraiPose pose, float seconds) => Enumerable.Range(0, SamuraiArt.FramesOf(pose)).Select(f => S(pose, f, seconds));
            // The cut and all after it, each frame for its own time: the smear and the snap of the blade out are instant.
            IEnumerable<MotionCheck.Step> Cut(SamuraiPose cut) =>
                Enumerable.Range(0, SamuraiArt.FramesOf(cut)).Select(f => S(cut, f, SamuraiArt.FrameSeconds(cut, f), f <= 1 ? MotionCheck.Kind.Instant : MotionCheck.Kind.Swing))
                    .Concat(Enumerable.Range(0, SamuraiArt.FramesOf(SamuraiPose.Chiburi)).Select(f => S(SamuraiPose.Chiburi, f, SamuraiArt.FrameSeconds(SamuraiPose.Chiburi, f), f == 2 ? MotionCheck.Kind.Swing : MotionCheck.Kind.Normal)))
                    .Concat(Enumerable.Range(0, SamuraiArt.FramesOf(SamuraiPose.Noto)).Select(f => S(SamuraiPose.Noto, f, SamuraiArt.FrameSeconds(SamuraiPose.Noto, f), f < SamuraiArt.NotoHome + 1 ? MotionCheck.Kind.Swing : MotionCheck.Kind.Normal)));
            var rest = new[] { S(SamuraiPose.Idle, 0, 0.4f) };
            // Pulling up out of a dart: the body straightens at once.
            var halt = new[] { S(SamuraiPose.Idle, 0, 0.4f, MotionCheck.Kind.Strike) };
            // The telegraphs at the speed of the plain draw (0.9 s: the stance over its first 60%, the pull over the rest)
            // and of the cross (1.0 s: stance 20%, pull 15%, the blade raised over the rest).
            int stance = SamuraiArt.FramesOf(SamuraiPose.Stance), pull = SamuraiArt.FramesOf(SamuraiPose.Pull), jodan = SamuraiArt.FramesOf(SamuraiPose.Jodan);
            var rows = new[]
            {
                Run(SamuraiPose.Walk, 0.07f).Concat(Run(SamuraiPose.Walk, 0.07f)),
                rest.Concat(Run(SamuraiPose.Stance, 0.54f / stance)).Concat(Run(SamuraiPose.Pull, 0.36f / pull)).Concat(Cut(SamuraiPose.Draw)).Concat(rest),
                rest.Concat(Run(SamuraiPose.Stance, 0.54f / stance)).Concat(Run(SamuraiPose.Pull, 0.36f / pull)).Concat(new[] { S(SamuraiPose.Dash, 0, 0.03f, MotionCheck.Kind.Strike) })
                    .Concat(Enumerable.Range(1, 7).Select(f => S(SamuraiPose.Dash, f, 0.03f))).Concat(Cut(SamuraiPose.Sweep)).Concat(rest),
                // A chain of dashes (the triple draw, two of its runs): out of the first the blade goes home in a flash
                // and is eased out again over the shorter wind-up (0.45 s), then the second run and its cut.
                rest.Concat(Run(SamuraiPose.Stance, 0.54f / stance)).Concat(Run(SamuraiPose.Pull, 0.36f / pull)).Concat(new[] { S(SamuraiPose.Dash, 0, 0.03f, MotionCheck.Kind.Strike) })
                    .Concat(Enumerable.Range(1, 7).Select(f => S(SamuraiPose.Dash, f, 0.03f)))
                    .Concat(Enumerable.Range(0, SamuraiArt.FramesOf(SamuraiPose.Again)).Select(f => S(SamuraiPose.Again, f, SamuraiArt.FrameSeconds(SamuraiPose.Again, f), f == 0 ? MotionCheck.Kind.Strike : MotionCheck.Kind.Swing)))
                    .Concat(Run(SamuraiPose.Pull, (0.45f - SamuraiArt.AgainSeconds) / pull)).Concat(new[] { S(SamuraiPose.Dash, 0, 0.03f, MotionCheck.Kind.Strike) })
                    .Concat(Enumerable.Range(1, 7).Select(f => S(SamuraiPose.Dash, f, 0.03f))).Concat(Cut(SamuraiPose.Sweep)).Concat(rest),
                rest.Concat(Run(SamuraiPose.Stance, 0.2f / stance)).Concat(Run(SamuraiPose.Pull, 0.15f / pull)).Concat(Run(SamuraiPose.Jodan, 0.65f / jodan)).Concat(Cut(SamuraiPose.Kiri)).Concat(rest),
                rest.Concat(Run(SamuraiPose.Stance, 0.54f / stance)).Concat(Run(SamuraiPose.Pull, 0.36f / pull)).Concat(Cut(SamuraiPose.Whirl)).Concat(rest),
                rest.Concat(new[] { S(SamuraiPose.Rush, 0, 0.03f, MotionCheck.Kind.Strike) }).Concat(Enumerable.Range(1, 7).Select(f => S(SamuraiPose.Rush, f, 0.03f))).Concat(halt)
                    .Concat(new[] { S(SamuraiPose.Rush, 0, 0.03f, MotionCheck.Kind.Strike) }).Concat(Enumerable.Range(1, 7).Select(f => S(SamuraiPose.Rush, f, 0.03f))).Concat(halt),
                rest.Concat(Enumerable.Range(0, SamuraiArt.KiaiRise).Select(f => S(SamuraiPose.Kiai, f, 0.035f))).Concat(Enumerable.Range(SamuraiArt.KiaiRise, 4).Select(f => S(SamuraiPose.Kiai, f, 0.12f))),
                // The entrance (arenas.csv, 3.6 s): up from sitting on its heels, the hand to the hilt.
                new[] { S(SamuraiPose.Seiza, 0, 0.6f) }.Concat(Run(SamuraiPose.Seiza, 0.12f)).Concat(rest),
                // The collapse after its finisher: down on a knee, a breath, and up again on the blade.
                rest.Concat(Enumerable.Range(0, SamuraiArt.FramesOf(SamuraiPose.Broken)).Select(f => S(SamuraiPose.Broken, f, SamuraiArt.FrameSeconds(SamuraiPose.Broken, f), f > SamuraiArt.BrokenFall + SamuraiArt.BrokenHold ? MotionCheck.Kind.Swing : MotionCheck.Kind.Normal))).Concat(rest),
                // The small thing it does standing, the blade going home after a cut, and its death. A bare blade turning
                // over in the hand is a swing: the point goes fast and the body stands still. (From home back to standing the
                // game draws the frames between, SamuraiArt.DrawJoint.)
                rest.Concat(Run(SamuraiPose.Habit, 0.08f)).Concat(rest),
                Enumerable.Range(0, SamuraiArt.FramesOf(SamuraiPose.Homing)).Select(f => S(SamuraiPose.Homing, f, 0.04f, MotionCheck.Kind.Swing)),
                rest.Concat(Enumerable.Range(0, SamuraiArt.FallFrames).Select(f => S(SamuraiPose.Fall, f, SamuraiArt.FallSeconds(f), f < SamuraiArt.FallClicks ? MotionCheck.Kind.Swing : MotionCheck.Kind.Normal))),
                // A blow felt, the walk stopped, and the turn to either side with the feet put right after it.
                rest.Concat(Enumerable.Range(0, SamuraiArt.FlinchFrames).Select(f => S(SamuraiPose.Flinch, f, f < 2 ? 0.03f : 0.05f, f == 0 ? MotionCheck.Kind.Strike : MotionCheck.Kind.Normal))).Concat(rest),
                Run(SamuraiPose.Halt, SamuraiArt.HaltSeconds).Concat(rest),
                Run(SamuraiPose.Turn, 0.05f).Concat(rest),
            };
            MotionCheck.Write(folder, "samurai", new[] { "walk", "iai", "dash", "chain", "kiri", "whirl", "rush", "kiai", "enter", "broken", "habit", "homing", "fall", "flinch", "halt", "turn" }, rows.Select(r => r.ToList()).ToArray(), arena,
                SamuraiArt.Width, SamuraiArt.Height, 7);
        }

        // The four entrances (2026-11-17, Docs/Bosses.md 입장 연출) side by side as the game plays them, facing the viewer
        // (entrances.gif), and each one's telling frames turned all eight ways as WorldView turns it
        // (<name>_enter_turn.png: a row a frame; right, down-right, down, down-left, left, up-left, up, up-right).
        public static void Entrances(string folder, PixelImage arena)
        {
            var ways = new (BossView View, bool Flip, int Sector)[]
            {
                (BossView.Side, false, 0), (BossView.FrontSide, false, 7), (BossView.Front, false, 6), (BossView.FrontSide, true, 5),
                (BossView.Side, true, 4), (BossView.BackSide, true, 3), (BossView.Back, false, 2), (BossView.BackSide, false, 1),
            };
            PixelImage SamuraiWay(int sector, int frame)
            {
                var (turned, mirrored, aim) = SamuraiArt.Facing(sector, SamuraiPose.Seiza, frame);
                var image = SamuraiArt.Draw(turned, SamuraiPose.Seiza, frame, 1, aim);
                return mirrored ? image.FlippedX() : image;
            }
            var bosses = new (string Name, int Width, int Height, int Frames, float Seconds, Func<int, int, PixelImage> Draw, Func<float, int> FrameAt)[]
            {
                ("vein_eater", VeinEaterArt.Width, VeinEaterArt.Height, VeinEaterArt.FramesOf(VeinPose.Emerge), 3.2f,
                    (w, f) => Flip(VeinEaterArt.Draw(ways[w].View, VeinPose.Emerge, f, 1, false), ways[w].Flip), null),
                ("spider", SpiderArt.Width, SpiderArt.Height, SpiderArt.FramesOf(SpiderPose.Descend), 3.4f,
                    (w, f) => Flip(SpiderArt.Draw(ways[w].View, SpiderPose.Descend, f, 1), ways[w].Flip), null),
                ("samurai", SamuraiArt.Width, SamuraiArt.Height, SamuraiArt.FramesOf(SamuraiPose.Seiza), 3.6f,
                    (w, f) => SamuraiWay(ways[w].Sector, f), null),
                ("knight", KnightArt.Width, KnightArt.Height, KnightArt.FramesOf(KnightPose.Enter), 4.6f,
                    (w, f) => Flip(KnightArt.Draw(ways[w].View, KnightPose.Enter, f, 1), ways[w].Flip), p => KnightArt.EnterFrameAt(p, false)),
                ("warden", WardenArt.Width, WardenArt.Height, WardenArt.FramesOf(WardenPose.Enter), 4.0f,
                    (w, f) => Flip(WardenArt.Draw(ways[w].View, WardenPose.Enter, f, 1), ways[w].Flip), p => WardenArt.EnterFrameAt(p, false)),
                ("antlion", AntlionArt.Width, AntlionArt.Height, AntlionArt.FramesOf(AntlionPose.Enter), 3.8f,
                    (w, f) => Flip(AntlionArt.Draw(ways[w].View, AntlionPose.Enter, f, 1), ways[w].Flip), p => AntlionArt.EnterFrameAt(p, false)),
                ("general", GeneralArt.Width, GeneralArt.Height, GeneralArt.FramesOf(GeneralPose.Enter), 3.4f,
                    (w, f) => Flip(GeneralArt.Draw(ways[w].View, GeneralPose.Enter, f, 1), ways[w].Flip), p => GeneralArt.EnterFrameAt(p, false)),
            };
            PixelImage Over(PixelImage image)
            {
                var result = new PixelImage(image.Width, image.Height);
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                    {
                        var c = image[x, y];
                        var ground = arena[x % arena.Width, y % arena.Height];
                        result[x, y] = c.A == 255 ? c : c.A == 0 ? ground : ground.Mix(c.WithAlpha(255), c.A / 255f);
                    }
                return result;
            }
            foreach (var boss in bosses)
            {
                // Seven frames evenly through it, the first and the last among them.
                int rows = 7;
                var sheet = new PixelImage(ways.Length * boss.Width, rows * boss.Height);
                for (int r = 0; r < rows; r++)
                    for (int w = 0; w < ways.Length; w++)
                        sheet.Draw(Over(boss.Draw(w, r * (boss.Frames - 1) / (rows - 1))), w * boss.Width, r * boss.Height);
                Png.Save(sheet, Path.Combine(folder, boss.Name + "_enter_turn.png"));
            }

            // Side by side, each for its own time and then held at rest; half a second asleep first.
            int cellWidth = bosses.Max(b => b.Width), cellHeight = bosses.Max(b => b.Height);
            float longest = bosses.Max(b => b.Seconds) + 1.3f;
            var cache = new Dictionary<(int, int), PixelImage>();
            var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
            for (float time = 0; time < longest; time += 0.04f)
            {
                var pixels = new Rgba[cellWidth * bosses.Length * cellHeight];
                for (int b = 0; b < bosses.Length; b++)
                {
                    var boss = bosses[b];
                    float progress = Math.Clamp((time - 0.5f) / boss.Seconds, 0, 1);
                    int frame = boss.FrameAt != null ? boss.FrameAt(progress) : Math.Min(boss.Frames - 1, (int)(progress * boss.Frames));
                    if (!cache.TryGetValue((b, frame), out var image)) cache[(b, frame)] = image = boss.Draw(2, frame);
                    int left = (cellWidth - boss.Width) / 2, top = cellHeight - boss.Height;
                    for (int y = 0; y < cellHeight; y++)
                        for (int x = 0; x < cellWidth; x++)
                        {
                            var ground = arena[x % arena.Width, y % arena.Height];
                            var c = image.Inside(x - left, y - top) ? image[x - left, y - top] : Rgba.Clear;
                            pixels[y * cellWidth * bosses.Length + b * cellWidth + x] = c.A == 255 ? c : c.A == 0 ? ground : ground.Mix(c.WithAlpha(255), c.A / 255f);
                        }
                }
                frames.Add((pixels, 4));
            }
            Gif.Save(Path.Combine(folder, "entrances.gif"), cellWidth * bosses.Length, cellHeight, frames);
        }

        static PixelImage Flip(PixelImage image, bool flip) => flip ? image.FlippedX() : image;

        static void Bosses(string path, PixelImage arena)
        {
            string[] ids = { "cave_warden", "antlion", "crystal_queen", "lava_titan", "void_lord", "tide_serpent" };
            float[] radii = { 1.2f, 1.3f, 1.3f, 1.4f, 1.4f, 1.3f };
            var bosses = new Boss[3, ids.Length];
            for (int row = 0; row < ids.Length; row++)
            {
                bosses[0, row] = new Boss { Id = ids[row], Radius = radii[row] };
                bosses[1, row] = new Boss { Id = ids[row], Radius = radii[row], Facing = Way(7) };
                bosses[2, row] = new Boss { Id = ids[row], Radius = radii[row], Facing = Way(3) };
            }
            Play(path, 3, ids.Length, 64, 60, 3, 0.62f, 6f, arena, (column, row, time, step) =>
            {
                var boss = bosses[column, row];
                if (column == 0)
                {
                    boss.Facing = Way((6 + (int)(time / 0.5f)) % 8);
                    return boss.Frame(time, step);
                }
                boss.State = time < 0.6f ? BossState.Approach
                    : time < 1.6f ? BossState.Telegraph
                    : time < 2.3f ? BossState.Recover
                    : time < 3.1f ? BossState.Charge
                    : time < 3.6f ? BossState.Recover
                    : time < 4.8f ? BossState.Roar
                    : BossState.Approach;
                boss.Moving = boss.State == BossState.Charge;
                if (Ticks(time) == Ticks(1.6f)) boss.Attack();
                return boss.Frame(time, step);
            });
        }
    }
}
