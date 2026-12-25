using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The crystal queen's two finishers (Docs/BossUltimate.md), both over the six crystals of her prison.
    //
    // prison: light runs from crystal to crystal until the six walls are shut (rim), and then three times all within them
    // is struck and, the walls having flashed in between, all without (within, blaze, beyond): one goes out and comes in
    // again, over walls that burn as one crosses. The first time two of the walls stay dark, the second time one, the
    // third none, and each time what is struck without begins further in. A crystal broken takes both walls that meet at
    // it for good, and that is the way over that is always there.
    //
    // shard_hail: a stroke of light draws a constellation through the six, and each is lit as the stroke gets to it.
    // From then on they ripen in that order, and the one that turns green bursts over its whole side of the room (ripe).
    // Those lit last burst last, and are the only ones still empty when all the others go at once (full): it is the order
    // of the drawing one has to have seen. Two are left empty the first time, then one, and the third time that one goes
    // as well right after (lone).
    public sealed partial class World
    {
        const string QueenPrison = "prison", QueenCrown = "shard_hail";
        public const float PrisonBrokenSeconds = 3, CrownBrokenSeconds = 5;
        // How far what she fills reaches: past her hall, through its door and over the room before it.
        public const float QueenFar = 34;
        // The constellations, as places round the ring, and how many crystals each of its bursts takes.
        static readonly int[][] Constellations = { new[] { 0, 2, 4, 1, 3, 5 }, new[] { 0, 3, 1, 4, 2, 5 }, new[] { 0, 3, 5, 2, 4, 1 } };
        static readonly int[][] Ripenings = { new[] { 2, 2, 2 }, new[] { 2, 3, 1 }, new[] { 3, 2, 1 } };

        // Which of the bursts of that act (from 0) takes the crystal lit so-manieth, for whoever draws how ripe it is.
        public static int CrownBurst(int act, int lit)
        {
            var takes = Ripenings[act];
            int burst = 0;
            for (int left = lit; burst < takes.Length - 1 && left >= takes[burst]; burst++) left -= takes[burst];
            return burst;
        }
        public static int CrownBursts(int act) => Ripenings[act].Length;

        static partial void CrystalQueenUltimates(UltimateBook book)
        {
            book.Add("crystal_queen", QueenPrison, new UltimateRule { Last = "beyond3", Anew = new[] { "within2", "within3" }, DownSeconds = PrisonBrokenSeconds });
            book.Add("crystal_queen", QueenCrown, new UltimateRule { Last = "lone3", Anew = new[] { "ripe2", "ripe3" }, DownSeconds = CrownBrokenSeconds });
        }

        internal sealed partial class QueenLight
        {
            // Which way round the walls and the constellations are counted this time, and from where.
            int _lead, _hand = 1;

            void BeginsUltimate(string attack)
            {
                _lead = World._random.Next(CageCrystals);
                _hand = World._random.Next(2) == 0 ? 1 : -1;
                if (attack != QueenCrown) return;
                Six();
                Cage();
            }

            // Her crown is drawn over six. The prison's have long gone by the time it comes, so it raises its own, in
            // their places and as hard to break, unless all of those still stand.
            void Six()
            {
                var standing = Standing.ToList();
                if (standing.Count == CageCrystals) return;
                // What she slept among as well: a queen called back wakes with it, and it would take their places (MaxProps).
                World._props.RemoveAll(p => p.Owner == Boss.Id && (p.Wakes || p.Kind == PropKind.Crystal));
                float reach = FloorRadius(Boss) * CageShare, health = Math.Max(1, Boss.MaxHealth * CageCrystalShare);
                for (int i = 0; i < CageCrystals; i++)
                {
                    var at = Boss.Arena.Out(Vec2.FromAngle(_way.Angle + (i + 0.5f) * 2 * MathF.PI / CageCrystals), reach);
                    // She is off to the middle as they rise.
                    if (!(World.RaiseProp(Boss, PropKind.Crystal, at, QueenCageSeconds, health, leaves: true) is BossProp crystal)) continue;
                    _planted.Add(crystal);
                    _known.Add(crystal);
                }
            }

            int Place(int number) => ((_lead + _hand * number) % _own + _own) % _own;
            static int Act(BossBeat beat) => beat.Id[beat.Id.Length - 1] - '1';

            // Null when it is none of theirs.
            List<DeviceSpot> UltimateSpots(BossBeat beat, int run, Player target)
            {
                if (Boss.Attack?.Id != QueenPrison && Boss.Attack?.Id != QueenCrown) return null;
                var spots = new List<DeviceSpot>();
                if (Is(beat, "rim"))
                {
                    Cage();
                    if (_own > 1 && run < _own) Side(spots, run);
                }
                else if (Is(beat, "blaze"))
                {
                    // All of the walls at once but those that stay dark, which are not the same from one time to the next.
                    int act = Act(beat);
                    for (int i = 0; i < _own && _own > 1; i++)
                        if (act > 1 || act == 0 && i % 3 != 0 || act == 1 && i != 4) Side(spots, i);
                }
                else if (Is(beat, "beyond")) spots.Add(new DeviceSpot(Boss.Home, _way));
                else if (Is(beat, "glint")) Glint(spots, target);
                else if (Is(beat, "sign"))
                {
                    var figure = Constellations[Act(beat)];
                    if (_own == figure.Length && run < _own) Between(spots, Place(figure[run]), Place(figure[(run + 1) % _own]));
                }
                else if (Is(beat, "ripe"))
                {
                    var takes = Ripenings[Act(beat)];
                    if (run < takes.Length) Burst(spots, Act(beat), takes.Take(run).Sum(), takes[run]);
                }
                else if (Is(beat, "full"))
                {
                    var takes = Ripenings[Act(beat)];
                    Burst(spots, Act(beat), 0, takes.Take(takes.Length - 1).Sum());
                }
                else if (Is(beat, "lone")) Burst(spots, Act(beat), _own - Ripenings[Act(beat)].Last(), Ripenings[Act(beat)].Last());
                else return null;
                return spots;
            }

            // One wall, the way the light goes round, while both its crystals stand.
            void Side(List<DeviceSpot> spots, int number)
            {
                int from = Place(number), to = Place(number + 1);
                if (Gone(from) || Gone(to)) return;
                Between(spots, from, to);
            }

            // What of the prison was to run into a crystal just broken is gone with what was to leave it: a wall stands on
            // both its crystals.
            void Darken(Vec2 at)
            {
                if (Boss.Attack?.Id != QueenPrison) return;
                World._hazards.RemoveAll(h => h.Source == Boss.Id && h.Shape == HazardShape.Line && Vec2.Distance(h.Position + h.Direction * h.Size, at) < 0.1f);
            }

            // From her into the crystal nearest whoever she is after, and out of it through them: where it turns is seen first.
            void Glint(List<DeviceSpot> spots, Player target)
            {
                int by = -1;
                for (int i = 0; i < _own; i++)
                    if (!Gone(i) && Vec2.Distance(Spot(i), target.Position) > 2.5f && (by < 0 || Vec2.Distance(Spot(i), target.Position) < Vec2.Distance(Spot(by), target.Position))) by = i;
                if (by >= 0) Between(spots, -1, by);
                var at = Spot(by);
                Give(spots, by, at, Vec2.Distance(at, target.Position) > 0.3f ? (target.Position - at).Normalized : _way, QueenFar);
            }

            // The crystals of a constellation from the one lit so-manieth on, each over its own side of the room.
            void Burst(List<DeviceSpot> spots, int act, int first, int count)
            {
                var figure = Constellations[act];
                if (_own != figure.Length) return;
                for (int i = first; i < first + count; i++)
                {
                    int place = Place(figure[(i + 1) % _own]);
                    if (!_facets[place].Broken) Give(spots, place, Boss.Home, (_facets[place].At - Boss.Home).Normalized);
                }
            }
        }
    }
}
