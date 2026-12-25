using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The silk mother on the beats of her attacks (Docs/BossRemake.md 3): her pegs in the floor, the thread from each to
    // whoever is nearest it, and what is seen and heard when the threads are drawn tight, fall and give. And how she lives on
    // it (Docs/Bosses.md): the strands along the floor from peg to peg that hum under a foot, herself running along one or
    // swinging from the roof, the dew she drips, the cocoon the web is tied to. The rules are World.SilkMother.cs; the pegs come as the boss's floor (WorldView.PlagueMarshal.Rot.cs keeps them). ----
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
        // And the strands on the floor, those humming, and how high she hangs (0 on the floor, 1 clear of it).
        public int SilkStrandsShown { get; private set; }
        public int SilkHumming { get; private set; }
        public float SilkHang { get; private set; }

        // Under the bodies, over the scars.
        const int StrandOrder = 46;
        // How high she swings at the end of her swing (tiles), how high over her the roof's end of the thread is, and how
        // long a strand hums on after a foot is off it.
        const float SwingHigh = 2.2f, RoofOver = 10, HumsOn = 0.7f;
        // How far through its time a drop of dew lets go, and from how high (tiles).
        const float DewLetsGo = 0.62f, DewHigh = 4.5f;

        readonly List<SpriteRenderer> _silkStrands = new List<SpriteRenderer>(), _silkDew = new List<SpriteRenderer>();
        readonly Dictionary<(int X, int Y), float> _silkHums = new Dictionary<(int X, int Y), float>();
        readonly List<Vec2> _silkFeet = new List<Vec2>(), _silkPegsAt = new List<Vec2>();
        SpiderStroke _silkStroke;
        Vector3 _silkRoof;
        SpriteRenderer _silkRope;

        // The marks on the floor made into blows to come. Ones called off are dropped.
        // facing: the way she looks, to take the nearer one of two that fall together.
        void TrackSilkStrokes(Vec2 facing)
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
                if (SpiderArt.Idly(beat.Id) || SpiderArt.Beside(beat.Id)) continue;
                bool threads = SpiderArt.OfThreads(beat.Id);
                if (threads && SpiderArt.Tautens(beat.Id))
                {
                    // The one that falls first, of two on their way.
                    var peg = SilkPegOf(hazard, beat);
                    if (!_silkTaut.TryGetValue(peg, out var other) || (1 - view.Progress) * hazard.Duration < (1 - other.Progress) * other.State.Duration) _silkTaut[peg] = view;
                }
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                bool ran = SpiderArt.RunsOn(beat.Id);
                var pair = _silkStrokes.Find(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat && Mathf.Abs(s.Shown - now) < 0.02f && s.Way.Length > 0.3f);
                if (pair != null && Vec2.Dot(hazard.Direction, facing) > Vec2.Dot(pair.Way, facing) + 0.1f && pair.Blow != SpiderPose.Rush && pair.Blow != SpiderPose.Rise) pair.Way = hazard.Direction;
                if (_silkStrokes.Any(s => s.Cause == hazard.Cause && (s.Beat == hazard.Beat && ran || Mathf.Abs(s.Lands - lands) < SilkOneBeat))) continue;
                if (OneBlow(lands)) continue;
                var blow = SpiderArt.BlowOfBeat(attack, beat.Id);
                _silkStrokes.Add(new SpiderStroke(hazard.Cause, hazard.Beat, now, lands, blow, hazard.Shape == HazardShape.Cone || blow == SpiderPose.Rush || blow == SpiderPose.Rise ? hazard.Direction : Vec2.Zero,
                    hazard.Position, hazard.Shape == HazardShape.Line ? hazard.Position + hazard.Direction * hazard.Size : hazard.Position));
                if (blow == SpiderPose.Rush || blow == SpiderPose.Rise) Hear(Sound.SilkTaut, At3(hazard.Position), 0.7f);
                if (threads) Hear(Sound.SilkTaut, At3(hazard.Position), 0.8f);
            }
            _silkStrokes.RemoveAll(s => now > s.Lands + 1.2f || s.Lands > now + 0.1f && !_silkSeen.Contains(s.Cause * 256 + s.Beat));
            _silkStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // A blow of hers that is no beat of an attack, kept with them for what comes after it.
        void StruckBySilk(float lands, SpiderPose blow)
        {
            if (_silkStrokes.Any(s => s.Cause == -1 && Mathf.Abs(s.Lands - lands) < 0.05f)) return;
            _silkStrokes.Add(new SpiderStroke(-1, 0, Time.time, lands, blow, Vec2.Zero, Vec2.Zero, Vec2.Zero));
            _silkStrokes.RemoveAll(s => s.Cause != -1 && OneBlow(s.Lands));
            _silkStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // Whether a beat falls so close behind such a blow that the eye takes the two for one.
        bool OneBlow(float lands) => _silkStrokes.Any(s => s.Cause == -1 && lands > s.Lands - 0.05f && lands < s.Lands + 0.12f);

        // The peg a mark's thread runs from: the tile it lies on, or, for one to the side of it (two drawn from one peg),
        // the peg straight behind it at the sheet's distance.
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
            bool any = SpiderArt.StrokeFrame(_silkStrokes, Time.time, out var struck, out int at, out var stroke, out float hang);
            (SilkHang, _silkStroke) = (hang, stroke);
            if (!any) return false;
            (pose, frame) = (struck, at);
            if (stroke.Way.Length > 0.3f) sector = SectorOf(stroke.Way);
            return true;
        }

        // Hung from the roof: off the floor and leaning with the thread, which runs up out of sight over the middle of her
        // swing; low as she goes through it and high where she turns.
        void HangSilkMother(Body body)
        {
            float px = 1f / Sprites.PixelsPerUnit;
            bool hung = SilkHang > 0 && _silkStroke != null;
            if (hung)
            {
                var stroke = _silkStroke;
                bool swings = stroke.Blow == SpiderPose.Rise;
                var over = swings ? (stroke.From + stroke.To) * 0.5f : stroke.To;
                var roof = new Vector3(over.X, over.Y + RoofOver, 0);
                bool begun = _silkRope != null && _silkRope.enabled;
                _silkRoof = begun ? Vector3.Lerp(_silkRoof, roof, Mathf.Clamp01(Time.deltaTime * 9)) : roof;
                float gone = Mathf.Clamp01((Time.time - stroke.Lands + World.SwingSeconds) / World.SwingSeconds);
                float lift = SilkHang * SwingHigh * (swings ? 1 - 0.75f * Mathf.Sin(gone * Mathf.PI) : 1);
                body.Shape.transform.localPosition += new Vector3(0, lift, 0);
                body.Glow.transform.localPosition = body.Shape.transform.localPosition;
                var at = body.Position + body.Shape.transform.localPosition;
                float lean = Mathf.Clamp(Mathf.Atan2(at.x - _silkRoof.x, _silkRoof.y - at.y) * Mathf.Rad2Deg, -32, 32) * SilkHang;
                body.Shape.transform.localRotation = body.Glow.transform.localRotation = Quaternion.Euler(0, 0, lean);
                if (_silkRope == null) _silkRope = Renderer(_root.transform, "Silk rope", Shapes.Square, SilkColor);
                var tied = at + Quaternion.Euler(0, 0, lean) * new Vector3(0, 1.6f, 0);
                var run = _silkRoof - tied;
                _silkRope.enabled = true;
                _silkRope.color = new Color(SilkColor.r, SilkColor.g, SilkColor.b, 0.9f);
                _silkRope.transform.localPosition = (tied + _silkRoof) / 2;
                _silkRope.transform.localScale = new Vector3(px, run.magnitude, 1);
                _silkRope.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(run.y, run.x) * Mathf.Rad2Deg - 90);
                // Over everybody she goes over.
                body.Shape.sortingOrder = 20600;
                body.Glow.sortingOrder = 20601;
                _silkRope.sortingOrder = 20599;
            }
            else
            {
                if (_silkRope != null) _silkRope.enabled = false;
                body.Shape.transform.localRotation = body.Glow.transform.localRotation = Quaternion.identity;
            }
        }

        // The strands along the floor, from each peg to the next: slack and grey, and one that is trodden on bright and
        // shaking from end to end, for as long as she has the feel of it. Those of a cocoon run to every peg there is.
        void DrawSilkStrands()
        {
            SilkStrandsShown = SilkHumming = 0;
            int used = 0;
            _silkPegsAt.Clear();
            foreach (var pair in _rot)
                if (pair.Value.Kind == BossFloor.Silk && pair.Value.Healed < 0) _silkPegsAt.Add(new Vec2(pair.Key.X + 0.5f, pair.Key.Y + 0.5f));
            foreach (var (from, to) in World.SilkStrands(_silkPegsAt))
            {
                var middle = (from + to) * 0.5f;
                var key = (Mathf.RoundToInt(middle.X * 2), Mathf.RoundToInt(middle.Y * 2));
                foreach (var foot in _silkFeet)
                {
                    if (Vec2.Distance(World.OnStrand(from, to, foot), foot) > World.StrandReach) continue;
                    if (!_silkHums.TryGetValue(key, out float since) || Time.time - since > HumsOn)
                    {
                        Hear(Sound.Twang, At3(foot), 0.5f);
                        Strands(At3(foot), 3, 0.2f);
                    }
                    _silkHums[key] = Time.time;
                }
                float hum = _silkHums.TryGetValue(key, out float at) ? 1 - Mathf.Clamp01((Time.time - at) / HumsOn) : 0;
                if (hum > 0) SilkHumming++;
                SilkStrandsShown++;
                var side = (to - from).Normalized;
                side = new Vec2(-side.Y, side.X);
                const int parts = 6;
                var last = from;
                for (int k = 1; k <= parts; k++)
                {
                    float u = k / (float)parts, shake = hum * 0.16f * Mathf.Sin(u * Mathf.PI * 3) * Mathf.Sin(Time.time * 55);
                    var next = from + (to - from) * u + side * shake;
                    SilkStrand(used++, last, next, hum > 0 ? 1 : 0.6f, hum > 0.3f);
                    last = next;
                }
            }
            if (_silkCocoon is Vec2 cocoon)
                foreach (var peg in _silkPegsAt)
                    if (Vec2.Distance(peg, cocoon) > 1) SilkStrand(used++, cocoon + new Vec2(0, 0.9f), peg + new Vec2(0, 0.3f), 0.35f, false);
            for (int i = used; i < _silkStrands.Count; i++) _silkStrands[i].enabled = false;
            if (_silkPegsAt.Count == 0) _silkHums.Clear();
        }

        bool AtSilkPeg(Vec2 at)
        {
            (int X, int Y) tile = (Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Y));
            return _rot.TryGetValue(tile, out var floor) && floor.Kind == BossFloor.Silk && Vec2.Distance(at, new Vec2(tile.X + 0.5f, tile.Y + 0.5f)) < 0.2f;
        }

        // The cocoon's place, while it stands (DrawProps finds it).
        Vec2? _silkCocoon;

        void SilkStrand(int index, Vec2 from, Vec2 to, float alpha, bool lit)
        {
            var part = Part(_silkStrands, index, StrandOrder);
            Lay(part, from, to, $"fx/strand/{(lit ? 1 : 0)}", 16, px => SpiderArt.Strand(px, lit));
            part.color = new Color(1, 1, 1, alpha);
        }

        // The dew: a drop swelling at the end of its own thread over its mark, and let go in time to fall as the mark is up.
        void DrawSilkDew()
        {
            int used = 0;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (BlowOf(hazard).Boss != SilkMotherId || !(BeatOf(hazard) is BossBeat beat) || !SpiderArt.Idly(beat.Id)) continue;
                float p = view.Progress, fall = Mathf.Clamp01((p - DewLetsGo) / (1 - DewLetsGo)), swell = Mathf.Clamp01(p / DewLetsGo);
                var at = At3(hazard.Position);
                var drop = Part(_silkDew, used++, 20598);
                drop.sprite = Sprites.Centered("fx/silkdew", () => SpiderArt.DewDrop());
                drop.color = Color.white;
                drop.transform.localPosition = at + new Vector3(0, DewHigh * (1 - fall * fall) - 0.25f * swell, 0);
                drop.transform.localScale = new Vector3(1 - 0.25f * fall, 1 + 0.5f * fall, 1) * (0.5f + 1.3f * swell);
                if (fall > 0) continue;
                var thread = Part(_silkDew, used++, 20598);
                thread.sprite = Shapes.Square;
                thread.color = new Color(SilkColor.r, SilkColor.g, SilkColor.b, 0.7f);
                float low = at.y + DewHigh, high = at.y + RoofOver;
                thread.transform.localPosition = new Vector3(at.x, (low + high) / 2, 0);
                thread.transform.localScale = new Vector3(1f / Sprites.PixelsPerUnit, high - low, 1);
            }
            for (int i = used; i < _silkDew.Count; i++) _silkDew[i].enabled = false;
        }

        // Every thread from its peg to whoever is nearest: hanging slack while nothing comes of it. Drawn tight it is where
        // it will fall: down its line, or going round at the length it will swing.
        void DrawSilkThreads()
        {
            SilkPegs = SilkThreadsShown = 0;
            int used = 0;
            _silkFeet.Clear();
            _silkFeet.Add(new Vec2(_self.Position.x, _self.Position.y - _self.Feet));
            foreach (var body in _others.Values)
                if (body.Kind == BodyKind.Player) _silkFeet.Add(new Vec2(body.Position.x, body.Position.y - body.Feet));
            // (A finisher's place has threads of its own: WorldView.SilkMother.Ultimates.cs.)
            bool placed = SilkPlace;
            if (!placed) DrawSilkStrands();
            else
            {
                SilkStrandsShown = SilkHumming = 0;
                foreach (var strand in _silkStrands) strand.enabled = false;
                foreach (var pair in _rot) if (pair.Value.Kind == BossFloor.Silk && pair.Value.Healed < 0) SilkPegs++;
            }
            DrawSilkDew();
            if (!placed && _rot.Count > 0)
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
            if (Named("tear"))
            {
                // She rakes that way of the net open: whoever still stands in it is struck, and then it is the one hole in it.
                SilkNetNow?.Torn();
                BlastLanded(hazard, FxRamp.Mist, sparks: false, light: false, wave: false, scars: SilkPlaceScar);
                for (int i = 1; i <= 4; i++) Strands(at + along * (i * 2.4f), 5, 0.4f);
                Jolt(0.02f, 0.14f);
                if (once) Hear(Sound.SilkBreak, at, 0.8f);
                return true;
            }
            bool venom = id == "near" || Named("reel") || Named("swell") || id == "seep" || Named("dew");
            BlastLanded(hazard, venom ? FxRamp.Leaf : FxRamp.Mist, sparks: false, light: false, wave: false, scars: SceneOf(hazard) != null ? SilkPlaceScar : 0);
            if (once && SpiderArt.OfThreads(id)) SilkFalls++;
            if (Named("pin") || Named("mend") || Named("stake"))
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
            if (Named("glide"))
            {
                // Down the thread she ran by, torn up on both sides of it.
                AddBossFx(BossFx.SilkRush, at, c);
                Kick(at + along * hazard.Size, along, DustColor, 6);
                Jolt(0.05f, 0.3f);
                if (once) Hear(Sound.SilkLash, at, 0.9f);
                return true;
            }
            if (Named("swing"))
            {
                // The wind of her, over the floor all along where she went.
                AddBossFx(BossFx.SilkSwing, at, c);
                Jolt(0.05f, 0.3f);
                if (once) Hear(Sound.Heavy, at + along * hazard.Size * 0.5f);
                return true;
            }
            if (Named("cell"))
            {
                AddBossFx(BossFx.SilkCell, at, c);
                Jolt(0.02f, 0.18f);
                if (once) Hear(Sound.SilkLash, at, 0.6f);
                return true;
            }
            if (Named("dew"))
            {
                for (int i = 0; i < 6; i++) Splat(at + Quaternion.Euler(0, 0, i * 60 + hazard.Id * 17 % 60) * Vector3.right * hazard.Size * (i == 0 ? 0 : 0.6f), 1.4f, false);
                Jolt(0.04f, 0.22f);
                if (once) Hear(Sound.Squelch, at, 0.9f);
                return true;
            }
            if (Named("taut") || Named("strum") || Named("hunt"))
            {
                AddBossFx(BossFx.SilkLash, at, c);
                Jolt(0.06f, 0.3f);
                if (once) Hear(Sound.SilkLash, at);
                return true;
            }
            if (Named("fall") || Named("thud"))
            {
                // Down on it out of the roof, and later once more where she is.
                (SceneNow as SilkCave)?.Fell();
                Impact(at, 1.6f);
                Cracks(at, hazard.Size * 0.9f, 8);
                c.Ramp = FxRamp.Dust;
                c.Plain = true;
                AddBossFx(BossFx.Slam, at, c);
                Strands(at, 12, 1.2f);
                Jolt(0.09f, 0.42f);
                return true;
            }
            if (Named("quake"))
            {
                // All the floor but close round her.
                Shockwave(at, hazard.Size * 0.55f, SilkColor, true);
                Cracks(at, 7, 10);
                for (int i = 0; i < 12; i++) Kick(at + Quaternion.Euler(0, 0, i * 30) * Vector3.right * (hazard.Width + 1.5f + 2.2f * (i % 3)), Quaternion.Euler(0, 0, i * 30) * Vector3.right, SilkColor, 2);
                Jolt(0.1f, 0.5f);
                if (once) Hear(Sound.Boom, at);
                return true;
            }
            if (Named("webs"))
            {
                AddBossFx(BossFx.SilkCell, at, c);
                Jolt(0.02f, 0.16f);
                if (once) Hear(Sound.SilkLash, at, 0.7f);
                return true;
            }
            if (Named("wave"))
            {
                // One way of the net let go: it rings from her out.
                SilkNetNow?.Shook(hazard, false);
                for (int i = 1; i <= 3; i++) Strands(at + along * (i * 3), 4, 0.5f);
                Jolt(0.04f, 0.26f);
                if (once) Hear(Sound.Twang, at + along * 4);
                return true;
            }
            if (Named("flood"))
            {
                SilkNetNow?.Shook(hazard, true);
                Shockwave(at, 13, SilkColor, true);
                for (int i = 0; i < 14; i++) Strands(at + Quaternion.Euler(0, 0, i * 360f / 14) * Vector3.right * (3 + 2.3f * (i % 3)), 3, 0.4f);
                Jolt(0.11f, 0.5f);
                if (once) Hear(Sound.SilkBreak, at);
                return true;
            }
            if (Named("core"))
            {
                AddBossFx(BossFx.SilkKnot, at, c);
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
                    // Silk thrown: the great gob of it.
                    AddBossFx(BossFx.SilkKnot, at, c);
                    Jolt(0.07f, 0.34f);
                    if (once) Hear(Sound.Squelch, at);
                    return true;
            }
        }
    }
}
