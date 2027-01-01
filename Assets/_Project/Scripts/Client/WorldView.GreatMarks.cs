using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The warnings of the great bosses (the devourer, the dragon, the hydra) and of the crown wraith, the silk mother and
    // the gate twins, whose floor carries several marks and the light of the last blow at once (Docs/EffectReview,
    // 2026-12-31). Only how they are drawn: the shapes stay
    // the judged ones.
    // - The mark that lands next has its edge drawn again over every effect, with notches that light as its time runs.
    // - The marks after it are fainter until their turn.
    // - Marks that land together are filled once, and the lines where they lie on each other are left out.
    // - What is left of a blow that has landed goes sooner where another mark waits (the hydra's own rule: QuietHydraFx).
    // - A double ring lies under one's own feet, and the small pieces of a blow are thinner there.
    sealed partial class WorldView
    {
        // Over the effects' pieces, under safe ground.
        const int GreatRimOrder = FxOverOrder + 517;
        const int GreatFootOrder = SafeOrder + 2;
        // Ticks apart that still count as landing together.
        const int GreatTogether = 1;
        const float GreatLater = 0.68f, GreatFootFade = 0.35f, GreatFootReach = 1.1f;

        sealed class GreatMark
        {
            public ShapeLayer Rim;
            // For each pixel: 0 as it is, 1 left to another mark that lies there, 2 an edge inside another mark.
            public byte[] Join;
            public int JoinKey;
            // The old demon king's (WorldView.OldDemonKing.Reads.cs): what is inked inside it, and how strongly it stands (DemonStands).
            public byte[] Ink;
            public bool Inked;
            public float Now;
        }

        readonly Dictionary<int, GreatMark> _greatMarks = new Dictionary<int, GreatMark>();
        readonly List<HazardState> _greatLive = new List<HazardState>();
        readonly List<int> _greatGone = new List<int>();
        SpriteRenderer _greatFoot;
        int _greatNext = int.MaxValue;
        float _greatFootShown;

        static bool IsGreat(string boss) => boss == WhaleId || boss == DragonId || boss == HydraId || IsQuieted(boss);

        // Those whose landed blows make way for the marks still to come.
        static bool IsQuieted(string boss) => boss == CrownWraithId || boss == SilkMotherId || boss == ApostleId || boss == DemonKingId || IsGateTwin(boss);

        static GreatStuff StuffOf(string boss) => boss == WhaleId ? GreatStuff.Stars : boss == DragonId ? GreatStuff.Embers
            : boss == CrownWraithId ? GreatStuff.Souls : boss == SilkMotherId ? GreatStuff.Silk : boss == ApostleId ? GreatStuff.Feathers
            : boss == EmberId ? GreatStuff.Embers : boss == FrostId ? GreatStuff.Rime : GreatStuff.Water;

        static bool IsGreatMark(HazardState hazard) =>
            hazard.Harmful && hazard.Warning != AttackWarning.Hidden && hazard.Warning != AttackWarning.Safe && hazard.Shape != HazardShape.Share;

        // Before the marks are drawn: which are the great bosses', and which of them comes first.
        void SortGreatMarks()
        {
            _greatLive.Clear();
            _greatNext = int.MaxValue;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.FromMonster || IsForce(hazard) || IsPool(hazard) || !IsGreatMark(hazard) || !IsGreat(BlowOf(hazard).Boss) || IsDemonNight(hazard)) continue;
                _greatLive.Add(hazard);
                _greatNext = Mathf.Min(_greatNext, hazard.TicksLeft);
            }
            _greatGone.Clear();
            foreach (var pair in _greatMarks) if (!_marks.ContainsKey(pair.Key)) _greatGone.Add(pair.Key);
            foreach (int id in _greatGone)
            {
                Free(_greatMarks[id].Rim);
                _greatMarks.Remove(id);
            }
            GreatFoot();
            ReadyCrownSigns();
        }

        // All of them stand before the first is drawn, so those that come together know of one another from their first frame:
        // the first drawn once showed its whole edge inside the others until the next frame.
        void LayGreatMarks()
        {
            foreach (var hazard in _greatLive)
            {
                if (_marks.ContainsKey(hazard.Id)) continue;
                _marks[hazard.Id] = MakeWarn(hazard);
                HearWarning(new Vector3(hazard.Position.X, hazard.Position.Y, 0));
            }
        }

        void FreeGreatMarks()
        {
            foreach (var mark in _greatMarks.Values) Free(mark.Rim);
            _greatMarks.Clear();
        }

        bool IsGreatLive(int id)
        {
            foreach (var live in _greatLive) if (live.Id == id) return true;
            return false;
        }

        // The mark's strength this frame, and its part in what is laid with it. True when its picture must be written again.
        bool ReadyGreatMark(ShapeLayer layer, HazardState hazard)
        {
            if (!IsGreatLive(hazard.Id)) return false;
            if (!_greatMarks.TryGetValue(hazard.Id, out var great)) _greatMarks[hazard.Id] = great = new GreatMark();
            bool sunk = SceneOf(hazard) is DragonPlace || SceneOf(hazard) is MirrorScene;
            if (!sunk)
            {
                bool next = hazard.TicksLeft <= _greatNext + GreatTogether;
                layer.Renderer.color = new Color(1, 1, 1, DemonStands(hazard, out float stands) ? Mathf.Lerp(GreatLater, 1, stands) : next ? 1 : GreatLater);
            }
            bool turned = TurnDemonMark(great, hazard);
            int key = 17;
            if (!TakesCrater(hazard))
                foreach (var other in _greatLive)
                    if (JoinsWith(hazard, other)) key = key * 31 + other.Id;
            if (key == great.JoinKey) return turned;
            great.JoinKey = key;
            great.Join = key == 17 ? null : JoinOf(layer.Field, hazard);
            return true;
        }

        bool JoinsWith(HazardState hazard, HazardState other) =>
            other.Id != hazard.Id && Mathf.Abs(other.TicksLeft - hazard.TicksLeft) <= GreatTogether && !TakesCrater(other)
            && _marks.TryGetValue(other.Id, out var mark) && mark.Warn != null;

        byte[] JoinOf(HazardField field, HazardState hazard)
        {
            var join = new byte[field.Width * field.Height];
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            foreach (var other in _greatLive)
            {
                if (!JoinsWith(hazard, other)) continue;
                var over = _marks[other.Id].Warn.Field;
                float ratio = field.Scale / (float)over.Scale, there = Sprites.PixelsPerUnit / (float)over.Scale;
                float dx = (hazard.Position.X - other.Position.X) * there + over.OriginX, dy = (other.Position.Y - hazard.Position.Y) * there + over.OriginY;
                // The lower id draws what they share.
                bool draws = other.Id < hazard.Id;
                for (int y = 0; y < field.Height; y++)
                {
                    int oy = Mathf.FloorToInt((y + 0.5f - field.OriginY) * ratio + dy);
                    if (oy < 0 || oy >= over.Height) continue;
                    for (int x = 0; x < field.Width; x++)
                    {
                        int i = y * field.Width + x;
                        if (field.Depth[i] == 0 || join[i] == 1) continue;
                        int ox = Mathf.FloorToInt((x + 0.5f - field.OriginX) * ratio + dx);
                        if (ox < 0 || ox >= over.Width) continue;
                        int depth = over.Depth[oy * over.Width + ox];
                        if (depth <= 2) continue;
                        if (draws) join[i] = 1;
                        else if (field.Depth[i] <= 2) join[i] = 2;
                    }
                }
            }
            return join;
        }

        // After the shared picture is written: the boss's own stuff behind the front of its filling, joins left out, and the
        // rim over the effects while it is the next to land.
        void PaintGreatMark(ShapeLayer layer, HazardState hazard, float progress, bool blink)
        {
            if (PaintLouMark(layer, hazard) || !IsGreatLive(hazard.Id) || !_greatMarks.TryGetValue(hazard.Id, out var great)) return;
            if (PaintDemonMark(layer, hazard, great, progress, blink)) return;
            GreatMarkArt.Trail(layer.Field, HazardArt.Tone(ToneOf(hazard)), progress, BlowOf(hazard).Boss == CrownWraithId ? CrownStuff(hazard) : StuffOf(BlowOf(hazard).Boss), great.Join, layer.Buffer);
            PaintSilk(layer, hazard, progress);
        }

        void ShowGreatRim(Mark mark, HazardState hazard, float progress, bool blink)
        {
            if (!_greatMarks.TryGetValue(hazard.Id, out var great)) return;
            bool next = IsGreatLive(hazard.Id) && hazard.TicksLeft <= _greatNext + GreatTogether && !TakesCrater(hazard) && progress > 0;
            float strength = next ? CrownRimStrength(hazard) : 1;
            bool early = !next && CrownKeepsRim(hazard, out strength);
            if (!next && !early && DemonStands(hazard, out float stands) && stands > 0 && progress > 0) (early, strength) = (true, stands);
            next |= early;
            if (great.Rim != null) great.Rim.Renderer.enabled = next;
            if (!next) return;
            if (great.Rim == null) great.Rim = MakeLayer(mark.Root, "Rim", mark.Warn.Field, GreatRimOrder);
            great.Rim.Renderer.color = new Color(1, 1, 1, strength);
            int lit = early || CrownTellsAtMiddle(hazard) ? 0 : Mathf.Clamp(Mathf.FloorToInt(progress * GreatMarkArt.Notches), 0, GreatMarkArt.Notches);
            int shown = lit | (blink ? 256 : 0) | (great.JoinKey << 9);
            if (great.Rim.Shown == shown) return;
            great.Rim.Shown = shown;
            GreatMarkArt.Rim(great.Rim.Field, HazardArt.Tone(ToneOf(hazard)), IsDemonLine(hazard) ? 0 : lit, blink, great.Join, great.Rim.Buffer);
            GlassRim(great.Rim, hazard, blink);
            Upload(great.Rim);
        }

        // One's own place under a storm of effects: a thin double ring at the feet, only while such a boss attacks.
        void GreatFoot()
        {
            bool on = _self != null && _self.Root != null && _self.Shape.enabled && ActiveBoss is EntityView boss && _bossInView != null && (IsGreat(_bossInView.Id) || IsTrio(_bossInView.Id))
                && (_greatLive.Count > 0 || TrioMarks() || boss.BossState == BossState.Charge);
            _greatFootShown = Mathf.MoveTowards(_greatFootShown, on ? 1 : 0, Time.deltaTime * (on ? 6 : 1.2f));
            if (_greatFoot == null)
            {
                if (_greatFootShown <= 0) return;
                _greatFoot = Renderer(_root.transform, "Own feet", Sprites.Centered("fx/great/foot", GreatMarkArt.Foot), Color.white);
                _greatFoot.sortingOrder = GreatFootOrder;
            }
            _greatFoot.enabled = _greatFootShown > 0 && _self != null && _self.Root != null;
            if (!_greatFoot.enabled) return;
            var at = _self.Position;
            _greatFoot.transform.localPosition = new Vector3(at.x, at.y - _self.Feet + 0.12f, 0);
            _greatFoot.color = new Color(1, 1, 1, 0.8f * _greatFootShown);
        }

        // A landed blow's burning shape keeps its first moment whole, then goes sooner while another mark waits.
        const float QuietFrom = 0.1f, QuietOver = 0.14f, QuietLeft = 0.3f;

        void QuietBlast(Blast blast)
        {
            bool glass = OnGlass;
            if (_greatLive.Count == 0 && !glass || !IsQuieted(_bossInView?.Id)) return;
            blast.Layer.Renderer.color = new Color(1, 1, 1, Mathf.Lerp(1, glass ? GlassLeft : QuietLeft, Mathf.Clamp01((blast.Age - QuietFrom) / (glass ? GlassOver : QuietOver))));
        }

        // How strongly a small piece of a great boss's blow is drawn: thinner over one's own feet.
        float GreatFade(float x, float y, Sprite sprite)
        {
            if (_greatFootShown <= 0 && _readsFootShown <= 0 || _self == null || _self.Root == null || sprite.rect.width > 44 || sprite.rect.height > 44) return 1;
            var at = _self.Position;
            float dx = x - at.x, dy = y - at.y, near = Mathf.Sqrt(dx * dx + dy * dy) / GreatFootReach;
            return near >= 1 ? 1 : Mathf.Lerp(GreatFootFade, 1, near * near);
        }
    }
}
