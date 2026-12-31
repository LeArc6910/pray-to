using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // What helps to read the marks of the gate twins' two finishers: the glass's axis told from the bands it bends
    // (frost_mirror), and the mouth of the cell that spares one told by the same notch as stands at one's feet (door_vow).
    // The pieces are the ink pool's of WorldView.GateTwins.Reads.cs.
    sealed partial class WorldView
    {
        // ---- frost_mirror ----

        // How a landed band goes under the glass: sooner than elsewhere, for the next lies across it.
        const float GlassOver = 0.12f, GlassLeft = 0.12f;
        bool OnGlass => SceneNow is MirrorScene;

        readonly Dictionary<int, int> _glassSeen = new Dictionary<int, int>();

        bool IsGlassMark(HazardState hazard) => hazard.Beat != 0 && !hazard.FromMonster && SceneOf(hazard) is MirrorScene;

        bool IsNextMark(HazardState hazard) => hazard.TicksLeft <= _greatNext + GreatTogether;

        // Its picture is written again as it becomes the next to land, and as one's own feet move along its edge.
        bool GlassMoved(HazardState hazard)
        {
            if (!IsGlassMark(hazard) || _self == null)
            {
                if (_glassSeen.Count > 0 && _greatLive.Count == 0) _glassSeen.Clear();
                return false;
            }
            float x = _self.Position.x, y = _self.Position.y - _self.Feet, dx = x - hazard.Position.X, dy = y - hazard.Position.Y;
            float edge = hazard.Shape == HazardShape.Line ? Mathf.Abs(dx * hazard.Direction.Y - dy * hazard.Direction.X) - hazard.Width / 2
                : Mathf.Sqrt(dx * dx + dy * dy) - (hazard.Shape == HazardShape.Ring ? hazard.Width : hazard.Size);
            int key = Mathf.Abs(edge) < 1.6f ? 1 + ((Mathf.RoundToInt(x * 2) & 1023) | (Mathf.RoundToInt(y * 2) & 1023) << 10) : 0;
            key = key * 2 + (IsNextMark(hazard) ? 1 : 0);
            if (_glassSeen.TryGetValue(hazard.Id, out int seen) && seen == key) return false;
            _glassSeen[hazard.Id] = key;
            if (_greatMarks.TryGetValue(hazard.Id, out var great) && great.Rim != null) great.Rim.Shown = -1;
            return true;
        }

        // One's own ring on the floor, where no edge is drawn.
        const float FootWide = 0.95f, FootHigh = 0.65f;

        bool AtOwnFeet(float x, float y)
        {
            float dx = (x - _self.Position.x) / FootWide, dy = (y - _self.Position.y + _self.Feet - 0.12f) / FootHigh;
            return dx * dx + dy * dy < 1;
        }

        // The rim of the next, over the effects: a band's two sides whole and in its night's colour, the glass's own axis
        // only short marks that face each other.
        void GlassRim(ShapeLayer rim, HazardState hazard, bool blink)
        {
            if (!IsGlassMark(hazard)) return;
            string beat = BeatOf(hazard)?.Id;
            bool axis = IsGlassCrack(beat), whole = hazard.Shape == HazardShape.Line && !axis && beat != "last" && beat != null && !beat.EndsWith("_last");
            bool ember = IsEmber(BlowOf(hazard).Boss);
            Color night = TwinBright(ember), side = blink ? Color.white : axis ? new Color(0.94f, 0.97f, 1) : Color.Lerp(night, Color.white, 0.6f), under = Color.Lerp(TwinColor(ember), Color.black, 0.55f);
            var field = rim.Field;
            int w = field.Width, h = field.Height;
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            float deep = Mathf.Max(3, 0.5f * per), thick = Mathf.Max(0.2f, 1.1f / per);
            for (int y = 0; y < h; y++)
            {
                float wy = hazard.Position.Y + (field.OriginY - y - 0.5f) / per;
                for (int x = 0; x < w; x++)
                {
                    int depth = field.Depth[y * w + x], at = ((h - 1 - y) * w + x) * 4;
                    if (depth == 0) continue;
                    float wx = hazard.Position.X + (x + 0.5f - field.OriginX) / per;
                    if (AtOwnFeet(wx, wy)) rim.Buffer[at + 3] = 0;
                    else if (axis)
                    {
                        float part = Mathf.Repeat(wy, 1.5f);
                        Ink(rim.Buffer, at, side, depth <= deep && part < thick ? 0.95f : 0);
                    }
                    else if (hazard.Shape == HazardShape.Line)
                    {
                        if (depth == 1 && (whole || rim.Buffer[at + 3] > 0)) Ink(rim.Buffer, at, side, 1);
                        else if (depth == 2 && (whole || rim.Buffer[at + 3] > 0)) Ink(rim.Buffer, at, under, 0.85f);
                        else if (depth > 2 && rim.Buffer[at + 3] > 0) Ink(rim.Buffer, at, side, depth <= deep ? 0.9f : 0);
                    }
                }
            }
        }

        static void Ink(byte[] buffer, int at, Color color, float alpha)
        {
            buffer[at] = (byte)(color.r * 255);
            buffer[at + 1] = (byte)(color.g * 255);
            buffer[at + 2] = (byte)(color.b * 255);
            buffer[at + 3] = (byte)(alpha * 255);
        }

        sealed partial class MirrorScene
        {
            // From the point between the two where the next band meets the glass: the light that comes in along it and goes
            // out bent, a flaw at the end of the one arm and its likeness turned round at the same height on the other, and
            // splinters that part from the bend.
            readonly List<(Vector3 At, Vector3 Along, float Wide, float Part, bool Ember)> _bends = new List<(Vector3, Vector3, float, float, bool)>();

            void Bend()
            {
                if (!Runs) return;
                float first = 100;
                foreach (var (_, _, left) in Marks()) first = Mathf.Min(first, left);
                _bends.Clear();
                foreach (var (hazard, beat, left) in Marks())
                {
                    if (hazard.Shape != HazardShape.Line || IsGlassCrack(beat) || left > first + 0.08f) continue;
                    var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
                    if (Mathf.Abs(along.x) < 0.2f) continue;
                    if (along.x < 0) along = -along;
                    var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                    at += along * ((Middle.x - at.x) / along.x);
                    if (Mathf.Abs(at.y - Middle.y) > HallHigh) continue;
                    float progress = 1 - left / Mathf.Max(0.1f, View.BeatOf(hazard)?.Tell ?? 1);
                    _bends.Add((at, along, hazard.Width, progress, IsEmber(View.BlowOf(hazard).Boss)));
                }
                if (_bends.Count == 0) return;
                float near = View._self.Root.localPosition.y;
                _bends.Sort((a, b) => (Mathf.Abs(a.At.y - Middle.y) + 0.1f * Mathf.Abs(a.At.y - near)).CompareTo(Mathf.Abs(b.At.y - Middle.y) + 0.1f * Mathf.Abs(b.At.y - near)));
                for (int k = 0; k < _bends.Count && k < 2; k++) Splinters(k, _bends[k].At, _bends[k].Along, _bends[k].Wide, _bends[k].Part);
                var (bend, way, _, part, night) = _bends[0];
                var bent = new Vector3(way.x, -way.y, 0);
                float t = Settings.ReduceMotion ? 1 : Mathf.Clamp01(part / 0.35f), into = Mathf.Clamp01(t * 2), out_ = Mathf.Clamp01(t * 2 - 1);
                float fade = Mathf.Clamp01((0.92f - part) / 0.1f);
                const float Far = 3.4f, FlawAt = 4.6f;
                Color light = Color.Lerp(TwinBright(night), Color.white, 0.4f), other = Color.Lerp(TwinBright(!night), Color.white, 0.2f);
                View.TwinLine(-40, bend - way * Far, bend - way * (Far * (1 - into)), 2, light, fade);
                View.TwinLine(-41, bend, bend + bent * (Far * out_), 2, other, fade);
                if (into >= 1) View.TwinPiece(-42, Sprites.Centered($"fx/twinglint/{night}", () => GateTwinsArt.Glint(night)), bend, 0, fade, TwinReadOrder + 1);
                View.TwinPiece(-43, Sprites.Centered($"fx/twinflaw/{night}", () => GateTwinsArt.Flaw(night)), bend - way * FlawAt, 0, fade * Mathf.Clamp01(part / 0.05f));
                View.TwinPiece(-44, Sprites.Centered($"fx/twinflaw/{!night}", () => GateTwinsArt.Flaw(!night)), bend + bent * FlawAt, 0, fade * Mathf.Clamp01((part - 0.16f) / 0.05f), scale: new Vector3(-1, 1, 1));
            }

            void Splinters(int which, Vector3 at, Vector3 along, float wide, float progress)
            {
                var side = new Vector3(-along.y, along.x, 0);
                for (int i = 0; i < 6; i++)
                {
                    bool right = i % 2 == 1;
                    int step = i / 2;
                    float far = 1.5f + 1.7f * step, seen = Mathf.Clamp01((progress - 0.08f * step) / 0.12f);
                    var spot = at + along * (right ? far : -far) + side * ((step == 1 ? -0.2f : 0.2f) * wide * (right ? 1 : -1));
                    if (seen <= 0 || View.AtOwnFeet(spot.x, spot.y) || View.Buried(spot)) continue;
                    View.TwinPiece(-60 - which * 6 - i, ShardOf(2 * step + (right ? 1 : 0)), spot, TurnOf(along) + (right ? 0 : 180), 0.6f * seen, DarkOrder + 11, Vector3.one * (0.75f - 0.12f * step));
                }
            }
        }

        // ---- door_vow ----

        sealed partial class VowScene
        {
            byte _spared = Off;
            int _sparedOf = -1;
            float _turnedAt = -100;

            // Six hinges round the disc, one at the mouth of each cell, from the first of it on; and at those that spare one,
            // the notch that stands at one's own feet too. It drops in as one's sign turns.
            void Mouths(HazardState? next, byte spares)
            {
                if (!Runs || !next.HasValue) return;
                var door = next.Value;
                if (spares != _spared || door.Id != _sparedOf) (_spared, _sparedOf, _turnedAt) = (spares, door.Id, Time.time);
                float new_ = Settings.ReduceMotion ? 0 : Mathf.Clamp01(1 - (Time.time - _turnedAt) / 0.25f);
                float beats = Settings.ReduceMotion ? 1 : 0.85f + 0.15f * Mathf.Sin(Time.time * 10);
                var middle = new Vector3(door.Position.X, door.Position.Y, 0);
                var feet = View._self.Position + new Vector3(0, 0.12f - View._self.Feet, 0);
                float apart = Mathf.PI / World.VowShafts, wide = View.BeatOf(door)?.Fan ?? 0, nearest = 1e9f;
                int near = -1;
                for (int i = 0; i < 2 * World.VowShafts; i++)
                {
                    if (spares == Off || i % 2 == 0 != (spares == Ice)) continue;
                    float far = Vector3.Distance(feet, middle + Turned(door, i * apart) * (door.Width + 2));
                    if (far < nearest) (nearest, near) = (far, i);
                }
                for (int i = 0; i < 2 * World.VowShafts; i++)
                {
                    bool fire = i % 2 == 1, on = spares != Off && fire == (spares == Fire);
                    var way = Turned(door, i * apart);
                    float turn = TurnOf(way) - 90;
                    View.TwinPiece(-80 - i, Sprites.Centered($"fx/twinhinge/{fire}/{on}", () => GateTwinsArt.Hinge(fire, on)), middle + way * (door.Width - 0.1f), turn, on ? 1 : 0.85f, DarkOrder + 12);
                    if (on) View.TwinPiece(-90 - i, EntryOf(fire), middle + way * (door.Width + 0.75f + 0.5f * new_), turn, i == near ? beats : 0.6f, DarkOrder + 13, Vector3.one * (1 + 0.6f * new_));
                }
                if (near < 0) return;
                var off = feet - middle;
                bool fires = spares == Fire;
                bool inside = off.magnitude > door.Width && World.VowLight(new Vec2(off.x, off.y), door.Direction, wide) == (fires ? BrandKind.Fire : BrandKind.Cold);
                // Toward the cell; already in it, from below at one's own feet: here.
                var to = inside ? Vector3.down : (middle + Turned(door, near * apart) * (door.Width + 2) - feet).normalized;
                View.TwinPiece(-100, EntryOf(fires), feet + new Vector3(to.x * 1.15f, to.y * 0.85f, 0) * (1 + 0.4f * new_), inside ? 0 : TurnOf(to) - 90, 1, GreatFootOrder + 1, Vector3.one * (0.85f + 0.6f * new_));
            }

            static Vector3 Turned(HazardState door, float by)
            {
                float angle = door.Direction.Angle + by;
                return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            }

            static Sprite EntryOf(bool ember) => Sprites.Centered($"fx/twinentry/{ember}", () => GateTwinsArt.Entry(ember));

            // As the leaves meet, both lights of the seam run to the ring on either of them.
            void Handles(float open)
            {
                float t = (Time.time - StruckAt) / 0.3f;
                if (t >= 1) return;
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1 : 1, y = GateVowArt.LeafHeight / 2f / Sprites.PixelsPerUnit - GateVowArt.RingDown / (float)Sprites.PixelsPerUnit;
                    var ring = Middle + new Vector3(side * (open + GateVowArt.RingIn / (float)Sprites.PixelsPerUnit), y, 0);
                    for (int k = 0; k < 2; k++)
                    {
                        bool ember = k == 1;
                        float up = ember ? -0.16f : 0.16f;
                        View.TwinLine(-110 - 4 * i - k, Middle + new Vector3(side * open, y + up, 0), ring + new Vector3(-side, up, 0), 2, TwinBright(ember), 0.9f * (1 - t), DarkOrder + 13);
                        View.TwinPiece(-112 - 4 * i - k, Sprites.Centered($"fx/twinglint/{ember}", () => GateTwinsArt.Glint(ember)), ring + new Vector3(ember ? 0.72f : -0.72f, ember ? -0.4f : 0.4f, 0), 0, 1 - t * t, DarkOrder + 13);
                    }
                }
            }

            // What burns in the lights as the door shuts is driven out along them, off the mouth.
            void Driven(HazardState door)
            {
                if (Settings.ReduceMotion) return;
                for (int i = 0; i < 2 * World.VowShafts; i++)
                {
                    bool ember = i % 2 == 1;
                    var way = Turned(door, i * Mathf.PI / World.VowShafts);
                    var side = new Vector3(-way.y, way.x, 0);
                    for (int k = 0; k < 2; k++)
                    {
                        var from = Middle + way * (door.Width + 3 + 1.5f * k) + side * (k == 0 ? 0.7f : -0.8f);
                        if (View.Buried(from)) continue;
                        var fx = View.Plague(Time.time + 0.05f * k, 0.55f, 0.3f, _ => Sprites.Centered($"fx/twinscale/{ember}/{k}", () => GateTwinsArt.Scale(ember, k)), age => from + way * (9 * age * (1 - 0.5f * age)));
                        if (fx == null) return;
                        fx.Order = GroundOrder + 6;
                        fx.Turn = _ => TurnOf(way);
                    }
                }
            }
        }
    }
}
