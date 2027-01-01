using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- An artillerist's battery from the snapshot (World.Shown.cs, World.Artillery.cs, Docs/ClassW3): the turrets as
    // pictures standing where the host says (TurretArt), unfolding as they first appear, turning to what they aim at, kicked
    // back by their own shots, thrown to a new place and folded up when their time is over; the shells they lob, the
    // ammunition crate, the bunkers round them, the ground of a fire mission and the one they all aim at. ----
    sealed partial class WorldView
    {
        const float SameGun = 0.25f, GunFoldSeconds = 0.4f, GunFlySeconds = 0.45f, GunTiredSeconds = 2f, GunLostSeconds = 0.6f;
        // How long the barrel is seen thrown right back, and until it is home again.
        const float RecoilSeconds = 0.06f, RecoilBack = 0.2f;
        const int MostWired = 8;
        // How long a barrel takes over each step of its turning, and how long it holds still to fire.
        const float GunTurnSeconds = 0.03f, GunHoldSeconds = 0.1f;
        // How close to where a detonation goes off the turret stood that went up in it.
        const float GunUnder = 0.45f;

        readonly List<Gun> _guns = new List<Gun>(), _folding = new List<Gun>();
        // Where turrets stood that are gone since a moment: the wires of a detonation still run to them.
        readonly List<(Vector3 At, int Owner, float Until, int Kind, int Turn)> _lostGuns = new List<(Vector3, int, float, int, int)>();
        // Where bunkers stand, as of the last picture and of this one: two that overlap do not both raise a wall there.
        readonly List<Vector3> _bunkers = new List<Vector3>();
        // The ground of the last fire mission laid: its shells say on its line which side they come down on.
        (Vector3 At, float Radius, float Until) _missionAt;
        // How the shells just seen in the air will burst (their gun's look), by where they come down.
        readonly List<(Vec2 At, int Look, float Until)> _shellLooks = new List<(Vec2, int, float)>();
        float _gunUpHeard = -1;
        // Until when a blow of one's own is taken for the hand's (a strike, an order just given), not for a turret's.
        float _handUntil;

        sealed class Gun
        {
            public int Kind, Owner, Look, Turn;
            public Vector3 At, FlyFrom;
            public float Since, FiredAt = -9, FlyAt = -9, FoldAt, NextTurn, NextFx;
            public bool Seen, Fed, Came;
        }

        // For the playtests: what stands now, and what has been seen to happen since the start.
        public int TurretsShown { get; private set; }
        public int CratesShown { get; private set; }
        public int BunkersShown { get; private set; }
        public int MissionsShown { get; private set; }
        public int FocusedShown { get; private set; }
        public int TurretShotsShown { get; private set; }
        public int ShellsShown { get; private set; }

        void ArtilleryBegin()
        {
            foreach (var gun in _guns) gun.Seen = false;
            if (_guns.Count > 0 && Find(_client.PlayerId) is { StrikeTime: > 0 }) _handUntil = Time.time + 0.4f;
            // (All of them before the first is drawn: two that go up together already share their walls.)
            _bunkers.Clear();
            foreach (var mark in _client.Shown())
                if (mark.Kind == ShownKind.Bunker) _bunkers.Add(new Vector3(mark.At.X, mark.At.Y, 0));
            TurretsShown = CratesShown = BunkersShown = MissionsShown = FocusedShown = 0;
            ArtilleryHand(_self);
            foreach (var body in _others.Values) ArtilleryHand(body);
        }

        // Where an artillerist stood and how far they had walked in the last picture.
        sealed class ArtyTread
        {
            public Vector3 At;
            public float Walked;
        }

        readonly Dictionary<Body, ArtyTread> _treads = new Dictionary<Body, ArtyTread>();

        // What an artillerist does between skills in a way of their own (HeroArt.Skills.Artillery): a gun fired from the hip,
        // a roll hugging the wrench even in the middle of a fight, and the dust under a heavy tread.
        // Only the picture: nothing here waits for it or is held up by it.
        void ArtilleryHand(Body body)
        {
            if (body.Kind != BodyKind.Player || body.ClassId != "artillery") return;
            var style = body.Gear.Style;
            if (!_treads.TryGetValue(body, out var was))
            {
                if (_treads.Count > 16) _treads.Clear();
                _treads[body] = was = new ArtyTread { At = body.Position, Walked = body.Walked };
            }
            var moved = body.Position - was.At;
            float walked = was.Walked;
            was.At = body.Position;
            was.Walked = body.Walked;
            bool busy = body.Motion != Motion.None && body.MotionTime > 0;
            if (body.DownTime >= 0 || HeroArt.OwnMove("artillery", HeroArt.OwnRoll, style) == HeroMove.Stand) return;

            var feet = body.Position - new Vector3(0, body.Feet, 0);
            bool mine = body == _self;
            if (busy && body.Motion == Motion.Roll)
            {
                body.AtEase = true;
                float into = body.MotionLength - body.MotionTime;
                // Down on the shoulder, and out of it on the toes.
                if (Feel.SkillFx && into >= RollDown && into - Time.deltaTime < RollDown)
                    AddFx(FxProgram.Later, "gunnery", feet, new FxContext { Main = FxRamp.Powder, Dir = Mathf.Atan2(body.RollWay.Y, body.RollWay.X), Mark = SkillFx.ArtyTumble }, mine);
                if (Feel.SkillFx && into >= RollOut && into - Time.deltaTime < RollOut)
                    AddFx(FxProgram.Later, "gunnery", feet, new FxContext { Main = FxRamp.Powder, Dir = Mathf.Atan2(body.RollWay.Y, body.RollWay.X), Mark = SkillFx.ArtyToes }, mine);
                return;
            }
            var fire = HeroArt.OwnMove("artillery", HeroArt.OwnLoose, style);
            if (fire != HeroMove.Stand)
            {
                float into = body.StrikeLength - body.StrikeTime;
                bool going = busy && body.Motion == Motion.Own && body.OwnMove == fire, last = style == HeroStyle.Cannon && body.Combo == World.ComboSteps - 1;
                // The third shell of a cannon is knelt behind, as everyone does; the next round begins over the last one's lowering.
                if (going && body.StrikeTime > 0 && (last || into + 0.05f < body.MotionLength - body.MotionTime)) { body.Motion = Motion.None; busy = going = false; }
                if (!busy && !last && body.StrikeTime > 0 && into < KickSeconds)
                {
                    body.Motion = Motion.Own;
                    body.OwnMove = fire;
                    body.MotionLength = HeroArt.SecondsOf(fire, style);
                    body.MotionTime = body.MotionLength - into;
                    return;
                }
                // The rounds just gone are put back as soon as the last one's kick is over, as with any gun.
                if (going && body.ReloadTime > 0 && body.MotionLength - body.MotionTime > KickSeconds) body.Motion = Motion.None;
            }
            if (busy) return;

            // A puff behind the foot that lands: a quarter and three quarters into the walk (HeroArt.ArtWalk).
            float stride = HeroArt.WalkFrames * 0.0625f;
            if (!Feel.SkillFx || moved.sqrMagnitude < 1e-6f || moved.sqrMagnitude > 1) return;
            int step = Mathf.FloorToInt(body.Walked / stride * 2 + 0.5f);
            if (body.Walked <= walked || step == Mathf.FloorToInt(walked / stride * 2 + 0.5f)) return;
            AddFx(FxProgram.Later, "gunnery", feet, new FxContext { Main = FxRamp.Powder, Dir = Mathf.Atan2(moved.y, moved.x), Mark = (step & 1) == 0 ? SkillFx.ArtyTreadRight : SkillFx.ArtyTreadLeft }, mine);
        }

        const float RollDown = 0.06f, RollOut = 0.24f;

        // Before HuntEnd: folded guns still take a view of their own.
        void ArtilleryEnd()
        {
            float now = Time.time;
            for (int i = _guns.Count - 1; i >= 0; i--)
            {
                if (_guns[i].Seen) continue;
                _lostGuns.Add((_guns[i].At, _guns[i].Owner, now + GunLostSeconds, _guns[i].Kind, _guns[i].Turn));
                _guns.RemoveAt(i);
            }
            _lostGuns.RemoveAll(g => now > g.Until);
            _shellLooks.RemoveAll(s => now > s.Until);
            for (int i = _folding.Count - 1; i >= 0; i--)
            {
                var gun = _folding[i];
                float u = (now - gun.FoldAt) / GunFoldSeconds;
                if (u >= 1)
                {
                    _folding.RemoveAt(i);
                    continue;
                }
                DrawGun(gun, gun.At, 0, Mathf.Max(0, 3 - (int)(u * 4)), 0, 0, false, 1 - Mathf.Clamp01((u - 0.7f) / 0.3f));
            }
        }

        // The turret that dealt a player's blow, or null when it was their own hand. The guns fire on by themselves, several
        // times a second: were each of their blows to stop the picture as one's own does, the whole fight would crawl.
        Gun GunBehind(int source, Body hitter, Body target)
        {
            if (_guns.Count == 0 || hitter == null || hitter.Kind != BodyKind.Player || hitter.StrikeTime > 0) return null;
            if (source == _client.PlayerId && Time.time < _handUntil) return null;
            Gun best = null;
            foreach (var gun in _guns)
                if (gun.Owner == source && (best == null || (gun.At - target.Position).sqrMagnitude < (best.At - target.Position).sqrMagnitude)) best = gun;
            return best;
        }

        // One of these marks; false for any other kind.
        bool ArtilleryShown(ShownState mark, Vector3 at, bool mine)
        {
            var to = new Vector3(mark.To.X, mark.To.Y, 0);
            float left = mark.Left / (float)World.TicksPerSecond;
            switch (mark.Kind)
            {
                case ShownKind.TurretMove:
                    if (_shownStarted.Add(mark.Serial)) GunThrown(mark.Value & 7, at, to, mark.Subject, mine);
                    return true;
                case ShownKind.TurretGone:
                    if (_shownStarted.Add(mark.Serial)) GunFolded(mark.Value & 7, at, mark.Subject, mine);
                    return true;
                case ShownKind.TurretShot:
                    if (_shownStarted.Add(mark.Serial)) GunFired(mark, at, to, mine);
                    return true;
                case ShownKind.Shell:
                    if (_shownStarted.Add(mark.Serial)) ShellUp(mark, at, to, left, mine);
                    return true;
                case ShownKind.Turret:
                    TurretsShown++;
                    Turret(mark, at, to, left, mine);
                    return true;
                case ShownKind.AmmoCrate:
                {
                    CratesShown++;
                    bool blast = mark.Value == 1, first = ThingOf(mark) == null, last = left < 1;
                    float since = Since(mark, 0);
                    if (first && Fresh(mark))
                    {
                        Laying("ammo_crate", at, mark, mark.Value, 0, mine);
                        Hear(Sound.Thump, at, 0.8f);
                    }
                    int open = blast ? 3 : Mathf.Min(3, (int)(left * 10));
                    if (since < 0.5f) open = Mathf.Clamp((int)((since - 0.18f) * 12), 0, 3);
                    int beat = (int)(Time.time * (blast && last ? 14 : 6)) & 3;
                    // It jumps about on its lit fuse in its last second.
                    var spot = at + (blast && last ? new Vector3((mark.Left & 1) == 0 ? 0.06f : 0, 0, 0) : Vector3.zero);
                    var view = SetView();
                    view.sprite = Sprites.Get($"turret/crate/{blast}/{open}/{beat}", () => TurretArt.Crate(blast, open, beat),
                        new Vector2(TurretArt.CrateX / (float)TurretArt.CrateW, 1 - TurretArt.CrateY / (float)TurretArt.CrateH));
                    float fall = 1 - Mathf.Clamp01(since / SetSeconds);
                    view.transform.localPosition = spot + new Vector3(0, 2 * SetHeight * fall * fall, 0);
                    view.transform.localEulerAngles = Vector3.zero;
                    view.color = new Color(1, 1, 1, blast ? 1 : Mathf.Clamp01(left / 0.25f));
                    view.sortingOrder = FootOrder(spot.y);
                    if (Beat(mark, SkillFx.MarkSeconds)) Lasting(SkillFx.MarkCrate, at, mark, left, mine, 2.5f, GunsOf(mark.Subject, at, mark.Radius));
                    return true;
                }
                case ShownKind.Bunker:
                {
                    BunkersShown++;
                    bool first = ThingOf(mark) == null;
                    Since(mark, 0);
                    if (first && Fresh(mark))
                    {
                        Laying("bunker_field", at, mark, mark.Value, 0, mine, OtherBunkers(at, mark.Radius));
                        ThingOf(mark).NextFx = Time.time + 1.05f;
                    }
                    if (Beat(mark, SkillFx.MarkSeconds)) Lasting(SkillFx.MarkBunker, at, mark, left, mine, mark.Value == 0 ? 0 : 2.5f, OtherBunkers(at, mark.Radius));
                    return true;
                }
                case ShownKind.FireMission:
                {
                    MissionsShown++;
                    bool first = ThingOf(mark) == null;
                    Since(mark, 0);
                    if (!first) return true;
                    _missionAt = (at, mark.Radius, Time.time + left + 0.5f);
                    if (Fresh(mark)) Laying("fire_mission", at, mark, mark.Value, 0, mine);
                    // One effect for all of it: how long is left is known.
                    if (Feel.SkillFx) Lasting(SkillFx.MarkMission, at, mark, left, mine, mark.Radius);
                    return true;
                }
                case ShownKind.Focused:
                {
                    var body = Find(mark.Subject);
                    if (body?.Root == null) return true;
                    FocusedShown++;
                    string key = "focus" + mark.Subject;
                    bool first = !_shownNext.ContainsKey(key);
                    if (!Due(key, SkillFx.MarkSeconds) || !Feel.SkillFx) return true;
                    var feet = body.Position - new Vector3(0, body.Feet, 0);
                    var context = new FxContext
                    {
                        Main = FxRamp.Brass, Radius = body.Diameter / 2 * Sprites.PixelsPerUnit, MarkY = (body.Feet + body.Top) * Sprites.PixelsPerUnit + 2, Mark = mark.Value,
                    };
                    var by = ByNearest(body.Position);
                    // At the word the line of every gun of one's own runs in to it.
                    if (first && by == FxBy.Mine) context.Points = GunsOf(_client.PlayerId, feet);
                    // (A spotter's shell already burst there with its own star.)
                    var named = first && mark.Value != 1 ? AddFx(FxProgram.Later, "focus_fire", feet, new FxContext { Main = FxRamp.Brass, Radius = context.Radius, Mark = mark.Value / 2 }, false, body, 4) : null;
                    if (named != null) named.By = by;
                    var fx = AddFx(FxProgram.Cast, SkillFx.MarkFocused, feet, context, false, body);
                    if (fx == null) return true;
                    fx.Floor = StandingFloor;
                    fx.By = by;
                    return true;
                }
            }
            return false;
        }

        // When a stretch of a bunker was last seen struck, and which way it lay: one blow lights it once.
        float _bunkerStruckAt = -1, _bunkerStruckWay;

        // A blow on someone standing in a bunker, which took some of it: the plates on the side it came from light up.
        void BunkerStruck(Body struck, Body by)
        {
            if (struck.Kind != BodyKind.Player || by == null || by == struck || !Feel.SkillFx) return;
            foreach (var mark in _client.Shown())
            {
                if (mark.Kind != ShownKind.Bunker) continue;
                var at = new Vector3(mark.At.X, mark.At.Y, 0);
                if ((struck.Position - at).magnitude > mark.Radius + World.PlayerRadius) continue;
                float way = Mathf.Atan2(by.Position.y - at.y, by.Position.x - at.x);
                if (Time.time - _bunkerStruckAt < 0.12f && Mathf.Abs(Mathf.DeltaAngle(way * Mathf.Rad2Deg, _bunkerStruckWay * Mathf.Rad2Deg)) < 30) return;
                _bunkerStruckAt = Time.time;
                _bunkerStruckWay = way;
                AddFx(FxProgram.Cast, SkillFx.MarkBunkerStruck, at, new FxContext
                {
                    Main = FxRamp.Brass, Radius = mark.Radius * Sprites.PixelsPerUnit, Dir = way, Mark = mark.Value, Points = OtherBunkers(at, mark.Radius),
                }, struck == _self);
                return;
            }
        }

        // Just put down, not walked up to.
        static bool Fresh(ShownState mark) => mark.Span <= 0 || mark.Span - mark.Left < World.TicksPerSecond;

        // The later part of a skill, where it was laid.
        void Laying(string skill, Vector3 at, ShownState mark, int look, float dir, bool mine, float[] points = null)
        {
            if (!Feel.SkillFx) return;
            AddFx(FxProgram.Later, skill, at, new FxContext
            {
                Main = FxRamp.Brass, Radius = mark.Radius * Sprites.PixelsPerUnit, Dir = dir, Mark = look, Span = mark.Left / (float)World.TicksPerSecond, Points = points,
            }, mine, light: Mathf.Max(3, mark.Radius + 1.5f));
        }

        void Lasting(string mark, Vector3 at, ShownState state, float left, bool mine, float light, float[] points = null)
        {
            var fx = AddFx(FxProgram.Cast, mark, at, new FxContext { Main = FxRamp.Brass, Radius = state.Radius * Sprites.PixelsPerUnit, Mark = state.Value, Span = left, Points = points }, mine, light: light);
            if (fx != null) fx.Floor = StandingFloor;
        }

        // ---- the turrets ----

        Gun GunAt(int kind, Vector3 at, float within = SameGun)
        {
            Gun best = null;
            foreach (var gun in _guns)
            {
                float away = Vector3.Distance(gun.At, at);
                if (gun.Kind != kind || gun.Seen || away > within) continue;
                best = gun;
                within = away;
            }
            return best;
        }

        static int LookOf(int value) =>
            (value & 64) != 0 ? (value & 128) != 0 ? TurretArt.Long : TurretArt.Twin : (value & 128) != 0 ? TurretArt.Charged : TurretArt.Plain;

        static string GunSkill(int kind) =>
            kind == TurretArt.Mortar ? "mortar_turret" : kind == TurretArt.Scatter ? "scatter_turret" : kind == TurretArt.Siege ? "siege_cannon" : kind == TurretArt.Small ? "battery" : "gun_turret";

        void Turret(ShownState mark, Vector3 at, Vector3 to, float left, bool mine)
        {
            float now = Time.time;
            int kind = Mathf.Min(mark.Value & 7, TurretArt.Small), toward = TurretArt.TurnOf(to.x - at.x, to.y - at.y);
            var gun = GunAt(kind, at);
            bool fresh = Fresh(mark);
            if (gun == null)
            {
                gun = new Gun { Kind = kind, Since = fresh ? now : now - 10, Turn = toward, NextFx = now + 0.8f + Mathf.Repeat(at.x * 0.37f + at.y * 0.61f, 1) };
                _guns.Add(gun);
                if (fresh)
                {
                    Laying(GunSkill(kind), at, mark, LookOf(mark.Value), Mathf.Atan2(to.y - at.y, to.x - at.x), mine);
                    // (A battery's four go up together: one sound.)
                    if (now > _gunUpHeard + 0.1f) Hear(Sound.TurretUp, at, kind == TurretArt.Siege ? 1 : 0.6f);
                    _gunUpHeard = now;
                    if (kind == TurretArt.Siege) ShakeNear(at, mine, 0.2f);
                }
            }
            gun.Seen = true;
            gun.At = at;
            gun.Owner = mark.Subject;
            gun.Look = LookOf(mark.Value);
            gun.Fed = (mark.Value & 8) != 0;
            // The barrel comes round step by step, the shorter way, and holds still while it fires.
            if (gun.Turn != toward && now >= gun.NextTurn && now - gun.FiredAt > GunHoldSeconds)
            {
                int way = (toward - gun.Turn + TurretArt.Turns) % TurretArt.Turns;
                gun.Turn = (gun.Turn + (way <= TurretArt.Turns / 2 ? 1 : TurretArt.Turns - 1)) % TurretArt.Turns;
                gun.NextTurn = now + GunTurnSeconds;
                gun.Came = true;
            }
            // The great one has come round and stopped: for a moment it shows what it looks along.
            else if (gun.Turn == toward && gun.Came)
            {
                gun.Came = false;
                if (kind == TurretArt.Siege && Feel.SkillFx)
                {
                    var (mx, my) = TurretArt.Muzzle(kind, gun.Turn, gun.Look);
                    var along = TurretWay(gun.Turn);
                    AddFx(FxProgram.Cast, SkillFx.MarkSight, at, new FxContext { Main = FxRamp.Brass, Dir = Mathf.Atan2(along.y, along.x), MarkX = mx, MarkY = my }, mine);
                }
            }

            float flown = (now - gun.FlyAt) / GunFlySeconds, height = 0;
            var spot = at;
            int open;
            if (flown < 1)
            {
                spot = Vector3.Lerp(gun.FlyFrom, at, flown);
                height = 4 * flown * (1 - flown) * (0.9f + 0.18f * Vector3.Distance(gun.FlyFrom, at));
                // (Its legs are drawn in on the way, never so far that it is no longer known for the gun it is.)
                open = flown < 0.15f || flown > 0.85f ? 2 : 1;
                for (int i = 2; i >= 1 && Feel.SkillFx; i--)
                {
                    float was = flown - 0.09f * i;
                    if (was > 0) DrawGun(gun, Vector3.Lerp(gun.FlyFrom, at, was), 4 * was * (1 - was) * (0.9f + 0.18f * Vector3.Distance(gun.FlyFrom, at)), open, 0, 0, false, 0.34f - 0.12f * i, true);
                }
            }
            else
            {
                float since = now - Mathf.Max(gun.Since, gun.FlyAt > 0 ? gun.FlyAt + GunFlySeconds - 0.12f : gun.Since);
                float unfolding = kind == TurretArt.Siege ? 0.8f : kind == TurretArt.Small ? 0.26f : 0.36f;
                open = Mathf.Clamp((int)((since - 0.08f) / unfolding * 3.99f), 0, 3);
                if (now - gun.Since < SetSeconds)
                {
                    float fall = 1 - (now - gun.Since) / SetSeconds;
                    height = (kind == TurretArt.Siege ? 2.2f : 1) * fall * fall;
                }
            }
            bool tired = left < GunTiredSeconds;
            // Giving out: it shudders.
            if (tired && Mathf.Repeat(now * 3 + at.x, 1) < 0.5f) spot.x += ((int)(now * 30) & 1) == 0 ? 1f / Sprites.PixelsPerUnit : 0;
            float fired = now - gun.FiredAt;
            int recoil = fired < RecoilSeconds ? 1 : fired < RecoilBack ? 2 : 0;
            bool supplied = (mark.Value & 16) != 0;
            DrawGun(gun, spot, height, open, open < 3 ? 0 : recoil, gun.Fed ? 1 + ((int)(now * 7) & 1) : 0, supplied && Mathf.Repeat(now * 1.6f, 1) < 0.65f, kind == TurretArt.Siege && Hides(at) ? 0.6f : 1);

            if (now < gun.NextFx || !Feel.SkillFx || flown < 1) return;
            gun.NextFx = now + (tired || supplied ? SkillFx.MarkSeconds : 2.3f);
            var way2 = TurretWay(gun.Turn);
            var fx = AddFx(FxProgram.Cast, SkillFx.MarkTurret, at, new FxContext
            {
                Main = FxRamp.Brass, Dir = Mathf.Atan2(way2.y, way2.x),
                Mark = (gun.Fed ? SkillFx.TurretFed : 0) | (supplied ? SkillFx.TurretSupplied : 0) | (tired ? SkillFx.TurretTired : 0),
            }, mine);
            if (fx != null) fx.Floor = StandingFloor;
        }

        // Whether somebody stands behind the great gun, where its barrel and shield would hide them.
        bool Hides(Vector3 at)
        {
            bool Under(Body body) => body?.Root != null && Mathf.Abs(body.Position.x - at.x) < 2 && body.Position.y - at.y > 0.1f && body.Position.y - at.y < 3.2f;
            if (Under(_self)) return true;
            foreach (var body in _others.Values)
                if (Under(body)) return true;
            return false;
        }

        static Vector2 TurretWay(int turn)
        {
            float a = turn * 2 * Mathf.PI / TurretArt.Turns;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        void DrawGun(Gun gun, Vector3 at, float height, int open, int recoil, int fed, bool supplied, float alpha, bool trail = false)
        {
            int kind = gun.Kind, turn = gun.Turn, look = gun.Look;
            bool aloft = height > 0.02f;
            var (w, h, x, y) = TurretArt.Frame(kind);
            var foot = new Vector2(x / (float)w, 1 - y / (float)h);
            if (aloft && !trail)
            {
                var shade = SetView();
                shade.sprite = Sprites.Get("turret/shadow/" + kind, () => TurretArt.Shadow(kind), foot);
                shade.transform.localPosition = at;
                shade.transform.localEulerAngles = Vector3.zero;
                shade.color = new Color(1, 1, 1, alpha * Mathf.Clamp(1 - 0.25f * height, 0.4f, 1));
                shade.sortingOrder = CorpseOrder;
            }
            var view = SetView();
            view.sprite = Sprites.Get($"turret/{kind}/{turn}/{recoil}/{open}/{look}/{fed}/{supplied}/{aloft}", () => TurretArt.Draw(kind, turn, recoil, open, look, fed, supplied, !aloft), foot);
            view.transform.localPosition = at + new Vector3(0, height, 0);
            view.transform.localEulerAngles = Vector3.zero;
            view.color = new Color(1, 1, 1, alpha);
            view.sortingOrder = FootOrder(at.y);
        }

        // ---- what a turret does ----

        void GunFired(ShownState mark, Vector3 at, Vector3 to, bool mine)
        {
            TurretShotsShown++;
            int kind = Mathf.Min(mark.Value & 7, TurretArt.Small);
            var way = to - at;
            float dir = Mathf.Atan2(way.y, way.x);
            var gun = GunAt(kind, at);
            int turn = TurretArt.TurnOf(way.x, way.y), look = gun?.Look ?? TurretArt.Plain;
            if (gun != null)
            {
                gun.FiredAt = Time.time;
                gun.Turn = turn;
            }
            if (Feel.SkillFx)
            {
                var (x, y) = TurretArt.Muzzle(kind, turn, look);
                var flash = AddFx(FxProgram.Cast, SkillFx.MarkMuzzle, at, new FxContext
                {
                    Main = FxRamp.Powder, Dir = dir, MarkX = x, MarkY = y, Mark = kind, Span = look, Length = (mark.Value & 8) != 0 ? 1 : 0,
                }, mine, light: kind == TurretArt.Siege ? 7 : kind == TurretArt.Small ? 1.5f : 2.5f);
                // A battery's four fire on one beat: their flashes run round it one after the other (the eye can count them).
                if (flash != null && kind == TurretArt.Small) flash.Age = -0.025f * SmallBefore(gun);
            }
            // Its rounds fly in the snapshot as anyone's: this is how they are known for a turret's.
            if (kind == TurretArt.Gun || kind == TurretArt.Small)
            {
                var skill = _client.SkillNamed(GunSkill(kind));
                if (skill != null)
                    _launches.Add(new Launch { Skill = skill, From = at, Start = Time.time, Until = Time.time + 0.35f, Left = look == TurretArt.Twin ? 2 : 1, Mine = mine, Main = FxRamp.Powder, Ray = true, Dir = dir });
            }
            Hear(kind == TurretArt.Siege ? Sound.TurretSiege : kind == TurretArt.Mortar ? Sound.TurretMortar : kind == TurretArt.Scatter ? Sound.TurretScatter : Sound.TurretShot,
                at, kind == TurretArt.Siege ? 1 : kind == TurretArt.Small ? 0.3f : kind == TurretArt.Gun ? 0.42f : 0.55f);
            if (kind == TurretArt.Siege) ShakeNear(at, mine, 0.12f);
        }

        // Which of its battery's four this one is.
        int SmallBefore(Gun of)
        {
            int before = 0;
            if (of == null) return 0;
            foreach (var gun in _guns)
            {
                if (gun == of) break;
                if (gun.Kind == TurretArt.Small && gun.Owner == of.Owner) before++;
            }
            return before & 3;
        }

        void GunThrown(int kind, Vector3 from, Vector3 to, int owner, bool mine)
        {
            var gun = GunAt(kind, from);
            if (gun == null)
            {
                gun = new Gun { Kind = kind, Owner = owner, Since = Time.time - 10 };
                _guns.Add(gun);
            }
            gun.FlyFrom = from;
            gun.At = to;
            gun.FlyAt = Time.time;
            if (Feel.SkillFx)
            {
                AddFx(FxProgram.Cast, SkillFx.MarkLift, from, new FxContext
                {
                    Main = FxRamp.Dust, Dir = Mathf.Atan2(to.y - from.y, to.x - from.x), Length = Vector3.Distance(from, to) * Sprites.PixelsPerUnit,
                }, mine);
                // Down on its feet as the flight ends (an effect's age may begin below nothing).
                var landed = AddFx(FxProgram.Cast, SkillFx.MarkLift, to, new FxContext { Main = FxRamp.Dust, Mark = 1 }, mine);
                if (landed != null) landed.Age = -GunFlySeconds;
            }
            Hear(Sound.TurretUp, from, 0.35f);
        }

        void GunFolded(int kind, Vector3 at, int owner, bool mine)
        {
            var gun = GunAt(kind, at, 0.5f);
            if (gun != null) _guns.Remove(gun);
            else gun = new Gun { Kind = kind, Owner = owner };
            gun.At = at;
            gun.FoldAt = Time.time;
            _folding.Add(gun);
            if (Feel.SkillFx) AddFx(FxProgram.Cast, SkillFx.MarkFolded, at, new FxContext { Main = FxRamp.Dust }, mine);
            Hear(Sound.TurretDown, at, 0.4f);
        }

        void ShellUp(ShownState mark, Vector3 from, Vector3 to, float left, bool mine)
        {
            ShellsShown++;
            int kind = mark.Value;
            // A mortar's shell goes up from its gun, which knows how it is loaded.
            int look = TurretArt.Plain;
            float nearest = 0.8f;
            foreach (var gun in _guns)
            {
                float away = Vector3.Distance(gun.At, from);
                if (kind != 0 || gun.Kind != TurretArt.Mortar || away > nearest) continue;
                nearest = away;
                look = gun.Look;
            }
            _shellLooks.Add((mark.To, look, Time.time + left + 0.6f));
            var way = to - from;
            // (One of a fire mission's knows the ground it belongs to.)
            bool ordered = kind == 2 && Time.time < _missionAt.Until && Vector3.Distance(_missionAt.At, to) <= _missionAt.Radius + 0.5f;
            var middle = (_missionAt.At - to) * Sprites.PixelsPerUnit;
            if (Feel.SkillFx)
                AddFx(FxProgram.Cast, SkillFx.MarkShell, to, new FxContext
                {
                    Main = FxRamp.Brass, Dir = Mathf.Atan2(way.y, way.x), Length = way.magnitude * Sprites.PixelsPerUnit, Radius = mark.Radius * Sprites.PixelsPerUnit, Span = left, Mark = kind, MarkX = look,
                    MarkY = ordered ? _missionAt.Radius * Sprites.PixelsPerUnit : 0, Points = ordered ? new[] { middle.x, middle.y } : null,
                }, mine);
            if (kind == 1 || kind == 2) Hear(Sound.ShellWhistle, to, kind == 1 ? 0.8f : 0.45f);
        }

        // ---- for the skills' own effects (WorldView.SkillFx.cs) ----

        static bool IsArtillery(SkillDefinition skill) => skill.Class?.Id == "artillery";

        // Which look a burst has: the fork of one's own skill, or how the mortar whose shell came down there is loaded.
        float BurstLook(SkillDefinition skill, Vector3 at, bool mine)
        {
            if (!IsArtillery(skill)) return 0;
            if (skill.Id == "detonate") Wrecked(at, mine);
            // (A shell of one's own hand came from where one stands: what it throws up goes on that way.)
            if (skill.Id == "shell_shot" && mine)
                return SkillFx.ArtyWay(_client.ForkChoiceOf(skill), Mathf.Atan2(at.y - _self.Position.y, at.x - _self.Position.x) * Mathf.Rad2Deg);
            if (skill.Id != "mortar_turret") return mine ? _client.ForkChoiceOf(skill) : 0;
            foreach (var shell in _shellLooks)
                if (Vector2.Distance(new Vector2(shell.At.X, shell.At.Y), at) < 0.6f) return shell.Look;
            return 0;
        }

        // What is left of the turret that was blown up here: its own pieces, whichever gun it was.
        void Wrecked(Vector3 at, bool mine)
        {
            int kind = -1, turn = 0;
            float nearest = GunUnder;
            void Ask(Vector3 stood, int of, int turned)
            {
                float away = Vector2.Distance(stood, at);
                if (away > nearest) return;
                nearest = away;
                kind = of;
                turn = turned;
            }
            foreach (var gun in _guns) Ask(gun.At, gun.Kind, gun.Turn);
            foreach (var gun in _lostGuns) Ask(gun.At, gun.Kind, gun.Turn);
            if (kind < 0) return;
            var way = TurretWay(turn);
            // (Where whoever did it stands: nothing heavy is thrown across them.)
            var self = mine ? _self.Position - at : Vector3.zero;
            AddFx(FxProgram.Cast, SkillFx.MarkWreck, at, new FxContext { Main = FxRamp.Brass, Mark = kind, Dir = Mathf.Atan2(way.y, way.x), MarkX = self.x * Sprites.PixelsPerUnit, MarkY = self.y * Sprites.PixelsPerUnit }, mine);
        }

        // An artillerist's burst is heard as a shell's: the bigger the hole, the lower and louder.
        void HearShell(SkillDefinition skill, Vector3 at, bool lesser)
        {
            bool great = skill.Id == "siege_cannon" || skill.Id == "detonate" || skill.Id == "ammo_crate";
            Hear(Sound.ShellBurst, at, lesser ? 0.4f : great ? 1 : skill.Id == "mortar_turret" ? 0.5f : 0.75f);
            if (great) Hear(Sound.Boom, at, 0.6f);
        }

        // Where an artillerist's turrets stand (or stood a moment ago), from their feet in pixels: the wires' ends.
        // (within, when given: only those standing that near, and only those still standing.)
        float[] GunsOf(int owner, Vector3 feet, float within = 0)
        {
            var points = new List<float>();
            void Wire(Vector3 at)
            {
                if (points.Count >= 2 * MostWired) return;
                points.Add((at.x - feet.x) * Sprites.PixelsPerUnit);
                points.Add((at.y - feet.y) * Sprites.PixelsPerUnit);
            }
            foreach (var gun in _guns)
                if (gun.Owner == owner && (within <= 0 || Vector2.Distance(gun.At, feet) <= within)) Wire(gun.At);
            foreach (var gun in _lostGuns)
                if (gun.Owner == owner && within <= 0) Wire(gun.At);
            return points.Count == 0 ? null : points.ToArray();
        }

        // The bunkers standing so near this one that their walls would cross, from its middle in pixels.
        float[] OtherBunkers(Vector3 at, float radius)
        {
            var points = new List<float>();
            foreach (var other in _bunkers)
            {
                var way = other - at;
                if (way.magnitude < 0.1f || way.magnitude > 2 * radius || points.Count >= 8) continue;
                points.Add(way.x * Sprites.PixelsPerUnit);
                points.Add(way.y * Sprites.PixelsPerUnit);
            }
            return points.Count == 0 ? null : points.ToArray();
        }
    }
}
