using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The shrine samurai on the beats of her attacks (Docs/BossPersonality.md): the lines her sword leaves hanging,
    // brightest the one drawn first (it is the first to open), carried off by the blossom wind until the sheathing opens
    // them, and the blossom blown on out of them. The rules are World.ShrineSamurai.cs, the petals that lie where a line
    // opened come as the boss's floor (WorldView.PlagueMarshal.Rot.cs). ----
    sealed partial class WorldView
    {
        internal const string SamuraiId = "shrine_samurai";
        const float SamuraiOneBeat = 0.12f;
        // Over the floor's marks and scars, under whoever stands there.
        const int HungOrder = 46;

        sealed class SamuraiBlow
        {
            public int Cause, Beat;
            public SamuraiStroke Stroke;
            public float Began, Lands;
            public Vec2 Way;
        }

        // A line of hers in the air: its middle and way, how far of it lies in the arena, when it was drawn and when it
        // is to open (0: not told yet). A crescent has a Radius: Middle is that of its circle, Way its crown, and it is
        // laid in short straight pieces.
        sealed class HungCut
        {
            public Vec2 Middle, Way;
            public float Radius, Back, Ahead, Half, Since, Opens, Laid;
            // Which attack drew it, and how far to either side of the middle the blade really went (0: all of it): a dash's line
            // hangs right across the arena, but only what was run is a cut.
            public string Attack = "";
            public float Solid;
            public SpriteRenderer[] Glow, Core;
            public SpriteRenderer Gleam;
            public float Length => Radius > 0 ? Radius * World.ArcSpan * Mathf.Deg2Rad : Back + Ahead;

            // A place on it, u from 0 to 1 along it, and which way it runs there.
            public (Vector3 At, float Degrees) Place(float u)
            {
                float turn = Way.Angle * Mathf.Rad2Deg;
                if (Radius <= 0) return (At3(Middle + Way * (-Back + (Back + Ahead) * u)), turn);
                float a = turn + (u - 0.5f) * World.ArcSpan;
                return (At3(Middle + Vec2.FromAngle(a * Mathf.Deg2Rad) * Radius), a + 90);
            }
        }

        readonly List<SamuraiBlow> _samuraiBlows = new List<SamuraiBlow>();
        readonly HashSet<int> _samuraiSeen = new HashSet<int>();
        readonly Dictionary<int, float> _samuraiStruck = new Dictionary<int, float>();
        readonly List<HungCut> _hung = new List<HungCut>();
        // The sword is out; the sheathing whose slide and whose click have been heard; when it last clicked.
        bool _samuraiBare;
        int _samuraiSlid, _samuraiClicked;
        float _samuraiClickAt = -10;
        // Which way her wind blows (World.BlossomWind) and when she was last seen standing in the fight.
        Vec2 _samuraiWind = World.BlossomWind(1);
        float _samuraiThere = -10;
        // Where she last was on the dash under way: the next run may set off from somewhere else at once.
        Vector3 _samuraiRan;

        // For the playtests: lines hanging now, tiles they lie over, sheathings that clicked and lines that opened.
        public int HungCuts => _hung.Count;
        public int SeveredTiles { get; private set; }
        public int SamuraiClicks { get; private set; }
        public int SamuraiOpened { get; private set; }

        // The marks on the floor made into strokes to come. Ones called off are dropped.
        void TrackSamuraiBlows()
        {
            float now = Time.time;
            _samuraiSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (BlowOf(hazard).Boss != SamuraiId || !(BeatOf(hazard) is BossBeat beat)) continue;
                var stroke = SamuraiArt.StrokeOf(beat.Id);
                if (stroke == SamuraiStroke.None) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                // Nothing opens where lotuses come up: they are beside the line, not on it.
                if (stroke == SamuraiStroke.Home || stroke == SamuraiStroke.Open) HungFor(hazard).Opens = lands;
                _samuraiSeen.Add(hazard.Cause * 256 + hazard.Beat);
                if (_samuraiBlows.Any(b => b.Cause == hazard.Cause && b.Beat == hazard.Beat && Mathf.Abs(b.Lands - lands) < SamuraiOneBeat)) continue;
                _samuraiBlows.Add(new SamuraiBlow { Cause = hazard.Cause, Beat = hazard.Beat, Stroke = stroke, Began = now, Lands = lands, Way = stroke == SamuraiStroke.Cut || stroke == SamuraiStroke.Sweep ? hazard.Direction : Vec2.Zero });
            }
            _samuraiBlows.RemoveAll(b => now > b.Lands + 3 || b.Lands > now + 0.1f && !_samuraiSeen.Contains(b.Cause * 256 + b.Beat));
            _samuraiBlows.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // Her pose for the strokes on their way: the blade out for each cut and kept out, then taken home over the whole
        // of the sheathing's warning. False where the attack's own motion does.
        bool SamuraiStrokePose(Body body, Vec2 facing, ref int sector, ref SamuraiPose pose, ref int frame)
        {
            float now = Time.time, since = now - body.BossSince;
            var attack = body.BossAttack;
            bool winding = body.BossState == BossState.Telegraph;
            // Her attack's own blow draws the blade as well.
            bool own = body.BossState == BossState.Recover && attack != null && attack.Shape != AttackShape.Beats && !(attack.Shape == AttackShape.Counter && !body.Countered);
            if (own && since < SamuraiArt.StrokeSeconds) _samuraiBare = true;
            if (body.BossState == BossState.Approach || body.BossState == BossState.Dormant) _samuraiBare = false;

            SamuraiBlow struck = null, next = null, first = null, last = null;
            foreach (var blow in _samuraiBlows)
            {
                if (blow.Stroke == SamuraiStroke.Home || blow.Stroke == SamuraiStroke.Open || blow.Stroke == SamuraiStroke.Bloom)
                {
                    // A sheathing's runs lie closer together than two sheathings do.
                    if (first == null || blow.Lands - last.Lands > 1) first = blow;
                    last = blow;
                }
                else if (blow.Lands <= now) struck = blow;
                else if (next == null) next = blow;
            }
            // Over at the start of the next line already: she is done with the last one, whatever is left of its swing.
            bool over = struck != null && next != null && next.Way.Length > 0.3f && _samuraiCrossed > struck.Lands;
            if (struck != null && now - struck.Lands < SamuraiArt.StrokeSeconds && !over)
            {
                int turn = _samuraiBlows.IndexOf(struck);
                pose = struck.Stroke == SamuraiStroke.Round ? SamuraiPose.Whirl : turn % 2 == 0 ? SamuraiPose.Draw : SamuraiPose.Sweep;
                frame = SamuraiArt.FrameAt(pose, now - struck.Lands);
                // A line has no front: she cuts toward the end of it she is facing.
                if (struck.Way.Length > 0.3f) sector = SectorOf(Vec2.Dot(struck.Way, facing) < 0 ? struck.Way * -1 : struck.Way);
                _samuraiBare = true;
                return true;
            }
            if (first != null && now < last.Lands + 0.45f)
            {
                float click = first.Lands - SamuraiArt.ClickBefore;
                if (now < click)
                {
                    // Not while she still draws her attack's own blow.
                    if (own && since < SamuraiArt.StrokeSeconds + SamuraiArt.FlickSeconds) return false;
                    if (winding && attack.Shape != AttackShape.Beats) return false;
                    float u = Mathf.Clamp01((now - first.Began) / Mathf.Max(0.05f, click - first.Began));
                    if (u > 0.3f && _samuraiSlid != KeyOf(first))
                    {
                        _samuraiSlid = KeyOf(first);
                        Hear(Sound.SamuraiSlide, body.Position, 0.9f);
                    }
                    (pose, frame) = _samuraiBare ? SamuraiArt.Homeward(u) : (SamuraiPose.Sheathe, SheatheFrame(now - first.Began));
                    return true;
                }
                if (_samuraiClicked != KeyOf(first))
                {
                    _samuraiClicked = KeyOf(first);
                    _samuraiBare = false;
                    SamuraiClicksHome(body);
                }
                if (winding && attack.Shape != AttackShape.Beats) return false;
                if (struck != null && struck.Lands > click)
                {
                    // Cut again while the lines were opening: home in a flash.
                    float back = now - struck.Lands - SamuraiArt.StrokeSeconds;
                    if (back < SamuraiArt.AgainSeconds)
                    {
                        (pose, frame) = (SamuraiPose.Again, Mathf.Min(SamuraiArt.FramesOf(SamuraiPose.Again) - 1, SamuraiArt.FrameAt(SamuraiPose.Again, back)));
                        return true;
                    }
                    _samuraiBare = false;
                }
                // Low and still, the hand on the hilt, while they come apart one by one behind it.
                (pose, frame) = now - click < 0.12f ? (SamuraiPose.Noto, SamuraiArt.NotoHome) : (SamuraiPose.Sheathe, SheatheFrame(now - click));
                return true;
            }
            if (winding || attack == null || attack.Beats.Count == 0 || body.BossState != BossState.Recover) return false;
            if (own && since < SamuraiArt.StrokeSeconds + SamuraiArt.FlickSeconds) return false;
            if (_samuraiBare && over)
            {
                // Down on both feet where the line begins, the blade back behind her and her front along it, as still as
                // she was quick: she is there long before the warning is full, and that is what the time is for.
                (pose, frame) = (SamuraiPose.Dash, SamuraiArt.DashPlanted);
                return true;
            }
            if (_samuraiBare)
            {
                // Flicked clean and held out low: nothing is over until it goes home.
                float flick = struck != null ? now - struck.Lands - SamuraiArt.StrokeSeconds : since - SamuraiArt.StrokeSeconds;
                (pose, frame) = (SamuraiPose.Chiburi, SamuraiArt.FrameAt(SamuraiPose.Chiburi, flick));
                return true;
            }
            if (next != null)
            {
                float u = Mathf.Clamp01(1 - (next.Lands - now) / SamuraiArt.PullSeconds);
                (pose, frame) = (SamuraiPose.Pull, Mathf.Min(SamuraiArt.FramesOf(SamuraiPose.Pull) - 1, (int)(u * SamuraiArt.FramesOf(SamuraiPose.Pull))));
                return true;
            }
            return false;
        }

        // A stroke lies within its run of a line: the blade is out from the start of it to the end. Going over the lines
        // to open them it only flashes out as she passes the middle of each.
        const float RunsBare = 0.24f, RunsFlash = 0.1f;

        bool SamuraiCutsAsItRuns()
        {
            float now = Time.time;
            foreach (var blow in _samuraiBlows)
                if (Mathf.Abs(blow.Lands - now) < (blow.Stroke == SamuraiStroke.Open || blow.Stroke == SamuraiStroke.Bloom ? -1 : blow.Stroke == SamuraiStroke.Home ? RunsFlash : RunsBare)) return true;
            return _samuraiBare;
        }

        // Going over to where the next line begins (the person, 2026-12-24: as quick as the dash itself), not running one:
        // no line of hers lies that way just now.
        float _samuraiCrossed = -10;

        bool SamuraiCrosses(Vector3 moved)
        {
            if (moved.sqrMagnitude < 1e-4f) return false;
            float now = Time.time;
            var way = new Vec2(moved.x, moved.y).Normalized;
            bool any = false;
            foreach (var blow in _samuraiBlows)
            {
                any |= blow.Lands > now;
                if (Mathf.Abs(blow.Lands - now) < RunsBare && (blow.Way.Length < 0.3f || Mathf.Abs(Vec2.Dot(blow.Way.Normalized, way)) > 0.95f)) return false;
            }
            return any;
        }

        // Running a line, she and her afterimages are over the light of the cut she makes: it is she who cuts it, so the
        // cut must never hide her, nor while the picture stops for a blow, nor on the way over to the next.
        const float OverAfter = 0.15f;
        float _samuraiOverUntil;

        void SamuraiOverItsCuts(Body body)
        {
            var moved = body.Position - body.LastPosition;
            if (_samuraiBlows.Count > 0 && Time.deltaTime > 0 && moved.magnitude > DartSpeed * Time.deltaTime) _samuraiOverUntil = Time.time + OverAfter;
            // Waiting where her next line begins, and all through a finisher, she stands over the wall of blossom as well.
            else if (_samuraiBlows.Any(b => b.Lands > Time.time && (SceneNow is SamuraiInk || b.Way.Length > 0.3f && Time.time - _samuraiCrossed < b.Lands - b.Began))) _samuraiOverUntil = Time.time + OverAfter;
            if (Time.time > _samuraiOverUntil) return;
            body.Shape.sortingOrder = FxOverOrder + 513;
            body.Glow.sortingOrder = FxOverOrder + 514;
        }

        // The blossom that trails behind her as she runs, one petal for so much of the way however far a frame takes her,
        // and the dust and blossom where she slides to a stand. Quicker than RushSpeed (tiles a second) the air itself is
        // drawn out in streaks the length of what she ran, the more of them the quicker, and where she checks out of such
        // a run the blossom she dragged along goes on without her. Farther than MostRun in a frame she was put there.
        // A line is over in two or three frames (World.DashQuicker), so what tells of it is what it leaves: a kick of
        // blossom and a ring where she set off, a band of light the whole way, closing, and a burst where she checks.
        const float PetalEvery = 0.45f, RushSpeed = 40, RushFull = 220, MostRun = 30;
        float _samuraiTrailed, _samuraiFast;
        Vector3 _samuraiWay;
        bool _samuraiRunning;
        readonly List<Vec2> _samuraiWent = new List<Vec2>();

        // One straight piece of what a frame took her along, at that pace over the whole of the frame.
        void SamuraiTrail(Vector3 feet, Vector3 moved, float speed, bool running)
        {
            float far = moved.magnitude;
            if (running && far > 1e-3f && far < MostRun)
            {
                var back = moved / -far;
                // Every other petal of a rush is drawn along after her, the rest left on the wind.
                bool drawn = false;
                for (_samuraiTrailed += far; _samuraiTrailed >= PetalEvery; _samuraiTrailed -= PetalEvery)
                {
                    drawn = !drawn && speed > RushSpeed;
                    Petals(feet + back * Mathf.Min(far, _samuraiTrailed) + new Vector3(0, UnityEngine.Random.Range(0.1f, 1.4f), 0), drawn ? -back : back + (Vector3)At3(_samuraiWind) * 0.4f, 1, drawn ? 7 : 1.4f, drawn ? 0.6f : 0.9f, 0.15f);
                }
                if (speed > RushSpeed && far > 0.3f)
                {
                    float full = Mathf.Clamp01((speed - RushSpeed) / (RushFull - RushSpeed));
                    if (_samuraiFast <= 0 || Vector3.Dot(_samuraiWay, moved / far) < 0.7f) SamuraiSetsOff(feet - moved, moved / far, full);
                    SamuraiRush(feet, moved, full);
                    _samuraiFast = Mathf.Max(_samuraiFast, speed);
                    _samuraiWay = moved / far;
                }
            }
            else if (_samuraiRunning && !running)
            {
                Shockwave(feet, 1.5f, new Color(1f, 0.86f, 0.93f, 0.6f));
                Petals(feet + new Vector3(0, 0.15f, 0), Vector3.zero, 6, 2.6f, 0.8f, 0.4f);
            }
            // Time stands still for a blow that lands: that is no stop of hers.
            if (_samuraiFast > 0 && Time.deltaTime > 0 && speed < _samuraiFast * 0.35f && far < MostRun)
            {
                float full = Mathf.Clamp01((_samuraiFast - RushSpeed) / (RushFull - RushSpeed));
                Shockwave(feet, 1.2f + 0.6f * full, new Color(1f, 0.86f, 0.93f, 0.4f + 0.2f * full));
                Petals(feet + new Vector3(0, 0.3f, 0), _samuraiWay, 5 + Mathf.RoundToInt(11 * full), 6 + 7 * full, 0.9f, 0.35f);
                _samuraiFast = 0;
            }
            _samuraiRunning = running;
        }

        // Where she sets off: the ground lets go of her with a ring, blossom kicked back the other way and to the sides.
        void SamuraiSetsOff(Vector3 from, Vector3 way, float full)
        {
            // (Her flash step's is gone first, so that only where she last turned is bright; the one great cut's leaves her light clear.)
            string blade = _readsBoss?.BossAttack?.Id ?? "";
            if (blade is "issen" or "shunpo") Shockwave(from, 0.8f, new Color(1, 1, 1, 0.35f));
            else Shockwave(from, 1.2f + 0.6f * full, new Color(1, 1, 1, 0.4f + 0.2f * full));
            var aside = new Vector3(-way.y, way.x, 0);
            int count = 3 + Mathf.RoundToInt(4 * full);
            Petals(from + new Vector3(0, 0.3f, 0), aside - way * 1.2f, count, 5 + 4 * full, 0.8f, 0.25f);
            Petals(from + new Vector3(0, 0.3f, 0), -aside - way * 1.2f, count, 5 + 4 * full, 0.8f, 0.25f);
        }

        void SamuraiRush(Vector3 feet, Vector3 moved, float full)
        {
            float angle = Mathf.Atan2(moved.y, moved.x) * Mathf.Rad2Deg, px = 1f / Sprites.PixelsPerUnit;
            var along = moved.normalized;
            // The band she burnt through the air, blush under white, whole at first and then closing across its width.
            void Band(float high, Color color, float life, int order)
            {
                var band = Renderer(_root.transform, "Rush", Shapes.Square, color);
                band.transform.localPosition = feet - moved * 0.5f + new Vector3(0, 0.75f, 0);
                band.transform.localRotation = Quaternion.Euler(0, 0, angle);
                var scale = new Vector3(moved.magnitude + 0.1f, high, 1);
                band.transform.localScale = scale;
                band.sortingOrder = order;
                _bits.Add(new Bit { Renderer = band, Color = color, Life = life, Thin = true, Scale = scale });
            }
            string blade = _readsBoss?.BossAttack?.Id ?? "";
            Band((0.5f + 0.7f * full) * (blade is "sanren" or "zanzetsu" or "kaiten" ? 0.6f : 1), new Color(1f, 0.55f, 0.75f, 0.12f + 0.1f * full), 0.2f + 0.06f * full, FxOverOrder + 509);
            Band((1 + Mathf.Round(3 * full)) * px, new Color(1, 1, 1, 0.55f + 0.3f * full), 0.16f + 0.1f * full, FxOverOrder + 510);
            int lines = 3 + Mathf.RoundToInt(2 * full);
            for (int i = 0; i < lines; i++)
            {
                // Spread over the height of her, the outer ones shorter.
                float place = (i + UnityEngine.Random.value) / lines, edge = Mathf.Abs(2 * place - 1);
                var color = i % 2 == 0 ? new Color(1, 1, 1, 0.5f + 0.25f * full) : new Color(1f, 0.7f, 0.84f, 0.5f + 0.25f * full);
                var line = Renderer(_root.transform, "Rush", Shapes.Square, color);
                line.transform.localPosition = feet - moved * 0.5f - along * UnityEngine.Random.Range(0, 0.8f) + new Vector3(0, 0.1f + 1.5f * place, 0);
                line.transform.localRotation = Quaternion.Euler(0, 0, angle);
                line.transform.localScale = new Vector3(moved.magnitude * (1.15f - 0.4f * edge), (edge < 0.5f && full > 0.4f ? 2 : 1) * px, 1);
                line.sortingOrder = FxOverOrder + 511;
                _bits.Add(new Bit { Renderer = line, Velocity = along * 2, Color = color, Life = 0.16f + 0.1f * full });
            }
        }

        static int KeyOf(SamuraiBlow blow) => blow.Cause * 256 + blow.Beat;

        // The guard against the scabbard: every line there shivers at once.
        void SamuraiClicksHome(Body body)
        {
            SamuraiClicks++;
            _samuraiClickAt = Time.time;
            var hip = body.Position + body.Hip;
            AddFlash(hip, 0.55f, Color.white, FlashKind.Impact);
            Shockwave(hip, 1.3f, new Color(1f, 0.86f, 0.93f, 0.7f));
            Hear(Sound.SamuraiClick, hip, 1);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, 0.06f);
        }

        // Where one of her beats lands.
        bool SamuraiBeatLanded(HazardState hazard, BossBeat beat)
        {
            var at = At3(hazard.Position);
            bool once = KyleOnce(_samuraiStruck, hazard.Cause * 256 + hazard.Beat, 0.15f);
            // Moonlight for the attacks named after it; the rest is steel, and what is let go blossom. Never red, which is
            // the marks' on the floor.
            string attack = BlowOf(hazard).Attack;
            bool moon = attack == "getsuei";
            var blade = moon ? FxRamp.Cold : FxRamp.Steel;
            bool bent = hazard.Shape == HazardShape.Arc;
            float around = (hazard.Size + hazard.Width) / 2;
            void Jolt(float stop, float shake)
            {
                if (!once || !Settings.ScreenShake) return;
                shake *= Press(SoftShake);
                if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
                _shake = Mathf.Max(_shake, shake);
            }
            // An ordinary attack only presses lightly on the picture; what is loud is her finishers' own.
            float burn = Press(SoftBurn), show = Press(SoftFx);
            switch (SamuraiArt.StrokeOf(beat.Id))
            {
                case SamuraiStroke.Cut:
                {
                    BlastLanded(hazard, blade, sparks: false, chunks: false, light: false, wave: false, strength: burn);
                    var cut = bent ? Hang(hazard.Position, hazard.Direction, 0, around)
                        : Hang(hazard.Position + hazard.Direction * (hazard.Size / 2), hazard.Direction, hazard.Size / 2);
                    cut.Attack = attack;
                    CutFx(BossFx.SamuraiHang, cut, blade, 0, hazard.Id, show);
                    SamuraiCutAt(hazard, attack);
                    (SceneOf(hazard) as SamuraiInk)?.Cuts(cut);
                    (SceneOf(hazard) as SamuraiNight)?.Ripples(cut);
                    Jolt(0.03f, 0.14f);
                    if (once) Hear(Sound.SamuraiCutAir, HeartOf(cut));
                    return true;
                }
                case SamuraiStroke.Home:
                {
                    BlastLanded(hazard, FxRamp.Steel, sparks: false, chunks: false, light: false, wave: false, strength: burn);
                    var cut = HungFor(hazard);
                    cut.Attack = attack;
                    SamuraiCutAt(hazard, attack);
                    CutFx(BossFx.SamuraiOpen, cut, FxRamp.Steel, bent ? hazard.Size - hazard.Width : hazard.Width, hazard.Id, show);
                    LetGo(cut);
                    SamuraiOpened++;
                    Jolt(0.05f, 0.32f);
                    if (once) Hear(Sound.SamuraiOpen, HeartOf(cut));
                    return true;
                }
                case SamuraiStroke.Open:
                    OugiOpens(hazard, beat);
                    return true;
                case SamuraiStroke.Bloom:
                    (SceneOf(hazard) as SamuraiInk)?.Falls(hazard, beat, once);
                    return true;
                case SamuraiStroke.Sweep:
                    BlastLanded(hazard, blade, sparks: false, chunks: false, wave: false, strength: burn);
                    // The edge of light runs the length of it.
                    SamuraiCutAt(hazard, attack);
                    if (bent) CutArc(at, At3(hazard.Direction), around, World.ArcSpan, 1.2f, attack);
                    else if (hazard.Shape == HazardShape.Cone) CutArc(at, At3(hazard.Direction), hazard.Size * 0.8f, hazard.Width, 1.2f, attack);
                    else if (hazard.Shape == HazardShape.Line) AddBossFx(BossFx.SamuraiHang, At3(hazard.Position + hazard.Direction * (hazard.Size / 2)), new BossContext { Ramp = blade, Glow = FxRamp.Blossom, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Count = SamuraiBladeOf(attack), Seed = hazard.Id & 0xFFFF }, alpha: show);
                    Jolt(0.04f, 0.22f);
                    if (once) Hear(Sound.SamuraiCutAir, at);
                    return true;
                case SamuraiStroke.Round:
                    BlastLanded(hazard, blade, sparks: false, wave: attack != "kaiten", strength: burn);
                    if (attack == "kaiten") SamuraiWhirls(at, hazard);
                    else CutArc(at, Vector3.right, hazard.Shape == HazardShape.Ring ? Mathf.Max(hazard.Width + 0.8f, hazard.Size * 0.45f) : hazard.Size * 0.8f, 330, 1.1f, attack);
                    Jolt(0.06f, 0.3f);
                    if (once) Hear(Sound.SamuraiCutAir, at);
                    return true;
                case SamuraiStroke.Gust:
                {
                    // Blossom on the wind, over all of what it is blown across.
                    BlastLanded(hazard, FxRamp.Blossom, sparks: false, chunks: false, light: false, wave: false, strength: burn);
                    bool line = hazard.Shape == HazardShape.Line;
                    var wind = beat.Id.EndsWith("b", System.StringComparison.Ordinal) ? _samuraiWind * -1 : _samuraiWind;
                    AddBossFx(BossFx.SamuraiGust, line ? At3(hazard.Position + hazard.Direction * (hazard.Size / 2)) : at, new BossContext
                    {
                        Ramp = FxRamp.Blossom, Glow = FxRamp.Blossom, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Inner = wind.Angle * Mathf.Rad2Deg,
                        Size = (line ? hazard.Size : hazard.Size * 2) * Ppu, Width = (line ? hazard.Width : hazard.Size * 2) * Ppu, Count = SamuraiBladeOf(attack), Seed = hazard.Id & 0xFFFF,
                    }, alpha: show);
                    Jolt(0.02f, 0.12f);
                    if (once) Hear(Sound.SamuraiCutAir, at, 0.7f);
                    return true;
                }
                default:
                    // Blossom gathered at someone's feet, bursting.
                    BlastLanded(hazard, FxRamp.Blossom, sparks: false, chunks: false, wave: attack != "sakura" && attack != "sanren", strength: burn);
                    if (bent) at += At3(hazard.Direction) * around;
                    SamuraiBlooms(at, hazard, attack);
                    if (once) Hear(Sound.Hit, at, 0.7f);
                    return true;
            }
        }

        // Out of a dash: its line hangs there like any other, right across the arena (World.ShrineSamurai DashReach).
        void HangDash(Body body, Vector3 to)
        {
            var way = to - body.DashFrom;
            if (way.magnitude < 0.05f) return;
            var along = new Vec2(way.x, way.y).Normalized;
            var middle = (body.DashFrom + to) / 2;
            var cut = Hang(new Vec2(middle.x, middle.y), along, 13);
            (cut.Attack, cut.Solid) = (body.BossAttack?.Id ?? "", way.magnitude / 2);
            if (cut.Attack == "sanren") SamuraiDrawsOne(body, way.normalized);
            CutFx(BossFx.SamuraiHang, cut, FxRamp.Steel, 0, Time.frameCount, Press(SoftFx));
            Hear(Sound.SamuraiCutAir, middle);
        }

        static Vector3 HeartOf(HungCut cut) => cut.Place(0.5f).At;

        // What goes along the whole of a line: about the middle of a straight one, about a crescent's circle (Inner).
        void CutFx(BossFx fx, HungCut cut, FxRamp ramp, float wide, int seed, float alpha = 1) =>
            AddBossFx(fx, cut.Radius > 0 ? At3(cut.Middle) : HeartOf(cut), new BossContext
            {
                Ramp = ramp, Glow = FxRamp.Blossom, Dir = cut.Way.Angle * Mathf.Rad2Deg, Size = (cut.Solid > 0 ? Mathf.Min(cut.Length, cut.Solid * 2) : cut.Length) * Ppu, Count = SamuraiBladeOf(cut.Attack), Width = wide * Ppu, Inner = cut.Radius * Ppu, Seed = seed & 0xFFFF,
            }, alpha: alpha);

        HungCut Hang(Vec2 middle, Vec2 way, float half, float radius = 0)
        {
            while (_hung.Count >= World.MostCuts) LetGo(_hung[0]);
            var cut = new HungCut { Since = Time.time, Radius = radius };
            int pieces = radius > 0 ? Mathf.Clamp(Mathf.CeilToInt(cut.Length / 0.45f), 8, 40) : HungPieces;
            SpriteRenderer Piece(int order)
            {
                var piece = Renderer(_root.transform, "Hung cut", Shapes.Square, Color.clear);
                piece.sortingOrder = order;
                return piece;
            }
            cut.Glow = Enumerable.Range(0, pieces).Select(_ => Piece(HungOrder)).ToArray();
            cut.Core = Enumerable.Range(0, pieces).Select(_ => Piece(HungOrder + 1)).ToArray();
            cut.Gleam = Piece(HungOrder + 2);
            if (radius > 0) Bend(cut, middle, way, radius);
            else Stretch(cut, middle, way, half);
            _hung.Add(cut);
            return cut;
        }

        // Along its way from the middle to both ends, only as far as the arena's floor goes.
        void Stretch(HungCut cut, Vec2 middle, Vec2 way, float half)
        {
            var ground = _client.GroundAt(middle);
            float Reach(float sign)
            {
                float far = 0;
                while (far < half && (ground == null || ground.Holds(middle + way * (sign * (far + 0.5f)), 0.3f))) far += 0.5f;
                return Mathf.Max(0.5f, far);
            }
            (cut.Middle, cut.Way, cut.Back, cut.Ahead) = (middle, way, Reach(-1), Reach(1));
            (cut.Half, cut.Laid) = (half, Time.time);
            // Told where it opens: that is all of it, however far she ran.
            if (cut.Opens > 0) cut.Solid = 0;
            Lay(cut);
        }

        // Round its circle; what lies off the arena's floor is not shown.
        void Bend(HungCut cut, Vec2 middle, Vec2 way, float radius)
        {
            (cut.Middle, cut.Way, cut.Radius) = (middle, way, radius);
            Lay(cut);
            var ground = _client.GroundAt(middle + way * radius);
            for (int i = 0; i < cut.Core.Length; i++)
            {
                var at = cut.Core[i].transform.localPosition;
                cut.Core[i].enabled = cut.Glow[i].enabled = ground == null || ground.Holds(new Vec2(at.x, at.y), 0.3f);
            }
        }

        static void Lay(HungCut cut)
        {
            for (int i = 0; i < cut.Core.Length; i++)
            {
                var (at, degrees) = cut.Place((i + 0.5f) / cut.Core.Length);
                foreach (var part in new[] { cut.Glow[i], cut.Core[i] })
                {
                    part.transform.localPosition = at;
                    part.transform.localRotation = Quaternion.Euler(0, 0, degrees);
                }
            }
        }

        // The line a sheathing's mark is for; one not seen drawn (come late into the room) is hung there now.
        HungCut HungFor(HazardState hazard)
        {
            if (hazard.Shape == HazardShape.Arc)
            {
                float radius = (hazard.Size + hazard.Width) / 2;
                return _hung.FirstOrDefault(c => c.Radius > 0 && Mathf.Abs(c.Radius - radius) < 0.2f && Vec2.Distance(c.Middle, hazard.Position) < 0.2f && Vec2.Dot(c.Way, hazard.Direction) > 0.99f)
                    ?? Hang(hazard.Position, hazard.Direction, 0, radius);
            }
            var middle = hazard.Position + hazard.Direction * (hazard.Size / 2);
            HungCut best = null;
            float nearest = 1.6f;
            foreach (var cut in _hung)
            {
                if (cut.Radius > 0 || Mathf.Abs(Vec2.Dot(cut.Way, hazard.Direction)) < 0.97f) continue;
                var to = cut.Middle - middle;
                float off = Mathf.Abs(to.X * hazard.Direction.Y - to.Y * hazard.Direction.X);
                if (off >= nearest) continue;
                (best, nearest) = (cut, off);
            }
            if (best == null) return Hang(middle, hazard.Direction, hazard.Size / 2);
            // A dash's line was drawn from what was seen of it: laid now exactly where it opens.
            if (best.Opens <= 0) Stretch(best, middle, hazard.Direction, hazard.Size / 2);
            return best;
        }

        void LetGo(HungCut cut)
        {
            foreach (var part in cut.Glow.Concat(cut.Core).Append(cut.Gleam)) if (part != null) Object.Destroy(part.gameObject);
            _hung.Remove(cut);
        }

        // The lines in the order they were drawn: each white as the blade goes through, dying down from its middle and then
        // wiped from both ends (HungShows) to a thread that no longer cuts the picture in two; one about to open comes up
        // white over the whole of it again and shakes. The wind carries them until they are told to open. Gone when she is.
        void DrawHungCuts()
        {
            float now = Time.time, px = 1f / Sprites.PixelsPerUnit;
            bool still = SamuraiStilled, inked = SceneNow is SamuraiInk;
            for (int i = _hung.Count - 1; i >= 0; i--)
            {
                var cut = _hung[i];
                float age = now - cut.Since;
                // In her finishers nothing blows and nothing is forgotten: it hangs where it was cut.
                if (still && (cut.Opens <= 0 || now < cut.Opens + 0.3f)) continue;
                bool opening = cut.Opens > 0 && now < cut.Opens + 0.3f;
                if (!opening && (cut.Opens > 0 || age > World.CutSeconds + 0.5f || now - _samuraiThere > 0.6f))
                {
                    LetGo(cut);
                    continue;
                }
                if (cut.Opens > 0) continue;
                cut.Middle += _samuraiWind * Time.deltaTime;
                // How far of it lies in the arena changes as it goes; asked now and then only.
                if (now - cut.Laid < 0.2f) Lay(cut);
                else if (cut.Radius > 0)
                {
                    cut.Laid = now;
                    Bend(cut, cut.Middle, cut.Way, cut.Radius);
                }
                else Stretch(cut, cut.Middle, cut.Way, cut.Half);
                if (Feel.Bits && UnityEngine.Random.value < 2.5f * Time.deltaTime) Petals(cut.Place(UnityEngine.Random.value).At, At3(_samuraiWind), 1, 2.2f, 1.1f, 0.1f);
            }
            float shiver = Mathf.Clamp01(1 - (now - _samuraiClickAt) / 0.18f);
            for (int i = 0; i < _hung.Count; i++)
            {
                var cut = _hung[i];
                float length = cut.Length / cut.Core.Length, late = still ? 0 : Mathf.Min(1, i / 4f);
                float near = cut.Opens > 0 ? Mathf.Clamp01(1 - (cut.Opens - now) / 0.35f) : 0;
                float bright = Mathf.Max(Mathf.Max(1 - 0.55f * late, near), shiver);
                int thick = near > 0.5f ? 3 : i == 0 || still || shiver > 0.5f ? 2 : 1;
                var white = Color.Lerp(new Color(1f, 0.62f, 0.78f), Color.white, Mathf.Max(1 - late, Mathf.Max(near, shiver)));
                white.a = 0.35f + 0.6f * bright;
                var pink = new Color(1f, 0.45f, 0.68f, 0.16f + 0.24f * bright);
                if (inked) (white, pink) = SamuraiInk.Ink(bright);
                var quiver = near + shiver > 0 ? new Vector3(-cut.Way.Y, cut.Way.X, 0) * (Mathf.Sign(Mathf.Sin(now * 90 + i)) * px * Mathf.Max(near, shiver)) : Vector3.zero;
                for (int k = 0; k < cut.Core.Length; k++)
                {
                    float u = (k + 0.5f) / cut.Core.Length;
                    var (shows, wide) = HungShows(cut, k, u, i, Mathf.Max(near, 0.6f * shiver), now);
                    var at = cut.Place(u).At;
                    // Over one's own feet it is a thread and no glow about it.
                    float over = OverMyFeet(at, 1.1f);
                    var (core, glow) = (white, pink);
                    core.a *= shows * Mathf.Lerp(1, 0.4f, over);
                    glow.a *= shows * wide * (1 - over);
                    cut.Core[k].color = core;
                    // A pixel over, so that a crescent's pieces meet.
                    cut.Core[k].transform.localScale = new Vector3(length + (cut.Radius > 0 ? px : 0), (wide * (1 - over) > 0.5f ? thick : 1) * px, 1);
                    cut.Core[k].transform.localPosition = at + quiver;
                    cut.Glow[k].color = glow;
                    cut.Glow[k].transform.localScale = new Vector3(length, (thick + 2 + Mathf.RoundToInt(4 * near)) * px, 1);
                }
                // Only the next to open has the gleam.
                cut.Gleam.enabled = i == 0 && !inked && now - cut.Since > 0.8f;
                if (i != 0) continue;
                float run = Mathf.Repeat(now * 0.8f, 1), shine = 1 - Mathf.Abs(2 * run - 1);
                cut.Gleam.color = new Color(1, 1, 1, 0.6f * Mathf.Min(1, 3 * shine));
                float edge = 0.6f / Mathf.Max(1.3f, cut.Length);
                var (gleam, turn) = cut.Place(edge + (1 - 2 * edge) * run);
                cut.Gleam.transform.localPosition = gleam;
                cut.Gleam.transform.localRotation = Quaternion.Euler(0, 0, turn);
                cut.Gleam.transform.localScale = new Vector3(0.9f, 2 * px, 1);
            }
        }
    }
}
