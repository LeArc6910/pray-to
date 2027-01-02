using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace Game.Client
{
    // Draws what a WorldClient knows: the cave tiles, every entity as a pixel-art sprite (Art/) with a shadow and a
    // health bar, swings, hit flashes, damage numbers, skills (rings, bursts, buff auras, coloured by their tags),
    // the dark of the caves and the lights in it, and in a boss fight the telegraphed areas, projectiles, screen
    // shake and banners. Pure presentation; nothing here changes the game.
    sealed partial class WorldView : IDisposable
    {
        enum BodyKind
        {
            Player,
            Monster,
            Boss,
            Minion,
        }

        sealed class Body
        {
            public Transform Root;
            public SpriteRenderer Shape;
            // The same sprite in white over the shape, for flashes: hit, winding up, charging.
            public SpriteRenderer Glow;
            // Makes the white picture of the frame just set, when the animation leaves it until it is shown (WhiteOf).
            public System.Func<Sprite> White;
            // A player's outline and nothing inside it, over a boss's marks and dust (WorldView.BossWarns.cs, ShowRim).
            public SpriteRenderer Rim;
            public System.Func<Sprite> Edge;
            public float RimShown;
            // A boss's own outline, in what colour and until when.
            public Color RimTint;
            public float RimUntil = -1;
            // When it came up out of the floor.
            public float Plopped = -99;
            // Whose summon it is, for how strongly it is drawn (WorldView.FxInk.cs).
            public FxBy By;
            // A druid's form (DruidForms; 0 a person): drawn as the beast's own body (DruidFormArt).
            public int Form;
            // Which body of theirs is on screen and what the beast does (WorldView.Beast.cs); null for who never shifted.
            public BeastBody Beast;
            public SpriteRenderer Shadow;
            // When a boss's swing was last heard (HearSwing).
            public float SwungAt = -10;
            // What a player holds to the mouth (a bottle, food), drawn at the hand while they drink; and the weapon
            // in hand, which is part of the body's own picture (HeroArt), with its kind and colours.
            public SpriteRenderer Weapon;
            public ItemBase Held;
            public ItemBase HeldShield;
            // The element on that weapon (Item.Enchant), which lights it.
            public SkillTag HeldEnchant;
            public HeroGear Gear = HeroGear.None;
            public string GearShown;
            public SpriteRenderer Swing;
            public SpriteRenderer HealthBack;
            public SpriteRenderer HealthFill;
            // A ring while a buff runs, in the buff's colour.
            public SpriteRenderer Aura;
            // The flame under a monster or boss with burn stacks; made the first time it burns.
            public SpriteRenderer Burn;
            // Sparks over a monster or boss that is 감전 or 마비; made the first time lightning marks it.
            public SpriteRenderer Shock;
            // Over the head of an afraid monster (a "!" and cold sweat) or a slowed boss (an hourglass of ice).
            public SpriteRenderer Daunt;
            // What poison, darkness and light left on it (ShowElementMarks).
            public SpriteRenderer[] Afflicted;
            public SpriteRenderer Mark;
            // A summon's share of health last frame and when its hurt sound last played.
            public float MinionShare;
            public float MinionHurtAt;
            public SpriteRenderer Bubble;
            public SpriteRenderer Halo;
            public SpriteRenderer Grace;
            // Sizes of the swing and the buff ring, in pixels (EffectArt).
            public int SwingDiameter;
            public int AuraDiameter;
            public BodyKind Kind;
            // How a boss takes each element (its sheet's resist).
            public ElementResists Takes;
            // The entity it draws (0 the player's own).
            public int EntityId;
            public string Id;
            // A player's tunic, a monster's sheet colour, the boss's stone.
            public Rgba Color;
            // A player's look (CharacterLook, Docs/TitleRework.md): their own hair, skin and clothes. Null while it is not
            // known (another player before the host's roster has carried it): then the tunic above, as before looks.
            public CharacterLook? Style;
            // The look the picture was last drawn in (its Packed plus one, 0 for the tunic).
            public uint StyleShown;
            public int Seed;
            public float Diameter;
            // How far below its centre it stands, and how far above its centre the top of its sprite is.
            public float Feet;
            public float Top;
            public float SwingTime;
            public float FlashTime;
            // A short lunge toward each attack: time left and which way.
            public float LungeTime;
            public Vector2 Lunge;
            // How far the lunge goes, in lunges (a finisher goes twice as far).
            public float LungeReach = 1;
            // Knocked back by a blow: time left and which way, and how far (in lunges).
            public float KnockTime;
            // Afraid (광기의 함성, W1 R4 뒤): the body shakes a pixel side to side.
            public bool Trembling;
            public Vector2 Knock;
            public float KnockReach = 1;
            // The step of a player's basic attack combo (World.ComboStepOf) and how long its strike pose lasts.
            public int Combo;
            public float StrikeLength;
            // A player's poses (CreatureArt.Pose): time left in a strike, a cast and a flinch.
            public float StrikeTime;
            // When its bow last let an arrow go (Time.time).
            public float LetGoAt = -9;
            public float CastTime;
            // A gun being loaded (SimEventType.Reload): how much of it is left and how long it takes in all.
            public float ReloadTime, ReloadLength;
            // A motion of the player's own (2026-11-09): drinking, a skill thrown forward or round; its time left and
            // length, and what is in hand.
            public Motion Motion;
            public HeroMove OwnMove;
            // Whose skills they use, for how they stand and what they wear (HeroArt.Skills.cs): a player seen for the
            // first time is of no class until they use a skill. The gear with what the class wears, made once.
            public string ClassId;
            public HeroGear Worn;
            public string WornBy, WornKey;
            // At ease: the weapon put up a while after the last blow, or by a motion that ends so. How long since
            // they were last busy, and what is left of the motion that puts it up.
            public bool AtEase = true;
            public float Idle, EaseTime;
            // Which of the eight ways they were last drawn (-1: not yet), and the step that brings them round to a new one.
            public int Sector = -1;
            public HeroMove TurnMove;
            public float TurnTime;
            public float MotionTime;
            public float MotionLength;
            public Sprite Holding;
            // How long a cast lasts; how long a player has been down (under 0: on their feet) and how much of getting
            // up again is left.
            public float CastLength;
            public float DownTime = -1;
            public float RiseTime;
            // A boss's state as the snapshots say, for its pose; a monster's likewise.
            // A monster that fights from the sheet (WorldView.MonsterFx.cs): its colours, the attack it is on, when (by
            // the host's clock) and where its wind-up began and which way it faced, and how long that wind-up is.
            public bool MobLooked;
            public MobLook MobKind;
            public bool MobBuried;
            public Vector3 MobLast;
            public FxRamp MobRamp;
            public uint MobTint;
            public MonsterAttack MobAttack;
            public EnemyState MobState;
            public bool MobWinding;
            public double MobSince;
            public float MobElapsed;
            public float MobTelegraph;
            public Vec2 MobDir;
            public Vec2 MobAt;
            // A field elite (World.Elites.cs): its rank and affixes, and the name and affix line over its head.
            public EliteRank Elite;
            public RiftAffix Affixes;
            public string EliteName;
            public string EliteLine;
            public BossState BossState;
            // The attack a boss is on, when it took it up (or changed state) and its phase; the warning sign over it
            // and, for the vein eater, the mound it runs under the floor and when it last threw up dust
            // (WorldView.Bosses.cs).
            public BossAttack BossAttack;
            public float BossSince;
            // Worn out by its finisher (BossTired): the last attack it was on, when it was stunned last and till when, how
            // long it is worn out for, and whether it was down already when that began.
            public BossAttack BossTook;
            public float StunnedAt = -99, StunnedTill = -99;
            public float TiredFor = World.GroggySeconds;
            public bool TiredLay;
            public int TiredBreaths;
            // Its entrance (WorldView.Entrance.cs): whether it has a motion of its own, the short way or the whole, how
            // long it takes, the frame of it shown (-1 asleep) and the last frame whose sounds and dust were made.
            public bool OwnEntrance;
            public bool EntersAgain;
            public float EnterSeconds = 1;
            public int EnterFrame = -1;
            // When the mad general's war drum beats next (WorldView.General.cs).
            public float DrumAt;
            public int EnterCue = -1;
            // Winding up straight out of a charge to charge again (a chain of dashes), in less time.
            public bool BossAgain;
            public int BossPhase;
            // R1b (WorldView.Cues.cs): when the host last told of a late blow or the noto counter coming (SimEventType.Cue),
            // whether the counter was struck this stance, and the sign over it (the blossom, a colour).
            public float CueAt = -1;
            public bool Countered;
            public SpriteRenderer Badge;
            public SpriteRenderer Sign;
            public SpriteRenderer Mound;
            public float DustAt;
            // The samurai dashing, and where the dash began (WorldView.Bosses.cs).
            public bool Dashing;
            public Vector3 DashFrom;
            // Its blade has clicked home after the last cut.
            public bool Clicked;
            // When it last left an afterimage, how many it has left (they take turns in colour), and whether it has
            // vanished in petals for a flash step.
            public float EchoAt;
            public int Echoes;
            public bool Vanished;
            // Where its last afterimage was left (they are spaced by distance, not by time), and whether it is leaving
            // them now; where the mouth of its scabbard is from its middle; and whether the guard has glinted before
            // this draw.
            public Vector3 EchoFrom;
            public bool Echoing;
            public Vector3 Hip;
            public bool Glinted;
            // The black knight's last walking frame, for a thud as each foot comes down (WorldView.Knight.cs).
            public int KnightStep = -1;
            // The silk mother (WorldView.Spider.cs): its last walking frame, for the tick of its feet; where its mouth and
            // spinnerets are from its middle in the frame it shows; how see-through it is (gone up its thread); which
            // state's first and late cues have played; the picture of it coming down its thread, the thread and the
            // shadow under it; and its hurt time last frame, to tell a fresh blow.
            public int SpiderStep = -1;
            public Vector3 SpiderMouth;
            public Vector3 SpiderSpinneret;
            public float SpiderAlpha = 1;
            public float CueSince = -1;
            public bool CueLate;
            public SpriteRenderer Dropper;
            public SpriteRenderer DropThread;
            public SpriteRenderer DropShadow;
            public float SpiderHurt;
            // How many times it has let its threads go in this plucking.
            public int Twangs;
            public EnemyState EnemyState;
            // When a monster may cry out again on noticing someone, and where another player was last frame and how
            // far they have walked since their last step (2026-11-09, sounds).
            public float CryAt;
            public Vector3 LastStep;
            public float Stride;
            // A player lying in their bed (World.Sleep): "Zz" over them.
            public bool Sleeping;
            public float HurtTime;
            public Vector3 Position;
            public Vector3 LastPosition;
            // How far from its true place it is drawn, while the eye is carried over a jump of the player's own (SelfGlide);
            // what follows a body on the screen goes by Shown, what is reckoned from it by Position.
            public Vector3 Slide;
            public Vector3 Shown => Position + Slide;
            // The way a player's roll goes, while its motion plays (Motion.Roll).
            public Vec2 RollWay;
            // The way it faced when last placed (the buffs' cues sit at the weapon hand, WorldView.SkillFx).
            public Vec2 Faced;
            public float Walked;
            public int Frame = -1;
            public string Name;
        }

        sealed class Drop
        {
            // Kept back while the boss it fell from is still falling.
            public bool Hidden;
            public SpriteRenderer Renderer;
            public SpriteRenderer Glow;
            // A core's light standing over it.
            public SpriteRenderer Beam;
            public Vector3 Position;
            public string Name;
            public Color Color;
        }

        sealed class Mark
        {
            public Transform Root;
            public SpriteRenderer Edge;
            public SpriteRenderer Fill;
            public HazardState State;
            // A rock falling onto it from the roof (the vein eater's cave-in, WorldView.Bosses.cs).
            public SpriteRenderer Rock;
            // A monster's trap, once it has been heard arming (WorldView.MonsterFx.cs).
            public bool Armed;
            // A warning is one picture of its shape, drawn again as it fills (WorldView.Hazards.cs); an ordinary
            // monster's too (E5), made anew when the shape under its id changes (WarnKey).
            public ShapeLayer Warn;
            public long WarnKey;
        }

        // A player's pet (Pets.cs): its monster drawn small, trotting after them a little behind, hopping or bobbing.
        sealed class PetBody
        {
            public SpriteRenderer Renderer;
            public PetDefinition Pet;
            public Vector3 Position;
            public bool Left;
        }

        readonly Dictionary<int, PetBody> _pets = new Dictionary<int, PetBody>();
        const float PetScale = 0.6f;

        void DrawPet(int owner, Body body, PetDefinition pet, float deltaTime)
        {
            _pets.TryGetValue(owner, out var shown);
            if (pet == null || body == null)
            {
                if (shown != null) Object.Destroy(shown.Renderer.gameObject);
                _pets.Remove(owner);
                return;
            }
            if (shown == null || shown.Pet != pet)
            {
                if (shown != null) Object.Destroy(shown.Renderer.gameObject);
                shown = new PetBody { Renderer = Renderer(_root.transform, "Pet", null, Color.white), Pet = pet, Position = body.Position };
                shown.Renderer.transform.localScale = Vector3.one * PetScale;
                _pets[owner] = shown;
            }
            // Behind and beside its player, catching up smoothly; it faces the way it is going.
            var target = body.Position + new Vector3(shown.Left ? 0.75f : -0.75f, -0.15f, 0);
            var before = shown.Position;
            shown.Position = Vector3.Lerp(shown.Position, target, 1 - Mathf.Exp(-5 * deltaTime));
            float moved = shown.Position.x - before.x;
            if (Mathf.Abs(moved) > 0.002f) shown.Left = moved < 0;
            bool moving = (shown.Position - before).sqrMagnitude > 0.00001f;
            bool flies = pet.Look.Contains("bat") || pet.Look.Contains("wisp");
            float lift = flies ? 0.35f + 0.06f * Mathf.Sin(Time.time * 5 + owner) : moving ? Mathf.Abs(Mathf.Sin(Time.time * 12)) * 0.08f : 0;
            int frame = Mathf.FloorToInt(Time.time * (moving ? 6 : 3)) % CreatureArt.IdleFrames;
            var look = _client.MonsterKinds?.Monsters.FirstOrDefault(m => m.Id == pet.Look);
            var color = look != null && ColorUtility.TryParseHtmlString(look.Color, out var parsed) ? Sprites.ToRgba(parsed) : SlimeColor;
            string key = $"Pet/{pet.Look}/{frame}";
            shown.Renderer.sprite = Sprites.Standing(key, () => CreatureArt.Monster(pet.Look, color, frame));
            shown.Renderer.flipX = shown.Left;
            shown.Renderer.transform.localPosition = shown.Position + new Vector3(0, lift, 0);
            shown.Renderer.sortingOrder = FootOrder(shown.Position.y);
        }

        // Telegraphs just gone, by id, for the blast drawn when the boss's Impact for them comes (HazardLanded).
        readonly Dictionary<int, (HazardState State, float Time)> _landed = new Dictionary<int, (HazardState, float)>();

        // A skill's ring or burst, growing and fading out where it happened.
        sealed class Flash
        {
            public SpriteRenderer Renderer;
            public FlashKind Kind;
            public int Diameter;
            public float Age;
            public float Life;
            public Color Color;
            public FxBy By;
        }

        // What a flash looks like: a pixel effect from EffectArt, run frame by frame.
        enum FlashKind
        {
            // A blast: skill bursts, dust, splashes.
            Burst,
            // A ring opening out: novas, summons, a harvest.
            Ring,
            // Sparkles rising: healing, food, buffs.
            Sparkles,
            // A star where a blow lands.
            Impact,
            // Blades of light whirling round: spinning strikes and ice storms.
            Vortex,
        }

        // A bit flying off something that died, fading as it slows.
        sealed class Bit
        {
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Age;
            public Color Color;
            public float Life = BitSeconds;
            // How fast it slows; a petal (2026-11-12, the samurai) slows less, is blown down and aside, sways, turns
            // over and over (its width shrinking and growing), and stays bright until late in its life.
            public float Drag = 6;
            public Vector3 Fall;
            public float Sway;
            public float Spin;
            public float Phase;
            public bool Tumble;
            public bool LateFade;
            // The line of a cut (2026-11-13, the samurai) stays whole a moment and then closes to nothing across its
            // width, from the size it was made at.
            public bool Thin;
            public Vector3 Scale;
        }

        // Where a body was and what colour it was, kept for the frame it is removed in: its death event comes after.
        readonly struct Departed
        {
            public Departed(Vector3 position, Color color, BodyKind kind, string id)
            {
                Position = position;
                Color = color;
                Kind = kind;
                Id = id;
            }

            public Vector3 Position { get; }
            public Color Color { get; }
            public BodyKind Kind { get; }
            // Which boss it was: by the time its death is shown nothing is left in view to say so.
            public string Id { get; }
        }

        sealed class Floating
        {
            public Vector3 Position;
            public string Text;
            public Color Color;
            public float Age;
            // A crit's or a finisher's number, drawn larger (2026-11-19).
            public bool Big;
            // A resisted hit's number, drawn smaller (Docs/ElementRework.md 4.3).
            public bool Small;
            // A skill's name goes with its effects (WorldView.FxInk.cs); None for words and numbers that tell something.
            public FxBy By;
            // A damage number (E7, WorldView.HitFx.cs): the body it came off, its place among that body's numbers
            // and which way the blow went (-1 to 1 across the screen).
            public bool Number;
            public int Target;
            public int Slot;
            public float Side;
        }

        const float SwingSeconds = 0.15f;
        // 0.08 s (2026-11-19, the hit-feel short the person sent: a white flash of 0.05~0.1 s; it was 0.12).
        const float FlashSeconds = 0.08f;
        const float FloatSeconds = 0.8f;
        const float BannerSeconds = 2.2f;
        const float FlashLife = 0.35f;
        const float LungeSeconds = 0.14f;
        // How long a monster or a boss holds its strike pose.
        const float StrikeSeconds = 0.24f;
        // How long a player's motions last is their pictures' own time (HeroArt).
        static float DrinkSeconds => HeroArt.SecondsOf(HeroMove.Drink, HeroWeapon.None);

        enum Motion
        {
            None,
            Drink,
            Thrust,
            Spin,
            // The dodge roll (HeroMove.Roll): drawn the way it goes (Body.RollWay) whichever way they aim.
            Roll,
            // A class's own motion for a skill (Body.OwnMove, HeroArt.Skills.cs).
            Own,
        }

        // The eight ways a player looks, from facing right and turning counterclockwise: right, up-right, up, up-left,
        // left, down-left, down, down-right. Left-facing ones are right-facing pictures flipped.
        static readonly (Look Look, bool Left)[] Sectors =
        {
            (Look.Side, false), (Look.UpSide, false), (Look.Up, false), (Look.UpSide, true),
            (Look.Side, true), (Look.DownSide, true), (Look.Down, false), (Look.DownSide, false),
        };

        // A boss's views for the same eight ways (CreatureArt.BossView).
        static readonly (BossView View, bool Left)[] BossSectors =
        {
            (BossView.Side, false), (BossView.BackSide, false), (BossView.Back, false), (BossView.BackSide, true),
            (BossView.Side, true), (BossView.FrontSide, true), (BossView.Front, false), (BossView.FrontSide, false),
        };

        static int SectorOf(Vec2 facing) =>
            facing.LengthSquared < 1e-6f ? 6 : (Mathf.RoundToInt(Mathf.Atan2(facing.Y, facing.X) / (Mathf.PI / 4)) % 8 + 8) % 8;

        static void Start(Body body, Motion motion, float seconds)
        {
            body.Motion = motion;
            body.MotionTime = seconds;
            body.MotionLength = seconds;
            body.StrikeTime = 0;
        }

        // A motion of the hero's for as long as its picture takes with what they hold.
        static void Start(Body body, Motion motion) =>
            Start(body, motion, HeroArt.SecondsOf(motion == Motion.Spin ? HeroMove.Spread : motion == Motion.Drink ? HeroMove.Drink : HeroMove.Thrust, body.Gear.Kind));

        static void Cast(Body body)
        {
            body.CastLength = body.Kind == BodyKind.Player ? HeroArt.SecondsOf(HeroMove.Cast, body.Gear.Kind) : 0.3f;
            body.CastTime = body.CastLength;
        }
        const float HurtSeconds = 0.25f;
        // How long a struck body stays squashed, and what one pixel of a 16-pixel body is as a share of it.
        const float SquashSeconds = 0.1f;
        const float OnePixel = 1f / 16;
        // Hit feel: how long a struck body is knocked back, how long a heavy blow of one's own holds the picture still
        // (hit-stop), and how long the screen's edges glow red when one is hurt.
        const float KnockSeconds = 0.12f;
        // A crit or a finisher holds the picture 0.09 s, any other blow of one's own 0.04 s, a boss's last blow 0.22 s
        // (2026-11-19, the hit-feel short: 0.05~0.15 s, past 0.3 it stutters; were 0.06 and none).
        const float HitStopSeconds = 0.09f;
        const float LightStopSeconds = 0.04f;
        const float LastBlowStopSeconds = 0.22f;
        const float HurtGlowSeconds = 0.4f;
        static readonly Color ImpactWhite = new Color(1, 1, 1, 0.95f);
        static readonly Color ImpactGold = new Color(1f, 0.85f, 0.3f, 0.95f);
        static readonly Color ImpactRed = new Color(1f, 0.35f, 0.3f, 0.95f);
        // A standing player breathes at their picture's own pace (HeroArt) and blinks for BlinkSeconds every BlinkEvery.
        const float BlinkEvery = 3.4f;
        const float BlinkSeconds = 0.13f;
        // How far a body leans into an attack, in tiles (two pixels).
        const float LungeDistance = 2f / Sprites.PixelsPerUnit;
        const float BitSeconds = 0.5f;
        const int BitsPerDeath = 10;
        // Impacts further away than this do not shake the screen.
        const float ShakeRange = 16;
        // The dark is a square of at least this many tiles around the camera, and wider when the view is (a very wide
        // window). It covers what stands in the world; projectiles, telegraphs and skill effects are drawn over it so
        // they show in the dark.
        const int DarkSize = 64;
        const int DarkOrder = 15000;

        // The tile a [놓기] would build on (World.PlaceAhead), framed while ShowTarget (the bag open, or the pointer on
        // a quick slot that builds or plants; 2026-11-09): white and breathing on open floor, red where it cannot
        // go. Over the dark, so it shows in an unlit cave.
        public bool ShowTarget { get; set; }

        SpriteRenderer _target;
        // The frame marks the tile ground work acts on rather than where a thing would be put (GameRoot sets it from
        // what the pointer is over).
        public bool TargetSoil { get; set; }
        // How many tiles each way the thing pointed at takes (a big machine 2, 2026-11-09): the frame covers them all.
        public int TargetSize { get; set; } = 1;

        void DrawTarget()
        {
            if (_target == null)
            {
                _target = Renderer(_root.transform, "Target", Sprites.Centered("fx/target", EffectArt.TargetFrame), Color.white);
                _target.sortingOrder = DarkOrder + 5;
            }
            _target.enabled = ShowTarget && _client.Map != null && !_client.IsDead;
            if (!_target.enabled) return;
            // Where the action pointed at works: a thing put down goes on the first tile clear of the body, ground work
            // (planting, watering, tilling, fertilizing, laying a floor) is on the tile right ahead.
            var (x, y) = TargetSoil ? World.TileAhead(_client.Position, _client.Facing) : World.PlaceAhead(_client.Position, _client.Facing);
            var map = _client.Map;
            int size = TargetSoil ? 1 : Mathf.Max(1, TargetSize);
            if (size > 1) (x, y) = World.BigOrigin(x, y, _client.Facing, size);
            bool open = World.Footprint(x, y, size).All(t => _client.CanBuildAt(t.X, t.Y) && TileMap.IsGround(map[t.X, t.Y]));
            _target.transform.localPosition = new Vector3(x + size / 2f, y + size / 2f, 0);
            _target.transform.localScale = new Vector3(size, size, 1);
            _target.color = open ? new Color(1, 1, 1, 0.6f + 0.25f * Mathf.Sin(Time.time * 4)) : new Color(1, 0.35f, 0.3f, 0.8f);
        }

        // How far a glowing shot lights its way.
        const float ShotLight = 2.2f;
        // A summoned spirit glows a little in its colour.
        const float MinionLight = 3f;

        // Tunics: blue for you, and a colour per player for the others so they can be told apart.
        internal static readonly Rgba SelfTunic = Rgba.Hex("#3F7FD8");
        static readonly Rgba[] OtherTunics = { Rgba.Hex("#4DB06A"), Rgba.Hex("#E08A3C"), Rgba.Hex("#A070DC"), Rgba.Hex("#3CB8B0") };
        static readonly Rgba SlimeColor = Rgba.Hex("#8CD94D");
        static readonly Rgba BossColor = new Rgba(158, 143, 128);
        static readonly Color DormantTint = new Color(0.6f, 0.6f, 0.62f);
        static readonly Color WindupColor = new Color(1f, 0.3f, 0.2f);
        static readonly Color ChargeColor = new Color(1f, 0.6f, 0.2f);
        static readonly Color ManaColor = new Color(0.45f, 0.65f, 1f);
        static readonly Color DeadColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
        static readonly Color DownColor = new Color(0.62f, 0.62f, 0.66f, 0.9f);
        static readonly Color DangerColor = new Color(1f, 0.25f, 0.2f);
        static readonly Color PathColor = new Color(1f, 0.85f, 0.3f);
        // A shared circle: gold, to say "stand in it together".
        static readonly Color ShareColor = new Color(1f, 0.8f, 0.2f);
        static readonly Color BlastColor = new Color(1f, 0.45f, 0.25f, 0.95f);
        static readonly Color ProjectileColor = new Color(1f, 0.6f, 0.25f);
        static readonly Color HitFlash = new Color(1, 1, 1, 0.85f);

        readonly WorldClient _client;
        readonly Camera _camera;
        readonly GameObject _root;
        readonly Body _self;
        readonly Dictionary<int, Body> _others = new Dictionary<int, Body>();
        readonly Dictionary<int, Mark> _marks = new Dictionary<int, Mark>();
        readonly Dictionary<int, SpriteRenderer> _projectiles = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, Drop> _drops = new Dictionary<int, Drop>();
        // A felled boss's empty place (BE5, World.BossCall): a faint ring in its arena's middle, bright while called.
        readonly Dictionary<int, (SpriteRenderer Ring, Vector3 Position, string Name)> _callSpots = new Dictionary<int, (SpriteRenderer, Vector3, string)>();
        static readonly Color CallSpotColor = new Color(0.72f, 0.6f, 1f);
        readonly Dictionary<int, (BossState State, int Phase, string Name)> _bossesSeen = new Dictionary<int, (BossState, int, string)>();
        // Each boss seen awake by its id, for its last word as it falls (WorldView.Entrance.cs BossFallWords).
        readonly Dictionary<int, BossDefinition> _bossKinds = new Dictionary<int, BossDefinition>();
        readonly List<Floating> _floating = new List<Floating>();
        readonly List<Flash> _flashes = new List<Flash>();
        readonly List<Bit> _bits = new List<Bit>();
        readonly Dictionary<int, Departed> _departed = new Dictionary<int, Departed>();
        // Which skill slots of each other player have a buff running, from their snapshot state.
        readonly Dictionary<int, byte> _buffBits = new Dictionary<int, byte>();
        readonly Dictionary<int, SpriteRenderer> _crops = new Dictionary<int, SpriteRenderer>();
        // What last grew on each tile, kept after it is reaped, for the harvest's sound (Recordings.HarvestName).
        readonly Dictionary<int, string> _cropAt = new Dictionary<int, string>();
        // Cracks over rock that has taken hits, by tile, until it breaks or changes.
        readonly Dictionary<int, SpriteRenderer> _cracks = new Dictionary<int, SpriteRenderer>();
        // Each player's float on the water while they fish, by player id.
        readonly Dictionary<int, SpriteRenderer> _bobbers = new Dictionary<int, SpriteRenderer>();
        // Per machine tile: the part that shows which way it faces (a drill's bit, a smelter's arrow, a conveyor's
        // moving belt), and the icon of what a conveyor carries.
        readonly Dictionary<int, (TileType Kind, SpriteRenderer Part, SpriteRenderer Load)> _machines =
            new Dictionary<int, (TileType, SpriteRenderer, SpriteRenderer)>();
        Tilemap _ground;
        Tilemap _corners;
        // The floor under things (PropArt.Underlay): a place's floor, or paving round it, between ground and objects.
        Tilemap _underlay;
        Tilemap _objects;
        // Marks laid over the floor bigger than a tile: the waypoints' magic circles (WaypointArt).
        Tilemap _circles;
        LightMap _lightMap;
        readonly List<LightSource> _lights = new List<LightSource>();
        readonly WorldLights _worldLights;
        System.Func<int, int, Biome> _biomeAt;
        Func<int, int, Rgba?> _gateColors;
        IReadOnlyList<DungeonGate> _gateColorsFor;
        int _gateColorsEnding;
        readonly Func<int, int, float> _arenaGlow;
        readonly Func<int, int, Rgba> _biomeTint;
        Texture2D _darkTexture;
        Color32[] _darkPixels;
        SpriteRenderer _dark;
        readonly HashSet<int> _seen = new HashSet<int>();
        readonly List<int> _gone = new List<int>();
        // The camera rides on the player's own body as it is drawn (_glide), with no lag of its own: a roll's or a dash's
        // end is the view's end too. Only the look aside to a boss (_look) comes and goes softly.
        Vector3 _cameraTarget;
        Vector3 _look;
        readonly SelfGlide _glide = new SelfGlide();
        Vec2 _seenAt;
        float _stillFor;
        // The longest the view has gone on after the player stood still, in seconds, since it was last set to 0 (Playtest).
        public float ViewLate { get; set; }
        bool _wasHeld;
        float _shake;
        float _hitStop;
        // How many of the player's own rolls the screen has begun (WorldClient.Rolls).
        int _rollsShown;
        // Rolls begun on screen and blows that went through a roller, since the session began (for the playtests).
        public int RollsShown { get; private set; }
        public int DodgesShown { get; private set; }
        // For the playtests: numbers drawn grey because a guard turned the blow.
        public int GuardedNumbersShown { get; private set; }
        int _guardedId;
        float _guardedAt = -1f;
        const float GuardedWindow = 0.25f;
        static readonly Color GuardedColor = new Color(0.62f, 0.64f, 0.68f);
        float _hurtGlow;
        float _hurtGlowStrength;
        Texture2D _vignette;
        // How far the player has walked since their last footstep.
        float _stride;
        // About two steps a second at a walk (2026-11-11: at 0.6 the steps came eight a second, a rattle).
        const float StepLength = 1.15f;
        // When the "곡괭이가 필요하다" reminder may show again.
        float _pickaxeHintAt;
        string _banner = "";
        float _bannerAge = BannerSeconds;
        // Banners that came while another was still fresh: a boss's fall and the level it gave land in the same
        // moment, and the second would hide the first at once. Each shows at least BannerTurnSeconds, then the next.
        readonly Queue<string> _bannerQueue = new Queue<string>();
        const float BannerTurnSeconds = 1.3f;
        GUIStyle _labelStyle;
        GUIStyle _bannerStyle;

        public WorldView(WorldClient client, Camera camera)
        {
            _client = client;
            _camera = camera;
            _root = new GameObject("World");
            BuildTiles(client);
            AddLight();
            _worldLights = new WorldLights(client.Tiles);
            _gateColorsFor = null;
            // The arenas are always dimly lit; the mushroom forest and the lava fields glow a little of themselves.
            var arenas = WorldLights.ArenaAmbient(client.ArenaShapes);
            _arenaGlow = (x, y) => Mathf.Max(arenas(x, y), UnderKylesSky(x, y) ? KyleSkyGlow : UnderApostleSky(x, y) ? ApostleSkyGlow : WorldLights.BiomeGlow(client.Biomes[x, y]));
            // The biome's light colour (묶음 B1a), but in an arena, whose own glow is plain.
            // The crystal cave's breathes and the lake's wavers (묶음 B3a); still with 움직임: 줄이기.
            _biomeTint = (x, y) => arenas(x, y) > 0 ? Rgba.Clear : UnderKylesSky(x, y) ? KyleSkyTint : UnderApostleSky(x, y) ? ApostleSkyTint : WorldLights.BiomeTint(client.Biomes[x, y], Settings.ReduceMotion ? 0 : Time.time, x, y);
            BuildDark(DarkSize);
            _self = MakeBody(BodyKind.Player, "나", 0, World.PlayerRadius, SelfTunic);
            var start = client.Position;
            _cameraTarget = new Vector3(start.X, start.Y, _camera.transform.position.z);
            _camera.transform.position = _cameraTarget;
        }

        // The awake boss on screen, for the health bar at the top.
        public EntityView? ActiveBoss { get; private set; }
        // The second of a pair (EB1, bosses.csv twin): the fight goes by the first, and by the second only when the
        // first is out of view.
        public EntityView? ActiveTwin { get; private set; }

        // A fight is on (for the music, 2026-11-09): a monster within CombatReach chasing, winding up, striking or
        // charging, or the player just hurt or hitting something; it stays on CombatHold seconds after the last of that.
        public bool InCombat => Time.time < _combatUntil;
        // The id of a boss on screen, awake or not.
        public string BossInSight { get; private set; }
        const float CombatReach = 10;
        const float CombatHold = 5;
        float _combatUntil = -1;

        public void Render(float tickFraction, float deltaTime)
        {
            _hurtGlow = Mathf.Max(0, _hurtGlow - deltaTime);
            // A heavy blow of one's own holds the picture still for a moment (hit-stop); the world goes on underneath and
            // the events wait. Off with screen shake.
            // One's own roll begins on the screen the tick it is pressed (WorldClient.Step): it is not held up by a
            // hit-stop, and the host's word of it (Rolled) is not waited for.
            bool rolled = _client.Rolls != _rollsShown;
            _rollsShown = _client.Rolls;
            if (rolled) _hitStop = 0;
            if (_hitStop > 0 && Settings.ScreenShake && Feel.HitStop)
            {
                _hitStop -= deltaTime;
                _shake *= Mathf.Exp(-10 * deltaTime);
                _camera.transform.position = _cameraTarget + (Vector3)(UnityEngine.Random.insideUnitCircle * _shake);
                _wasHeld = true;
                return;
            }
            _hitStop = 0;
            var selfPosition = Vec2.Lerp(_client.PreviousPosition, _client.Position, Mathf.Clamp01(tickFraction));
            // Coming out of a hit-stop the body has gone on underneath: that is caught up as a jump is.
            _glide.Step(selfPosition, _client.Corrections, deltaTime, _wasHeld);
            _wasHeld = false;
            _self.Slide = new Vector3(_glide.Offset.X, _glide.Offset.Y, 0);
            // Orders this frame are counted from near the player (FootOrder).
            SetDepthOrigin(selfPosition.Y);
            var (selfTint, selfGlow) = StatusLook(_client.SelfStatus, Color.white, Color.clear);
            if (_client.SelfHidden) selfTint = HiddenLook(selfTint);
            _self.Form = _client.SelfForm;
            _self.Root.transform.localScale = _client.Swallowed ? Vector3.zero : Vector3.one;
            if (rolled)
            {
                StartRoll(_self, _client.RollDirection, _client.PreviousPosition, _client.PlayerId,
                    World.RollSlow((_client.SelfStatus & StatusBits.Chilled) != 0, (_client.SelfStatus & StatusBits.Snared) != 0));
            }
            Place(_self, selfPosition, _client.Facing, _client.Health, _client.MaxHealth, selfTint, selfGlow, deltaTime,
                weapon: _client.Equipment[ItemSlot.Weapon]?.Base, shield: _client.Equipment[ItemSlot.Shield]?.Base,
                enchant: _client.Equipment[ItemSlot.Weapon]?.Enchant ?? SkillTag.None);
            _self.Name = _client.Name;
            _self.Style = _client.Look;
            _self.ClassId = _client.Classes.Count > 0 ? _client.Classes[0].Id : null;
            _self.Sleeping = _client.Sleeping;
            DrawPet(_client.PlayerId, _self, _client.Pet, deltaTime);
            ShowHoly(_self, _client.PlayerId, _client.SelfHolyShielded, _client.SelfAngel, _client.SelfGraced);
            ShowSnare();
            Footsteps(_self.Position - _self.LastPosition);
            StreamChunks(_self.Position);
            int selfBuffs = 0;
            for (int slot = 0; slot < _client.Skills.Count; slot++)
            {
                if (_client.BuffLeft(slot) > 0) selfBuffs |= 1 << slot;
            }
            ShowAura(_self, _client.PlayerId, selfBuffs);

            _rendered = 1;
            DrawEntities(deltaTime);
            UpdateFinisher(deltaTime);
            _rendered = 2;
            DrawCrops();
            DrawMachines();
            DrawPeople();
            SpreadPeople();
            DrawStoryPeople();
            DrawTownsfolk();
            GlintSpots(deltaTime);
            DrawStanding(deltaTime);
            DrawAmbience(deltaTime);
            AnnouncePlace();
            DrawChickens();
            SwingDoors();
            DrawMarks();
            DrawArenaGround();
            DrawWards();
            DrawStanding();
            DrawPois(deltaTime);
            DrawTravel(deltaTime);
            _rendered = 3;
            BeginSkillFx();
            DrawProjectiles(deltaTime);
            DrawTarget();

            foreach (var e in _client.TakeEvents()) Show(e);
            _rendered = 4;
            UpdateFlashes(deltaTime);
            UpdateBlasts(deltaTime);
            DrawMonsterFx(deltaTime);
            DrawGhosts();
            DrawBossFx(deltaTime);
            UpdateSkillFx(deltaTime);
            UpdateWaves(deltaTime);
            UpdateTracers(deltaTime);
            UpdateRain(deltaTime);
            BobBobbers();
            UpdateBits(deltaTime);
            UpdateFalls();
            UpdateBossFalls();
            for (int i = _floating.Count - 1; i >= 0; i--)
            {
                _floating[i].Age += deltaTime;
                // The playtest's fxhold stops the numbers too, for a picture.
                if (_floating[i].Number && Feel.SkillFxHold >= 0) _floating[i].Age = Mathf.Min(_floating[i].Age, Feel.SkillFxHold);
                if (_floating[i].Age > FloatSeconds) _floating.RemoveAt(i);
            }
            CountNumbers();
            // A banner waits while there is no room for it (a window over the middle of the screen, a full screen: U7),
            // so it is seen once the window shuts rather than lost under it.
            if (!_bannerHeld) _bannerAge += deltaTime;
            _bannerHeld = false;
            if (_bannerQueue.Count > 0 && _bannerAge >= BannerTurnSeconds)
            {
                _banner = _bannerQueue.Dequeue();
                _bannerAge = 0;
            }

            // The view goes to a boss as it comes in and back again (WorldView.Entrance.cs).
            var seen = new Vector3(selfPosition.X + _glide.Offset.X, selfPosition.Y + _glide.Offset.Y, _cameraTarget.z);
            var focus = LeanToLamp(FinisherFocus(EntranceFocus(seen)));
            _look = Vector3.Lerp(_look, focus - seen, 1 - Mathf.Exp(-12 * deltaTime));
            // How long after the player last moved the view was still coming along (Playtest viewLate; the look aside to a
            // boss is meant to).
            _stillFor = (selfPosition - _seenAt).LengthSquared > 1e-6f ? 0 : _stillFor + deltaTime;
            _seenAt = selfPosition;
            if (((Vector2)(seen + _look - _cameraTarget)).sqrMagnitude > 1e-5f && _look.sqrMagnitude < 1e-4f) ViewLate = Mathf.Max(ViewLate, _stillFor);
            _cameraTarget = seen + _look;
            // Off in the menu (Settings.ScreenShake), hits still flash and sound but the view holds still.
            _shake = Settings.ScreenShake && Feel.Shake ? _shake * Mathf.Exp(-10 * deltaTime) : 0;
            var jolt = (Vector3)(UnityEngine.Random.insideUnitCircle * _shake);
            _camera.transform.position = _cameraTarget + jolt;
            UpdateDark(new Vec2(seen.x, seen.y));
        }

        Texture2D _fog;

        void DrawWeather()
        {
            var weather = World.WeatherOf(Calendar.Day(_client.Clock));
            var before = GUI.color;
            if (weather == Weather.Fog)
            {
                _fog ??= MakeFog();
                // Two layers of the same soft noise drifting slowly past each other.
                float w = Ui.Width, h = Ui.Height, size = Mathf.Max(w, h) * 1.2f;
                for (int layer = 0; layer < 2; layer++)
                {
                    float drift = Time.time * (layer == 0 ? 6 : -4);
                    float x = Mathf.Repeat(drift, size) - size;
                    GUI.color = new Color(0.78f, 0.8f, 0.84f, layer == 0 ? 0.32f : 0.22f);
                    GUI.DrawTexture(new Rect(x, -size * 0.1f, size, size), _fog);
                    GUI.DrawTexture(new Rect(x + size, -size * 0.1f, size, size), _fog);
                }
            }
            if (_lightning > 0)
            {
                GUI.color = new Color(0.9f, 0.95f, 1f, Mathf.Clamp01(_lightning / 0.18f) * 0.45f);
                GUI.DrawTexture(Ui.FullScreen, Texture2D.whiteTexture);
            }
            GUI.color = before;
        }

        // Soft blotchy white, tiling, for fog: value noise smoothed over an 8-cell lattice that wraps.
        static Texture2D MakeFog()
        {
            const int size = 64, cells = 8;
            var lattice = new float[cells, cells];
            var random = new System.Random(5);
            for (int y = 0; y < cells; y++)
            {
                for (int x = 0; x < cells; x++) lattice[x, y] = (float)random.NextDouble();
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * cells / (float)size, v = y * cells / (float)size;
                    int x0 = (int)u, y0 = (int)v;
                    float fu = Mathf.SmoothStep(0, 1, u - x0), fv = Mathf.SmoothStep(0, 1, v - y0);
                    float a = Mathf.Lerp(lattice[x0 % cells, y0 % cells], lattice[(x0 + 1) % cells, y0 % cells], fu);
                    float b = Mathf.Lerp(lattice[x0 % cells, (y0 + 1) % cells], lattice[(x0 + 1) % cells, (y0 + 1) % cells], fu);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Lerp(a, b, fv) * 255));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        // Clear in the middle and thickening toward the edges and most in the corners, white, for GUI.color to tint.
        static Texture2D MakeVignette()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1;
                    float v = (y + 0.5f) / size * 2 - 1;
                    float d = Mathf.Sqrt(u * u + v * v) / 1.4142f;
                    float a = Mathf.Clamp01((d - 0.45f) / 0.55f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        // How many green numbers of a spore cloud's filling the screen has shown (for the playtests).
        public int CloudNumbers { get; private set; }

        // Whether my body stands in a spore cloud the host told of (HazardShape.Balm).
        public bool InSporeCloud()
        {
            if (_self == null) return false;
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                if (hazard.Shape != HazardShape.Balm) continue;
                if (Vector2.Distance(new Vector2(hazard.Position.X, hazard.Position.Y), _self.Position) <= hazard.Size + World.PlayerRadius) return true;
            }
            return false;
        }

        // Whether the name of one's own ultimate, or a finisher's big card, is up in the middle of the screen.
        bool BigNameUp => UltimateCutscene.NameUp || ActiveBoss != null && GameRoot.FinisherCard is "big" or "shrink";
        // The small names over the bodies now, for the playtests: worked out and not kept from the last repaint, as an editor
        // in batch mode draws nothing.
        internal IEnumerable<string> NameTags => SmallNames().Select(tag => tag.Name);

        // The small names over the players and the bosses. While an ultimate's name stands large over the view, a boss's or
        // one's own, they wait: they were read through its letters (the person's word, 2026-12-29).
        IEnumerable<(Vector3 At, string Name)> SmallNames()
        {
            if (_self == null || NameShown || BigNameUp) yield break;
            if (!string.IsNullOrEmpty(_self.Name)) yield return ((Vector3)_self.Position + new Vector3(0, _self.Top + 0.4f, 0), _self.Name);
            foreach (var body in _others.Values)
            {
                // While a boss's name card is up its small name waits: it would show through the card's words.
                if (_entrance != null && body.Kind == BodyKind.Boss || string.IsNullOrEmpty(body.Name)) continue;
                yield return (body.Shown + new Vector3(0, body.Top + 0.4f, 0), body.Name);
            }
        }

        void DrawNameTags()
        {
            foreach (var (at, name) in SmallNames()) Label(at, name, Color.white);
        }

        // Names, damage numbers and banners. Call from OnGUI.
        public void DrawGui()
        {
            // Fog drifts over the view, and a storm's lightning flashes white; not in a dungeon (WorldView.Dungeon.cs).
            if (Event.current.type == EventType.Repaint && !_client.InPocket) DrawWeather();
            // The signals of things to find in range but off the screen (WorldView.Pois.cs).
            DrawFarSignals();
            // Hurt: the screen's edges glow red for a moment, more for a harder blow.
            if (_hurtGlow > 0 && Feel.HurtGlow && Event.current.type == EventType.Repaint)
            {
                _vignette ??= MakeVignette();
                var before = GUI.color;
                GUI.color = new Color(0.9f, 0.1f, 0.08f, _hurtGlowStrength * _hurtGlow / HurtGlowSeconds);
                GUI.DrawTexture(Ui.FullScreen, _vignette);
                GUI.color = before;
            }
            // In a spore cloud (B1b, the mushroom forest): a soft green haze round the edges, the screen a little
            // dimmed. It does nothing else to a player.
            if (Event.current.type == EventType.Repaint && InSporeCloud())
            {
                _vignette ??= MakeVignette();
                var before = GUI.color;
                float breath = 0.32f + 0.06f * Mathf.Sin(Time.time * 2.4f);
                GUI.color = new Color(0.55f, 0.85f, 0.35f, breath);
                GUI.DrawTexture(Ui.FullScreen, _vignette);
                GUI.color = new Color(0.5f, 0.7f, 0.35f, 0.07f);
                GUI.DrawTexture(Ui.FullScreen, Texture2D.whiteTexture);
                GUI.color = before;
            }
            // Centred on their spot and allowed past their box, so a tall font is never cut off at the bottom.
            _labelStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
            };
            _bannerStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
            };
            Ui.Text(_labelStyle, 15, bold: true);
            Ui.Text(_bannerStyle, 34, bold: true);

            DrawNameTags();
            DrawEliteTags();
            // Whoever is lying in bed, with a slow "Zz" rising over them.
            foreach (var body in _others.Values.Append(_self))
            {
                if (body.Sleeping) Label(body.Shown + new Vector3(0.3f, body.Top + 0.8f + 0.1f * Mathf.Sin(Time.time * 2), 0), "Zz", SleepLabel);
            }
            foreach (var spot in _callSpots.Values)
            {
                if (Vector3.Distance(spot.Position, _self.Position) < 6) Label(spot.Position + new Vector3(0, 0.9f, 0), spot.Name + "의 빈자리", CallSpotColor);
            }
            foreach (var drop in _drops.Values)
            {
                if (!drop.Hidden && Vector3.Distance(drop.Position, _self.Position) < 4) Label(drop.Position + new Vector3(0, 0.5f, 0), drop.Name, drop.Color);
            }
            foreach (var machine in _client.Machines())
            {
                var at = new Vector3(machine.X + 0.5f, machine.Y + 0.5f, 0);
                if (!machine.On && Vector3.Distance(at, _self.Position) < 6) Label(at, "꺼짐", OffLabel);
                // An assembler nearby shows what it makes.
                else if (World.IsAssembler(machine.Kind) && Vector3.Distance(at, _self.Position) < 4)
                    Label(at + new Vector3(0, 0.7f, 0), machine.Recipe?.Name ?? "정하지 않음", Color.white);
                // A pole or generator nearby shows what its grid gives and draws.
                else if (machine.Supply >= 0 && Vector3.Distance(at, _self.Position) < 4)
                    Label(at + new Vector3(0, 0.9f, 0), $"전력 {machine.Supply}/{machine.Demand}", machine.Supply >= machine.Demand ? PowerLabel : OffLabel);
            }
            DrawReelGauge();
            DrawMagazine();
            // The people of the story: their names, gold for whoever a story (main or side) waits on now and for one with
            // something new to tell of a boss's waking (boss_hints.csv).
            var waiting = _client.CurrentSteps.Select(s => s.Step.Who.Id).ToList();
            if (Event.current.type == EventType.Repaint) MarkedPeople.Clear();
            foreach (var (character, at) in _storyInView)
            {
                var head = new Vector3(at.X, at.Y + 0.95f, 0);
                if (Vector3.Distance(head, _self.Position) >= 7) continue;
                bool turn = waiting.Contains(character.Id) || _client.HintFrom(character) != null || _client.HasQuestFor(character);
                if (turn) MarkedPeople.Add(character.Id);
                Label(head, turn ? $"! {character.Name}" : character.Name, turn ? StoryLabel : Color.white);
            }
            DrawTownSays();
            foreach (var spot in LookSpots())
                if (Vector3.Distance(spot, _self.Position) < 5) Label(spot + new Vector3(0, 0.55f, 0), "살펴볼 것", StoryLabel);
            // A signpost close by says where its road goes and which way (2026-11-11).
            foreach (var (sx, sy, toward) in _client.Signposts)
            {
                var post = new Vector3(sx + 0.5f, sy + 2.2f, 0);
                if (Vector3.Distance(post, _self.Position) >= 3.5f) continue;
                var there = _client.SiteOf(toward);
                if (there == null) continue;
                // Through Ui.Wrap, so the playtests read it as a person does.
                string way = Ui.Wrap($"{toward.Name} · {Compass(there.Center.X - (sx + 0.5f), there.Center.Y - (sy + 0.5f))}쪽", _labelStyle, 600);
                Label(post, way, new Color(1f, 0.95f, 0.75f));
            }

            // Each person's name and how well this player knows them, close by. The one near enough to deal with has a
            // [○○와 말하기] over this (StoryScreen, U3), so the old "가방에서 거래" note is gone.
            foreach (var (x, y, npc) in _stalls)
            {
                // Above the awning on the tile over the stall (2026-11-09), not across it.
                var at = new Vector3(x + 0.5f, y + 2.05f, 0);
                if (Vector3.Distance(at, _self.Position) >= 5) continue;
                Label(at, $"{npc.Name} 호감 {_client.HeartsWith(npc)}/{World.MaxHearts}", PowerLabel);
            }
            foreach (var text in _floating)
            {
                float t = text.Age / FloatSeconds;
                var color = text.Color;
                color.a = (1 - t * t) * InkOf(text.By);
                if (color.a <= 0) continue;
                // A big one pops in larger and settles (1.6 times, then 1.35).
                if (text.Number) NumberLabel(text, color);
                else if (text.Big) BigLabel(text.Position + new Vector3(0, 0.6f + t * 0.8f, 0), text.Text, color, text.Age < 0.08f ? 1.6f : 1.35f);
                else Label(text.Position + new Vector3(0, 0.6f + t * 0.8f, 0), text.Text, color);
            }

            DrawBelly();
        }

        // Over the HUD (GameRoot draws it after its panels), in the room GameRoot leaves it (U7: across what a window, the
        // hub and the two columns leave, never over them): a level's banner is long enough to need it (2026-11-19).
        // `keepOff` is what else it stays clear of when a button over the world would cover it (Ui.OffButtons).
        public void DrawBanner(Rect room, IReadOnlyList<Rect> keepOff)
        {
            if (Event.current.type == EventType.Repaint) BannerShown = Rect.zero;
            // A dungeon's name card and the dark of going in or out (WorldView.Dungeon.cs).
            DrawDungeonCard();
            if (room.width <= 0)
            {
                HoldBanner();
                return;
            }
            if (_bannerStyle != null && _bannerAge < BannerSeconds)
            {
                float fade = Mathf.Clamp01((BannerSeconds - _bannerAge) / 0.5f);
                // A long one (a level's gains, 2026-11-19) in smaller letters until it fits the width, and on a narrow
                // screen (a phone held upright) over two lines rather than letters too small to read.
                var (text, size2) = BannerText(room.width > 0 ? room.width - 24 : Ui.Width - 24);
                var rect = new Rect(room.x, room.y, room.width, Mathf.Max(60, size2.y + 8));
                var strip = new Rect(rect.center.x - size2.x / 2 - 12, rect.center.y - size2.y / 2 - 4, size2.x + 24, size2.y + 8);
                if (_bannerRoom != room || _bannerPlaced != _banner) _bannerTop = -1;
                var clear = Ui.OffButtons(strip, Ui.Presses, keepOff, Ui.Height * 0.72f, _bannerTop);
                rect.y += clear.y - strip.y;
                strip = clear;
                if (Event.current.type == EventType.Repaint)
                {
                    _bannerRoom = room;
                    _bannerPlaced = _banner;
                    _bannerTop = strip.y;
                }
                // A dim strip behind it, so it reads over a bright floor.
                var previous = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.5f * fade);
                GUI.DrawTexture(strip, Texture2D.whiteTexture);
                GUI.color = previous;
                Shadowed(rect, text, new Color(1f, 0.85f, 0.4f, fade), _bannerStyle);
                Ui.Text(_bannerStyle, 34, bold: true);
                if (Event.current.type == EventType.Repaint) BannerShown = strip;
            }
        }

        // The banner's letters for this width: smaller until it fits, then over lines (the style is left at that size).
        (string Text, Vector2 Size) BannerText(float width)
        {
            // Two lines at 20 are a point too tall to go over the buttons on a phone held sideways (Ui.OffButtons): 16 there.
            int smallest = Ui.Short ? 16 : 20;
            for (int size = 32; size >= smallest && _bannerStyle.CalcSize(new GUIContent(_banner)).x > width; size -= 2) Ui.Text(_bannerStyle, size, bold: true);
            string text = _bannerStyle.CalcSize(new GUIContent(_banner)).x > width ? Ui.Wrap(_banner, _bannerStyle, width) : _banner;
            return (text, _bannerStyle.CalcSize(new GUIContent(text)));
        }

        // How tall the banner showing now is drawn in a room this wide (DrawBanner), or 0 when none shows: a long one
        // over two or three lines in a narrow room is taller than GameRoot.BannerRoom's usual 64 points.
        public float BannerHeight(float roomWidth)
        {
            if (_bannerStyle == null || _bannerAge >= BannerSeconds || roomWidth <= 0) return 0;
            var (_, size) = BannerText(roomWidth - 24);
            Ui.Text(_bannerStyle, 34, bold: true);
            return Mathf.Max(60, size.y + 8);
        }

        // Where the banner showing now was put (its strip's top), for which banner in which room.
        float _bannerTop = -1;
        Rect _bannerRoom;
        string _bannerPlaced;

        bool _bannerHeld;

        // Keeps the banner (and those queued after it) from running down this frame: nowhere to show it now.
        public void HoldBanner()
        {
            if (_bannerAge < BannerSeconds) _bannerHeld = true;
        }

        // Where the banner's strip was drawn in the last repaint (zero when none): the "획득" lines keep off it, and the
        // playtests read it.
        public static Rect BannerShown { get; private set; }

        string _hurtBy;
        SkillTag _hurtByElement;
        float _hurtByAt = -100;

        void NoteHurtBy(int source)
        {
            foreach (var view in _client.Others())
            {
                if (view.Id != source) continue;
                string name = view.Kind == EntityKind.Boss ? view.Boss?.Name : view.Kind == EntityKind.Monster ? view.Monster?.Name : view.IsPlayer ? view.Name : null;
                if (string.IsNullOrEmpty(name)) return;
                _hurtBy = name;
                _hurtByElement = view.Boss?.Element ?? view.Monster?.Element ?? SkillTag.None;
                _hurtByAt = Time.time;
                return;
            }
        }

        // What felled the player, when a blow came within a few seconds of falling: its name, or "".
        public string DeathCause => _client.IsDead && _hurtBy != null && Time.time - _hurtByAt < 12 ? _hurtBy : "";

        // The element of its blows, or none.
        public SkillTag DeathElement => DeathCause.Length > 0 ? _hurtByElement : SkillTag.None;

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root);
            if (_darkTexture != null) Object.Destroy(_darkTexture);
            FreeHazardPictures();
            foreach (var whale in _whales.Values) whale.Dispose();
            foreach (var dragon in _dragons.Values) dragon.Dispose();
            foreach (var hydra in _hydras.Values) hydra.Dispose();
        }

        void DrawEntities(float deltaTime)
        {
            ActiveBoss = null;
            ActiveTwin = null;
            BossInSight = null;
            _bossInView = null;
            // The samurai's dimming holds only while it is there to set it (WorldView.Bosses.cs).
            if (_dim != null) _dim.color = Color.clear;
            _seen.Clear();
            _attachedMarks.Clear();
            foreach (var view in _client.Others())
            {
                _seen.Add(view.Id);
                if (view.Kind == EntityKind.Monster && view.EnemyState != EnemyState.Idle
                    && Vector2.Distance(new Vector2(view.Position.X, view.Position.Y), _self.Position) < CombatReach)
                {
                    _combatUntil = Time.time + CombatHold;
                }
                if (view.Kind == EntityKind.Drop)
                {
                    DrawDrop(view);
                    continue;
                }
                if (view.Kind == EntityKind.Boss && view.BossAway)
                {
                    DrawCallSpot(view);
                    continue;
                }
                if (!_others.TryGetValue(view.Id, out var body))
                {
                    body = view.Kind == EntityKind.Boss ? MakeBody(BodyKind.Boss, view.Boss.Id, view.Id, view.Radius, BossColor)
                        : view.Kind == EntityKind.Monster ? MakeBody(BodyKind.Monster, view.Monster.Id, view.Id, view.Radius, ColorOf(view.Monster))
                        : view.Kind == EntityKind.Minion ? MakeBody(BodyKind.Minion, CreatureArt.MinionLook(view.Skill.Id, view.MinionHealth > 0), view.Id, view.Radius, CreatureArt.MinionColor(view.Skill.Id, Sprites.ToRgba(Palette.Of(view.Skill.Tags))))
                        : MakeBody(BodyKind.Player, "player", view.Id, view.Radius, OtherTunics[view.Id % OtherTunics.Length]);
                    body.EntityId = view.Id;
                    if (view.Kind == EntityKind.Minion) body.By = ByNearest(new Vector3(view.Position.X, view.Position.Y, 0));
                    _others[view.Id] = body;
                    if (view.Kind == EntityKind.Monster) WardenCalled(body, view);
                    if (view.Kind == EntityKind.Monster) GeneralCalled(body, view);
                    if (view.Kind == EntityKind.Monster) SerpentCalled(body, view);
                    if (view.Kind == EntityKind.Monster) AntlionCalled(view);
                    if (view.Kind == EntityKind.Monster) VeinCalled(view);
                }
                body.Name = view.IsPlayer ? view.Name : view.Kind == EntityKind.Boss && view.BossState != BossState.Dormant ? view.Boss.Name : null;
                if (view.IsPlayer) body.Style = _client.KnowsLookOf(view.Id) ? view.Look : (CharacterLook?)null;
                if (view.Kind == EntityKind.Boss)
                {
                    TrackBoss(body, view);
                    AimOf(body, view);
                }
                if (view.Kind == EntityKind.Monster)
                {
                    // Its voice: a cry on coming for someone (not more than every CrySeconds), a sound as it winds up.
                    var was = body.EnemyState;
                    body.EnemyState = view.EnemyState;
                    var voiceAt = new Vector3(view.Position.X, view.Position.Y, 0);
                    if (was != EnemyState.Windup && view.EnemyState == EnemyState.Windup)
                        Sounds.PlayCreatureAt(view.Monster.Id, Voice.Attack, voiceAt, _self.Position);
                    else if (was == EnemyState.Idle && view.EnemyState == EnemyState.Chase && Time.time >= body.CryAt)
                    {
                        body.CryAt = Time.time + CrySeconds;
                        Sounds.PlayCreatureAt(view.Monster.Id, Voice.Cry, voiceAt, _self.Position, 0.5f);
                    }
                }
                if (view.IsPlayer)
                {
                    // Other players' footsteps, quieter than one's own.
                    var now = new Vector3(view.Position.X, view.Position.Y, 0);
                    float moved = (now - body.LastStep).magnitude;
                    body.LastStep = now;
                    if (moved < 1)
                    {
                        body.Stride += moved;
                        if (body.Stride >= StepLength)
                        {
                            body.Stride -= StepLength;
                            if (_self != null) Sounds.StepAt(GroundUnder(now), now, _self.Position, 0.2f);
                        }
                    }
                }
                body.Sleeping = view.IsPlayer && PlayerPhase.IsSleeping(view.Phase);
                if (view.IsPlayer) DrawPet(view.Id, body, PlayerPhase.PetOf(view.Phase), deltaTime);

                var tint = Color.white;
                var glow = Color.clear;
                float pulse = 0;
                if (view.Kind == EntityKind.Monster && view.EnemyState == EnemyState.Windup)
                {
                    glow = Faded(WindupColor, 0.35f + 0.25f * Mathf.Sin(Time.time * 30));
                    pulse = 0.06f;
                    // One that fights from the sheet glows as a boss does for the same kind of warning (Docs/Bosses.md
                    // 전조 말): red for an area, yellow for a rush, a white flicker for shots, violet for a call.
                    if (view.MonsterAttack != null && Feel.MonsterFx) glow = TellGlow(view.EnemyTell);
                }
                if (view.Kind == EntityKind.Monster && view.EnemyState == EnemyState.Charge) glow = Faded(ChargeColor, 0.45f);
                (tint, glow) = StatusLook(view.Status, tint, glow);
                ShowBurnStacks(body, view);
                ShowShock(body, view);
                ShowMark(body, view);
                ShowDaunt(body, view);
                ShowElementMarks(body, view);
                if (view.IsPlayer) ShowHoly(body, view.Id, view.HolyShielded, view.Angel, view.Graced);
                if (view.IsPlayer && view.Hidden) tint = HiddenLook(tint);
                // In the void devourer's belly: nothing of them to be seen.
                if (view.IsPlayer) body.Root.transform.localScale = view.Swallowed ? Vector3.zero : Vector3.one;
                body.Form = view.IsPlayer ? view.Form : 0;
                // Paralysed: a pale yellow flash over the body, so a monster that stands still is seen to be held.
                if (view.Paralyzed && glow.a < 0.3f) glow = Faded(BoltColor, 0.3f + 0.2f * Mathf.Abs(Mathf.Sin(Time.time * 23)));
                // Poisoned deep enough to see: the body breathes green.
                if (view.VenomStacks > 0 && glow.a < 0.01f) glow = Faded(Palette.Of(SkillTag.Poison), (0.04f + 0.035f * view.VenomStacks) * (1 + 0.5f * Mathf.Sin(Time.time * 5 + view.Id)));
                // Daunted (W1 R4 뒤): an afraid monster flickers a dark violet; a slowed or held boss is tinted a cold blue.
                // An afraid monster also trembles a pixel side to side, so it reads as afraid and not only as hit.
                body.Trembling = view.Daunted && view.Kind == EntityKind.Monster;
                if (view.Daunted && view.Kind == EntityKind.Monster && glow.a < 0.3f)
                    glow = new Color(0.35f, 0.1f, 0.45f, 0.3f + 0.15f * Mathf.Abs(Mathf.Sin(Time.time * 12)));
                else if (view.Daunted && view.Kind == EntityKind.Boss) tint *= new Color(0.75f, 0.85f, 1f, 1f);
                // A rift's monsters glow violet; its guardian more, and has a name.
                if (view.Kind == EntityKind.Monster && view.Phase == World.DefenseMonster && glow.a < 0.01f) glow = Faded(DefenseColor, 0.2f);
                else if (view.Kind == EntityKind.Monster && view.Phase >= World.RiftMonster && glow.a < 0.01f)
                    glow = Faded(RiftColor, view.Phase == World.RiftGuardian ? 0.35f + 0.15f * Mathf.Sin(Time.time * 4) : 0.18f);
                if (view.Kind == EntityKind.Monster && view.Phase == World.RiftGuardian) body.Name = "균열 수호자";
                // A field elite (Docs/WorldRework.md 들판 정예): its name over its head, a leader glowing gold and a
                // champion blue, so one is known at a glance among its pack.
                if (view.Kind == EntityKind.Monster)
                {
                    if (body.Elite != view.Elite || body.Affixes != view.Affixes)
                    {
                        body.Elite = view.Elite;
                        body.Affixes = view.Affixes;
                        body.EliteName = view.EliteName;
                        body.EliteLine = view.Elite == EliteRank.None ? null : World.EliteAffixLine(view.Affixes);
                    }
                    if (view.Elite != EliteRank.None && glow.a < 0.01f)
                        glow = Faded(view.Elite == EliteRank.Leader ? EliteGold : ChampionBlue, 0.16f + 0.08f * Mathf.Sin(Time.time * 3 + view.Id));
                }
                // A spirit flickers in its last two seconds (its health counts down the ticks it has left).
                if (view.Kind == EntityKind.Minion && view.Health < World.TicksPerSecond * 2) tint = new Color(1, 1, 1, 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * 12)));
                // A summon stands over warnings as an effect does, so it thins with its owner's (never away: one fights beside it).
                if (view.Kind == EntityKind.Minion) tint.a *= InkOf(body.By, StandingFloor);
                if (view.Kind == EntityKind.Boss)
                {
                    WatchBoss(view);
                    switch (view.BossState)
                    {
                        case BossState.Dormant:
                            tint = DormantTint;
                            break;
                        case BossState.Enter:
                            // Out of the dim it slept in, over the first part of coming in.
                            tint = Color.Lerp(DormantTint, Color.white, Mathf.Clamp01((Time.time - body.BossSince) / (0.4f * body.EnterSeconds)));
                            break;
                        case BossState.Telegraph:
                            // The same glow for the same kind of attack on every boss (World.TellOf, Docs/Bosses.md 전조 말),
                            // but none for an attack only the boss's wind-up announces (AttackWarning.Hidden).
                            if (!Unmarked(view)) glow = TellGlow(view.Tell);
                            // So large and so dark a body washes out to grey or rust at an ordinary boss's strength.
                            if (view.Boss.Id == WhaleId) glow.a *= 0.4f;
                            // The warden stays stone: its joints light up in that colour and its edge does (WardenExtras).
                            else if (view.Boss.Id == WardenId) glow.a *= 0.3f;
                            // The kingdom colossus stays brass: the arm that strikes and its chest are lit instead (WorldView.RoyalColossus.cs).
                            else if (view.Boss.Id == ColossusId) glow.a *= 0.16f;
                            break;
                        case BossState.Charge:
                            // The whale is stars on the dark: the rush's amber would only muddy it, and its lane is lit instead.
                            // The titan's own fire and rock and the warden's stone would drown in it: only a breath of it there.
                            if (view.Boss.Id != WhaleId) glow = Faded(ChargeColor, view.Boss.Id == WardenId || view.Boss.Id == TitanId ? 0.12f : 0.5f);
                            break;
                        case BossState.Roar:
                            glow = Faded(WindupColor, 0.45f);
                            pulse = 0.05f;
                            break;
                    }
                    if (view.BossState != BossState.Dormant && view.Boss.IsSecond) ActiveTwin = view;
                    else if (view.BossState != BossState.Dormant) ActiveBoss = view;
                    BossInSight = view.Boss.IsSecond ? view.Boss.Twin.Id : view.Boss.Id;
                }
                // A summon monsters strike shows its health (0.139.0); one that only lasts its time shows none.
                bool minionBar = view.MinionHealth > 0;
                // A summon struck: a small knock, not more than one in a seventh of a second.
                if (minionBar && body.MinionShare > 0 && view.MinionHealth < body.MinionShare - 0.004f && Time.time - body.MinionHurtAt > 0.14f)
                {
                    body.MinionHurtAt = Time.time;
                    Hear(Sound.SummonHurt, body.Position, 0.6f);
                    SummonHurtsHeard++;
                }
                if (minionBar) body.MinionShare = view.MinionHealth;
                Place(body, view.Position, view.Facing, minionBar ? view.MinionHealth : view.Health, minionBar ? 1 : view.MaxHealth, tint, glow, deltaTime, pulse,
                    showHealth: view.Kind != EntityKind.Boss && (view.Kind != EntityKind.Minion || minionBar),
                    weapon: view.Weapon, shield: view.Shield, enchant: view.Enchant);
                if (view.Kind == EntityKind.Boss)
                {
                    body.Takes ??= view.Boss.Resists;
                    BossExtras(body, view);
                }
                if (view.Kind == EntityKind.Monster)
                {
                    MonsterExtras(body, view);
                    AimAt(body, view);
                }
                if (view.IsPlayer)
                {
                    _buffBits[view.Id] = view.State;
                    ShowAura(body, view.Id, view.State);
                }
            }

            ShowWeakness();
            // A pair of which only the second is in sight: the bar and the music go by it.
            ActiveBoss ??= ActiveTwin;
            _gone.Clear();
            _departed.Clear();
            foreach (var pair in _others)
            {
                if (_seen.Contains(pair.Key)) continue;
                _departed[pair.Key] = new Departed(pair.Value.Position, BodyColor(pair.Value), pair.Value.Kind, pair.Value.Id);
                // A boss out of sight may go back to sleep (its arena empty) unseen, so it counts as asleep: seen awake
                // again, it is announced again. Its name stays for the "처치!" banner, since a boss that falls leaves
                // the view in the same update its death arrives.
                if (pair.Value.Kind == BodyKind.Boss && _bossesSeen.TryGetValue(pair.Key, out var left))
                    _bossesSeen[pair.Key] = (BossState.Dormant, 1, left.Name);
                if (pair.Value.Mound != null) Object.Destroy(pair.Value.Mound.gameObject);
                if (pair.Value.Dropper != null)
                {
                    Object.Destroy(pair.Value.Dropper.gameObject);
                    Object.Destroy(pair.Value.DropThread.gameObject);
                    Object.Destroy(pair.Value.DropShadow.gameObject);
                }
                Object.Destroy(pair.Value.Root.gameObject);
                _gone.Add(pair.Key);
            }
            foreach (int id in _gone)
            {
                _others.Remove(id);
                _buffBits.Remove(id);
            }

            _gone.Clear();
            foreach (var pair in _drops)
            {
                if (_seen.Contains(pair.Key)) continue;
                Object.Destroy(pair.Value.Renderer.gameObject);
                if (pair.Value.Glow != null) Object.Destroy(pair.Value.Glow.gameObject);
                _gone.Add(pair.Key);
            }
            foreach (int id in _gone) _drops.Remove(id);
            _gone.Clear();
            foreach (var pair in _callSpots)
            {
                if (_seen.Contains(pair.Key)) continue;
                Object.Destroy(pair.Value.Ring.gameObject);
                _gone.Add(pair.Key);
            }
            foreach (int id in _gone) _callSpots.Remove(id);
        }

        void DrawCallSpot(EntityView view)
        {
            if (!_callSpots.TryGetValue(view.Id, out var spot))
            {
                var position = new Vector3(view.Position.X, view.Position.Y, 0);
                var ring = Renderer(_root.transform, "CallSpot", Shapes.Circle, Faded(CallSpotColor, 0.2f));
                ring.transform.localPosition = position;
                ring.sortingOrder = -12;
                spot = (ring, position, view.Boss.Name);
                _callSpots[view.Id] = spot;
            }
            // Asleep nowhere: a slow breath of light; gathering: brighter and quicker, growing to its size.
            float breath = Mathf.Sin(Time.time * (view.BossCalling ? 8 : 1.5f) + view.Id);
            spot.Ring.color = Faded(CallSpotColor, view.BossCalling ? 0.45f + 0.15f * breath : 0.16f + 0.06f * breath);
            spot.Ring.transform.localScale = Vector3.one * (view.BossCalling ? view.Radius * 2.2f : 1.2f + 0.1f * breath);
        }

        static Color Faded(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // Loot is its icon, bobbing a little; gear better than common has a glow in its rarity's colour under it.
        void DrawDrop(EntityView view)
        {
            if (!_drops.TryGetValue(view.Id, out var drop))
            {
                var color = view.DropRune != null ? Palette.Rune
                    : view.DropConsumable != null ? Palette.Potion
                    : view.DropMaterial != null ? Palette.Material
                    : Palette.Of(view.DropRarity);
                string name = view.DropRune?.Name ?? view.DropConsumable?.Name ?? view.DropMaterial?.Name ?? view.DropBase.Name;
                var icon = view.DropRune != null ? Sprites.Icon(view.DropRune)
                    : view.DropConsumable != null ? Sprites.Icon(view.DropConsumable)
                    : view.DropMaterial != null ? Sprites.Icon(view.DropMaterial)
                    : Sprites.Icon(view.DropBase);
                drop = new Drop
                {
                    Renderer = Renderer(_root.transform, "Drop", icon, Color.white),
                    Position = new Vector3(view.Position.X, view.Position.Y, 0),
                    Name = name,
                    Color = color,
                };
                drop.Renderer.sortingOrder = -10;
                if (view.DropBase != null && view.DropRarity != Rarity.Common)
                {
                    drop.Glow = Renderer(_root.transform, "DropGlow", Shapes.Circle, Faded(color, 0.35f));
                    drop.Glow.transform.localPosition = drop.Position;
                    drop.Glow.transform.localScale = Vector3.one * 0.8f;
                    drop.Glow.sortingOrder = -11;
                }
                // A core to combine with (cores.csv) lies in a light of its own colour, so it is not lost among the spoils.
                if (view.DropMaterial != null && _client.Loot?.CoreOf(view.DropMaterial.Id) is GearCore core)
                {
                    color = Palette.Of(core);
                    drop.Color = Color.Lerp(color, Color.white, 0.25f);
                    drop.Glow = Renderer(_root.transform, "DropGlow", Shapes.Circle, Faded(color, 0.45f));
                    drop.Glow.transform.localPosition = drop.Position;
                    drop.Glow.sortingOrder = -11;
                    drop.Beam = Renderer(drop.Glow.transform, "CoreBeam", Shapes.Circle, Faded(color, 0.4f));
                    drop.Beam.transform.localPosition = new Vector3(0, 0.8f, 0);
                    drop.Beam.transform.localScale = new Vector3(0.28f, 1.9f, 1);
                    drop.Beam.sortingOrder = -11;
                }
                _drops[view.Id] = drop;
            }
            // Under a boss that is still coming down it is not seen yet (RewardsWait).
            bool bare = RewardsWait(drop.Position) <= 0;
            float bob = 0.06f * Mathf.Sin(Time.time * 3 + view.Id);
            // Not before the boss it fell from is down (WorldView.BossMotion.cs).
            float shown = LootShown(drop);
            // Its name waits with it (the labels skip what is Hidden), or it would stand over the body by itself.
            drop.Hidden = !bare || shown <= 0;
            drop.Renderer.enabled = !drop.Hidden;
            if (drop.Glow != null) (drop.Glow.enabled, drop.Glow.transform.localPosition) = (bare && shown >= 1, LootRests(drop));
            if (drop.Beam != null)
            {
                drop.Beam.enabled = drop.Glow.enabled;
                drop.Beam.color = Faded(drop.Beam.color, 0.34f + 0.1f * Mathf.Sin(Time.time * 2.4f + view.Id));
            }
            drop.Renderer.transform.localPosition = LootFrom(drop, shown) + new Vector3(0, bob, 0);
        }

        static readonly Dictionary<MonsterDefinition, Rgba> MonsterColors = new Dictionary<MonsterDefinition, Rgba>();

        // A monster's colour comes from its sheet row, so a new monster needs no code here.
        static Rgba ColorOf(MonsterDefinition monster)
        {
            if (!MonsterColors.TryGetValue(monster, out var color))
            {
                color = ColorUtility.TryParseHtmlString(monster.Color, out var parsed) ? Sprites.ToRgba(parsed) : SlimeColor;
                MonsterColors[monster] = color;
            }
            return color;
        }

        // Banners for a boss waking up and changing phase.
        void WatchBoss(EntityView view)
        {
            bool known = _bossesSeen.TryGetValue(view.Id, out var before);
            // The second of a pair wakes and turns with the first, which says it for both.
            if (view.Boss.IsSecond) known = false;
            else if (view.BossState != BossState.Dormant && (!known || before.State == BossState.Dormant))
            {
                // Coming in the whole way it has its card (BeginEntrance); else the banner, as before.
                // Under the level it is made for, a word of warning with it (bosses.csv level).
                if (!BeginEntrance(view))
                    ShowBanner(view.Boss.Level > _client.Level ? $"{view.BossTitle} 등장! (권장 레벨 {view.Boss.Level})" : $"{view.BossTitle} 등장!");
                Sounds.Play(Sound.Wake);
            }
            else if (known && view.Phase > before.Phase)
            {
                ShowBanner($"{view.Phase}페이즈!");
                Sounds.Play(RoarOf(view.Boss?.Id), 1, Recordings.RoarName(view.Boss?.Id));
                // The boss flares up: a ring bursting out and blades of light whirling round it, and the ground shakes.
                var boss = Find(view.Id);
                if (boss != null)
                {
                    AddFlash(boss.Position, boss.Diameter * 2.2f, WindupColor, FlashKind.Ring);
                    AddFlash(boss.Position, boss.Diameter * 1.4f, ImpactGold, FlashKind.Vortex);
                    AddFlash(boss.Position, boss.Diameter, WindupColor, FlashKind.Burst);
                    Shockwave(boss.Position, boss.Diameter * 3.2f, ImpactWhite, bold: true);
                    Shockwave(boss.Position, boss.Diameter * 2f, ImpactGold, bold: true);
                    _shake = Mathf.Max(_shake, 0.35f);
                }
            }
            // Shots and summons leave nothing on the ground, so their warning starts with a ring off the boss in their
            // colour as well as the glow.
            else if (known && view.BossState == BossState.Telegraph && before.State != BossState.Telegraph && (view.Tell == Tell.Barrage || view.Tell == Tell.Call))
            {
                var boss = Find(view.Id);
                // The warden's runs out along the floor to where they come up instead (BossFx.WardenCalls).
                if (boss != null && view.Boss.Id == CrystalQueenId && view.Tell == Tell.Call) QueenCalls();
                else if (boss != null && view.Boss.Id == GeneralId && view.Tell == Tell.Call) GeneralCalls(boss);
                else if (boss != null && view.Boss.Id == SerpentId && view.Tell == Tell.Call) SerpentCalls();
                else if (boss != null && view.Boss.Id == AntlionId && view.Tell == Tell.Call) AntlionCalls(boss.Position);
                    else if (boss != null && view.Boss.Id == VeinId && view.Tell == Tell.Call) VeinCalls(boss.Position);
                else if (boss != null && view.Boss.Id != WardenId) AddFlash(boss.Position, boss.Diameter * 1.3f, view.Tell == Tell.Call ? CallColor : Color.white, FlashKind.Ring);
            }
            _bossesSeen[view.Id] = (view.BossState, view.Phase, view.Boss.Name);
            _bossKinds[view.Id] = view.Boss;
        }

        static readonly Color CallColor = new Color(0.75f, 0.45f, 1f);

        // A winding-up boss's glow for each kind of warning: red for marks on the ground, yellow for a charge, gold to
        // gather, a quick white flicker for shots, violet for monsters called.
        static Color TellGlow(Tell tell) => tell switch
        {
            Tell.Dash => Faded(PathColor, 0.45f + 0.15f * Mathf.Sin(Time.time * 20)),
            Tell.Gather => Faded(ShareColor, 0.4f + 0.2f * Mathf.Sin(Time.time * 8)),
            Tell.Barrage => Faded(Color.white, Mathf.Sin(Time.time * 40) > 0 ? 0.55f : 0.15f),
            Tell.Call => Faded(CallColor, 0.45f + 0.15f * Mathf.Sin(Time.time * 6)),
            _ => Faded(DangerColor, 0.3f + 0.2f * Mathf.Sin(Time.time * 20)),
        };

        // The banner while it shows, for the playtests (GameRoot.Banner).
        internal string ShowingBanner => _bannerAge < BannerSeconds ? _banner : null;

        // The words floating over the world (damage, "곡괭이가 필요하다", a level), for the playtests.
        internal IEnumerable<string> FloatingTexts => _floating.Select(f => f.Text);

        // A banner shows at once, or after the one still fresh. One that comes first (a boss's fall) takes the screen
        // now and the fresh one waits behind it. Levels gained together show only the last ("레벨 5!", not 2 to 5).
        public void ShowBanner(string text, bool first = false)
        {
            bool fresh = _bannerAge < BannerTurnSeconds && _banner.Length > 0;
            if (IsLevel(text))
            {
                var others = _bannerQueue.Where(b => !IsLevel(b)).ToList();
                _bannerQueue.Clear();
                foreach (string other in others) _bannerQueue.Enqueue(other);
                if (fresh && IsLevel(_banner))
                {
                    _banner = text;
                    return;
                }
            }
            if (fresh && first && text != _banner)
            {
                var waiting = _bannerQueue.ToList();
                _bannerQueue.Clear();
                _bannerQueue.Enqueue(_banner);
                foreach (string other in waiting) _bannerQueue.Enqueue(other);
            }
            else if (fresh)
            {
                if (text != _banner && !_bannerQueue.Contains(text)) _bannerQueue.Enqueue(text);
                return;
            }
            _banner = text;
            _bannerAge = 0;
        }

        static bool IsLevel(string banner) => banner.StartsWith("레벨 ", StringComparison.Ordinal);

        // Telegraphs: a faint outline of the whole area, filled in as the moment it lands comes closer.
        void DrawMarks()
        {
            _seen.Clear();
            WarnCount = 0;
            // With them, the marks of monsters' attacks that start at the monster, made here from the sheet
            // (WorldView.MonsterFx.cs): those are not sent.
            GroupPools(_client.Hazards().Concat(_stagedMarks));
            // Pulls, pushes, threads and walls of water (R3) are drawn as themselves (WorldView.Forces.cs).
            DrawForces(_client.Hazards());
            DrawGateHall();
            DrawClockHall();
            DrawKyleClearing();
            DrawPlagueGround();
            DrawApostleCourt();
            DrawDragonCrater();
            DrawHydraLakebed();
            UpdateHydraLake();
            DrawVoidSea();
            DrawDreamHall();
            UpdateBelly(Time.deltaTime);
            GatherBossWarns();
            SortGreatMarks();
            LayGreatMarks();
            ReadWarns();
            foreach (var view in _client.Hazards().Concat(_attachedMarks).Concat(_stagedMarks))
            {
                var hazard = view.State;
                if (IsForce(hazard)) continue;
                _seen.Add(hazard.Id);
                // An ordinary monster's mark is the same picture, fainter inside, with its own pieces over it (a web or
                // venom it left is drawn as a boss's is).
                if (hazard.FromMonster && !IsPool(hazard))
                {
                    if (!_marks.TryGetValue(hazard.Id, out var own)) _marks[hazard.Id] = own = MakeMonsterMark(hazard);
                    DrawMonsterMark(own, view);
                    continue;
                }
                if (!_marks.TryGetValue(hazard.Id, out var mark))
                {
                    // What a blow left on the floor (a web, a pool of venom) is no warning: it is drawn as itself.
                    mark = IsPool(hazard) ? MakePool(hazard) : MakeWarn(hazard);
                    _marks[hazard.Id] = mark;
                    if (hazard.Warning != AttackWarning.Hidden && hazard.Warning != AttackWarning.Safe && !IsPool(hazard)) HearWarning(new Vector3(hazard.Position.X, hazard.Position.Y, 0));
                }
                if (IsPool(hazard))
                {
                    mark.State = hazard;
                    DrawPool(mark, view);
                    continue;
                }
                if (!FlyingGob(mark, hazard, view.Progress)) FallingRock(mark, hazard, view.Progress);
                // The antlion's marks run down the slope (WorldView.AntlionSand.cs).
                hazard = SlideWarn(mark, hazard, view.Progress);
                BossWarnExtras(hazard, view.Progress);
                // The shape itself on the pixel grid: a two-pixel edge from the start, stripes over what has filled,
                // the whole of it blinking at the last (E1, WorldView.Hazards.cs). Its size is the judged size.
                DrawWarn(mark, hazard, HeldProgress(hazard, view.Progress));
            }

            _gone.Clear();
            foreach (var pair in _marks)
            {
                if (_seen.Contains(pair.Key)) continue;
                if (pair.Value.Rock != null) Object.Destroy(pair.Value.Rock.gameObject);
                if (!HoldApostleMark(pair.Value)) Free(pair.Value.Warn);
                Object.Destroy(pair.Value.Root.gameObject);
                _gone.Add(pair.Key);
                _landed[pair.Key] = (pair.Value.State, Time.time);
            }
            foreach (int id in _gone) _marks.Remove(id);
            if (_landed.Count > 32)
            {
                foreach (int old in _landed.Where(p => Time.time - p.Value.Time > 2).Select(p => p.Key).ToList()) _landed.Remove(old);
            }
        }

        // A telegraph landing: a blast that fills its shape, so the hit reads where it fell.
        void HazardLanded(int id)
        {
            HazardState hazard;
            if (_marks.TryGetValue(id, out var mark)) hazard = mark.State;
            else if (_landed.TryGetValue(id, out var gone)) hazard = gone.State;
            else return;
            if (hazard.FromMonster && !IsPool(hazard) && Feel.MonsterFx)
            {
                MonsterLanded(hazard);
                return;
            }
            // A web or a pool of venom running out is no blow.
            if (!hazard.Harmful || IsPool(hazard)) return;
            if (FinisherBlow(hazard)) FinisherLanded(hazard);
            BossBlow(hazard);
        }

        // A crop grows through four drawings on its patch of soil, and sways a little once ripe.
        void DrawCrops()
        {
            _seen.Clear();
            double now = _client.HostTick;
            foreach (var crop in _client.Crops)
            {
                int key = crop.Y * _client.Map.Width + crop.X;
                _seen.Add(key);
                _cropAt[key] = crop.Definition.Id;
                if (!_crops.TryGetValue(key, out var renderer))
                {
                    renderer = Renderer(_root.transform, "Crop", null, Color.white);
                    renderer.transform.localPosition = new Vector3(crop.X + 0.5f, crop.Y + 1f / Sprites.PixelsPerUnit, 0);
                    _crops[key] = renderer;
                }
                // Sorted by its foot like everything standing (묶음 B0): a ripe crop hides the feet of someone behind it.
                renderer.sortingOrder = FootOrder(crop.Y + 1f / Sprites.PixelsPerUnit, StandArt.PropTie);
                bool ripe = crop.IsRipe(now);
                // Four steps, as the docs describe: sprout, young, growing, ripe.
                int stage = ripe ? 3 : Mathf.Min(2, Mathf.FloorToInt(crop.Growth(now) * 3));
                renderer.sprite = CropSprite(crop, stage, crop.IsWet(now));
                renderer.transform.localScale = new Vector3(1, ripe ? 1 + 0.05f * Mathf.Sin(Time.time * 5 + key) : 1, 1);
            }

            _gone.Clear();
            foreach (var pair in _crops)
            {
                if (_seen.Contains(pair.Key)) continue;
                Object.Destroy(pair.Value.gameObject);
                _gone.Add(pair.Key);
            }
            foreach (int key in _gone) _crops.Remove(key);
        }

        // Sprites are made on first use, not while the type loads: Unity only makes textures on the main thread.
        static Sprite CropSprite(Crop crop, int stage, bool wet)
        {
            string id = crop.Definition.Id;
            return Sprites.Standing($"crop/{id}/{stage}/{(wet ? "wet" : "dry")}", () => ItemArt.Crop(id, stage, wet));
        }

        // Each machine's facing part, turned the way it faces, and the load on each conveyor moving along it toward
        // the front. Belts run at their real speed: 2 pixels a frame of the belt, 16 frames a second, is a tile in
        // half a second.
        void DrawMachines()
        {
            _seen.Clear();
            int beltFrame = Mathf.FloorToInt(Time.time * 16) % ItemArt.BeltFrames;
            // A fast belt runs twice as fast, so its marks do too.
            int fastFrame = Mathf.FloorToInt(Time.time * 32) % ItemArt.BeltFrames;
            var machines = _client.Machines();
            // Which way each belt runs, for the belts beside it (a belt fed from the side is a curve, BeltArt.Feed).
            _beltWays.Clear();
            foreach (var machine in machines)
                if (World.IsBelt(machine.Kind)) _beltWays[machine.Y * _client.Map.Width + machine.X] = (machine.Kind, machine.Direction);
            _beltAt ??= (x, y) => _client.Map.InBounds(x, y) && _beltWays.TryGetValue(y * _client.Map.Width + x, out var way) ? way : ((TileType, int)?)null;
            foreach (var machine in machines)
            {
                int key = machine.Y * _client.Map.Width + machine.X;
                _seen.Add(key);
                if (_machines.TryGetValue(key, out var parts) && parts.Kind != machine.Kind)
                {
                    Object.Destroy(parts.Part.gameObject);
                    Object.Destroy(parts.Load.gameObject);
                    _machines.Remove(key);
                }
                if (!_machines.TryGetValue(key, out parts))
                {
                    var part = Renderer(_root.transform, "Machine", null, Color.white);
                    part.sortingOrder = -15;
                    var load = Renderer(_root.transform, "Load", null, Color.white);
                    load.sortingOrder = -14;
                    parts = (machine.Kind, part, load);
                    _machines[key] = parts;
                }
                var step = Machine.Steps[machine.Direction];
                var center = new Vector3(machine.X + 0.5f, machine.Y + 0.5f, 0);
                parts.Part.sprite = machine.Kind == TileType.Drill ? DrillBitSprite
                    : machine.Kind == TileType.Conveyor ? BeltSprite(false, machine.Direction, BeltArt.Feed(_beltAt, machine.X, machine.Y, machine.Direction), machine.On ? beltFrame : 0)
                    : machine.Kind == TileType.FastConveyor ? BeltSprite(true, machine.Direction, BeltArt.Feed(_beltAt, machine.X, machine.Y, machine.Direction), machine.On ? fastFrame : 0)
                    : machine.Kind == TileType.UndergroundBelt ? HoodSprite(machine.Direction, machine.On ? beltFrame : 0)
                    : machine.Kind == TileType.PowerPole || machine.Kind == TileType.SolarPanel || machine.Kind == TileType.TeslaTower || machine.Kind == TileType.RepairPillar ? null
                    : machine.Kind == TileType.WaterWheel ? WheelSprite
                    : World.IsLoadedShooter(machine.Kind) ? TurretBarrelSprite
                    : machine.Kind == TileType.Splitter ? SplitterSprite
                    : machine.Kind == TileType.Arm ? ArmSprite
                    : machine.Kind == TileType.Sprinkler ? SprinklerSprite
                    : machine.Kind == TileType.Harvester ? ReelSprite
                    : machine.Kind == TileType.Filter ? SplitterSprite
                    // A generator's flame only while it burns.
                    : machine.Kind == TileType.Generator ? (machine.On && machine.Progress > 0 ? FlameSprites[Mathf.FloorToInt(Time.time * 8) % ItemArt.FlameFrames] : null)
                    : machine.Kind == TileType.Lever ? LeverSprite
                    // A big machine's whole body, over its four tiles (the map draws none of them).
                    : machine.Kind == TileType.BigAssembler ? BigAssemblerSprite
                    : machine.Kind == TileType.BigSmelter ? BigSmelterSprite
                    : ChevronSprite;
                int size = World.SizeOf(machine.Kind);
                // A machine standing as a block (2026-11-11, PropArt.Raises): its parts on its top, that much higher.
                float lift = MachineArt.Lift(machine.Kind);
                // A big machine's body stands from its foot; what it carries shows on its top.
                if (size > 1) center = new Vector3(machine.X + size / 2f, machine.Y + size / 2f, 0);
                parts.Part.transform.localPosition = size > 1 ? new Vector3(center.x, machine.Y, 0) : center + new Vector3(0, lift, 0);
                center += new Vector3(0, lift, 0);
                // Switched off, the moving part stands still and greys out; powered by a generator, it glows a little.
                parts.Part.color = !machine.On ? OffTint : machine.Powered ? PoweredTint : Color.white;
                // A robot arm waits pointing back at where it picks up, and swings over to the front as it carries.
                float swing = machine.Kind == TileType.Arm ? Mathf.Lerp(180, 0, machine.Carried != null ? machine.Progress : 0) : 0;
                // A sprinkler's head spins while it runs, whichever way it was placed.
                float turn = machine.Kind == TileType.Sprinkler ? (machine.On ? Time.time * 240 % 360 : 0)
                    // A lever leans right when on, left when off, and is not turned by its direction.
                    : machine.Kind == TileType.Lever ? (machine.On ? -30 : 30)
                    : machine.Kind == TileType.Generator ? 0
                    // A water wheel turns while there is water beside it.
                    : machine.Kind == TileType.WaterWheel ? (machine.On && machine.Progress > 0 ? -Time.time * 90 % 360 : 0)
                    // A turret points where it last shot.
                    : World.IsLoadedShooter(machine.Kind) ? _turretAim.GetValueOrDefault(key, 90)
                    // A belt is drawn the way it lies (BeltArt), a big machine as it stands.
                    : size > 1 || World.IsBelt(machine.Kind) ? 0
                    : machine.Direction * 90 + swing;
                parts.Part.transform.localRotation = Quaternion.Euler(0, 0, turn);
                // On a raised body or a big machine (a block itself), sorted by its foot just in front of the body, so people
                // pass in front of and behind it; on a flat one, on the floor.
                int body = FootOrder(machine.Y, StandArt.PropTie);
                // So is the part of what stands as it is drawn (a lever's handle, a sprinkler's head, a water wheel).
                bool standing = MachineArt.Stands(machine.Kind);
                parts.Part.sortingOrder = standing ? body + 1 : machine.Kind == TileType.Arm ? -13 : -15;
                parts.Load.sortingOrder = standing ? body + 2 : machine.Kind == TileType.Arm ? -12 : -14;
                // A filter shows the material it picks out while it carries nothing; a generator's fuel is not shown.
                bool carrying = machine.Carried != null && machine.Kind != TileType.Generator;
                bool picking = machine.Kind == TileType.Filter && !carrying && machine.Settings.Count > 0;
                parts.Load.enabled = carrying || picking;
                if (carrying) parts.Load.sprite = Sprites.Icon(machine.Carried);
                // With several picks, it shows each in turn.
                else if (picking) parts.Load.sprite = Sprites.Icon(machine.Settings[Mathf.FloorToInt(Time.time) % machine.Settings.Count]);
                parts.Load.transform.localScale = Vector3.one * (picking ? 0.6f : 1);
                if (machine.Kind == TileType.Arm)
                {
                    // In the claw.
                    float angle = (machine.Direction * 90 + swing) * Mathf.Deg2Rad;
                    parts.Load.transform.localPosition = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.45f;
                }
                else if (machine.Kind == TileType.Splitter || machine.Kind == TileType.Filter)
                {
                    parts.Load.transform.localPosition = center;
                }
                else
                {
                    parts.Load.transform.localPosition = center + new Vector3(step.X, step.Y, 0) * (machine.Progress - 0.5f);
                }
            }

            _gone.Clear();
            foreach (var pair in _machines)
            {
                if (_seen.Contains(pair.Key)) continue;
                Object.Destroy(pair.Value.Part.gameObject);
                Object.Destroy(pair.Value.Load.gameObject);
                _gone.Add(pair.Key);
            }
            foreach (int key in _gone) _machines.Remove(key);
            DrawWires();
        }

        // The person behind each stall in view, drawn as themselves and busy with their trade (PeopleArt), with the
        // counter drawn again over their legs.
        readonly Dictionary<int, (SpriteRenderer Figure, SpriteRenderer Counter, SpriteRenderer Awning)> _people =
            new Dictionary<int, (SpriteRenderer, SpriteRenderer, SpriteRenderer)>();
        readonly List<(int X, int Y, NpcDefinition Npc)> _stalls = new List<(int X, int Y, NpcDefinition Npc)>();
        const int PeopleRange = 18;

        void DrawPeople()
        {
            var map = _client.Map;
            _seen.Clear();
            _stalls.Clear();
            int cx = Mathf.FloorToInt(_self.Position.x), cy = Mathf.FloorToInt(_self.Position.y);
            var people = _client.Npcs?.Npcs;
            for (int y = cy - PeopleRange; y <= cy + PeopleRange && people != null; y++)
            {
                for (int x = cx - PeopleRange; x <= cx + PeopleRange; x++)
                {
                    if (!map.InBounds(x, y)) continue;
                    foreach (var npc in people)
                    {
                        if (map[x, y] == npc.Tile) _stalls.Add((x, y, npc));
                    }
                }
            }
            // Each person loops their own little motion (PeopleArt), started at a different time by where they stand.
            foreach (var (x, y, npc) in _stalls)
            {
                var tunic = Rgba.Hex(npc.Color);
                int frame = Mathf.FloorToInt(Time.time * PeopleArt.FramesPerSecond + x * 7 + y * 3) % PeopleArt.Frames;
                int stand = frame % CreatureArt.StandFrames;
                var figure = Sprites.Standing($"npc/{npc.Id}/{frame}",
                    () => PeopleArt.Person(npc.Id, tunic, frame) ?? HeroArt.Figure(HeroArt.Draw(Look.Down, HeroMove.Stand, stand, HeroGear.None, tunic)));
                int key = y * map.Width + x;
                _seen.Add(key);
                if (!_people.TryGetValue(key, out var person))
                {
                    var tile = npc.Tile;
                    person = (Renderer(_root.transform, "Merchant", null, Color.white),
                        Renderer(_root.transform, "Counter", Sprites.Centered("npc/counter", () => TileArt.MerchantCounter), Color.white),
                        Renderer(_root.transform, "Awning", Sprites.Centered($"npc/awning/{tile}", () => TileArt.Awning(tile)), Color.white));
                    _people[key] = person;
                }
                int order = FootOrder(y + 0.3f);
                person.Figure.sprite = figure;
                person.Figure.transform.localPosition = new Vector3(x + 0.5f, y + 0.3f, 0);
                person.Figure.sortingOrder = order;
                person.Counter.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0);
                person.Counter.sortingOrder = order + 2;
                // The awning on the tile above, over the person's head (and over anyone walking behind the stall).
                person.Awning.transform.localPosition = new Vector3(x + 0.5f, y + 1.5f, 0);
                person.Awning.sortingOrder = order + 3;
            }
            _gone.Clear();
            foreach (var pair in _people)
            {
                if (_seen.Contains(pair.Key)) continue;
                Object.Destroy(pair.Value.Figure.gameObject);
                Object.Destroy(pair.Value.Counter.gameObject);
                Object.Destroy(pair.Value.Awning.gameObject);
                _gone.Add(pair.Key);
            }
            foreach (int key in _gone) _people.Remove(key);
        }

        // The spots the side quests taken send to look at (quests.csv look), in their hours.
        IEnumerable<Vector3> LookSpots()
        {
            foreach (var quest in _client.CurrentQuests)
                if (quest.Taken && quest.Stage.InTime(_client.Clock) && _client.SpotOf(quest.Stage) is Vec2 at) yield return new Vector3(at.X, at.Y, 0);
        }

        // Each glints now and again while it is about on screen, so it can be found without a marker on the map.
        const float GlintSeconds = 1.1f;
        const float GlintSight = 16;
        float _glintIn;

        void GlintSpots(float deltaTime)
        {
            _glintIn -= deltaTime;
            if (_glintIn > 0) return;
            _glintIn = GlintSeconds;
            foreach (var spot in LookSpots())
                if (Vector3.Distance(spot, _self.Position) < GlintSight) AddFlash(spot + new Vector3(0, 0.2f, 0), 0.55f, StoryLabel, FlashKind.Sparkles);
        }

        // The people of the story at their places (Docs/Story.md, 2026-11-10), each in their look (PeopleArt.Look),
        // breathing and blinking; their names are drawn in DrawGui.
        readonly Dictionary<string, SpriteRenderer> _storyPeople = new Dictionary<string, SpriteRenderer>();
        readonly HashSet<string> _storySeen = new HashSet<string>();
        readonly List<string> _storyGone = new List<string>();
        // Those with the gold "!" over their heads now, for the playtests.
        internal HashSet<string> MarkedPeople { get; } = new HashSet<string>();
        readonly List<(CharacterDefinition Character, Vec2 At)> _storyInView = new List<(CharacterDefinition, Vec2)>();

        // A place's people for this player's story now: who, a point of their own (the blink's phase), where they are and
        // where they were a moment ago.
        IEnumerable<(CharacterDefinition Character, Vec2 Home, Vec2 At, Vec2 Before)> PeopleOf(PlaceSite site, long clock)
        {
            int day = _client.DayMinutes;
            foreach (var (now, before) in site.PeopleAt(clock, day, _client.StoryChoices).Zip(site.PeopleAt(clock - 6, day, _client.StoryChoices), (a, b) => (a, b)))
                yield return (now.Character, new Vec2(now.Character.Index, site.Center.X), now.At, before.At);
        }

        void DrawStoryPeople()
        {
            _storySeen.Clear();
            _storyInView.Clear();
            var self = new Vec2(_self.Position.x, _self.Position.y);
            long clock = _client.Clock;
            foreach (var site in _client.Places)
            {
                if (Vec2.Distance(self, site.Center) > PeopleRange + site.Radius) continue;
                // As this player's story has left them (EB7, PlaceSite.PeopleAt).
                foreach (var (character, home, at0, before) in PeopleOf(site, clock))
                {
                    // Where they are now on their day's round (PlaceSite.PersonAt), and a moment ago, to face the way
                    // they walk and bob as they go.
                    var at = at0;
                    if (Vec2.Distance(self, at) > PeopleRange) continue;
                    // Facing and bobbing go by their own way; where they are drawn is nudged clear of the others.
                    bool walking = Vec2.Distance(at, before) > 0.01f;
                    bool left = at.X < before.X - 0.005f;
                    // Seen the way they walk (PeopleArt.Views.cs).
                    var view = PeopleArt.ViewOf(at.X - before.X, at.Y - before.Y, walking);
                    at = Spread(character.Id, at);
                    _storyInView.Add((character, at));
                    var color = Rgba.Hex(string.IsNullOrEmpty(character.Color) ? "#8A7A6A" : character.Color);
                    int frame = Mathf.FloorToInt(Time.time * PeopleArt.FramesPerSecond + home.X * 7 + home.Y * 3) % PeopleArt.Frames;
                    // A step a bob while they walk (PeopleArt.WalkStep), the bob's phase as below.
                    float phase = Time.time * (character.Walk == "run" ? 16 : 10);
                    int step = PeopleArt.Walks(character.Look, view) ? PeopleArt.WalkStep(walking, phase) : 0;
                    var figure = step > 0
                        ? Sprites.Standing($"story/{character.Id}/{character.Look}/{view}/step{step}", () => PeopleArt.Look(character.Look, color, 0, view, step))
                        : Sprites.Standing($"story/{character.Id}/{character.Look}/{view}/{frame}", () => PeopleArt.Look(character.Look, color, frame, view));
                    _storySeen.Add(character.Id);
                    if (!_storyPeople.TryGetValue(character.Id, out var renderer))
                    {
                        renderer = Renderer(_root.transform, "Story " + character.Id, null, Color.white);
                        _storyPeople[character.Id] = renderer;
                    }
                    renderer.sprite = figure;
                    Turn(renderer, character.Look, view, walking, left);
                    float bob = walking ? Mathf.Abs(Mathf.Sin(phase)) * 0.07f : 0;
                    renderer.transform.localPosition = new Vector3(at.X, at.Y - 0.3f + bob, 0);
                    renderer.sortingOrder = FootOrder(at.Y - 0.3f);
                }
            }
            _storyGone.Clear();
            foreach (var pair in _storyPeople)
            {
                if (_storySeen.Contains(pair.Key)) continue;
                Object.Destroy(pair.Value.gameObject);
                _storyGone.Add(pair.Key);
            }
            foreach (string id in _storyGone) _storyPeople.Remove(id);
        }

        // The grown towns' people (Docs/Towns.md, Core Townsfolk): worked out once a town is near, drawn like the people of
        // the story (their look and colour, breathing, bobbing as they walk), no names.
        readonly Dictionary<PlaceSite, List<TownPerson>> _townsfolk = new Dictionary<PlaceSite, List<TownPerson>>();
        readonly List<SpriteRenderer> _townsfolkShown = new List<SpriteRenderer>();

        // Those of them near the player with something on their mind now, the nearest first (TownPerson.SaysAt, 주민 한마디,
        // Docs/StoryReview.md 2.4절): words over the head, never a talk to open. Two at most, so a square stays readable.
        const float SayReach = 7;
        const int SayMost = 2;
        readonly List<(float Far, Vector2 At, string Text)> _townSays = new List<(float, Vector2, string)>();
        static readonly Color TownSaysColor = new Color(0.93f, 0.9f, 0.8f);
        static readonly Color TownSaysPlate = new Color(0.07f, 0.06f, 0.05f, 0.62f);

        // What the towns' people say on the screen now (for the playtests): as last drawn, none of it past the screen's edge.
        internal string TownSaysShown { get; private set; } = "";
        internal readonly List<Rect> TownSaysAt = new List<Rect>();
        // How far from over the head the words may stand to keep clear.
        const float SayStrays = 90;

        void DrawTownSays()
        {
            string shown = "";
            int drawn = 0;
            if (Event.current.type == EventType.Repaint) TownSaysAt.Clear();
            var taken = _townSays.Count > 0 ? Covering.Concat(MayGiveWay).ToList() : null;
            foreach (var (_, at, text) in _townSays)
            {
                if (drawn == SayMost) break;
                Vector3 screen = _camera.WorldToScreenPoint(new Vector3(at.x, at.y + 1.05f, 0));
                if (screen.z < 0 || screen.x < 0 || screen.x > Screen.width || screen.y < 0 || screen.y > Screen.height) continue;
                Vector2 point = Ui.FromScreen(screen);
                string wrapped = Ui.Wrap(text, _labelStyle, 180);
                var size = _labelStyle.CalcSize(new GUIContent(wrapped));
                // A dark plate behind: the words were lost on a town's light cobbles (the web check, 2026-12-27).
                var plate = new Rect(point.x - size.x / 2 - 4, point.y - size.y - 1, size.x + 8, size.y + 2);
                // Off the HUD, the buttons and the one said before it, not far from the head: of one who stands under the
                // goal list nothing is heard, rather than half a line (2026-12-29).
                if (!(Ui.NearestClear(plate, taken, Ui.WordsRoom) is Rect clear) || Vector2.Distance(clear.center, plate.center) > SayStrays) continue;
                plate = clear;
                taken.Add(plate);
                drawn++;
                shown += (shown.Length > 0 ? " | " : "") + text;
                if (Event.current.type == EventType.Repaint) TownSaysAt.Add(plate);
                GUI.color = TownSaysPlate;
                GUI.DrawTexture(plate, Texture2D.whiteTexture);
                GUI.color = Color.white;
                Shadowed(new Rect(plate.x + 2, plate.y + 1, size.x + 4, size.y), wrapped, TownSaysColor, _labelStyle);
            }
            TownSaysShown = shown;
        }

        void DrawTownsfolk()
        {
            int used = 0;
            _townSays.Clear();
            StoryPast past = null;
            _townsfolkTurned = 0;
            var self = new Vec2(_self.Position.x, _self.Position.y);
            long clock = _client.Clock;
            var kinds = _client.Story?.Townsfolk;
            if (kinds != null && kinds.Count > 0)
            {
                foreach (var site in _client.Places)
                {
                    if (site.Radius == site.Definition.Radius || Vec2.Distance(self, site.Center) > PeopleRange + site.Radius) continue;
                    if (!_townsfolk.TryGetValue(site, out var people)) _townsfolk[site] = people = Townsfolk.Of(site, _client.Map, kinds, _client.Seed);
                    foreach (var person in people)
                    {
                        var at = person.At(clock, _client.DayMinutes);
                        if (Vec2.Distance(self, at) > PeopleRange) continue;
                        var before = person.At(clock - 6, _client.DayMinutes);
                        bool walking = Vec2.Distance(at, before) > 0.01f;
                        bool left = at.X < before.X - 0.005f;
                        var view = PeopleArt.ViewOf(at.X - before.X, at.Y - before.Y, walking);
                        at = Spread(person, at);
                        int frame = Mathf.FloorToInt(Time.time * PeopleArt.FramesPerSecond + person.Index * 5) % PeopleArt.Frames;
                        var color = Rgba.Hex(person.Kind.Color);
                        float phase = Time.time * (person.Kind.Walk == "run" ? 16 : 10) + person.Index;
                        int step = PeopleArt.Walks(person.Kind.Look, view) ? PeopleArt.WalkStep(walking, phase) : 0;
                        var figure = step > 0
                            ? Sprites.Standing($"town/{person.Kind.Look}/{person.Kind.Color}/{view}/step{step}", () => PeopleArt.Look(person.Kind.Look, color, 0, view, step))
                            : Sprites.Standing($"town/{person.Kind.Look}/{person.Kind.Color}/{view}/{frame}", () => PeopleArt.Look(person.Kind.Look, color, frame, view));
                        if (used == _townsfolkShown.Count) _townsfolkShown.Add(Renderer(_root.transform, "Townsfolk", null, Color.white));
                        var renderer = _townsfolkShown[used++];
                        renderer.enabled = true;
                        renderer.sprite = figure;
                        Turn(renderer, person.Kind.Look, view, walking, left);
                        if (view != PersonView.Front && PeopleArt.HasView(person.Kind.Look, view)) _townsfolkTurned++;
                        float bob = walking ? Mathf.Abs(Mathf.Sin(phase)) * 0.07f : 0;
                        renderer.transform.localPosition = new Vector3(at.X, at.Y - 0.3f + bob, 0);
                        renderer.sortingOrder = FootOrder(at.Y - 0.3f);
                        float far = Vec2.Distance(self, at);
                        if (person.Kind.Says.Count == 0 || far > SayReach) continue;
                        string says = person.SaysAt(clock, past ??= _client.Past);
                        if (says.Length > 0) _townSays.Add((far, new Vector2(at.X, at.Y), says));
                    }
                }
            }
            _townSays.Sort((a, b) => a.Far.CompareTo(b.Far));
            for (int i = used; i < _townsfolkShown.Count; i++) _townsfolkShown[i].enabled = false;
        }

        // How many of the towns' people are on the screen now (for the playtests).
        internal int TownsfolkShown => _townsfolkShown.Count(r => r.enabled);

        // How many of them are seen now from the side or the back in a drawing of their own (for the playtests).
        internal int TownsfolkTurned => _townsfolkTurned;
        int _townsfolkTurned;

        // A person of the towns turned the way they walk: a look drawn from the side looks right and is flipped to look
        // left, its front and back never flipped; a look with only a front is flipped by the way they last walked, as before.
        static void Turn(SpriteRenderer renderer, string look, PersonView view, bool walking, bool left)
        {
            if (PeopleArt.HasView(look, PersonView.Side)) renderer.flipX = view == PersonView.Side && left;
            else if (walking) renderer.flipX = left;
        }

        // Which of eight ways (y up is north).
        static string Compass(float dx, float dy)
        {
            string[] names = { "동", "북동", "북", "북서", "서", "남서", "남", "남동" };
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            return names[Mathf.RoundToInt((angle + 360) % 360 / 45f) % 8];
        }

        // The place the player stands in, last announced: entering another shows its name and line (Docs/Story.md).
        PlaceDefinition _placeAnnounced;

        void AnnouncePlace()
        {
            var here = _client.PlaceHere()?.Definition;
            if (here == _placeAnnounced) return;
            _placeAnnounced = here;
            if (here != null) ShowBanner(here.Name);
        }

        readonly List<SpriteRenderer> _chickens = new List<SpriteRenderer>();

        // A coop's chickens strut about in front of it, each on a slow loop of its own, now and then pecking. Only for
        // the look: the coop keeps them (World.Animals.cs).
        void DrawChickens()
        {
            int used = 0;
            foreach (var machine in _client.Machines())
            {
                if (World.HouseOf(machine.Kind) == null) continue;
                // Cows and sheep wander slower and wider than chickens.
                bool cows = machine.Kind == TileType.Barn;
                bool sheep = machine.Kind == TileType.Fold;
                bool big = cows || sheep;
                // Penned in (World.Grazes): they roam the pen's tiles instead, from one to another (2026-11-09).
                var pen = PenFor(machine);
                for (int i = 0; i < machine.Animals; i++)
                {
                    if (used == _chickens.Count) _chickens.Add(Renderer(_root.transform, "Chicken", null, Color.white));
                    var chicken = _chickens[used++];
                    chicken.enabled = true;
                    float t = Time.time * 0.45f + i * 1.7f + machine.X * 0.3f;
                    // Cows wander slower and wider.
                    if (big) t *= 0.6f;
                    var at = new Vector3(machine.X + 0.5f + Mathf.Sin(t) * (big ? 1.6f : 1.1f), machine.Y - (big ? 0.9f : 0.6f) + Mathf.Sin(t * 1.9f + i) * 0.35f, 0);
                    bool grazingNow = false;
                    if (pen != null)
                    {
                        float leg = Time.time / (big ? 5f : 3.5f) + i * 0.37f + machine.X * 0.11f;
                        int k = Mathf.FloorToInt(leg);
                        float f = Mathf.SmoothStep(0, 1, Mathf.Clamp01((leg - k) * 1.6f));
                        var from = pen[(i * 7 + k * 5) % pen.Count];
                        var to = pen[(i * 7 + (k + 1) * 5) % pen.Count];
                        at = new Vector3(Mathf.Lerp(from.X, to.X, f) + 0.5f, Mathf.Lerp(from.Y, to.Y, f) + 0.25f, 0);
                        t = (to.X - from.X) >= 0 ? 0 : Mathf.PI;
                        // Grazing when it has got there.
                        grazingNow = leg - k > 0.65f;
                    }
                    bool pecking = pen != null ? grazingNow : Mathf.Sin(t * 3.1f) > 0.6f;
                    int frame = pecking ? 1 : 0;
                    chicken.sprite = cows ? Sprites.Standing("animal/cow/" + frame, () => ItemArt.Cow(frame))
                        : sheep ? Sprites.Standing("animal/sheep/" + frame, () => ItemArt.Sheep(frame))
                        : Sprites.Standing("animal/chicken/" + frame, () => ItemArt.Chicken(frame));
                    // Facing the way it is going: left while sin falls.
                    chicken.flipX = Mathf.Cos(t) > 0;
                    chicken.transform.localPosition = at;
                    chicken.sortingOrder = FootOrder(at.y);
                }
            }
            for (int i = used; i < _chickens.Count; i++) _chickens[i].enabled = false;
        }

        // Doors (2026-11-09): a door stands open while a player is in its doorway or right beside it, and swings shut
        // once they have gone, with a creak and a thud. Only the look: monsters are kept out either way (World rules).
        const float DoorReach = 1.05f;
        // Less than a player stopped against the door stands from its middle (half a tile and their radius).
        const float LockedDoorReach = 0.8f;
        readonly HashSet<int> _openDoors = new HashSet<int>();
        bool _trampleHintShown;
        // How many doors stand open now, for the playtest.
        public int OpenDoors => _openDoors.Count;
        readonly HashSet<int> _doorsNear = new HashSet<int>();
        readonly List<int> _doorsShut = new List<int>();

        void SwingDoors()
        {
            var map = _client.Map;
            if (map == null || _objects == null || _self == null) return;
            _doorsNear.Clear();
            foreach (var body in _others.Values.Append(_self))
            {
                if (body == null) continue;
                int cx = Mathf.FloorToInt(body.Position.x), cy = Mathf.FloorToInt(body.Position.y);
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (!map.InBounds(x, y) || !TileMap.IsDoor(map[x, y])) continue;
                        // A locked door opens only for whoever steps into it, its owner: anyone else stops short of it.
                        float reach = map[x, y] == TileType.LockedDoor ? LockedDoorReach : DoorReach;
                        if (Vector2.Distance(body.Position, new Vector2(x + 0.5f, y + 0.5f)) <= reach) _doorsNear.Add(y * map.Width + x);
                    }
                }
            }
            foreach (int key in _doorsNear)
            {
                var cell = new Vector3Int(key % map.Width, key / map.Width, 0);
                bool opened = _openDoors.Add(key);
                // The door itself swings in the standing layer (StandArt.Kind.Door and Gate), which reads _openDoors.
                if (opened) Hear(Sound.Door, cell + new Vector3(0.5f, 0.5f, 0));
            }
            _doorsShut.Clear();
            foreach (int key in _openDoors) if (!_doorsNear.Contains(key)) _doorsShut.Add(key);
            foreach (int key in _doorsShut)
            {
                _openDoors.Remove(key);
                var cell = new Vector3Int(key % map.Width, key / map.Width, 0);
                if (!TileMap.IsDoor(map[cell.x, cell.y]) || !Shown(cell.x, cell.y)) continue;
                Hear(Sound.DoorShut, cell + new Vector3(0.5f, 0.5f, 0));
            }
        }

        // Each house's pen as last worked out, looked at again every two seconds.
        readonly Dictionary<(int, int), (float At, List<(int X, int Y)> Pen)> _pens = new Dictionary<(int, int), (float, List<(int X, int Y)>)>();

        List<(int X, int Y)> PenFor(MachineView house)
        {
            var key = (house.X, house.Y);
            if (_pens.TryGetValue(key, out var known) && Time.time - known.At < 2) return known.Pen;
            var step = Machine.Steps[house.Direction & 3];
            int fx = house.X + step.X, fy = house.Y + step.Y;
            var pen = World.Grazes(_client.Map, fx, fy, house.Animals) ? World.PenOf(_client.Map, fx, fy) : null;
            _pens[key] = (Time.time, pen);
            return pen;
        }

        readonly List<SpriteRenderer> _wires = new List<SpriteRenderer>();
        readonly List<MachineView> _nodes = new List<MachineView>();

        // A thin copper line between each pair of generators and power poles that are wired together (World.Wired),
        // sagging nowhere: it is seen from above.
        void DrawWires()
        {
            _nodes.Clear();
            foreach (var machine in _client.Machines())
            {
                if (World.IsPowerNode(machine.Kind)) _nodes.Add(machine);
            }
            int used = 0;
            for (int i = 0; i < _nodes.Count; i++)
            {
                for (int j = i + 1; j < _nodes.Count; j++)
                {
                    var a = _nodes[i];
                    var b = _nodes[j];
                    if (!World.Wired(a.X, a.Y, b.X, b.Y)) continue;
                    if (used == _wires.Count)
                    {
                        var wire = Renderer(_root.transform, "Wire", Shapes.Square, WireColor);
                        // Overhead: over everything that stands, under the dark.
                        wire.sortingOrder = DepthHighest + 5;
                        _wires.Add(wire);
                    }
                    var line = _wires[used++];
                    line.enabled = true;
                    // From the top of one pole to the other, where the insulators are.
                    var from = new Vector3(a.X + 0.5f, a.Y + MachineArt.WireHeight(a.Kind), 0);
                    var to = new Vector3(b.X + 0.5f, b.Y + MachineArt.WireHeight(b.Kind), 0);
                    var along = to - from;
                    line.transform.localPosition = (from + to) / 2;
                    line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
                    line.transform.localScale = new Vector3(along.magnitude, 1 / 16f, 1);
                }
            }
            for (int i = used; i < _wires.Count; i++) _wires[i].enabled = false;
        }

        static Sprite TurretBarrelSprite => Sprites.Centered("machine/turret", () => ItemArt.TurretBarrel);

        readonly Dictionary<int, float> _turretAim = new Dictionary<int, float>();
        readonly List<(SpriteRenderer Line, float Age)> _tracers = new List<(SpriteRenderer, float)>();
        const float TracerSeconds = 0.12f;

        // A storm: now and then lightning lights the whole cave for a moment through the cracks above, and thunder rolls.
        float _lightning;
        float _nextLightning = 4;

        void UpdateStorm(bool storm, float deltaTime)
        {
            _lightning = Mathf.Max(0, _lightning - deltaTime);
            if (!storm) return;
            _nextLightning -= deltaTime;
            if (_nextLightning > 0) return;
            _nextLightning = 6 + UnityEngine.Random.value * 9;
            _lightning = 0.18f;
            Sounds.Play(Sound.Thunder, 0.8f);
        }

        // On a rainy day thin drops fall through the view: rain from the land above seeping down (World.IsRainy).
        readonly List<SpriteRenderer> _raindrops = new List<SpriteRenderer>();
        static readonly Color RainColor = new Color(0.6f, 0.75f, 1f, 0.35f);
        const int RainDrops = 40;

        void UpdateRain(float deltaTime)
        {
            // No rain seeps down into a dungeon's pocket (묶음 5a).
            var weather = _client.InPocket ? Weather.Clear : World.WeatherOf(Calendar.Day(_client.Clock));
            bool raining = weather is Weather.Rain or Weather.Storm;
            UpdateStorm(weather == Weather.Storm, deltaTime);
            if (!raining)
            {
                foreach (var drop in _raindrops) drop.enabled = false;
                return;
            }
            // A storm pours down harder and slants more.
            bool storm = weather == Weather.Storm;
            int wanted = storm ? RainDrops * 2 : RainDrops;
            var fall = storm ? new Vector3(-0.45f, -1, 0) * 13 : new Vector3(-0.2f, -1, 0) * 9;
            var centre = _camera.transform.position;
            float height = _camera.orthographicSize * 2 + 2;
            float width = height * _camera.aspect + 2;
            for (int i = 0; i < _raindrops.Count; i++) _raindrops[i].enabled = i < wanted;
            while (_raindrops.Count < wanted)
            {
                var drop = Renderer(_root.transform, "Rain", Shapes.Square, RainColor);
                drop.sortingOrder = 29;
                drop.transform.localScale = new Vector3(1 / 16f, 0.5f, 1);
                drop.transform.localPosition = centre + new Vector3((UnityEngine.Random.value - 0.5f) * width, (UnityEngine.Random.value - 0.5f) * height, 0);
                _raindrops.Add(drop);
            }
            foreach (var drop in _raindrops)
            {
                if (!drop.enabled) continue;
                var at = drop.transform.localPosition + fall * deltaTime;
                // Wrapped round the view as it moves.
                if (at.y < centre.y - height / 2) at.y += height;
                if (at.x < centre.x - width / 2) at.x += width;
                if (at.x > centre.x + width / 2) at.x -= width;
                if (at.y > centre.y + height / 2) at.y -= height;
                at.z = 0;
                drop.transform.localPosition = at;
            }
        }

        void AddTracer(Vector3 from, Vector3 to, Color? color = null)
        {
            var line = Renderer(_root.transform, "Tracer", Shapes.Square, color ?? TracerColor);
            line.sortingOrder = 31;
            var along = to - from;
            line.transform.localPosition = (from + to) / 2;
            line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            line.transform.localScale = new Vector3(along.magnitude, 1 / 16f, 1);
            _tracers.Add((line, 0));
        }

        void UpdateTracers(float deltaTime)
        {
            for (int i = _tracers.Count - 1; i >= 0; i--)
            {
                var (line, age) = _tracers[i];
                age += deltaTime;
                if (age >= TracerSeconds)
                {
                    Object.Destroy(line.gameObject);
                    _tracers.RemoveAt(i);
                    continue;
                }
                var tint = line.color;
                line.color = new Color(tint.r, tint.g, tint.b, TracerColor.a * (1 - age / TracerSeconds));
                _tracers[i] = (line, age);
            }
        }

        static Sprite DrillBitSprite => Sprites.Centered("machine/drill", () => ItemArt.DrillBit);

        static Sprite ChevronSprite => Sprites.Centered("machine/chevron", () => ItemArt.Chevron);

        static Sprite SplitterSprite => Sprites.Centered("machine/splitter", () => ItemArt.SplitterArrows);

        static Sprite ArmSprite => Sprites.Centered("machine/arm", () => ItemArt.RobotArm);

        static Sprite SprinklerSprite => Sprites.Centered("machine/sprinkler", () => ItemArt.SprinklerHead);

        static Sprite ReelSprite => Sprites.Centered("machine/reel", () => ItemArt.HarvesterReel);

        static Sprite WheelSprite => Sprites.Centered("machine/wheel", () => ItemArt.WaterWheel);

        static Sprite LeverSprite => Sprites.Centered("machine/lever", () => ItemArt.LeverHandle);

        // The big machines stand as blocks over their four tiles, from their foot (2026-11-11).
        static Sprite BigAssemblerSprite => Sprites.Standing("machine/big_assembler", () => PropArt.Raised(TileArt.BigAssembler, PropArt.BigLift));
        static Sprite BigSmelterSprite => Sprites.Standing("machine/big_smelter", () => PropArt.Raised(TileArt.BigSmelter, PropArt.BigLift));

        static Sprite[] _flameSprites;

        static Sprite[] FlameSprites => _flameSprites ??= Enumerable.Range(0, ItemArt.FlameFrames)
            .Select(frame => Sprites.Centered("machine/flame" + frame, () => ItemArt.Flame(frame))).ToArray();

        static readonly Color PoweredTint = new Color(1f, 1f, 0.7f);

        static readonly Color OffTint = new Color(0.5f, 0.5f, 0.56f);
        static readonly Color LevelColor = new Color(1f, 0.85f, 0.35f);
        static readonly Color FondColor = new Color(1f, 0.55f, 0.7f);
        static readonly Color OffLabel = new Color(1f, 0.55f, 0.45f);
        static readonly Color SleepLabel = new Color(0.75f, 0.85f, 1f);
        static readonly Color RiftColor = new Color(0.7f, 0.45f, 1f);
        // A field elite's glow and name: a leader's gold, a champion's blue (as the elites of the games they come from).
        static readonly Color EliteGold = new Color(1f, 0.78f, 0.25f);
        static readonly Color ChampionBlue = new Color(0.45f, 0.72f, 1f);
        static readonly Color EliteLineColor = new Color(0.95f, 0.88f, 0.72f);
        // Monsters come for the ward stone glow orange; turret shots are a brief yellow streak.
        static readonly Color DefenseColor = new Color(1f, 0.55f, 0.2f);
        static readonly Color TracerColor = new Color(1f, 0.9f, 0.45f, 0.9f);
        static readonly Color FrostShot = new Color(0.55f, 0.85f, 1f, 0.9f);
        static readonly Color FireShot = new Color(1f, 0.5f, 0.2f, 0.9f);
        static readonly Color BoltShot = new Color(0.65f, 0.9f, 1f, 0.95f);
        static readonly Color ShellTrail = new Color(0.85f, 0.8f, 0.7f, 0.85f);
        static readonly Color RepairBeam = new Color(0.55f, 1f, 0.7f, 0.8f);
        static readonly Color WireColor = new Color(0.78f, 0.45f, 0.2f, 0.85f);
        static readonly Color PowerLabel = new Color(1f, 0.85f, 0.45f);

        // The belts as they lie (BeltArt, 2026-11-25): kind, facing, how it is fed and the frame. Made when first seen.
        readonly Dictionary<int, (TileType Kind, int Facing)> _beltWays = new Dictionary<int, (TileType, int)>();
        MachineArt.Lookup _beltAt;
        static readonly Sprite[] BeltSprites = new Sprite[2 * 4 * 3 * BeltArt.Frames];
        static readonly Sprite[] HoodSprites = new Sprite[4 * BeltArt.Frames];

        static Sprite BeltSprite(bool fast, int facing, int feed, int frame)
        {
            facing &= 3;
            int index = (((fast ? 1 : 0) * 4 + facing) * 3 + feed) * BeltArt.Frames + frame;
            var sprite = BeltSprites[index];
            if (sprite != null) return sprite;
            return BeltSprites[index] = Sprites.Centered($"machine/belt/{index}", () => BeltArt.Belt(fast, facing, feed, frame));
        }

        static Sprite HoodSprite(int facing, int frame)
        {
            facing &= 3;
            int index = facing * BeltArt.Frames + frame;
            var sprite = HoodSprites[index];
            if (sprite != null) return sprite;
            return HoodSprites[index] = Sprites.Centered($"machine/hood/{index}", () => BeltArt.Underground(facing, frame));
        }

        void DrawProjectiles(float deltaTime)
        {
            EndAim();
            EnemyShotCount = 0;
            _seen.Clear();
            foreach (var projectile in ProjectilesToDraw())
            {
                _seen.Add(projectile.Id);
                bool isNew = !_projectiles.TryGetValue(projectile.Id, out var renderer);
                if (isNew)
                {
                    // A player's is a glowing ball in the colour of its tags, a little larger than it really is so it
                    // reads, or an arrow pointing the way it flies; an enemy's is a spiked ball.
                    bool arrow = projectile.Friendly && (projectile.Tags & SkillTag.Ranged) != 0;
                    var color = projectile.Friendly ? Palette.Of(projectile.Tags) : ProjectileColor;
                    // The vein eater's are rocks (2026-11-12).
                    bool rock = !projectile.Friendly && _bossInView?.Id == "vein_eater";
                    // The samurai's are crescents of light, the blade's cut flying (2026-11-12).
                    bool crescent = !projectile.Friendly && _bossInView?.Id == "shrine_samurai";
                    // The silk mother's are gobs of venom (2026-11-13).
                    bool venom = !projectile.Friendly && _bossInView?.Id == "silk_mother";
                    // Every other enemy's is drawn in what it is made of, at its size and angle, tail and all
                    // (WorldView.Shots.cs, E2); the three above keep their picture and only end as the others do.
                    bool own = !projectile.Friendly && !rock && !crescent && !venom;
                    var enemy = projectile.Friendly ? null : MakeEnemyShot(projectile, own);
                    var sprite = arrow ? ArrowSprite : projectile.Friendly ? OrbSprite : rock ? RockSprite : crescent ? CrescentSprite : venom ? VenomGlobSprite : EnemyShotSprite(enemy, 0);
                    // A weapon kind's own shot (BasicAttack.Look): a crossbow's bolt, a spinning boomerang, an orb's
                    // ball in its ring, a wand's spark.
                    var look = projectile.Friendly ? projectile.Look : ShotLook.Plain;
                    if (look != ShotLook.Plain)
                    {
                        sprite = ShotSprite(look);
                        arrow = look == ShotLook.Bolt || look == ShotLook.Boomerang || look == ShotLook.Shield || look == ShotLook.Bullet || look == ShotLook.Shell;
                        _shotLooks[projectile.Id] = (look, color, projectile.Radius);
                        KindShotsShown++;
                        LastShotLook = look;
                    }
                    renderer = Renderer(_root.transform, "Projectile", sprite, arrow ? Color.Lerp(Color.white, color, 0.3f) : own || rock || venom ? Color.white : crescent ? SteelColor : color);
                    float across = sprite.rect.height / Sprites.PixelsPerUnit;
                    renderer.transform.localScale = Vector3.one * (arrow || own ? 1 : Mathf.Max(1, projectile.Radius * (projectile.Friendly ? 2.6f : 2) / across));
                    if (!own) renderer.transform.localRotation = Quaternion.Euler(0, 0, projectile.Velocity.Angle * Mathf.Rad2Deg);
                    renderer.sortingOrder = 20000;
                    _projectiles[projectile.Id] = renderer;
                    if (projectile.Friendly) _shotInk[projectile.Id] = (ByNearest(new Vector3(projectile.Position.X, projectile.Position.Y, 0)), renderer.color);
                }
                if (_shotInk.TryGetValue(projectile.Id, out var inked)) renderer.color = Faded(inked.Color, inked.Color.a * InkOf(inked.By));
                renderer.transform.localPosition = new Vector3(projectile.Position.X, projectile.Position.Y, 0);
                if (projectile.Friendly && (projectile.Look == ShotLook.Boomerang || projectile.Look == ShotLook.Shield))
                    renderer.transform.localRotation = Quaternion.Euler(0, 0, -(Time.time * 1080 + projectile.Id * 47) % 360);
                // A skill's projectile is drawn by the skill's own effect instead (WorldView.SkillFx); the plain one
                // stays, unseen, for its light.
                renderer.enabled = !DrawSkillShot(projectile, isNew, deltaTime);
                // A monster's shot from the sheet is the enemy's shot in what its monster is made of (WorldView.MonsterFx).
                if (!projectile.Friendly) DrawMonsterShot(projectile, isNew, renderer);
                // A boss's, new this frame: its volley flashes once where it was let fly (F2, FlashFired).
                if (isNew && !projectile.Friendly && projectile.Id < StagedIds && !_mobShots.ContainsKey(projectile.Id)) _firedNow.Add(projectile);
                if (!projectile.Friendly) BeatEnemyShot(projectile.Id, renderer);
                // One stuck in the floor stands there (the apostle's, EB10).
                if (projectile.Look == ShotLook.Quill || projectile.Look == ShotLook.WhiteQuill) StandQuill(projectile, renderer);
                // The silk mother's venom sheds drops as it flies.
                if (!projectile.Friendly && _bossInView?.Id == "silk_mother" && UnityEngine.Random.value < 0.3f)
                    Drip(new Vector3(projectile.Position.X, projectile.Position.Y, 0), VenomColor);
                // The samurai's crescents shed petals as they fly.
                if (!projectile.Friendly && _bossInView?.Id == "shrine_samurai" && UnityEngine.Random.value < 0.45f)
                    Petals(new Vector3(projectile.Position.X, projectile.Position.Y, 0), -new Vector3(projectile.Velocity.X, projectile.Velocity.Y, 0), 1, 1.5f, 0.8f, 0.2f);
            }

            FlashFired();
            _gone.Clear();
            foreach (var pair in _projectiles)
            {
                if (_seen.Contains(pair.Key)) continue;
                if (_shotLooks.TryGetValue(pair.Key, out var shotLook))
                {
                    _by = _shotInk.TryGetValue(pair.Key, out var shotInk) ? shotInk.By : FxBy.Mine;
                    _shotLooks.Remove(pair.Key);
                    ShotEnds(shotLook.Look, pair.Value.transform.localPosition, pair.Value.transform.localEulerAngles.z, shotLook.Color, shotLook.Radius);
                    _by = FxBy.None;
                    // Its ShotSpent may still be on its way.
                    _endedShots[_endedNext++ % _endedShots.Length] = pair.Key;
                }
                // An enemy's ends in a ring and bits, the rocks and a monster's too; venom and crescents end their way.
                EnemyShotGone(pair.Key, pair.Value.transform.localPosition, pair.Value.sprite != CrescentSprite && pair.Value.sprite != VenomGlobSprite);
                // A crescent breaks into petals and a few sparks of steel, a glob of venom into drops (E6).
                if (pair.Value.sprite == CrescentSprite)
                {
                    Petals(pair.Value.transform.localPosition, Vector3.up, 4, 1.5f, 0.8f, 0.3f);
                    Chips(pair.Value.transform.localPosition, Vector3.up, FxRamp.Steel, 4, 12, 360);
                }
                else if (pair.Value.sprite == VenomGlobSprite) Chips(pair.Value.transform.localPosition, Vector3.up, FxRamp.Heal, 6, 12, 360);
                Object.Destroy(pair.Value.gameObject);
                _gone.Add(pair.Key);
            }
            foreach (int id in _gone)
            {
                _projectiles.Remove(id);
                _shotInk.Remove(id);
                SkillShotGone(id);
                MonsterShotGone(id);
            }
            UpdateShotPops(deltaTime);
        }

        // The ids of the last weapon shots this screen drew the end of, round and round.
        readonly int[] _endedShots = new int[64];
        int _endedNext;
        // For the playtests: shots over before they were ever drawn, whose end showed all the same.
        public int UnseenShotEnds { get; private set; }

        // How a weapon kind's own shot ends (World.EndSeen).
        void ShotEnds(ShotLook look, Vector3 at, float degrees, Color color, float radius)
        {
            if (look == ShotLook.Orb) OrbBurst(at, color, radius);
            // A wand's spark ends in a small star (the barrage's sparks and its plain shots alike).
            else if (look == ShotLook.Spark && Feel.SkillFx)
            {
                var spark = AddFx(FxProgram.Cast, SkillFx.SparkHit, at, new FxContext { Main = FxRamp.Steel }, true);
                if (spark != null) spark.By = _by;
            }
            // A gun's round ends in splinters thrown back, a cannon's shell in its burst.
            else if (look == ShotLook.Bullet || look == ShotLook.Shell) RoundGone(at, degrees, look);
        }

        // A shot is over (SimEventType.ShotSpent). One that was drawn ends as it is taken away (DrawProjectiles); one let go
        // against a body never was, and ends here.
        void ShotSpent(SimEvent e)
        {
            if (_projectiles.ContainsKey(e.Source) || System.Array.IndexOf(_endedShots, e.Source) >= 0) return;
            UnseenShotEnds++;
            var at = new Vector3(e.Position.X, e.Position.Y, 0);
            _by = ByNearest(at);
            ShotEnds(World.SpentLook(e.Amount), at, e.Direction.Angle * Mathf.Rad2Deg, Palette.Of(e.Tags | SkillTag.Magic), World.SpentRadius(e.Amount));
        }

        static Sprite ArrowSprite => Sprites.Centered("shot/arrow", () => ItemArt.Arrow);

        static Sprite OrbSprite => Sprites.Centered("shot/orb", () => ItemArt.Orb);

        static Sprite ShotSprite(ShotLook look) => look switch
        {
            ShotLook.Bolt => Sprites.Centered("shot/bolt", () => ItemArt.CrossbowBolt),
            ShotLook.Boomerang => Sprites.Centered("shot/boomerang", () => ItemArt.BoomerangShot),
            ShotLook.Orb => Sprites.Centered("shot/orbshot", () => ItemArt.OrbShot),
            ShotLook.Spark => Sprites.Centered("shot/spark", () => ItemArt.Spark),
            ShotLook.Shield => Sprites.Centered("shot/shield", () => ItemArt.ShieldShot),
            ShotLook.Bullet => Sprites.Centered("shot/bullet", () => ItemArt.BulletShot),
            ShotLook.Shell => Sprites.Centered("shot/shell", () => ItemArt.ShellShot),
            _ => OrbSprite,
        };

        // Players' shots of a kind with its own look, to end in their way when they go (an orb's burst).
        readonly Dictionary<int, (ShotLook Look, Color Color, float Radius)> _shotLooks = new Dictionary<int, (ShotLook, Color, float)>();
        // Whose each of them is, by the player it was first seen nearest to, and the colour it was made in.
        readonly Dictionary<int, (FxBy By, Color Color)> _shotInk = new Dictionary<int, (FxBy, Color)>();
        public int OrbBurstsShown { get; private set; }
        // For the playtest (Docs/Weapons.md 묶음 B): the kind one strikes with, how long one's last strike's picture
        // runs, the jolt and the hit stop one's last blow that landed gave, and the kinds' own shots drawn.
        public string HeldStyle => _self.Gear.Style.ToString();
        public float StrikeLengthShown => _self.StrikeLength;
        public float LastBlowShake { get; private set; }
        public float LastBlowStop { get; private set; }
        public int KindShotsShown { get; private set; }
        // For the playtests: bodies shaking afraid now (광기의 함성).
        public int TremblingShown => _others.Values.Count(b => b.Trembling);
        // One's own basic attacks let go with a sound to hear, and swings drawn with an arc to see (the weapon audit's
        // web half, 2026-11-28: the sword's feel had made both nothing).
        public int OwnAttackSounds { get; private set; }
        public int OwnArcsShown { get; private set; }
        public ShotLook LastShotLook { get; private set; }

        // Where an orb's shot stops it bursts (World: weapon_kinds.csv burst 1.3 tiles): a flash and a ring of its
        // colour that wide, and a small jolt if it is near (WeaponFeel.Burst).
        void OrbBurst(Vector3 at, Color color, float radius)
        {
            OrbBurstsShown++;
            float wide = 1.3f * Mathf.Max(1, radius / 0.25f);
            AddFlash(at, wide * 1.4f, color, FlashKind.Burst);
            Shockwave(at, wide, Color.Lerp(Color.white, color, 0.5f));
            Hear(Sound.Boom, at, 0.35f);
            if (Vector3.Distance(at, _self.Position) < 6) _shake = Mathf.Max(_shake, WeaponFeel.Of(HeroStyle.Orb).Burst);
        }

        float _starfallShown = -100;
        float _greatStarShown = -100;
        // Starfall banners shown (LC2, the playtest's "starfall").
        public int StarfallsShown { get; private set; }
        public int GreatStarsShown { get; private set; }

        void Show(SimEvent e)
        {
            _by = ByOf(e);
            ShowEvent(e);
            _by = FxBy.None;
        }

        // The least pickaxe that digs the tile there (tiles.csv pickaxe), by name: every ore wants the grade before its own.
        string PickaxeFor(Vec2 at)
        {
            int needs = _client.Tiles.Find(_client.Map[TileMap.Cell(at.X), TileMap.Cell(at.Y)])?.Pickaxe ?? 0;
            var pickaxe = _client.Loot.Bases.Where(b => b.IsPickaxe && b.Level >= needs).OrderBy(b => b.Level).FirstOrDefault();
            return pickaxe != null ? pickaxe.Name : "더 좋은 곡괭이";
        }

        void ShowEvent(SimEvent e)
        {
            // The things to find in the rooms (WorldView.Pois.cs).
            if (ShowPoi(e) || ShowTravel(e) || ShowPace(e) || ShowDungeon(e)) return;
            switch (e.Type)
            {
                case SimEventType.Cue:
                    if (e.Amount == World.CueLou)
                    {
                        DemonLouStruck(new Vector3(e.Position.X, e.Position.Y, 0));
                        break;
                    }
                    ShowCue(e);
                    break;
                case SimEventType.Rage:
                    if (Find(e.Source) is { } raging) ShowRage(e, raging.Root.localPosition);
                    break;
                // The stars fell (World.Starfall.cs): one event for each site, so the banner only once for each star.
                case SimEventType.Starfall:
                    if (e.Target == World.GreatStar)
                    {
                        if (Time.time - _greatStarShown <= 5) break;
                        _greatStarShown = Time.time;
                        GreatStarsShown++;
                        ShowBanner("더 큰 별이 떨어졌다! 모래·호수·용암의 깊은 곳에서 오리하르콘이 빛난다");
                        Sounds.Play(Sound.Thunder, 1f);
                        break;
                    }
                    if (Time.time - _starfallShown > 5)
                    {
                        _starfallShown = Time.time;
                        StarfallsShown++;
                        ShowBanner("별이 떨어졌다! 깊은 곳에 별이 떨어진 곳이 생겼다");
                        Sounds.Play(Sound.Thunder, 0.8f);
                    }
                    break;
                // Come late to a fight under way: its fog wall keeps them out (Docs/BossEncounters.md 2절).
                case SimEventType.BossShut:
                    if (e.Target == _client.PlayerId) ShowBanner("싸움 중 — 들어갈 수 없다");
                    break;
                // BE5: [부르기] at a felled boss's empty place.
                case SimEventType.BossCall:
                    if (e.Amount == World.CallRefused)
                    {
                        if (e.Target == _client.PlayerId) ShowBanner("이 부름으로는 깨어나지 않는다 — 이 보스를 부를 부름 아이템이 있어야 한다");
                        break;
                    }
                    var called = new Vector3(e.Position.X, e.Position.Y, 0);
                    Hear(Sound.Thunder, called, 0.6f);
                    AddFlash(called, 3f, CallSpotColor, FlashKind.Ring);
                    if (Vector3.Distance(called, _self.Position) < 24) ShowBanner($"부름이 울린다 — {World.CallSeconds:0}초 뒤 보스가 온다");
                    break;
                case SimEventType.PhaseChanged:
                    PhaseShown(e);
                    break;
                case SimEventType.Attack:
                    var attacker = Find(e.Source);
                    if (attacker == null) break;
                    // From inside the void devourer's belly: no swing of a weapon, a blow on its walls.
                    if (attacker == _self && _client.Swallowed)
                    {
                        BeatBelly();
                        break;
                    }
                    // Players' basic attacks come in a combo (World.ComboStepOf): a downward cut, a cut back up, and a
                    // finisher that winds up, lunges twice as far and sweeps wider. Monsters and bosses only lunge.
                    var kind = World.AttackKindOf(e.Amount);
                    int step = attacker.Kind == BodyKind.Player ? World.ComboStepOf(e.Amount) : 0;
                    bool finisher = step == World.ComboSteps - 1;
                    attacker.Combo = step;
                    attacker.LungeTime = LungeSeconds;
                    // Each weapon kind's own feel (WeaponFeel, Docs/Feel.md): heavier lunges, a crossbow's kick back.
                    var feel = attacker.Kind == BodyKind.Player ? WeaponFeel.Of(attacker.Gear.Style) : WeaponFeel.Sword;
                    attacker.LungeReach = (finisher ? 2 : 1) * feel.Lunge;
                    attacker.Lunge = new Vector2(e.Direction.X, e.Direction.Y).normalized;
                    if (attacker.Kind == BodyKind.Player)
                    {
                        // The step's own motion with the weapon in hand (HeroArt), for as long as its picture takes. A
                        // strike straight on the last one starts past its lead-in: the weapon is already up. A bow or
                        // staff struck at something placed is a poke with it.
                        // Each weapon kind strikes its own way (HeroStyle, Docs/Weapons.md 묶음 B); a spear's thrusts
                        // are its swings.
                        var held = attacker.Gear.Kind;
                        var style = attacker.Gear.Style;
                        if (kind == BasicAttackKind.Swing && (held == HeroWeapon.Bow || held == HeroWeapon.Staff) && style != HeroStyle.Spear) Start(attacker, Motion.Thrust);
                        else
                        {
                            var move = (HeroMove)((int)HeroMove.Attack1 + step);
                            bool chained = attacker.StrikeTime > 0;
                            attacker.StrikeLength = HeroArt.SecondsOf(move, style);
                            attacker.StrikeTime = attacker.StrikeLength - (chained ? HeroArt.ChainSeconds(move, style) : 0);
                            attacker.Motion = Motion.None;
                            attacker.MotionTime = 0;
                        }
                        BeastBlow(attacker, step);
                    }
                    else
                    {
                        attacker.StrikeLength = finisher ? StrikeSeconds * 1.4f : StrikeSeconds;
                        attacker.StrikeTime = attacker.StrikeLength;
                    }
                    // A spirit just darts at what it strikes; the hit makes the sound.
                    if (attacker.Kind == BodyKind.Minion) break;
                    // A boss swings with its own weight (HearSwing), not a player's weapon.
                    if (attacker.Kind == BodyKind.Boss && kind == BasicAttackKind.Swing && !NotABlade(attacker))
                    {
                        // The shrine samurai's draw has its own cut (SamuraiDraws).
                        if (attacker.Id == "shrine_samurai") SamuraiDraws(attacker);
                        else HearSwing(attacker, 1);
                        break;
                    }
                    // A call, a spell or a shot let go by a monster or boss is not a blade's swing: its own picture and
                    // sound come where it lands (2026-11-28, the owner: the mycelium mother's call drew a sword's arc
                    // and swished after its circle).
                    if (NotABlade(attacker)) break;
                    // The finisher's heavier whoosh as loud as the swings before it (2026-11-28, the owner: the last
                    // swing was too loud; the made-in-code whoosh is longer and louder than the recorded swing).
                    bool heavySwing = kind == BasicAttackKind.Swing && (finisher || feel.HeavySound);
                    float swingVolume = (heavySwing ? FinisherSwingVolume : 1) * feel.Volume;
                    Hear(feel.SwingSound(kind, finisher), attacker.Position, swingVolume);
                    if (attacker == _self && swingVolume > 0) OwnAttackSounds++;
                    if (finisher && attacker == _self) _shake = Mathf.Max(_shake, 0.04f * feel.Heavy);
                    if (feel.Kick > 0 && attacker == _self) _shake = Mathf.Max(_shake, feel.Kick * (finisher ? 1.6f : 1));
                    // Shots show as their projectile (a finisher's is bigger), with a puff where it leaves; only swings
                    // draw the arc. A bow is drawn and let go, a staff raised and thrust (the attack's own motion).
                    if (kind != BasicAttackKind.Swing)
                    {
                        if (Muzzle(attacker, e.Direction.Angle)) break;
                        // A bow's is a small one at the end of the bow: bigger, it was broader than the arrow going out of it.
                        bool strung = attacker.Kind == BodyKind.Player && attacker.Gear.Kind == HeroWeapon.Bow;
                        if (strung) attacker.LetGoAt = Time.time;
                        if (finisher) AddFlash(attacker.Position + (Vector3)(attacker.Lunge * (strung ? 0.6f : 0.45f)), strung ? 0.16f : 0.35f, ImpactWhite, FlashKind.Ring);
                        break;
                    }
                    attacker.SwingTime = SwingSeconds;
                    attacker.Swing.transform.localRotation = Quaternion.Euler(0, 0, e.Direction.Angle * Mathf.Rad2Deg);
                    // The second cut comes back up: the crescent mirrored across the way it points. The finisher is bigger.
                    float arc = feel.Arc * (finisher ? FinisherSwingScale(attacker) : 1);
                    attacker.Swing.transform.localScale = new Vector3(arc, arc * feel.Thin * (step == 1 ? -1 : 1), 1);
                    if (attacker == _self && arc > 0 && feel.Thin > 0) OwnArcsShown++;
                    break;
                case SimEventType.Hit:
                    var target = Find(e.Target);
                    if (target == null) break;
                    if (target.Kind == BodyKind.Monster) Sounds.PlayCreatureAt(target.Id, Voice.Hurt, target.Position, _self.Position, 0.45f);
                    target.FlashTime = FlashSeconds;
                    target.HurtTime = HurtSeconds;
                    bool hurtsMe = e.Target == _client.PlayerId;
                    var hitter = Find(e.Source);
                    BunkerStruck(target, hitter);
                    // A finisher's blow: the hitter is a player still in the strike of the combo's last step.
                    bool heavy = hitter != null && hitter.Kind == BodyKind.Player && hitter.Combo == World.ComboSteps - 1 && hitter.StrikeTime > 0;
                    // A weapon's elemental hit (World.AddElements) in its element's colour, a little aside of the blow's own number.
                    // Any other hit of an element too, and ▲ or ▼ with it for how the one struck takes it (ElementMarks).
                    var element = World.ElementOfCause(e.Cause);
                    if (element == SkillTag.None) element = World.ElementsOf(e.Tags);
                    float taken = hurtsMe ? 1 : TakenBy(target, element);
                    string sign = ElementMarks.Sign(taken);
                    if (sign == ElementMarks.Weak) WeakNumbersShown++;
                    if (sign == ElementMarks.Resist) ResistNumbersShown++;
                    var color = hurtsMe ? HurtNumber : element != SkillTag.None ? Palette.Of(element) : e.Critical ? CritNumber : Color.white;
                    // A blow a guard turned (the Guarded event comes just before its hit): its number is grey and never big.
                    // (within a moment of it: on the web the two can be handled a frame apart)
                    bool guarded = !hurtsMe && e.Target == _guardedId && Time.unscaledTime - _guardedAt < GuardedWindow;
                    if (guarded)
                    {
                        color = GuardedColor;
                        GuardedNumbersShown++;
                    }
                    // Knocked back a little, away from whoever struck, and a star on its near side where the blow landed.
                    // (A turret's blow comes from the turret, not from its owner.)
                    var gun = GunBehind(e.Source, hitter, target);
                    var away = gun != null ? (Vector2)(target.Position - gun.At) : hitter != null ? (Vector2)(target.Position - hitter.Position) : Vector2.zero;
                    // The striker's weapon kind's feel (WeaponFeel): a heavy one knocks further, stops longer, shakes more.
                    var blowFeel = hitter != null && hitter.Kind == BodyKind.Player ? WeaponFeel.Of(hitter.Gear.Style) : WeaponFeel.Sword;
                    // The number pops, leans away from the blow and stands beside the others off the same body (E7).
                    AddNumber(target.Id == DragonId ? DragonMet(target, new Vector2(e.Direction.X, e.Direction.Y)) : target.Id == HydraId ? HydraMet(target, new Vector2(e.Direction.X, e.Direction.Y)) : target.Position, e.Target, sign + (e.Critical && !guarded ? e.Amount + "!" : e.Amount.ToString()), color, (e.Critical || heavy || taken > 1.001f) && !guarded,
                        away.sqrMagnitude > 1e-4f ? away.normalized.x : 0, small: taken < 0.999f);
                    if (away.sqrMagnitude > 1e-4f)
                    {
                        target.Knock = away.normalized;
                        target.KnockTime = KnockSeconds;
                        target.KnockReach = (heavy ? 2.5f : e.Critical ? 1.6f : 1) * blowFeel.Knock;
                    }
                    var landed = target.Position - (Vector3)(away.normalized * target.Diameter * 0.3f) + new Vector3(0, target.Diameter * 0.2f, 0);
                    // What the blow is made of, thrown on its way from where it landed (E7, HitFx): a weapon's added
                    // element in that element's shape on the star of the blow itself, anything else with its own star
                    // (white, gold for a crit, red on oneself), larger for a crit or a finisher. Others' blows are fainter.
                    float blowWay = away.sqrMagnitude > 1e-4f ? Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg : 90;
                    float blowAlpha = hurtsMe || e.Source == _client.PlayerId ? 1 : OthersFxAlpha + 0.2f;
                    if (element != SkillTag.None) AddHitFx(landed, HitElementOf(element), HitFx.RampOf(HitElementOf(element)), null, blowWay, e.Critical, blowAlpha);
                    else
                    {
                        var (made, ramp) = HitLookOf(e.Source, hitter, e.Tags);
                        AddHitFx(landed, made, ramp, hurtsMe ? FxRamp.Danger : e.Critical ? FxRamp.Gold : FxRamp.Steel, blowWay, heavy || e.Critical || blowFeel.BigStar && !hurtsMe, blowAlpha);
                        if (e.Tags != SkillTag.None)
                        {
                            LastHitElement = made;
                            NamedHits++;
                        }
                    }
                    if (hurtsMe)
                    {
                        // Who struck, for the fallen card (U7): a boss's or monster's name, another player's.
                        NoteHurtBy(e.Source);
                        // The harder the blow for the health one has, the more the screen jolts and its edges glow red.
                        float share = Mathf.Clamp01(e.Amount / Mathf.Max(1, _client.MaxHealth) * 4);
                        _shake = Mathf.Max(_shake, 0.12f + 0.25f * share);
                        _hurtGlow = HurtGlowSeconds;
                        _combatUntil = Time.time + CombatHold;
                        _hurtGlowStrength = 0.35f + 0.45f * share;
                    }
                    else if (gun != null && e.Source == _client.PlayerId) _combatUntil = Time.time + CombatHold;
                    else if (e.Source == _client.PlayerId)
                    {
                        // Shake only for the strong blows (an ordinary one's 0.025 was under half a pixel, 2026-11-19).
                        // A heavy weapon's shake on every blow, more on its strong ones (WeaponFeel).
                        if (heavy || e.Critical) _shake = Mathf.Max(_shake, (heavy ? 0.1f : 0.07f) * blowFeel.Heavy);
                        else _shake = Mathf.Max(_shake, blowFeel.Shake);
                        _hitStop = Mathf.Max(_hitStop, (heavy || e.Critical ? HitStopSeconds : LightStopSeconds) * blowFeel.Stop);
                        LastBlowShake = heavy || e.Critical ? (heavy ? 0.1f : 0.07f) * blowFeel.Heavy : blowFeel.Shake;
                        LastBlowStop = (heavy || e.Critical ? HitStopSeconds : LightStopSeconds) * blowFeel.Stop;
                        // A finisher or a crit sends a ring out from where it landed.
                        if (heavy || e.Critical) Shockwave(landed, heavy ? 1.3f + target.Diameter * 0.3f : 0.9f + target.Diameter * 0.2f, e.Critical && !heavy ? ImpactGold : ImpactWhite);
                        _combatUntil = Time.time + CombatHold;
                    }
                    Hear(hurtsMe ? Sound.Hurt : blowFeel.HitSound(heavy, e.Critical), target.Position, hurtsMe ? 1 : gun != null ? 0.5f * blowFeel.Volume : blowFeel.Volume);
                    if (target.Kind == BodyKind.Player && !guarded) Groan(target, e, hurtsMe);
                    break;
                case SimEventType.Rolled:
                    // Another player's roll; one's own began when it was pressed (Render).
                    if (e.Source == _client.PlayerId) break;
                    var roller = Find(e.Source);
                    if (roller != null) StartRoll(roller, e.Direction, new Vec2(roller.Position.x, roller.Position.y), e.Source);
                    break;
                case SimEventType.Dodged:
                    // A blow went through someone rolling: a word over them and a whistle of air.
                    var dodger = Find(e.Target);
                    if (dodger == null) break;
                    DodgesShown++;
                    bool mineDodged = e.Target == _client.PlayerId;
                    _floating.Add(new Floating { Position = dodger.Position + new Vector3(0, 0.6f, 0), Text = "회피", Color = mineDodged ? DodgeColor : Faded(DodgeColor, 0.7f) });
                    Hear(Sound.Dodge, dodger.Position, mineDodged ? 1 : 0.5f);
                    break;
                case SimEventType.Revived:
                    // An ally got someone up where they fell (World.Revive): a burst of light on them.
                    var raised = Find(e.Target);
                    if (raised == null) break;
                    AddFlash(raised.Position, raised.Diameter * 1.6f, LevelColor, FlashKind.Sparkles);
                    _floating.Add(new Floating { Position = raised.Position + new Vector3(0, 0.7f, 0), Text = "일어났다!", Color = LevelColor });
                    Hear(Sound.Learn, raised.Position);
                    break;
                case SimEventType.Guarded:
                    _guardedId = e.Source;
                    _guardedAt = Time.unscaledTime;
                    ShowMonsterEvent(e);
                    break;
                case SimEventType.Tether:
                case SimEventType.MonsterFx:
                case SimEventType.Alerted:
                    ShowMonsterEvent(e);
                    break;
                case SimEventType.Impact:
                    if (e.Target == 0 && e.Amount == World.IceBreakImpact)
                    {
                        // Ice broken by a boss's charge (World.BreakIce): shards, a crack of ice, a small jolt.
                        var ice = new Vector3(e.Position.X, e.Position.Y, 0);
                        Chips(ice, Vector3.up, FxRamp.Cold, 6, 14, 360);
                        Hear(Sound.IceBreak, ice, 0.9f);
                        IceBreaksHeard++;
                        if (Vector3.Distance(ice, _self.Position) <= ShakeRange) _shake = Mathf.Max(_shake, 0.2f);
                        break;
                    }
                    if (e.Target == 0 && e.Amount == 3 && Find(e.Source)?.Id == KyleId)
                    {
                        // A straw dummy cut in two by the hero's stroke (World.FellDummies).
                        DummyFelled(new Vector3(e.Position.X, e.Position.Y, 0));
                        break;
                    }
                    if (e.Target == 0 && (e.Amount == 3 || e.Amount == 5) && Find(e.Source)?.Id == DragonId)
                    {
                        // A part of the red dragon broken, or the star in its breast (World.RedDragon.cs).
                        DragonPartBreaks(e.Source, new Vector3(e.Position.X, e.Position.Y, 0), e.Amount == 5);
                        break;
                    }
                    if (e.Target == 0 && (e.Amount == 3 || e.Amount == 4) && Find(e.Source)?.Id == HydraId)
                    {
                        // A head of the black hydra cut off, or grown again (World.BlackHydra.cs).
                        var headAt = new Vector3(e.Position.X, e.Position.Y, 0);
                        if (e.Amount == 4) HydraHeadCut(e.Source, headAt);
                        else HydraHeadGrows(e.Source, headAt);
                        break;
                    }
                    if (e.Target == 0 && e.Amount == 3 && Find(e.Source)?.Id == CrystalQueenId)
                    {
                        // One of the queen's crystals broken by a blow (World.StrikeProp).
                        QueenCrystalBroken(new Vector3(e.Position.X, e.Position.Y, 0));
                        break;
                    }
                    if (e.Target == 0 && e.Amount == 4 && Find(e.Source)?.Id == MarshalId)
                    {
                        // The marshal's rats together again (World.Gathered).
                        MarshalGathers(e.Source, new Vector3(e.Position.X, e.Position.Y, 0));
                        break;
                    }
                    if (e.Target == 0 && e.Amount == 10 && Find(e.Source)?.Id == DemonKingId)
                    {
                        // The dream's floor giving way (World.BreakDream).
                        DreamFalls(new Vector3(e.Position.X, e.Position.Y, 0));
                        break;
                    }
                    if (WakingAnswers(e)) break;
                    if (e.Target != 0) HazardLanded(e.Target);
                    FinisherImpact(e.Source);
                    WhaleImpact(e);
                    var source = Find(e.Source);
                    if (source == null || Vector3.Distance(source.Position, _self.Position) > ShakeRange) break;
                    // An ordinary monster's blow jolts the screen far less than a boss's.
                    _shake = Mathf.Max(_shake, source.Kind == BodyKind.Monster ? Mathf.Min(0.08f, e.Amount * 0.025f) : Mathf.Min(0.45f, e.Amount * 0.07f));
                    Hear(Sound.Boom, source.Position, Mathf.Min(1, 0.4f + e.Amount * 0.1f));
                    break;
                case SimEventType.SkillUsed:
                    ShowSkill(e);
                    break;
                case SimEventType.PassiveCue:
                    ShowPassiveCue(e);
                    break;
                case SimEventType.UltimateUsed:
                    // The user's screen plays the cut-in; everyone near only feels it (Docs/ClassW0.md W0b).
                    if (e.Source == _client.PlayerId) UltimateCutscene.Play(_client.SkillNamed(e.Target));
                    var user = Find(e.Source);
                    if (user != null && Vector3.Distance(user.Position, _self.Position) <= ShakeRange)
                        _shake = Mathf.Max(_shake, e.Source == _client.PlayerId ? 0.18f : 0.1f);
                    break;
                case SimEventType.Art:
                    ShowArt(e);
                    break;
                case SimEventType.Reload:
                    ShowReload(e);
                    break;
                case SimEventType.ShotSpent:
                    ShotSpent(e);
                    break;
                case SimEventType.Trait:
                    ShowTrait(e);
                    break;
                case SimEventType.Trampled:
                    // A monster trampled a crop at night: dust, a word, and once a session what to do about it.
                    var trampled = new Vector3(e.Position.X, e.Position.Y, 0);
                    AddFlash(trampled, 0.6f, Palette.Dust, FlashKind.Burst);
                    Hear(Sound.Trample, trampled, 0.6f);
                    _floating.Add(new Floating { Position = trampled + new Vector3(0, 0.5f, 0), Text = "짓밟혔다", Color = new Color(0.85f, 0.65f, 0.4f) });
                    if (!_trampleHintShown && Vector3.Distance(trampled, _self.Position) < 12)
                    {
                        _trampleHintShown = true;
                        // Once on this device (Docs/HintText.md 안 B), not once a session.
                        if (Hints.FirstTime("trample"))
                            ShowBanner($"밤에는 몬스터가 밭을 밟는다. 허수아비를 세우면 주변 {World.ScarecrowReach}칸을 지킨다");
                    }
                    break;
                case SimEventType.Crafted:
                    // Something made by hand that took time is done (Amount 1), or the work stopped (0).
                    if (e.Source != _client.PlayerId) break;
                    if (e.Amount > 0)
                    {
                        Sounds.Play(Sound.Craft);
                        AddFlash(_self.Position + new Vector3(0, 0.6f, 0), 0.8f, LevelColor, FlashKind.Sparkles);
                    }
                    else
                    {
                        _floating.Add(new Floating { Position = _self.Position + new Vector3(0, 0.9f, 0), Text = "만들기를 멈췄다", Color = new Color(1f, 0.85f, 0.5f) });
                    }
                    break;
                case SimEventType.Story:
                    // A step of the story taken or done (Docs/Story.md).
                    if (e.Source != _client.PlayerId) break;
                    var storyStep = _client.Story?.Step(e.Target);
                    if (storyStep == null) break;
                    if (e.Amount == World.StoryTaken)
                    {
                        Sounds.Play(Sound.Learn);
                        ShowBanner($"이야기: {storyStep.Title}");
                    }
                    else
                    {
                        Sounds.Play(Sound.LevelUp);
                        AddFlash(_self.Position + new Vector3(0, 0.6f, 0), 1.2f, StoryLabel, FlashKind.Sparkles);
                        ShowBanner($"이야기 완료: {storyStep.Title}");
                    }
                    break;
                case SimEventType.Quest:
                    // A side quest's stage taken or done (World.Quests.cs).
                    if (e.Source != _client.PlayerId || _client.Story == null || e.Target < 0 || e.Target >= _client.Story.Quests.Count) break;
                    var quest = _client.Story.Quests[e.Target];
                    if (e.Amount == World.QuestTaken)
                    {
                        Sounds.Play(Sound.Learn);
                        ShowBanner($"곁이야기: {quest.Name}");
                        break;
                    }
                    bool questOver = (e.Amount & World.QuestOver) != 0;
                    Sounds.Play(questOver ? Sound.LevelUp : Sound.Learn);
                    AddFlash(_self.Position + new Vector3(0, 0.6f, 0), questOver ? 1.2f : 0.8f, StoryLabel, FlashKind.Sparkles);
                    if (questOver) ShowBanner($"곁이야기 완료: {quest.Name}");
                    break;
                case SimEventType.Waypoint:
                    if (e.Source != _client.PlayerId || _client.Story == null || e.Target >= _client.Story.Places.Count) break;
                    var waypointPlace = _client.Story.Places[e.Target];
                    var waypointAt = new Vector3(e.Position.X, e.Position.Y, 0);
                    AddFlash(waypointAt, 1.4f, WaypointGlow, FlashKind.Sparkles);
                    Sounds.Play(Sound.Learn);
                    if (e.Amount == World.WaypointOpened) ShowBanner($"웨이포인트 열림: {waypointPlace.Name}");
                    break;
                case SimEventType.AnimalsPetted:
                    // Pink sparkles over the house, and how fond they are now.
                    var petted = new Vector3(e.Position.X, e.Position.Y - 0.6f, 0);
                    AddFlash(petted, 1.3f, FondColor, FlashKind.Sparkles);
                    Hear(Sound.Harvest, petted);
                    _floating.Add(new Floating { Position = petted + new Vector3(0, 0.8f, 0), Text = $"애정 {e.Amount}/{World.AffectionMost}", Color = FondColor });
                    break;
                case SimEventType.PetLevelUp:
                    // A pet grown: sparkles on it, and the news for its player.
                    var keeperOfPet = Find(e.Source);
                    var grownPet = Pets.ByIndex(e.Target);
                    if (keeperOfPet == null || grownPet == null) break;
                    var petAt = _pets.TryGetValue(e.Source, out var petBody) ? petBody.Position : keeperOfPet.Position;
                    AddFlash(petAt, 1.1f, LevelColor, FlashKind.Sparkles);
                    if (e.Source == _client.PlayerId)
                    {
                        ShowBanner($"펫 {_client.PetName(grownPet)}이(가) Lv {e.Amount}이 되었다!");
                        Sounds.Play(Sound.Learn);
                    }
                    break;
                case SimEventType.ManaRestored:
                    // A mana potion: the bottle to the mouth, like a healing one, and blue sparkles.
                    var sipper = Find(e.Source);
                    if (sipper == null) break;
                    var drunk = _client.Loot != null && e.Target >= 0 && e.Target < _client.Loot.Consumables.Count ? _client.Loot.Consumables[e.Target] : null;
                    if (sipper.Kind == BodyKind.Player && drunk != null)
                    {
                        Start(sipper, Motion.Drink, DrinkSeconds);
                        sipper.Holding = Sprites.Icon(drunk);
                    }
                    if (e.Amount > 0) _floating.Add(new Floating { Position = sipper.Position, Text = $"+{e.Amount} 마나", Color = ManaColor });
                    Hear(Sound.Heal, sipper.Position);
                    AddFlash(sipper.Position, sipper.Diameter, ManaColor, FlashKind.Sparkles);
                    break;
                case SimEventType.MovedIn:
                    // A person moving into a room of the base: a sparkle at their new place and a banner for everyone.
                    var mover = _client.Npcs != null && e.Amount >= 0 && e.Amount < _client.Npcs.Npcs.Count ? _client.Npcs.Npcs[e.Amount] : null;
                    if (mover == null) break;
                    AddFlash(new Vector3(e.Position.X, e.Position.Y, 0), 1.6f, LevelColor, FlashKind.Sparkles);
                    ShowBanner($"{mover.Name}이(가) 기지의 방으로 이사 왔다!");
                    Sounds.Play(Sound.Learn);
                    break;
                case SimEventType.Hatched:
                    var keeper = Find(e.Source);
                    var hatched = Pets.ByIndex(e.Target);
                    if (keeper != null && hatched != null)
                    {
                        AddFlash(keeper.Position, keeper.Diameter * 1.4f, LevelColor, FlashKind.Sparkles);
                        if (e.Source == _client.PlayerId)
                        {
                            ShowBanner($"펫: {hatched.Name}이(가) 따라온다!");
                            Sounds.Play(Sound.Learn);
                        }
                    }
                    break;
                case SimEventType.Achievement:
                    // One of ours: its name in a banner, a chime and sparkles (Records.cs).
                    if (e.Source == _client.PlayerId && e.Target >= 1 && e.Target <= Records.Achievements.Count)
                    {
                        ShowBanner($"업적: {Records.Achievements[e.Target - 1].Name}!");
                        Sounds.Play(Sound.Story);
                        AddFlash(_self.Position, _self.Diameter * 1.6f, LevelColor, FlashKind.Sparkles);
                    }
                    break;
                case SimEventType.SkillLearned:
                    // A point spent: the skill's name and rank over the player, and a chime for their own.
                    var learner = Find(e.Source);
                    var learnt = _client.SkillNamed(e.Target);
                    if (learner != null && e.Target == 0)
                    {
                        _floating.Add(new Floating { Position = learner.Position + new Vector3(0, 0.6f, 0), Text = "스킬을 되돌렸다", Color = LevelColor });
                        if (e.Source == _client.PlayerId) Sounds.Play(Sound.Click);
                        break;
                    }
                    if (learner == null || learnt == null) break;
                    _floating.Add(new Floating
                    {
                        Position = learner.Position + new Vector3(0, 0.6f, 0),
                        Text = e.Amount > 1 ? $"{learnt.Name} {e.Amount}단계" : $"배움: {learnt.Name}",
                        Color = Palette.Of(learnt.Tags | learnt.Grants),
                    });
                    AddFlash(learner.Position, learner.Diameter * 1.4f, Palette.Of(learnt.Tags | learnt.Grants), FlashKind.Sparkles);
                    if (e.Source == _client.PlayerId) Sounds.Play(Sound.Learn);
                    break;
                case SimEventType.Dug:
                    // A puff of dust where the wall was struck, bigger when it gives way.
                    var struck = new Vector3(e.Position.X, e.Position.Y, 0);
                    if (e.Amount == World.LampLit)
                    {
                        // A lamp lit by the blow: a warm flash and the torch's sound.
                        AddFlash(struck + new Vector3(0, 0.5f, 0), 0.9f, new Color(1f, 0.72f, 0.38f), FlashKind.Sparkles);
                        Hear(Sound.Place, struck);
                        break;
                    }
                    if (e.Amount < 0)
                    {
                        // Rock struck without a (good enough) pickaxe: a dull knock, and every few seconds the reminder.
                        if (e.Source != _client.PlayerId) break;
                        Hear(Sound.Hit, struck, 0.35f);
                        if (Time.time < _pickaxeHintAt) break;
                        _pickaxeHintAt = Time.time + 2.5f;
                        string hint = e.Amount == World.NeedsBetterPickaxe ? $"{PickaxeFor(e.Position)}가 필요하다" : "곡괭이가 필요하다";
                        _floating.Add(new Floating { Position = struck, Text = hint, Color = new Color(1f, 0.85f, 0.5f) });
                        break;
                    }
                    if (e.Amount == World.Repaired)
                    {
                        // Mended: the cracks go, a little gleam.
                        int mx = TileMap.Cell(e.Position.X), my = TileMap.Cell(e.Position.Y);
                        int mended = my * _client.Map.Width + mx;
                        if (_cracks.TryGetValue(mended, out var gone))
                        {
                            Object.Destroy(gone.gameObject);
                            _cracks.Remove(mended);
                        }
                        AddFlash(struck, 0.6f, LevelColor, FlashKind.Sparkles);
                        Hear(Sound.Place, struck);
                        break;
                    }
                    bool broke = e.Amount >= World.DugThrough;
                    AddFlash(struck, broke ? 0.7f : 0.35f, Palette.Dust, FlashKind.Burst);
                    // A harvest prop picked or broken sounds as what it is (the map may show it spent already).
                    var prop = _client.Map[TileMap.Cell(e.Position.X), TileMap.Cell(e.Position.Y)];
                    if (HarvestProps.IsSpent(prop)) prop = HarvestProps.GrownOf(prop);
                    if (broke && HarvestProps.IsGrown(prop))
                        Hear(Recordings.HarvestBreaks(prop) ? Sound.Break : Sound.Harvest, struck, 1, Recordings.HarvestName(prop));
                    else Hear(broke ? Sound.Break : Sound.Dig, struck);
                    if (!broke) Crack(TileMap.Cell(e.Position.X), TileMap.Cell(e.Position.Y), e.Amount);
                    break;
                case SimEventType.Harvested:
                    AddFlash(new Vector3(e.Position.X, e.Position.Y, 0), 0.6f, Palette.Ripe, FlashKind.Sparkles);
                    {
                        int reaped = TileMap.Cell(e.Position.Y) * _client.Map.Width + TileMap.Cell(e.Position.X);
                        Hear(Sound.Harvest, new Vector3(e.Position.X, e.Position.Y, 0), 1, _cropAt.TryGetValue(reaped, out string cropId) ? Recordings.HarvestName(cropId) : null);
                    }
                    break;
                case SimEventType.Watered:
                    // A splash over the watered tiles. The one who poured already heard it when they pressed.
                    var poured = new Vector3(e.Position.X, e.Position.Y, 0);
                    // From no player: a sprinkler, watering the 5×5 square around it.
                    AddFlash(poured, e.Source == 0 ? 3.6f : 2.6f, Palette.Water, FlashKind.Ring);
                    if (e.Source != _client.PlayerId) Hear(Sound.Water, poured);
                    break;
                case SimEventType.Ate:
                    var eater = Find(e.Source);
                    var food = _client.ConsumableAt(e.Amount);
                    if (eater == null || food == null) break;
                    _floating.Add(new Floating { Position = eater.Position + new Vector3(0, 0.4f, 0), Text = food.Name, Color = Palette.Food });
                    if (eater.Kind == BodyKind.Player)
                    {
                        Start(eater, Motion.Drink, DrinkSeconds);
                        eater.Holding = Sprites.Icon(food);
                    }
                    Hear(Sound.Eat, eater.Position);
                    AddFlash(eater.Position, eater.Diameter, Palette.Food, FlashKind.Sparkles);
                    break;
                case SimEventType.Fishing:
                    ShowFishing(e);
                    break;
                case SimEventType.Rift:
                    // A rift defense opened, challenged, a wave, beaten, lost, or a player's chest (GameRoot.RiftBanner).
                    if (GameRoot.RiftBanner(e, _client.PlayerId) is not string riftText) break;
                    // The host sends the opening and a chest only to that player and a run's waves only to those inside it
                    // (WorldHost, D5); the same rule here keeps an older host's events from showing.
                    if (e.Amount == World.RiftOpened ? e.Source != _client.PlayerId : e.Amount < World.RiftRewardEvent && _client.DungeonHere == null) break;
                    Sounds.Play(e.Amount == World.RiftCleared ? Sound.Victory : e.Amount == World.RiftFailed ? Sound.Down : e.Amount >= World.RiftRewardEvent ? Sound.LevelUp : Sound.Roar);
                    ShowBanner(riftText);
                    AddFlash(new Vector3(e.Position.X, e.Position.Y, 0), 3, RiftColor, FlashKind.Ring);
                    break;
                case SimEventType.LifeLevel:
                {
                    // A life skill grew a level (Amount: skill × 128 + level); every 20th opens a passive (Docs/LifeSkills.md).
                    var skill = (LifeSkill)(e.Amount / 128);
                    int lifeLevel = e.Amount % 128;
                    string skillName = _client.LifeSheet.Find(skill)?.Name ?? LifeSkills.Name(skill);
                    var grower = new Vector3(e.Position.X, e.Position.Y + 0.9f, 0);
                    _floating.Add(new Floating { Position = grower, Text = $"{skillName} {lifeLevel}", Color = LevelColor });
                    AddFlash(grower, 1, LevelColor, FlashKind.Sparkles);
                    if (e.Source != _client.PlayerId) break;
                    // A passive opening has its own bells instead of the level's run (2026-12-03).
                    var opened = _client.LifeSheet.PassiveAt(skill, lifeLevel);
                    Sounds.Play(opened != null ? Sound.LifePassive : Sound.LevelUp);
                    if (opened != null) ShowBanner($"{skillName} {lifeLevel}레벨! 패시브 [{opened.Name}]이 열렸다: {opened.Description}");
                    break;
                }
                case SimEventType.Rain:
                    if (e.Amount > 0) ShowBanner("비가 스며 밭이 젖었다");
                    break;
                case SimEventType.Defense:
                    Sounds.Play(e.Amount == World.DefenseStarted ? Sound.Warning : e.Amount == World.DefenseWon ? Sound.Victory : Sound.Down);
                    ShowBanner(e.Amount == World.DefenseStarted ? "몬스터가 수호석을 노린다!" : e.Amount == World.DefenseWon ? "기지를 지켰다! 수호석 곁에 보상이 떨어졌다" : "수호석이 무너졌다");
                    AddFlash(new Vector3(e.Position.X, e.Position.Y, 0), 3, DefenseColor, FlashKind.Ring);
                    break;
                case SimEventType.TurretShot:
                    // A streak from the turret along its shot, coloured by what it fired, and the barrel turned that way.
                    // A tesla tower's bolt is a jagged streak, and leaps on from monster to monster.
                    var muzzle = new Vector3(e.Position.X, e.Position.Y, 0);
                    var along = new Vector3(e.Direction.X, e.Direction.Y, 0);
                    int shotKind = e.Amount / World.TurretShotKind;
                    float length = e.Amount % World.TurretShotKind / 10f;
                    var shotColor = shotKind == 1 ? FrostShot : shotKind == 2 ? FireShot : shotKind == 3 ? BoltShot : TracerColor;
                    if (shotKind == 3)
                    {
                        var side = new Vector3(-along.y, along.x, 0);
                        var a = muzzle + along * 0.3f;
                        var b = muzzle + along * (length * 0.4f) + side * 0.25f;
                        var c = muzzle + along * (length * 0.7f) - side * 0.25f;
                        var d = muzzle + along * length;
                        AddTracer(a, b, shotColor);
                        AddTracer(b, c, shotColor);
                        AddTracer(c, d, shotColor);
                        AddFlash(d, 0.35f, shotColor, FlashKind.Impact);
                        Hear(Sound.Zap, muzzle, 0.6f);
                        break;
                    }
                    if (shotKind == 5)
                    {
                        // A repair pillar's beam: a soft green line to what it mends, and a few sparkles there.
                        var mend = muzzle + along * length;
                        AddTracer(muzzle + new Vector3(0, 0.6f, 0), mend, RepairBeam);
                        AddFlash(mend, 0.5f, RepairBeam, FlashKind.Sparkles);
                        Hear(Sound.RepairBeam, mend, 0.35f);
                        break;
                    }
                    if (shotKind == 4)
                    {
                        // A mortar's shell: an arc of short streaks over the walls, and a ring of fire where it bursts.
                        var landing = muzzle + along * length;
                        var last = muzzle + new Vector3(0, 0.4f, 0);
                        for (int i = 1; i <= 6; i++)
                        {
                            float t = i / 6f;
                            var point = Vector3.Lerp(muzzle, landing, t) + new Vector3(0, Mathf.Sin(t * Mathf.PI) * Mathf.Min(3, length * 0.35f), 0);
                            if (i % 2 == 1) AddTracer(last, point, ShellTrail);
                            last = point;
                        }
                        AddFlash(landing, World.MortarBlast, FireShot, FlashKind.Ring);
                        AddFlash(landing, 0.6f, FireShot, FlashKind.Impact);
                        _turretAim[TileMap.Cell(e.Position.Y) * _client.Map.Width + TileMap.Cell(e.Position.X)] = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                        Hear(Sound.MortarFire, muzzle, 0.7f);
                        Hear(Sound.MortarBlast, landing, 0.7f);
                        break;
                    }
                    AddTracer(muzzle + along * 0.4f, muzzle + along * length, shotColor);
                    _turretAim[TileMap.Cell(e.Position.Y) * _client.Map.Width + TileMap.Cell(e.Position.X)] = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                    Hear(Sound.Shoot, muzzle, 0.5f);
                    break;
                case SimEventType.Npc:
                    // A gift taken well or badly, or a chat.
                    var reaction = e.Amount >= World.HeartGift ? $"호감 {e.Amount - World.HeartGift}: 선물을 받았다!" : e.Amount switch
                    {
                        World.RequestDone => "부탁을 들어주었다!",
                        World.StoryDone => "이야기를 하나 마쳤다!",
                        World.Loved => "정말 좋아한다!",
                        World.Liked => "좋아한다",
                        World.Disliked => "별로인 모양이다...",
                        World.Talked => "즐겁게 이야기했다",
                        _ => "고맙다고 한다",
                    };
                    var where = new Vector3(e.Position.X, e.Position.Y + 1.2f, 0);
                    _floating.Add(new Floating { Position = where, Text = reaction, Color = e.Amount == World.Disliked ? OffLabel : PowerLabel });
                    if (e.Amount >= World.Liked) AddFlash(where, 1, PowerLabel, FlashKind.Sparkles);
                    if (e.Source == _client.PlayerId) Sounds.Play(e.Amount == World.Disliked ? Sound.Down : e.Amount == World.StoryDone ? Sound.Story : Sound.Pop);
                    if (e.Amount == World.StoryDone) AddFlash(where, 1.6f, PowerLabel, FlashKind.Sparkles);
                    break;
                case SimEventType.Morning:
                    // Everyone slept: the next day's morning (GameRoot shows the banner, as for any morning).
                    Sounds.Play(Sound.Heal);
                    break;
                case SimEventType.LevelUp:
                    // A boss's death may be told after the level it gave: looked at a moment later (WorldView.Warden.cs).
                    if (!_levelsShown.Remove(e))
                    {
                        var up = e;
                        Later(0.03f, () =>
                        {
                            var by = Find(up.Source);
                            Later(by == null ? 0 : RewardsWait(by.Position), () =>
                            {
                                _levelsShown.Add(up);
                                ShowEvent(up);
                            });
                        });
                        break;
                    }
                    var climber = Find(e.Source);
                    if (climber == null) break;
                    AddFlash(climber.Position, climber.Diameter * 1.6f, LevelColor, FlashKind.Ring);
                    _floating.Add(new Floating { Position = climber.Position + new Vector3(0, 0.6f, 0), Text = $"Lv {e.Amount}", Color = LevelColor });
                    if (e.Source != _client.PlayerId) break;
                    Sounds.Play(Sound.LevelUp);
                    // A class slot opens at level 25 (Docs/Classes.md, 클래스 고르기): said while one stands open, so a jump
                    // of several levels at once (the last banner wins) still says it.
                    // What the level gave (2026-11-19, Leveling): health and damage, more on a step (every tenth level).
                    int gainedHealth = Leveling.HealthAt(e.Amount) - Leveling.HealthAt(e.Amount - 1);
                    int gainedDamage = Leveling.DamageAt(e.Amount, _client.Classes) - Leveling.DamageAt(e.Amount - 1, _client.Classes);
                    bool stepped = Leveling.StepsAt(e.Amount) > Leveling.StepsAt(e.Amount - 1);
                    string gained = $"{(stepped ? "계단! " : "")}생명력 +{gainedHealth} · 피해 +{gainedDamage}%";
                    ShowBanner(ClassRules.SlotsAt(e.Amount) > ClassRules.SlotsAt(e.Amount - 1) || _client.Classes.Count > 0 && _client.Classes.Count < ClassRules.SlotsAt(e.Amount)
                        ? $"레벨 {e.Amount}! {gained} · 클래스를 하나 더 고를 수 있다" + Hints.Tail("banner.class", "([스킬] 화면)")
                        : $"레벨 {e.Amount}! {gained} · 스킬·특성 포인트 +1");
                    // And over the head, the health and damage it gave, a moment after the level.
                    _floating.Add(new Floating { Position = climber.Position + new Vector3(0, 1.1f, 0), Text = $"+{gainedHealth} 생명력 · +{gainedDamage}% 피해", Color = LevelColor, Big = stepped });
                    break;
                case SimEventType.Recall:
                    var traveller = Find(e.Source);
                    var place = new Vector3(e.Position.X, e.Position.Y, 0);
                    bool mine = e.Source == _client.PlayerId;
                    if (e.Amount == World.RecallStarted)
                    {
                        AddFlash(place, 1.6f, RecallColor, FlashKind.Sparkles);
                        Hear(Sound.Buff, place);
                        if (traveller != null) _floating.Add(new Floating { Position = traveller.Position, Text = "귀환…", Color = RecallColor });
                    }
                    else if (e.Amount == World.RecallArrived)
                    {
                        AddFlash(place, 2.2f, RecallColor, FlashKind.Ring);
                        if (mine) Sounds.Play(Sound.Wake);
                        else Hear(Sound.Wake, place);
                    }
                    else if (mine)
                    {
                        _floating.Add(new Floating { Position = place, Text = "귀환이 끊겼다", Color = Color.gray });
                    }
                    break;
                case SimEventType.Chained:
                    // A jagged line of light from what was struck to where the lightning jumped (Amount 1: the priest's
                    // golden chain of light, World.LightChainMark).
                    var from = Find(e.Source);
                    var to = Find(e.Target);
                    if (from == null || to == null) break;
                    if (Feel.SkillFx) ShowChainFx(from.Position, to.Position, e.Amount == World.LightChainMark);
                    else Bolt(from.Position + new Vector3(0, 0.3f, 0), to.Position + new Vector3(0, 0.3f, 0));
                    break;
                case SimEventType.Healed:
                    var drinker = Find(e.Source);
                    if (drinker == null) break;
                    // A monster filled by a spore cloud (B1b, World.CloudHealed): small green numbers and a few rising
                    // motes, no potion. The mushroom forest's question is to pull them out of it.
                    if (drinker.Kind != BodyKind.Player)
                    {
                        CloudNumbers++;
                        _floating.Add(new Floating { Position = drinker.Position + new Vector3(0, drinker.Diameter * 0.4f, 0), Text = "+" + e.Amount, Color = Palette.Heal });
                        AddFlash(drinker.Position, drinker.Diameter * 0.8f, Palette.Heal, FlashKind.Sparkles);
                        break;
                    }
                    bool potion = e.Target == World.PotionHealed;
                    if (!potion && Brewed(e.Source, drinker, e.Amount)) break;
                    _floating.Add(new Floating { Position = drinker.Position, Text = "+" + e.Amount, Color = Palette.Heal });
                    // A potion (not a healing skill, one's own or an ally's): the bottle to the mouth. Food that heals has
                    // its own motion from Ate just before.
                    if (potion && drinker.CastTime <= 0 && !(drinker.Motion == Motion.Drink && drinker.MotionTime > 0))
                    {
                        Start(drinker, Motion.Drink, DrinkSeconds);
                        var bottle = _client.Loot?.Consumables.FirstOrDefault(c => c.Id == "healing_potion");
                        drinker.Holding = bottle == null ? null : Sprites.Icon(bottle);
                    }
                    Hear(Sound.Heal, drinker.Position);
                    AddFlash(drinker.Position, drinker.Diameter, Palette.Heal, FlashKind.Sparkles);
                    break;
                case SimEventType.Burst:
                    // A warden's ward broken or a shot stopped on a wall (World.Ward.cs).
                    if (e.Amount == World.WardBrokenBurst || e.Amount == World.WardStoppedBurst)
                    {
                        WardBurst(e.Amount, e.Position);
                        break;
                    }
                    var burst = _client.SkillOf(e.Source, e.Amount);
                    if (burst == null) break;
                    var at = new Vector3(e.Position.X, e.Position.Y, 0);
                    LastSkillBurst = e.Position;
                    SkillBursts++;
                    if (burst.Id == "chain_pull") ChainCaught(e.Source, at);
                    if (Find(e.Source) is Body answering) StartOwn(answering, HeroArt.AnswerOf(burst.Class?.Id, burst.Id, answering.Gear.Style));
                    if (AlchemistBurst(burst, e, at)) break;
                    if (HasSkillFx(burst)) ShowBurstFx(burst, at, BurstRadius(burst, e.Critical), e.Source == _client.PlayerId);
                    // A skill with no effect of its own: fire goes off as the rework's blast (F2), the rest as before.
                    else if ((burst.Tags & SkillTag.Fire) != 0 && Feel.SkillFx) Explode(at, Mathf.Max(0.5f, burst.Radius), FxRamp.Fire);
                    else AddFlash(at, Mathf.Max(0.4f, burst.Radius), Palette.Of(burst.Tags | GrantedTags(e.Source)), FlashKind.Burst);
                    if (Vector3.Distance(at, _self.Position) < ShakeRange) _shake = Mathf.Max(_shake, 0.08f);
                    if (IsArtillery(burst)) HearShell(burst, at, e.Critical);
                    else Hear(Sound.Boom, at, 0.7f);
                    break;
                case SimEventType.Died:
                    if (e.Source == _client.PlayerId)
                    {
                        _floating.Add(new Floating { Position = _self.Position, Text = "쓰러짐", Color = Color.gray });
                        Sounds.Play(Sound.Down);
                    }
                    else if (Find(e.Source) is Body fallen)
                    {
                        if (!_bossesSeen.ContainsKey(e.Source)) Hear(fallen.Kind == BodyKind.Player ? Sound.Down : Sound.Pop, fallen.Position, fallen.Kind == BodyKind.Minion ? 0.4f : 1);
                        if (fallen.Kind == BodyKind.Boss && BossFalls(e.Source, fallen.Id, fallen.Position)) { }
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == "silk_mother") SpiderFalls(fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == "cave_warden") WardenFalls(fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == "crystal_queen") CrystalQueenFalls(fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == "crown_wraith") CrownWraithFalls(fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && IsGateTwin(fallen.Id)) GateTwinFalls(e.Source, fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == ColossusId) ColossusFalls(fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == KyleId) KyleYields(e.Source, fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == DemonKingId) DemonFalls(e.Source, fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == WhaleId) WhaleFalls(e.Source, fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == MarshalId) MarshalFalls(e.Source, fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == ApostleId) ApostleFalls(e.Source, fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == DragonId) DragonFalls(e.Source, fallen.Position);
                        else if (fallen.Kind == BodyKind.Boss && fallen.Id == HydraId) HydraFalls(e.Source, fallen.Position);
                        else if (fallen.Kind != BodyKind.Player) Burst(fallen.Position, BodyColor(fallen), fallen.Kind == BodyKind.Minion ? 0.6f : fallen.Diameter);
                    }
                    else if (_departed.TryGetValue(e.Source, out var gone))
                    {
                        if (!_bossesSeen.ContainsKey(e.Source)) Hear(gone.Kind == BodyKind.Player ? Sound.Down : Sound.Pop, gone.Position, gone.Kind == BodyKind.Minion ? 0.4f : 1);
                        // The silk mother does not burst: it sinks where it stood and its legs curl in over it.
                        if (gone.Kind == BodyKind.Boss && _bossesSeen.ContainsKey(e.Source) && BossFalls(e.Source, gone.Id, gone.Position)) { }
                        else if (gone.Kind == BodyKind.Boss && gone.Id == "silk_mother" && _bossesSeen.ContainsKey(e.Source)) SpiderFalls(gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == "cave_warden" && _bossesSeen.ContainsKey(e.Source)) WardenFalls(gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == "crystal_queen" && _bossesSeen.ContainsKey(e.Source)) CrystalQueenFalls(gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == "crown_wraith" && _bossesSeen.ContainsKey(e.Source)) CrownWraithFalls(gone.Position);
                        else if (gone.Kind == BodyKind.Boss && IsGateTwin(gone.Id) && _bossesSeen.ContainsKey(e.Source)) GateTwinFalls(e.Source, gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == ColossusId && _bossesSeen.ContainsKey(e.Source)) ColossusFalls(gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == KyleId && _bossesSeen.ContainsKey(e.Source)) KyleYields(e.Source, gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == DemonKingId && _bossesSeen.ContainsKey(e.Source)) DemonFalls(e.Source, gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == WhaleId && _bossesSeen.ContainsKey(e.Source)) WhaleFalls(e.Source, gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == MarshalId && _bossesSeen.ContainsKey(e.Source)) MarshalFalls(e.Source, gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == ApostleId && _bossesSeen.ContainsKey(e.Source)) ApostleFalls(e.Source, gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == DragonId && _bossesSeen.ContainsKey(e.Source)) DragonFalls(e.Source, gone.Position);
                        else if (gone.Kind == BodyKind.Boss && gone.Id == HydraId && _bossesSeen.ContainsKey(e.Source)) HydraFalls(e.Source, gone.Position);
                        else if (gone.Kind != BodyKind.Player) Burst(gone.Position, gone.Color, gone.Kind == BodyKind.Boss ? 2.4f : gone.Kind == BodyKind.Minion ? 0.6f : 0.8f);
                    }
                    if (_bossesSeen.TryGetValue(e.Source, out var boss))
                    {
                        // The last blow on a boss: the picture held longer, a wide ring and the screen flashing (2026-11-19, in
                        // place of the short's slow motion, which co-op cannot have).
                        var fallenAt = Find(e.Source)?.Position ?? (_departed.TryGetValue(e.Source, out var left) ? left.Position : (Vector3?)null);
                        if (fallenAt is Vector3 felled)
                        {
                            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, LastBlowStopSeconds);
                            _bossKinds.TryGetValue(e.Source, out var slain);
                            if (slain?.Id == KyleId) KyleBeatenRings(felled); // The hero is not slain: his are small, at his feet.
                            else
                            {
                                // The old demon king goes down slowly: a ring still spreading would hide it (WorldView.OldDemonKing.Motion.cs).
                                bool quiet = slain?.Id == DemonKingId;
                                Shockwave(felled, quiet ? 2.6f : 6, ImpactWhite, bold: !quiet);
                                if (!quiet) Shockwave(felled, 3.5f, ImpactGold);
                            }
                            _shake = Mathf.Max(_shake, 0.3f);
                        }
                        // A pair falls together: the first's fall is said for both.
                        bool second = _bossKinds.TryGetValue(e.Source, out var said) && said.IsSecond;
                        if (!second)
                        {
                            Sounds.Play(Sound.Victory);
                            // The hero only kneels (WorldView.HeroKyle.cs): he is not slain.
                            ShowBanner(said?.Id == KyleId ? $"{boss.Name}에게 인정받았다!"
                                : said?.Id == DemonKingId ? $"{boss.Name}이 꿈에서 잠들었다!"
                                : said?.Twin != null ? $"{boss.Name} · {GameRoot.ShortTwinName(said.Twin)} 처치!" : $"{boss.Name} 처치!", first: true);
                            if (said != null) BossFallWords(said);
                        }
                        _bossesSeen.Remove(e.Source);
                        _bossKinds.Remove(e.Source);
                    }
                    break;
            }
        }

        // The skill's name over whoever used it, a ring for a nova and a pulse for a buff.
        void ShowSkill(SimEvent e)
        {
            // The event names the skill (its Target); the slot stands in for an older host's.
            var skill = _client.SkillNamed(e.Target) ?? _client.SkillOf(e.Source, e.Amount);
            var caster = Find(e.Source);
            if (skill == null || caster == null) return;
            // A stance or aura switched off (World.UseSkill, marked critical): a quiet grey word and a click, none of
            // the skill's own look or sound, so turning it off never reads as using it again.
            if (e.Critical && SkillRuleNames.IsToggle(skill.Rule))
            {
                _floating.Add(new Floating { Position = caster.Position + new Vector3(0, 0.4f, 0), Text = skill.Name + " 해제", Color = new Color(0.62f, 0.62f, 0.62f, 0.85f) });
                Hear(Sound.Click, caster.Position, 0.5f);
                return;
            }
            if (caster != _self && skill.Class != null) caster.ClassId = skill.Class.Id;
            _castTags[e.Source] = (skill.Tags | skill.Grants, Time.time);
            var color = Palette.Of(skill.Tags | skill.Grants | GrantedTags(e.Source));
            _floating.Add(new Floating { Position = caster.Position + new Vector3(0, 0.4f, 0), Text = skill.Name, Color = color, By = _by });
            // Each skill its own sound (SoundArt.Skill). One without: its kind's, cold skills ringing like ice, and the
            // big novas landing with a boom too.
            if (!Sounds.PlaySkillAt(skill.Id, caster.Position, _self.Position))
            {
                var sound = skill.Kind switch
                {
                    SkillKind.Buff => Sound.Buff,
                    SkillKind.Heal => Sound.Heal,
                    SkillKind.Dash => Sound.Dash,
                    _ when (skill.Tags & SkillTag.Cold) != 0 => Sound.Ice,
                    SkillKind.Nova => Sound.Nova,
                    _ => Sound.Zap,
                };
                Hear(sound, caster.Position);
                if (skill.Kind == SkillKind.Nova && skill.Radius >= 3) Hear(Sound.Boom, caster.Position, 0.6f);
            }
            // Its own effect (WorldView.SkillFx, Docs/SkillEffects.md); below is the old look by kind, kept for a skill
            // without one and for the playtest's "feel skillfx off".
            if (HasSkillFx(skill))
            {
                ShowSkillFx(e, skill, caster);
                return;
            }
            switch (skill.Kind)
            {
                case SkillKind.Nova when skill.Rule.Length > 0:
                case SkillKind.Zone:
                    // 점화·연소 and burning ground strike elsewhere: their bursts (SimEventType.Burst) are drawn where.
                    Cast(caster);
                    AddFlash(caster.Position, caster.Diameter, color, FlashKind.Sparkles);
                    break;
                case SkillKind.Nova:
                    // Arms flung wide and a full turn on the spot.
                    Start(caster, Motion.Spin);
                    AddFlash(caster.Position, skill.Radius + World.PlayerRadius, color, FlashKind.Ring);
                    // Spinning blades for the whirls, a fiery blast for the big fires, whirling ice for the cold.
                    if ((skill.Tags & SkillTag.Melee) != 0 || (skill.Tags & SkillTag.Cold) != 0 && skill.Radius >= 3)
                        AddFlash(caster.Position, skill.Radius + World.PlayerRadius, color, FlashKind.Vortex);
                    else if ((skill.Tags & SkillTag.Fire) != 0 && skill.Radius >= 3)
                        Explode(caster.Position, skill.Radius, FxRamp.Fire, big: true);
                    if (e.Source == _client.PlayerId) _shake = Mathf.Max(_shake, 0.06f);
                    // A wide blast sends a ring out past its edge (2026-11-19).
                    if (skill.Damage > 0 && skill.Radius >= 2) Shockwave(caster.Position, skill.Radius + World.PlayerRadius + 0.6f, Color.Lerp(color, Color.white, 0.6f));
                    break;
                case SkillKind.Buff:
                case SkillKind.Summon:
                    Cast(caster);
                    AddFlash(caster.Position, caster.Diameter * (skill.Kind == SkillKind.Summon ? 2 : 1), color, skill.Kind == SkillKind.Summon ? FlashKind.Ring : FlashKind.Sparkles);
                    break;
                case SkillKind.Dash:
                    // A puff where the dash began; the player is already where it ended (the host moved them).
                    Start(caster, Motion.Thrust);
                    var from = caster.Position - new Vector3(e.Direction.X, e.Direction.Y, 0) * skill.Range;
                    AddFlash(from, 0.8f, Palette.Dust, FlashKind.Burst);
                    if (skill.Damage > 0) AddFlash(caster.Position, (skill.Radius + World.PlayerRadius) * 2, color, FlashKind.Ring);
                    if (e.Source == _client.PlayerId) _shake = Mathf.Max(_shake, 0.05f);
                    break;
                case SkillKind.Heal:
                    Cast(caster);
                    AddFlash(caster.Position, caster.Diameter * 1.8f, Palette.Heal, FlashKind.Sparkles);
                    break;
                case SkillKind.Projectile:
                    // Both hands sent forward after it. A sword still cuts the arc; a bow or staff is aimed instead.
                    Start(caster, Motion.Thrust);
                    if ((caster.Gear.Kind == HeroWeapon.Bow || caster.Gear.Kind == HeroWeapon.Staff) && caster.Gear.Style != HeroStyle.Spear) break;
                    caster.Combo = 0;
                    caster.SwingTime = SwingSeconds;
                    caster.Swing.transform.localRotation = Quaternion.Euler(0, 0, e.Direction.Angle * Mathf.Rad2Deg);
                    caster.Swing.transform.localScale = Vector3.one;
                    break;
            }
        }

        // Seconds before a monster that lost interest cries out again on noticing someone.
        const float CrySeconds = 6;

        // A quiet step every StepLength the player walks. A jump of more than a tile in one frame is a snap or a
        // recall, not a walk.
        Ground GroundUnder(Vector3 at) => Recordings.GroundAt(_client.Map, _client.Biomes, Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y));

        void Footsteps(Vector3 moved)
        {
            float distance = moved.magnitude;
            if (distance > 1 || _client.IsDead) return;
            _stride += distance;
            if (_stride < StepLength) return;
            _stride -= StepLength;
            Sounds.Step(GroundUnder(_self.Position), 0.3f);
            // Wading the lake's shallows throws up a splash at each step (B3b).
            if (_client.Map[Mathf.FloorToInt(_self.Position.x), Mathf.FloorToInt(_self.Position.y)] == TileType.ShallowWater)
                Splash(_self.Position - new Vector3(0, _self.Feet, 0));
        }

        // A float where a line goes in; a splash and a "!" when a fish bites; a splash when one is landed; the float
        // gone when the line comes out.
        void ShowFishing(SimEvent e)
        {
            var spot = new Vector3(e.Position.X, e.Position.Y, 0);
            bool mine = e.Source == _client.PlayerId;
            switch (World.FishingKind(e.Amount))
            {
                case World.FishingCast:
                    if (!_bobbers.TryGetValue(e.Source, out var bobber))
                    {
                        bobber = Renderer(_root.transform, "Bobber", Sprites.Centered("bobber", () => ItemArt.Bobber), Color.white);
                        bobber.sortingOrder = -9;
                        _bobbers[e.Source] = bobber;
                    }
                    bobber.transform.localPosition = spot;
                    AddFlash(spot, 0.4f, Palette.Water, FlashKind.Ring);
                    if (!mine) Hear(Sound.Cast, spot, 0.6f);
                    break;
                case World.FishingBite:
                    AddFlash(spot, 0.5f, Palette.Water, FlashKind.Burst);
                    _floating.Add(new Floating { Position = spot + new Vector3(0, 0.3f, 0), Text = "!", Color = Color.white });
                    if (mine) Sounds.Play(Sound.Bite);
                    break;
                default:
                    if (_bobbers.TryGetValue(e.Source, out var gone))
                    {
                        Object.Destroy(gone.gameObject);
                        _bobbers.Remove(e.Source);
                    }
                    if (e.Amount == World.FishingCaught)
                    {
                        AddFlash(spot, 0.8f, Palette.Water, FlashKind.Ring);
                        Hear(Sound.Splash, spot);
                    }
                    else if (e.Amount == World.FishingEscaped)
                    {
                        AddFlash(spot, 0.4f, Palette.Water, FlashKind.Ring);
                        if (mine) _floating.Add(new Floating { Position = spot + new Vector3(0, 0.3f, 0), Text = "놓쳤다", Color = Color.gray });
                    }
                    else if (e.Amount == World.FishingTreasure)
                    {
                        // Something else came up with the fish: a rune or a chest of coins (World.Fishing.cs).
                        AddFlash(spot, 1.2f, LevelColor, FlashKind.Sparkles);
                        _floating.Add(new Floating { Position = spot + new Vector3(0, 0.6f, 0), Text = "보물!", Color = LevelColor });
                        if (mine) Sounds.Play(Sound.Story);
                    }
                    else if (World.FishingKind(e.Amount) == World.FishingPrize)
                    {
                        _floating.Add(new Floating { Position = spot + new Vector3(0, 0.9f, 0), Text = $"대회 상금 +{e.Amount >> 4}", Color = LevelColor });
                        if (mine) Sounds.Play(Sound.Pickup);
                    }
                    break;
            }
        }

        // Floats rock gently on the water.
        void BobBobbers()
        {
            float bob = Mathf.Round(Mathf.Sin(Time.time * 4) * 1.5f) / Sprites.PixelsPerUnit;
            foreach (var bobber in _bobbers.Values)
            {
                var p = bobber.transform.localPosition;
                bobber.transform.localPosition = new Vector3(p.x, Mathf.Floor(p.y) + 0.5f + bob, 0);
            }
        }

        // A sound where something happened, quieter the farther it is from the player (Sounds).
        void Hear(Sound sound, Vector3 at, float volume = 1, string set = null) => Sounds.PlayAt(sound, at, _self.Position, volume, set);

        // A player struck groans in their character's voice (2026-11-28, the owner: a short groan by the character's
        // gender; the others' in theirs). Not every blow, or a fight is all groaning: not within GroanGap of their last,
        // always for a blow of a tenth of their health or more (another's: a critical), else one blow in three or so.
        const float GroanGap = 1.5f, GroanChance = 0.35f, GroanShare = 0.1f;
        readonly Dictionary<int, float> _groanedAt = new Dictionary<int, float>();
        public int GroansHeard { get; private set; }

        void Groan(Body body, SimEvent e, bool mine)
        {
            if (e.Amount <= 0) return;
            float now = Time.time;
            if (_groanedAt.TryGetValue(e.Target, out float last) && now - last < GroanGap) return;
            bool big = mine ? e.Amount >= _client.MaxHealth * GroanShare : e.Critical;
            if (!big && UnityEngine.Random.value >= GroanChance) return;
            _groanedAt[e.Target] = now;
            GroansHeard++;
            Hear(_client.LookOf(e.Target).IsFemale ? Sound.GruntFemale : Sound.GruntMale, body.Position, mine ? 0.8f : 0.55f);
        }

        // A boss's own roar (2026-11-28, the owner: each boss its own): roar_<boss id> where that set is in, else the
        // roar every boss shares (Docs/SoundCredits.md 5차 has the twelve and what each should sound like).
        // A swordsman, a knight or a general has no beast's roar: a war drum for theirs (2026-12-27).
        void HearRoar(string boss, Vector3 at, float volume) => Hear(RoarOf(boss), at, volume, Recordings.RoarName(boss));

        static Sound RoarOf(string boss) => boss is "shrine_samurai" or "hero_kyle" or "black_knight" or "mad_general" or "plague_marshal"
            or "fallen_apostle" or "gate_twins" or "gate_twins_ember" or "old_demon_king" ? Sound.BossPresence : Sound.Roar;

        // A boss's blow going through the air (2026-12-27): swing_<boss id> where that set is in, else the swing every
        // boss shares. Its picture's swing and the blow itself both ask for it, a moment apart, and it is heard once;
        // a boss whose stroke has a cut of its own says so with HeardSwing.
        const float SwingGap = 0.3f;

        void HearSwing(Body body, float volume, float gap = SwingGap)
        {
            if (Time.time - body.SwungAt < gap) return;
            HeardSwing(body);
            Hear(Sound.BossSwing, body.Position, volume, Recordings.SwingName(body.Id));
        }

        static void HeardSwing(Body body) => body.SwungAt = Time.time;

        // A spell's burst in its element's sound (2026-11-28, the owner: a fire spell's burst should sound like fire).
        void HearNova(Vector3 at, float volume, SpellElement element) => Hear(Sound.Nova, at, volume, Recordings.NovaName(element));

        // An attack's warning gong (a boss winding up, a marked area): off for now (2026-11-28, the owner: "is a warning
        // sound needed at all; add it back later if it feels odd"). True brings it back; the pack's alarm and a
        // defense starting keep their sounds.
        public static readonly bool AttackWarningSound = false;

        void HearWarning(Vector3 at)
        {
            if (AttackWarningSound) Hear(Sound.Warning, at);
        }

        // The finisher's whoosh against the recorded swings (Heavy is made in code, 0.22 s and 3 dB louder than them).
        const float FinisherSwingVolume = 0.55f;

        // A monster's or boss's attack event for what is no blade: a call, a mend, a spell, a shot, a leap. Melee
        // monsters without sheet attacks and the blade shapes still swing.
        static bool NotABlade(Body attacker)
        {
            if (attacker.Kind == BodyKind.Monster && attacker.MobAttack != null)
                return attacker.MobAttack.Shape is not (MonsterAttackShape.Strike or MonsterAttackShape.Sweep or MonsterAttackShape.Thrust);
            if (attacker.Kind == BodyKind.Boss && attacker.BossAttack != null)
                return attacker.BossAttack.Shape is AttackShape.Summon or AttackShape.Burst or AttackShape.Spiral or AttackShape.Ring
                    or AttackShape.Share or AttackShape.Pluck or AttackShape.Trail;
            return false;
        }

        // Tags a player's running buffs add to their attacks, for colouring what they do.
        SkillTag GrantedTags(int playerId)
        {
            if (playerId == _client.PlayerId) return _client.Stats.GrantedTags;
            var tags = SkillTag.None;
            if (!_buffBits.TryGetValue(playerId, out byte bits)) return tags;
            for (int slot = 0; slot < 8; slot++)
            {
                if ((bits & (1 << slot)) != 0) tags |= _client.SkillOf(playerId, slot)?.Grants ?? SkillTag.None;
            }
            return tags;
        }

        // A ring around the player in the colours of the buffs running, mixed when there are several.
        void ShowAura(Body body, int playerId, int bits)
        {
            var mixed = Color.clear;
            int count = 0;
            for (int slot = 0; slot < 8; slot++)
            {
                if ((bits & (1 << slot)) == 0) continue;
                var skill = _client.SkillOf(playerId, slot);
                // A buff with a cue of its own (WorldView.SkillFx) is shown by that instead.
                if (skill == null || Feel.SkillFx && SkillFx.HasLoop(skill.Id)) continue;
                mixed += Palette.Of(skill.Tags | skill.Grants);
                count++;
            }
            body.Aura.enabled = count > 0;
            if (count == 0) return;
            mixed /= count;
            mixed.a = (0.7f + 0.2f * Mathf.Sin(Time.time * 6)) * InkOf(ByOf(playerId), StandingFloor);
            body.Aura.color = mixed;
            // Its dashes walk round, a step every tenth of a second.
            int frame = Mathf.FloorToInt(Time.time * 10) % EffectArt.AuraFrames;
            body.Aura.sprite = Sprites.Centered($"fx/aura/{body.AuraDiameter}/{frame}", () => EffectArt.Aura(body.AuraDiameter, frame));
            body.Aura.sortingOrder = body.Shape.sortingOrder - 1;
        }

        // ---- Shockwaves (2026-11-19, the hit-feel short): a thin ring flung out from a heavy blow, opening fast and
        // slowing, thinning and fading as it goes. Drawn crisp at each size (the sizes are kept in steps of two pixels).
        sealed class Wave
        {
            public SpriteRenderer Renderer;
            public float Age;
            public float Life;
            public float Radius;
            public Color Color;
            // Twice as thick, for a boss changing phase or falling (2026-11-19, the person: the phase ring thicker).
            public bool Bold;
            public FxBy By;
        }

        readonly List<Wave> _waves = new List<Wave>();

        void Shockwave(Vector3 position, float radius, Color color, bool bold = false)
        {
            if (!Feel.Wave) return;
            var renderer = Renderer(_root.transform, "Wave", null, color);
            renderer.transform.localPosition = position;
            renderer.sortingOrder = 18990;
            _waves.Add(new Wave { Renderer = renderer, Life = 0.22f + 0.04f * Mathf.Min(4, radius) + (bold ? 0.12f : 0), Radius = radius, Color = color, Bold = bold, By = _by });
            UpdateWave(_waves[_waves.Count - 1]);
        }

        void UpdateWaves(float deltaTime)
        {
            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                var wave = _waves[i];
                wave.Age += deltaTime;
                if (wave.Age >= wave.Life)
                {
                    Object.Destroy(wave.Renderer.gameObject);
                    _waves.RemoveAt(i);
                    continue;
                }
                UpdateWave(wave);
            }
        }

        void UpdateWave(Wave wave)
        {
            float t = Mathf.Clamp01(wave.Age / wave.Life);
            float open = 1 - (1 - t) * (1 - t) * (1 - t);
            int diameter = Mathf.Max(6, 2 * Mathf.RoundToInt(wave.Radius * Sprites.PixelsPerUnit * (0.15f + 0.85f * open)));
            int thickness = (t < 0.4f ? 3 : t < 0.75f ? 2 : 1) * (wave.Bold ? 2 : 1);
            wave.Renderer.sprite = Sprites.Centered($"fx/wave/{diameter}/{thickness}", () => EffectArt.Shockwave(diameter, thickness));
            var color = wave.Color;
            color.a *= (1 - t) * (1 - t * 0.5f) * InkOf(wave.By);
            wave.Renderer.color = color;
        }

        // The finisher's crescent drawn out to its longer reach (World.FinisherReach).
        static float FinisherSwingScale(Body body) =>
            (body.Diameter + 2 * (World.MeleeReach + World.FinisherReach)) / (body.Diameter + 2 * World.MeleeReach);

        void AddFlash(Vector3 position, float radius, Color color, FlashKind kind, bool behind = false)
        {
            if (kind == FlashKind.Impact && !Feel.Impact) return;
            int diameter = EffectArt.Diameter(radius * 2);
            var renderer = Renderer(_root.transform, "Flash", EffectSprite(kind, diameter, 0), color);
            renderer.transform.localPosition = position;
            renderer.sortingOrder = behind ? FxBehindOrder : 19000;
            // Sparkles drift up for a little longer than a blast lasts.
            float life = kind == FlashKind.Sparkles ? FlashLife * 1.6f : FlashLife;
            _flashes.Add(new Flash { Renderer = renderer, Kind = kind, Diameter = diameter, Life = life, Color = color, By = _by });
        }

        // Each flash runs through its frames, drawn at its own size, and fades over the last of them.
        void UpdateFlashes(float deltaTime)
        {
            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                var flash = _flashes[i];
                flash.Age += deltaTime;
                float t = Mathf.Clamp01(flash.Age / flash.Life);
                if (t >= 1)
                {
                    Object.Destroy(flash.Renderer.gameObject);
                    _flashes.RemoveAt(i);
                    continue;
                }
                int frame = Mathf.Min(EffectArt.Frames - 1, Mathf.FloorToInt(t * EffectArt.Frames));
                flash.Renderer.sprite = EffectSprite(flash.Kind, flash.Diameter, frame);
                var color = flash.Color;
                color.a = (t < 0.7f ? 0.9f : 0.9f * (1 - t) / 0.3f) * InkOf(flash.By);
                flash.Renderer.color = color;
            }
        }

        static Sprite EffectSprite(FlashKind kind, int diameter, int frame) => kind switch
        {
            FlashKind.Ring => Sprites.Centered($"fx/ring/{diameter}/{frame}", () => EffectArt.Ring(diameter, frame)),
            FlashKind.Vortex => Sprites.Centered($"fx/vortex/{diameter}/{frame}", () => EffectArt.Vortex(diameter, frame)),
            FlashKind.Sparkles => Sprites.Centered($"fx/sparkles/{diameter}/{frame}", () => EffectArt.Sparkles(diameter, frame)),
            FlashKind.Impact => Sprites.Centered($"fx/impact/{diameter}/{frame}", () => EffectArt.Impact(diameter, frame)),
            _ => Sprites.Centered($"fx/burst/{diameter}/{frame}", () => EffectArt.Burst(diameter, frame)),
        };

        Body Find(int id) => id == _client.PlayerId ? _self : _others.TryGetValue(id, out var body) ? body : null;

        // Puts a body where it is this frame: picks its sprite (the way it faces, a step of its walk), tints it
        // (grey when dormant or dead) and lays the glow over it for flashes, then the swing and health bar.
        // How far an afraid body shakes each way: a pixel.
        static float TremblePixel => 1f / Sprites.PixelsPerUnit;

        // A rogue in hiding (W2, Docs/ClassW2/rogue.md): see-through and violet on every screen.
        static Color HiddenLook(Color tint) => new Color(tint.r * 0.7f, tint.g * 0.5f, tint.b, 0.4f);

        void Place(Body body, Vec2 position, Vec2 facing, float health, float maxHealth, Color tint, Color glow, float deltaTime, float pulse = 0, bool showHealth = true,
            ItemBase weapon = null, ItemBase shield = null, SkillTag enchant = SkillTag.None)
        {
            body.LastPosition = body.Position;
            body.Faced = facing;
            body.Position = new Vector3(position.X, position.Y, 0);
            body.Root.localPosition = body.Shown;
            // By the feet, not the middle (묶음 B0): the same line props and fences sort by.
            int order = FootOrder(position.Y - body.Feet);

            bool dead = health <= 0;
            if (body.Kind == BodyKind.Player && (weapon != body.Held || shield != body.HeldShield || enchant != body.HeldEnchant || body.Gear.Kind == HeroWeapon.None && weapon != null))
            {
                body.Held = weapon;
                body.HeldShield = shield;
                body.HeldEnchant = enchant;
                body.Gear = ItemArt.Held(weapon, shield, enchant);
            }
            Animate(body, facing, deltaTime, dead);
            float scale = 1 + pulse * Mathf.Sin(Time.time * 30);
            // One pixel of squash and stretch (Docs/Feel.md, 2026-11-11, the research report's candidate 22): squat and
            // wide for a moment when struck, tall and narrow while leaning into a blow. A pixel of a 16-pixel body.
            float squashX = 1, squashY = 1;
            if (Feel.Squash && !dead)
            {
                if (body.HurtTime > HurtSeconds - SquashSeconds) (squashX, squashY) = (1 + OnePixel, 1 - OnePixel);
                else if (body.LungeTime > 0) (squashX, squashY) = (1 - OnePixel, 1 + OnePixel);
                // Just come up out of the floor: flat, up past its own height, and back to it.
                float up = (Time.time - body.Plopped) / 0.45f;
                if (up < 1) (squashX, squashY) = up < 0.3f ? (1.3f, 0.55f) : up < 0.6f ? (0.88f, 1.15f) : (1.08f, 0.92f);
            }
            body.Shape.transform.localScale = new Vector3(squashX, scale * squashY, 1);
            if (body.Id == QueenBatId) QueenBatLeans(body);
            // Leaning into an attack: out and back along its direction.
            if (!Feel.Lunge) body.LungeTime = 0;
            if (!Feel.Knock) body.KnockTime = 0;
            if (!Feel.Flash) body.FlashTime = 0;
            if (!Feel.Swing) body.SwingTime = 0;
            float lean = body.LungeTime > 0 ? Mathf.Sin(body.LungeTime / LungeSeconds * Mathf.PI) * LungeDistance * body.LungeReach : 0;
            // Knocked back by a blow: out and back the other way.
            float knock = body.KnockTime > 0 ? Mathf.Sin(body.KnockTime / KnockSeconds * Mathf.PI) * LungeDistance * body.KnockReach : 0;
            var offset = (Vector3)(body.Lunge * lean + body.Knock * knock);
            if (body.Trembling && !dead) offset.x += Mathf.Sin(Time.time * 60 + body.Position.x * 13) > 0 ? TremblePixel : -TremblePixel;
            body.KnockTime = Mathf.Max(0, body.KnockTime - deltaTime);
            body.Shape.transform.localPosition = new Vector3(0, -body.Feet, 0) + offset;
            body.Glow.transform.localPosition = body.Shape.transform.localPosition;
            body.LungeTime = Mathf.Max(0, body.LungeTime - deltaTime);
            ShowWeapon(body, weapon, facing, order, dead, offset);
            // A fallen player lies there in their own colours, dimmed; anything else dead is a grey ghost, but the cave
            // warden, whose fall is drawn on its own (WardenFalls).
            body.Shape.color = dead ? (body.Kind == BodyKind.Player ? DownColor : body.Kind == BodyKind.Boss && (_bossesFelled.Contains(body.EntityId) || body.Id == "cave_warden" || body.Id == "crystal_queen" || body.Id == "crown_wraith" || IsGateTwin(body.Id) || body.Id == ColossusId || body.Id == DragonId || body.Id == HydraId || body.Id == KyleId || body.Id == WhaleId || body.Id == MarshalId || body.Id == ApostleId || body.Id == DemonKingId) ? Color.clear : DeadColor) : tint;
            body.Shape.sortingOrder = order;
            body.Glow.transform.localScale = body.Shape.transform.localScale;
            body.Glow.color = dead ? Color.clear : body.FlashTime > 0 ? HitFlash : glow;
            if (body.Glow.color.a > 0) WhiteOf(body);
            body.Glow.sortingOrder = order + 1;
            ShowRim(body, deltaTime, dead);
            body.Shadow.enabled = !dead;

            body.Swing.enabled = body.SwingTime > 0;
            if (body.SwingTime > 0)
            {
                // The frame for how far through the swing it is (EffectArt.Swing).
                int frame = Mathf.Clamp(Mathf.FloorToInt((1 - body.SwingTime / SwingSeconds) * EffectArt.SwingFrames), 0, EffectArt.SwingFrames - 1);
                int size = body.SwingDiameter;
                body.Swing.sprite = Sprites.Centered($"fx/swing/{size}/{frame}", () => EffectArt.Swing(size, frame));
            }
            body.Swing.color = new Color(1, 1, 1, 0.85f * InkOf(ByOf(body)));
            body.Swing.sortingOrder = order + 3;

            float share = maxHealth > 0 ? Mathf.Clamp01(health / maxHealth) : 0;
            // An elite's bar is always there (Docs/WorldRework.md 들판 정예).
            bool barVisible = showHealth && !dead && (share < 0.999f || body.Elite != EliteRank.None);
            body.HealthBack.enabled = barVisible;
            body.HealthFill.enabled = barVisible;
            // As wide as an ordinary body's, or most of a big one's (MonsterLook.BarWidth).
            float bar = MonsterLook.BarWidth(body.Diameter);
            body.HealthBack.transform.localScale = new Vector3(bar + 0.04f, 0.12f, 1);
            body.HealthBack.transform.localPosition = new Vector3(0, body.Top + 0.15f, 0);
            body.HealthFill.transform.localScale = new Vector3(bar * share, 0.08f, 1);
            body.HealthFill.transform.localPosition = new Vector3(-bar / 2 + bar / 2 * share, body.Top + 0.15f, 0);
            body.HealthFill.color = share > 0.5f ? new Color(0.4f, 0.9f, 0.4f) : share > 0.25f ? new Color(0.95f, 0.8f, 0.3f) : new Color(0.95f, 0.3f, 0.25f);
            body.HealthBack.sortingOrder = order + 4;
            body.HealthFill.sortingOrder = order + 5;

            body.SwingTime = Mathf.Max(0, body.SwingTime - deltaTime);
            body.FlashTime = Mathf.Max(0, body.FlashTime - deltaTime);
            body.StrikeTime = Mathf.Max(0, body.StrikeTime - deltaTime);
            body.CastTime = Mathf.Max(0, body.CastTime - deltaTime);
            body.ReloadTime = Mathf.Max(0, body.ReloadTime - deltaTime);
            body.HurtTime = Mathf.Max(0, body.HurtTime - deltaTime);
            body.MotionTime = Mathf.Max(0, body.MotionTime - deltaTime);
            if (body.MotionTime <= 0) body.Motion = Motion.None;
        }

        // Players have their own pictures and motions (AnimateHero); monsters face left or right and bob, faster while
        // they move; the boss breathes.
        void Animate(Body body, Vec2 facing, float deltaTime, bool dead)
        {
            float speed = deltaTime > 0 ? Vector3.Distance(body.Position, body.LastPosition) / deltaTime : 0;
            bool moving = speed > 0.3f && speed < 30;
            body.Walked = moving ? body.Walked + deltaTime : 0;
            bool left = facing.X < 0;
            int frame;
            switch (body.Kind)
            {
                case BodyKind.Player:
                    AnimateHero(body, facing, deltaTime, dead, moving);
                    return;
                case BodyKind.Monster:
                case BodyKind.Minion:
                    frame = Mathf.FloorToInt(Time.time * (moving ? 6 : 3) + body.Seed * 0.37f) % CreatureArt.IdleFrames;
                    break;
                default:
                    frame = Mathf.FloorToInt(Time.time * (moving ? 4 : 1.5f)) % CreatureArt.IdleFrames;
                    break;
            }

            if (body.Kind == BodyKind.Boss && body.Id == "vein_eater")
            {
                AnimateVeinEater(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "shrine_samurai")
            {
                AnimateSamurai(body, facing, dead, moving, speed);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "black_knight")
            {
                AnimateKnight(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "silk_mother")
            {
                AnimateSpider(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "mad_general")
            {
                AnimateGeneral(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "cave_warden")
            {
                AnimateWarden(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "antlion")
            {
                AnimateAntlion(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "crystal_queen")
            {
                AnimateCrystalQueen(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "tide_serpent")
            {
                AnimateSerpent(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "lava_titan")
            {
                AnimateLavaTitan(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "void_lord")
            {
                AnimateVoidLord(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == "crown_wraith")
            {
                AnimateCrownWraith(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == DragonId)
            {
                AnimateDragon(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == HydraId)
            {
                AnimateHydra(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == ApostleId)
            {
                AnimateApostle(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == KyleId)
            {
                AnimateKyle(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == DemonKingId)
            {
                AnimateDemonKing(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && IsGateTwin(body.Id))
            {
                AnimateGateTwin(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == ColossusId)
            {
                AnimateColossus(body, facing, dead);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == MarshalId)
            {
                AnimateMarshal(body, facing, dead, moving);
                return;
            }
            if (body.Kind == BodyKind.Boss && body.Id == WhaleId)
            {
                AnimateVoidDevourer(body, facing, dead);
                return;
            }

            if (body.Kind == BodyKind.Boss)
            {
                // Eight ways, and a pose from what it is doing: winding up while its telegraph shows, the strike just
                // after an attack lands, leaning into a charge, roaring.
                var (view, turned) = BossSectors[SectorOf(facing)];
                var bossPose = dead ? BossPose.Idle
                    : body.StrikeTime > 0 ? BossPose.Strike
                    : body.BossState == BossState.Telegraph || body.BossState == BossState.Announce ? BossPose.Windup
                    : body.BossState == BossState.Charge ? BossPose.Charge
                    : body.BossState == BossState.Roar ? BossPose.Roar
                    : BossPose.Idle;
                int bossCode = 100000 + (((int)bossPose * 8 + (int)view) * 16 + frame) * 2 + (turned ? 1 : 0);
                if (bossCode == body.Frame) return;
                body.Frame = bossCode;
                string bossKey = $"{body.Kind}/{body.Id}/{Sprites.Key(body.Color)}/{view}/{bossPose}/{frame}";
                Func<PixelImage> drawBoss = () => CreatureArt.Boss(body.Id, body.Color, frame, view, bossPose);
                body.Shape.sprite = Sprites.Standing(bossKey, drawBoss);
                body.Glow.sprite = Sprites.Standing(bossKey + "/white", () => drawBoss().Silhouette());
                body.Shape.flipX = turned;
                body.Glow.flipX = turned;
                body.Top = -body.Feet + body.Shape.sprite.rect.height / Sprites.PixelsPerUnit;
                return;
            }

            if (body.Kind == BodyKind.Monster)
            {
                // Eight ways as two looks flipped: from the side, or from behind going away (up, or up and aside);
                // and a pose: hit, striking, winding up (2026-11-09).
                int sector = SectorOf(facing);
                var monsterView = !dead && (sector == 1 || sector == 2 || sector == 3) ? MonsterView.Back : MonsterView.Side;
                var monsterPose = dead ? MonsterPose.Idle
                    : body.HurtTime > 0 ? MonsterPose.Hurt
                    : body.StrikeTime > 0 ? MonsterPose.Strike
                    : body.EnemyState == EnemyState.Windup ? MonsterPose.Windup
                    : MonsterPose.Idle;
                // An elite leader wears a gold ring round its picture, not a bigger one (CreatureArt.Crowned, 2026-11-24).
                bool crowned = body.Elite == EliteRank.Leader;
                // A mid-boss standing dormant (World.IsDormant, B2b) is a still statue: grey stone, or a beast in ice.
                // A crystal mimic stands as crystals (B3b), but not one made an elite: it leads its fight as itself.
                bool dormant = !dead && body.EnemyState == EnemyState.Idle && CreatureArt.Sleeps(body.Id)
                    && !(body.Elite != EliteRank.None && CreatureArt.Mimics(body.Id));
                if (dormant)
                {
                    frame = 0;
                    monsterPose = MonsterPose.Idle;
                    monsterView = MonsterView.Side;
                }
                int monsterCode = 200000 + (crowned ? 100000 : 0) + (dormant ? 400000 : 0) + (((int)monsterPose * 4 + (int)monsterView) * 16 + frame) * 2 + (left ? 1 : 0);
                if (monsterCode == body.Frame) return;
                body.Frame = monsterCode;
                string monsterKey = $"{body.Kind}/{body.Id}/{Sprites.Key(body.Color)}/{monsterView}/{monsterPose}/{frame}" + (crowned ? "/leader" : "") + (dormant ? "/dormant" : "");
                Func<PixelImage> drawPlain = () => dormant
                    ? CreatureArt.Dormant(body.Id, CreatureArt.Monster(body.Id, body.Color, frame, monsterView, monsterPose))
                    : CreatureArt.Monster(body.Id, body.Color, frame, monsterView, monsterPose);
                Func<PixelImage> drawMonster = () => crowned ? CreatureArt.Crowned(drawPlain(), Sprites.ToRgba(EliteGold)) : drawPlain();
                body.Shape.sprite = Sprites.Standing(monsterKey, drawMonster);
                body.Glow.sprite = Sprites.Standing(monsterKey + "/white", () => drawMonster().Silhouette());
                body.Shape.flipX = left;
                body.Glow.flipX = left;
                body.Top = -body.Feet + body.Shape.sprite.rect.height / Sprites.PixelsPerUnit;
                return;
            }

            int code = frame * 2 + (left ? 1 : 0);
            if (code == body.Frame) return;
            body.Frame = code;
            string key = $"{body.Kind}/{body.Id}/{Sprites.Key(body.Color)}/{frame}";
            Func<PixelImage> draw = body.Kind switch
            {
                BodyKind.Monster => () => CreatureArt.Monster(body.Id, body.Color, frame),
                BodyKind.Minion => () => CreatureArt.Minion(body.Id, body.Color, frame),
                _ => () => CreatureArt.Boss(body.Id, body.Color, frame),
            };
            body.Shape.sprite = Sprites.Standing(key, draw);
            body.Glow.sprite = Sprites.Standing(key + "/white", () => draw().Silhouette());
            body.Shape.flipX = left;
            body.Glow.flipX = left;
            body.Top = -body.Feet + body.Shape.sprite.rect.height / Sprites.PixelsPerUnit;
        }

        // A player: one of eight ways, in the motion and frame of what they are doing with what they hold (HeroArt).
        // The picture is cut from the hero's canvas and stands on its feet point; its white twin waits until a flash
        // shows it.
        void AnimateHero(Body body, Vec2 facing, float deltaTime, bool dead, bool moving)
        {
            // Down, and up again: the fall plays once and its last frame is held; a player first seen down is already
            // lying there.
            if (dead) body.DownTime = body.DownTime < 0 ? (body.Frame == -1 ? 100 : 0) : body.DownTime + deltaTime;
            else if (body.DownTime >= 0)
            {
                body.DownTime = -1;
                body.RiseTime = HeroArt.SecondsOf(HeroMove.Rise, HeroWeapon.None);
            }
            // A roll is drawn the way it goes, whichever way they aim.
            if (!dead && body.Motion == Motion.Roll && body.MotionTime > 0) facing = body.RollWay;
            int sector = SectorOf(facing);
            var (look, left) = Sectors[sector];
            Settle(body, deltaTime, dead);
            ComeRound(body, sector, left, deltaTime, dead);
            bool shifted = BeastSettle(body, deltaTime, dead);
            var (move, frame, blink) = HeroPose(body, moving, dead);
            body.RiseTime = Mathf.Max(0, body.RiseTime - deltaTime);
            // A shifted druid (Docs/ClassW2/druid.md) is the beast's own body, not a tinted person. Down, they are a
            // person again.
            if (shifted && move != HeroMove.Fall && move != HeroMove.Rise)
            {
                ShowBeast(body, look, left, moving);
                return;
            }
            // Down or drinking, the weapon is put away.
            var gear = dead || move == HeroMove.Rise || move == HeroMove.Drink ? HeroGear.None : GearOf(body, HeroArt.ClassOf(move) ?? body.ClassId);
            int code = (((int)move * 8 + (int)look) * HeroArt.FrameNumbers + frame) * 4 + (left ? 1 : 0) + (blink ? 2 : 0);
            var style = body.Style;
            uint styleCode = style is CharacterLook known ? known.Packed + 1 : 0;
            if (code == body.Frame && gear.Key == body.GearShown && styleCode == body.StyleShown) return;
            body.Frame = code;
            body.GearShown = gear.Key;
            body.StyleShown = styleCode;
            var tunic = body.Color;
            // Each look is its own sprite (HeroArt.Key); a player whose look is not known yet is the tunic's.
            string paint = style is CharacterLook keyed ? HeroArt.Key(keyed) : Sprites.Key(tunic);
            string key = $"hero/{gear.Key}/{paint}/{look}/{move}/{frame}{(blink ? "/blink" : "")}";
            Func<PixelImage> draw = style is CharacterLook drawn
                ? () => HeroArt.Draw(look, move, frame, gear, drawn, blink)
                : () => HeroArt.Draw(look, move, frame, gear, tunic, blink);
            body.Shape.sprite = Sprites.Anchored(key, draw, HeroArt.FeetX, HeroArt.FeetY);
            body.White = () => Sprites.Anchored(key + "/white", () => draw().Silhouette(), HeroArt.FeetX, HeroArt.FeetY);
            body.Edge = () => Sprites.Anchored(key + "/edge", () => draw().Rim(RimColor), HeroArt.FeetX + 1, HeroArt.FeetY + 1);
            body.Shape.flipX = left;
            body.Glow.flipX = left;
            body.Top = -body.Feet + HeroArt.Tall / (float)Sprites.PixelsPerUnit;
        }

        static readonly Color DodgeColor = new Color(0.8f, 0.95f, 1f);

        // A player's roll begins (World.Roll.cs): the motion for what they hold, drawn the way it goes; its effect laid
        // from where it began along the way it will go (a tumble's dust, a slide's scuffs, a gliding step's
        // afterimages, SkillFx.Roll and Docs/SkillEffects.md), as far as the walls let it; and its sound. from is where
        // they were when it began, slow what a chill or a web takes off it.
        void StartRoll(Body body, Vec2 way, Vec2 from, int playerId, float slow = 1)
        {
            bool mine = playerId == _client.PlayerId;
            if (way.LengthSquared < 1e-6f) way = body.Faced.LengthSquared > 1e-6f ? body.Faced : new Vec2(0, -1);
            way = way.Normalized;
            Start(body, Motion.Roll, World.RollSeconds);
            body.RollWay = way;
            if (Tucks(body)) body.AtEase = true;
            body.CastTime = 0;
            body.HurtTime = 0;
            body.SwingTime = 0;
            RollsShown++;
            Hear(Sound.Roll, body.Position, mine ? 1 : 0.6f);
            var feet = new Vector3(from.X, from.Y - body.Feet, 0);
            if (!Feel.SkillFx)
            {
                AddFlash(feet, 0.8f, Palette.Dust, FlashKind.Burst);
                return;
            }
            var at = from;
            if (_client.Map != null)
            {
                for (int i = 0; i < World.RollTicks; i++) at = PlayerMotor.Roll(_client.Map, at, way, slow);
            }
            else at = from + way * World.RollDistance;
            var held = body.Gear.Kind;
            var tags = GrantedTags(playerId);
            var ramp = SkillFx.RampOf(tags) ?? FxRamp.Mist;
            var fx = AddFx(FxProgram.Cast, held == HeroWeapon.Bow ? Tucks(body) ? SkillFx.RollTuck : SkillFx.RollSlide : held == HeroWeapon.Staff && body.Gear.Style != HeroStyle.Spear ? SkillFx.RollBlink : SkillFx.Roll, feet,
                new FxContext { Dir = way.Angle, Length = Vec2.Distance(from, at) * Sprites.PixelsPerUnit, Main = ramp }, mine);
            if (fx != null) fx.Ghost = body.Shape.sprite;
        }

        // The gunner, the hunter and the artillerist go over the shoulder in the middle of a fight too, and come up the way
        // they stand: the shared slide of whoever holds a bow read as a few quick steps with a gun on their arm.
        static bool Tucks(Body body) => (body.ClassId == "gunner" || body.ClassId == "hunter" || body.ClassId == "artillery") && Has(body, HeroArt.OwnRoll);

        // How long after the last blow a class that has a way of its own to stand puts its weapon up.
        const float EaseAfter = 1.2f;

        // At ease and turned to another of the eight ways, a class with a motion for it (HeroArt.OwnTurnLeft) steps round
        // instead of being the other picture at once. Anything else they begin is over it.
        static void ComeRound(Body body, int sector, bool left, float deltaTime, bool dead)
        {
            int from = body.Sector;
            body.Sector = sector;
            body.TurnTime = Mathf.Max(0, body.TurnTime - deltaTime);
            if (dead || !body.AtEase || body.MotionTime > 0 || body.HurtTime > 0 || body.EaseTime > 0)
            {
                body.TurnTime = 0;
                return;
            }
            if (from < 0 || from == sector) return;
            bool back = (from - sector + 12) % 8 - 4 > 0;
            var move = HeroArt.OwnMove(body.ClassId, back != left ? HeroArt.OwnTurnLeft : HeroArt.OwnTurnRight, body.Gear.Style);
            if (move == HeroMove.Stand) return;
            // Sweeping on through several of them goes on with the step it is in and does not begin it over and over.
            float whole = HeroArt.SecondsOf(move, body.Gear.Style);
            body.TurnTime = body.TurnTime > 0 ? Mathf.Max(body.TurnTime, whole * 0.6f) : whole;
            body.TurnMove = move;
        }

        static bool Has(Body body, string manner) => HeroArt.OwnMove(body.ClassId, manner, body.Gear.Style) != HeroMove.Stand;

        // Keeps whether they stand at ease (Body.AtEase).
        static void Settle(Body body, float deltaTime, bool dead)
        {
            body.EaseTime = Mathf.Max(0, body.EaseTime - deltaTime);
            if (dead)
            {
                body.AtEase = true;
                return;
            }
            // What they hold changed in the middle of a motion of their own that is not made for the new weapon: it is over.
            if (body.Motion == Motion.Own && body.MotionTime > 0 && !HeroArt.Has(body.OwnMove, body.Gear.Style))
            {
                body.Motion = Motion.None;
                body.MotionTime = 0;
            }
            if (body.Motion == Motion.Own && body.MotionTime > 0)
            {
                body.AtEase = HeroArt.EndsAtEase(body.OwnMove, body.Gear.Style);
                body.Idle = body.EaseTime = 0;
                return;
            }
            bool rolling = body.Motion == Motion.Roll && Has(body, HeroArt.OwnRoll);
            if (body.StrikeTime > 0 || body.CastTime > 0 || body.ReloadTime > 0 || body.MotionTime > 0 && !rolling)
            {
                body.AtEase = false;
                body.Idle = body.EaseTime = 0;
                return;
            }
            body.Idle += deltaTime;
            if (body.AtEase || body.Idle < EaseAfter) return;
            body.AtEase = true;
            var ease = HeroArt.OwnMove(body.ClassId, HeroArt.OwnEase, body.Gear.Style);
            if (ease != HeroMove.Stand) body.EaseTime = HeroArt.SecondsOf(ease, body.Gear.Style);
        }

        // What they hold with what their class wears.
        static HeroGear GearOf(Body body, string classId)
        {
            if (!HeroArt.Wears(classId)) return body.Gear;
            if (body.WornBy != classId || body.WornKey != body.Gear.Key)
            {
                body.Worn = new HeroGear(body.Gear, classId);
                body.WornBy = classId;
                body.WornKey = body.Gear.Key;
            }
            return body.Worn;
        }

        // A class's own motion so far in: the legs go on walking under it while they move. One with a blow holds its feet
        // until just after it and then goes over into the walk (HeroArt.Blended); past that, false: they simply walk.
        static bool OwnFrame(HeroMove move, HeroStyle style, float elapsed, bool moving, float walked, out int frame)
        {
            frame = HeroArt.FrameAt(move, style, elapsed);
            if (!moving) return true;
            float blow = HeroArt.StrikeSeconds(move, style);
            int walk = HeroArt.FrameAt(HeroMove.Walk, style, walked), settled = 0;
            if (blow > 0)
            {
                if (elapsed <= blow + PlantSeconds) return true;
                settled = 1 + (int)((elapsed - blow - PlantSeconds) / HeroArt.SettleSeconds);
                if (settled > HeroArt.SettleSteps) return false;
            }
            frame = HeroArt.Blended(frame, walk, settled);
            return true;
        }

        // How long past its blow a strike holds the legs still; after that, walking takes over from the way back to rest.
        const float PlantSeconds = 0.1f;

        // What a player is doing, most pressing first: down, getting up, flinching from a hit, a motion of their own
        // (drinking, a skill sent forward or round), striking with what they hold (the combo's step, HeroArt), casting,
        // walking; standing, they breathe and now and then blink, each at their own moment. The frame is the one their
        // picture shows that long into the motion.
        static (HeroMove Move, int Frame, bool Blink) HeroPose(Body body, bool moving, bool dead)
        {
            var held = body.Gear.Kind;
            if (dead) return (HeroMove.Fall, HeroArt.FrameAt(HeroMove.Fall, HeroWeapon.None, body.DownTime), false);
            if (body.RiseTime > 0) return (HeroMove.Rise, HeroArt.FrameAt(HeroMove.Rise, HeroWeapon.None, HeroArt.SecondsOf(HeroMove.Rise, HeroWeapon.None) - body.RiseTime), false);
            var hand = body.Gear.Style;
            // How the class does it at ease, where it has a way of its own.
            HeroMove Manner(string manner, HeroMove shared) => body.AtEase && HeroArt.OwnMove(body.ClassId, manner, hand) is var own && own != HeroMove.Stand ? own : shared;
            if (body.Motion == Motion.Roll && body.MotionTime > 0) 
            {
                var roll = Manner(HeroArt.OwnRoll, HeroMove.Roll);
                return (roll, HeroArt.FrameAt(roll, hand, body.MotionLength - body.MotionTime), false);
            }
            if (body.HurtTime > 0)
            {
                var hurt = Manner(HeroArt.OwnHurt, HeroMove.Hurt);
                return (hurt, HeroArt.FrameAt(hurt, hand, HurtSeconds - body.HurtTime), false);
            }
            if (body.Motion == Motion.Own && body.MotionTime > 0 && body.OwnMove == HeroMove.Salvo)
            {
                // The art of a gun and a cannon: a gun's is run with, a cannon's until it has thumped its three away.
                float into = body.MotionLength - body.MotionTime;
                if (hand == HeroStyle.Gun && body.ReloadTime > 0 && into > KickSeconds) return ReloadPose(body, moving);
                return (HeroMove.Salvo, ArmedFrame(HeroMove.Salvo, body, into, moving && (hand == HeroStyle.Gun || into > LobSeconds)), false);
            }
            else if (body.Motion == Motion.Own && body.MotionTime > 0)
            {
                if (OwnFrame(body.OwnMove, hand, body.MotionLength - body.MotionTime, moving, body.Walked, out int shown)) return (body.OwnMove, shown, false);
            }
            else
            if (body.Motion != Motion.None && body.MotionTime > 0)
            {
                var move = body.Motion == Motion.Drink ? HeroMove.Drink : body.Motion == Motion.Spin ? HeroMove.Spread : HeroMove.Thrust;
                float elapsed = body.MotionLength - body.MotionTime;
                if (!(moving && move == HeroMove.Thrust && elapsed > HeroArt.StrikeSeconds(move, held) + PlantSeconds))
                    return (move, HeroArt.FrameAt(move, move == HeroMove.Drink ? HeroWeapon.None : held, elapsed), false);
            }
            else if (body.StrikeTime > 0)
            {
                var move = (HeroMove)((int)HeroMove.Attack1 + Mathf.Clamp(body.Combo, 0, World.ComboSteps - 1));
                float elapsed = body.StrikeLength - body.StrikeTime;
                var style = body.Gear.Style;
                // The rounds just gone are being put back as soon as the last one's kick is over.
                if (style == HeroStyle.Gun && body.ReloadTime > 0 && elapsed > KickSeconds) return ReloadPose(body, moving);
                // A gun is fired on the run, and what a crossbow and a cannon do after the shot (bent or loaded again)
                // goes on over the walking legs.
                if (style == HeroStyle.Gun || style == HeroStyle.Cannon || style == HeroStyle.Crossbow)
                    return (move, ArmedFrame(move, body, elapsed, moving && (style == HeroStyle.Gun || elapsed > HeroArt.StrikeSeconds(move, style) + PlantSeconds)), false);
                if (!(moving && elapsed > HeroArt.StrikeSeconds(move, style) + PlantSeconds)) return (move, HeroArt.FrameAt(move, style, elapsed), false);
            }
            else if (body.ReloadTime > 0 && hand == HeroStyle.Gun) return ReloadPose(body, moving);
            else if (body.CastTime > 0) return (HeroMove.Cast, HeroArt.FrameAt(HeroMove.Cast, held, body.CastLength - body.CastTime), false);
            if (body.EaseTime > 0 && HeroArt.OwnMove(body.ClassId, HeroArt.OwnEase, hand) is var ease && ease != HeroMove.Stand)
            {
                OwnFrame(ease, hand, HeroArt.SecondsOf(ease, hand) - body.EaseTime, moving, body.Walked, out int easing);
                return (ease, easing, false);
            }
            if (body.TurnTime > 0 && HeroArt.Has(body.TurnMove, hand))
            {
                OwnFrame(body.TurnMove, hand, HeroArt.SecondsOf(body.TurnMove, hand) - body.TurnTime, moving, body.Walked, out int turning);
                return (body.TurnMove, turning, false);
            }
            if (moving)
            {
                var walk = Manner(HeroArt.OwnWalk, HeroMove.Walk);
                return (walk, HeroArt.FrameAt(walk, hand, body.Walked), false);
            }
            float time = Time.time + body.Seed * 0.61f;
            var stand = Manner(HeroArt.OwnStand, HeroMove.Stand);
            return (stand, HeroArt.FrameAt(stand, hand, time), time % BlinkEvery < BlinkSeconds);
        }

        // What a player holds to the mouth: the bottle or food at the right hand of the drinking picture, tipping back
        // with it, in front of the body or behind it as the hand is. (The weapon is part of the body's picture.)
        void ShowWeapon(Body body, ItemBase weapon, Vec2 facing, int order, bool dead, Vector3 offset)
        {
            bool drinking = body.Kind == BodyKind.Player && body.Motion == Motion.Drink && body.MotionTime > 0 && body.Holding != null && !dead;
            body.Weapon.enabled = drinking;
            if (!drinking) return;
            var (look, left) = Sectors[SectorOf(facing)];
            int frame = HeroArt.FrameAt(HeroMove.Drink, HeroWeapon.None, body.MotionLength - body.MotionTime);
            var joints = HeroArt.JointsOf(look, HeroMove.Drink, frame, HeroGear.None);
            float x = (joints.RightX - HeroArt.FeetX) / Sprites.PixelsPerUnit, y = (HeroArt.FeetY - joints.RightY) / Sprites.PixelsPerUnit;
            body.Weapon.sprite = body.Holding;
            body.Weapon.transform.localPosition = new Vector3(left ? -x : x, -body.Feet + y + 2f / Sprites.PixelsPerUnit, 0) + offset;
            // The icon stands upright: turned from upright by how far the hand has tipped it.
            float tip = joints.RightAngle - 90;
            body.Weapon.transform.localRotation = Quaternion.Euler(0, 0, left ? -tip : tip);
            body.Weapon.transform.localScale = Vector3.one * HeldScale;
            body.Weapon.flipX = left;
            body.Weapon.sortingOrder = joints.RightInFront ? order + 2 : order - 1;
        }

        // A bottle or food in the hand is drawn smaller than its icon, so it does not hide the face.
        const float HeldScale = 0.55f;

        static Color BodyColor(Body body) => new Color32(body.Color.R, body.Color.G, body.Color.B, 255);

        // Burning flickers orange over a body; chilled tints it icy blue. A telegraph's glow wins over the burn.
        // A pyromancer's burn stacks on a monster or boss: a flame at its feet, bigger and brighter for each stack.
        static void ShowBurnStacks(Body body, EntityView view)
        {
            int stacks = view.BurnStacks;
            if (stacks <= 0)
            {
                if (body.Burn != null) body.Burn.enabled = false;
                return;
            }
            if (body.Burn == null)
            {
                body.Burn = Renderer(body.Root, "Burn", null, Color.white);
                body.Burn.transform.localPosition = new Vector3(0, -body.Feet + 3f / Sprites.PixelsPerUnit, 0);
            }
            body.Burn.enabled = true;
            int frame = Mathf.FloorToInt(Time.time * 8 + view.Id) % EffectArt.BurnFrames;
            body.Burn.sprite = Sprites.Centered($"fx/burn/{frame}", () => EffectArt.BurnFlame(frame));
            float share = Mathf.Clamp01(stacks / (float)Afflictions.MaxStacks);
            float width = body.Diameter * (0.55f + 0.6f * share);
            body.Burn.transform.localScale = Vector3.one * (width * Sprites.PixelsPerUnit / 16f);
            body.Burn.color = new Color(1, 1, 1, 0.55f + 0.4f * share);
            body.Burn.sortingOrder = body.Shape.sortingOrder + 1;
        }

        // Lightning's marks (W1 전격술사): sparks jumping over the body while 감전, more and brighter while 마비.
        static void ShowShock(Body body, EntityView view)
        {
            if (!view.Shocked && !view.Paralyzed)
            {
                if (body.Shock != null) body.Shock.enabled = false;
                return;
            }
            if (body.Shock == null) body.Shock = Renderer(body.Root, "Shock", null, Color.white);
            body.Shock.enabled = true;
            // Paralysis crackles faster.
            int frame = Mathf.FloorToInt(Time.time * (view.Paralyzed ? 14 : 7) + view.Id) % EffectArt.ShockFrames;
            body.Shock.sprite = Sprites.Centered($"fx/shock/{frame}", () => EffectArt.ShockSpark(frame));
            float width = body.Diameter * (view.Paralyzed ? 1.3f : 1.05f);
            body.Shock.transform.localPosition = new Vector3(0, body.Diameter * 0.15f, 0);
            body.Shock.transform.localScale = Vector3.one * (width * Sprites.PixelsPerUnit / 16f);
            body.Shock.color = new Color(1, 1, 1, view.Paralyzed ? 1f : 0.7f);
            body.Shock.sortingOrder = body.Shape.sortingOrder + 2;
        }

        // Daunted (W1 R4 뒤): over an afraid monster's head a "!" between drops of cold sweat, over a slowed or held
        // boss an hourglass of ice running down.
        public static int DauntMarksShown { get; private set; }
        public static int SummonHurtsHeard { get; private set; }
        public static int IceBreaksHeard { get; private set; }

        static void ShowDaunt(Body body, EntityView view)
        {
            bool boss = view.Kind == EntityKind.Boss;
            if (!view.Daunted || !boss && view.Kind != EntityKind.Monster)
            {
                if (body.Daunt != null) body.Daunt.enabled = false;
                return;
            }
            if (body.Daunt == null)
            {
                body.Daunt = Renderer(body.Root, "Daunt", null, Color.white);
                DauntMarksShown++;
            }
            body.Daunt.enabled = true;
            if (boss)
            {
                int frame = Mathf.FloorToInt(Time.time * 3) % EffectArt.SlowFrames;
                body.Daunt.sprite = Sprites.Centered($"fx/slow/{frame}", () => EffectArt.SlowMark(frame));
            }
            else
            {
                int frame = Mathf.FloorToInt(Time.time * 8 + view.Id) % EffectArt.FearFrames;
                body.Daunt.sprite = Sprites.Centered($"fx/fear/{frame}", () => EffectArt.FearMark(frame));
            }
            // Above the health bar; a boss's sits by its shoulder, clear of its name.
            body.Daunt.transform.localPosition = boss ? new Vector3(body.Diameter * 0.5f, body.Top + 0.1f, 0) : new Vector3(0, body.Top + 0.6f, 0);
            body.Daunt.sortingOrder = 20001;
        }

        // The ranger's mark (W1 레인저): a red sight over the body, slowly breathing.
        static void ShowMark(Body body, EntityView view)
        {
            if (!view.Marked)
            {
                if (body.Mark != null) body.Mark.enabled = false;
                return;
            }
            if (body.Mark == null) body.Mark = Renderer(body.Root, "Mark", null, Color.white);
            body.Mark.enabled = true;
            body.Mark.sprite = Sprites.Centered("fx/mark", EffectArt.MarkReticle);
            float width = body.Diameter * (1.15f + 0.08f * Mathf.Sin(Time.time * 5 + view.Id));
            body.Mark.transform.localPosition = new Vector3(0, body.Diameter * 0.15f, 0);
            body.Mark.transform.localScale = Vector3.one * (width * Sprites.PixelsPerUnit / 16f);
            body.Mark.color = new Color(1, 1, 1, 0.85f);
            body.Mark.sortingOrder = body.Shape.sortingOrder + 3;
        }

        // The priest's marks on a player (W1 사제), on allies and on oneself: a gold bubble while the holy shield holds,
        // a halo with wings while the guardian angel watches, and a gold star circling one who carries a blessing.
        void ShowHoly(Body body, int id, bool shield, bool angel, bool graced)
        {
            float ink = InkOf(ByOf(body), StandingFloor);
            float px = Sprites.PixelsPerUnit / 16f;
            if (shield)
            {
                if (body.Bubble == null) body.Bubble = Renderer(body.Root, "HolyBubble", null, Color.white);
                body.Bubble.enabled = true;
                body.Bubble.sprite = Sprites.Centered("fx/holy_bubble", EffectArt.HolyBubble);
                float width = body.Diameter * (1.45f + 0.04f * Mathf.Sin(Time.time * 3 + id));
                body.Bubble.transform.localPosition = new Vector3(0, body.Diameter * 0.35f, 0);
                body.Bubble.transform.localScale = Vector3.one * (width * px * 16f / 24f);
                body.Bubble.color = new Color(1, 1, 1, (0.75f + 0.15f * Mathf.Sin(Time.time * 4 + id)) * ink);
                body.Bubble.sortingOrder = body.Shape.sortingOrder + 2;
            }
            else if (body.Bubble != null) body.Bubble.enabled = false;
            if (angel)
            {
                if (body.Halo == null) body.Halo = Renderer(body.Root, "AngelHalo", null, Color.white);
                body.Halo.enabled = true;
                body.Halo.sprite = Sprites.Centered("fx/angel_halo", EffectArt.AngelHalo);
                float bob = 0.06f * body.Diameter * Mathf.Sin(Time.time * 2.5f + id);
                body.Halo.transform.localPosition = new Vector3(0, body.Diameter * 1.25f + bob, 0);
                body.Halo.transform.localScale = Vector3.one * (body.Diameter * px);
                body.Halo.color = new Color(1, 1, 1, ink);
                body.Halo.sortingOrder = body.Shape.sortingOrder + 3;
            }
            else if (body.Halo != null) body.Halo.enabled = false;
            if (graced)
            {
                if (body.Grace == null) body.Grace = Renderer(body.Root, "Grace", null, Color.white);
                body.Grace.enabled = true;
                body.Grace.sprite = Sprites.Centered("fx/grace", EffectArt.GraceMote);
                float angle = Time.time * 2.2f + id;
                body.Grace.transform.localPosition = new Vector3(Mathf.Cos(angle) * body.Diameter * 0.6f,
                    body.Diameter * (0.45f + 0.18f * Mathf.Sin(angle)), 0);
                body.Grace.transform.localScale = Vector3.one * (body.Diameter * 0.35f * px * 16f / 5f);
                body.Grace.color = new Color(1, 1, 1, (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.time * 6 + id))) * ink);
                body.Grace.sortingOrder = body.Shape.sortingOrder + (Mathf.Sin(angle) > 0 ? -1 : 3);
            }
            else if (body.Grace != null) body.Grace.enabled = false;
        }

        static (Color Tint, Color Glow) StatusLook(byte status, Color tint, Color glow)
        {
            if ((status & StatusBits.Chilled) != 0) tint *= ChillTint;
            // Caught in a web (only one's own state says so): paled, as if wrapped in it.
            if ((status & StatusBits.Snared) != 0) tint *= SnareTint;
            if ((status & StatusBits.Burning) != 0 && glow.a <= 0) glow = Faded(BurnColor, 0.18f + 0.14f * Mathf.Abs(Mathf.Sin(Time.time * 17)));
            return (tint, glow);
        }

        static readonly Color ChillTint = new Color(0.62f, 0.82f, 1f);
        static readonly Color SnareTint = new Color(0.86f, 0.86f, 0.9f);
        static readonly Color BurnColor = new Color(1f, 0.5f, 0.15f);
        static readonly Color BoltColor = new Color(1f, 0.95f, 0.5f);
        static readonly Color RecallColor = new Color(0.55f, 0.75f, 1f);

        // Lightning's jump: little squares along a jagged path that vanish in a moment.
        void Bolt(Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            int steps = Mathf.Max(3, Mathf.RoundToInt(length * 6));
            var side = Vector3.Cross(to - from, Vector3.forward).normalized;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float jag = i == 0 || i == steps ? 0 : (UnityEngine.Random.value - 0.5f) * 0.25f;
                var renderer = Renderer(_root.transform, "Bolt", Shapes.Square, BoltColor);
                renderer.transform.localPosition = Vector3.Lerp(from, to, t) + side * jag;
                renderer.transform.localScale = Vector3.one * (2f / Sprites.PixelsPerUnit);
                renderer.sortingOrder = 19001;
                _bits.Add(new Bit { Renderer = renderer, Velocity = Vector3.zero, Color = BoltColor, Life = 0.18f });
            }
            Hear(Sound.Zap, to, 0.5f);
        }

        // Bits flying out of something that died, in its colour, more for something bigger.
        void Burst(Vector3 at, Color color, float size)
        {
            if (!Feel.Bits) return;
            int count = Mathf.RoundToInt(BitsPerDeath * Mathf.Clamp(size, 0.6f, 2.5f));
            for (int i = 0; i < count; i++)
            {
                float angle = (i + UnityEngine.Random.value * 0.5f) / count * Mathf.PI * 2;
                float speed = (1.5f + UnityEngine.Random.value * 2.5f) * Mathf.Max(1, size * 0.6f);
                var renderer = Renderer(_root.transform, "Bit", Shapes.Square, color);
                renderer.transform.localPosition = at + new Vector3(0, 0.1f, 0);
                renderer.transform.localScale = Vector3.one * (2f / Sprites.PixelsPerUnit);
                renderer.sortingOrder = 19000;
                _bits.Add(new Bit { Renderer = renderer, Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Color = color });
            }
        }

        void UpdateBits(float deltaTime)
        {
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var bit = _bits[i];
                bit.Age += deltaTime;
                if (bit.Age >= bit.Life)
                {
                    Object.Destroy(bit.Renderer.gameObject);
                    _bits.RemoveAt(i);
                    continue;
                }
                bit.Velocity *= Mathf.Exp(-bit.Drag * deltaTime);
                bit.Velocity += bit.Fall * deltaTime;
                var step = bit.Velocity;
                if (bit.Sway != 0) step.x += Mathf.Sin(bit.Age * 4 + bit.Phase) * bit.Sway;
                var place = bit.Renderer.transform;
                place.localPosition += step * deltaTime;
                if (bit.Spin != 0) place.localRotation = Quaternion.Euler(0, 0, bit.Phase * Mathf.Rad2Deg + bit.Spin * bit.Age);
                if (bit.Tumble)
                {
                    var scale = place.localScale;
                    scale.x = scale.y * Mathf.Max(0.2f, Mathf.Abs(Mathf.Cos(bit.Age * 7 + bit.Phase)));
                    place.localScale = scale;
                }
                if (bit.Thin) place.localScale = new Vector3(bit.Scale.x, bit.Scale.y * Mathf.Clamp01((1 - bit.Age / bit.Life) * 1.8f), 1);
                var color = bit.Color;
                // Fading from the alpha it started with (a faint flash stays faint); a petal only over its last third.
                float left = 1 - bit.Age / bit.Life;
                color.a = bit.Color.a * (bit.LateFade ? Mathf.Clamp01(left * 3) : left);
                bit.Renderer.color = color;
            }
        }

        Body MakeBody(BodyKind kind, string id, int seed, float radius, Rgba color)
        {
            var root = new GameObject(id).transform;
            root.SetParent(_root.transform, false);
            float diameter = radius * 2;
            int shadowWidth = Mathf.Max(6, Mathf.RoundToInt(diameter * Sprites.PixelsPerUnit * 0.9f));
            var body = new Body
            {
                Root = root,
                Kind = kind,
                Id = id,
                Seed = seed,
                Color = color,
                Diameter = diameter,
                // Bodies stand a little below their centre, so the round shape the game uses sits around their feet
                // (MonsterLook.FootOffset: where a body's picture stands, for sorting by the feet).
                Feet = MonsterLook.FootOffset(radius),
                Shape = Renderer(root, "Shape", null, Color.white),
                Glow = Renderer(root, "Glow", null, Color.clear),
                Shadow = Renderer(root, "Shadow", Sprites.Centered("shadow/" + shadowWidth, () => CreatureArt.Shadow(shadowWidth)), Color.white),
                Swing = Renderer(root, "Swing", null, Color.white),
                // The swing reaches MeleeReach past the edge of the body; the buff ring sits a little outside it.
                SwingDiameter = EffectArt.Diameter(diameter + World.MeleeReach * 2),
                AuraDiameter = EffectArt.Diameter(diameter * 1.7f),
                HealthBack = Renderer(root, "HealthBack", Shapes.Square, new Color(0, 0, 0, 0.6f)),
                HealthFill = Renderer(root, "HealthFill", Shapes.Square, Color.green),
                Aura = Renderer(root, "Aura", null, Color.clear),
                Weapon = Renderer(root, "Weapon", null, Color.white),
            };
            body.Shape.transform.localPosition = new Vector3(0, -body.Feet, 0);
            body.Glow.transform.localPosition = body.Shape.transform.localPosition;
            body.Shadow.transform.localPosition = new Vector3(0, -body.Feet + 1f / Sprites.PixelsPerUnit, 0);
            body.Shadow.sortingOrder = -30;
            body.Aura.enabled = false;
            body.HealthBack.transform.localScale = new Vector3(0.84f, 0.12f, 1);
            // A weapon icon is drawn to fill a bag slot; in the hand it is a little smaller than the body.
            body.Weapon.transform.localScale = Vector3.one * 0.8f;
            body.Weapon.enabled = false;
            return body;
        }

        static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, Color color)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            return renderer;
        }

        // Two tilemaps: the ground (floor and rock, each tile drawn to match its neighbours) and over it the things
        // placed on the floor.
        void BuildTiles(WorldClient client)
        {
            var map = client.Map;
            var grid = new GameObject("Grid", typeof(Grid));
            grid.transform.SetParent(_root.transform, false);
            _ground = AddTilemap(grid.transform, "Ground", -100);
            _corners = AddTilemap(grid.transform, "Corners", -99);
            _underlay = AddTilemap(grid.transform, "Underlay", -95);
            _objects = AddTilemap(grid.transform, "Objects", -90);
            _circles = AddTilemap(grid.transform, "Circles", -89);

            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
            StreamChunks(new Vector2(client.Position.X, client.Position.Y));
        }

        // The tilemaps hold only the chunks round the player (2026-11-12: the game's map is 1024 tiles across, a
        // million tiles a layer, too many for a browser to hold at once): those within ChunkReach chunks are laid, and
        // those that fall more than a chunk further away are cleared. A chunk is laid from the map as it is then, so a
        // tile that changed while its chunk was away is drawn right when it comes back.
        const int ChunkSize = 32, ChunkReach = 2;
        readonly HashSet<(int X, int Y)> _chunks = new HashSet<(int X, int Y)>();
        readonly List<(int X, int Y)> _chunksGone = new List<(int X, int Y)>();

        bool Shown(int x, int y) => _chunks.Contains((x / ChunkSize, y / ChunkSize));

        void StreamChunks(Vector2 at)
        {
            var map = _client.Map;
            int cx = Mathf.FloorToInt(at.x) / ChunkSize, cy = Mathf.FloorToInt(at.y) / ChunkSize;
            // Up to the dungeons' pocket's top (TileMap.Rows, 묶음 5a), so a dungeon is drawn like the world.
            int across = (map.Width + ChunkSize - 1) / ChunkSize, up = (map.Rows + ChunkSize - 1) / ChunkSize;
            for (int y = cy - ChunkReach; y <= cy + ChunkReach; y++)
                for (int x = cx - ChunkReach; x <= cx + ChunkReach; x++)
                    if (x >= 0 && y >= 0 && x < across && y < up && _chunks.Add((x, y))) LayChunk(x, y, true);
            _chunksGone.Clear();
            foreach (var chunk in _chunks)
                if (Mathf.Abs(chunk.X - cx) > ChunkReach + 1 || Mathf.Abs(chunk.Y - cy) > ChunkReach + 1) _chunksGone.Add(chunk);
            foreach (var chunk in _chunksGone)
            {
                _chunks.Remove(chunk);
                LayChunk(chunk.X, chunk.Y, false);
            }
        }

        // Lays a chunk's tiles on all four tilemaps, or clears them.
        void LayChunk(int chunkX, int chunkY, bool lay)
        {
            var map = _client.Map;
            int x0 = chunkX * ChunkSize, y0 = chunkY * ChunkSize;
            int w = Mathf.Min(ChunkSize, map.Width - x0), h = Mathf.Min(ChunkSize, map.Rows - y0);
            var ground = new TileBase[w * h];
            var corners = new TileBase[w * h];
            var underlay = new TileBase[w * h];
            var objects = new TileBase[w * h];
            var circles = new TileBase[w * h];
            if (lay)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        ground[i] = GroundAt(x0 + x, y0 + y);
                        corners[i] = CornersAt(x0 + x, y0 + y);
                        underlay[i] = UnderlayAt(x0 + x, y0 + y);
                        objects[i] = ObjectTileAt(map, x0 + x, y0 + y, _client.Places);
                        circles[i] = map[x0 + x, y0 + y] == TileType.Waypoint ? Sprites.Waypoint : null;
                    }
                }
            }
            var bounds = new BoundsInt(x0, y0, 0, w, h, 1);
            _ground.SetTilesBlock(bounds, ground);
            _corners.SetTilesBlock(bounds, corners);
            _underlay.SetTilesBlock(bounds, underlay);
            _objects.SetTilesBlock(bounds, objects);
            _circles.SetTilesBlock(bounds, circles);
            StandsLaid(chunkX, chunkY, lay);
        }

        TileBase UnderlayAt(int x, int y) => PropArt.Underlay(_client.Map, _client.Places, x, y) is TileType floor ? Sprites.Object(floor) : null;

        // The flat tile of a placed thing, or none for one that stands on the floor (PropArt.Stands, the standing layer).
        static TileBase ObjectTile(TileType type) => PropArt.Stands(type) ? null : Sprites.Object(type);

        // The tile at x, y, a road or a rail matched to its neighbours (TileArt.RoadVariant, RailArt.Mask).
        // places: a town of version 11 draws its streets, paving and piers in its biome's look (TownLooks.LookAt, 묶음 T5).
        static TileBase ObjectTileAt(TileMap map, int x, int y, IReadOnlyList<PlaceSite> places) =>
            // A pool is its ground tile, coloured by its biome with its banks (TileArt.Water); the flat water tile of the
            // objects' atlas is only the harbour boats' underlay, and laid here it hid the banks (묶음 B3a).
            map[x, y] == TileType.Water ? null
            : map[x, y] == TileType.Road ? Sprites.TownRoad(TileArt.RoadVariant(map, x, y), TownLooks.LookAt(places, x, y))
            // The mines' rails, straight, turning or branching with their neighbours (RailArt).
            : map[x, y] == TileType.Rail ? Sprites.Rail(RailArt.Mask(map, x, y))
            // Ice and quicksand, their edges matched to their neighbours (RoomTileArt.Patch).
            : RoomTileArt.IsPatch(map[x, y]) ? Sprites.Patch(map[x, y], RoomTileArt.PatchMask(map, x, y), RoomTileArt.Laying(x, y))
            // Floors, carpets, soil and planks end in an edge where they stop; the rooms' blocks follow the rock (FlatArt).
            : FlatArt.LaidIndex(map[x, y]) >= 0 ? Sprites.TownLaid(map[x, y], FlatArt.Mask(map, x, y), TownLooks.LookAt(places, x, y))
            : FlatArt.BlockIndex(map[x, y]) >= 0 ? Sprites.Block(map[x, y], FlatArt.BlockMask(map, x, y))
            // A door stands: a fence's gate (Joins.Gate, 묶음 B0) or a framed door (PropArt.Door, 2026-11-25).
            : TileMap.IsDoor(map[x, y]) ? null
            // Under a belt only a faint bed (the belt itself is its machine's part, BeltArt); a splitter's and a filter's
            // housing with its shadow.
            : World.IsBelt(map[x, y]) ? Sprites.BeltBed
            : map[x, y] == TileType.Splitter || map[x, y] == TileType.Filter ? Sprites.Housing(map[x, y])
            // A waypoint is paved as the street or plaza round it; its magic circle is the circles layer's (WaypointArt).
            : map[x, y] == TileType.Waypoint ? WaypointUnder(map, x, y, places)
            : ObjectTile(map[x, y]);

        static TileBase WaypointUnder(TileMap map, int x, int y, IReadOnlyList<PlaceSite> places) => WaypointArt.Under(map, x, y) switch
        {
            TileType.Road => Sprites.TownRoad(TileArt.RoadVariant(map, x, y), TownLooks.LookAt(places, x, y)),
            TileType floor => Sprites.TownLaid(floor, 15, TownLooks.LookAt(places, x, y)),
            null => null,
        };

        static Tilemap AddTilemap(Transform grid, string name, int order)
        {
            var tilesObject = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            tilesObject.transform.SetParent(grid, false);
            tilesObject.GetComponent<TilemapRenderer>().sortingOrder = order;
            return tilesObject.GetComponent<Tilemap>();
        }

        TileBase GroundAt(int x, int y) => Sprites.Ground(GroundIndex(x, y));

        int GroundIndex(int x, int y)
        {
            var arena = ArenaAt(_client, x, y);
            // Inside a town of version 11 the ground is its own biome's (TownLooks.BiomeAt, 묶음 T5), so the town is of one look.
            return TileArt.GroundAt(_client.Map, x, y, arena.HasValue, TownLooks.BiomeAt(_client.Places, _client.Biomes, x, y), arena ?? ArenaKind.Plain);
        }

        // How many tiles round the given cell have a rounded-corner layer on them, read back from the tilemap (Playtest).
        internal int CornersNear(int cx, int cy, int reach)
        {
            if (_corners == null) return -1;
            int count = 0;
            for (int y = cy - reach; y <= cy + reach; y++)
                for (int x = cx - reach; x <= cx + reach; x++)
                    if (_corners.GetTile(new Vector3Int(x, y, 0)) != null) count++;
            return count;
        }

        // The rounded corners over the tile at x, y (TileArt.Rounds), each from the ground tile beside it.
        readonly int[] _cornerSources = new int[4];

        TileBase CornersAt(int x, int y)
        {
            var map = _client.Map;
            for (int c = 0; c < TileArt.CornerWays.Length; c++)
            {
                var (sx, sy) = TileArt.CornerWays[c];
                _cornerSources[c] = map.InBounds(x + sx, y) && TileArt.Rounds(map, x, y, sx, sy) ? GroundIndex(x + sx, y) : -1;
            }
            return Sprites.Corners(_cornerSources);
        }

        // The kind of the arena the tile is in (arenas.csv), or null outside them all.
        public static ArenaKind? ArenaAt(WorldClient client, int x, int y)
        {
            var center = TileMap.Center(x, y);
            for (int i = 0; i < client.Arenas.Count; i++)
            {
                // A dressed arena reaches a tile past the round room (an eight-sided or squared one's corners).
                bool dressed = i < client.ArenaKinds.Count && client.ArenaKinds[i] != ArenaKind.Plain;
                if (client.ShapeOf(i).Holds(center, dressed ? 1 : 0)) return dressed ? client.ArenaKinds[i] : ArenaKind.Plain;
            }
            // The clock's hall and the void's isles lie in a lair: their own stone, and none of the moss or grass of the
            // ground above it.
            var lair = client.Map.InPocket(center) ? client.DungeonAt(center) : null;
            if (lair?.Arena?.Form == ArenaForm.Dial && lair.Arena.Holds(center, 1)) return ArenaKind.Clock;
            if (lair?.Arena?.Form == ArenaForm.Isles && lair.Arena.Holds(center, 1)) return ArenaKind.Isles;
            if (lair?.Arena?.Form == ArenaForm.Dream && lair.Arena.Holds(center, 1)) return ArenaKind.Dream;
            // So does the clearing behind the hero's hut, all of it: earth and wet grass, whatever ground is above.
            if (lair?.Gate.Lair?.Id == KyleId) return ArenaKind.Clearing;
            // And the marshal's wood, rotten through.
            if (lair?.Gate.Lair?.Id == MarshalId) return ArenaKind.Rot;
            if (lair?.Gate.Lair?.Id == ApostleId) return ArenaKind.Sanctum;
            if (lair?.Gate.Lair?.Id == DragonId) return ArenaKind.Crater;
            if (lair?.Gate.Lair?.Id == LakebedOf) return ArenaKind.Lakebed;
            return null;
        }

        // Whether the tile is in any boss's arena.
        public static bool InArena(WorldClient client, int x, int y) => ArenaAt(client, x, y).HasValue;

        static readonly (int X, int Y)[] Neighbourhood = { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) };

        // Whether the tile shows cracks (a monster or a pickaxe struck it and it still stands).
        public bool Cracked(int x, int y) => _client.Map != null && _client.Map.InBounds(x, y) && _cracks.ContainsKey(y * _client.Map.Width + x);

        // The cracked tile in front of the player, which the bag offers to mend (World.Repair), or none.
        public TileType? CrackAhead()
        {
            if (_client.Map == null) return null;
            var (x, y) = World.TileAhead(_client.Position, _client.Facing);
            return Cracked(x, y) && _client.Map.BlocksMonsters(x, y) ? _client.Map[x, y] : null;
        }

        // Cracks the rock at a tile as far as it is dug (percent): longer and more of them with each quarter.
        void Crack(int x, int y, int percent)
        {
            if (!_client.Map.InBounds(x, y)) return;
            int key = y * _client.Map.Width + x;
            if (!_cracks.TryGetValue(key, out var renderer))
            {
                renderer = Renderer(_root.transform, "Crack", null, Color.white);
                renderer.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0);
                // Over the rock and what is built on it, under everything standing in front. On something that stands
                // (an iron wall, 묶음 B0) just over it, so its cracks still show.
                renderer.sortingOrder = PropArt.Stands(_client.Map[x, y]) ? FootOrder(y, StandArt.PropTie) + 1 : -85;
                _cracks[key] = renderer;
            }
            int stage = Mathf.Clamp(1 + percent * TileArt.CrackStages / 100, 1, TileArt.CrackStages);
            renderer.sprite = CrackSprites[stage - 1];
        }

        static Sprite[] _crackSprites;

        static Sprite[] CrackSprites => _crackSprites ??= Enumerable.Range(1, TileArt.CrackStages)
            .Select(stage => Sprites.Centered("crack/" + stage, () => TileArt.Cracks(stage)))
            .ToArray();

        // Redraws tiles that were dug or built on, and their neighbours, whose edges and shadows depend on them. A
        // changed tile loses its cracks.
        public void UpdateTiles(IEnumerable<TileChange> changes)
        {
            var map = _client.Map;
            foreach (var change in changes)
            {
                int key = change.Y * map.Width + change.X;
                if (_cracks.TryGetValue(key, out var crack))
                {
                    Object.Destroy(crack.gameObject);
                    _cracks.Remove(key);
                }
                if (Shown(change.X, change.Y)) _objects.SetTile(new Vector3Int(change.X, change.Y, 0), ObjectTileAt(map, change.X, change.Y, _client.Places));
                // What stands near it is listed again: a fence beside it may join on, a door become a gate, decor go.
                StandsChanged(change.X, change.Y);
                // The corners round by the neighbours and take the ground beside, which itself depends on its neighbours.
                for (int dy = -2; dy <= 2; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        if (map.InBounds(change.X + dx, change.Y + dy) && Shown(change.X + dx, change.Y + dy))
                            _corners.SetTile(new Vector3Int(change.X + dx, change.Y + dy, 0), CornersAt(change.X + dx, change.Y + dy));
                    }
                }
                foreach (var (dx, dy) in Neighbourhood)
                {
                    int x = change.X + dx;
                    int y = change.Y + dy;
                    if (!map.InBounds(x, y) || !Shown(x, y)) continue;
                    _ground.SetTile(new Vector3Int(x, y, 0), GroundAt(x, y));
                    _underlay.SetTile(new Vector3Int(x, y, 0), UnderlayAt(x, y));
                    // A road beside it may gain or lose a kerb, and a door become a fence's gate or stop being one.
                    // So may a rail, a laid floor, a carpet, a soil bed, a plank or a room's block (FlatArt).
                    if (map[x, y] == TileType.Road || TileMap.IsDoor(map[x, y]) || map[x, y] == TileType.Rail
                        || FlatArt.LaidIndex(map[x, y]) >= 0 || FlatArt.BlockIndex(map[x, y]) >= 0)
                        _objects.SetTile(new Vector3Int(x, y, 0), ObjectTileAt(map, x, y, _client.Places));
                }
            }
        }

        // The project uses URP's 2D renderer, which draws sprites by 2D lights; one global light shows everything.
        // The dark of the caves is not done with 2D lights but with the overlay below, which works the same in a
        // browser, lets walls block light, and leaves telegraphs bright.
        void AddLight()
        {
            var lightObject = new GameObject("Global Light");
            lightObject.SetActive(false);
            lightObject.transform.SetParent(_root.transform, false);
            var light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1;
            lightObject.SetActive(true);
        }

        void BuildDark(int size)
        {
            if (_darkTexture != null) Object.Destroy(_darkTexture);
            if (_dark != null) Object.Destroy(_dark.gameObject);
            _lightMap = new LightMap(size);
            _darkTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                // Smooth between tile centres, so light falls off softly instead of in squares.
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            _darkPixels = new Color32[size * size];
            // One texel a world unit, so texel centres sit on tile centres when the corner is on a tile corner.
            var sprite = Sprite.Create(_darkTexture, new Rect(0, 0, size, size), Vector2.zero, 1, 0, SpriteMeshType.FullRect);
            _dark = Renderer(_root.transform, "Dark", sprite, Color.white);
            _dark.sortingOrder = DarkOrder;
        }

        // Every player carries a light, burning tiles (tiles.csv light) and glowing shots light their surroundings,
        // and the boss arena glows. Off in the menu, everything is lit.
        // Daylight through the cave's cracks (World.SkyWells) and the skylights players lay: warm by morning, white by
        // day, orange at evening, a little blue moonlight at night; dimmer under rain and fog.
        List<(int X, int Y)> _skyWells;

        void AddSkyLights(int left, int bottom, int size)
        {
            _skyWells ??= World.SkyWells(_client.Map, _client.Spawn, _client.Seed);
            long clock = _client.Clock;
            var (color, radius, intensity) = Calendar.Phase(clock) switch
            {
                DayPhase.Morning => (Rgba.Hex("#FFE6B0"), 4.5f, 0.9f),
                DayPhase.Day => (Rgba.Hex("#FFF8E8"), 5f, 1f),
                DayPhase.Evening => (Rgba.Hex("#FF9A5A"), 4f, 0.75f),
                _ => (Rgba.Hex("#8AA8FF"), 2.5f, 0.45f),
            };
            var weather = World.WeatherOf(Calendar.Day(clock));
            if (weather is Weather.Rain or Weather.Storm)
            {
                radius *= 0.8f;
                intensity *= 0.7f;
            }
            else if (weather == Weather.Fog)
            {
                radius *= 0.85f;
                intensity *= 0.8f;
            }
            const int margin = 6;
            bool Near(int x, int y) => x >= left - margin && x < left + size + margin && y >= bottom - margin && y < bottom + size + margin;
            foreach (var (x, y) in _skyWells)
            {
                if (Near(x, y)) _lights.Add(new LightSource(TileMap.Center(x, y), radius, intensity, color, tints: true));
            }
            var map = _client.Map;
            for (int y = Mathf.Max(0, bottom - margin); y < Mathf.Min(map.Height, bottom + size + margin); y++)
            {
                for (int x = Mathf.Max(0, left - margin); x < Mathf.Min(map.Width, left + size + margin); x++)
                {
                    if (map[x, y] == TileType.Skylight) _lights.Add(new LightSource(TileMap.Center(x, y), radius * 0.8f, intensity, color, tints: true));
                }
            }
        }

        // In the evening and at night (2026-11-11), the windows of the places' houses glow warm out onto the plaza,
        // and the lamps along the roads and in the places throw their light further.
        void AddNightLights(int left, int bottom, int size)
        {
            var phase = Calendar.Phase(_client.Clock);
            if (phase != DayPhase.Evening && phase != DayPhase.Night || _client.Places.Count == 0) return;
            float strength = phase == DayPhase.Night ? 1 : 0.6f;
            // (On the shrine samurai's paper a lamp gives no colour.)
            var warm = SceneNow is SamuraiInk ? new Rgba(196, 192, 186) : Rgba.Hex("#FFC870");
            var map = _client.Map;
            const int margin = 6;
            for (int y = Mathf.Max(0, bottom - margin); y < Mathf.Min(map.Height, bottom + size + margin); y++)
            {
                for (int x = Mathf.Max(0, left - margin); x < Mathf.Min(map.Width, left + size + margin); x++)
                {
                    var type = map[x, y];
                    if (PropArt.LitAtNight(type))
                    {
                        var (w, _) = Structures.Footprint(type);
                        _lights.Add(new LightSource(new Vec2(x + w / 2f, y + 0.6f), 3.2f, 0.7f * strength, warm, tints: true));
                    }
                    else if (type == TileType.LampPost || type == TileType.Lantern || type == TileType.Brazier || type == TileType.Campfire)
                        _lights.Add(new LightSource(TileMap.Center(x, y), 4.5f, 0.45f * strength, warm, tints: true));
                    // A waypoint's magic circle glows faintly blue (WaypointArt).
                    else if (type == TileType.Waypoint)
                        _lights.Add(new LightSource(TileMap.Center(x, y), 3.5f, 0.4f * strength, WaypointLight, tints: true));
                }
            }
            // Those the side quests left.
            foreach (var kept in _kept)
                if (kept.Type == TileType.LampPost || kept.Type == TileType.Lantern || kept.Type == TileType.Brazier || kept.Type == TileType.Campfire)
                    _lights.Add(new LightSource(TileMap.Center(kept.X, kept.Y), 4.5f, 0.45f * strength, warm, tints: true));
        }

        void UpdateDark(Vec2 self)
        {
            _dark.enabled = Settings.Darkness;
            if (!_dark.enabled) return;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            float halfHeight = _camera.orthographicSize;
            int needed = Mathf.CeilToInt(Mathf.Max(halfHeight, halfHeight * _camera.aspect) * 2) + 8;
            if (needed > _lightMap.Size) BuildDark(needed);
            int size = _lightMap.Size;
            int left = Mathf.FloorToInt(_cameraTarget.x) - size / 2;
            int bottom = Mathf.FloorToInt(_cameraTarget.y) - size / 2;
            _lights.Clear();
            _lights.Add(WorldLights.Carried(self));
            foreach (var body in _others.Values)
                if (body.Kind == BodyKind.Player) _lights.Add(WorldLights.Carried(new Vec2(body.Shown.x, body.Shown.y)));
            int carried = _lights.Count;
            foreach (var body in _others.Values)
                if (body.Kind == BodyKind.Minion) _lights.Add(new LightSource(new Vec2(body.Position.x, body.Position.y), MinionLight, 0.7f * InkOf(body.By), body.Color, tints: true));
            // The dungeons' gate rooms burn their dungeon's colour (B1c), worked out again when the gates are found.
            if (_gateColorsFor != _client.Gates || _gateColorsEnding != _client.Ending)
            {
                _gateColorsFor = _client.Gates;
                _gateColorsEnding = _client.Ending;
                _gateColors = WorldLights.GateColors(_client.GatesShown.ToList(), _client.DungeonSheet);
            }
            _worldLights.AddTiles(_lights, _client.Map, left, bottom, size, Time.time, _biomeAt ??= (x, y) => _client.Biomes[x, y], _gateColors);
            AddSkyLights(left, bottom, size);
            AddNightLights(left, bottom, size);
            AddPoiLights(left, bottom, size);
            AddFxLights();
            AddBlastLights();
            _lights.AddRange(_demonLights);
            foreach (var pair in _projectiles)
            {
                var shot = pair.Value;
                if (shot.sprite == ArrowSprite || _shotLooks.TryGetValue(pair.Key, out var kindShot) && kindShot.Look is ShotLook.Bolt or ShotLook.Boomerang or ShotLook.Shield) continue;
                var at = shot.transform.localPosition;
                _lights.Add(new LightSource(new Vec2(at.x, at.y), ShotLight, 0.8f * (_shotInk.TryGetValue(pair.Key, out var inked) ? InkOf(inked.By) : 1), ShotLightColor(pair.Key, shot), tints: true));
            }
            // The abyss swallows light (B4b, LavaVoidLight).
            AbyssLightsDimmed = LavaVoidLight.Dim(_lights, _biomeAt, carried);
            _lightMap.Compute(_client.Map, left, bottom, _lights, _arenaGlow, _biomeTint);
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    var o = _lightMap.Overlay(i, j);
                    _darkPixels[j * size + i] = new Color32(o.R, o.G, o.B, o.A);
                }
            }
            _darkTexture.SetPixels32(_darkPixels);
            _darkTexture.Apply(false);
            _dark.transform.localPosition = new Vector3(left, bottom, 0);
            DevInfo.DarkTime((float)timer.Elapsed.TotalMilliseconds);
        }

        GUIStyle _bigLabelStyle;

        // A label at a size times the usual (a crit's number).
        void BigLabel(Vector3 world, string text, Color color, float size)
        {
            Vector3 screen = _camera.WorldToScreenPoint(world);
            if (screen.z < 0) return;
            Vector2 point = Ui.FromScreen(screen);
            _bigLabelStyle ??= new GUIStyle(_labelStyle);
            Ui.Text(_bigLabelStyle, Mathf.RoundToInt(15 * size), bold: true);
            Shadowed(new Rect(point.x - 100, point.y - 18, 200, 36), text, color, _bigLabelStyle);
        }

        void Label(Vector3 world, string text, Color color)
        {
            Vector3 screen = _camera.WorldToScreenPoint(world);
            if (screen.z < 0) return;
            Vector2 point = Ui.FromScreen(screen);
            Shadowed(new Rect(point.x - 80, point.y - 12, 160, 24), text, color, _labelStyle);
        }

        static readonly Color StoryLabel = new Color(1f, 0.85f, 0.35f);
        static readonly Color WaypointGlow = new Color(0.55f, 0.8f, 1f);
        static readonly Rgba WaypointLight = Rgba.Hex("#8AC8FF");

        static readonly Color GaugeBack = new Color(0.08f, 0.1f, 0.14f, 0.85f);
        static readonly Color GaugeZone = new Color(0.35f, 0.85f, 0.45f, 0.9f);

        // While a fish bites: a bar over the player with the catch zone in its middle and a marker sliding to and fro
        // (World.GaugeAt). Pressing the fishing button with the marker in the zone lands the fish.
        void DrawReelGauge()
        {
            if (_client.Fishing != World.FishingBite) return;
            Vector3 screen = _camera.WorldToScreenPoint(_self.Position + new Vector3(0, _self.Top + 1.1f, 0));
            if (screen.z < 0) return;
            Vector2 point = Ui.FromScreen(screen);
            const float width = 140, height = 14;
            var bar = new Rect(point.x - width / 2, point.y - height / 2, width, height);
            int difficulty = _client.FishingDifficulty;
            float half = World.CatchHalfWidth(difficulty, _client.LifeSheet.BonusOf(_client.LifeLevel, LifeEffect.Fishing));
            float marker = World.GaugeAt(_client.BiteTicksSeen, difficulty);
            var previous = GUI.color;
            GUI.color = GaugeBack;
            GUI.DrawTexture(new Rect(bar.x - 2, bar.y - 2, bar.width + 4, bar.height + 4), Texture2D.whiteTexture);
            GUI.color = GaugeZone;
            GUI.DrawTexture(new Rect(bar.x + bar.width * (0.5f - half), bar.y, bar.width * half * 2, bar.height), Texture2D.whiteTexture);
            GUI.color = World.InCatchZone(marker, difficulty, _client.LifeSheet.BonusOf(_client.LifeLevel, LifeEffect.Fishing)) ? Color.white : new Color(1, 0.6f, 0.5f);
            GUI.DrawTexture(new Rect(bar.x + bar.width * marker - 2, bar.y - 4, 4, bar.height + 8), Texture2D.whiteTexture);
            GUI.color = previous;
            Shadowed(new Rect(point.x - 120, bar.yMax + 4, 240, 20), "초록 칸에서 낚아채기!", Color.white, _labelStyle);
        }

        static void Shadowed(Rect rect, string text, Color color, GUIStyle style)
        {
            var previous = GUI.color;
            GUI.color = new Color(0, 0, 0, color.a * 0.8f);
            GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), text, style);
            GUI.color = color;
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }
    }
}
