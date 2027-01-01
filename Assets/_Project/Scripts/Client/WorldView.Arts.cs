using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The weapon arts on screen (Docs/Weapons.md 묶음 C): each art event (SimEventType.Art) starts its effect program
    // (SkillFx.Arts.cs), the body's motion, a shake and a sound. A beginning that lasts (a guard, a charge, an aim, a
    // thrown boomerang, an orb's well) is ended by that player's next blow or end. Nothing here decides anything.
    sealed partial class WorldView
    {
        // Each player's lasting beginning, and where a spear's rush began.
        readonly Dictionary<int, Fx> _artFx = new Dictionary<int, Fx>();
        readonly Dictionary<int, Vector3> _artFrom = new Dictionary<int, Vector3>();

        // For the playtests: arts seen (any player's), the last one and its phase.
        public int ArtsShown { get; private set; }
        public WeaponArtKind LastArt { get; private set; }
        public ArtPhase LastArtPhase { get; private set; }

        WeaponArt ArtDefinition(WeaponArtKind kind)
        {
            var kinds = _client.Loot?.WeaponKinds;
            if (kinds == null) return null;
            foreach (var weaponKind in kinds) if (weaponKind.Art?.Kind == kind) return weaponKind.Art;
            return null;
        }

        void ShowArt(SimEvent e)
        {
            var kind = World.ArtKindOf(e.Amount);
            var phase = World.ArtPhaseOf(e.Amount);
            var art = ArtDefinition(kind);
            var body = Find(e.Source);
            bool mine = e.Source == _client.PlayerId;
            ArtsShown++;
            LastArt = kind;
            LastArtPhase = phase;
            var at = new Vector3(e.Position.X, e.Position.Y, 0);

            // A boomerang's blows come while it is still going round; anything else ends what began.
            // So do a gun's rounds and the shells still on their way down.
            bool keeps = (kind == WeaponArtKind.Whirl || kind == WeaponArtKind.Volley || kind == WeaponArtKind.Bombard) && phase == ArtPhase.Strike;
            if (!keeps && phase != ArtPhase.Start && _artFx.TryGetValue(e.Source, out var going))
            {
                _fx.Remove(going);
                _artFx.Remove(e.Source);
            }
            if (phase == ArtPhase.End || art == null) return;
            if (kind == WeaponArtKind.Dash && phase == ArtPhase.Start)
            {
                _artFrom[e.Source] = at;
                return;
            }

            float px = Sprites.PixelsPerUnit;
            var context = new FxContext { Dir = e.Direction.Angle, Main = FxRamp.Steel };
            float feet = body?.Feet ?? 0;
            var origin = (body != null && kind != WeaponArtKind.Gravity && kind != WeaponArtKind.Vital && kind != WeaponArtKind.Bombard ? body.Position : at) - new Vector3(0, feet, 0);
            switch (kind)
            {
                case WeaponArtKind.Parry:
                case WeaponArtKind.Charge:
                case WeaponArtKind.Wave:
                case WeaponArtKind.Flurry:
                    context.Radius = (art.Reach + World.PlayerRadius) * px;
                    break;
                case WeaponArtKind.Bombard:
                    // On the ground where it comes down, not under a body standing there.
                    origin = at;
                    context.Radius = art.Radius * px;
                    context.Length = art.Time;
                    break;
                case WeaponArtKind.Slam:
                case WeaponArtKind.Whirl:
                case WeaponArtKind.Gravity:
                    context.Radius = art.Radius * px;
                    context.Length = art.Time;
                    break;
                case WeaponArtKind.Resound:
                    context.Radius = art.Radius * px;
                    break;
                case WeaponArtKind.Barrage:
                case WeaponArtKind.Volley:
                    context.Length = art.Time;
                    break;
                case WeaponArtKind.Dash:
                    var from = _artFrom.TryGetValue(e.Source, out var start) ? start : at;
                    _artFrom.Remove(e.Source);
                    context.Length = Vector3.Distance(from, at) * px;
                    context.Radius = art.Radius * px;
                    origin = at - new Vector3(0, feet, 0);
                    break;
                case WeaponArtKind.Backstep:
                    context.Length = art.Reach * px;
                    origin = at - new Vector3(0, feet, 0);
                    break;
                case WeaponArtKind.Pierce:
                    context.Length = phase == ArtPhase.Start ? art.Reach * px : Vector3.Distance(body?.Position ?? at, at) * px;
                    break;
            }

            if (body != null && body.Kind == BodyKind.Player)
            {
                // A gun's rounds poured out one by one, a cannon stood on end: their own motion (HeroMove.Salvo).
                bool salvo = kind == WeaponArtKind.Volley && phase == ArtPhase.Strike || kind == WeaponArtKind.Bombard;
                if (salvo && HeroArt.Has(HeroMove.Salvo, body.Gear.Style))
                {
                    if (kind == WeaponArtKind.Volley || phase == ArtPhase.Start)
                    {
                        Start(body, Motion.Own, HeroArt.SecondsOf(HeroMove.Salvo, body.Gear.Style));
                        body.OwnMove = HeroMove.Salvo;
                        body.ReloadTime = 0;
                    }
                    if (kind == WeaponArtKind.Volley) Kicked(body, e.Direction, -0.5f);
                    else if (phase == ArtPhase.Start) Kicked(body, e.Direction, -1.4f);
                }
                else if (kind == WeaponArtKind.Bombard) { }
                else if (phase == ArtPhase.Start) Cast(body);
                else if (phase == ArtPhase.Strike)
                    Start(body, kind == WeaponArtKind.Parry || kind == WeaponArtKind.Charge || kind == WeaponArtKind.Slam ? Motion.Spin : Motion.Thrust);
            }

            if (Feel.SkillFx)
            {
                // A bombardment begins in two places: at the muzzle, and where it will come down.
                bool falls = kind == WeaponArtKind.Bombard && phase == ArtPhase.Start;
                if (falls && body != null) AddFx(FxProgram.Cast, SkillFx.ArtId(kind, phase), body.Position - new Vector3(0, feet, 0), context, mine, light: 4);
                var fx = AddFx(FxProgram.Cast, falls ? SkillFx.BombardMark : SkillFx.ArtId(kind, phase), origin, context, mine, light: context.Radius / px + 2);
                if (fx != null && phase == ArtPhase.Start) _artFx[e.Source] = fx;
            }
            else if (phase == ArtPhase.Strike) AddFlash(at, Mathf.Max(0.6f, context.Radius / px), Palette.Weapons, FlashKind.Burst);

            if (mine)
            {
                float shake = phase != ArtPhase.Strike ? 0 : kind switch
                {
                    WeaponArtKind.Slam => 0.16f,
                    WeaponArtKind.Charge => 0.13f,
                    WeaponArtKind.Gravity => 0.1f,
                    WeaponArtKind.Pierce => 0.07f,
                    WeaponArtKind.Bombard => 0.12f,
                    WeaponArtKind.Volley => 0.03f,
                    WeaponArtKind.Whirl or WeaponArtKind.Barrage => 0.02f,
                    _ => 0.05f,
                };
                if (phase == ArtPhase.Blocked || phase == ArtPhase.Start && kind == WeaponArtKind.Bombard) shake = 0.08f;
                _shake = Mathf.Max(_shake, shake);
            }
            var sound = phase == ArtPhase.Start && kind == WeaponArtKind.Bombard ? Sound.CannonFire
                : phase == ArtPhase.Start ? Sound.Cast
                : phase == ArtPhase.Blocked ? Sound.Hammer
                : kind switch
                {
                    WeaponArtKind.Slam or WeaponArtKind.Gravity or WeaponArtKind.Bombard => Sound.Boom,
                    WeaponArtKind.Volley => Sound.GunShot,
                    WeaponArtKind.Charge => Sound.Heavy,
                    WeaponArtKind.Dash or WeaponArtKind.Backstep => Sound.Dash,
                    WeaponArtKind.Pierce => Sound.Twang,
                    WeaponArtKind.Wave => Sound.Nova,
                    WeaponArtKind.Vital => Sound.Crit,
                    _ => Sound.Swing,
                };
            Hear(sound, at, kind == WeaponArtKind.Whirl && phase == ArtPhase.Strike ? 0.5f : 0.9f);
            if (kind == WeaponArtKind.Bombard && phase == ArtPhase.Start) Hear(Sound.ShellFall, at, 0.7f);
        }

        // ---- a gun's and a cannon's shots (Docs/Feel.md 총과 대포) ----

        // For the playtests: shots seen let go with a flash at the muzzle, rounds and shells seen to end, loadings seen.
        public int MuzzlesShown { get; private set; }
        public int RoundsEnded { get; private set; }
        public int ReloadsShown { get; private set; }

        // How soon after a round the loading may take over from its kick; how long a cannon's art holds the feet still.
        const float KickSeconds = 0.18f, LobSeconds = 0.4f;
        // Shells further off than this (tiles) do not shake one's screen.
        const float ShellShakeRange = 6;

        // The flash at the mouth of a gun or a cannon as it is let go; false for anything else held.
        bool Muzzle(Body body, float angle)
        {
            var style = body.Gear.Style;
            if (body.Kind != BodyKind.Player || style != HeroStyle.Gun && style != HeroStyle.Cannon || !Feel.SkillFx) return false;
            // (An artillerist's own are smaller: their turrets are what has to be seen.)
            bool own = body.ClassId == "artillery", gun = style == HeroStyle.Gun;
            AddFx(own ? FxProgram.Later : FxProgram.Cast, own ? "gunnery" : gun ? SkillFx.MuzzleGun : SkillFx.MuzzleCannon, body.Position - new Vector3(0, body.Feet, 0),
                new FxContext { Dir = angle, Main = FxRamp.Steel, Mark = !own ? 0 : gun ? SkillFx.ArtyMuzzleGun : SkillFx.ArtyMuzzleCannon }, body == _self, light: gun ? 2 : 3);
            MuzzlesShown++;
            return true;
        }

        // At one's own feet while a gun's magazine is not full: the rounds left, or how far the loading has come. Full
        // and at rest it is not in the way.
        void DrawMagazine()
        {
            if (_client.Magazine == 0 || _client.IsDead || _client.LoadedRounds == _client.Magazine) return;
            Vector3 screen = _camera.WorldToScreenPoint(_self.Position + new Vector3(0, -_self.Feet - 0.3f, 0));
            if (screen.z < 0) return;
            Vector2 point = Ui.FromScreen(screen);
            SkillBar.DrawRounds(_client, new Rect(point.x - 24, point.y - 4, 48, 8));
        }

        // A round or a shell that is gone: hit something or came to the end of its way.
        void RoundGone(Vector3 at, float degrees, ShotLook look)
        {
            RoundsEnded++;
            bool shell = look == ShotLook.Shell;
            float burst = shell ? ShellBurst() : 0;
            if (Feel.SkillFx)
            {
                bool own = shell && _by == FxBy.Mine && _self.ClassId == "artillery";
                var fx = AddFx(own ? FxProgram.Later : FxProgram.Cast, own ? "gunnery" : shell ? SkillFx.ShellHit : SkillFx.BulletHit, at,
                    new FxContext { Dir = degrees * Mathf.Deg2Rad, Radius = burst * Sprites.PixelsPerUnit, Main = FxRamp.Steel, Mark = own ? SkillFx.ArtyBurst : 0 }, true, light: burst + 1);
                if (fx != null) fx.By = _by;
            }
            else if (shell) AddFlash(at, burst, Palette.Weapons, FlashKind.Burst);
            if (!shell) return;
            Hear(Sound.Boom, at, 0.55f);
            if (Vector3.Distance(at, _self.Position) <= ShellShakeRange) _shake = Mathf.Max(_shake, WeaponFeel.Of(HeroStyle.Cannon).Burst);
        }

        // How far a cannon's shell bursts (weapon_kinds.csv burst).
        float ShellBurst()
        {
            var kinds = _client.Loot?.WeaponKinds;
            if (kinds != null) foreach (var kind in kinds) if (kind.Attack.Look == ShotLook.Shell && kind.Attack.Burst > 0) return kind.Attack.Burst;
            return 1;
        }

        void ShowReload(SimEvent e)
        {
            var body = Find(e.Source);
            if (body == null || body.Kind != BodyKind.Player) return;
            body.ReloadTime = body.ReloadLength = Mathf.Max(1, e.Amount) / (float)World.TicksPerSecond;
            ReloadsShown++;
            Hear(Sound.GunReload, body.Position, body == _self ? 0.8f : 0.4f);
        }

        // Thrown back (below 0) or forward a little, as a blow's lunge.
        static void Kicked(Body body, Vec2 direction, float reach)
        {
            body.LungeTime = LungeSeconds;
            body.LungeReach = reach;
            body.Lunge = new Vector2(direction.X, direction.Y).normalized;
        }

        // The six put back, stretched over the time it takes, over the legs that walk on.
        static (HeroMove Move, int Frame, bool Blink) ReloadPose(Body body, bool moving)
        {
            float gone = body.ReloadLength - body.ReloadTime - KickSeconds;
            float into = Mathf.Clamp01(gone / Mathf.Max(0.01f, body.ReloadLength - KickSeconds)) * HeroArt.SecondsOf(HeroMove.Reload, HeroStyle.Gun);
            return (HeroMove.Reload, ArmedFrame(HeroMove.Reload, body, into, moving), false);
        }

        static int ArmedFrame(HeroMove move, Body body, float into, bool walking)
        {
            var style = body.Gear.Style;
            int frame = HeroArt.FrameAt(move, style, into);
            return walking ? HeroArt.Blended(frame, HeroArt.FrameAt(HeroMove.Walk, style, body.Walked), 0) : frame;
        }
    }
}
