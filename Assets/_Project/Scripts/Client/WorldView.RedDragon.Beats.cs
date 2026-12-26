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
            if (body.BossState == BossState.Approach || body.BossState == BossState.Stun) _dragonStrokes.Clear();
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

        // Its own over the shared landing of each: always false, for the landing itself is laid after (BossBlow).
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
            void Flame(Vector3 from, float reach, float wide, bool big) =>
                AddBossFx(BossFx.DragonFlame, from, new BossContext { Size = reach * Ppu, Width = wide, Dir = way, Seed = hazard.Id, Big = big });
            void Strike(bool big)
            {
                AddBossFx(BossFx.DragonStrike, at, new BossContext { Size = hazard.Size * Ppu * 0.8f, Seed = hazard.Id, Big = big });
                Cracks(at, hazard.Size * 0.8f, big ? 9 : 5);
            }

            switch (kind)
            {
                case "left_paw": case "right_paw": case "both_paw":
                {
                    // Down and in across it: the left from its left, the right from its right.
                    float across = kind == "both_paw" ? (hazard.Id & 1) == 0 ? 1 : -1 : kind == "left_paw" ? 1 : -1;
                    var side = new Vector3(-lies.y, lies.x, 0) * across;
                    var from = at + side * hazard.Size * 0.75f - lies * hazard.Size * 0.35f + new Vector3(0, 1.4f, 0);
                    KyleLine(from, at - side * hazard.Size * 0.5f + lies * hazard.Size * 0.45f, 1.5f, DragonFire, 0, BossStroke.Claw);
                    AddBossFx(BossFx.DragonRake, at, new BossContext { Size = hazard.Size * Ppu * 0.62f, Dir = Mathf.Atan2((lies - side * 0.5f).y, (lies - side * 0.5f).x) * Mathf.Rad2Deg, Seed = hazard.Id });
                    Cracks(at, hazard.Size * 0.9f, 7);
                    Chips(at, Vector3.up, FxRamp.Dust, 10, 34, 200);
                    Say(Sound.DragonSlam, at);
                    Jolt(kind == "both_paw" ? 0.42f : 0.32f, kind == "both_paw" ? 0.08f : 0.05f);
                    break;
                }
                case "left_crack": case "right_crack":
                    // The floor goes, out from the paw.
                    for (int i = 0; i < 4; i++)
                    {
                        float far = hazard.Size * (0.2f + 0.22f * i);
                        var here = at + along * far;
                        Later(i * 0.035f, () => Chips(here, Vector3.up, i % 2 == 0 ? FxRamp.Dust : FxRamp.Fire, 3, 18, 110));
                    }
                    KyleLine(at, at + along * hazard.Size, 0.8f, DragonStar, 0, BossStroke.Flame);
                    Say(Sound.DragonCrack, at, 0.8f);
                    Jolt(0.18f);
                    break;
                case "both_ring": case "rim": case "rim2":
                    Shockwave(at, hazard.Size, kind == "both_ring" ? DragonFire : DragonGold, bold: true);
                    if (body != null && kind != "both_ring") Chips(body.Position + dragon.Tail, Vector3.up, FxRamp.Dust, 8, 34, 180);
                    Say(kind == "both_ring" ? Sound.DragonCrack : Sound.DragonTail, at, 0.7f);
                    Jolt(0.2f);
                    break;
                case "lash": case "lash2":
                {
                    // Its tail comes round low over the floor behind it.
                    KyleArc(at, along, hazard.Size * 0.92f, Mathf.Min(hazard.Width, 200), 1.6f, DragonGold, BossStroke.Echo);
                    for (int i = -3; i <= 3; i++)
                    {
                        float turn = (way + i * 28) * Mathf.Deg2Rad;
                        var out_ = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0);
                        Chips(at + out_ * hazard.Size * 0.72f, out_ + new Vector3(0, 0.6f, 0), FxRamp.Dust, 3, 30, 60);
                    }
                    Say(Sound.DragonTail, at);
                    Jolt(0.3f, 0.05f);
                    break;
                }
                case "spike":
                    // Spines off its back, thrown flat.
                    KyleLine(at, at + along * hazard.Size, 1.1f, DragonGold, 0, BossStroke.Spear);
                    Chips(at + along * hazard.Size * 0.9f, along, FxRamp.Dust, 4, 24, 70);
                    Say(Sound.DragonSpike, at, 0.9f);
                    Jolt(0.14f);
                    break;
                case "neck":
                    Flame(mouth, hazard.Size * 0.92f, hazard.Width, false);
                    Hear(Sound.DragonFlame, mouth, 0.75f);
                    if (Settings.ScreenShake) _shake = Mathf.Max(_shake, 0.12f);
                    break;
                case "puff": case "maw": case "maw2": case "maw3":
                    // Of the two it breathes last, one is behind it: that comes up out of the floor by its breast instead.
                    Flame(Vector3.Dot(along, lies) > -0.2f ? mouth : at, hazard.Size * 0.95f, hazard.Width, true);
                    ScreenFlash(Faded(DragonFire, 0.12f), 0.16f);
                    Say(Sound.DragonFlame, mouth);
                    Jolt(0.3f, 0.04f);
                    break;
                case "ember": case "burst": case "clap": case "pull3":
                    Strike(kind == "burst");
                    if (kind == "clap" && body != null)
                    {
                        // Its breast comes down on what the chain has drawn in.
                        Chips(body.Position + dragon.Chest, Vector3.up, FxRamp.Fire, 12, 40, 240);
                        Say(Sound.DragonSlam, at);
                    }
                    else Say(Sound.DragonMeteor, at, 0.9f);
                    Jolt(0.34f, 0.06f);
                    break;
                case "draw": case "draw2":
                    // Drawn in along each: it runs from the far end to its breast.
                    KyleLine(at + along * hazard.Size, at, 1.1f, DragonStar, 0, BossStroke.Flame);
                    Say(Sound.DragonInhale, at);
                    Jolt(0.12f);
                    break;
                case "pull": case "pull2":
                    AddFlash(at, hazard.Size, DragonStar, FlashKind.Ring);
                    Say(Sound.DragonInhale, at, 0.8f);
                    Jolt(0.14f);
                    break;
                case "dive":
                    Explode(at, hazard.Size * 0.6f, FxRamp.Dust, big: true);
                    AddBossFx(BossFx.DragonRake, at, new BossContext { Size = hazard.Size * Ppu * 0.7f, Dir = way, Seed = hazard.Id });
                    Cracks(at, hazard.Size * 1.1f, 11);
                    Shockwave(at, hazard.Size * 1.3f, DragonFire, bold: true);
                    ScreenFlash(Faded(DragonGold, 0.16f), 0.14f);
                    Say(Sound.DragonCrash, at);
                    Jolt(0.6f, 0.12f);
                    break;
                case "wake":
                    Shockwave(at, hazard.Size, DragonGold, bold: true);
                    Say(Sound.DragonCrack, at, 0.6f);
                    Jolt(0.22f);
                    break;
                case "wake_gust":
                    AddBossFx(BossFx.DragonGust, at, new BossContext { Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Dir = way, Seed = hazard.Id });
                    Say(Sound.DragonWing, at);
                    Jolt(0.16f);
                    break;
                case "shed1": case "shed2": case "shed3": case "fall_mid":
                    Strike(kind == "fall_mid");
                    Say(Sound.DragonMeteor, at, kind == "fall_mid" ? 1 : 0.7f);
                    if (kind == "fall_mid") ScreenFlash(Faded(DragonStar, 0.24f), 0.2f);
                    Jolt(kind == "fall_mid" ? 0.55f : 0.2f, kind == "fall_mid" ? 0.1f : 0);
                    break;
                case "chain":
                    AddBossFx(BossFx.DragonChainSnap, at, new BossContext { Size = hazard.Size * Ppu, Dir = way, Seed = hazard.Id });
                    Say(Sound.DragonChain, at, 0.9f);
                    Jolt(0.14f);
                    break;
                case "shut": case "shut2": case "flare":
                    Shockwave(at, hazard.Size, DragonStar, bold: true);
                    AddFlash(at, hazard.Size, DragonFire, FlashKind.Ring);
                    Say(kind == "flare" ? Sound.DragonWing : Sound.DragonChain, at);
                    Jolt(0.24f);
                    break;
                case "beat1": case "beat2": case "beat3": case "beat4":
                {
                    var from = body == null ? at : body.Position + dragon.Chest;
                    AddBossFx(BossFx.DragonPulse, from, new BossContext { Size = hazard.Size * Ppu, Inner = (from.y - at.y) * Ppu, Seed = hazard.Id });
                    Say(Sound.DragonHeart, from);
                    Jolt(0.26f, 0.03f);
                    break;
                }
                // ---- 떨어지는 별비, 붉은 초신성 ----
                case "lift":
                    Explode(at, 3.4f, FxRamp.Dust, big: true);
                    Shockwave(at, hazard.Size, DragonGold, bold: true);
                    for (int i = 0; i < 6; i++)
                        AddBossFx(BossFx.DragonGust, at, new BossContext { Size = hazard.Size * Ppu, Width = 60, Dir = i * 60 + 20, Seed = hazard.Id + i });
                    Cracks(at, hazard.Size * 0.6f, 8);
                    Say(Sound.DragonWing, at);
                    Say(Sound.DragonSlam, at, 0.8f);
                    Jolt(0.45f, 0.06f);
                    break;
                case "seed":
                    // It goes into the glass and stays there.
                    Strike(false);
                    Shockwave(at, hazard.Size * 1.2f, DragonStar);
                    Say(Sound.DragonMeteor, at, 0.8f);
                    Jolt(0.22f, 0.03f);
                    break;
                case "lane":
                {
                    var (from, far) = DragonLane(hazard);
                    AddBossFx(BossFx.DragonStreak, from, new BossContext { Size = far * Ppu, Width = hazard.Width * Ppu, Dir = way, Seed = hazard.Id });
                    for (int i = 0; i < 2; i++) AddBossFx(BossFx.DragonGust, from, new BossContext { Size = far * Ppu, Width = hazard.Width * Ppu, Dir = way, Seed = hazard.Id + i });
                    Say(Sound.DragonRainFall, at + along * 20);
                    Say(Sound.DragonWing, at + along * 20, 0.7f);
                    ScreenFlash(Faded(DragonFire, 0.1f), 0.12f);
                    Jolt(0.32f, 0.03f);
                    break;
                }
                case "bloom":
                    // What it had in it is out, and there is a pit.
                    Explode(at, 3, FxRamp.Fire, big: true);
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = hazard.Size * Ppu, Seed = hazard.Id });
                    Shockwave(at, hazard.Size, DragonGold, bold: true);
                    Cracks(at, hazard.Size * 0.9f, 9);
                    ScreenFlash(Faded(DragonGold, 0.14f), 0.14f);
                    Say(Sound.DragonMeteor, at);
                    Jolt(0.36f, 0.05f);
                    break;
                case "plunge":
                    Explode(at, hazard.Size * 0.6f, FxRamp.Dust, big: true);
                    AddBossFx(BossFx.DragonStrike, at, new BossContext { Size = hazard.Size * Ppu * 0.75f, Seed = hazard.Id, Big = true });
                    Cracks(at, hazard.Size * 1.2f, 13);
                    Shockwave(at, hazard.Size * 1.4f, DragonFire, bold: true);
                    ScreenFlash(Faded(DragonGold, 0.22f), 0.18f);
                    Say(Sound.DragonCrash, at);
                    Jolt(0.7f, 0.14f);
                    break;
                case "quake":
                    AddDragonShower(hazard, at);
                    Shockwave(at, 15, DragonGold, bold: true);
                    Cracks(at, 7, 10);
                    Say(Sound.DragonCrack, at);
                    Say(Sound.DragonSlam, at, 0.8f);
                    Jolt(0.45f, 0.06f);
                    break;
                case "choke":
                    // Down its neck into the pit, and that is one no longer.
                    if (body != null)
                    {
                        var to = at - mouth;
                        AddBossFx(BossFx.DragonFlame, mouth, new BossContext { Size = to.magnitude * Ppu * 1.08f, Width = 24, Dir = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg, Seed = hazard.Id, Big = true });
                    }
                    Strike(true);
                    Explode(at, hazard.Size * 0.7f, FxRamp.Fire, big: true);
                    ScreenFlash(Faded(DragonFire, 0.14f), 0.16f);
                    Say(Sound.DragonFlame, at);
                    Jolt(0.34f, 0.05f);
                    break;
                case "tail":
                {
                    // Round over the half of the crater behind it, and all it goes over burns.
                    for (int i = 0; i < 3; i++)
                        KyleArc(at, along, 6.5f + 4 * i, Mathf.Min(hazard.Width, 200), 1.8f, DragonFire, BossStroke.Echo);
                    for (int i = -5; i <= 5; i++)
                    {
                        float turn = (way + i * hazard.Width / 11) * Mathf.Deg2Rad;
                        var out_ = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0);
                        Chips(at + out_ * (7 + (i & 1) * 4), out_ + new Vector3(0, 0.6f, 0), FxRamp.Fire, 4, 34, 60);
                    }
                    for (int i = 0; i < 2; i++) Flame(at, 14.5f, hazard.Width, true);
                    Say(Sound.DragonTail, at);
                    Say(Sound.DragonFlame, at);
                    ScreenFlash(Faded(DragonFire, 0.12f), 0.14f);
                    Jolt(0.5f, 0.08f);
                    break;
                }
                case "last":
                    // The great one, over all of it.
                    AddDragonShower(hazard, at);
                    AddBossFx(BossFx.DragonStrike, at, new BossContext { Size = 8 * Ppu, Seed = hazard.Id, Big = true });
                    Cracks(at, 9, 14);
                    Explode(at, 5, FxRamp.Fire, big: true);
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = 16.5f * Ppu, Seed = hazard.Id });
                    Shockwave(at, 16.5f, DragonGold, bold: true);
                    ScreenFlash(Faded(DragonGold, 0.34f), 0.3f);
                    Say(Sound.DragonCrash, at);
                    Jolt(0.8f, 0.14f);
                    break;
                case "wing":
                {
                    // Off the whole of that wing: its wind, and the star's fire carried in it.
                    var from = dragon == null ? at : at + along * 2;
                    for (int i = -2; i <= 2; i++)
                        AddBossFx(BossFx.DragonGust, from, new BossContext { Size = 14 * Ppu, Width = 90, Dir = way + i * hazard.Width / 5, Seed = hazard.Id + i });
                    for (int i = 0; i < 2; i++) Flame(from, 14.5f, hazard.Width - 20, true);
                    Say(Sound.DragonWing, at);
                    Say(Sound.DragonFlame, at, 0.8f);
                    ScreenFlash(Faded(DragonFire, 0.12f), 0.14f);
                    Jolt(0.45f, 0.06f);
                    break;
                }
                case "crown":
                    for (int i = -1; i <= 1; i++)
                        AddBossFx(BossFx.DragonFlame, mouth, new BossContext { Size = 14 * Ppu, Width = hazard.Width / 3 + 14, Dir = way + i * hazard.Width / 3, Seed = hazard.Id + i, Big = true });
                    ScreenFlash(Faded(DragonFire, 0.16f), 0.18f);
                    Say(Sound.DragonFlame, mouth);
                    Say(Sound.DragonRoar, mouth, 0.6f);
                    Jolt(0.5f, 0.07f);
                    break;
                case "swell":
                {
                    // Out to where it now reaches, all of what was in its breast.
                    var from = body == null ? at : body.Position + dragon.Chest;
                    AddBossFx(BossFx.DragonPulse, from, new BossContext { Size = hazard.Size * Ppu, Inner = (from.y - at.y) * Ppu, Seed = hazard.Id });
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = hazard.Size * Ppu, Seed = hazard.Id });
                    Shockwave(at, hazard.Size, DragonStar, bold: true);
                    ScreenFlash(Faded(DragonFire, 0.12f), 0.16f);
                    Say(Sound.DragonHeart, from);
                    Jolt(0.3f, 0.04f);
                    break;
                }
                case "cave":
                    AddBossFx(BossFx.DragonCaved, at, DragonCaveOf(hazard, 1));
                    AddFlash(at, hazard.Width, DragonGold, FlashKind.Ring);
                    ScreenFlash(Faded(DragonFire, 0.16f), 0.16f);
                    Say(Sound.DragonInhale, at);
                    Say(Sound.DragonCrack, at, 0.7f);
                    Jolt(0.36f, 0.04f);
                    break;
                case "ray": case "flip": case "shell":
                    AddBossFx(BossFx.DragonRay, at, new BossContext { Size = 17 * Ppu, Width = hazard.Width, Dir = way, Seed = hazard.Id });
                    if (!once) break;
                    if (kind == "shell")
                    {
                        AddBossFx(BossFx.DragonNova, at, new BossContext { Size = 17 * Ppu, Seed = hazard.Id });
                        Shockwave(at, 17, DragonFire, bold: true);
                    }
                    ScreenFlash(Faded(DragonGold, kind == "shell" ? 0.5f : 0.2f), kind == "shell" ? 0.4f : 0.18f);
                    Say(kind == "shell" ? Sound.DragonNovaRelease : Sound.DragonFlame, at);
                    if (kind != "shell") Say(Sound.DragonWing, at, 0.8f);
                    Jolt(kind == "shell" ? 0.8f : 0.45f, kind == "shell" ? 0.14f : 0.06f);
                    break;
                case "core":
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = hazard.Size * Ppu, Seed = hazard.Id });
                    Cracks(at, hazard.Size * 0.9f, 14);
                    Shockwave(at, hazard.Size, DragonGold, bold: true);
                    ScreenFlash(Faded(DragonGold, 0.45f), 0.35f);
                    Say(Sound.DragonNovaRelease, at);
                    Jolt(0.7f, 0.14f);
                    break;
            }
            // The whole crater but one place burning as a mark burns would be a screen of one colour, and hide where to go
            // next: what fell is drawn star by star (DragonShowerFell), and the shape itself is hardly more than a breath.
            if (!(SceneOf(hazard) is DragonPlace) || !TakesCrater(hazard)) return false;
            BlastLanded(hazard, SurgeRamp(hazard), light: false, leaves: false);
            if (_blasts.Count > 0) _blasts[_blasts.Count - 1].Strength *= 0.3f;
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
