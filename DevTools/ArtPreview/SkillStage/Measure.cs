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

        static void Tell(string id, List<Rgba[]> film, Stage stage, bool ultimate)
        {
            // The first use alone: it comes half a second in.
            int cast = Fps / 2, end = Math.Min(film.Count, cast + (int)((ultimate ? 4 : 1.7f) * Fps)), size = stage.Width * stage.Height;
            var still = film[cast - 1];
            float most = 0, sum = 0, bright = 0;
            int wide = 0, last = cast;
            for (int f = cast; f < end; f++)
            {
                int changed = 0, lit = 0;
                var now = film[f];
                for (int p = 0; p < size; p++)
                {
                    int dr = Math.Abs(now[p].R - still[p].R), dg = Math.Abs(now[p].G - still[p].G), db = Math.Abs(now[p].B - still[p].B);
                    if (dr + dg + db <= 36) continue;
                    changed++;
                    int light = now[p].R * 3 + now[p].G * 6 + now[p].B, was = still[p].R * 3 + still[p].G * 6 + still[p].B;
                    if (light > 1500 && light > was + 300) lit++;
                }
                float share = 100f * changed / size;
                most = Math.Max(most, share);
                bright = Math.Max(bright, 100f * lit / size);
                sum += share;
                if (share >= 25) wide++;
                if (share >= 3) last = f;
            }
            if (!_told) Console.WriteLine($"{"",-18} 바뀐 넓이 최대 평균 | 밝은 넓이 최대 | 25% 넘긴 시간 | 끝난 때 | 조각 | 덧칠(화면 몇 장) | 그림 메모리");
            _told = true;
            Console.WriteLine($"{id,-18} {most,5:0}% {sum / (end - cast),5:0.0}% | {bright,5:0.0}% | {(float)wide / Fps,5:0.00}초 | {(last - cast) / (float)Fps,5:0.00}초 | {stage.MostStamps,4} | {stage.MostCover,5:0.0} | {stage.Memory / 1048576f,5:0.0}MB");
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
            MostCover = Math.Max(MostCover, area / (Width * Height));
        }
    }
}
