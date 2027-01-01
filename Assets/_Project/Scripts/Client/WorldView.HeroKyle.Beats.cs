using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- Kyle on the beats of his attacks (Docs/BossRework.md 4.3): the strokes on their way as their marks tell them,
    // which his body follows (HeroKyleArt.StrokeFrame); the light at the point of his sword that shows the way you
    // mostly roll and runs to where he cuts for it; what his sword leaves over each shape it strikes; and the black
    // Kyle who takes every other beat of theirs together. The rules are World.HeroKyle.cs. ----
    sealed partial class WorldView
    {
        // Strokes this close together are one swing of the sword; marks of one beat land together within this.
        const float KyleOneSwing = 0.12f;
        const float KyleOneBeat = 0.35f;

        readonly List<KyleStroke> _kyleStrokes = new List<KyleStroke>();
        // The attacks whose own blow (no beat of the sheet) is already on its way, and the beats last seen marked and
        // last struck.
        readonly Dictionary<int, float> _kyleOwn = new Dictionary<int, float>();
        readonly Dictionary<int, float> _kyleMarked = new Dictionary<int, float>();
        readonly Dictionary<int, float> _kyleStruck = new Dictionary<int, float>();
        // When his last stroke landed.
        float _kyleStruckAt = -10;
        readonly HashSet<int> _kyleSeen = new HashSet<int>();

        RollHabit _kyleHabit;
        float _kyleHabitAt = -10;
        SpriteRenderer _kyleHabitLight;

        // For the playtests: the habit his sword shows (0: none shown), the times its light ran out to a cut, and how
        // many of his swings the marks have called.
        public int KyleHabitShown => _kyleHabitLight != null && _kyleHabitLight.enabled ? (int)_kyleHabit : 0;
        public int KyleHabitCuts { get; private set; }
        public int KyleSwings { get; private set; }

        // He cut the air: spent until the next wind-up.
        bool _kyleOpen;
        // (For the playtests, and the times he has read wrong.)
        public int KyleRolls { get; private set; }
        public int KyleMisreads { get; private set; }

        static int KyleBeatKey(HazardState hazard) => hazard.Cause * 256 + hazard.Beat;

        // True once every so many seconds for a key.
        static bool KyleOnce(Dictionary<int, float> times, int key, float apart)
        {
            bool fresh = !times.TryGetValue(key, out float at) || Time.time - at > apart;
            if (fresh) times[key] = Time.time;
            return fresh;
        }

        KylePose KyleBlowOf(HazardState hazard, string attack)
        {
            var beat = BeatOf(hazard);
            return HeroKyleArt.BlowOfBeat(attack, beat?.Id ?? "", beat?.Index ?? 0);
        }

        // The marks on the floor made into strokes to come. Ones broken off (he was thrown off balance) are dropped.
        void TrackKyleStrokes(Body body)
        {
            float now = Time.time;
            var feet = body.Position;
            _kyleSeen.Clear();
            foreach (var view in _client.Hazards())
            {
                var hazard = view.State;
                var (boss, id) = BlowOf(hazard);
                if (boss != KyleId || hazard.Warning == AttackWarning.Safe) continue;
                var beat = BeatOf(hazard);
                int key = KyleBeatKey(hazard);
                _kyleSeen.Add(key);
                float lands = now + (1 - view.Progress) * hazard.Duration / World.TicksPerSecond;
                var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
                bool shade = beat != null && HeroKyleArt.ByShade(id, beat.Id);
                bool fresh = !_kyleMarked.TryGetValue(key, out float marked) || now - marked > 0.25f;
                _kyleMarked[key] = now;
                if (fresh && beat != null) KyleReaches(body, hazard, at, beat, id, shade);
                if (fresh && beat != null && beat.From == BeatFrom.Step) KyleSteps(body, at - new Vector3(hazard.Direction.X, hazard.Direction.Y, 0) * beat.Out);
                if (shade)
                {
                    if (fresh) SendShade(body, hazard, at, KyleBlowOf(hazard, id), lands);
                    continue;
                }
                if (beat == null)
                {
                    // Its own blow may come in many pieces after another: he strikes for the first.
                    bool known = _kyleOwn.TryGetValue(hazard.Cause, out float own) && now - own < 3;
                    if (known && !_kyleStrokes.Any(s => s.Cause == hazard.Cause && s.Beat == 0 && Mathf.Abs(s.Lands - lands) < KyleOneBeat)) continue;
                    _kyleOwn[hazard.Cause] = known ? own : now;
                }
                if (_kyleStrokes.Any(s => s.Cause == hazard.Cause && Mathf.Abs(s.Lands - lands) < (s.Beat == hazard.Beat ? KyleOneBeat : KyleOneSwing))) continue;
                bool lined = hazard.Shape == HazardShape.Line || hazard.Shape == HazardShape.Cone;
                // From him, the way it goes; from elsewhere, to the middle of it. (From where he is yet to roll to: from him.)
                bool his = lined && (Vector3.Distance(at, feet) < 1.5f || beat?.From == BeatFrom.Step);
                float into = lined ? hazard.Size > 20 ? hazard.Size / 2 : Mathf.Min(4, hazard.Size * 0.6f) : 0;
                var way = his ? hazard.Direction : new Vec2(at.x + hazard.Direction.X * into - feet.x, at.y + hazard.Direction.Y * into - feet.y);
                _kyleStrokes.Add(new KyleStroke(hazard.Cause, hazard.Beat, now, lands, KyleBlowOf(hazard, id), id == "last_day" && beat != null ? beat.Index - 1 : 0, way));
            }
            foreach (var stroke in _kyleStrokes)
                if (stroke.Lands <= now) _kyleStruckAt = Mathf.Max(_kyleStruckAt, stroke.Lands);
            _kyleStrokes.RemoveAll(s => now > s.Lands + 1.2f || (s.Lands > now + 0.1f && !_kyleSeen.Contains(s.Cause * 256 + s.Beat)));
            _kyleStrokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
        }

        // His pose for the strokes on their way; false when there are none. He turns to a stroke as he winds it up.
        bool KyleStrokePose(Body body, ref KyleAct act)
        {
            float now = Time.time;
            if (!HeroKyleArt.StrokeFrame(_kyleStrokes, now, out act.Pose, out act.Frame, out var stroke)) return false;
            act.Held = act.Pose == stroke.Blow;
            act.Snaps = act.Held;
            var faced = stroke;
            if (act.Held && stroke.Lands < now - 0.06f)
            {
                // Over: and where the next is in the same picture, round to it already.
                var next = _kyleStrokes.FirstOrDefault(s => s.Lands > now);
                if (next != null && next.Which > 0 && next.Blow == stroke.Blow) (faced, act.Snaps) = (next, false);
            }
            if (!act.Snaps) act.Left = Mathf.Max(0, faced.Lands - now - 0.1f);
            // In the draw's stance he keeps his eyes on you, and only at the end lines up with the cut.
            if (faced.Way.Length > 0.3f && (act.Pose != KylePose.NotoStance || faced.Lands < now + 0.3f)) act.Goal = SectorOf(faced.Way);
            else if (act.Snaps && stroke.Lands < now) act.Goal = Mathf.Max(0, MotionOf<KyleMotion>(body).Shown);
            if (act.Held && !stroke.Swung && now < stroke.Lands + 0.05f)
            {
                stroke.Swung = true;
                KyleSwings++;
                HeardSwing(body);
                Hear(act.Pose == KylePose.KnightSmash || act.Pose == KylePose.TitanPlant ? Sound.KyleCutHeavy : Sound.KyleCut, body.Position, 0.7f);
            }
            return true;
        }

        // The colour of the stroke to come next.
        KyleTint? KyleNextTint()
        {
            var next = _kyleStrokes.FirstOrDefault(s => s.Lands > Time.time);
            if (next == null) return null;
            var attack = _bossInView?.AttackOf(next.Cause).Attack;
            return attack == null ? (KyleTint?)null : HeroKyleArt.TintOfBeat(attack.Id, next.Blow);
        }

        // ---- The way you roll, shown at the point of his sword ----

        // The way a habit goes on the floor, seen from the one he is after. Alone that is you; with others there, whoever
        // he faces.
        Vector3 KyleHabitWay(RollHabit habit, Vector3 feet, Vec2 facing)
        {
            var toward = feet - _self.Position;
            var ahead = new Vector3(-facing.X, -facing.Y, 0);
            if (toward.sqrMagnitude < 0.05f || (facing.Length > 0.1f && Vector3.Dot(toward.normalized, ahead.normalized) < 0.64f)) toward = ahead;
            toward.z = 0;
            toward = toward.normalized;
            return habit switch
            {
                RollHabit.Toward => toward,
                RollHabit.Left => new Vector3(-toward.y, toward.x, 0),
                RollHabit.Right => new Vector3(toward.y, -toward.x, 0),
                _ => -toward,
            };
        }

        void KyleHabitLight(Body body, EntityView view)
        {
            bool on = view.Habit != RollHabit.None && !view.IsDead && !Entering(body) && body.BossState != BossState.Dormant && body.BossState != BossState.Stun && body.BossState != BossState.Groggy;
            if (!on)
            {
                if (_kyleHabitLight != null) _kyleHabitLight.enabled = false;
                _kyleHabit = RollHabit.None;
                return;
            }
            if (_kyleHabitLight == null)
            {
                _kyleHabitLight = Renderer(_root.transform, "The way you roll", null, Color.white);
                _kyleHabitLight.sortingOrder = 19600;
            }
            var tip = body.Position + _kyleTip;
            if (view.Habit != _kyleHabit)
            {
                // It has turned: he has seen you change.
                _kyleHabit = view.Habit;
                _kyleHabitAt = Time.time;
                AddFlash(tip, 0.7f, new Color(1f, 0.86f, 0.42f), FlashKind.Sparkles);
                Hear(Sound.KyleRead, tip, 0.35f);
            }
            var way = KyleHabitWay(_kyleHabit, body.Position, view.Facing);
            int step = Settings.ReduceMotion ? 1 : Mathf.FloorToInt(Time.time * 8) % 4;
            float fresh = 1 - Mathf.Clamp01((Time.time - _kyleHabitAt) / 0.35f);
            _kyleHabitLight.enabled = true;
            _kyleHabitLight.sprite = Sprites.Centered($"fx/kylehabit/{step}", () => HeroKyleArt.HabitMark(step));
            // Ahead of the point of the sword. Seen from the front, where that would lie over his face and the blade, on the
            // empty floor before his feet; and while he only waits or walks it does not go up and down with the sword.
            var m = MotionOf<KyleMotion>(body);
            bool strikes = body.BossState == BossState.Telegraph || body.BossState == BossState.Recover && _kyleStrokes.Count > 0;
            bool front = !strikes && m.Shown >= 0 && BossSectors[m.Shown].View == BossView.Front;
            var goal = front ? new Vector3(0, -1.25f, 0) : _kyleTip + way * 0.6f;
            if (!strikes && !front) goal.y = Mathf.Lerp(0.95f, goal.y, 0.25f);
            // Turned to somewhere else, it does not cross him to get there: it goes out and comes up again on the other side.
            if (m.Mark is Vector3 left && (left - goal).magnitude > 0.9f) (m.Mark, m.MarkedAt) = (goal, Time.time);
            m.Mark = m.Mark is Vector3 mark ? Vector3.Lerp(mark, goal, 1 - Mathf.Exp(-Time.deltaTime / (strikes ? 0.05f : 0.14f))) : goal;
            _kyleHabitLight.transform.localPosition = body.Position + m.Mark.Value + way * (0.25f * fresh);
            // A blow felt: dim for a moment, so that the blow is what is seen.
            _kyleHabitLight.color = new Color(1, 1, 1, (Time.time - m.FlinchAt < 0.4f ? 0.35f : 1) * Mathf.Clamp01((Time.time - m.MarkedAt) / 0.2f));
            _kyleHabitLight.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            _kyleHabitLight.transform.localScale = Vector3.one * (1 + 0.5f * fresh);
        }

        // Whose a mark is, as it shows: a thread from the point of the sword that will cut it, gold where he cuts for the
        // way you roll, in his own colour where it does not start at him. One that starts at him needs none.
        void KyleReaches(Body body, HazardState hazard, Vector3 at, BossBeat beat, string attack, bool shade)
        {
            bool habit = beat.Aim == BeatAim.Habit || beat.From == BeatFrom.Habit || beat.From == BeatFrom.Step;
            if (!habit && (shade || Vector3.Distance(at, body.Position) < 1.5f)) return;
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            // A long one through where you stand is laid from far behind: its middle is what he means.
            if (hazard.Shape == HazardShape.Line || hazard.Shape == HazardShape.Cone) at += along * (hazard.Size > 20 ? hazard.Size / 2 : Mathf.Min(4, hazard.Size * 0.6f));
            var tip = body.Position + _kyleTip;
            var there = at - tip;
            if (habit)
            {
                KyleHabitCuts++;
                AddFlash(tip, 0.6f, new Color(1f, 0.86f, 0.42f), FlashKind.Impact);
            }
            var ramp = habit ? FxRamp.Gold : KyleRamp(HeroKyleArt.TintOfBeat(attack, KyleBlowOf(hazard, attack)));
            AddBossFx(BossFx.SurgeThread, tip, new BossContext { Ramp = ramp, Size = there.magnitude * Ppu, Dir = Mathf.Atan2(there.y, there.x) * Mathf.Rad2Deg, Progress = Mathf.Min(0.35f, beat.Tell * 0.5f) });
        }

        // ---- He reads you wrong (his footwork is WorldView.HeroKyle.Motion.cs) ----

        // He read you wrong and cut the air (World.CueMisread): he is off his balance, and open longer for it.
        void KyleMisread(Body body)
        {
            KyleMisreads++;
            _kyleOpen = true;
            var feet = body.Position;
            AddFlash(feet + _kyleHead, 0.9f, new Color(1f, 0.86f, 0.42f), FlashKind.Sparkles);
            AddFlash(feet, 1.8f, new Color(1f, 0.86f, 0.42f), FlashKind.Ring);
            _floating.Add(new Floating { Position = feet + new Vector3(0, 3.4f, 0), Text = "헛쳤다!", Color = new Color(1f, 0.88f, 0.5f), Big = true });
            Hear(Sound.Dodge, feet, 1);
        }

        // ---- What his sword leaves ----

        // One of his blows landed; false for anyone else's. Every mark has the sword's own way over it; the jolt, the
        // stop and the sound are the beat's, once.
        bool KyleLanded(HazardState hazard)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != KyleId) return false;
            // The one spot his strokes leave, and the lee of a dummy, are not blows.
            if (hazard.Warning == AttackWarning.Safe) return true;
            var beat = BeatOf(hazard);
            var at = new Vector3(hazard.Position.X, hazard.Position.Y, 0);
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            var blow = KyleBlowOf(hazard, id);
            var tint = HeroKyleArt.TintOfBeat(id, blow);
            bool black = beat != null && HeroKyleArt.ByShade(id, beat.Id);
            bool day = id == "last_day", flash = id == "flash";
            var color = black ? KyleBlack : day ? KyleRed : tint == KyleTint.Dawn ? KyleNavy : KyleColor(HeroKyleArt.Plain(tint));
            var ramp = black || day ? FxRamp.Blood : KyleRamp(tint);
            bool heavy = blow == KylePose.KnightSmash || blow == KylePose.TitanPlant;
            bool once = KyleOnce(_kyleStruck, KyleBeatKey(hazard), 0.2f);
            var form = FieldFormOf(hazard);
            bool ring = form == HazardForm.Donut || form == HazardForm.Gapped;
            var c = new BossContext
            {
                Ramp = ramp, Form = form, Dir = hazard.Direction.Angle * Mathf.Rad2Deg, Size = hazard.Size * Ppu, Inner = ring ? hazard.Width * Ppu : 0,
                Width = form == HazardForm.Cone ? hazard.Width : hazard.Width * Ppu, Seed = hazard.Id & 0xFFFF,
            };
            var kyle = _others.Values.FirstOrDefault(b => b.Kind == BodyKind.Boss && b.Id == KyleId);

            KyleReadsLanded(hazard, id, beat?.Id ?? "", kyle);
            // Whose matter it throws up with it (BossEffects.KyleWake).
            c.Count = black || day ? 0 : id switch { "echo_general" => BossEffects.WakeGeneral, "echo_samurai" => BossEffects.WakeSamurai, "echo_knight" => BossEffects.WakeKnight, "echo_titan" => BossEffects.WakeTitan, "echo_void" => BossEffects.WakeVoid, _ => 0 };
            BlastLanded(hazard, ramp, sparks: false, chunks: heavy && once, light: false, wave: false);
            AddBossFx(BossFx.KyleWake, at, c);
            float strong = flash ? 1.8f : day ? 1.5f : heavy ? 1.3f : 1.1f, hold = flash ? 0.12f : 0;
            switch (form)
            {
                case HazardForm.Band:
                {
                    // From his hand where it starts at him.
                    bool his = kyle != null && Vector3.Distance(kyle.Position, at) < 0.6f;
                    KyleLine(at + along * (his ? 0.8f : 0), at + along * hazard.Size, strong, color, hold);
                    Chips(at + along * hazard.Size, along, black ? FxRamp.Smoke : FxRamp.Steel, 3, 18, 50);
                    break;
                }
                case HazardForm.Cone:
                    // (A hammer's has no bow: KyleHammered.)
                    if (tint != KyleTint.Knight) KyleArc(at, along, hazard.Size * 0.97f, hazard.Width, strong * 0.8f, color);
                    break;
                case HazardForm.Donut:
                case HazardForm.Gapped:
                    for (int i = 0; i < 4; i++)
                        KyleArc(at, Quaternion.Euler(0, 0, 90 * i + 20) * Vector3.right, (hazard.Size + hazard.Width) / 2, 80, strong, color);
                    break;
                default:
                {
                    float reach = hazard.Size * 0.95f;
                    KyleLine(at + new Vector3(-reach, reach * 0.65f, 0), at + new Vector3(reach, -reach * 0.65f, 0), strong, color);
                    Later(0.07f, () => KyleLine(at + new Vector3(reach, reach * 0.65f, 0), at + new Vector3(-reach, -reach * 0.65f, 0), strong, tint == KyleTint.Dawn && !black && !day ? new Color(1f, 0.86f, 0.5f) : color));
                    // He was there and is gone again.
                    if (once && kyle != null && !black && blow == KylePose.ReadCut) KyleGhost(kyle, at - new Vector3(0, 0.4f, 0), Faded(tint == KyleTint.Void ? color : KyleWhite, 0.55f), 0.35f);
                    break;
                }
            }
            KyleEchoLands(hazard, tint, form, at, along, c, once, kyle, black || day);
            if (!once) return true;

            bool wide = form == HazardForm.Cone && hazard.Width >= 150 || hazard.Size >= 6;
            KyleJolt(flash ? 0.4f : heavy ? 0.26f : day ? 0.24f : wide ? 0.17f : 0.12f, flash ? 0.12f : heavy ? 0.05f : day || wide ? 0.035f : 0.02f);
            var heard = day || flash ? _self.Position : at;
            if (black) ShadeStruck(at + along * 2);
            else if (heavy) Hear(Sound.Thump, heard, 0.95f);
            else if (!flash) Hear(Sound.Hit, heard, 0.6f);
            if (flash)
            {
                // One white line from end to end, the world stopped for a breath, then the mist in two; the wide cuts
                // after it are its echo in the mist.
                bool first = beat == null || beat.Index == 1;
                Hear(first ? Sound.KyleFlashRelease : Sound.KyleCutHeavy, heard, 1);
                ScreenFlash(new Color(1f, 1f, 1f, (Settings.ReduceMotion ? 0.12f : 0.3f) * (first ? 1 : 0.5f)), 0.12f);
            }
            if (!day) return true;
            if (_kyleCuts == 0) Hear(Sound.KyleSevenRelease, heard, 1);
            Hear(Sound.KyleCutHeavy, heard, 0.55f);
            // (The evening it is cut into counts them: KyleEvening.)
            _kyleCuts++;
            return true;
        }

        // What his blow leaves of itself on the floor (Art/HeroKyleArt.Scars.cs).
        bool KyleScar(HazardState hazard, HazardField field, byte[] buffer)
        {
            var (boss, id) = BlowOf(hazard);
            if (boss != KyleId) return false;
            HeroKyleArt.DrawScar(field, id switch
            {
                "noto_answer" => HeroKyleArt.Scar.Cross,
                "echo_general" => HeroKyleArt.Scar.Arrows,
                "echo_samurai" => HeroKyleArt.Scar.Petals,
                "echo_knight" => HeroKyleArt.Scar.Hammer,
                "echo_titan" => HeroKyleArt.Scar.Groove,
                "echo_void" => HeroKyleArt.Scar.Sand,
                "flash" => HeroKyleArt.Scar.Long,
                "last_day" => HeroKyleArt.Scar.Evening,
                "shade_thrust" or "shade_cut" => HeroKyleArt.Scar.Shade,
                _ => HeroKyleArt.Scar.Plain,
            }, hazard.Id, buffer, true);
            return true;
        }

        void KyleJolt(float most, float stop)
        {
            if (!Settings.ScreenShake) return;
            _shake = Mathf.Max(_shake, most);
            if (Feel.HitStop) _hitStop = Mathf.Max(_hitStop, stop);
        }

        // What the one whose blow it was leaves with it: fire, petals, the hammer's dust, the split floor, the void.
        void KyleEchoLands(HazardState hazard, KyleTint tint, HazardForm form, Vector3 at, Vector3 along, BossContext c, bool once, Body kyle, bool plain)
        {
            if (plain) return;
            switch (tint)
            {
                case KyleTint.Samurai:
                    // They hang till the blade is past, and then part from it both ways.
                    var hang = at + along * Mathf.Min(form == HazardForm.Band ? hazard.Size * 0.5f : 3, hazard.Size * 0.5f) + new Vector3(0, 0.3f, 0);
                    var aside = new Vector3(-along.y, along.x, 0);
                    Later(0.09f, () =>
                    {
                        Petals(hang, aside, once ? 7 : 3, 3.4f, 0.8f, 0.7f);
                        Petals(hang, -aside, once ? 7 : 3, 3.4f, 0.8f, 0.7f);
                    });
                    break;
                case KyleTint.Knight:
                    c.Ramp = FxRamp.Smoke;
                    c.Size = Mathf.Min(c.Size, 2.2f * Ppu);
                    if (once && form != HazardForm.Band) AddBossFx(BossFx.Slam, form == HazardForm.Cone ? at + along * (hazard.Size * 0.55f) : at, c);
                    break;
                case KyleTint.Titan:
                    if (form == HazardForm.Band) AddBossFx(BossFx.Fissure, at, c);
                    break;
                case KyleTint.Void:
                    if (form == HazardForm.Circle) AddBossFx(BossFx.Horizon, at, new BossContext { Ramp = FxRamp.Violet, Size = c.Size, Inner = c.Size * 0.4f, Seed = c.Seed });
                    else if (form == HazardForm.Band && once && kyle != null)
                        // Time run back along it: he is seen on it three times over.
                        for (int i = 1; i <= 3; i++) KyleGhost(kyle, at + along * (hazard.Size * i / 4) - new Vector3(0, 0.4f, 0), new Color(0.72f, 0.5f, 1f, 0.6f - 0.12f * i), 0.3f + 0.12f * i);
                    break;
            }
        }

        // ---- The black Kyle (his last phase): he steps out where the beat is his, and strikes on it. ----

        sealed class Shade
        {
            public SpriteRenderer Renderer;
            public KylePose Blow;
            public BossView View;
            public float Since, Lands;
            public int Frame = -1;
        }

        readonly List<Shade> _kyleShades = new List<Shade>();
        const float KyleShadeLinger = 0.4f;

        void SendShade(Body body, HazardState hazard, Vector3 at, KylePose blow, float lands)
        {
            var along = new Vector3(hazard.Direction.X, hazard.Direction.Y, 0);
            // Where he stands of himself (BeatFrom.Shade), before what his cut starts at. Else a stroke through where you
            // are: from its near end. A cut round him: a step aside of him, so both are seen.
            var beat = BeatOf(hazard);
            bool his = Vector3.Distance(at, body.Position) < 1;
            var stands = beat?.From == BeatFrom.Shade ? at - along * beat.Out : his ? body.Position + along * 0.9f : hazard.Shape == HazardShape.Line && hazard.Size > 5 ? at + along * Mathf.Max(0, hazard.Size / 2 - 3.2f) : at;
            var (view, turned) = BossSectors[SectorOf(hazard.Direction)];
            var renderer = Renderer(_root.transform, "Black Kyle", null, Color.clear);
            renderer.transform.localPosition = stands;
            renderer.flipX = turned;
            renderer.sortingOrder = FootOrder(stands.y) + 1;
            Chips(stands, Vector3.up, FxRamp.Smoke, 6, 18, 160);
            // Out of his shoulder.
            KyleTie(body.Position + _kyleHead - new Vector3(0, 0.3f, 0), stands + new Vector3(0, 1.2f, 0), new Color(0.24f, 0.05f, 0.12f), 0.3f, 6);
            _kyleShades.Add(new Shade { Renderer = renderer, Blow = blow, View = view, Since = Time.time, Lands = lands });
        }

        void UpdateShades()
        {
            for (int i = _kyleShades.Count - 1; i >= 0; i--)
            {
                var shade = _kyleShades[i];
                float since = Time.time - shade.Lands, wait = Mathf.Max(0.05f, shade.Lands - shade.Since);
                if (since > KyleShadeLinger)
                {
                    Object.Destroy(shade.Renderer.gameObject);
                    _kyleShades.RemoveAt(i);
                    continue;
                }
                var pose = shade.Blow;
                int strike = Mathf.Max(0, HeroKyleArt.StrikeFrame(pose)), frame;
                float swing = Mathf.Min(0.16f, wait * 0.4f);
                if (since < -swing)
                {
                    pose = HeroKyleArt.WindUpOf(shade.Blow);
                    frame = HeroKyleArt.FrameAt(pose, 0.3f + 0.7f * (Time.time - shade.Since) / Mathf.Max(0.05f, wait - swing));
                }
                else if (since < 0) frame = Mathf.Clamp(Mathf.FloorToInt((1 + since / swing) * strike), 0, Mathf.Max(0, strike - 1));
                else
                {
                    frame = KyleBlowFrame(pose, strike, since);
                    if (frame < 0) frame = HeroKyleArt.FramesOf(pose) - 1;
                }
                int code = (int)pose * 64 + frame;
                if (code != shade.Frame)
                {
                    shade.Frame = code;
                    var view = shade.View;
                    shade.Renderer.sprite = Sprites.Get($"kyle/shade/{view}/{pose}/{frame}", () => HeroKyleArt.DrawShade(view, pose, frame), new Vector2(0.5f, HeroKyleArt.Floor / (float)HeroKyleArt.Height));
                }
                float alpha = since < 0 ? Mathf.Clamp01((Time.time - shade.Since) / 0.12f) * 0.9f : 0.9f * (1 - since / KyleShadeLinger);
                shade.Renderer.color = new Color(1, 1, 1, alpha);
            }
        }

        void ShadeStruck(Vector3 at)
        {
            KyleShadesStruck++;
            Chips(at, Vector3.up, FxRamp.Smoke, 4, 16, 200);
            Hear(Sound.KyleShade, at, 0.9f);
        }
    }
}
