using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the hero Kyle's warnings are drawn as and what is laid over the floor beside them (Art/WarnReadArt.Kyle.cs; the
    // external review, Docs/EffectReview/hero_kyle.md). Nothing here changes where or when a blow lands, nor the way its front
    // grows. ----
    sealed partial class WorldView
    {
        WarnFill KyleFill(HazardState hazard, string attack, string beat)
        {
            bool band = hazard.Shape == HazardShape.Line;
            var form = FieldFormOf(hazard);
            bool disc = form == HazardForm.Circle;
            return attack switch
            {
                "noto_answer" when band => WarnReadArt.KyleRoad,
                "read" when disc => WarnReadArt.KyleAim,
                "echo_general" => band ? WarnReadArt.KyleArrows : WarnReadArt.KyleFeather,
                "echo_samurai" => WarnReadArt.KylePetals,
                "echo_knight" => band ? WarnReadArt.KyleRays : disc || form == HazardForm.Cone ? WarnReadArt.KyleIron : WarnReadArt.KyleSlabs,
                "echo_titan" when band => WarnReadArt.KyleMelt,
                "echo_void" => band ? WarnReadArt.KyleSand : WarnReadArt.KyleStar,
                "flash" when !disc => WarnReadArt.KyleFlash,
                "last_day" => band ? WarnReadArt.KyleEight : form == HazardForm.Cone ? WarnReadArt.KyleJaw : WarnReadArt.KyleSlabs,
                "shade_thrust" when beat == "last" => WarnReadArt.KyleQuill,
                "shade_thrust" when beat == "shade" || beat == "cross" => WarnReadArt.KyleTwin,
                _ => WarnFill.Kyle,
            };
        }

        // ---- What ties one blow to the next ----

        // A thread of light from one place to another: whole at once and thinning, or a spark that runs along it.
        sealed class KyleLink
        {
            public Vector3 From, To;
            public float Born, Life, Pixels;
            public Color Color;
            public bool Runs;
        }

        sealed class KylePhantom
        {
            public float Since, Seen, Struck = -9, Due = -9, Aim, Bow, Shown, Wound, Left = -1;
            public Vector3 Off;
            public int From;
        }

        readonly List<SpriteRenderer> _kylePieces = new List<SpriteRenderer>();
        readonly List<KyleLink> _kyleLinks = new List<KyleLink>();
        readonly List<(HazardState State, string Attack, string Beat, float When)> _kyleLands = new List<(HazardState State, string Attack, string Beat, float When)>();
        readonly List<(HazardState State, string Attack, string Beat, float Lands, float Progress)> _kyleComing = new List<(HazardState State, string Attack, string Beat, float Lands, float Progress)>();
        readonly Dictionary<string, KylePhantom> _kylePhantoms = new Dictionary<string, KylePhantom>();
        int _kylePiece;
        const float KylePx = 1f / Sprites.PixelsPerUnit, KyleRemembers = 2.6f;
        const int KyleFloorLight = FxOverOrder - 2;

        static readonly Color KyleSilver = new Color(0.86f, 0.92f, 1), KyleGold = new Color(1, 0.84f, 0.4f), KyleDayRed = new Color(1, 0.3f, 0.2f);

        SpriteRenderer KylePiece(Sprite sprite, Vector3 at, int order, Color color, Vector2 scale, float turn = 0, bool flip = false)
        {
            if (_kylePiece == _kylePieces.Count) _kylePieces.Add(Renderer(_root.transform, "Kyle reads", null, Color.white));
            var piece = _kylePieces[_kylePiece++];
            piece.enabled = true;
            piece.sprite = sprite;
            piece.color = color;
            piece.flipX = flip;
            piece.sortingOrder = order;
            piece.transform.localPosition = at;
            piece.transform.localScale = new Vector3(scale.x, scale.y, 1);
            piece.transform.localRotation = Quaternion.Euler(0, 0, turn);
            return piece;
        }

        // A sliver of light, thin where it begins (or at both its ends).
        void KyleSliver(Vector3 from, Vector3 to, float pixels, Color color, int order, bool both = false)
        {
            var along = to - from;
            float length = along.magnitude;
            if (length < 0.05f || color.a <= 0.01f) return;
            KylePiece(Sprites.Centered($"fx/kylereads/sliver{both}", () => HeroKyleArt.Sliver(both)), (from + to) / 2, order, color, new Vector2(length * Ppu / 64, pixels / 5), Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
        }

        void KyleSparkAt(Vector3 at, int step, Color color, int order, float scale = 1) =>
            KylePiece(Sprites.Centered($"fx/kylereads/spark{step}", () => HeroKyleArt.Spark(step)), Snapped(at, KylePx), order, color, Vector2.one * scale);

        void KyleTie(Vector3 from, Vector3 to, Color color, float life, float pixels, bool runs = false, float after = 0) =>
            _kyleLinks.Add(new KyleLink { From = from, To = to, Born = Time.time + after, Life = life, Pixels = pixels, Color = color, Runs = runs });

        static Vector3 Turned(Vector3 way, float degrees) => Quaternion.Euler(0, 0, degrees) * way;

        // Where a mark begins as he means it, and the end of it nearest to somewhere.
        static Vector3 KyleStartOf(HazardState s) => At3(s.Position) + (s.Shape == HazardShape.Cone ? 2 : s.Shape == HazardShape.Line ? Mathf.Min(2, s.Size * 0.3f) : 0) * At3(s.Direction);

        static Vector3 KyleEndNear(HazardState s, Vector3 to)
        {
            Vector3 near = At3(s.Position), far = near + At3(s.Direction) * s.Size;
            return Vector3.Distance(near, to) < Vector3.Distance(far, to) ? near : far;
        }

        void ReadKyleComing()
        {
            _kyleComing.Clear();
            foreach (var view in _client.Hazards())
            {
                var (boss, id) = BlowOf(view.State);
                if (boss != KyleId || view.State.Warning == AttackWarning.Safe) continue;
                _kyleComing.Add((view.State, id, BeatOf(view.State)?.Id ?? "", Time.time + (1 - view.Progress) * view.State.Duration / World.TicksPerSecond, view.Progress));
            }
        }

        // One of his blows has landed: what runs from it to the next.
        void KyleReadsLanded(HazardState hazard, string attack, string beat, Body kyle)
        {
            float now = Time.time;
            bool first = !_kyleLands.Exists(l => l.Attack == attack && l.Beat == beat && now - l.When < 0.25f);
            _kyleLands.Add((hazard, attack, beat, now));
            if (_kylePhantoms.TryGetValue(attack, out var phantom)) (phantom.Struck, phantom.Aim) = (now - phantom.Due < 0.25f ? phantom.Struck : now, hazard.Direction.Angle * Mathf.Rad2Deg);
            ReadKyleComing();
            float soon = float.MaxValue;
            foreach (var next in _kyleComing) if (next.Attack == attack && next.State.Id != hazard.Id && next.Lands > now + 0.08f) soon = Mathf.Min(soon, next.Lands);
            Vector3 at = At3(hazard.Position), along = At3(hazard.Direction);
            bool band = hazard.Shape == HazardShape.Line, cone = hazard.Shape == HazardShape.Cone;
            var tip = kyle != null ? kyle.Position + _kyleTip : at;
            // The point of the sword to the middle of what it cut.
            if (attack == "thrust" && band && kyle != null && Vector3.Distance(at, kyle.Position) < 1.5f) KyleTie(tip, at + along * Mathf.Min(4, hazard.Size * 0.4f), KyleWhite, 0.14f, 4);
            if (attack == "noto_answer" && beat == "one" && band && first && kyle != null)
            {
                // Where it crosses the floor of the other two: a small gold cross.
                var (side, off) = (Turned(along, 90), at - kyle.Position);
                var middle = kyle.Position + side * (side.x * off.x + side.y * off.y);
                for (int k = 0; k < 4; k++) KyleTie(middle, middle + Turned(along, 45 + 90 * k) * 1.1f, KyleGold, 0.3f, 3, after: 0.04f);
            }
            if (attack == "shade_cut" && cone && HeroKyleArt.ByShade(attack, beat))
            {
                // Black out of his shade's wrist, and the white of the blade out of the end of that.
                var (from, to) = (at + Turned(along, -hazard.Width * 0.35f) * (hazard.Size * 0.5f), at + Turned(along, hazard.Width * 0.1f) * (hazard.Size * 0.62f));
                KyleTie(at + new Vector3(0, 0.9f, 0), from, new Color(0.3f, 0.04f, 0.1f), 0.22f, 5);
                KyleTie(from, to, KyleWhite, 0.2f, 4, after: 0.05f);
            }
            if (soon == float.MaxValue) return;
            int ties = 0;
            foreach (var next in _kyleComing)
            {
                if (next.Attack != attack || Mathf.Abs(next.Lands - soon) > 0.1f || ties == 4) continue;
                var start = KyleStartOf(next.State);
                switch (attack)
                {
                    case "thrust" when first:
                        KyleTie(at + along * Mathf.Min(hazard.Size, 8), start, KyleSilver, 0.3f, 2.5f);
                        break;
                    case "cuts" when first && cone:
                    case "noto" when first && cone:
                        // Out of the end of the one into the beginning of the next.
                        KyleTie(at + Turned(along, hazard.Width * 0.4f) * (hazard.Size * 0.6f), start, KyleSilver, 0.3f, 2.5f);
                        break;
                    case "noto_answer" when next.State.Shape == HazardShape.Circle:
                        // Both sides' near ends, run into the middle of the last.
                        KyleTie(KyleEndNear(hazard, start), start, KyleSilver, 0.34f, 2.5f, true);
                        break;
                    case "noto_answer" when first:
                    case "read" when first && band:
                        KyleTie(KyleEndNear(hazard, start), start, attack == "read" ? KyleGold : KyleSilver, 0.3f, 2, attack == "read");
                        break;
                    case "echo_void" when first && !band && next.State.Shape == HazardShape.Circle:
                        // The stars of the far one gather into the near one.
                        for (int k = 0; k < 5; k++) KyleTie(at + Turned(Vector3.right, 72 * k) * (hazard.Size * 0.8f), start, new Color(0.86f, 0.72f, 1), 0.34f, 2, true, 0.02f * k);
                        break;
                    case "last_day" when first:
                        // The red of the evening off the point of his sword, along the floor to where it goes next.
                        KyleTie(tip, start, KyleDayRed, 0.34f, 3, true);
                        break;
                    default:
                        continue;
                }
                ties++;
            }
        }

        // What comes down on, or stands over, one warning while it fills (BossWarnExtras).
        void KyleWarns(HazardState hazard, float progress)
        {
            var (_, attack) = BlowOf(hazard);
            if (hazard.Warning == AttackWarning.Safe) return;
            bool next = _reads.TryGetValue(hazard.Id, out var read) && read.Next;
            Vector3 at = At3(hazard.Position), along = At3(hazard.Direction);
            if (attack == "echo_samurai" && hazard.Shape == HazardShape.Circle && progress > 0.45f)
            {
                // Petals standing still in the air along the two cuts to come.
                float shown = Mathf.Clamp01((progress - 0.45f) / 0.15f), reach = hazard.Size * 0.95f;
                for (int k = 0; k < 14; k++)
                {
                    float u = ((k / 2) + 0.5f) / 7 * 2 - 1;
                    var spot = at + new Vector3(reach * u, (k % 2 == 0 ? -0.65f : 0.65f) * reach * u + 0.25f, 0);
                    int look = k % 3;
                    KylePiece(Sprites.Centered($"fx/kylereads/petal{look}", () => HeroKyleArt.Petal(look)), Snapped(spot, KylePx), KyleFloorLight, new Color(1, 1, 1, shown), Vector2.one * 1.4f);
                }
            }
            if (attack == "echo_titan" && hazard.Shape == HazardShape.Line && next)
            {
                // Both ends of the one whose turn it is, and only of that.
                var glow = new Color(1, 0.82f, 0.4f, 0.9f * Mathf.Clamp01(progress * 4));
                var far = at + along * hazard.Size;
                KyleSliver(at + along * 1.1f, at, 5, glow, KyleFloorLight);
                KyleSliver(far - along * 1.1f, far, 5, glow, KyleFloorLight);
            }
            if (attack == "echo_void" && hazard.Shape == HazardShape.Circle)
                KyleSparkAt(at, progress > 0.7f ? 2 : progress > 0.35f ? 1 : 0, new Color(0.92f, 0.82f, 1, next ? 1 : 0.55f), KyleFloorLight);
        }

        // Once a frame, after all warnings have been read.
        void KyleReads()
        {
            _kylePiece = 0;
            float now = Time.time;
            _kyleLands.RemoveAll(l => now - l.When > KyleRemembers);
            if (_bossInView?.Id == KyleId && _self != null)
            {
                ReadKyleComing();
                foreach (var link in _kyleLinks)
                {
                    float u = (now - link.Born) / link.Life;
                    if (u < 0 || u > 1) continue;
                    if (link.Runs)
                    {
                        float head = 1 - (1 - u) * (1 - u);
                        var (front, back) = (Vector3.Lerp(link.From, link.To, head), Vector3.Lerp(link.From, link.To, Mathf.Max(0, head - 0.3f)));
                        KyleSliver(back, front, link.Pixels + 1, Faded(link.Color, 0.9f), KyleFloorLight);
                        KyleSparkAt(front, 0, Color.Lerp(link.Color, Color.white, 0.5f), KyleFloorLight + 1);
                    }
                    else KyleSliver(Vector3.Lerp(link.From, link.To, u * 0.5f), link.To, Mathf.Max(1, link.Pixels * (1 - 0.6f * u)), Faded(link.Color, 1 - u * u), KyleFloorLight);
                }
                _kyleLinks.RemoveAll(l => now > l.Born + l.Life);
                var body = _readsBoss != null && now - _readsBossAt < 0.3f ? _readsBoss : null;
                if (body != null)
                {
                    KylePhantoms(body, now);
                    KyleStands(body, now);
                }
                KyleAfterwards(body, now);
            }
            else
            {
                _kyleLinks.Clear();
                _kylePhantoms.Clear();
            }
            for (int i = _kylePiece; i < _kylePieces.Count; i++) _kylePieces[i].enabled = false;
        }

        // ---- Whose memory it is ----

        void KylePhantoms(Body body, float now)
        {
            foreach (var coming in _kyleComing)
            {
                if (!coming.Attack.StartsWith("echo_", System.StringComparison.Ordinal)) continue;
                if (!_kylePhantoms.TryGetValue(coming.Attack, out var phantom)) _kylePhantoms[coming.Attack] = phantom = new KylePhantom { Since = now };
                phantom.Seen = now;
            }
            string gone = null;
            int place = 0;
            int sector = _kyleFaced.TryGetValue(body.EntityId, out int faced) ? faced : 6;
            var (view, turned) = BossSectors[sector];
            var ahead = Turned(Vector3.right, sector * 360f / BossSectors.Length);
            foreach (var pair in _kylePhantoms)
            {
                var (attack, phantom) = (pair.Key, pair.Value);
                // It stays a little after its last blow, long enough to be seen coming out of it.
                bool stays = now <= Mathf.Max(phantom.Seen, phantom.Struck + 0.42f);
                phantom.Shown = Mathf.MoveTowards(phantom.Shown, stays ? 1 : 0, Time.deltaTime / (stays ? 0.18f : 0.35f));
                if (phantom.Shown <= 0 && !stays)
                {
                    gone = attack;
                    continue;
                }
                // The mark goes a few frames before the blow is heard of: it has struck when it was due to, or it would be wound
                // up again in between.
                if (now >= phantom.Due && phantom.Struck < phantom.Due) phantom.Struck = phantom.Due;
                float shown = phantom.Shown, since = now - phantom.Struck, next = float.MaxValue, pointed = float.MaxValue;
                foreach (var coming in _kyleComing)
                {
                    if (coming.Attack != attack || coming.Lands < phantom.Struck + 0.1f) continue;
                    next = Mathf.Min(next, coming.Lands);
                    if (since < 0.2f || coming.State.Shape == HazardShape.Circle || coming.Lands >= pointed) continue;
                    (pointed, phantom.Aim) = (coming.Lands, coming.State.Direction.Angle * Mathf.Rad2Deg);
                }
                if (next - now < 0.12f) phantom.Due = next;
                // Behind him, and two of them on either side of that.
                var aside = new Vector3(-ahead.y, ahead.x, 0) * (place++ * 1.8f);
                // He turns on the spot; what stands behind him goes round him.
                var off = aside - ahead * 1.05f;
                phantom.Off = phantom.Since == now ? off : Vector3.Lerp(phantom.Off, off, 1 - Mathf.Exp(-11 * Time.deltaTime));
                var at = Snapped(body.Position + phantom.Off + new Vector3(0, 0.2f, 0), KylePx);
                int order = FootOrder(body.Position.y) - 2;
                if (attack == "echo_titan") KyleTitansFist(phantom, body.Position, -phantom.Off / 1.05f, now, next);
                if (!HeroKyleArt.HasPhantom(attack)) continue;
                var frame = KylePhantomFrame(attack, phantom, now, next, out float drawn);
                KylePiece(Sprites.Get($"kyle/echo/{attack}/{view}/{frame}", () => HeroKyleArt.Phantom(attack, view, frame), new Vector2(0.5f, HeroKyleArt.PhantomFoot(attack))), at, order, new Color(1, 1, 1, 0.95f * shown), Vector2.one, 0, turned);
                if (attack != "echo_general") continue;
                // His bow: drawn as he winds up, let go with the blow (the string shakes), and turned to the next, not jumping.
                if (phantom.Since == now) phantom.Bow = phantom.Aim;
                phantom.Bow = Mathf.LerpAngle(phantom.Bow, phantom.Aim, 1 - Mathf.Exp(-16 * Time.deltaTime));
                int pull = Mathf.RoundToInt(HeroKyleArt.BowDrawn * drawn);
                if (drawn <= 0 && since < 0.3f) pull = Mathf.RoundToInt(-3.4f * Mathf.Cos(since * 42) * (1 - since / 0.3f));
                bool nocked = drawn > 0;
                KylePiece(Sprites.Centered($"kyle/echo/bow{pull}{nocked}", () => HeroKyleArt.Bow(pull, nocked)), at + new Vector3(0, 1.9f, 0) + Turned(Vector3.right, phantom.Bow) * 0.9f, order + 1, new Color(1, 1, 1, shown), Vector2.one, phantom.Bow);
            }
            if (gone != null) _kylePhantoms.Remove(gone);
        }

        // Which frame it is in: wound up from when it is first seen (or from where the last blow left it), swung so as to land
        // with the mark, and on out of that until the next one is meant. drawn: how far it is wound, 0 to 1.
        static HeroKyleArt.PhantomFrame KylePhantomFrame(string attack, KylePhantom phantom, float now, float next, out float drawn)
        {
            float since = now - phantom.Struck, left = next - now, swing = HeroKyleArt.PhantomSwing(attack);
            bool again = phantom.Struck > 0, meant = next < float.MaxValue;
            drawn = 0;
            if (again && (!meant || since < 0.2f))
            {
                phantom.Left = -1;
                var landed = HeroKyleArt.PhantomLanded(attack, since);
                phantom.From = landed.Frame;
                return landed;
            }
            drawn = 1;
            if (left <= swing) return HeroKyleArt.PhantomSwings(attack, left);
            if (!again)
            {
                float whole = Mathf.Clamp(next - phantom.Since - swing - 0.12f, 0.25f, 0.95f);
                phantom.Wound = Mathf.Max(phantom.Wound, Mathf.Clamp01((now - phantom.Since) / whole));
                drawn = Mathf.Clamp01(phantom.Wound * 1.1f);
                return HeroKyleArt.PhantomWinds(attack, phantom.Wound, now);
            }
            if (phantom.Left < 0) (phantom.Left, phantom.Wound) = (now, 0);
            bool slowly = next - phantom.Left > 0.6f;
            phantom.Wound = Mathf.Max(phantom.Wound, Mathf.Clamp01((now - phantom.Left) / (slowly ? 0.42f : Mathf.Max(0.12f, next - phantom.Left - swing - 0.03f))));
            drawn = phantom.Wound * phantom.Wound * (3 - 2 * phantom.Wound);
            return phantom.Wound >= 1 ? HeroKyleArt.PhantomWinds(attack, 1, now) : HeroKyleArt.PhantomReturns(attack, phantom.From, phantom.Wound, slowly ? 12 : 7);
        }

        // His arm with the titan's fist round it: raised and closing while he winds up, falling faster and faster so that it
        // is on the floor with the blow, lying there, and lifted again for the next.
        void KyleTitansFist(KylePhantom phantom, Vector3 feet, Vector3 ahead, float now, float next)
        {
            const float Falls = 0.13f, Lies = 0.17f, High = 3.15f, Low = 0.3f;
            float since = now - phantom.Struck, left = next - now;
            bool again = phantom.Struck > 0;
            float raised = again ? 0 : Mathf.Clamp01((now - phantom.Since) / 0.6f), clench = 3 * raised;
            if (again && since > Lies && left < float.MaxValue)
            {
                if (phantom.Left < phantom.Struck) phantom.Left = now;
                raised = Mathf.Clamp01((now - phantom.Left) / Mathf.Clamp(next - phantom.Left - Falls - 0.02f, 0.1f, 0.4f));
                clench = 3 * Mathf.Abs(2 * raised - 1);
            }
            else if (again) clench = 3;
            raised = raised * raised * (3 - 2 * raised);
            float fallen = Mathf.Clamp01(1 - left / Falls);
            fallen *= fallen;
            float start = again ? Low : 1.7f, hang = 0.14f * Mathf.Sin(now * 5) * raised;
            float up = Mathf.Lerp(Mathf.Lerp(start, High, raised) + hang, Low, fallen), reach = Mathf.Lerp(again ? Mathf.Lerp(1.35f, 0.35f, raised) : 0.35f, 1.35f, fallen);
            float hot = since < 0.1f ? 4 : since < 0.4f ? 4 - 3 * (since - 0.1f) / 0.3f : Mathf.Lerp(0.6f + 0.5f * Mathf.Sin(now * 7), 3, 1 - Mathf.Clamp01(left / 0.45f));
            int heat = Mathf.Clamp(Mathf.RoundToInt(hot), 0, HeroKyleArt.FistHeats - 1), shut = Mathf.Clamp(Mathf.RoundToInt(clench), 0, HeroKyleArt.FistClenched);
            var sprite = Sprites.Centered($"kyle/echo/fist{heat}/{shut}", () => HeroKyleArt.Fist(heat, shut));
            var fist = feet + ahead * reach + new Vector3(0, up, 0);
            // What it leaves behind it in the air as it falls.
            if (fallen > 0.02f)
                for (int k = 1; k <= 2; k++)
                    KylePiece(sprite, Snapped(fist + new Vector3(0, 0.55f * k * Mathf.Sqrt(fallen), 0) - ahead * 0.12f * k, KylePx), ReadsBodyOrder - 1 - k, new Color(1, 0.8f, 0.6f, (0.5f - 0.17f * k) * phantom.Shown), Vector2.one);
            KylePiece(sprite, Snapped(fist, KylePx), ReadsBodyOrder - 1, new Color(1, 1, 1, 0.9f * phantom.Shown), Vector2.one);
        }

        // ---- On him, while he stands ----

        void KyleStands(Body body, float now)
        {
            var attack = body.BossAttack;
            var feet = body.Position;
            Vector3 tip = feet + _kyleTip, hip = feet + body.Hip, head = feet + _kyleHead;
            const int over = ReadsBodyOrder + 1;
            // The way in: the first light stays on the point of the sword as it comes round.
            if (Entering(body) && body.EnterFrame > HeroKyleArt.EnterRaised - 3 && body.EnterFrame < HeroKyleArt.EnterLevel + 2)
            {
                KyleSparkAt(tip, 1 + Mathf.FloorToInt(now * 9) % 2, new Color(1, 0.86f, 0.5f), over, 1.2f);
                KyleSparkAt(tip, 0, Color.white, over + 1);
            }
            // Stunned: two stars going slowly round over his head.
            if (body.BossState == BossState.Stun && now - body.BossSince > HeroKyleArt.ReelSeconds * HeroKyleArt.ReelFrames && (StaysDown(body, KyleStunned(body)) || now - body.BossSince < KyleStunned(body) - 0.35f))
                for (int k = 0; k < 2; k++)
                {
                    float round = now * 2.6f + k * Mathf.PI;
                    bool behind = Mathf.Sin(round) > 0;
                    KylePiece(Sprites.Centered("fx/kylereads/star", HeroKyleArt.Star), Snapped(head + new Vector3(0.75f * Mathf.Cos(round), 0.62f + 0.18f * Mathf.Sin(round), 0), KylePx), over, new Color(1, 1, 1, behind ? 0.7f : 1), Vector2.one * (behind ? 0.85f : 1.1f));
                }
            bool winding = body.BossState == BossState.Telegraph && attack != null;
            float since = now - body.BossSince, progress = winding ? Mathf.Clamp01(since / TelegraphOf(body, attack)) : 0;
            if (winding && attack.Shape == AttackShape.Counter && !body.Countered)
            {
                // Only the back of the blade is lit, more of it the further home it goes, and a short flame stands where he
                // will turn a blow.
                var reach = Vector3.Lerp(hip, tip, 0.25f + 0.75f * progress);
                KyleSliver(reach, hip, 2, new Color(0.72f, 0.86f, 1, 0.95f), over);
                KyleSparkAt(reach, (int)(now * 10) % 2, Color.white, over + 1);
                int lick = (int)(now * 10) % 4;
                var before = _kyleFaced.TryGetValue(body.EntityId, out int faced) ? Turned(Vector3.right, faced * 360f / BossSectors.Length) : Vector3.down;
                KylePiece(Sprites.Centered($"fx/kylereads/lick{lick}", () => HeroKyleArt.Lick(lick)), Snapped(feet + before * 0.75f + new Vector3(0, 0.85f, 0), KylePx), before.y > 0.3f ? over - 2 : over + 1, Color.white, Vector2.one);
            }
            else if (winding && attack.Shape == AttackShape.Counter && now - body.CueAt < 0.32f)
            {
                // Struck: the ring and its flower are drawn in to the back of the blade, and out along it to the point.
                float u = (now - body.CueAt) / 0.32f, pull = Mathf.Clamp01(u / 0.6f);
                for (int k = 0; k < 10; k++)
                {
                    var from = feet + new Vector3(Mathf.Cos(k * 0.628f) * 1.9f, Mathf.Sin(k * 0.628f) * 1.3f, 0);
                    int look = k % 3;
                    if (pull < 1) KylePiece(Sprites.Centered($"fx/kylereads/petal{look}", () => HeroKyleArt.Petal(look)), Snapped(Vector3.Lerp(from, hip, pull * pull), KylePx), over, new Color(1, 1, 1, 1 - 0.4f * pull), Vector2.one * 1.3f);
                }
                if (u > 0.4f) KyleSliver(hip, Vector3.Lerp(hip, tip, (u - 0.4f) / 0.6f), 3, new Color(0.56f, 0.76f, 1), over + 1);
            }
            if (winding && attack.Id == "read" && since < 0.75f)
            {
                // What he looks at: your feet.
                float shown = Mathf.Clamp01(since / 0.1f) * (1 - Mathf.Clamp01((since - 0.55f) / 0.2f)), wide = 0.75f - 0.3f * Mathf.Clamp01(since / 0.3f);
                var at = _self.Position + new Vector3(0, 0.05f, 0);
                var gold = Faded(KyleGold, shown);
                for (int side = -1; side <= 1; side += 2)
                {
                    KylePiece(Shapes.Square, Snapped(at + new Vector3(side * wide, 0, 0), KylePx), KyleFloorLight + 1, gold, new Vector2(2, 6) * KylePx);
                    KylePiece(Shapes.Square, Snapped(at + new Vector3(side * (wide - 2 * KylePx), -2 * KylePx, 0), KylePx), KyleFloorLight + 1, gold, new Vector2(4, 2) * KylePx);
                }
                if (since < 0.3f) KyleSliver(head, Vector3.Lerp(head, at, since / 0.3f), 2, Faded(KyleGold, 0.8f), KyleFloorLight + 1);
            }
            if (attack?.Id == "flash")
                foreach (var coming in _kyleComing)
                {
                    if (coming.Attack != "flash" || coming.Beat != "last" && coming.Beat != "away") continue;
                    // The air drawn in to the side the sword comes from.
                    for (int k = 0; k < 7; k++)
                    {
                        float u = Mathf.Repeat(now * 2.6f + k * 0.37f, 1), spread = (k - 3) * 15f;
                        var way = Turned((tip - hip).sqrMagnitude > 0.01f ? (tip - hip).normalized : Vector3.right, spread);
                        float outer = Mathf.Lerp(5.5f, 0.6f, u * u);
                        KyleSliver(hip + way * (outer + 1.1f), hip + way * outer, 2, new Color(0.78f, 0.96f, 0.9f, 0.85f * Mathf.Clamp01(u * 4) * coming.Progress), KyleFloorLight);
                    }
                    break;
                }
            bool shades = false, his = false;
            foreach (var coming in _kyleComing)
            {
                if (!coming.Attack.StartsWith("shade_", System.StringComparison.Ordinal)) continue;
                shades = true;
                his |= !HeroKyleArt.ByShade(coming.Attack, coming.Beat);
            }
            if (shades && his)
            {
                // A second point, black, out from behind his cape, until the last of them draws it in.
                var back = (hip - tip).normalized;
                var root = feet + new Vector3(0, 1.1f, 0);
                KyleSliver(root + back * 1.9f, root + back * 0.2f, 5, new Color(0.62f, 0.12f, 0.18f, 0.9f), FootOrder(feet.y) - 2);
                KyleSliver(root + back * 1.8f, root + back * 0.2f, 3, new Color(0.1f, 0.04f, 0.1f), FootOrder(feet.y) - 1);
            }
        }

        // ---- What a blow leaves standing for a moment ----

        void KyleAfterwards(Body body, float now)
        {
            float lastFlash = -9;
            foreach (var l in _kyleLands) if (l.Attack == "flash" && l.Beat == "last") lastFlash = Mathf.Max(lastFlash, l.When);
            foreach (var (state, attack, beat, when) in _kyleLands)
            {
                float since = now - when;
                Vector3 at = At3(state.Position), along = At3(state.Direction), aside = new Vector3(-along.y, along.x, 0);
                bool band = state.Shape == HazardShape.Line, cone = state.Shape == HazardShape.Cone;
                switch (attack)
                {
                    case "flash" when band && beat != "road":
                    {
                        // Thin gold where the first went, until the last cut parts it.
                        float cut = lastFlash > when ? now - lastFlash : -1;
                        if (cut > 0.3f) break;
                        float apart = Mathf.Max(0, cut) * 2.2f, shown = (cut < 0 ? Mathf.Clamp01(2.6f - since) : 1 - cut / 0.3f) * 0.9f;
                        var middle = at + along * (state.Size / 2);
                        var drift = aside * apart;
                        KyleSliver(middle + drift - along * 0.1f * (1 + apart), at + drift, 2, Faded(KyleGold, shown), KyleFloorLight - 1);
                        KyleSliver(middle - drift + along * 0.1f * (1 + apart), at + along * state.Size - drift, 2, Faded(KyleGold, shown), KyleFloorLight - 1);
                        if (beat == "" && since < 0.7f)
                            KylePiece(Sprites.Centered("fx/kylereads/capeFalse", () => HeroKyleArt.CapeEnd(false)), Snapped(at + along * 0.6f + new Vector3(0, 0.7f - 0.6f * since, 0), KylePx), KyleFloorLight, new Color(1, 1, 1, 1 - Mathf.Clamp01((since - 0.4f) / 0.3f)), Vector2.one * 1.4f, 12 * Mathf.Sin(since * 9));
                        break;
                    }
                    case "flash" when beat == "last" && body != null && since > 0.3f && since < 0.9f:
                    {
                        // The hand that takes it home, lit once.
                        float u = (since - 0.3f) / 0.6f;
                        KyleSparkAt(body.Position + body.Hip, u < 0.3f ? 2 : u < 0.6f ? 1 : 0, new Color(1, 0.95f, 0.8f, 1 - u * u), ReadsBodyOrder + 2, 1.2f);
                        break;
                    }
                    case "echo_samurai" when band && since < 0.16f:
                        // One white blade ahead of all the violet ones.
                        KyleSliver(at, at + along * state.Size, 4 * (1 - since / 0.2f), Color.white, KyleFloorLight + 1);
                        break;
                    case "last_day" when cone:
                        // Where the two blades meet it is white, the embers come after and outside; and the field stays parted
                        // between them for a while.
                        if (since < 0.14f) KyleSparkAt(at + new Vector3(0, 0.4f, 0), 2, Color.white, KyleFloorLight + 2, 2.4f - 8 * since);
                        if (beat == "b" && since < 0.8f)
                        {
                            float shown = 1 - Mathf.Clamp01((since - 0.55f) / 0.25f), reach = Mathf.Min(9, 60 * since);
                            foreach (int side in new[] { -1, 1 })
                            {
                                KyleSliver(at + aside * (side * reach), at, 5, new Color(0.95f, 0.34f, 0.2f, 0.8f * shown), KyleFloorLight - 2);
                                KyleSliver(at + aside * (side * reach), at, 3, new Color(0.08f, 0.02f, 0.06f, shown), KyleFloorLight - 1);
                            }
                        }
                        break;
                    case "last_day" when beat == "d" && since < 0.42f:
                        // The slabs between the two borders tip up, and bits of them fall back.
                        for (int k = 0; k < 14; k++)
                        {
                            float u = since / 0.42f, far = Mathf.Lerp(state.Width, state.Size, 0.25f + 0.5f * PixelNoise.Value(k, state.Id, 3));
                            var spot = at + Turned(Vector3.right, k * 360f / 14 + 9) * far;
                            var up = new Vector3(0, 3.4f * u * (1 - u) * (0.5f + 0.5f * PixelNoise.Value(k, state.Id, 5)), 0);
                            KylePiece(Shapes.Square, Snapped(spot + up, KylePx), KyleFloorLight, new Color(0.2f, 0.11f, 0.16f), new Vector2(6, 4) * KylePx);
                            KylePiece(Shapes.Square, Snapped(spot + up + new Vector3(0, 2 * KylePx, 0), KylePx), KyleFloorLight + 1, new Color(0.74f, 0.42f, 0.36f), new Vector2(6, 2) * KylePx);
                        }
                        break;
                    case "shade_thrust" when band && HeroKyleArt.ByShade(attack, beat) && since < 0.45f:
                        // A rag of the cape where each of them went up.
                        KylePiece(Sprites.Centered("fx/kylereads/capeTrue", () => HeroKyleArt.CapeEnd(true)), Snapped(at + along * Mathf.Min(1.2f, state.Size * 0.2f) + new Vector3(0, 0.6f + 0.5f * since, 0), KylePx), KyleFloorLight, new Color(1, 1, 1, 1 - since / 0.45f), Vector2.one, 0, true);
                        break;
                }
            }
        }
    }
}
