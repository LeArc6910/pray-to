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
                dragon.Motion.Tell(beat.Id, run, lands - now, beat.Id == "neck" ? beat.Turn + run * beat.Spin : 0);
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
                case "stray1": case "stray2":
                    AddBossFx(BossFx.DragonStreak, at, new BossContext { Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Dir = way, Seed = hazard.Id });
                    Say(Sound.DragonRainFall, at);
                    ScreenFlash(Faded(DragonFire, 0.12f), 0.12f);
                    Jolt(0.3f, 0.03f);
                    break;
                case "last":
                    Strike(true);
                    Explode(at, hazard.Size * 0.5f, FxRamp.Fire, big: true);
                    Shockwave(at, hazard.Size * 1.4f, DragonGold, bold: true);
                    ScreenFlash(Faded(DragonGold, 0.34f), 0.3f);
                    Say(Sound.DragonCrash, at);
                    Jolt(0.7f, 0.14f);
                    break;
                case "rock":
                    Chips(at, Vector3.up, FxRamp.Dust, 12, 26, 200);
                    Cracks(at, hazard.Size, 6);
                    Say(Sound.DragonCrack, at);
                    Jolt(0.3f);
                    break;
                case "flame":
                    Flame(once || Vector3.Dot(along, lies) > 0.5f ? mouth : at, hazard.Size * 0.95f, hazard.Width, true);
                    Say(Sound.DragonFlame, at);
                    Jolt(0.22f);
                    break;
                case "nova1": case "nova2": case "nova3":
                {
                    AddBossFx(BossFx.DragonNova, at, new BossContext { Size = hazard.Size * Ppu, Count = kind[4] - '0', Seed = hazard.Id });
                    Shockwave(at, hazard.Size, DragonGold, bold: true);
                    ScreenFlash(Faded(DragonGold, kind == "nova3" ? 0.55f : 0.42f), 0.4f);
                    Say(Sound.DragonNovaRelease, at);
                    Jolt(kind == "nova3" ? 0.8f : 0.6f, 0.14f);
                    break;
                }
            }
            return false;
        }

        // Stones of its star that stand in the crater for the red nova's shade: pieces of the thing that fell here
        // (PropKind.Boulder while it is about). Its parts' own marks are not drawn at all: the dragon is.
        bool DrawDragonProp(PropState prop)
        {
            if (prop.Kind == PropKind.Limb) return true;
            if (prop.Kind != PropKind.Boulder || _bossInView?.Id != DragonId) return false;
            if (!_dragonStones.TryGetValue(prop.Id, out var stone))
            {
                stone = (Renderer(_root.transform, "Star stone", DragonStoneSprite(prop.Id & 3), Color.white), Time.time);
                _dragonStones[prop.Id] = stone;
            }
            _dragonStonesSeen.Add(prop.Id);
            // Up out of the floor, a little past where it stops.
            float up = Mathf.Clamp01((Time.time - stone.Since) / 0.22f);
            stone.Renderer.transform.localScale = new Vector3(1.12f - 0.12f * up, up < 0.8f ? up / 0.8f * 1.12f : 1.12f - (up - 0.8f) * 0.6f, 1);
            stone.Renderer.transform.localPosition = At3(prop.Position) + new Vector3(0, -prop.Radius * 0.75f, 0);
            stone.Renderer.sortingOrder = FootOrder(prop.Position.Y - prop.Radius * 0.5f);
            return true;
        }

        // Those gone: burst apart, and their red light with them.
        void ClearDragonStones()
        {
            if (_dragonStones.Count > _dragonStonesSeen.Count)
            {
                _dragonStonesGone.Clear();
                foreach (var pair in _dragonStones)
                {
                    if (_dragonStonesSeen.Contains(pair.Key)) continue;
                    var at = pair.Value.Renderer.transform.localPosition + new Vector3(0, 1, 0);
                    AddBossFx(BossFx.DragonStrike, at, new BossContext { Size = 2 * Ppu, Seed = pair.Key });
                    Chips(at, Vector3.up, FxRamp.Dust, 10, 30, 260);
                    Hear(Sound.DragonCrack, at, 0.8f);
                    Object.Destroy(pair.Value.Renderer.gameObject);
                    _dragonStonesGone.Add(pair.Key);
                }
                foreach (int id in _dragonStonesGone) _dragonStones.Remove(id);
            }
            _dragonStonesSeen.Clear();
        }

        static Sprite DragonStoneSprite(int kind) => Sprites.Standing("dragon/stone/" + kind, () => RedDragonArt.Stone(kind));

        readonly Dictionary<int, (SpriteRenderer Renderer, float Since)> _dragonStones = new Dictionary<int, (SpriteRenderer, float)>();
        readonly HashSet<int> _dragonStonesSeen = new HashSet<int>();
        readonly List<int> _dragonStonesGone = new List<int>();
    }
}
