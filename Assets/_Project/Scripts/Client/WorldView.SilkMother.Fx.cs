using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The silk mother's marks and blows drawn of thread, claw and venom (Docs/EffectReview/silk_mother.md): which of
    // SilkBlowArt's pictures a mark is, what stands over it while it fills, where her openings land, and her young's eggs.
    sealed partial class WorldView
    {
        // What one of her marks is made of; null for anyone else's.
        SilkMark? SilkMarkOf(HazardState hazard)
        {
            if (_bossInView?.Id != SilkMotherId || BlowOf(hazard).Boss != SilkMotherId) return null;
            var attack = AttackOf(hazard);
            if (attack == null || IsPool(hazard)) return null;
            var kind = SilkKindOf(hazard, attack);
            if (kind == SilkKind.None) return null;
            float way = hazard.Direction.Angle * Mathf.Rad2Deg;
            if ((kind == SilkKind.Splash || kind == SilkKind.Slime) && ActiveBoss is EntityView her)
            {
                // Venom goes on the way it was spat.
                float dx = hazard.Position.X - her.Position.X, dy = hazard.Position.Y - her.Position.Y;
                if (dx * dx + dy * dy > 2) way = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            }
            // The last of a row, or one that falls alone.
            bool last = true;
            if (kind == SilkKind.Claw)
                foreach (var other in _client.Hazards())
                    if (other.State.Id != hazard.Id && other.State.Cause == hazard.Cause && other.State.Beat == hazard.Beat && other.State.TicksLeft > hazard.TicksLeft + 2) last = false;
            return new SilkMark(kind, hazard.Size, hazard.Width, way, hazard.Id & 0xFFFF, last, (hazard.Id & 1) == 0 ? 1 : -1, attack.Id == "eight_legs" && kind == SilkKind.Bundle);
        }

        static SilkKind SilkKindOf(HazardState hazard, BossAttack attack)
        {
            string id = hazard.Beat == 0 ? "" : attack.BeatAt(hazard.Beat)?.Id ?? "";
            bool Named(string name) => id.StartsWith(name, System.StringComparison.Ordinal);
            bool band = hazard.Shape == HazardShape.Line, cone = hazard.Shape == HazardShape.Cone;
            if (cone) return Named("tear") ? SilkKind.Tear : Named("wave") || Named("flood") ? SilkKind.Net : Named("arc") ? SilkKind.Rake : SilkKind.Fangs;
            if (band)
                return Named("leg") || attack.Shape == AttackShape.Cross ? SilkKind.Leg : Named("glide") || Named("swing") ? SilkKind.Path : Named("cell") ? SilkKind.Cell
                    : Named("weave") || Named("lace") ? SilkKind.Lace : Named("taut") || Named("strum") ? SilkKind.Hung : Named("hunt") ? SilkKind.Hunt : SilkKind.Bundle;
            if (Named("quake")) return SilkKind.Quake;
            // What stays there after it is what it looks like: every circle of these two attacks leaves its pool (World.LeavePool).
            if (attack.Pool == PoolKind.Venom) return SilkKind.Slime;
            if (attack.Pool == PoolKind.Web) return SilkKind.Web;
            if (Named("near") || Named("reel") || Named("swell") || Named("seep") || Named("dew")) return SilkKind.Splash;
            if (Named("crash") || Named("under") || Named("fall") || Named("thud") || id == "" && (attack.Shape == AttackShape.Leap || attack.Shape == AttackShape.Burrow)) return SilkKind.Fall;
            if (Named("pin") || Named("mend") || Named("stake") || id == "") return SilkKind.Claw;
            return SilkKind.Web;
        }

        // Under the front of a warning's filling, never over it (PaintGreatMark).
        void PaintSilk(ShapeLayer layer, HazardState hazard, float progress)
        {
            if (SilkMarkOf(hazard) is SilkMark mark) SilkBlowArt.Warn(layer.Field, mark, progress, layer.Buffer);
        }

        // ---- What stands over a mark while it fills ----

        readonly List<HazardState> _silkBands = new List<HazardState>();
        int _silkBandsAt = -1;

        void SilkWarns(HazardState hazard, float progress)
        {
            if (!(SilkMarkOf(hazard) is SilkMark mark)) return;
            var c = new BossContext { Ramp = FxRamp.Mist, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Width = hazard.Width * Ppu, Progress = progress, Seed = hazard.Id & 0xFFFF };
            var at = At3(hazard.Position);
            void Cue(SilkCue cue)
            {
                c.Count = (int)cue;
                _bossDraws.Add((BossFx.SilkCue, c, at));
            }
            switch (mark.Kind)
            {
                case SilkKind.Bundle:
                case SilkKind.Lace:
                case SilkKind.Hung:
                    Cue(SilkCue.Knots);
                    Crossings(hazard, progress);
                    break;
                case SilkKind.Path when BeatOf(hazard)?.Id.StartsWith("swing", System.StringComparison.Ordinal) == true:
                    Cue(SilkCue.Swing);
                    break;
                case SilkKind.Fall when SceneOf(hazard) is SilkCave:
                    Cue(SilkCue.Hang);
                    break;
                case SilkKind.Fall when BeatOf(hazard)?.Id == "crash":
                    Cue(SilkCue.Shade);
                    break;
            }
        }

        // Where two threads lie across each other a knot trembles, and tightens with them.
        void Crossings(HazardState hazard, float progress)
        {
            if (_silkBandsAt != Time.frameCount)
            {
                _silkBandsAt = Time.frameCount;
                _silkBands.Clear();
            }
            foreach (var other in _silkBands)
                if (other.Cause == hazard.Cause && Crossing(hazard, other) is Vec2 at && !UnderSelf(at))
                    _bossDraws.Add((BossFx.SilkCue, new BossContext { Count = (int)SilkCue.Knot, Progress = progress, Seed = hazard.Id & 0xFFFF, Ramp = FxRamp.Mist }, At3(at)));
            _silkBands.Add(hazard);
        }

        // Never over one's own feet: what stands there is what has to be seen.
        bool UnderSelf(Vec2 at) => ((Vector2)_self.Position - new Vector2(at.X, at.Y)).sqrMagnitude < 0.8f;

        static Vec2? Crossing(HazardState a, HazardState b)
        {
            float cross = a.Direction.X * b.Direction.Y - a.Direction.Y * b.Direction.X;
            if (Mathf.Abs(cross) < 0.15f) return null;
            float dx = b.Position.X - a.Position.X, dy = b.Position.Y - a.Position.Y;
            float along = (dx * b.Direction.Y - dy * b.Direction.X) / cross, there = (dx * a.Direction.Y - dy * a.Direction.X) / cross;
            return along < 1 || there < 1 || along > a.Size - 1 || there > b.Size - 1 ? (Vec2?)null : a.Position + a.Direction * along;
        }

        void Shed(SilkShed shed, Vector3 at, float dir = 0, float size = 0, float width = 0, FxRamp ramp = FxRamp.Mist, float age = 0) =>
            AddBossFx(BossFx.SilkShed, at, new BossContext { Count = (int)shed, Dir = dir, Size = size, Width = width, Ramp = ramp }, age);

        // A band lands: its knots give, and those it shares with one that landed with it.
        readonly List<(HazardState Band, float At)> _silkLaid = new List<(HazardState, float)>();

        void KnotsGive(HazardState hazard)
        {
            for (int i = _silkLaid.Count - 1; i >= 0; i--)
            {
                if (Time.time - _silkLaid[i].At > 0.12f) _silkLaid.RemoveAt(i);
                else if (Crossing(hazard, _silkLaid[i].Band) is Vec2 at) Shed(SilkShed.Knot, At3(at));
            }
            _silkLaid.Add((hazard, Time.time));
        }

        // The light runs on through what they share into the next cell to be shaken.
        void CellRings(HazardState hazard)
        {
            var end = hazard.Position + hazard.Direction * hazard.Size;
            Shed(SilkShed.Run, At3(hazard.Position), hazard.Direction.Angle * Mathf.Rad2Deg, hazard.Size * Ppu);
            HazardState next = default;
            int soonest = int.MaxValue;
            foreach (var view in _client.Hazards())
            {
                var other = view.State;
                if (other.Id == hazard.Id || other.Cause != hazard.Cause || other.TicksLeft < 2 || other.TicksLeft >= soonest || BeatOf(other)?.Id.StartsWith("cell", System.StringComparison.Ordinal) != true) continue;
                (next, soonest) = (other, other.TicksLeft);
            }
            if (soonest == int.MaxValue) return;
            var near = next.Position;
            var far = next.Position + next.Direction * next.Size;
            var to = Vec2.Distance(end, near) <= Vec2.Distance(end, far) ? near : far;
            var gap = to - end;
            if (gap.LengthSquared > 0.05f) Shed(SilkShed.Run, At3(end), gap.Angle * Mathf.Rad2Deg, Mathf.Min(14, gap.Length) * Ppu, age: -0.1f);
        }

        // ---- Her openings (no beat of their own), each landed as its mark's kind ----

        bool SilkOpened(HazardState hazard, BossAttack attack, Vector3 at, Vector3 along)
        {
            if (attack.Shape != AttackShape.Cone && attack.Shape != AttackShape.Circle) return false;
            var kind = SilkKindOf(hazard, attack);
            bool web = kind == SilkKind.Web, venom = kind == SilkKind.Slime || kind == SilkKind.Splash;
            BlastLanded(hazard, venom ? FxRamp.Leaf : FxRamp.Mist, sparks: false, chunks: !venom && !web, light: false, wave: false);
            if (attack.Shape == AttackShape.Cone)
            {
                var bite = at + along * hazard.Size * 0.62f;
                Shed(SilkShed.Drip, bite, hazard.Direction.Angle * Mathf.Rad2Deg, hazard.Size * Ppu * 0.3f, ramp: FxRamp.Heal);
                Jolted(0.07f, 0.22f);
                Hear(Sound.Thump, bite, 0.8f);
                Hear(Sound.Squelch, bite, 0.7f);
                return true;
            }
            Jolted(web || venom ? 0 : 0.06f, web || venom ? 0.08f : 0.2f);
            if (web || venom) Hear(Sound.Squelch, at, 0.9f);
            else Hear(Sound.Thump, at, 0.8f);
            return true;
        }

        // Venom come down: drops thrown on the way it was going, fewer the farther out (what lies on the floor is SilkBlowArt's).
        void Wet(HazardState hazard)
        {
            if (!Feel.Bits || !(SilkMarkOf(hazard) is SilkMark mark)) return;
            var at = At3(hazard.Position);
            for (int i = 0; i < 12; i++)
            {
                var way = Quaternion.Euler(0, 0, mark.Way + UnityEngine.Random.Range(-1f, 1f) * UnityEngine.Random.Range(0f, 150f)) * Vector3.right;
                int wide = 1 + i % 3;
                var drop = Renderer(_root.transform, "Spatter", Shapes.Square, i % 4 == 0 ? VenomBright : VenomColor);
                drop.transform.localPosition = at + way * (hazard.Size * 0.15f);
                drop.transform.localScale = new Vector3(wide + 1, wide, 1) / Sprites.PixelsPerUnit;
                drop.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                drop.sortingOrder = 19000;
                _bits.Add(new Bit { Renderer = drop, Velocity = way * UnityEngine.Random.Range(1.5f, 2.6f) * hazard.Size, Color = VenomColor, Life = 0.36f, Drag = 5 });
            }
        }

        // Her weight, as Impact, without its discs of light: the middle has to be clear at once.
        void Dropped(Vector3 at, float weight)
        {
            Jolted(0.1f + 0.06f * weight, 0.25f + 0.25f * weight);
            Chips(at, Vector3.up, FxRamp.Dust, 8, 20 + 8 * weight, 360);
            Hear(Sound.Boom, at, 0.6f + 0.3f * weight);
            Hear(Sound.Thump, at, 1);
        }

        void Jolted(float stop, float shake)
        {
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
            if (Settings.ScreenShake) _shake = Mathf.Max(_shake, shake);
        }

        // ---- What lies on the floor after them ----

        bool SilkPools => _bossInView?.Id == SilkMotherId;

        // Old webs and old venom go dim while a mark waits, so the next edge is read first; never so far as to be missed.
        float PoolQuiet => _greatLive.Count > 0 ? 0.6f : 0.85f;

        static Sprite SilkWebSprite(int diameter, int kind) => Sprites.Centered($"fx/silk/web/{diameter}/{kind}", () => SilkBlowArt.PoolWeb(diameter, kind));
        static Sprite SilkVenomSprite(int diameter, int kind, int frame) => Sprites.Centered($"fx/silk/venom/{diameter}/{kind}/{frame}", () => SilkBlowArt.PoolVenom(diameter, kind, frame));
        static Sprite SilkReachSprite(int diameter) => Sprites.Centered($"fx/silk/reach/{diameter}", () => SilkBlowArt.PoolReach(diameter));
        // In the air they are ringed with dark, so they are told from the webs already lying there.
        static Sprite SilkGobSprite(bool web) => Sprites.Centered(web ? "shot/silk/dark" : "shot/venom/dark", () => SilkBlowArt.Ringed(EffectArt.Glob(web ? 9 : 7, web)));

        // ---- Her young ----

        readonly Dictionary<int, float> _silkYoung = new Dictionary<int, float>();
        float _silkLaidAt = -10;
        const float SilkYoungGlows = 0.8f;

        // Every frame she is seen: the eggs under her and on the floor before she calls, and each shell left where one of
        // them has come out.
        void SilkYoung(Body body, EntityView view)
        {
            var attack = view.BossAttack;
            var feet = body.Position + new Vector3(0, -body.Feet, 0);
            if (view.BossState == BossState.Telegraph && attack != null && attack.Shape == AttackShape.Summon)
            {
                float progress = Mathf.Clamp01((Time.time - body.BossSince) / Mathf.Max(0.1f, attack.Telegraph));
                _silkLaidAt = Time.time;
                _bossDraws.Add((BossFx.SilkCue, new BossContext { Count = (int)SilkCue.Brood, Inner = attack.ForPhase(view.Phase).Count, Size = attack.Spread * Ppu, Width = body.Diameter * Ppu, Progress = progress, Ramp = FxRamp.Mist, Seed = 7 }, new Vector3(view.Position.X, view.Position.Y, 0)));
            }
            bool hatching = Time.time - _silkLaidAt < 0.6f;
            foreach (var pair in _others)
            {
                if (pair.Value.Kind != BodyKind.Monster || pair.Value.Id != "silk_spiderling") continue;
                if (!_silkYoung.TryGetValue(pair.Key, out float born))
                {
                    _silkYoung[pair.Key] = born = hatching ? Time.time : -10;
                    if (hatching) Shed(SilkShed.Shell, pair.Value.Position + new Vector3(0, -pair.Value.Feet, 0), Mathf.Atan2(pair.Value.Position.y - feet.y, pair.Value.Position.x - feet.x) * Mathf.Rad2Deg, 14);
                }
                float age = Time.time - born;
                if (age < SilkYoungGlows) _bossDraws.Add((BossFx.SilkCue, new BossContext { Count = (int)SilkCue.Back, Progress = age / SilkYoungGlows, Ramp = FxRamp.Heal, Seed = pair.Key & 0xFF }, pair.Value.Position));
            }
            if (_silkYoung.Count > 60)
                foreach (int gone in _silkYoung.Keys.Where(id => !_others.ContainsKey(id)).ToList()) _silkYoung.Remove(gone);
        }

        // An egg or a cocoon of hers gone: silk and shell torn off it, no dust off stone.
        bool SacTears(Vector3 at)
        {
            if (_bossInView?.Id != SilkMotherId) return false;
            Shed(SilkShed.Sac, at, 0, 30);
            return true;
        }
    }
}
