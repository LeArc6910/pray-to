using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The tide serpent on the beats of its attacks (Docs/BossRemake.md 4): its body for each of them, the water
    // running in and out over the hall, and the loops of its back that break it. The rules are World.TideSerpent.cs, the
    // deep water comes as the boss's floor (WorldView.PlagueMarshal.Rot.cs draws it). ----
    sealed partial class WorldView
    {
        const string SerpentId = "tide_serpent";
        const float SerpentOneBeat = 0.25f;
        const float SerpentWashStrength = 0.4f;
        // Over the burning of its mark and the water it throws up (both of the boss's effects), under the texts.
        const int SerpentLoopOrder = 19990;
        // The joints of its back lie this far apart (tiles), come up one after another within so long, and stay so long.
        const float SerpentJoint = 0.62f, SerpentUp = 0.12f, SerpentStays = 0.62f;
        // How long the floor stays wet where the water has gone, and the mask no standing water has.
        const float SerpentWetSeconds = 3.2f;
        const int SerpentWetMask = 16;

        readonly List<SerpentStroke> _serpentStrokes = new List<SerpentStroke>();
        readonly HashSet<int> _serpentSeen = new HashSet<int>();
        readonly Dictionary<int, float> _serpentStruck = new Dictionary<int, float>();
        // Whether a mark lay under water when it was last seen: what the tide is about to take, or give back.
        readonly Dictionary<int, bool> _serpentWet = new Dictionary<int, bool>();

        // For the playtests: tiles of the hall under water, times it came in or went out, loops of its back and
        // lengths of its body seen, crests of water, and times it swam off with only its fin out.
        public int TideTiles { get; private set; }
        public int SerpentTides { get; private set; }
        public int SerpentLoops { get; private set; }
        public int SerpentLengths { get; private set; }
        public int SerpentKnots { get; private set; }
        public int SerpentFins { get; private set; }
        public int SerpentCrests { get; private set; }

        // Where it is, and whether it swims under water, as last drawn.
        Vector3 _serpentAt;
        bool _serpentSwims;

        bool UnderTide(Vec2 at)
        {
            foreach (var floor in _client.BossFloors)
                if (floor.At(at) == BossFloor.Tide) return true;
            return false;
        }

        static Vec2 MiddleOf(HazardState hazard) => hazard.Shape == HazardShape.Line ? hazard.Position + hazard.Direction * (hazard.Size / 2) : hazard.Position;

        // Which side of a mark that runs along the water's edge the land is on: 1 to the right of the way it lies.
        int LandSide(HazardState hazard)
        {
            // The sea is where the deep water is, seen from the middle of the hall.
            float x = 0, y = 0;
            int wet = 0;
            foreach (var floor in _client.BossFloors)
                for (int j = floor.Bottom; j < floor.Bottom + floor.Height; j++)
                    for (int i = floor.Left; i < floor.Left + floor.Width; i++)
                    {
                        if (floor.At(i, j) != BossFloor.Tide) continue;
                        x += i + 0.5f - floor.Left - floor.Width / 2f;
                        y += j + 0.5f - floor.Bottom - floor.Height / 2f;
                        wet++;
                    }
            if (wet == 0) return 1;
            var right = new Vec2(hazard.Direction.Y, -hazard.Direction.X);
            return right.X * x + right.Y * y <= 0 ? 1 : -1;
        }

        // The marks on the floor made into blows to come. Ones called off (it was thrown off balance) are dropped.
        void TrackSerpentStrokes()
        {
            float now = Time.time;
            _serpentSeen.Clear();
            foreach (var stroke in _serpentStrokes) (stroke.Nearest, stroke.Round) = (0.3f, 0);
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (boss != SerpentId || !(BeatOf(hazard) is BossBeat beat)) continue;
                int key = hazard.Cause * 256 + hazard.Beat;
                _serpentSeen.Add(key);
                if (view.Progress < 0.97f) _serpentWet[hazard.Id] = UnderTide(MiddleOf(hazard));
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                var blow = SerpentArt.BlowOfBeat(attack, beat.Id);
                bool aims = blow == SerpentPose.Lash && SerpentArt.BeatName(beat.Id) != "push" || blow == SerpentPose.Spit || SerpentArt.BodyRuns(beat.Id);
                if (SerpentArt.RunsOn(beat.Id))
                {
                    var going = _serpentStrokes.Find(s => s.Cause == hazard.Cause && s.Beat == hazard.Beat);
                    if (going != null)
                    {
                        // The same blow going on: held until the last of it, turning with it.
                        going.Ends = Mathf.Max(going.Ends, lands);
                        // To the mark landing now; of several landing together, the one least round from where it looks. Not
                        // at once: the first of them is gone from the list the moment it lands.
                        if (!aims || now < going.Lands + 0.12f) continue;
                        float off = Mathf.Abs(lands - now), round = Vec2.Dot(going.Way, hazard.Direction);
                        if (off > going.Nearest + 0.04f || off > going.Nearest - 0.04f && round <= going.Round) continue;
                        (going.Nearest, going.Round, going.Aim) = (off, round, hazard.Direction);
                        continue;
                    }
                }
                if (_serpentStrokes.Any(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < SerpentOneBeat)) continue;
                _serpentStrokes.Add(new SerpentStroke(hazard.Cause, hazard.Beat, now, lands, blow, aims ? hazard.Direction : Vec2.Zero));
            }
            foreach (var stroke in _serpentStrokes)
            {
                if (stroke.Aim.LengthSquared <= 0.01f) continue;
                // Its body surging along bends round after the marks rather than snapping from one to the next.
                var bent = stroke.Way + (stroke.Aim - stroke.Way) * (1 - Mathf.Exp(-Time.deltaTime / 0.14f));
                stroke.Way = stroke.Blow == SerpentPose.Surge && bent.Length > 0.4f ? bent.Normalized : stroke.Aim;
                stroke.Aim = Vec2.Zero;
            }
            _serpentStrokes.RemoveAll(s => now > s.Ends + 1.2f || s.Lands > now + 0.1f && !_serpentSeen.Contains(s.Cause * 256 + s.Beat));
            _serpentStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
            if (_serpentWet.Count > 200) _serpentWet.Clear();
        }

        // Its picture for the blows on their way, and the way of the one it strikes; lands: how long until it does.
        bool SerpentStrokePose(ref Vec2 facing, ref SerpentLook look, ref float lands)
        {
            bool drawn = SerpentArt.StrokeFrame(_serpentStrokes, Time.time, out var struck, out var stroke, out lands);
            if (!drawn) return false;
            look = struck;
            if (stroke.Way.Length > 0.3f) facing = stroke.Way;
            return true;
        }

        // A loop of its back up out of the water at a spot, running through it and down again.
        void SerpentLoop(Vector3 at, float across, int phase)
        {
            float scale = Mathf.Clamp(across / 3.6f, 0.9f, 1.3f);
            var pivot = new Vector2(0.5f, SerpentArt.LoopFloor / (float)SerpentArt.LoopHeight);
            var fx = Plague(Time.time, SerpentArt.LoopFrames * SerpentArt.LoopFrameSeconds, 0.05f, age =>
            {
                int frame = Mathf.Clamp(Mathf.FloorToInt(age / SerpentArt.LoopFrameSeconds), 0, SerpentArt.LoopFrames - 1);
                return Sprites.Get($"serpent/loop/{frame}/{phase}", () => SerpentArt.Loop(frame, phase), pivot);
            }, _ => at + new Vector3(0, -0.6f, 0));
            if (fx == null) return;
            fx.Order = SerpentLoopOrder;
            fx.Renderer.transform.localScale = new Vector3(scale, scale, 1);
            SerpentLoops++;
        }

        // Joints of its body laid from one spot to another: up out of the water one after another, down again the same way.
        // Each is somewhere of its own by its age; near its head there is only its head. Thin: how fast it tapers, 0 not.
        // Bends: where along it each lies when it is no straight length.
        void SerpentBody(Vector3 from, Vector3 to, int phase, float up, float stays, float thin, System.Func<float, Vector3> moves, System.Func<float, Vector3> bends = null)
        {
            var on = to - from;
            int joints = Mathf.Max(2, Mathf.CeilToInt(on.magnitude / SerpentJoint)), first = SerpentLengths++ * 5;
            int way = (Mathf.RoundToInt(Mathf.Atan2(on.y, on.x) / (2 * Mathf.PI) * SerpentArt.BackWays) + SerpentArt.BackWays) % SerpentArt.BackWays;
            var pivot = new Vector2(0.5f, SerpentArt.BackFloor / (float)SerpentArt.BackSize);
            float each = SerpentArt.LoopFrameSeconds;
            for (int i = 0; i < joints; i++)
            {
                int joint = i;
                float u = (i + 0.5f) / joints;
                var at = bends == null ? from + on * u : bends(u);
                if (bends != null)
                {
                    var goes = bends(u + 0.05f) - bends(u - 0.05f);
                    way = (Mathf.RoundToInt(Mathf.Atan2(goes.y, goes.x) / (2 * Mathf.PI) * SerpentArt.BackWays) + SerpentArt.BackWays) % SerpentArt.BackWays;
                }
                int turned = way;
                int size = Mathf.Clamp(Mathf.FloorToInt(u * thin * SerpentArt.BackSizes.Length), 0, SerpentArt.BackSizes.Length - 1);
                // Its back rises and dips along its length, and the dips run down it.
                Vector3 Where(float age) => at + new Vector3(0, 0.16f * Mathf.Sin(joint * 0.9f - age * 11), 0) + (moves == null ? Vector3.zero : moves(age));
                foreach (var layer in new[] { SerpentArt.BackLayer.Wake, SerpentArt.BackLayer.Scales, SerpentArt.BackLayer.Fin })
                {
                    if (layer == SerpentArt.BackLayer.Fin && (first + i) % 2 != 0) continue;
                    var fx = Plague(Time.time + up * u, stays, 0, age =>
                    {
                        if (moves == null && Vector2.Distance(_serpentAt, at) < 1.3f) return null;
                        int step = Mathf.Min(Mathf.FloorToInt(age / each), Mathf.FloorToInt((stays - age) / each));
                        step = Mathf.Clamp(step, 0, SerpentArt.BackSteps - 1);
                        int part = layer == SerpentArt.BackLayer.Scales ? (joint + Mathf.FloorToInt(age * 14)) % SerpentArt.BackPhases : 0;
                        return Sprites.Get($"serpent/back/{layer}/{turned}/{part}/{step}/{size}/{phase}", () => SerpentArt.Back(layer, turned, part, step, size, phase), pivot);
                    }, Where);
                    if (fx != null) fx.Order = SerpentLoopOrder - 3 + (int)layer;
                }
            }
        }

        // The crest of a front of water, one curl all along it, running over the mark as BossFx.SerpentSwell does and
        // breaking at the end of it. Water that leaves goes back the way it came, low.
        void SerpentCrest(HazardState hazard, in BossContext c)
        {
            const float run = 0.34f, breaks = 0.16f;
            var at = At3(hazard.Position);
            bool cone = c.Form == HazardForm.Cone, across = c.Inner != 0, back = c.Big;
            var on = At3(hazard.Direction);
            var side = new Vector3(-on.y, on.x, 0) * (c.Inner < 0 ? 1 : -1);
            float size = hazard.Size, width = hazard.Width, step = (float)SerpentArt.CrestStep / Ppu, dir = c.Dir * Mathf.Deg2Rad;
            float front = cone ? size * width * Mathf.Deg2Rad : across ? size : width;
            int pieces = Mathf.Clamp(Mathf.CeilToInt(front / step), 2, 24);
            var pivot = new Vector2(0.5f, 0.5f - 6f / SerpentArt.CrestSize);
            for (int i = 0; i < pieces; i++)
            {
                int part = i % SerpentArt.CrestParts;
                float off = (i + 0.5f) / pieces, turned = cone ? dir + (off - 0.5f) * width * 0.96f * Mathf.Deg2Rad : 0;
                var goes = cone ? new Vector3(Mathf.Cos(turned), Mathf.Sin(turned), 0) : across ? side : on;
                var runs = back ? -goes : goes;
                // No front of water is straight: it bellies out here and hangs back there.
                float leads = 0.30f * Mathf.Sin(i * 0.62f + hazard.Id) + 0.16f * Mathf.Sin(i * 1.7f + hazard.Id * 2);
                int way = (Mathf.RoundToInt(Mathf.Atan2(runs.y, runs.x) / (2 * Mathf.PI) * SerpentArt.BackWays) + SerpentArt.BackWays) % SerpentArt.BackWays;
                Vector3 Where(float age) => Front(age) + goes * (leads * Mathf.Min(1, age * 8));
                Vector3 Front(float age)
                {
                    float p = Mathf.Min(1, age / run);
                    if (back) p = 1 - p;
                    if (cone) return at + goes * (size * (0.06f + 0.94f * p));
                    return across ? at + on * (off * size) + side * ((p - 0.5f) * width) : at + on * (p * size) + new Vector3(-on.y, on.x, 0) * ((off - 0.5f) * width);
                }
                var fx = Plague(Time.time, run + breaks, 0.05f, age =>
                {
                    int high = age < 0.06f || age > run + 0.08f ? 0 : age < 0.12f || age > run || back ? 1 : 2;
                    return Sprites.Get($"serpent/crest/{way}/{part}/{high}", () => SerpentArt.Crest(way, part, high), pivot);
                }, Where);
                if (fx != null) fx.Order = SerpentLoopOrder - 5;
            }
            SerpentCrests++;
        }

        // Its body drawn tight round a spot.
        void SerpentKnot(Vector3 at, float across, int phase)
        {
            float scale = across * 2 * Ppu * 0.78f / SerpentArt.KnotWidth;
            var fx = Plague(Time.time, SerpentArt.KnotFrames * SerpentArt.KnotFrameSeconds, 0.05f, age =>
            {
                int frame = Mathf.Clamp(Mathf.FloorToInt(age / SerpentArt.KnotFrameSeconds), 0, SerpentArt.KnotFrames - 1);
                return Sprites.Get($"serpent/knot/{frame}/{phase}", () => SerpentArt.Knot(frame, phase), new Vector2(0.5f, 0.4f));
            }, _ => at);
            if (fx == null) return;
            fx.Order = SerpentLoopOrder;
            fx.Renderer.transform.localScale = new Vector3(scale, scale, 1);
            SerpentKnots++;
        }

        // Where one of its beats lands. A beat of many marks is heard and felt once.
        bool SerpentBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            var middle = At3(MiddleOf(hazard));
            bool once = KyleOnce(_serpentStruck, hazard.Cause * 256 + hazard.Beat, 0.12f);
            bool wasWet = _serpentWet.TryGetValue(hazard.Id, out bool wet) && wet;
            _serpentWet.Remove(hazard.Id);
            var form = FieldFormOf(hazard);
            var c = new BossContext
            {
                Ramp = FxRamp.Cold, Form = form, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu,
                Width = form == HazardForm.Cone ? hazard.Width : hazard.Width * Ppu, Seed = hazard.Id & 0xFFFF,
            };
            void Jolt(float stop, float shake)
            {
                if (!once) return;
                if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
            }
            void Say(Sound sound, Vector3 from, float volume = 1)
            {
                if (once) Hear(sound, from, volume);
            }
            // In a finisher's place neither: most of these are all of the floor, and its own water is what is seen.
            var place = SceneOf(hazard);
            bool finisher = place != null;
            void Burn(bool wave = false, float strength = 1)
            {
                if (finisher) return;
                BlastLanded(hazard, FxRamp.Cold, sparks: false, chunks: false, light: false, wave: wave, strength: strength);
                // Water leaves foam lying on the floor, not cracks in it.
                if (_scars.Count == 0) return;
                // Gone sooner than a burn, too: what is still to come is what is to be read.
                _scars[_scars.Count - 1].Life *= 0.62f;
                var left = _scars[_scars.Count - 1].Layer;
                SerpentArt.FoamLeft(left.Field, hazard.Id, left.Buffer, true);
                Upload(left);
            }
            // Water going over the floor burns faint, so the front of it is seen.
            void Wash() => Burn(strength: SerpentWashStrength);
            int Phase() => Mathf.Clamp(_others.Values.FirstOrDefault(b => b.Kind == BodyKind.Boss && b.Id == SerpentId)?.BossPhase ?? 1, 1, 3);
            if (finisher && SerpentFinisherLanded(hazard, SerpentArt.BeatName(beat.Id), at, middle, c, Phase(), once, place.Middle)) return true;
            switch (SerpentArt.BeatName(beat.Id))
            {
                case "sweep":
                case "back":
                    Burn(true, 0.7f);
                    c.Big = SerpentArt.BeatName(beat.Id) == "back";
                    AddBossFx(BossFx.SerpentTail, at, c);
                    Jolt(0.06f, 0.24f);
                    Say(Sound.Splash, at);
                    Say(Sound.Heavy, at, 0.6f);
                    return true;
                case "turn":
                case "push":
                case "flow":
                case "sea":
                case "dry":
                {
                    // The tide itself: in over what was dry, or out of what was not. "dry" is the lake thrown over the land.
                    string name = SerpentArt.BeatName(beat.Id);
                    bool drains = (name == "turn" || name == "push") && wasWet;
                    c.Inner = 1;
                    if (name == "push")
                    {
                        // The end of its tail lies along the water's edge and shoves it over, or drags it back.
                        var over = new Vector3(hazard.Direction.Y, -hazard.Direction.X, 0) * (hazard.Width * (drains ? -0.5f : 0.5f));
                        SerpentBody(at, at + At3(hazard.Direction) * hazard.Size, Phase(), 0.05f, 0.7f, 1, age => over * (2 * Mathf.SmoothStep(0, 1, age / 0.34f) - 1));
                    }
                    c.Big = drains;
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    SerpentCrest(hazard, c);
                    if (name == "flow") AddBossFx(BossFx.SerpentTrail, at, c);
                    SerpentTides++;
                    Jolt(0.03f, name == "flow" ? 0.14f : 0.26f);
                    Say(drains ? Sound.SerpentDrain : Sound.SerpentTide, middle);
                    return true;
                }
                case "under" when !UnderTide(MiddleOf(hazard)):
                    c.Inner = LandSide(hazard);
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    SerpentCrest(hazard, c);
                    Jolt(0.03f, 0.22f);
                    Say(Sound.SerpentTide, middle);
                    return true;
                case "front":
                    // A step of the wave: both halves of it go the way the tide does.
                    c.Inner = LandSide(hazard);
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    SerpentCrest(hazard, c);
                    Jolt(0, 0.12f);
                    Say(Sound.SerpentTide, middle, 0.7f);
                    return true;
                case "swim":
                case "wind":
                case "loop":
                    // A length of it breaks the water, right behind its head.
                    Wash();
                    SerpentBody(at, at + At3(hazard.Direction) * hazard.Size, Phase(), SerpentUp, SerpentStays, 0, null);
                    Jolt(0, 0.14f);
                    Say(Sound.SerpentSlide, middle);
                    return true;
                case "clench":
                    Burn(strength: 0.6f);
                    AddBossFx(BossFx.SerpentSqueeze, at, c);
                    SerpentKnot(at, hazard.Size, Phase());
                    Jolt(0.05f, 0.28f);
                    Say(Sound.SerpentCoil, at);
                    return true;
                case "spill":
                    Wash();
                    AddBossFx(BossFx.SerpentSwell, at, c);
                    SerpentCrest(hazard, c);
                    Jolt(0.03f, 0.2f);
                    Say(Sound.Splash, at);
                    return true;
                case "hose":
                    Wash();
                    AddBossFx(BossFx.SerpentJet, at, c);
                    Jolt(0, 0.12f);
                    Say(Sound.Splash, at, 0.7f);
                    return true;
                case "rows":
                case "burst":
                    Wash();
                    AddBossFx(BossFx.SerpentBubble, at, c);
                    Jolt(0, 0.1f);
                    Say(Sound.SerpentBubble, at, 0.9f);
                    return true;
                case "eddy":
                    Wash();
                    // Only the last of them throws the water up.
                    c.Big = beat.Id == "eddy2";
                    AddBossFx(BossFx.SerpentEddy, at, c);
                    Jolt(0.03f, 0.22f);
                    Say(Sound.Water, at);
                    return true;
                case "coil":
                {
                    Burn(strength: 0.6f);
                    SerpentLoop(at, hazard.Size, Phase());
                    // The column goes up behind the loop, so its back is seen through all of it.
                    AddBossFx(BossFx.SerpentBreach, at + new Vector3(0, 0.5f, 0), c);
                    Jolt(0.05f, 0.3f);
                    Say(Sound.SerpentCoil, at);
                    return true;
                }
                case "maw":
                    Burn(true);
                    // The bed of the deep has no floor to break.
                    if (finisher) Jolt(0.06f, 0.36f);
                    else if (once) Impact(at, 1.2f);
                    AddBossFx(BossFx.SerpentMaw, at, c);
                    Say(Sound.SerpentCoil, at);
                    Say(Sound.SerpentHeave, at);
                    return true;
                default:
                    // The bed heaved up: all of the water, or the line of its edge.
                    Wash();
                    AddBossFx(BossFx.SerpentHeave, at, c);
                    Jolt(0.04f, 0.26f);
                    Say(Sound.SerpentHeave, middle);
                    return true;
            }
        }
    }
}
