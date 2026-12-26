using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The black hydra's beats (Data/Bosses/boss_beats.csv, Docs/BlackHydra.md): which stroke its heads are told to make for
    // each mark and when it lands, what is shown while one is marked, and what each leaves on the lake's bed. The layers
    // every boss's beats get (WorldView.Surge.cs) go over these.
    sealed partial class WorldView
    {
        // A mark on its way: which one, of which beat of which attack, the how manieth time of it in this one, where it is
        // and when it lands.
        struct HydraStroke
        {
            public int Mark, Key, Run;
            public string Beat;
            public Vector3 At;
            public float Lands;
            public bool Met;
        }

        readonly List<HydraStroke> _hydraStrokes = new List<HydraStroke>();
        readonly List<(HazardState Hazard, BossBeat Beat, float Lands)> _hydraNew = new List<(HazardState, BossBeat, float)>();
        readonly Dictionary<int, float> _hydraStruck = new Dictionary<int, float>();
        // What is over each mouth is shown once in a frame: keys off this one.
        const int HydraMouthsKey = -100;

        // The last beat its body was told of, for the playtests.
        public string HydraBeat { get; private set; } = "";
        // How many of its beats have been given their own effect.
        public int HydraBeatsShown { get; private set; }

        // Tells its body of the marks on the floor, each once and all of a beat together; true on a frame one of them lands in.
        bool TrackHydraStrokes(Body body, Hydra hydra)
        {
            float now = Time.time;
            bool landed = false;
            if (body.BossState == BossState.Approach || body.BossState == BossState.Stun)
            {
                _hydraStrokes.Clear();
                _hydraGrown.Clear();
                _hydraLain.Clear();
            }
            _hydraNew.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Beat == 0 || hazard.Warning == AttackWarning.Safe || BlowOf(hazard).Boss != HydraId || !(BeatOf(hazard) is BossBeat beat)) continue;
                bool known = false;
                foreach (var stroke in _hydraStrokes) known |= stroke.Mark == hazard.Id;
                if (!known) _hydraNew.Add((hazard, beat, now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond));
            }
            _hydraNew.Sort((a, b) => a.Hazard.Beat != b.Hazard.Beat ? a.Hazard.Beat.CompareTo(b.Hazard.Beat) : a.Hazard.Id.CompareTo(b.Hazard.Id));
            for (int i = 0; i < _hydraNew.Count; i++)
            {
                var (hazard, beat, lands) = _hydraNew[i];
                int key = hazard.Cause * 256 + hazard.Beat, run = 0;
                foreach (var stroke in _hydraStrokes)
                {
                    if (stroke.Key != key) continue;
                    if (Mathf.Abs(stroke.Lands - lands) < 0.15f)
                    {
                        run = stroke.Run;
                        // As if on the very same moment: that is how its body knows they are one blow.
                        lands = stroke.Lands;
                        break;
                    }
                    if (stroke.Lands < lands) run = Mathf.Max(run, stroke.Run + 1);
                }
                var at = At3(hazard.Position);
                bool first = i == 0 || _hydraNew[i - 1].Hazard.Beat != hazard.Beat;
                _hydraStrokes.Add(new HydraStroke { Mark = hazard.Id, Key = key, Run = run, Beat = beat.Id, At = at, Lands = lands });
                HydraBeat = beat.Id;
                if (beat.Id == "hole")
                {
                    if (first) HydraHoles(body, hydra, hazard.Beat, run, lands);
                    continue;
                }
                if (body.BossAttack?.Id == "black_pillar") HydraSprouts(hydra, hazard, beat.Id, lands);
                if (body.BossAttack?.Id == "mother_tide") HydraLies(hazard, beat.Id, first, lands);
                hydra.Motion.Tell(beat.Id, run, lands - now, HydraAim(body, hydra, hazard));
            }
            for (int i = _hydraStrokes.Count - 1; i >= 0; i--)
            {
                var stroke = _hydraStrokes[i];
                if (!stroke.Met && now >= stroke.Lands)
                {
                    stroke.Met = landed = true;
                    _hydraStrokes[i] = stroke;
                }
                if (now > stroke.Lands + 6) _hydraStrokes.RemoveAt(i);
            }
            return landed;
        }

        // Where a mark is for its body: a round's middle, a road's or a fan's way out from it; no way at all for what goes
        // all round.
        Bone3 HydraAim(Body body, Hydra hydra, HazardState hazard)
        {
            if (hazard.Shape == HazardShape.Ring) return BeatOf(hazard).Id == "drowsy_q" ? hydra.Own(At3(hazard.Position) - body.Position) : default;
            var at = At3(hazard.Position) - body.Position;
            if (hazard.Shape == HazardShape.Line || hazard.Shape == HazardShape.Cone) at += At3(hazard.Direction).normalized * Mathf.Min(8, hazard.Size * 0.6f);
            return hydra.Own(at);
        }

        // The holes a dive leaves, one for each head there still is: its body is told of three whether there are or not, so
        // that each head keeps its own.
        void HydraHoles(Body body, Hydra hydra, int beat, int run, float lands)
        {
            int next = 0;
            for (int head = 0; head < World.HydraHeads; head++)
            {
                hydra.Motion.Tell("hole", run, lands - Time.time, default);
                hydra.Necks[head].Opens = -99;
                if ((hydra.Cut >> head & 1) != 0) continue;
                while (next < _hydraNew.Count && _hydraNew[next].Hazard.Beat != beat) next++;
                if (next >= _hydraNew.Count) continue;
                hydra.Necks[head].Hole = At3(_hydraNew[next++].Hazard.Position);
                hydra.Necks[head].Opens = lands;
                hydra.Necks[head].Yaw = hydra.Yaw;
            }
        }

        // What the head out of that hole has its eyes on: the mark it is about to spit at (HydraMotion.Chases), else me.
        Vector3 HydraChased(int head, Vector3 hole)
        {
            var (_, hydra) = HydraNear();
            var at = At3(_client.Position);
            float soon = float.MaxValue;
            if (hydra == null) return at;
            foreach (var stroke in _hydraStrokes)
            {
                if (stroke.Beat != "chase" || Time.time > stroke.Lands + 0.3f || stroke.Lands > soon || HydraStanding(hydra, stroke.Run) != head) continue;
                (soon, at) = (stroke.Lands, stroke.At);
            }
            return at;
        }

        // The nth head of those there still are, as its body counts them.
        static int HydraStanding(Hydra hydra, int nth)
        {
            int up = 0;
            for (int i = 0; i < World.HydraHeads; i++) if ((hydra.Cut >> i & 1) == 0) up++;
            if (up == 0) return -1;
            nth %= up;
            for (int i = 0; i < World.HydraHeads; i++) if ((hydra.Cut >> i & 1) == 0 && nth-- == 0) return i;
            return -1;
        }

        // Whose blow one is: 0 the fierce one's, 1 the sly one's, 2 the drowsy one's, -1 all of theirs.
        static int HydraHeadOf(string beat) => beat switch
        {
            "fierce" or "fierce2" or "fierce_q" or "left" or "left2" or "jet_l" => World.HydraHead.Fierce,
            "sly" or "sly_q" or "jet_mid" => World.HydraHead.Sly,
            "drowsy" or "drowsy_q" or "right" or "jet_r" => World.HydraHead.Drowsy,
            _ => (World.HydraHead?)null,
        } is World.HydraHead head ? (int)head : -1;

        // ---- While they are marked ----

        void HydraWarns(HazardState hazard, float progress)
        {
            if (hazard.Warning == AttackWarning.Safe || !(BeatOf(hazard) is BossBeat beat)) return;
            var (body, hydra) = HydraNear();
            var at = At3(hazard.Position);
            float way = hazard.Direction.Angle * Mathf.Rad2Deg, left = (1 - progress) * hazard.Duration / World.TicksPerSecond;
            var c = new BossContext { Form = FieldFormOf(hazard), Size = hazard.Size * Ppu, Dir = way, Progress = progress, Seed = hazard.Id & 0xFFFF };

            // Water drawn up into the mouths that are about to let it go, each once however many marks there are.
            void Fills(int only)
            {
                if (body == null || hydra.Sunk || left > 0.7f) return;
                for (int i = 0; i < World.HydraHeads; i++)
                {
                    if ((hydra.Cut >> i & 1) != 0 || only >= 0 && i != only || !KyleOnce(_hydraStruck, HydraMouthsKey - i, Time.deltaTime * 0.5f)) continue;
                    _bossDraws.Add((BossFx.HydraMaw, new BossContext { Size = 40, Progress = 1 - left / 0.7f, Seed = 11 + i }, body.Position + hydra.Mouth[i]));
                }
            }

            switch (beat.Id)
            {
                case "jet_l": case "jet_r": case "jet_mid": Fills(HydraHeadOf(beat.Id)); break;
                case "splash": case "spit": case "flood": Fills(-1); break;
                case "drop": case "drip": case "drip2": case "drip3": case "drip4": case "chase":
                    _bossDraws.Add((BossFx.HydraDropping, c, at));
                    break;
                case "hole": _bossDraws.Add((BossFx.HydraWell, c, at)); break;
                case "body":
                    c.Count = 1;
                    _bossDraws.Add((BossFx.HydraWell, c, at));
                    // The lake boils over it just before it is through.
                    if (left < 0.45f && HydraNear().Hydra is Hydra under) under.BoilsTill = Time.time + 0.15f;
                    break;
                case "geyser": case "fill": case "fill2":
                    c.Count = 2;
                    _bossDraws.Add((BossFx.HydraWell, c, at));
                    break;
                case "rope": case "rope2":
                    c.Width = hazard.Width * Ppu;
                    _bossDraws.Add((BossFx.HydraBraiding, c, at));
                    break;
                case "yank": case "channel":
                    c.Width = hazard.Width * Ppu;
                    _bossDraws.Add((BossFx.HydraTugging, c, at));
                    break;
                // 검은 물기둥: the lake boils where a neck is on its way up, and all of it before it comes down.
                case "stem": case "twin": case "four": case "eight": case "split":
                case "fierce" when hydra != null && hydra.Sunk: case "sly" when hydra != null && hydra.Sunk: case "drowsy" when hydra != null && hydra.Sunk:
                    _bossDraws.Add((BossFx.HydraWell, c, at));
                    foreach (var grown in _hydraGrown)
                    {
                        // Where it comes from: water runs to it from the stump it grows out of.
                        if (grown.Mark != hazard.Id || !(grown.From is Vector3 from) || Vector3.Distance(from, at) < 1) continue;
                        c.Size = Vector3.Distance(from, at) * Ppu;
                        c.Width = 1.5f * Ppu;
                        c.Dir = Mathf.Atan2(from.y - at.y, from.x - at.x) * Mathf.Rad2Deg;
                        _bossDraws.Add((BossFx.HydraTugging, c, at));
                    }
                    break;
                case "last": Fills(-1); break;
            }
        }

        // The holes its heads are out of go on seething, and what is under the water between them is seen as a shade.
        void DrawHydraWells(Body body, Hydra hydra)
        {
            if (!hydra.Sunk) return;
            foreach (var neck in hydra.Necks)
                if (neck.Up && Time.time > neck.Opens) _bossDraws.Add((BossFx.HydraWell, new BossContext { Size = 2.6f * Ppu, Count = 2, Progress = 0.55f, Seed = 5 }, neck.Hole));
            if (hydra.Motion.High < -4 && _hydraGrown.Count == 0) _bossDraws.Add((BossFx.HydraWell, new BossContext { Size = 5.5f * Ppu, Count = 1, Progress = 0.4f, Seed = 3 }, body.Position));
        }

        // ---- As they land ----

        // Its own over the shared landing of each: always false, for the landing itself is laid after (BossBlow).
        bool HydraLanded(HazardState hazard)
        {
            var (boss, attack) = BlowOf(hazard);
            if (boss != HydraId || hazard.Warning == AttackWarning.Safe) return false;
            string kind = BeatOf(hazard)?.Id ?? "";
            var at = At3(hazard.Position);
            var along = At3(hazard.Direction).normalized;
            if (along == Vector3.zero) along = Vector3.right;
            bool once = KyleOnce(_hydraStruck, hazard.Cause * 256 + hazard.Beat, 0.2f);
            var (body, hydra) = HydraNear();
            int whose = HydraHeadOf(kind);
            HydraBeatsShown++;
            float size = hazard.Size, wide = hazard.Width;
            var c = new BossContext { Form = FieldFormOf(hazard), Size = size * Ppu, Dir = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg, Seed = hazard.Id & 0xFFFF };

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
            void Bites(Vector3 where, float reach, int head, float turn)
            {
                var bite = new BossContext { Size = reach * Ppu, Dir = turn, Count = head, Seed = hazard.Id & 0xFFFF };
                AddBossFx(BossFx.HydraFangs, where, bite);
                AddBossFx(BossFx.HydraHoles, where, bite);
            }
            void Pool(float reach) => AddBossFx(BossFx.HydraPool, at, new BossContext { Size = reach * Ppu, Seed = hazard.Id & 0xFFFF });
            void Column(int up, bool big)
            {
                c.Count = up;
                c.Big = big;
                AddBossFx(BossFx.HydraColumn, at, c);
            }
            void Round(float inner, int inwards, bool big)
            {
                var ring = c;
                (ring.Inner, ring.Count, ring.Big) = (inner * Ppu, inwards, big);
                AddBossFx(BossFx.HydraRings, at, ring);
            }
            // What a neck or its tail was dragged over: wet scales, along the shape of the blow.
            void Print(float inner, float width, int round)
            {
                var print = c;
                (print.Inner, print.Width, print.Count) = (inner * Ppu, width, round);
                AddBossFx(BossFx.HydraScales, at, print);
            }

            switch (kind)
            {
                case "fierce": case "fierce2": case "sly": case "drowsy": case "fierce_q": case "sly_q":
                {
                    // Out of the lake it comes up under one, and bites from there.
                    var from = body == null || hydra.Sunk ? (At3(_client.Position) - at).normalized : (at - body.Position).normalized;
                    Bites(at, size, whose, Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg);
                    Cracks(at, size * 0.8f, whose == 2 ? 8 : 4);
                    Chips(at, Vector3.up, whose == 2 ? FxRamp.Blackwater : FxRamp.Lake, whose == 2 ? 12 : 7, 30, 180);
                    Say(Sound.HydraBite, at, kind.EndsWith("_q") ? 0.75f : 1);
                    // The drowsy one lets all of its weight go.
                    if (whose == 2) Shockwave(at, size * 1.2f, HydraWater, bold: true);
                    Jolt(whose == 2 ? 0.38f : whose == 1 ? 0.26f : kind == "fierce_q" ? 0.18f : 0.24f, whose == 2 ? 0.07f : 0.03f);
                    break;
                }
                case "drowsy_q":
                    // It drops its head in the middle; it is the wave off that which hits.
                    Round(wide, 0, false);
                    Print(wide, 0, 1);
                    Chips(at, Vector3.up, FxRamp.Blackwater, 9, 26, 220);
                    Shockwave(at, size, HydraWater, bold: true);
                    Say(Sound.HydraYawn, at, 0.7f);
                    Jolt(0.26f, 0.03f);
                    break;
                case "necks":
                    Print(0, wide * Ppu, 0);
                    for (int i = 1; i <= 4; i++) Chips(at + along * size * 0.22f * i, Vector3.up, i % 2 == 0 ? FxRamp.Dust : FxRamp.Lake, 3, 24, 160);
                    Cracks(at + along * size * 0.6f, size * 0.4f, 5);
                    Say(Sound.HydraTail, at);
                    Jolt(0.34f, 0.05f);
                    break;
                case "snap":
                    // Three jaws side by side, one after another in a wink.
                    for (int i = 0; i < World.HydraHeads; i++)
                    {
                        if (hydra != null && (hydra.Cut >> i & 1) != 0) continue;
                        int head = i;
                        float turn = c.Dir + (1 - i) * 52;
                        var there = at + new Vector3(Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad), 0) * size * 0.58f;
                        Later(0.05f * i, () => Bites(there, 4.2f, head, turn));
                    }
                    Say(Sound.HydraSnap, at);
                    Jolt(0.4f, 0.08f);
                    break;
                case "jet_l": case "jet_r": case "jet_mid":
                {
                    var mouth = body == null ? at + new Vector3(0, 4, 0) : body.Position + hydra.Mouth[Mathf.Max(0, whose)];
                    c.Width = wide * Ppu;
                    AddBossFx(BossFx.HydraGouge, at, c);
                    (c.Inner, c.Progress) = ((mouth.x - at.x) * Ppu, Mathf.Max(8, (mouth.y - at.y) * Ppu));
                    AddBossFx(BossFx.HydraJet, at, c);
                    Say(Sound.HydraJet, mouth, kind == "jet_mid" ? 1 : 0.6f);
                    Jolt(kind == "jet_mid" ? 0.24f : 0.13f);
                    break;
                }
                case "splash":
                    Column(0, true);
                    Pool(size * 0.85f);
                    Shockwave(at, size * 1.15f, HydraWater, bold: true);
                    Say(Sound.HydraSpew, at);
                    Jolt(0.38f, 0.06f);
                    break;
                case "spit":
                    // They all spit at once at one place and it goes everywhere.
                    Round(0, 0, true);
                    Pool(size * 0.9f);
                    if (body != null)
                        for (int i = 0; i < World.HydraHeads; i++)
                            if ((hydra.Cut >> i & 1) == 0) Chips(body.Position + hydra.Mouth[i], hydra.Along[i], FxRamp.Lake, 8, 40, 40);
                    Say(Sound.HydraSpew, at);
                    Jolt(0.4f, 0.06f);
                    break;
                case "drop":
                    Column(0, false);
                    Pool(size);
                    Say(Sound.HydraRain, at);
                    Jolt(0.22f);
                    break;
                case "channel":
                    c.Width = wide * Ppu;
                    AddBossFx(BossFx.HydraTug, at, c);
                    AddBossFx(BossFx.HydraGouge, at, c);
                    Say(Sound.HydraJet, at, 0.7f);
                    Jolt(0.18f);
                    break;
                case "fill": case "fill2":
                    Round(0, 0, kind == "fill2");
                    Pool(size);
                    Chips(at, Vector3.up, FxRamp.Blackwater, 12, 36, 220);
                    if (once && body != null) Thud(body, 0.24f, 0.7f);
                    Jolt(0.32f, 0.05f);
                    break;
                case "flood":
                    Round(wide, 0, true);
                    Print(wide, 0, 1);
                    Say(Sound.HydraWave, at, 0.8f);
                    Jolt(0.3f, 0.04f);
                    break;
                case "geyser":
                    Column(1, false);
                    Pool(size * 0.8f);
                    Say(Sound.HydraGeyser, at);
                    Jolt(0.34f, 0.04f);
                    break;
                case "left": case "left2": case "right":
                    // From behind it to before it, across its own side.
                    c.Width = wide;
                    c.Count = kind == "right" ? 1 : -1;
                    AddBossFx(BossFx.HydraSweep, at, c);
                    Print(0, wide, c.Count);
                    Say(Sound.HydraTail, at);
                    Jolt(0.34f, 0.05f);
                    break;
                case "rim": case "whip":
                    Round(wide, 0, kind == "whip");
                    Print(wide, 0, kind == "whip" ? 1 : -1);
                    if (body != null) Chips(body.Position + hydra.Tail, Vector3.up, FxRamp.Lake, 10, 36, 180);
                    Say(Sound.HydraTail, at, 0.9f);
                    Jolt(kind == "whip" ? 0.4f : 0.3f, kind == "whip" ? 0.06f : 0.03f);
                    break;
                case "coil":
                    // Drawn tight: the water between them has nowhere to go but in and up.
                    Round(0, 1, true);
                    c.Form = HazardForm.Donut;
                    Print(size * 0.35f, 0, 1);
                    Chips(at, Vector3.up, FxRamp.Lake, 14, 40, 90);
                    Say(Sound.HydraBraid, at);
                    Jolt(0.38f, 0.06f);
                    break;
                case "hole":
                    Column(1, false);
                    Pool(size * 0.7f);
                    Say(Sound.HydraSurface, at, 0.8f);
                    Jolt(0.3f, 0.03f);
                    break;
                case "chase":
                {
                    // Spat from the hole that head is out of.
                    if (hydra != null)
                    {
                        HydraNeck by = null;
                        foreach (var stroke in _hydraStrokes)
                            if (stroke.Mark == hazard.Id && HydraStanding(hydra, stroke.Run) is int head && head >= 0) by = hydra.Necks[head];
                        if (by != null && by.Up)
                        {
                            var there = at - by.Hole;
                            AddBossFx(BossFx.HydraJet, by.Hole, new BossContext { Form = HazardForm.Band, Size = Mathf.Max(3, there.magnitude) * Ppu, Width = 1.6f * Ppu, Dir = Mathf.Atan2(there.y, there.x) * Mathf.Rad2Deg, Progress = 5 * Ppu, Seed = hazard.Id & 0xFFFF });
                        }
                    }
                    Round(0, 0, false);
                    Pool(size);
                    Say(Sound.HydraSpew, at, 0.8f);
                    Jolt(0.26f, 0.03f);
                    break;
                }
                case "body":
                    Column(1, true);
                    Round(0, 0, true);
                    Pool(size);
                    Cracks(at, size * 1.1f, 11);
                    Shockwave(at, size * 1.4f, HydraWater, bold: true);
                    ScreenFlash(Faded(HydraWater, 0.16f), 0.16f);
                    Say(Sound.HydraSurface, at);
                    Jolt(0.6f, 0.12f);
                    break;
                case "rope": case "rope2":
                    c.Width = wide * Ppu;
                    AddBossFx(BossFx.HydraRopeHit, at, c);
                    AddBossFx(BossFx.HydraRopeFell, at, c);
                    for (int i = 1; i <= 3; i++) Cracks(at + along * size * 0.28f * i, wide * 0.6f, 5);
                    Say(Sound.HydraCrack, at);
                    Jolt(0.55f, 0.1f);
                    break;
                case "untwist": case "untwist2":
                    c.Width = wide;
                    c.Count = (hazard.Id & 1) == 0 ? 1 : -1;
                    AddBossFx(BossFx.HydraSweep, at, c);
                    Print(0, wide, c.Count);
                    Say(Sound.HydraBraid, at, 0.9f);
                    Jolt(0.36f, 0.05f);
                    break;
                case "yank":
                    c.Width = wide * Ppu;
                    AddBossFx(BossFx.HydraTug, at, c);
                    AddBossFx(BossFx.HydraGouge, at, c);
                    Say(Sound.HydraYank, at);
                    Jolt(0.32f, 0.05f);
                    break;
                // ---- 검은 물기둥 ----
                case "stem": case "twin": case "four": case "eight": case "split":
                    // A neck comes up through the lake and stands there: water only about its foot, or it would hide it.
                    Column(2, kind == "stem");
                    Pool(size * 0.8f);
                    Chips(at, Vector3.up, FxRamp.Blackwater, kind == "stem" ? 14 : 8, 40, 200);
                    Shockwave(at, size * (kind == "stem" ? 1.5f : 1.15f), HydraWater, bold: kind == "stem");
                    Say(Sound.HydraGeyser, at, kind == "stem" ? 1 : 0.8f);
                    Jolt(kind == "stem" ? 0.5f : 0.34f, kind == "stem" ? 0.08f : 0.04f);
                    break;
                case "pour": case "fall":
                {
                    // All of the lake thrown up and down again, but on the stumps it is kept off (HydraPelt).
                    BossEffects.HydraKept.Clear();
                    foreach (var grown in _hydraGrown)
                    {
                        if (kind == "fall" ? !grown.Root : grown.Gen != HydraNewest()) continue;
                        BossEffects.HydraKept.Add(((grown.At.x - at.x) * Ppu, (grown.At.y - at.y) * Ppu));
                        Shockwave(grown.At, World.StumpDry, HydraGreen, bold: true);
                    }
                    c.Width = World.StumpDry * Ppu;
                    c.Big = kind == "fall";
                    AddBossFx(BossFx.HydraPelt, at, c);
                    ScreenFlash(Faded(kind == "fall" ? HydraWater : HydraDeep, kind == "fall" ? 0.4f : 0.3f), kind == "fall" ? 0.35f : 0.25f);
                    Say(Sound.HydraPillar, at);
                    if (kind == "fall") Say(Sound.HydraSurface, at);
                    Jolt(kind == "fall" ? 0.8f : 0.5f, kind == "fall" ? 0.14f : 0.06f);
                    // The shared burst is as wide as the arena: it would hide who stands in it and where it is dry.
                    return true;
                }
                case "drip": case "drip2": case "drip3": case "drip4":
                    Column(0, false);
                    Pool(size * 0.9f);
                    Say(Sound.HydraDrip, at, 0.8f);
                    Jolt(0.18f);
                    break;
                // Its belly has come down (the dive): what lay in the lake goes out from under.
                case "wave":
                    Round(wide, 0, true);
                    Say(Sound.HydraWave, at);
                    Jolt(0.4f, 0.05f);
                    break;
                // ---- 어미의 해일 ----
                case "neck": case "fork": case "alone":
                    // The whole of a neck along the lake: it splits the water before it.
                    c.Width = wide * Ppu;
                    AddBossFx(BossFx.HydraRopeFell, at, c);
                    if (kind != "fork") Print(0, wide * Ppu, 0);
                    for (int i = 1; i <= 4; i++) Chips(at + along * 2.4f * i, Vector3.up, i % 2 == 0 ? FxRamp.Blackwater : FxRamp.Lake, 4, 30, 170);
                    Cracks(at + along * 8.5f, 2.2f, 6);
                    Say(Sound.HydraCrack, at + along * 6);
                    Jolt(kind == "alone" ? 0.55f : 0.42f, kind == "alone" ? 0.1f : 0.06f);
                    break;
                case "drag":
                    c.Width = wide;
                    c.Count = _hydraTurns.TryGetValue(hazard.Id, out int drags) ? drags : 1;
                    AddBossFx(BossFx.HydraSweep, at, c);
                    Print(0, wide, c.Count);
                    Say(Sound.HydraBraid, at, 0.9f);
                    Jolt(0.36f, 0.05f);
                    break;
                case "whirl": case "whirl2": case "whirl3": case "last":
                {
                    // The lake goes round once, and breaks on every neck that lies in it.
                    BossEffects.HydraLees.Clear();
                    if (_hydraLees.TryGetValue(hazard.Id, out var lee))
                    {
                        BossEffects.HydraLees.AddRange(lee);
                        c.Width = World.LeeWide;
                        if (lee.Count > World.HydraHeads) c.Width = World.LeeNarrow;
                    }
                    (c.Count, c.Inner, c.Big) = (_hydraTurns.TryGetValue(hazard.Id, out int turns) ? turns : 1, World.LeeFar * Ppu, kind == "last");
                    AddBossFx(BossFx.HydraWhirl, at, c);
                    if (kind == "last")
                    {
                        Column(1, true);
                        Shockwave(at, 12, HydraGreen, bold: true);
                        Say(Sound.HydraPillar, at);
                    }
                    ScreenFlash(Faded(kind == "last" ? HydraGreen : HydraDeep, kind == "last" ? 0.36f : 0.22f), kind == "last" ? 0.35f : 0.2f);
                    Say(Sound.HydraWave, at);
                    Jolt(kind == "last" ? 0.8f : 0.5f, kind == "last" ? 0.14f : 0.06f);
                    return true;
                }
            }
            return false;
        }
    }
}
