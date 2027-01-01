using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the plague marshal's warnings are drawn as and what is laid over the floor beside them (Art/WarnReadArt.Plague.cs; the
    // external review, Docs/EffectReview/plague_marshal.md). Nothing here changes where or when a blow lands, nor the way its front
    // grows. ----
    sealed partial class WorldView
    {
        WarnFill PlagueFill(HazardState hazard, string attack, string beat)
        {
            if (hazard.Shape == HazardShape.Line) return WarnReadArt.PlagueSpit;
            if (hazard.Shape == HazardShape.Herd) return WarnReadArt.PlagueTrack;
            if (attack == "swarm") return WarnReadArt.PlagueGather;
            if (attack == "plague_banner") return WarnReadArt.PlagueStain;
            if (attack == "rat_flood") return WarnReadArt.PlagueHeave;
            return beat switch
            {
                "bite" => WarnReadArt.PlagueBite,
                "snout" => WarnReadArt.PlagueBite,
                "round" => WarnReadArt.PlagueMound,
                "rise" => WarnReadArt.PlagueMound,
                "heaps" => WarnReadArt.PlagueMound,
                "step" => WarnReadArt.PlagueMound,
                _ => WarnReadArt.PlagueColony,
            };
        }

        // What its blows throw up (WorldView.Surge.cs): only what rots gives off green; feet and teeth and a shaft raise dust.
        BossContext PlagueSurge(BossContext c, HazardState hazard, BossBeat beat)
        {
            bool dust = hazard.Shape == HazardShape.Herd || hazard.Shape == HazardShape.Line || BlowOf(hazard).Attack == "swarm" || beat.Id == "bite" || beat.Id == "snout" || beat.Id == "round" || beat.Id == "step" || beat.Id == "boil";
            if (dust) (c.Ramp, c.Glow) = (FxRamp.Dust, FxRamp.Dust);
            return c;
        }

        // What comes down on, or stands over, one warning while it fills (BossWarnExtras).
        void PlagueWarns(HazardState hazard, float progress)
        {
        }

        readonly List<SpriteRenderer> _plaguePieces = new List<SpriteRenderer>();
        int _plaguePiece;
        // Under the outlines of the players and the boss, over every blow's light.
        const int PlagueOver = ReadsBodyOrder - 1;

        SpriteRenderer PlaguePiece(Sprite sprite, Vector3 at, int order, float shown = 1, float turn = 0, float scale = 1)
        {
            if (_plaguePiece == _plaguePieces.Count) _plaguePieces.Add(Renderer(_root.transform, "Plague reads", null, Color.white));
            var piece = _plaguePieces[_plaguePiece++];
            piece.enabled = true;
            piece.sprite = sprite;
            piece.sortingOrder = order;
            piece.color = new Color(1, 1, 1, shown);
            piece.transform.localPosition = at;
            piece.transform.localRotation = Quaternion.Euler(0, 0, turn);
            piece.transform.localScale = new Vector3(scale, scale, 1);
            return piece;
        }

        bool PlagueNext(int mark) => !_reads.TryGetValue(mark, out var read) || read.Next;

        // Once a frame, after all warnings have been read.
        void PlagueReads()
        {
            _plaguePiece = 0;
            if (_bossInView?.Id == MarshalId && _self != null)
            {
                bool marks = false, breathes = false;
                float breath = 0;
                foreach (var view in _client.Hazards())
                {
                    var hazard = view.State;
                    if (BlowOf(hazard).Boss != MarshalId || hazard.Warning == AttackWarning.Safe) continue;
                    string attack = BlowOf(hazard).Attack, beat = BeatOf(hazard)?.Id;
                    float p = view.Progress, left = (1 - p) * hazard.Duration / World.TicksPerSecond;
                    bool next = PlagueNext(hazard.Id);
                    var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                    marks = true;
                    if (hazard.Shape == HazardShape.Herd) HerdReads(hazard, at, p, left, next);
                    else if (hazard.Shape == HazardShape.Circle && (beat == "bite" || beat == "snout")) JawReads(at, hazard.Size, left, next);
                    else if (attack == "swarm" && beat == null) GatherReads(hazard, at, p, left);
                    else if (beat == "bloom" || beat == "boil") EdgeReads(hazard, p, beat == "bloom");
                    if (attack == "spore_breath" && next) (breathes, breath) = (true, Mathf.Max(breath, p));
                }
                if (breathes) BreathReads(breath);
                if (marks) StandingReads();
                StunReads();
            }
            for (int i = _plaguePiece; i < _plaguePieces.Count; i++) _plaguePieces[i].enabled = false;
        }

        // A herd's way: the one to come first has its leader run out with the front, its eyes and a second pair behind it; a later one
        // has feet set down at its mouth and no more.
        void HerdReads(HazardState hazard, Vector3 from, float p, float left, bool next)
        {
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            if (!next)
            {
                int walked = Mathf.FloorToInt(Time.time * 7) % 7;
                for (int side = -1; side <= 1; side += 2)
                    for (int k = Mathf.Max(0, walked - 3); k <= Mathf.Min(4, walked); k++)
                    {
                        float d = 0.5f + k * 0.7f;
                        PlaguePiece(Sprites.Centered("fx/ratfeet", PlagueMarshalArt.RatFeet), InHerd(from, along, hazard.Width, d, side), ReadsOrder, 0.85f - 0.2f * (walked - k), HerdTurn(along, hazard.Width, d, side) - 90);
                    }
                return;
            }
            float at = Mathf.Min(hazard.Size - 0.4f, Mathf.Max(0.3f, p * hazard.Size));
            int frame = Mathf.FloorToInt(Time.time * 14) & 3;
            bool gone = left < 0.05f;
            for (int side = -1; side <= 1; side += 2)
            {
                // Where the two streams are one, one leader.
                if (side < 0 && Mathf.Abs(PlagueShapes.Swung(at, hazard.Width)) < 0.35f || gone) continue;
                int shift = side + 1;
                PlaguePiece(Sprites.Centered($"fx/ratlead/{(frame + shift) & 3}", () => PlagueMarshalArt.LeadRat((frame + shift) & 3)), InHerd(from, along, hazard.Width, at, side), PlagueOver, 1, HerdTurn(along, hazard.Width, at, side) - 90);
                for (int k = 1; k <= 2; k++)
                {
                    float d = at - 1.1f * k;
                    if (d < 0) continue;
                    PlaguePiece(Sprites.Centered("fx/rateyes", PlagueMarshalArt.RatEyes), InHerd(from, along, hazard.Width, d, side), ReadsOrder, 0.9f - 0.3f * k, HerdTurn(along, hazard.Width, d, side) - 90);
                }
            }
            // The glint off his spear's head is the same that wakes in their eyes.
            if (p < 0.22f && !_marshalApart) PlaguePiece(Sprites.Centered("fx/rateyes/glint", PlagueMarshalArt.Glint), _marshalAt + _marshalTip, PlagueOver, Mathf.Sin(p / 0.22f * Mathf.PI));
        }

        // The teeth stand ready on either side of the circle; as the moment comes the two rows come in over its middle.
        void JawReads(Vector3 at, float size, float left, bool next)
        {
            var row = Sprites.Centered("fx/jawrow", PlagueMarshalArt.JawRow);
            float shown = next ? 0.95f : 0.5f;
            PlaguePiece(row, at + new Vector3(-size - 0.25f, 0, 0), PlagueOver, shown, 90);
            PlaguePiece(row, at + new Vector3(size + 0.25f, 0, 0), PlagueOver, shown, -90);
            if (!next || left > 0.3f) return;
            float shut = 1 - left / 0.3f, far = Mathf.Lerp(size * 0.85f, 0.3f, shut * shut);
            PlaguePiece(row, at + new Vector3(0, far, 0), ReadsOrder, 0.55f + 0.4f * shut);
            PlaguePiece(row, at - new Vector3(0, far, 0), ReadsOrder, 0.55f + 0.4f * shut, 180);
        }

        // The rats go round and turn in to the middle one after another, and the last thing up out of them is the spear.
        void GatherReads(HazardState hazard, Vector3 at, float p, float left)
        {
            const int Rats = 12;
            for (int k = 0; k < Rats; k++)
            {
                float turns = 0.35f + 0.5f * k / Rats, a = k * 2.4f + Time.time * 1.5f, r = hazard.Size * 0.95f;
                float into = Mathf.Clamp01((p - turns) / 0.15f);
                if (into >= 1) continue;
                r *= 1 - into;
                // Running round, nose the way it goes; then straight in.
                float way = into > 0 ? a * Mathf.Rad2Deg + 180 : a * Mathf.Rad2Deg + 90;
                int frame = (Mathf.FloorToInt(Time.time * 14) + k) & 3;
                PlaguePiece(SmallRatSprite(frame, Mathf.Cos(way * Mathf.Deg2Rad) < 0), at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * r, PlagueOver);
            }
            if (_marshalApart && p > 0.04f)
            {
                int step = Mathf.Clamp(Mathf.FloorToInt((p - 0.04f) / 0.3f * PlagueMarshalArt.SpearRises), 0, PlagueMarshalArt.SpearRises - 1);
                PlaguePiece(Sprites.Get($"fx/spearrise/{step}", () => PlagueMarshalArt.SpearRise(step), new Vector2(0.5f, 0)), at - new Vector3(0, 0.2f, 0), PlagueOver, 1, Mathf.Sin(Time.time * 30) * 2);
            }
            // He has it in his hand again: its head is the last light over the wave.
            else if (!_marshalApart && left < 0.35f) PlaguePiece(Sprites.Centered("fx/rateyes/glint", PlagueMarshalArt.Glint), _marshalAt + _marshalTip, PlagueOver, 1, 0, 1 + Mathf.Sin(left / 0.35f * Mathf.PI));
        }

        // What the cloth of a banner does: drawn toward his spear as it is raised, thrown the way the rats will run, and, where its own
        // turn has come, flung once right over, its skull's eyes alight. bend: -3 to 3.
        int BannerBend(Vector3 at, out bool lit)
        {
            lit = false;
            float bend = 0;
            if (_bossInView?.Id != MarshalId) return 0;
            if (!_marshalApart && ActiveBoss is EntityView boss && boss.BossState == BossState.Telegraph && boss.BossAttack?.Id == "plague_banner") bend = Mathf.Sign(_marshalAt.x + _marshalTip.x - at.x);
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (BlowOf(hazard).Boss != MarshalId || !(BeatOf(hazard) is BossBeat beat)) continue;
                if (beat.Id == "bloom")
                {
                    lit = true;
                    return Mathf.RoundToInt(2 * Mathf.Sin(Time.time * (6 + 10 * view.Progress)));
                }
                if (hazard.Shape == HazardShape.Blot && Vector2.Distance(new Vector2(hazard.Position.X, hazard.Position.Y), at) < 0.9f)
                {
                    lit = true;
                    return Mathf.RoundToInt(3 * Mathf.Sin(view.Progress * 6.2832f));
                }
                if (hazard.Shape == HazardShape.Herd && PlagueNext(hazard.Id)) bend = (Mathf.Abs(hazard.Direction.X) < 0.2f ? 1 : Mathf.Sign(hazard.Direction.X)) * (view.Progress < 0.4f ? -1 : 3);
            }
            return Mathf.RoundToInt(bend);
        }

        // The whole room is next: what will fill it is already in at the picture's four edges, and grows in from them.
        void EdgeReads(HazardState hazard, float p, bool mould)
        {
            float high = _camera.orthographicSize, wide = high * _camera.aspect;
            var middle = _camera.transform.position - _root.transform.position;
            middle.z = 0;
            int across = Mathf.CeilToInt(wide / 0.9f), up = Mathf.CeilToInt(high / 0.9f);
            void Patch(int n, Vector3 at, Vector3 inward)
            {
                float own = PixelNoise.Value(n, hazard.Id & 15, 625), grown = p * 1.5f - own * 0.5f;
                if (grown <= 0) return;
                if (mould)
                {
                    int number = n & 3, step = Mathf.Clamp(Mathf.FloorToInt(grown * PlagueMarshalArt.MouldSteps), 0, PlagueMarshalArt.MouldSteps - 1);
                    PlaguePiece(Sprites.Centered($"fx/mould/{number}/{step}", () => PlagueMarshalArt.Mould(number, step)), middle + at + inward * (0.1f + 0.5f * own), ReadsOrder, 0.9f);
                }
                else if (own > 0.3f) PlaguePiece(Sprites.Centered("fx/rateyes", PlagueMarshalArt.RatEyes), middle + at + inward * (0.3f + 0.9f * own * p), ReadsOrder, Mathf.Min(1, grown * 1.4f));
            }
            for (int x = 0; x < across; x++)
            {
                float fx = -wide + (x + 0.5f) * 2 * wide / across;
                Patch(x, new Vector3(fx, high, 0), Vector3.down);
                Patch(x + 50, new Vector3(fx, -high, 0), Vector3.up);
            }
            for (int y = 1; y < up - 1; y++)
            {
                float fy = -high + (y + 0.5f) * 2 * high / up;
                Patch(y + 100, new Vector3(-wide, fy, 0), Vector3.right);
                Patch(y + 150, new Vector3(wide, fy, 0), Vector3.left);
            }
        }

        // What it draws in behind its beak shows through the slit of it, and runs out down it in a thread before the caps open.
        void BreathReads(float p)
        {
            if (_marshalApart) return;
            var beak = _marshalAt + _marshalBeak;
            int big = p < 0.35f ? 0 : p < 0.7f ? 1 : 2;
            PlaguePiece(Sprites.Centered($"fx/beakglow/{big}", () => PlagueMarshalArt.BeakGlow(big)), beak, PlagueOver, 0.9f);
            if (p < 0.55f) return;
            for (int k = 0; k < 5; k++)
            {
                float run = Mathf.Repeat(Time.time * 1.6f + k * 0.2f, 1);
                PlaguePiece(Sprites.Centered("fx/beakglow/0", () => PlagueMarshalArt.BeakGlow(0)), beak + new Vector3(0.14f * Mathf.Sin(run * 9 + k), -run * 1.3f, 0), PlagueOver, 0.8f * (1 - run));
            }
        }

        // What matters most of what stands on its ground stays seen through all of it: each banner from its foot up, and the helmet on the
        // heap that is he.
        // Beaten down: little rats' feet go round over its helm, until it gets up.
        void StunReads()
        {
            var body = _readsBoss;
            if (body == null || Time.time - _readsBossAt > 0.1f || body.BossState is not (BossState.Stun or BossState.Groggy) || _marshalApart || !body.Shape.enabled) return;
            var m = MotionOf<MarshalMotion>(body);
            float since = Time.time - body.BossSince, comes = Mathf.Clamp01((since - 0.45f) / 0.2f);
            if (comes <= 0 || (MarshalPose)m.Pose is not (MarshalPose.Stun or MarshalPose.Broken)) return;
            var middle = _marshalAt + _marshalHead + new Vector3(0, 0.92f, 0);
            for (int pair = 0; pair < 3; pair++)
                for (int late = 0; late < 2; late++)
                {
                    // Set down one after another along the round, not slid.
                    float round = Mathf.Floor((Time.time * 1.1f + late * -0.11f) * 9) / 9 * 2.4f + pair * 2.0944f;
                    var at = new Vector3(Mathf.Cos(round) * 0.8f, Mathf.Sin(round) * 0.27f, 0);
                    float goes = Mathf.Atan2(Mathf.Cos(round) * 0.27f, -Mathf.Sin(round) * 0.8f) * Mathf.Rad2Deg - 90;
                    PlaguePiece(Sprites.Centered("fx/ratfeet/lit", PlagueMarshalArt.RatFeetLit), middle + at, PlagueOver, comes * (late == 0 ? 1 : 0.45f), goes);
                }
        }

        void StandingReads()
        {
            foreach (var thing in _plagueThings.Values)
            {
                if (Vector3.Distance(thing.At, _self.Position) > 17 || thing.Renderer.sprite == null) continue;
                if (thing.Kind == PropKind.Banner)
                {
                    PlaguePiece(Sprites.Centered("fx/footshade", PlagueMarshalArt.FootShade), thing.At, ReadsOrder);
                    PlaguePiece(thing.Renderer.sprite, thing.Renderer.transform.localPosition, PlagueOver);
                }
                else if (thing.Kind == PropKind.Rats && thing.Lit)
                {
                    bool aimed = MarkedFrom(new Vec2(thing.At.x, thing.At.y));
                    float high = (aimed ? 26 : 20) + 7 - PlagueMarshalArt.HelmPicture(aimed).Height / 2f;
                    PlaguePiece(Sprites.Centered($"fx/heaphelm/{aimed}", () => PlagueMarshalArt.HelmPicture(aimed)), thing.At + new Vector3(4f / Ppu, high / Ppu, 0), PlagueOver);
                }
            }
        }
    }
}
