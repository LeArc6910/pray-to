using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // How plainly a boss's attacks are announced (2026-11-12, AttackWarning, Docs/Bosses.md 광맥 포식자 그룸): an
    // attack the sheet marks none lays nothing on the ground and gives no glow, only the boss's own wind-up shows it;
    // the strongest (strong) show their area and a warning sign over the boss. And the vein eater's own wind-ups and
    // blows: a pose for each kind of attack (VeinEaterArt), dust, a mound running underground, rocks falling from the
    // roof, and a burst of its own where each blow lands.
    sealed partial class WorldView
    {
        static readonly Color DirtColor = new Color(0.5f, 0.37f, 0.26f);
        static readonly Color RockColor = new Color(0.6f, 0.55f, 0.5f);
        static readonly Color OreColor = new Color(1f, 0.62f, 0.25f);
        static readonly Color RageColor = new Color(1f, 0.3f, 0.2f);
        static readonly Color SlashColor = new Color(1f, 0.92f, 0.8f);

        static Sprite WarningSprite => Sprites.Centered("fx/warning", EffectArt.WarningSign);
        static Sprite RockSprite => Sprites.Centered("shot/rock", () => EffectArt.Rock(7));
        static Sprite BoulderSprite => Sprites.Centered("fx/boulder", () => EffectArt.Rock(13));
        static Sprite MoundSprite => Sprites.Standing("fx/mound", () =>
        {
            var image = new PixelImage(20, 7);
            for (int x = 0; x < 20; x++)
            {
                int h = (int)Mathf.Round(6 * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((x - 9.5f) / 10f, 2))));
                for (int y = 0; y < h; y++) image[x, 6 - y] = y == h - 1 ? new Rgba(150, 116, 84) : (x + y) % 3 == 0 ? new Rgba(82, 62, 48) : new Rgba(110, 82, 60);
            }
            return image.Outlined(new Rgba(24, 16, 12));
        });

        // The boss in view, for which attack laid a hazard (its cause) and whose shots are rocks.
        BossDefinition _bossInView;

        // For the playtests: marks drawn on the ground (an unmarked attack's are kept but clear), and whether a
        // warning sign shows over a boss.
        public int MarksShown => _marks.Values.Count(m => m.State.Warning != AttackWarning.Hidden && !IsPool(m.State) && !m.State.FromMonster);
        public bool WarningShown => _others.Values.Any(b => b.Sign != null && b.Sign.enabled);
        // Whether the boss in the fight glows its tell's colour while it winds up (2026-12-03, Docs/Bosses.md 경고 표시:
        // every boss attack, plain blows too, glows and marks its reach).
        public bool BossTellShown => Winding(ActiveBoss) || Winding(ActiveTwin);
        static bool Winding(EntityView? boss) => boss is EntityView view && view.BossState == BossState.Telegraph && !Unmarked(view);

        // How far the last frame got (1 entities, 2 past them, 3 past the marks, 4 past the events), and how each boss
        // body is drawn: where, its sprite and its colour, for the playtests to see why a boss would not show.
        int _rendered;
        public string RenderTrace => _rendered + " " + string.Join(" ", _others.Values.Where(b => b.Kind == BodyKind.Boss).Select(b =>
            $"{b.Id}@{b.Root.localPosition.x:0.0},{b.Root.localPosition.y:0.0}:{(b.Shape.sprite == null ? "nosprite" : b.Shape.sprite.name + "/" + b.Shape.sprite.rect.width + "x" + b.Shape.sprite.rect.height)}:a{b.Shape.color.a:0.00}:o{b.Shape.sortingOrder}:{(b.Shape.enabled ? "on" : "off")}:f{b.Frame}"));

        // A pair (EB1) is one fight: the second's attacks are counted on after the first's.
        BossAttack AttackOf(HazardState hazard) => _bossInView?.AttackOf(hazard.Cause).Attack;

        // A boss's attack and when it started on it (or changed state), for the poses and the warning sign.
        void TrackBoss(Body body, EntityView view)
        {
            _bossInView = view.Boss.IsSecond ? view.Boss.Twin : view.Boss;
            _bossPhaseInView = view.Phase;
            if (body.BossState != view.BossState || body.BossAttack != view.BossAttack)
            {
                // A charge that runs again winds up straight out of the last run (World.StartTelegraph, again).
                // So does a blow that comes again at once (boost repeat): a moment's rest, the same attack, its next wind-up.
                if (view.BossState == BossState.Telegraph)
                    body.BossAgain = body.BossState == BossState.Charge
                        || body.BossState == BossState.Recover && body.BossAttack != null && view.BossAttack != null
                           && body.BossAttack.Base == view.BossAttack.Base && view.BossAttack.Repeat > 0 && Time.time - body.BossSince < World.RepeatGap + 0.2f;
                if (view.BossState == BossState.Stun && body.BossState != BossState.Stun) body.StunnedAt = Time.time;
                if (body.BossState == BossState.Stun && view.BossState != BossState.Stun) body.StunnedTill = Time.time;
                if (view.BossState == BossState.Groggy && body.BossState != BossState.Groggy)
                {
                    // Stunned out of its finisher, that counts toward it (World.StartGroggy).
                    body.TiredLay = Time.time - body.StunnedTill < 0.3f;
                    body.TiredFor = TiredSeconds(body) - (body.TiredLay ? Time.time - body.StunnedAt - World.FollowThrough : 0);
                }
                body.BossSince = Time.time;
                // A new wind-up: its counter not struck yet (WorldView.Cues.cs).
                if (view.BossState == BossState.Telegraph) body.Countered = false;
            }
            body.BossState = view.BossState;
            body.BossAttack = view.BossAttack;
            if (view.BossAttack != null) body.BossTook = view.BossAttack;
            body.BossPhase = view.Phase;
            // How it comes in (arenas.csv, WorldView.Entrance.cs): its own motion or the common one, the whole of it
            // or the short way, and for how long.
            var arena = ArenaOf(view.Boss);
            body.OwnEntrance = arena != null && arena.Entrance != BossEntrance.Common;
            body.EntersAgain = view.EntersAgain;
            body.EnterSeconds = arena == null ? 1 : Mathf.Max(0.1f, view.EntersAgain ? arena.Again : arena.Seconds);
        }

        static float TiredSeconds(Body body) => body.BossTook != null && body.BossTook.Groggy > 0 ? body.BossTook.Groggy : World.GroggySeconds;

        // How far into being worn out by its finisher it is, for its pose (Art/BossTired.cs).
        static BossTired.At TiredOf(Body body) => new BossTired.At(Time.time - body.BossSince, body.TiredFor, body.TiredLay);

        // Stunned out of its finisher for less than it is worn out by it: it stays down till that is over too.
        static bool StaysDown(Body body, float stunned) =>
            body.BossState == BossState.Stun && body.BossTook != null && body.BossTook.Warning == AttackWarning.Strong && stunned < TiredSeconds(body) + World.FollowThrough;

        // The second of a pair shares the first's arena and entrance.
        static ArenaDefinition ArenaOf(BossDefinition boss) => boss.Arena ?? (boss.IsSecond ? boss.Twin.Arena : null);

        // An attack the boss alone announces gives no glow: only its wind-up.
        static bool Unmarked(EntityView view) => view.BossAttack != null && view.BossAttack.Warning == AttackWarning.Hidden;

        // After a boss is placed this frame: the warning sign and, for the vein eater, its dust and mounds.
        void BossExtras(Body body, EntityView view)
        {
            bool strong = (view.BossState == BossState.Announce || view.BossState == BossState.Telegraph) && view.BossAttack != null && view.BossAttack.Warning == AttackWarning.Strong;
            ShowWarningSign(body, strong);
            ShowBadge(body, view);
            RunLater();
            EntranceExtras(body, view);
            TiredExtras(body, view);
            if (body.Id == "vein_eater") VeinEaterExtras(body, view);
            else if (body.Mound != null) body.Mound.enabled = false;
            if (body.Id == "shrine_samurai") SamuraiExtras(body, view);
            if (body.Id == "black_knight") KnightExtras(body, view);
            if (body.Id == "silk_mother") SpiderExtras(body, view);
            if (body.Id == "cave_warden") WardenExtras(body, view);
            if (body.Id == "antlion") AntlionExtras(body, view);
            if (body.Id == "tide_serpent") SerpentExtras(body, view);
            if (body.Id == "lava_titan") LavaTitanExtras(body, view);
            if (body.Id == "void_lord") VoidLordExtras(body, view);
            if (body.Id == "crown_wraith") CrownWraithExtras(body, view);
            if (body.Id == "crystal_queen") CrystalQueenExtras(body, view);
            if (IsGateTwin(body.Id)) GateTwinsExtras(body, view);
                if (body.Id == ColossusId) ColossusExtras(body, view);
            if (body.Id == KyleId) KyleExtras(body, view);
            if (body.Id == WhaleId) VoidDevourerExtras(body, view);
            if (body.Id == MarshalId) MarshalExtras(body, view);
            if (body.Id == ApostleId) ApostleExtras(body, view);
            if (body.Id == DragonId) DragonExtras(body, view);
            if (body.Id == HydraId) HydraExtras(body, view);
            if (body.Id == DemonKingId) DemonExtras(body, view);
            if (body.Id == "mad_general") GeneralExtras(body, view);
        }

        void ShowWarningSign(Body body, bool on)
        {
            if (!on)
            {
                if (body.Sign != null) body.Sign.enabled = false;
                return;
            }
            if (body.Sign == null)
            {
                body.Sign = Renderer(body.Root, "Warning", WarningSprite, Color.white);
                body.Sign.sortingOrder = 21000;
                HearWarning(body.Position);
            }
            else if (!body.Sign.enabled) HearWarning(body.Position);
            body.Sign.enabled = true;
            float beat = Mathf.Abs(Mathf.Sin(Time.time * 9));
            body.Sign.transform.localPosition = new Vector3(0, body.Top + 0.5f + Mathf.Sin(Time.time * 10) * 0.06f, 0);
            body.Sign.transform.localScale = Vector3.one * (1 + 0.15f * beat);
            body.Sign.color = new Color(1, 1, 1, 0.6f + 0.4f * beat);
        }

        // ---- The vein eater ----

        // Dust, a mound running underground, steam; and rocks falling where the cave-in will land are drawn with the
        // marks (FallingRock).
        void VeinEaterExtras(Body body, EntityView view)
        {
            _veinBody = body;
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            var feet = body.Position;
            var ahead = new Vector3(view.Facing.X, view.Facing.Y, 0);
            bool mounded = false;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.07f;

            if (view.BossState == BossState.Telegraph && attack != null)
            {
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                switch (attack.Shape)
                {
                    case AttackShape.Charge:
                        // Pawing the ground: dust kicked out behind; in a frenzy, steam off its back.
                        if (puff) Bits(feet - ahead * 0.9f, -ahead, DirtColor, 3);
                        if (puff && attack.Count > 1) Bits(feet + new Vector3(0, 1.8f, 0), Vector3.up, RageColor, 2);
                        break;
                    case AttackShape.Burst:
                        if (puff && progress < 0.5f) Kick(feet + ahead * 0.6f, Vector3.up, DirtColor, 2);
                        break;
                    case AttackShape.Burrow:
                        // Digging in, then a mound running under the floor to where it will burst up. Gone under, it
                        // leaves no shadow.
                        if (progress >= 0.35f) body.Shadow.enabled = false;
                        if (puff && progress < 0.4f) Bits(feet, Vector3.up, DirtColor, 4);
                        if (progress >= 0.3f)
                        {
                            // Along the tunnel he is digging, bend by bend.
                            var at = TunnelHead(feet);
                            ShowMound(body, at);
                            mounded = true;
                            if (puff) Bits(at, Vector3.up, DirtColor, 3);
                        }
                        break;
                    case AttackShape.Leap:
                        if (puff && progress < 0.4f) Kick(feet, Vector3.up, DirtColor, 2);
                        break;
                    case AttackShape.Trail:
                        if (puff) Kick(feet + ahead * 1.2f, Vector3.up, RockColor, 2);
                        break;
                    case AttackShape.Spiral:
                        if (puff) Kick(feet + new Vector3(0, 1, 0), UnityEngine.Random.insideUnitCircle.normalized, OreColor, 2);
                        break;
                    case AttackShape.Summon:
                        // Head back, a roar at the roof: dust falls round the room.
                        if (puff) Kick(feet + (Vector3)(UnityEngine.Random.insideUnitCircle * 5) + new Vector3(0, 2, 0), Vector3.down, RockColor, 1);
                        _shake = Mathf.Max(_shake, 0.04f);
                        break;
                    default:
                        // Fists up for the cave-in: the roof trickles dust.
                        if (puff) Kick(feet + (Vector3)(UnityEngine.Random.insideUnitCircle * 4) + new Vector3(0, 2.5f, 0), Vector3.down, RockColor, 1);
                        break;
                }
            }
            else if (view.BossState == BossState.Charge && puff)
            {
                // Tearing along: earth thrown up behind, red in a frenzy.
                Bits(feet - ahead * 0.8f, -ahead + Vector3.up * 0.5f, attack != null && attack.Count > 1 ? RageColor : DirtColor, 4);
            }
            else if (view.BossState == BossState.Recover && attack != null && attack.Shape == AttackShape.Spiral && since < attack.Width * 0.3f + 0.2f && puff)
            {
                Bits(feet + new Vector3(0, 1, 0), UnityEngine.Random.insideUnitCircle.normalized, OreColor, 3);
            }
            if (puff && !view.IsDead && (view.BossState == BossState.Approach && body.Walked > 0.15f || attack?.Shape == AttackShape.Beats && VeinDigging()))
            {
                // Earth flung out to both sides of him, and behind.
                var side = new Vector3(-ahead.y, ahead.x, 0);
                Bits(feet + ahead * 0.5f + side * 0.6f, side + Vector3.up, DirtColor, 2);
                Bits(feet + ahead * 0.5f - side * 0.6f, Vector3.up - side, DirtColor, 2);
                Kick(feet - ahead * 0.5f, Vector3.up - ahead, RockColor, 1);
            }
            // In the last phase its ore smoulders.
            if (view.Phase >= 3 && puff && UnityEngine.Random.value < 0.35f) Kick(feet + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 2.2f, 0), Vector3.up, OreColor, 1);
            if (!mounded && body.Mound != null) body.Mound.enabled = false;
            DrawLode(body, view, under: !body.Shadow.enabled);
        }

        // Where the attack the boss is on comes down: its mark on the ground.
        bool LandingOf(BossAttack attack, out Vector3 at)
        {
            int cause = _bossInView == null ? 0 : _bossInView.CauseOf(attack);
            foreach (var mark in _marks.Values)
            {
                if (cause == 0 || mark.State.Cause != cause) continue;
                at = new Vector3(mark.State.Position.X, mark.State.Position.Y, 0);
                return true;
            }
            at = default;
            return false;
        }

        void ShowMound(Body body, Vector3 at)
        {
            if (body.Mound == null)
            {
                body.Mound = Renderer(_root.transform, "Mound", MoundSprite, Color.white);
                body.Mound.sortingOrder = 9000;
            }
            body.Mound.enabled = true;
            body.Mound.transform.localPosition = at + new Vector3(Mathf.Sin(Time.time * 40) * 0.04f, -0.2f, 0);
        }

        // A few bits of dust, earth or sparks thrown one way.
        void Kick(Vector3 at, Vector3 toward, Color color, int count)
        {
            if (!Feel.Bits) return;
            for (int i = 0; i < count; i++)
            {
                var renderer = Renderer(_root.transform, "Dust", Shapes.Square, color);
                renderer.transform.localPosition = at + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.3f);
                renderer.transform.localScale = Vector3.one * ((UnityEngine.Random.value < 0.5f ? 2f : 3f) / Sprites.PixelsPerUnit);
                renderer.sortingOrder = 19000;
                var velocity = (toward.normalized + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.6f)) * UnityEngine.Random.Range(1.5f, 3.5f);
                _bits.Add(new Bit { Renderer = renderer, Velocity = velocity, Color = color, Life = 0.5f });
            }
        }

        // A rock falling from the roof onto a strong circle of the vein eater's cave-in, landing as the mark fills.
        void FallingRock(Mark mark, HazardState hazard, float progress)
        {
            var attack = AttackOf(hazard);
            // The black knight's falling roof too (2026-11-12), and the cave warden's rocks punched loose from the roof
            // and its cave-in (2026-11-26), which only start to fall once its fists have struck the roof.
            bool warden = _bossInView?.Id == "cave_warden" && attack != null && (attack.Id == "meteor" || attack.Id == "cave_in");
            if (attack == null || attack.Shape != AttackShape.Circle || !(warden || _bossInView.Id == "vein_eater" || _bossInView.Id == "black_knight" && attack.Target == AttackTarget.Each))
            {
                if (mark.Rock != null) mark.Rock.enabled = false;
                return;
            }
            if (mark.Rock == null)
            {
                mark.Rock = Renderer(_root.transform, "Falling rock", BoulderSprite, Color.white);
                mark.Rock.sortingOrder = 20500;
            }
            // Out of sight above for the first part, then dropping faster and faster.
            float start = warden ? WardenStrikeAt(attack) + 0.05f : 0.35f;
            float fall = Mathf.Clamp01((progress - start) / (1 - start));
            mark.Rock.enabled = fall > 0;
            float height = 7 * (1 - fall * fall);
            mark.Rock.transform.localPosition = new Vector3(hazard.Position.X, hazard.Position.Y + height, 0);
            mark.Rock.transform.localScale = Vector3.one * (0.7f + 0.5f * fall) * Mathf.Max(1, hazard.Size / 1.2f);
        }

        // Where one of the vein eater's blows lands, a burst of its own; false for anyone else's (HazardLanded draws
        // those).
        bool VeinEaterLanded(HazardState hazard)
        {
            if (SamuraiLanded(hazard)) return true;
            var attack = BlowAttack(hazard, "vein_eater");
            if (attack == null) return false;
            if (BeatOf(hazard) is BossBeat beat) return VeinBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            // Low, and no white ring or whirl of stones over the floor: each breaks it in its own way (Art/BossFx.VeinEater.Rocks.cs).
            var c = RockContext(hazard);
            var way = hazard.Position - VeinFrom;
            c.Inner = (way.Length > 0.1f ? way.Angle : hazard.Direction.Angle) * Mathf.Rad2Deg;
            if (attack.Shape == AttackShape.Eat)
            {
                // The vein's foot breaks inward between two teeth; only silver bits light him.
                c.Ramp = OreRamp(VeinOreNow(1));
                AddBossFx(BossFx.VeinBitten, at, c);
                VeinEats(at + new Vector3(hazard.Direction.X, hazard.Direction.Y, 0) * hazard.Size);
                return true;
            }
            var fx = attack.Shape switch
            {
                AttackShape.Cone => BossFx.VeinRake,
                AttackShape.Circle => BossFx.VeinStone,
                AttackShape.Trail => BossFx.VeinSpike,
                AttackShape.Burrow => BossFx.VeinUp,
                AttackShape.Leap => BossFx.VeinUp,
                _ => (BossFx?)null,
            };
            if (fx is BossFx its)
            {
                BlastLanded(hazard, FxRamp.Dust, sparks: false, chunks: false, light: false, wave: false, strength: 0.55f, leaves: false);
                AddBossFx(its, at, c);
                float shake = attack.Shape == AttackShape.Burrow ? 0.4f : attack.Shape == AttackShape.Leap ? 0.45f : attack.Shape == AttackShape.Circle ? 0.2f : 0;
                if (shake > 0) _shake = Mathf.Max(_shake, shake);
                return true;
            }
            return false;
        }

        // ---- The shrine samurai (2026-11-12, Docs/Bosses.md 벚꽃 검귀 시구레): iaido. A long, plain stance with the hand on
        // the hilt (and the marks on the ground), then the draw too fast to see: the picture stops for a moment, a white
        // line is left where the blade went, and a beat later the cut opens along it in sparks and petals. ----

        static readonly Color SteelColor = new Color(0.86f, 0.92f, 1f);
        static readonly Color PetalColor = new Color(1f, 0.72f, 0.82f);

        // Seconds the picture holds still when the blade comes out, and how long the line it leaves stays.
        const float DrawStop = 0.07f;
        const float CutLine = 0.32f;
        // A beat after the line, the cut opens.
        const float CutDelay = 0.13f;

        // A way faced turned one step toward the viewer (+1, down the screen) or away (-1, up); facing straight up or down,
        // a step aside.
        static int Twist(int sector, int toward)
        {
            if (toward == 0) return sector;
            int target = toward > 0 ? 6 : 2;
            if (sector == target || sector == (target + 4) % 8) return (sector + toward + 8) % 8;
            int clockwise = (target - sector + 8) % 8;
            return clockwise < 4 ? (sector + 1) % 8 : (sector + 7) % 8;
        }

        // Faster than this (tiles a second) it is darting, not walking.
        const float DartSpeed = 6;
        // The sheathing ends this long after the cut.
        static float NotoDone => SamuraiArt.SecondsToHome;
        // How far through a draw's telegraph the blade starts easing out of the scabbard.
        const float PullFrom = 0.6f;

        // How long this wind-up lasts: a charge that runs again (the triple draw) takes less (World.AgainTelegraph).
        static float TelegraphOf(Body body, BossAttack attack) => Mathf.Max(0.1f, body.BossAgain ? attack.AgainSeconds : attack.Telegraph);

        // Cuts across (a cross, a crescent wave, the petals) come down from overhead; everything else is drawn from the
        // scabbard.
        static bool FromAbove(BossAttack attack) =>
            attack.Shape == AttackShape.Cross || attack.Shape == AttackShape.Burst || attack.Shape == AttackShape.Circle && attack.Target == AttackTarget.Each;

        static Sprite CrescentSprite => Sprites.Centered("shot/crescent", () => EffectArt.Swing(24, 2));

        // Cherry blossom (2026-11-12, the person: "make the blossom stand out, more splendid"): petals pale and deep and
        // whole flowers, in their own colours.
        static Sprite[] _petalSprites;
        static Sprite[] PetalSprites => _petalSprites ??= new[]
        {
            Sprites.Centered("fx/petal0", () => EffectArt.Petal(0)),
            Sprites.Centered("fx/petal1", () => EffectArt.Petal(1)),
            Sprites.Centered("fx/petal2", () => EffectArt.Petal(2)),
        };

        // Petals thrown from a point, along toward (every way when it is zero): slowing, blown down and aside, swaying
        // and turning over as they fall, bright until late. One in four is a whole flower.
        void Petals(Vector3 at, Vector3 toward, int count, float speed, float life, float spread = 0.3f)
        {
            if (!Feel.Bits) return;
            var sprites = PetalSprites;
            var way = toward.sqrMagnitude > 1e-4f ? toward.normalized : Vector3.zero;
            float scatter = way == Vector3.zero ? 1 : 0.5f;
            for (int i = 0; i < count; i++)
            {
                var sprite = sprites[UnityEngine.Random.value < 0.25f ? 2 : UnityEngine.Random.value < 0.5f ? 0 : 1];
                var petal = Renderer(_root.transform, "Petal", sprite, Color.white);
                petal.transform.localPosition = at + (Vector3)(UnityEngine.Random.insideUnitCircle * spread);
                petal.sortingOrder = 19450;
                var velocity = (way + (Vector3)(UnityEngine.Random.insideUnitCircle * scatter)) * speed * UnityEngine.Random.Range(0.6f, 1.2f);
                _bits.Add(new Bit
                {
                    Renderer = petal, Velocity = velocity, Color = Color.white, Life = life * UnityEngine.Random.Range(0.8f, 1.25f),
                    Drag = 2.2f, Fall = new Vector3(-0.25f, -0.7f, 0), Sway = 0.8f, Spin = UnityEngine.Random.Range(-240f, 240f),
                    Phase = UnityEngine.Random.Range(0, Mathf.PI * 2), Tumble = true, LateFade = true,
                });
            }
        }

        // The air of its shrine: petals blowing in from the top and the right of the screen, thicker each phase.
        void PetalWind(int phase)
        {
            if (!Feel.Bits || UnityEngine.Random.value > 0.2f + 0.2f * phase) return;
            float high = _camera.orthographicSize, wide = high * _camera.aspect;
            var middle = _camera.transform.position - _root.transform.position;
            // In from the side the wind comes from (World.BlossomWind: it carries her hanging cuts the same way).
            float from = _samuraiWind.X < 0 ? 1 : -1;
            var at = UnityEngine.Random.value < 0.6f
                ? new Vector3(middle.x + from * UnityEngine.Random.Range(-wide, wide + 2), middle.y + high + 0.5f, 0)
                : new Vector3(middle.x + from * (wide + 0.5f), middle.y + UnityEngine.Random.Range(-high, high), 0);
            var petal = Renderer(_root.transform, "Petal", PetalSprites[UnityEngine.Random.value < 0.2f ? 2 : UnityEngine.Random.value < 0.6f ? 0 : 1], Color.white);
            petal.transform.localPosition = at;
            petal.sortingOrder = 19300;
            float speed = UnityEngine.Random.Range(0.8f, 1.4f);
            _bits.Add(new Bit
            {
                Renderer = petal, Velocity = At3(_samuraiWind.Normalized) * (1.6f * speed), Color = new Color(1, 1, 1, _reads.Count > 0 ? 0.45f : 0.85f),
                Life = (2 * high + 1) / speed + 1, Drag = 0, Sway = 0.9f, Spin = UnityEngine.Random.Range(-180f, 180f),
                Phase = UnityEngine.Random.Range(0, Mathf.PI * 2), Tumble = true, LateFade = true,
            });
        }

        // Afterimages (2026-11-12, the person: "leave afterimages on the dash"): its silhouette left where it passed,
        // white, pink and deep pink in turn, each fading where it stands, and a petal shed behind it now and then.
        // They are spaced by distance, not by time (2026-11-13): a dash leaves an even row of them however the frames
        // fall, and the stretch it covers while the picture stops for the draw is filled in.
        const float EchoGap = 0.55f;
        // The quickest of its runs takes it ten tiles in a frame of a slow screen: farther apart then, so many at most, and
        // the way it came is still one unbroken row.
        const float EchoWidest = 1.25f;
        const int EchoesInOne = 9, MostEchoes = 22;

        // (At a place it passed this very frame, so far from where it stands now.)
        // Apart: she is only going over to her next line. Fewer of them, each to be made out as her, and longer there.
        const float EchoApart = 0.95f, EchoStays = 1.7f;

        void Echo(Body body, Vector3 off = default, bool apart = false)
        {
            if (WhiteOf(body) == null) return;
            var now = body.Shape.transform.position - _root.transform.position + off;
            if (!body.Echoing)
            {
                body.Echoing = true;
                body.EchoFrom = now;
                Ghost(body, now);
                return;
            }
            var step = now - body.EchoFrom;
            float distance = step.magnitude;
            float gap = Mathf.Clamp(distance / EchoesInOne, apart ? EchoApart : EchoGap, EchoWidest), stays = apart ? EchoSeconds * EchoStays : EchoSeconds;
            int count = Mathf.Min(MostEchoes, Mathf.FloorToInt(distance / gap));
            // Out from the tail: the nearer to it they were left, the clearer they are and the longer they stay.
            for (int k = 1; k <= count; k++)
            {
                float near = count < 4 ? 1 : k / (float)count;
                Ghost(body, body.EchoFrom + step * (k * gap / distance), count < 4 ? stays : Mathf.Lerp(0.65f, 1.35f, near) * stays, Mathf.Lerp(0.3f, 1, near));
            }
            if (count > 0) body.EchoFrom = distance > MostEchoes * gap ? now : body.EchoFrom + step * (count * gap / distance);
            if (Time.time < body.EchoAt) return;
            body.EchoAt = Time.time + 0.05f;
            Petals(body.Position + new Vector3(0, 0.4f, 0), body.LastPosition - body.Position, 1, 1.2f, 0.9f);
        }

        // The white picture of the frame a body shows, made now if its animation left it for later (Body.White).
        static Sprite WhiteOf(Body body)
        {
            if (body.White != null)
            {
                body.Glow.sprite = body.White();
                body.White = null;
            }
            return body.Glow.sprite;
        }

        const float EchoSeconds = 0.34f;

        void Ghost(Body body, Vector3 at, float life = EchoSeconds, float clear = 1)
        {
            body.Echoes++;
            var color = (body.Echoes % 3) switch
            {
                0 => new Color(1, 1, 1, 0.62f),
                1 => new Color(1f, 0.62f, 0.78f, 0.58f),
                _ => new Color(0.95f, 0.35f, 0.58f, 0.5f),
            };
            color.a *= clear;
            var ghost = Renderer(_root.transform, "Afterimage", body.Glow.sprite, color);
            ghost.transform.localPosition = at;
            ghost.flipX = body.Shape.flipX;
            ghost.sortingOrder = body.Shape.sortingOrder - 1;
            _bits.Add(new Bit { Renderer = ghost, Velocity = Vector3.zero, Color = color, Life = life });
        }

        // Things to happen a moment later: the cut opening along a line already drawn.
        readonly System.Collections.Generic.List<(float At, System.Action Do)> _later = new System.Collections.Generic.List<(float, System.Action)>();

        void Later(float seconds, System.Action action) => _later.Add((Time.time + seconds, action));

        void RunLater()
        {
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                if (Time.time < _later[i].At) continue;
                var action = _later[i].Do;
                _later.RemoveAt(i);
                action();
            }
        }

        // While it winds up, petals stir round it; dashing, it leaves afterimages; out of a dash, the line it cut.
        void SamuraiExtras(Body body, EntityView view)
        {
            (_readsBoss, _readsBossAt) = (body, Time.time);
            SamuraiOverItsCuts(body);
            var attack = view.BossAttack;
            float since = Time.time - body.BossSince;
            bool puff = Time.time >= body.DustAt;
            if (puff) body.DustAt = Time.time + 0.08f;
            var feet = body.Position;
            if (view.BossState == BossState.Telegraph && attack != null)
            {
                since = WindSince(body, attack, since);
                float progress = Mathf.Clamp01(since / TelegraphOf(body, attack));
                // Gathering itself: petals swirling in round it, more as the draw nears, a wide storm for the ultimate.
                bool strong = attack.Warning == AttackWarning.Strong;
                if (puff && UnityEngine.Random.value < 0.4f + progress)
                {
                    var middle = feet + new Vector3(0, 0.8f, 0);
                    var from = middle + (Vector3)(UnityEngine.Random.insideUnitCircle.normalized * (strong ? 3.2f : 2.2f));
                    var inward = middle - from;
                    Petals(from, inward + new Vector3(-inward.y, inward.x, 0) * 0.8f, strong ? 3 : 2, 2.4f, 0.8f, 0.1f);
                }
                // Just before the blade moves, the guard catches the light (over its head, for a cut from above): the
                // last warning, and the beat to dodge on (2026-11-13).
                if (!body.Glinted && since >= TelegraphOf(body, attack) - 0.16f && !attack.GoesAway && attack.Shape != AttackShape.Counter)
                {
                    body.Glinted = true;
                    AddFlash(FromAbove(attack) ? feet + new Vector3(0, body.Top, 0) : feet + body.Hip, 0.5f, Color.white, FlashKind.Impact);
                }
                // A flash step: gone in a burst of petals just before it lands behind its target.
                if (attack.GoesAway && progress > 0.6f)
                {
                    body.Shape.color = new Color(1, 1, 1, Mathf.Max(0.08f, 1 - (progress - 0.6f) * 4));
                    if (!body.Vanished)
                    {
                        body.Vanished = true;
                        Echo(body);
                        Petals(feet + new Vector3(0, 0.8f, 0), Vector3.zero, 16, 4, 1.3f, 0.4f);
                    }
                }
            }
            if (view.BossState != BossState.Telegraph) body.Vanished = body.Glinted = false;
            // Petals on the air all through the fight, thicker each phase.
            if (puff) PetalWind(Mathf.Clamp(body.BossPhase, 1, 3));
            // The blade home: the guard clicks against the scabbard's mouth.
            if (view.BossState == BossState.Recover && attack != null && since >= NotoDone && !body.Clicked && attack.Beats.Count == 0)
            {
                body.Clicked = true;
                var hip = feet + body.Hip;
                AddFlash(hip, 0.4f, Color.white, FlashKind.Impact);
                Hear(Sound.SamuraiClick, hip, 0.8f);
                // The air the cut stirred lets its blossom go: a few petals drifting down round it (the blade is home,
                // so nothing hides it).
                Petals(feet + new Vector3(0, 0.9f, 0), Vector3.zero, 6, 1.6f, 1.6f, 0.7f);
            }
            if (view.BossState != BossState.Recover) body.Clicked = false;
            // Darting in, or dashing: streaks behind it.
            var moved = body.Position - body.LastPosition;
            // Every turn this frame took it round (WorldClient.RunnerWay), and then where it is.
            _samuraiWent.Clear();
            _client.RunnerWay(view.Id, _samuraiWent);
            float went = 0;
            var last = body.LastPosition;
            foreach (var turn in _samuraiWent)
            {
                went += (At3(turn) - last).magnitude;
                last = At3(turn);
            }
            float pace = (went + (feet - last).magnitude) / Mathf.Max(1e-3f, Time.deltaTime);
            bool darting = pace > DartSpeed;
            if (darting || view.BossState == BossState.Charge) SpeedLines(feet, moved);
            // Afterimages all along a dash or a dart (2026-11-12, the person: "leave afterimages on the dash").
            last = body.LastPosition;
            if (darting || view.BossState == BossState.Charge)
            {
                foreach (var turn in _samuraiWent)
                {
                    Echo(body, At3(turn) - feet, Crosses(At3(turn) - last));
                    SamuraiTrail(At3(turn), At3(turn) - last, pace, darting);
                    last = At3(turn);
                }
                Echo(body, default, Crosses(feet - last));
            }
            else body.Echoing = false;
            bool Crosses(Vector3 piece)
            {
                if (!darting || view.BossState == BossState.Charge || !SamuraiCrosses(piece)) return false;
                _samuraiCrossed = Time.time;
                return true;
            }
            SamuraiTrail(feet, feet - last, pace, darting);
            // The ultimate's wind-up dims the room: the shared finisher frame now (WorldView.Finisher.cs).
            if (view.BossState == BossState.Charge)
            {
                if (!body.Dashing)
                {
                    body.Dashing = true;
                    body.DashFrom = feet;
                }
                _samuraiRan = feet;
            }
            else if (body.Dashing)
            {
                // Out of the dash: the line it cut, and the cut opening along it a beat later.
                body.Dashing = false;
                if (attack != null && attack.Beats.Count > 0) HangDash(body, _samuraiRan);
                else Cut(body.DashFrom + new Vector3(0, 0.5f, 0), feet + new Vector3(0, 0.5f, 0), 1.2f);
            }
        }

        // The draw itself: the picture stops for an instant, the sound of steel.
        void SamuraiDraws(Body body)
        {
            // A long lunge into the cut and a white flash of the whole screen.
            body.LungeReach = 6;
            ScreenFlash(new Color(1, 1, 1, 0.35f * Press(SoftFlash)), 0.09f);
            if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, DrawStop);
            _shake = Mathf.Max(_shake, 0.18f * Press(SoftShake));
            Hear(Sound.SamuraiCutAir, body.Position, 1);
            // Blossom blown off the draw: a few petals only, and those thrown back behind it, so the blade stays clear
            // in front (2026-11-12, the person: "fewer petals right in front of the blade as it swings"); a ring of
            // pink at its feet and a star of light where the blade left the scabbard.
            var back = -(Vector3)body.Lunge;
            Petals(body.Position + new Vector3(0, 0.8f, 0) + back * 0.4f, back, 5, 4.5f, 1.3f, 0.35f);
            AddFlash(body.Position + new Vector3(0, 0.2f, 0), 1.6f, PetalColor, FlashKind.Ring);
            AddFlash(body.Position + body.Hip, 0.7f, Color.white, FlashKind.Impact);
        }

        // Where the blade went (2026-11-13): not a bar but a blade of light with a point at each end (EffectArt.Slash: a
        // white core, pale steel, a blush of blossom), over a soft pink glow; whole for a moment, then closing to
        // nothing across its width. A beat later the cut opens: its two edges part, sparks and a few petals along it.
        void Cut(Vector3 from, Vector3 to, float heavy)
        {
            var along = to - from;
            float length = along.magnitude;
            if (length < 0.05f) return;
            float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            var normal = new Vector3(-along.y, along.x, 0) / length;
            var middle = (from + to) / 2;
            void Line(float span, float weight, Color color, float life, int order, Vector3 drift)
            {
                // Drawn at its own length (in steps of half a tile), so its pixels stay the world's.
                int pixels = Mathf.Clamp(Mathf.RoundToInt(span * Sprites.PixelsPerUnit / 8f) * 8, 16, 400);
                var line = Renderer(_root.transform, "Cut", Sprites.Centered("fx/slash/" + pixels, () => EffectArt.Slash(pixels)), color);
                line.transform.localPosition = middle;
                line.transform.localRotation = Quaternion.Euler(0, 0, angle);
                var scale = new Vector3(span * Sprites.PixelsPerUnit / pixels, weight, 1);
                line.transform.localScale = scale;
                line.sortingOrder = order;
                _bits.Add(new Bit { Renderer = line, Velocity = drift, Color = color, Life = life, Thin = true, LateFade = true, Scale = scale });
            }
            Line(length + 1.3f, 1.7f * heavy, new Color(1f, 0.6f, 0.78f, 0.4f), CutLine * 1.3f, 19499, Vector3.zero);
            Line(length + 0.9f, heavy, Color.white, CutLine, 19500, Vector3.zero);
            Later(CutDelay, () =>
            {
                // The two edges of the cut part and fade.
                Line(length + 0.5f, 0.45f, Color.white, 0.25f, 19502, normal * 1.6f);
                Line(length + 0.5f, 0.45f, new Color(1f, 0.75f, 0.85f), 0.25f, 19502, -normal * 1.6f);
                int steps = Mathf.Max(2, Mathf.RoundToInt(length / 0.9f));
                for (int i = 0; i <= steps; i++)
                {
                    var at = Vector3.Lerp(from, to, i / (float)steps);
                    AddFlash(at, 0.6f * heavy, SteelColor, FlashKind.Impact);
                    Kick(at, normal * (i % 2 == 0 ? 1 : -1), SteelColor, 2);
                    if (i % 2 == 0) Petals(at, normal * (i % 4 == 0 ? 1 : -1), 1, 3.2f, 1.2f, 0.2f);
                }
                AddFlash(middle, Mathf.Min(2.4f, length * 0.35f) * heavy, PetalColor, FlashKind.Burst);
                _shake = Mathf.Max(_shake, 0.16f * heavy * Press(SoftShake));
                Hear(Sound.Hit, middle, 0.8f);
            });
        }

        // A cut that sweeps round (2026-11-13): the same blade of light bent along an arc (EffectArt.SlashArc), round a
        // point toward the way it faces, so many degrees wide: one curve where there were straight pieces. A beat
        // later it opens: one edge rides out and one draws in, sparks along it, and petals thrown outward, past the
        // blade's reach.
        // (blade: which of the shrine samurai's attacks it is of, each with less of it than the whole, or null.)
        void CutArc(Vector3 at, Vector3 along, float radius, float degrees, float heavy, string blade = null)
        {
            bool turn = blade == "kaiten", moon = blade == "getsuei", draw = blade == "iai";
            int pixels = Mathf.Clamp(Mathf.RoundToInt(radius * Sprites.PixelsPerUnit / 4f) * 4, 12, 160);
            int wide = Mathf.Clamp(Mathf.RoundToInt(degrees / 10f) * 10, 30, 340);
            var sprite = Sprites.Centered($"fx/slasharc/{pixels}/{wide}", () => EffectArt.SlashArc(pixels, wide));
            float facing = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            float fit = radius * Sprites.PixelsPerUnit / pixels;
            void Sweep(float size, Color color, float life, int order, bool late)
            {
                var arc = Renderer(_root.transform, "Cut", sprite, color);
                arc.transform.localPosition = at;
                arc.transform.localRotation = Quaternion.Euler(0, 0, facing);
                arc.transform.localScale = Vector3.one * (fit * size);
                arc.sortingOrder = order;
                _bits.Add(new Bit { Renderer = arc, Velocity = Vector3.zero, Color = color, Life = life, LateFade = late });
            }
            Sweep(draw || turn ? 1 : 1.04f, new Color(1f, 0.6f, 0.78f, moon || turn ? 0.25f : 0.45f), CutLine * (moon || turn ? 1 : 1.3f), 19499, true);
            Sweep(1, Color.white, CutLine, 19500, true);
            if (draw)
            {
                // The light out of the scabbard touches where the curve begins, and the petals there part to either side of it.
                float begins = (facing - degrees / 2) * Mathf.Deg2Rad;
                var start = new Vector3(Mathf.Cos(begins), Mathf.Sin(begins), 0);
                var ahead = new Vector3(-start.y, start.x, 0);
                AddFlash(at + start * radius, 0.55f, Color.white, FlashKind.Impact);
                Petals(at + start * radius, ahead + start * 0.8f, 3, 4, 0.8f, 0.05f);
                Petals(at + start * radius, ahead - start * 0.8f, 3, 4, 0.8f, 0.05f);
            }
            Later(CutDelay, () =>
            {
                // (The draw's edge stays where its mark ended.)
                Sweep(draw ? 1 : turn ? 1.02f : 1.08f, new Color(1, 1, 1, 0.85f), 0.24f, 19502, false);
                if (!moon && !turn) Sweep(0.92f, new Color(1f, 0.75f, 0.85f, draw ? 0.5f : 0.85f), 0.24f, 19502, false);
                int steps = Mathf.Max(3, Mathf.RoundToInt(radius * degrees * Mathf.Deg2Rad / (moon || turn || draw ? 2.4f : 0.9f)));
                for (int i = 0; i <= steps; i++)
                {
                    float a = (facing - degrees / 2 + degrees * i / steps) * Mathf.Deg2Rad;
                    var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    var point = at + outward * radius;
                    AddFlash(point, 0.6f * heavy, SteelColor, FlashKind.Impact);
                    Kick(point, outward, SteelColor, 2);
                    if (i % 2 == 0) Petals(point + outward * 0.3f, outward, 1, 3.2f, 1.2f, 0.2f);
                }
                var heart = at + along.normalized * (radius * 0.85f);
                // Moonlight has no round burst over it, only a thin crescent along the blade.
                if (moon) Sweep(0.97f, new Color(1f, 0.72f, 0.86f, 0.5f), 0.2f, 19501, false);
                else if (!turn) AddFlash(heart, Mathf.Min(draw ? 1.1f : 2.4f, radius * 0.6f) * heavy, PetalColor, FlashKind.Burst);
                _shake = Mathf.Max(_shake, 0.2f * heavy * Press(SoftShake));
                Hear(Sound.Hit, heart, 0.9f);
            });
        }

        // The whole screen washed white for an instant (the draw), or darkened (the ultimate's wind-up).
        void ScreenFlash(Color color, float life)
        {
            var flash = Renderer(_root.transform, "Screen flash", Shapes.Square, color);
            var at = _camera.transform.position;
            flash.transform.localPosition = new Vector3(at.x, at.y, 0) - _root.transform.position;
            flash.transform.localScale = new Vector3(60, 40, 1);
            flash.sortingOrder = 30000;
            _bits.Add(new Bit { Renderer = flash, Velocity = Vector3.zero, Color = color, Life = life });
        }

        SpriteRenderer _dim;

        // A finisher's wind-up (WorldView.Finisher.cs): the room dims in the boss's colour as it gathers itself (the
        // marks and effects stay bright over it).
        void Dim(float amount) => Dim(amount, Color.clear);

        void Dim(float amount, Color tint)
        {
            if (_dim == null)
            {
                _dim = Renderer(_root.transform, "Dim", Shapes.Square, Color.clear);
                _dim.transform.localScale = new Vector3(60, 40, 1);
                _dim.sortingOrder = DarkOrder + 5;
            }
            var at = _camera.transform.position;
            _dim.transform.localPosition = new Vector3(at.x, at.y, 0) - _root.transform.position;
            // No tint: the old near black (the spider's and the queen's own dimming).
            _dim.color = tint.a <= 0 ? new Color(0.05f, 0, 0.04f, amount) : new Color(0.03f + 0.16f * tint.r, 0.02f + 0.1f * tint.g, 0.03f + 0.16f * tint.b, amount);
        }

        // Thin white streaks behind something moving fast.
        void SpeedLines(Vector3 at, Vector3 moving)
        {
            if (moving.sqrMagnitude < 1e-4f) return;
            var dir = moving.normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                var line = Renderer(_root.transform, "Speed", Shapes.Square, new Color(1, 1, 1, 0.7f));
                line.transform.localPosition = at - dir * UnityEngine.Random.Range(0.6f, 1.4f) + new Vector3(-dir.y, dir.x, 0) * UnityEngine.Random.Range(-0.7f, 0.7f) + new Vector3(0, 0.8f, 0);
                line.transform.localRotation = Quaternion.Euler(0, 0, angle);
                line.transform.localScale = new Vector3(UnityEngine.Random.Range(0.8f, 1.6f), 1f / Sprites.PixelsPerUnit, 1);
                line.sortingOrder = 19400;
                _bits.Add(new Bit { Renderer = line, Velocity = -dir * 4, Color = new Color(1, 1, 1, 0.7f), Life = 0.16f });
            }
        }

        // Where one of the samurai's cuts lands: its line drawn the way the blade went, the cut opening after.
        bool SamuraiLanded(HazardState hazard)
        {
            var attack = AttackOf(hazard);
            if (attack == null || BlowOf(hazard).Boss != SamuraiId) return false;
            if (BeatOf(hazard) is BossBeat beat) return SamuraiBeatLanded(hazard, beat);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var across = new Vector3(-along.y, along.x, 0);
            switch (attack.Shape)
            {
                case AttackShape.Cone:
                {
                    // A sweep across the front: one curve of light round the wedge, out to where its mark was.
                    CutArc(at, along, attack.Id == "iai" ? hazard.Size - 0.25f : hazard.Size * 0.72f, attack.Angle, 1.1f, attack.Id);
                    return true;
                }
                case AttackShape.Line:
                    // One arm of the cross: a long straight cut.
                    Cut(at, at + along * hazard.Size, 1.2f);
                    return true;
                case AttackShape.Ring:
                    // The thousand flashes: lines every way through the band, a white shockwave, the picture stopping.
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (i * 40 + UnityEngine.Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                        var mid = at + dir * ((hazard.Size + hazard.Width) / 2);
                        var cross = new Vector3(-dir.y, dir.x, 0) * 2.6f;
                        Cut(mid - cross, mid + cross, 1.3f);
                    }
                    AddFlash(at, hazard.Size, Color.white, FlashKind.Ring);
                    AddFlash(at, hazard.Size * 0.7f, PetalColor, FlashKind.Ring);
                    // A storm of blossom whirling out from it.
                    for (int i = 0; i < 40; i++)
                    {
                        float a = i * 9 * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                        Petals(at + dir * 0.5f, dir + new Vector3(-dir.y, dir.x, 0) * 0.7f, 1, hazard.Size * 1.4f, 1.8f, 0.2f);
                    }
                    ScreenFlash(new Color(1, 1, 1, 0.75f), 0.18f);
                    if (Settings.ScreenShake && Feel.HitStop) _hitStop = Mathf.Max(_hitStop, DrawStop * 2.2f);
                    _shake = Mathf.Max(_shake, 0.45f);
                    return true;
                case AttackShape.Circle when attack.Target == AttackTarget.Self:
                    // A turn with the blade: its curve of light almost all the way round, opening behind it.
                    CutArc(at, along.sqrMagnitude > 1e-4f ? along : Vector3.right, hazard.Size * 0.8f, 330, 1);
                    return true;
                case AttackShape.Circle:
                    // A cut in the air: an X where it lands, in petals.
                    Cut(at - (along + across) * hazard.Size * 0.8f, at + (along + across) * hazard.Size * 0.8f, 0.9f);
                    Cut(at - (along - across) * hazard.Size * 0.8f, at + (along - across) * hazard.Size * 0.8f, 0.9f);
                    Petals(at, Vector3.zero, 10, 3, 1.4f, hazard.Size * 0.5f);
                    return true;
                case AttackShape.Leap:
                    // Out of nowhere beside its target: one cut straight down through where it stood.
                    Cut(at + new Vector3(-0.8f, 1.6f, 0), at + new Vector3(0.8f, -0.8f, 0), 1.3f);
                    if (attack.Id == "shunpo")
                    {
                        // The petals there are parted along her sword's point, and the two notches of the mark stay a moment.
                        var down = new Vector3(0.55f, -0.83f, 0);
                        Petals(at + new Vector3(0, 0.4f, 0), down + new Vector3(0.5f, 0.3f, 0), 5, 4, 0.9f, 0.2f);
                        Petals(at + new Vector3(0, 0.4f, 0), down - new Vector3(0.5f, 0.3f, 0), 5, 4, 0.9f, 0.2f);
                        MarkSamurai(SamuraiMarkKind.Notches, at, 0, 0.7f);
                    }
                    else Petals(at + new Vector3(0, 0.8f, 0), Vector3.zero, 16, 4, 1.3f, 0.4f);
                    return true;
            }
            return false;
        }
    }
}
