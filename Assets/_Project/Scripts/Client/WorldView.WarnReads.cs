using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The order of many warnings on one screen (Art/WarnReadArt.cs), for the lava titan, the void lord and those of
    // WorldView.WarnReads.Feet.cs: which land
    // next, which land together, and what is kept over the effects: the border of the next blow, whoever plays, and
    // over the red of the floor the boss himself. Nothing here changes where or when a blow lands. ----
    sealed partial class WorldView
    {
        // Marks this close in their landing are one blow.
        const float ReadsTogether = 0.12f;
        // Over the pieces of the effects (FxOverOrder and the 512 over it), under safe ground.
        const int ReadsOrder = FxOverOrder + 513, ReadsBodyOrder = FxOverOrder + 515;
        // How many pixels of shared ground may be worked out in one frame: the rest wait for the next.
        const int ReadsBudget = 900000;

        sealed class Read
        {
            public ShapeLayer Top;
            public HazardState State;
            public float Lands;
            public bool Next, Safe, Seen;
            // Who it lands with, as a number that changes when they do; what of it they cover.
            public int With, MaskWith;
            // What it is a length of (ChainOf), 0 of nothing.
            public int Chain;
            public byte[] Mask;
            // The same of where a mark that ran has come to, once it lands (WorldView.AntlionReads.cs).
            public byte[] RunMask;
            public bool RunMasked;
            // A blow's picture leaves out the same pixels its warning did.
            public float GoneAt = -1;
            // How its inside is drawn, and where Depths runs to, for its blow.
            public WarnFill Fill;
            public Vec2 Far;
            // How far on it was when its turn came (FillOf), or less than none before that.
            public float From = -1;
        }

        readonly Dictionary<int, Read> _reads = new Dictionary<int, Read>();
        readonly List<int> _readsGone = new List<int>();
        int _readsLeft;
        // The boss's own body, told by its animation each frame.
        Body _readsBoss;
        float _readsBossAt = -9;

        bool ReadsWarns => _bossInView != null && (_bossInView.Id == TitanId || _bossInView.Id == VoidLordId || IsTrio(_bossInView.Id) || ReadsFeet);

        // Before any warning is drawn: what lands when.
        void ReadWarns()
        {
            _readsLeft = ReadsBudget;
            HazardArt.FineWedges = ReadsWarns;
            foreach (var read in _reads.Values) read.Seen = false;
            if (ReadsWarns)
            {
                float soonest = float.MaxValue;
                bool pits = PitsAside();
                foreach (var view in _client.Hazards())
                {
                    var hazard = view.State;
                    if (hazard.FromMonster || hazard.Warning == AttackWarning.Hidden || IsPool(hazard) || IsForce(hazard)) continue;
                    if (!_reads.TryGetValue(hazard.Id, out var read)) _reads[hazard.Id] = read = new Read();
                    (read.Seen, read.State, read.Safe) = (true, hazard, hazard.Warning == AttackWarning.Safe);
                    read.Chain = ChainOf(hazard);
                    read.Lands = Time.time + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                    if (!read.Safe && hazard.Harmful && !(pits && hazard.Beat == 0)) soonest = Mathf.Min(soonest, read.Lands);
                }
                foreach (var read in _reads.Values)
                {
                    if (!read.Seen) continue;
                    read.Next = read.Safe || read.Lands < soonest + ReadsTogether;
                    int with = 17;
                    foreach (var other in _reads.Values) if (LandsWith(read, other) || Crosses(read, other)) with = with * 31 + other.State.Id + RunsWith(other);
                    if (with != 17) with = with * 31 + RunsWith(read);
                    read.With = with & 0x7FFFF;
                }
            }
            _readsGone.Clear();
            foreach (var pair in _reads)
            {
                if (pair.Value.Seen) continue;
                // Its blow is drawn as it was warned of: kept that long.
                if (pair.Value.GoneAt < 0)
                {
                    pair.Value.GoneAt = Time.time;
                    Free(pair.Value.Top);
                    pair.Value.Top = null;
                }
                if (Time.time - pair.Value.GoneAt > 1) _readsGone.Add(pair.Key);
            }
            foreach (int id in _readsGone) _reads.Remove(id);
            KeepBodiesOver();
            KeepFeetOver();
            ColossusReads();
            KyleReads();
            PlagueReads();
        }

        static bool LandsWith(Read a, Read b) => a != b && b.Seen && a.Safe == b.Safe && a.State.Harmful == b.State.Harmful && (Mathf.Abs(a.Lands - b.Lands) < ReadsTogether || Chained(a, b))
            && (a.State.Position - b.State.Position).Length < a.State.Size + b.State.Size + Mathf.Max(a.State.Width, b.State.Width);

        // A blow that goes over safe ground before that ground is of use.
        static bool Crosses(Read safe, Read other) => safe.Safe && other.Seen && !other.Safe && other.State.Harmful && other.Lands < safe.Lands - ReadsTogether;

        // What of a mark those that land with it cover; null while it is not worked out or there is nothing.
        byte[] ReadMask(Read read, HazardField field)
        {
            if (read.MaskWith == read.With) return read.Mask;
            int others = 0;
            foreach (var other in _reads.Values) if (LandsWith(read, other) || Crosses(read, other)) others++;
            // A charge is not drawn over the rock it runs into: nobody stands there, and it ends with a side of its own.
            bool walled = read.State.Shape == HazardShape.Line && BlowOf(read.State).Attack == "charge";
            int costs = field.Width * field.Height * others;
            if (costs > _readsLeft && _readsLeft < ReadsBudget) return read.Mask;
            _readsLeft -= costs;
            read.MaskWith = read.With;
            read.Mask = null;
            // He takes a bite of the vein at the end of his way to it: only there has the mark a border.
            bool bites = read.State.Shape == HazardShape.Line && BlowOf(read.State).Attack == "eat_vein";
            if (others == 0 && !walled && !bites) return null;
            var mask = new byte[field.Width * field.Height];
            foreach (var other in _reads.Values)
            {
                bool crosses = Crosses(read, other);
                if (!crosses && !LandsWith(read, other)) continue;
                // Of the turning jet the one coming now keeps its own sides whole, and the ones after it give way to it.
                if (!crosses && other.State.Id > read.State.Id && Turns(read)) continue;
                var lies = AsDrawnIn(read, other.State, out var off);
                WarnReadArt.Share(field, FieldOf(lies), off.X * Ppu, off.Y * Ppu, crosses ? WarnReadArt.Crossed : other.State.Id < read.State.Id ? WarnReadArt.Theirs : WarnReadArt.Inside, mask);
                // Ranks side by side are one blow: no border where they only touch.
                if (!crosses && BlowOf(read.State).Attack == "dark_cross")
                    WarnReadArt.Share(field, FieldOf(lies), off.X * Ppu - Mathf.Clamp(off.X * Ppu, -4, 4), off.Y * Ppu - Mathf.Clamp(off.Y * Ppu, -4, 4), WarnReadArt.Inside, mask);
            }
            if (walled) CutAtRock(read.State, field, mask);
            if (bites) BorderAtBite(read.State, field, mask);
            return read.Mask = mask;
        }

        void CutAtRock(HazardState hazard, HazardField field, byte[] mask)
        {
            int w = field.Width, h = field.Height, px = field.Scale;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (field.Depth[i] == 0) continue;
                    float wx = hazard.Position.X + (x + 0.5f - field.OriginX) * px / Ppu, wy = hazard.Position.Y + (field.OriginY - (y + 0.5f)) * px / Ppu;
                    if (InRock(wx, wy)) mask[i] = WarnReadArt.Rock;
                }
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (field.Depth[i] == 0 || mask[i] != WarnReadArt.Own) continue;
                    bool Cut(int j) => mask[j] == WarnReadArt.Rock;
                    if (Cut(i - 1) || Cut(i + 1) || Cut(i - w) || Cut(i + w)) mask[i] = WarnReadArt.Foot;
                }
        }

        // Its picture in place of the shared one; false for any other boss's.
        bool DrawRead(Mark mark, HazardState hazard, float progress)
        {
            if (!_reads.TryGetValue(hazard.Id, out var read) || !read.Seen) return false;
            var layer = mark.Warn;
            int step = Mathf.Clamp(Mathf.FloorToInt(FillOf(read, hazard, progress) * HazardArt.FillSteps), 0, HazardArt.FillSteps);
            bool blink = read.Next && progress > HazardArt.BlinkFrom && (Settings.ReduceMotion || (int)(Time.time * 25) % 2 == 0);
            var mask = ReadMask(read, layer.Field);
            int shown = step | (blink ? 256 : 0) | (read.Next ? 512 : 0) | (mask != null ? 1024 : 0) | read.MaskWith % 0xFFFFF << 11;
            if (shown == layer.Shown) return true;
            layer.Shown = shown;
            if (read.Next && read.Top == null) read.Top = MakeLayer(mark.Root, "Warn over effects", layer.Field, read.Safe ? SafeOrder + 1 : ReadsOrder);
            if (read.Top != null) read.Top.Renderer.enabled = read.Next;
            read.Fill = ReadFill(hazard);
            read.Far = VoidMiddle(hazard) - hazard.Position;
            TrioFill(read);
            var middle = read.Far;
            WarnReadArt.Draw(layer.Field, ReadTone(hazard), read.Fill, step / (float)HazardArt.FillSteps, blink, read.Next, mask, layer.Buffer, read.Next ? read.Top.Buffer : null, middle.X * Ppu, middle.Y * Ppu);
            Upload(layer);
            if (read.Next) Upload(read.Top);
            return true;
        }

        // How much of it is filled. The samurai's step has cut after cut 0.36 seconds apart: each begins to fill only once the one
        // before it has fallen, and is full as it falls itself (the external review). Its border is there from the first.
        float FillOf(Read read, HazardState hazard, float progress)
        {
            if (hazard.Shape != HazardShape.Line || BlowOf(hazard) != (SamuraiId, "shunpo")) return progress;
            if (!read.Next) return 0;
            if (read.From < 0) read.From = progress;
            return read.From >= 1 ? 1 : Mathf.Clamp01((progress - read.From) / (1 - read.From));
        }

        // What hurts is bordered in the same red whatever it is a memory of: only what is inside it is violet.
        WarnTone ReadTone(HazardState hazard)
        {
            var tone = ToneOf(hazard);
            return tone == WarnTone.Echo && hazard.Harmful ? WarnTone.Danger : tone;
        }

        // The point the hole's walls run to: the door that is the way through, else the middle of what is marked.
        Vec2 VoidMiddle(HazardState hazard) => VoidDoorOf(hazard)?.Position ?? hazard.Position;

        // (StillShelter, RaysIn, FingersIn, PairIn, SandBack and FloodIn do not fill from the inside out: approved for these
        // blows alone, see WarnFill.)
        WarnFill ReadFill(HazardState hazard)
        {
            if (hazard.Warning == AttackWarning.Safe) return BlowOf(hazard).Attack == "fire_rain" ? WarnFill.StillShelter : WarnFill.Shelter;
            string attack = BlowOf(hazard).Attack, beat = BeatOf(hazard)?.Id ?? "";
            switch (BlowOf(hazard).Boss)
            {
                case GeneralId: return GeneralFill(hazard, attack, beat);
                case KnightId: return KnightFill(hazard, attack, beat);
                case SamuraiId: return SamuraiFill(hazard, attack, beat);
                case ColossusId: return ColossusFill(hazard, attack, beat);
                case KyleId: return KyleFill(hazard, attack, beat);
                case MarshalId: return PlagueFill(hazard, attack, beat);
            }
            bool line = hazard.Shape == HazardShape.Line, circle = hazard.Shape == HazardShape.Circle, big = hazard.Size > 12;
            switch (attack)
            {
                case "star_fall": return WarnFill.RaysIn;
                case "grasp": return hazard.Shape == HazardShape.Cone ? WarnFill.FingersIn : WarnFill.Plain;
                case "beam": return line && beat != "in" ? WarnFill.Axis : WarnFill.Plain;
                case "gravity_share": return beat == "all" || beat.StartsWith("fold") ? WarnFill.PairIn : WarnFill.Plain;
                case "event_horizon": return WarnFill.Border;
                case "black_holes": return WarnFill.Depths;
                case "event_collapse": return beat.StartsWith("half") ? WarnFill.Slabs : WarnFill.Plain;
                case "rewind": return WarnFill.SandBack;
                case "eruption": return hazard.Shape == HazardShape.Cone ? WarnFill.Vent : WarnFill.Rim;
                case "magma_ring": return WarnFill.Rim;
                case "lava_trail": return WarnFill.Rim;
                case "lava_cross": return line ? WarnFill.Cross : WarnFill.Rim;
                case "fire_wave": return line ? WarnFill.Flow : WarnFill.Rim;
                case "rift": return line ? WarnFill.Crack : !big ? WarnFill.Rim : circle ? WarnFill.Plain : WarnFill.Border;
                case "fire_rain": return line ? WarnFill.Crack : circle && big ? WarnFill.FloodIn : WarnFill.Rim;
                case "slam":
                case "meteor": return line ? WarnFill.Flow : big ? WarnFill.Plain : WarnFill.Rim;
                case "charge": return circle || hazard.Shape == HazardShape.Ring ? WarnFill.Rim : WarnFill.Plain;
            }
            return WarnFill.Plain;
        }

        // The blow of one of these marks in place of the shared one; null for any other's. Where several fall together it is
        // painted once, or the whole screen goes white.
        bool? DrawReadBlow(Blast blast)
        {
            if (!_reads.TryGetValue(blast.Seed, out var read)) return null;
            var field = blast.Layer.Field;
            var mask = _running.ContainsKey(blast.Seed) ? RunMask(read, field) : read.Mask != null && read.Mask.Length == field.Width * field.Height ? read.Mask : null;
            return WarnReadArt.Blow(field, blast.Ramp, read.Fill, blast.Age, blast.Seed, blast.Strength, mask, blast.Layer.Buffer, read.Far.X * Ppu, read.Far.Y * Ppu);
        }

        // ---- Whoever plays, and the boss, kept from under it all ----

        sealed class OverBody
        {
            public SpriteRenderer Copy;
            public SpriteRenderer[] Rim;
            public float Shown;
            public bool Seen;
        }

        readonly Dictionary<Body, OverBody> _overs = new Dictionary<Body, OverBody>();
        readonly List<Body> _oversGone = new List<Body>();

        void KeepBodiesOver()
        {
            foreach (var over in _overs.Values) over.Seen = false;
            if (ReadsWarns)
            {
                bool marked = false;
                foreach (var read in _reads.Values) marked |= read.Seen;
                KeepOver(_self, marked ? 1 : EffectsOver(_self), true);
                foreach (var other in _others.Values) if (other.Kind == BodyKind.Player) KeepOver(other, marked ? 1 : EffectsOver(other), true);
                if (_readsBoss?.Shape != null && Time.time - _readsBossAt < 0.2f) KeepOver(_readsBoss, marked && !BossHides ? 0.78f : 0, false);
            }
            else KeepDemonPeopleOver();
            _oversGone.Clear();
            foreach (var pair in _overs) if (!pair.Value.Seen) _oversGone.Add(pair.Key);
            foreach (var body in _oversGone)
            {
                var over = _overs[body];
                if (over.Copy != null) Object.Destroy(over.Copy.gameObject);
                if (over.Rim != null) foreach (var rim in over.Rim) if (rim != null) Object.Destroy(rim.gameObject);
                _overs.Remove(body);
            }
        }

        // Whether a blow or its fire is about where they stand.
        float EffectsOver(Body body)
        {
            if (body == null) return 0;
            if (UnderFloorHand(body)) return 1;
            foreach (var blast in _blasts)
                if (blast.Age < 0.7f && Vector3.Distance(blast.Layer.Renderer.transform.localPosition, body.Position) < blast.Layer.Field.Width * blast.Layer.Field.Scale / (float)Ppu * 0.75f + 1) return 1;
            foreach (var fx in _bossFx)
                if (fx.Age >= 0 && fx.Context.Size > 20 && Vector3.Distance(fx.At, body.Position) < fx.Context.Size / Ppu + 1.5f) return 1;
            return 0;
        }

        void KeepOver(Body body, float wanted, bool person)
        {
            if (body == null) return;
            if (body.Shape == null || !body.Shape.enabled || body.Shape.sprite == null) wanted = 0;
            _overs.TryGetValue(body, out var over);
            if (over == null)
            {
                if (wanted <= 0) return;
                _overs[body] = over = new OverBody { Copy = Renderer(body.Shape.transform.parent, "Over the effects", null, Color.white) };
                if (person)
                {
                    over.Rim = new SpriteRenderer[4];
                    for (int i = 0; i < 4; i++) over.Rim[i] = Renderer(body.Shape.transform.parent, "Over the effects rim", null, Color.black);
                }
            }
            over.Seen = true;
            over.Shown = Mathf.MoveTowards(over.Shown, wanted, Time.deltaTime * 8);
            bool on = over.Shown > 0.02f && body.Shape.sprite != null;
            Set(over.Copy, person ? ReadsBodyOrder + 1 : DarkOrder + 11, body.Shape.color, Vector3.zero);
            if (over.Rim == null) return;
            for (int i = 0; i < 4; i++) Set(over.Rim[i], ReadsBodyOrder, new Color(0.03f, 0.02f, 0.05f, 1), new Vector3(i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0, 0) / Ppu);

            void Set(SpriteRenderer copy, int order, Color color, Vector3 off)
            {
                copy.enabled = on;
                if (!on) return;
                copy.sprite = body.Shape.sprite;
                copy.flipX = body.Shape.flipX;
                copy.sortingOrder = order;
                copy.color = new Color(color.r, color.g, color.b, color.a * over.Shown);
                copy.transform.localPosition = body.Shape.transform.localPosition + off;
                copy.transform.localScale = body.Shape.transform.localScale;
                copy.transform.localRotation = body.Shape.transform.localRotation;
            }
        }
    }
}
