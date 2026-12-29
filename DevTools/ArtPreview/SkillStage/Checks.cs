using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // What a class's own motions and effects are held to (Docs/PlayerMotion.md 6), checked without filming.
    static partial class SkillStage
    {
        // A blow shows this soon after the skill was used: its judgement falls at once.
        const float LatestBlow = 0.12f;

        static int Check(GameData data)
        {
            var wrong = new List<string>();
            var sheet = data.Classes.Classes.Select(c => c.Id).ToList();
            var numbered = HeroArt.OwnSkillLists;
            if (!numbered.Select(c => c.Class).SequenceEqual(sheet)) wrong.Add("HeroArt.OwnSkills의 직업이 시트와 다르다: " + string.Join(" ", sheet));
            foreach (var (owner, skills) in numbered)
            {
                var real = data.Classes.Skills.Where(s => s.Class?.Id == owner).Select(s => s.Id).ToList();
                foreach (string id in real.Except(skills)) wrong.Add($"{owner}: 시트의 {id}가 HeroArt.OwnSkills에 없다");
                foreach (string id in skills.Except(real)) wrong.Add($"{owner}: HeroArt.OwnSkills의 {id}가 시트에 없다");
            }
            foreach (var (owner, skills) in numbered)
            {
                var info = data.Classes.Classes.First(c => c.Id == owner);
                var style = GrowthArt.GearOf(info).Style;
                // Those who shoot carry any of the four: a motion there is none of for one of them would be the shared one.
                if (info.Weapon == Core.SkillTag.Ranged && owner != "archer")
                    foreach (string id in skills)
                        foreach (var held in new[] { HeroStyle.Bow, HeroStyle.Crossbow, HeroStyle.Gun, HeroStyle.Cannon })
                            if (data.Classes.Skills.Any(s => s.Id == id && !s.IsPassive) && HeroArt.OwnMove(owner, id, held) == HeroMove.Stand) wrong.Add($"{id}: {held}을 들었을 때의 동작이 없다");
                int moves = 0, effects = 0;
                var lines = new List<string>();
                foreach (string id in skills)
                {
                    var skill = data.Classes.Skills.FirstOrDefault(s => s.Id == id);
                    if (skill == null) continue;
                    string line = $"  {id,-18}";
                    var move = HeroArt.OwnMove(owner, id, style);
                    if (move != HeroMove.Stand)
                    {
                        moves++;
                        float blow = HeroArt.StrikeSeconds(move, style), length = HeroArt.SecondsOf(move, style);
                        line += $"동작 {length:0.00}초 {HeroArt.FramesOf(move, style),3}장 타격 {(blow > 0 ? blow.ToString("0.00") : "-"),-5}";
                        if (blow > LatestBlow) wrong.Add($"{id}: 몸의 타격이 {blow:0.00}초로 늦다(판정은 쓴 순간, {LatestBlow}초까지)");
                    }
                    int most = 0;
                    float life = -1;
                    foreach (var program in new[] { FxProgram.Cast, FxProgram.Hit, FxProgram.Loop, FxProgram.Later })
                    {
                        var (stamps, seconds) = Measure(program, id);
                        if (seconds < 0) continue;
                        most = Math.Max(most, stamps);
                        life = Math.Max(life, program == FxProgram.Loop ? 0 : seconds);
                    }
                    if (life >= 0)
                    {
                        effects++;
                        line += $" 이펙트 {life:0.00}초 {most}조각";
                        if (most > (skill.IsUltimate ? FxLayers.MostUltimatePieces : FxLayers.MostPieces)) wrong.Add($"{id}: 조각이 {most}개로 너무 많다");
                        if (life > (skill.IsUltimate ? FxLayers.LongestUltimate : FxLayers.LongestSkill)) wrong.Add($"{id}: 이펙트가 {life:0.00}초로 너무 길다");
                    }
                    if (move != HeroMove.Stand || life >= 0) lines.Add(line);
                }
                if (lines.Count == 0) continue;
                Console.WriteLine($"{owner}: 동작 {moves}/{skills.Length}, 이펙트 {effects}/{skills.Length}");
                foreach (string line in lines) Console.WriteLine(line);
            }
            foreach (string line in wrong) Console.WriteLine("문제: " + line);
            Console.WriteLine(wrong.Count == 0 ? "직업 동작·이펙트 검사 통과" : $"직업 동작·이펙트 문제 {wrong.Count}개");
            return wrong.Count == 0 ? 0 : 1;
        }

        // Every effect at every moment a screen may show it (2026-12-28): a piece that has faded to nothing is not put down,
        // and what counted on it being there fell over at that one moment. The steps of Measure are too wide to
        // meet it, so here they are a few thousandths, from an empty list, in every program and in contexts of all sorts.
        static int EveryMoment(GameData data)
        {
            const float step = 0.004f;
            var contexts = new List<FxContext>();
            foreach (var (radius, length) in new[] { (0f, 0f), (24f, 40f), (80f, 100f), (200f, 260f) })
                foreach (bool full in new[] { false, true })
                    contexts.Add(new FxContext
                    {
                        Radius = radius, Length = length, Seed = full ? 7 : -12345, Main = full ? FxRamp.Fire : FxRamp.Steel, Dir = full ? -2.6f : 0.4f, Lift = full ? 8 : 0,
                        Points = full ? new[] { 30f, -20f, -44f, 12f } : null, Span = full ? 0.6f : 0, MarkX = full ? 60 : 0, MarkY = full ? -30 : 0, Mark = full ? 40 : 0,
                        AwayX = full ? 25 : 0, AwayY = full ? -10 : 0,
                    });
            var ids = HeroArt.OwnSkillLists.SelectMany(c => c.Skills).Concat(data.Classes.Skills.Select(s => s.Id)).Distinct().ToList();
            var found = new System.Collections.Concurrent.ConcurrentBag<string>();
            long moments = 0;
            System.Threading.Tasks.Parallel.ForEach(ids, id =>
            {
                var stamps = new List<FxStamp>();
                long seen = 0;
                foreach (FxProgram program in Enum.GetValues(typeof(FxProgram)))
                {
                    float until = program == FxProgram.Loop || program == FxProgram.Shot ? 3 : 6;
                    for (int c = 0; c < contexts.Count; c++)
                    {
                        float t = 0;
                        try
                        {
                            for (; t < until; t += step, seen++)
                            {
                                stamps.Clear();
                                bool alive = SkillFx.Stamps(program, id, contexts[c], t, stamps);
                                if (stamps.Any(s => float.IsNaN(s.X + s.Y + s.Alpha + s.Angle) || float.IsInfinity(s.X + s.Y))) throw new ArithmeticException("조각 자리가 숫자가 아니다");
                                if (!alive) break;
                            }
                        }
                        catch (Exception e)
                        {
                            found.Add($"{id} {program}: {t:0.000}초(상황 {c + 1})에 {e.GetType().Name} {e.Message}");
                            break;
                        }
                    }
                }
                System.Threading.Interlocked.Add(ref moments, seen);
            });
            foreach (string line in found.OrderBy(f => f, StringComparer.Ordinal)) Console.WriteLine("문제: " + line);
            Console.WriteLine($"이펙트 {ids.Count}개를 {moments}순간 그려 봄: " + (found.Count == 0 ? "문제 없음" : $"문제 {found.Count}개"));
            return found.Count == 0 ? 0 : 1;
        }

        // The most pieces a new effect has at once and how long it takes; below nought when it is not a new one.
        static (int Most, float Life) Measure(FxProgram program, string skill)
        {
            var c = new FxContext { Radius = 80, Length = 100, Seed = 7, Main = FxRamp.Steel, Dir = 0.4f };
            int most = 0;
            float life = SkillFx.NewLife(program, skill, c);
            if (life < 0) return (0, life);
            var stamps = new List<FxStamp>();
            for (float t = 0.01f; t < (program == FxProgram.Loop ? 3 : life); t += 0.02f)
            {
                stamps.Clear();
                SkillFx.Stamps(program, skill, c, t, stamps);
                most = Math.Max(most, stamps.Count);
                foreach (var stamp in stamps) if (stamp.Shape != FxShape.Veil && stamp.Shape != FxShape.Shake) SkillFxArt.Draw(stamp.Shape, stamp.Ramp, stamp.Size, stamp.Frame);
            }
            return (most, life);
        }

        // Every own motion's frames side by side, a row for each way they may face.
        static void Clips(string owner, List<string> only, string folder)
        {
            var skills = HeroArt.OwnSkillLists.First(c => c.Class == owner).Skills.Concat(HeroArt.OwnManners);
            const int box = 40, zoom = 2;
            foreach (string what in skills)
            {
                if (only != null && !only.Contains(what)) continue;
                foreach (var kind in new[] { HeroWeapon.Sword, HeroWeapon.Staff, HeroWeapon.Bow, HeroWeapon.None })
                {
                    // (--weapon: only that one, for a class that holds any of the ranged ones.)
                    var held = HeroGear.Plain(kind);
                    if (Stage.Weapon != null)
                    {
                        held = HeroGear.PlainKind(Stage.Weapon);
                        if (HeroArt.FamilyOf(held.Style) != kind) continue;
                    }
                    var gear = new HeroGear(held, owner);
                    var move = HeroArt.OwnMove(owner, what, gear.Style);
                    if (move == HeroMove.Stand) continue;
                    int frames = HeroArt.FramesOf(move, gear.Style);
                    var sheet = new PixelImage(frames * box * zoom, 5 * box * zoom);
                    for (int look = 0; look < 5; look++)
                        for (int f = 0; f < frames; f++)
                        {
                            var picture = HeroArt.Draw((Look)look, move, f, gear, Rgba.Hex("#4A6FB5"));
                            for (int y = 0; y < box * zoom; y++)
                                for (int x = 0; x < box * zoom; x++)
                                {
                                    int px = x / zoom + 4, py = y / zoom + 5;
                                    bool blow = HeroArt.BeatOf(move, gear.Style, f) == HeroArt.Beat.Strike;
                                    sheet[f * box * zoom + x, look * box * zoom + y] = picture.IsSet(px, py) ? picture[px, py] : (f + look) % 2 == 0 ? Rgba.Hex(blow ? "#6A4038" : "#3A3230") : Rgba.Hex(blow ? "#6E443C" : "#403836");
                                }
                        }
                    Png.Save(sheet, Path.Combine(folder, $"clip_{what}_{kind}.png"));
                    Console.WriteLine($"{what}: {frames} frames, {HeroArt.SecondsOf(move, gear.Style):0.00}s");
                    break;
                }
            }
        }

        // The druid's beasts: a picture a form, a row a motion, its frames side by side from the side, the front and the back;
        // the two old steps come first for likeness.
        static void Beasts(List<string> only, string folder)
        {
            const int wide = 76, high = 60, zoom = 2;
            foreach (var (form, name) in Forms)
            {
                int total = 0;
                foreach (DruidFormArt.Move move in Enum.GetValues(typeof(DruidFormArt.Move)))
                {
                    if (move >= DruidFormArt.Move.Claw && !HasSkill(form, move)) continue;
                    int frames = DruidFormArt.FramesOf(form, move);
                    total += frames;
                    Console.WriteLine($"{name} {move}: {frames} frames, {DruidFormArt.SecondsOf(form, move):0.00}s, blow {DruidFormArt.BlowOf(form, move):0.00}");
                    if (only != null && !only.Contains(name + "_" + move) && !only.Contains(name)) continue;
                    const int across = 10;
                    int lines = (frames + 1 + across - 1) / across;
                    var sheet = new PixelImage(Math.Min(across, frames + 1) * wide * zoom, 3 * lines * high * zoom);
                    var looks = new[] { Look.Side, Look.Down, Look.Up };
                    for (int l = 0; l < 3; l++)
                        for (int f = -1; f < frames; f++)
                        {
                            var picture = f < 0 ? DruidFormArt.Canvas(form, looks[l], 0) : DruidFormArt.Picture(form, looks[l], move, f);
                            int dx = f < 0 ? DruidFormArt.MoveFeetX - DruidFormArt.FeetX : 0, dy = f < 0 ? DruidFormArt.MoveFeetY - DruidFormArt.FeetY : 0;
                            int left = (f + 1) % across * wide * zoom, top = ((f + 1) / across + l * lines) * high * zoom;
                            for (int y = 0; y < high * zoom; y++)
                                for (int x = 0; x < wide * zoom; x++)
                                {
                                    int px = x / zoom - dx, py = y / zoom - dy;
                                    bool there = px >= 0 && py >= 0 && px < picture.Width && py < picture.Height && picture.IsSet(px, py);
                                    sheet[left + x, top + y] = there ? picture[px, py] : y / zoom == DruidFormArt.MoveFeetY + 1 ? Rgba.Hex("#7A6A58") : Rgba.Hex((f + l) % 2 == 0 ? "#5A6A4A" : "#62724F");
                                }
                        }
                    Png.Save(sheet, Path.Combine(folder, $"beast_{name}_{move}.png"));
                }
                Console.WriteLine($"{name}: {total} frames a view");
            }
        }

        static readonly (int Form, string Name)[] Forms = { (DruidForms.Wolf, "wolf"), (DruidForms.Bear, "bear"), (DruidForms.Treant, "treant"), (DruidForms.Dragon, "dragon") };

        static bool HasSkill(int form, DruidFormArt.Move move) => new[] { "claw", "pack_howl", "pack_hunt", "maul", "thick_hide" }.Any(s => DruidFormArt.MoveOf(form, s) == move);
    }
}
