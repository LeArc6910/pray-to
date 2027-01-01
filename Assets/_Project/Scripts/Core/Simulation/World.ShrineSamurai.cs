using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The shrine samurai's straight cuts in the blossom wind (Docs/BossPersonality.md). It does not swing from where it
    // stands and nothing straight comes without it: every line of its attacks is one it runs itself, one at a time, and it
    // is at the middle of the line as the line falls. It runs on from the end of one to the start of the next, so that it
    // is never still while it cuts. A beat named cut hangs in the air behind it, as every dash's does, and what hangs there
    // is carried off sideways by the wind, which blows another way each phase. A beat named noto is the sheathing: it runs
    // the lines still there over again in the order they were drawn, where the wind has brought them, and each bursts wide
    // as it passes. A beat named gust is the blossom of the last of them (gustp: the blossom circles named petal) blown on,
    // downwind a stride at a time, and with a b after the name the wind has turned and blows it back upwind. So what one
    // reads is where it will run next and which way the wind blows: behind it the ground is free, until it comes back.
    public sealed partial class World
    {
        // Lines at once, how long one hangs unsheathed, and how near its middle a tile must lie to show it.
        public const int MostCuts = 10;
        public const float CutSeconds = 7;
        // The blossom shaken out of a line that has opened lies there so long, this far to either side of it.
        public const float BlossomSeconds = 5;
        const float BlossomShown = 0.7f;
        // A dash cuts on past where it set off and stopped, this far from its middle, however short a pillar cut it.
        const float DashReach = 13;
        // Half of its run along a line, where it has the time, and how it slides to a stand after the last of them.
        const float StrokeSeconds = 0.17f, SlideSeconds = 0.4f;
        // Its body alone is quicker than its beats (the person: "대시 속도를 좀 더 빠르게", "패턴 속도는 그대로", and then
        // "지금의 2배속으로"): four times as quick along every line, and what that saves it stands coiled for at the line's
        // start, so that it goes only as the red of the warning is all but full ("빨간색 워닝사인이 거의 다 찰때 쯤"). That is
        // about as quick as can be shown: the start, the middle and the end of a line are each its place for a tick. It
        // skids the last tiles of a run instead of stopping dead, and farther out of the last.
        public const float DashQuicker = 4;
        // And in its finishers as quick again (the person: "시구레 필살기의 대시 이동속도를 지금의 2배로 해줘"): a line in one
        // tick instead of two, over to the next in half the time. Neither the warnings nor the blows are any sooner.
        public const int FinisherQuicker = 2;
        // A screen shows its body that much behind the host and the warning at the host's present (WorldClient.Others), and
        // a whole line is no longer than that now: so its body is that much ahead, and is seen on the middle as it falls.
        public const int SeenLate = 2;
        const float Skid = 1.4f, LastSkid = 2.6f, SkidSeconds = 0.13f;
        // How far past the middle of its last line it comes to a stand, and at the least past whoever stands further along it.
        const float StandsPast = 2.4f, StandsBehind = 2;
        // How far past them the run it makes along a plain line goes: nearer, and its body would be well short of the middle of
        // that line as it falls.
        const float RunsPast = 3.2f;
        // Before a line it is coiled at its start for this long, in seconds. Whatever more there is it stays by whom it is
        // after: that is when a blade reaches it.
        const float Coiled = 0.35f;
        // Over to where a line begins it goes as it dashes (the person: "직선 패턴 돌진하기 위해 위치 이동할 때도 빠르게"): so many
        // tiles a tick, however long there is until that line falls, and what is left of it it stands there coiled. In no
        // less than two ticks where it is any way at all, for the eye to follow it over and not find it gone.
        public const float CrossPace = 7;
        const float CrossSeen = 4;
        // How far on past whom it is after a chained one goes, and how short one may be; how much further round each step
        // comes from, and how far the blossom is blown at a time.
        const float StrokePast = 7, LeastStroke = 10, StepTurn = 45, GustStride = 3;

        // Its ougi, one night's flower (Docs/Bosses.md 오의 천섬): three cuts through the middle of the floor leave six petals of
        // it clear, three across every other petal leave three, two more leave one; all that hang open at once each time the
        // blade goes home. How far from the middle those across a petal run, and how far past the floor's edge what opens
        // reaches, so that nobody stands behind the end of a line.
        const string Ougi = "ougi", Renka = "renka";
        // The stroke across the petal that will be left: it leaves no line behind, but nobody waits the whole of it out there.
        const string Feint = "kasumi";
        public const float PetalOut = 7f;
        const float PastEdge = 2, MostFloor = 28;
        // Nobody struck in all of it (or no more than half of a party): the flower falls on whoever drew it, and it is down
        // on its knees so long, open to anything (World.Ultimate.cs). Out of the lesser of the two it is sooner up again.
        public const float SamuraiBrokenSeconds = 5, RenkaBrokenSeconds = 3;
        // Its three flashes (연화 삼섬): one cut, then two, then three, each through whom it is after and a sixth of a turn
        // further round. Where the last of them ran lotuses open, and all the rest of the floor falls: what was run from is
        // the one place to stand, this wide, with the samurai itself at the end of it.
        public const float LotusWay = 3.2f, LotusTurn = 60;

        static partial void ShrineSamuraiUltimates(UltimateBook book)
        {
            // Each sheathing of the ougi and the cuts before it are a blow of their own, and so is each flash of the renka.
            book.Add("shrine_samurai", Ougi, new UltimateRule { Last = "openx3", Anew = new[] { "cutrim", Feint }, DownSeconds = SamuraiBrokenSeconds });
            book.Add("shrine_samurai", Renka, new UltimateRule { Last = "lotus3", Anew = new[] { "cutren2", "cutren3" }, DownSeconds = RenkaBrokenSeconds });
        }

        // Which way the blossom blows, in tiles a second: what it carries off, and what the screen shows of it.
        public static Vec2 BlossomWind(int phase) => new Vec2(phase == 2 ? 1 : -1, -0.45f).Normalized * (0.6f + 0.2f * phase);

        internal sealed class SamuraiCut
        {
            // Where it starts, which way it runs and how far.
            public Vec2 At, Way;
            public float Length;
            public long Since;
            // The mark under which it is bursting.
            public int Opened;
            // Across a petal of the ougi's flower, not through its middle.
            public bool Across;
        }

        internal sealed class SamuraiSheath : BossDevice
        {
            // In the order they were drawn.
            public readonly List<SamuraiCut> Cuts = new List<SamuraiCut>();
            // Where it is to be and when, in ticks, first to last.
            readonly List<(float Tick, Vec2 At)> _path = new List<(float, Vec2)>();
            // The blossom circles of this attack, and what lies on the floor.
            readonly List<(Vec2 At, float Size)> _petals = new List<(Vec2, float)>();
            readonly List<SamuraiCut> _fallen = new List<SamuraiCut>();
            // Those this attack has opened, in their order, and the one it is about to.
            readonly List<SamuraiCut> _opened = new List<SamuraiCut>();
            SamuraiCut _next;
            bool _dashing, _stale;
            Vec2 _from, _way, _last;
            // The last of what is on its way: when it falls, its middle and its end.
            (long Tick, Vec2 Middle, Vec2 End)? _stroke;
            // The one it goes home from, and when it is to be home by (Sheathe).
            (long Tick, Vec2 Middle, Vec2 End)? _leaves;
            long _home;
            // Where that ends, and the middle and the turn of the figure it is drawing.
            Vec2? _tip;
            Vec2 _heart;
            float _turn;
            long _walked;
            // Until when it runs to where a planned dash of its begins.
            long _readies;
            // Its dash at the sheet's speed, tick by tick, how many of them are done, and where the last of them struck.
            List<Vec2> _track;
            Vec2 _struck;
            int _ran;
            long _dashed;

            // Those of its lines about to be marked, in their order.
            readonly List<SamuraiCut> _due = new List<SamuraiCut>();

            // Its finishers, in which its body is twice as quick again (FinisherQuicker). No wind blows in them: what is cut
            // there hangs where it was cut until the last of it is open.
            bool Finishing => Boss.Attack != null && (Boss.Attack.Id == Ougi || Boss.Attack.Id == Renka);
            Vec2 Wind => BlossomWind(Boss.Phase);
            Vec2 Tip => _tip ?? Boss.Strikes;

            static bool Is(BossBeat beat, string name) => beat.Id.StartsWith(name, StringComparison.Ordinal);
            // The sheathing, and the shades that run its lines after it.
            static bool Opens(BossBeat beat) => Is(beat, "noto") || beat.Id == "ghost";
            // Every line of the flower at once; the last time they are gone with it.
            static bool Blooms(BossBeat beat) => Is(beat, "open");
            static bool Last(BossBeat beat) => beat.Id.EndsWith("3", StringComparison.Ordinal);
            // All of the floor but the way it last cut.
            static bool Flowers(BossBeat beat) => Is(beat, "lotus");
            // And the heart of the flower on that way (its old "heart" is where it stands).
            static bool Hearts(BossBeat beat) => beat.Id == "heart2" || beat.Id == "heart3";
            static bool Back(BossBeat beat) => beat.Id.EndsWith("b", StringComparison.Ordinal);

            // What another attack left hanging (it was broken off) is not this one's: every line that opens is one it runs.
            public override void Begins(BossAttack attack)
            {
                // Each of its dashes begins it anew, and what follows them is laid once, after the last.
                if (attack.Shape == AttackShape.Charge && Boss.ChargesLeft < attack.Count - 1) return;
                if (!attack.Recall) _path.Clear();
                Cuts.RemoveAll(c => c.Opened == 0);
                _petals.Clear();
                _opened.Clear();
                _next = null;
                _stroke = _leaves = null;
                _home = 0;
                _tip = null;
                _heart = Boss.Position;
                if (attack.Id == Ougi) _turn = new GameRandom(World._forageSeed + (ulong)World.Tick, stream: 9100 + (ulong)Boss.Id).NextFloat() * 2 * MathF.PI;
            }

            // Of so many ticks to spare, those it does not go over yet. In a finisher it is there at once.
            float Stays(float spare) => Finishing ? 0 : Math.Max(0, MathF.Floor(spare - Coiled * TicksPerSecond));

            // How many ticks it takes over to there, on whole ones.
            float Over(float far) => Math.Max(far > CrossSeen ? 2 : 1, MathF.Ceiling(far / (CrossPace * (Finishing ? FinisherQuicker : 1))));

            public override bool Runs(Vec2 to, bool again)
            {
                _path.Clear();
                _readies = World.Tick + (again ? Math.Max(1, Boss.StateTicks - 1) : Ticks(StrokeSeconds * 2));
                _path.Add((_readies, to));
                return true;
            }

            public override Vec2? Strikes => _dashed >= World.Tick - 1 ? _struck : (Vec2?)null;

            // Every tick of a run is told: between two snapshots a line would be cut to one straight glide at half its speed.
            public override bool Rushing => _path.Count > 1 || Boss.State == BossState.Charge || _dashed >= World.Tick - 1;

            // Its own dashes too. They strike and end by the sheet's speed; its body, so much quicker, sets off a moment
            // later and is there a moment sooner, and on the middle of the way with the blow.
            public override void Dashes()
            {
                if (World.Tick == _dashed + 1) Boss.Position = _struck;
                else
                {
                    _track = World.TrackOf(Boss);
                    _ran = 0;
                }
            }

            public override void Dashed()
            {
                _dashed = World.Tick;
                _struck = Boss.Position;
                _ran++;
                if (Boss.State != BossState.Charge) return;
                int all = _track.Count - 1;
                float done = Math.Clamp(((float)_ran / all - 0.5f) * DashQuicker + 0.5f, 0, 1) * all;
                if (Finishing)
                {
                    // From a whole tick to a whole tick, about the middle of its time: between them it would be seen slower.
                    int takes = Math.Max(1, (int)MathF.Round(all / (float)(DashQuicker * FinisherQuicker))), sets = (all - takes + 1) / 2;
                    done = Math.Clamp((_ran - sets) / (float)takes, 0, 1) * all;
                }
                int from = Math.Min((int)done, all - 1);
                Boss.Position = Vec2.Lerp(_track[from], _track[from + 1], done - from);
            }

            public override IReadOnlyList<DeviceSpot> Spots(BossBeat beat, int run, Player target)
            {
                if (Boss.Attack.Shape == AttackShape.Charge && Boss.ChargesLeft > 0) return Array.Empty<DeviceSpot>();
                if (Blooms(beat))
                {
                    _due.Clear();
                    _due.AddRange(Cuts.Where(c => c.Across == Is(beat, "openr")));
                    return _due.Select(c => new DeviceSpot(c.At - c.Way * PastEdge, c.Way, c.Length + PastEdge * 2)).ToList();
                }
                if (Flowers(beat)) return Beside(Cuts.LastOrDefault());
                if (Is(beat, "gustp")) return _petals.Select(p => new DeviceSpot(p.At + Wind.Normalized * Blown(beat, run), Wind.Normalized, p.Size)).ToList();
                if (beat.Shape == HazardShape.Arc) return new[] { Aside(run, target) };
                // It opens where its last dash has brought it, and once more back where that set out.
                if (beat.Id == "bloomb") return new[] { new DeviceSpot(Run(Boss.ChargeFrom, Boss.ChargeFrom).At, Boss.Facing) };
                if (Hearts(beat)) return Cuts.Count == 0 ? Array.Empty<DeviceSpot>() : new[] { Heart(Cuts[Cuts.Count - 1], target) };
                if (beat.Shape == HazardShape.Circle) return new[] { new DeviceSpot(Is(beat, "heart") ? Run(_heart, _heart).At : Tip, Boss.Facing) };
                if (Is(beat, "gust"))
                {
                    if (_opened.Count == 0) return Array.Empty<DeviceSpot>();
                    var blown = _opened[_opened.Count - 1];
                    var at = blown.At + Downwind(blown) * Blown(beat, run);
                    return new[] { Along(at, at + blown.Way * blown.Length) };
                }
                if (beat.Id == "ghostb")
                {
                    // The same once more on the other side of the room.
                    if (run >= _opened.Count) return Array.Empty<DeviceSpot>();
                    var at = Boss.Home * 2 - _opened[run].At;
                    return new[] { Along(at, at - _opened[run].Way * _opened[run].Length) };
                }
                if (!Opens(beat)) return new[] { Stroke(beat, run, target) };
                // One line a run, the first drawn first.
                _next = Cuts.FirstOrDefault(c => c.Opened == 0);
                if (_next == null) return Array.Empty<DeviceSpot>();
                _opened.Add(_next);
                return new[] { Along(_next.At, _next.At + _next.Way * _next.Length) };
            }

            // How far it is blown by then: a stride at a time, and the wind that turns (gustb, gustpb) brings it back over.
            static float Blown(BossBeat beat, int run) => GustStride * (run + 1) * (Back(beat) ? -1 : 1);

            // Off to the side of a line the wind blows to.
            Vec2 Downwind(SamuraiCut cut)
            {
                var side = new Vec2(-cut.Way.Y, cut.Way.X);
                return Vec2.Dot(side, Wind) < 0 ? side * -1 : side;
            }

            // The waning moon: from the other side of whom it is after, where it has run through them to.
            DeviceSpot Aside(int run, Player target)
            {
                if (_tip == null)
                {
                    var off = Boss.Strikes - target.Position;
                    _tip = Boss.Arena.Keep(target.Position + Vec2.FromAngle((off.LengthSquared > 0.01f ? off.Angle : 0) + MathF.PI * 0.8f) * Math.Clamp(off.Length, 6, 8), Boss.Definition.Radius);
                }
                return new DeviceSpot(Tip, (target.Position - Tip).LengthSquared > 0.01f ? (target.Position - Tip).Normalized : Boss.Facing);
            }

            // Where it runs next. A star: from corner to corner of one about whom it is after, or about the room where it is
            // as wide as that. A step: round to another side of them, straight through. A rail: beside its dash, from the one
            // side over to the other. A rung: one of so many side by side across whom it is after, and with a b the same
            // again crosswise; great is the upright cross in the middle of those, last all of the rungs once more. A spoke
            // (seed, stamen): through one middle, another way each time. Else on from where the last one ended, through them
            // and past.
            DeviceSpot Stroke(BossBeat beat, int run, Player target)
            {
                if (Is(beat, "cutren"))
                {
                    if (beat.Id == "cutren1") _turn = Off(target.Position);
                    else _turn += LotusTurn * MathF.PI / 180;
                    return Through(target.Position, Vec2.FromAngle(_turn), beat.Size);
                }
                if (Is(beat, "cutheart")) return Through(Boss.Home, Vec2.FromAngle(_turn + MathF.PI / beat.Again * run), beat.Size);
                if (Is(beat, "cutrim") || Is(beat, "cutlast") || beat.Id == Feint)
                {
                    // Whichever petal whom it is after stands on is always among those cut: nobody waits all of it out on one.
                    if (beat.Id == "cutrim" && run == 0 && PetalOf(target.Position) % 2 != 0) _turn += MathF.PI / 3;
                    if (beat.Id == Feint && run == 0 && PetalOf(target.Position) == 1) _turn += MathF.PI * 2 / 3;
                    // Across every other petal; then across the three that are left, the first of them only grazed.
                    int of = beat.Id == Feint ? 0 : Is(beat, "cutlast") ? run + 1 : run;
                    var petal = Vec2.FromAngle(_turn + MathF.PI / 6 + MathF.PI * 2 / 3 * of + (Is(beat, "cutrim") ? 0 : MathF.PI / 3));
                    return Through(Boss.Home + petal * PetalOut, new Vec2(-petal.Y, petal.X), beat.Size);
                }
                if (Is(beat, "cutstar"))
                {
                    int corners = beat.Again, skip = corners > 4 ? corners / 2 : 1;
                    if (run == 0)
                    {
                        _heart = beat.Gap >= 9 ? Boss.Home : target.Position;
                        _turn = Off(_heart);
                    }
                    Vec2 Corner(int i) => _heart + Vec2.FromAngle(_turn + 2 * MathF.PI * skip * i / corners) * beat.Gap;
                    return Run(Corner(run), Corner(run + 1));
                }
                if (Is(beat, "cutstep"))
                {
                    var way = Vec2.FromAngle(Off(target.Position) + StepTurn * MathF.PI / 180);
                    return Run(target.Position + way * (beat.Size / 2), target.Position - way * (beat.Size / 2));
                }
                if (Is(beat, "rail"))
                {
                    // Two either side of the dash, whose own line is left for the sheathing.
                    if (run == 0) (_heart, _way) = (Boss.Strikes + Boss.Facing * (Boss.Attack.Length / 2), Boss.Facing);
                    float place = run - (beat.Again - 1) / 2f;
                    return Through(_heart + new Vec2(-_way.Y, _way.X) * (beat.Gap * (place + (place < 0 ? -0.5f : 0.5f))), _way, beat.Size, turned: run % 2 == 0);
                }
                if (Is(beat, "rung") || Is(beat, "great") || Is(beat, "last"))
                {
                    if (beat.Id == "rung" && run == 0)
                    {
                        _heart = target.Position;
                        _turn = Off(_heart) + MathF.PI / 4;
                    }
                    bool great = Is(beat, "great"), last = Is(beat, "last");
                    int row = last ? beat.Again / 2 : beat.Again, of = last ? run % row : run;
                    bool across = last ? run >= row : Back(beat);
                    float angle = _turn + (great ? MathF.PI / 4 + MathF.PI / 2 * run : across ? MathF.PI / 2 : 0);
                    var way = Vec2.FromAngle(angle);
                    return Through(_heart + new Vec2(-way.Y, way.X) * (great ? 0 : beat.Gap * (of - (row - 1) / 2f)), way, beat.Size);
                }
                if (Is(beat, "seed") || Is(beat, "stamen"))
                {
                    if (beat.Id == "stamen" && run == 0) _heart = target.Position;
                    if (run == 0 && !Back(beat)) _turn = Off(_heart);
                    return Through(_heart, Vec2.FromAngle(_turn + MathF.PI / beat.Again * (run + (Back(beat) ? 0.5f : 0))), beat.Size);
                }
                // The cut goes on past them as far as ever; the samurai itself comes to a stand close behind them. Not where its
                // waning moon is to come from, nor in a finisher, which it runs from end to end.
                var on = target.Position - Tip;
                var cuts = on.LengthSquared > 0.01f ? on.Normalized : Boss.Facing;
                var from = Tip;
                var stroke = Run(from, from + cuts * Math.Clamp(on.Length + StrokePast, LeastStroke, beat.Size));
                float stands = on.Length + RunsPast;
                if (!Finishing && Boss.Attack?.Id != "getsuei" && stands < stroke.Size) _tip = stroke.At + stroke.Way * stands;
                return stroke;
            }

            // Which of the flower's six it is, counted round from the first line.
            int PetalOf(Vec2 at)
            {
                var from = at - Boss.Home;
                int petal = (int)MathF.Floor((MathF.Atan2(from.Y, from.X) - _turn) / (MathF.PI / 3)) % 6;
                return petal < 0 ? petal + 6 : petal;
            }

            // On that way, at the spot nearest whom it is after: straight back onto it is into the flower's heart, and one goes
            // aslant to where there is none.
            static DeviceSpot Heart(SamuraiCut cut, Player target) => new DeviceSpot(cut.At + cut.Way * Math.Clamp(Vec2.Dot(target.Position - cut.At, cut.Way), 0, cut.Length), cut.Way);

            // The floor on either side of a cut, as far as there is any.
            IReadOnlyList<DeviceSpot> Beside(SamuraiCut cut)
            {
                var spots = new List<DeviceSpot>();
                if (cut == null) return spots;
                var heart = Boss.Arena.Keep(cut.At + cut.Way * (cut.Length / 2), 0);
                foreach (int hand in new[] { 1, -1 })
                {
                    var side = new Vec2(-cut.Way.Y, cut.Way.X) * hand;
                    float wide = 0, from = 0, to = 0;
                    for (float x = -MostFloor; x <= MostFloor; x += 0.5f)
                        for (float y = LotusWay / 2; y <= MostFloor; y += 0.5f)
                        {
                            if (!Boss.Arena.Holds(heart + cut.Way * x + side * y, 0)) continue;
                            (wide, from, to) = (Math.Max(wide, y - LotusWay / 2 + 0.5f), Math.Min(from, x), Math.Max(to, x));
                        }
                    if (wide <= 0) continue;
                    wide += PastEdge;
                    spots.Add(new DeviceSpot(heart + side * (LotusWay / 2 + wide / 2) + cut.Way * (from - PastEdge), cut.Way, to - from + PastEdge * 2, wide));
                }
                return spots;
            }

            // Which way from there it is.
            float Off(Vec2 middle)
            {
                var off = Tip - middle;
                return off.LengthSquared > 0.01f ? off.Angle : 0;
            }

            DeviceSpot Through(Vec2 middle, Vec2 way, float size, bool turned = false) => Along(middle - way * (size / 2), middle + way * (size / 2), turned);

            // Run from whichever end of it is the nearer.
            DeviceSpot Along(Vec2 from, Vec2 to, bool turned = false)
            {
                var middle = Vec2.Lerp(from, to, 0.5f);
                var inside = Boss.Arena.Keep(middle, Boss.Definition.Radius) - middle;
                (from, to) = (from + inside, to + inside);
                var way = (to - from).Normalized;
                (from, to) = (Kept(from, to), Kept(to, from));
                // Nothing of it left, along a wall in a corner: a short one that way still, into the room, and not wherever it
                // happens to look, which is along the last one.
                if (Vec2.Distance(from, to) < 1) to = from + way * (Vec2.Dot(Boss.Home - from, way) < 0 ? -2 : 2);
                return _tip == null ? turned ? Run(to, from) : Run(from, to) : Vec2.Distance(Tip, to) < Vec2.Distance(Tip, from) ? Run(to, from) : Run(from, to);
            }

            // Shortened along its own way, not pushed off it, where it runs out of the room.
            Vec2 Kept(Vec2 at, Vec2 other)
            {
                float far = Vec2.Distance(at, other);
                for (float cut = 0; cut < far; cut += 0.25f)
                {
                    var spot = Vec2.Lerp(at, other, cut / far);
                    if (Boss.Arena.Holds(spot, -Boss.Definition.Radius)) return spot;
                }
                return at;
            }

            DeviceSpot Run(Vec2 from, Vec2 to)
            {
                from = Boss.Arena.Keep(from, Boss.Definition.Radius);
                to = Boss.Arena.Keep(to, Boss.Definition.Radius);
                _tip = to;
                return new DeviceSpot(from, (to - from).LengthSquared > 1e-4f ? (to - from).Normalized : Boss.Facing, Math.Max(2, Vec2.Distance(from, to)));
            }

            public override void Laid(Hazard hazard, BossBeat beat, int run)
            {
                if (Blooms(beat))
                {
                    _due[0].Opened = hazard.Id;
                    _due.RemoveAt(0);
                    Sheathe(hazard.ResolveTick);
                    return;
                }
                // At the end of the way it cut, on it, and there until the blade is home.
                if (Flowers(beat) || Hearts(beat))
                {
                    if (_stroke is (long, Vec2, Vec2) cut && cut.Tick < hazard.ResolveTick - SeenLate) Go(cut.End, cut.End, hazard.ResolveTick);
                    return;
                }
                if (Is(beat, "petal")) _petals.Add((hazard.Position, hazard.Size));
                if (hazard.Shape == HazardShape.Arc) _tip = hazard.Position;
                if (hazard.Shape == HazardShape.Line) Go(hazard.Position, !Finishing && _tip is Vec2 tip && Vec2.Dot(tip - hazard.Position, hazard.Direction) > 1 && Vec2.Distance(hazard.Position, tip) < hazard.Size ? tip : hazard.Position + hazard.Direction * hazard.Size, hazard.ResolveTick);
                // What it does where it stands it is there for; and as the blossom is blown on it goes from flower to flower.
                else if (hazard.Shape == HazardShape.Arc || beat.From == BeatFrom.Boss || beat.From == BeatFrom.Device && !Is(beat, "gustp")) Go(hazard.Position, hazard.Position, hazard.ResolveTick);
                else if (Is(beat, "gustp") && hazard.Order == 0 && _petals.Count > 0 && Vec2.Distance(hazard.Position, Flower(Wind.Normalized * Blown(beat, run))) < 0.05f)
                    Go(hazard.Position, hazard.Position, hazard.ResolveTick);
                if (Opens(beat) && _next != null)
                {
                    _next.Opened = hazard.Id;
                    _next = null;
                }
            }

            // Of the blossom blown so far, the flower nearest whom it is after.
            Vec2 Flower(Vec2 blown)
            {
                var near = World._players.Find(p => p.Id == Boss.TargetId)?.Position ?? Boss.Position;
                return _petals.Select(p => p.At + blown).OrderBy(p => (p - near).LengthSquared).First();
            }

            // Back in the middle of its flower at once, and still there until the blade is home.
            void Sheathe(long falls)
            {
                long lands = falls - SeenLate;
                if (_stroke is (long, Vec2, Vec2) last && last.Tick == lands) return;
                (_leaves, _home) = (_stroke, falls);
                float from = World.Tick;
                if (_stroke is (long, Vec2, Vec2) cut && cut.Tick >= World.Tick)
                {
                    // (A finisher's line is at its end as it falls: Sweep.)
                    from = Finishing ? cut.Tick : cut.Tick + 1;
                    _path.RemoveAll(p => p.Tick > cut.Tick || Finishing && p.Tick == cut.Tick);
                    _path.Add((from, cut.End));
                }
                else _path.Clear();
                var leaves = _stroke is (long, Vec2, Vec2) at && at.Tick >= World.Tick ? at.End : Boss.Position;
                _path.Add((Math.Min(lands, from + Over(Vec2.Distance(leaves, Boss.Home))), Boss.Home));
                _path.Add((lands, Boss.Home));
                _stroke = (lands, Boss.Home, Boss.Home);
                _tip = Boss.Home;
            }

            // On from the last of them: past its middle to its end, over to the start of this one, and to its middle just as
            // it falls. Were it one run at one speed there would be no time to stand; DashQuicker times that, there is.
            void Go(Vec2 from, Vec2 to, long falls)
            {
                long lands = falls - SeenLate;
                if (Finishing)
                {
                    // One more laid with the flower already opening: out of its heart, and home again by then.
                    bool again = _stroke is (long, Vec2, Vec2) home && home.Tick == _home - SeenLate && lands < home.Tick;
                    if (again) _stroke = _leaves;
                    Sweep(from, to, lands);
                    if (again) Sheathe(_home);
                    return;
                }
                var middle = Vec2.Lerp(from, to, 0.5f);
                float half = Vec2.Distance(from, middle), most = StrokeSeconds * TicksPerSecond, into = most;
                if (_stroke is (long, Vec2, Vec2) last && last.Tick >= World.Tick)
                {
                    if (last.Tick >= lands) return;
                    _path.RemoveAll(p => p.Tick > last.Tick);
                    float gap = lands - last.Tick, first = Vec2.Distance(last.Middle, last.End), over = Vec2.Distance(last.End, from), all = first + over + half;
                    float past = all > 0 ? Math.Min(most, gap * first / all) / DashQuicker : 0;
                    // On a whole tick, so that it is seen at the end of the line and does not cut the corner.
                    if (past > 0) past = Math.Max(1, MathF.Round(past));
                    into = all > 0 ? Math.Min(most, gap * half / all) / DashQuicker : 0;
                    // Over to the next at the same pace, and coiled there for what is left. A mark with no way through it
                    // (a crescent, a flower) is waited for where it is, and reached as it falls.
                    float across = all > 0 ? Math.Min(gap - past - into, Math.Min(gap * over / all / DashQuicker, Over(over))) : 0;
                    if (half < 0.01f)
                    {
                        Settle(last.Tick, last.Middle, last.Tick + past, last.End, lands - across, last.End);
                        into = 0;
                    }
                    else if (over < Skid) Settle(last.Tick, last.Middle, last.Tick + past, last.End, lands - into, from);
                    else
                    {
                        float stays = last.Tick + past + Stays(gap - past - across - into);
                        if (past > 0) _path.Add((last.Tick + past, last.End));
                        if (stays > last.Tick + past) _path.Add((stays, last.End));
                        Settle(stays, last.End, stays + across, from, lands - into, from);
                    }
                }
                else
                {
                    // Out of whatever it was still sliding to, and over there at once (Walk).
                    _path.Clear();
                    into /= DashQuicker;
                }
                if (half < 0.01f) into = 0;
                _path.RemoveAll(p => p.Tick > lands - into);
                _path.Add((lands - into, from));
                _path.Add((lands, middle));
                if (half > 0.01f)
                {
                    // Out of the last of them, quick at first and long in coming to a stand: the cut goes on to the line's end,
                    // and the samurai stops with its back to the one it went through, within a step of them.
                    float slide = SlideSeconds * TicksPerSecond, stands = Math.Min(Math.Max(StandsPast, Beyond(from, to) + StandsBehind - half), half + LastSkid);
                    Vec2 Out(float part) => middle + (to - middle) * (stands * part / half);
                    _path.Add((lands + slide * 0.35f / DashQuicker, Out(0.6f)));
                    _path.Add((lands + slide * 0.5f, Out(0.84f)));
                    _path.Add((lands + slide * 1.2f, Out(1)));
                }
                _stroke = (lands, middle, to);
            }

            // How far along that line whom it is after stands; nought, if not beside it.
            float Beyond(Vec2 from, Vec2 to)
            {
                var them = World._players.Find(p => p.Id == Boss.TargetId);
                if (them == null) return 0;
                float along = Vec2.Dot(them.Position - from, (to - from).Normalized);
                return along > 0 && along < Vec2.Distance(from, to) ? along : 0;
            }

            // The same in a finisher, in half the time: the whole of the line in the tick before it falls, at its end as it
            // does, and over to the next in half of what that took. Its place is told once a tick, so each of them begins and
            // ends on one: anywhere between, the way would be cut in two and seen at half its speed.
            void Sweep(Vec2 from, Vec2 to, long lands)
            {
                float half = Vec2.Distance(from, to) / 2, most = StrokeSeconds * TicksPerSecond;
                bool runs = half > 0.01f;
                long sets = runs ? lands - 1 : lands;
                if (_stroke is (long, Vec2, Vec2) last && last.Tick >= World.Tick)
                {
                    if (last.Tick >= lands) return;
                    _path.RemoveAll(p => p.Tick >= last.Tick);
                    long gap = sets - last.Tick;
                    float first = Vec2.Distance(last.Middle, last.End), over = Vec2.Distance(last.End, from);
                    if (over < Skid || gap <= 1)
                    {
                        // On from where it is: short of the line's end, and drifted out to where the next begins.
                        _path.Add((last.Tick, first > 0.01f ? Vec2.Lerp(last.End, last.Middle, Math.Min(0.3f, Skid / first)) : last.End));
                        if (gap > 0) _path.Add((last.Tick + gap * 0.5f, last.End));
                    }
                    else
                    {
                        float pace = (lands - last.Tick) * over / (first + over + half);
                        long across = Math.Clamp((long)MathF.Round(Math.Min(pace, most * 2) / (DashQuicker * FinisherQuicker)), 1, gap);
                        _path.Add((last.Tick, last.End));
                        // To a line it goes at once and is coiled there; a mark with no way through it is waited for where it is.
                        if (runs) Settle(last.Tick, last.End, last.Tick + across, from, sets, from);
                        else _path.Add((sets - across, last.End));
                    }
                }
                // Nothing before it: over there at once (Walk).
                else _path.Clear();
                _path.RemoveAll(p => p.Tick > sets);
                if (_path.Count == 0 || _path[_path.Count - 1].Tick < sets) _path.Add((sets, from));
                if (runs)
                {
                    var on = (to - from) * (1 / (half * 2));
                    float slide = SlideSeconds * TicksPerSecond;
                    _path.Add((lands, Vec2.Lerp(from, to, 0.95f)));
                    _path.Add((lands + slide * 0.5f, to + on * (LastSkid * 0.6f)));
                    _path.Add((lands + slide * 1.2f, to + on * LastSkid));
                }
                _stroke = (lands, Vec2.Lerp(from, to, 0.5f), to);
            }

            // From a to b by then, the last of it skidded, for the eye to see it come to a stand; and then it stands there
            // coiled until it goes on.
            void Settle(float starts, Vec2 a, float ends, Vec2 b, float goes, Vec2 to)
            {
                float far = Vec2.Distance(a, b), spare = goes - ends;
                if (far < 0.01f || spare <= 0.5f)
                {
                    if (ends > starts) _path.Add((ends, b));
                    // Already there: it waits where it is, and does not set off for the next in the meantime.
                    if (far < 0.01f && spare > 0.5f && Vec2.Distance(b, to) < 0.01f) _path.Add((goes, to));
                    return;
                }
                float skid = Math.Min(Skid, far * 0.3f);
                float there = starts + (ends - starts) * (1 - skid / far);
                _path.Add((there, Vec2.Lerp(b, a, skid / far)));
                float still = Math.Min(goes - there, SkidSeconds * TicksPerSecond);
                _path.Add((there + still * 0.4f, Vec2.Lerp(b, a, skid * 0.3f / far)));
                _path.Add((there + still, to));
                if (goes > there + still) _path.Add((goes, to));
            }

            // Off from where it stands to the first it is to be at: it does not stroll there for as long as there is, but is over
            // as quick as it dashes.
            void Sets()
            {
                float now = World.Tick - 1;
                var (by, at) = _path[0];
                float far = Vec2.Distance(Boss.Position, at), takes = Over(far);
                var rest = _path.Skip(1).ToList();
                bool early = far > Skid && by - now > takes;
                if (early) _path.Clear();
                _path.Insert(0, (now, Boss.Position));
                if (!early) return;
                float stays = World.Tick > _readies ? now + Stays(by - now - takes) : now;
                if (stays > now) _path.Add((stays, Boss.Position));
                Settle(stays, Boss.Position, stays + takes, at, by, at);
                _path.AddRange(rest);
            }

            // Which way the next it runs lies, from where it is coming to a stand.
            Vec2 Next()
            {
                for (int i = 1; i < _path.Count; i++)
                    if (Vec2.Distance(_path[i].At, _path[i - 1].At) > 2) return _path[i].At - _path[i - 1].At;
                return Vec2.Zero;
            }

            // Along its path. A dash or a leap of its own comes first; it goes on from wherever that has left it.
            void Walk()
            {
                if (_path.Count == 0) return;
                bool own = World.Tick > _readies && (Boss.RepeatNext || Boss.State == BossState.Telegraph && Boss.Attack != null && Boss.Attack.Shape != AttackShape.Beats && Boss.Attack.Shape != AttackShape.Burst && Boss.Attack.Shape != AttackShape.Counter);
                if (own || Boss.State == BossState.Charge) return;
                if (Boss.State != BossState.Telegraph && Boss.State != BossState.Recover)
                {
                    _path.Clear();
                    return;
                }
                if (_walked != World.Tick - 1) _path.RemoveAll(p => p.Tick < World.Tick);
                if (_path.Count == 0) return;
                if (_walked != World.Tick - 1 || _path[0].Tick > World.Tick - 1) Sets();
                _walked = World.Tick;
                while (_path.Count > 1 && _path[1].Tick <= World.Tick) _path.RemoveAt(0);
                var to = _path[0].At;
                if (_path.Count > 1) to = Vec2.Lerp(to, _path[1].At, (World.Tick - _path[0].Tick) / (_path[1].Tick - _path[0].Tick));
                else _path.Clear();
                var step = to - Boss.Position;
                // Coiled, it looks the way it is about to go.
                var goes = step.Length < 0.7f ? Next() : Vec2.Zero;
                if (World.Tick > _readies && goes.LengthSquared > 4) Boss.Facing = goes.Normalized;
                else if (step.LengthSquared > 0.0025f && World.Tick > _readies) Boss.Facing = step.Normalized;
                Boss.Position = Boss.Arena.Keep(to, Boss.Definition.Radius);
            }

            public override void Landed(Hazard hazard, BossBeat beat, int run)
            {
                if (Blooms(beat) && !Last(beat))
                {
                    // It hangs there still, and opens again with the next.
                    foreach (var cut in Cuts.Where(c => c.Opened == hazard.Id)) (cut.Opened, cut.Since) = (0, World.Tick);
                }
                else if (Opens(beat) || Blooms(beat))
                {
                    foreach (var cut in Cuts.Where(c => c.Opened == hazard.Id)) _fallen.Add(new SamuraiCut { At = cut.At, Way = cut.Way, Length = cut.Length, Since = World.Tick });
                    _stale |= Cuts.RemoveAll(c => c.Opened == hazard.Id) > 0;
                }
                // Two marks of one bloom, and the way between them is gone with them.
                else if (Flowers(beat)) Cuts.RemoveAll(c => c.Since < World.Tick);
                else if (Is(beat, "cut")) Draw(hazard.Position, hazard.Direction, hazard.Size, Is(beat, "cutrim") || Is(beat, "cutlast"));
            }

            void Draw(Vec2 at, Vec2 way, float length, bool across = false)
            {
                // The way before it withers: there is never more than the one to stand on.
                if (Boss.Attack != null && Boss.Attack.Id == Renka) Cuts.Clear();
                while (Cuts.Count >= MostCuts) Cuts.RemoveAt(0);
                Cuts.Add(new SamuraiCut { At = at, Way = way, Length = length, Since = World.Tick, Across = across });
            }

            public override void Work(List<Player> fighters)
            {
                if (!Finishing) foreach (var cut in Cuts.Where(c => c.Opened == 0)) cut.At += Wind * TickSeconds;
                bool dashing = Boss.State == BossState.Charge;
                if (_dashing && (!dashing || Vec2.Distance(Boss.ChargeFrom, _from) > 0.01f))
                {
                    // Where it stopped, unless the next run has already taken it elsewhere.
                    if (Vec2.Distance(Boss.ChargeFrom, _from) <= 0.01f && Boss.State != BossState.Telegraph) _last = Boss.Position;
                    Draw(Vec2.Lerp(_from, _last, 0.5f) - _way * DashReach, _way, DashReach * 2);
                    _dashing = false;
                }
                if (dashing)
                {
                    _from = Boss.ChargeFrom;
                    _way = Boss.ChargeDirection;
                    _last = Boss.Strikes;
                    _dashing = true;
                }
                Walk();
                if (!Finishing) Cuts.RemoveAll(c => c.Opened == 0 && World.Tick - c.Since > Ticks(CutSeconds));
                // The sheathing was broken off (felled, a new phase): what was opening hangs there no longer.
                Cuts.RemoveAll(c => c.Opened != 0 && World.Hazards.All(h => h.Id != c.Opened));
                _stale |= _fallen.RemoveAll(c => World.Tick - c.Since > Ticks(BlossomSeconds)) > 0;
                if (_stale) Show();
            }

            void Show()
            {
                _stale = false;
                var floor = World.FloorOf(Boss);
                foreach (var (x, y) in floor.Within(_ => true).ToList())
                {
                    var at = TileMap.Center(x, y);
                    floor.Set(x, y, _fallen.Any(c => Crosses(c, at)) ? BossFloor.Severed : BossFloor.Clean);
                }
            }

            static bool Crosses(SamuraiCut cut, Vec2 at)
            {
                var to = at - cut.At;
                float along = Vec2.Dot(to, cut.Way);
                return along >= 0 && along <= cut.Length && MathF.Abs(to.X * cut.Way.Y - to.Y * cut.Way.X) <= BlossomShown;
            }

            public override void Forget()
            {
                Cuts.Clear();
                _path.Clear();
                _petals.Clear();
                _opened.Clear();
                _next = null;
                _stroke = _leaves = null;
                _home = 0;
                _tip = null;
                _stale = _fallen.Count > 0;
                _fallen.Clear();
                if (_stale) Show();
                _dashing = _stale = false;
            }
        }
    }
}
