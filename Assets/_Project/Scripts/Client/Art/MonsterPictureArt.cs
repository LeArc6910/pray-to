using System.Collections.Generic;

namespace Game.Client
{
    // One big monster's picture as the local image models drew it (2026-11-29, Docs/NpcArtDrafts.md): its side view
    // (facing right) and its back, one palette, and which part of the body each pixel is (MonsterPictureArt.Rows).
    sealed class MonsterPicture
    {
        public MonsterPicture(Dictionary<char, Rgba> palette, string[] side, string[] sideParts, string[] back, string[] backParts, Rgba? outline = null)
        {
            Palette = palette;
            Side = side;
            SideParts = sideParts;
            Back = back;
            BackParts = backParts;
            // Room over it when a part that rises (an arm winding up, a head striking away from us) reaches its top, so
            // it is not cut off.
            foreach (var parts in new[] { sideParts, backParts })
            {
                for (int y = 0; y < 2 && y < parts.Length; y++)
                {
                    foreach (char part in parts[y])
                    {
                        bool head = parts == backParts && (part == 'H' || part == 'h');
                        if (part == 'A' || part == 'a' || head) Headroom = 2;
                    }
                }
            }
            // The darkest colour outlines it, unless it is told which.
            if (outline.HasValue)
            {
                Outline = outline.Value;
                Detailed = true;
                return;
            }
            float darkest = float.MaxValue;
            foreach (var colour in palette.Values)
            {
                float light = colour.R * 0.3f + colour.G * 0.59f + colour.B * 0.11f;
                if (light >= darkest) continue;
                darkest = light;
                Outline = colour;
            }
        }

        public Dictionary<char, Rgba> Palette { get; }
        public string[] Side { get; }
        public string[] SideParts { get; }
        public string[] Back { get; }
        public string[] BackParts { get; }
        public Rgba Outline { get; }
        public int Headroom { get; }

        // Worked over in detail (its outline is told, not found), and where it gives for a pose (MonsterPictureArt.Folds),
        // found once for each number of rows and columns.
        public bool Detailed { get; }
        public List<(int[] Columns, int[] Rows)?> SideFolds { get; } = new List<(int[] Columns, int[] Rows)?>();
        public List<(int[] Columns, int[] Rows)?> BackFolds { get; } = new List<(int[] Columns, int[] Rows)?>();
    }

    // The big monsters redrawn from the owner's picks among the local image models' drafts (2026-11-29,
    // Docs/NpcArtDrafts.md, made as the bosses were: Docs/ArtSources.md 로컬 AI로 보스 그림). The picture keeps the old
    // one's size, so the hit circle, the size class and the bar over it stay; CreatureArt.Monster still squashes and
    // stretches it for a pose and outlines it. What the old letter grids did by frame and pose, the parts do here:
    //   B the body (stays), H the head or cap (bobs on the second frame, leans back winding up and into a strike),
    //   A an arm or a raised limb (lifted back winding up, thrown forward striking), L and M the two legs or the two
    //   halves of a long body (L lifts on the second frame), E an eye on the head, e one on the body (red winding up,
    //   dark when hit, none seen from behind). A lower-case b, h, a, l or m is that part's glow: it flares winding up
    //   (the hurler's glob, the smith's forge, the warden's portal) and goes out when the kind sleeps (Dormant).
    static partial class MonsterPictureArt
    {
        // The dungeon bosses whose pictures were worked over (Docs/BossLook.md): lit as one body, their stuff and seams
        // drawn. Each can be left out to see it as it was, pixel for pixel. The outline, the parts and the size are the same.
        [System.Flags]
        public enum Trait { None = 0, ForgeKeeper = 1, GateWarden = 2, MyceliumMother = 4, TempleGuardian = 8, GeodeGolem = 16, All = 31 }
        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        // The kind's picture, or null for one still drawn from letter grids.
        static MonsterPicture Of(string id) => id switch
        {
            "mycelium_mother" => Is(Trait.MyceliumMother) ? MyceliumMotherDetail : MyceliumMother,
            "cap_giant" => CapGiant,
            "yeti" => Yeti,
            "great_worm" => GreatWorm,
            "temple_guardian" => Is(Trait.TempleGuardian) ? TempleGuardianDetail : TempleGuardian,
            "geode_golem" => Is(Trait.GeodeGolem) ? GeodeGolemDetail : GeodeGolem,
            "forge_keeper" => Is(Trait.ForgeKeeper) ? ForgeKeeperDetail : ForgeKeeper,
            "gate_warden" => Is(Trait.GateWarden) ? GateWardenDetail : GateWarden,
            "magma_hurler" => MagmaHurler,
            _ => null,
        };

        public static bool Has(string id) => Of(id) != null;

        public static Rgba Outline(string id) => Of(id)?.Outline ?? default;

        static readonly Rgba AngryEye = Rgba.Hex("#FF4A3A");

        // Back to front: the legs behind the body, the head over it, the arms over everything.
        const string Order = "LMBHA";

        public static PixelImage Draw(string id, int frame, MonsterView view, MonsterPose pose)
        {
            var picture = Of(id);
            if (picture == null) return null;
            bool back = view == MonsterView.Back;
            var rows = back ? picture.Back : picture.Side;
            var parts = back ? picture.BackParts : picture.SideParts;
            int width = rows[0].Length, height = rows.Length;
            // Forward is to the right from the side and up the screen from behind.
            int forwardX = back ? 0 : 1, forwardY = back ? -1 : 0;
            bool second = frame % 2 == 1;

            (int X, int Y) Move(char part)
            {
                switch (part)
                {
                    case 'H':
                        return pose switch
                        {
                            MonsterPose.Windup => (-forwardX, -forwardY + (second ? 1 : 0)),
                            MonsterPose.Strike => (forwardX, forwardY),
                            MonsterPose.Hurt => (-forwardX, 1 - forwardY),
                            _ => (0, second ? 1 : 0),
                        };
                    case 'A':
                        return pose switch
                        {
                            MonsterPose.Windup => (-forwardX, -2 - forwardY),
                            MonsterPose.Strike => (2 * forwardX, 1 + 2 * forwardY),
                            MonsterPose.Hurt => (-forwardX, 1),
                            _ => (0, second ? 1 : 0),
                        };
                    case 'L':
                        return (0, second && pose == MonsterPose.Idle ? -1 : 0);
                    default:
                        return (0, 0);
                }
            }

            char Parent(char part) => part switch
            {
                'E' => 'H',
                'e' => 'B',
                _ => char.ToUpperInvariant(part),
            };

            Rgba Colour(char letter, char part)
            {
                var colour = picture.Palette[letter];
                if (part == 'E' || part == 'e')
                {
                    if (pose == MonsterPose.Windup) return AngryEye;
                    if (pose == MonsterPose.Hurt) return picture.Outline;
                    return colour;
                }
                // A glow flares white-hot from frame to frame while it winds up.
                if (char.IsLower(part) && pose == MonsterPose.Windup) return colour.Scale(1.3f).Mix(Rgba.White, second ? 0.15f : 0.35f);
                return colour;
            }

            int top = picture.Headroom;
            var image = new PixelImage(width, height + top);
            // Under a part that moves, where it meets another part, its pixels stay where they were too, so no gap
            // opens between it and the body.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    char part = parts[y][x];
                    if (part == '.' || Move(Parent(part)) == (0, 0)) continue;
                    if (!Meets(parts, x, y, Parent(part), Parent)) continue;
                    image[x, y + top] = Colour(rows[y][x], part);
                }
            }
            foreach (char layer in Order)
            {
                var (dx, dy) = Move(layer);
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        char part = parts[y][x];
                        if (part == '.' || Parent(part) != layer) continue;
                        if (back && (part == 'E' || part == 'e')) continue;
                        int tx = x + dx, ty = y + dy + top;
                        if (!image.Inside(tx, ty)) continue;
                        image[tx, ty] = Colour(rows[y][x], part);
                    }
                }
            }
            return image;
        }

        // Whether a pixel of a part has a pixel of another part within two.
        static bool Meets(string[] parts, int x, int y, char parent, System.Func<char, char> parentOf)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                int ny = y + dy;
                if (ny < 0 || ny >= parts.Length) continue;
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = x + dx;
                    if (nx < 0 || nx >= parts[ny].Length) continue;
                    char other = parts[ny][nx];
                    if (other != '.' && parentOf(other) != parent) return true;
                }
            }
            return false;
        }
    }
}
