using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The bosses' own effects on the screen (E6, Docs/EffectsRework.md 11): what each boss adds over the shared
    // landing (WorldView.Hazards.cs) when one of its blows falls, and what falls onto its warnings. The pieces are
    // BossEffects' (Client/Art/BossFx.cs), laid on the pool the skills' and the monsters' effects use, so all three
    // share the cap on pieces and on lights.
    sealed partial class WorldView
    {
        sealed class BossEffect
        {
            public BossFx Fx;
            public BossContext Context;
            public Vector3 At;
            public float Age;
            public float Alpha;
            // None for the bosses' own; a player's when it is their fire going off (Explode).
            public FxBy By;
        }

        readonly List<BossEffect> _bossFx = new List<BossEffect>();
        // Drawn for this frame only, gathered while the warnings are drawn (what falls onto one).
        readonly List<(BossFx Fx, BossContext Context, Vector3 At)> _bossDraws = new List<(BossFx, BossContext, Vector3)>();
        // What a staged warning was laid as (the playtest's 'warn ... <boss> <attack>').
        readonly Dictionary<int, (string Boss, string Attack)> _stagedAs = new Dictionary<int, (string, string)>();

        // The most pieces any one of the bosses' effects laid in the last frame (the playtest checks it against
        // BossEffects.Most), and how many are running.
        public int BossFxPieces { get; private set; }
        public int BossFxCount => _bossFx.Count;

        public void StageWarningAs(string boss, string attack) => _stagedAs[StagedIds + _stagedSoFar] = (boss, attack);

        // Whose blow a hazard is: the boss in view and its attack's id, or what a staged warning was laid as.
        (string Boss, string Attack) BlowOf(HazardState hazard)
        {
            if (hazard.Id >= StagedIds) return _stagedAs.TryGetValue(hazard.Id, out var staged) ? staged : (null, null);
            var attack = AttackOf(hazard);
            return attack == null ? (null, null) : (_bossInView.AttackOf(hazard.Cause).Boss.Id, attack.Id);
        }

        // The attack a blow is when it is this boss's, else null: the boss in view's, or what a staged warning was laid
        // as (the playtest's 'warn … <boss> <attack>', so the vein eater's and the knight's blows can be laid by name
        // with no boss about, F3).
        BossAttack BlowAttack(HazardState hazard, string boss)
        {
            if (hazard.Id >= StagedIds)
            {
                var (staged, id) = BlowOf(hazard);
                return staged == boss ? _client.BossAttackOf(staged, id) : null;
            }
            var attack = AttackOf(hazard);
            return attack != null && _bossInView.Id == boss ? attack : null;
        }

        // age below 0: it starts that much later.
        void AddBossFx(BossFx fx, Vector3 at, BossContext context, float age = 0, float alpha = 1)
        {
            if (_bossFx.Count >= FxMostAlive) return;
            context.Seed = ++_fxSeed & 0xFFFF;
            _bossFx.Add(new BossEffect { Fx = fx, Context = context, At = at, Age = age, Alpha = alpha, By = _by });
        }

        // What comes down onto a boss's warning while it fills, gathered here and drawn with the rest.
        void BossWarnExtras(HazardState hazard, float progress)
        {
            var (boss, attack) = BlowOf(hazard);
            if (boss == null) return;
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            SurgeWarns(hazard, progress);
            if (boss == "cave_warden") WardenWarns(hazard, progress);
            if (boss == DragonId) DragonWarns(hazard, progress);
            if (boss == HydraId) HydraWarns(hazard, progress);
            if (boss == SerpentId) SerpentWarns(hazard, progress);
            if (boss == AntlionId) AntlionWarns(hazard, progress);
            if (boss == VeinId) VeinWarns(hazard, progress);
            if (boss == SilkMotherId) SilkWarns(hazard, progress);
            if (boss == CrownWraithId) CrownWraithWarns(hazard, progress);
            // The crystal queen's rain and hail: each crystal's shadow, then the crystal itself.
            if (boss == CrystalQueenId && !QueenWarns(hazard, progress) && (attack == "crystal_rain" || attack == "shard_hail"))
                _bossDraws.Add((BossFx.ShardDrop, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Big = attack == "shard_hail", Ramp = FxRamp.Crystal }, at));
            if (boss == GeneralId) GeneralWarns(hazard, progress);
            if (boss == ColossusId) ColossusWarns(hazard, progress);
            if (boss == KyleId) KyleWarns(hazard, progress);
            if (boss == MarshalId) PlagueWarns(hazard, progress);
            // The general's fire called down where he pointed, and the volley's burning arrows.
            if (boss == "mad_general" && hazard.Beat > 0)
            {
                // The arrows of his archers' beats, over the floor they come down on.
                if (BeatOf(hazard) is BossBeat beat && GhostBeat(beat).Kind == "volley")
                    _bossDraws.Add((BossFx.GhostVolley, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Plain = true, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Seed = hazard.Id, Ramp = FxRamp.Soul }, at));
            }
            else if (boss == "mad_general" && (attack == "hellfire" || attack == "meteors"))
                _bossDraws.Add((BossFx.ShardDrop, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Count = attack == "meteors" ? 2 : 1, Ramp = FxRamp.Fire }, at));
            // The lava titan's meteors and its fire rain: a ball of fire coming down over its growing shadow.
            if (boss == "lava_titan" && !TitanWarns(hazard, progress) && (attack == "meteor" || attack == "fire_rain"))
                _bossDraws.Add((BossFx.ShardDrop, new BossContext { Size = hazard.Size * Ppu, Progress = progress, Count = 1, Ramp = FxRamp.Fire }, at));
        }

        // A few bits thrown one way in what the ramp is made of (BossFx.Cinders): what Kick's square dots were, for the
        // bosses whose effects have been reworked.
        void Chips(Vector3 at, Vector3 toward, FxRamp ramp, int count, float reach = 14, float spread = 70)
        {
            if (!Feel.Bits) return;
            AddBossFx(BossFx.Cinders, at, new BossContext { Ramp = ramp, Count = count, Size = reach, Width = spread, Dir = toward.sqrMagnitude < 1e-6f ? 90 : Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg });
        }

        // An explosion that is no skill's or attack's own effect (F2): the rework's blast in place of the old
        // one-picture burst. radius in tiles; air: up off the floor (no soot or smoke).
        void Explode(Vector3 at, float radius, FxRamp ramp, bool air = false, bool big = false)
        {
            AddBossFx(BossFx.Blast, at, new BossContext { Ramp = ramp, Size = radius * Ppu, Plain = air, Big = big });
            Explosions++;
        }

        // For the playtest: such explosions laid.
        public int Explosions { get; private set; }

        // Kick's bits in what their colour stands for (F2): stone and earth as stones, amber, ore and war fire as
        // sparks, crystal as shards, silk as wisps, sand as grains, steel as steel sparks, and a last phase's red as
        // lumps of red mist. For the bosses whose wind-ups and entrances still threw square dots.
        void Bits(Vector3 at, Vector3 toward, Color color, int count)
        {
            FxRamp ramp = color == RageColor ? FxRamp.Danger
                : color == AmberColor || color == OreColor || color == WarFireColor ? FxRamp.Fire
                : color == CrystalPink || color == PrismWhite ? FxRamp.Crystal
                : color == CrystalBlue ? FxRamp.Cold
                : color == SilkColor ? FxRamp.Spirit
                : color == SandColor ? FxRamp.Sand
                : color == SteelColor ? FxRamp.Steel
                : FxRamp.Dust;
            BitsThrown += count;
            Chips(at, toward, ramp, count, ramp == FxRamp.Danger ? 9 : 14, 80);
        }

        // For the playtest: bits thrown as pieces in place of square dots.
        public int BitsThrown { get; private set; }

        // Every piece of the bosses' effects for this frame.
        void DrawBossFx(float deltaTime)
        {
            int most = 0, first = _fxUsed;
            foreach (var draw in _bossDraws)
            {
                _fxStamps.Clear();
                BossEffects.Stamps(draw.Fx, draw.Context, Time.time, _fxStamps);
                most = Mathf.Max(most, Pieces(_fxStamps));
                CountFinisherFx(draw.Fx, _fxStamps);
                EmitFx(draw.At, 1, null, IsGreat(_bossInView?.Id) || IsTrio(_bossInView?.Id) || ReadsFeet);
            }
            _bossDraws.Clear();
            for (int i = _bossFx.Count - 1; i >= 0; i--)
            {
                var fx = _bossFx[i];
                fx.Age += deltaTime;
                if (Feel.SkillFxHold >= 0) fx.Age = Mathf.Min(fx.Age, Feel.SkillFxHold);
                _fxStamps.Clear();
                if (!BossEffects.Stamps(fx.Fx, fx.Context, fx.Age, _fxStamps))
                {
                    _bossFx.RemoveAt(i);
                    continue;
                }
                most = Mathf.Max(most, Pieces(_fxStamps));
                CountFinisherFx(fx.Fx, _fxStamps);
                int laid = _fxUsed;
                EmitInked(fx.At, fx.Alpha, null, fx.By);
                QuietHydraFx(laid, fx.Age);
            }
            most = Mathf.Max(most, DrawAshes(deltaTime));
            BossFxPieces = most;
            BossFxStrongest = StrongestFrom(first);
        }

        static int Pieces(List<FxStamp> stamps)
        {
            int count = 0;
            foreach (var stamp in stamps) if (stamp.Shape != FxShape.Light) count++;
            return count;
        }
    }
}
