using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // What every boss's beats get on the screen without a line of its own (Docs/BossRework.md 3): what gathers over a
    // mark, the shape standing up as it lands, embers and a scar left on the floor, the jolt and the light, and the
    // violet of a beat that comes again with the light that runs to where it will. The pieces are BossEffects'
    // (Art/BossFx.Surge.cs), what they are made of each boss's SurgeTheme.
    sealed partial class WorldView
    {
        // A beat's scar stays this long at least, so the floor shows where it has struck.
        const float BeatScarSeconds = 2.6f;
        const int MostAshes = 26;

        // Smouldering floor, kept apart from the effects in play: it never takes their places, and is drawn last, so
        // where the screen is full it is what gives way.
        readonly List<BossEffect> _ashes = new List<BossEffect>();

        // For the playtest: beats landed, and ones that came again.
        public int SurgesShown { get; private set; }
        public int RepeatsShown { get; private set; }

        BossBeat BeatOf(HazardState hazard) => hazard.Beat == 0 ? null : AttackOf(hazard)?.BeatAt(hazard.Beat);

        // The colours a beat's shape burns in; null for what is no beat.
        FxRamp? SurgeRamp(HazardState hazard)
        {
            var beat = BeatOf(hazard);
            if (beat == null) return null;
            var (boss, attack) = BlowOf(hazard);
            if (boss == VoidLordId) return VoidSide(beat);
            var theme = SurgeTheme.Of(boss, attack);
            return beat.Repeats ? theme.Echo : theme.Glow;
        }

        BossContext SurgeContext(HazardState hazard, BossBeat beat)
        {
            var (boss, attack) = BlowOf(hazard);
            var theme = SurgeTheme.Of(boss, attack);
            // The lamps' light drops no feathers: motes in it, and nothing dark.
            if (boss == ApostleId && FallenApostleArt.Glares(beat.Id)) theme = new SurgeTheme(SurgeMotif.Mote, theme.Glow, theme.Glow, theme.Echo);
            var form = FieldFormOf(hazard);
            bool ring = form == HazardForm.Donut || form == HazardForm.Gapped || form == HazardForm.Arc;
            var (ramp, glow) = beat.Repeats ? (theme.Echo, theme.Echo) : (theme.Ramp, theme.Glow);
            // His colours tell which side of a door it is on: violet goes in, ice comes out, and a road does both.
            if (boss == VoidLordId) (ramp, glow) = (VoidSide(beat), VoidLordArt.WayOf(beat.Id) == "road" ? FxRamp.Cold : VoidSide(beat));
            var motif = theme.Motif;
            // The queen's crystal stands up only where she plants it: her light leaves the glitter of its own colour.
            if (boss == CrystalQueenId && (form == HazardForm.Band || form == HazardForm.Cone))
            {
                motif = SurgeMotif.Light;
                ramp = BossEffects.QueenBentTo(_queenPaths.TryGetValue(hazard.Id, out var path) ? path.Turn : 0);
                glow = form == HazardForm.Cone ? FxRamp.Crystal : ramp;
            }
            var c = new BossContext
            {
                Motif = motif, Ramp = ramp, Glow = glow, Form = form,
                Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Inner = ring ? hazard.Width * Ppu : 0,
                Width = form == HazardForm.Cone ? hazard.Width : hazard.Width * Ppu, Count = beat.Count, Seed = hazard.Id & 0xFFFF, Shut = boss == CrownWraithId && CrownLeavesBare(beat) ? 1 : 0,
            };
            return boss == MarshalId ? PlagueSurge(c, hazard, beat) : c;
        }

        static HazardForm FieldFormOf(HazardState hazard) => hazard.Shape switch
        {
            HazardShape.Ring => HazardForm.Donut,
            HazardShape.Cone => HazardForm.Cone,
            HazardShape.Line => HazardForm.Band,
            HazardShape.Maze => HazardForm.Gapped,
            HazardShape.Arc => HazardForm.Arc,
            HazardShape.Herd => HazardForm.Herd,
            HazardShape.Blot => HazardForm.Blot,
            _ => HazardForm.Circle,
        };

        void SurgeWarns(HazardState hazard, float progress)
        {
            var beat = BeatOf(hazard);
            // The old demon king's marks are inked with his own stuff, and nothing gathers over them.
            if (beat == null || BlowOf(hazard).Boss == DemonKingId || !WallCircleSparks(hazard, ref progress)) return;
            var c = SurgeContext(hazard, beat);
            c.Progress = progress;
            _bossDraws.Add((BossFx.SurgeGather, c, new Vector3(hazard.Position.X, hazard.Position.Y, 0)));
        }

        void SurgeLands(HazardState hazard)
        {
            var beat = BeatOf(hazard);
            // Some of what a finisher does has a picture all of its own (UltimateScene.Own).
            if (beat == null || SceneOf(hazard) is UltimateScene scene && scene.Own(beat)) return;
            // What the ordinary attacks of a boss with such finishers press on the picture is light (Press).
            bool soft = HasScene(BlowOf(hazard).Boss);
            float shakes = soft ? Press(SoftShake) : 1;
            SurgesShown++;
            if (beat.Repeats) RepeatsShown++;
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var c = SurgeContext(hazard, beat);
            AddBossFx(BossFx.SurgeBurst, at, c, alpha: IsGateTwin(BlowOf(hazard).Boss) ? TwinBurst : BlowOf(hazard).Boss == ApostleId ? ApostleBurst : BlowOf(hazard).Boss == DemonKingId ? DemonBurst : soft ? Press(SoftFx) : 1);
            // The wider it is the harder it shakes; several at once count as the widest of them.
            float wide = Mathf.Clamp01((c.Form == HazardForm.Band ? hazard.Width * 2 : hazard.Size) / 10);
            if (Settings.ScreenShake)
            {
                _shake = Mathf.Max(_shake, (0.1f + 0.16f * wide) * shakes);
                if (Feel.HitStop && wide > 0.4f) _hitStop = Mathf.Max(_hitStop, 0.02f);
            }
            if (Feel.Bits && wide > 0.3f) Chips(at, Vector3.up, c.Glow, 4 + (int)(4 * wide), 26, 260);

            // Where it falls again the floor goes on burning until it does, in the colour of what comes; where it falls
            // again across the arena a light runs there.
            var ash = c;
            var (boss, _) = BlowOf(hazard);
            var ground = _client.GroundAt(hazard.Position);
            foreach (var again in AttackOf(hazard).Beats)
            {
                if (again.Of != beat.Id || !again.Repeats || !again.InPhase(_bossPhaseInView)) continue;
                float wait = again.At - beat.At;
                if (wait <= 0) continue;
                var echo = SurgeTheme.Of(boss, null).Echo;
                if (again.From == BeatFrom.Same)
                {
                    ash.Big = true;
                    ash.Progress = wait;
                    ash.Ramp = ash.Glow = echo;
                }
                else
                {
                    // Its mark shows this long after this one landed.
                    float way = wait - beat.Tell;
                    if (ground == null || way < 0.15f) continue;
                    var there = new Vector3(2 * ground.Middle.X - at.x, 2 * ground.Middle.Y - at.y, 0);
                    if (Vector3.Distance(there, at) < 1.5f || c.Form != HazardForm.Circle) continue;
                    AddBossFx(BossFx.SurgeThread, at, new BossContext { Ramp = echo, Size = Vector3.Distance(there, at) * Ppu, Dir = Mathf.Atan2(there.y - at.y, there.x - at.x) * Mathf.Rad2Deg, Progress = way });
                }
            }
            // The gate twins' floor keeps its tiles: only their own cracks are left on it (TwinScar).
            if ((IsGateTwin(boss) || boss == ApostleId) && !ash.Big) return;
            if (boss == DemonKingId) return;
            if (_ashes.Count >= MostAshes) _ashes.RemoveAt(0);
            _ashes.Add(new BossEffect { Fx = BossFx.SurgeAsh, Context = ash, At = at, Age = -0.35f });
        }

        // Draws the smouldering floor; the most pieces one of them laid.
        int DrawAshes(float deltaTime)
        {
            int most = 0;
            for (int i = _ashes.Count - 1; i >= 0; i--)
            {
                var ash = _ashes[i];
                ash.Age += deltaTime;
                _fxStamps.Clear();
                if (!BossEffects.Stamps(ash.Fx, ash.Context, ash.Age, _fxStamps))
                {
                    _ashes.RemoveAt(i);
                    continue;
                }
                most = Mathf.Max(most, Pieces(_fxStamps));
                EmitFx(ash.At, 1, null);
            }
            return most;
        }
    }
}
