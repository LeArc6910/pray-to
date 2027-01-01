using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // Each skill's own effect (2026-11-21, Docs/SkillEffects.md): SkillFx says which pieces are where at each moment
    // of an effect, and this draws them with sprites kept in a pool. Nothing here decides anything about the game: the
    // effects start from the events and the projectiles the host sends. Feel.SkillFx off brings the old look back.
    sealed partial class WorldView
    {
        sealed class Fx
        {
            public FxProgram Program;
            public string Skill;
            public FxContext Context;
            public Vector3 At;
            public float Age;
            // The player's own; others' are drawn a little dimmer so one's own read first.
            public bool Mine;
            // Whose it is for how strongly it is drawn (WorldView.FxInk.cs), and the least that leaves of it.
            public FxBy By;
            public float Floor;
            // Whoever the effect stays on (a buff, a summoning), or null for one that stays where it happened.
            public Body Follow;
            // Who used it, for what is drawn at their body later on (FxContext.AwayX).
            public Body Caster;
            // The caster's picture when the effect began, for afterimages.
            public Sprite Ghost;
            // How far its flash lights the dark, in tiles, and in what colour.
            public float Light;
        }

        // A skill just used whose projectiles have yet to show up in a snapshot: they are known for the skill's by
        // appearing beside its caster a moment later (the snapshot does not name a projectile's skill).
        sealed class Launch
        {
            public SkillDefinition Skill;
            public Vector3 From;
            public float Start;
            public float Until;
            public int Left;
            public bool Mine;
            public FxRamp Main;
            // A turret's round flies straight from it that way (Dir): only a projectile on that line is its.
            public bool Ray;
            public float Dir;
        }

        sealed class SkillShot
        {
            public SkillDefinition Skill;
            public bool Mine;
            public float Age;
            public Vector3 Last;
            public float Dir;
            public FxRamp Main;
            public int Seed;
        }

        readonly List<Fx> _fx = new List<Fx>();
        readonly List<Launch> _launches = new List<Launch>();
        readonly Dictionary<int, SkillShot> _skillShots = new Dictionary<int, SkillShot>();
        // Friendly projectiles seen lately that no skill is known for yet (when first seen, where and which way they
        // were last), and ones of those already gone.
        readonly Dictionary<int, (float Seen, Vector3 Last, float Dir)> _youngShots = new Dictionary<int, (float, Vector3, float)>();
        readonly List<(Vector3 Last, float Dir, float Time)> _pendingGone = new List<(Vector3, float, float)>();
        const float YoungShotSeconds = 1f;
        int _skillShotsDrawn;
        int _fxShown;
        int _skillShotsShown;
        readonly List<FxStamp> _fxStamps = new List<FxStamp>();
        readonly List<SpriteRenderer> _fxPool = new List<SpriteRenderer>();
        readonly float[][] _fxPoints = { null, new float[2], new float[4], new float[6], new float[8] };
        static readonly Dictionary<long, Sprite> FxSprites = new Dictionary<long, Sprite>();
        // The great pieces (over 128 x 128) are kept only while there is room: when they come to more than this, those not
        // drawn for a few seconds are let go, the longest unseen first, and drawn again when next asked for.
        const long FxWideRoom = 64L << 20;
        const float FxWideKept = 6;
        static readonly Dictionary<long, float> FxWide = new Dictionary<long, float>();
        static readonly List<long> FxWideOld = new List<long>();
        static long _fxWideBytes;
        int _fxUsed;
        int _fxSeed;
        // The lights the effects' pieces ask for (FxShape.Light): gathered while a frame's pieces are laid out, and
        // put on the light map the frame after. Three an effect, twelve in all (Docs/EffectsRework.md 8).
        List<LightSource> _fxLights = new List<LightSource>(), _fxLightsShown = new List<LightSource>();
        const int FxMostLights = 12;
        // Lights the effects' pieces put on the light map last frame, for the playtests.
        public int SkillFxLights => _fxLightsShown.Count;

        // The most pieces on screen at once, and the most effects alive: past these the newest lesser ones are dropped
        // (a web build draws each piece as a sprite).
        const int FxMostStamps = 510;
        const int FxMostAlive = 48;
        const float OthersFxAlpha = 0.6f;
        const int FxGroundOrder = 20;
        const int FxOverOrder = 19010;
        // Over the floor and what is drawn on it, under everyone who stands there.
        const int FxBehindOrder = 49;

        // Effects running and pieces drawn this frame, for the playtests.
        public int SkillFxAlive => _fx.Count;
        // (As of the last frame drawn through: the counts themselves start over in the middle of a frame.)
        public int SkillFxPieces => _fxShown;
        // Projectiles drawn in their skill's own look that frame.
        public int SkillShotsDrawn => _skillShotsShown;

        // Lets every running effect go, for the run test (SmokeTest.cs): one whose drawing throws stays alive and throws
        // again each frame, cutting off the rest of the frame, and the skills after it could not be seen.
        internal void DropSkillFx()
        {
            _fx.Clear();
            _launches.Clear();
            _skillShots.Clear();
            _youngShots.Clear();
            _pendingGone.Clear();
            _hitSparks.Clear();
            _bossFx.Clear();
        }

        static bool HasSkillFx(SkillDefinition skill) => Feel.SkillFx && skill != null && SkillFx.Knows(skill.Id);

        // The colours of a skill with no element of its own: steel or wind, or the element a running buff lends.
        static FxRamp MainRamp(SkillDefinition skill, SkillTag granted)
        {
            var tags = skill.Tags | skill.Grants | granted;
            return SkillFx.MainOf(skill.Id, tags);
        }

        Fx AddFx(FxProgram program, string skill, Vector3 at, FxContext context, bool mine, Body follow = null, float light = 0)
        {
            if (_fx.Count >= FxMostAlive) return null;
            context.Seed = ++_fxSeed & 0xFFFF;
            var fx = new Fx { Program = program, Skill = skill, Context = context, At = at, Mine = mine, By = mine ? FxBy.Mine : FxBy.Ally, Follow = follow, Light = light };
            _fx.Add(fx);
            return fx;
        }

        // What a skill looks like where it is used: the caster's motion as before, then the skill's own effect.
        void ShowSkillFx(SimEvent e, SkillDefinition skill, Body caster)
        {
            bool mine = e.Source == _client.PlayerId;
            var context = new FxContext
            {
                Radius = skill.Radius > 0 ? (skill.Radius + World.PlayerRadius) * Sprites.PixelsPerUnit : 0,
                Dir = e.Direction.Angle,
                Main = MainRamp(skill, GrantedTags(e.Source)),
            };
            // Effects are laid out from the feet; a nova's is lifted so its edge is centred where the host measures from.
            var feet = caster.Position - new Vector3(0, caster.Feet, 0);
            Body follow = null;
            Sprite ghost = null;
            float light = 0;
            switch (skill.Kind)
            {
                case SkillKind.Nova:
                    Start(caster, Motion.Spin);
                    context.Lift = caster.Feet * Sprites.PixelsPerUnit;
                    if (mine) _shake = Mathf.Max(_shake, skill.Radius >= 3 ? 0.08f : 0.06f);
                    light = skill.Radius + 2;
                    break;
                case SkillKind.Buff:
                case SkillKind.Summon:
                case SkillKind.Heal:
                    Cast(caster);
                    follow = caster;
                    if (skill.Id == "spirit_pact" || skill.Id == "wild") context.Points = (float[])SpiritsNear(caster, feet)?.Clone();
                    break;
                case SkillKind.Dash:
                    Start(caster, Motion.Thrust);
                    // How far the host really took them (a wall cuts a dash short), when the view already shows it.
                    float moved = Vector3.Distance(caster.Position, caster.LastPosition);
                    context.Length = (moved > 0.5f ? Mathf.Min(moved, skill.Range) : skill.Range) * Sprites.PixelsPerUnit;
                    ghost = caster.Shape.sprite;
                    if (mine) _shake = Mathf.Max(_shake, 0.05f);
                    break;
                case SkillKind.Projectile:
                    Start(caster, Motion.Thrust);
                    if (caster.Gear.Kind != HeroWeapon.Bow && caster.Gear.Kind != HeroWeapon.Staff || caster.Gear.Style == HeroStyle.Spear)
                    {
                        caster.Combo = 0;
                        caster.SwingTime = SwingSeconds;
                        caster.Swing.transform.localRotation = Quaternion.Euler(0, 0, e.Direction.Angle * Mathf.Rad2Deg);
                        caster.Swing.transform.localScale = Vector3.one;
                    }
                    // A few more than the sheet says: a support gem adds projectiles.
                    _launches.Add(new Launch { Skill = skill, From = caster.Position, Start = Time.time, Until = Time.time + 1f, Left = Mathf.Max(1, skill.Count) + 2, Mine = mine, Main = context.Main });
                    follow = caster;
                    break;
            }
            if (IsArtillery(skill))
            {
                if (mine) context.Mark = _client.ForkChoiceOf(skill);
                if (mine && (skill.Id == "shell_shot" || skill.Id == "detonate" || skill.Id == "move_turrets")) _handUntil = Time.time + 0.8f;
                if (skill.Id == "detonate") context.Points = GunsOf(e.Source, feet);
            }
            StartOwn(caster, skill);
            BeastSkill(caster, skill);
            var fx = AddFx(FxProgram.Cast, skill.Id, feet, context, mine, follow, light);
            if (fx == null) return;
            fx.Ghost = ghost;
            fx.Caster = caster;
        }

        // The class's own motion for the skill in place of the shared one just started, when it has one (HeroArt.Skills.cs).
        static void StartOwn(Body caster, SkillDefinition skill) => StartOwn(caster, HeroArt.OwnMove(skill.Class?.Id, skill.Id, caster.Gear.Style));

        static void StartOwn(Body caster, HeroMove own)
        {
            if (caster.Kind != BodyKind.Player || own == HeroMove.Stand) return;
            Start(caster, Motion.Own, HeroArt.SecondsOf(own, caster.Gear.Style));
            caster.OwnMove = own;
            caster.CastTime = 0;
            caster.SwingTime = 0;
        }

        // Where the caster's spirits are, from the caster's feet in pixels (the nearest four; the snapshot does not say
        // whose a spirit is, so with two summoners side by side a line may go to the other's).
        float[] SpiritsNear(Body caster, Vector3 feet)
        {
            int count = 0;
            var points = _fxPoints[4];
            foreach (var body in _others.Values)
            {
                if (body.Kind != BodyKind.Minion || count >= 4 || Vector3.Distance(body.Position, caster.Position) > 7.5f) continue;
                points[count * 2] = (body.Position.x - feet.x) * Sprites.PixelsPerUnit;
                points[count * 2 + 1] = (body.Position.y - feet.y) * Sprites.PixelsPerUnit - 8;
                count++;
            }
            if (count == 0) return null;
            var exact = _fxPoints[count];
            System.Array.Copy(points, exact, count * 2);
            return exact;
        }

        // A passive taking hold (SimEventType.PassiveCue: 광폭화, 학살, 직감, 덫꾼): its own small look on the body and its sound,
        // no name floating up. Not more often than PassiveCueSeconds for one player's one passive (a whirl's kills).
        const float PassiveCueSeconds = 0.35f;
        readonly Dictionary<(int, int), float> _passiveCues = new Dictionary<(int, int), float>();
        public int PassiveCues { get; private set; }

        void ShowPassiveCue(SimEvent e)
        {
            var skill = _client.SkillNamed(e.Target);
            var body = Find(e.Source);
            if (skill == null || body == null) return;
            var key = (e.Source, e.Target);
            if (_passiveCues.TryGetValue(key, out float last) && Time.time - last < PassiveCueSeconds) return;
            _passiveCues[key] = Time.time;
            PassiveCues++;
            bool mine = e.Source == _client.PlayerId;
            if (HasSkillFx(skill))
                AddFx(FxProgram.Cast, skill.Id, body.Position - new Vector3(0, body.Feet, 0),
                    new FxContext { Dir = e.Direction.Angle, Main = MainRamp(skill, SkillTag.None) }, mine, body);
            Sounds.PlaySkillAt(skill.Id, body.Position, _self.Position, mine ? 0.7f : 0.5f);
        }

        // 사슬 끌기 caught something at `at`: the chain thrown a moment ago reaches only that far, not its whole range
        // (the host's Burst is where the hook bit, World.ChainPull). With several caught, the farthest.
        void ChainCaught(int caster, Vector3 at)
        {
            var body = Find(caster);
            if (body == null) return;
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                var fx = _fx[i];
                if (fx.Program != FxProgram.Cast || fx.Skill != "chain_pull" || fx.Age > 0.3f || Vector3.Distance(fx.At, body.Position) > 3f) continue;
                var along = at - fx.At;
                float length = along.magnitude * Sprites.PixelsPerUnit;
                if (length <= fx.Context.Length) return;
                fx.Context.Length = length;
                fx.Context.Dir = Mathf.Atan2(along.y, along.x);
                return;
            }
        }

        // A burst where a skill's projectile lands (the host says where).
        void ShowBurstFx(SkillDefinition skill, Vector3 at, float radius, bool mine)
        {
            AddFx(FxProgram.Hit, skill.Id, at, new FxContext { Radius = radius * Sprites.PixelsPerUnit, Main = MainRamp(skill, SkillTag.None), Mark = BurstLook(skill, at, mine) }, mine, light: radius + 2.5f);
            if (skill.Id == "flash_round") Dazed(skill, at, radius);
        }

        // Whom a flash round blinded, as the host picks them: every monster the burst touches, and no boss. The snapshot
        // does not say who is stunned, so the stars stay the skill's own time.
        void Dazed(SkillDefinition skill, Vector3 at, float radius)
        {
            if (!Feel.SkillFx || skill.Duration <= 0) return;
            foreach (var body in _others.Values)
            {
                if (body.Kind != BodyKind.Monster || body.Root == null || Vector3.Distance(body.Position, at) > radius + body.Diameter / 2) continue;
                var fx = AddFx(FxProgram.Cast, SkillFx.MarkDazed, body.Position - new Vector3(0, body.Feet, 0),
                    new FxContext { Main = FxRamp.Gold, Span = skill.Duration, Lift = (body.Feet + body.Top) * Sprites.PixelsPerUnit + 2 }, false, body);
                if (fx == null) continue;
                fx.Floor = StandingFloor;
                fx.By = ByNearest(body.Position);
            }
        }

        // A shot that goes through what it strikes shows it on each body once, as it passes: a little air and a few sparks
        // out of the far side.
        void Pierced(SkillShot shot, int id, Vector3 at)
        {
            if (shot.Skill.Id != "snipe" && shot.Skill.Id != "decisive_shot") return;
            float half = shot.Skill.Id == "snipe" ? 0.25f : 0.75f;
            var way = new Vector3(Mathf.Cos(shot.Dir), Mathf.Sin(shot.Dir), 0);
            foreach (var pair in _others)
            {
                var body = pair.Value;
                if (body.Root == null || body.Kind != BodyKind.Monster && body.Kind != BodyKind.Boss) continue;
                // It flies most of a tile in a frame: whatever it has come past since the last one.
                var off = body.Position - at;
                float ahead = Vector3.Dot(off, way), aside = Mathf.Abs(off.y * way.x - off.x * way.y);
                if (ahead > 0.2f || ahead < -1.2f || aside > half + body.Diameter / 2 || !Due("pierce" + id + "/" + pair.Key, 5)) continue;
                AddFx(FxProgram.Cast, SkillFx.MarkPierce, body.Position - new Vector3(0, body.Feet, 0),
                    new FxContext { Main = FxRamp.Powder, Dir = shot.Dir, Radius = body.Diameter / 2 * Sprites.PixelsPerUnit }, shot.Mine);
            }
        }

        // How far a skill's burst reaches: the sheet's radius, but for what bursts later at a size of its own (lesser: one of
        // the small kegs a keg throws out).
        static float BurstRadius(SkillDefinition skill, bool lesser) =>
            skill.Id == "cover" ? World.PowderCoverRadius : skill.Id == "decoy" ? World.DecoyBlastRadius : skill.Id == "powder_keg" && lesser ? World.SmallKegRadius
            : skill.Id == "shell_shot" && lesser ? World.ClusterRadius : skill.Id == "ammo_crate" ? World.CrateBlastRadius : skill.Id == "fire_mission" ? World.MissionShell : skill.Radius;

        // A skill's blast put on the floor by hand, for the playtests' pictures (the command blast, E3 of
        // Docs/EffectsRework.md): the same effect a landed projectile of that skill gets, at this radius in tiles.
        public void StageBlast(string skill, Vec2 at, float radius, bool mine = true) =>
            AddFx(FxProgram.Hit, skill, new Vector3(at.X, at.Y, 0), new FxContext { Radius = radius * Sprites.PixelsPerUnit, Main = FxRamp.Fire }, mine, light: radius + 2.5f);

        // A skill's own effect put on the floor by hand as if cast there, facing dir (radians), for the playtests'
        // pictures (the command castfx, E4 of Docs/EffectsRework.md): several can be set side by side and held at an age.
        public void StageCast(string skill, Vec2 at, float radius, float dir, bool mine = true) =>
            AddFx(FxProgram.Cast, skill, new Vector3(at.X, at.Y, 0), new FxContext
            {
                Radius = radius > 0 ? (radius + World.PlayerRadius) * Sprites.PixelsPerUnit : 0, Dir = dir, Length = 4.5f * Sprites.PixelsPerUnit,
                Main = SkillFx.MainOf(skill),
            }, mine);

        // Lightning's jump between two bodies, or the priest's chain of light binding them (holy).
        void ShowChainFx(Vector3 from, Vector3 to, bool holy = false)
        {
            var along = to - from;
            var fx = AddFx(FxProgram.Chain, holy ? "light_chain" : "chain_lightning", (from + to) / 2,
                new FxContext { Length = along.magnitude * Sprites.PixelsPerUnit, Dir = Mathf.Atan2(along.y, along.x) }, mine: true, light: 2.5f);
            if (fx != null) fx.By = _by;
            if (!holy) Hear(Sound.Zap, to, 0.5f);
        }

        // A player's projectile as its skill draws it. False for one that is no skill's (a bow's arrow, a staff's bolt),
        // which keeps the plain look. A projectile is usually seen a moment before the event of the skill that fired it
        // is shown (projectiles are drawn before the frame's events), so one not yet known for a skill's is tried again
        // while it is young.
        // For the playtest: where the last skill's projectile was said to end, whether that is being said now, and where
        // the last skill's burst really was (the host's Burst event).
        public Vec2 LandingMark { get; private set; }
        public bool LandingMarkShown => Time.time - _landingMarkAt < 0.1f;
        public Vec2 LastSkillBurst { get; private set; }
        public int SkillBursts { get; private set; }
        float _landingMarkAt = -10;

        bool DrawSkillShot(ProjectileView projectile, bool isNew, float deltaTime)
        {
            if (!projectile.Friendly) return false;
            var at = new Vector3(projectile.Position.X, projectile.Position.Y, 0);
            float dir = projectile.Velocity.Angle;
            if (!_skillShots.TryGetValue(projectile.Id, out var shot))
            {
                if (isNew) _youngShots[projectile.Id] = (Time.time, at, dir);
                if (!_youngShots.TryGetValue(projectile.Id, out var young)) return false;
                if (Time.time - young.Seen > YoungShotSeconds)
                {
                    _youngShots.Remove(projectile.Id);
                    return false;
                }
                _youngShots[projectile.Id] = (young.Seen, at, dir);
                shot = MatchShot(projectile.Id, at, dir);
                if (shot == null) return false;
            }
            shot.Age += deltaTime;
            shot.Last = at;
            shot.Dir = dir;
            if (!Feel.SkillFx) return false;
            // Where it will end as things stand (the first wall, the first body where it is now, or its range's end):
            // the client runs the host's own steps from the snapshot's numbers (WorldClient.LandingOf).
            float markX = 0, markY = 0, mark = 0;
            if (shot.Skill.Radius > 0 && projectile.TicksLeft > 0)
            {
                var landing = _client.LandingOf(projectile);
                markX = (landing.X - projectile.Position.X) * Sprites.PixelsPerUnit;
                markY = (landing.Y - projectile.Position.Y) * Sprites.PixelsPerUnit;
                mark = shot.Skill.Radius * Sprites.PixelsPerUnit;
                LandingMark = landing;
                _landingMarkAt = Time.time;
            }
            Pierced(shot, projectile.Id, at);
            _fxStamps.Clear();
            SkillFx.Stamps(FxProgram.Shot, shot.Skill.Id, new FxContext
            {
                Dir = shot.Dir, Seed = shot.Seed, Main = shot.Main,
                Length = shot.Skill.Range * Sprites.PixelsPerUnit, Span = shot.Skill.Speed > 0 ? shot.Skill.Range / shot.Skill.Speed : 0,
                MarkX = markX, MarkY = markY, Mark = mark,
            }, shot.Age, _fxStamps);
            EmitPlayerFx(at, shot.Mine, null);
            _skillShotsDrawn++;
            return true;
        }

        // The skill just used that this projectile is of: the nearest caster it can have come from since. Null for none.
        SkillShot MatchShot(int id, Vector3 at, float dir)
        {
            Launch best = null;
            float nearest = float.MaxValue;
            foreach (var launch in _launches)
            {
                // As far as it can have flown since the skill was used, and a little.
                float distance = Vector3.Distance(launch.From, at);
                // A turret's own line says more than who stands nearer.
                if (launch.Ray)
                {
                    if (!OnRay(launch, at, dir)) continue;
                    distance *= 0.2f;
                }
                if (launch.Left <= 0 || distance > nearest || distance > 1 + launch.Skill.Speed * (Time.time - launch.Start + 0.2f)) continue;
                nearest = distance;
                best = launch;
            }
            if (best == null || !HasSkillFx(best.Skill)) return null;
            best.Left--;
            _youngShots.Remove(id);
            var shot = new SkillShot { Skill = best.Skill, Mine = best.Mine, Main = best.Main, Seed = ++_fxSeed & 0xFFFF };
            _skillShots[id] = shot;
            if (_shotInk.TryGetValue(id, out var inked)) _shotInk[id] = (shot.Mine ? FxBy.Mine : FxBy.Ally, inked.Color);
            return shot;
        }

        static bool OnRay(Launch launch, Vector3 at, float dir)
        {
            var way = at - launch.From;
            float cos = Mathf.Cos(launch.Dir), sin = Mathf.Sin(launch.Dir);
            return Mathf.Cos(dir - launch.Dir) > 0.99f && way.x * cos + way.y * sin > -0.3f && Mathf.Abs(way.y * cos - way.x * sin) < 0.4f;
        }

        // A skill's projectile is gone: one that bursts is shown by the host's Burst; the others end here. One that
        // was gone before its skill's event was shown (it struck something right beside the caster) is matched now.
        void SkillShotGone(int id)
        {
            if (!_skillShots.TryGetValue(id, out var shot) && _youngShots.TryGetValue(id, out var young))
            {
                _pendingGone.Add((young.Last, young.Dir, Time.time));
            }
            _youngShots.Remove(id);
            if (shot == null) return;
            _skillShots.Remove(id);
            if (!Feel.SkillFx || shot.Skill.Radius > 0) return;
            AddFx(FxProgram.Hit, shot.Skill.Id, shot.Last, new FxContext { Dir = shot.Dir, Main = shot.Main, Mark = Struck(shot.Last, shot.Dir) ? 1 : 0 }, shot.Mine);
        }

        // Whether something stopped a round that is gone (a body or a wall close ahead) or it only ran out: the second
        // leaves no splinters (SkillFx.GunnerChip).
        bool Struck(Vector3 last, float dir)
        {
            var ahead = last + new Vector3(Mathf.Cos(dir), Mathf.Sin(dir), 0) * 0.5f;
            if (_client.Map != null)
                foreach (var at in new[] { last, ahead })
                {
                    int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y);
                    if (!_client.Map.InBounds(x, y) || _client.Map.IsSolid(x, y)) return true;
                }
            foreach (var body in _others.Values)
                if (body.Root != null && (body.Kind == BodyKind.Monster || body.Kind == BodyKind.Boss) && Vector3.Distance(body.Position, ahead) < 0.8f + body.Diameter / 2) return true;
            return false;
        }

        // Projectiles that went before any skill was known for them: once this frame's events are shown, one whose
        // skill has turned up gets its ending after all.
        void EndGoneShots()
        {
            for (int i = _pendingGone.Count - 1; i >= 0; i--)
            {
                var (last, dir, time) = _pendingGone[i];
                var shot = MatchShot(-1 - i, last, dir);
                if (shot != null)
                {
                    _skillShots.Remove(-1 - i);
                    if (Feel.SkillFx && shot.Skill.Radius <= 0) AddFx(FxProgram.Hit, shot.Skill.Id, last, new FxContext { Dir = dir, Main = shot.Main, Mark = Struck(last, dir) ? 1 : 0 }, shot.Mine);
                }
                if (shot != null || Time.time - time > YoungShotSeconds) _pendingGone.RemoveAt(i);
            }
        }

        void BeginSkillFx()
        {
            _fxUsed = 0;
            (_fxLights, _fxLightsShown) = (_fxLightsShown, _fxLights);
            _fxLights.Clear();
            _skillShotsDrawn = 0;
            for (int i = _launches.Count - 1; i >= 0; i--)
            {
                if (Time.time > _launches[i].Until) _launches.RemoveAt(i);
            }
        }

        // Every running effect's pieces for this frame, then the quiet cues of the buffs running, and the rest of the
        // pool put away.
        void UpdateSkillFx(float deltaTime)
        {
            double began = FxMeter.Now;
            EndGoneShots();
            int first = _fxUsed;
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                var fx = _fx[i];
                fx.Age += deltaTime;
                if (Feel.SkillFxHold >= 0) fx.Age = Mathf.Min(fx.Age, Feel.SkillFxHold);
                if (fx.Follow != null && fx.Follow.Root != null) fx.At = fx.Follow.Shown - new Vector3(0, fx.Follow.Feet, 0);
                else if (fx.Caster != null && fx.Caster.Root != null)
                {
                    fx.Context.AwayX = (fx.Caster.Position.x - fx.At.x) * Sprites.PixelsPerUnit;
                    fx.Context.AwayY = (fx.Caster.Position.y - fx.Caster.Feet - fx.At.y) * Sprites.PixelsPerUnit;
                }
                _fxStamps.Clear();
                // The stars go with the one who saw them.
                bool left = fx.Skill == SkillFx.MarkDazed && (fx.Follow == null || fx.Follow.Root == null);
                bool alive = Feel.SkillFx && !left && SkillFx.Stamps(fx.Program, fx.Skill, fx.Context, fx.Age, _fxStamps);
                if (!alive)
                {
                    _fx.RemoveAt(i);
                    continue;
                }
                // An effect that lights the floor with its own pieces needs no flash of the old kind.
                if (EmitPlayerFx(fx.At, fx.Mine, fx.Ghost, fx.By, fx.Floor)) fx.Light = 0;
            }
            if (Feel.SkillFx)
            {
                int selfBuffs = 0;
                for (int slot = 0; slot < _client.Skills.Count; slot++)
                {
                    if (_client.BuffLeft(slot) > 0) selfBuffs |= 1 << slot;
                }
                BuffCues(_self, _client.PlayerId, selfBuffs, true);
                foreach (var pair in _buffBits)
                {
                    if (pair.Value != 0 && _others.TryGetValue(pair.Key, out var body)) BuffCues(body, pair.Key, pair.Value, false);
                }
                FoldStances();
            }
            UpdateHitFx(deltaTime);
            PlayerFxPieces = _fxUsed - first;
            PlayerFxStrongest = StrongestFrom(first);
            for (int i = _fxUsed; i < _fxPool.Count; i++)
            {
                if (_fxPool[i].enabled) _fxPool[i].enabled = false;
            }
            _fxShown = _fxUsed;
            FxMeter.Laid(began, _fxUsed, _fx.Count);
            _skillShotsShown = _skillShotsDrawn;
        }

        // The cue of each buff running on a player, for as long as it runs (Docs/SkillEffects.md: small, near the body,
        // a slow pulse).
        void BuffCues(Body body, int playerId, int bits, bool mine)
        {
            var feet = body.Position - new Vector3(0, body.Feet, 0);
            for (int slot = 0; slot < 8; slot++)
            {
                if ((bits & (1 << slot)) == 0) continue;
                var skill = _client.SkillOf(playerId, slot);
                if (skill == null || !SkillFx.HasLoop(skill.Id)) continue;
                var context = new FxContext { Dir = Mathf.Atan2(body.Faced.Y, body.Faced.X), Seed = playerId & 0xFF };
                if (skill.Id == "spirit_pact") context.Points = SpiritsNear(body, feet);
                if (skill.Id == "rapid_stance")
                {
                    // How long it has been on, and whether the gun is being fired now.
                    if (!_stances.TryGetValue(playerId, out var stance)) stance = (Time.time, 0);
                    _stances[playerId] = (stance.Since, Time.time);
                    context.Span = Mathf.Max(0.001f, Time.time - stance.Since);
                    context.Mark = body.StrikeTime > 0 ? 1 : 0;
                }
                // The string has just been let go: as much of that left as there is.
                if (skill.Id == "hunting_instinct") context.Mark = Mathf.Clamp01(1 - (Time.time - body.LetGoAt) / 0.16f);
                _fxStamps.Clear();
                SkillFx.Stamps(FxProgram.Loop, skill.Id, context, Time.time + playerId * 0.37f, _fxStamps);
                EmitPlayerFx(feet, mine, null, floor: StandingFloor);
            }
        }

        // The firing stances on now: since when, and when last seen.
        readonly Dictionary<int, (float Since, float Seen)> _stances = new Dictionary<int, (float, float)>();
        readonly List<int> _stancesOver = new List<int>();

        // A stance that is not on any more is folded up where its gunner stands.
        void FoldStances()
        {
            _stancesOver.Clear();
            foreach (var pair in _stances)
                if (pair.Value.Seen < Time.time) _stancesOver.Add(pair.Key);
            foreach (int id in _stancesOver)
            {
                _stances.Remove(id);
                var body = Find(id);
                if (body?.Root == null) continue;
                var fx = AddFx(FxProgram.Cast, SkillFx.MarkFold, body.Position - new Vector3(0, body.Feet, 0), new FxContext { Main = FxRamp.Powder }, id == _client.PlayerId, body);
                if (fx != null) fx.Floor = StandingFloor;
            }
        }

        // Lays this frame's pieces of one effect on pooled sprites, each on the world's pixel grid. True if the
        // effect asked for a light of its own.
        bool EmitFx(Vector3 origin, float alpha, Sprite ghost, bool great = false)
        {
            const float pixel = 1f / Sprites.PixelsPerUnit;
            int lights = 0;
            bool mine = alpha >= 1;
            foreach (var stamp in _fxStamps)
            {
                if (stamp.Shape == FxShape.Shake)
                {
                    if (mine && Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.25f * stamp.Alpha);
                    continue;
                }
                // What takes the whole screen is for the one whose skill it is alone.
                if (stamp.Shape == FxShape.Veil && !mine) continue;
                if (stamp.Shape == FxShape.Light)
                {
                    if (lights++ < FxLayers.MostLights && _fxLights.Count < FxMostLights)
                    {
                        _fxLights.Add(new LightSource(new Vec2(origin.x + stamp.X * pixel, origin.y + stamp.Y * pixel), stamp.Size * pixel, stamp.Alpha * alpha,
                            SkillFxArt.Ramp(stamp.Ramp)[stamp.Frame & 3], tints: true));
                    }
                    continue;
                }
                if (_fxUsed >= FxMostStamps) return lights > 0;
                Sprite sprite;
                var color = Color.white;
                if (stamp.Shape == FxShape.Ghost)
                {
                    if (ghost == null) continue;
                    sprite = ghost;
                    var tint = SkillFxArt.Ramp(stamp.Ramp)[2];
                    color = new Color(tint.R / 255f, tint.G / 255f, tint.B / 255f);
                }
                else if (stamp.Shape == FxShape.Veil)
                {
                    sprite = Sprites.Centered("sfx/veil", () => { var plain = new PixelImage(4, 4); plain.Fill(0, 0, 4, 4, new Rgba(255, 255, 255, 255)); return plain; });
                    var wash = SkillFxArt.VeilColour(stamp.Ramp, stamp.Frame);
                    color = new Color(wash.R / 255f, wash.G / 255f, wash.B / 255f);
                }
                else if (!FxSprites.TryGetValue(stamp.Key, out sprite) || sprite == null)
                {
                    var copy = stamp;
                    double drawing = FxMeter.Now;
                    sprite = Sprites.Centered($"sfx/{(int)copy.Shape}/{(int)copy.Ramp}/{copy.Size}/{copy.Frame}", () => SkillFxArt.Draw(copy.Shape, copy.Ramp, copy.Size, copy.Frame));
                    FxSprites[stamp.Key] = sprite;
                    FxMeter.Drew(drawing);
                    if (IsWide(sprite) && !FxWide.ContainsKey(stamp.Key))
                    {
                        _fxWideBytes += Bytes(sprite);
                        FxWide[stamp.Key] = Time.unscaledTime;
                        if (_fxWideBytes > FxWideRoom) LetWideGo();
                    }
                }
                if (IsWide(sprite) && FxWide.ContainsKey(stamp.Key)) FxWide[stamp.Key] = Time.unscaledTime;
                if (_fxUsed == _fxPool.Count)
                {
                    var made = Renderer(_root.transform, "SkillFx", null, Color.white);
                    _fxPool.Add(made);
                }
                var renderer = _fxPool[_fxUsed];
                renderer.enabled = true;
                renderer.sprite = sprite;
                if (stamp.Tint != 0) color = new Color((stamp.Tint >> 16 & 255) / 255f, (stamp.Tint >> 8 & 255) / 255f, (stamp.Tint & 255) / 255f);
                color.a = stamp.Alpha * alpha;
                // Another's great piece over the bodies is fainter still: one's own fight comes first.
                if (!mine && !stamp.Ground && IsWide(sprite)) color.a *= 0.6f;
                if (great && !stamp.Ground) color.a *= GreatFade(origin.x + stamp.X * pixel, origin.y + stamp.Y * pixel, sprite);
                renderer.color = color;
                var place = renderer.transform;
                // A sprite of odd width sits half a pixel off its centre, so its pixels still land on the grid.
                float x = origin.x + stamp.X * pixel, y = origin.y + stamp.Y * pixel;
                if (stamp.Angle == 0 && stamp.Shape != FxShape.Ghost)
                {
                    float halfWide = sprite.rect.width * 0.5f * pixel, halfTall = sprite.rect.height * 0.5f * pixel;
                    x = Mathf.Round((x - halfWide) * Sprites.PixelsPerUnit) * pixel + halfWide;
                    y = Mathf.Round((y - halfTall) * Sprites.PixelsPerUnit) * pixel + halfTall;
                }
                if (stamp.Shape == FxShape.Veil)
                {
                    x = _camera.transform.position.x;
                    y = _camera.transform.position.y;
                }
                // Those on the floor share one order, so each lies a hair nearer than the one before it.
                place.localPosition = new Vector3(x, y, stamp.Ground || stamp.Behind ? _fxUsed * -0.0005f : 0);
                place.localScale = stamp.Shape == FxShape.Veil ? new Vector3(200, 200, 1) : Vector3.one;
                place.localRotation = stamp.Angle == 0 ? Quaternion.identity : Quaternion.Euler(0, 0, stamp.Angle);
                renderer.sortingOrder = stamp.Ground ? FxGroundOrder : stamp.Behind ? FxBehindOrder : stamp.Low ? BlastDustOrder : FxOverOrder + (_fxUsed & 511);
                _fxUsed++;
            }
            return lights > 0;
        }

        static bool IsWide(Sprite sprite) => sprite != null && sprite.rect.width * sprite.rect.height > 128 * 128;

        static long Bytes(Sprite sprite) => (long)(sprite.rect.width * sprite.rect.height) * 4;

        static void LetWideGo()
        {
            FxWideOld.Clear();
            foreach (var one in FxWide) if (Time.unscaledTime - one.Value > FxWideKept) FxWideOld.Add(one.Key);
            FxWideOld.Sort((a, b) => FxWide[a].CompareTo(FxWide[b]));
            foreach (long key in FxWideOld)
            {
                if (_fxWideBytes < FxWideRoom * 3 / 4) break;
                FxWide.Remove(key);
                if (!FxSprites.TryGetValue(key, out var sprite)) continue;
                FxSprites.Remove(key);
                if (sprite == null) continue;
                _fxWideBytes -= Bytes(sprite);
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
        }

        // A blast lights the dark around it for a moment, in its element's colour.
        void AddFxLights()
        {
            _lights.AddRange(_fxLightsShown);
            foreach (var fx in _fx)
            {
                if (fx.Light <= 0 || fx.Age > 0.45f || fx.Age < (fx.Program == FxProgram.Cast ? SkillFx.Lead : 0)) continue;
                var ramp = fx.Skill == "chain_lightning" || fx.Skill == "thunderclap" ? FxRamp.Bolt
                    : fx.Program == FxProgram.Hit ? FxRamp.Fire
                    : fx.Skill == "fire_ring" || fx.Skill == "inferno" ? FxRamp.Fire
                    : fx.Skill == "rime_ring" ? FxRamp.Cold
                    : fx.Skill == "spirit_blast" ? FxRamp.Spirit : fx.Context.Main;
                _lights.Add(new LightSource(new Vec2(fx.At.x, fx.At.y), fx.Light, 0.9f * (1 - fx.Age / 0.45f) * InkOf(fx.By, fx.Floor), SkillFxArt.Ramp(ramp)[1], tints: true));
            }
        }
    }

    // Counts what the players' effects cost while a check has it on (the playtest command fxmeter, Client/Playtest.cs):
    // how long the frames were, how much of each the effects took to lay out, how many pieces were on the screen at once
    // and how many had to be drawn for the first time. Off in play.
    static class FxMeter
    {
        public static bool On { get; private set; }
        public static int Frames { get; private set; }
        public static float Seconds { get; private set; }
        public static float WorstFrame { get; private set; }
        // Frames longer than a fifteenth of a second: a hitch a player feels whatever the rate.
        public static int Hitches { get; private set; }
        public static float LayMs { get; private set; }
        public static float WorstLayMs { get; private set; }
        public static int MostPieces { get; private set; }
        public static int MostAlive { get; private set; }
        // Pieces drawn for the first time since the meter was turned on, and how long that took (part of LayMs).
        public static int Drawn { get; private set; }
        public static float DrawMs { get; private set; }

        public static void Start()
        {
            On = true;
            Frames = Hitches = MostPieces = MostAlive = Drawn = 0;
            Seconds = WorstFrame = LayMs = WorstLayMs = DrawMs = 0;
        }

        public static void Stop() => On = false;

        public static double Now => On ? Time.realtimeSinceStartupAsDouble : 0;

        public static void Frame(float deltaTime)
        {
            if (!On) return;
            Frames++;
            Seconds += deltaTime;
            WorstFrame = Mathf.Max(WorstFrame, deltaTime);
            if (deltaTime > 1f / 15) Hitches++;
        }

        public static void Laid(double since, int pieces, int alive)
        {
            if (!On) return;
            float took = (float)(Time.realtimeSinceStartupAsDouble - since) * 1000;
            LayMs += took;
            WorstLayMs = Mathf.Max(WorstLayMs, took);
            MostPieces = Mathf.Max(MostPieces, pieces);
            MostAlive = Mathf.Max(MostAlive, alive);
        }

        public static void Drew(double since)
        {
            if (!On) return;
            Drawn++;
            DrawMs += (float)(Time.realtimeSinceStartupAsDouble - since) * 1000;
        }
    }
}
