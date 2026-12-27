using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Game.Core;
using UnityEngine;

// The shrine samurai's frames as pictures in a folder, and a folder's pictures in place of her frames, for the motions a
// local video model makes (Docs/BossMotion.md, LOCAL_TASKS.md). Nothing here goes into the game.
//
//   ... -- shrine_samurai --dump <folder>                      every frame of the motions, <Way>/<Pose>_<frame>.png, and times.txt
//   ... -- shrine_samurai --clip iai --frames <folder> ...     filmed with those of the pictures that are there
//
// <folder> may also hold one such folder for each motion (pick/): all of them are put in.
//
// <Way> is the way she faces, not the view the frame is drawn in: her trunk turns a step with a cut (SamuraiArt.Facing),
// and a video's turns inside it. Every picture is SamuraiArt.Width by Height, facing right, the foot line where the
// drawn frames have it.
namespace Game.Client
{
    static class SamuraiFrames
    {
        // The ways a folder may hold, as a sector of the eight (0 right, 2 up, 6 down). The left is the right mirrored.
        static readonly (string Way, int Sector)[] Ways = { ("Side", 0), ("FrontSide", 7), ("Front", 6), ("BackSide", 1), ("Back", 2) };

        static readonly SamuraiPose[] Poses =
        {
            SamuraiPose.Seiza, SamuraiPose.Stance, SamuraiPose.Pull, SamuraiPose.Draw, SamuraiPose.Jodan, SamuraiPose.Kiri, SamuraiPose.Sweep, SamuraiPose.Whirl,
            SamuraiPose.Chiburi, SamuraiPose.Noto, SamuraiPose.Walk, SamuraiPose.Dash, SamuraiPose.Kiai, SamuraiPose.Broken, SamuraiPose.Sheathe, SamuraiPose.Idle,
            SamuraiPose.Habit, SamuraiPose.Flinch, SamuraiPose.Homing, SamuraiPose.Fall,
        };

        public static void Dump(string folder)
        {
            var times = new List<string>();
            foreach (var (way, sector) in Ways)
            {
                Directory.CreateDirectory(Path.Combine(folder, way));
                foreach (var pose in Poses)
                    for (int f = 0; f < SamuraiArt.FramesOf(pose); f++)
                    {
                        var (view, mirrored, aim) = SamuraiArt.Facing(sector, pose, f);
                        var image = SamuraiArt.Draw(view, pose, f, 1, aim);
                        Png.Save(mirrored ? Mirror(image) : image, Path.Combine(folder, way, $"{pose}_{f:00}.png"));
                        if (sector == 0) times.Add($"{pose}_{f:00}.png {SamuraiArt.FrameSeconds(pose, f):0.0000}");
                    }
            }
            File.WriteAllLines(Path.Combine(folder, "times.txt"), times);
            Console.WriteLine($"{times.Count}장 × {Ways.Length}방향: {folder}");
        }

        // Every sprite is kept by its key for good (Sprites.Get), so the ones put there first are the ones the game shows.
        // The last phase's darker armour is the game's own change of colour, done to the pictures.
        public static int Put(string root)
        {
            bool Holds(string folder) => Ways.Any(w => Directory.Exists(Path.Combine(folder, w.Way)));
            var folders = Holds(root) ? new[] { root } : Directory.GetDirectories(root).Where(Holds).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            string Find(string way, SamuraiPose pose, int f) => folders.Select(folder => Path.Combine(folder, way, $"{pose}_{f:00}.png")).FirstOrDefault(File.Exists);
            int put = 0;
            var pivot = new Vector2(0.5f, SamuraiArt.Foot / (float)SamuraiArt.Height);
            var dark = Darker();
            // A slanting way without pictures of its own takes the side's, so one way's video fills most of a fight.
            foreach (var (way, sector) in Ways.Concat(new[] { ("Side", 7), ("Side", 1) }))
                foreach (var pose in Poses)
                    for (int f = 0; f < SamuraiArt.FramesOf(pose); f++)
                    {
                        if (way == "Side" && sector != 0 && Find(sector == 7 ? "FrontSide" : "BackSide", pose, f) != null) continue;
                        string path = Find(way, pose, f);
                        if (path == null) continue;
                        var image = Read(path);
                        if (image.Width != SamuraiArt.Width || image.Height != SamuraiArt.Height)
                            throw new InvalidDataException($"{path}: {image.Width}×{image.Height}, {SamuraiArt.Width}×{SamuraiArt.Height}이어야 한다");
                        var (view, mirrored, aim) = SamuraiArt.Facing(sector, pose, f);
                        if (mirrored) image = Mirror(image);
                        foreach (int phase in new[] { 1, 3 })
                        {
                            // The arc of a cut is no part of her: it stays as drawn (what is see-through in a frame), behind the video's body.
                            var drawn = SamuraiArt.Draw(view, pose, f, phase, aim);
                            var shown = new PixelImage(image.Width, image.Height);
                            for (int y = 0; y < image.Height; y++)
                                for (int x = 0; x < image.Width; x++)
                                {
                                    var c = image[x, y];
                                    if (c.A == 0) shown[x, y] = drawn[x, y].A < 255 ? drawn[x, y] : c;
                                    else shown[x, y] = phase == 3 && dark.TryGetValue((c.R, c.G, c.B), out var d) ? d : c;
                                }
                            Sprites.Get($"samurai/{view}/{pose}/{f}/{phase}/{aim}", () => shown, pivot);
                        }
                        put++;
                    }
            if (put == 0) throw new InvalidDataException($"{root}: 끼울 장이 없다");
            Console.WriteLine($"영상 장 {put}장을 끼웠다: {root}");
            return put;
        }

        // What each colour of her becomes in the last phase, read off the same frames drawn in both.
        static Dictionary<(byte, byte, byte), Rgba> Darker()
        {
            var seen = new Dictionary<(byte, byte, byte), Dictionary<Rgba, int>>();
            foreach (var (_, sector) in Ways)
                foreach (var pose in Poses)
                    for (int f = 0; f < SamuraiArt.FramesOf(pose); f += 3)
                    {
                        var (view, _, aim) = SamuraiArt.Facing(sector, pose, f);
                        PixelImage light = SamuraiArt.Draw(view, pose, f, 1, aim), dark = SamuraiArt.Draw(view, pose, f, 3, aim);
                        for (int y = 0; y < light.Height; y++)
                            for (int x = 0; x < light.Width; x++)
                            {
                                var c = light[x, y];
                                if (c.A < 255) continue;
                                if (!seen.TryGetValue((c.R, c.G, c.B), out var to)) seen[(c.R, c.G, c.B)] = to = new Dictionary<Rgba, int>();
                                to[dark[x, y]] = to.TryGetValue(dark[x, y], out int n) ? n + 1 : 1;
                            }
                    }
            return seen.ToDictionary(p => p.Key, p => p.Value.OrderByDescending(q => q.Value).First().Key);
        }

        static PixelImage Mirror(PixelImage image)
        {
            var back = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) back[image.Width - 1 - x, y] = image[x, y];
            return back;
        }

        // A PNG as PIL writes one: 8 bits a channel, red green blue with or without alpha, not interlaced.
        internal static PixelImage Read(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            int Big(int at) => file[at] << 24 | file[at + 1] << 16 | file[at + 2] << 8 | file[at + 3];
            if (file.Length < 33 || file[1] != 'P' || file[2] != 'N') throw new InvalidDataException($"{path}: PNG가 아니다 (Git LFS 표시 파일이면 git lfs pull)");
            int width = Big(16), height = Big(20), kind = file[25], bytes = kind == 6 ? 4 : 3;
            if (file[24] != 8 || kind != 6 && kind != 2 || file[28] != 0) throw new InvalidDataException($"{path}: 8비트 RGB·RGBA PNG만 읽는다");
            using var packed = new MemoryStream();
            for (int at = 8; at + 8 <= file.Length; at += 12 + Big(at)) if (System.Text.Encoding.ASCII.GetString(file, at + 4, 4) == "IDAT") packed.Write(file, at + 8, Big(at));
            packed.Position = 0;
            using var raw = new MemoryStream();
            using (var zlib = new ZLibStream(packed, CompressionMode.Decompress)) zlib.CopyTo(raw);
            byte[] data = raw.ToArray();
            int row = width * bytes;
            var above = new byte[row];
            var image = new PixelImage(width, height);
            for (int y = 0; y < height; y++)
            {
                int filter = data[y * (row + 1)];
                var line = new byte[row];
                Array.Copy(data, y * (row + 1) + 1, line, 0, row);
                for (int i = 0; i < row; i++)
                {
                    int a = i >= bytes ? line[i - bytes] : 0, b = above[i], c = i >= bytes ? above[i - bytes] : 0;
                    int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                    line[i] += (byte)(filter == 1 ? a : filter == 2 ? b : filter == 3 ? (a + b) / 2 : filter == 4 ? pa <= pb && pa <= pc ? a : pb <= pc ? b : c : 0);
                }
                for (int x = 0; x < width; x++)
                    if (bytes == 3 || line[x * 4 + 3] >= 128) image[x, y] = new Rgba(line[x * bytes], line[x * bytes + 1], line[x * bytes + 2]);
                above = line;
            }
            return image;
        }
    }
}
