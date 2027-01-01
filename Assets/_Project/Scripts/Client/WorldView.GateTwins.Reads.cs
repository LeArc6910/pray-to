using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What tells the twins' blows apart (Docs/EffectReview/gate_twins.md): small pieces laid over their warnings while
    // those run, and the way each blow goes by. Only how it is drawn: every edge stays the judged one, and the way a warning
    // fills is the shared one. The pictures are GateTwinsArt.Reads.cs. ----
    sealed partial class WorldView
    {
        // Over the next mark's rim, under safe ground.
        const int TwinReadOrder = GreatRimOrder + 1;

        // ---- Pieces drawn anew every frame: each has a key, and one nobody drew this frame is gone. ----

        sealed class TwinInk
        {
            public SpriteRenderer Renderer;
            public int Frame;
        }

        readonly Dictionary<long, TwinInk> _twinInks = new Dictionary<long, TwinInk>();
        static readonly List<long> _twinInksGone = new List<long>();
        int _twinInkFrame;

        void TwinPiece(long key, Sprite sprite, Vector3 at, float turn = 0, float alpha = 1, int order = TwinReadOrder, Vector3? scale = null, Color? tint = null)
        {
            if (alpha <= 0.01f) return;
            if (!_twinInks.TryGetValue(key, out var ink)) _twinInks[key] = ink = new TwinInk { Renderer = Renderer(_root.transform, "Twin read", null, Color.white) };
            ink.Frame = _twinInkFrame;
            var r = ink.Renderer;
            r.sprite = sprite;
            r.transform.localPosition = at;
            r.transform.localRotation = Quaternion.Euler(0, 0, turn);
            r.transform.localScale = scale ?? Vector3.one;
            r.sortingOrder = order;
            r.color = Faded(tint ?? Color.white, alpha);
        }

        void TwinLine(long key, Vector3 from, Vector3 to, float pixels, Color color, float alpha, int order = TwinReadOrder)
        {
            var along = to - from;
            if (along.sqrMagnitude < 1e-4f) return;
            TwinPiece(key, Shapes.Square, (from + to) / 2, TurnOf(along), alpha, order, new Vector3(along.magnitude, pixels / Sprites.PixelsPerUnit, 1), color);
        }

        static float TurnOf(Vector3 along) => Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;

        void SweepTwinInks()
        {
            _twinInksGone.Clear();
            foreach (var pair in _twinInks)
            {
                if (pair.Value.Frame == _twinInkFrame) continue;
                Object.Destroy(pair.Value.Renderer.gameObject);
                _twinInksGone.Add(pair.Key);
            }
            foreach (long key in _twinInksGone) _twinInks.Remove(key);
            _twinInkFrame++;
        }

        // ---- What makes way for the next mark ----

        // The shared burst of a beat under their own pieces.
        const float TwinBurst = 0.4f;

        bool TwinWaits => _greatLive.Count > 0;

        // How strongly a scar of theirs is drawn: faint at once where another mark waits.
        float TwinScarLeft(float age) => TwinWaits && IsGateTwin(_bossInView?.Id) ? Mathf.Lerp(1, 0.35f, Mathf.Clamp01((age - 0.1f) / 0.25f)) : 1;

        static bool[] _twinClosed = new bool[256];

        void TwinScar(HazardField field, HazardState hazard, bool ember, byte[] buffer)
        {
            float per = field.Scale / (float)Sprites.PixelsPerUnit;
            int left = Mathf.FloorToInt(hazard.Position.X - field.OriginX * per) - 1, low = Mathf.FloorToInt(hazard.Position.Y + (field.OriginY - field.Height) * per) - 1;
            int wide = Mathf.CeilToInt(field.Width * per) + 3, high = Mathf.CeilToInt(field.Height * per) + 3;
            if (_twinClosed.Length < wide * high) _twinClosed = new bool[wide * high];
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++) _twinClosed[y * wide + x] = Buried(new Vector3(left + x + 0.5f, low + y + 0.5f, 0));
            // The glass has cracks of its own and no tiles, and its last blow breaks the whole hall: joints drawn on either would read as a grid.
            GateTwinsArt.FloorScar(field, hazard.Position.X, hazard.Position.Y, ember, hazard.Id, _twinClosed, left, low, wide, !OnGlass && !IsGlassMark(hazard), buffer, EmberBlow(hazard) == null);
        }

        // The filled part of the other circles a front may run into: middle and reach, in the pixels of the mark being written.
        // Beside it, whether that one lands in the same turn.
        readonly List<(Vector3 Disc, bool Same)> _twinFilled = new List<(Vector3, bool)>();

        // Over what the warning wrote (rows upwards). mirror_step alone, whose circles come thick: those of a later turn keep
        // their front, a thin edge and small marks of their time; under one's own feet the red is thinner. A front stops where
        // it runs into what another circle has filled (the user's own word, 2027-01-01), so circles growing over one another
        // show one outline and not a small circle inside each; where and which way each grows is as it was. One that lands
        // sooner is never cut by a later one.
        void EaseTwinMark(ShapeLayer layer, HazardState hazard, float progress, bool blink)
        {
            if (hazard.FromMonster) return;
            var (boss, attack) = BlowOf(hazard);
            if (EmberBlow(hazard) is string own) EaseEmberMark(layer, hazard, own, progress);
            if (hazard.Shape != HazardShape.Circle) return;
            if (IsGateTwin(boss) && attack == "ice_shard" && !hazard.Harmful) FillShardOnce(layer, hazard, progress);
            if (!IsGateTwin(boss) || attack != "mirror_step") return;
            bool later = hazard.TicksLeft > _greatNext + GreatTogether;
            var field = layer.Field;
            var buffer = layer.Buffer;
            int w = field.Width, h = field.Height, filled = (int)(progress * 255);
            float per = Sprites.PixelsPerUnit / (float)field.Scale, near = 1.1f * per;
            float fx = (_self.Position.x - hazard.Position.X) * per + field.OriginX, fy = field.OriginY - (_self.Position.y - _self.Feet - hazard.Position.Y) * per;
            TwinFilled(field, hazard, per);
            var join = _greatMarks.TryGetValue(hazard.Id, out var great) ? great.Join : null;
            var body = HazardArt.Tone(ToneOf(hazard))[2];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, depth = field.Depth[i], at = ((h - 1 - y) * w + x) * 4 + 3;
                    if (depth == 0 || buffer[at] == 0) continue;
                    int behind = filled - field.Fill[i];
                    if (progress > 0 && behind >= 0 && behind < field.Front)
                    {
                        // Its edge stays its edge: only the front itself is taken out, for the filling behind it.
                        bool joined = join != null && join[i] != 0;
                        if (depth <= 2 && !joined || !InTwinFilled(x + 0.5f, y + 0.5f, false)) continue;
                        // What another of its turn draws for both is left to that one.
                        if (joined && join[i] == 1)
                        {
                            buffer[at] = 0;
                            continue;
                        }
                        HazardArt.Put(buffer, at - 3, body, blink ? 0.5f : ((x + y) & 3) == 0 ? 0.42f : 0.26f);
                    }
                    // Ground it draws for both and has not reached itself, but another of its turn has: filled already.
                    else if (progress > 0 && behind < 0 && join != null && join[i] != 1 && (depth > 2 || join[i] == 2) && InTwinFilled(x + 0.5f, y + 0.5f, true))
                        HazardArt.Put(buffer, at - 3, body, blink ? 0.5f : ((x + y) & 3) == 0 ? 0.42f : 0.26f);
                    if (later && depth > 2) buffer[at] = (byte)(buffer[at] * 0.35f);
                    float dx = x - fx, dy = (y - fy) * 1.3f, d = dx * dx + dy * dy;
                    if (depth > 2 && d < near * near) buffer[at] = (byte)(buffer[at] * (0.4f + 0.6f * d / (near * near)));
                }
        }

        void TwinFilled(HazardField field, HazardState hazard, float per)
        {
            _twinFilled.Clear();
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Id == hazard.Id || !other.Harmful || other.FromMonster || other.Shape != HazardShape.Circle || other.TicksLeft > hazard.TicksLeft + GreatTogether || BlowOf(other).Attack != "mirror_step") continue;
                // Short of its front by half, so that the two fronts still meet.
                float grown = Mathf.Floor(Mathf.Clamp01(HeldProgress(other, view.Progress)) * HazardArt.FillSteps) / HazardArt.FillSteps, reach = grown * other.Size * per - 0.8f;
                if (reach > 0) _twinFilled.Add((new Vector3((other.Position.X - hazard.Position.X) * per + field.OriginX, field.OriginY - (other.Position.Y - hazard.Position.Y) * per, reach), Mathf.Abs(other.TicksLeft - hazard.TicksLeft) <= GreatTogether));
            }
        }

        bool InTwinFilled(float x, float y, bool same)
        {
            foreach (var (disc, together) in _twinFilled)
            {
                if (same && !together) continue;
                float dx = x - disc.x, dy = y - disc.y;
                if (dx * dx + dy * dy < disc.z * disc.z) return true;
            }
            return false;
        }

        // The two yellow circles the mirrors will stand in: what they share is filled by one of them alone (the shared tool
        // joins only what hurts). Edges and fronts are both kept.
        void FillShardOnce(ShapeLayer layer, HazardState hazard, float progress)
        {
            var field = layer.Field;
            int w = field.Width, h = field.Height, filled = (int)(progress * 255);
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Id >= hazard.Id || other.Harmful || other.Shape != HazardShape.Circle || BlowOf(other).Attack != "ice_shard" || Mathf.Abs(other.TicksLeft - hazard.TicksLeft) > GreatTogether) continue;
                float ox = (other.Position.X - hazard.Position.X) * per + field.OriginX, oy = field.OriginY - (other.Position.Y - hazard.Position.Y) * per, reach = other.Size * per;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x, behind = filled - field.Fill[i];
                        if (field.Depth[i] <= 2 || progress > 0 && behind >= 0 && behind < field.Front) continue;
                        float dx = x + 0.5f - ox, dy = y + 0.5f - oy;
                        if (dx * dx + dy * dy < reach * reach) layer.Buffer[((h - 1 - y) * w + x) * 4 + 3] = 0;
                    }
            }
        }

        // ---- While they run ----

        bool _shardOn, _cordOn;
        float _shardTill;
        readonly Dictionary<int, Vector3> _twinStood = new Dictionary<int, Vector3>();

        void TwinReads()
        {
            _shardOn = Time.time < _shardTill;
            _cordOn = false;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, attack) = BlowOf(hazard);
                if (!IsGateTwin(boss)) continue;
                if (IsForce(hazard))
                {
                    // The cord alone: a wall of fire is a force too, and its measure is its gap, the one safe way through.
                    if (hazard.Shape == HazardShape.Cord) ReadCord(hazard);
                    continue;
                }
                if (hazard.Warning == AttackWarning.Hidden) continue;
                bool ember = IsEmber(boss);
                var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
                bool next = hazard.TicksLeft <= _greatNext + GreatTogether;
                long key = (long)hazard.Id << 6;
                string own = EmberBlow(hazard), laid = own ?? AsLaid(hazard, attack);
                if (own != null) ReadEmbers(hazard, own, at, along, ember, view.Progress, next, key);
                switch (laid)
                {
                    case "ice_lance": ReadLance(hazard, at, along, ember, view.Progress, next, key); break;
                    case "frost_rush": ReadRush(hazard, at, along, ember, view.Progress, key); break;
                    case "frost_sweep":
                    case "ember_sweep": ReadSweep(hazard, at, along, ember, view.Progress, next, key, own == null); break;
                    case "ice_shard":
                        _shardOn = true;
                        ReadShard(hazard, at, along, view.Progress, key);
                        break;
                    case "bound_cord": ReadBound(hazard, at, along, view.Progress, key); break;
                    case "mirror_step": ReadStep(hazard, at, ember, view.Progress, key); break;
                    case World.TwinHalves: ReadHalves(hazard, at, along, ember, view.Progress, next, key); break;
                }
                if (own != null || hazard.Shape != HazardShape.Cone || hazard.Beat == 0 || attack == World.TwinHalves || attack == "frost_sweep" || attack == "ember_sweep") continue;
                Seal(key + 40, at, along, 5, ember, view.Progress);
                if (attack == World.DoorVow) Seal(key + 41, at, along, 9, ember, view.Progress);
            }
            if (_shardOn) ReadMirrors();
            HubCoals();
            SignTurns();
            SweepTwinInks();
        }

        // The sign of one of the two on the floor, thinner the nearer one stands to it: at the feet there is only the ring.
        void Seal(long key, Vector3 at, Vector3 along, float far, bool ember, float progress)
        {
            int frame = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * 6) % 4;
            var spot = at + along * far;
            float near = Mathf.Clamp01((Vector3.Distance(spot, _self.Position) - 1.7f) / 0.9f), from = Mathf.Clamp01(progress / 0.08f);
            TwinPiece(key, Sprites.Centered($"fx/twinseal/{ember}/{frame}", () => GateTwinsArt.FloorSeal(ember, frame)), spot, 0, near * from, 46);
        }

        void ReadLance(HazardState hazard, Vector3 at, Vector3 along, bool ember, float progress, bool next, long key)
        {
            if (hazard.Shape != HazardShape.Line) return;
            var side = new Vector3(-along.y, along.x, 0);
            if (next)
                foreach (var other in _greatLive)
                {
                    // Where two lanes part: a short mark on each of the sides that face each other, lit from the first.
                    if (other.Id == hazard.Id || other.Shape != HazardShape.Line || Mathf.Abs(other.TicksLeft - hazard.TicksLeft) > GreatTogether) continue;
                    float cross = along.x * other.Direction.Y - along.y * other.Direction.X, turn = Mathf.Asin(Mathf.Clamp(cross, -1, 1));
                    if (Mathf.Abs(turn) < 0.1f || Mathf.Abs(turn) > 0.6f || Vec2.Dot(hazard.Direction, other.Direction) < 0 || Vec2.Distance(hazard.Position, other.Position) > 0.5f) continue;
                    float part = hazard.Width / 2 / Mathf.Tan(Mathf.Abs(turn) / 2) + 0.5f, way = Mathf.Sign(turn);
                    if (part > hazard.Size) continue;
                    var spot = at + along * part + side * (way * (hazard.Width / 2 - 0.18f));
                    TwinPiece(key + (way > 0 ? 1 : 2), Shapes.Square, spot, TurnOf(along), 1, TwinReadOrder, new Vector3(0.5f, 0.19f, 1), HazardArtTint(TwinBright(ember)));
                }
            if (!ember) return;
            // Its lines are lit from their roots: coals drawn together there.
            var root = at + along * 1.5f;
            for (int i = 0; i < 3; i++)
            {
                float t = Settings.ReduceMotion ? 0.5f : (progress * 2.4f + i / 3f) % 1, turn = i * 2.1f + hazard.Id + 1.5f * t;
                TwinPiece(key + 4 + i, Sprites.Centered("fx/twinmote/True", () => GateTwinsArt.Mote(true)), root + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn) * 0.7f, 0) * (1.3f * (1 - t) + 0.12f), 0, 0.5f + 0.5f * t, 18970);
            }
        }

        static Color HazardArtTint(Color c) => Color.Lerp(c, Color.white, 0.35f);

        // The other's half of a lance or a dash is told as a wing of its own wheel (World.LaidBy); by its measure it is known
        // for what the two of them do together (told in eighths and the like, so not to the hair).
        string AsLaid(HazardState hazard, string attack)
        {
            if (attack != World.EmberWheel || hazard.Shape != HazardShape.Line || _bossInView == null) return attack;
            foreach (var own in _bossInView.Attacks)
                if (own.Id == "ice_lance" || own.Id == "frost_rush")
                    foreach (var beat in own.Beats)
                        if (beat.Shape == HazardShape.Line && Mathf.Abs(beat.Width - hazard.Width) < 0.1f && Mathf.Abs(beat.Size - hazard.Size) < 0.1f) return own.Id;
            return attack;
        }

        // Whether it is the first of the two dashes: Frost's own is told so, the other's lands with it.
        bool IsFirstDash(HazardState hazard)
        {
            foreach (var view in _client.Hazards())
                if (Mathf.Abs(view.State.TicksLeft - hazard.TicksLeft) <= GreatTogether && BlowOf(view.State).Attack == "frost_rush" && BeatOf(view.State)?.Id == "one") return true;
            return false;
        }

        void ReadRush(HazardState hazard, Vector3 at, Vector3 along, bool ember, float progress, long key)
        {
            if (hazard.Shape != HazardShape.Line) return;
            // At the knight's feet, longer the way it will go as its moment comes.
            int length = 16 + Mathf.RoundToInt(progress * 6) * 8;
            float far = length / (float)Sprites.PixelsPerUnit;
            bool first = IsFirstDash(hazard);
            // The two of them stand side by side in one lane, so each keeps to a half of it.
            var from = at + along * (first ? 0.5f : 1.7f) + new Vector3(0, first ? (ember ? -0.5f : 0.35f) : 0, 0);
            TwinPiece(key, Sprites.Centered($"fx/twinstreak/{ember}/{length}", () => GateTwinsArt.Streak(ember, length)), from + along * (far / 2), TurnOf(along), 1);
            if (first) return;
            float beats = Settings.ReduceMotion ? 1 : 0.75f + 0.25f * Mathf.Sin(Time.time * 14);
            TwinPiece(key + 1, Sprites.Centered($"fx/twinstart/{ember}", () => GateTwinsArt.Start(ember)), at + along * 0.7f, TurnOf(along), beats);
        }

        void ReadSweep(HazardState hazard, Vector3 at, Vector3 along, bool ember, float progress, bool next, long key, bool reaches)
        {
            if (hazard.Shape != HazardShape.Cone) return;
            // The sign on the outer middle of its arc, and how far this one sword goes in its own colour.
            float reach = Mathf.Min(hazard.Size, 11);
            Seal(key, at, along, reach * 0.78f, ember, progress);
            // Ember's own has its white edge instead (ReadWedge).
            if (!reaches) return;
            int pixels = Mathf.RoundToInt(reach * Sprites.PixelsPerUnit), degrees = Mathf.RoundToInt(hazard.Width);
            TwinPiece(key + 1, Sprites.Centered($"fx/twinreach/{ember}/{pixels}/{degrees}", () => GateTwinsArt.Reach(ember, pixels, degrees)), at, TurnOf(along), next ? 0.85f : 0.4f, next ? TwinReadOrder : 47);
        }

        void ReadShard(HazardState hazard, Vector3 at, Vector3 along, float progress, long key)
        {
            if (hazard.Shape == HazardShape.Circle && !hazard.Harmful)
            {
                // A stand of ice first, then the glass seen rising in it.
                TwinPiece(key, Sprites.Centered("fx/mirrorfoot", GateTwinsArt.MirrorFoot), at, 0, Mathf.Clamp01(progress / 0.08f));
                int grown = Mathf.Clamp(Mathf.CeilToInt((progress - 0.3f) / 0.7f * 4), 0, 4);
                if (grown > 0) TwinPiece(key + 1, TwinMirror(grown), at, 0, 0.62f);
                return;
            }
            if (hazard.Shape != HazardShape.Line) return;
            // Out of each mirror it goes through, both ways along it, one line after the other.
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Crystal) continue;
                var mirror = new Vector3(prop.Position.X, prop.Position.Y, 0);
                float d = Vector3.Dot(mirror - at, along);
                if (d < 0 || d > hazard.Size || (at + along * d - mirror).sqrMagnitude > 0.6f) continue;
                float runs = Mathf.Clamp01((progress - 0.12f * (hazard.Id & 1)) / 0.5f);
                float ahead = Mathf.Min(hazard.Size - d, 7) * runs, back = Mathf.Min(d, 7) * runs;
                TwinLine(key + 2, mirror - along * back, mirror + along * ahead, 1.4f, (hazard.Id & 1) == 0 ? TwinFrostBright : TwinEmberBright, 0.85f);
                break;
            }
        }

        static Sprite TwinMirror(int grown) =>
            Sprites.Get($"fx/gatemirror/False/0/{grown}", () => GateTwinsArt.Mirror(false, 0, grown / 4f), new Vector2(0.5f, GateTwinsArt.MirrorFloor / (float)GateTwinsArt.MirrorHeight));

        // The standing mirrors over the fire that comes out of them, each with a bar of its light crossing it: the light of
        // one goes the other way than that of the other.
        void ReadMirrors()
        {
            int way = -1;
            foreach (var prop in _client.Props())
            {
                if (prop.Kind != PropKind.Crystal) continue;
                way = -way;
                var at = new Vector3(prop.Position.X, prop.Position.Y, 0);
                long key = -((long)prop.Id << 6) - 1;
                TwinPiece(key, Sprites.Centered("fx/mirrorfoot", GateTwinsArt.MirrorFoot), at, 0, 0.9f, 48);
                if (Before(at)) continue;
                TwinPiece(key - 1, TwinMirror(4), at, 0, 1, TwinReadOrder);
                float t = Settings.ReduceMotion ? 0.5f : Time.time * 0.9f % 1;
                TwinPiece(key - 2, Sprites.Centered($"fx/twinglint/{way > 0}", () => GateTwinsArt.Glint(way > 0)), at + new Vector3(Mathf.Lerp(-0.3f, 0.3f, t) * way, 1.2f, 0), 0, 0.85f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI), TwinReadOrder + 1);
            }
        }

        // Somebody stands in front of what is there.
        bool Before(Vector3 at)
        {
            bool Over(Vector3 who, float wide) => who.y < at.y + 0.1f && who.y > at.y - 2.6f && Mathf.Abs(who.x - at.x) < wide;
            if (Over(_self.Position, 1.1f)) return true;
            foreach (var other in _client.Others())
                if (Over(new Vector3(other.Position.X, other.Position.Y, 0), other.Boss != null ? 1.8f : 1.1f)) return true;
            return false;
        }

        void ReadBound(HazardState hazard, Vector3 at, Vector3 along, float progress, long key)
        {
            if (hazard.Shape != HazardShape.Line) return;
            // It is a cord that will be drawn here, not a rush: two threads wound along the middle of the band, white and
            // orange. Once the cord is there it says so itself.
            const float piece = GateTwinsArt.WeaveWidth / 16f;
            int k = 0;
            for (float d = piece / 2; d < hazard.Size && k < 8; d += piece, k++)
            {
                var spot = at + along * d;
                if (Vector3.Distance(spot, _self.Position) > StandInSight) continue;
                TwinPiece(key + k, Sprites.Centered("fx/twinweave", GateTwinsArt.Weave), spot, TurnOf(along), _cordOn ? 0.6f : 0.95f, 47);
            }
        }

        // The cord between the two, over what DrawCord draws: how wide it burns on the floor, the dark under it, its ends
        // and knots, and the light that runs in along it from both.
        void ReadCord(HazardState cord)
        {
            if (cord.Size < 0.5f) return;
            _cordOn = true;
            var at = new Vector3(cord.Position.X, cord.Position.Y, 0);
            var along = new Vector3(cord.Direction.X, cord.Direction.Y, 0);
            var side = new Vector3(-along.y, along.x, 0);
            var raised = new Vector3(0, 0.7f, 0);
            var end = at + along * cord.Size;
            long key = (long)cord.Id << 6;
            const int over = DarkOrder + 15;
            TwinLine(key, at + raised + new Vector3(0, -0.3f, 0), end + raised + new Vector3(0, -0.3f, 0), 3, new Color(0.04f, 0.03f, 0.09f), 0.75f, DarkOrder + 13);
            // It burns whoever touches it for as long as it is there: the judged width on the floor.
            TwinLine(key + 2, at, end, cord.Width * Sprites.PixelsPerUnit, new Color(0.72f, 0.12f, 0.12f), 0.3f, DarkOrder + 12);
            for (int s = -1; s <= 1; s += 2)
                TwinLine(key + 2 + s, at + side * (s * cord.Width / 2), end + side * (s * cord.Width / 2), 1.2f, new Color(1, 0.36f, 0.3f), 0.8f, DarkOrder + 12);
            int frame = Settings.ReduceMotion ? 0 : Mathf.FloorToInt(Time.time * 8) % 4;
            TwinPiece(key + 5, Sprites.Centered($"fx/cordring/False/{frame}", () => GateTwinsArt.CordRing(false, frame)), at + raised, 0, 1, over + 2);
            TwinPiece(key + 6, Sprites.Centered($"fx/cordring/True/{frame}", () => GateTwinsArt.CordRing(true, frame)), end + raised, 0, 1, over + 2);
            float t = Settings.ReduceMotion ? 0.6f : Time.time * 0.8f % 1, runs = Mathf.Clamp01(t / 0.8f) * 0.5f;
            bool met = runs >= 0.5f;
            TwinPiece(key + 7, Sprites.Centered($"fx/cordknot/{met}", () => GateTwinsArt.Knot(met)), (at + end) / 2 + raised, 0, 1, over + 1);
            if (!met)
                for (int i = 0; i < 2; i++)
                {
                    bool fire = i == 1;
                    TwinPiece(key + 8 + i, Sprites.Centered($"fx/twinmote/{fire}", () => GateTwinsArt.Mote(fire)), Vector3.Lerp(at, end, fire ? 1 - runs : runs) + raised, 0, 1, over, Vector3.one * 1.4f);
                }
            // Where it leaves the picture, a knot at the edge of it: there is more of it out there.
            float tall = _camera.orthographicSize - 0.6f, wide = _camera.orthographicSize * _camera.aspect - 0.6f;
            var eye = _root.transform.InverseTransformPoint(_camera.transform.position);
            for (int i = 0; i < 2; i++)
            {
                var from = (i == 0 ? at : end) + raised;
                if (Mathf.Abs(from.x - eye.x) < wide && Mathf.Abs(from.y - eye.y) < tall) continue;
                if (!Clip(from, (i == 0 ? end : at) + raised, eye, wide, tall, out var edge)) continue;
                TwinPiece(key + 10 + i, Sprites.Centered("fx/cordknot/True", () => GateTwinsArt.Knot(true)), edge, 0, 1, over + 3, Vector3.one * 1.25f);
            }
        }

        // Where a line from outside the picture comes into it.
        static bool Clip(Vector3 from, Vector3 to, Vector3 eye, float wide, float tall, out Vector3 edge)
        {
            float enter = 0, leave = 1;
            var way = to - from;
            bool Side(float start, float step, float half)
            {
                if (Mathf.Abs(step) < 1e-5f) return Mathf.Abs(start) <= half;
                float a = (-half - start) / step, b = (half - start) / step;
                enter = Mathf.Max(enter, Mathf.Min(a, b));
                leave = Mathf.Min(leave, Mathf.Max(a, b));
                return true;
            }
            bool inside = Side(from.x - eye.x, way.x, wide) & Side(from.y - eye.y, way.y, tall) && enter <= leave;
            edge = from + way * enter;
            return inside;
        }

        void ReadStep(HazardState hazard, Vector3 at, bool ember, float progress, long key)
        {
            if (hazard.Shape != HazardShape.Circle) return;
            if (hazard.Beat == 0)
            {
                // The two that will change places: a pair of feet in each, on the side that faces the other. At first in
                // its own colour, then in that of who will stand there.
                foreach (var view in _client.Hazards())
                {
                    var other = view.State;
                    if (other.Id == hazard.Id || other.Beat != 0 || other.Shape != HazardShape.Circle || BlowOf(other).Attack != "mirror_step") continue;
                    var way = (new Vector3(other.Position.X, other.Position.Y, 0) - at).normalized;
                    var side = new Vector3(-way.y, way.x, 0);
                    bool shown = progress > 0.55f != ember;
                    for (int i = 0; i < 2; i++)
                    {
                        bool right = i == 1;
                        TwinPiece(key + i, Sprites.Centered($"fx/bootprint/{shown}", () => GateTwinsArt.HalfPrint(shown, true, true)), at + way * (hazard.Size * (0.5f + 0.16f * i)) + side * (right ? -0.45f : 0.45f), TurnOf(way) - 90, 0.95f);
                    }
                    break;
                }
            }
            // From the sign over one's head to one's own feet.
            if (BrandWorn == BrandKind.None || Vector3.Distance(at, _self.Position) > hazard.Size + 3) return;
            var feet = _self.Position + new Vector3(0, -_self.Feet + 0.15f, 0);
            var head = _self.Position + new Vector3(0, _self.Top + _self.Feet + 0.3f, 0);
            TwinLine(-3, head, feet, 1, TwinBright(BrandWorn == BrandKind.Fire), 0.85f);
        }

        void ReadHalves(HazardState hazard, Vector3 at, Vector3 along, bool ember, float progress, bool next, long key)
        {
            if (hazard.Shape != HazardShape.Cone) return;
            Seal(key, at, along, 5.6f, ember, progress);
            Seal(key + 1, at, along, 9.6f, ember, progress);
            // Its own stuff creeping out over the tiles down the middle of it.
            var side = new Vector3(-along.y, along.x, 0);
            for (int i = 0; i < 6; i++)
            {
                float grown = Mathf.Clamp01((progress - 0.1f * i) / 0.12f), far = 2.6f + 1.5f * i;
                var spot = at + along * far + side * ((i % 2 == 0 ? 0.16f : -0.16f) * far);
                spot = new Vector3(Mathf.Floor(spot.x) + 0.5f, Mathf.Floor(spot.y) + 0.5f, 0);
                if (grown <= 0 || Buried(spot) || Vector3.Distance(spot, _self.Position) < 1.3f) continue;
                int kind = i % 4;
                TwinPiece(key + 2 + i, Sprites.Centered($"fx/twinspread/{ember}/{kind}", () => GateTwinsArt.Spread(ember, kind)), spot, 0, (next ? 0.9f : 0.6f) * grown, 46, Vector3.one * Mathf.Lerp(0.5f, 1, grown));
            }
        }

        // ---- As they land ----

        // One stroke of their swords' own ice or fire along a line, soon gone.
        void TwinStroke(Vector3 from, Vector3 to, float heavy, Color color, float life, int order, BossStroke stroke)
        {
            var along = to - from;
            float length = along.magnitude;
            if (length < 0.05f) return;
            int pixels = Mathf.Clamp(Mathf.RoundToInt(length * Sprites.PixelsPerUnit / 8f) * 8, 16, 400);
            var line = Renderer(_root.transform, "Twin stroke", Sprites.Centered($"fx/stroke/{stroke}/{pixels}", () => BossStrokeArt.Line(stroke, pixels)), color);
            line.transform.localPosition = (from + to) / 2;
            line.transform.localRotation = Quaternion.Euler(0, 0, TurnOf(along));
            var scale = new Vector3(length * Sprites.PixelsPerUnit / pixels, heavy, 1);
            line.transform.localScale = scale;
            line.sortingOrder = order;
            _bits.Add(new Bit { Renderer = line, Velocity = Vector3.zero, Color = color, Life = life, Thin = true, LateFade = true, Scale = scale });
        }

        const float LanceSpeed = 64;

        // A great lance at the front, the tail thin behind it and scales falling off it. No beam: the line it took is told by
        // where it went.
        void LanceFlies(Vector3 at, Vector3 along, HazardState hazard, bool ember)
        {
            float life = hazard.Size / LanceSpeed + 0.05f;
            var head = Plague(Time.time, life, 0.04f, _ => Sprites.Centered($"fx/twinfly/{ember}", () => GateTwinsArt.Flying(ember)), age => at + along * Mathf.Min(hazard.Size - 1, 1.5f + age * LanceSpeed));
            if (head != null)
            {
                head.Order = 19002;
                head.Renderer.transform.localRotation = Quaternion.Euler(0, 0, TurnOf(along));
            }
            var side = new Vector3(-along.y, along.x, 0);
            int k = 0;
            // A blade here and there where it passed, none where the lanes part.
            for (float d = 5.2f + (hazard.Id % 3) * 0.8f; d < hazard.Size; d += 3.4f, k++)
                StandShard(at + along * d + side * ((k % 2 == 0 ? 0.26f : -0.26f) * hazard.Width), ember, Time.time + d / LanceSpeed, hazard.Id * 7 + k);
            k = 0;
            for (float d = 2.4f; d < hazard.Size; d += 2.4f, k++)
            {
                var spot = at + along * d + side * (0.32f * hazard.Width * Mathf.Sin(k * 2.3f + hazard.Id));
                if (Vector3.Distance(spot, _self.Position) > StandInSight || Buried(spot)) continue;
                int kind = (k + hazard.Id) % GateTwinsArt.Scales;
                float way = ember ? 0.5f : -0.9f, turn = k * 70;
                var scale = Plague(Time.time + d / LanceSpeed, 0.42f, 0.14f, _ => Sprites.Centered($"fx/twinscale/{ember}/{kind}", () => GateTwinsArt.Scale(ember, kind)),
                    age => spot + new Vector3(0, 0.55f + way * age * (ember ? 1 : 0.4f + age * 2.4f), 0));
                if (scale == null) return;
                scale.Order = 19001;
                scale.Renderer.transform.localRotation = Quaternion.Euler(0, 0, turn);
            }
        }

        // A knight gone by: the white of it out first, two tracks of the blade side by side behind, the floor's ice heaped at
        // the front and thinner the further back; its end closed for a moment.
        void RushPasses(Vector3 at, Vector3 along, HazardState hazard, bool ember)
        {
            if (hazard.Shape != HazardShape.Line) return;
            var side = new Vector3(-along.y, along.x, 0);
            var end = at + along * hazard.Size;
            var stroke = ember ? BossStroke.Flame : BossStroke.Ice;
            TwinStroke(at + along * (hazard.Size * 0.4f), end, 0.7f, new Color(1, 1, 1, 0.9f), 0.12f, 19002, stroke);
            for (int s = -1; s <= 1; s += 2)
                TwinStroke(at + along * 0.4f + side * (s * 0.24f * hazard.Width), end - along * 0.4f + side * (s * 0.24f * hazard.Width), 0.42f, TwinColor(ember), 0.4f, ScarOrder + 2, stroke);
            int k = 0;
            void Heap(float back, float across, float late) => StandShard(end - along * back + side * (across * hazard.Width), ember, Time.time + late, hazard.Id * 7 + k++);
            for (int i = 0; i < 5; i++) Heap(0.5f + 0.35f * (i % 2), -0.4f + 0.2f * i, 0);
            for (int i = 0; i < 3; i++) Heap(1.9f, -0.28f + 0.28f * i, 0.02f);
            Heap(3.6f, 0.3f, 0.03f);
            Heap(4.6f, -0.32f, 0.03f);
            Heap(7.2f, 0.36f, 0.04f);
            Heap(10.4f, -0.36f, 0.05f);
            for (int s = -1; s <= 1; s += 2) Chips(end - along * 0.8f + side * (s * 0.42f * hazard.Width), side * s, TwinRamp(ember), 5, 18, 55);
            int across_ = Mathf.RoundToInt(hazard.Width * Sprites.PixelsPerUnit);
            var bar = Plague(Time.time, 0.4f, 0.12f, _ => Sprites.Centered($"fx/twinend/{ember}/{across_}", () => GateTwinsArt.EndBar(ember, across_)), _ => end - along * 0.25f);
            if (bar != null)
            {
                bar.Order = TwinReadOrder;
                bar.Renderer.transform.localRotation = Quaternion.Euler(0, 0, TurnOf(along));
            }
            // Fire through the ice between the halves: steam.
            if (Mathf.Abs(along.x) < 0.2f) return;
            float d = (_seamAt - at.x) / along.x;
            if (d > 0 && d < hazard.Size) Steam(at + along * d, hazard.Width);
        }

        void Steam(Vector3 at, float wide)
        {
            for (int i = 0; i < 6; i++)
            {
                int size = i % 2 == 0 ? 9 : 11;
                var color = new Color(0.86f, 0.9f, 0.95f, 0.75f);
                var puff = Renderer(_root.transform, "Steam", Sprites.Centered($"fx/hazard/puff/{size}", () => HazardArt.Puff(size)), color);
                puff.transform.localPosition = at + new Vector3(0.3f * Mathf.Sin(i * 2.6f), (i / 5f - 0.5f) * wide, 0);
                puff.sortingOrder = 19003;
                _bits.Add(new Bit { Renderer = puff, Velocity = new Vector3(0.5f * Mathf.Sin(i * 1.9f), 1.7f, 0), Color = color, Life = 0.4f + 0.05f * i, Drag = 1.5f });
            }
        }

        // The edge of a sword all round the outside, and two short thin traces parting from where it went.
        void TwinSweep(Vector3 at, Vector3 along, HazardState hazard, bool ember, float heavy = 1.5f, int most = 13)
        {
            var stroke = ember ? BossStroke.Flame : BossStroke.Ice;
            KyleArc(at, along, hazard.Size * 0.95f, hazard.Width, heavy, TwinBright(ember), stroke);
            float half = hazard.Width / 2, way = ember ? 1 : -1;
            for (int i = 0; i < 2; i++)
            {
                var toward = Quaternion.Euler(0, 0, way * half * (0.5f - 0.75f * i)) * along;
                var tone = Faded(TwinColor(ember), 0.6f);
                float radius = hazard.Size * (0.74f - 0.16f * i);
                int pixels = Mathf.Clamp(Mathf.RoundToInt(radius * Sprites.PixelsPerUnit / 4f) * 4, 12, 160), wide = 40;
                var arc = Renderer(_root.transform, "Twin trace", Sprites.Centered($"fx/strokearc/{stroke}/{pixels}/{wide}", () => BossStrokeArt.Arc(stroke, pixels, wide)), tone);
                arc.transform.localPosition = at;
                arc.transform.localRotation = Quaternion.Euler(0, 0, TurnOf(toward));
                arc.sortingOrder = 19400;
                _bits.Add(new Bit { Renderer = arc, Velocity = Vector3.zero, Color = tone, Life = 0.16f, LateFade = true });
            }
            // Its pieces go along the outside.
            float reach = Mathf.Min(hazard.Size, 11);
            int count = Mathf.Clamp(Mathf.RoundToInt(hazard.Width * Mathf.Deg2Rad * reach / 2), 5, most);
            for (int i = 0; i < count; i++)
            {
                float u = (i + 0.5f) / count;
                var toward = Quaternion.Euler(0, 0, Mathf.Lerp(-half, half, u) * 0.94f) * along;
                StandShard(at + toward * (reach * (i % 3 == 1 ? 0.7f : 0.88f)), ember, Time.time + 0.14f * (ember ? 1 - u : u), hazard.Id * 7 + i);
            }
            Meet(at, ember);
        }

        float _metAt = -9;
        bool _metEmber;
        Vector3 _metFrom;

        // The two swords at once: only then is the middle bright, and there a short seam stands where the colours meet.
        void Meet(Vector3 at, bool ember)
        {
            if (Time.time - _metAt < 0.15f && _metEmber != ember)
            {
                var middle = (at + _metFrom) / 2 + new Vector3(0, 0.6f, 0);
                AddFlash(middle, 1.5f, Color.white, FlashKind.Impact);
                var seam = Plague(Time.time, 0.34f, 0.12f, _ => Sprites.Centered("fx/twinmeet", GateTwinsArt.MeetSeam), _ => middle);
                if (seam != null) seam.Order = 19503;
            }
            _metAt = Time.time;
            _metEmber = ember;
            _metFrom = at;
        }

        // Low smoke, or cold off the floor, for the next circle's edge to be read over.
        void LowSmoke(Vector3 at, float reach, bool ember)
        {
            for (int i = 0; i < 4; i++)
            {
                int size = i % 2 == 0 ? 11 : 9;
                float angle = i * Mathf.PI / 2 + 0.6f;
                var way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f, 0);
                var color = ember ? new Color(0.3f, 0.24f, 0.26f, 0.6f) : new Color(0.66f, 0.8f, 0.92f, 0.5f);
                var puff = Renderer(_root.transform, "Low smoke", Sprites.Centered($"fx/hazard/puff/{size}", () => HazardArt.Puff(size)), color);
                puff.transform.localPosition = at + way * (reach * 0.4f);
                puff.sortingOrder = ScarOrder + 3;
                _bits.Add(new Bit { Renderer = puff, Velocity = way * 1.4f, Color = color, Life = 0.7f, Drag = 2 });
            }
        }

        // Where a circle of the step came down within a circle: a few short pieces, not another ring.
        void StepPieces(Vector3 at, float reach, bool ember, int seed)
        {
            StandShard(at, ember, Time.time, seed);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI / 2 + 0.7f + seed;
                StandShard(at + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (reach * 0.6f), ember, Time.time + 0.03f, seed + i + 1);
            }
            Chips(at, Vector3.up, TwinRamp(ember), 5, 18, 300);
        }

        // Half a pair of feet where one stood, the other half where it steps out.
        void LeaveHalves(Vector3 left, Vector3 came, bool ember)
        {
            var way = (came - left).normalized;
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                var spot = right ? came : left;
                var print = Plague(Time.time, 1.5f, 0.5f, _ => Sprites.Centered($"fx/halfprint/{ember}/{right}", () => GateTwinsArt.HalfPrint(ember, right)), _ => spot);
                if (print == null) return;
                print.Order = ScarOrder + 4;
                print.Renderer.transform.localRotation = Quaternion.Euler(0, 0, TurnOf(way) - 90);
                print.Renderer.transform.localScale = Vector3.one * 1.3f;
            }
        }

        // Where a half of fire comes up against the ice beside it: sparse red ash down its two straight sides.
        void AshAlong(Vector3 at, Vector3 along, float degrees)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var way = Quaternion.Euler(0, 0, s * degrees / 2) * along;
                for (int i = 0; i < 6; i++)
                {
                    var spot = at + way * (2.2f + 1.7f * i + 0.5f * Mathf.Sin(i * 2.7f));
                    if (Buried(spot)) continue;
                    int kind = i % 3;
                    var ash = Plague(Time.time + 0.02f * i, 1.1f, 0.5f, _ => Sprites.Centered($"fx/twinash/{kind}", () => GateTwinsArt.Ash(kind)), age => spot + new Vector3(0, 0.25f * age, 0));
                    if (ash == null) return;
                    ash.Order = ScarOrder + 4;
                }
            }
        }
    }
}
