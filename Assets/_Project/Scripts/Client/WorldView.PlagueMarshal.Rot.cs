using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What is the plague marshal's alone on the floor (Docs/BossRework.md 4.5): the ground his blows rot, the
    // mushrooms that come up under a mark and burst as it falls, the jaws of rats under a circle, the stampede of a
    // herd, the mould over a stain, the rats that wheel round a ring, and the scars all of it leaves. The shared layers of a beat are
    // WorldView.Surge.cs's, the pictures PlagueMarshalArt.Rot.cs. ----
    sealed partial class WorldView
    {
        // A picture on the floor for a while: what it looks like and where it is by its age.
        sealed class PlagueFx
        {
            public SpriteRenderer Renderer;
            public float Born, Life, Fade;
            public System.Func<float, Sprite> Look;
            public System.Func<float, Vector3> Where;
            // How far it is turned (degrees); none: as it was set.
            public System.Func<float, float> Turn;
            // -1: sorted by its foot.
            public int Order = -1;
            // The mark it stands for, and when that falls: gone before then (its nest or banner broken), so is this.
            public int Mark;
            public float Lands;
            public Color Tint = Color.white;
            // Runs by behind a player it comes near.
            public bool Under;
        }

        readonly List<PlagueFx> _plagueFx = new List<PlagueFx>();
        const int PlagueFxMost = 300;

        PlagueFx Plague(float born, float life, float fade, System.Func<float, Sprite> look, System.Func<float, Vector3> where)
        {
            if (_plagueFx.Count >= PlagueFxMost) return null;
            var renderer = Renderer(_root.transform, "Plague fx", null, Color.white);
            renderer.enabled = false;
            var fx = new PlagueFx { Renderer = renderer, Born = born, Life = life, Fade = fade, Look = look, Where = where };
            _plagueFx.Add(fx);
            return fx;
        }

        void UpdatePlagueFx()
        {
            for (int i = _plagueFx.Count - 1; i >= 0; i--)
            {
                var fx = _plagueFx[i];
                float age = Time.time - fx.Born;
                if (age >= fx.Life)
                {
                    Object.Destroy(fx.Renderer.gameObject);
                    _plagueFx.RemoveAt(i);
                    continue;
                }
                if (fx.Mark != 0 && Time.time < fx.Lands - 0.12f && !_marshalMarks.ContainsKey(fx.Mark))
                {
                    // Called off: it sinks away at once.
                    fx.Mark = 0;
                    fx.Life = Mathf.Min(fx.Life, age + 0.2f);
                    fx.Fade = 0.2f;
                }
                var sprite = age < 0 ? null : fx.Look(age);
                fx.Renderer.enabled = sprite != null;
                if (sprite == null) continue;
                fx.Renderer.sprite = sprite;
                var at = fx.Where(age);
                fx.Renderer.transform.localPosition = at;
                if (fx.Turn != null) fx.Renderer.transform.localRotation = Quaternion.Euler(0, 0, fx.Turn(age));
                fx.Renderer.sortingOrder = fx.Order >= 0 ? fx.Order : FootOrder(at.y);
                if (fx.Under && _self != null && (at - _self.Position).sqrMagnitude < 2.6f) fx.Renderer.sortingOrder = Mathf.Min(fx.Renderer.sortingOrder, FootOrder(_self.Position.y) - 3);
                var tint = fx.Tint;
                tint.a *= fx.Fade <= 0 ? 1 : Mathf.Clamp01((fx.Life - age) / fx.Fade);
                fx.Renderer.color = tint;
            }
        }

        // ---- The marks as they are laid ----

        // His marks in play now, by id, and where each comes from.
        readonly Dictionary<int, Vec2> _marshalMarks = new Dictionary<int, Vec2>();
        readonly HashSet<int> _marshalTold = new HashSet<int>();

        // Whether a mark starts from what stands here (a nest, a heap).
        bool MarkedFrom(Vec2 at)
        {
            foreach (var pair in _marshalMarks)
                if (Vec2.Distance(pair.Value, at) < 0.6f) return true;
            return false;
        }

        void WatchMarshalMarks()
        {
            _marshalMarks.Clear();
            if (_bossInView?.Id != MarshalId)
            {
                _marshalTold.Clear();
                return;
            }
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var beat = BeatOf(hazard);
                if (beat == null || BlowOf(hazard).Boss != MarshalId) continue;
                _marshalMarks[hazard.Id] = hazard.Position;
                if (_marshalTold.Add(hazard.Id)) MarshalWarned(hazard, beat, Time.time + beat.Tell * (1 - view.Progress));
            }
            if (_marshalTold.Count > 400) _marshalTold.RemoveWhere(id => !_marshalMarks.ContainsKey(id));
        }

        void MarshalWarned(HazardState hazard, BossBeat beat, float lands)
        {
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            float left = lands - Time.time;
            bool jaws = hazard.Shape == HazardShape.Circle && (beat.Id == "snout" || beat.Id == "bite");
            bool heap = hazard.Shape == HazardShape.Blot && beat.Id == "round";
            // The spear's lines are the shaft's own.
            if (hazard.Shape == HazardShape.Line) return;
            if (hazard.Shape == HazardShape.Herd)
            {
                if (BlowOf(hazard).Attack == "swarm_run") RunsOff(at, along, hazard, lands);
                // Its leaders are drawn with its front (HerdReads). Out of his own cloak to the way's mouth, where he stands by it.
                if (!_marshalApart && Vector3.Distance(at, _marshalAt) < 7) Procession(_marshalAt, at + along * 0.6f, 5, Time.time, left * 0.8f, hazard.Id, lands);
                return;
            }
            if (jaws)
            {
                bool small = beat.Id == "snout";
                Jaws(at, hazard.Id, lands, small);
                // The first run out of the nests' mouths and under it, or his cloak runs out to either jaw and home again once it has bitten.
                if (small)
                {
                    foreach (var thing in _plagueThings.Values)
                    {
                        if (thing.Kind != PropKind.Nest || Vector3.Distance(thing.At, at) >= 9) continue;
                        var under = Vector3.Lerp(at, thing.At, 1.6f / Mathf.Max(1.6f, Vector3.Distance(thing.At, at)));
                        Procession(thing.At, under, 3, Time.time, left * 0.7f, hazard.Id, lands);
                        Tracks(thing.At, under, Time.time, left * 0.7f * 0.55f, lands + 0.7f);
                    }
                }
                else if (!_marshalApart)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var jaw = at + new Vector3(side * (hazard.Size + 0.3f), 0, 0);
                        Procession(_marshalAt + new Vector3(side * 0.3f, 0.1f, 0), jaw, 5, Time.time, left * 0.85f, hazard.Id, lands);
                        Procession(jaw, _marshalAt + new Vector3(side * 0.3f, 0.1f, 0), 5, lands + 0.35f, 0.5f, 0, lands);
                    }
            }
            else if (heap) RatWheel(at, 0.4f, hazard.Width, left, 3, 5);
            else if (hazard.Shape == HazardShape.Circle && beat.Id == "burst" || beat.Id == "step") return;
            // His finishers' last word, over the whole floor (WorldView.PlagueMarshal.Ultimates.cs).
            else if (beat.Id == "bloom") BloomSprouts(hazard.Id, lands);
            else if (PlagueSewerScene.Boils(beat)) return;
            else Sprouts(hazard, lands);
        }

        // Mushrooms all along a ring, over a circle or a cone: up as the mark fills, bursting as it falls.
        void Sprouts(HazardState hazard, float lands)
        {
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            string attack = BlowOf(hazard).Attack;
            bool breath = attack == "spore_breath", spat = attack == "spear_thrust";
            var beak = _marshalAt + new Vector3(0, -0.2f, 0);
            void Sprout(Vector3 spot, int mark, float falls)
            {
                // Nothing large at its beak nor at the feet of who it is aimed at.
                if (breath && (Vector3.Distance(spot, beak) < 1.5f || Vector3.Distance(spot, _self.Position) < 0.8f)) return;
                float far = Vector3.Distance(spot, beak);
                // His breath goes over them from the nearest to the farthest; what fell off his spear, along its line.
                this.Sprout(spot, mark, falls, breath ? 0.01f + far * 0.024f : spat ? 0.01f + far * 0.016f : 0, breath ? Mathf.Clamp(-(spot.x - beak.x) * 14, -38, 38) : 0);
            }
            void Ring(float radius, float gap, float shift)
            {
                int count = Mathf.Clamp(Mathf.RoundToInt(6.2832f * radius / gap), 3, 36);
                for (int k = 0; k < count; k++)
                {
                    float turn = (k + shift) * 6.2832f / count;
                    Sprout(at + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0) * (radius + Random.Range(-0.3f, 0.3f)), hazard.Id, lands);
                }
            }
            switch (hazard.Shape)
            {
                case HazardShape.Blot:
                {
                    float seed = hazard.Direction.Angle;
                    int count = Mathf.Clamp(Mathf.RoundToInt(hazard.Size * hazard.Width * (breath || spat ? 0.6f : 0.9f)), 5, 40);
                    for (int k = 0; k < count; k++)
                        Sprout(at + InBlot(k, count, seed, hazard.Size, hazard.Width), hazard.Id, lands);
                    return;
                }
                case HazardShape.Ring:
                {
                    float thick = hazard.Size - hazard.Width;
                    if (thick > 2.4f)
                    {
                        Ring(hazard.Width + 0.6f, 1.9f, 0);
                        Ring(hazard.Size - 0.6f, 1.9f, 0.5f);
                    }
                    else Ring((hazard.Size + hazard.Width) / 2, 1.6f, 0);
                    return;
                }
                case HazardShape.Circle:
                    Ring(hazard.Size - 0.5f, 1.5f, 0);
                    if (hazard.Size > 2) Ring(hazard.Size * 0.42f, 1.5f, 0.5f);
                    return;
                case HazardShape.Cone:
                {
                    float middle = hazard.Direction.Angle, half = hazard.Width * Mathf.Deg2Rad / 2;
                    int count = Mathf.Clamp(Mathf.RoundToInt(half * hazard.Size * hazard.Size / 4), 6, 60);
                    for (int k = 0; k < count; k++)
                    {
                        // Evenly over its area, no two on one spot.
                        float far = hazard.Size * Mathf.Sqrt((k + 0.5f) / count), turn = middle + half * 0.96f * (2 * Mathf.Repeat(k * 0.618034f, 1) - 1);
                        Sprout(at + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0) * far, hazard.Id, lands);
                    }
                    return;
                }
            }
        }

        // late: how much after the blow it bursts; bow: how far it is blown over as it does (degrees). While another warning falls first it
        // stays a bud; then all of one warning open together.
        void Sprout(Vector3 at, int mark, float lands, float late = 0, float bow = 0)
        {
            if (_client.Map.IsSolid(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)) || Vector3.Distance(at, _self.Position) > 16) return;
            float start = Time.time + Random.Range(0, 0.12f), left = Mathf.Max(0.15f, lands - start);
            if (late <= 0) late = Random.Range(0, 0.07f);
            int number = Random.Range(0, 3);
            var fx = Plague(start, left + late + 1.1f, 0.35f, age =>
            {
                float over = age - left - late, togo = left - age;
                int step = over >= 0 ? over < 0.12f ? 4 : over < 0.5f ? 5 : 6 : togo > 0.5f || !PlagueNext(mark) ? age < 0.15f ? 0 : 1 : togo > 0.24f ? 2 : 3;
                return SproutSprite(number, step);
            }, _ => at);
            if (fx == null) return;
            fx.Mark = mark;
            fx.Lands = lands;
            if (bow != 0) fx.Turn = age => bow * Mathf.Clamp01((age - left - late + 0.14f) / 0.14f);
        }

        static Sprite SproutSprite(int number, int step)
        {
            long key = 7L << 40 | (long)number << 8 | (long)step;
            return PropAtlas.TryGet(key, out var sprite) ? sprite : PropAtlas.Get(key, () => PlagueMarshalArt.Sprout(number, step));
        }

        // Up through the floor under a circle: the ears and the eyes in good time, the mouth just before it falls, shut as it does and held
        // shut a moment. small: one of the nests', later and lower.
        void Jaws(Vector3 at, int mark, float lands, bool small = false)
        {
            float left = Mathf.Max(0.2f, lands - Time.time), peeks = left * (small ? 0.7f : 0.45f);
            var foot = at + new Vector3(0, small ? -1.1f : -1.3f, 0);
            var fx = Plague(Time.time, left + 0.72f, 0.12f, age =>
            {
                float over = age - left;
                int step = over < -0.2f ? 0 : over < -0.01f ? 1 : over < 0.4f ? 2 : over < 0.54f ? 3 : 4;
                return age < peeks ? null : Sprites.Get($"fx/plaguemaw/{step}", () => PlagueMarshalArt.Maw(step), new Vector2(0.5f, 9f / PlagueMarshalArt.MawHeight));
            }, age => foot + new Vector3(age > peeks && age < left - 0.2f ? Mathf.Sin(Time.time * 60) * 0.04f : 0, 0, 0));
            if (fx == null) return;
            fx.Mark = mark;
            fx.Lands = lands;
            fx.Under = true;
            if (small) fx.Renderer.transform.localScale = new Vector3(0.85f, 0.85f, 1);
            var meet = Plague(lands, 0.2f, 0, age =>
            {
                int step = Mathf.Min(2, Mathf.FloorToInt(age / 0.067f));
                return Sprites.Centered($"fx/teethmeet/{step}", () => PlagueMarshalArt.TeethMeet(step));
            }, _ => at);
            if (meet == null) return;
            meet.Order = PlagueOver;
            (meet.Mark, meet.Lands) = (mark, lands);
        }

        // ---- Rats by the hundred ----

        // A spot down one of the two streams of a herd (side 1 or -1), and which way it runs there (degrees).
        static Vector3 InHerd(Vector3 from, Vector3 along, float width, float d, int side) =>
            from + along * d + new Vector3(-along.y, along.x, 0) * (side * PlagueShapes.Swung(d, width));

        static float HerdTurn(Vector3 along, float width, float d, int side)
        {
            var way = InHerd(Vector3.zero, along, width, d + 0.3f, side) - InHerd(Vector3.zero, along, width, d - 0.3f, side);
            return Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
        }

        // The k-th of count spots spread evenly over a stain, the first at its heart.
        static Vector3 InBlot(int k, int count, float seed, float size, float width)
        {
            float turn = k * 0.618034f * 6.2832f, far = 0.93f * Mathf.Sqrt((k + 0.3f) / count) * PlagueShapes.BlotReach(turn, seed, size, width);
            return new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0) * far;
        }

        // Since when its own swarm is out on a run, when the last of it is through, and when its arm was last sent after them.
        float _marshalRunsAt = -9, _marshalHomeAt = -9;
        const float MarshalRunsOff = 0.6f, MarshalRunsHome = 0.35f;

        // The arm that held the spear runs off to the nearest of the way they come by, and home from there when they are through.
        void RunsOff(Vector3 from, Vector3 along, HazardState hazard, float lands)
        {
            if (_marshalApart) return;
            bool first = Time.time > _marshalHomeAt + MarshalRunsHome;
            if (first) _marshalRunsAt = Time.time;
            _marshalHomeAt = Mathf.Max(_marshalHomeAt, lands + 0.55f);
            var hand = _marshalAt + Vector3.Lerp(_marshalButt, _marshalTip, 0.45f);
            var meets = from;
            float ahead = 0;
            for (float d = 0.5f; d < hazard.Size; d += 0.5f)
            {
                var on = InHerd(from, along, hazard.Width, d, 1);
                if (Vector3.Distance(on, hand) < Vector3.Distance(meets, hand)) (meets, ahead) = (on, d);
            }
            // On with them from there, the way they run.
            var joins = InHerd(from, along, hazard.Width, Mathf.Min(hazard.Size, ahead + 2), 1);
            float left = lands - Time.time, goes = first ? 0.18f : 0;
            Procession(hand, joins, first ? 8 : 5, Time.time + goes, left - goes, hazard.Id, lands);
            Procession(meets, hand, 5, lands + 0.3f, 0.5f, 0, lands);
        }

        // How far its arm is gone and its plates are empty, in steps.
        int MarshalEmptied()
        {
            float now = Time.time;
            if (now > _marshalHomeAt + MarshalRunsHome) return 0;
            float gone = now < _marshalHomeAt ? (now - _marshalRunsAt) / MarshalRunsOff : 1 - (now - _marshalHomeAt) / MarshalRunsHome;
            return Mathf.Clamp(Mathf.CeilToInt(gone * PlagueMarshalArt.Empties), 0, PlagueMarshalArt.Empties);
        }

        // A few in file from one place to another, their tails behind them, the last of them there at the end of it.
        void Procession(Vector3 from, Vector3 to, int count, float start, float seconds, int mark, float lands)
        {
            if (seconds < 0.15f) return;
            float way = seconds * 0.55f;
            for (int k = 0; k < count; k++)
            {
                int shift = k;
                float born = start + (seconds - way) * k / Mathf.Max(1, count - 1), bend = 0.25f * (k % 2 == 0 ? 1 : -1);
                var side = new Vector3(from.y - to.y, to.x - from.x, 0).normalized;
                var fx = Plague(born, way, 0.1f, age => SmallRatSprite((Mathf.FloorToInt(age * 16) + shift) & 3, to.x < from.x),
                    age => Vector3.Lerp(from, to, age / way) + side * (bend * Mathf.Sin(age / way * Mathf.PI)));
                if (fx == null) return;
                fx.Mark = mark;
                fx.Lands = lands;
                fx.Under = true;
            }
        }

        // Where the first of them has run: each step throws earth back, and its print stays until then.
        void Tracks(Vector3 from, Vector3 to, float start, float seconds, float until)
        {
            var way = to - from;
            float far = way.magnitude, turn = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90;
            int steps = Mathf.Min(10, Mathf.FloorToInt((far - 0.5f) / 0.4f));
            for (int k = 0; k < steps; k++)
            {
                var at = from + way * ((0.9f + k * 0.4f) / far) + new Vector3(-way.y, way.x, 0) * ((k % 3 - 1) * 0.36f / far);
                float born = start + seconds * (0.9f + k * 0.4f) / far;
                if (until - born < 0.3f) return;
                var fx = Plague(born, until - born, 0.4f, age => { int step = age < 0.07f ? 0 : age < 0.16f ? 1 : 2; return Sprites.Centered($"fx/ratstep/{step}", () => PlagueMarshalArt.Setting(step)); }, age => at);
                if (fx == null) return;
                fx.Turn = age => turn;
                fx.Order = ReadsOrder;
            }
        }

        static Sprite SmallRatSprite(int frame, bool toLeft)
        {
            long key = 8L << 40 | (toLeft ? 16L : 0L) | (long)frame;
            return PropAtlas.TryGet(key, out var sprite) ? sprite : PropAtlas.Get(key, () => PlagueMarshalArt.SmallRat(frame, toLeft));
        }

        // Down both streams of it, all of it at once: at the head of each pack a few large ones, backs and tails after them, eyes in the dust
        // last. They crowd to the outside of a bend, and where the streams are one only one of them is drawn. blade: the head of his spear
        // goes down with them.
        void Stampede(Vector3 from, Vector3 along, float length, float width, bool blade = false)
        {
            const float Every = 2.3f, Run = 0.55f, Pace = 13;
            int broad = Mathf.Max(14, Mathf.RoundToInt(PlagueShapes.StreamOf(width) * Ppu / 2) * 2);
            var aside = new Vector3(-along.y, along.x, 0);
            Vector3 On(float d, int side) => InHerd(from, along, width, d, side) + aside * (side * 0.09f * PlagueShapes.Swung(d, width));
            for (int side = -1; side <= 1; side += 2)
            {
                int own = side, number = 0;
                for (float d = length - 0.8f - (side > 0 ? 0 : 1.1f); d > 0.4f; d -= Every)
                {
                    int part = number++ % 4, shift = Random.Range(0, 4);
                    float start = d;
                    if (Vector3.Distance(from + along * d, _self.Position) > 18) continue;
                    var fx = Plague(Time.time, Run, 0.22f, age =>
                    {
                        float at = start + Pace * age;
                        if (at > length || own < 0 && Mathf.Abs(PlagueShapes.Swung(at, width)) < 0.35f * PlagueShapes.StreamOf(width)) return null;
                        int frame = (Mathf.FloorToInt(age * 22) + shift) & 3;
                        return Sprites.Centered($"fx/ratpack/{broad}/{part}/{frame}", () => PlagueMarshalArt.Pack(broad, frame, part));
                    }, age => On(start + Pace * age, own));
                    if (fx == null) return;
                    fx.Turn = age => HerdTurn(along, width, start + Pace * age, own) - 90;
                    fx.Under = true;
                }
            }
            if (!blade) return;
            var head = Plague(Time.time, length / Pace, 0.05f, _ => Sprites.Centered("fx/bladeamong", PlagueMarshalArt.BladeAmong), age => On(Pace * age, 1));
            if (head == null) return;
            head.Turn = age => HerdTurn(along, width, Pace * age, 1) - 90 + 12 * Mathf.Sin(age * 30);
            head.Order = PlagueOver;
        }

        // The floor clawed along both streams of a herd, the ground between them whole.
        void HerdScars(Vector3 from, Vector3 along, float length, float width)
        {
            const int Long = 28;
            int broad = Mathf.Max(8, Mathf.RoundToInt(PlagueShapes.StreamOf(width) * Ppu / 4) * 4), number = 0;
            for (int side = -1; side <= 1; side += 2)
                for (float d = 0.8f; d < length; d += Long / (float)Ppu)
                {
                    var at = InHerd(from, along, width, d, side);
                    int n = number++ % 3;
                    if (Vector3.Distance(at, _self.Position) > 18 || _client.Map.IsSolid(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y))) continue;
                    var fx = Plague(Time.time, 2.6f, 1.2f, _ => Sprites.Centered($"fx/herdclaws/{broad}/{n}", () => PlagueMarshalArt.ClawTracks(broad, n, Long)), _ => at);
                    if (fx == null) return;
                    fx.Order = 30;
                    fx.Renderer.transform.localRotation = Quaternion.Euler(0, 0, HerdTurn(along, width, d, side));
                }
        }

        // Mould over what a stain covered: a speck at its heart first, then the rest of it out from there.
        void MouldOver(Vector3 at, float seed, float size, float width)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(size * width * 0.85f), 5, 26);
            for (int k = 0; k < count; k++)
            {
                var spot = at + InBlot(k, count, seed, size, width);
                if (Vector3.Distance(spot, _self.Position) > 18 || _client.Map.IsSolid(Mathf.FloorToInt(spot.x), Mathf.FloorToInt(spot.y))) continue;
                int number = Random.Range(0, 4);
                var fx = Plague(Time.time + 0.7f * k / count, 3.2f, 1.1f, age =>
                {
                    int step = Mathf.Min(PlagueMarshalArt.MouldSteps - 1, Mathf.FloorToInt(age / 0.13f));
                    return Sprites.Centered($"fx/mould/{number}/{step}", () => PlagueMarshalArt.Mould(number, step));
                }, _ => spot);
                if (fx == null) return;
                fx.Order = 29;
            }
        }

        // Round and round a ring.
        void RatWheel(Vector3 middle, float inner, float outer, float life, float pace, int most = 34)
        {
            int count = Mathf.Min(most, Mathf.RoundToInt(6.2832f * outer / 1.1f));
            for (int k = 0; k < count; k++)
            {
                float turn = (k + Random.value * 0.6f) * 6.2832f / count, radius = Random.Range(inner, outer), fast = pace / radius;
                int shift = k;
                var fx = Plague(Time.time, life * Random.Range(0.85f, 1.1f), 0.15f, age =>
                {
                    int frame = (Mathf.FloorToInt(age * 18) + shift) & 3;
                    // Counterclockwise: over the top they run left.
                    return SmallRatSprite(frame, Mathf.Sin(turn + fast * age) > 0);
                }, age => middle + new Vector3(Mathf.Cos(turn + fast * age), Mathf.Sin(turn + fast * age), 0) * radius);
                if (fx == null) return;
            }
        }

        // The gold of the spear's head from his hand out to its farthest, and short ends of it left hanging behind.
        void SpearLight(Vector3 from, Vector3 along, float length)
        {
            const float Out = 0.13f;
            float turn = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg - 90;
            for (int k = 0; k < 4; k++)
            {
                float behind = k * 1.1f;
                bool head = k == 0;
                var fx = Plague(Time.time, Out + 0.05f + 0.05f * k, 0.08f, _ => head ? Sprites.Centered("fx/bladeamong", PlagueMarshalArt.BladeAmong) : Sprites.Centered("fx/spearlight", PlagueMarshalArt.SpearLight),
                    age => from + along * Mathf.Max(0, length * Mathf.Min(1, age / Out) - behind));
                if (fx == null) return;
                fx.Order = PlagueOver;
                fx.Turn = _ => turn;
                fx.Tint = new Color(1, 1, 1, 1 - 0.22f * k);
            }
        }

        // What the spear leaves on the floor: its furrow.
        void Furrows(Vector3 from, Vector3 along, float length)
        {
            float each = PlagueMarshalArt.ScarLength / (float)Ppu, angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            int number = 0;
            for (float d = each / 2; d < length; d += each)
            {
                var at = from + along * d;
                int n = number++ % 3;
                if (Vector3.Distance(at, _self.Position) > 19 || _client.Map.IsSolid(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y))) continue;
                var fx = Plague(Time.time, 2.6f, 1.2f, _ => Sprites.Centered($"fx/spearfurrow/{n}", () => PlagueMarshalArt.Furrow(n)), _ => at);
                if (fx == null) return;
                fx.Order = 30;
                fx.Renderer.transform.localRotation = Quaternion.Euler(0, 0, angle);
            }
        }

        // ---- The ground that has rotted, that the gate twins have rimed or set burning, or that the black knight has split (BossFloor) ----

        sealed class RotPatch
        {
            public SpriteRenderer Renderer;
            public byte Kind;
            public int Mask, Variant;
            public float Since, Healed = -1;
        }

        readonly Dictionary<(int X, int Y), RotPatch> _rot = new Dictionary<(int X, int Y), RotPatch>();
        readonly HashSet<BossFloor> _rotRead = new HashSet<BossFloor>();
        static readonly List<(int X, int Y)> _rotGone = new List<(int X, int Y)>();
        static readonly Color RotHealed = new Color(0.72f, 1, 0.62f), RimeHealed = new Color(0.8f, 0.95f, 1), EmbersHealed = new Color(0.5f, 0.45f, 0.45f), CrackHealed = new Color(0.75f, 0.7f, 0.65f), SilkHealed = new Color(0.95f, 1, 0.95f), SeveredHealed = new Color(1f, 0.8f, 0.88f), TideHealed = new Color(0.7f, 0.9f, 1);
        int _rotTick = -1;

        // For the playtest: the tiles of it the host told of, and those drawn.
        public int MarshalRotTold
        {
            get
            {
                int told = 0;
                foreach (var floor in _client.BossFloors) told += floor.Spoilt;
                return told;
            }
        }
        public int MarshalRotShown { get; private set; }

        // A floor comes as a new object each time it changes, so it is read over only then.
        void DrawRot()
        {
            if (_hung.Count > 0) DrawHungCuts();
            DrawSamuraiSigns();
            var floors = _client.BossFloors;
            bool changed = floors.Count != _rotRead.Count;
            foreach (var floor in floors) changed |= !_rotRead.Contains(floor);
            if (changed)
            {
                _rotRead.Clear();
                foreach (var floor in floors) _rotRead.Add(floor);
                ReadRot(floors);
            }
            if (_rot.Count == 0)
            {
                MarshalRotShown = FrostTiles = EmberTiles = CrackedTiles = SeveredTiles = TideTiles = 0;
                return;
            }
            int tick = Mathf.FloorToInt(Time.time * 4);
            bool turns = tick != _rotTick;
            _rotTick = tick;
            int shown = 0, rimed = 0, burning = 0, cracked = 0, severed = 0, deep = 0;
            _rotGone.Clear();
            foreach (var pair in _rot)
            {
                var patch = pair.Value;
                float age = Time.time - patch.Since;
                float alpha = Mathf.Clamp01(age / 0.25f);
                if (patch.Healed >= 0)
                {
                    float healing = (Time.time - patch.Healed) / (patch.Kind == BossFloor.Tide ? SerpentWetSeconds : 0.5f);
                    if (healing >= 1)
                    {
                        Object.Destroy(patch.Renderer.gameObject);
                        _rotGone.Add(pair.Key);
                        continue;
                    }
                    var light = IsSplit(patch.Kind) ? CrackHealed : patch.Kind == BossFloor.Silk ? SilkHealed : patch.Kind == BossFloor.Severed ? SeveredHealed : patch.Kind == BossFloor.Frost ? RimeHealed : patch.Kind == BossFloor.Embers ? EmbersHealed : patch.Kind == BossFloor.Tide ? TideHealed : RotHealed;
                    light.a = 1 - healing;
                    if (patch.Kind == BossFloor.Tide)
                    {
                        // The floor lies wet a while after the water.
                        light = new Color(1, 1, 1, Mathf.Clamp01(2 * (1 - healing)));
                        if (turns) patch.Renderer.sprite = RotSprite(patch.Kind, SerpentWetMask, patch.Variant, (tick + pair.Key.X * 3 + pair.Key.Y) & 3);
                    }
                    patch.Renderer.color = light;
                    continue;
                }
                if (patch.Kind == BossFloor.Frost) rimed++;
                else if (patch.Kind == BossFloor.Embers) burning++;
                else if (IsSplit(patch.Kind)) cracked++;
                else if (patch.Kind == BossFloor.Severed) severed++;
                else if (patch.Kind == BossFloor.Tide) deep++;
                else if (patch.Kind != BossFloor.Silk) shown++;
                if (age < 0.4f) patch.Renderer.color = new Color(1, 1, 1, alpha);
                if (turns || patch.Renderer.sprite == null) patch.Renderer.sprite = RotSprite(patch.Kind, patch.Mask, EmberVariant(patch, age), (tick + pair.Key.X * 3 + pair.Key.Y) & 3);
            }
            foreach (var key in _rotGone) _rot.Remove(key);
            MarshalRotShown = shown;
            FrostTiles = rimed;
            EmberTiles = burning;
            CrackedTiles = cracked;
            SeveredTiles = severed;
            TideTiles = deep;
        }

        void ReadRot(IReadOnlyCollection<BossFloor> floors)
        {
            var spoilt = new HashSet<(int X, int Y)>();
            foreach (var floor in floors)
                for (int y = floor.Bottom; y < floor.Bottom + floor.Height; y++)
                    for (int x = floor.Left; x < floor.Left + floor.Width; x++)
                    {
                        byte kind = floor.At(x, y);
                        // The devourer draws its own holes (WorldView.VoidDevourer.Beats.cs), the vein eater his furrows.
                        if (kind == BossFloor.Clean || kind == BossFloor.Swallowed || kind == BossFloor.Dug || kind == BossFloor.Starry || kind == BossFloor.Sinking) continue;
                        spoilt.Add((x, y));
                        int mask = (Joins(kind, floor.At(x + 1, y)) ? 1 : 0) | (Joins(kind, floor.At(x, y + 1)) ? 2 : 0)
                            | (Joins(kind, floor.At(x - 1, y)) ? 4 : 0) | (Joins(kind, floor.At(x, y - 1)) ? 8 : 0);
                        if (!_rot.TryGetValue((x, y), out var patch))
                        {
                            patch = new RotPatch { Renderer = Renderer(_root.transform, "Rot", null, Color.clear), Kind = kind, Variant = (int)((uint)(x * 73856093 ^ y * 19349663) % PlagueMarshalArt.RotVariants), Since = Time.time };
                            patch.Renderer.transform.localPosition = new Vector3(x + 0.5f, y, 0);
                            // A peg stands up out of the ground, over the scars that made it.
                            patch.Renderer.sortingOrder = kind == BossFloor.Silk ? ScarOrder + 1 : 28;
                            _rot[(x, y)] = patch;
                        }
                        else if (patch.Healed >= 0 || patch.Kind != kind)
                        {
                            if (patch.Kind != kind) patch.Renderer.sprite = null;
                            patch.Kind = kind;
                            patch.Healed = -1;
                            patch.Since = Time.time;
                        }
                        if (patch.Mask == mask && patch.Renderer.sprite != null) continue;
                        patch.Mask = mask;
                        patch.Renderer.sprite = RotSprite(kind, mask, patch.Variant, 0);
                    }
            int glints = 0;
            foreach (var pair in _rot)
            {
                if (pair.Value.Healed >= 0 || spoilt.Contains(pair.Key)) continue;
                pair.Value.Healed = Time.time;
                if (glints++ % 5 == 0 && glints < 60) Chips(new Vector3(pair.Key.X + 0.5f, pair.Key.Y + 0.5f, 0), Vector3.up, pair.Value.Kind == BossFloor.Severed ? FxRamp.Blossom : pair.Value.Kind == BossFloor.Silk || pair.Value.Kind == BossFloor.Frost || pair.Value.Kind == BossFloor.Tide ? FxRamp.Mist : pair.Value.Kind == BossFloor.Embers ? FxRamp.Smoke : IsSplit(pair.Value.Kind) ? FxRamp.Smoke : FxRamp.Leaf, 1, 14, 60);
            }
        }

        // The black knight's splits, glowing or gone dark: the one runs on into the other.
        static bool IsSplit(byte kind) => kind == BossFloor.Cracked || kind == BossFloor.Riven;

        static bool Joins(byte kind, byte next) => kind == next || IsSplit(kind) && IsSplit(next);

        static Sprite RotSprite(byte kind, int mask, int variant, int frame)
        {
            if (kind == BossFloor.Riven) frame = 0;
            long key = 9L << 40 | (long)kind << 24 | (long)mask << 16 | (long)variant << 8 | (long)frame;
            return PropAtlas.TryGet(key, out var sprite) ? sprite : PropAtlas.Get(key, () => kind == BossFloor.Rotten ? PlagueMarshalArt.RotTile(mask, variant, frame)
                : kind == BossFloor.Cracked ? KnightArt.CrackTile(mask, variant, frame)
                : kind == BossFloor.Riven ? KnightArt.CrackTile(mask, variant)
                : kind == BossFloor.Silk ? SpiderArt.PegTile(variant, frame)
                : kind == BossFloor.Severed ? SamuraiArt.SeveredTile(mask, variant)
                : kind == BossFloor.Tide ? mask == SerpentWetMask ? SerpentArt.WetTile(variant, frame) : SerpentArt.TideTile(mask, variant, frame)
                : GateTwinsArt.TintTile(kind == BossFloor.Embers, mask, variant, frame));
        }
    }
}
