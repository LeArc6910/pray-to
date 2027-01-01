using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The red dragon's beats (Data/Bosses/boss_beats.csv, Docs/EndgameBosses/RedDragon.md): which stroke its body is told
    // to make for each and when it lands, what is shown while one is marked, and what each leaves. The layers every
    // boss's beats get (WorldView.Surge.cs) go over these.
    sealed partial class WorldView
    {
        // One stroke on its way: which beat of which attack, how many times it has come in this one, and when it lands.
        struct DragonStroke
        {
            public int Key, Run;
            public float Lands;
            public bool Met;
        }

        readonly List<DragonStroke> _dragonStrokes = new List<DragonStroke>();
        readonly Dictionary<int, float> _dragonStruck = new Dictionary<int, float>();

        // The last beat its body was told of, for the playtests.
        public string DragonBeat { get; private set; } = "";
        // How many of its beats have been given their own effect.
        public int DragonBeatsShown { get; private set; }

        // Tells its body the strokes that are marked on the floor, each once; true on a frame one of them lands in.
        bool TrackDragonStrokes(Body body, Dragon dragon)
        {
            float now = Time.time;
            bool landed = false;
            if (body.BossState == BossState.Approach || body.BossState == BossState.Stun || body.BossState == BossState.Groggy) _dragonStrokes.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Beat == 0 || hazard.Warning == AttackWarning.Safe || BlowOf(hazard).Boss != DragonId || !(BeatOf(hazard) is BossBeat beat)) continue;
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                int key = hazard.Cause * 256 + hazard.Beat, run = 0;
                bool known = false;
                // Its breath's cones come close on one another; the rest of a beat's repeats do not.
                float apart = beat.Id == "neck" ? 0.15f : 0.28f;
                foreach (var stroke in _dragonStrokes)
                {
                    if (stroke.Key != key) continue;
                    if (Mathf.Abs(stroke.Lands - lands) < apart) known = true;
                    else if (stroke.Lands < lands) run = Mathf.Max(run, stroke.Run + 1);
                }
                if (known) continue;
                _dragonStrokes.Add(new DragonStroke { Key = key, Run = run, Lands = lands });
                // Its neck goes where each of these is laid; its head round to the pit it fills; a wing of its own, to that side.
                float off = beat.Id == "neck" ? beat.Turn + run * beat.Spin : beat.Id == "wing" ? TurnFrom(dragon.Yaw, hazard.Direction)
                    : beat.Id == "cave" || beat.Id == "choke" ? TurnFrom(dragon.Yaw, new Vec2(hazard.Position.X - body.Position.x, (hazard.Position.Y - body.Position.y) / World.DragonFlat)) : 0;
                dragon.Motion.Tell(beat.Id, run, lands - now, off);
                DragonBeat = beat.Id;
            }
            for (int i = _dragonStrokes.Count - 1; i >= 0; i--)
            {
                var stroke = _dragonStrokes[i];
                if (!stroke.Met && now >= stroke.Lands)
                {
                    stroke.Met = landed = true;
                    _dragonStrokes[i] = stroke;
                }
                if (now > stroke.Lands + 6) _dragonStrokes.RemoveAt(i);
            }
            return landed;
        }

        // What is shown over the mark of one while it fills.
        void DragonWarns(HazardState hazard, float progress)
        {
            if (hazard.Warning == AttackWarning.Safe || !(BeatOf(hazard) is BossBeat beat)) return;
            var at = At3(hazard.Position);
            float way = hazard.Direction.Angle * Mathf.Rad2Deg, left = (1 - progress) * hazard.Duration / World.TicksPerSecond;
            switch (beat.Id)
            {
                case "shed1": case "shed2": case "shed3": case "fall_mid":
                    _bossDraws.Add((BossFx.DragonStone, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Count = hazard.Id & 1, Seed = hazard.Id }, at));
                    break;
                case "chain":
                    _bossDraws.Add((BossFx.DragonChain, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Dir = way, Seed = hazard.Id }, at));
                    break;
                case "neck": case "puff": case "maw": case "maw2": case "maw3":
                {
                    // It fills its breast before each: once over its mouth, however many of these are marked.
                    var (body, dragon) = DragonNear();
                    if (body == null || left > 0.7f || !KyleOnce(_dragonStruck, -1, Time.deltaTime * 0.5f)) break;
                    _bossDraws.Add((BossFx.DragonInhale, new BossContext { Size = 64, Progress = 1 - left / 0.7f, Seed = 7 }, body.Position + new Vector3(0, dragon.Motion.High, 0) + dragon.Mouth));
                    break;
                }
                case "burst": case "flare": case "clap":
                    // The light of the figure's stars runs in to where it is about to burst.
                    if (_dragonStarsOf != hazard.Cause || !KyleOnce(_dragonStruck, -2, Time.deltaTime * 0.5f)) break;
                    foreach (var star in _dragonStars)
                    {
                        var to = (Vector2)(at - star) * Ppu;
                        _bossDraws.Add((BossFx.DragonGather, new BossContext { Size = to.magnitude, Dir = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg, Progress = progress, Seed = hazard.Id }, star));
                    }
                    break;
                case "beat1": case "beat2": case "beat3": case "beat4": case "swell":
                {
                    // Its heart draws in before it beats.
                    var (body, dragon) = DragonNear();
                    if (body == null || left > 1.1f || beat.Id != "swell" && Time.time < _dragonBeats || !KyleOnce(_dragonStruck, -3, Time.deltaTime * 0.5f)) break;
                    var heart = body.Position + dragon.Chest;
                    _bossDraws.Add((BossFx.DragonThrob, new BossContext { Size = hazard.Size * Ppu, Inner = (heart.y - at.y) * Ppu, Progress = 1 - left / 1.1f, Big = beat.Id == "swell", Seed = 5 }, heart));
                    break;
                }
                // ---- 떨어지는 별비, 붉은 초신성 ----
                case "seed":
                    _bossDraws.Add((BossFx.DragonStone, new BossContext { Size = 74, Progress = progress, Count = hazard.Id & 1, Seed = hazard.Id }, at));
                    break;
                case "lane":
                {
                    var (from, far) = DragonLane(hazard);
                    _bossDraws.Add((BossFx.DragonDrag, new BossContext { Size = far * Ppu, Width = hazard.Width * Ppu, Dir = way, Progress = progress, Seed = hazard.Id & 0xFFF }, from));
                    break;
                }
                case "quake": case "last":
                    _bossDraws.Add((BossFx.DragonShower, DragonShowerOf(hazard, beat, progress), at));
                    if (beat.Id == "last") _bossDraws.Add((BossFx.DragonStone, new BossContext { Size = 95, Progress = progress, Count = 1, Seed = hazard.Id }, at));
                    break;
                case "cave":
                    _bossDraws.Add((BossFx.DragonCave, DragonCaveOf(hazard, progress), at));
                    break;
                case "ray": case "flip": case "shell":
                    _bossDraws.Add((BossFx.DragonRayComes, new BossContext { Size = 16.5f * Ppu, Width = hazard.Width, Dir = way, Progress = progress, Seed = hazard.Id & 0xFFF }, at));
                    break;
                case "crown": case "core": case "choke":
                {
                    var (body, dragon) = DragonNear();
                    if (body == null || left > 0.9f) break;
                    _bossDraws.Add((BossFx.DragonInhale, new BossContext { Size = beat.Id == "core" ? 150 : beat.Id == "crown" ? 80 : 56, Progress = 1 - left / 0.9f, Seed = 11 }, body.Position + (beat.Id == "core" ? dragon.Chest : dragon.Mouth)));
                    break;
                }
                case "pull": case "pull2": case "pull3":
                {
                    // Red light dragged in over the floor towards its breast.
                    var (body, dragon) = DragonNear();
                    if (body == null) break;
                    _bossDraws.Add((BossFx.DragonInhale, new BossContext { Size = Mathf.Min(hazard.Size, 13) * Ppu, Progress = progress, Seed = beat.Id.Length }, body.Position + dragon.Chest));
                    break;
                }
            }
        }

        // The stars of the figure it has drawn in this attack, each once: what comes after runs in from them.
        readonly List<Vector3> _dragonStars = new List<Vector3>();
        int _dragonStarsOf;
        // Until when its heart is still at its last beat.
        float _dragonBeats;

        void KeepDragonStar(int cause, Vector3 at)
        {
            if (_dragonStarsOf != cause) _dragonStars.Clear();
            _dragonStarsOf = cause;
            foreach (var star in _dragonStars)
                if ((star - at).sqrMagnitude < 1) return;
            if (_dragonStars.Count < 16) _dragonStars.Add(at);
        }

        // The places a shower leaves out, from where it is laid: found while it is marked, for they are gone as it lands.
        readonly Dictionary<int, (uint Places, float Round)> _dragonSpared = new Dictionary<int, (uint, float)>();

        // A shower over all the crater but the pits it spares, the same on its way and where it comes down.
        BossContext DragonShowerOf(HazardState hazard, BossBeat beat, float progress)
        {
            if (!_dragonSpared.TryGetValue(hazard.Id, out var spared))
            {
                int found = 0;
                Vector2 one = default, other = default;
                foreach (var view in _client.Hazards())
                {
                    if (view.State.Warning != AttackWarning.Safe || view.State.Cause != hazard.Cause || found > 1) continue;
                    var off = (Vector2)(At3(view.State.Position) - At3(hazard.Position)) * Ppu;
                    if (found++ == 0) one = off;
                    else other = off;
                    spared.Round = view.State.Size * Ppu;
                }
                if (found == 1) other = one;
                if (found > 0)
                {
                    spared.Places = BossEffects.DragonPlaces(one.x, one.y, other.x, other.y);
                    if (_dragonSpared.Count > 32) _dragonSpared.Clear();
                    _dragonSpared[hazard.Id] = spared;
                }
            }
            return new BossContext { Size = 16.5f * Ppu, Inner = spared.Round, Tint = spared.Places, Progress = progress, Seed = hazard.Id & 0xFFF, Count = beat.Id == "quake" ? 1 : 0 };
        }

        // What falls in from the rim to a hollow: how small that is, and where from it the crater's middle lies.
        BossContext DragonCaveOf(HazardState hazard, float progress)
        {
            var middle = (Vector2)(ArenaFocus(hazard.Position) - At3(hazard.Position));
            return new BossContext
            {
                Size = 20 * Ppu, Inner = hazard.Width * Ppu, Dir = Mathf.Atan2(middle.y, middle.x) * Mathf.Rad2Deg, Width = middle.magnitude * Ppu, Progress = progress, Seed = hazard.Id & 0xFFF,
            };
        }

        // What of a lane lies in the crater: from where, and how far.
        (Vector3 From, float Far) DragonLane(HazardState hazard)
        {
            const float rim = 17;
            Vector3 at = At3(hazard.Position), along = At3(hazard.Direction).normalized, off = at - ArenaFocus(hazard.Position);
            float back = Vector3.Dot(off, along), half = Mathf.Sqrt(Mathf.Max(0, rim * rim - (off.sqrMagnitude - back * back)));
            float from = Mathf.Max(0, -back - half), to = Mathf.Min(hazard.Size, -back + half);
            return (at + along * from, Mathf.Max(1, to - from));
        }

        // What each of its blows leaves, each of its own stuff (Art/BossFx.RedDragon.Blows.cs), and under that the shape it
        // landed in. The shared fire of a lava boss is not laid over it: the same balls of it for every blow hid which had
        // been which.
        bool DragonLanded(HazardState hazard)
        {
            var (boss, _) = BlowOf(hazard);
            if (boss != DragonId || hazard.Warning == AttackWarning.Safe) return false;
            string kind = BeatOf(hazard)?.Id ?? "";
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction).normalized;
            if (along == Vector3.zero) along = Vector3.right;
            float way = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            bool once = KyleOnce(_dragonStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            var (body, dragon) = DragonNear();
            var lies = dragon == null ? along : new Vector3(Mathf.Cos(dragon.Yaw), Mathf.Sin(dragon.Yaw) * World.DragonFlat, 0).normalized;
            var mouth = body == null ? at : body.Position + new Vector3(0, dragon.Motion.High, 0) + dragon.Mouth;
            DragonBeatsShown++;

            void Jolt(float most, float stop = 0)
            {
                if (!once || !Settings.ScreenShake) return;
                _shake = Mathf.Max(_shake, most);
                if (stop > 0 && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            }
            void Say(Sound sound, Vector3 where, float volume = 1)
            {
                if (once) Hear(sound, where, volume);
            }
            void Flame(Vector3 from, float reach, float wide) =>
                AddBossFx(BossFx.DragonFlame, from, new BossContext { Size = reach * Ppu, Width = wide, Dir = way });
            // Out of its mouth, but over the floor the blow takes.
            void Breathes(float reach, float wide, FxRamp of = default)
            {
                var off = (mouth - at) * Ppu;
                AddBossFx(BossFx.DragonFlame, at, new BossContext { Size = reach * Ppu, Width = wide, Dir = way, Inner = off.magnitude, Progress = Mathf.Atan2(off.y, off.x) * Mathf.Rad2Deg, Ramp = of });
            }
            void Hoop(bool inwards, FxRamp of) =>
                AddBossFx(BossFx.DragonHoop, at, new BossContext { Size = hazard.Size * Ppu, Inner = hazard.Width * Ppu, Big = inwards, Ramp = of });
            void Lane(BossFx fx) => AddBossFx(fx, at, new BossContext { Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Dir = way });
            void Fallen(float reach, bool big) => AddBossFx(BossFx.DragonCrater, at, new BossContext { Size = reach * Ppu, Count = hazard.Id & 1, Big = big });
            void Heaves(float reach, int ways, bool big) => AddBossFx(BossFx.DragonUpheaval, at, new BossContext { Size = reach * Ppu, Dir = way, Count = ways, Big = big });
            // It comes round from the side its head has just turned away to, down over the floor nearest us.
            void Sweeps() => AddBossFx(BossFx.DragonSweep, at, new BossContext { Size = hazard.Size * Ppu, Width = hazard.Width, Dir = way, Count = 1 });
            void Beats()
            {
                var from = body == null ? at : body.Position + dragon.Chest;
                _dragonBeats = Time.time + BossEffects.DragonPulseHands;
                AddBossFx(BossFx.DragonPulse, from, new BossContext { Size = hazard.Size * Ppu, Inner = (from.y - at.y) * Ppu, Big = kind == "swell" });
                Say(Sound.DragonHeart, from);
            }

            // How strongly the shape itself burns under what is laid, and whether bits of the floor come up out of it.
            float burns = 0.4f;
            bool breaks = false;
            switch (kind)
            {
                case "left_paw": case "right_paw": case "both_paw":
                {
                    // Down and in across it: the left from its left, the right from its right.
                    float across = kind == "both_paw" ? (hazard.Id & 1) == 0 ? 1 : -1 : kind == "left_paw" ? 1 : -1;
                    var side = new Vector3(-lies.y, lies.x, 0) * across;
                    var from = at + side * hazard.Size * 0.75f - lies * hazard.Size * 0.35f + new Vector3(0, 1.4f, 0);
                    KyleLine(from, at - side * hazard.Size * 0.5f + lies * hazard.Size * 0.45f, 0.9f, DragonFire, 0, BossStroke.Claw);
                    AddBossFx(BossFx.DragonRake, at, new BossContext { Size = hazard.Size * Ppu * 0.62f, Dir = Mathf.Atan2((lies - side * 0.5f).y, (lies - side * 0.5f).x) * Mathf.Rad2Deg });
                    Say(Sound.DragonSlam, at);
                    Jolt(kind == "both_paw" ? 0.42f : 0.32f, kind == "both_paw" ? 0.08f : 0.05f);
                    breaks = true;
                    break;
                }
                case "left_crack": case "right_crack":
                    // The floor goes, out from the paw.
                    Lane(BossFx.DragonGash);
                    Say(Sound.DragonCrack, at, 0.8f);
                    Jolt(0.18f);
                    burns = 0.3f;
                    break;
                case "both_ring": case "rim": case "rim2":
                    Hoop(false, FxRamp.Dust);
                    Say(kind == "both_ring" ? Sound.DragonCrack : Sound.DragonTail, at, 0.7f);
                    Jolt(0.2f);
                    burns = 0.25f;
                    break;
                case "lash": case "lash2":
                    // Its tail comes round low over the floor behind it.
                    Sweeps();
                    Say(Sound.DragonTail, at);
                    Jolt(0.3f, 0.05f);
                    burns = 0.3f;
                    break;
                case "spike":
                    // Spines off its back, thrown flat.
                    Lane(BossFx.DragonSpike);
                    Say(Sound.DragonSpike, at, 0.9f);
                    Jolt(0.14f);
                    burns = 0.25f;
                    break;
                case "neck":
                    Breathes(hazard.Size * 0.92f, hazard.Width);
                    Hear(Sound.DragonFlame, mouth, 0.75f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                    burns = 0.25f;
                    break;
                case "puff":
                    Breathes(hazard.Size * 0.95f, hazard.Width);
                    ScreenFlash(Faded(DragonFire, 0.12f), 0.16f);
                    Say(Sound.DragonFlame, mouth);
                    Jolt(0.3f, 0.04f);
                    burns = 0.3f;
                    break;
                case "maw": case "maw2": case "maw3":
                    // What goes to its sides or behind it parts from its heart instead.
                    if (Vector3.Dot(along, lies) > 0.5f) Breathes(hazard.Size * 0.95f, hazard.Width, FxRamp.Danger);
                    else AddBossFx(BossFx.DragonFlame, at, new BossContext { Size = hazard.Size * 0.95f * Ppu, Width = hazard.Width, Dir = way, Ramp = FxRamp.Danger });
                    ScreenFlash(Faded(DragonFire, 0.1f), 0.16f);
                    Say(Sound.DragonFlame, mouth);
                    Jolt(0.3f, 0.04f);
                    burns = 0.3f;
                    break;
                case "ember":
                {
                    // A mouthful of it, carried on the way it was blown.
                    var blown = body == null ? along : at - mouth;
                    AddBossFx(BossFx.DragonBlaze, at, new BossContext { Size = hazard.Size * Ppu, Dir = Mathf.Atan2(blown.y, blown.x) * Mathf.Rad2Deg, Big = true });
                    Say(Sound.DragonMeteor, at, 0.9f);
                    Jolt(0.34f, 0.06f);
                    break;
                }
                case "burst": case "clap": case "pull3":
                    // All it has drawn in, opening as a star: eight points for the lanes it came along, four for its figure.
                    AddBossFx(BossFx.DragonStarburst, at, new BossContext { Size = hazard.Size * Ppu, Dir = kind == "clap" ? 45 : kind == "pull3" ? way : 0, Count = kind == "pull3" ? 8 : 4, Big = kind != "pull3" });
                    Say(kind == "clap" ? Sound.DragonSlam : Sound.DragonMeteor, at, 0.9f);
                    Jolt(0.34f, 0.06f);
                    burns = 0.35f;
                    break;
                case "draw": case "draw2":
                    // Drawn in along each: it runs from the far end to its breast.
                    Lane(BossFx.DragonBolt);
                    Say(Sound.DragonInhale, at);
                    Jolt(0.12f);
                    burns = 0.22f;
                    break;
                case "pull": case "pull2":
                    Hoop(true, FxRamp.Holy);
                    Say(Sound.DragonInhale, at, 0.8f);
                    Jolt(0.14f);
                    burns = 0.22f;
                    break;
                case "dive":
                    Heaves(hazard.Size, 6, false);
                    ScreenFlash(Faded(DragonGold, 0.12f), 0.14f);
                    Say(Sound.DragonCrash, at);
                    Jolt(0.6f, 0.12f);
                    breaks = true;
                    break;
                case "wake":
                    Hoop(false, FxRamp.Dust);
                    Say(Sound.DragonCrack, at, 0.6f);
                    Jolt(0.22f);
                    burns = 0.25f;
                    break;
                case "wake_gust":
                    // The floor goes on breaking out from where it came down.
                    Lane(BossFx.DragonRift);
                    Say(Sound.DragonWing, at);
                    Jolt(0.16f);
                    burns = 0.25f;
                    break;
                case "shed1": case "shed2": case "shed3": case "fall_mid":
                    Fallen(hazard.Size, kind == "fall_mid");
                    Say(Sound.DragonMeteor, at, kind == "fall_mid" ? 1 : 0.7f);
                    if (kind == "fall_mid") ScreenFlash(Faded(DragonStar, 0.2f), 0.2f);
                    Jolt(kind == "fall_mid" ? 0.55f : 0.2f, kind == "fall_mid" ? 0.1f : 0);
                    breaks = true;
                    break;
                case "chain":
                    KeepDragonStar(hazard.Cause, at);
                    KeepDragonStar(hazard.Cause, at + along * hazard.Size);
                    Lane(BossFx.DragonLinks);
                    Say(Sound.DragonChain, at, 0.9f);
                    Jolt(0.14f);
                    burns = 0.2f;
                    break;
                case "shut": case "shut2": case "flare":
                    Hoop(kind != "flare", FxRamp.Gold);
                    Say(kind == "flare" ? Sound.DragonWing : Sound.DragonChain, at);
                    Jolt(0.24f);
                    burns = 0.22f;
                    break;
                case "beat1": case "beat2": case "beat3": case "beat4":
                    Beats();
                    Jolt(0.26f, 0.03f);
                    burns = 0.3f;
                    break;
                // ---- 떨어지는 별비, 붉은 초신성 ----
                case "lift":
                    Heaves(hazard.Size, 8, true);
                    for (int i = 0; i < 4; i++)
                        AddBossFx(BossFx.DragonGust, at, new BossContext { Size = hazard.Size * Ppu, Width = 60, Dir = i * 90 + 20 });
                    Say(Sound.DragonWing, at);
                    Say(Sound.DragonSlam, at, 0.8f);
                    Jolt(0.45f, 0.06f);
                    breaks = true;
                    break;
                case "seed":
                    // It goes into the glass and stays there.
                    Fallen(hazard.Size, false);
                    Say(Sound.DragonMeteor, at, 0.8f);
                    Jolt(0.22f, 0.03f);
                    break;
                case "lane":
                {
                    var (from, far) = DragonLane(hazard);
                    AddBossFx(BossFx.DragonStreak, from, new BossContext { Size = far * Ppu, Width = hazard.Width * Ppu, Dir = way });
                    Say(Sound.DragonRainFall, at + along * 20);
                    Say(Sound.DragonWing, at + along * 20, 0.7f);
                    ScreenFlash(Faded(DragonFire, 0.08f), 0.12f);
                    Jolt(0.32f, 0.03f);
                    break;
                }
                case "bloom":
                    // What it had in it is out, and there is a pit.
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = hazard.Size * Ppu });
                    ScreenFlash(Faded(DragonGold, 0.12f), 0.14f);
                    Say(Sound.DragonMeteor, at);
                    Jolt(0.36f, 0.05f);
                    break;
                case "plunge":
                    Heaves(hazard.Size * 1.2f, 8, true);
                    ScreenFlash(Faded(DragonGold, 0.18f), 0.18f);
                    Say(Sound.DragonCrash, at);
                    Jolt(0.7f, 0.14f);
                    breaks = true;
                    break;
                case "quake":
                    AddDragonShower(hazard, at);
                    Shockwave(at, 15, DragonGold, bold: true);
                    Say(Sound.DragonCrack, at);
                    Say(Sound.DragonSlam, at, 0.8f);
                    Jolt(0.45f, 0.06f);
                    break;
                case "choke":
                    // Down its neck into the pit, and that is one no longer.
                    if (body != null)
                    {
                        var to = at - mouth;
                        AddBossFx(BossFx.DragonFlame, mouth, new BossContext { Size = to.magnitude * Ppu * 1.08f, Width = 24, Dir = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg });
                    }
                    Fallen(hazard.Size, true);
                    ScreenFlash(Faded(DragonFire, 0.12f), 0.16f);
                    Say(Sound.DragonFlame, at);
                    Jolt(0.34f, 0.05f);
                    break;
                case "tail":
                    // Round over the part of the crater behind it, and all it goes over burns.
                    Sweeps();
                    Flame(at, 14.5f, hazard.Width);
                    Say(Sound.DragonTail, at);
                    Say(Sound.DragonFlame, at);
                    ScreenFlash(Faded(DragonFire, 0.1f), 0.14f);
                    Jolt(0.5f, 0.08f);
                    break;
                case "last":
                    // The great one, over all of it.
                    AddDragonShower(hazard, at);
                    Fallen(8, true);
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = 16.5f * Ppu });
                    Shockwave(at, 16.5f, DragonGold, bold: true);
                    ScreenFlash(Faded(DragonGold, 0.3f), 0.3f);
                    Say(Sound.DragonCrash, at);
                    Jolt(0.8f, 0.14f);
                    break;
                case "wing":
                {
                    // Off the whole of that wing: its wind, and the star's fire carried in it.
                    var from = dragon == null ? at : at + along * 2;
                    for (int i = -2; i <= 2; i++)
                        AddBossFx(BossFx.DragonGust, from, new BossContext { Size = 14 * Ppu, Width = 90, Dir = way + i * hazard.Width / 5 });
                    Flame(from, 14.5f, hazard.Width - 20);
                    Say(Sound.DragonWing, at);
                    Say(Sound.DragonFlame, at, 0.8f);
                    ScreenFlash(Faded(DragonFire, 0.1f), 0.14f);
                    Jolt(0.45f, 0.06f);
                    break;
                }
                case "crown":
                    Breathes(14, hazard.Width);
                    ScreenFlash(Faded(DragonFire, 0.14f), 0.18f);
                    Say(Sound.DragonFlame, mouth);
                    Say(Sound.DragonRoar, mouth, 0.6f);
                    Jolt(0.5f, 0.07f);
                    break;
                case "swell":
                    // Out to where it now reaches, all of what was in its breast.
                    Beats();
                    ScreenFlash(Faded(DragonFire, 0.1f), 0.16f);
                    Jolt(0.3f, 0.04f);
                    break;
                case "cave":
                    AddBossFx(BossFx.DragonCaved, at, DragonCaveOf(hazard, 1));
                    ScreenFlash(Faded(DragonFire, 0.14f), 0.16f);
                    Say(Sound.DragonInhale, at);
                    Say(Sound.DragonCrack, at, 0.7f);
                    Jolt(0.36f, 0.04f);
                    break;
                case "ray": case "flip": case "shell":
                    AddBossFx(BossFx.DragonRay, at, new BossContext { Size = 17 * Ppu, Width = hazard.Width, Dir = way });
                    if (!once) break;
                    if (kind == "shell") AddBossFx(BossFx.DragonNova, at, new BossContext { Size = 17 * Ppu });
                    ScreenFlash(Faded(DragonGold, kind == "shell" ? 0.4f : 0.16f), kind == "shell" ? 0.4f : 0.18f);
                    Say(kind == "shell" ? Sound.DragonNovaRelease : Sound.DragonFlame, at);
                    if (kind != "shell") Say(Sound.DragonWing, at, 0.8f);
                    Jolt(kind == "shell" ? 0.8f : 0.45f, kind == "shell" ? 0.14f : 0.06f);
                    break;
                case "core":
                    Heaves(hazard.Size * 0.9f, 8, true);
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = hazard.Size * Ppu });
                    ScreenFlash(Faded(DragonGold, 0.24f), 0.3f);
                    Say(Sound.DragonNovaRelease, at);
                    Jolt(0.7f, 0.14f);
                    break;
            }
            // The whole crater but one place burning as a mark burns would be a screen of one colour, and hide where to go
            // next: what fell is drawn star by star (DragonShowerFell), and the shape itself is hardly more than a breath.
            bool all = SceneOf(hazard) is DragonPlace && TakesCrater(hazard);
            BlastLanded(hazard, hazard.Shape == HazardShape.Share ? (FxRamp?)null : SurgeRamp(hazard), sparks: all, chunks: all || breaks, light: !all, wave: all, strength: burns, leaves: !all);
            if (_blasts.Count > 0 && FinisherBlow(hazard)) _blasts[_blasts.Count - 1].Strength *= all ? 0.3f : 0.55f;
            return true;
        }

        void AddDragonShower(HazardState hazard, Vector3 at)
        {
            if (BeatOf(hazard) is BossBeat beat) AddBossFx(BossFx.DragonShowerFell, at, DragonShowerOf(hazard, beat, 1));
        }

        // Its parts' own marks are not drawn at all: the dragon is.
        static bool DrawDragonProp(PropState prop) => prop.Kind == PropKind.Limb;
    }
}
