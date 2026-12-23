using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The silk mother on the beats of her attacks (Docs/BossRemake.md 3): her pegs in the floor, the thread from each to
    // whoever is nearest it, and what is seen and heard when the threads are drawn tight, fall and give. The rules are
    // World.SilkMother.cs; the pegs come as the boss's floor (WorldView.PlagueMarshal.Rot.cs keeps them). ----
    sealed partial class WorldView
    {
        const string SilkMotherId = "silk_mother";
        const float SilkOneBeat = 0.25f;

        readonly List<SpiderStroke> _silkStrokes = new List<SpiderStroke>();
        readonly HashSet<int> _silkSeen = new HashSet<int>();
        readonly Dictionary<int, float> _silkStruck = new Dictionary<int, float>();
        readonly List<SpriteRenderer> _silkLines = new List<SpriteRenderer>();
        readonly List<Vec2> _silkPeople = new List<Vec2>();
        readonly Dictionary<(int X, int Y), HazardView> _silkTaut = new Dictionary<(int X, int Y), HazardView>();

        // For the playtests: her pegs in the floor now, the threads drawn from them, and times her threads fell.
        public int SilkPegs { get; private set; }
        public int SilkThreadsShown { get; private set; }
        public int SilkFalls { get; private set; }

        // The marks on the floor made into blows to come. Ones called off are dropped.
        void TrackSilkStrokes()
        {
            float now = Time.time;
            _silkSeen.Clear();
            _silkTaut.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != SilkMotherId || !(BeatOf(hazard) is BossBeat beat)) continue;
                _silkSeen.Add(hazard.Cause * 256 + hazard.Beat);
                bool threads = SpiderArt.OfThreads(beat.Id);
                if (threads && SpiderArt.Tautens(beat.Id))
                {
                    // The one that falls first, of two on their way.
                    var peg = SilkPegOf(hazard, beat);
                    if (!_silkTaut.TryGetValue(peg, out var other) || (1 - view.Progress) * hazard.Duration < (1 - other.Progress) * other.State.Duration) _silkTaut[peg] = view;
                }
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                bool ran = SpiderArt.RunsOn(beat.Id);
                if (_silkStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < SilkOneBeat))) continue;
                var blow = SpiderArt.BlowOfBeat(attack, beat.Id);
                _silkStrokes.Add(new SpiderStroke(hazard.Cause, hazard.Beat, now, lands, blow, hazard.Shape == HazardShape.Cone ? hazard.Direction : Vec2.Zero));
                if (threads) Hear(Sound.SilkTaut, At3(hazard.Position), 0.8f);
            }
            _silkStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_silkSeen.Contains(s.Cause * 256 + s.Beat));
            _silkStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // The peg a mark's thread runs from: the tile it lies on, or, for one a stretch along the thread (rush) or to the
        // side of it (two drawn from one peg), the peg straight behind it at the sheet's distance.
        (int X, int Y) SilkPegOf(HazardState hazard, BossBeat beat)
        {
            var peg = (Mathf.FloorToInt(hazard.Position.X), Mathf.FloorToInt(hazard.Position.Y));
            if (hazard.Shape != HazardShape.Line || _rot.ContainsKey(peg)) return peg;
            float aside = beat.Gap * (beat.Count - 1) / 2f, least = 0.6f;
            foreach (var pair in _rot)
            {
                if (pair.Value.Kind != BossFloor.Silk || pair.Value.Healed >= 0) continue;
                var to = hazard.Position - new Vec2(pair.Key.X + 0.5f, pair.Key.Y + 0.5f);
                float along = Vec2.Dot(to, hazard.Direction), off = Mathf.Abs(Mathf.Abs(to.X * hazard.Direction.Y - to.Y * hazard.Direction.X) - aside);
                if (along < -0.5f || along > beat.Size * beat.Again || off >= least) continue;
                least = off;
                peg = pair.Key;
            }
            return peg;
        }

        // Her pose for the blows on their way, turned to the one she strikes.
        bool SilkStrokePose(ref int sector, ref SpiderPose pose, ref int frame)
        {
            if (!SpiderArt.StrokeFrame(_silkStrokes, Time.time, out var struck, out int at, out var stroke)) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // Every thread from its peg to whoever is nearest: hanging slack while nothing comes of it. Drawn tight it is where
        // it will fall: down its line, or going round at the length it will swing.
        void DrawSilkThreads()
        {
            SilkPegs = SilkThreadsShown = 0;
            int used = 0;
            if (_rot.Count > 0)
            {
                _silkPeople.Clear();
                _silkPeople.Add(new Vec2(_self.Position.x, _self.Position.y));
                foreach (var body in _others.Values)
                    if (body.Kind == BodyKind.Player) _silkPeople.Add(new Vec2(body.Position.x, body.Position.y));
                int ripple = Mathf.FloorToInt(Time.time * 6);
                foreach (var pair in _rot)
                {
                    var patch = pair.Value;
                    if (patch.Kind != BossFloor.Silk || patch.Healed >= 0) continue;
                    SilkPegs++;
                    var peg = new Vec2(pair.Key.X + 0.5f, pair.Key.Y + 0.5f);
                    var tied = new Vec2(peg.X, pair.Key.Y + SpiderArt.PegTied);
                    int end = World.ThreadEnd(peg, _silkPeople);
                    bool own = end == 0;
                    var hand = _silkPeople[end] + new Vec2(0, 0.45f);
                    int frame = (ripple + pair.Key.X * 3 + pair.Key.Y) % ForceArt.Frames;
                    float grown = Mathf.Clamp01((Time.time - patch.Since) / 0.25f);
                    float pull = 0;
                    if (_silkTaut.TryGetValue(pair.Key, out var view))
                    {
                        var hazard = view.State;
                        pull = Mathf.Clamp01(view.Progress * 1.6f);
                        float tremble = (1 - view.Progress) * 0.05f * Mathf.Sin(Time.time * 70 + pair.Key.X);
                        var side = new Vec2(-hazard.Direction.Y, hazard.Direction.X) * tremble;
                        if (hazard.Shape == HazardShape.Line)
                            // From its own peg, though what falls begins farther down it or to its side.
                            SilkLine(used++, tied, peg + hazard.Direction * (Vec2.Dot(hazard.Position - peg, hazard.Direction) + hazard.Size) + side, frame, 0.35f + 0.65f * pull, true);
                        else if (hazard.Shape == HazardShape.Ring)
                        {
                            // Round faster and faster, once and a half, to where it is let go.
                            float way = hazard.Direction.Angle + 3 * Mathf.PI * view.Progress * view.Progress, far = (hazard.Size + hazard.Width) / 2;
                            SilkLine(used++, tied, peg + new Vec2(Mathf.Cos(way), Mathf.Sin(way)) * far, frame, 0.35f + 0.65f * pull, true);
                        }
                    }
                    // Slack: it hangs between the two, less the longer it is.
                    float length = Vec2.Distance(tied, hand), sag = Mathf.Max(0, 1.1f - 0.09f * length) * (1 - pull) + 0.05f * Mathf.Sin(Time.time * 2.3f + pair.Key.X + pair.Key.Y * 2);
                    var reach = tied + (hand - tied) * grown;
                    const int parts = 4;
                    var last = tied;
                    for (int k = 1; k <= parts; k++)
                    {
                        float u = k / (float)parts;
                        var to = tied + (reach - tied) * u + new Vec2(0, -4 * sag * u * (1 - u));
                        SilkLine(used++, last, to, frame, (own ? 0.8f : 0.4f) * (1 - 0.45f * pull), false);
                        last = to;
                    }
                    SilkThreadsShown++;
                }
            }
            for (int i = used; i < _silkLines.Count; i++) _silkLines[i].enabled = false;
        }

        void SilkLine(int index, Vec2 from, Vec2 to, int frame, float alpha, bool taut)
        {
            var part = Part(_silkLines, index, DarkOrder + 14);
            Lay(part, from, to, $"fx/thread/{frame}", 16, px => ForceArt.Thread(px, frame));
            part.color = taut ? new Color(1, 1, 1, alpha) : new Color(ThreadColor.r, ThreadColor.g, ThreadColor.b, alpha);
        }

        // Where one of her beats lands. A beat of many marks (a thread from every peg) is heard and felt once.
        bool SilkBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction);
            bool once = KyleOnce(_silkStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            var c = new BossContext { Ramp = FxRamp.Mist, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu };
            string id = beat.Id;
            bool Named(string name) => id.StartsWith(name, System.StringComparison.Ordinal);
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            bool venom = id == "near" || Named("reel") || Named("swell") || id == "seep";
            BlastLanded(hazard, venom ? FxRamp.Leaf : FxRamp.Mist, sparks: false, light: false, wave: false);
            if (once && SpiderArt.OfThreads(id)) SilkFalls++;
            if (Named("pin") || Named("mend"))
            {
                Pierce(at, 1);
                Strands(at, 6, 0.4f);
                Jolt(0.03f, 0.16f);
                if (once) Hear(Sound.SilkPin, at);
                return true;
            }
            if (Named("pull") || Named("snap") || Named("weave") || Named("lace"))
            {
                c.Big = Named("snap");
                AddBossFx(BossFx.SilkLash, at, c);
                Jolt(c.Big ? 0.1f : 0.06f, c.Big ? 0.42f : 0.28f);
                if (once) Hear(c.Big ? Sound.SilkBreak : Sound.SilkLash, at);
                return true;
            }
            if (Named("rush"))
            {
                AddBossFx(BossFx.SilkRush, at, c);
                Jolt(0.03f, 0.22f);
                if (once) Hear(Sound.SilkLash, at, 0.75f);
                return true;
            }
            if (Named("sway"))
            {
                c.Inner = c.Width;
                AddBossFx(BossFx.SilkWhirl, at, c);
                Jolt(0.05f, 0.24f);
                if (once) Hear(Sound.SilkLash, at, 0.9f);
                return true;
            }
            if (Named("reel") || Named("swell") || id == "seep")
            {
                // Venom: the bead that ran down the thread, the peg's lump leaking, or what came up underfoot.
                for (int i = 0; i < 4; i++) Splat(at + Quaternion.Euler(0, 0, i * 90 + hazard.Id * 17 % 90) * Vector3.right * hazard.Size * (i == 0 ? 0 : 0.55f), 1.2f, false);
                Jolt(0.04f, 0.2f);
                if (once) Hear(Sound.Squelch, at, 0.8f);
                return true;
            }
            if (Named("knot"))
            {
                AddBossFx(BossFx.SilkKnot, at, c);
                Jolt(0.1f, 0.42f);
                if (once)
                {
                    Hear(Sound.SilkBreak, at);
                    Hear(Sound.Squelch, at, 0.6f);
                }
                return true;
            }
            switch (id)
            {
                case "leg":
                case "leg2":
                    // Four legs of one side at once, laid flat over the floor: the point far out, the floor torn along it.
                    Pierce(at + along * (hazard.Size * 0.7f), 1.3f);
                    for (float d = 2; d < hazard.Size; d += 2.2f)
                    {
                        Bits(at + along * d, Vector3.up, RockColor, 2);
                        Cracks(at + along * d, 0.5f, 2);
                    }
                    Jolt(0.12f, 0.55f);
                    if (!once) return true;
                    ScreenFlash(new Color(0.88f, 1f, 0.8f, 0.3f), 0.12f);
                    Hear(Sound.Boom, at, 0.9f);
                    Hear(Sound.Thump, at);
                    return true;
                case "arc":
                    c.Width = hazard.Width;
                    c.Ramp = FxRamp.Dust;
                    AddBossFx(BossFx.Sweep, at, c);
                    Jolt(0.08f, 0.32f);
                    if (once) Hear(Sound.Thump, at);
                    return true;
                case "bite":
                    // Her fangs shut on what the threads drew in: venom off them the way she bit.
                    for (int i = -2; i <= 2; i++) Splat(at + Quaternion.Euler(0, 0, i * hazard.Width * 0.2f) * along * (2.5f + 1.5f * (i & 1)), 1, false);
                    c.Width = hazard.Width;
                    c.Ramp = FxRamp.Heal;
                    AddBossFx(BossFx.Sweep, at, c);
                    Jolt(0.1f, 0.4f);
                    if (once) Hear(Sound.Thump, at);
                    return true;
                case "land":
                case "crash":
                case "under":
                    Impact(at, 1.5f);
                    Cracks(at, hazard.Size * 0.8f, 7);
                    c.Ramp = FxRamp.Dust;
                    c.Plain = true;
                    AddBossFx(BossFx.Slam, at, c);
                    Strands(at, 8, 1.2f);
                    return true;
                case "near":
                    // Venom over the floor, spat round her in a turn.
                    for (int i = 0; i < 6; i++)
                    {
                        float far = hazard.Shape == HazardShape.Ring ? (hazard.Size + hazard.Width) / 2 : hazard.Size * 0.55f;
                        Splat(at + Quaternion.Euler(0, 0, i * 60 + hazard.Id * 17 % 60) * Vector3.right * far, 1.3f, false);
                    }
                    Jolt(0.05f, 0.22f);
                    return true;
                default:
                    // Silk thrown: the great gob of it, or the ring that goes out under her as she comes down.
                    if (hazard.Shape == HazardShape.Circle) AddBossFx(BossFx.SilkKnot, at, c);
                    else
                    {
                        c.Inner = c.Width;
                        AddBossFx(BossFx.SilkWhirl, at, c);
                    }
                    Jolt(0.07f, 0.34f);
                    if (once) Hear(Sound.Squelch, at);
                    return true;
            }
        }
    }
}
