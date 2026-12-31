using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The marks of bosses that fill them their own way (BossWarnArt): what grain each has, and which of those that lie
    // over each other colours the ground they share. The one that lands first does, so no ground is coloured twice; what
    // lands later there shows again once it has.
    sealed partial class WorldView
    {
        // Marks that land this close together (in ticks) are one shape: their shared ground has no line through it.
        const int OneBlowTicks = 2, NextTicks = 8;

        readonly List<(HazardState State, HazardField Field)> _bossWarns = new List<(HazardState, HazardField)>();
        readonly Dictionary<int, (int Key, byte[] Cover)> _warnCovers = new Dictionary<int, (int, byte[])>();

        // Over all the pieces of the effects, under safe ground's own marks.
        const int RimOrder = SafeOrder - 1;
        const float RimSeconds = 0.55f;
        static readonly Rgba RimColor = new Rgba(244, 236, 216);

        // Where such a boss's blows landed last and until when their dust hangs.
        readonly List<(HazardField Field, Vector2 At, float Until)> _rimBlows = new List<(HazardField, Vector2, float)>();

        // Null: this one is drawn as everyone's are.
        WarnGrain? GrainOf(HazardState hazard)
        {
            if (hazard.Warning == AttackWarning.Safe || hazard.Warning == AttackWarning.Hidden || hazard.FromMonster || IsPool(hazard)) return null;
            var (boss, attack) = BlowOf(hazard);
            return boss switch
            {
                WardenId => WardenGrain(hazard, attack),
                CrystalQueenId => QueenGrain(hazard, attack),
                _ => null,
            };
        }

        // Once a frame, before any of them is drawn.
        void GatherBossWarns()
        {
            _bossWarns.Clear();
            foreach (var view in _client.Hazards())
                if (_marks.TryGetValue(view.State.Id, out var mark) && mark.Warn?.Field != null && GrainOf(view.State) != null) _bossWarns.Add((view.State, mark.Warn.Field));
            _rimBlows.RemoveAll(blow => blow.Until < Time.time);
            if (_bossWarns.Count == 0 && _warnCovers.Count > 0) _warnCovers.Clear();
        }

        static bool Inside(HazardField field, Vector2 off)
        {
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            int x = Mathf.FloorToInt(off.x * per + field.OriginX), y = Mathf.FloorToInt(field.OriginY - off.y * per);
            return x >= 0 && y >= 0 && x < field.Width && y < field.Height && field.Depth[y * field.Width + x] > 0;
        }

        // A player on such a mark, or in the dust of one that has just landed, keeps a thin pale outline over all of it.
        void ShowRim(Body body, float deltaTime, bool dead)
        {
            bool boss = body.Kind == BodyKind.Boss;
            if (body.Edge == null || !boss && body.Kind != BodyKind.Player) return;
            bool shows = boss && !dead && body.Shape.enabled && Time.time < body.RimUntil;
            if (!boss && !dead && body.Shape.enabled)
            {
                var at = (Vector2)body.Position;
                foreach (var (state, field) in _bossWarns) shows |= Inside(field, at - new Vector2(state.Position.X, state.Position.Y));
                foreach (var blow in _rimBlows) shows |= Inside(blow.Field, at - blow.At);
            }
            body.RimShown = Mathf.MoveTowards(body.RimShown, shows ? 1 : 0, deltaTime * (shows ? 12 : 5));
            if (body.RimShown <= 0)
            {
                if (body.Rim != null) body.Rim.enabled = false;
                return;
            }
            if (body.Rim == null) body.Rim = Renderer(body.Root, "Rim", null, Color.white);
            body.Rim.enabled = true;
            body.Rim.sprite = body.Edge();
            body.Rim.flipX = body.Shape.flipX;
            body.Rim.transform.localPosition = body.Shape.transform.localPosition;
            body.Rim.transform.localScale = body.Shape.transform.localScale;
            // Yours plain, the others' fainter; a boss's in the colour of what it does.
            body.Rim.color = boss ? new Color(body.RimTint.r, body.RimTint.g, body.RimTint.b, 0.8f * body.RimShown)
                : new Color(1, 1, 1, (body.EntityId == 0 ? 0.85f : 0.45f) * body.RimShown * body.Shape.color.a);
            body.Rim.sortingOrder = RimOrder;
        }

        // How such a boss's blow is lit where it lands; also remembers it for the outlines.
        BlastLook BlastLookOf(HazardState hazard)
        {
            if (BlowOf(hazard).Boss == CrownWraithId) return BlastLook.Drains;
            if (!(GrainOf(hazard) is WarnGrain grain)) return BlastLook.Full;
            _rimBlows.Add((FieldOf(hazard), new Vector2(hazard.Position.X, hazard.Position.Y), Time.time + RimSeconds));
            return grain == WarnGrain.Ripple ? BlastLook.Ripple : grain == WarnGrain.Tiles ? BlastLook.Tiles : BlastLook.Rim;
        }

        // The mark drawn its boss's way when it has one. True when it was (drawn anew or still right as it is).
        bool DrawBossWarn(ShapeLayer layer, HazardState hazard, float progress, int step, bool blink)
        {
            if (!(GrainOf(hazard) is WarnGrain grain)) return false;
            int first = hazard.TicksLeft, over = 17;
            foreach (var (state, _) in _bossWarns)
            {
                first = Mathf.Min(first, state.TicksLeft);
                if (state.Id != hazard.Id && Covers(state, hazard) != 0) over = over * 31 + state.Id * 4 + Covers(state, hazard);
            }
            bool next = hazard.TicksLeft <= first + NextTicks;
            int shown = (step | (blink ? 256 : 0) | (next ? 512 : 0) | over << 11) & int.MaxValue;
            if (shown == layer.Shown) return true;
            layer.Shown = shown;
            BossWarnArt.Warn(layer.Field, ToneOf(hazard), grain, step / (float)HazardArt.FillSteps, blink, next, CoverOf(layer.Field, hazard, over), hazard.Position.X, hazard.Position.Y, layer.Buffer, true, IsQueens(hazard), WayOf(hazard));
            Upload(layer);
            return true;
        }

        // How one mark lies over another: 1 it lands first, 2 with it (its ground is the older one's), 3 with it (its edge
        // only), 0 it lands after.
        static int Covers(HazardState one, HazardState other)
        {
            int apart = one.TicksLeft - other.TicksLeft;
            if (Mathf.Abs(apart) <= OneBlowTicks) return one.Id < other.Id ? 2 : 3;
            return apart < 0 ? 1 : 0;
        }

        byte[] CoverOf(HazardField field, HazardState hazard, int key)
        {
            if (_warnCovers.TryGetValue(hazard.Id, out var kept) && kept.Key == key) return kept.Cover;
            byte[] cover = null;
            float per = Sprites.PixelsPerUnit / (float)field.Scale;
            foreach (var (state, other) in _bossWarns)
            {
                if (state.Id == hazard.Id) continue;
                int how = Covers(state, hazard);
                if (how == 0) continue;
                float to = Sprites.PixelsPerUnit / (float)other.Scale, step = to / per;
                float left = (hazard.Position.X - state.Position.X) * to + other.OriginX - field.OriginX * step, top = other.OriginY - (hazard.Position.Y - state.Position.Y) * to - field.OriginY * step;
                if (left + field.Width * step < 0 || left > other.Width || top + field.Height * step < 0 || top > other.Height) continue;
                for (int y = 0; y < field.Height; y++)
                {
                    int oy = (int)(top + (y + 0.5f) * step);
                    if (oy < 0 || oy >= other.Height) continue;
                    for (int x = 0; x < field.Width; x++)
                    {
                        int ox = (int)(left + (x + 0.5f) * step), i = y * field.Width + x;
                        if (ox < 0 || ox >= other.Width || field.Depth[i] == 0) continue;
                        int depth = other.Depth[oy * other.Width + ox];
                        if (depth <= (how == 1 ? 0 : 2)) continue;
                        cover ??= new byte[field.Width * field.Height];
                        // The edge of what lands later stays to be seen, thinly; the ground itself is the sooner one's.
                        if (field.Depth[i] <= 2) cover[i] = (byte)(how == 1 ? cover[i] == 2 ? 2 : 3 : 2);
                        else if (how != 3) cover[i] = 1;
                    }
                }
            }
            _warnCovers[hazard.Id] = (key, cover);
            return cover;
        }

        // Which way a mark fills: from its middle, its tip or its start, but for the few blows the owner has approved another
        // way for (WarnWay). Nothing is added here without their yes.
        WarnWay WayOf(HazardState hazard)
        {
            if (hazard.Beat == 0 || !(BeatOf(hazard) is BossBeat beat)) return WarnWay.Out;
            var (boss, attack) = BlowOf(hazard);
            if (boss == WardenId)
                return attack == "rockfall" && WardenBeat(beat, "stub") || attack == "meteor" && WardenBeat(beat, "stomp") ? WarnWay.In : attack == "sweep" ? WarnWay.Round : WarnWay.Out;
            if (boss != CrystalQueenId) return WarnWay.Out;
            string id = CrystalQueenArt.Plain(beat.Id);
            return CrystalQueenArt.LeapsOn(id) ? WarnWay.In : id == "fang" ? WarnWay.Shut : attack == "crystal_cross" ? WarnWay.Meet : WarnWay.Out;
        }

        // How the warden's marks fill: each attack its own way, so that two alike are told apart by the floor alone.
        // The queen's: silk where she lands and strings her web, facets where light grows, teeth, notes, beads of venom.
        WarnGrain QueenGrain(HazardState hazard, string attack)
        {
            string id = hazard.Beat == 0 || !(BeatOf(hazard) is BossBeat beat) ? "" : CrystalQueenArt.Plain(beat.Id);
            switch (id)
            {
                case "land": case "drop": return WarnGrain.Web;
                case "plant": case "within": case "bloom": case "flare": case "gleam": case "glint": return WarnGrain.Facet;
                case "fang": return WarnGrain.Teeth;
                case "beyond": case "ripe": case "full": case "lone": return WarnGrain.Whole;
                case "tone": case "chord": return WarnGrain.Echo;
            }
            if (hazard.Shape == HazardShape.Cone && attack != "venom_share") return WarnGrain.Teeth;
            return attack switch
            {
                "web_quake" => WarnGrain.Web,
                "crystal_cross" => WarnGrain.Cross,
                "resonance" => WarnGrain.Echo,
                "venom_share" => WarnGrain.Bead,
                "prison" => WarnGrain.Web,
                _ => WarnGrain.Facet,
            };
        }

        bool IsQueens(HazardState hazard) => BlowOf(hazard).Boss == CrystalQueenId;

        WarnGrain WardenGrain(HazardState hazard, string attack)
        {
            if (hazard.Beat == 0 || !(BeatOf(hazard) is BossBeat beat)) return attack == "charge" ? WarnGrain.Rubble : WarnGrain.Split;
            if (WardenBeat(beat, "stub")) return WarnGrain.Drop;
            if (WardenBeat(beat, "crack")) return WarnGrain.Beam;
            if (WardenBeat(beat, "rise", "key")) return WarnGrain.Burst;
            if (WardenBeat(beat, "shatter")) return WarnGrain.Whole;
            if (WardenBeat(beat, "roll", "butt", "drag")) return WarnGrain.Rubble;
            if (hazard.Shape == HazardShape.Cone) return WarnGrain.Wind;
            if (!WardenBeat(beat, "stomp")) return WarnGrain.Split;
            return attack == "shockwave" ? WarnGrain.Ripple : attack == "quake" ? WarnGrain.Tiles : attack == "meteor" ? WarnGrain.Drop : WarnGrain.Burst;
        }
    }
}
