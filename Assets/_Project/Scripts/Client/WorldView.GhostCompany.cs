using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The mad general's company of ghosts (Docs/BossRemake.md 4): the men who stand on the marks his orders lay
    // (World.MadGeneral.cs). They walk onto a mark while it fills, level their spears just before the drum and thrust on
    // it; the squad of the next beat is the same men walking on from there. How a mark lies says where they face, so
    // their backs, their spears and the way they walk show which way the next step goes. He himself gives each order as
    // its marks tell it (GeneralStroke). Between two drills they stand in rank at their camp, the standard or behind him, and
    // shoot from there; a drummer beats their steps, and their boots are left on the floor. ----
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
        const int MostGhosts = 240;
        // The horse: how long the column takes to pass a spot, from one pair of riders to the next, and how long its head
        // takes over one mark (the beat's every, boss_beats.csv).
        const float RidePasses = 0.8f, RidePair = 0.1f, RideMark = 0.28f;
        // The lancers down their lane: how long they are at it, how many pairs and how far apart.
        const float LanceSeconds = 0.6f, LanceGap = 2.3f;
        const int LancePairs = 6;

        readonly Dictionary<int, GhostSquad> _ghostSquads = new Dictionary<int, GhostSquad>();
        readonly List<int> _ghostsGone = new List<int>();
        readonly List<SpriteRenderer> _ghostMen = new List<SpriteRenderer>();
        // The same men again over the warnings, faint: a warning lies over all that stands, and they give off light.
        readonly List<SpriteRenderer> _ghostLights = new List<SpriteRenderer>();
        const float GhostLight = 0.78f;
        // Over a landing's own flash (WorldView.Hazards.cs) and under what is laid on it: the men are seen striking, not
        // a lit square.
        const int GhostLightOrder = DarkOrder + 12, GhostStrikeOrder = 19005;
        const float GhostStrikes = 0.4f;
        bool _ghostsStrike;
        readonly List<GeneralStroke> _generalStrokes = new List<GeneralStroke>();
        readonly Dictionary<int, float> _generalStruck = new Dictionary<int, float>();
        int _ghostMenShown;
        // The camp: where it is, how much of it shows, and the volley its rank is drawing for.
        Vector3 _campAt;
        float _campShown, _campVolley = -9, _campDrawn = -9;
        Vec2 _campWay = new Vec2(0, -1);
        Vector3? _drummerAt;
        float _drumBeaten = -9;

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

        static bool HasGhosts(string kind) => !Shoots(kind) && !Called(kind);

        // The volleys of his second finisher and the sparks between them (WorldView.MadGeneral.Ultimates.cs): the squads
        // that loose those are its scene's.
        static bool Called(string kind) => kind == "aim" || kind == "aimb" || kind == "aimc" || kind == "spark";

        // Whole ranks of horse, one file in four of them without a rider; and every body of horse that charges down its mark.
        static bool HasLoose(string kind) => kind == "rank" || kind == "wheel";
        static bool Lances(string kind) => kind == "lance" || kind == "flank" || HasLoose(kind);

        // The rank at the camp looses these.
        static bool Shoots(string kind) => kind == "volley" || kind == "core";

        static bool Rides(string kind) => kind == "ride" || kind == "back";
        static bool Pikes(string kind) => kind == "pike" || kind == "trap";

        // Whether the men of one mark are those of the next.
        static bool WalkOn(GhostSquad before, GhostSquad squad)
        {
            var gone = squad.Middle - before.Middle;
            if (Vector3.Dot(before.Way, squad.Way) < 0.9f) return false;
            // Pikes stay where they are planted: the mark's near edge.
            if (Pikes(squad.Kind)) return (before.Middle - before.Way * (before.Deep / 2) - squad.Middle + squad.Way * (squad.Deep / 2)).magnitude < 0.4f;
            // A body of the crossing files is two steps long.
            return (gone - squad.Way * (squad.Kind == "counter" ? squad.Deep / 2 : squad.Deep)).magnitude <= 1.2f;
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
                if (Called(kind) && kind != "spark") TrackVolleyCall(hazard, lands);
                TrackGeneralStroke(hazard, kind, step, lands);
                if (Shoots(kind))
                {
                    if (_campVolley < now) (_campVolley, _campDrawn) = (lands, now);
                    if (kind == "volley") _campWay = hazard.Direction;
                }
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
                if (kind != "odd" && kind != "even" && kind != "shut" && !Lances(kind) && !Rides(kind))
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
                if (squad.LostAt >= 0 ? now > squad.LostAt + 0.2f : now > squad.Lands + (Rides(squad.Kind) ? RidePasses + RideMark : Lances(squad.Kind) ? LanceSeconds : GhostStays) + 0.1f) _ghostsGone.Add(pair.Key);
            }
            foreach (int id in _ghostsGone) _ghostSquads.Remove(id);
            _generalStrokes.RemoveAll(s => now > s.Lands + 1.2f);
            _volleyCalls.RemoveAll(c => now > c.Lands + 1.2f);
            TrackLooseLanes();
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
                // Each ride of the lancers and each turn of the crossing files is pointed out anew.
                case "lance" or "flank" or "rank" or "wheel":
                case "counter" when step % 4 == 0:
                case "march" or "ride" when first:
                    stroke.Blow = GeneralPose.Command;
                    stroke.Way = hazard.Direction;
                    break;
                // At the squads he calls; the sparks come of themselves.
                case "aim" or "aimb" or "aimc":
                    if (!(PointedAt(hazard.Cause, hazard.Beat) is Vec2 squads)) return;
                    stroke.Blow = GeneralPose.Command;
                    stroke.Way = squads;
                    break;
                case "spark":
                    return;
                case "about" or "back" when first:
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
            if (stroke.Way is Vec2 pointed) _campWay = pointed;
            // The horn: an order that turns the company, heard as its marks show.
            if (stroke.Blow == GeneralPose.About || kind == "square" && first) Hear(Sound.GhostOrder, new Vector3(hazard.Position.X, hazard.Position.Y, 0), 0.8f);
        }

        // His body on the beats of his orders: raised toward the next as soon as its marks show and held there while they
        // fill, straight from the last where that has not run out; the swing timed to strike as they land, and what is left of the last until the next begins. False where no order is on its way.
        bool GeneralStrokePose(GeneralMotion m, ref int sector, ref GeneralPose pose, ref int frame)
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
                        var windUp = GeneralArt.WindUpOf(next.Blow);
                        if (m.Stroke != next)
                        {
                            m.Stroke = next;
                            m.Began = Mathf.Min(now, wound - 0.05f);
                            // Still held out from the last order: from there, not by way of rest.
                            m.Again = last != null && m.Pose == (int)last.Blow && m.Frame >= GeneralArt.StrikeFrame(last.Blow) && m.Frame < GeneralArt.LeavesFrame(last.Blow) ? GeneralArt.AgainOf(last.Blow, windUp) : -1;
                        }
                        // Up in half a second at most, then held there, straining.
                        float rise = Mathf.Min(0.5f, Mathf.Max(0.05f, (wound - m.Began) * 0.85f)), up = (now - m.Began) / rise;
                        int count = m.Again < 0 ? GeneralArt.FramesOf(windUp) : GeneralArt.AgainFrames;
                        if (up >= 1) (pose, frame) = (GeneralPose.Hold, GeneralHeld(windUp, now - m.Began - rise));
                        else if (m.Again < 0) (pose, frame) = (windUp, Mathf.Clamp((int)(up * count), 0, count - 1));
                        else (pose, frame) = (GeneralPose.Again, m.Again + Mathf.Clamp((int)(up * count), 0, count - 1));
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
            foreach (var squad in _ghostSquads.Values)
            {
                float struck = squad.Was != null && Time.time < squad.Lands ? squad.Was.Lands : squad.Lands;
                _ghostsStrike = Time.time >= struck && Time.time < struck + (Rides(squad.Kind) ? RidePasses : GhostStrikes);
                men = DrawSquad(squad, men);
            }
            _ghostsStrike = false;
            men = DrawLoose(men);
            men = DrawHerald(men);
            men = SceneNow is GeneralCamp camp ? camp.DrawArchers(men) : SceneNow is GeneralField ? men : DrawCamp(men);
            for (int i = men; i < _ghostMenShown; i++) _ghostMen[i].enabled = _ghostLights[i].enabled = false;
            _ghostMenShown = men;
            DrawOrders();
        }

        static float Smooth(float u) => u * u * (3 - 2 * u);

        // The rank at the camp: marking time by their general, or about the standard he has planted. It empties as a drill
        // marches out and fills again after; for a volley it stands where it is, draws and looses.
        int DrawCamp(int men)
        {
            float now = Time.time;
            DrumBeats();
            EntityView? general = null;
            foreach (var e in _client.Others())
                if (e.Kind == EntityKind.Boss && !e.IsDead && e.BossState != BossState.Dormant && _bossInView?.Id == GeneralId) general = e;
            if (!(general is EntityView him))
            {
                _campShown = 0;
                return men;
            }
            bool shoots = now < _campVolley + 0.35f, out_ = false;
            foreach (var squad in _ghostSquads.Values) out_ |= squad.LostAt < 0;
            var home = new Vector3(him.Position.X, him.Position.Y, 0);
            bool standard = false;
            float near = float.MaxValue;
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Banner) continue;
                var at = new Vector3(prop.Position.X, prop.Position.Y, 0);
                float far = (at - new Vector3(him.Position.X, him.Position.Y, 0)).sqrMagnitude;
                if (far >= near) continue;
                (near, home, standard) = (far, at, true);
            }
            if (_campShown <= 0.01f) _campAt = home;
            bool walks = (_campAt - home).magnitude > 0.15f;
            _campAt = Vector3.MoveTowards(_campAt, home, 5 * Time.deltaTime);
            _campShown = Mathf.MoveTowards(_campShown, out_ && !shoots ? 0 : 1, Time.deltaTime * (out_ ? 5 : 3));
            if (_campShown <= 0.02f) return men;
            var facing = shoots || out_ ? _campWay : him.Facing;
            var way = new Vector3(facing.X, facing.Y, 0).normalized;
            var across = new Vector3(-way.y, way.x, 0);
            int faces = SectorOf(facing);
            // Marking time goes with the drum, a little out of step from man to man in the last phase.
            bool second = (int)(now / (walks ? 0.13f : 0.42f)) % 2 == 0;
            bool loosed = now >= _campVolley;
            for (int row = 0; row < 2; row++)
                for (int file = 0; file < 8; file++)
                {
                    float over = (file < 4 ? file - 4.6f : file - 2.4f) * 1.15f;
                    var at = _campAt + across * over - way * ((standard ? -0.7f : 1.5f) + row * 1.5f);
                    bool end = file == 0 || file == 7;
                    var pose = end && row == 1 ? second ? GhostSoldierArt.Pose.TorchA : GhostSoldierArt.Pose.TorchB
                        : (file == 3 || file == 4) && row == 1 && !shoots ? second ? GhostSoldierArt.Pose.ColoursA : GhostSoldierArt.Pose.ColoursB
                        : shoots ? loosed ? GhostSoldierArt.Pose.Loosed : now > _campDrawn + 0.1f * row ? GhostSoldierArt.Pose.Drawn : GhostSoldierArt.Pose.StepA
                        : second ? GhostSoldierArt.Pose.StepA : GhostSoldierArt.Pose.StepB;
                    men = DrawGhost(at, faces, pose, _campShown * (row == 0 ? 1 : 0.88f), men);
                }
            return men;
        }

        // The drum itself: a ring goes out from the drummer with every order that lands, so where he stands is seen.
        void DrumBeats()
        {
            _drummerAt = null;
            foreach (var prop in _client.Props())
                if (prop.Kind == PropKind.Drummer) _drummerAt = new Vector3(prop.Position.X, prop.Position.Y, 0);
            foreach (var stroke in _generalStrokes)
            {
                if (stroke.Lands > Time.time || stroke.Lands <= _drumBeaten) continue;
                _drumBeaten = stroke.Lands;
                if (_drummerAt is Vector3 at) Shockwave(at + new Vector3(0, 0.3f, 0), 1.5f, new Color(0.47f, 0.89f, 1f, 0.9f));
            }
        }

        // 0 waiting, 1 his sticks up for the next beat, 2 down on the drum.
        int DrummerFrame()
        {
            float now = Time.time;
            int frame = 0;
            foreach (var stroke in _generalStrokes)
            {
                if (now >= stroke.Lands && now < stroke.Lands + 0.14f) return 2;
                if (now < stroke.Lands && now > stroke.Lands - 0.35f) frame = 1;
            }
            return frame;
        }

        void DrummerComes(Vector3 at)
        {
            Shockwave(at, 1.2f, new Color(0.47f, 0.89f, 1f, 0.8f));
            Hear(Sound.GhostDrum, at, 0.7f);
        }

        // Struck down: the drum bursts and the horn falters.
        void DrummerFalls(Vector3 at)
        {
            Shockwave(at, 2.4f, new Color(0.47f, 0.89f, 1f, 1f), bold: true);
            Chips(at + new Vector3(0, 0.8f, 0), Vector3.up, FxRamp.Soul, 14);
            Hear(Sound.BannerFall, at, 1);
        }

        // What a beat of the company treads into the floor; null for a blow that burns it.
        HazardArt.Tread? MarchOf(HazardState hazard)
        {
            if (hazard.Beat == 0 || BlowOf(hazard).Boss != GeneralId || !(BeatOf(hazard) is BossBeat beat)) return null;
            var (kind, _) = GhostBeat(beat);
            return !HasGhosts(kind) ? (HazardArt.Tread?)null : Rides(kind) || Lances(kind) ? HazardArt.Tread.Hooves : HazardArt.Tread.Boots;
        }

        int DrawSquad(GhostSquad squad, int men)
        {
            if (Rides(squad.Kind)) return DrawRiders(squad, men);
            if (Lances(squad.Kind)) return HasLoose(squad.Kind) ? DrawRanks(squad, men) : DrawLancers(squad, men);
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
                    for (int i = 0; i < 8; i++)
                        men = DrawGhost(squad.Middle + squad.Way * (squad.Deep * ((i + 0.5f) / 8 - 0.5f)) + across * (side * off), sector, pose, alpha, men);
                }
                return men;
            }
            int faces = SectorOf(new Vec2(squad.Way.x, squad.Way.y));
            if (still)
            {
                // Marking time in their squares: a hop just before the drum, and down on it.
                float hop = after < 0 && after > -0.2f ? 0.45f * Mathf.Sin(Mathf.PI * (1 + after / 0.2f)) : 0;
                for (int i = 0; i < 9; i++)
                {
                    var at = squad.Middle + squad.Way * ((i / 3 - 1) * squad.Deep * 0.3f) + across * ((i % 3 - 1) * squad.Deep * 0.3f);
                    men = DrawGhost(at, faces, i == 4 ? pose == GhostSoldierArt.Pose.StepA ? GhostSoldierArt.Pose.ColoursA : GhostSoldierArt.Pose.ColoursB : pose, alpha, men, hop);
                }
                return men;
            }
            if (Pikes(squad.Kind))
            {
                // Shoulder to shoulder where the shafts begin. They only lean into it: the pikes do the going.
                var line = squad.Middle - squad.Way * (squad.Deep / 2 + 0.3f - 0.5f * lunge);
                int many = Mathf.Clamp(Mathf.RoundToInt(squad.Front / 0.95f), 3, 9);
                for (int i = 0; i < many; i++) men = DrawGhost(line + across * (squad.Front * ((i + 0.5f) / many - 0.5f)), faces, pose, alpha, men);
                return men;
            }
            int cols = Mathf.Clamp(Mathf.RoundToInt(squad.Front / 1.55f), 2, 7), rows = Mathf.Clamp(Mathf.RoundToInt(squad.Deep / 1.9f), 1, 4);
            // One man of the last rank carries their colours.
            var colours = (int)(now / 0.13f) % 2 == 0 ? GhostSoldierArt.Pose.ColoursA : GhostSoldierArt.Pose.ColoursB;
            // On the mark their spears reach its front edge, so they stand a little back of its middle.
            var start = squad.Was != null ? squad.Was.Middle : squad.Middle - squad.Way * squad.Deep;
            var middle = Vector3.Lerp(start, squad.Middle, walked) + squad.Way * (0.8f * lunge - 0.5f);
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    float over = squad.Front * ((col + 0.5f) / cols - 0.5f);
                    float back = squad.Deep * ((row + 0.5f) / rows - 0.5f) * 0.9f;
                    men = DrawGhost(middle + across * over - squad.Way * back, faces, row == rows - 1 && col == cols / 2 ? colours : pose, alpha * (row == 0 ? 1 : 0.85f), men);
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

        // The lancers at the near end of their lane, pawing the ground in a double file; just before the drum they are off,
        // and on it they fill the lane.
        int DrawLancers(GhostSquad squad, int men)
        {
            float now = Time.time, left = squad.Lands - now;
            if (squad.LostAt >= 0) return men;
            var across = new Vector3(-squad.Way.y, squad.Way.x, 0);
            int faces = SectorOf(new Vec2(squad.Way.x, squad.Way.y));
            const float Off = 0.26f;
            float ran = left > Off ? 0 : (Off - left) / Off;
            // From a stand to the far end as the blow lands, and on out of it.
            float head = squad.Deep * (ran < 1 ? 0.24f + 0.76f * ran * ran : 1 + 0.9f * (ran - 1));
            float shown = Mathf.Min(1, (now - squad.Born) / 0.25f);
            for (int pair = 0; pair < LancePairs; pair++)
            {
                float gap = Mathf.Lerp(1.5f, LanceGap * 1.35f, Mathf.Min(1, ran)), s = head - pair * gap;
                if (s < -0.5f || s > squad.Deep + 0.5f) continue;
                float alpha = shown * Mathf.Clamp01((LanceSeconds + left) / 0.16f);
                if (alpha <= 0.02f) continue;
                bool gathered = (int)(now / (ran > 0 ? 0.07f : 0.2f) + pair) % 2 == 0;
                var at = squad.Middle + squad.Way * (s - squad.Deep / 2);
                for (int file = -1; file <= 1; file += 2)
                    men = DrawGhost(at + across * (file * squad.Front * 0.27f), faces, GhostSoldierArt.Pose.StepA, alpha, men, 0, gathered ? 2 : 1);
                // Earth right behind each pair of them.
                if (ran > 0 && ran < 1.6f) Bits(at - squad.Way * 0.7f, squad.Way * -1, DirtColor, pair % 2 == 0 ? 2 : 1);
            }
            return men;
        }

        // A squadron of the ranks that go over the whole field: three files of them, gathering at its near end and over it
        // on the drum from end to end, those beyond the arena's edge lost in the mist.
        int DrawRanks(GhostSquad squad, int men)
        {
            float now = Time.time, left = squad.Lands - now;
            var scene = SceneNow ?? SceneOf(GeneralId, CavalryId);
            if (squad.LostAt >= 0 || scene == null) return men;
            var across = new Vector3(-squad.Way.y, squad.Way.x, 0);
            int faces = SectorOf(new Vec2(squad.Way.x, squad.Way.y));
            const float Off = 0.3f, Gap = 3.1f;
            float ran = left > Off ? 0 : (Off - left) / Off;
            float head = squad.Deep * (ran < 1 ? 0.27f + 0.62f * ran * ran : 0.89f + 0.55f * (ran - 1));
            float shown = Mathf.Min(1, (now - squad.Born) / 0.3f) * Mathf.Clamp01((LanceSeconds + left) / 0.2f);
            if (shown <= 0.02f) return men;
            for (int row = 0; row < 9; row++)
            {
                float s = head - row * Mathf.Lerp(1.7f, Gap, Mathf.Min(1, ran));
                if (s < 0) break;
                bool gathered = (int)(now / (ran > 0 ? 0.07f : 0.2f) + row) % 2 == 0;
                for (int file = -1; file <= 1; file++)
                {
                    var at = squad.Middle + squad.Way * (s - squad.Deep / 2 - 0.5f * Mathf.Abs(file)) + across * (file * squad.Front / 3);
                    float alpha = shown * Mathf.Clamp01((13.5f - (at - scene.Middle).magnitude) / 2);
                    if (alpha <= 0.02f) continue;
                    men = DrawGhost(at, faces, GhostSoldierArt.Pose.StepA, alpha, men, 0, gathered ? 2 : 1);
                    if (ran > 0 && ran < 1.8f && (row + file) % 3 == 0 && Random.value < 0.4f) Bits(at, squad.Way * -1, DustColor, 1);
                }
            }
            return men;
        }

        // rides: 0 on foot, 1 and 2 the two frames of a gallop, 3 and 4 those of a horse without its rider.
        int DrawGhost(Vector3 at, int sector, GhostSoldierArt.Pose pose, float alpha, int men, float hop = 0, int rides = 0)
        {
            if (men >= MostGhosts) return men;
            if (men == _ghostMen.Count)
            {
                _ghostMen.Add(Renderer(_root.transform, "Ghost", null, Color.white));
                _ghostLights.Add(Renderer(_root.transform, "GhostLight", null, Color.white));
            }
            var renderer = _ghostMen[men];
            renderer.enabled = true;
            renderer.sprite = rides > 0
                ? Sprites.Get($"ghostrider/{sector}/{rides}", () => GhostRiderArt.Draw(sector, rides % 2 == 0, rides > 2), new Vector2(0.5f, GhostRiderArt.Floor / (float)GhostRiderArt.Size))
                : Sprites.Get($"ghostman/{sector}/{pose}", () => GhostSoldierArt.Draw(sector, pose), new Vector2(0.5f, GhostSoldierArt.Floor / (float)GhostSoldierArt.Size));
            renderer.color = new Color(1, 1, 1, alpha);
            // To the pixel, as everything that stands is.
            float x = Mathf.Round(at.x * Ppu) / Ppu, y = Mathf.Round(at.y * Ppu) / Ppu;
            renderer.transform.localPosition = new Vector3(x, y + Mathf.Round(hop * Ppu) / Ppu - 0.4f, 0);
            renderer.sortingOrder = FootOrder(y - 0.4f);
            var light = _ghostLights[men];
            light.enabled = true;
            light.sprite = renderer.sprite;
            light.sortingOrder = _ghostsStrike ? GhostStrikeOrder : GhostLightOrder;
            light.color = new Color(1, 1, 1, (_ghostsStrike ? 1 : GhostLight) * alpha);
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
            if (Called(kind))
            {
                VolleyLanded(hazard, kind, at, c, once);
                return true;
            }
            // What each order leaves goes in the order it was gone over, and soon: the next mark is what is to be read.
            BlastLanded(hazard, GeneralRampOf(GeneralOrderOf(hazard)), sparks: false, chunks: false, light: false, wave: false, scars: 1);
            if (HasLoose(kind))
            {
                // Under the horse, not over it: the men are the blow.
                if (_blasts.Count > 0) _blasts[_blasts.Count - 1].Strength = 0.25f;
                if (!once) return true;
                bool ends = beat.Id == "rank4";
                Hear(Sound.GhostDrum, at, 0.95f);
                Hear(Sound.GhostSpears, at, ends ? 0.9f : 0.7f);
                if (!Settings.ScreenShake) return true;
                _shake = Mathf.Max(_shake, ends ? 0.34f : 0.22f);
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, ends ? 0.06f : 0.03f);
                return true;
            }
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
                case "lance" or "flank":
                    (fx, sound, jolt) = (BossFx.GhostRide, Sound.GhostSpears, 0.24f);
                    break;
                case "core":
                    (fx, sound, jolt) = (BossFx.GhostCore, Sound.GhostShut, 0.22f);
                    break;
            }
            if (fx == BossFx.GhostRide && GeneralOrderOf(hazard) == GeneralOrder.Charge) c.Ramp = FxRamp.Dust;
            AddBossFx(fx, at, c);
            GeneralLeaves(hazard, kind, at, c, once);
            if (!once) return true;
            bool rides = Rides(kind);
            // Hooves are a run of soft beats, not a blow each.
            // With the drummer down the men have only their own feet to go by.
            if (!rides) Hear(Sound.GhostDrum, _drummerAt ?? at, _drummerAt.HasValue ? 0.95f : 0.35f);
            Hear(sound, at, rides ? 0.5f : 0.75f);
            if (Settings.ScreenShake)
            {
                _shake = Mathf.Max(_shake, jolt);
                if (Feel.HitStop && !rides) _hitStop = Mathf.Max(_hitStop, kind == "shut" || kind == "core" ? 0.05f : 0.03f);
            }
            return true;
        }

        // Fire arrows down over a mark (the arrows themselves are the scene's), or one of the sparks between two volleys.
        void VolleyLanded(HazardState hazard, string kind, Vector3 at, BossContext c, bool once)
        {
            BlastLanded(hazard, FxRamp.Fire, sparks: false, chunks: false, light: false, wave: false);
            if (kind == "spark")
            {
                (c.Ramp, c.Glow, c.Count) = (FxRamp.Fire, FxRamp.Fire, 1);
                AddBossFx(BossFx.FireCall, at, c);
                Hear(Sound.Shoot, at, 0.5f);
                return;
            }
            if (_blasts.Count > 0) _blasts[_blasts.Count - 1].Strength = 0.18f;
            if (!once) return;
            bool ends = kind == "aimc";
            (SceneNow as GeneralCamp ?? SceneOf(GeneralId, VolleyId) as GeneralCamp)?.Falls();
            Hear(Sound.GhostVolley, at, 0.9f);
            Hear(Sound.Boom, at, ends ? 0.8f : 0.55f);
            if (!Settings.ScreenShake) return;
            _shake = Mathf.Max(_shake, ends ? 0.4f : 0.28f);
            if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, ends ? 0.07f : 0.04f);
        }
    }
}
