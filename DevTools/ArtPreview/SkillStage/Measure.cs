using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Client
{
    // How grand an effect is and what it costs, in numbers (Docs/PlayerMotion.md 4): how much of the screen it changes and
    // lights, for how long, and the area its sprites lay over the screen and their pictures take in memory.
    static partial class SkillStage
    {
        static bool _told;

        // What a rank may not fall short of (Docs/PlayerMotion.md 4): how much of the screen changes at the most, how much of it is
        // bright at the most (both in hundredths), and how long more than a quarter of it is changed.
        static (float Changed, float Bright, float Long) Floor(int level, bool ultimate) =>
            ultimate ? (95, 40, 2.5f) : level >= 23 ? (60, 13, 0.8f) : level >= 11 ? (35, 10, 0.4f) : (12, 6, 0);

        static void Tell(string id, List<Rgba[]> film, Stage stage, int level, bool ultimate)
        {
            // The first use alone: it comes half a second in.
            int cast = Fps / 2, end = Math.Min(film.Count, cast + (int)((ultimate ? 4 : 1.7f) * Fps)), size = stage.Width * stage.Height;
            var still = film[cast - 1];
            float most = 0, sum = 0, bright = 0;
            int wide = 0, last = cast; double gain = 0, litSum = 0;
            for (int f = cast; f < end; f++)
            {
                int changed = 0, lit = 0;
                var now = film[f];
                for (int p = 0; p < size; p++)
                {
                    int dr = Math.Abs(now[p].R - still[p].R), dg = Math.Abs(now[p].G - still[p].G), db = Math.Abs(now[p].B - still[p].B);
                    gain += Math.Max(0, (now[p].R * 3 + now[p].G * 6 + now[p].B) - (still[p].R * 3 + still[p].G * 6 + still[p].B)) / 10.0;
                    if (dr + dg + db <= 36) continue;
                    changed++;
                    int light = now[p].R * 3 + now[p].G * 6 + now[p].B, was = still[p].R * 3 + still[p].G * 6 + still[p].B;
                    if (light > 1500 && light > was + 300) lit++;
                }
                float share = 100f * changed / size;
                most = Math.Max(most, share);
                bright = Math.Max(bright, 100f * lit / size);
                sum += share; litSum += 100f * lit / size;
                if (share >= 25) wide++;
                if (share >= 3) last = f;
            }
            if (!_told) Console.WriteLine($"{"",-18} 바뀐 넓이 최대 평균 | 밝은 넓이 최대 | 25% 넘긴 시간 | 끝난 때 | 조각 | 덧칠(화면 몇 장) | 그림 메모리");
            _told = true;
            Console.WriteLine($"{id,-18} {most,5:0}% {sum / (end - cast),5:0.0}% | {bright,5:0.0}% | {(float)wide / Fps,5:0.00}초 | {(last - cast) / (float)Fps,5:0.00}초 | {stage.MostStamps,4} | {stage.MostCover,5:0.0} | {stage.Memory / 1048576f,5:0.0}MB");
            double n = end - cast, px = 0, cov = 0, shake = 0, shakeMost = 0;
            for (int f = cast; f < end; f++) { px += stage.PerStamps[f]; cov += stage.PerCover[f]; shake += stage.PerShake[f]; shakeMost = Math.Max(shakeMost, stage.PerShake[f]); }
            Console.WriteLine(FormattableString.Invariant($"ROW,{id},{level},{(ultimate ? 1 : 0)},{most:0.0},{sum / n:0.00},{bright:0.0},{litSum / n:0.00},{gain / n / size:0.00},{stage.MostStamps},{px / n:0.0},{stage.MostCover:0.0},{cov / n:0.00},{shakeMost:0.000},{shake / n * 1000:0.00},{(float)wide / Fps:0.00}"));
            var floor = Floor(level, ultimate);
            var wrong = new List<string>();
            if (most < floor.Changed) wrong.Add($"바뀐 넓이가 {floor.Changed:0}%에 못 미친다");
            if (bright < floor.Bright) wrong.Add($"밝은 넓이가 {floor.Bright:0}%에 못 미친다");
            if ((float)wide / Fps < floor.Long) wrong.Add($"25%를 넘긴 시간이 {floor.Long:0.0}초보다 짧다");
            if (stage.MostCover > (ultimate ? FxLayers.MostUltimateCover : FxLayers.MostCover)) wrong.Add("덧칠이 너무 많다");
            if (stage.Memory > (ultimate ? 70 : 30) * 1048576L) wrong.Add("그림 메모리가 너무 크다");
            foreach (string line in wrong) Console.WriteLine($"{"",-18} 기준 미달: {line}");
        }
    }

    sealed partial class Stage
    {
        static readonly System.Reflection.FieldInfo Pool = typeof(WorldView).GetField("_fxPool", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.FieldInfo Target = typeof(WorldView).GetField("_cameraTarget", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        readonly Dictionary<Sprite, long> _pictures = new Dictionary<Sprite, long>();
        // The most area the effects' sprites laid over the screen at once, in screens.
        public float MostCover;

        // The memory of every picture the effects used.
        public long Memory => _pictures.Values.Sum();

        public readonly List<float> PerCover = new List<float>(), PerStamps = new List<float>(), PerShake = new List<float>();
        static readonly System.Reflection.FieldInfo Shaking = typeof(WorldView).GetField("_shake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        void Weigh()
        {
            float area = 0;
            foreach (var one in (List<SpriteRenderer>)Pool.GetValue(_view))
            {
                if (!one.enabled || one.sprite == null) continue;
                float w = one.sprite.rect.width * one.transform.localScale.x, h = one.sprite.rect.height * one.transform.localScale.y;
                // Only what falls on the screen is laid over it.
                var from = (one.transform.position - _camera.transform.position) * Sprites.PixelsPerUnit;
                float across = Math.Min(from.x + w / 2, Width / 2f) - Math.Max(from.x - w / 2, -Width / 2f), down = Math.Min(from.y + h / 2, Height / 2f) - Math.Max(from.y - h / 2, -Height / 2f);
                area += Math.Max(0, across) * Math.Max(0, down);
                _pictures[one.sprite] = (long)(one.sprite.rect.width * one.sprite.rect.height * 4);
            }
            PerCover.Add(area / (Width * Height)); PerStamps.Add((int)Shown.GetValue(_view)); PerShake.Add((float)Shaking.GetValue(_view));
            MostCover = Math.Max(MostCover, area / (Width * Height));
        }
    }
}
