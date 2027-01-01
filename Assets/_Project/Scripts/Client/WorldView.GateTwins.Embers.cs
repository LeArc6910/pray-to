using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- Ember's own four blows (ember_spiral, fire_wall, ember_sweep, cinder_fall; Docs/EffectReview/gate_twins_ember.md):
    // what is laid over their warnings, and how each burns down so that the next can be read over it. Only how they are
    // drawn: every edge, and the way a warning fills, stays. The pictures are GateTwinsArt.Embers.cs. ----
    sealed partial class WorldView
    {
        static bool IsEmberBlow(string attack) => attack is "ember_spiral" or "fire_wall" or "ember_sweep" or "cinder_fall";

        BossAttack _emberRuns;
        float _emberTill = -9;

        // Which of the four it belongs to, or null. The other's part of a blow is told as the first of its own that has such
        // a shape (World.LaidBy): Frost's wings of Ember's wheel as an ice lance, its wedge as the cut of a rush, and Ember's
        // part of Frost's blows as a wing or wedge of these. So the measure decides, and for Frost's whether Ember's runs.
        string EmberBlow(HazardState hazard)
        {
            if (hazard.Beat == 0 && hazard.Id < StagedIds || hazard.Shape != HazardShape.Circle && hazard.Shape != HazardShape.Cone && hazard.Shape != HazardShape.Line) return null;
            var (boss, attack) = BlowOf(hazard);
            if (!IsGateTwin(boss)) return null;
            bool ember = IsEmber(boss);
            var runs = ember ? IsEmberBlow(attack) ? AttackOf(hazard) : null : Time.time < _emberTill ? _emberRuns : null;
            if (runs == null) return null;
            foreach (var beat in runs.Beats)
            {
                if (beat.Shape != hazard.Shape) continue;
                // A wing is cut short at the ice, so its width alone tells it.
                if (hazard.Shape == HazardShape.Line ? Mathf.Abs(beat.Width - hazard.Width) > 0.1f : Mathf.Abs(beat.Size - hazard.Size) > 0.1f || hazard.Shape == HazardShape.Cone && Mathf.Abs(beat.Width - hazard.Width) > 1) continue;
                (_emberRuns, _emberTill) = (runs, Time.time + 0.3f);
                return runs.Id;
            }
            return null;
        }

        // Both are turned the same way as the shape they stand by; half a turn apart on the two sides of it.
        static Vector3 SideOf(Vector3 along) => new Vector3(-along.y, along.x, 0);

        // The blade goes from one edge of the wedge to the other: Ember's against Frost's.
        static float BladeFrom(bool ember) => ember ? 1 : -1;

        // ---- While they run ----

        void ReadEmbers(HazardState hazard, string attack, Vector3 at, Vector3 along, bool ember, float progress, bool next, long key)
        {
            if (hazard.Shape == HazardShape.Circle && next && !IsStorm(BeatOf(hazard)) && Vector3.Distance(at, _self.Position) > 0.9f)
                TwinPiece(key + 50, Sprites.Centered($"fx/twinmiddle/{ember}", () => GateTwinsArt.Middle(ember)), at, 0, 0.9f);
            if (attack == "ember_sweep") _sweepTill = Time.time + 0.5f;
            switch (attack)
            {
                case "ember_spiral" when hazard.Shape == HazardShape.Line: ReadWheel(hazard, at, along, ember, progress, next, key); break;
                case "ember_sweep" when hazard.Shape == HazardShape.Cone: ReadWedge(hazard, at, along, ember, progress, next, key); break;
                case "cinder_fall" when hazard.Shape == HazardShape.Circle: ReadCinders(hazard, at, progress, next, key); break;
            }
        }

        // ---- ember_spiral: three lanes at a time, turning ----

        float _wheelTill = -9, _wheelTurn = 1;
        Vector3 _wheelAt;

        void ReadWheel(HazardState hazard, Vector3 at, Vector3 along, bool ember, float progress, bool next, long key)
        {
            if (ember)
            {
                _wheelTill = Time.time;
                _wheelAt = at;
                float spin = BeatOf(hazard)?.Spin ?? 0;
                if (spin != 0) _wheelTurn = Mathf.Sign(spin);
            }
            if (!next) return;
            var side = SideOf(along);
            float half = hazard.Width / 2, part = half + 0.5f;
            int turn = 0;
            float nearest = 60;
            foreach (var other in _greatLive)
            {
                if (other.Id == hazard.Id || other.Shape != HazardShape.Line || Vec2.Distance(hazard.Position, other.Position) > 0.5f) continue;
                float apart = Mathf.DeltaAngle(TurnOf(along), TurnOf(new Vector3(other.Direction.X, other.Direction.Y, 0)));
                if (Mathf.Abs(other.TicksLeft - hazard.TicksLeft) <= GreatTogether)
                {
                    // From where the sides of two lanes of one turn leave each other.
                    if (Mathf.Abs(apart) > 5 && Mathf.Abs(apart) < 170) part = Mathf.Max(part, half / Mathf.Tan(Mathf.Abs(apart) / 2 * Mathf.Deg2Rad) + 0.3f);
                }
                else if (Mathf.Abs(apart) > 2 && Mathf.Abs(apart) < nearest) (nearest, turn) = (Mathf.Abs(apart), apart > 0 ? 1 : -1);
            }
            // The sides that face the empty floor between, over what burns (a lane may be cut short at the ice).
            for (int way = part < hazard.Size ? -1 : 2; way <= 1; way += 2)
            {
                var edge = at + side * (way * (half - 0.09f));
                TwinLine(key + 10 + (way + 1) / 2, edge + along * part, edge + along * Mathf.Min(hazard.Size, part + 3.4f), 4, new Color(0.11f, 0.04f, 0.05f), 0.75f);
                TwinLine(key + 12 + (way + 1) / 2, edge + along * part, edge + along * Mathf.Min(hazard.Size, part + 3.2f), 2, Color.white, 0.95f, TwinReadOrder + 1);
            }
            TwinPiece(key + 14, Sprites.Centered($"fx/twinroot/{ember}", () => GateTwinsArt.RootSign(ember)), at + along * (part + 0.2f), 0, Mathf.Clamp01(progress / 0.1f), TwinReadOrder + 1);
            // And which way the next three lie.
            if (turn != 0) TwinPiece(key + 15, Sprites.Centered($"fx/twinturn/{ember}/{turn}", () => GateTwinsArt.TurnHook(ember, turn > 0)), at, TurnOf(along), 0.95f, TwinReadOrder + 1);
        }

        // The coals round the hub: they go the way the wheel turns, and go out still turning once the last lane is gone.
        void HubCoals()
        {
            const float last = 0.75f;
            float gone = Time.time - _wheelTill - 0.1f;
            if (gone > last) return;
            float left = Mathf.Clamp01(1 - gone / last);
            int heat = left > 0.7f ? 2 : left > 0.35f ? 1 : 0;
            for (int i = 0; i < 3; i++)
            {
                float turn = (Settings.ReduceMotion ? 0 : Time.time * 4.4f * _wheelTurn) + i * 2 * Mathf.PI / 3, far = 1.75f - 0.5f * (1 - left);
                for (int k = 0; k < 3; k++)
                {
                    float back = turn - _wheelTurn * 0.2f * k;
                    var spot = _wheelAt + new Vector3(Mathf.Cos(back), Mathf.Sin(back) * 0.75f, 0) * far;
                    int cooler = Mathf.Max(0, heat - k);
                    TwinPiece(-20 - i * 3 - k, Sprites.Centered($"fx/twincoal/{cooler}", () => GateTwinsArt.HubCoal(cooler)), spot, 0, (1 - 0.3f * k) * Mathf.Clamp01(left * 3), TwinReadOrder - k, Vector3.one * (1 - 0.25f * k));
                }
            }
        }

        // ---- ember_sweep: one wedge, then the next ----

        void ReadWedge(HazardState hazard, Vector3 at, Vector3 along, bool ember, float progress, bool next, long key)
        {
            float reach = Mathf.Min(hazard.Size, 11), half = hazard.Width / 2, from = BladeFrom(ember);
            int pixels = Mathf.RoundToInt(reach * Sprites.PixelsPerUnit), degrees = Mathf.RoundToInt(hazard.Width);
            // The sign on the floor keeps its dark edge over the light of the blow before.
            var sign = at + along * (reach * 0.78f);
            float near = Mathf.Clamp01((Vector3.Distance(sign, _self.Position) - 1.7f) / 0.9f), told = Mathf.Clamp01(progress / 0.08f);
            if (!Buried(sign)) TwinPiece(key + 20, SealRimSprite(ember), sign, 0, near * told * 0.9f);
            if (next)
            {
                TwinPiece(key + 21, Sprites.Centered($"fx/twinwedge/{pixels}/{degrees}", () => GateTwinsArt.WedgeRim(pixels, degrees)), at, TurnOf(along), 0.9f);
                // The blade itself, small, where it will set out from: near enough to be on the screen when the outer one is not.
                if (progress > 0.45f)
                {
                    const int arc = 56, wide = 50;
                    var stroke = ember ? BossStroke.Flame : BossStroke.Ice;
                    float drawn = Settings.ReduceMotion ? 1 : Mathf.Clamp01((progress - 0.45f) / 0.4f);
                    TwinPiece(key + 22, Sprites.Centered($"fx/strokearc/{stroke}/{arc}/{wide}", () => BossStrokeArt.Arc(stroke, arc, wide)), at, TurnOf(along) + from * (half - wide / 2f - 14 * (1 - drawn)), 0.95f, TwinReadOrder, null, Color.Lerp(TwinBright(ember), Color.white, 0.5f));
                }
                return;
            }
            // The one after: only the side it starts from, in short marks.
            var edge = Quaternion.Euler(0, 0, from * half) * along;
            var into = SideOf(edge) * -from;
            for (int i = 0; i < 5; i++)
            {
                float far = 2.6f + 1.35f * i;
                if (far > reach - 0.4f) break;
                var foot = at + edge * far + into * 0.1f;
                TwinLine(key + 24 + i, foot, foot + into * 0.72f, 5, new Color(0.11f, 0.04f, 0.05f), 0.8f);
                TwinLine(key + 30 + i, foot + into * 0.06f, foot + into * 0.66f, 3, TwinBright(ember), 0.95f, TwinReadOrder + 1);
            }
        }

        static Sprite SealRimSprite(bool ember) => Sprites.Centered($"fx/twinsealrim/{ember}", () => GateTwinsArt.SealRim(ember));

        // While those sweeps run, the sign over each head stays over their light.
        float _sweepTill = -9;
        int SignOrder => Time.time < _sweepTill ? TwinReadOrder + 3 : 18980;

        // As the sign over one's own head changes, the same sign's edge is lit once on the floor.
        BrandKind _signWas;
        float _signTurned = -9;

        void SignTurns()
        {
            if (BrandWorn != _signWas)
            {
                _signWas = BrandWorn;
                if (BrandWorn != BrandKind.None) _signTurned = Time.time;
            }
            float age = Time.time - _signTurned;
            if (age > 0.36f || BrandWorn == BrandKind.None) return;
            bool ember = BrandWorn == BrandKind.Fire;
            float grown = Settings.ReduceMotion ? 1 : Mathf.Lerp(0.55f, 0.85f, Mathf.Clamp01(age / 0.14f));
            TwinPiece(-500, SealRimSprite(ember), _self.Position + new Vector3(0, 0.1f - _self.Feet, 0), 0, 0.9f * Mathf.Clamp01((0.36f - age) / 0.2f), TwinReadOrder, Vector3.one * grown);
        }

        // ---- fire_wall ----

        // Each wall's gap, drawn with it (WorldView.Forces.cs): a hook at either end of it that goes along, and where it will
        // cross one's own row, the same two smaller with four marks that light as it comes.
        void WallGap(HazardState wave, Vec2 front, bool moving)
        {
            if (wave.Width <= 0) return;
            long key = (long)wave.Id << 6;
            var way = new Vector3(wave.Direction.X, wave.Direction.Y, 0);
            var side = SideOf(way);
            var at = new Vector3(front.X, front.Y, 0);
            float half = wave.Width / 2, ahead = Vector3.Dot(_self.Position - at, way);
            for (int s = -1; s <= 1; s += 2)
            {
                int k = (s + 1) / 2;
                TwinPiece(key + k, GapHookSprite(), at + side * (s * (half + 0.12f)), TurnOf(side * -s), moving ? 1 : 0.75f, TwinReadOrder + 1);
                // Walls are 9.8 tiles apart, so only one of them counts here at a time.
                if (ahead < 0.7f || ahead > 9.8f) continue;
                var post = at + way * ahead + side * (s * (half + 0.1f));
                if (Buried(post)) continue;
                int lit = moving ? Mathf.Clamp(4 - Mathf.FloorToInt(ahead / 2.45f), 0, 4) : 0;
                TwinPiece(key + 2 + k, GapHookSprite(), post, TurnOf(side * -s), 0.8f, TwinReadOrder, Vector3.one * 0.72f);
                for (int i = 0; i < 4; i++)
                {
                    var tick = post + side * (s * (0.42f + 0.26f * (3 - i)));
                    TwinLine(key + 4 + k * 8 + i, tick - way * 0.26f, tick + way * 0.26f, 4, new Color(0.11f, 0.04f, 0.05f), 0.75f);
                    TwinLine(key + 20 + k * 8 + i, tick - way * 0.2f, tick + way * 0.2f, 2, i < lit ? Color.white : new Color(0.55f, 0.2f, 0.16f), 0.95f, TwinReadOrder + 1);
                }
            }
        }

        // The red sparks that gather in the circles laid under the walls thin out from a third of the way and are gone by two
        // thirds of it: the walls come in while those circles fill, and have to be read over them. False: none any more.
        bool WallCircleSparks(HazardState hazard, ref float progress)
        {
            if (hazard.Shape != HazardShape.Circle || EmberBlow(hazard) != "fire_wall") return true;
            if (progress > 0.65f) return false;
            progress = Mathf.Min(progress, 0.65f - progress);
            return true;
        }

        static Sprite GapHookSprite() => Sprites.Centered("fx/twingap", GateTwinsArt.GapHook);

        float _ashNext;

        // Black crumbs off the wall: they fall behind it, cool and lie where they fell.
        void WallSheds(Vec2 front, Vec2 side, Vec2 way, float from, float to)
        {
            if (!Feel.Bits || Time.time < _ashNext) return;
            _ashNext = Time.time + 0.022f;
            var off = front + side * Mathf.Lerp(from, to, Random.value) - way * 0.4f;
            var start = new Vector3(off.X, off.Y, 0);
            var ends = start - new Vector3(way.X, way.Y, 0) * (0.5f + 0.9f * Random.value) + new Vector3(0, -0.2f, 0);
            AshFalls(start + new Vector3(0, 0.5f, 0), ends, 0.32f, 1.1f);
        }

        void AshFalls(Vector3 from, Vector3 to, float falls, float lies)
        {
            if (Vector3.Distance(to, _self.Position) > StandInSight || Buried(to)) return;
            int kind = Random.Range(0, GateTwinsArt.AshKinds);
            var ash = Plague(Time.time, falls + lies, 0.3f, age =>
            {
                int heat = age < falls * 0.6f ? 3 : age < falls ? 2 : age < falls + 0.2f ? 1 : 0;
                return Sprites.Centered($"fx/twincrumb/{kind}/{heat}", () => GateTwinsArt.AshCrumb(kind, heat));
            }, age =>
            {
                float u = Mathf.Clamp01(age / falls);
                return Vector3.Lerp(from, to, u) + new Vector3(0, 0.25f * Mathf.Sin(u * Mathf.PI), 0);
            });
            if (ash != null) ash.Order = ScarOrder + 2;
        }

        // The tiles a wall leaves lie alone, one in three: as such a tile cools its corners go (GateTwinsArt.TintTile).
        const float EmberCools = 1;

        static int EmberVariant(RotPatch patch, float age) =>
            patch.Kind == BossFloor.Embers && patch.Mask == 0 && age > EmberCools ? patch.Variant + PlagueMarshalArt.RotVariants : patch.Variant;

        // ---- cinder_fall ----

        void ReadCinders(HazardState hazard, Vector3 at, float progress, bool next, long key)
        {
            if (!IsStorm(BeatOf(hazard)))
            {
                // While the great one is next, a small one counts on its own edge.
                if (next || progress <= 0) return;
                int pixels = Mathf.RoundToInt(hazard.Size * Sprites.PixelsPerUnit), lit = Mathf.Clamp(Mathf.FloorToInt(progress * GreatMarkArt.Notches), 0, GreatMarkArt.Notches);
                TwinPiece(key + 51, Sprites.Centered($"fx/twinticks/{pixels}/{lit}", () => GateTwinsArt.RimTicks(pixels, lit)), at, 0, 0.95f);
                return;
            }
            if (progress <= 0 || !IsEmber(BlowOf(hazard).Boss) || Settings.ReduceMotion || !Feel.Bits || Time.time < _ashNext) return;
            // Red ash out of the air, here and there, for as long as the great one grows.
            _ashNext = Time.time + 0.05f;
            var to = _self.Position + new Vector3(Random.Range(-11f, 11f), Random.Range(-7f, 7f), 0);
            if (_stormSpared.Contains((Mathf.FloorToInt(to.x), Mathf.FloorToInt(to.y)))) return;
            int fallen = Random.Range(0, GateTwinsArt.AshKinds);
            const float falls = 0.42f;
            var ash = Plague(Time.time, falls + 0.3f, 0.2f, age =>
            {
                int heat = age < falls ? 3 : age < falls + 0.12f ? 2 : 1;
                return Sprites.Centered($"fx/twincrumb/{fallen}/{heat}", () => GateTwinsArt.AshCrumb(fallen, heat));
            }, age => to + new Vector3(0.5f, 2.8f, 0) * Mathf.Clamp01(1 - age / falls));
            if (ash != null) ash.Order = 18960;
        }

        readonly Dictionary<(int X, int Y), Vector3> _safeMiddles = new Dictionary<(int X, int Y), Vector3>();
        readonly Stack<(int X, int Y)> _safeWalk = new Stack<(int X, int Y)>();
        readonly List<(int X, int Y)> _safePatch = new List<(int X, int Y)>();
        int _safeFor = -1;

        // The ground a storm spares keeps its corners over everything, and the storm's own count runs round its edge: where
        // the storm's edge itself lies off the screen, this is where its time is read.
        void CountShelters(float progress)
        {
            if (_safeFor != _stormGround)
            {
                _safeFor = _stormGround;
                _safeMiddles.Clear();
                foreach (var tile in _stormSpared)
                {
                    if (_safeMiddles.ContainsKey(tile)) continue;
                    _safePatch.Clear();
                    _safeWalk.Push(tile);
                    _safeMiddles[tile] = Vector3.zero;
                    var sum = Vector3.zero;
                    while (_safeWalk.Count > 0)
                    {
                        var (x, y) = _safeWalk.Pop();
                        _safePatch.Add((x, y));
                        sum += new Vector3(x + 0.5f, y + 0.5f, 0);
                        for (int d = 0; d < 4; d++)
                        {
                            var beside = Beside(x, y, d);
                            if (!_stormSpared.Contains(beside) || _safeMiddles.ContainsKey(beside)) continue;
                            _safeMiddles[beside] = Vector3.zero;
                            _safeWalk.Push(beside);
                        }
                    }
                    foreach (var member in _safePatch) _safeMiddles[member] = sum / _safePatch.Count;
                }
            }
            float lit = Mathf.Floor(progress * GreatMarkArt.Notches) / GreatMarkArt.Notches;
            foreach (var pair in _safeMiddles)
            {
                var (x, y) = pair.Key;
                var middle = new Vector3(x + 0.5f, y + 0.5f, 0);
                if (Mathf.Abs(middle.x - _self.Position.x) > 13 || Mathf.Abs(middle.y - _self.Position.y) > 9) continue;
                long key = 1L << 50 | (long)(x & 0xFFFF) << 20 | (long)(y & 0xFFFF) << 4;
                for (int d = 0; d < 4; d++)
                {
                    if (_stormSpared.Contains(Beside(x, y, d))) continue;
                    var outward = Outward(d);
                    var from = middle + outward * 0.34f - pair.Value;
                    // Round from the top, the way a clock goes, as on every mark's own edge.
                    float turn = Mathf.Repeat(Mathf.Atan2(from.x, from.y) / (2 * Mathf.PI), 1);
                    bool on = turn < lit;
                    TwinLine(key + d, middle + outward * 0.22f, middle + outward * 0.52f, 5, new Color(0.06f, 0.1f, 0.22f), 0.85f);
                    TwinLine(key + 4 + d, middle + outward * 0.25f, middle + outward * 0.49f, 3, on ? Color.white : new Color(0.62f, 0.16f, 0.2f), 1, TwinReadOrder + 1);
                    if (!_stormSpared.Contains(Beside(x, y, (d + 1) & 3)))
                        TwinPiece(key + 8 + d, Sprites.Centered("fx/twinsafecorner", GateTwinsArt.SafeCorner), middle + (outward + Outward((d + 1) & 3)) * 0.34f, 90 * d, 0.95f);
                }
            }
        }

        // Right, up, left, down.
        static (int X, int Y) Beside(int x, int y, int way) => way == 0 ? (x + 1, y) : way == 1 ? (x, y + 1) : way == 2 ? (x - 1, y) : (x, y - 1);
        static Vector3 Outward(int way) => way == 0 ? Vector3.right : way == 1 ? Vector3.up : way == 2 ? Vector3.left : Vector3.down;

        // Over what the warning wrote (rows upwards): the lanes and wedges of a later turn keep their edge and little more;
        // behind the front of a lane its sparks trail off against the turn; behind the storm's front ash lies, thinner the
        // nearer the ground it spares.
        void EaseEmberMark(ShapeLayer layer, HazardState hazard, string attack, float progress)
        {
            var field = layer.Field;
            var buffer = layer.Buffer;
            int w = field.Width, h = field.Height, filled = (int)(progress * 255), front = Mathf.Max(1, field.Front);
            bool later = hazard.TicksLeft > _greatNext + GreatTogether, storm = IsStorm(BeatOf(hazard));
            bool wheel = attack == "ember_spiral" && hazard.Shape == HazardShape.Line, wedge = attack == "ember_sweep" && hazard.Shape == HazardShape.Cone;
            if (!(wheel || wedge || storm)) return;
            // The turns after the coming two are thinner still at their edges: six of them are told at once.
            bool far = wheel && hazard.TicksLeft > _greatNext + 0.6f * World.TicksPerSecond;
            bool own = IsEmber(BlowOf(hazard).Boss);
            float per = Sprites.PixelsPerUnit / (float)field.Scale, turns = wheel && BeatOf(hazard) is BossBeat beat && beat.Spin < 0 ? -1 : 1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, depth = field.Depth[i], at = ((h - 1 - y) * w + x) * 4;
                    if (depth <= 2 && far) buffer[at + 3] = (byte)(buffer[at + 3] * 0.55f);
                    if (depth <= 2 || buffer[at + 3] == 0) continue;
                    int behind = filled - field.Fill[i];
                    bool passed = progress > 0 && behind >= field.Front;
                    if (later && !storm && !(progress > 0 && behind >= 0 && !passed)) buffer[at + 3] = (byte)(buffer[at + 3] * 0.45f);
                    if (!passed) continue;
                    float wx = x + 0.5f - field.OriginX, wy = field.OriginY - (y + 0.5f);
                    if (wheel && !later && depth > 5)
                    {
                        float across = -wx * field.Sin + wy * field.Cos, gone = (behind - field.Front) / (float)front;
                        if (gone > 5) continue;
                        // Three threads that bend away from the turn the farther back they are.
                        float bent = across + turns * gone * gone * 0.55f, thread = Mathf.Abs(Mathf.Repeat(bent + 5.5f, 11) - 5.5f);
                        if (thread < 1.1f - 0.12f * gone) HazardArt.Put(buffer, at, gone < 1.5f ? GateTwinsArt.Bright(own) : gone < 3.2f ? GateTwinsArt.Plain(own) : GateTwinsArt.Deep(own), 0.9f - 0.12f * gone);
                    }
                    else if (storm && own)
                    {
                        int px = Mathf.FloorToInt(wx * field.Scale / 2), py = Mathf.FloorToInt(wy * field.Scale / 2);
                        // Low heaps lying here and there: one to a stretch of floor at most, flat below and thin at its ends.
                        int cx = Mathf.FloorToInt(px / 15f), cy = Mathf.FloorToInt(py / 10f);
                        if (PixelNoise.Value(cx, cy, 991) < 0.5f) continue;
                        float hx = px - cx * 15 - 4 - 7 * PixelNoise.Value(cx, cy, 992), hy = py - cy * 10 - 2 - 4 * PixelNoise.Value(cx, cy, 994), wideness = 2.4f + 2.2f * PixelNoise.Value(cx, cy, 996);
                        if (hx * hx / (wideness * wideness) + hy * hy / (hy > 0 ? 3.4f : 0.7f) > 1 || PixelNoise.Value(px, py, 993) < 0.12f) continue;
                        float tx = hazard.Position.X + wx / per, ty = hazard.Position.Y + wy / per;
                        bool edge = _stormSpared.Contains((Mathf.FloorToInt(tx + 0.5f), Mathf.FloorToInt(ty))) || _stormSpared.Contains((Mathf.FloorToInt(tx - 0.5f), Mathf.FloorToInt(ty)))
                            || _stormSpared.Contains((Mathf.FloorToInt(tx), Mathf.FloorToInt(ty + 0.5f))) || _stormSpared.Contains((Mathf.FloorToInt(tx), Mathf.FloorToInt(ty - 0.5f)));
                        if (edge && PixelNoise.Value(px, py, 995) < 0.75f) continue;
                        bool hot = PixelNoise.Value(px, py, 997) > 0.9f;
                        HazardArt.Put(buffer, at, hot ? GateTwinsArt.Plain(true) : new Rgba(58, 42, 46), hot ? 0.75f : 0.55f);
                    }
                }
        }

        // ---- Where they land ----

        void EmberLands(HazardState hazard, string id, bool ember, Vector3 at, Vector3 along)
        {
            var ramp = TwinRamp(ember);
            bool circle = hazard.Shape == HazardShape.Circle;
            BlastLanded(hazard, ramp, sparks: false, chunks: false, light: false, wave: circle && !TwinWaits, strength: circle ? 0.6f : 0.55f);
            _blasts[_blasts.Count - 1].Wane = (byte)(ember ? 1 : 2);
            int seed = hazard.Id * 7;
            if (hazard.Shape == HazardShape.Cone)
            {
                // The blade, and fire only along its way at the outside: the floor within is seen again at once.
                TwinSweep(at, along, hazard, ember, 0.9f, 6);
                SealLeft(at + along * (Mathf.Min(hazard.Size, 11) * 0.78f), ember);
            }
            else if (hazard.Shape == HazardShape.Line)
            {
                // A few low flames far out, none at the hub where three lanes meet.
                int k = 0;
                for (float d = 3.4f; d < hazard.Size; d += 3.3f, k++)
                    StandShard(at + along * d + SideOf(along) * ((k % 2 == 0 ? 0.26f : -0.26f) * hazard.Width), ember, Time.time + 0.008f * d, seed + k);
                if (ember) LowCinders(hazard, at, along);
            }
            else
            {
                // Round its edge, its middle left open for whoever stands there.
                int count = Mathf.Clamp(Mathf.RoundToInt(hazard.Size * 1.7f), 4, 9);
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + 0.3f + 0.35f * Mathf.Sin(seed + i * 2.3f)) * 2 * Mathf.PI / count;
                    var foot = at + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (hazard.Size * (0.7f + 0.1f * Mathf.Sin(seed + i * 1.7f)));
                    StandShard(foot, ember, Time.time + 0.015f * (i % 3), seed + i + 1);
                    if (ember && id == "cinder_fall") SideSparks(foot, Time.time + 0.015f * (i % 3), i);
                }
                if (id == "ember_sweep") Tread(at, ember, hazard.Id, 1);
                if (id == "cinder_fall" && ember) LeaveCinders(hazard);
                if (id == "cinder_fall" && !ember) FrostSpreads(at, hazard.Size);
            }
        }

        // Embers low on the floor of a lane that has gone by, from its hub outwards.
        void LowCinders(HazardState hazard, Vector3 at, Vector3 along)
        {
            var side = SideOf(along);
            for (int i = 0; i < 9; i++)
            {
                float d = 2 + i * 1.5f;
                if (d > hazard.Size) break;
                var spot = at + along * d + side * (hazard.Width * 0.36f * Mathf.Sin(hazard.Id * 1.3f + i * 2.2f));
                if (Vector3.Distance(spot, _self.Position) > StandInSight || Buried(spot)) continue;
                int kind = i % GateTwinsArt.AshKinds;
                var low = Plague(Time.time + 0.08f + 0.008f * d, 0.75f, 0.2f, age =>
                {
                    int heat = age < 0.2f ? 3 : age < 0.45f ? 2 : 1;
                    return Sprites.Centered($"fx/twincrumb/{kind}/{heat}", () => GateTwinsArt.AshCrumb(kind, heat));
                }, _ => spot);
                if (low != null) low.Order = ScarOrder + 2;
            }
        }

        // The edge of a wedge's sign stays a moment over the light of its own blow.
        void SealLeft(Vector3 at, bool ember)
        {
            if (Buried(at)) return;
            var rim = Plague(Time.time, 0.2f, 0.12f, _ => SealRimSprite(ember), _ => at);
            if (rim != null) rim.Order = TwinReadOrder;
        }

        void SideSparks(Vector3 at, float born, int variant)
        {
            if (Vector3.Distance(at, _self.Position) > StandInSight || Buried(at)) return;
            const float lasts = 0.34f;
            int kind = (variant & 0x7FFFFFFF) % 4;
            Plague(born, lasts, 0.08f, age =>
            {
                int step = Mathf.Clamp(Mathf.FloorToInt(age / lasts * GateTwinsArt.SideSteps), 0, GateTwinsArt.SideSteps - 1);
                return Sprites.Get($"fx/twinside/{kind}/{step}", () => GateTwinsArt.SideSparks(kind, step), new Vector2(0.5f, 0.3f));
            }, _ => at + new Vector3(0, -0.06f, 0));
        }

        // Frost out from the foot of a new stand, and the embers that lay there driven before it to where the ice ends.
        void FrostSpreads(Vector3 at, float reach)
        {
            const float grows = 0.3f;
            var creep = Plague(Time.time + 0.03f, 1.1f, 0.4f, age =>
            {
                int step = Mathf.Clamp(Mathf.FloorToInt(age / grows * GateTwinsArt.CreepSteps), 0, GateTwinsArt.CreepSteps - 1);
                return Sprites.Centered($"fx/twincreep/{step}", () => GateTwinsArt.FrostCreep(step));
            }, _ => at);
            if (creep != null) creep.Order = ScarOrder + 2;
            for (int i = 0; i < 10; i++)
            {
                float angle = (i + 0.4f * Mathf.Sin(i * 3.1f)) * 2 * Mathf.PI / 10;
                var way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                int kind = i % GateTwinsArt.AshKinds;
                var pushed = Plague(Time.time + 0.03f, 0.95f, 0.25f, age =>
                {
                    int heat = age < 0.3f ? 3 : age < 0.55f ? 2 : age < 0.75f ? 1 : 0;
                    return Sprites.Centered($"fx/twincrumb/{kind}/{heat}", () => GateTwinsArt.AshCrumb(kind, heat));
                }, age => at + way * (reach * (0.25f + 0.78f * (1 - Mathf.Pow(1 - Mathf.Clamp01(age / (grows + 0.1f)), 2)))));
                if (pushed != null) pushed.Order = ScarOrder + 3;
            }
        }

        // Over the burning shape (rows upwards), its age in seconds: a circle opens from its middle, a lane loses the light of
        // its core first, and a wedge goes dark from the side the blade has left, with bent strokes behind the blade that are
        // shorter the nearer they are to the sword.
        void WaneTwinBlast(Blast blast)
        {
            var field = blast.Layer.Field;
            var buffer = blast.Layer.Buffer;
            int w = field.Width, h = field.Height;
            float age = blast.Age, left = TwinWaits ? 1 - Mathf.Clamp01((age - 0.2f) / 0.16f) : 1 - Mathf.Clamp01((age - 0.3f) / 0.3f);
            bool ember = blast.Wane == 1, cone = field.Form == HazardForm.Cone, band = field.Form == HazardForm.Band;
            float reach = 1, blade = age < 0.14f ? age / 0.14f : 1 + (age - 0.14f) / 0.26f, open = Mathf.Clamp01((age - 0.03f) / 0.17f);
            byte deep = 1;
            for (int i = 0; i < field.Depth.Length; i++) if (field.Depth[i] > deep) deep = field.Depth[i];
            if (cone) reach = Mathf.Max(field.OriginX, field.Width - field.OriginX, field.OriginY, field.Height - field.OriginY);
            var bright = GateTwinsArt.Bright(ember);
            var plain = GateTwinsArt.Plain(ember);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, at = ((h - 1 - y) * w + x) * 4, depth = field.Depth[i];
                    if (depth == 0) continue;
                    float keep = left;
                    if (cone)
                    {
                        float wx = x + 0.5f - field.OriginX, wy = field.OriginY - (y + 0.5f), far = Mathf.Sqrt(wx * wx + wy * wy);
                        float turn = Mathf.Atan2(-wx * field.Sin + wy * field.Cos, wx * field.Cos + wy * field.Sin) / Mathf.Max(0.1f, field.Turn);
                        float u = ember ? 0.5f - turn : 0.5f + turn, behind = blade - u;
                        if (behind < 0) keep *= 0.5f;
                        else
                        {
                            keep *= Mathf.Lerp(1, 0.14f, Mathf.Clamp01(behind / 0.45f));
                            // The strokes lie a little inwards the farther they are behind the blade.
                            float lies = (far * field.Scale + behind * 12) / 15;
                            int which = Mathf.FloorToInt(lies);
                            // No two alike: some are missing, and each has its own place, length and breaks.
                            float stroke = Mathf.Abs((lies - which) * 15 - 4 - 7 * PixelNoise.Value(which, blast.Seed, 981)), length = (0.06f + 0.7f * far / reach) * (0.45f + 0.75f * PixelNoise.Value(which, blast.Seed, 983));
                            if (behind < length && stroke < 1.5f * (1 - behind / length) + 0.2f && left > 0 && PixelNoise.Value(which, blast.Seed, 985) > 0.3f && PixelNoise.Value(which, Mathf.FloorToInt(u * 22), 987) > 0.2f)
                            {
                                HazardArt.Put(buffer, at, behind < length * 0.2f ? bright : behind < length * 0.6f ? plain : GateTwinsArt.Deep(ember), 0.85f * left * (1 - 0.6f * behind / length));
                                continue;
                            }
                        }
                    }
                    else
                    {
                        // How far from the middle (a lane: from its middle line), ragged.
                        float outward = 1 - depth / (float)deep;
                        float ragged = outward + 0.16f * (PixelNoise.Value(x * field.Scale / 4, y * field.Scale / 4, 999 + (blast.Seed & 15)) - 0.5f);
                        if (ragged < open * (band ? 0.72f : 0.8f)) keep *= Mathf.Lerp(1, 0.07f, Mathf.Clamp01((open - ragged) / 0.2f));
                    }
                    if (keep < 1) buffer[at + 3] = (byte)(buffer[at + 3] * keep);
                }
        }
    }
}
