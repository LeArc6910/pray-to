using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The silk mother's two finishers (Docs/Bosses.md 실 타고 덮치기, 그물 폭발; what every finisher's place does alike is
    // WorldView.Ultimate.cs, the rules World.SilkMother.Ultimates.cs). ----
    sealed partial class WorldView
    {
        partial void SilkMotherUltimates(UltimateBook book)
        {
            book.Add(new SilkCave(this));
            book.Add(new SilkNet(this));
        }

        // In both of them what she lives on is the place's own: none of the court's strands and slack threads are drawn.
        bool SilkPlace => SceneNow?.Boss == SilkMotherId;
        // What a blow leaves on the floor in them is gone at once: the net itself shows what is torn, and scars of web over it
        // would hide that.
        const float SilkPlaceScar = 0.35f;

        // And what the fight before left goes as they begin.
        void SweepScars()
        {
            foreach (var scar in _scars) Free(scar.Layer);
            _scars.Clear();
        }

        SilkNet SilkNetNow => SceneNow as SilkNet;

        // Everyone there, by the place in the world the rules take them to be at; -1 is oneself.
        IEnumerable<(int Id, Vec2 At)> SilkEveryone()
        {
            yield return (-1, new Vec2(_self.Position.x, _self.Position.y));
            foreach (var pair in _others)
                if (pair.Value.Kind == BodyKind.Player) yield return (pair.Key, new Vec2(pair.Value.Position.x, pair.Value.Position.y));
        }

        // The thread_drop: a black hole in the rock, wet, she over the middle of it on a thread from the roof, and from that
        // thread one to everyone. Gone round behind a peg it is wound there, and is seen to be: it goes to the peg, and from
        // there to its end. At the end of it the threads give, and curl up into the dark.
        sealed class SilkCave : UltimateScene
        {
            const float Roof = 11.5f, KnotHigh = 0.5f, HandHigh = 0.45f, RunsAt = 1.0f, RunsIn = 0.45f, CurlSeconds = 0.6f;

            readonly List<SpriteRenderer> _threads = new List<SpriteRenderer>();
            readonly Dictionary<int, Vec2> _wound = new Dictionary<int, Vec2>();
            readonly Dictionary<int, float> _windAt = new Dictionary<int, float>();
            readonly List<Vec2> _pegs = new List<Vec2>(), _ends = new List<Vec2>();
            float _gone = -1;
            SpriteRenderer _knot;

            public SilkCave(WorldView view) : base(view, SilkMotherId, "thread_drop") { }

            public override Color Edge => new Color(0.42f, 0.52f, 0.62f);
            public override int Song => 1;
            // (The host has her down as the third shaking of the floor ends, if she is to be; else there is a blow or two yet.)
            public override bool Last(BossBeat beat) => beat.Id == (View._bossPhaseInView >= 3 ? "thud3" : "strum3");

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "silkcave", Style = LetterStyle.Serif, MarginX = 22, MarginY = 26, Picture = SilkCaveArt.Name, Comes = new[] { 0, 0.06f, 0.12f, 0.18f, 0.25f, 0.32f, 0.4f },
                Band = false, High = 0.44f, Up = 0.56f, Drift = 0.1f, Sounds = Sound.SilkTaut, SoundsAt = 2,
            };

            protected override void Plan()
            {
                Ground("silkcave", (x, y, _) => SilkCaveArt.Floor(x, y));
                var deep = SilkCaveArt.Deep;
                Round("silkcave", new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.97f);
                float px = Sprites.PixelsPerUnit, wide = SilkCaveArt.CurtainWidth / px, high = SilkCaveArt.CurtainHeight / px;
                for (int i = -3; i <= 3; i++)
                {
                    int v = ((i % SilkCaveArt.Curtains) + SilkCaveArt.Curtains) % SilkCaveArt.Curtains;
                    Piece("Silk curtain", CurtainOf(v), new Vector3(i * wide * 0.97f, Half + high / 2 - 0.9f, 0), RoundOrder + 1, 0.9f, flip: i % 2 != 0);
                }
                foreach (int side in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++)
                        Piece("Silk curtain", CurtainOf((i + (side > 0 ? 1 : 0)) % SilkCaveArt.Curtains), new Vector3(side * (Half + wide / 2 + 0.3f + 1.2f * (i % 2)), Half - 3.5f - i * 4.6f, 0), RoundOrder + 1, 0.7f, flip: side < 0);
                Ready(KnotOf);
            }

            static System.Func<Sprite> CurtainOf(int variant) => () => Sprites.Centered($"fx/silkcave/curtain{variant}", () => SilkCaveArt.Curtain(variant));
            static Sprite KnotOf() => Sprites.Centered("fx/silkcave/knot", SilkCaveArt.Knot);

            protected override void Begins()
            {
                View.SweepScars();
                _wound.Clear();
                _windAt.Clear();
                _ends.Clear();
                _gone = -1;
            }

            protected override void Ends(bool whole)
            {
                _gone = Time.time;
                if (whole || View.ActiveBoss is EntityView boss && boss.BossState == BossState.Stun) View.Hear(Sound.SilkBreak, Middle, 0.8f);
            }

            // She has come down by them: none is wound on anything any more.
            public void Fell() => _wound.Clear();

            protected override void Moves(float strength)
            {
                int used = 0;
                if (Runs && strength > 0) used = Strung(strength);
                else if (_gone >= 0 && Time.time - _gone < CurlSeconds) used = Curling((Time.time - _gone) / CurlSeconds);
                for (int i = used; i < _threads.Count; i++) _threads[i].enabled = false;
                if (_knot == null)
                {
                    if (used == 0) return;
                    _knot = Renderer(View._root.transform, "Silk knot", KnotOf(), Color.clear);
                    _knot.sortingOrder = DarkOrder + 16;
                }
                _knot.enabled = Runs && used > 0;
                _knot.transform.localPosition = Middle + new Vector3(0, KnotHigh, 0);
                _knot.color = new Color(1, 1, 1, strength);
            }

            int Strung(float strength)
            {
                _pegs.Clear();
                foreach (var pair in View._rot)
                    if (pair.Value.Kind == BossFloor.Silk && pair.Value.Healed < 0) _pegs.Add(new Vec2(pair.Key.X + 0.5f, pair.Key.Y + 0.5f));
                float pull = 0;
                foreach (var view in View._client.Hazards())
                    if (View.SceneOf(view.State) == this && View.BeatOf(view.State) is BossBeat beat && beat.Id.StartsWith("taut", System.StringComparison.Ordinal)) pull = Mathf.Max(pull, view.Progress);
                var middle = new Vec2(Middle.x, Middle.y);
                var knot = middle + new Vec2(0, KnotHigh);
                int used = 0;
                // Down out of the roof, three of them together.
                float down = Mathf.Clamp01((Since - 0.3f) / 0.4f);
                for (int i = -1; i <= 1; i++)
                    Line(used++, middle + new Vec2(i / (float)Sprites.PixelsPerUnit, Roof), new Vec2(knot.X + i / (float)Sprites.PixelsPerUnit, Mathf.Lerp(middle.Y + Roof, knot.Y, down)), strength * (i == 0 ? 1 : 0.55f), i == 0);
                float reach = Mathf.Clamp01((Since - RunsAt) / RunsIn);
                _ends.Clear();
                if (reach <= 0) return used;
                foreach (var (id, at) in View.SilkEveryone())
                {
                    if (_wound.TryGetValue(id, out var was) && !_pegs.Contains(was)) _wound.Remove(id);
                    if (!_wound.ContainsKey(id))
                        foreach (var peg in _pegs)
                        {
                            if (!World.Winds(middle, at, peg)) continue;
                            _wound[id] = peg;
                            _windAt[id] = Time.time;
                            var tied = new Vector3(peg.X, peg.Y, 0);
                            View.Hear(Sound.Twang, tied, id < 0 ? 0.9f : 0.5f);
                            View.Strands(tied, 10, 0.3f);
                            break;
                        }
                    var hand = at + new Vec2(0, HandHigh);
                    float alpha = strength * (id < 0 ? 1 : 0.6f), shake = pull * 0.06f * Mathf.Sin(Time.time * 70 + id);
                    if (_wound.TryGetValue(id, out var on))
                    {
                        // Tight from the middle to the peg, wound on it, and only loose from there.
                        var tied = new Vec2(on.X, on.Y - 0.5f + SpiderArt.PegTied);
                        float fresh = 1 - Mathf.Clamp01((Time.time - _windAt[id]) / 0.35f);
                        Line(used++, knot, tied + new Vec2(0, shake), alpha, true);
                        Line(used++, knot + new Vec2(0, 1f / Sprites.PixelsPerUnit), tied + new Vec2(0, shake + 1f / Sprites.PixelsPerUnit), alpha, true);
                        for (int k = 0; k < 3; k++)
                            Line(used++, tied + new Vec2(-0.3f - 0.2f * fresh, (k - 1) * 0.14f - 0.04f), tied + new Vec2(0.3f + 0.2f * fresh, (k - 1) * 0.14f + 0.04f), strength, true);
                        used = Slack(used, tied, hand, alpha * 0.6f, 0.5f);
                        _ends.Add(on);
                    }
                    else
                    {
                        var to = knot + (hand - knot) * reach;
                        if (pull > 0) Line(used++, knot, to + new Vec2(shake, shake), alpha, true);
                        else used = Slack(used, knot, to, alpha * 0.85f, Mathf.Max(0.15f, 0.9f - 0.08f * Vec2.Distance(knot, to)));
                        _ends.Add(at);
                    }
                }
                return used;
            }

            int Slack(int used, Vec2 from, Vec2 to, float alpha, float sag)
            {
                const int parts = 5;
                var last = from;
                sag += 0.05f * Mathf.Sin(Time.time * 2.1f + to.X);
                for (int k = 1; k <= parts; k++)
                {
                    float u = k / (float)parts;
                    var next = from + (to - from) * u + new Vec2(0, -4 * sag * u * (1 - u));
                    Line(used++, last, next, alpha, false);
                    last = next;
                }
                return used;
            }

            // Let go at their lower ends: each is taken up, coiling as it goes.
            int Curling(float gone)
            {
                int used = 0;
                var roof = new Vec2(Middle.x, Middle.y + Roof);
                float up = gone * gone;
                for (int i = -1; i < _ends.Count; i++)
                {
                    var foot = i < 0 ? new Vec2(Middle.x, Middle.y) : _ends[i];
                    var last = roof;
                    const int parts = 14;
                    for (int k = 1; k <= parts; k++)
                    {
                        float u = k / (float)parts, coil = Mathf.Max(0, u - 0.45f) * 1.8f * Mathf.Min(1, gone * 3);
                        var next = roof + (foot - roof) * (u * (1 - up)) + new Vec2(Mathf.Sin(u * 17 + i * 2) * coil, Mathf.Cos(u * 17 + i * 2) * coil * 0.6f);
                        Line(used++, last, next, 1 - 0.6f * gone, true);
                        last = next;
                    }
                }
                return used;
            }

            void Line(int index, Vec2 from, Vec2 to, float alpha, bool taut)
            {
                int frame = (Mathf.FloorToInt(Time.time * 6) + index) % ForceArt.Frames;
                var part = View.Part(_threads, index, DarkOrder + 14);
                Lay(part, from, to, $"fx/thread/{frame}", 16, px => ForceArt.Thread(px, frame));
                part.color = taut ? new Color(1, 1, 1, alpha) : new Color(ThreadColor.r, ThreadColor.g, ThreadColor.b, alpha);
            }
        }

        // The web_burst: nothing but black, and one net of silver over all of it with her in the middle, eight ways round.
        // The way she has torn hangs open and is the one place it does not reach. What is about to shake takes light first
        // and trembles, from the far side of it round; where a cocoon has been cut open it goes dark, and stays so. At the
        // end all of it is drawn in to her.
        sealed class SilkNet : UltimateScene
        {
            // It is drawn in only once the light of the last blow has gone from it, and all of that within the time its place
            // takes to go (0.8 s, UltimateScene.Draw), after which nothing of it is drawn.
            const float SpinSeconds = 0.45f, DrawnAfter = 0.26f, DrawnSeconds = 0.5f, Rings = 0.4f;
            const int Ways = World.WebWays;

            readonly List<SpriteRenderer> _ways = new List<SpriteRenderer>(), _lit = new List<SpriteRenderer>();
            // By the way they are counted from the torn one (0), once round.
            readonly float[] _glow = new float[Ways], _struck = new float[Ways];
            readonly Dictionary<int, Vec2> _sacs = new Dictionary<int, Vec2>();
            readonly List<int> _cut = new List<int>(), _left = new List<int>();
            Vec2 _tear = new Vec2(1, 0);
            int _spun = -1;
            float _spunAt = -100, _tornAt = -100, _gone = -1, _flood;

            public SilkNet(WorldView view) : base(view, SilkMotherId, "web_burst") { }

            public override Color Edge => new Color(0.74f, 0.82f, 0.92f);
            public override int Song => 2;
            public override bool Last(BossBeat beat) => beat.Id == "flood3";

            // Cocoons cut open in the net there is now, for the playtests.
            public int Opened => _cut.Count;

            protected override NameCut Cut { get; } = new NameCut
            {
                Key = "silknet", Style = LetterStyle.Serif, MarginX = 34, MarginY = 24, Picture = SilkNetArt.Name, Comes = new[] { 0, 0.08f, 0.16f, 0.24f, 0.32f, 0.4f },
                Band = false, High = 0.42f, Up = 0.52f, Drift = 0.15f, Sounds = Sound.Twang, SoundsAt = 3,
            };

            protected override void Plan()
            {
                Ground("silknet", (x, y, _) => SilkNetArt.Floor(x, y));
                var deep = SilkNetArt.Deep;
                Round("silknet", new Color(deep.R / 255f, deep.G / 255f, deep.B / 255f), 0.95f);
                for (int look = 0; look < SilkNetArt.Looks; look++) Ready(WayOf(look));
            }

            static System.Func<Sprite> WayOf(int look) => () => Sprites.Get($"fx/silknet/way{look}", () => SilkNetArt.Way(look), new Vector2(0, 0.5f));

            protected override void Begins()
            {
                View.SweepScars();
                _spun = -1;
                (_gone, _tornAt, _flood) = (-1, -100, 0);
                _sacs.Clear();
                _cut.Clear();
                for (int i = 0; i < Ways; i++) _struck[i] = -100;
            }

            protected override void Ends(bool whole) => _gone = Time.time;

            static int Index(int way) => ((way % Ways) + Ways) % Ways;
            int IndexOf(Vec2 way) => Index(World.WebWay(_tear, way));

            // Whether the shaking does not come there: the torn one, and all between it and one cut open.
            bool Spared(int index)
            {
                int way = index > Ways / 2 ? index - Ways : index;
                if (way == 0) return true;
                foreach (int cut in _cut) if (cut > 0 == way > 0 && Mathf.Abs(cut) >= Mathf.Abs(way)) return true;
                return false;
            }

            public void Torn() => _tornAt = Time.time;

            public void Shook(HazardState hazard, bool all)
            {
                for (int i = 0; i < Ways; i++) if (all ? !Spared(i) : i == IndexOf(hazard.Direction)) _struck[i] = Time.time;
            }

            protected override void Moves(float strength)
            {
                float now = Time.time, drawn = _gone >= 0 ? Mathf.Clamp01((now - _gone - DrawnAfter) / DrawnSeconds) : 0;
                for (int i = 0; i < Ways; i++) _glow[i] = 0;
                float flood = 0;
                foreach (var view in View._client.Hazards())
                {
                    if (View.SceneOf(view.State) != this || !(View.BeatOf(view.State) is BossBeat beat)) continue;
                    string id = beat.Id;
                    if (id.StartsWith("tear", System.StringComparison.Ordinal))
                    {
                        int one = view.State.Cause * 256 + view.State.Beat;
                        if (_spun == one) continue;
                        (_spun, _spunAt, _tornAt, _tear) = (one, now, -100, view.State.Direction);
                        _cut.Clear();
                        _sacs.Clear();
                    }
                    else if (id.StartsWith("wave", System.StringComparison.Ordinal))
                    {
                        int way = IndexOf(view.State.Direction);
                        _glow[way] = Mathf.Max(_glow[way], view.Progress);
                    }
                    else if (id.StartsWith("flood", System.StringComparison.Ordinal)) flood = Mathf.Max(flood, view.Progress);
                }
                Sacs(now);
                _flood = flood;
                bool on = _spun >= 0 && strength > 0 && drawn < 1;
                // The dark goes from behind it first: the net itself stays bright until it is all in her.
                if (_gone >= 0) strength = 1 - drawn * drawn * drawn;
                float spun = Mathf.Clamp01((now - _spunAt) / SpinSeconds), size = (1 - (1 - spun) * (1 - spun)) * (1 - drawn * drawn);
                for (int i = 0; i < Ways; i++)
                {
                    var net = View.Part(_ways, i, StrandOrder);
                    var lit = View.Part(_lit, i, StrandOrder + 1);
                    if (!on)
                    {
                        net.enabled = lit.enabled = false;
                        continue;
                    }
                    bool spared = Spared(i), torn = i == 0 && _tornAt > 0;
                    float glow = spared ? 0 : Mathf.Max(_glow[i], flood), rung = 1 - Mathf.Clamp01((now - _struck[i]) / Rings);
                    float shake = Settings.ReduceMotion ? 0 : (0.7f * glow + 1.6f * rung) * Mathf.Sin(now * 60 + i * 1.7f);
                    var turn = Quaternion.Euler(0, 0, _tear.Angle * Mathf.Rad2Deg + i * 360f / Ways + shake);
                    net.sprite = WayOf(torn ? SilkNetArt.Torn : SilkNetArt.Whole)();
                    lit.sprite = WayOf(SilkNetArt.Lit)();
                    foreach (var part in new[] { net, lit })
                    {
                        part.transform.localPosition = Middle;
                        part.transform.localRotation = turn;
                        part.transform.localScale = new Vector3(size, size, 1);
                    }
                    net.color = new Color(1, 1, 1, strength * (torn ? 0.8f : spared ? 0.28f : 0.85f));
                    float bright = Mathf.Max(glow > 0 ? 0.2f + 0.6f * glow : 0, rung * rung);
                    lit.enabled = bright > 0;
                    lit.color = new Color(1, 1, 1, strength * bright);
                }
            }

            // Whether an egg there is one of the cocoons hung in the net, and not one she laid about her before.
            public bool Hangs(Vec2 at) => _spun >= 0 && Mathf.Abs(Vec2.Distance(at, new Vec2(Middle.x, Middle.y)) - World.SacOut) < 0.3f;

            // The cocoons hung in it. One that is there no longer has been cut open, but for those that go as all of it shakes.
            void Sacs(float now)
            {
                _left.Clear();
                foreach (var pair in _sacs) if (!View._propSprites.ContainsKey(pair.Key)) _left.Add(pair.Key);
                foreach (int id in _left)
                {
                    var at = _sacs[id];
                    _sacs.Remove(id);
                    int way = World.WebWay(_tear, at - new Vec2(Middle.x, Middle.y));
                    if (_flood > 0.9f || _gone >= 0 || way == 0 || _cut.Contains(way)) continue;
                    _cut.Add(way);
                    var there = new Vector3(at.X, at.Y, 0);
                    View.Strands(there, 16, 0.3f);
                    View.Hear(Sound.SilkBreak, there);
                }
                if (_spun < 0 || !Runs) return;
                foreach (int id in View._propSprites.Keys)
                    if (!_sacs.ContainsKey(id) && View._propsKnown.TryGetValue(id, out var prop) && prop.Kind == PropKind.Egg && Hangs(prop.At)) _sacs[id] = prop.At;
            }
        }
    }
}
