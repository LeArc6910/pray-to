using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- A gunner's and a hunter's things from the snapshot (World.Shown.cs, Docs/ClassW3): the cover, kegs, traps, fence
    // and decoy as pictures standing where the host says (TrapArt), dropped into place as they first appear; and what
    // happens after a skill was used: an aimed shot let go, a trap sprung, the hunting ground and the drive opening. For
    // those the skill's own effect plays its later part there (FxProgram.Later, or Hit for a trap). ----
    sealed partial class WorldView
    {
        // How long a thing takes to drop into place and from how high (tiles).
        const float SetSeconds = 0.12f, SetHeight = 0.45f;
        // How far apart the piles of a cover and the stakes of a fence stand (tiles).
        const float PileGap = 0.58f, StakeGap = 0.44f;
        const float LooseShakeRange = 7;
        const int TrapJaws = 3;

        readonly List<SpriteRenderer> _setViews = new List<SpriteRenderer>();
        // The things standing now. The host writes places from where one stands, so a thing's place trembles a little as
        // one walks: a mark is the thing of its kind nearest to it.
        readonly List<SetThing> _setThings = new List<SetThing>();

        sealed class SetThing
        {
            public ShownKind Kind;
            public Vec2 At;
            public float Since, NextFx;
            public bool Seen;
        }

        const float SameThing = 0.2f;
        int _setUsed;

        // For the playtests: what stands now, and what has been seen to happen since the start.
        public int CoversShown { get; private set; }
        public int FencesShown { get; private set; }
        public int KegsShown { get; private set; }
        public int TrapsShown { get; private set; }
        public int DecoysShown { get; private set; }
        public int CaughtShown { get; private set; }
        public int HuntGroundsShown { get; private set; }
        public int AimingShown { get; private set; }
        // 즉시 장전's charged rounds drawn over the player's own head.
        public int HotShown { get; private set; }
        public int SprungShown { get; private set; }
        public int LoosedShown { get; private set; }
        public int SkillRoundsShown { get; private set; }

        void HuntBegin()
        {
            _setUsed = 0;
            foreach (var thing in _setThings) thing.Seen = false;
            CoversShown = FencesShown = KegsShown = TrapsShown = DecoysShown = CaughtShown = HuntGroundsShown = AimingShown = HotShown = 0;
        }

        void HuntEnd()
        {
            for (int i = _setUsed; i < _setViews.Count; i++) _setViews[i].enabled = false;
            _setThings.RemoveAll(t => !t.Seen);
        }

        // One of these marks; false for any other kind.
        bool HuntShown(ShownState mark, Vector3 at, bool mine)
        {
            var to = new Vector3(mark.To.X, mark.To.Y, 0);
            switch (mark.Kind)
            {
                case ShownKind.Muzzle:
                    if (_shownStarted.Add(mark.Serial)) Loosed(mark, at, to, mine);
                    return true;
                case ShownKind.TrapSprung:
                    if (_shownStarted.Add(mark.Serial)) Sprung(mark, at, mine);
                    return true;
                case ShownKind.Aiming:
                {
                    AimingShown++;
                    var body = Find(mark.Subject);
                    float left = mark.Left / (float)World.TicksPerSecond;
                    if (body?.Root != null && Due("aim" + mark.Subject, left + 0.1f) && Feel.SkillFx)
                        AddFx(FxProgram.Cast, SkillFx.MarkAim, body.Position - new Vector3(0, body.Feet, 0),
                            new FxContext { Main = FxRamp.Powder, Span = left, Mark = mark.Value }, mine, body);
                    return true;
                }
                case ShownKind.HotRounds:
                {
                    var body = Find(mark.Subject);
                    if (mine) HotShown = mark.Value;
                    if (body?.Root != null && Due("hot" + mark.Subject, SkillFx.MarkBeatSeconds) && Feel.SkillFx)
                        AddFx(FxProgram.Cast, SkillFx.MarkHot, body.Position - new Vector3(0, body.Feet, 0),
                            new FxContext { Main = FxRamp.Powder, Length = mark.Value, Lift = (body.Feet + body.Top) * Sprites.PixelsPerUnit + 2 }, mine, body);
                    return true;
                }
                case ShownKind.Caught:
                {
                    var body = Find(mark.Subject);
                    if (body?.Root == null) return true;
                    CaughtShown++;
                    if (Due("caught" + mark.Subject, SkillFx.MarkSeconds) && Feel.SkillFx)
                    {
                        var fx = AddFx(FxProgram.Cast, SkillFx.MarkCaught, body.Position - new Vector3(0, body.Feet, 0), new FxContext
                        {
                            Main = FxRamp.Hide, Radius = body.Diameter / 2 * Sprites.PixelsPerUnit, MarkY = (body.Feet + body.Top) * Sprites.PixelsPerUnit + 2,
                        }, false, body);
                        if (fx != null)
                        {
                            fx.Floor = StandingFloor;
                            fx.By = ByNearest(body.Position);
                        }
                    }
                    return true;
                }
                case ShownKind.Cover:
                {
                    CoversShown++;
                    bool plated = mark.Value >= 128;
                    int share = mark.Value & 127, worn = share > 66 ? 0 : share > 33 ? 1 : 2;
                    float since = Since(mark, 1.2f);
                    Along(at, to, PileGap, (spot, i) => Standing($"trap/cover/{i % TrapArt.CoverLooks}/{worn}/{plated}", () => TrapArt.CoverPile(i, worn, plated), spot, since - i * 0.03f, Leaving(mark)));
                    return true;
                }
                case ShownKind.Fence:
                {
                    FencesShown++;
                    bool poisoned = mark.Value == 1;
                    float since = Since(mark, 1.2f);
                    Along(at, to, StakeGap, (spot, i) => Standing($"trap/stake/{i % TrapArt.StakeLooks}/{poisoned}", () => TrapArt.Stake(i, poisoned), spot, since - i * 0.02f, Leaving(mark)));
                    if (poisoned && Beat(mark, SkillFx.MarkSeconds))
                    {
                        var way = to - at;
                        var fx = AddFx(FxProgram.Cast, SkillFx.MarkVenom, at, new FxContext { Main = FxRamp.Leaf, Dir = Mathf.Atan2(way.y, way.x), Length = way.magnitude * Sprites.PixelsPerUnit }, mine);
                        if (fx != null) fx.Floor = StandingFloor;
                    }
                    return true;
                }
                case ShownKind.Keg:
                {
                    KegsShown++;
                    bool small = mark.Value == 1, last = mark.Left < World.TicksPerSecond;
                    // It rattles as the fuse runs out.
                    var spot = at + (last ? new Vector3((mark.Left & 1) == 0 ? 0.06f : 0, 0, 0) : Vector3.zero);
                    Standing(small ? "trap/keg/small" : "trap/keg", () => TrapArt.Keg(small), spot, Since(mark, 0.5f), 1);
                    if (Beat(mark, last && !small ? SkillFx.MarkSeconds : Mathf.Min(SkillFx.MarkSeconds, Mathf.Max(0.1f, mark.Left / (float)World.TicksPerSecond - 1))))
                    {
                        var tip = TrapArt.FuseTip(small);
                        AddFx(FxProgram.Cast, SkillFx.MarkFuse, at, new FxContext
                        {
                            Main = FxRamp.Powder, MarkX = tip.X, MarkY = tip.Y, Mark = last ? 1 : 0, Radius = (small ? World.SmallKegRadius : KegReach) * Sprites.PixelsPerUnit,
                        }, mine);
                    }
                    return true;
                }
                case ShownKind.Snare:
                    TrapsShown++;
                    Laid("trap/snare", TrapArt.Snare, at, mark);
                    return true;
                case ShownKind.BearTrap:
                {
                    TrapsShown++;
                    bool big = mark.Value == 1;
                    Laid(big ? "trap/bear/big" : "trap/bear", () => TrapArt.BearTrap(big), at, mark);
                    return true;
                }
                case ShownKind.BlastTrap:
                {
                    TrapsShown++;
                    bool lit = Mathf.Repeat(Time.time * 1.6f + at.x * 0.37f, 1) < 0.3f;
                    Laid(lit ? "trap/blast/lit" : "trap/blast", () => TrapArt.BlastTrap(lit), at, mark);
                    return true;
                }
                case ShownKind.Decoy:
                {
                    DecoysShown++;
                    int wounds = mark.Value > 66 ? 0 : mark.Value > 33 ? 1 : 2;
                    // It sways on its post, the bell going.
                    float swing = Mathf.Sin(Time.time * 7) * 5;
                    Standing("trap/decoy/" + wounds, () => TrapArt.Decoy(wounds), at, Since(mark, 0.5f), Leaving(mark), swing);
                    if (Beat(mark, SkillFx.MarkSeconds))
                    {
                        var fx = AddFx(FxProgram.Cast, SkillFx.MarkBell, at, new FxContext { Main = FxRamp.Hide, Radius = 1.6f * Sprites.PixelsPerUnit }, mine);
                        if (fx != null) fx.Floor = StandingFloor;
                    }
                    return true;
                }
                case ShownKind.HuntingField:
                case ShownKind.DriveHunt:
                {
                    HuntGroundsShown++;
                    bool drive = mark.Kind == ShownKind.DriveHunt;
                    bool first = ThingOf(mark) == null;
                    Since(mark, 0);
                    if (first)
                    {
                        // The ultimate's own great layers open where it was put down.
                        if (Feel.SkillFx)
                            AddFx(FxProgram.Later, drive ? "drive_hunt" : "hunting_field", at,
                                new FxContext { Radius = mark.Radius * Sprites.PixelsPerUnit, Main = FxRamp.Hide, Span = mark.Left / (float)World.TicksPerSecond }, mine, light: mark.Radius + 2);
                        Hear(drive ? Sound.Tunnel : Sound.TrapSet, at, 1);
                        ShakeNear(at, mine, 0.1f);
                    }
                    if (Beat(mark, SkillFx.MarkSeconds))
                    {
                        var fx = AddFx(FxProgram.Cast, drive ? SkillFx.MarkDrive : SkillFx.MarkHuntField, at, new FxContext { Radius = mark.Radius * Sprites.PixelsPerUnit, Main = FxRamp.Hide }, mine, light: mark.Radius);
                        if (fx != null) fx.Floor = StandingFloor;
                    }
                    return true;
                }
            }
            return false;
        }

        // A skill's round leaving the muzzle: every round its flash; an aimed shot also its own later part, the kick of
        // the body that held it and the shake.
        void Loosed(ShownState mark, Vector3 at, Vector3 to, bool mine)
        {
            var way = to - at;
            float dir = Mathf.Atan2(way.y, way.x);
            var body = Find(mark.Subject);
            var feet = body?.Root != null ? body.Position - new Vector3(0, body.Feet, 0) : at;
            if (mark.Value == 0)
            {
                SkillRoundsShown++;
                if (Feel.SkillFx) AddFx(FxProgram.Cast, SkillFx.MarkRound, feet, new FxContext { Main = FxRamp.Powder, Dir = dir }, mine, light: 2.5f);
                Hear(body != null && body.Gear.Style == HeroStyle.Cannon ? Sound.CannonFire : Sound.GunShot, at, 0.6f);
                return;
            }
            LoosedShown++;
            bool great = mark.Value == 2;
            if (Feel.SkillFx)
                AddFx(FxProgram.Later, great ? "decisive_shot" : "snipe", feet, new FxContext { Main = FxRamp.Powder, Dir = dir, Length = way.magnitude * Sprites.PixelsPerUnit }, mine, light: great ? 9 : 4);
            if (body != null) StartOwn(body, HeroArt.OwnMove("gunner", great ? HeroArt.OwnLooseBig : HeroArt.OwnLoose, body.Gear.Style));
            Hear(Sound.LongShot, at, great ? 1 : 0.8f);
            if (great) Hear(Sound.Boom, at, 0.8f);
            ShakeNear(at, mine, great ? 0.5f : 0.14f);
        }

        // A trap closing (or the drive's jaws): the blow of the skill it came from, at the size it closed at.
        void Sprung(ShownState mark, Vector3 at, bool mine)
        {
            SprungShown++;
            string skill = mark.Value == TrapJaws ? "drive_hunt" : mark.Value == 2 ? "blast_trap" : mark.Value == 1 ? "bear_trap" : "snare";
            if (Feel.SkillFx)
                AddFx(FxProgram.Hit, skill, at, new FxContext { Radius = mark.Radius * Sprites.PixelsPerUnit, Main = skill == "blast_trap" ? FxRamp.Powder : FxRamp.Hide }, mine, light: mark.Radius + 1.5f);
            Hear(skill == "blast_trap" ? Sound.Boom : Sound.TrapSnap, at, skill == "snare" ? 0.7f : 1);
            if (mark.Value == TrapJaws) Hear(Sound.Thump, at);
            ShakeNear(at, mine, mark.Value == TrapJaws ? 0.55f : mark.Value == 2 ? 0.16f : mark.Value == 1 ? 0.09f : 0.03f);
        }

        void ShakeNear(Vector3 at, bool mine, float most)
        {
            if (Vector3.Distance(at, _self.Position) <= LooseShakeRange) _shake = Mathf.Max(_shake, mine ? most : most * 0.4f);
        }

        float KegReach => _client.SkillNamed("powder_keg")?.Radius ?? 1;

        SetThing ThingOf(ShownState mark)
        {
            foreach (var thing in _setThings)
                if (thing.Kind == mark.Kind && (thing.At - mark.At).Length < SameThing)
                {
                    thing.Seen = true;
                    return thing;
                }
            return null;
        }

        // How long a thing has been seen standing. The first time dust goes up from under it (wide: how far, in tiles).
        float Since(ShownState mark, float wide)
        {
            var known = ThingOf(mark);
            if (known != null) return Time.time - known.Since;
            _setThings.Add(new SetThing { Kind = mark.Kind, At = mark.At, Since = Time.time, Seen = true });
            if (wide > 0 && Feel.SkillFx)
            {
                var middle = ShownState.Travels(mark.Kind) ? (mark.At + mark.To) * 0.5f : mark.At;
                AddFx(FxProgram.Cast, SkillFx.MarkSet, new Vector3(middle.X, middle.Y, 0), new FxContext { Radius = wide * Sprites.PixelsPerUnit, Main = FxRamp.Dust }, mark.Subject == _client.PlayerId);
            }
            return 0;
        }

        // Whether a standing thing's own effect is due again (after Since has seen the thing).
        bool Beat(ShownState mark, float gap)
        {
            var thing = ThingOf(mark);
            if (thing == null || Time.time < thing.NextFx || !Feel.SkillFx) return false;
            thing.NextFx = Time.time + gap;
            return true;
        }

        // A thing thins out in its last second.
        static float Leaving(ShownState mark) => Mathf.Clamp01(0.25f + mark.Left / (float)World.TicksPerSecond);

        static void Along(Vector3 from, Vector3 to, float gap, System.Action<Vector3, int> put)
        {
            int count = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(from, to) / gap) + 1);
            for (int i = 0; i < count; i++) put(Vector3.Lerp(from, to, i / (float)(count - 1)), i);
        }

        SpriteRenderer SetView()
        {
            if (_setUsed == _setViews.Count) _setViews.Add(Renderer(_root.transform, "Set down", null, Color.white));
            var view = _setViews[_setUsed++];
            view.enabled = true;
            return view;
        }

        void Standing(string key, System.Func<PixelImage> draw, Vector3 foot, float since, float alpha, float turn = 0)
        {
            var view = SetView();
            view.sprite = Sprites.Standing(key, draw);
            float fall = 1 - Mathf.Clamp01(since / SetSeconds);
            view.transform.localPosition = foot + new Vector3(0, SetHeight * fall * fall - 1f / Sprites.PixelsPerUnit, 0);
            view.transform.localEulerAngles = new Vector3(0, 0, turn);
            view.color = new Color(1, 1, 1, since < 0 ? 0 : alpha);
            view.sortingOrder = FootOrder(foot.y);
        }

        // A trap: flat on the floor under everyone's feet.
        void Laid(string key, System.Func<PixelImage> draw, Vector3 at, ShownState mark)
        {
            var view = SetView();
            view.sprite = Sprites.Centered(key, draw);
            float fall = 1 - Mathf.Clamp01(Since(mark, 0.6f) / SetSeconds);
            view.transform.localPosition = at + new Vector3(0, SetHeight * fall * fall, 0);
            view.transform.localEulerAngles = Vector3.zero;
            view.color = new Color(1, 1, 1, Leaving(mark));
            view.sortingOrder = CorpseOrder;
        }
    }
}
