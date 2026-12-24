using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The mad general's company of ghosts (Docs/BossRemake.md 4): the men who stand on the marks his orders lay
    // (World.MadGeneral.cs). They walk onto a mark while it fills, level their spears just before the drum and thrust on
    // it; the squad of the next beat is the same men walking on from there. How a mark lies says where they face, so
    // their backs, their spears and the way they walk show which way the next step goes. He himself gives each order as
    // its marks tell it (GeneralStroke). ----
    sealed partial class WorldView
    {
        const string GeneralId = "mad_general";

        sealed class GhostSquad
        {
            public string Kind;
            public Vector3 Middle;
            public Vector3 Way;
            public float Deep, Front, Born, Lands;
            public bool Landed, Marked;
            // The squad these men were at the beat before, whose places they walk on from.
            public GhostSquad Was;
            // These men have walked on to the next beat's mark.
            public bool Gone;
            // Its mark went without landing.
            public float LostAt = -1;
        }

        // One order of his body: what it is and when it lands, from the marks of one beat.
        sealed class GeneralStroke
        {
            public int Cause, Beat;
            public float Born, Lands;
            public GeneralPose Blow;
            // Where the company faces from it on, for the orders he turns to give; null for one given where he stands.
            public Vec2? Way;
            // He starts it facing the old way.
            public bool Turns;
        }

        // Marks of one beat land together within this.
        const float GhostOneBeat = 0.25f;
        // A squad stays this long after its thrust where the men do not walk on.
        const float GhostStays = 0.4f;
        const int MostGhosts = 130;
        // The horse: how long the column takes to pass a spot, from one pair of riders to the next, and how long its head
        // takes over one mark (the beat's every, boss_beats.csv).
        const float RidePasses = 0.8f, RidePair = 0.1f, RideMark = 0.28f;

        readonly Dictionary<int, GhostSquad> _ghostSquads = new Dictionary<int, GhostSquad>();
        readonly List<int> _ghostsGone = new List<int>();
        readonly List<SpriteRenderer> _ghostMen = new List<SpriteRenderer>();
        // The same men again over the warnings, faint: a warning lies over all that stands, and they give off light.
        readonly List<SpriteRenderer> _ghostLights = new List<SpriteRenderer>();
        const float GhostLight = 0.6f;
        readonly List<GeneralStroke> _generalStrokes = new List<GeneralStroke>();
        readonly Dictionary<int, float> _generalStruck = new Dictionary<int, float>();
        int _ghostMenShown;

        // For the playtest: the men on the screen now, the squads that have stood on a mark, and the orders he has given.
        public int GhostsShown => _ghostMenShown;
        public int GhostSquads { get; private set; }
        public int GeneralOrders { get; private set; }

        // A beat's name without the figure that says how many steps further on it is, and that figure less one.
        static (string Kind, int Step) GhostBeat(BossBeat beat)
        {
            char last = beat.Id[beat.Id.Length - 1];
            return char.IsDigit(last) ? (beat.Id.Substring(0, beat.Id.Length - 1), last - '1') : (beat.Id, 0);
        }

        static bool HasGhosts(string kind) => kind != "cut" && kind != "volley" && kind != "core";

        static bool Rides(string kind) => kind == "ride" || kind == "back";
        static bool Pikes(string kind) => kind == "pike" || kind == "trap";

        // Whether the men of one mark are those of the next.
        static bool WalkOn(GhostSquad before, GhostSquad squad)
        {
            var gone = squad.Middle - before.Middle;
            if (squad.Kind == "gate" || squad.Kind == "swing")
            {
                // A rank swinging round its post: each man goes the way that lies between the old facing and the new. On the
                // order to turn about they face the other way first.
                bool about = squad.Kind != before.Kind;
                var old = about ? before.Way * -1 : before.Way;
                if (Vector3.Dot(old, squad.Way) < 0.85f) return false;
                var mean = (old + squad.Way).normalized;
                return Mathf.Abs(mean.x * gone.y - mean.y * gone.x) < 1.2f && Vector3.Dot(mean, gone) > -0.5f;
            }
            if (Vector3.Dot(before.Way, squad.Way) < 0.9f) return false;
            // Pikes stay where they are planted: the mark's near edge.
            if (Pikes(squad.Kind)) return (before.Middle - before.Way * (before.Deep / 2) - squad.Middle + squad.Way * (squad.Deep / 2)).magnitude < 0.4f;
            return (gone - squad.Way * squad.Deep).magnitude <= 1.2f;
        }

        void TrackGhosts()
        {
            float now = Time.time;
            foreach (var squad in _ghostSquads.Values) squad.Marked = false;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Beat == 0 || BlowOf(hazard).Boss != GeneralId || !(BeatOf(hazard) is BossBeat beat)) continue;
                var (kind, step) = GhostBeat(beat);
                float lands = now + beat.Tell * (1 - Mathf.Clamp01(view.Progress));
                TrackGeneralStroke(hazard, kind, step, lands);
                if (!HasGhosts(kind)) continue;
                if (_ghostSquads.TryGetValue(hazard.Id, out var known))
                {
                    known.Marked = true;
                    continue;
                }
                var way = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
                var squad = new GhostSquad
                {
                    Kind = kind, Way = way, Deep = hazard.Size, Front = hazard.Width, Born = now, Lands = lands, Marked = true,
                    Middle = new Vector3(hazard.Position.X, hazard.Position.Y, 0) + way * (hazard.Size / 2),
                };
                if (kind != "odd" && kind != "even" && kind != "shut" && !Rides(kind))
                    foreach (var before in _ghostSquads.Values)
                    {
                        if (before.Gone || before.LostAt >= 0 || before.Lands > lands - 0.2f || now > before.Lands + 0.3f) continue;
                        if (!WalkOn(before, squad)) continue;
                        squad.Was = before;
                        before.Gone = true;
                        break;
                    }
                _ghostSquads[hazard.Id] = squad;
                GhostSquads++;
            }
            _ghostsGone.Clear();
            foreach (var pair in _ghostSquads)
            {
                var squad = pair.Value;
                if (!squad.Marked && !squad.Landed && squad.LostAt < 0)
                {
                    // Gone a moment before its time is only the picture running behind the host.
                    if (now > squad.Lands - 0.15f) squad.Landed = true;
                    else squad.LostAt = now;
                }
                if (squad.LostAt >= 0 ? now > squad.LostAt + 0.2f : now > squad.Lands + (Rides(squad.Kind) ? RidePasses + RideMark : GhostStays) + 0.1f) _ghostsGone.Add(pair.Key);
            }
            foreach (int id in _ghostsGone) _ghostSquads.Remove(id);
            _generalStrokes.RemoveAll(s => now > s.Lands + 1.2f);
        }

        void TrackGeneralStroke(HazardState hazard, string kind, int step, float lands)
        {
            foreach (var known in _generalStrokes)
                if (known.Cause == hazard.Cause && known.Beat == hazard.Beat && Mathf.Abs(known.Lands - lands) < GhostOneBeat) return;
            // Later runs of a beat keep its name: how far on it is, by those of it before.
            foreach (var known in _generalStrokes)
                if (known.Cause == hazard.Cause && known.Beat == hazard.Beat) step++;
            bool first = step == 0;
            var stroke = new GeneralStroke { Cause = hazard.Cause, Beat = hazard.Beat, Born = Time.time, Lands = lands };
            switch (kind)
            {
                case "cut":
                    stroke.Blow = GeneralPose.Cleave;
                    break;
                case "march" or "wedge" or "gate" or "ride" when first:
                    stroke.Blow = GeneralPose.Command;
                    stroke.Way = hazard.Direction;
                    break;
                case "about" or "swing" or "back" when first:
                    stroke.Blow = GeneralPose.About;
                    stroke.Way = hazard.Direction;
                    stroke.Turns = true;
                    break;
                case "apart" when first:
                    stroke.Blow = GeneralPose.About;
                    break;
                // The column runs on by itself.
                case "ride" or "back":
                    return;
                case "pike":
                    stroke.Blow = GeneralPose.Command;
                    stroke.Way = hazard.Direction;
                    break;
                case "volley":
                    stroke.Blow = GeneralPose.Command;
                    stroke.Way = hazard.Direction;
                    break;
                case "square" when step % 2 == 0:
                    stroke.Blow = GeneralPose.Command;
                    break;
                case "shut" or "core" or "trap":
                    stroke.Blow = GeneralPose.Stab;
                    break;
                default:
                    stroke.Blow = GeneralPose.Stamp;
                    break;
            }
            _generalStrokes.Add(stroke);
            GeneralOrders++;
            // The horn: an order that turns the company, heard as its marks show.
            if (stroke.Blow == GeneralPose.About || kind == "square" && first) Hear(Sound.GhostOrder, new Vector3(hazard.Position.X, hazard.Position.Y, 0), 0.8f);
        }

        // His body on the beats of his orders: raised toward the next while its marks fill, the swing timed to strike as
        // they land, and what is left of the last until the next begins. False where no order is on its way.
        bool GeneralStrokePose(ref int sector, ref GeneralPose pose, ref int frame)
        {
            float now = Time.time;
            GeneralStroke next = null, last = null;
            foreach (var stroke in _generalStrokes)
            {
                if (stroke.Lands > now)
                {
                    if (next == null || stroke.Lands < next.Lands) next = stroke;
                }
                else if (last == null || stroke.Lands > last.Lands) last = stroke;
            }
            if (next != null)
            {
                float swing = GeneralArt.StrikeFrame(next.Blow) * GeneralArt.FrameSeconds(next.Blow, 0);
                float from = Mathf.Max(next.Born, last == null ? 0 : last.Lands + 0.16f), wound = next.Lands - swing;
                if (now >= from)
                {
                    if (next.Way is Vec2 way) sector = SectorOf(next.Turns && now < wound ? way * -1 : way);
                    if (now < wound)
                    {
                        pose = GeneralArt.WindUpOf(next.Blow);
                        int count = GeneralArt.FramesOf(pose);
                        // Up in half a second at most, then held there.
                        float rise = Mathf.Min(0.5f, Mathf.Max(0.05f, wound - from));
                        frame = Mathf.Clamp((int)((now - (wound - rise)) / rise * count), 0, count - 1);
                    }
                    else
                    {
                        pose = next.Blow;
                        frame = Mathf.Clamp(GeneralBlowFrame(pose, now - wound), 0, GeneralArt.StrikeFrame(pose) - 1);
                    }
                    return true;
                }
            }
            if (last == null) return false;
            float left = now - last.Lands;
            for (int k = GeneralArt.StrikeFrame(last.Blow); k < GeneralArt.FramesOf(last.Blow); k++)
            {
                left -= GeneralArt.FrameSeconds(last.Blow, k);
                if (left >= 0) continue;
                (pose, frame) = (last.Blow, k);
                if (last.Way is Vec2 way) sector = SectorOf(way);
                return true;
            }
            return false;
        }

        void DrawGhosts()
        {
            TrackGhosts();
            int men = 0;
            foreach (var squad in _ghostSquads.Values) men = DrawSquad(squad, men);
            for (int i = men; i < _ghostMenShown; i++) _ghostMen[i].enabled = _ghostLights[i].enabled = false;
            _ghostMenShown = men;
        }

        static float Smooth(float u) => u * u * (3 - 2 * u);

        int DrawSquad(GhostSquad squad, int men)
        {
            if (Rides(squad.Kind)) return DrawRiders(squad, men);
            float now = Time.time, after = now - squad.Lands;
            // Its men have gone on: they are drawn where they walk to.
            if (squad.Gone && after > 0.12f) return men;
            float alpha = 1, walked = 1, lunge = 0;
            float from = squad.Born;
            var pose = GhostSoldierArt.Pose.StepA;
            bool still = squad.Kind == "odd" || squad.Kind == "even";
            if (squad.Was != null)
            {
                from = squad.Was.Lands + 0.12f;
                if (now < from) return men;
            }
            if (after < 0)
            {
                float u = Mathf.Clamp01((now - from) / Mathf.Max(0.1f, squad.Lands - from));
                walked = Smooth(Mathf.Clamp01(u / 0.68f));
                if (squad.Was == null) alpha = Mathf.Min(1, u / 0.3f);
                if (u > 0.72f && !still) pose = GhostSoldierArt.Pose.Levelled;
                else if (!still || u > 0.7f) pose = (int)((now - from) / 0.11f) % 2 == 0 ? GhostSoldierArt.Pose.StepA : GhostSoldierArt.Pose.StepB;
            }
            else
            {
                lunge = Mathf.Min(1, after / 0.07f) * (1 - 0.6f * Mathf.Clamp01((after - 0.12f) / 0.25f));
                pose = still ? GhostSoldierArt.Pose.StepA : after < 0.26f ? GhostSoldierArt.Pose.Thrust : GhostSoldierArt.Pose.Levelled;
                if (!squad.Gone) alpha = 1 - Mathf.Clamp01((after - 0.14f) / (GhostStays - 0.14f));
            }
            if (squad.LostAt >= 0) alpha *= 1 - Mathf.Clamp01((now - squad.LostAt) / 0.2f);
            if (alpha <= 0.02f) return men;
            var across = new Vector3(-squad.Way.y, squad.Way.x, 0);

            if (squad.Kind == "shut")
            {
                // Two walls of shields along the lane's long sides, shutting on each other.
                for (int side = -1; side <= 1; side += 2)
                {
                    float off = squad.Front * (0.95f - 0.5f * walked) - 0.9f * lunge;
                    var facing = across * -side;
                    int sector = SectorOf(new Vec2(facing.x, facing.y));
                    for (int i = 0; i < 6; i++)
                        men = DrawGhost(squad.Middle + squad.Way * (squad.Deep * ((i + 0.5f) / 6 - 0.5f)) + across * (side * off), sector, pose, alpha, men);
                }
                return men;
            }
            int faces = SectorOf(new Vec2(squad.Way.x, squad.Way.y));
            if (still)
            {
                // Marking time in their squares: a hop just before the drum, and down on it.
                float hop = after < 0 && after > -0.2f ? 0.45f * Mathf.Sin(Mathf.PI * (1 + after / 0.2f)) : 0;
                for (int i = 0; i < 3; i++)
                {
                    float angle = i * 120 * Mathf.Deg2Rad;
                    var at = squad.Middle + (squad.Way * Mathf.Cos(angle) + across * Mathf.Sin(angle)) * (squad.Deep * 0.25f);
                    men = DrawGhost(at, faces, pose, alpha, men, hop);
                }
                return men;
            }
            if (Pikes(squad.Kind))
            {
                // Shoulder to shoulder where the shafts begin. They only lean into it: the pikes do the going.
                var line = squad.Middle - squad.Way * (squad.Deep / 2 + 0.3f - 0.5f * lunge);
                int many = Mathf.Clamp(Mathf.RoundToInt(squad.Front / 1.15f), 3, 7);
                for (int i = 0; i < many; i++) men = DrawGhost(line + across * (squad.Front * ((i + 0.5f) / many - 0.5f)), faces, pose, alpha, men);
                return men;
            }
            int cols = Mathf.Clamp(Mathf.RoundToInt(squad.Front / 2), 2, 6), rows = Mathf.Clamp(Mathf.RoundToInt(squad.Deep / 2.4f), 1, 2);
            // On the mark their spears reach its front edge, so they stand a little back of its middle.
            var start = squad.Was != null ? squad.Was.Middle : squad.Middle - squad.Way * squad.Deep;
            var middle = Vector3.Lerp(start, squad.Middle, walked) + squad.Way * (0.8f * lunge - 0.5f);
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    float over = squad.Front * ((col + 0.5f) / cols - 0.5f);
                    float back = squad.Deep * ((row + 0.5f) / rows - 0.5f) * 0.9f;
                    men = DrawGhost(middle + across * over - squad.Way * back, faces, pose, alpha * (row == 0 ? 1 : 0.85f), men);
                }
            return men;
        }

        // The part of the column that is on this mark now, two abreast: its head comes onto it as it lands, and the riders
        // behind go the same way one pair after another, off this mark and onto the next.
        int DrawRiders(GhostSquad squad, int men)
        {
            float now = Time.time;
            if (squad.LostAt >= 0) return men;
            var across = new Vector3(-squad.Way.y, squad.Way.x, 0);
            int faces = SectorOf(new Vec2(squad.Way.x, squad.Way.y));
            for (int pair = 0; pair * RidePair <= RidePasses; pair++)
            {
                float u = (now - squad.Lands - pair * RidePair) / RideMark + 0.5f;
                if (u < 0 || u >= 1) continue;
                // The mark laps a little over the ones before and after it.
                var at = squad.Middle + squad.Way * ((u - 0.5f) * (squad.Deep - 1));
                bool gathered = (int)(now / 0.09f + pair) % 2 == 0;
                float last = pair * RidePair > RidePasses - 0.25f ? 0.6f : 1;
                for (int file = -1; file <= 1; file += 2)
                    men = DrawGhost(at + across * (file * (pair % 2 == 0 ? 1.1f : 0.8f)) - squad.Way * (file * 0.35f), faces, GhostSoldierArt.Pose.StepA, last, men, 0, gathered ? 2 : 1);
            }
            return men;
        }

        // rides: 0 on foot, 1 and 2 the two frames of a gallop.
        int DrawGhost(Vector3 at, int sector, GhostSoldierArt.Pose pose, float alpha, int men, float hop = 0, int rides = 0)
        {
            if (men >= MostGhosts) return men;
            if (men == _ghostMen.Count)
            {
                _ghostMen.Add(Renderer(_root.transform, "Ghost", null, Color.white));
                _ghostLights.Add(Renderer(_root.transform, "GhostLight", null, Color.white));
                _ghostLights[men].sortingOrder = DarkOrder + 12;
            }
            var renderer = _ghostMen[men];
            renderer.enabled = true;
            renderer.sprite = rides > 0
                ? Sprites.Get($"ghostrider/{sector}/{rides}", () => GhostRiderArt.Draw(sector, rides == 2), new Vector2(0.5f, GhostRiderArt.Floor / (float)GhostRiderArt.Size))
                : Sprites.Get($"ghostman/{sector}/{pose}", () => GhostSoldierArt.Draw(sector, pose), new Vector2(0.5f, GhostSoldierArt.Floor / (float)GhostSoldierArt.Size));
            renderer.color = new Color(1, 1, 1, alpha);
            // To the pixel, as everything that stands is.
            float x = Mathf.Round(at.x * Ppu) / Ppu, y = Mathf.Round(at.y * Ppu) / Ppu;
            renderer.transform.localPosition = new Vector3(x, y + Mathf.Round(hop * Ppu) / Ppu - 0.4f, 0);
            renderer.sortingOrder = FootOrder(y - 0.4f);
            var light = _ghostLights[men];
            light.enabled = true;
            light.sprite = renderer.sprite;
            light.color = new Color(1, 1, 1, GhostLight * alpha);
            light.transform.localPosition = renderer.transform.localPosition;
            return men + 1;
        }

        // Where a beat of his company lands: what the men on it do to the floor, the drum once for all of them.
        bool GeneralBeatLanded(HazardState hazard, BossBeat beat)
        {
            var (kind, _) = GhostBeat(beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            if (_ghostSquads.TryGetValue(hazard.Id, out var squad))
            {
                squad.Landed = true;
                squad.Lands = Mathf.Min(squad.Lands, Time.time);
            }
            var form = FieldFormOf(hazard);
            var c = new BossContext
            {
                Ramp = FxRamp.Soul, Glow = FxRamp.Mist, Form = form, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu,
                Width = form == HazardForm.Cone ? hazard.Width : hazard.Width * Ppu, Count = beat.Count,
            };
            bool once = KyleOnce(_generalStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            BlastLanded(hazard, FxRamp.Soul, sparks: false, chunks: false, light: false, wave: false);
            var fx = BossFx.GhostSpears;
            var sound = Sound.GhostSpears;
            float jolt = 0.14f;
            switch (kind)
            {
                case "volley":
                    (fx, sound, jolt) = (BossFx.GhostVolley, Sound.GhostVolley, 0.1f);
                    break;
                case "odd" or "even":
                    (fx, sound, jolt) = (BossFx.GhostStamp, Sound.Hammer, 0.2f);
                    break;
                case "shut":
                    (fx, sound, jolt) = (BossFx.GhostShut, Sound.GhostShut, 0.24f);
                    break;
                case "pike" or "trap":
                    (fx, sound, jolt) = (BossFx.GhostPikes, Sound.GhostSpears, 0.18f);
                    break;
                case "ride" or "back":
                    (fx, sound, jolt) = (BossFx.GhostRide, Sound.GhostDrum, 0.09f);
                    break;
                case "core":
                    (fx, sound, jolt) = (BossFx.GhostCore, Sound.GhostShut, 0.22f);
                    break;
            }
            AddBossFx(fx, at, c);
            if (!once) return true;
            bool rides = Rides(kind);
            // Hooves are a run of soft beats, not a blow each.
            if (!rides) Hear(Sound.GhostDrum, at, 0.85f);
            Hear(sound, at, rides ? 0.5f : 0.75f);
            if (Settings.ScreenShake)
            {
                _shake = Mathf.Max(_shake, jolt);
                if (Feel.HitStop && !rides) _hitStop = Mathf.Max(_hitStop, kind == "shut" || kind == "core" ? 0.05f : 0.03f);
            }
            return true;
        }
    }
}
