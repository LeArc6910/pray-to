using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The towns' people as WorldView draws them (out/people/, --only people, Docs/NpcSprites.md): views.png has a row
    // for every look of the story's people (in the colour of the first person in it) and one for each stall keeper;
    // the hero standing first for size, then the look from the front, the side, the side flipped and the back, then the
    // walk's two steps from the front, the side and the back (a drawing not made yet repeats the front or the standing
    // legs, marked by a red dot); order.txt lists the rows; walk.gif has every look walking a
    // square (down, right, up, left) as WorldView turns and bobs them, breathing and blinking, then standing.
    static class PeoplePreview
    {
        static readonly Rgba Ground = Rgba.Hex("#0A0A0F"), Missing = Rgba.Hex("#E04040");

        public static bool Write(string output, StoryData story, NpcData npcs, IReadOnlyList<TownsfolkKind> townsfolk)
        {
            string folder = Directory.CreateDirectory(Path.Combine(output, "people")).FullName;
            var looks = PeopleArt.Looks.Select(look => (Look: look,
                Color: Rgba.Hex(story.Characters.FirstOrDefault(c => c.Look == look)?.Color ?? townsfolk.FirstOrDefault(k => k.Look == look)?.Color ?? "#8A7A6A"))).ToList();
            var floor = TileArt.Ground(TileArt.Index(GroundKind.Floor, 0, 0));
            var rows = new List<(string Name, List<(PixelImage Image, bool Missing)> Cells)>();
            foreach (var (look, color) in looks)
            {
                var hero = HeroArt.Figure(HeroArt.Draw(Look.Down, HeroMove.Stand, 0, HeroGear.None, color));
                var side = PeopleArt.Look(look, color, 0, PersonView.Side);
                var cells = new List<(PixelImage, bool)>
                {
                    (hero, false), (PeopleArt.Look(look, color, 0, PersonView.Front), false), (side, !PeopleArt.HasView(look, PersonView.Side)),
                    (side.FlippedX(), !PeopleArt.HasView(look, PersonView.Side)), (PeopleArt.Look(look, color, 0, PersonView.Back), !PeopleArt.HasView(look, PersonView.Back)),
                };
                // The two steps of the walk seen each way.
                foreach (var view in new[] { PersonView.Front, PersonView.Side, PersonView.Back })
                    for (int step = 1; step <= 2; step++) cells.Add((PeopleArt.Look(look, color, 0, view, step), !PeopleArt.Walks(look, view)));
                rows.Add(($"look {look}", cells));
            }
            foreach (var n in npcs.Npcs)
            {
                var color = Rgba.Hex(n.Color);
                var person = PeopleArt.Person(n.Id, color, 0);
                if (person == null) continue;
                rows.Add(($"stall {n.Id}", new List<(PixelImage, bool)> { (HeroArt.Figure(HeroArt.Draw(Look.Down, HeroMove.Stand, 0, HeroGear.None, color)), false), (person, false) }));
            }

            const int Cell = 32;
            var sheet = new PixelImage(Cell * 11, Cell * rows.Count);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, Ground);
            for (int i = 0; i < rows.Count; i++)
            {
                for (int j = 0; j < rows[i].Cells.Count; j++)
                {
                    var (image, missing) = rows[i].Cells[j];
                    int x = j * Cell, y = i * Cell;
                    // A floor tile under the feet, the person standing a little into it as WorldView puts them.
                    sheet.Draw(floor, x + (Cell - floor.Width) / 2, y + Cell - floor.Height - 1);
                    sheet.Draw(image, x + (Cell - image.Width) / 2, y + Cell - 1 - floor.Height / 2 - image.Height);
                    if (missing) sheet.Fill(x + 1, y + 1, 2, 2, Missing);
                }
            }
            Png.Save(sheet.Times(4), Path.Combine(folder, "views.png"));
            File.WriteAllLines(Path.Combine(folder, "order.txt"), new[] { "열: 주인공(크기 비교), 앞, 옆(오른쪽), 옆(왼쪽, 뒤집음), 뒤, 걸음 앞 1·2, 옆 1·2, 뒤 1·2. 빨간 점: 그 그림이 아직 없어 앞이나 선 다리를 보인다" }
                .Concat(rows.Select((r, i) => $"{i + 1}. {r.Name}")));
            Motions.PeopleWalk(Path.Combine(folder, "walk.gif"), looks, floor);
            // The stall keepers at their stalls, doing what each does (the coin, the hammer, the float, the bubbles).
            Motions.Stalls(Path.Combine(folder, "stalls.gif"), npcs, floor);
            return true;
        }
    }

    static partial class Motions
    {
        // The stall keepers alone (people.gif of the whole run), for --only people.
        public static void Stalls(string path, NpcData npcs, PixelImage floor) => People(path, npcs, floor);

        // Every look walking a small square, a side of it a second (down, right, up, left: the view WorldView picks for
        // each way, the side one flipped going left), bobbing as WorldView bobs them, breathing and blinking; then standing.
        public static void PeopleWalk(string path, IReadOnlyList<(string Look, Rgba Color)> looks, PixelImage floor)
        {
            Vec2[] ways = { new Vec2(0, -1), new Vec2(1, 0), new Vec2(0, 1), new Vec2(-1, 0), new Vec2(0, 0) };
            Play(path, looks.Count, 1, 22, 26, 5, 0.72f, ways.Length, floor, (column, row, time, step) =>
            {
                var (look, color) = looks[column];
                var way = ways[Math.Min(ways.Length - 1, (int)time)];
                bool walking = way.X != 0 || way.Y != 0;
                var view = PeopleArt.ViewOf(way.X, way.Y, walking);
                int frame = (int)MathF.Floor(time * PeopleArt.FramesPerSecond + column * 5) % PeopleArt.Frames;
                float phase = time * 10 + column;
                float bob = walking ? MathF.Abs(MathF.Sin(phase)) * 0.07f : 0;
                int stepOn = PeopleArt.Walks(look, view) ? PeopleArt.WalkStep(walking, phase) : 0;
                bool flip = PeopleArt.HasView(look, PersonView.Side) ? view == PersonView.Side && way.X < 0 : way.X < 0;
                return new List<Draw> { Sprite(PeopleArt.Look(look, color, frame, view, stepOn), 0, -0.2f + bob, 0.5f, 0, 10, flip: flip) };
            });
        }
    }
}
