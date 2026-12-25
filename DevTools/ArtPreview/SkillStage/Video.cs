using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // A class's motions to and from the local video model (Docs/PlayerMotion.md 10).
    static partial class SkillStage
    {
        // The ways the film faces: right, and down to the left (the front quarter view, turned over).
        static readonly Look[] FilmedLooks = { Look.Side, Look.DownSide };

        // For each motion and view one strip of the hero as the film shows them: first standing at rest, then every
        // frame of the motion; and frames.csv with how long each is shown and what it is.
        static void Strips(GameData data, string classId, List<string> skills, string folder)
        {
            HeroGear gear = HeroGear.None;
            CharacterLook style = default;
            HeroArt.Filmed = (look, move, frame, held, worn) =>
            {
                if (held.Kind != HeroWeapon.None) (gear, style) = (held, worn);
                return null;
            };
            new Stage(data, classId, 256, 144).Film(skills[0]);
            HeroArt.Filmed = null;
            var lines = new List<string> { "skill,frame,seconds,beat" };
            var stand = HeroArt.OwnMove(classId, HeroArt.OwnStand, gear.Style);
            foreach (string id in skills)
            {
                var move = HeroArt.OwnMove(classId, id, gear.Style);
                int frames = HeroArt.FramesOf(move, gear.Style);
                lines.Add($"{id},0,0,Rest");
                for (int f = 0; f < frames; f++)
                    lines.Add(FormattableString.Invariant($"{id},{f + 1},{HeroArt.FrameSeconds(move, gear.Style, f):0.000},{HeroArt.BeatOf(move, gear.Style, f)}"));
                foreach (var look in FilmedLooks)
                {
                    PixelImage strip = null;
                    for (int f = 0; f <= frames; f++)
                    {
                        var picture = f == 0 ? HeroArt.Draw(look, stand, 0, gear, style) : HeroArt.Draw(look, move, f - 1, gear, style);
                        strip ??= new PixelImage(picture.Width * (frames + 1), picture.Height);
                        for (int y = 0; y < picture.Height; y++)
                            for (int x = 0; x < picture.Width; x++)
                                if (picture.IsSet(x, y)) strip[f * picture.Width + x, y] = picture[x, y];
                    }
                    Directory.CreateDirectory(Path.Combine(folder, look.ToString()));
                    Png.Save(strip, Path.Combine(folder, look.ToString(), id + ".png"));
                }
                Console.WriteLine($"{id}: {frames} frames");
            }
            File.WriteAllLines(Path.Combine(folder, "frames.csv"), lines);
        }

        // A strip read back (ffmpeg, which films as well): as tall as one of the hero's pictures.
        static PixelImage Load(string path)
        {
            using var process = Process.Start(new ProcessStartInfo("ffmpeg", $"-v error -i \"{path}\" -f rawvideo -pix_fmt rgba -") { RedirectStandardOutput = true });
            using var bytes = new MemoryStream();
            process.StandardOutput.BaseStream.CopyTo(bytes);
            process.WaitForExit();
            var raw = bytes.ToArray();
            var strip = new PixelImage(raw.Length / 4 / HeroArt.Size, HeroArt.Size);
            for (int i = 0; i < raw.Length; i += 4)
                if (raw[i + 3] > 127) strip[i / 4 % strip.Width, i / 4 / strip.Width] = new Rgba(raw[i], raw[i + 1], raw[i + 2], 255);
            return strip;
        }

        // The strips hero_video.py made (<folder>/<view>/<skill>.png, the same frames in the same order) in place of the
        // drawn frames. A motion or view without one stays the code's, as do the frames blended into walking.
        static void UseVideo(string classId, List<string> skills, string folder)
        {
            var strips = new Dictionary<(Look, HeroMove), PixelImage>();
            foreach (var look in FilmedLooks)
                foreach (string id in skills)
                {
                    string path = Path.Combine(folder, look.ToString(), id + ".png");
                    if (!File.Exists(path)) continue;
                    foreach (var kind in new[] { HeroWeapon.Sword, HeroWeapon.Staff, HeroWeapon.Bow })
                    {
                        var move = HeroArt.OwnMove(classId, id, HeroGear.Plain(kind).Style);
                        if (move != HeroMove.Stand) strips[(look, move)] = Load(path);
                    }
                    Console.WriteLine($"{id}: {look} from video");
                }
            if (strips.Count == 0) throw new DirectoryNotFoundException("no strips in " + folder);
            HeroArt.Filmed = (look, move, frame, gear, style) =>
            {
                if (!strips.TryGetValue((look, move), out var strip) || (frame + 2) * strip.Height > strip.Width) return null;
                var picture = new PixelImage(strip.Height, strip.Height);
                for (int y = 0; y < strip.Height; y++)
                    for (int x = 0; x < strip.Height; x++)
                        if (strip.IsSet((frame + 1) * strip.Height + x, y)) picture[x, y] = strip[(frame + 1) * strip.Height + x, y];
                return picture;
            };
        }
    }
}
